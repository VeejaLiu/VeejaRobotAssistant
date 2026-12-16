using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace VeejaRobotAssistant.Content.Robots.Combat;

public sealed partial class CombatSentinel
{
    // A nearby player can keep an unattended patrol running, but cannot lend it buffs.
    private bool HasPotion(Player player, int buff) =>
        player.active && !player.dead && (Main.netMode == NetmodeID.SinglePlayer || player.name == FollowName) &&
        player.HasBuff(buff);

    private void Attack(NPC? fallback, Player player)
    {
        if (!player.active || player.dead) return;
        bool compatible = false, anyWeapon = false, anyAmmo = false, fired = false;
        for (int hand = 0; hand < Kit.WeaponCount; hand++)
        {
            Item weapon = Kit.Items[hand];
            if (weapon.IsAir)
                continue;
            anyWeapon = true;
            WeaponKind kind = CombatWeapon.For(weapon);
            if (kind == WeaponKind.Unsupported)
                continue;
            compatible = true;
            int reloadInto = -1;
            bool needsAmmo = kind == WeaponKind.Ranged;
            int ammoSlot = needsAmmo ? CombatWeapon.AmmoSlot(Kit, weapon, out reloadInto) : -1;
            if (needsAmmo && ammoSlot < 0)
                continue;
            anyAmmo = true;
            NPC? enemy = TargetFor(hand);
            if (enemy is null || !enemy.active || cooldown[hand] > 0)
                continue;
            Item? ammo = ammoSlot < 0 ? null : Kit.Items[ammoSlot];
            Vector2 muzzle = Muzzle(hand, enemy);
            if (!Visible(enemy) || !Collision.CanHitLine(muzzle, 1, 1, enemy.Center, 1, 1))
                continue;
            int fire = Kit.Level(ChipBranch.Fire);
            bool magicSpec = kind == WeaponKind.Magic && Kit.Has<MagicModule>();
            float boost = 1f + .05f * fire + (magicSpec ? .10f : 0f);
            bool archery = (weapon.useAmmo == AmmoID.Arrow || weapon.useAmmo == AmmoID.Stake) && HasPotion(player, BuffID.Archery);
            float potion = HasPotion(player, BuffID.Wrath) ? 1.10f : 1f;
            if (kind == WeaponKind.Magic && HasPotion(player, BuffID.MagicPower)) potion += .20f;
            boost *= archery ? potion * 1.1f : potion;
            int damage = Math.Max(1, (int)Math.Round((weapon.damage + (ammo?.damage ?? 0)) * Kit.DamageScale * boost));
            int crit = Math.Clamp(weapon.crit + (HasPotion(player, BuffID.Rage) ? 10 : 0) + (fire >= 2 ? 10 : 0), 0, 100);
            int armor = weapon.ArmorPenetration + (fire == 3 ? 10 : 0);
            float knockback = weapon.knockBack + (ammo?.knockBack ?? 0);
            float speed = Math.Clamp(weapon.shootSpeed + (ammo?.shootSpeed ?? 0), 3f, 32f) * (fire == 3 ? 1.25f : 1f);
            if (archery && speed < 20f) speed = Math.Min(20f, speed * 1.2f);
            Vector2 position = enemy.Center;
            if (Kit.Tier > 1 || fire >= 2)
            {
                float leadTicks = Math.Min(Vector2.Distance(muzzle, position) / speed, 24f);
                position += enemy.velocity * leadTicks;
                if (!Collision.CanHitLine(muzzle, 1, 1, position, 1, 1))
                    position = enemy.Center;
            }
            Vector2 direction = (position - muzzle).SafeNormalize(aims[hand]);
            if (fire == 0 && kind == WeaponKind.Ranged)
                direction = direction.RotatedBy(Main.rand.NextFloat(-.045f, .045f));

            int shotType = CombatWeapon.ShotType(weapon, ammo);
            if (!FireVolley(weapon.type, player, muzzle, direction * speed, shotType, damage, knockback, armor, crit))
                continue;

            // Commit the transfer only after a successful shot. Keep the original item and its metadata.
            if (reloadInto >= 0)
                (Kit.Items[ammoSlot], Kit.Items[reloadInto]) = (Kit.Items[reloadInto], Kit.Items[ammoSlot]);
            if (ammo is not null && CombatWeapon.ShouldConsume(weapon, ammo, Kit.Level(ChipBranch.Supply),
                HasPotion(player, BuffID.AmmoReservation)))
                Spend(ammo);
            // Preserve the normal single-weapon floor after upgrading. Only two usable
            // ranged weapons share the tighter rate cap; a dry offhand does not slow fire.
            int minimum = kind == WeaponKind.Ranged && HasDualRangedLoadout() ? 16 : 12;
            float effectiveTime = Math.Max(weapon.useTime, weapon.useAnimation) * Kit.Cadence / (fire == 3 ? 1.15f : 1f);
            cooldown[hand] = Math.Max(minimum, (int)Math.Ceiling(effectiveTime));
            mountSides[hand] = MountSide(enemy);
            aims[hand] = direction;
            swings[hand] = 10;
            if (Main.dedServ) NPC.netUpdate = true;
            lastCombat = 180;
            fired = true;
            SoundEngine.PlaySound(weapon.UseSound ?? SoundID.Item1, NPC.Center);
        }
        if (fired)
            return;
        if (!anyWeapon || (compatible && !anyAmmo))
        {
            Status = CombatStatus.Empty;
            NPC? enemy = fallback;
            if (enemy is not null && Visible(enemy) && cooldown[0] == 0 &&
                Vector2.DistanceSquared(NPC.Center, enemy.Center) < 200 * 200 &&
                Spawn(player, Muzzle(0, enemy), (enemy.Center - Muzzle(0, enemy)).SafeNormalize(aims[0]) * 5f,
                    ModContent.ProjectileType<CombatSpark>(), 4, 0, 0, 0, pulse: true))
            {
                SoundEngine.PlaySound(SoundID.Item12 with { Volume = .45f, Pitch = .35f }, NPC.Center);
                cooldown[0] = 70;
                swings[0] = 8;
                lastCombat = 180;
            }
        }
        else if (!compatible)
            Status = CombatStatus.Unsupported;
    }

    private bool HasDualRangedLoadout()
    {
        if (Kit.WeaponCount < 2)
            return false;
        Item first = Kit.Items[0], second = Kit.Items[1];
        return CombatWeapon.For(first) == WeaponKind.Ranged && CombatWeapon.For(second) == WeaponKind.Ranged &&
            CombatWeapon.AmmoSlot(Kit, first) >= 0 && CombatWeapon.AmmoSlot(Kit, second) >= 0;
    }

    private bool DualMounts => Kit.WeaponCount == 2 &&
        CombatWeapon.For(Kit.Items[0]) != WeaponKind.Unsupported &&
        CombatWeapon.For(Kit.Items[1]) != WeaponKind.Unsupported;

    private Vector2 Mount(int hand, int side) => NPC.Center + (DualMounts
        ? new Vector2(18 * side, hand == 0 ? -12 : 12)
        : new Vector2(13 * side, 0));

    private int MountSide(NPC enemy) => DualMounts && Math.Abs(enemy.Center.X - NPC.Center.X) > 1f
        ? Math.Sign(enemy.Center.X - NPC.Center.X) : facing;

    private Vector2 Muzzle(int hand, NPC enemy) => Mount(hand, MountSide(enemy));

    // One trigger pull, one ammo decision. Terraria owns every projectile's AI and drawing.
    private bool FireVolley(int itemType, Player player, Vector2 origin, Vector2 velocity, int type,
        int damage, float knockback, int armor, int crit)
    {
        int count = itemType switch
        {
            ItemID.ChlorophyteShotbow => 2 + Bonus(3),
            ItemID.Tsunami => 5,
            ItemID.DD2BetsyBow => 6,
            ItemID.PoisonStaff => 3 + Bonus(3),
            ItemID.VenomStaff => 4 + Bonus(3) + Bonus(4) + Bonus(5),
            ItemID.BeeGun => Main.rand.Next(1, 4) + Bonus(6) + Bonus(6),
            ItemID.WaspGun or ItemID.Razorpine => Main.rand.Next(2, 5),
            ItemID.BatScepter => Main.rand.Next(2, 4),
            ItemID.BubbleGun => 3,
            ItemID.Boomstick => Main.rand.Next(3, 5),
            ItemID.Shotgun => Main.rand.Next(4, 6),
            ItemID.TacticalShotgun => 6,
            ItemID.QuadBarrelShotgun => 8,
            ItemID.OnyxBlaster => 4,
            _ => 1
        };

        bool fired = false;
        for (int i = 0; i < count; i++)
        {
            Vector2 shot = velocity;
            Vector2 start = origin;
            float ai0 = 0, ai1 = 0;
            switch (itemType)
            {
                case ItemID.ChlorophyteShotbow:
                    for (int j = 0; j < i; j++) shot += Spread(35, .04f);
                    break;
                case ItemID.Tsunami:
                    start = ClearOrigin(velocity.SafeNormalize(Vector2.UnitX).RotatedBy((i - 2) * MathHelper.Pi / 10) * 40f);
                    break;
                case ItemID.DD2BetsyBow:
                    float offset = i - 2.5f;
                    shot = (velocity * .8f + velocity.SafeNormalize(Vector2.UnitX) * (offset * .5f))
                        .RotatedBy(-Math.Sign(velocity.X) * offset * MathHelper.Pi / 180);
                    break;
                case ItemID.HellwingBow:
                    float speed = velocity.Length();
                    Vector2 drift = (velocity + Spread(100, speed * .0015f)).SafeNormalize(Vector2.UnitX) * speed;
                    ai0 = drift.X;
                    ai1 = drift.Y;
                    shot = (velocity + Spread(40, .03f)) * new Vector2(Main.rand.Next(50, 150), Main.rand.Next(50, 150)) * .01f;
                    shot = (shot + Spread(100, .025f)).SafeNormalize(Vector2.UnitX) * speed;
                    break;
                case ItemID.PoisonStaff:
                case ItemID.VenomStaff:
                case ItemID.Razorpine:
                    bool pine = itemType == ItemID.Razorpine;
                    shot = (velocity + Spread(35, i * (pine ? .025f : .05f))).SafeNormalize(Vector2.UnitX) * velocity.Length();
                    if (pine)
                    {
                        start = ClearOrigin(velocity * ((count - i) * 1.75f));
                        ai0 = Main.rand.Next(10 * (i + 1));
                    }
                    break;
                case ItemID.CrystalStorm: shot += Spread(40, .04f); break;
                case ItemID.BeeGun:
                case ItemID.WaspGun: shot += Spread(35, .02f); break;
                case ItemID.BatScepter: shot += Spread(35, .05f); break;
                case ItemID.BubbleGun: shot += Spread(40, .1f); break;
                case ItemID.Boomstick: shot += Spread(35, .04f); break;
                case ItemID.Shotgun:
                case ItemID.TacticalShotgun: shot += Spread(40, .05f); break;
                case ItemID.QuadBarrelShotgun when i > 0:
                    shot += velocity.SafeNormalize(Vector2.UnitX).RotatedBy(Main.rand.NextFloat(MathHelper.PiOver2))
                        * Main.rand.NextFloatDirection() * 5f;
                    shot = shot.SafeNormalize(Vector2.UnitX) * velocity.Length() + Spread(40, .05f);
                    break;
                case ItemID.OnyxBlaster:
                    float angle = Main.rand.NextFloat(.5f, 1f) * MathHelper.PiOver4 * (i % 2 == 0 ? 1 : -1);
                    shot += velocity.SafeNormalize(Vector2.UnitX).RotatedBy(angle) * Main.rand.NextFloatDirection() * 2f;
                    break;
                case ItemID.Uzi: shot += Spread(30, .03f); break;
                case ItemID.ChainGun: shot += Spread(40, .03f); break;
                case ItemID.SDMG: shot += Spread(40, .005f); break;
                case ItemID.Gatligator:
                    shot += Spread(40, .05f);
                    if (Main.rand.NextBool(3)) shot *= Vector2.One + Spread(30, .02f);
                    break;
                case ItemID.PewMaticHorn:
                    shot += Spread(15, .075f);
                    ai1 = Main.rand.Next(Main.projFrames[type]);
                    break;
            }
            if (!Spawn(player, start, shot, type, damage, knockback, armor, crit, ai0: ai0, ai1: ai1,
                noDrop: itemType is ItemID.Tsunami or ItemID.ChlorophyteShotbow))
                return fired;
            fired = true;
        }
        if (itemType == ItemID.OnyxBlaster)
            Spawn(player, origin, velocity * 1.3f, ProjectileID.BlackBolt, damage * 2, knockback, armor, crit);
        return fired;

        // Keep offset projectiles on this side of walls.
        Vector2 ClearOrigin(Vector2 delta) =>
            Collision.CanHitLine(origin, 1, 1, origin + delta, 1, 1) ? origin + delta : origin;

        static int Bonus(int chance) => Main.rand.NextBool(chance) ? 1 : 0;

        static Vector2 Spread(int range, float scale) =>
            new Vector2(Main.rand.Next(-range, range + 1), Main.rand.Next(-range, range + 1)) * scale;
    }

    private bool Spawn(Player player, Vector2 origin, Vector2 velocity, int type, int damage, float knockback, int armor, int crit, bool pulse = false,
        float ai0 = 0, float ai1 = 0, bool noDrop = false)
    {
        if (type <= 0 || !player.active || player.dead)
            return false;
        int index = Projectile.NewProjectile(NPC.GetSource_FromAI(), origin, velocity, type, damage, knockback, Main.dedServ ? Main.myPlayer : player.whoAmI, ai0, ai1);
        if ((uint)index >= (uint)Main.maxProjectiles)
            return false;
        Projectile shot = Main.projectile[index];
        if (noDrop) shot.noDropItem = true;
        shot.DamageType = DamageClass.Default;
        shot.ArmorPenetration = armor;
        shot.CritChance = crit;
        if (pulse && shot.ModProjectile is CombatSpark spark)
            spark.InitializePulse(this);
        shot.friendly = true;
        shot.hostile = false;
        return true;
    }
}
