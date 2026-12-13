using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;

namespace VeejaRobotAssistant.Content.Mining;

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

    private Route? FindTransfer(Miner miner, HashSet<Route> jobs, Func<Route, Point, int, bool, bool> canStart,
        bool shaftsOnly = false)
    {
        if (jobs.Count == 0 || !Automation.Rope || Repairing || Reach < RopeSpacing) return null;
        if (!miner.Trail.TryPeek(out Point start))
        {
            if (!shaftsOnly && !jobs.Any(r => r.AltarStops.Count > 0)) return null;
            start = PassageCell(Point.Zero);
        }
        Point origin = new(start.X - Mouth.X, start.Y + 2 - Mouth.Y);
        var frontier = new PriorityQueue<Point, int>();
        var costs = new Dictionary<Point, int> { [origin] = 0 };
        var previous = new Dictionary<Point, Point>();
        frontier.Enqueue(origin, 0);
        int best = int.MaxValue, distance = 0;
        bool inward = false;
        int verticalStep = 0;
        Point finish = origin;
        Route? selected = null;

        void Visit(Point from, Point to, int cost)
        {
            if (cost >= best || (costs.TryGetValue(to, out int old) && old <= cost)) return;
            previous[to] = from;
            costs[to] = cost;
            frontier.Enqueue(to, cost);
        }

        while (frontier.TryDequeue(out Point node, out int cost) && cost < best)
        {
            if (cost != costs[node]) continue;
            int x = node.X, y = node.Y;
            if (x == 0 && jobs.Contains(Routes[0]) && y == Routes[0].Done)
            {
                selected = Routes[0];
                finish = node;
                best = cost;
                break;
            }
            bool sideShaft = x != 0 && x % RopeSpacing == 0 && Math.Abs(x) <= Reach;
            if (sideShaft && shaftsOnly && y >= Interval && y <= ShaftCursor)
            {
                // Replace missing rope in the two cells the miner stands in first.
                if (Offer(y - 2, 0) || Offer(y - 1, 0) || Offer(y, 1) || Offer(y - 3, -1)) break;
            }
            if (x == 0 || sideShaft)
            {
                Climb(-1);
                Climb(1);
            }
            if (y >= Interval && y <= ShaftCursor && y % Interval == 0)
            {
                // At a side shaft prefer the outer tail on equal cost.
                int outward = x < 0 ? -1 : 1;
                WalkLevel(outward);
                WalkLevel(-outward);
            }

            bool Offer(int row, int step)
            {
                if (row >= ShaftCursor || SegmentAt(x, row) is not Route segment ||
                    !jobs.Contains(segment) || RopeRowReady(x, row) ||
                    !canStart(segment, new(Mouth.X + x, Mouth.Y + row), 0, step < 0)) return false;
                selected = segment;
                finish = node;
                distance = row;
                verticalStep = step;
                return true;
            }

            void Climb(int sign)
            {
                int depth = y;
                if (sideShaft && (y < Interval || y > ShaftCursor ||
                    !RopeRowReady(x, y - 2) || !RopeRowReady(x, y - 1))) return;
                do
                {
                    depth += sign;
                    if (depth < (sideShaft ? Interval : 0) || depth > ShaftCursor) return;
                    Point cell = PassageCell(new(x, depth));
                    if (sideShaft && !RopeRowReady(x, depth - (sign > 0 ? 1 : 2)))
                    {
                        // Stop immediately beside a break, never cross it to reach a job.
                        if (shaftsOnly && depth - sign != y)
                            Visit(node, new(x, depth - sign), cost + Math.Abs(depth - sign - y) * 32);
                        return;
                    }
                    if (!WorldGen.InWorld(cell.X, cell.Y, 4) || !ClearForMiner(cell.X, cell.Y)) return;
                } while (depth % Interval != 0 && depth != ShaftCursor);
                Visit(node, new(x, depth), cost + Math.Abs(depth - y) * 32);
            }

            void WalkLevel(int sign)
            {
                int side = x == 0 ? sign : Math.Sign(x);
                Route branch = Routes[y / Interval * 2 - (side < 0 ? 1 : 0)];
                int pos = x;
                do
                {
                    // Moving inward, the two cells already occupied by the miner
                    // are behind its leading edge. Distances start at one.
                    int d = Math.Abs(pos) + (sign == side ? 1 : -ShaftWidth);
                    if (d > Reach) return;
                    if (d > 0 && !branch.Cleared(d))
                    {
                        int arrival = cost + Math.Abs(pos - x) * 25;
                        Point face = new(Mouth.X + (side < 0 ? -d : ShaftWidth - 1 + d), Mouth.Y + y - 1);
                        if (jobs.Contains(branch) && arrival < best && !branch.AltarStops.Contains(d) &&
                            canStart(branch, face, sign, false))
                        {
                            best = arrival;
                            selected = branch;
                            distance = d;
                            inward = sign != side;
                            finish = new(pos, y);
                            if (pos != x) previous[finish] = node;
                        }
                        return;
                    }
                    pos += sign;
                    Point cell = PassageCell(new(pos, y));
                    if (!WorldGen.InWorld(cell.X, cell.Y, 4) || !ClearForMiner(cell.X, cell.Y)) return;
                } while (pos % RopeSpacing != 0);
                Visit(node, new(pos, y), cost + Math.Abs(pos - x) * 25);
            }
        }
        if (selected == null) return null;
        var path = new Stack<Point>();
        var climbs = Logging ? new Stack<int>() : null;
        for (Point p = finish; p != origin;)
        {
            Point parent = previous[p];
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
            Trace(miner, $"transfer-plan from={origin} to={finish} steps={path.Count} shafts=[{string.Join(",", climbs)}] level={selected.Level} side={selected.Side} distance={distance} inward={inward}");
        path.Push(start);
        miner.Transfer = new Queue<Point>(path);
        return selected;
    }
}
