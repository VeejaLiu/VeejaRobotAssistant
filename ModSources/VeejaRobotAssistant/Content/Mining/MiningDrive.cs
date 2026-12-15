using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using VeejaRobotAssistant.Common.Configs;

namespace VeejaRobotAssistant.Content.Mining;

public sealed partial class MiningStation
{
    internal static MiningAutomationConfig Automation => ModContent.GetInstance<MiningAutomationConfig>();
    internal enum Part { Drill, Movement, Cargo }
    private const int SlotsPerLevel = 20;
    internal const int MaxCargoSlots = SlotsPerLevel * MaxLevel;
    private int drive = 1, movement = 1, cargoLevel = 1;
    internal int CargoSize => cargoLevel * SlotsPerLevel;
    private static float MoveSpeed(int level) => level switch { 4 => 4.8f, 3 => 3.6f, 2 => 2.8f, _ => 2f };
    private string TravelSpeed => Automation.FastMiningTest ? "instant" : $"{MoveSpeed(movement)}x";
    private const int FastTravelLimit = 4096;
    private const int FastWorkLimit = 64;
    internal static float BaseDigTicks(int level) => level switch { 4 => 7.5f, 3 => 15f, 2 => 27.5f, _ => 45f };
    internal float DigTicks => Automation.FastMiningTest ? 1 : BaseDigTicks(drive);

    internal int Level(Part part) => part switch { Part.Drill => drive, Part.Movement => movement, _ => cargoLevel };
    internal const int MaxLevel = 4;
    internal static string UpgradeBenefit(Part part, int level)
    {
        bool max = level == MaxLevel;
        if (part == Part.Movement) return Text(max ? "MovementMax" : "MovementGain");
        if (part == Part.Cargo)
            return max ? Text("CargoMax", level * SlotsPerLevel)
                : Text("CargoGain", level * SlotsPerLevel, (level + 1) * SlotsPerLevel);

        return Text(level switch { 1 => "DrillUnlock", 2 => "DrillFaster", 3 => "DrillFastest", _ => "DrillMax" });
    }

    internal static int UpgradeCost(int level) => level == 1 ? 8 : 10;
    internal static string UpgradeLabel(int level) =>
        Text(level switch { 1 => "UpgradeIron", 2 => "UpgradeGold", _ => "UpgradeHell" }, UpgradeCost(level));

    private System.Collections.Generic.IEnumerable<Item> UpgradeStacks(int level) =>
        (Main.dedServ ? Enumerable.Empty<Item>() : Main.LocalPlayer.inventory.Take(50)).Concat(Storage().SelectMany(slots => slots))
        .Where(item => !item.IsAir && !item.favorited && (level switch
        {
            1 => item.type is ItemID.IronBar or ItemID.LeadBar,
            2 => item.type is ItemID.GoldBar or ItemID.PlatinumBar,
            3 => item.type == ItemID.HellstoneBar,
            _ => false
        }));
    internal int AvailableBars(int level) => UpgradeStacks(level).Sum(item => item.stack);

    internal bool Upgrade(Part part)
    {
        int level = Level(part);
        if (Main.netMode == NetmodeID.MultiplayerClient || level >= MaxLevel || !CheckRoom(true)) return false;
        var stacks = UpgradeStacks(level).ToArray();
        int remaining = UpgradeCost(level);
        if (stacks.Sum(item => item.stack) < remaining)
        {
            Main.NewText(Text("NeedBars", UpgradeLabel(level)));
            return false;
        }
        foreach (var item in stacks)
        {
            int take = System.Math.Min(item.stack, remaining);
            item.stack -= take;
            if (item.stack == 0) item.TurnToAir();
            remaining -= take;
            if (remaining == 0) break;
        }
        switch (part)
        {
            case Part.Drill:
                drive++;
                WakeDispatch();
                foreach (Route route in WorkRecords)
                {
                    // A bypass may have hit a different obstacle at the other end.
                    if (route.RetryPower > DrillPower(drive)) continue;
                    route.RetryPower = int.MaxValue;
                    route.Obstacle = null;
                    route.ProblemKey = null;
                    StationLog($"drill-retry level={route.Level} side={route.Side} offset={route.Offset} drive={drive}");
                }
                foreach (Miner miner in Fleet) miner.Scanned = null;
                if (Running && Automation.Rope && Routes.Count > 0) TryReturnForOre();
                break;
            case Part.Movement:
                movement++;
                break;
            case Part.Cargo:
                cargoLevel++;
                foreach (var miner in Fleet)
                {
                    var expanded = Empty(CargoSize);
                    miner.Cargo.CopyTo(expanded, 0);
                    miner.Cargo = expanded;
                }
                break;
        }
        StationLog($"upgrade part={part} level={Level(part)} ticksPerTile={DigTicks} movement={TravelSpeed} cargo={CargoSize}");
        Main.NewText(Text("Upgraded", Text(part + "Section"), Level(part)));
        return true;
    }
}
