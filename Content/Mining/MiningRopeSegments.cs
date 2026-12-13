using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Mining;

public sealed partial class MiningStation
{
    // Each segment owns its landing and the rows down to the next landing.
    // Its two neighbours can also reach it from the opposite direction.
    private readonly Dictionary<(int Offset, int Level), Route> ropeSegments = new();
    private static int SegmentStart(Route r) => r.Level - (r.Level == Interval ? TunnelHeight : 2);

    // Keep a solid two-block floor over liquid in the protected bottom rows.
    // Derive this from the world so reloads and periodic rope scans agree.
    private int ShaftEnd(int offset)
    {
        if (Mouth.Y + Depth != BottomLimit || Depth < 2 || !Automation.PreventFlooding) return Depth;
        int x = Mouth.X + offset;
        if (!WorldGen.InWorld(x, BottomLimit, 12) || !WorldGen.InWorld(x + 1, BottomLimit, 12) ||
            !WorldGen.SolidTile(x, BottomLimit - 1) || !WorldGen.SolidTile(x + 1, BottomLimit - 1))
            return Depth;
        return Wet(new(x, BottomLimit)) || Wet(new(x + 1, BottomLimit)) ? Depth - 1 : Depth;
    }

    private int SegmentEnd(Route r) => r.Level + Interval > Depth ?
        Math.Min(ShaftEnd(0), ShaftEnd(r.Offset)) : r.Level + Interval - 2;

    private Route? SegmentAt(int offset, int row)
    {
        if (row < Interval - TunnelHeight || row >= Depth) return null;
        int level = Math.Min(Depth / Interval, (row + 2) / Interval) * Interval;
        Route? segment = ropeSegments.GetValueOrDefault((offset, Math.Max(Interval, level)));
        return segment != null && row < SegmentEnd(segment) ? segment : null;
    }

    private bool RopeRowReady(int offset, int row)
    {
        Point p = new(Mouth.X + offset, Mouth.Y + row);
        if (!InBounds(p)) return false;
        Tile t = Main.tile[p.X, p.Y];
        if (!t.HasTile || !RopeTile(t.TileType) || t.IsActuated) return false;
        Tile other = Main.tile[p.X + 1, p.Y];
        // A vine in the free column has no effect on climbing clearance.
        bool blocked = other.HasTile && !other.IsActuated && !Vine(other.TileType) &&
            other.TileType is not (TileID.Cobweb or TileID.LongMoss) &&
            Main.tileSolid[other.TileType] && !Main.tileSolidTop[other.TileType];
        return !blocked && !Unsafe(t) && !Unsafe(other);
    }

    private int ReadyRows(Route r)
    {
        int count = 0;
        for (int row = SegmentStart(r); row < SegmentEnd(r); row++)
            if (RopeRowReady(r.Offset, row)) count++;
        return count;
    }

    // Segments track damage and progress. They are not stops along a continuous climb.
    private bool ContinueRopeRun(Miner miner, Route current)
    {
        current.Done = ReadyRows(current);
        int stand = current.StandDepth;
        if (current.VerticalStep == 0)
        {
            // Both cells under the miner must be finished before leaving a landing.
            if (!RopeRowReady(current.Offset, stand - 2)) return Take(stand - 2, stand, 0);
            if (!RopeRowReady(current.Offset, stand - 1)) return Take(stand - 1, stand, 0);
            return Take(stand, stand, 1) || Take(stand - 3, stand, -1);
        }
        int step = current.VerticalStep;
        return Take(current.Cursor + step, stand + step, step);

        bool Take(int row, int nextStand, int direction)
        {
            if (row >= ShaftCursor || SegmentAt(current.Offset, row) is not Route next ||
                next.Level > ShaftCursor || next.Obstacle != null || next.Waiting != SupplyNeed.None ||
                (next.Owner != null && next.Owner != miner) || RopeRowReady(current.Offset, row)) return false;
            if (next != current)
            {
                current.Owner = null;
                next.Owner = miner;
                miner.Job = next;
                miner.BackSteps = 0;
                Trace(miner, $"rope-continue offset={next.Offset} from={current.Level} to={next.Level} row={row} step={direction}");
            }
            next.Cursor = row;
            next.StandDepth = nextStand;
            next.VerticalStep = direction;
            return true;
        }
    }

    private void InspectSideShafts(int? offset = null)
    {
        foreach (Route r in ropeSegments.Values)
        {
            if ((offset.HasValue && offset != r.Offset) || r.Owner != null || r.Level > ShaftCursor) continue;
            int count = ReadyRows(r);
            int previous = r.Done;
            r.Done = count;
            if (count == Limit(r))
            {
                if (previous != count && r.Level + Interval > Depth && SegmentEnd(r) < Depth)
                    StationLog($"shaft-bottom-finished offset={r.Offset} depth={SegmentEnd(r)} floor={BottomLimit - 1}");
                r.Waiting = SupplyNeed.None;
                r.Obstacle = null;
                r.FloodRisk = false;
            }
            else if (previous == Limit(r))
                StationLog($"rope-gap offset={r.Offset} level={r.Level} missing={Limit(r) - count}");
            int side = r.Offset < 0 ? -1 : 1;
            int d = Math.Abs(r.Offset);
            bool Entry(int level)
            {
                if (level < Interval || level > ShaftCursor) return false;
                Route branch = Routes[level / Interval * 2 - (side < 0 ? 1 : 0)];
                return (branch.Cleared(d) && branch.Cleared(d - 1)) ||
                    (RopeRowReady(r.Offset, level - 1) && RopeRowReady(r.Offset, level - 2));
            }
            r.Reachable = Entry(r.Level) || Entry(r.Level + Interval) || Entry(r.Level - Interval);
        }
    }
}
