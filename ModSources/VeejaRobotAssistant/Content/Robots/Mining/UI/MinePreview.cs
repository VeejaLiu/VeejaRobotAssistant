using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using VeejaRobotAssistant.Common.UI;
using static VeejaRobotAssistant.Content.Robots.Mining.MiningStation;

namespace VeejaRobotAssistant.Content.Robots.Mining;

internal static class MinePreview
{
    private const int Floors = 3;

    internal static Point Underfoot => (Main.LocalPlayer.Bottom + Vector2.UnitY * 2).ToTileCoordinates();

    internal static void DrawWorld(SpriteBatch batch, MiningStation mine, Layout plan, bool invalid)
    {
        Point origin = plan.Site;
        int depth = Math.Min(plan.Depth, Floors * Interval);
        if (depth > 0) DrawArea(batch, mine, new Rectangle(origin.X, origin.Y, ShaftWidth, depth));
        if (Automation.Rope && depth > Interval)
            for (int d = RopeSpacing; d <= plan.Reach; d += RopeSpacing)
                foreach (int side in new[] { -1, 1 })
                    DrawArea(batch, mine, new Rectangle(origin.X + d * side, origin.Y + Interval, ShaftWidth, depth - Interval));
        if (Automation.Rope && origin == mine.Mouth)
        {
            foreach (Route link in mine.Routes)
                if (link.ShortShaft && link.Level < depth)
                    DrawArea(batch, mine, new Rectangle(origin.X + link.Offset, origin.Y + link.Level,
                        ShaftWidth, Math.Min(link.LinkEnd - link.Level, depth - link.Level)));
        }
        for (int level = Interval; level <= depth; level += Interval)
        {
            int top = origin.Y + level - TunnelHeight;
            DrawArea(batch, mine, new Rectangle(origin.X - plan.Reach, top, plan.Reach, TunnelHeight));
            DrawArea(batch, mine, new Rectangle(origin.X + ShaftWidth, top, plan.Reach, TunnelHeight));
        }

        Vector2 center = origin.ToWorldCoordinates(ShaftWidth * 8, 8) - Main.screenPosition;
        if (invalid)
        {
            var pixel = TextureAssets.MagicPixel.Value;
            int x = (int)center.X, y = (int)center.Y;
            batch.Draw(pixel, new Rectangle(x - 16, y - 8, 32, 16), Color.OrangeRed * .75f);
            for (int d = -6; d <= 6; d++)
            {
                batch.Draw(pixel, new Rectangle(x + d, y + d, 2, 2), Color.White);
                batch.Draw(pixel, new Rectangle(x + d, y - d, 2, 2), Color.White);
            }
        }
        else WorkAreaOverlay.DrawCenter(batch, center);
    }

    private static void DrawArea(SpriteBatch batch, MiningStation mine, Rectangle tiles)
    {
        Vector2 offset = Main.screenPosition;
        Rectangle area = new((int)(tiles.X * 16 - offset.X), (int)(tiles.Y * 16 - offset.Y),
            tiles.Width * 16, tiles.Height * 16);
        if (!WorkAreaOverlay.DrawArea(batch, area)) return;

        // Clip only the tile loop, so the viewport edges never look like tunnel ends.
        var pixel = TextureAssets.MagicPixel.Value;
        int left = Math.Max(tiles.Left, (int)offset.X / 16 - 1);
        int right = Math.Min(tiles.Right, (int)(offset.X + Main.screenWidth) / 16 + 2);
        for (int x = left; x < right; x++)
        for (int y = tiles.Top; y < tiles.Bottom; y++)
        {
            Point p = new(x, y);
            if (!WorldGen.InWorld(x, y, 12)) continue;
            Tile t = Main.tile[x, y];
            if (!MiningStation.NeedsClearing(t)) continue;
            Color fill = mine.CanPreviewDig(p, t) ? new Color(64, 190, 255) * .43f : Color.OrangeRed * .65f;
            batch.Draw(pixel, new Rectangle(area.X + (x - tiles.X) * 16 + 1,
                area.Y + (y - tiles.Y) * 16 + 1, 14, 14), fill);
        }
    }
}
