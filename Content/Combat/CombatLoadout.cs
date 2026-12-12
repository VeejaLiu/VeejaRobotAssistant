using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ModLoader.IO;

namespace VeejaRobotAssistant.Content.Combat;

internal enum CombatMode { Guard, Escort, Patrol }
internal enum TargetPriority { Nearest, Strongest, Boss }
internal enum CombatStatus { Ready, Fighting, Empty, Battery, Unsupported, Disabled, Damaged }
internal enum ChipBranch { Fire, Power, Supply, Armor, Function }

internal sealed class CombatLoadout
{
    public const int AmmoStart = 2;
    public const int ChipStart = 6;
    public const int Slots = 9;
    public Item[] Items = Enumerable.Range(0, Slots).Select(_ => new Item()).ToArray();
    public int Tier = 1;
    public float Charge = -1;
    public int Durability = -1;
    public int PatrolTiles = 18;
    public CombatMode Mode;
    public TargetPriority Priority;
    public bool Emergency;
    public bool Disabled;
    public int ChestX = -1, ChestY = -1;

    public int WeaponCount => Tier == 3 ? 2 : 1;
    public int AmmoCount => Tier == 1 ? 2 : 4;
    public int ChipCount => Tier;
    public float DamageScale => Tier == 1 ? .65f : Tier == 2 ? .80f : .90f;
    public float Cadence => Tier == 1 ? 1.25f : Tier == 2 ? 1.1f : 1f;

    public bool IsUnlocked(int slot) => slot >= 0 && slot < Slots &&
        (slot < AmmoStart ? slot < WeaponCount : slot < ChipStart ? slot < AmmoStart + AmmoCount : slot < ChipStart + ChipCount);

    public bool Accepts(int slot, Item item)
    {
        if (!IsUnlocked(slot))
            return false;
        if (item.IsAir)
            return true;
        if (slot < AmmoStart)
            return CombatWeapon.For(item) != WeaponKind.Unsupported;
        if (slot < ChipStart)
            return CombatWeapon.SupportsAmmo(item);
        if (item.ModItem is not CombatChip chip)
            return false;
        for (int i = ChipStart; i < ChipStart + ChipCount; i++)
            if (i != slot && Items[i].ModItem is CombatChip other &&
                (other.GetType() == chip.GetType() || (chip.Branch != ChipBranch.Function && chip.Branch == other.Branch)))
                return false;
        return true;
    }

    public int Level(ChipBranch branch)
    {
        for (int i = ChipStart; i < ChipStart + ChipCount; i++)
            if (Items[i].ModItem is CombatChip chip && chip.Branch == branch)
                return chip.Level;
        return 0;
    }

    public bool Has<T>() where T : CombatChip =>
        Items.Skip(ChipStart).Take(ChipCount).Any(x => x.ModItem is T);

    public CombatLoadout Clone()
    {
        CombatLoadout copy = (CombatLoadout)MemberwiseClone();
        copy.Items = Items.Select(x => x.Clone()).ToArray();
        return copy;
    }

    public void Save(TagCompound tag)
    {
        tag["tier"] = Tier;
        tag["charge"] = Charge;
        tag["durability"] = Durability;
        tag["mode"] = (int)Mode;
        tag["priority"] = (int)Priority;
        tag["patrol"] = PatrolTiles;
        tag["emergency"] = Emergency;
        tag["disabled"] = Disabled;
        tag["chestX"] = ChestX;
        tag["chestY"] = ChestY;
        tag["items"] = Items.Select(ItemIO.Save).ToList();
    }

    public static CombatLoadout Load(TagCompound tag)
    {
        CombatLoadout result = new();
        result.Tier = Math.Clamp(tag.GetInt("tier"), 1, 3);
        if (tag.ContainsKey("charge"))
        {
            float stored = tag.GetFloat("charge");
            result.Charge = float.IsFinite(stored) ? Math.Max(0f, stored) : 0f;
        }
        if (tag.ContainsKey("durability"))
            result.Durability = Math.Max(0, tag.GetInt("durability"));
        result.Mode = (CombatMode)Math.Clamp(tag.GetInt("mode"), 0, 2);
        result.Priority = (TargetPriority)Math.Clamp(tag.GetInt("priority"), 0, 2);
        if (tag.ContainsKey("patrol"))
            result.PatrolTiles = Math.Clamp(tag.GetInt("patrol"), 6, 40);
        result.Emergency = tag.GetBool("emergency");
        result.Disabled = tag.GetBool("disabled");
        if (tag.ContainsKey("chestX"))
        {
            result.ChestX = tag.GetInt("chestX");
            result.ChestY = tag.GetInt("chestY");
        }
        if (tag.ContainsKey("items"))
        {
            IList<TagCompound> saved = tag.GetList<TagCompound>("items");
            for (int i = 0; i < Math.Min(saved.Count, Slots); i++)
                result.Items[i] = ItemIO.Load(saved[i]);
        }
        return result;
    }
}
