#if VEEJA_DEV
using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace VeejaRobotAssistant.Common.Navigation;

internal sealed partial class GardenNavigator
{
    // Read the current flood map without modifying the cached path or running another search.
    internal string Diagnose(NPC npc, Vector2 target)
    {
        Point tile = target.ToTileCoordinates();
        int open = 0, visible = 0, connected = 0, usable = 0;
        Point? nearest = null;
        float distance = float.MaxValue;
        for (int x = tile.X - 2; x <= tile.X + 3; x++)
        for (int y = tile.Y - 2; y <= tile.Y + 3; y++)
        {
            Point cell = new(x, y);
            Vector2 pos = Center(cell);
            if (!WorldGen.InWorld(x, y, 2) || Math.Abs(pos.X - target.X) > 24 ||
                Math.Abs(pos.Y - target.Y) > 24 || Collision.SolidCollision(
                    pos - new Vector2(npc.width, npc.height) * .5f, npc.width, npc.height)) continue;
            open++;
            bool sight = InReach(pos, target);
            if (sight) visible++;
            if (!reachable.Contains(cell)) continue;
            connected++;
            if (sight) usable++;
        }
        foreach (Point cell in reachable)
        {
            float d = Vector2.DistanceSquared(Center(cell), target);
            if (d >= distance) continue;
            nearest = cell;
            distance = d;
        }
        string reason = reachable.Count == 0 ? (visited.Count > 0 ? "start-blocked" :
            Connect(npc, out _) ? "map-limit" : "start-disconnected") :
            open == 0 ? "no-body-space" : visible == 0 ? "line-blocked" :
            usable == 0 ? "disconnected" : "route-step-failed";
        return $"target={tile} reason={reason} reachable={reachable.Count} nearest={nearest} " +
            $"open={open} visible={visible} connected={connected} usable={usable} " +
            $"nearTarget={Terrain(tile)} nearRobot={Terrain(npc.Center.ToTileCoordinates())}";
    }

    // 5x5, top to bottom. Mark the center implicitly at row 3, column 3.
    private static string Terrain(Point p)
    {
        Span<char> grid = stackalloc char[29];
        int i = 0;
        for (int y = p.Y - 2; y <= p.Y + 2; y++)
        {
            if (i != 0) grid[i++] = '/';
            for (int x = p.X - 2; x <= p.X + 2; x++)
                grid[i++] = !WorldGen.InWorld(x, y, 2) ? '?' :
                    Collision.SolidCollision(new Vector2(x * 16, y * 16), 16, 16) ? '#' : '.';
        }
        return new string(grid);
    }
}
#endif
