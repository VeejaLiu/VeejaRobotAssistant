using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Mining;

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
        Rectangle box = new(p.X * 16, p.Y * 16, 16, 16);
        bool occupied = Main.LocalPlayer.Hitbox.Intersects(box) || Fleet.Any(other =>
            new Rectangle((int)other.Position.X - 16, (int)other.Position.Y - 16, 32, 32).Intersects(box));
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
