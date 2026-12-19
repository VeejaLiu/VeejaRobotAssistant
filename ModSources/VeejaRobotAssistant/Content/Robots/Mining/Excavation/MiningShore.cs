using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Robots.Mining;

public sealed partial class MiningStation
{
    private void WorkVein(Miner m, Point target, Point face)
    {
        SiteWork(m, "vein", target);
        Tile ore = Main.tile[target.X, target.Y];
        // Reopen only our own plug, with ordinary drill timing and flood checks.
        bool plug = m.VeinSeal is { } seal && seal.Site == target && seal.Type == ore.TileType;
        if (!plug) m.VeinSeal = null;
        if (!ore.HasTile || (!IsOre(ore.TileType) && !plug) || !Safe(target) || !DrillConnected(m, target) ||
            (!Automation.Bridge && ExcavatedFloor(target)))
        {
            Trace(m, $"vein-skip tile={target} reason=changed-or-protected");
            reservedOre.Remove(m.Vein.Dequeue());
            return;
        }
        bool allowed = DrillAllows(target, ore.TileType);
        if (!allowed || !WorldGen.CanKillTile(target.X, target.Y))
        {
            LogOreSkip(m, target, ore.TileType, allowed ? "break-denied" : "drill-tier", onRoute: false);
            reservedOre.Remove(m.Vein.Dequeue());
            return;
        }
        if (WouldFlood(target))
        {
            if (plug) SealCut(m, target, optional: true);
            else MineShore(m, target);
            return;
        }
        Dig(m, target, vein: true);
        if (m.Job != null && !Main.tile[target.X, target.Y].HasTile)
        {
            reservedOre.Remove(m.Vein.Dequeue());
            m.VeinSeal = null;
            if (ExcavatedFloor(target)) m.FloorRepairs.Enqueue(target);
            FindOre(m, target, true);
            if (m.Vein.Count == 0 && Sample("vein-end")) Trace(m, $"vein-end face={face} last={target}");
        }
    }

    private bool ShoreOre(Point p)
    {
        if (!InBounds(p) || !WouldFlood(p)) return false;
        Tile above = Main.tile[p.X, p.Y - 1];
        if (above.HasTile && TileID.Sets.Falling[above.TileType]) return false;
        Tile t = Main.tile[p.X, p.Y];
        return t.HasTile && IsOre(t.TileType) && t.TileType < TileID.Count &&
            !Wired(t) && !t.HasActuator && !t.IsActuated && !t.IsHalfBlock &&
            WorldGen.SolidTile(p.X, p.Y) && !SealOccupied(p) && Safe(p) &&
            FallingInlet(p) == null && (Automation.Bridge || !ExcavatedFloor(p)) &&
            DrillAllows(p, t.TileType) && WorldGen.CanKillTile(p.X, p.Y);
    }

    private static void OrderExposedOre(Miner m)
    {
        if (m.Vein.Count < 2 || !Automation.PreventFlooding) return;
        // Finish dry cuts first. Of the independently reachable shoreline
        // cells, prefer the far end before sealing closer to the work face.
        var ordered = m.Vein.OrderBy(p => WouldFlood(p)
            ? -Vector2.DistanceSquared(m.Position, p.ToWorldCoordinates())
            : float.NegativeInfinity).ToArray();
        m.Vein.Clear();
        foreach (Point p in ordered) m.Vein.Enqueue(p);
    }

    // Extend only along a continuous, mineable shoreline. Never drill through a
    // finished plug. Descendants must be processed before their supporting ore.
    private bool ExtendShore(Miner m, Point root)
    {
        var branch = new List<Point> { root };
        for (int i = 0; i < branch.Count && branch.Count < 128; i++)
        {
            Point parent = branch[i];
            foreach (Point direction in WaterNeighbors)
            {
                Point child = parent + direction;
                if (m.DrillPath.ContainsKey(child) || reservedOre.Contains(child) || !ShoreOre(child)) continue;
                m.DrillPath.Add(child, parent);
                reservedOre.Add(child);
                branch.Add(child);
            }
        }
        if (branch.Count == 1) return false;
        Point[] pending = m.Vein.ToArray();
        m.Vein.Clear();
        for (int i = branch.Count - 1; i > 0; i--) m.Vein.Enqueue(branch[i]);
        foreach (Point p in pending) m.Vein.Enqueue(p);
        return true;
    }

    private void ResumeShore(Miner m, Route route, Point face)
    {
        if (route.ShoreWork is not { } work) return;
        route.ShoreWork = null;
        if (work.Face != face || !Automation.PreventFlooding) return;
        foreach (var link in work.Links) m.DrillPath[link.Key] = link.Value;
        foreach (Point p in work.Queue)
            if (reservedOre.Add(p)) m.Vein.Enqueue(p);
        Trace(m, $"shore-resume face={face} pending={m.Vein.Count}");
    }

    private void MineShore(Miner m, Point p)
    {
        if (!ShoreOre(p))
        {
            Trace(m, $"shore-skip tile={p} reason=unsafe");
            reservedOre.Remove(m.Vein.Dequeue());
            return;
        }
        if (BuildingMaterial(m, stoneOnly: true) is not Item stone)
        {
            Route route = m.Job!;
            route.ShoreWork = (Face(route), m.Vein.ToArray(), new(m.DrillPath));
            Trace(m, $"shore-wait tile={p} reason=stone");
            Need(m, SupplyNeed.Stone);
            return;
        }
        if (m.DrillTarget != p && ExtendShore(m, p)) return;
        Tile cell = Main.tile[p.X, p.Y];
        int original = cell.TileType;
        int drop = ExpectedOreDrop(original);
        if (!m.Cargo.Any(i => i.IsAir || (drop > 0 && i.type == drop && i.stack < i.maxStack)))
        {
            m.Status = "Full";
            if (Automation.FullReturn) ReturnHome(m, "cargo-full");
            return;
        }
        if (!DrillReady(m, p, original)) return;

        // No intermediate tile sync, placement hook or game tick between the
        // native drop and restoring the solid barrier. Never reopen this seal.
        ushort block = (ushort)stone.createTile;
        Span<bool> occupied = stackalloc bool[Main.maxItems];
        for (int i = 0; i < occupied.Length; i++) occupied[i] = Main.item[i].active;
        try
        {
            WorldGen.KillTile(p.X, p.Y);
        }
        finally
        {
            if (!cell.HasTile)
            {
                cell.ResetToType(block);
                cell.LiquidAmount = 0;
                if (--stone.stack == 0) stone.TurnToAir();
                WorldGen.SquareTileFrame(p.X, p.Y);
                SyncTerrain(p);
            }
        }
        reservedOre.Remove(m.Vein.Dequeue());
        if (!cell.HasTile || cell.TileType != block || !WorldGen.SolidTile(p.X, p.Y))
        {
            Trace(m, $"shore-skip tile={p} reason=unchanged-or-replaced");
            return;
        }
        TrackDrops(m, p, "ore", occupied, 0);
        m.WorkAdvanced = true;
        m.WaterCheckAt = tick + WaterWorkTicks;
        Trace(m, $"shore-replace tile={p} ore={original} block={block}");
        if (m.PendingLoot.Count > 0) CollectPending(m);
    }
}
