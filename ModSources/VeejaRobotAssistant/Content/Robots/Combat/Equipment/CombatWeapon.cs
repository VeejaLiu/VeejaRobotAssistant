using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Robots.Combat;

internal enum WeaponKind { Unsupported, Ranged, Magic, Returning, Blade }

internal static class CombatWeapon
{
    // A matching projectile ID alone does not rule out custom player animations,
    // ammo conversion or multishot. Only admit simple vanilla Shoot poses.
    public static WeaponKind For(Item item)
    {
        if (item.IsAir || item.type <= ItemID.None || item.type >= ItemID.Count || item.damage <= 0 || item.useTime <= 0 || item.channel)
            return WeaponKind.Unsupported;

        if (!item.consumable && item.useAmmo == AmmoID.None)
        {
            if (item.type is ItemID.FruitcakeChakram or ItemID.ThornChakram or ItemID.WoodenBoomerang
                or ItemID.EnchantedBoomerang or ItemID.IceBoomerang or ItemID.Flamarang or ItemID.Trimarang
                or ItemID.Bananarang or ItemID.LightDisc or ItemID.BloodyMachete)
                return WeaponKind.Returning;

            // Only ordinary contact swings. Exclude tools, spears and projectile-driven swords.
            if (item.useStyle == ItemUseStyleID.Swing && !item.noMelee && !item.noUseGraphic &&
                item.shoot == ProjectileID.None && item.pick == 0 && item.axe == 0 && item.hammer == 0 &&
                item.CountsAsClass(Terraria.ModLoader.DamageClass.Melee))
                return WeaponKind.Blade;
        }

        // These stacks supply their own projectile and use a throwing animation.
        if (item.type is ItemID.ThrowingKnife or ItemID.PoisonedKnife or ItemID.Shuriken)
            return item.consumable && item.useAmmo == AmmoID.None && HasNativeShot(item)
                ? WeaponKind.Ranged : WeaponKind.Unsupported;

        if (item.consumable || item.useStyle != ItemUseStyleID.Shoot || item.noUseGraphic)
            return WeaponKind.Unsupported;

        // Read timing from the unprefixed sample. Only one immediate volley per use is supported.
        Item sample = ContentSamples.ItemsByType[item.type];
        if (sample.useStyle != ItemUseStyleID.Shoot || sample.channel || sample.noUseGraphic ||
            sample.useTime != sample.useAnimation || sample.reuseDelay != 0 ||
            item.useAmmo != sample.useAmmo || !HasNativeShot(item))
            return WeaponKind.Unsupported;

        if (item.useAmmo == AmmoID.Bullet)
            return item.type is ItemID.Xenopopper or ItemID.VortexBeater or ItemID.ClockworkAssaultRifle
                ? WeaponKind.Unsupported : WeaponKind.Ranged;

        if (item.useAmmo == AmmoID.Arrow)
            return item.type is ItemID.DaedalusStormbow or ItemID.BloodRainBow
                ? WeaponKind.Unsupported : WeaponKind.Ranged;

        if (item.useAmmo == AmmoID.None && sample.CountsAsClass(Terraria.ModLoader.DamageClass.Magic))
        {
            // Cursor placement, player-linked chains, persistent world effects and musical input.
            return item.type is ItemID.MagicalHarp or ItemID.NettleBurst or ItemID.CrystalVileShard or
                ItemID.RainbowGun or ItemID.MagnetSphere or ItemID.WeatherPain or ItemID.MeteorStaff or
                ItemID.SoulDrain or ItemID.LunarFlareBook or ItemID.SpiritFlame or ItemID.PrincessWeapon
                ? WeaponKind.Unsupported : WeaponKind.Magic;
        }

        return item.type switch
        {
            ItemID.Blowpipe or ItemID.Blowgun or ItemID.DartPistol or ItemID.DartRifle
                when item.useAmmo == AmmoID.Dart => WeaponKind.Ranged,
            ItemID.CandyCornRifle or ItemID.StakeLauncher or ItemID.JackOLanternLauncher => WeaponKind.Ranged,
            _ => WeaponKind.Unsupported
        };
    }

    // Only change the native projectile ID. Keep inventory, damage and consumption tied to the actual ammo.
    public static int ShotType(Item weapon, Item? ammo)
    {
        if (ammo is null) return weapon.shoot;
        return weapon.type switch
        {
            ItemID.MoltenFury when ammo.shoot == ProjectileID.WoodenArrowFriendly => ProjectileID.FireArrow,
            ItemID.BeesKnees when ammo.shoot == ProjectileID.WoodenArrowFriendly => ProjectileID.BeeArrow,
            ItemID.HellwingBow when ammo.shoot == ProjectileID.WoodenArrowFriendly => ProjectileID.Hellwing,
            ItemID.DD2BetsyBow => ProjectileID.DD2BetsyArrow,
            ItemID.Marrow => ProjectileID.BoneArrow,
            ItemID.IceBow => ProjectileID.FrostArrow,
            ItemID.PulseBow => ProjectileID.PulseBolt,
            ItemID.ShadowFlameBow => ProjectileID.ShadowFlameArrow,
            ItemID.PewMaticHorn => ProjectileID.PewMaticHornShot,
            ItemID.SniperRifle or ItemID.VenusMagnum or ItemID.Uzi when ammo.shoot == ProjectileID.Bullet => ProjectileID.BulletHighVelocity,
            _ => ammo.shoot
        };
    }

    private static bool HasNativeShot(Item item) =>
        item.shoot > ProjectileID.None && item.shoot < ProjectileID.Count &&
        item.shoot == ContentSamples.ItemsByType[item.type].shoot;

    public static bool SupportsAmmo(Item item) => !item.IsAir && item.type switch
    {
        ItemID.WoodenArrow or ItemID.EndlessQuiver or ItemID.FlamingArrow or ItemID.FrostburnArrow or
        ItemID.UnholyArrow or ItemID.JestersArrow or ItemID.CursedArrow or ItemID.IchorArrow or
        ItemID.VenomArrow or ItemID.ChlorophyteArrow or ItemID.BoneArrow or ItemID.ShimmerArrow or
        ItemID.HolyArrow or ItemID.HellfireArrow or ItemID.MoonlordArrow
            => item.ammo == AmmoID.Arrow && HasNativeShot(item),
        ItemID.MusketBall or ItemID.EndlessMusketPouch or ItemID.SilverBullet or ItemID.TungstenBullet or
        ItemID.MeteorShot or ItemID.CursedBullet or ItemID.IchorBullet or ItemID.VenomBullet or
        ItemID.HighVelocityBullet or ItemID.ChlorophyteBullet or ItemID.PartyBullet or ItemID.NanoBullet or
        ItemID.GoldenBullet or ItemID.CrystalBullet or ItemID.MoonlordBullet or ItemID.ExplodingBullet
            => item.ammo == AmmoID.Bullet && HasNativeShot(item),
        ItemID.Seed or ItemID.PoisonDart or ItemID.CrystalDart or ItemID.CursedDart or ItemID.IchorDart
            => item.ammo == AmmoID.Dart && HasNativeShot(item),
        ItemID.CandyCorn or ItemID.Stake or ItemID.ExplosiveJackOLantern => item.ammo == item.type && HasNativeShot(item),
        _ => false
    };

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
        if (supply < 1 || (empty < 0 && supply < 2))
            return -1;
        for (int slot = CombatLoadout.BackpackStart; slot < CombatLoadout.Slots; slot++)
        {
            Item ammo = kit.Items[slot];
            if (ammo.IsAir || ammo.favorited || ammo.ammo != weapon.useAmmo || !SupportsAmmo(ammo))
                continue;
            reloadInto = empty; // Supply II can also fire in place when all slots are occupied.
            return slot;
        }
        return -1;
    }

    public static bool ShouldConsume(Item weapon, Item ammo, int logistics, bool reservation)
    {
        if (!ammo.consumable || ammo.type is ItemID.EndlessQuiver or ItemID.EndlessMusketPouch)
            return false;
        float native = weapon.type switch
        {
            ItemID.Minishark => 1f / 3f,
            ItemID.Megashark or ItemID.ChainGun or ItemID.Gatligator => .50f,
            ItemID.SDMG => 2f / 3f,
            _ => 0f
        };
        float salvage = logistics * .25f;
        return Main.rand.NextFloat() >= 1f - (1f - native) * (1f - salvage) * (reservation ? .8f : 1f);
    }
}
