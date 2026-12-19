using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using VeejaRobotAssistant.Common.UI;
using VeejaRobotAssistant.Content.Robots.Shared;

namespace VeejaRobotAssistant.Content.Robots.Combat;

public sealed partial class CombatSentinel
{
    // 0..15 profile states, 16..19 front idle, 20..23 increasing yaw.
    private const int ChassisFrames = 24;
    private const int SidePose = 10;
    private int turn, holdSide;
    private float hoverPhase;
    private readonly ThrusterLight thruster = new();
    private const int ArtWidth = 80, ArtHeight = 72;
    // SpriteBatch scales the entire source rectangle. Keep effect dimensions in world pixels.
    private static readonly Rectangle PixelSource = new(0, 0, 1, 1);

    private readonly int[] extension = new int[2];
    private bool cruising;
    private float bank;
    // A shared progress scale lets a hand reverse mid-fold without restarting the pose.
    private const int FullExtension = 60;
    private const int DrawTicks = 20, StowTicks = 30, HoldTicks = 60;
    private readonly int[] holdWeapon = new int[2];

    private void UpdateWeaponPose(int hand, bool equipped, bool engaged, bool paused)
    {
        if (!equipped)
        {
            extension[hand] = holdWeapon[hand] = 0;
            return;
        }

        if (paused)
            holdWeapon[hand] = 0;
        else if (engaged)
            holdWeapon[hand] = HoldTicks;

        // Complete even a brief encounter's draw, then hold the fully extended pose.
        if (!paused && (engaged || holdWeapon[hand] > 0))
        {
            if (extension[hand] < FullExtension)
                extension[hand] = Math.Min(FullExtension, extension[hand] + FullExtension / DrawTicks);
            else if (!engaged)
                holdWeapon[hand]--;
        }
        else
            extension[hand] = Math.Max(0, extension[hand] - FullExtension / StowTicks);
    }

    public override void PostAI()
    {
        if (Main.dedServ) return;
        float speed = NPC.velocity.LengthSquared();
        cruising = !Kit.Disabled && speed > (cruising ? .36f : .85f);
        hoverPhase = (hoverPhase + (cruising ? .16f : .085f)) % MathHelper.TwoPi;
        float pitch = cruising ? Math.Clamp(NPC.velocity.X * .013f + NPC.velocity.Y * facing * .009f, -.15f, .15f) : 0f;
        bank = MathHelper.Lerp(bank, pitch, .18f);
        bool paused = phaseTicks > 0 || Main.LocalPlayer.talkNPC == NPC.whoAmI ||
            ModContent.GetInstance<CombatManagementSystem>().IsOpenFor(this);
        for (int hand = 0; hand < extension.Length; hand++)
        {
            bool active = hand < Kit.WeaponCount && CombatWeapon.For(Kit.Items[hand]) != WeaponKind.Unsupported && !Kit.Disabled;
            bool engaged = active && !paused && (swings[hand] > 0 || TargetFor(hand) != null);
            UpdateWeaponPose(hand, active, engaged, paused);
        }
        if (Kit.Disabled)
        {
            turn = facing * SidePose;
            holdSide = 0;
            return;
        }

        bool attacking = swings[0] > 0 || swings[1] > 0;
        bool tracking = !paused && (TargetFor(0) != null || TargetFor(1) != null);
        // Let the arms retract before turning back. Ignore small velocity changes near rest.
        if (cruising || tracking || attacking || extension[0] > 0 || extension[1] > 0) holdSide = 10;
        else if (holdSide > 0) holdSide--;
        int goal = holdSide > 0 ? facing * SidePose : 0;
        int step = attacking ? 2 : 1;
        // Cross the front pose even on a fast reversal. Never flip a profile in place.
        if (goal * turn < 0) goal = 0;
        turn += Math.Clamp(goal - turn, -step, step);

        // Tier 1 vents downward. Upgraded jets swing from below to behind the hull.
        float profile = Math.Abs(turn) / (float)SidePose;
        Vector2 nozzle = Kit.Tier == 1
            ? new Vector2(cruising ? -6 * profile : 0, 17)
            : Vector2.Lerp(new Vector2(0, 18), new Vector2(-26, 5), profile);
        if (turn < 0) nozzle.X = -nozzle.X;
        thruster.Emit(NPC, BodyCenter() + nozzle.RotatedBy(bank),
            Kit.Tier == 2 ? ThrusterLight.Ice : ThrusterLight.Amber);
    }

    public override void FindFrame(int frameHeight)
    {
        int firing = Math.Max(swings[0], swings[1]);
        int yaw = Math.Abs(turn);
        int frame = Kit.Disabled ? 12 + tick / 8 % 4
            : yaw == 0 ? 16 + tick / 9 % 4
            : yaw < SidePose ? 20 + Math.Min(3, (yaw - 1) / 2)
            : firing > 0 ? 8 + (10 - firing) * 4 / 10
            : cruising ? 4 + tick / 6 % 4
            : tick / 9 % 4;
        NPC.frame = new Rectangle(0, frame * ArtHeight, ArtWidth, ArtHeight);
    }

    private Vector2 BodyCenter()
    {
        Vector2 p = NPC.Center + new Vector2(0, NPC.gfxOffY);
        int firing = Math.Max(swings[0], swings[1]);
        if (!Kit.Disabled)
        {
            p.Y += MathF.Sin(hoverPhase) * (cruising ? .75f : 2f);
            if (firing > 0)
                p.X -= facing * (firing >= 8 ? 2f : firing >= 5 ? 1f : 0f);
        }
        return p;
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        Vector2 p = BodyCenter() - screenPos;
        p = new Vector2(MathF.Round(p.X), MathF.Round(p.Y));
        SpriteEffects flip = turn < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        Texture2D body = Kit.Tier == 1 ? TextureAssets.Npc[Type].Value
            : ModContent.Request<Texture2D>($"{Texture}Tier{Kit.Tier}").Value;
        spriteBatch.Draw(body, p, NPC.frame, drawColor, Kit.Disabled ? 0f : bank, new Vector2(40, 38), 1f, flip, 0);
        if (!Kit.Disabled)
        {
            for (int i = Kit.WeaponCount - 1; i >= 0; i--)
                if (extension[i] > 0) DrawWeapon(spriteBatch, p, drawColor, i);
        }

        if (pulseTicks > 0) DrawPulse(spriteBatch, screenPos);
        if (Kit.Disabled)
            RobotRepairAnimation.Draw(spriteBatch, p, RepairStatus, tick);
        else if (Status is CombatStatus.Empty or CombatStatus.Unsupported or CombatStatus.Damaged)
        {
            Texture2D bubbles = ModContent.Request<Texture2D>($"{Mod.Name}/Content/Robots/Combat/CombatBubbles").Value;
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

    private static void DrawArm(SpriteBatch batch, Vector2 center, Vector2 grip, int side, int hand, int firing, Color light, float open)
    {
        int up = hand == 0 ? -1 : 1;
        Vector2 shoulder = center + new Vector2(5 * side, 6 * up);
        float bend = MathF.Sin(firing * MathHelper.Pi / 10f);
        Vector2 elbow = center + new Vector2((9 + 3 * bend) * side, (14 + 3 * bend) * up);
        elbow = Vector2.Lerp(shoulder, elbow, open);
        Texture2D pixel = TextureAssets.MagicPixel.Value;
        Color shade = new(40 * light.R / 255, 29 * light.G / 255, 47 * light.B / 255);
        Color trim = new(234 * light.R / 255, 154 * light.G / 255, 57 * light.B / 255);
        shade *= open;
        trim *= open;
        light *= open;
        void Link(Vector2 from, Vector2 to, int width, Color tint)
        {
            Vector2 delta = to - from;
            batch.Draw(pixel, from, PixelSource, tint, delta.ToRotation(), new Vector2(0, .5f),
                new Vector2(delta.Length(), width), SpriteEffects.None, 0);
        }
        void Joint(Vector2 at, int size, Color tint) =>
            batch.Draw(pixel, new Rectangle((int)at.X - size / 2, (int)at.Y - size / 2, size, size), PixelSource, tint);
        Link(shoulder, elbow, 6, shade);
        Link(elbow, grip, 6, shade);
        Link(shoulder, elbow, 2, trim);
        Link(elbow, grip, 2, trim);
        Joint(elbow, 6, shade);
        Joint(elbow, 2, light);
        Joint(grip, 6, shade);
        Joint(grip, 4, trim);
    }

    private void DrawWeapon(SpriteBatch sb, Vector2 center, Color color, int hand)
    {
        Item item = Kit.Items[hand];
        if (item.IsAir || item.type <= Terraria.ID.ItemID.None)
            return;
        Main.GetItemDrawFrame(item.type, out Texture2D weapon, out Rectangle frame);
        Vector2 aim = aims[hand];
        int firing = swings[hand];
        int side = aim.X < 0 ? -1 : 1;
        float open = MathHelper.SmoothStep(0, 1, extension[hand] / (float)FullExtension);
        Vector2 offset = (Mount(hand, mountSides[hand]) - NPC.Center).RotatedBy(bank);
        float folded = 1f - open;
        float arc = MathF.Sin(MathHelper.Pi * open);
        float lift = DualMounts && hand == 0 ? -1f : 1f;
        Vector2 source = center + offset * (.35f + .65f * open)
            + new Vector2(0f, lift * (5f * folded + 4f * arc));
        float rotation = aim.ToRotation() + lift * side * folded * 1.05f;
        if (CombatWeapon.For(item) == WeaponKind.Unsupported) return;
        if (Item.staff[item.type]) rotation += MathHelper.PiOver4 * side;
        if (DualMounts)
            DrawArm(sb, center, source, mountSides[hand], hand, firing, color, open);
        if (MountedAttack(hand)) return;
        if (CombatWeapon.For(item) == WeaponKind.Blade)
        {
            sb.Draw(weapon, source, frame, color * open, rotation + MathHelper.PiOver4,
                new Vector2(0, frame.Height), CombatBlade.Scale(item) * open, SpriteEffects.None, 0);
            return;
        }
        var flip = side < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
        sb.Draw(weapon, source, frame, color * (Math.Min(1f, open * 4f) * (hand == 1 ? .85f : 1f)), rotation,
            new Vector2(Math.Min(10, frame.Width * .25f), frame.Height * .5f),
            (.55f + .45f * open) * Math.Min(1f, (DualMounts ? 36f : 46f) / Math.Max(frame.Width, frame.Height)), flip, 0);
    }
}
