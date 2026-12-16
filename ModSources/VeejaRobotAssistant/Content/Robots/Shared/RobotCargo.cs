using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Common.Upgrades;

namespace VeejaRobotAssistant.Content.Robots.Shared;

internal static class RobotCargo
{
    internal const int PageSize = 20;
    internal const int MaxSlots = PageSize * UpgradeBars.LegacyMaxLevel;
    internal static int Capacity(int level) => PageSize * Math.Clamp(level, 1, UpgradeBars.LegacyMaxLevel);
    internal static int Used(Item[] items) => items.Count(item => !item.IsAir);

    internal static Item[] Resize(Item[] items, int slots)
    {
        int old = items.Length;
        Array.Resize(ref items, slots);
        for (int i = old; i < slots; i++) items[i] = new Item();
        return items;
    }

    internal static int ReadSize(BinaryReader reader)
    {
        int size = reader.ReadByte();
        if (size < PageSize || size > MaxSlots || size % PageSize != 0)
            throw new InvalidDataException("Invalid robot cargo size.");
        return size;
    }

    // The serialized slot count includes empty slots and preserves the upgrade level.
    internal static void Save(TagCompound tag, Item[] items, List<Item> overflow, string overflowKey)
    {
        tag["inventory"] = items.Select(ItemIO.Save).ToList();
        if (overflow.Count > 0) tag[overflowKey] = overflow.Select(ItemIO.Save).ToList();
    }

    internal static Item[] Load(TagCompound tag, List<Item> overflow, string overflowKey)
    {
        var saved = tag.GetList<TagCompound>("inventory");
        int pages = (Math.Min(saved.Count, MaxSlots) + PageSize - 1) / PageSize;
        Item[] items = Resize([], Capacity(pages));
        overflow.Clear();
        for (int i = 0; i < saved.Count; i++)
        {
            Item item = ItemIO.Load(saved[i]);
            if (i < items.Length) items[i] = item;
            else if (!item.IsAir) overflow.Add(item);
        }
        if (tag.ContainsKey(overflowKey))
            overflow.AddRange(tag.GetList<TagCompound>(overflowKey).Select(ItemIO.Load));
        return items;
    }
}
