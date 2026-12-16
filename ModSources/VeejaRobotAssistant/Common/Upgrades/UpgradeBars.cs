using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Common.Upgrades;

// The level is the current level, before upgrading. Mining adds linked chests
// after the player's inventory and owns its own station and storage checks.
internal static class UpgradeBars
{
    internal const int MaxLevel = 4;
    internal static int Cost(int level) => level == 1 ? 8 : 10;

    internal static bool Accepts(Item item, int level) =>
        !item.IsAir && !item.favorited && (level switch
        {
            1 => item.type is ItemID.IronBar or ItemID.LeadBar,
            2 => item.type is ItemID.GoldBar or ItemID.PlatinumBar,
            3 => item.type == ItemID.HellstoneBar,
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

    internal static bool TrySpend(Player player, int level)
    {
        int remaining = Cost(level);
        if (Available(player, level) < remaining)
            return false;

        for (int slot = 0; slot < 50 && remaining > 0; slot++)
        {
            Item item = player.inventory[slot];
            if (!Accepts(item, level))
                continue;
            remaining = Spend(item, remaining);
            if (Main.netMode == NetmodeID.Server)
                Network.SyncSlot(player, slot);
        }
        return true;
    }

    internal static int Spend(Item item, int remaining)
    {
        int used = System.Math.Min(remaining, item.stack);
        item.stack -= used;
        if (item.stack == 0)
            item.TurnToAir();
        return remaining - used;
    }
}
