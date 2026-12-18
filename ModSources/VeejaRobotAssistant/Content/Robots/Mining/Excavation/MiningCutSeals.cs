using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Robots.Mining;

public sealed partial class MiningStation
{
    // Shared by nearby work faces so the same submerged vein is not queued
    // again at every column. A dry cut becomes eligible immediately.
    private readonly Dictionary<Point, int> deferredOre = new();

    private bool DeferredOre(Point p)
    {
        if (!deferredOre.TryGetValue(p, out int until)) return false;
        if (tick < until && WouldFlood(p)) return true;
        deferredOre.Remove(p);
        return false;
    }

    // Removing a support can open the whole column before the next mining step.
    // Stop at the first stable ceiling; liquid behind intact rock stays isolated.
    private static Point? FallingInlet(Point cut)
    {
        if (!Automation.PreventFlooding) return null;
        for (int y = cut.Y - 1; y > 1; y--)
        {
            Tile above = Main.tile[cut.X, y];
            if (!above.HasTile || above.IsActuated || !TileID.Sets.Falling[above.TileType]) break;
            if (above.LiquidAmount > 0) return new(cut.X, y);
            if (Wet(new(cut.X - 1, y))) return new(cut.X - 1, y);
            if (Wet(new(cut.X + 1, y))) return new(cut.X + 1, y);
            if (Wet(new(cut.X, y - 1))) return new(cut.X, y - 1);
        }
        return null;
    }

    private static bool NeedsCutSeal(Point p, Tile t) => Automation.PreventFlooding &&
        (t.LiquidAmount > 0 || t.TileType == TileID.Hellstone && p.Y > Main.UnderworldLayer);

    private bool SealOccupied(Point p)
    {
        Rectangle box = new(p.X * 16, p.Y * 16, 16, 16);
        return PlayerInBox(box) || Fleet.Any(other =>
            new Rectangle((int)other.Position.X - 16, (int)other.Position.Y - 16, 32, 32).Intersects(box));
    }

    private bool PrepareCut(Miner m, Point p, Tile t, bool vein, out Item? seal)
    {
        seal = null;
        if (NeedsCutSeal(p, t))
        {
            seal = BuildingMaterial(m, stoneOnly: true);
            if (seal == null || SealOccupied(p))
            {
                if (vein) reservedOre.Remove(m.Vein.Dequeue());
                else if (seal == null) Need(m, SupplyNeed.Stone);
                else WaterStop(m, p, p, "miner-at-seal");
                return false;
            }
        }
        if (FallingInlet(p) is Point inlet)
        {
            Trace(m, $"falling-inlet tile={p} source={inlet}");
            if (vein) reservedOre.Remove(m.Vein.Dequeue());
            else if (IsLake(inlet)) AvoidLake(m, p, inlet);
            else WaterStop(m, p, inlet, "falling-inlet");
            return false;
        }
        return true;
    }

    // KillTile can generate lava at a completely dry face. Plug it synchronously,
    // before liquid updates or a second miner can enter the newly opened cell.
    private void SealReleasedLiquid(Miner m, Point p, bool vein, Item? stone)
    {
        Tile cell = Main.tile[p.X, p.Y];
        if (!Automation.PreventFlooding || cell.HasTile || !Wet(p)) return;
        int liquid = cell.LiquidType;
        int amount = cell.LiquidAmount;
        stone ??= BuildingMaterial(m, stoneOnly: true);
        if (stone == null || stone.IsAir || !StoneTile(stone.createTile) ||
            SealOccupied(p) || ProtectionAt(p, out _, sealingLiquid: true) != null ||
            !TryPlaceBlock(p, stone.createTile, stone, stone.placeStyle) || !WorldGen.SolidTile(p.X, p.Y))
        {
            WaterStop(m, p, p, "cut-seal-failed");
            return;
        }
        DisplaceSealedLiquid(p, liquid);
        if (vein) m.VeinSeal = (p, cell.TileType);
        m.WaterCheckAt = tick + WaterWorkTicks;
        Trace(m, $"cut-plug tile={p} liquid={liquid}/{amount} vein={vein}");
    }

    private bool OpenLane(Point p)
    {
        int row = p.Y - Mouth.Y;
        if (row < 0) return false;
        int x = p.X - Mouth.X;
        if (x >= 0 && x < ShaftWidth) return row < Routes[0].Done && !BypassedRow(row);
        if (InRopeShaft(p)) return true;
        if (row % Interval < Interval - TunnelHeight) return false;
        int level = row / Interval + 1;
        int index = level * 2 - (x < 0 ? 1 : 0);
        int distance = x < 0 ? -x : x - ShaftWidth + 1;
        return index < Routes.Count && !Routes[index].Auxiliary && Routes[index].Cleared(distance);
    }

    // Unlike a tunnel face, an ore or roof cut has no fixed forward direction.
    // Seal only a directly exposed edge, then re-evaluate the cut next step.
    private void SealCut(Miner m, Point target, bool optional)
    {
        if (LakeAtCut(target) is Point lake)
        {
            if (!optional) AvoidLake(m, target, lake);
            else
            {
                deferredOre[target] = tick + 600;
                reservedOre.Remove(m.Vein.Dequeue());
                Trace(m, $"vein-defer tile={target} lake={lake} retry={tick + 600}");
            }
            return;
        }
        if (m.CutTarget != target)
        {
            m.CutTarget = target;
            m.CutActions = 0;
        }
        Point p = new(target.X, target.Y - 1);
        if (!Wet(p)) p = new(target.X - 1, target.Y);
        if (!Wet(p)) p = new(target.X + 1, target.Y);
        if (!Wet(p)) p = new(target.X, target.Y + 1);
        if (!optional && WaitForLava(m, p)) return;
        Tile tile = Main.tile[p.X, p.Y];
        bool occupied = SealOccupied(p);
        if (++m.CutActions > 12 || !Wet(p) || occupied || OpenLane(p) ||
            (!InBounds(p) && !CanSealMargin(p)) || ProtectionAt(p, out _, sealingLiquid: true) != null ||
            tile.HasTile && (!Decoration(tile.TileType) || !WorldGen.CanKillTile(p.X, p.Y)) ||
            optional && (Wired(tile) || tile.HasActuator || tile.IsActuated || BuildingMaterial(m, true) == null))
        {
            if (!optional)
            {
                WaterStop(m, target, p, occupied ? "miner-at-seal" : "protected-seal");
                return;
            }
            deferredOre[target] = tick + 600;
            reservedOre.Remove(m.Vein.Dequeue());
            Trace(m, $"vein-defer tile={target} edge={p} retry={tick + 600} occupied={occupied}");
            return;
        }
        Trace(m, $"cut-seal source={(optional ? "ore" : "support")} tile={target} edge={p}");
        BuildSeal(m, target, p, "cap");
    }
}
