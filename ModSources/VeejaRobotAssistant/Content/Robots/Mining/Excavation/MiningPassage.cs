using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Robots.Mining;

public sealed partial class MiningStation
{
    private bool FallenBlock(Point p, bool returning = false)
    {
        if (!InBounds(p) && (!returning || !WorldGen.InWorld(p.X, p.Y, 12))) return false;
        Tile tile = Main.tile[p.X, p.Y];
        return tile.HasTile && !tile.IsActuated && TileID.Sets.Falling[tile.TileType];
    }

    private bool CanBraceRoof(Point roof)
    {
        if (!InBounds(roof) || !Safe(roof) || WouldFlood(roof)) return false;
        int x = roof.X - Mouth.X;
        if (x >= 0 && x < ShaftWidth || SegmentAt(x - (x & 1), roof.Y - Mouth.Y) != null) return false;
        Tile t = Main.tile[roof.X, roof.Y];
        return !Wired(t) && !t.HasActuator && !t.IsActuated && t.LiquidAmount == 0;
    }

    // Sand may have left the tile already and still be falling as a projectile.
    private bool BraceOpenRoof(Miner m, Point roof, bool repeated = false)
    {
        if (!InBounds(roof) || Main.tile[roof.X, roof.Y].HasTile ||
            (!repeated && !FallenBlock(new(roof.X, roof.Y - 1))) || !CanBraceRoof(roof) ||
            BuildingMaterial(m) is not Item support ||
            !TryPlaceBlock(roof, support.createTile, support, support.placeStyle)) return false;
        m.SettleUntil = tick + 15;
        Trace(m, $"passage-brace roof={roof} repeated={repeated}");
        return true;
    }

    private bool RecordedLane(Point p)
    {
        if (OpenLane(p)) return true;
        // Fallen sand in the second column makes RopeRowReady false. The
        // surviving rope still identifies this as an existing passage.
        int offset = (p.X - Mouth.X) & ~1;
        if (offset == 0 || SegmentAt(offset, p.Y - Mouth.Y) == null) return false;
        Tile rope = Main.tile[Mouth.X + offset, p.Y];
        return rope.HasTile && !rope.IsActuated && RopeTile(rope.TileType);
    }

    // Only tolerate a small water film already inside an excavated passage.
    // A natural pool, a wet roof or a hot liquid still requires isolation.
    private bool PassageFloodRisk(Point p)
    {
        if (!WouldFlood(p)) return false;
        if (!InBounds(p) || !RecordedLane(p) || Wet(p)) return true;
        foreach (Point direction in WaterNeighbors)
        {
            Point adjacent = p + direction;
            if (!Wet(adjacent)) continue;
            if (Main.tile[adjacent.X, adjacent.Y].LiquidType != LiquidID.Water ||
                !RecordedLane(adjacent) || IsLake(adjacent)) return true;
        }
        return false;
    }

    // The trail records where we have walked, not whether those tiles are still clear.
    // Check both footprints even at a stationary work face or while retracing a route.
    private bool RecoverPassage(Miner m, Point next)
    {
        if (tick < m.SettleUntil || tick < m.RetryAt) return true;
        Point here = new((int)Math.Round(m.Position.X / 16f) - 1, (int)Math.Round(m.Position.Y / 16f) - 1);
        for (int step = 0; step < (here == next ? 1 : 2); step++)
        {
            Point cell = step == 0 ? here : next;
            for (int dx = 0; dx < ShaftWidth; dx++)
            {
                Point p = new(cell.X + dx, cell.Y);
                // Only the two occupied footprints on the way home may cross a resized boundary.
                if (!FallenBlock(p, m.Returning)) p.Y++;
                if (!FallenBlock(p, m.Returning)) continue;
                Point roof = new(p.X, cell.Y + 1 - TunnelHeight);
                bool branch = InBounds(p) && (cell.Y + 2 - Mouth.Y) % Interval == 0 &&
                    (p.X < Mouth.X || p.X >= Mouth.X + ShaftWidth) && !InRopeShaft(p);
                if (branch && BraceOpenRoof(m, roof, m.RecoveryCell == next && m.RecoveryAttempts > 0)) return true;
                if (branch && FallenBlock(new(p.X, cell.Y - 1))) p.Y = cell.Y - 1;
                ClearFall(m, next, p, branch && FallenBlock(roof) && CanBraceRoof(roof) ? roof : null);
                return true;
            }
        }
        if (m.RecoveryCell != null)
        {
            Trace(m, $"passage-reopened cell={m.RecoveryCell} attempts={m.RecoveryAttempts}");
            m.RecoveryCell = null;
            m.RecoveryAttempts = 0;
            m.DrillTarget = null;
            if (m.Status == "ClearingFall") m.Status = m.Returning ? "Returning" : "Idle";
        }
        return false;
    }

    private void ClearFall(Miner m, Point cell, Point fallen, Point? roof)
    {
        if (m.RecoveryCell != cell)
        {
            m.RecoveryCell = cell;
            m.RecoveryAttempts = 0;
        }
        Item? support = roof.HasValue ? BuildingMaterial(m) : null;
        Point p = support != null ? roof!.Value : fallen;
        SiteWork(m, "clear-fall", p);
        Tile tile = Main.tile[p.X, p.Y];
        int type = tile.TileType;
        Tile above = Main.tile[p.X, p.Y - 1];
        if (FallingInlet(p) != null || NeedsCutSeal(p, tile))
        {
            StopRecovery(m, p);
            return;
        }
        bool risk = PassageFloodRisk(p);
        if (!m.Returning && !m.Switching && m.Job != null && Safe(p) && risk)
        {
            if (tick >= m.WaterCheckAt) SealCut(m, p, optional: false);
            return;
        }
        if (m.RecoveryAttempts >= 12 || !Safe(p) || risk || !NativeTerrain(type) ||
            Wired(tile) || tile.HasActuator || (!InBounds(p) && (tile.LiquidAmount > 0 || Array.Exists(WaterNeighbors, d => Wet(p + d)))) ||
            !CanMineTerrain(p, type) || !WorldGen.CanKillTile(p.X, p.Y) ||
            (above.HasTile && Salvageable(above.TileType) && !IsTorch(above)))
        {
            StopRecovery(m, p);
            return;
        }
        m.Status = "ClearingFall";
        if (!DrillReady(m, p, type)) return;
        m.RecoveryAttempts++;
        // A full miner must be able to dig its way home. Leave overflow in the
        // world and preserve any existing pickup reservation at the work face.
        bool track = !m.Returning && m.Job != null && m.PendingLoot.Count == 0;
        if (track) BreakForLoot(m, p, "passage");
        else WorldGen.KillTile(p.X, p.Y);
        SyncTerrain(p);
        bool cleared = !Main.tile[p.X, p.Y].HasTile;
        bool braced = cleared && support != null && !support.IsAir &&
            TryPlaceBlock(p, support.createTile, support, support.placeStyle);
        Trace(m, $"passage-clear tile={p} type={type} attempt={m.RecoveryAttempts} cleared={cleared} braced={braced} returning={m.Returning}");
        m.SettleUntil = tick + 15;
        if (track) CollectPending(m);
    }

    private void StopRecovery(Miner m, Point p)
    {
        if (!m.Returning && !m.Switching && m.Job != null)
            Block(m, p, "sand-unstable");
        else
        {
            PassageBlocked(m, p, "return-sand");
        }
        m.RecoveryAttempts = 0;
        m.DrillTarget = null;
    }
}
