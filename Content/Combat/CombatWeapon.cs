using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace VeejaRobotAssistant.Content.Combat;

internal enum WeaponKind { Unsupported, Melee, Thrust, Flail, Spear, Boomerang, Whip, Ranged, Magic, Thrown }

// NPCs cannot safely replay Player.ItemCheck: many shoots depend on mouse state, owner animation,
// buffs or hooks. Accept uncomplicated attacks only; never fire an unreviewed projectile AI.
internal static class CombatWeapon
{
    public static WeaponKind For(Item item)
    {
        if (item.IsAir || item.damage <= 0 || item.useTime <= 0 || item.sentry ||
            Excluded(item))
            return WeaponKind.Unsupported;
        if (item.type is ItemID.Umbrella or ItemID.TragicUmbrella)
            return WeaponKind.Thrust;

        bool melee = item.DamageType.CountsAsClass(DamageClass.Melee) &&
            item.pick == 0 && item.axe == 0 && item.hammer == 0 && item.fishingPole == 0;
        if (!item.consumable && item.shoot > ProjectileID.None &&
            ContentSamples.ProjectilesByType.TryGetValue(item.shoot, out Projectile? sample) && sample is not null)
        {
            // Match standard styles, but only execute the sentinel's own adapters.
            if (melee && sample.aiStyle == ProjAIStyleID.Flail)
                return WeaponKind.Flail;
            if (!item.channel)
            {
                if (ProjectileID.Sets.IsAWhip[item.shoot])
                    return WeaponKind.Whip;
                if (melee && sample.aiStyle == ProjAIStyleID.ShortSword)
                    return WeaponKind.Thrust;
                if (melee && sample.aiStyle == ProjAIStyleID.Spear)
                    return WeaponKind.Spear;
                if (melee && sample.aiStyle == ProjAIStyleID.Boomerang)
                    return WeaponKind.Boomerang;
            }
        }
        if (item.channel)
            return WeaponKind.Unsupported;
        if (item.consumable)
            return item.type is ItemID.Shuriken or ItemID.ThrowingKnife or ItemID.Grenade ? WeaponKind.Thrown : WeaponKind.Unsupported;
        if (item.type is ItemID.Spear or ItemID.Trident or ItemID.DarkLance or ItemID.CobaltNaginata or ItemID.PalladiumPike)
            return WeaponKind.Spear;
        if (item.type is ItemID.WoodenBoomerang or ItemID.EnchantedBoomerang or ItemID.ThornChakram or ItemID.IceBoomerang)
            return WeaponKind.Boomerang;
        if (item.type is ItemID.BlandWhip or ItemID.ThornWhip or ItemID.BoneWhip or ItemID.FireWhip)
            return WeaponKind.Whip;
        if (melee && item.useStyle == ItemUseStyleID.Thrust)
            return WeaponKind.Thrust;
        if (melee && !item.noMelee && !item.noUseGraphic && item.useStyle == ItemUseStyleID.Swing &&
            (item.shoot <= ProjectileID.None || SafeMagic(item.shoot)))
            return WeaponKind.Melee;
        if (item.DamageType.CountsAsClass(DamageClass.Ranged) &&
            ((item.useAmmo == AmmoID.Arrow && (item.shoot == ProjectileID.WoodenArrowFriendly || item.type == ItemID.DaedalusStormbow)) ||
             (item.useAmmo == AmmoID.Bullet && item.shoot == ProjectileID.Bullet) ||
             (item.useAmmo == AmmoID.Dart && item.shoot == ProjectileID.PoisonDartBlowgun) ||
             (item.useAmmo == AmmoID.Rocket && item.type == ItemID.RocketLauncher)))
            return WeaponKind.Ranged;
        if (item.DamageType.CountsAsClass(DamageClass.Magic) && item.mana > 0 && (SafeMagic(item.shoot) || item.type == ItemID.Vilethorn))
            return WeaponKind.Magic;
        return WeaponKind.Unsupported;
    }

    internal static bool IsCloseRange(this WeaponKind kind) =>
        kind is WeaponKind.Melee or WeaponKind.Thrust or WeaponKind.Flail or WeaponKind.Spear or WeaponKind.Whip;

    private static bool Excluded(Item item) =>
        item.type == ItemID.OnyxBlaster ||
        item.type == ItemID.Shotgun || item.type == ItemID.TacticalShotgun ||
        item.type == ItemID.ClockworkAssaultRifle || item.type == ItemID.VortexBeater ||
        item.type == ItemID.CoinGun || item.type == ItemID.Boomstick || item.type == ItemID.QuadBarrelShotgun;

    private static bool SafeMagic(int type) => type is
        ProjectileID.AmethystBolt or ProjectileID.TopazBolt or ProjectileID.SapphireBolt or
        ProjectileID.EmeraldBolt or ProjectileID.RubyBolt or ProjectileID.DiamondBolt or ProjectileID.AmberBolt or
        ProjectileID.WaterBolt or ProjectileID.PurpleLaser;

    public static bool SupportsAmmo(Item item) =>
        (item.ammo == AmmoID.Arrow || item.ammo == AmmoID.Bullet || item.ammo == AmmoID.Dart || item.ammo == AmmoID.Rocket) &&
        item.shoot is ProjectileID.WoodenArrowFriendly or ProjectileID.FireArrow or
        ProjectileID.FrostburnArrow or ProjectileID.UnholyArrow or ProjectileID.JestersArrow or
        ProjectileID.HellfireArrow or ProjectileID.HolyArrow or ProjectileID.ChlorophyteArrow or
        ProjectileID.IchorArrow or ProjectileID.CursedArrow or ProjectileID.VenomArrow or
        ProjectileID.Bullet or ProjectileID.SilverBullet or ProjectileID.MeteorShot or
        ProjectileID.BulletHighVelocity or ProjectileID.ChlorophyteBullet or ProjectileID.IchorBullet or
        ProjectileID.CursedBullet or ProjectileID.CrystalBullet or ProjectileID.VenomBullet or
        ProjectileID.NanoBullet or ProjectileID.GoldenBullet or
        ProjectileID.PoisonDart or ProjectileID.PoisonDartBlowgun or ProjectileID.CrystalDart or ProjectileID.IchorDart or ProjectileID.RocketI or ProjectileID.RocketIII;

    public static int AmmoSlot(CombatLoadout kit, Item weapon) => AmmoSlot(kit, weapon, out _);

    // Target selection and cadence checks must never move or consume inventory.
    public static int AmmoSlot(CombatLoadout kit, Item weapon, out int reloadInto)
    {
        reloadInto = -1;
        int empty = -1;
        for (int slot = CombatLoadout.AmmoStart; slot < CombatLoadout.AmmoStart + kit.AmmoCount; slot++)
        {
            Item ammo = kit.Items[slot];
            if (ammo.IsAir)
            {
                if (empty < 0) empty = slot;
            }
            else if (ammo.ammo == weapon.useAmmo && SupportsAmmo(ammo))
                return slot;
        }

        int supply = kit.Level(ChipBranch.Supply);
        if (supply < 2 || (empty < 0 && supply < 3))
            return -1;
        for (int slot = CombatLoadout.BackpackStart; slot < CombatLoadout.Slots; slot++)
        {
            Item ammo = kit.Items[slot];
            if (ammo.IsAir || ammo.favorited || ammo.ammo != weapon.useAmmo || !SupportsAmmo(ammo))
                continue;
            reloadInto = empty; // Spatial Supply can also fire in place when all slots are occupied.
            return slot;
        }
        return -1;
    }

    public static bool ShouldConsume(Item weapon, Item ammo, int logistics)
    {
        if (!ammo.consumable || ammo.type is ItemID.EndlessQuiver or ItemID.EndlessMusketPouch)
            return false;
        float native = weapon.type switch
        {
            ItemID.Minishark => 1f / 3f,
            ItemID.Megashark => .50f,
            ItemID.Gatligator => .50f,
            ItemID.Uzi => 0f,
            _ => 0f
        };
        float salvage = logistics == 1 ? .20f : logistics == 2 ? .35f : logistics == 3 ? .50f : 0;
        return Main.rand.NextFloat() >= 1f - (1f - native) * (1f - salvage);
    }

    public static int ProjectileFor(Item weapon, Item? ammo) =>
        ammo is null ? weapon.shoot :
        ammo.shoot == ProjectileID.PoisonDart && weapon.shoot == ProjectileID.PoisonDartBlowgun
            ? ProjectileID.PoisonDartBlowgun : ammo.shoot;
}
