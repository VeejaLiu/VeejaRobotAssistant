using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;

namespace VeejaRobotAssistant.Common.Navigation;

// Per-robot cache. Nodes are body centers on tile boundaries so a 32px chassis
// can use an exactly two-tile-wide shaft.
internal sealed class FlightNavigator
{
    private readonly List<Point> path = new();
    private Vector2 destination;
    private int retry, age;
    public bool Detouring => path.Count > 0;

    private static Vector2 Center(Point p) => new(p.X * 16, p.Y * 16);

    // Sweep the full hitbox. Each small swept rectangle includes both endpoints.
    internal static bool Clear(Vector2 a, Vector2 b, int width, int height)
    {
        Vector2 delta = b - a;
        int steps = delta.X == 0 || delta.Y == 0 ? 1 : Math.Max(1, (int)MathF.Ceiling(delta.Length() / 6f));
        Vector2 half = new(width * .5f, height * .5f);
        Vector2 from = a;
        for (int i = 1; i <= steps; i++)
        {
            Vector2 to = i == steps ? b : a + delta * (i / (float)steps);
            if (Collision.SolidCollision(Vector2.Min(from, to) - half,
                width + (int)MathF.Ceiling(Math.Abs(to.X - from.X)),
                height + (int)MathF.Ceiling(Math.Abs(to.Y - from.Y)))) return false;
            from = to;
        }
        return true;
    }

    public bool TryStep(NPC npc, Vector2 goal, out Vector2 waypoint)
    {
        Vector2 here = npc.Center;
        waypoint = goal;
        bool Free(Vector2 a, Vector2 b) => Clear(a, b, npc.width, npc.height);
        if (Free(here, goal))
        {
            path.Clear();
            retry = 0;
            return true;
        }
        // A moving player must not bypass the cooldown on failed searches.
        // The direct sweep above still detects an opened passage immediately.
        if (++age > 45 || npc.collideX || npc.collideY ||
            Vector2.DistanceSquared(destination, goal) > 24 * 24) path.Clear();
        if (path.Count > 0 && Follow(here, npc.width, npc.height, out waypoint)) return true;
        if (retry > 0) { retry--; return false; }

        path.Clear();
        age = 0;
        destination = goal;
        retry = 12;
        if (!Connect(here, out Point start) || !Connect(goal, out Point end)) return false;
        var search = new RobotSearch(start, 2048);
        while (search.Next(out Point p, out int cost))
        {
            if (p == end)
            {
                search.Trace(p, path);
                retry = 0;
                return Follow(here, npc.width, npc.height, out waypoint);
            }
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                Point q = new(p.X + dx, p.Y + dy);
                int candidate = cost + (dx == 0 || dy == 0 ? 10 : 14);
                if (!search.CanImprove(q, candidate) || !WorldGen.InWorld(q.X, q.Y, 3) ||
                    !Free(Center(p), Center(q))) continue;
                int x = Math.Abs(end.X - q.X), y = Math.Abs(end.Y - q.Y);
                search.Offer(p, q, candidate,
                    10 * Math.Max(x, y) + 4 * Math.Min(x, y));
            }
        }
        return false;

        bool Connect(Vector2 pos, out Point cell)
        {
            int x = (int)MathF.Round(pos.X / 16), y = (int)MathF.Round(pos.Y / 16);
            cell = default;
            float best = float.MaxValue;
            for (int i = x - 1; i <= x + 1; i++)
            for (int j = y - 1; j <= y + 1; j++)
            {
                Point candidate = new(i, j);
                float d = Vector2.DistanceSquared(pos, Center(candidate));
                if (d >= best || !WorldGen.InWorld(i, j, 3) || !Free(pos, Center(candidate))) continue;
                best = d;
                cell = candidate;
            }
            return best < float.MaxValue;
        }
    }

    private bool Follow(Vector2 here, int width, int height, out Vector2 waypoint)
    {
        // Skip corners only when the whole body fits along the shortcut.
        for (int i = 0; i < path.Count; i++)
        {
            Vector2 next = Center(path[i]);
            if (!Clear(here, next, width, height)) continue;
            if (Vector2.DistanceSquared(here, next) < .01f) break;
            path.RemoveRange(i + 1, path.Count - i - 1);
            waypoint = next;
            return true;
        }
        path.Clear();
        waypoint = destination;
        return false;
    }
}
