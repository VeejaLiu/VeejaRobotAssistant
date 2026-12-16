using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Common.Upgrades;

// The level is the current level, before upgrading. Mining adds linked chests
// after the player's inventory and owns its own station and storage checks.
internal static class UpgradeBars
{
    internal const int MaxLevel = 3;
    // Retain the fourth page and travel speed earned in earlier worlds.
    internal const int LegacyMaxLevel = 4;
    internal static int Cost(int level, bool fleet = false) => level is 1 or 2 ? (fleet ? 15 : 8) : 0;

    internal static bool Accepts(Item item, int level) =>
        !item.IsAir && !item.favorited && (level switch
        {
            1 => item.type is ItemID.IronBar or ItemID.LeadBar,
            2 => item.type is ItemID.GoldBar or ItemID.PlatinumBar,
            _ => false
        });

    internal static int Available(Player player, int level)
    {
        int count = 0;
        for (int slot = 0; slot < 50; slot++)
            if (Accepts(player.inventory[slot], level))
                count += player.inventory[slot].stack;
        return count;
    }

    internal static bool TrySpend(Player player, int level) =>
        TrySpend(level, player.inventory.Take(50), slot =>
        {
            if (Main.netMode == NetmodeID.Server) Network.SyncSlot(player, slot);
        });

    internal static bool TrySpend(int level, IEnumerable<Item> source, System.Action<int>? sync = null, bool fleet = false)
    {
        if (level is < 1 or >= MaxLevel || Main.netMode == NetmodeID.MultiplayerClient) return false;
        int remaining = Cost(level, fleet);
        var selected = new List<(Item Item, int Slot)>();
        int slot = -1;
        foreach (Item item in source)
        {
            slot++;
            if (!Accepts(item, level) || selected.Any(s => ReferenceEquals(s.Item, item))) continue;
            selected.Add((item, slot));
            remaining -= item.stack;
            if (remaining <= 0) break;
        }
        if (remaining > 0) return false;

        remaining = Cost(level, fleet);
        foreach (var stack in selected)
        {
            remaining = Spend(stack.Item, remaining);
            sync?.Invoke(stack.Slot);
        }
        return true;
    }

    private static int Spend(Item item, int remaining)
    {
        int used = System.Math.Min(remaining, item.stack);
        item.stack -= used;
        if (item.stack == 0)
            item.TurnToAir();
        return remaining - used;
    }
}
