using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using VeejaRobotAssistant.Common.Navigation;

namespace VeejaRobotAssistant.Content.Robots.Mining;

public sealed partial class MiningStation
{
    // Coordinates are the left edge of a two-tile miner and its floor depth,
    // relative to the mouth. Only intersections and work faces enter the queue.
    private Point PassageCell(Point node) => new(Mouth.X + node.X, Mouth.Y + node.Y - 2);

    private static bool HasClimbingRope(Point cell, int direction)
    {
        Tile rope = Main.tile[cell.X, cell.Y + (direction > 0 ? 1 : 0)];
        return rope.HasTile && !rope.IsActuated && RopeTile(rope.TileType);
    }

    // Keep the trail's stack order and adjacent steps so recall and saves still work.
    // A monotone trail already attains the lower bound. Only search if it detours
    // or a previously visited passage has become blocked.
    private int returnNodes;
    private bool? PlanReturn(Miner miner, Point start, bool blocked)
    {
        Point exit = PassageCell(Point.Zero);
        if (Routes.Count == 0 || (!blocked && miner.Trail.Count <= RobotSearch.Manhattan(start, exit) + 1))
            return false;

        var path = new List<Point>();
        var search = miner.ReturnSearch?.Search ?? new RobotSearch(start, 16384);
        while (true)
        {
            if (returnNodes <= 0)
            {
                miner.ReturnSearch = (search, start, blocked);
                return null;
            }
            returnNodes -= 128;
            bool? found = search.GridSlice(exit, CanReturn, path, 25, 32, 128);
            if (found == null) continue;
            miner.ReturnSearch = null;
            if (!found.Value) return false;
            break;
        }
        if (!blocked)
        {
            int cost = 0;
            Point last = start;
            foreach (Point p in miner.Trail)
            {
                if (p != last) cost += last.X == p.X ? 32 : 25;
                last = p;
            }
            if (search.Cost(exit) >= cost) return false;
        }
        Trace(miner, $"return-path from={start} old={miner.Trail.Count} new={path.Count} blocked={blocked}");
        miner.Trail.Clear();
        foreach (Point p in path) miner.Trail.Push(p);
        return true;

        bool CanReturn(Point from, Point to)
        {
            int x = to.X - Mouth.X, depth = to.Y - exit.Y;
            // Resizing trims the active routes but retains excavated stretches in progress.
            bool historical = depth > Math.Max(Routes[0].Done, SideLimit) || Math.Abs(x) > Reach;
            if (Math.Abs(x) > 500 || depth < 0 || depth > Math.Max(SideLimit, Math.Max(Routes[0].Done, progress.GetValueOrDefault((0, 0)))) ||
                !WorldGen.InWorld(to.X, to.Y, 4) || !ClearForMiner(to.X, to.Y)) return false;
            if (x == 0 && (InMainGap(depth) || Repairing && depth > MainStandDepth ||
                (!historical && depth > Routes[0].Done))) return false;
            if (to.X == from.X)
                return x == 0 || ((historical ? (x & 1) == 0 : ShaftAt(x, depth)) && depth >= Interval &&
                    HasClimbingRope(to, to.Y - from.Y));
            if (depth < Interval || depth % Interval != 0) return false;
            Point edge = new(to.X < from.X ? to.X : to.X + 1, to.Y + 1);
            if (historical)
            {
                int offset = edge.X - Mouth.X;
                int distance = offset < 0 ? -offset : offset - ShaftWidth + 1;
                var key = (depth, Math.Sign(offset));
                if (distance > progress.GetValueOrDefault(key) &&
                    !(stretches.TryGetValue(key, out var extra) && extra.Contains(distance))) return false;
                return x == 0 || Ground(to) || Ladder(to);
            }
            return OpenLane(edge) && (x == 0 || Ground(to) || Ladder(to) || CrossesRopeShaft(to));
        }
    }

    private IEnumerable<Route?> FindTransfer(Miner miner, HashSet<Route> jobs, Func<Route, Point, int, bool, bool> canStart,
        HashSet<Point>? landings = null)
    {
        if (jobs.Count == 0 && landings == null) yield break;
        if (!miner.Trail.TryPeek(out Point start)) start = PassageCell(Point.Zero);
        Point origin = new(start.X - Mouth.X, start.Y + 2 - Mouth.Y);
        if (Math.Abs(origin.X) > Reach || origin.Y < 0 || origin.Y > Depth) yield break;
        // Work faces have no fixed destination. Use the shared search with a zero heuristic.
        var search = new RobotSearch(origin, 16384);
        Point? finalApproach = null;
        int best = int.MaxValue, distance = 0;
        bool inward = false;
        int verticalStep = 0;
        Point finish = origin;
        Route? selected = null;
        int revision = networkRevision;
        int mainDepth = MainStandDepth;
        int travelDepth = Math.Max(mainDepth, SideLimit);

        int travel = 0, visited = 0;
        Point selectedFace = default;
        int selectedDirection = 0;
        // Bonuses can make a slightly farther job cheaper. Stop only when even the
        // oldest published job cannot improve the current choice.
        bool CanImprove(int cost) => cost - maxBonus < best;
        void Visit(Point from, Point to, int cost)
        {
            if (CanImprove(cost)) search.Offer(from, to, cost);
        }

        bool Passage(Point cell, ref int delay)
        {
            if (!WorldGen.InWorld(cell.X, cell.Y, 4)) return false;
            if (ClearForMiner(cell.X, cell.Y)) return true;
            if (miner.SeekOtherWork || !ClearForMiner(cell.X, cell.Y, allowFallen: true)) return false;
            // An existing tunnel with loose sand is repairable. Prefer a clear shortcut.
            delay += 4 * 25;
            return true;
        }

        void Consider(Route route, Point face, int dir, Point stand, int arrival, int cursor,
            int vertical = 0, Point? parent = null)
        {
            if (!jobs.Contains(route)) return;
            if (route.Side != 0) route = route.FrontAt(cursor, tick);
            if (route.Owner != null || route.Obstacle != null || tick < route.PassageRetryAt) return;
            if (route.PublishedAt < 0) route.PublishedAt = tick;
            int crossing = origin.X != 0 && stand.X != 0 && Math.Sign(origin.X) != Math.Sign(stand.X) ? 12 * 25 : 0;
            int score = arrival + crossing - TaskBonus(route);
            if (score >= best || !canStart(route, face, dir, vertical < 0)) return;
            selected = route;
            selectedFace = face;
            selectedDirection = dir;
            best = score;
            travel = arrival;
            finish = stand;
            finalApproach = parent;
            distance = cursor;
            verticalStep = vertical;
            inward = route.Side != 0 && dir != route.Side;
        }

        while (search.Next(out Point node, out int cost) && CanImprove(cost))
        {
            // Preserve the queue and costs between frames. Never claim a partial result.
            if (++visited % 4 == 0)
            {
                yield return null;
                if (networkRevision != revision) yield break;
            }
            int x = node.X, y = node.Y;
            Route main = Routes[0];
            LakeBypass? detour = main.Detour;
            if (jobs.Contains(main) && x == (detour?.Offset ?? 0) && y == (detour?.Top ?? mainDepth))
            {
                int extra = detour == null ? 0 : (detour.Stand.Y - detour.Top) * 32 +
                    Math.Abs(detour.Stand.X - detour.Offset) * 25;
                Consider(main, Face(main), main.Direction, node, cost + extra, 0);
            }
            bool sideShaft = Automation.Rope && x != 0 && ShaftAt(x, y);
            if (sideShaft && y >= Interval && y <= SideLimit)
            {
                // Finish the landing before offering a vertical step.
                if (!RopeRowReady(x, y - 2)) Offer(y - 2, 0);
                else if (!RopeRowReady(x, y - 1)) Offer(y - 1, 0);
                else
                {
                    Offer(y, 1);
                    Offer(y - 3, -1);
                }
            }
            if (x == 0 || sideShaft)
            {
                Climb(-1);
                Climb(1);
            }
            if (y >= Interval && y <= travelDepth && y % Interval == 0)
            {
                landings?.Add(node);
                // At a side shaft prefer the outer tail on equal cost.
                int outward = x < 0 ? -1 : 1;
                WalkLevel(outward);
                WalkLevel(-outward);
            }

            void Offer(int row, int step)
            {
                if (row >= SideLimit || SegmentAt(x, row) is not Route segment || row >= SegmentEnd(segment) || RopeRowReady(x, row)) return;
                Consider(segment, new(Mouth.X + x, Mouth.Y + row), 0, node, cost, row, step);
            }

            void Climb(int sign)
            {
                int depth = y;
                int delay = 0;
                if (sideShaft && (y < Interval || y > travelDepth ||
                    !RopeRowReady(x, y - 2) || !RopeRowReady(x, y - 1))) return;
                do
                {
                    depth += sign;
                    if (depth < (sideShaft ? Interval : 0) || depth > travelDepth) return;
                    if (!sideShaft && (depth > mainDepth || InMainGap(depth))) return;
                    Point cell = PassageCell(new(x, depth));
                    if (sideShaft && !RopeRowReady(x, depth - (sign > 0 ? 1 : 2)))
                    {
                        // Stop immediately beside a break, never cross it to reach a job.
                        if (depth - sign != y)
                            Visit(node, new(x, depth - sign), cost + delay + Math.Abs(depth - sign - y) * 32);
                        return;
                    }
                    if (!Passage(cell, ref delay)) return;
                } while (depth % Interval != 0 && depth != (sideShaft ? travelDepth : mainDepth));
                Visit(node, new(x, depth), cost + delay + Math.Abs(depth - y) * 32);
            }

            void WalkLevel(int sign)
            {
                int side = x == 0 ? sign : Math.Sign(x);
                Route branch = Routes[y / Interval * 2 - (side < 0 ? 1 : 0)];
                int pos = x;
                int delay = 0;
                do
                {
                    // Moving inward, the two cells already occupied by the miner
                    // are behind its leading edge. Distances start at one.
                    int d = Math.Abs(pos) + (sign == side ? 1 : -ShaftWidth);
                    if (d > Reach || (d <= 0 && y > mainDepth)) return;
                    if (d > 0 && !branch.Cleared(d))
                    {
                        int arrival = cost + delay + Math.Abs(pos - x) * 25;
                        Point face = new(Mouth.X + (side < 0 ? -d : ShaftWidth - 1 + d), Mouth.Y + y - 1);
                        Consider(branch, face, sign, new(pos, y), arrival, d, parent: pos != x ? node : null);
                        return;
                    }
                    pos += sign;
                    if (pos == 0 && InMainGap(y)) return;
                    Point cell = PassageCell(new(pos, y));
                    if (!Passage(cell, ref delay)) return;
                    if ((pos & 1) == 0) landings?.Add(new(pos, y));
                } while (pos != 0 && (!Automation.Rope || !ShaftAt(pos, y)));
                Visit(node, new(pos, y), cost + delay + Math.Abs(pos - x) * 25);
            }
        }
        if (selected == null) yield break;
        // Another crew may have advanced, closed a landing or claimed the face.
        if (selected.Owner != null || selected.Obstacle != null || selected.Level > SideLimit ||
            (selected.Side != 0 && (selected.Cleared(distance) ||
                Routes[selected.Level / Interval * 2 - (selected.Side < 0 ? 1 : 0)].Fronts?.GetValueOrDefault(distance) != selected)) ||
            (selected.Auxiliary && (!Automation.Rope || !selected.Reachable || RopeRowReady(selected.Offset, distance))) ||
            (selected == Routes[0] && (Face(selected) != selectedFace || mainDepth != MainStandDepth)) ||
            !canStart(selected, selectedFace, selectedDirection, verticalStep < 0)) yield break;
        var path = new Stack<Point>();
        var climbs = Logging ? new Stack<int>() : null;
        for (Point p = finish; p != origin;)
        {
            Point parent = finalApproach ?? search.Parent(p);
            finalApproach = null;
            if (climbs != null && parent.Y != p.Y && (!climbs.TryPeek(out int last) || last != p.X))
                climbs.Push(p.X);
            while (p != parent)
            {
                path.Push(PassageCell(p));
                p.X += Math.Sign(parent.X - p.X);
                p.Y += Math.Sign(parent.Y - p.Y);
            }
        }
        selected.Cursor = distance;
        selected.Inward = inward;
        if (selected.Auxiliary)
        {
            selected.StandDepth = finish.Y;
            selected.VerticalStep = verticalStep;
            Trace(miner, $"rope-segment offset={selected.Offset} level={selected.Level} stand={finish.Y} row={distance} step={verticalStep}");
        }
        if (climbs != null)
            Trace(miner, $"transfer-plan from={origin} to={finish} steps={path.Count} shafts=[{string.Join(",", climbs)}] level={selected.Level} side={selected.Side} distance={distance} inward={inward} task={TaskKind(selected)} travel={travel} score={best} age={tick - selected.PublishedAt}");
        path.Push(start);
        miner.Transfer = new Queue<Point>(path);
        if (selected.Detour is LakeBypass active)
            for (int row = active.Top + 1; row <= active.Stand.Y; row++)
                miner.Transfer.Enqueue(PassageCell(new(active.Offset, row)));
        yield return selected;
    }
}
