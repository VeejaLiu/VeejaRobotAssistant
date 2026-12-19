using System;
using VeejaRobotAssistant.Common.Upgrades;
using VeejaRobotAssistant.Content.Robots.Shared;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace VeejaRobotAssistant.Content.Robots.Combat;

public sealed partial class CombatSentinel
{
    internal void Reanchor() => Anchor = Bound(NPC.Center);

    internal bool HasUpgradeKit(Player player) => Kit.Tier < 3 &&
        Array.FindIndex(player.inventory, 0, 50, item => !item.IsAir && !item.favorited &&
            (Kit.Tier == 1 ? item.ModItem is UpgradeII : item.ModItem is UpgradeIII)) >= 0;

    internal bool UpgradeCargo(Player player)
    {
        int level = Kit.CargoLevel;
        if (!CanManage(player) || level >= UpgradeBars.MaxLevel || !UpgradeBars.TrySpend(player, level))
            return false;
        Kit.Items = RobotCargo.Resize(Kit.Items, CombatLoadout.BackpackStart + RobotCargo.Capacity(level + 1));
        NPC.netUpdate = true;
        return true;
    }

    internal bool Upgrade(Player player)
    {
        if (!CanManage(player))
            return false;
        if ((Kit.Tier == 1 && Consume<UpgradeII>(player)) || (Kit.Tier == 2 && Consume<UpgradeIII>(player)))
        {
            int previousDuration = Kit.RepairDuration;
            int previousMax = MaxDurability;
            int current = Math.Clamp(Kit.Durability, 0, previousMax);
            Kit.Tier++;
            // Include equipped armor on both sides and round to the nearest durability point.
            Kit.Durability = (current * MaxDurability + previousMax / 2) / previousMax;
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
        Network.SyncSlot(player, slot);
        return true;
    }

    private static void Spend(Item item)
    {
        if (--item.stack <= 0)
            item.TurnToAir();
    }
}
