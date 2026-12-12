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
    private const int RebootTicks = 600;
    private const int ScanCadence = 12;
    internal CombatLoadout Kit { get; private set; } = new();
    internal CombatStatus Status { get; private set; }
    internal Vector2 Anchor { get; private set; }
    private readonly int[] cooldown = new int[2];
    private Vector2 aim = Vector2.UnitX;
    private static readonly Vector2[] EscortLandingOffsets = [Vector2.Zero, new(48, -24), new(-48, -24), new(0, -64)];
    private int tick, target = -1, facing = 1, patrol = 1, firing, lastCombat, hurtCooldown, reboot;
    private float repairCredit;
    private bool charger, sunlight, initialized;

    internal float MaxCharge => (Kit.Tier == 1 ? 120f : Kit.Tier == 2 ? 220f : 360f) *
        (Kit.Level(ChipBranch.Power) switch { 1 => 1.5f, 2 => 2f, 3 => 3f, _ => 1f });
    internal int MaxDurability => (int)((Kit.Tier == 1 ? 150 : Kit.Tier == 2 ? 260 : 400) *
        (1 + .4f * Kit.Level(ChipBranch.Armor)));

    public override void SetStaticDefaults() => Main.npcFrameCount[Type] = 16;

    public override void SetDefaults()
    {
        NPC.width = 32;
        NPC.height = 30;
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

    internal void Deploy(CombatLoadout source, Player player)
    {
        Kit = source.Clone();
        Kit.ChestX = Kit.ChestY = -1; // World coordinates are not portable.
        NPC.Center = player.Center;
        Anchor = NPC.Center - new Vector2(0, 14);
        Prepare();
    }

    private void Prepare()
    {
        Kit.Charge = Kit.Charge < 0 ? MaxCharge : Math.Min(Kit.Charge, MaxCharge);
        Kit.Durability = Kit.Durability < 0 ? MaxDurability : Math.Min(Kit.Durability, MaxDurability);
        reboot = Kit.Disabled ? RebootDuration() : 0;
        initialized = true;
    }

    private int RebootDuration() => Kit.Level(ChipBranch.Armor) == 3 ? RebootTicks * 2 / 5 : RebootTicks;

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
        if (lastCombat > 0) lastCombat--;
        if (hurtCooldown > 0) hurtCooldown--;
        for (int i = 0; i < cooldown.Length; i++)
            if (cooldown[i] > 0) cooldown[i]--;

        // An open window must not mutate slots under the cursor, drain ammo, or drift away.
        if (ModContent.GetInstance<CombatManagementSystem>().IsOpenFor(this))
        {
            NPC.velocity = Vector2.Zero;
            return;
        }
        PassiveRecovery();
        if (Kit.Disabled || Kit.Charge < .2f)
        {
            Status = Kit.Disabled ? CombatStatus.Disabled : CombatStatus.Battery;
            NPC.velocity = new Vector2(NPC.velocity.X * .85f, Math.Min(2.2f, NPC.velocity.Y + .18f));
            if (!Kit.Disabled && tick % 6 == 1) CheckHazards();
            return;
        }

        Vector2 home = Home(player);
        if (tick % ScanCadence == 1)
            target = SelectTarget(home);
        else if (!ValidTarget(target))
            target = -1;
        NPC? enemy = ValidTarget(target) ? Main.npc[target] : null;
        Move(player, home, enemy);
        if (tick % 6 == 1) CheckHazards();
        if (Kit.Disabled)
            return;
        Kit.Charge = Math.Max(0f, Kit.Charge - (Kit.Mode == CombatMode.Patrol ? .003f : .0015f));
        Status = enemy is null ? CombatStatus.Ready : CombatStatus.Fighting;
        Attack(enemy, player);
        if (Status == CombatStatus.Ready && Kit.Durability < MaxDurability * .35f)
            Status = CombatStatus.Damaged;

        if (tick % 60 == 1)
            Resupply(player);
    }

    private bool ValidTarget(int index) =>
        index >= 0 && index < Main.maxNPCs && Main.npc[index].active && Main.npc[index].CanBeChasedBy(NPC) && !Main.npc[index].friendly;

    private Vector2 Home(Player player)
    {
        if (Kit.Mode == CombatMode.Escort && player.active && !player.dead)
            return Bound(player.Center + new Vector2(-player.direction * 56f, -48f));
        return Anchor;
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
        // Always look for an unoccupied destination before an escort catch-up teleport.
        if (Kit.Mode == CombatMode.Escort && player.active && !player.dead &&
            Vector2.DistanceSquared(NPC.Center, player.Center) > 850 * 850)
        {
            foreach (Vector2 offset in EscortLandingOffsets)
            {
                Vector2 point = Bound(home + offset);
                if (Collision.SolidCollision(point - NPC.Size * .5f, NPC.width, NPC.height))
                    continue;
                NPC.Center = point;
                NPC.velocity = Vector2.Zero;
                return;
            }
        }
        Vector2 goal = home;
        if (Kit.Mode == CombatMode.Patrol)
        {
            goal.X += patrol * Kit.PatrolTiles * 16;
            if (Math.Abs(goal.X - NPC.Center.X) < 24 || (NPC.collideX && tick % 60 == 1))
                patrol = -patrol;
        }
        if (enemy is not null)
        {
            bool closeWeapon = CombatWeapon.For(Kit.Items[0]) is WeaponKind.Melee or WeaponKind.Spear or WeaponKind.Whip;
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

        goal = Bound(goal + new Vector2(0, (float)Math.Sin(tick * .07f) * 4));
        Vector2 velocity = (goal - NPC.Center) * .065f;
        float maxSpeed = Kit.Tier == 3 ? 7.8f : 5.8f;
        if (velocity.LengthSquared() > maxSpeed * maxSpeed)
            velocity = velocity.SafeNormalize(Vector2.Zero) * maxSpeed;
        if (NPC.collideX && Math.Abs(goal.X - NPC.Center.X) > 10)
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
        Kit.Disabled = true;
        Kit.Durability = 0;
        Status = CombatStatus.Disabled;
        reboot = RebootDuration();
    }

    private void PassiveRecovery()
    {
        if (tick % 60 == 1)
        {
            charger = NearCharger();
            sunlight = Kit.Has<Solar>() && HasSun();
        }

        if (charger)
            Kit.Charge += .38f;
        if (sunlight && Kit.Has<Solar>())
            Kit.Charge += .11f;
        if (Kit.Level(ChipBranch.Power) == 3 && lastCombat == 0)
            Kit.Charge += .50f;
        Kit.Charge = Math.Min(Kit.Charge, MaxCharge);

        if (Kit.Disabled)
        {
            if (NearHazard())
                return;
            if (reboot > 0)
                reboot--;
            if (reboot <= 0)
            {
                Kit.Disabled = false;
                Kit.Durability = Math.Max(1, MaxDurability / 3);
            }
            return;
        }

        int armor = Kit.Level(ChipBranch.Armor);
        if (Kit.Durability >= MaxDurability || (armor < 3 && lastCombat > 0))
            return;
        repairCredit += MaxDurability * (armor == 3 ? .02f / 60f : Kit.Tier >= 2 ? .01f / 60f : .004f / 60f);
        int amount = (int)repairCredit;
        Kit.Durability = Math.Min(MaxDurability, Kit.Durability + amount);
        repairCredit -= amount;
    }

    private bool NearHazard()
    {
        if (NPC.lavaWet && Kit.Level(ChipBranch.Armor) == 0)
            return true;
        foreach (NPC enemy in Main.ActiveNPCs)
            if (ValidTarget(enemy.whoAmI) && Vector2.DistanceSquared(enemy.Center, NPC.Center) < 112 * 112)
                return true;
        return false;
    }

    private bool NearCharger()
    {
        Point point = NPC.Center.ToTileCoordinates();
        int type = ModContent.TileType<CombatChargerTile>();
        for (int x = point.X - 7; x <= point.X + 7; x++)
        for (int y = point.Y - 7; y <= point.Y + 7; y++)
        {
            if (!WorldGen.InWorld(x, y, 1) || (x - point.X) * (x - point.X) + (y - point.Y) * (y - point.Y) > 49)
                continue;
            Tile tile = Framing.GetTileSafely(x, y);
            if (tile.HasTile && !tile.IsActuated && tile.TileType == type)
                return true;
        }
        return false;
    }

    private bool HasSun()
    {
        Point point = NPC.Center.ToTileCoordinates();
        if (!Main.dayTime || point.Y >= Main.worldSurface || !WorldGen.InWorld(point.X, point.Y, 1))
            return false;
        for (int y = point.Y - 1; y > 9; y--)
        {
            Tile tile = Framing.GetTileSafely(point.X, y);
            if (tile.HasTile && !tile.IsActuated && Main.tileSolid[tile.TileType] && !Main.tileSolidTop[tile.TileType])
                return false;
        }
        return true;
    }
}
