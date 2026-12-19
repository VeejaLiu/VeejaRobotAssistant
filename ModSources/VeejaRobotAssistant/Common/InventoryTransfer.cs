using System;
using Terraria;
using Terraria.ModLoader;

namespace VeejaRobotAssistant.Common;

// Shared stack-merge used by both robots' storage and the deposit UI.
internal static class InventoryTransfer
{
    public static void StoreCargo(Span<Item> slots, Item item)
    {
        int type = item.type, before = item.stack;
        Store(slots, item);
        if (item.stack < before) RobotCoins.Compress(slots, type);
    }

    // Moves as much of item.stack into slots as fits; item.stack keeps the leftover.
    public static void Store(Span<Item> slots, Item item)
    {
        for (int i = 0; i < slots.Length && item.stack > 0; i++)
        {
            Item stored = slots[i];
            if (stored.IsAir || stored.type != item.type || stored.prefix != item.prefix || stored.stack >= stored.maxStack)
                continue;
            ItemLoader.TryStackItems(stored, item, out _);
        }
        for (int i = 0; i < slots.Length && item.stack > 0; i++)
        {
            if (!slots[i].IsAir)
                continue;
            // An incoming stack can exceed one maxStack, so fill empty slots one at a time.
            int moved = Math.Min(item.stack, item.maxStack);
            slots[i] = item.Clone();
            slots[i].stack = moved;
            item.stack -= moved;
        }
    }
}
