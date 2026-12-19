using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using VeejaRobotAssistant.Common.Navigation;

internal static class FlightChecks
{
    public static void Run()
    {
        var robot = new NPC { width = 28, height = 30, Center = new Vector2(300 * 16, 199 * 16) };
        var map = new GardenNavigator();
        void Block(int x, int y)
        {
            Tile t = Main.tile[x, y];
            t.HasTile = true;
            t.TileType = TileID.Stone;
        }
        void Travel(int x, int y)
        {
            Vector2 target = new(x * 16 + 8, y * 16 - 8);
            for (int frame = 0; frame < 1200; frame++)
            {
                if (GardenNavigator.InReach(robot.Center, target)) return;
                if (frame % 45 == 0) map.Map(robot, new Point(320, 200), 35, 30);
                if (!map.FlyTo(robot, target, 1.25f))
                {
                    map.Map(robot, new Point(320, 200), 35, 30);
                    if (!map.FlyTo(robot, target, 1.25f))
                        throw new Exception($"No route at frame {frame} from {robot.Center} to {target}");
                }
                robot.position += robot.velocity;
                if (Collision.SolidCollision(robot.position, 28, 30)) throw new Exception("Flight clipped terrain");
            }
            throw new Exception($"Unreachable open site {target} from {robot.Center}");
        }
        for (int x = 285; x <= 355; x++)
        for (int y = 200 - Math.Clamp(x - 315, 0, 12); y <= 205; y++)
            Block(x, y);
        Travel(310, 200);
        Travel(332, 188);
        Vector2 downhill = map.PatrolTarget(302 * 16, new Point(320, 200), 35, 30, false);
        if (downhill.Y != 198 * 16) throw new Exception("Patrol stayed at hilltop height");
        Travel(302, 200);
        for (int x = 306; x <= 314; x++)
        {
            Block(x, 193);
            for (int y = 194; y < 200; y++)
                if (x == 306 || x == 314) Block(x, y);
        }
        map.Map(robot, new Point(320, 200), 35, 30);
        if (map.TryStand(new Vector2(310 * 16 + 8, 200 * 16 - 8), out _))
            throw new Exception("Closed room reachable");
        Player enclosed = Main.player[0];
        enclosed.active = true;
        enclosed.dead = false;
        enclosed.velocity = Vector2.Zero;
        enclosed.Center = new Vector2(310 * 16, 198 * 16);
        if (map.TryGreeting(robot, new Point(320, 200), 35, 30, out _))
            throw new Exception("Patrol followed player into closed room");
        enclosed.active = false;
        string report = map.Diagnose(robot, new Vector2(310 * 16 + 8, 200 * 16 - 8));
        if (!report.Contains("reason=disconnected") || !report.Contains("nearTarget="))
            throw new Exception(report);
        Console.WriteLine("checked closed room " + report);
        if (!map.Diagnose(robot, new Vector2(310 * 16 + 8, 203 * 16)).Contains("reason=no-body-space"))
            throw new Exception("Solid target diagnostic");
        Travel(332, 188);
        Console.WriteLine("checked flat ground, ascent, descent, closed room and roof detour");
    }
}
