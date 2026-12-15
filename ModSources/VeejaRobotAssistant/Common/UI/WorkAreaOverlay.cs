using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace VeejaRobotAssistant.Common.UI;

internal static class WorkAreaOverlay
{
    // Called inside the world-space sprite batch after tiles have been drawn.
    internal static bool DrawArea(SpriteBatch batch, Rectangle area)
    {
        Rectangle viewport = new(-32, -32, Main.screenWidth + 64, Main.screenHeight + 64);
        if (!area.Intersects(viewport)) return false;
        var pixel = TextureAssets.MagicPixel.Value;
        Color border = new(94, 226, 255, 220);
        batch.Draw(pixel, area, new Color(64, 180, 230, 28));
        batch.Draw(pixel, new Rectangle(area.X, area.Y, area.Width, 2), border);
        batch.Draw(pixel, new Rectangle(area.X, area.Bottom - 2, area.Width, 2), border);
        batch.Draw(pixel, new Rectangle(area.X, area.Y, 2, area.Height), border);
        batch.Draw(pixel, new Rectangle(area.Right - 2, area.Y, 2, area.Height), border);
        return true;
    }

    internal static void DrawCenter(SpriteBatch batch, Vector2 center)
    {
        var pixel = TextureAssets.MagicPixel.Value;
        batch.Draw(pixel, new Rectangle((int)center.X - 7, (int)center.Y, 15, 2), Color.Gold);
        batch.Draw(pixel, new Rectangle((int)center.X, (int)center.Y - 7, 2, 15), Color.Gold);
    }
}
