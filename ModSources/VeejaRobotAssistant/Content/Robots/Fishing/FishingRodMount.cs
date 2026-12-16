using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace VeejaRobotAssistant.Content.Robots.Fishing;

// Measure each item frame once, including animated and resource-pack rods.
internal sealed class FishingRodMount
{
    private Texture2D? current;
    private readonly Dictionary<Rectangle, (Vector2 Handle, Vector2 Eye)> frames = new();

    internal (Vector2 Handle, Vector2 Eye) Anchors(Texture2D texture, Rectangle frame)
    {
        if (current != texture)
        {
            current = texture;
            frames.Clear();
        }
        if (frames.TryGetValue(frame, out var anchors)) return anchors;
        if (texture.Format == SurfaceFormat.Color)
        {
            var pixels = new Color[frame.Width * frame.Height];
            texture.GetData(0, frame, pixels, 0, pixels.Length);
            return frames[frame] = Measure(pixels, frame.Width, frame.Height);
        }
        return frames[frame] = Fallback(frame.Width, frame.Height);
    }

    private static (Vector2, Vector2) Fallback(int w, int h) =>
        (new Vector2(w * .08f, h * .88f), new Vector2(w * .96f, h * .26f));

    internal static (Vector2, Vector2) Measure(Color[] pixels, int w, int h)
    {
        int left = w, right = -1;
        for (int i = 0; i < pixels.Length; i++)
        {
            if (pixels[i].A < 128) continue;
            left = Math.Min(left, i % w);
            right = Math.Max(right, i % w);
        }
        if (right - left < 4) return Fallback(w, h);
        // Grip slightly in from the butt. Follow the shaft at the right edge,
        // ignoring transparent margins above a curved tip.
        Vector2 Center(int x, bool handle)
        {
            // Take the lowest connected run for the handle, the highest for
            // the line guide. Decorations may leave a transparent gap between runs.
            int step = handle ? -1 : 1;
            for (;; x += step)
            {
                int y = handle ? h - 1 : 0;
                while (y >= 0 && y < h && pixels[y * w + x].A < 128) y += step;
                if (y < 0 || y >= h) continue;
                int start = y;
                while (y >= 0 && y < h && pixels[y * w + x].A >= 128) y += step;
                return new Vector2(x + .5f, (start + y - step + 1) * .5f);
            }
        }
        return (Center(left + (right - left) / 10, true), Center(right - 1, false));
    }
}
