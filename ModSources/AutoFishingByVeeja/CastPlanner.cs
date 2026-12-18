using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace AutoFishingByVeeja;

internal static class CastPlanner
{
    private const int MaxTicks = 120;
    private const float MaxRange = 880f;

    // Sample from straight down out to either side. Compare time to first water
    // contact, not straight-line distance. A fast nearby shot bounds later trials.
    internal static bool TryAim(Vector2 origin, float speed, bool lava, bool fast, int facing, out Vector2 aim)
    {
        aim = Vector2.Zero;
        if (!float.IsFinite(speed) || speed <= 0f || speed > 100f)
            return false;

        int side = facing < 0 ? -1 : 1;
        if (fast) return Search(origin, speed, lava, side, true, out aim);
        return Search(origin, speed, lava, side, false, out aim) ||
            Search(origin, speed, lava, -side, false, out aim);
    }

    private static bool Search(Vector2 origin, float speed, bool lava, int side, bool fast, out Vector2 aim)
    {
        aim = Vector2.Zero;
        const float preferredReach = 6 * 16f;
        float bestTime = MaxTicks, nearTime = MaxTicks;
        Vector2 fallback = Vector2.Zero;
        for (int i = 0; i < (fast ? 240 : 121); i++)
        {
            int step = fast ? (i + 1) / 2 * (i % 2 == 0 ? -1 : 1) : i;
            float angle = step * MathHelper.TwoPi / 240f;
            float horizontal = step == 120 ? 0f : side * MathF.Sin(angle);
            Vector2 shot = speed * new Vector2(horizontal, MathF.Cos(angle));
            float time = FlightTime(origin, shot, lava, bestTime, out float reach);
            if (time >= bestTime)
                continue;
            if (!fast && reach < preferredReach)
            {
                // Narrow pools may have no longer cast. Keep the fastest short shot in reserve.
                if (time < nearTime)
                {
                    nearTime = time;
                    fallback = shot;
                }
            }
            else
            {
                bestTime = time;
                aim = shot;
            }
        }
        if (aim == Vector2.Zero) aim = fallback;
        return aim != Vector2.Zero;
    }

    // Match vanilla bobber drag, gravity, terminal velocity and line length.
    // Sweep each tick in short segments so fast rods cannot skip a thin ledge.
    private static float FlightTime(Vector2 origin, Vector2 velocity, bool lava, float limit, out float reach)
    {
        reach = 0f;
        Vector2 pos = origin;
        for (int tick = 0; tick < limit; tick++)
        {
            if (velocity.Y == 0f)
                velocity.X *= .95f;
            velocity.X *= .98f;
            velocity.Y = Math.Min(15.9f, velocity.Y + .2f);
            int steps = (int)MathF.Ceiling(velocity.Length() / 4f);
            for (int j = 1; j <= steps; j++)
            {
                Vector2 point = pos + velocity * (j / (float)steps);
                int x = (int)point.X / 16;
                int y = (int)(point.Y + 4) / 16;
                if (!WorldGen.InWorld(x, y, 5) || Vector2.DistanceSquared(origin, point) > MaxRange * MaxRange ||
                    Collision.SolidCollision(point - new Vector2(9), 18, 18))
                    return limit;

                Tile tile = Main.tile[x, y];
                if (tile.LiquidAmount == 0 || point.Y + 4 < (y + 1) * 16 - tile.LiquidAmount * (16f / 255))
                    continue;
                int liquid = tile.LiquidType;
                if (liquid == LiquidID.Shimmer || (liquid == LiquidID.Lava && !lava) ||
                    !LargeEnough(x, y, liquid))
                    return limit;

                reach = MathF.Abs(point.X - origin.X);
                return tick + j / (float)steps;
            }
            pos += velocity;
        }
        return limit;
    }

    // Count contiguous columns down from the surface. Only the minimum
    // fishable volume matters here, so even an ocean is a bounded search.
    private static bool LargeEnough(int x, int y, int liquid)
    {
        bool Wet(int i, int j)
        {
            if (!WorldGen.InWorld(i, j, 2))
                return false;
            Tile tile = Main.tile[i, j];
            return tile.LiquidAmount > 0 && tile.LiquidType == liquid && !WorldGen.SolidTile(i, j);
        }

        int needed = liquid == LiquidID.Honey ? 25 : 75;
        for (int sign = -1; sign <= 1; sign += 2)
        for (int i = sign < 0 ? x : x + 1; Wet(i, y); i += sign)
        for (int j = y; Wet(i, j); j++)
            if (--needed == 0)
                return true;
        return false;
    }
}
