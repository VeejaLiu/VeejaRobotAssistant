using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Map;
using Terraria.ModLoader;
using VeejaRobotAssistant.Content.Robots.Combat;
using VeejaRobotAssistant.Content.Robots.Mining;
using VeejaRobotAssistant.Content.Robots.Shared;

namespace VeejaRobotAssistant.Common.UI;

[Autoload(Side = ModSide.Client)]
public sealed class RobotExploration : ModSystem
{
    private const int Radius = 8, Diameter = Radius * 2 + 1;

    private const int SurveySpacing = 4, SurveysPerTick = 16;
    private readonly Dictionary<Miner, (Point End, Point Direction)> paths = new();
    private readonly Queue<Point> pending = new();
    private readonly HashSet<Point> queued = new();

    private void Enqueue(Point point)
    {
        if (WorldGen.InWorld(point.X, point.Y, Radius + 1) && queued.Add(point))
            pending.Enqueue(point);
    }

    // Walk has validated an adjacent step. Never interpolate across a recall.
    internal static void RecordStep(Miner miner, Point from, Point to)
    {
        RobotExploration map = ModContent.GetInstance<RobotExploration>();
        Point direction = to - from;
        if (!map.paths.TryGetValue(miner, out var last) || last.End != from)
        {
            if (last != default) map.Enqueue(last.End);
            map.Enqueue(from);
        }
        else if (last.Direction != direction)
            map.Enqueue(from);

        // Anchor samples to world coordinates so retracing a shaft reuses queued points.
        if ((direction.X == 0 ? to.Y : to.X) % SurveySpacing == 0)
            map.Enqueue(to);
        map.paths[miner] = (to, direction);
    }

    public override void OnWorldUnload()
    {
        paths.Clear();
        pending.Clear();
        queued.Clear();
    }

    public override void PostUpdateEverything()
    {
        foreach (var path in paths.Values) Enqueue(path.End);
        paths.Clear();

        if (Main.gameMenu || !Main.mapEnabled ||
            !Main.mapReady || Main.refreshMap || WorldGen.gen || WorldGen.noMapUpdate) return;

        for (int i = 0; i < SurveysPerTick && pending.TryPeek(out Point next); i++)
        {
            // Retry interrupted rays next tick. Unchanged tiles consume no update slots.
            if (!Survey(next)) break;
            queued.Remove(pending.Dequeue());
        }

        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.ModNPC is not (IStorageRobot or CombatSentinel or MiningTerminal)) continue;
            if ((int)(Main.GameUpdateCount % 5) != npc.whoAmI % 5) continue;
            Point center = npc.Center.ToTileCoordinates();
            if (!WorldGen.InWorld(center.X, center.Y, Radius + 1)) continue;
            // An NPC can be synced before its surrounding tile sections arrive.
            if (Main.netMode == NetmodeID.MultiplayerClient &&
                (!Loaded(center.X - Radius, center.Y - Radius) ||
                 !Loaded(center.X + Radius, center.Y - Radius) ||
                 !Loaded(center.X - Radius, center.Y + Radius) ||
                 !Loaded(center.X + Radius, center.Y + Radius))) continue;
            Survey(center);
        }
    }

    private static bool Loaded(int x, int y) =>
        Main.sectionManager.SectionLoaded(Netplay.GetSectionX(x), Netplay.GetSectionY(y));

    private static bool Opaque(int x, int y)
    {
        Tile t = Main.tile[x, y];
        return t.HasTile && !t.IsActuated && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType];
    }

    private static bool Survey(Point center)
    {
        // Trace the perimeter, revealing the surface of the first wall on each ray.
        Span<bool> seen = stackalloc bool[Diameter * Diameter];
        seen.Clear();
        for (int side = 0; side < 4; side++)
        for (int end = -Radius; end <= Radius; end++)
        {
            int lastX = center.X, lastY = center.Y;
            for (int step = 0; step <= Radius; step++)
            {
                int along = (int)MathF.Round(step * end / (float)Radius);
                int across = side % 2 == 0 ? step : -step;
                int dx = side < 2 ? across : along, dy = side < 2 ? along : across;
                int dist = dx * dx + dy * dy;
                if (dist > Radius * Radius) break;
                int x = center.X + dx, y = center.Y + dy;
                if (x != lastX && y != lastY && Opaque(x, lastY) && Opaque(lastX, y)) break;
                int index = (dy + Radius) * Diameter + dx + Radius;
                if (!seen[index])
                {
                    seen[index] = true;
                    // Leave space for normal player updates. UpdateLighting keeps
                    // brighter discoveries and updates the tile type after digging.
                    if (MapHelper.numUpdateTile >= MapHelper.maxUpdateTile * 3 / 4) return false;
                    if (Main.Map.UpdateLighting(x, y, (byte)(235 - dist * 2)))
                    {
                        int slot = MapHelper.numUpdateTile++;
                        MapHelper.updateTileX[slot] = (short)x;
                        MapHelper.updateTileY[slot] = (short)y;
                    }
                }
                if (Opaque(x, y)) break;
                lastX = x;
                lastY = y;
            }
        }
        return true;
    }
}
