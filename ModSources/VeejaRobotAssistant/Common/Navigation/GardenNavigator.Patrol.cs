using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Common.Navigation;

internal sealed partial class GardenNavigator
{
    // Meet a stationary player inside the work area. Both the stand and the
    // line back to the player must be clear, even beside a closed room.
    internal bool TryGreeting(NPC npc, Point center, int radius, int height, out Vector2 goal)
    {
        goal = default;
        float best = 12 * 16;
        foreach (Player player in Main.ActivePlayers)
        {
            if (player.dead || player.ghost || player.velocity.LengthSquared() > .25f) continue;
            Vector2 here = player.Center;
            float distance = Vector2.Distance(npc.Center, here);
            if (distance >= best || Math.Abs(here.X - center.X * 16) > (radius + 1) * 16 ||
                Math.Abs(here.Y - center.Y * 16) > (height + 2) * 16) continue;
            float side = npc.Center.X < here.X ? -1 : 1;
            for (int attempt = 0; attempt < 2; attempt++, side = -side)
            {
                Vector2 target = here + new Vector2(side * 36, -4);
                if (Math.Abs(target.X - center.X * 16) > radius * 16 ||
                    !TryStand(target, out Point stand)) continue;
                Vector2 point = Center(stand);
                if (Math.Abs(point.X - here.X) < 24 || Vector2.DistanceSquared(point, here) > 56 * 56 ||
                    !FlightNavigator.Clear(point, here, 2, 2)) continue;
                goal = point;
                best = distance;
                break;
            }
        }
        return best < 12 * 16;
    }

    internal Vector2 PatrolTarget(float targetX, Point center, int radius, int height, bool garden)
    {
        int left = center.X - radius, right = center.X + radius;
        int x = Math.Clamp((int)MathF.Round(targetX / 16), left, right);
        int top = center.Y - height, bottom = center.Y + height;
        // Planter boxes are platforms. Look for the lower row even when a
        // second row covers only part of the farm.
        if (garden)
        {
            for (int y = bottom; y >= top; y--)
            for (int i = Math.Max(left, x - 2); i <= Math.Min(right, x + 2); i++)
            {
                Tile pot = Framing.GetTileSafely(i, y);
                if (!pot.HasTile || pot.IsActuated || pot.TileType is not (TileID.PlanterBox or TileID.ClayPot)) continue;
                Vector2 target = new(x * 16, (y - 2) * 16);
                if (TryStand(target, out Point stand)) return Center(stand);
            }
        }

        // Follow the surface on both sides of a hill. Never carry the altitude
        // of the previous job into an empty column.
        for (int y = top; y <= bottom + 2; y++)
        {
            if (!WorldGen.InWorld(x, y, 2) || !WorldGen.SolidTile(x, y)) continue;
            Vector2 target = new(x * 16, (y - 2) * 16);
            if (TryStand(target, out Point stand)) return Center(stand);
        }
        return new Vector2(x * 16, center.Y * 16);
    }
}
