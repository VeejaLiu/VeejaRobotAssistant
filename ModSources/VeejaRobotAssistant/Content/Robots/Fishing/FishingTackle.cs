using System;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace VeejaRobotAssistant.Content.Robots.Fishing;

internal sealed class FishingTackle
{
    internal const int SlotCount = 6;
    internal readonly Item[] Slots = Enumerable.Range(0, SlotCount).Select(_ => new Item()).ToArray();
    internal Item? Rod => !Slots[0].IsAir && Accepts(0, Slots[0]) ? Slots[0] : null;
    internal Item? Bait
    {
        get
        {
            for (int i = 1; i < Slots.Length; i++)
                if (!Slots[i].IsAir && Accepts(i, Slots[i])) return Slots[i];
            return null;
        }
    }

    internal static bool Accepts(int index, Item item) => index == 0 ? item.fishingPole > 0 :
        item.bait > 0 && item.type != ItemID.TruffleWorm;

    internal FishingTackle Copy()
    {
        var copy = new FishingTackle();
        for (int i = 0; i < Slots.Length; i++) copy.Slots[i] = Slots[i].Clone();
        return copy;
    }

    internal bool Deposit(Item item)
    {
        if (item.IsAir) return false;
        int before = item.stack;
        for (int i = 0; i < Slots.Length && !item.IsAir; i++)
        {
            Item stored = Slots[i];
            if (!stored.IsAir && stored.type == item.type && stored.prefix == item.prefix &&
                stored.stack < stored.maxStack && Accepts(i, item))
                ItemLoader.TryStackItems(stored, item, out _);
        }
        for (int i = 0; i < Slots.Length && !item.IsAir; i++)
        {
            if (!Slots[i].IsAir || !Accepts(i, item)) continue;
            Slots[i] = item.Clone();
            item.TurnToAir();
        }
        if (item.stack <= 0) item.TurnToAir();
        return item.stack != before;
    }

    internal void Save(TagCompound tag) => tag["fishingTackle"] = Slots.Select(ItemIO.Save).ToList();

    internal static FishingTackle Load(TagCompound tag, Item[] cargo)
    {
        var result = new FishingTackle();
        if (tag.ContainsKey("fishingTackle"))
        {
            var saved = tag.GetList<TagCompound>("fishingTackle");
            for (int i = 0; i < Math.Min(saved.Count, SlotCount); i++) result.Slots[i] = ItemIO.Load(saved[i]);
            return result;
        }
        // Only pre-equipment saves use cargo as tackle. Move whole stacks in slot
        // order, preserving excess rods and bait in their original cargo slots.
        for (int i = 0; i < cargo.Length; i++)
        {
            if (cargo[i].IsAir) continue;
            for (int j = 0; j < SlotCount; j++)
            {
                if (!result.Slots[j].IsAir || !Accepts(j, cargo[i])) continue;
                result.Slots[j] = cargo[i];
                cargo[i] = new Item();
                break;
            }
        }
        return result;
    }
}
