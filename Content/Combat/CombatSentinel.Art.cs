using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace VeejaRobotAssistant.Content.Combat;

public sealed partial class CombatSentinel
{
    private const int ArtWidth = 80, ArtHeight = 72;
    // SpriteBatch scales the entire source rectangle. Keep effect dimensions in world pixels.
    private static readonly Rectangle PixelSource = new(0, 0, 1, 1);

    public override void FindFrame(int frameHeight)
    {
        int frame = Kit.Disabled ? 12 + tick / 8 % 4
            : firing > 0 ? 8 + Math.Clamp((10 - firing) / 3, 0, 3)
            : NPC.velocity.LengthSquared() > .85f ? 4 + tick / 6 % 4
            : tick / 9 % 4;
        NPC.frame = new Rectangle(0, frame * ArtHeight, ArtWidth, ArtHeight);
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        Vector2 p = NPC.Center - screenPos + new Vector2(0, NPC.gfxOffY);
        p = new Vector2((float)Math.Floor(p.X), (float)Math.Floor(p.Y));
        SpriteEffects flip = facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        Texture2D body = TextureAssets.Npc[Type].Value;
        spriteBatch.Draw(body, p, NPC.frame, drawColor, 0, new Vector2(40, 38), 1f, flip, 0);
        if (!Kit.Disabled)
        {
            for (int i = Kit.WeaponCount - 1; i >= 0; i--)
                DrawWeapon(spriteBatch, screenPos, drawColor, i);
        }

        if (Kit.Tier >= 2)
        {
            int frame = NPC.frame.Y / ArtHeight;
            int offsetY = frame >= 12 ? 4 : (frame % 4 is 1 or 2 ? -2 : 0);
            Color rank = Kit.Tier == 3 ? new Color(255, 210, 117) : new Color(131, 227, 190);
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle((int)p.X - 2 - facing * 4, (int)p.Y - 10 + offsetY, 4, 2), rank);
        }

        if (pulseTicks > 0) DrawPulse(spriteBatch, screenPos);
        if (Kit.Disabled)
            DrawRepair(spriteBatch, p);
        else if (Status is CombatStatus.Empty or CombatStatus.Unsupported or CombatStatus.Damaged)
        {
            Texture2D bubbles = ModContent.Request<Texture2D>($"{Mod.Name}/Content/Combat/CombatBubbles").Value;
            int row = (int)Status - (int)CombatStatus.Empty;
            int bob = tick / 20 % 2 == 0 ? 0 : -2;
            spriteBatch.Draw(bubbles, p + new Vector2(facing * 14 - 12, -46 + bob), new Rectangle(0, row * 24, 24, 24), Color.White);
        }
        return false;
    }

    private const int PulseDuration = 9;
    private int pulseTicks;
    private Vector2 pulseStart, pulseEnd;

    internal void ShowPulse(Vector2 start, Vector2 end)
    {
        pulseStart = start;
        pulseEnd = end;
        pulseTicks = PulseDuration;
        int segments = Math.Max(1, (int)Math.Ceiling(Vector2.Distance(start, end) / 16f));
        for (int i = 0; i <= segments; i++)
            Lighting.AddLight(Vector2.Lerp(start, end, i / (float)segments), .05f, .38f, .5f);
    }

    private void DrawPulse(SpriteBatch batch, Vector2 screenPos)
    {
        Vector2 origin = pulseStart - screenPos;
        Vector2 delta = pulseEnd - pulseStart;
        float angle = delta.ToRotation();
        float fade = pulseTicks / (float)PulseDuration;
        float length = delta.Length();
        Texture2D pixel = TextureAssets.MagicPixel.Value;
        void Stroke(float width, Color color) =>
            batch.Draw(pixel, origin, PixelSource, color * fade, angle, new Vector2(0f, .5f),
                new Vector2(length, width), SpriteEffects.None, 0f);

        // Premultiplied glow keeps the surrounding pixels bright without changing the UI batch.
        Stroke(12f * fade, new Color(0, 35, 70, 0));
        Stroke(7f * fade, new Color(0, 110, 180, 0));
        Stroke(4f * fade, new Color(38, 213, 255));
        Stroke(2f * fade, Color.White);
        float flash = Math.Max(0, pulseTicks - 4);
        if (flash <= 0) return;
        for (int i = 0; i < 2; i++)
            batch.Draw(pixel, origin, PixelSource, Color.LightCyan * (flash / 5f), angle + i * MathHelper.PiOver2,
                new Vector2(.5f), new Vector2(4f * flash, 2f), SpriteEffects.None, 0f);
    }

    private void DrawRepair(SpriteBatch batch, Vector2 center)
    {
        Utils.DrawBorderString(batch, RepairStatus, center - new Vector2(0, 50),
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

    private void DrawWeapon(SpriteBatch sb, Vector2 screenPos, Color color, int hand)
    {
        Item item = Kit.Items[hand];
        if (item.IsAir || item.type <= Terraria.ID.ItemID.None)
            return;
        Main.GetItemDrawFrame(item.type, out Texture2D weapon, out Rectangle frame);
        Vector2 source = Muzzle(hand) - screenPos;
        float rotation = aim.ToRotation();
        WeaponKind kind = CombatWeapon.For(item);
        if (kind.IsCloseRange() || kind == WeaponKind.Magic)
            rotation += MathHelper.PiOver4 * facing;
        if (kind == WeaponKind.Thrust && firing > 0)
            source += aim * (14f * MathF.Sin(MathHelper.Pi * firing / 10f));
        else if (kind.IsCloseRange() && firing > 0)
            rotation += (.8f - firing * .15f) * facing;
        if (firing > 6 && kind != WeaponKind.Thrust)
            source -= aim * 3;
        var flip = facing < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
        sb.Draw(weapon, source, frame, hand == 1 ? color * .85f : color, rotation,
            new Vector2(Math.Min(10, frame.Width * .25f), frame.Height * .5f),
            Math.Min(1f, 46f / Math.Max(frame.Width, frame.Height)), flip, 0);
    }
}
