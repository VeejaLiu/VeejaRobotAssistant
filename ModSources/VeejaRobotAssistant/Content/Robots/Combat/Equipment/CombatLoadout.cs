using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Content.Robots.Shared;

namespace VeejaRobotAssistant.Content.Robots.Combat;

internal enum CombatMode { Guard, Escort, Patrol }
internal enum TargetPriority { Nearest, Strongest, Boss }
internal enum CombatStatus { Ready, Fighting, Empty, Unsupported, Disabled, Damaged }
internal enum ChipBranch { Fire, Supply, Armor, Repair }

internal sealed class CombatLoadout
{
    public const int AmmoStart = 2;
    public const int ChipStart = 6;
    // Keep the original nine indices stable for existing saves and equipped-item checks.
    public const int BackpackStart = 9;
    public int BackpackSize => Items.Length - BackpackStart;
    public int CargoLevel => BackpackSize / RobotCargo.PageSize;
    public Item[] Items = RobotCargo.Resize([], BackpackStart + RobotCargo.PageSize);
    public bool AutoLoot = true;
    public int Tier = 1;
    public int Durability = -1;
    public int PatrolTiles = 18;
    public CombatMode Mode = CombatMode.Escort;
    public TargetPriority Priority;
    public int BaseDurability => Tier switch { 1 => 600, 2 => 1000, _ => 1600 };
    public float RecoveryPercent => Tier * .5f;
    public int RepairDuration => (Tier switch { 1 => 60, 2 => 30, _ => 15 }) * 60;
    // Saved and synchronized in base work units. Changing chips never resets progress.
    public int RepairTicks;
    public int RemainingRepairTicks => ChipRules.RepairTime(RepairTicks, Level(ChipBranch.Repair));
    public bool Disabled => RepairTicks > 0;

    public int WeaponCount => Tier == 3 ? 2 : 1;
    public int AmmoCount => Tier == 1 ? 2 : 4;
    public int ChipCount => Tier;
    public const float DamageScale = .80f;

    public bool IsUnlocked(int slot) => slot switch
    {
        _ when slot < 0 || slot >= Items.Length => false,
        < AmmoStart => slot < WeaponCount,
        < ChipStart => slot < AmmoStart + AmmoCount,
        < BackpackStart => slot < ChipStart + ChipCount,
        _ => true
    };

    public bool Accepts(int slot, Item item)
    {
        if (!IsUnlocked(slot))
            return false;
        if (item.IsAir)
            return true;
        if (slot >= BackpackStart)
            return item.ModItem is not (CombatFolded or IRobotRemote);
        if (slot < AmmoStart)
            return CombatWeapon.For(item) != WeaponKind.Unsupported;
        if (slot < ChipStart)
            return CombatWeapon.SupportsAmmo(item);
        if (item.ModItem is not CombatChip chip)
            return false;
        for (int i = ChipStart; i < ChipStart + ChipCount; i++)
            if (i != slot && Items[i].ModItem is CombatChip other &&
                chip.Branch == other.Branch)
                return false;
        return true;
    }

    internal bool HasLootSpace(Item item)
    {
        if (item.IsAir || !Accepts(BackpackStart, item)) return false;
        for (int i = BackpackStart; i < Items.Length; i++)
        {
            Item slot = Items[i];
            if (slot.IsAir || (slot.type == item.type && slot.prefix == item.prefix &&
                slot.stack < slot.maxStack && ItemLoader.CanStack(slot, item))) return true;
        }
        return false;
    }

    internal int StoreLoot(Item item)
    {
        if (!AutoLoot || Disabled || !HasLootSpace(item)) return 0;
        int before = item.stack;
        Common.InventoryTransfer.StoreCargo(Items.AsSpan(BackpackStart, BackpackSize), item);
        return before - item.stack;
    }

    internal void CompressCoins(int type) =>
        Common.RobotCoins.Compress(Items.AsSpan(BackpackStart, BackpackSize), type);

    internal bool Deposit(ref Item item)
    {
        if (item.IsAir || item.favorited || !Accepts(BackpackStart, item))
            return false;

        int before = item.stack, type = item.type;
        int empty = -1;
        for (int i = BackpackStart; i < Items.Length && item.stack > 0; i++)
        {
            Item stored = Items[i];
            if (stored.IsAir)
            {
                if (empty < 0) empty = i;
                continue;
            }
            if (stored.type == item.type && stored.prefix == item.prefix && stored.stack < stored.maxStack)
                ItemLoader.TryStackItems(stored, item, out _);
        }
        if (empty >= 0 && item.stack > 0)
        {
            Items[empty] = item;
            item = new Item();
            CompressCoins(type);
            return true;
        }
        if (item.stack <= 0) item.TurnToAir();
        if (before == item.stack) return false;
        CompressCoins(type);
        return true;
    }

    public int Level(ChipBranch branch)
    {
        for (int i = ChipStart; i < ChipStart + ChipCount; i++)
            if (Items[i].ModItem is CombatChip chip && chip.Branch == branch)
                return chip.Level;
        return 0;
    }

    public CombatLoadout Clone()
    {
        CombatLoadout copy = (CombatLoadout)MemberwiseClone();
        copy.Items = Items.Select(x => x.Clone()).ToArray();
        return copy;
    }

    public void Save(TagCompound tag)
    {
        tag["autoLoot"] = AutoLoot;
        tag["tier"] = Tier;
        tag["durability"] = Durability;
        tag["durabilityVersion"] = 1;
        tag["mode"] = (int)Mode;
        tag["priority"] = (int)Priority;
        tag["patrol"] = PatrolTiles;
        tag["repairTicks"] = RepairTicks;
        tag["items"] = Items.Select(ItemIO.Save).ToList();
    }

    public static CombatLoadout Load(TagCompound tag)
    {
        CombatLoadout result = new();
        result.AutoLoot = !tag.ContainsKey("autoLoot") || tag.GetBool("autoLoot");
        result.Tier = Math.Clamp(tag.GetInt("tier"), 1, 3);
        if (tag.ContainsKey("durability"))
        {
            // -1 means a new folded chassis that has never been deployed.
            int stored = tag.GetInt("durability");
            if (stored >= 0)
            {
                long scale = tag.ContainsKey("durabilityVersion") ? 1L : 4L;
                result.Durability = (int)Math.Min(int.MaxValue, stored * scale);
            }
        }
        if (tag.ContainsKey("mode"))
            result.Mode = (CombatMode)Math.Clamp(tag.GetInt("mode"), 0, 2);
        result.Priority = (TargetPriority)Math.Clamp(tag.GetInt("priority"), 0, 2);
        if (tag.ContainsKey("patrol"))
            result.PatrolTiles = Math.Clamp(tag.GetInt("patrol"), 6, 40);
        // Older saves only recorded whether the chassis was disabled.
        result.RepairTicks = Math.Clamp(tag.GetInt("repairTicks"), 0, result.RepairDuration);
        if (!result.Disabled && (result.Durability == 0 || tag.GetBool("disabled")))
            result.RepairTicks = result.RepairDuration;
        if (tag.ContainsKey("items"))
        {
            IList<TagCompound> saved = tag.GetList<TagCompound>("items");
            // Slot count includes empty pages. Older loadouts retain their nine equipment indices.
            int pages = Math.Clamp((saved.Count - BackpackStart + RobotCargo.PageSize - 1) / RobotCargo.PageSize,
                1, Common.Upgrades.UpgradeBars.MaxLevel);
            result.Items = RobotCargo.Resize(result.Items, BackpackStart + RobotCargo.Capacity(pages));
            for (int i = 0; i < Math.Min(saved.Count, result.Items.Length); i++)
            {
                // Retired chips must leave their original slot empty without shifting other equipment.
                if (i >= ChipStart && i < BackpackStart && saved[i].GetString("mod") == "VeejaRobotAssistant" &&
                    saved[i].GetString("name") is "Capacity" or "Inverter" or "Fusion" or "Solar")
                    continue;
                result.Items[i] = ItemIO.Load(saved[i]);
            }
        }
        // Legacy utility chips deserialize as blank templates. Keep the item accessible
        // in the original slot if a full backpack prevents moving it.
        for (int i = ChipStart; i < BackpackStart; i++)
            if (result.Items[i].ModItem is BlankBoard)
                result.Deposit(ref result.Items[i]);
        return result;
    }
}
