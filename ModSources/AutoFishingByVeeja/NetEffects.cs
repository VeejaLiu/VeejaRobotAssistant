using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace AutoFishingByVeeja;

// Visual only. The game has already handled the item, so a trail cannot duplicate a catch.
public sealed class NetEffects : ModSystem
{
    private readonly record struct Flight(int Item, Vector2 Origin, ulong Tick);
    private readonly Flight[] flights = new Flight[4];
    private int cursor;

    internal void Start(int type, Vector2 origin)
    {
        Main.instance.LoadItem(type);
        Main.instance.LoadItem(ModContent.ItemType<AutomaticBugNet>());
        flights[cursor++ % flights.Length] = new Flight(type, origin, Main.GameUpdateCount);
    }

    public override void OnWorldUnload() => Array.Clear(flights);

    public override void PostDrawInterface(SpriteBatch batch)
    {
        if (Main.gameMenu || Main.mapFullscreen || Main.hideUI || Main.LocalPlayer.dead) return;
        foreach (var flight in flights)
        {
            ulong age = Main.GameUpdateCount - flight.Tick;
            if (flight.Item == 0 || age >= 22) continue;
            Vector2 target = Main.LocalPlayer.Center;
            var gem = new Color(217, 133, 255, 65);
            if (age < 13)
            {
                float t = age / 13f;
                Vector2 Arc(float p) => Vector2.Lerp(flight.Origin, target, p * p) -
                    Vector2.UnitY * (MathF.Sin(MathHelper.Pi * p) * 24f);
                for (int i = 1; i <= 5; ++i)
                {
                    float p = t - .04f * i;
                    if (p >= 0f) Star(batch, Arc(p), 6 - i, gem * (1 - .14f * i));
                }
                Icon(batch, flight.Item, Arc(t), 23f - t * 12f, 1f);
            }
            if (age >= 9)
            {
                float t = (age - 9) / 13f;
                float glow = MathF.Sin(t * MathHelper.Pi);
                Vector2 top = Main.LocalPlayer.Top - new Vector2(0, 16f + t * 10f);
                Icon(batch, ModContent.ItemType<AutomaticBugNet>(), top, 25 + 9 * glow, glow);
                for (int i = 0; i < 5; ++i)
                {
                    Vector2 offset = (i * MathHelper.TwoPi / 5f + t).ToRotationVector2() * (12 + 13 * t);
                    Star(batch, top + offset, 4f * glow, gem * glow);
                }
            }
        }
    }

    private static Vector2 Screen(Vector2 world) => Vector2.Transform(world - Main.screenPosition,
        Main.GameViewMatrix.TransformationMatrix) / Main.UIScale;

    private static void Icon(SpriteBatch batch, int type, Vector2 world, float size, float opacity)
    {
        Texture2D image = TextureAssets.Item[type].Value;
        Rectangle frame = Main.itemAnimations[type]?.GetFrame(image) ?? image.Bounds;
        batch.Draw(image, Screen(world), frame, Color.White * opacity, 0f, frame.Size() * .5f,
            size / Math.Max(frame.Width, frame.Height), SpriteEffects.None, 0f);
    }

    private static void Star(SpriteBatch batch, Vector2 world, float radius, Color color)
    {
        Vector2 pos = Screen(world);
        Texture2D pixel = TextureAssets.MagicPixel.Value;
        for (int i = 0; i < 2; ++i)
            batch.Draw(pixel, pos, new Rectangle(0, 0, 1, 1), color, i * MathHelper.PiOver2,
                new Vector2(.5f), new Vector2(2, radius * 2), SpriteEffects.None, 0f);
    }
}
