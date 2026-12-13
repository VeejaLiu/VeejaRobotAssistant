using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Mining;

public sealed partial class MiningStation
{
    private bool FallenBlock(Point p)
    {
        if (!InBounds(p)) return false;
        Tile tile = Main.tile[p.X, p.Y];
        return tile.HasTile && !tile.IsActuated && TileID.Sets.Falling[tile.TileType];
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
                if (!FallenBlock(p)) p.Y++;
                if (!FallenBlock(p)) continue;
                Point roof = new(p.X, cell.Y + 1 - TunnelHeight);
                bool branch = (cell.Y + 2 - Mouth.Y) % Interval == 0 &&
                    (p.X < Mouth.X || p.X >= Mouth.X + ShaftWidth) && !InRopeShaft(p);
                if (branch && FallenBlock(new(p.X, cell.Y - 1))) p.Y = cell.Y - 1;
                ClearFall(m, next, p, branch && FallenBlock(roof) ? roof : null);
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
        Tile tile = Main.tile[p.X, p.Y];
        int type = tile.TileType;
        Tile above = Main.tile[p.X, p.Y - 1];
        if (!m.Returning && !m.Switching && m.Job != null && Safe(p) && WouldFlood(p))
        {
            if (tick >= m.WaterCheckAt) SealCut(m, p, optional: false);
            return;
        }
        if (m.RecoveryAttempts >= 12 || !Safe(p) || WouldFlood(p) || !NativeTerrain(type) ||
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
            // A blocked return path is shared. Don't reserve an unrelated job
            // or discard pending loot while waiting for the exit to clear.
            if (m.Job != null && m.PendingLoot.Count == 0) Release(m);
            ReturnHome(m, "passage-blocked");
            Obstacle(m, p, "retry", "return-sand");
            m.Status = "Stalled";
            m.RetryAt = tick + 60;
        }
        m.RecoveryAttempts = 0;
        m.DrillTarget = null;
    }
}
