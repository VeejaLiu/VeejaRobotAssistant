using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace VeejaRobotAssistant.Content.Combat;

public sealed partial class CombatSentinel
{
    internal void Reanchor() => Anchor = Bound(NPC.Center);

    internal bool Upgrade(Player player)
    {
        if (!CanManage(player))
            return false;
        if ((Kit.Tier == 1 && Consume<UpgradeII>(player)) || (Kit.Tier == 2 && Consume<UpgradeIII>(player)))
        {
            int previousDuration = Kit.RepairDuration;
            Kit.Tier++;
            Kit.RepairTicks = (int)Math.Ceiling(Kit.RepairTicks * (double)Kit.RepairDuration / previousDuration);
            SoundEngine.PlaySound(SoundID.Item4, NPC.Center);
            return true;
        }
        return false;
    }

    internal void ClampVitals()
    {
        Kit.Durability = Math.Min(Kit.Durability, MaxDurability);
    }

    private static bool Consume<T>(Player player) where T : ModItem
    {
        int slot = Array.FindIndex(player.inventory, 0, 50, i => !i.IsAir && !i.favorited && i.ModItem is T);
        if (slot < 0)
            return false;
        Spend(player.inventory[slot]);
        return true;
    }

    private static void Spend(Item item)
    {
        if (--item.stack <= 0)
            item.TurnToAir();
    }
}
