using System.Collections.Generic;
using System.Linq;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria;
using VeejaRobotAssistant.Content.Robots.Combat;
using VeejaRobotAssistant.Content.Robots.Fishing;
using VeejaRobotAssistant.Content.Robots.Garden;
using VeejaRobotAssistant.Content.Robots.Mining;
using VeejaRobotAssistant.Content.Robots.Shared;
using VeejaRobotAssistant.Content.Robots.Woodland;
using SentinelText = VeejaRobotAssistant.Content.Robots.Combat.CombatText;
using Supply = (int Type, int Stack);

namespace VeejaRobotAssistant.Common.Commands;

internal static class TestKits
{
    private static Supply One<T>() where T : ModItem => (ModContent.ItemType<T>(), 1);

    internal static Supply[] Seeds => [
        (ItemID.DaybloomSeeds, 25), (ItemID.MoonglowSeeds, 25),
        (ItemID.BlinkrootSeeds, 25), (ItemID.DeathweedSeeds, 25),
        (ItemID.WaterleafSeeds, 25), (ItemID.FireblossomSeeds, 25),
        (ItemID.ShiverthornSeeds, 25)
    ];

    internal static Supply[] Garden => [
        One<GardenSentinelRemote>(), .. Seeds, (ItemID.ClayPot, 50), (ItemID.DirtRod, 1)
    ];
    internal static Supply[] Woodland => [One<WoodlandSentinelRemote>(), (ItemID.Acorn, 50)];
    internal static Supply[] Farming => [.. Garden, .. Woodland];
    internal static Supply[] Fishing => [
        One<FishingSentinelRemote>(), (ItemID.ReinforcedFishingPole, 1), (ItemID.EnchantedNightcrawler, 50)
    ];
    internal static Supply[] Mining => [
        One<MiningComputer>(), One<MiningRemote>(), One<MiningRemote>(), One<MiningRemote>(),
        (ItemID.Wood, 200), (ItemID.Rope, 200), (ItemID.Torch, 80),
        (ItemID.GoldPickaxe, 1), (ItemID.IronBar, 30), (ItemID.GoldBar, 30),
        (ItemID.Chest, 2), (ItemID.StoneBlock, 200), (ItemID.WoodPlatform, 100)
    ];
    internal static Supply[] Combat => [
        One<CombatFolded>(), (ItemID.WoodenBow, 1), (ItemID.WoodenArrow, 200), One<Stabilizer>()
    ];

    // Include every registered combat component, skipping the starter kit's stabilizer.
    internal static Supply[] All => [
        .. Farming, .. Fishing, .. Mining, .. Combat,
        One<BlankRobot>(), (ItemID.IronAxe, 1),
        .. ModContent.GetInstance<VeejaRobotAssistant>().GetContent<CombatComponent>()
            .Where(component => component is not Stabilizer).Select(component => (component.Type, 1))
    ];

    internal static bool TryGrant(CommandCaller caller, Supply[] grant, out Item[] items)
    {
        Player player = caller.Player;
        items = [];
        // All or nothing, never spill the kit onto the ground.
        List<int> freeSlots = new(grant.Length);
        for (int slot = 0; slot < 50 && freeSlots.Count < grant.Length; slot++)
            if (player.inventory[slot].IsAir)
                freeSlots.Add(slot);
        if (freeSlots.Count < grant.Length)
        {
            caller.Reply(SentinelText.Get("CommandInventoryFull", grant.Length));
            return false;
        }

        items = new Item[grant.Length];
        for (int i = 0; i < grant.Length; i++)
        {
            items[i] = new Item();
            items[i].SetDefaults(grant[i].Type);
            items[i].stack = grant[i].Stack;
        }
        for (int i = 0; i < grant.Length; i++)
            player.inventory[freeSlots[i]] = items[i];
        return true;
    }
}
