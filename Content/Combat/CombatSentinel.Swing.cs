using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace VeejaRobotAssistant.Content.Combat;

public sealed partial class CombatSentinel
{
    private sealed class Stroke
    {
        internal int Type, Damage, Armor, Crit;
        internal float Knockback;
        internal WeaponKind Kind;
        internal readonly Dictionary<int, int> LastHit = new();
    }

    private readonly Stroke[] strokes = [new(), new()];
    private readonly float[] swingLength = new float[2];

    private static int SwingDuration(WeaponKind kind) => kind switch
    {
        WeaponKind.Yoyo => 62,
        WeaponKind.Flail => 32,
        WeaponKind.Whip => 18,
        _ => 14
    };

    private void BeginSwing(int hand, WeaponKind kind, Item item, Vector2 grip, NPC target,
        int damage, int armor, int crit, float knockback)
    {
        Stroke s = strokes[hand];
        s.Type = item.type;
        s.Kind = kind;
        s.Damage = damage;
        s.Armor = armor;
        s.Crit = crit;
        s.Knockback = knockback;
        s.LastHit.Clear();
        swingLength[hand] = kind is WeaponKind.Yoyo or WeaponKind.Flail
            ? Math.Clamp(Vector2.Distance(grip, target.Center), 12, Reach(kind)) : Reach(kind);
    }

    private void CancelSwings()
    {
        if (Main.dedServ && (swings[0] > 0 || swings[1] > 0)) NPC.netUpdate = true;
        Array.Clear(swings);
        Array.Clear(swingLength);
    }

    // Clients reconstruct the same local curve from the synchronized aim, reach and clock.
    private Vector2 Tip(int hand, WeaponKind kind, int left)
    {
        float t = Math.Clamp(1f - (left - 1f) / (SwingDuration(kind) - 1), 0, 1);
        Vector2 aim = aims[hand];
        int sign = aim.X < 0 ? -1 : 1;
        float length = swingLength[hand];
        if (kind == WeaponKind.Yoyo)
        {
            float extend = MathHelper.SmoothStep(0, 1, Math.Min(t, 1 - t) * 5);
            return aim * (4 + (length - 4) * extend) +
                new Vector2(-aim.Y, aim.X) * (MathF.Sin(t * MathHelper.TwoPi * 3) * 7 * extend);
        }
        if (kind == WeaponKind.Flail)
        {
            if (t < .32f) return aim.RotatedBy(sign * MathHelper.TwoPi * (t / .32f - 1)) * 19;
            float flight = (t - .32f) / .68f;
            return aim * MathHelper.Lerp(19, length, MathF.Sin(flight * MathHelper.Pi)) +
                Vector2.UnitY * (6 * MathF.Sin(flight * MathHelper.TwoPi));
        }
        if (kind == WeaponKind.Melee)
            return aim.RotatedBy(sign * MathHelper.SmoothStep(-1.22f, 1.22f, t)) * length;
        float thrust = MathF.Sin(t * MathHelper.Pi);
        return aim.RotatedBy(kind == WeaponKind.Whip ? sign * (t - .5f) * 1.5f : 0)
            * MathHelper.Lerp(9, length, thrust);
    }

    private void AdvanceSwings()
    {
        for (int i = 0; i < Kit.WeaponCount; i++)
        {
            if (swingLength[i] <= 0) continue;
            Stroke s = strokes[i];
            if (swings[i] == 0 || Kit.Items[i].type != s.Type)
            {
                swingLength[i] = 0;
                continue;
            }
            Vector2 grip = Mount(i, mountSides[i]);
            Vector2 tip = grip + Tip(i, s.Kind, swings[i]);
            bool tether = s.Kind is WeaponKind.Flail or WeaponKind.Yoyo;
            Vector2 from = tether ? grip + Tip(i, s.Kind, swings[i] + 1) : grip;
            if (!Collision.CanHitLine(grip, 1, 1, tip, 1, 1)) continue;
            foreach (NPC target in Main.ActiveNPCs)
            {
                if (!ValidTarget(target.whoAmI) || DistanceTo(target, grip) > swingLength[i] + 24) continue;
                if (s.LastHit.TryGetValue(target.whoAmI, out int previous) &&
                    (s.Kind != WeaponKind.Yoyo || previous - swings[i] < 18)) continue;
                float point = 0;
                if (!Collision.CheckAABBvLineCollision(target.position, target.Size, from, tip,
                        tether ? 16f : 10f, ref point) || !Visible(target)) continue;
                s.LastHit[target.whoAmI] = swings[i];
                var modifiers = target.GetIncomingStrikeModifiers(DamageClass.Melee, aims[i].X < 0 ? -1 : 1);
                modifiers.ArmorPenetration += s.Armor;
                var info = modifiers.ToHitInfo(s.Damage, Main.rand.Next(100) < s.Crit, s.Knockback);
                target.StrikeNPC(info);
                if (Main.dedServ) NetMessage.SendStrikeNPC(target, info);
            }
        }
    }

    private static void StrokeLine(SpriteBatch sb, Vector2 a, Vector2 b, Color color, float width)
    {
        Vector2 delta = b - a;
        sb.Draw(TextureAssets.MagicPixel.Value, a, PixelSource, color, delta.ToRotation(),
            new Vector2(0, .5f), new Vector2(delta.Length(), width), SpriteEffects.None, 0);
    }

    private static void DrawCast(SpriteBatch sb, Vector2 tip, float power, int side)
    {
        for (int j = 0; j < 8; j++)
        {
            Vector2 ray = (j * MathHelper.PiOver4 + side * power).ToRotationVector2();
            StrokeLine(sb, tip + ray * 3, tip + ray * (4 + power * (j % 2 == 0 ? 9 : 4)), Color.Cyan * power, 2);
        }
    }

    private void DrawSwing(SpriteBatch sb, Vector2 center, int hand, WeaponKind kind,
        Texture2D texture, Rectangle frame, Color tint, float open)
    {
        Vector2 grip = center + Mount(hand, mountSides[hand]) - NPC.Center;
        if (DualMounts) DrawArm(sb, center, grip, mountSides[hand], hand, swings[hand], tint, open);
        Vector2 delta = Tip(hand, kind, swings[hand]);
        Vector2 end = grip + delta;
        if (kind is WeaponKind.Flail or WeaponKind.Yoyo or WeaponKind.Whip)
        {
            bool chain = kind == WeaponKind.Flail;
            int steps = Math.Max(2, (int)(delta.Length() / 5));
            Vector2 last = grip;
            for (int j = 1; j <= steps; j++)
            {
                float u = (float)j / steps;
                Vector2 next = grip + delta * u + Vector2.UnitY * (u * (1 - u) * (chain ? 18 : 8));
                StrokeLine(sb, last, next, chain ? Color.DarkSlateGray : Color.LightGoldenrodYellow, chain ? 4 : 1.5f);
                if (chain) StrokeLine(sb, last, next, j % 2 == 0 ? Color.LightSteelBlue : Color.SlateGray, 2);
                last = next;
            }
            if (kind == WeaponKind.Whip) { DrawCast(sb, end, .55f, 1); return; }
            // Use the in-game head instead of rotating the entire item (handle and chain included).
            int shot = Kit.Items[hand].shoot;
            if (shot > ProjectileID.None && shot < ProjectileID.Count &&
                ContentSamples.ProjectilesByType.TryGetValue(shot, out var sample) &&
                (sample.aiStyle is ProjAIStyleID.Yoyo or ProjAIStyleID.Flail || Kit.Items[hand].type == ItemID.Flairon))
            {
                Main.instance.LoadProjectile(shot);
                texture = TextureAssets.Projectile[shot].Value;
                frame = texture.Frame(1, Math.Max(1, Main.projFrames[shot]));
            }
            float scale = (chain ? 25f : 17f) / Math.Max(frame.Width, frame.Height);
            sb.Draw(texture, end, frame, tint, swings[hand] * (chain ? .34f : .68f),
                frame.Size() / 2, scale, SpriteEffects.None, 0);
            return;
        }
        if (kind == WeaponKind.Melee)
        {
            Vector2 prev = end;
            for (int j = 1; j <= 4; j++)
            {
                Vector2 next = grip + Tip(hand, kind, swings[hand] + j);
                StrokeLine(sb, prev, next, Color.LightCyan * (.17f * (5 - j)), 5 - j);
                prev = next;
            }
        }
        float angle = delta.ToRotation() + MathF.Atan2(frame.Height, frame.Width);
        sb.Draw(texture, grip, frame, tint, angle, new Vector2(0, frame.Height),
            delta.Length() / frame.Size().Length(), SpriteEffects.None, 0);
    }
}
