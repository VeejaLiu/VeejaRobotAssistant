using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Robots.Mining;

public sealed partial class MiningStation
{
    // Each segment owns its landing and the rows down to the next landing.
    // Its two neighbours can also reach it from the opposite direction.
    private readonly Dictionary<(int Offset, int Level), Route> ropeSegments = new();
    private readonly Dictionary<(int Offset, int Row), Route> linkRows = new();
    private static int SegmentStart(Route r) => r.SharedLanding ? r.Level : r.Level - (r.ShortShaft || (r.Level == Interval && r.BypassEnd == 0) ? TunnelHeight : 2);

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

    private int SegmentEnd(Route r) => r.BypassEnd > 0 ? r.BypassEnd : r.ShortShaft ?
        (r.LinkEnd == Depth ? ShaftEnd(r.Offset) : r.LinkEnd) : r.Level + Interval > Depth ?
        Math.Min(ShaftEnd(0), ShaftEnd(r.Offset)) : r.Level + Interval - 2;

    private Route? SegmentAt(int offset, int row)
    {
        if (row < Interval - TunnelHeight || row >= Depth) return null;
        int level = Math.Min(Depth / Interval, (row + 2) / Interval) * Interval;
        if (offset % RopeSpacing != 0)
        {
            foreach (LakeBypass path in bypasses)
                if (path.Offset == offset && path.Link is Route linkRoute &&
                    row >= SegmentStart(linkRoute) && row < path.Bottom) return linkRoute;
            return linkRows.GetValueOrDefault((offset, row));
        }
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
            if (row >= SideLimit || SegmentAt(current.Offset, row) is not Route next || row >= SegmentEnd(next) ||
                next.Level > SideLimit || (Repairing && SegmentEnd(next) > SideLimit) || next.Obstacle != null || next.Waiting != SupplyNeed.None ||
                tick < next.PassageRetryAt ||
                (next.Owner != null && next.Owner != miner) || RopeRowReady(current.Offset, row)) return false;
            if (next != current)
            {
                if (SiteTaken(next, new(Mouth.X + next.Offset, Mouth.Y + row), 0, miner)) return false;
                current.Owner = null;
                next.Owner = miner;
                next.PublishedAt = -1;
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

    // A landing may already have rope from a horizontal crew. Only ropes in
    // the divider mean that construction of the vertical passage has started.
    private bool ObsoleteAccess(Route link)
    {
        if (!link.ShortShaft || link.LinkTarget < 0 || link.RepairRope ||
            link.LinkEnd > SideLimit || link.Done >= Limit(link)) return false;
        int d = Math.Abs(link.Offset);
        int sideIndex = link.Offset < 0 ? 1 : 0;
        for (int level = link.Level; level <= link.LinkEnd; level += Interval)
        {
            if (link.LinkTarget != 0 && link.LinkTarget != level) continue;
            Route branch = Routes[level / Interval * 2 - sideIndex];
            if (NeedsEntrance(branch, d) && !(branch.Cleared(d) && branch.Cleared(d - 1))) return false;
            if (link.LinkTarget == 0 && (InMainGap(level) || sideDescent && level > ShaftCursor)) return false;
        }
        for (int row = link.Level; row < link.LinkEnd; row++)
        {
            if (row % Interval >= RockGap) continue;
            if (!WorldGen.InWorld(Mouth.X + link.Offset, Mouth.Y + row, 1)) return false;
            Tile t = Main.tile[Mouth.X + link.Offset, Mouth.Y + row];
            if (t.HasTile && RopeTile(t.TileType)) return false;
        }
        return !linkRows.ContainsKey((link.Offset, link.LinkEnd));
    }

    private void RetireUnusedAccess()
    {
        for (int i = Routes.Count - 1; i > 0; i--)
        {
            Route link = Routes[i];
            if (!link.ShortShaft || link.Owner != null || !ObsoleteAccess(link)) continue;
            for (int row = SegmentStart(link); row < link.LinkEnd; row++)
                linkRows.Remove((link.Offset, row));
            ropeSegments.Remove((link.Offset, link.Level));
            Routes.RemoveAt(i);
            StationLog($"access-cancel offset={link.Offset} top={link.Level} end={link.LinkEnd}");
        }
    }

    private void InspectSideShafts(int? offset = null)
    {
        foreach (Route r in ropeSegments.Values)
        {
            if ((offset.HasValue && offset != r.Offset) || r.Owner != null || r.Level > SideLimit) continue;
            int count = ReadyRows(r);
            int previous = r.Done;
            r.Done = count;
            if (previous != count) WakeDispatch();
            if (count == Limit(r))
            {
                r.RepairRope = false;
                if (previous != count && r.Level + Interval > Depth && SegmentEnd(r) < Depth)
                    StationLog($"shaft-bottom-finished offset={r.Offset} depth={SegmentEnd(r)} floor={BottomLimit - 1}");
                r.Waiting = SupplyNeed.None;
                r.Obstacle = null;
                r.FloodRisk = false;
            }
            else if (previous == Limit(r))
            {
                r.RepairRope = true;
                StationLog($"rope-gap offset={r.Offset} level={r.Level} missing={Limit(r) - count}");
            }
            // Each fully cleared landing opens its own branch even if the next
            // segment hits another lake. Never credit a planned or broken rope.
            if (r.ShortShaft || (SideLimit > ShaftCursor && r.Level >= ShaftCursor - Interval))
            {
                int last = r.ShortShaft ? r.LinkEnd : r.Level;
                for (int level = r.Level; level <= last && level <= SideLimit; level += Interval)
                    if (RopeRowReady(r.Offset, level - 1) && RopeRowReady(r.Offset, level - 2) &&
                        RopeRowReady(r.Offset, level - TunnelHeight)) RecordLanding(level);
            }
            int side = r.Offset < 0 ? -1 : 1;
            int d = Math.Abs(r.Offset);
            // Both columns were excavated by the rope crew, not by a branch job.
            void RecordLanding(int level)
            {
                Route branch = Routes[level / Interval * 2 - (r.Offset < 0 ? 1 : 0)];
                int previousCount = branch.Completed;
                for (int col = Math.Abs(r.Offset) - 1; col <= Math.Abs(r.Offset); col++)
                {
                    if (branch.Fronts != null && branch.Fronts.TryGetValue(col, out Route? front))
                    {
                        if (front.Owner != null) continue;
                        branch.Fronts.Remove(col);
                    }
                    if (!branch.Cleared(col)) branch.Beyond.Add(col);
                }
                while (branch.Beyond.Remove(branch.Done + 1)) branch.Done++;
                if (previousCount == branch.Completed) return;
                ClearTaskPool();
                StationLog($"landing-open level={level} offset={r.Offset} completed={branch.Completed}");
            }
            bool Entry(int level)
            {
                if (level < Interval || level > SideLimit || level % Interval != 0) return false;
                Route branch = Routes[level / Interval * 2 - (side < 0 ? 1 : 0)];
                return (branch.Cleared(d) && branch.Cleared(d - 1)) ||
                    (RopeRowReady(r.Offset, level - 1) && RopeRowReady(r.Offset, level - 2));
            }
            r.Reachable = Entry(r.Level) || Entry(r.BypassEnd > 0 ? r.BypassEnd : r.Level + Interval) ||
                (!r.ShortShaft && r.BypassEnd == 0 && Entry(r.Level - Interval));
            if (r.ShortShaft)
                for (int level = r.Level + 2 * Interval; !r.Reachable && level <= r.LinkEnd; level += Interval)
                    r.Reachable = Entry(level);
        }
    }
}
