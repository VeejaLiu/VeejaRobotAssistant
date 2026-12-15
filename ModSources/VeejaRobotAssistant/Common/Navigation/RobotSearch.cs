using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace VeejaRobotAssistant.Common.Navigation;

// One search per plan. A zero heuristic gives Dijkstra for multi-destination dispatch.
// Callers own movement rules, including which edges may be compressed or skipped.
internal sealed class RobotSearch
{
    private readonly Point start;
    private readonly int limit;
    private readonly PriorityQueue<(Point Node, int Cost), (int Estimate, int Remaining, int Order)> open = new();
    private readonly Dictionary<Point, (Point Parent, int Cost)> paths = new();
    private int order;
    public bool Limited { get; private set; }

    public RobotSearch(Point start, int limit)
    {
        this.start = start;
        this.limit = limit;
        paths[start] = (start, 0);
        open.Enqueue((start, 0), (0, 0, order++));
    }

    public static int Manhattan(Point a, Point b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

    public bool Next(out Point node, out int cost)
    {
        while (open.TryDequeue(out var entry, out _))
        {
            if (paths[entry.Node].Cost != entry.Cost) continue;
            (node, cost) = entry;
            return true;
        }
        node = default;
        cost = 0;
        return false;
    }

    public bool CanImprove(Point node, int cost) =>
        !paths.TryGetValue(node, out var record) || cost < record.Cost;

    // Costs are cumulative. Enqueue again when a cheaper way to a known cell is found.
    public void Offer(Point from, Point to, int cost, int remaining = 0)
    {
        if (paths.TryGetValue(to, out var old))
        {
            if (old.Cost <= cost) return;
        }
        else if (paths.Count >= limit)
        {
            Limited = true;
            return;
        }
        paths[to] = (from, cost);
        open.Enqueue((to, cost), (cost + remaining, remaining, order++));
    }

    // Destination first, so the next step is always at the end of the list.
    public void Trace(Point end, List<Point> reverse)
    {
        reverse.Clear();
        for (Point p = end; ; p = paths[p].Parent)
        {
            reverse.Add(p);
            if (p == start) break;
        }
    }

    public int Cost(Point node) => paths[node].Cost;
    public Point Parent(Point node) => paths[node].Parent;

    public bool Grid(Point goal, Func<Point, Point, bool> allowed, List<Point>? reverse,
        int horizontal = 1, int vertical = 1) =>
        GridSlice(goal, allowed, reverse, horizontal, vertical, int.MaxValue) == true;

    // null leaves the frontier intact for the caller's next update.
    public bool? GridSlice(Point goal, Func<Point, Point, bool> allowed, List<Point>? reverse,
        int horizontal, int vertical, int nodes)
    {
        while (nodes-- > 0)
        {
            if (!Next(out Point node, out int cost)) return false;
            if (node == goal)
            {
                if (reverse != null) Trace(node, reverse);
                return true;
            }
            Visit(-1, 0, horizontal);
            Visit(1, 0, horizontal);
            Visit(0, -1, vertical);
            Visit(0, 1, vertical);

            void Visit(int dx, int dy, int weight)
            {
                Point next = new(node.X + dx, node.Y + dy);
                if (!CanImprove(next, cost + weight)) return;
                if (allowed(node, next))
                    Offer(node, next, cost + weight,
                        horizontal * Math.Abs(goal.X - next.X) + vertical * Math.Abs(goal.Y - next.Y));
            }
        }
        return null;
    }
}
