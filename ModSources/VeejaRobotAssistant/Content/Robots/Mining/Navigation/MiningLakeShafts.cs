using System;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;

namespace VeejaRobotAssistant.Content.Robots.Mining;

public sealed partial class MiningStation
{
    // Fixed shafts span the mine. Local links expose only their actual rows.
    private bool ShaftAt(int x, int depth) => x == 0 || (Math.Abs(x) <= Reach &&
        (x % RopeSpacing == 0 || ((x & 1) == 0 && (SegmentAt(x, depth - 1) != null ||
            (Routes[0].Detour is LakeBypass path && path.Top == depth && path.Offset == x)))));

    private bool AddShortShaft(int offset, int top, int end = 0, int target = 0)
    {
        if (end == 0) end = top + Interval;
        if (offset < -Reach || offset > Reach || (offset & 1) != 0 || offset % RopeSpacing == 0 ||
            top < Interval || top > Depth - Interval || top % Interval != 0 ||
            end < top + Interval || end > Depth) return false;
        // A continuation starts below the landing already owned by the upper link.
        bool shared = linkRows.TryGetValue((offset, top - 1), out var above) && above.LinkEnd == top;
        int start = shared ? top : top - TunnelHeight;
        for (int row = start; row < end; row++)
            if (linkRows.ContainsKey((offset, row))) return false;
        // Suspended detours do not yet have a registered rope segment.
        foreach (var path in bypasses)
            if (path.Offset == offset && top <= path.Bottom && end >= path.Top) return false;
        Route link = new(top, 0, offset) { LinkEnd = end, LinkTarget = target, SharedLanding = shared };
        for (int row = start; row < end; row++)
            linkRows.Add((offset, row), link);
        ropeSegments.Add((offset, top), link);
        Routes.Add(link);
        return true;
    }

    // Search only the current bay, once per newly encountered shoreline.
    private void FindLakeGap(Route branch)
    {
        int step = branch.Inward ? -1 : 1;
        int start = branch.Distance;
        int lower = (start - 1) / RopeSpacing * RopeSpacing + 1;
        int upper = Math.Min(Reach, lower + RopeSpacing - 1);
        int first = 0;
        for (int d = start; d >= lower && d <= upper; d += step)
        {
            int x = Mouth.X + (branch.Side < 0 ? -d : ShaftWidth - 1 + d);
            bool lake = false;
            for (int i = 1; i <= TunnelHeight && !lake; i++)
                lake = LakeAtCut(new Point(x, Mouth.Y + branch.Level - i)) != null;
            if (!lake)
            {
                if (first == 0) first = d;
                continue;
            }
            if (first == 0) continue;
            int last = d - step;
            if (Math.Abs(last - first) + 1 >= ShaftWidth + 2)
                branch.LakeGaps.Add((Math.Min(first, last), Math.Max(first, last)));
            first = 0;
        }
    }

    private IEnumerable<Route?> PlanLakeShafts(bool review = false)
    {
        // A normal pass adds one link. At idle, check all outstanding entrances
        // before sending the last available worker back to the station.
        int count = Routes.Count;
        for (int i = 1; i < count; i++)
        {
            if (i % 8 == 0) yield return null;
            Route branch = Routes[i];
            if (branch.Auxiliary || branch.Level > SideLimit || branch.Completed >= Reach) continue;
            if (review && branch.Fronts != null)
            {
                // A protected object can isolate dry ground even without a second lake.
                // Only bridge runs closed at both ends (the mine edge also closes a run).
                int first = 0;
                for (int d = branch.Done + 1; d <= Reach + 1; d++)
                {
                    bool stop = BlockedCut(branch, d);
                    if (first != 0 && (stop || d > Reach || branch.Cleared(d)))
                    {
                        if ((stop || d > Reach) && d - first >= ShaftWidth + 2)
                            branch.LakeGaps.Add((first, d - 1));
                        first = 0;
                    }
                    if (stop) first = d + 1;
                }
            }
            if (branch.LakeGaps.Count == 0) continue;
            foreach (var gap in branch.LakeGaps.ToArray())
            {
                if (!TryConnectGap(branch, gap.First, gap.Last)) continue;
                branch.LakeGaps.Remove(gap);
                if (!review) yield break;
            }
        }
    }

    // An unclaimed task that has aged past the dispatch bonus grace period
    // must not keep a whole bank waiting if pathfinding cannot reach its face.
    private bool PendingLink(Route link) =>
        link.ShortShaft && link.Obstacle == null && link.Done < Limit(link) &&
        (link.Owner != null || link.Reachable &&
            (link.Waiting != SupplyNeed.None || link.PassageRetryAt > tick || tick < link.LavaDeadline ||
                link.PublishedAt < 0 || tick - link.PublishedAt < 600));

    // A reachable work in progress is not yet in the set of completed landings.
    // Only reuse it across a continuous, reachable corridor on the same bank.
    private bool DescentPending(int offset, int top, int end, HashSet<Point> landings)
    {
        for (int direction = -1; direction <= 1; direction += 2)
        for (int distance = ShaftWidth; distance <= Interval; distance += ShaftWidth)
        {
            int x = offset + direction * distance;
            if (x == 0 || !landings.Contains(new(x, top))) break;
            if (SegmentAt(x, top) is Route link && link.Level <= top &&
                SegmentEnd(link) >= end && PendingLink(link)) return true;
        }
        return false;
    }

    // A lake may extend below the plan. Keep the central column closed and
    // choose a reachable dry descent on either bank, with no forced crossing.
    private IEnumerable<Route?> PlanSideDescent(HashSet<Point> landings)
    {
        if (!sideDescent || SideLimit <= ShaftCursor || Routes[0].Detour != null) yield break;
        foreach (int side in new[] { -1, 1 })
        {
            int deepest = ShaftCursor;
            foreach (Point entry in landings)
                if (Math.Sign(entry.X) == side) deepest = Math.Max(deepest, entry.Y);
            int lastLevel = SideLimit / Interval * Interval;
            if (deepest >= lastLevel) continue;
            // One usable descent can already unlock the next level on this bank.
            // A blocked link must never prevent the search for a different shore.
            if (ropeSegments.Values.Any(r => Math.Sign(r.Offset) == side && PendingLink(r) &&
                SegmentEnd(r) / Interval > deepest / Interval &&
                landings.Contains(new(r.Offset, r.Level)))) continue;

            int bestEnd = deepest, bestTop = 0, bestOffset = 0;
            bool adjacent = false;
            // Prefer short approaches. Only extend a partial descent if it
            // actually opens another floor for the next crew.
            int start = deepest / Interval * Interval;
            for (int top = start; top >= Math.Max(Interval, start - 4 * Interval) && (bestEnd < lastLevel || adjacent); top -= Interval)
            for (int d = ShaftWidth; d <= Reach && (bestEnd < lastLevel || adjacent); d += ShaftWidth)
            {
                if (d % 32 == 0) yield return null;
                int offset = side * d;
                if (offset % RopeSpacing == 0 || !landings.Contains(new(offset, top))) continue;
                int end = Math.Min(lastLevel, ShaftEnd(offset));
                int row = top - TunnelHeight;
                for (; row < end; row++)
                {
                    if (SegmentAt(offset, row) != null || !DryCut(offset, row) || !DryCut(offset + 1, row)) break;
                }
                // Side descents are links between levels, not full-depth main shafts.
                end = row / Interval * Interval;
                if (end < top + Interval || end < bestEnd || end / Interval <= deepest / Interval) continue;
                if (bypasses.Any(path => path.Offset == offset && top <= path.Bottom && end >= path.Top)) continue;
                // Prefer a rock divider at equal depth, but keep a narrow escape available.
                bool touches = ShaftAt(offset - ShaftWidth, top) || ShaftAt(offset + ShaftWidth, top);
                if (end == bestEnd && (!adjacent || touches)) continue;
                adjacent = touches;
                bestEnd = end;
                bestTop = top;
                bestOffset = offset;
            }
            if (bestOffset != 0 && AddShortShaft(bestOffset, bestTop, bestEnd, target: -1))
                StationLog($"side-descent offset={bestOffset} top={bestTop} end={bestEnd} main={ShaftCursor}");
        }
    }

    // Only on an idle review. A planned shaft or a cleared stretch on the far
    // side of a blockage is not proof that a miner can enter from the dock.
    private IEnumerable<Route?> PlanMissingLinks(HashSet<Point> landings)
    {
        if (SideLimit < 2 * Interval || !Routes.Any(r => r.Side != 0 && r.Level <= SideLimit && r.Completed < Reach)) yield break;
        int original = Routes.Count;
        for (int i = 1; i < original && Routes.Count - original < 12; i++)
        {
            if (i % 8 == 0) yield return null;
            Route branch = Routes[i];
            if (branch.Auxiliary || branch.Level > SideLimit || branch.Completed >= Reach) continue;
            int first = 0;
            for (int d = branch.Done + 1; d <= Reach + 1; d++)
            {
                bool closed = d > Reach || branch.Cleared(d) ||
                    BlockedCut(branch, d);
                if (!closed)
                {
                    if (first == 0) first = d;
                    continue;
                }
                if (first == 0) continue;
                // This also opens the floor beside a fixed rope shaft with no landing.
                if (d - first >= ShaftWidth && TryConnectGap(branch, first, d - 1, landings)) break;
                first = 0;
            }
        }
    }

    private static bool BlockedCut(Route branch, int distance) =>
        branch.Fronts?.GetValueOrDefault(distance) is { Obstacle: not null } front &&
        front.Waiting == SupplyNeed.None &&
        front.BlockReason is not ("rope-not-secured" or "placement-denied" or "sand-unstable") &&
        front.ProblemKey is not ("NoLightSite" or "ChestBusy" or "NeedPower" or "NeedGoldKey" or "NeedShadowKey");

    private bool NeedsEntrance(Route branch, int distance)
    {
        // PlanSideDescent owns levels below a stopped main shaft. Its existence
        // alone does not make every unfinished stretch on those levels an island.
        if (InMainGap(branch.Level)) return true;
        // The dry edge found by FindLakeGap can be several columns past the blocked face.
        if (branch.Fronts == null) return false;
        for (int d = distance - 1; d > branch.Done; d--)
        {
            if (BlockedCut(branch, d)) return true;
            if (branch.Cleared(d) && branch.Cleared(d - 1)) break;
        }
        return false;
    }

    private bool TryConnectGap(Route branch, int first, int last, HashSet<Point>? landings = null)
    {
        // An unfinished face, a supply wait or a pathfinding timeout is not a barrier.
        if (!NeedsEntrance(branch, first)) return false;
        if (landings != null)
        {
            // WalkLevel records even offsets; the last step to a face can be odd.
            bool Reached(int d) => landings.Contains(new(branch.Side * d, branch.Level));
            bool fromInside = !BlockedCut(branch, first - 1) &&
                (Reached(first - 1) || first > 1 && Reached(first - 2));
            bool fromOutside = !BlockedCut(branch, last + 1) && (Reached(last + 2) || Reached(last + 3));
            if (fromInside || fromOutside) return false;
        }
        // A different route may have reached the island while we waited for an entrance.
        for (int d = first + 1; d <= last; d++)
        {
            int x = branch.Side * d;
            if (branch.Cleared(d) && branch.Cleared(d - 1)) return true;
            if (!ShaftAt(x, branch.Level)) continue;
            if (landings == null) return true;
            if (SegmentAt(x, branch.Level - 1) is { ShortShaft: true, Obstacle: null } existing &&
                (landings.Contains(new(x, existing.Level)) || landings.Contains(new(x, existing.LinkEnd))))
                return false;
        }

        // Even offsets keep the two shaft columns aligned on either side of the main shaft.
        int middle = (first + last + 1) / 2;
        for (int span = Interval; span <= (landings == null ? 1 : 4) * Interval; span += Interval)
        {
            // Reuse a completed vertical line before opening another column.
            int upper = branch.Level - span;
            if (upper >= Interval)
                for (int d = first + 1; d <= last; d++)
                    if (SegmentAt(branch.Side * d, upper - 1) is { ShortShaft: true } above &&
                        above.LinkEnd == upper && above.Done == Limit(above) && TryFrom(upper, d)) return true;
            for (int delta = 0; delta <= last - first; delta++)
            {
                int d = middle + (delta % 2 == 0 ? delta / 2 : -(delta + 1) / 2);
                if ((d & 1) != 0 || d <= first || d > last) continue;
                if (TryFrom(branch.Level - span, d) || TryFrom(branch.Level + span, d)) return true;
            }
        }
        return false;

        bool TryFrom(int level, int d)
        {
            if (level < Interval || level > SideLimit ||
                (landings != null && !landings.Contains(new(branch.Side * d, level)))) return false;
            Route entry = Routes[level / Interval * 2 - (branch.Side < 0 ? 1 : 0)];
            if (!entry.Cleared(d) || !entry.Cleared(d - 1)) return false;
            int offset = branch.Side * d;
            int top = Math.Min(level, branch.Level);
            int end = Math.Max(level, branch.Level);
            if (SegmentAt(offset, top - 1) is { ShortShaft: true } previous &&
                (previous.LinkEnd != top || previous.Done < Limit(previous))) return false;
            for (int row = top - TunnelHeight; row < end; row++)
            for (int col = 0; col < ShaftWidth; col++)
            {
                if (!DryCut(offset + col, row)) return false;
            }
            if (landings != null && level == top && DescentPending(offset, top, end, landings))
                return true;
            if (!AddShortShaft(offset, top, end, branch.Level)) return false;
            StationLog($"{(landings == null ? "lake-shaft" : "access-shaft")} offset={offset} top={top} end={end} entry={level} gap={first}..{last}");
            return true;
        }
    }
}
