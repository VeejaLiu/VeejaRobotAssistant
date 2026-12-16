using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using VeejaRobotAssistant.Common.Configs;
using VeejaRobotAssistant.Common.Upgrades;
using VeejaRobotAssistant.Content.Robots.Shared;

namespace VeejaRobotAssistant.Content.Robots.Mining;

public sealed partial class MiningStation
{
    internal static MiningAutomationConfig Automation => ModContent.GetInstance<MiningAutomationConfig>();
    internal enum Part { Drill, Movement, Cargo }
    internal const int MaxCargoSlots = RobotCargo.MaxSlots;
    private int drive = 1, movement = 1, cargoLevel = 1;
    internal int CargoSize => RobotCargo.Capacity(cargoLevel);
    private static float MoveSpeed(int level) => RobotMovement.Speed(2f, level);
    private string TravelSpeed => Automation.FastMiningTest ? "instant" : $"{RobotMovement.Percent(movement)}%";
    private const int FastTravelLimit = 4096;
    private const int FastWorkLimit = 64;
    internal static float BaseDigTicks(int level) => level switch { 4 => 7.5f, 3 => 15f, 2 => 27.5f, _ => 45f };
    internal float DigTicks => Automation.FastMiningTest ? 1 : BaseDigTicks(drive);

    internal int Level(Part part) => part switch { Part.Drill => drive, Part.Movement => movement, _ => cargoLevel };
    internal const int MaxLevel = UpgradeBars.MaxLevel;
    internal static string UpgradeBenefit(Part part, int level)
    {
        bool max = level == MaxLevel;
        if (part == Part.Movement) return Text(max ? "MovementMax" : "MovementGain");
        if (part == Part.Cargo)
            return max ? Text("CargoMax", RobotCargo.Capacity(level))
                : Text("CargoGain", RobotCargo.Capacity(level), RobotCargo.Capacity(level + 1));

        return Text(level switch { 1 => "DrillUnlock", 2 => "DrillFaster", 3 => "DrillFastest", _ => "DrillMax" });
    }

    internal static int UpgradeCost(int level) => UpgradeBars.Cost(level);
    internal static string UpgradeLabel(int level) =>
        Text(level switch { 1 => "UpgradeIron", 2 => "UpgradeGold", _ => "UpgradeHell" }, UpgradeCost(level));

    private System.Collections.Generic.IEnumerable<Item> UpgradeStacks(int level) =>
        (Main.dedServ ? Enumerable.Empty<Item>() : Main.LocalPlayer.inventory.Take(50)).Concat(Storage().SelectMany(slots => slots))
        .Where(item => UpgradeBars.Accepts(item, level));

    internal int AvailableBars(int level) => UpgradeStacks(level).Sum(item => item.stack);

    internal bool Upgrade(Part part)
    {
        int level = Level(part);
        if (part is not (Part.Drill or Part.Movement or Part.Cargo) ||
            Main.netMode == NetmodeID.MultiplayerClient || level >= MaxLevel || !CheckRoom(true)) return false;
        if (!UpgradeBars.TrySpend(level, UpgradeStacks(level)))
        {
            Main.NewText(Text("NeedBars", UpgradeLabel(level)));
            return false;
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
                    miner.Cargo = RobotCargo.Resize(miner.Cargo, CargoSize);
                }
                break;
        }
        StationLog($"upgrade part={part} level={Level(part)} ticksPerTile={DigTicks} movement={TravelSpeed} cargo={CargoSize}");
        Main.NewText(Text("Upgraded", Text(part + "Section"), Level(part)));
        return true;
    }
}
