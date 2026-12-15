using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;

namespace VeejaRobotAssistant.Common.Navigation;

// Ground nodes are foot positions. Only a landing is a waypoint: never steer
// back toward a takeoff point while Terraria is simulating the jump.
internal sealed class GroundNavigator
{
    private readonly List<Point> path = new();
    private Vector2 destination;
    private int retry;
    private float lastReach;
    private bool airborne;
    private int travel;

    public int Direction(NPC npc, Vector2 target, float reachX, float reachY, out bool jump)
    {
        jump = false;
        if (npc.velocity.Y != 0)
        {
            airborne = true;
            return travel;
        }
        Point start = new((int)MathF.Round(npc.Center.X / 16), (int)MathF.Round(npc.Bottom.Y / 16));
        if (airborne || lastReach != reachY || Math.Abs(destination.X - target.X) > 4 || Math.Abs(destination.Y - target.Y) > 8)
        {
            path.Clear();
            retry = 0;
            airborne = false;
            destination = target;
            lastReach = reachY;
        }
        while (path.Count > 0 && path[^1] == start) path.RemoveAt(path.Count - 1);
        if (path.Count > 0 && (RobotSearch.Manhattan(start, path[^1]) > 7 ||
            !Stand(path[^1]) || npc.collideX || !Reached(path[0]))) path.Clear();
        if (path.Count == 0)
        {
            if (retry > 0) { retry--; return travel = 0; }
            // Half blocks and slopes may put the actual feet between grid rows.
            if (!Stand(start)) return travel = Math.Sign(target.X - npc.Center.X);
            if (!Plan())
            {
                retry = 15;
                return travel = 0;
            }
        }
        if (path.Count == 0) return travel = Math.Sign(target.X - npc.Center.X);
        Point next = path[^1];
        jump = next.Y < start.Y || Math.Abs(next.X - start.X) > 1;
        return travel = Math.Sign(next.X - start.X);

        bool Clear(Point p) => WorldGen.InWorld(p.X, p.Y, 4) &&
            !Collision.SolidCollision(new Vector2(p.X * 16 - npc.width / 2, p.Y * 16 - npc.height), npc.width, npc.height);

        bool Stand(Point p) => Clear(p) &&
            Collision.SolidCollision(new Vector2(p.X * 16 - npc.width / 2, p.Y * 16), npc.width, 2, true);

        bool Reached(Point p) => Math.Abs(p.X * 16 - target.X) <= reachX &&
            Math.Abs(p.Y * 16 - npc.height / 2 - target.Y) <= reachY;

        bool Plan()
        {
            if (Reached(start)) return true;
            // A flat, supported run is already optimal. Keep its individual
            // footholds so a newly dug hole is detected before crossing it.
            int direction = Math.Sign(target.X - start.X * 16);
            if (direction != 0 && Math.Abs(start.Y * 16 - npc.height / 2 - target.Y) <= reachY)
            {
                for (Point p = new(start.X + direction, start.Y); Stand(p); p = new(p.X + direction, p.Y))
                {
                    path.Add(p);
                    if (Reached(p)) { path.Reverse(); return true; }
                    if (path.Count == 768 || (target.X - p.X * 16) * direction < 0) break;
                }
                path.Clear();
            }
            var search = new RobotSearch(start, 768);
            while (search.Next(out Point p, out int cost))
            {
                if (Reached(p))
                {
                    search.Trace(p, path);
                    path.RemoveAt(path.Count - 1);
                    return true;
                }
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Point step = new(p.X + sign, p.Y);
                    if (Stand(step)) { Visit(step, 10); continue; }
                    if (Clear(step))
                    {
                        for (int dy = 1; dy <= 6; dy++)
                        {
                            Point landing = new(step.X, p.Y + dy);
                            if (!Clear(landing)) break;
                            if (Stand(landing)) { Visit(landing, 10 + dy * 5); break; }
                        }
                    }
                    // A -5 launch clears up to two tiles. A gap requires a clear arc.
                    for (int rise = 1; rise <= 2; rise++)
                    {
                        if (!Clear(new Point(p.X, p.Y - rise))) break;
                        Point above = new(step.X, p.Y - rise);
                        if (Stand(above)) { Visit(above, 24 + rise); break; }
                        if (rise == 2 && Clear(above) && Clear(new Point(step.X, p.Y - 1)))
                        {
                            Point across = new(p.X + 2 * sign, p.Y);
                            if (Stand(across) && Clear(new Point(across.X, p.Y - 1)) &&
                                Clear(new Point(across.X, p.Y - 2))) Visit(across, 30);
                        }
                    }
                }

                void Visit(Point next, int weight)
                {
                    int remaining = Math.Max(0, (int)((Math.Abs(next.X * 16 - target.X) - reachX) / 16f));
                    search.Offer(p, next, cost + weight, remaining * 10);
                }
            }
            return false;
        }
    }
}
