using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Common.Navigation;
using VeejaRobotAssistant.Common.UI;
using VeejaRobotAssistant.Content.Robots.Shared;

namespace VeejaRobotAssistant.Content.Robots.Combat;

public sealed partial class CombatSentinel : ModNPC, IRobotStatus
{
    private const int ScanCadence = 12;
    public RobotReport Report => Kit.Disabled ? new(RobotState.Repairing, RepairStatus) :
        new(Status switch
        {
            CombatStatus.Fighting => RobotState.Working,
            CombatStatus.Empty or CombatStatus.Damaged => RobotState.Waiting,
            CombatStatus.Unsupported => RobotState.Blocked,
            _ => NPC.velocity.LengthSquared() > .01f ? RobotState.Moving : RobotState.Idle
        }, CombatText.Get(Status.ToString()));

    internal string RepairStatus => CombatText.Get("Disabled", RobotRepair.Seconds(Kit.RemainingRepairTicks));
    internal CombatLoadout Kit { get; private set; } = new();
    internal CombatStatus Status { get; private set; }
    internal Vector2 Anchor { get; private set; }
    private readonly int[] cooldown = new int[2];
    private int leadHand;
    private readonly int[] mountSides = [1, 1];
    private readonly int[] targets = [-1, -1];
    private readonly Vector2[] aims = [Vector2.UnitX, Vector2.UnitX];
    private readonly int[] swings = new int[2];
    private static readonly Vector2[] EscortOffsets =
        [new(-48, -8), new(-32, -8), new(40, -8), new(0, -40), new(0, 40), Vector2.Zero];
    private readonly FlightNavigator flight = new();
    private int blockedTicks, phaseTicks;
    private int escortDirection, turnTicks;
    private Vector2 phaseExit;
    private int tick, facing = 1, patrol = 1, lastCombat, hurtCooldown;
    private float repairCredit;
    private bool initialized;

    internal int MaxDurability => Kit.BaseDurability *
        (100 + 30 * Kit.Level(ChipBranch.Armor)) / 100;

    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = ChassisFrames;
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
        tag["followName"] = FollowName;
        tag["anchorX"] = Anchor.X;
        tag["anchorY"] = Anchor.Y;
    }

    public override void LoadData(TagCompound tag)
    {
        FollowName = tag.GetString("followName");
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
        Network.SyncSlot(player, slot);
        NPC.active = false;
        if (Main.dedServ) NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
        SoundEngine.PlaySound(SoundID.Item4, player.Center);
    }

    internal bool CanManage(Player player) =>
        Main.netMode != NetmodeID.MultiplayerClient && player.active && !player.dead && NPC.active &&
        Vector2.DistanceSquared(player.Center, NPC.Center) <= 320 * 320;

    public override bool CanChat() => true;
    public override string GetChat() => CombatText.Get("Talk");

    public override void SetChatButtons(ref string button, ref string button2)
    {
        button = CombatText.Get("Manage");
        button2 = CombatText.Get("Recall");
    }

    public override void OnChatButtonClicked(bool firstButton, ref string shop)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            Network.Request($"{NPC.whoAmI} {(firstButton ? "status" : "recall")}");
            if (firstButton) Main.npcChatText = CombatText.Get("MultiplayerHelp", NPC.whoAmI);
            return;
        }
        if (!CanManage(Main.LocalPlayer))
            return;
        if (firstButton)
            ModContent.GetInstance<CombatManagementSystem>().Open(this);
        else
            ModContent.GetInstance<CombatManagementSystem>().RequestRecall(this);
    }

    public override void AI()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            tick = tick == int.MaxValue ? 0 : tick + 1;
            for (int hand = 0; hand < swings.Length; hand++)
                if (swings[hand] > 0) swings[hand]--;
            return;
        }
        Player player = Main.LocalPlayer;
        if (Main.netMode == NetmodeID.Server)
        {
            if (++syncTicks >= 30) { syncTicks = 0; NPC.netUpdate = true; }
            int nearest = Player.FindClosest(NPC.position, NPC.width, NPC.height);
            player = Main.player[nearest];
            foreach (Player candidate in Main.ActivePlayers)
                if (candidate.name == FollowName) { player = candidate; break; }
            if (!player.active || player.dead) { Array.Clear(swings); NPC.velocity = Vector2.Zero; return; }
        }
        bool managing = player.talkNPC == NPC.whoAmI ||
            (!Main.dedServ && ModContent.GetInstance<CombatManagementSystem>().IsOpenFor(this));
        if (phaseTicks > 0 && (!Escorting(player) || Kit.Disabled || managing)) EndPhase();
        NPC.friendlyRegen = 0;
        if (!initialized)
        {
            Anchor = Bound(NPC.Center);
            Prepare();
        }

        tick = tick == int.MaxValue ? 0 : tick + 1;
        if (pulseTicks > 0) pulseTicks--;
        if (lastCombat > 0) lastCombat--;
        if (hurtCooldown > 0) hurtCooldown--;
        for (int i = 0; i < cooldown.Length; i++)
        {
            if (cooldown[i] > 0) cooldown[i]--;
            if (swings[i] > 0) swings[i]--;
        }

        // Repair runs during dialogue and management, even if enemies stay nearby.
        if (Kit.Disabled)
        {
            NPC.velocity = Vector2.Zero;
            Kit.RepairTicks = ChipRules.AdvanceRepair(Kit.RepairTicks, Kit.Level(ChipBranch.Repair));
            if (Kit.RepairTicks > 0)
                return;
            Kit.Durability = MaxDurability;
            Status = CombatStatus.Ready;
            hurtCooldown = 60;
        }

        // Hold position from the first right-click through the handoff to Manage.
        if (managing)
        {
            Array.Clear(swings);
            NPC.velocity = Vector2.Zero;
            return;
        }
        PassiveRecovery(player);

        bool escort = Escorting(player);
        Vector2 home = escort ? formationHome ?? EscortHome(player) : Anchor;
        bool catchingUp = CatchUp(player, home, escort);
        if (!catchingUp && tick % ScanCadence == 1)
            SelectTargets(home, player);
        NPC? main = TargetFor(0), off = Kit.WeaponCount > 1 ? TargetFor(1) : null;
        int driver = (leadHand == 0 ? main : off) != null ? leadHand : 1 - leadHand;
        NPC? enemy = driver == 0 ? main : off;
        if (catchingUp || enemy != null) EndSweep();
        if (!catchingUp)
        {
            if (enemy != null || !SweepLoot(player, home, escort, Main.GameUpdateCount))
                Move(player, home, enemy);
            for (int hand = 0; hand < Kit.WeaponCount; hand++)
            {
                if (swings[hand] > 0) continue;
                NPC? focus = hand == 0 ? main : off;
                // Keep the last direction during retraction instead of snapping across the body.
                if (focus == null && extension[hand] > 0) continue;
                mountSides[hand] = focus == null ? facing : MountSide(focus);
                aims[hand] = focus == null ? new Vector2(facing, 0)
                    : (focus.Center - Muzzle(hand, focus)).SafeNormalize(new Vector2(facing, 0));
            }
            KeepSpacing();
        }
        if (tick % 6 == 1) CheckHazards(player);
        if (Kit.Disabled)
            return;
        Status = enemy is null ? CombatStatus.Ready : CombatStatus.Fighting;
        if (!catchingUp && player.active && !player.dead)
            Attack(enemy, player);
        else Array.Clear(swings);
        if (Status == CombatStatus.Ready && Kit.Durability < MaxDurability * .35f)
            Status = CombatStatus.Damaged;
    }

    private bool ValidTarget(int index) =>
        index >= 0 && index < Main.maxNPCs && Main.npc[index].active && Main.npc[index].CanBeChasedBy(NPC) && !Main.npc[index].friendly;

    private bool Escorting(Player player) =>
        Kit.Mode == CombatMode.Escort && (Main.netMode == NetmodeID.SinglePlayer || player.name == FollowName) && player.active && !player.dead;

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
            Array.Fill(targets, -1);
            return true;
        }
        if (phaseTicks == 0)
        {
            bool blocked = !Collision.CanHitLine(NPC.Center, 1, 1, player.Center, 1, 1) ||
                ((NPC.collideX || NPC.collideY) && distance > 80 * 80);
            blockedTicks = blocked && !flight.Detouring ? blockedTicks + 1 : 0;
            if (blockedTicks < 18 || !ClearAt(home))
                return false;
            phaseExit = home;
            phaseTicks = 60;
            Array.Fill(targets, -1);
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

    private void GlideTo(Vector2 point, float speedLimit = 24f)
    {
        NPC.velocity = ReturnVelocity(point - NPC.Center, NPC.velocity, speedLimit);
    }

    // Keep forward momentum only. Brake in the remaining distance, including the last step.
    private static Vector2 ReturnVelocity(Vector2 delta, Vector2 velocity, float speedLimit)
    {
        float distance = delta.Length();
        if (distance <= 1f) return delta;
        Vector2 direction = delta / distance;
        float forward = Math.Max(0f, Vector2.Dot(velocity, direction));
        float acceleration = Math.Clamp(distance / 160f, .48f, 1.5f);
        float speed = Math.Min(speedLimit, Math.Min(forward + acceleration, MathF.Sqrt(2f * distance)));
        return direction * Math.Min(distance, speed);
    }

    private NPC? TargetFor(int hand) => ValidTarget(targets[hand]) ? Main.npc[targets[hand]] : null;

    private float Leash => Kit.Mode == CombatMode.Guard ? 88f :
        Kit.Mode == CombatMode.Escort ? 180f : Kit.PatrolTiles * 16f;

    private WeaponKind ReadyKind(int hand)
    {
        if (hand >= Kit.WeaponCount) return WeaponKind.Unsupported;
        Item item = Kit.Items[hand];
        WeaponKind kind = CombatWeapon.For(item);
        return kind == WeaponKind.Ranged && item.useAmmo != AmmoID.None && CombatWeapon.AmmoSlot(Kit, item) < 0
            ? WeaponKind.Unsupported : kind;
    }

    private void SelectTargets(Vector2 home, Player player)
    {
        // Only ranking follows the protected player. Range and visibility stay on the chassis.
        Vector2 origin = Kit.Priority == TargetPriority.Nearest && Escorting(player)
            ? player.Center : NPC.Center;
        WeaponKind a = ReadyKind(0), b = ReadyKind(1);
        // Keep an unarmed target for the chassis pulse when both hands are empty.
        int first = a == WeaponKind.Unsupported && b != WeaponKind.Unsupported ? 1 : 0;
        leadHand = first;
        int second = 1 - first;
        targets[first] = SelectTarget(home, origin, first, -1);
        targets[second] = a != WeaponKind.Unsupported && b != WeaponKind.Unsupported
            ? SelectTarget(home, origin, second, targets[first]) : -1;
    }

    private int SelectTarget(Vector2 home, Vector2 origin, int hand, int reserved)
    {
        const float radius = 400f;
        int best = -1, shared = -1;
        float score = float.MaxValue;
        foreach (NPC enemy in Main.ActiveNPCs)
        {
            if (!ValidTarget(enemy.whoAmI))
                continue;
            float distance = Vector2.DistanceSquared(NPC.Center, enemy.Center);
            if (distance > radius * radius || Vector2.DistanceSquared(home, enemy.Center) > (radius + 120) * (radius + 120))
                continue;
            if (!Visible(enemy) || (DualMounts && !Collision.CanHitLine(Muzzle(hand, enemy), 1, 1, enemy.Center, 1, 1)))
                continue;
            // Split only when the alternative can be engaged. Preserve explicit boss focus.
            if (enemy.whoAmI == reserved)
            {
                if (Kit.Priority == TargetPriority.Boss && enemy.boss) return reserved;
                shared = reserved;
                continue;
            }
            float value = Vector2.DistanceSquared(origin, enemy.Center);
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
        return best >= 0 ? best : shared;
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
        bool blade = enemy != null && ReadyKind(TargetFor(leadHand) == enemy ? leadHand : 1 - leadHand) == WeaponKind.Blade;
        if (enemy is not null)
        {
            Vector2 offset = NPC.Center - enemy.Center;
            float standoff = blade ? 32f + Math.Min(enemy.width, enemy.height) * .5f : 154f;
            goal = enemy.Center + offset.SafeNormalize(Vector2.UnitX) * standoff;
            float leash = blade ? Math.Max(Leash, Kit.Mode == CombatMode.Escort ? 320f : 400f) : Leash;
            Vector2 delta = goal - home;
            if (delta.LengthSquared() > leash * leash)
                goal = home + delta.SafeNormalize(Vector2.Zero) * leash;
            if (Math.Abs(offset.X) > 1f) facing = offset.X > 0 ? -1 : 1;
        }
        else if (Math.Abs(NPC.velocity.X) > .5f)
        {
            facing = NPC.velocity.X < 0 ? -1 : 1;
        }

        bool escort = Escorting(player);
        bool following = escort && (enemy is null || player.velocity.Y > 2 ||
            Vector2.DistanceSquared(player.Center, NPC.Center) > (blade ? 400 * 400 : 200 * 200));
        goal = Bound(following ? home : goal);
        float maxSpeed = Kit.Mode == CombatMode.Patrol && enemy is null
            ? 1.25f
            : Kit.Tier == 3 ? 7.8f : 5.8f;
        bool routed = flight.TryStep(NPC, goal, out Vector2 waypoint);
        if (routed && (flight.Detouring || following || enemy is null))
        {
            GlideTo(waypoint, following ? 24f : maxSpeed);
            if (enemy is null && Math.Abs(NPC.velocity.X) > .5f)
                facing = Math.Sign(NPC.velocity.X);
            return;
        }
        // Keep the existing short obstacle recovery if a moving destination is
        // inside terrain, or the local search could not reach it within budget.
        Vector2 velocity = (goal - NPC.Center) * .065f;
        if (velocity.LengthSquared() > maxSpeed * maxSpeed)
            velocity = velocity.SafeNormalize(Vector2.Zero) * maxSpeed;
        if (!escort && NPC.collideX && Math.Abs(goal.X - NPC.Center.X) > 10)
            velocity.Y = Math.Min(velocity.Y, -2.5f);
        NPC.velocity = Vector2.Lerp(NPC.velocity, velocity, .2f);
    }

    private void CheckHazards(Player player)
    {
        if (hurtCooldown > 0)
            return;
        if (NPC.lavaWet && !HasPotion(player, BuffID.ObsidianSkin))
        {
            Hurt(player, 45, 0);
            return;
        }
        foreach (NPC hostile in Main.ActiveNPCs)
        {
            if (hostile.friendly || hostile.damage <= 0 || !hostile.Hitbox.Intersects(NPC.Hitbox))
                continue;
            Hurt(player, hostile.damage, Math.Sign(NPC.Center.X - hostile.Center.X), Item.NPCtoBanner(hostile.BannerID()));
            return;
        }
        foreach (Projectile shot in Main.ActiveProjectiles)
        {
            if (!shot.hostile || shot.damage <= 0 || !shot.Hitbox.Intersects(NPC.Hitbox))
                continue;
            Hurt(player, shot.damage, Math.Sign(shot.velocity.X), shot.bannerIdToRespondTo);
            return;
        }
    }

    private void Hurt(Player player, int damage, int direction, int banner = 0)
    {
        int armor = Kit.Level(ChipBranch.Armor);
        int defense = armor * 10 + (HasPotion(player, BuffID.Ironskin) ? 8 : 0);
        float taken = BannerBonus.For(player, FollowName, banner).Received;
        int loss = (int)(Math.Min(damage, 1000) * taken) - defense;
        if (HasPotion(player, BuffID.Endurance)) loss = (int)(loss * .9f);
        Kit.Durability = Math.Max(0, Kit.Durability - Math.Max(1, loss));
        if (armor < 2)
            NPC.velocity.X += direction * 2f;
        lastCombat = 180;
        hurtCooldown = 18;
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
        Array.Fill(targets, -1);
        Array.Clear(swings);
        repairCredit = 0;
        Kit.RepairTicks = Kit.RepairDuration;
        Kit.Durability = 0;
        Status = CombatStatus.Disabled;
    }

    private void PassiveRecovery(Player player)
    {
        if (Kit.Durability >= MaxDurability)
            return;
        if (HasPotion(player, BuffID.Regeneration)) repairCredit += 2f / 60f;
        float percent = ChipRules.Recovery(Kit.RecoveryPercent, Kit.Level(ChipBranch.Repair), lastCombat > 0);
        repairCredit += MaxDurability * percent / 6000f;
        int amount = (int)repairCredit;
        Kit.Durability = Math.Min(MaxDurability, Kit.Durability + amount);
        repairCredit -= amount;
    }
}
