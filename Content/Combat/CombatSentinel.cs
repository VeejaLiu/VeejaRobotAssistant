using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Common.UI;

namespace VeejaRobotAssistant.Content.Combat;

public sealed partial class CombatSentinel : ModNPC
{
    private const int ScanCadence = 12;
    internal string RepairStatus => CombatText.Get("Disabled", (Kit.RepairTicks + 59) / 60);
    internal CombatLoadout Kit { get; private set; } = new();
    internal CombatStatus Status { get; private set; }
    internal Vector2 Anchor { get; private set; }
    private readonly int[] cooldown = new int[2];
    private Vector2 aim = Vector2.UnitX;
    private static readonly Vector2[] EscortOffsets =
        [new(-48, -8), new(-32, -8), new(40, -8), new(0, -40), new(0, 40), Vector2.Zero];
    private int blockedTicks, phaseTicks;
    private int escortDirection, turnTicks;
    private Vector2 phaseExit;
    private int tick, target = -1, facing = 1, patrol = 1, firing, lastCombat, hurtCooldown;
    private float repairCredit;
    private bool initialized;

    internal int MaxDurability => (Kit.Tier switch { 1 => 600, 2 => 1040, _ => 1600 }) *
        (100 + 40 * Kit.Level(ChipBranch.Armor)) / 100;

    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 16;
        NPCID.Sets.NoTownNPCHappiness[Type] = true;
    }

    public override void SetDefaults()
    {
        NPC.width = BodyWidth;
        NPC.height = BodyHeight;
        NPC.aiStyle = -1;
        NPC.friendly = true;
        NPC.noGravity = true;
        NPC.knockBackResist = 0;
        NPC.lifeMax = 100;
        NPC.dontTakeDamage = true; // Damage goes into stored durability, not the NPC lifecycle.
        NPC.npcSlots = 0;
    }

    public override bool CheckActive() => false;
    public override bool NeedSaving() => true;
    public override bool CheckDead()
    {
        NPC.life = NPC.lifeMax;
        Stop();
        return false;
    }

    internal void Deploy(CombatLoadout source, Vector2 position)
    {
        Kit = source.Clone();
        NPC.Center = Anchor = position;
        Prepare();
    }

    private void Prepare()
    {
        Kit.Durability = Kit.Durability < 0 ? MaxDurability : Math.Min(Kit.Durability, MaxDurability);
        if (Kit.Disabled) Status = CombatStatus.Disabled;
        initialized = true;
    }

    public override void SaveData(TagCompound tag)
    {
        if (!initialized)
            return;
        Kit.Save(tag);
        tag["anchorX"] = Anchor.X;
        tag["anchorY"] = Anchor.Y;
    }

    public override void LoadData(TagCompound tag)
    {
        Kit = CombatLoadout.Load(tag);
        Anchor = tag.ContainsKey("anchorX") ? new Vector2(tag.GetFloat("anchorX"), tag.GetFloat("anchorY")) : NPC.Center;
        Anchor = Bound(Anchor);
        Prepare();
    }

    private static Vector2 Bound(Vector2 p)
    {
        if (!float.IsFinite(p.X) || !float.IsFinite(p.Y))
            return new Vector2(Main.spawnTileX * 16f, (Main.spawnTileY - 2) * 16f);
        return new Vector2(MathHelper.Clamp(p.X, 48, Main.maxTilesX * 16 - 48),
            MathHelper.Clamp(p.Y, 48, Main.maxTilesY * 16 - 48));
    }

    internal void Recall(Player player)
    {
        if (!CanManage(player))
            return;
        int slot = Array.FindIndex(player.inventory, 0, 50, i => i.IsAir);
        if (slot < 0)
        {
            Main.NewText(CombatText.Get("NeedInventory"));
            return;
        }
        Item packed = new();
        packed.SetDefaults(ModContent.ItemType<CombatFolded>());
        if (packed.ModItem is not CombatFolded folded)
            return;
        folded.Kit = Kit.Clone();
        player.inventory[slot] = packed;
        NPC.active = false;
        SoundEngine.PlaySound(SoundID.Item4, player.Center);
    }

    internal bool CanManage(Player player) =>
        Main.netMode == NetmodeID.SinglePlayer && player.active && !player.dead && NPC.active &&
        Vector2.DistanceSquared(player.Center, NPC.Center) <= 320 * 320;

    public override bool CanChat() => true;
    public override string GetChat() => Main.netMode == NetmodeID.SinglePlayer
        ? CombatText.Get("Talk") : CombatText.Get("SoloOnly");

    public override void SetChatButtons(ref string button, ref string button2)
    {
        if (Main.netMode != NetmodeID.SinglePlayer)
            return;
        button = CombatText.Get("Manage");
        button2 = CombatText.Get("Recall");
    }

    public override void OnChatButtonClicked(bool firstButton, ref string shop)
    {
        if (!CanManage(Main.LocalPlayer))
            return;
        if (firstButton)
            ModContent.GetInstance<CombatManagementSystem>().Open(this);
        else
            ModContent.GetInstance<CombatManagementSystem>().RequestRecall(this);
    }

    public override void AI()
    {
        // Never leave the robot inside terrain when interrupted by dialogue or shutdown.
        if (phaseTicks > 0 && (!Escorting(Main.LocalPlayer) || Kit.Disabled ||
            Main.LocalPlayer.talkNPC == NPC.whoAmI || ModContent.GetInstance<CombatManagementSystem>().IsOpenFor(this)))
            EndPhase();
        NPC.friendlyRegen = 0;
        if (Main.netMode != NetmodeID.SinglePlayer)
        {
            NPC.velocity = Vector2.Zero;
            return;
        }
        if (!initialized)
        {
            Anchor = Bound(NPC.Center);
            Prepare();
        }

        Player player = Main.LocalPlayer;
        tick = tick == int.MaxValue ? 0 : tick + 1;
        if (firing > 0) firing--;
        if (pulseTicks > 0) pulseTicks--;
        if (lastCombat > 0) lastCombat--;
        if (hurtCooldown > 0) hurtCooldown--;
        for (int i = 0; i < cooldown.Length; i++)
            if (cooldown[i] > 0) cooldown[i]--;

        // Repair runs during dialogue and management, even if enemies stay nearby.
        if (Kit.Disabled)
        {
            NPC.velocity = Vector2.Zero;
            if (--Kit.RepairTicks > 0)
                return;
            Kit.Durability = MaxDurability;
            Status = CombatStatus.Ready;
            hurtCooldown = 60;
        }

        // Hold position from the first right-click through the handoff to Manage.
        if (player.talkNPC == NPC.whoAmI || ModContent.GetInstance<CombatManagementSystem>().IsOpenFor(this))
        {
            NPC.velocity = Vector2.Zero;
            return;
        }
        PassiveRecovery();

        bool escort = Escorting(player);
        Vector2 home = escort ? formationHome ?? EscortHome(player) : Anchor;
        bool catchingUp = CatchUp(player, home, escort);
        if (!catchingUp && tick % ScanCadence == 1)
            target = SelectTarget(home);
        else if (!ValidTarget(target))
            target = -1;
        NPC? enemy = ValidTarget(target) ? Main.npc[target] : null;
        if (!catchingUp)
        {
            Move(player, home, enemy);
            KeepSpacing();
        }
        if (tick % 6 == 1) CheckHazards();
        if (Kit.Disabled)
            return;
        Status = enemy is null ? CombatStatus.Ready : CombatStatus.Fighting;
        if (!catchingUp)
            Attack(enemy, player);
        if (Status == CombatStatus.Ready && Kit.Durability < MaxDurability * .35f)
            Status = CombatStatus.Damaged;
    }

    private bool ValidTarget(int index) =>
        index >= 0 && index < Main.maxNPCs && Main.npc[index].active && Main.npc[index].CanBeChasedBy(NPC) && !Main.npc[index].friendly;

    private bool Escorting(Player player) =>
        Main.netMode == NetmodeID.SinglePlayer && Kit.Mode == CombatMode.Escort && player.active && !player.dead;

    private bool ClearAt(Vector2 point) =>
        !Collision.SolidCollision(point - NPC.Size * .5f, NPC.width, NPC.height);

    private Vector2 EscortHome(Player player)
    {
        Vector2 center = player.Center;
        // Ignore quick turns and aim changes. Only swap sides after sustained travel.
        int travel = Math.Sign(player.velocity.X);
        if (escortDirection == 0)
            escortDirection = player.direction;
        turnTicks = Math.Abs(player.velocity.X) > .6f && travel != escortDirection ? turnTicks + 1 : 0;
        if (turnTicks >= 12)
        {
            escortDirection = travel;
            turnTicks = 0;
        }
        // A 32px body fits a two-tile shaft only when centered on the tile grid.
        float shaftX = MathF.Round(center.X / 16f) * 16f;
        foreach (Vector2 offset in EscortOffsets)
        {
            Vector2 point = Bound(new Vector2(offset.X == 0 ? shaftX : center.X + offset.X * escortDirection,
                center.Y + offset.Y));
            if (ClearAt(point) && Collision.CanHitLine(center, 1, 1, point, 1, 1))
                return point;
        }
        return Bound(center);
    }

    private void EndPhase()
    {
        if (!ClearAt(NPC.Center) && ClearAt(phaseExit))
            NPC.Center = phaseExit;
        NPC.noTileCollide = false;
        NPC.velocity = Vector2.Zero;
        phaseTicks = blockedTicks = 0;
    }

    private bool CatchUp(Player player, Vector2 home, bool escort)
    {
        if (!escort)
        {
            blockedTicks = escortDirection = turnTicks = 0;
            return false;
        }
        float distance = Vector2.DistanceSquared(NPC.Center, formationHome.HasValue ? home : player.Center);
        if (distance > 480 * 480 && ClearAt(home))
        {
            NPC.Center = home;
            EndPhase();
            target = -1;
            return true;
        }
        if (phaseTicks == 0)
        {
            bool blocked = !Collision.CanHitLine(NPC.Center, 1, 1, player.Center, 1, 1) ||
                ((NPC.collideX || NPC.collideY) && distance > 80 * 80);
            blockedTicks = blocked ? blockedTicks + 1 : 0;
            if (blockedTicks < 18 || !ClearAt(home))
                return false;
            phaseExit = home;
            phaseTicks = 60;
            target = -1;
        }
        if (ClearAt(home))
            phaseExit = home;
        if (ClearAt(NPC.Center) && Collision.CanHitLine(NPC.Center, 1, 1, player.Center, 1, 1)
            && distance < 80 * 80)
        {
            NPC.noTileCollide = false;
            phaseTicks = blockedTicks = 0;
            return false;
        }
        if (--phaseTicks == 0)
        {
            EndPhase();
            return true;
        }
        NPC.noTileCollide = true;
        GlideTo(phaseExit);
        return true;
    }

    private void GlideTo(Vector2 point)
    {
        // Damped spring at 60 ticks/s. Distance drives acceleration, including during falls.
        Vector2 delta = point - NPC.Center;
        float catchUp = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((delta.Length() - 96f) / 160f, 0f, 1f));
        float response = MathHelper.Lerp(.09f, .16f, catchUp);
        Vector2 acceleration = delta * (response * response) - NPC.velocity * (1.9f * response);
        // Keep enough braking force after a fast descent, even close to the goal.
        float limit = MathHelper.Lerp(.48f, 1.5f, catchUp);
        if (Vector2.Dot(acceleration, NPC.velocity) < 0)
            limit = Math.Max(limit, Math.Min(1.5f, NPC.velocity.Length() * .1f));
        if (acceleration.LengthSquared() > limit * limit)
            acceleration = acceleration.SafeNormalize(Vector2.Zero) * limit;
        NPC.velocity += acceleration;
        if (NPC.velocity.LengthSquared() > 24f * 24f)
            NPC.velocity = NPC.velocity.SafeNormalize(Vector2.Zero) * 24f;
    }

    private int SelectTarget(Vector2 home)
    {
        float radius = Kit.Has<Sonar>() ? 560f : 400f;
        int best = -1;
        float score = float.MaxValue;
        foreach (NPC enemy in Main.ActiveNPCs)
        {
            if (!ValidTarget(enemy.whoAmI))
                continue;
            float distance = Vector2.DistanceSquared(NPC.Center, enemy.Center);
            if (distance > radius * radius || Vector2.DistanceSquared(home, enemy.Center) > (radius + 120) * (radius + 120))
                continue;
            bool clear = Visible(enemy);
            if (!clear && (!Kit.Has<Sonar>() || !HasIndirectWeapon()))
                continue;
            float value = distance + (clear ? 0f : 15000f);
            if (Kit.Priority == TargetPriority.Boss && enemy.boss)
                value -= 1_000_000;
            if (Kit.Priority == TargetPriority.Strongest)
                value = -enemy.life + value / 10_000_000f;
            if (value < score)
            {
                best = enemy.whoAmI;
                score = value;
            }
        }
        return best;
    }

    private bool HasIndirectWeapon()
    {
        for (int i = 0; i < Kit.WeaponCount; i++)
            if (Kit.Items[i].type is ItemID.Vilethorn or ItemID.DaedalusStormbow)
                return true;
        return false;
    }

    private bool Visible(NPC enemy) =>
        Collision.CanHitLine(NPC.Center, 1, 1, enemy.Center, 1, 1);

    private void Move(Player player, Vector2 home, NPC? enemy)
    {
        Vector2 goal = home;
        if (Kit.Mode == CombatMode.Patrol)
        {
            goal.X += patrol * Kit.PatrolTiles * 16;
            if (Math.Abs(goal.X - NPC.Center.X) < 24 || (NPC.collideX && tick % 60 == 1))
                patrol = -patrol;
        }
        if (enemy is not null)
        {
            bool closeWeapon = CombatWeapon.For(Kit.Items[0]).IsCloseRange();
            Vector2 offset = NPC.Center - enemy.Center;
            float standoff = closeWeapon ? 38 : 154;
            goal = enemy.Center + offset.SafeNormalize(Vector2.UnitX) * standoff;
            float leash = Kit.Mode == CombatMode.Guard ? 88f : Kit.Mode == CombatMode.Escort ? 180f : Kit.PatrolTiles * 16f;
            Vector2 delta = goal - home;
            if (delta.LengthSquared() > leash * leash)
                goal = home + delta.SafeNormalize(Vector2.Zero) * leash;
            aim = (enemy.Center - NPC.Center).SafeNormalize(aim);
            facing = aim.X < 0 ? -1 : 1;
        }
        else if (Math.Abs(NPC.velocity.X) > .5f)
        {
            facing = NPC.velocity.X < 0 ? -1 : 1;
            aim = new Vector2(facing, 0);
        }

        bool escort = Escorting(player);
        bool following = escort && (enemy is null || player.velocity.Y > 2 ||
            Vector2.DistanceSquared(player.Center, NPC.Center) > 200 * 200);
        Vector2 bob = new(0, (float)Math.Sin(tick * .07f) * 4);
        if (following)
        {
            GlideTo(Bound(home + bob));
            return;
        }
        goal = Bound(goal + bob);
        Vector2 velocity = (goal - NPC.Center) * .065f;
        // Match the farming robots' pace between encounters without slowing pursuit.
        float maxSpeed = Kit.Mode == CombatMode.Patrol && enemy is null
            ? 1.25f
            : Kit.Tier == 3 ? 7.8f : 5.8f;
        if (velocity.LengthSquared() > maxSpeed * maxSpeed)
            velocity = velocity.SafeNormalize(Vector2.Zero) * maxSpeed;
        if (!escort && NPC.collideX && Math.Abs(goal.X - NPC.Center.X) > 10)
            velocity.Y = Math.Min(velocity.Y, -2.5f);
        NPC.velocity = Vector2.Lerp(NPC.velocity, velocity, .2f);
    }

    private void CheckHazards()
    {
        if (hurtCooldown > 0)
            return;
        if (NPC.lavaWet && Kit.Level(ChipBranch.Armor) == 0)
        {
            Hurt(45, 0);
            return;
        }
        foreach (NPC hostile in Main.ActiveNPCs)
        {
            if (hostile.friendly || hostile.damage <= 0 || !hostile.Hitbox.Intersects(NPC.Hitbox))
                continue;
            Hurt(hostile.damage, Math.Sign(NPC.Center.X - hostile.Center.X));
            return;
        }
        foreach (Projectile shot in Main.ActiveProjectiles)
        {
            if (!shot.hostile || shot.damage <= 0 || !shot.Hitbox.Intersects(NPC.Hitbox))
                continue;
            Hurt(shot.damage, Math.Sign(shot.velocity.X));
            return;
        }
    }

    private void Hurt(int damage, int direction)
    {
        int armor = Kit.Level(ChipBranch.Armor);
        Kit.Durability = Math.Max(0, Kit.Durability - Math.Max(1, Math.Min(damage, 1000) - (armor == 3 ? 35 : armor * 12)));
        if (armor < 2)
            NPC.velocity.X += direction * 2f;
        lastCombat = 180;
        hurtCooldown = armor >= 2 ? 30 : 18;
        if (Kit.Durability == 0)
            Stop();
    }

    private void Stop()
    {
        if (phaseTicks > 0)
            EndPhase();
        if (Kit.Disabled)
            return;
        NPC.velocity = Vector2.Zero;
        target = -1;
        firing = 0;
        repairCredit = 0;
        Kit.RepairTicks = Kit.RepairDuration;
        Kit.Durability = 0;
        Status = CombatStatus.Disabled;
    }

    private void PassiveRecovery()
    {
        int armor = Kit.Level(ChipBranch.Armor);
        if (Kit.Durability >= MaxDurability || (armor < 3 && lastCombat > 0))
            return;
        repairCredit += MaxDurability * (armor == 3 ? .02f / 60f : Kit.Tier >= 2 ? .01f / 60f : .004f / 60f);
        int amount = (int)repairCredit;
        Kit.Durability = Math.Min(MaxDurability, Kit.Durability + amount);
        repairCredit -= amount;
    }
}
