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

    public override void FindFrame(int frameHeight)
    {
        int frame = Kit.Disabled ? 12 + tick / 8 % 4
            : Kit.Charge < .2f ? 4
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

        Texture2D bars = ModContent.Request<Texture2D>($"{Mod.Name}/Content/Combat/CombatMeters").Value;
        Vector2 meter = p + new Vector2(-18, -31);
        spriteBatch.Draw(bars, meter, new Rectangle(0, 0, 36, 8), Color.White);
        int filled = Math.Clamp((int)Math.Ceiling(16 * Kit.Charge / MaxCharge), 0, 16) * 2;
        if (filled > 0)
            spriteBatch.Draw(bars, meter + new Vector2(2, 2), new Rectangle(2, 10, filled, 4), Color.White);
        if (Status is CombatStatus.Empty or CombatStatus.Battery or CombatStatus.Unsupported or CombatStatus.Disabled or CombatStatus.Damaged)
        {
            Texture2D bubbles = ModContent.Request<Texture2D>($"{Mod.Name}/Content/Combat/CombatBubbles").Value;
            int row = (int)Status - (int)CombatStatus.Empty;
            int bob = tick / 20 % 2 == 0 ? 0 : -2;
            spriteBatch.Draw(bubbles, p + new Vector2(facing * 14 - 12, -46 + bob), new Rectangle(0, row * 24, 24, 24), Color.White);
        }
        return false;
    }

    private void DrawWeapon(SpriteBatch sb, Vector2 screenPos, Color color, int hand)
    {
        Item item = Kit.Items[hand];
        if (item.IsAir || item.type <= 0)
            return;
        Main.GetItemDrawFrame(item.type, out Texture2D weapon, out Rectangle frame);
        Vector2 source = Muzzle(hand) - screenPos;
        float rotation = aim.ToRotation();
        WeaponKind kind = CombatWeapon.For(item);
        if (kind is WeaponKind.Melee or WeaponKind.Spear or WeaponKind.Whip or WeaponKind.Magic)
            rotation += MathHelper.PiOver4 * facing;
        if ((kind is WeaponKind.Melee or WeaponKind.Spear or WeaponKind.Whip) && firing > 0)
            rotation += (.8f - firing * .15f) * facing;
        if (firing > 6)
            source -= aim * 3;
        var flip = facing < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
        sb.Draw(weapon, source, frame, hand == 1 ? color * .85f : color, rotation,
            new Vector2(Math.Min(10, frame.Width * .25f), frame.Height * .5f),
            Math.Min(1f, 46f / Math.Max(frame.Width, frame.Height)), flip, 0);
    }
}
