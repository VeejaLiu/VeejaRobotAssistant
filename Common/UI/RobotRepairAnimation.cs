using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace VeejaRobotAssistant.Common.UI;

internal static class RobotRepairAnimation
{
    private static readonly Rectangle PixelSource = new(0, 0, 1, 1);

    internal static void Draw(SpriteBatch batch, Vector2 center, string status, int tick)
    {
        Utils.DrawBorderString(batch, status, center - new Vector2(0, 50),
            Color.LightCyan, .65f, .5f, .5f);

        // Swing a pixel wrench about its grip, then blink a spark at the point of contact.
        int beat = tick % 36;
        float lift = beat < 6 ? 0f : beat < 28 ? (beat - 6) / 22f : (36 - beat) / 8f;
        float angle = MathHelper.Lerp(2.55f, 4.15f, MathHelper.SmoothStep(0, 1, lift));
        Vector2 grip = center + new Vector2(23, -16);
        Vector2 axis = angle.ToRotationVector2();
        Vector2 normal = new(-axis.Y, axis.X);
        Texture2D pixel = TextureAssets.MagicPixel.Value;
        void Part(int x, int y, int width, int height, Color color) =>
            batch.Draw(pixel, grip + x * axis + y * normal, PixelSource, color, angle, Vector2.Zero,
                new Vector2(width, height), SpriteEffects.None, 0);

        Color outline = new(31, 38, 67);
        Color steel = new(174, 210, 237);
        Part(-3, -3, 19, 6, outline);
        Part(12, -6, 9, 12, outline);
        Part(21, -6, 3, 4, outline);
        Part(21, 2, 3, 4, outline);
        Part(-2, -2, 15, 4, steel);
        Part(0, -1, 9, 2, Color.Coral);
        Part(13, -5, 5, 10, steel);
        Part(18, -5, 5, 3, Color.White);
        Part(18, 2, 5, 3, steel);
        if (beat < 6)
        {
            int radius = 6 - beat;
            Part(24 - radius, -1, radius * 2, 2, Color.Gold);
            Part(23, -radius, 2, radius * 2, Color.LightYellow);
        }
    }
}
