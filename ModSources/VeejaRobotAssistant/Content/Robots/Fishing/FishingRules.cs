using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Robots.Fishing;

// Lightweight estimates for the status panel and cast timer. FishingCheck determines the actual catch.
internal static class FishingRules
{
    internal const float CastLift = 34f;

    // Sweep a small float over the lip of a pier. Platforms allow a cast through them.
    internal static bool ClearCast(Vector2 origin, int x, int y)
    {
        Vector2 target = new(x * 16 + 8, y * 16 + 15 - 16 * Main.tile[x, y].LiquidAmount / 255f);
        int steps = (int)MathF.Ceiling((Vector2.Distance(origin, target) + MathF.PI * CastLift) / 4);
        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps;
            Vector2 point = Vector2.Lerp(origin, target, t);
            point.Y -= CastLift * MathF.Sin(t * MathF.PI);
            if (Collision.SolidCollision(point - new Vector2(3), 6, 6)) return false;
        }
        return true;
    }

    internal readonly record struct Factors(int Rain, int Clouds, int Time, int Moon, int Blood)
    {
        public int Apply(int value) => (int)(value * ((100 + Rain) / 100f * ((100 + Clouds) / 100f)
            * ((100 + Time) / 100f) * ((100 + Moon) / 100f) * ((100 + Blood) / 100f)));
    }

    internal static Factors Current => new(Main.raining ? 20 : 0, Main.cloudBGAlpha > 0 ? 10 : 0,
        Main.dayTime ? Main.time is < 5400 or > 48600 ? 30 : Main.time is > 16200 and < 37800 ? -20 : 0
            : Main.time is > 6480 and < 25920 ? -20 : 0,
        Main.moonPhase switch { 0 => 10, 1 or 7 => 5, 3 or 5 => -5, 4 => -10, _ => 0 },
        Main.bloodMoon ? 10 : 0);

    internal static int Required(float y)
    {
        float scale = Main.maxTilesX / 4200f;
        float atmosphere = (float)((y - (60 + 10 * (scale * scale))) / (Main.worldSurface / 6));
        return (int)(300 * Math.Clamp(atmosphere, .25f, 1));
    }

    internal static int Effective(int power, int size, int required) =>
        size < 75 ? 0 : (int)(power * Math.Min(1f, size / (float)required));

    // Count the contiguous surface and each column directly under it. Stop once even
    // the ocean size threshold is known; never traverse an entire flooded world.
    internal static int Size(int x, int y, int liquid)
    {
        int count = 0;
        for (int sign = -1; sign <= 1; sign += 2)
        for (int i = sign < 0 ? x : x + 1; Wet(i, y, liquid); i += sign)
        {
            for (int j = y; Wet(i, j, liquid); j++)
                if (++count >= 1000) return 1000;
        }
        return liquid == LiquidID.Honey ? count * 3 / 2 : count;
    }

    internal static bool Wet(int x, int y, int liquid)
    {
        if (!WorldGen.InWorld(x, y, 2)) return false;
        Tile t = Main.tile[x, y];
        return t.LiquidAmount > 0 && t.LiquidType == liquid && !WorldGen.SolidTile(x, y);
    }
}
