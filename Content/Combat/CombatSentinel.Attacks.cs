using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace VeejaRobotAssistant.Content.Combat;

public sealed partial class CombatSentinel
{
    private void Attack(NPC? enemy, Player player)
    {
        if (!player.active || player.dead) return;
        bool charged = true, compatible = false, anyWeapon = false, anyAmmo = false, fired = false;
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
            int ammoSlot = kind == WeaponKind.Ranged ? CombatWeapon.AmmoSlot(Kit, weapon) : -1;
            if (kind == WeaponKind.Ranged && ammoSlot < 0)
                continue;
            anyAmmo = true;
            if (enemy is null || !enemy.active || cooldown[hand] > 0)
                continue;
            Item? ammo = ammoSlot < 0 ? null : Kit.Items[ammoSlot];
            bool line = Visible(enemy);
            bool storm = weapon.type == ItemID.DaedalusStormbow;
            bool handStrike = kind is WeaponKind.Melee or WeaponKind.Spear or WeaponKind.Whip;
            bool piercing = kind == WeaponKind.Magic && weapon.type == ItemID.Vilethorn && Kit.Has<Sonar>() && !line;
            if (!line && !piercing && !(storm && Kit.Has<Sonar>()))
                continue;
            int fire = Kit.Level(ChipBranch.Fire);
            int power = Kit.Level(ChipBranch.Power);
            float flat = handStrike ? 1.6f : 1.1f;
            float energy = kind == WeaponKind.Magic ? 2.5f * weapon.mana : flat + Math.Clamp(weapon.damage, 1, 350) * .032f;
            energy *= kind == WeaponKind.Magic
                ? power switch { 1 => .85f, 2 => .60f, 3 => .50f, _ => 1 }
                : power switch { 2 => .70f, 3 => .50f, _ => 1 };
            bool meleeSpec = handStrike && Kit.Has<MeleeModule>();
            bool magicSpec = kind == WeaponKind.Magic && Kit.Has<MagicModule>();
            if (meleeSpec || magicSpec) energy *= .85f;
            float distance = Vector2.Distance(NPC.Center, new Vector2(Math.Clamp(NPC.Center.X, enemy.Left.X, enemy.Right.X), Math.Clamp(NPC.Center.Y, enemy.Top.Y, enemy.Bottom.Y)));
            float reach = kind == WeaponKind.Spear ? 82f : kind == WeaponKind.Whip ? 98f : 56f;
            if (handStrike && distance > reach * (meleeSpec ? 1.2f : 1f))
                continue;
            if (piercing && distance > 150)
                continue;
            if (Kit.Charge < energy)
            {
                charged = false;
                continue;
            }

            float boost = 1f + .05f * fire + (magicSpec ? .10f : 0f);
            int damage = Math.Max(1, (int)Math.Round((weapon.damage + (ammo?.damage ?? 0)) * Kit.DamageScale * boost));
            int crit = Math.Clamp(weapon.crit + (fire >= 2 ? 10 : 0), 0, 100);
            int armor = weapon.ArmorPenetration + (fire == 3 ? 10 : 0);
            float knockback = weapon.knockBack + (ammo?.knockBack ?? 0);
            float speed = Math.Clamp(weapon.shootSpeed + (ammo?.shootSpeed ?? 0), 3f, 32f) * (fire == 3 ? 1.25f : 1f);
            Vector2 muzzle = Muzzle(hand);
            Vector2 position = enemy.Center;
            if (Kit.Tier > 1 || fire >= 2)
            {
                float leadTicks = Math.Min(Vector2.Distance(muzzle, position) / speed, 24f);
                position += enemy.velocity * leadTicks;
                if (!piercing && !Collision.CanHitLine(muzzle, 1, 1, position, 1, 1))
                    position = enemy.Center;
            }
            if (storm)
            {
                muzzle = enemy.Center + new Vector2(0, -160);
                if (!WorldGen.InWorld((int)muzzle.X / 16, (int)muzzle.Y / 16, 10) ||
                    !Collision.CanHitLine(muzzle, 4, 4, enemy.Center, 2, 2))
                    continue;
            }
            Vector2 direction = (position - muzzle).SafeNormalize(aim);
            if (fire == 0 && (kind is WeaponKind.Ranged or WeaponKind.Thrown))
                direction = direction.RotatedBy(Main.rand.NextFloat(-.045f, .045f));

            int shotType = weapon.type == ItemID.Vilethorn ? (piercing ? ModContent.ProjectileType<CombatPhaseBolt>() : ModContent.ProjectileType<CombatSpark>()) : CombatWeapon.ProjectileFor(weapon, ammo);
            if (handStrike)
            {
                var hit = enemy.GetIncomingStrikeModifiers(DamageClass.Melee, direction.X < 0 ? -1 : 1);
                hit.ArmorPenetration += armor;
                enemy.StrikeNPC(hit.ToHitInfo(damage, Main.rand.Next(100) < crit, knockback));
                if (kind == WeaponKind.Melee && shotType > 0)
                    Spawn(player, muzzle, direction * speed, shotType, Math.Max(1, damage / 2), knockback, armor, crit);
            }
            else
            {
                if (!piercing && !Collision.CanHitLine(muzzle, 1, 1, enemy.Center, 1, 1))
                    continue;
                if (kind == WeaponKind.Boomerang)
                    shotType = ModContent.ProjectileType<CombatReturnDisc>();
                if (!Spawn(player, muzzle, direction * speed, shotType, damage, knockback, armor, crit))
                    continue;
            }

            if (ammo is not null && CombatWeapon.ShouldConsume(weapon, ammo, Kit.Level(ChipBranch.Supply)))
                Spend(ammo);
            if (kind == WeaponKind.Thrown)
                Spend(weapon);
            Kit.Charge -= energy;
            // Preserve the normal single-weapon floor after upgrading. Only two usable
            // ranged weapons share the tighter rate cap; a dry offhand does not slow fire.
            int minimum = kind == WeaponKind.Boomerang ? 56 : kind == WeaponKind.Ranged && HasDualRangedLoadout() ? 16 : 12;
            float effectiveTime = Math.Max(weapon.useTime, weapon.useAnimation) * Kit.Cadence / (fire == 3 ? 1.15f : 1f);
            cooldown[hand] = Math.Max(minimum, (int)Math.Ceiling(effectiveTime));
            if (!storm) aim = direction;
            firing = 10;
            lastCombat = 180;
            fired = true;
            SoundEngine.PlaySound(weapon.UseSound ?? SoundID.Item1, NPC.Center);
        }
        if (fired)
            return;
        if (!anyWeapon || (compatible && !anyAmmo))
        {
            Status = CombatStatus.Empty;
            if (Kit.Emergency && enemy is not null && Visible(enemy) && cooldown[0] == 0 && Kit.Charge >= 3f &&
                Vector2.DistanceSquared(NPC.Center, enemy.Center) < 200 * 200 &&
                Spawn(player, Muzzle(0), aim * 9f, ModContent.ProjectileType<CombatSpark>(), 4, 0, 0, 0))
            {
                Kit.Charge -= 3;
                cooldown[0] = 70;
                firing = 8;
                lastCombat = 180;
            }
        }
        else if (!compatible)
            Status = CombatStatus.Unsupported;
        else if (!charged)
            Status = CombatStatus.Battery;
    }

    private bool HasDualRangedLoadout()
    {
        if (Kit.WeaponCount < 2)
            return false;
        Item first = Kit.Items[0], second = Kit.Items[1];
        return CombatWeapon.For(first) == WeaponKind.Ranged && CombatWeapon.For(second) == WeaponKind.Ranged &&
            CombatWeapon.AmmoSlot(Kit, first) >= 0 && CombatWeapon.AmmoSlot(Kit, second) >= 0;
    }

    private Vector2 Muzzle(int hand) => NPC.Center + new Vector2(13 * facing, hand == 0 ? 0 : 10);

    private bool Spawn(Player player, Vector2 origin, Vector2 velocity, int type, int damage, float knockback, int armor, int crit)
    {
        if (type <= 0 || !player.active || player.dead)
            return false;
        int index = Projectile.NewProjectile(NPC.GetSource_FromAI(), origin, velocity, type, damage, knockback, player.whoAmI);
        if ((uint)index >= (uint)Main.maxProjectiles)
            return false;
        Projectile shot = Main.projectile[index];
        shot.DamageType = DamageClass.Default;
        shot.ArmorPenetration = armor;
        shot.CritChance = crit;
        if (shot.ModProjectile is CombatReturnDisc disc)
            disc.Initialize(NPC.whoAmI);
        shot.friendly = true;
        shot.hostile = false;
        return true;
    }
}
