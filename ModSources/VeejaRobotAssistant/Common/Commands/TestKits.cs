#if VEEJA_DEV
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

    internal static Supply[] Robots => [
        One<GardenSentinelRemote>(), One<WoodlandSentinelRemote>(), One<FishingSentinelRemote>(),
        One<MiningComputer>(), One<MiningRemote>(), One<CombatFolded>()
    ];
    internal static Supply[] Garden => [
        One<GardenSentinelRemote>(), (ItemID.DaybloomSeeds, 10), (ItemID.MoonglowSeeds, 10),
        (ItemID.BlinkrootSeeds, 10), (ItemID.ClayPot, 10)
    ];
    internal static Supply[] Woodland => [One<WoodlandSentinelRemote>(), (ItemID.Acorn, 10)];
    internal static Supply[] Fishing => [
        One<FishingSentinelRemote>(), (ItemID.ReinforcedFishingPole, 1), (ItemID.EnchantedNightcrawler, 20)
    ];
    private static Supply[] StarterMining => [
        One<MiningComputer>(), One<MiningRemote>(), (ItemID.GoldPickaxe, 1), (ItemID.Chest, 1),
        (ItemID.Rope, 1000), (ItemID.Torch, 1000), (ItemID.StoneBlock, 100), (ItemID.WoodPlatform, 100)
    ];
    private static Supply[] MiningSupplies => [
        (ItemID.Rope, 9999), (ItemID.Torch, 9999), (ItemID.StoneBlock, 9999), (ItemID.WoodPlatform, 9999)
    ];

    internal static Supply[]? Mining(string[] args)
    {
        // Each folded miner carries its own state and occupies one slot.
        var robot = One<MiningRemote>();
        return args switch
        {
            [_, _] or [_, _, "kit"] => [
                One<MiningComputer>(), .. Enumerable.Repeat(robot, 10),
                (ItemID.SolarFlarePickaxe, 1), (ItemID.Chest, 1), .. MiningSupplies
            ],
            [_, _, "robot"] => [robot],
            [_, _, "robot", var count] when int.TryParse(count, out int n) && n is >= 1 and <= 50
                => Enumerable.Repeat(robot, n).ToArray(),
            [_, _, "computer"] => [One<MiningComputer>()],
            [_, _, "pick"] => [(ItemID.SolarFlarePickaxe, 1)],
            [_, _, "supplies"] => MiningSupplies,
            _ => null
        };
    }

    internal static Supply[] Chips => ModContent.GetInstance<VeejaRobotAssistant>()
        .GetContent<CombatChip>().Select(chip => (chip.Type, 1)).ToArray();

    // Five personal upgrade tracks at 8 bars and two fleet tracks at 15 per tier.
    internal static Supply[] Upgrade => [
        (ItemID.IronBar, 70), (ItemID.GoldBar, 70), One<UpgradeII>(), One<UpgradeIII>()
    ];
    internal static Supply[] All => [.. Garden, .. Woodland, .. Fishing, .. StarterMining, .. Combat];

    // Keep the original 44-slot test loadout available separately.
    private static Supply[] FullMining => [
        One<MiningComputer>(), One<MiningRemote>(), One<MiningRemote>(), One<MiningRemote>(),
        (ItemID.Wood, 200), (ItemID.Rope, 200), (ItemID.Torch, 80),
        (ItemID.GoldPickaxe, 1), (ItemID.IronBar, 30), (ItemID.GoldBar, 30),
        (ItemID.Chest, 2), (ItemID.StoneBlock, 200), (ItemID.WoodPlatform, 100)
    ];
    internal static Supply[] Combat => [
        One<CombatFolded>(), (ItemID.WoodenBow, 1), (ItemID.WoodenArrow, 200), One<Stabilizer>()
    ];

    // Include every registered combat component, skipping the starter kit's stabilizer.
    internal static Supply[] Full => [
        One<GardenSentinelRemote>(), .. Seeds, (ItemID.ClayPot, 50), (ItemID.DirtRod, 1),
        One<WoodlandSentinelRemote>(), (ItemID.Acorn, 50),
        One<FishingSentinelRemote>(), (ItemID.ReinforcedFishingPole, 1), (ItemID.EnchantedNightcrawler, 50),
        .. FullMining, .. Combat,
        One<BlankRobot>(), (ItemID.IronAxe, 1),
        .. ModContent.GetInstance<VeejaRobotAssistant>().GetContent<CombatComponent>()
            .Where(component => component is not Stabilizer).Select(component => (component.Type, 1))
    ];

    internal static bool TryGrant(CommandCaller caller, Supply[] grant, out Item[] items)
    {
        const int slots = 50;
        var inventory = caller.Player.inventory;
        items = grant.Select(entry => new Item(entry.Type, entry.Stack)).ToArray();

        // Simulate merges on copies. Extra slots measure overflow without changing the player.
        var staged = inventory.Take(slots).Select(item => item.Clone())
            .Concat(grant.Select(_ => new Item())).ToArray();
        foreach (var item in items)
            InventoryTransfer.Store(staged, item.Clone());

        int overflow = staged.Skip(slots).Count(item => !item.IsAir);
        if (overflow > 0)
        {
            int free = inventory.Take(slots).Count(item => item.IsAir);
            caller.Reply(SentinelText.Get("CommandInventoryFull", free + overflow));
            return false;
        }

        for (int i = 0; i < slots; i++)
            if (inventory[i].stack != staged[i].stack || inventory[i].type != staged[i].type)
                inventory[i] = staged[i];
        return true;
    }
}
#endif
