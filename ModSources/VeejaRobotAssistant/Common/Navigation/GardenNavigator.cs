using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;

namespace VeejaRobotAssistant.Common.Navigation;

// Flood once for all work sites. A* then routes individual jobs on that same connected component.
internal sealed partial class GardenNavigator
{
    private readonly HashSet<Point> reachable = new();
    private readonly HashSet<Point> visited = new();
    private readonly Queue<Point> frontier = new();
    private readonly List<Point> path = new();
    private Point destination;

    private static Vector2 Center(Point p) => new(p.X * 16, p.Y * 16);
    private static bool Clear(NPC npc, Vector2 to) =>
        FlightNavigator.Clear(npc.Center, to, npc.width, npc.height);

    private static bool Connect(NPC npc, out Point cell)
    {
        int x = (int)MathF.Round(npc.Center.X / 16), y = (int)MathF.Round(npc.Center.Y / 16);
        float best = float.MaxValue;
        cell = default;
        for (int i = x - 1; i <= x + 1; i++)
        for (int j = y - 1; j <= y + 1; j++)
        {
            Point p = new(i, j);
            float d = Vector2.DistanceSquared(npc.Center, Center(p));
            if (d >= best || !WorldGen.InWorld(i, j, 2) || !Clear(npc, Center(p))) continue;
            best = d;
            cell = p;
        }
        return best < float.MaxValue;
    }

    public void Map(NPC npc, Point center, int radius, int height)
    {
        reachable.Clear();
        visited.Clear();
        path.Clear();
        if (!Connect(npc, out Point start)) return;
        // Leave space to round the ends of a row and to approach from outside a moved area.
        int left = Math.Min(start.X, center.X - radius) - 5;
        int right = Math.Max(start.X, center.X + radius) + 5;
        int top = Math.Min(start.Y, center.Y - height) - 5;
        int bottom = Math.Max(start.Y, center.Y + height) + 5;
        if ((long)(right - left + 1) * (bottom - top + 1) > 65536) return;
        Visit(start);
        while (frontier.TryDequeue(out Point p))
        {
            Visit(new Point(p.X - 1, p.Y));
            Visit(new Point(p.X + 1, p.Y));
            Visit(new Point(p.X, p.Y - 1));
            Visit(new Point(p.X, p.Y + 1));
        }

        void Visit(Point q)
        {
            if (q.X < left || q.X > right || q.Y < top || q.Y > bottom ||
                !visited.Add(q) || !WorldGen.InWorld(q.X, q.Y, 2)) return;
            // Adjacent 28x30 hitboxes overlap on this 16px grid. Platforms are non-solid.
            if (Collision.SolidCollision(Center(q) - new Vector2(npc.width, npc.height) * .5f,
                npc.width, npc.height)) return;
            reachable.Add(q);
            frontier.Enqueue(q);
        }
    }

    public bool Covers(int x, int y) =>
        reachable.Contains(new Point(x, y)) || reachable.Contains(new Point(x + 1, y)) ||
        reachable.Contains(new Point(x, y + 1)) || reachable.Contains(new Point(x + 1, y + 1));

    public static bool InReach(Vector2 here, Vector2 target) =>
        Math.Abs(here.X - target.X) <= 24 && Math.Abs(here.Y - target.Y) <= 24 &&
        FlightNavigator.Clear(here, target, 2, 2);

    public bool TryStand(Vector2 target, out Point goal)
    {
        int x = (int)MathF.Round(target.X / 16), y = (int)MathF.Round(target.Y / 16);
        float best = float.MaxValue;
        goal = default;
        for (int i = x - 2; i <= x + 2; i++)
        for (int j = y - 2; j <= y + 2; j++)
        {
            Point p = new(i, j);
            float d = Vector2.DistanceSquared(Center(p), target);
            if (d >= best || !reachable.Contains(p) || !InReach(Center(p), target)) continue;
            best = d;
            goal = p;
        }
        return best < float.MaxValue;
    }

    public bool FlyTo(NPC npc, Vector2 target, float speed)
    {
        if (!TryStand(target, out Point goal) || !Step(npc, goal, out Vector2 waypoint))
            return false;
        Vector2 delta = waypoint - npc.Center;
        npc.velocity = delta.LengthSquared() <= speed * speed
            ? delta : Vector2.Normalize(delta) * speed;
        if (System.Math.Abs(delta.X) > .1f)
            npc.direction = npc.spriteDirection = System.Math.Sign(delta.X);
        return true;
    }

    private bool Step(NPC npc, Point goal, out Vector2 waypoint)
    {
        waypoint = Center(goal);
        if (Clear(npc, waypoint)) { path.Clear(); return true; }
        if (path.Count == 0 || destination != goal)
        {
            path.Clear();
            destination = goal;
            if (!Connect(npc, out Point start) || !reachable.Contains(start) ||
                !new RobotSearch(start, reachable.Count).Grid(goal, (_, p) => reachable.Contains(p), path))
                return false;
        }
        // Even a subpixel gap can block a turn at a tight corner. FlyTo lands exactly.
        while (path.Count > 0 && npc.Center == Center(path[^1]))
            path.RemoveAt(path.Count - 1);
        // Shortcuts are valid only when the complete body fits between waypoints.
        for (int i = Math.Max(0, path.Count - 8); i < path.Count; i++)
        {
            Vector2 next = Center(path[i]);
            if (!Clear(npc, next)) continue;
            path.RemoveRange(i + 1, path.Count - i - 1);
            waypoint = next;
            return true;
        }
        path.Clear();
        return false;
    }
}
