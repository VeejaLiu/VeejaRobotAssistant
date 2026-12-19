using System;
using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Common;

internal static class RobotCoins
{
    private static readonly int[] types =
        [ItemID.CopperCoin, ItemID.SilverCoin, ItemID.GoldCoin, ItemID.PlatinumCoin];

    private static int Denomination(Item item) =>
        item.IsAir || item.favorited || item.prefix != 0 ? -1 : Array.IndexOf(types, item.type);

    // Only the robot's cargo is eligible. Never include the source stack or equipment.
    internal static void Compress(Span<Item> slots, int incomingType)
    {
        if (Array.IndexOf(types, incomingType) < 0) return;
        Span<long> counts = stackalloc long[4];
        counts.Clear();
        foreach (Item item in slots)
        {
            int kind = Denomination(item);
            if (kind >= 0) counts[kind] += item.stack;
        }

        bool changed = false;
        for (int i = 0; i < counts.Length - 1; i++)
        {
            if (counts[i] < 100) continue;
            counts[i + 1] += counts[i] / 100;
            counts[i] %= 100;
            changed = true;
        }
        if (!changed) return;

        // Stage replacements without mutating live stacks. Change can need more
        // slots than the original coins, even when the deposit itself fit.
        Item[] plan = slots.ToArray();
        for (int i = 0; i < plan.Length; i++)
        {
            Item coin = plan[i];
            int kind = Denomination(coin);
            if (kind < 0) continue;
            int amount = (int)Math.Min(counts[kind], coin.maxStack);
            counts[kind] -= amount;
            if (amount == coin.stack) continue;
            plan[i] = amount == 0 ? new Item() : coin.Clone();
            plan[i].stack = amount;
        }

        int next = 0;
        for (int kind = 0; kind < counts.Length; kind++)
        {
            while (counts[kind] > 0)
            {
                while (next < plan.Length && !plan[next].IsAir) next++;
                if (next == plan.Length) return;
                Item coin = new(types[kind]);
                if (coin.IsAir || coin.type != types[kind] || coin.maxStack <= 0) return;
                coin.stack = (int)Math.Min(counts[kind], coin.maxStack);
                counts[kind] -= coin.stack;
                plan[next++] = coin;
            }
        }
        plan.AsSpan().CopyTo(slots);
    }
}
