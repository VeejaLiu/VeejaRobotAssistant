using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace VeejaRobotAssistant.Content.Combat;

public sealed partial class CombatSentinel
{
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
            bool needsAmmo = kind == WeaponKind.Ranged && weapon.useAmmo != AmmoID.None;
            int ammoSlot = needsAmmo ? CombatWeapon.AmmoSlot(Kit, weapon, out reloadInto) : -1;
            if (needsAmmo && ammoSlot < 0)
                continue;
            anyAmmo = true;
            NPC? enemy = TargetFor(hand);
            if (enemy is null || !enemy.active || cooldown[hand] > 0)
                continue;
            Item? ammo = ammoSlot < 0 ? null : Kit.Items[ammoSlot];
            bool line = Visible(enemy);
            bool storm = weapon.type == ItemID.DaedalusStormbow;
            bool handStrike = kind.IsCloseRange();
            bool piercing = kind == WeaponKind.Magic && weapon.type == ItemID.Vilethorn && Kit.Has<Sonar>() && !line;
            if (!line && !piercing && !(storm && Kit.Has<Sonar>()))
                continue;
            int fire = Kit.Level(ChipBranch.Fire);
            bool magicSpec = kind == WeaponKind.Magic && Kit.Has<MagicModule>();
            float distance = DistanceTo(enemy, NPC.Center);
            if (handStrike && distance > Reach(kind))
                continue;
            if (piercing && distance > 150)
                continue;
            float boost = 1f + .05f * fire + (magicSpec ? .10f : 0f);
            int damage = Math.Max(1, (int)Math.Round((weapon.damage + (ammo?.damage ?? 0)) * Kit.DamageScale * boost));
            int crit = Math.Clamp(weapon.crit + (fire >= 2 ? 10 : 0), 0, 100);
            int armor = weapon.ArmorPenetration + (fire == 3 ? 10 : 0);
            float knockback = weapon.knockBack + (ammo?.knockBack ?? 0);
            float speed = Math.Clamp(weapon.shootSpeed + (ammo?.shootSpeed ?? 0), 3f, 32f) * (fire == 3 ? 1.25f : 1f);
            Vector2 muzzle = Muzzle(hand, enemy);
            Vector2 position = enemy.Center;
            if (!handStrike && (Kit.Tier > 1 || fire >= 2))
            {
                float leadTicks = Math.Min(Vector2.Distance(muzzle, position) / speed, 24f);
                position += enemy.velocity * leadTicks;
                if (!piercing && !Collision.CanHitLine(muzzle, 1, 1, position, 1, 1))
                    position = enemy.Center;
            }
            if (storm)
            {
                muzzle = enemy.Center + new Vector2(0, -160);
                if (!OpenAbove(enemy))
                    continue;
            }
            Vector2 direction = (position - muzzle).SafeNormalize(aims[hand]);
            if (fire == 0 && (kind is WeaponKind.Ranged or WeaponKind.Thrown))
                direction = direction.RotatedBy(Main.rand.NextFloat(-.045f, .045f));

            int shotType = weapon.type == ItemID.Vilethorn ? (piercing ? ModContent.ProjectileType<CombatPhaseBolt>() : ModContent.ProjectileType<CombatSpark>()) : CombatWeapon.ProjectileFor(weapon, ammo);
            if (handStrike)
            {
                BeginSwing(hand, kind, weapon, muzzle, enemy, damage, armor, crit, knockback);
                if (kind == WeaponKind.Melee && weapon.shoot > ProjectileID.None)
                    Spawn(player, muzzle, direction * Math.Max(9f, speed), shotType, Math.Max(1, damage / 2), knockback, armor, crit);
            }
            else
            {
                if (!piercing && !Collision.CanHitLine(muzzle, 1, 1, enemy.Center, 1, 1))
                    continue;
                if (kind == WeaponKind.Boomerang)
                {
                    // The disc starts returning after 19 outward steps. Cover the ranged hover distance.
                    speed = Math.Max(speed, 10f);
                    shotType = ModContent.ProjectileType<CombatReturnDisc>();
                }
                if (shotType == ModContent.ProjectileType<CombatSpark>() && weapon.type != ItemID.Vilethorn)
                    speed = Math.Max(12f, speed);
                if (!Spawn(player, muzzle, direction * speed, shotType, damage, knockback, armor, crit))
                    continue;
            }

            // Commit the transfer only after a successful shot. Keep the original item and its metadata.
            if (reloadInto >= 0)
                (Kit.Items[ammoSlot], Kit.Items[reloadInto]) = (Kit.Items[reloadInto], Kit.Items[ammoSlot]);
            if (ammo is not null && CombatWeapon.ShouldConsume(weapon, ammo, Kit.Level(ChipBranch.Supply)))
                Spend(ammo);
            if (kind == WeaponKind.Thrown && weapon.consumable)
                Spend(weapon);
            // Preserve the normal single-weapon floor after upgrading. Only two usable
            // ranged weapons share the tighter rate cap; a dry offhand does not slow fire.
            int minimum = kind == WeaponKind.Boomerang ? 56 : kind == WeaponKind.Ranged && HasDualRangedLoadout() ? 16 : 12;
            float effectiveTime = Math.Max(weapon.useTime, weapon.useAnimation) * Kit.Cadence / (fire == 3 ? 1.15f : 1f);
            cooldown[hand] = Math.Max(minimum, (int)Math.Ceiling(effectiveTime));
            mountSides[hand] = MountSide(enemy);
            if (!storm) aims[hand] = direction;
            swings[hand] = handStrike ? SwingDuration(kind) : 10;
            cooldown[hand] = Math.Max(cooldown[hand], swings[hand]);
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
            (first.useAmmo == AmmoID.None || CombatWeapon.AmmoSlot(Kit, first) >= 0) &&
            (second.useAmmo == AmmoID.None || CombatWeapon.AmmoSlot(Kit, second) >= 0);
    }

    private bool DualMounts => Kit.WeaponCount == 2 && !Kit.Items[0].IsAir && !Kit.Items[1].IsAir;

    private Vector2 Mount(int hand, int side) => NPC.Center + (DualMounts
        ? new Vector2(18 * side, hand == 0 ? -12 : 12)
        : new Vector2(13 * side, 0));

    private int MountSide(NPC enemy) => DualMounts && Math.Abs(enemy.Center.X - NPC.Center.X) > 1f
        ? Math.Sign(enemy.Center.X - NPC.Center.X) : facing;

    private Vector2 Muzzle(int hand, NPC enemy) => Mount(hand, MountSide(enemy));

    private bool Spawn(Player player, Vector2 origin, Vector2 velocity, int type, int damage, float knockback, int armor, int crit, bool pulse = false)
    {
        if (type <= 0 || !player.active || player.dead)
            return false;
        int index = Projectile.NewProjectile(NPC.GetSource_FromAI(), origin, velocity, type, damage, knockback, Main.dedServ ? Main.myPlayer : player.whoAmI);
        if ((uint)index >= (uint)Main.maxProjectiles)
            return false;
        Projectile shot = Main.projectile[index];
        shot.DamageType = DamageClass.Default;
        shot.ArmorPenetration = armor;
        shot.CritChance = crit;
        if (pulse && shot.ModProjectile is CombatSpark spark)
            spark.InitializePulse(this);
        if (shot.ModProjectile is CombatReturnDisc disc)
            disc.Initialize(NPC.whoAmI);
        shot.friendly = true;
        shot.hostile = false;
        return true;
    }
}
