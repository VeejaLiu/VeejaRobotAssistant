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
    internal enum Part { Movement = 1, Cargo = 2 }
    internal const int MaxCargoSlots = RobotCargo.MaxSlots;
    private int movement = 1, cargoLevel = 1;
    internal int CargoSize => RobotCargo.Capacity(cargoLevel);
    private static float MoveSpeed(int level) => RobotMovement.Speed(2f, level);
    private string TravelSpeed => Automation.FastMiningTest ? "instant" : $"{RobotMovement.Percent(movement)}%";
    private const int FastTravelLimit = 4096;
    private const int FastWorkLimit = 64;
    internal int Level(Part part) => part == Part.Movement ? movement : cargoLevel;
    internal const int MaxLevel = UpgradeBars.MaxLevel;
    internal static string UpgradeBenefit(Part part, int level)
    {
        bool max = level >= MaxLevel;
        if (part == Part.Movement) return Text(max ? "MovementMax" : "MovementGain");
        return max ? Text("CargoMax", RobotCargo.Capacity(level))
            : Text("CargoGain", RobotCargo.Capacity(level), RobotCargo.Capacity(level + 1));
    }

    internal static int UpgradeCost(int level) => UpgradeBars.Cost(level, fleet: true);
    internal static string UpgradeLabel(int level) =>
        Text(level == 1 ? "UpgradeIron" : "UpgradeGold", UpgradeCost(level));

    private System.Collections.Generic.IEnumerable<Item> UpgradeStacks(int level) =>
        (Main.dedServ ? Enumerable.Empty<Item>() : Main.LocalPlayer.inventory.Take(50)).Concat(Storage().SelectMany(slots => slots))
        .Where(item => UpgradeBars.Accepts(item, level));

    internal int AvailableBars(int level) => UpgradeStacks(level).Sum(item => item.stack);

    internal bool Upgrade(Part part)
    {
        int level = Level(part);
        if (part is not (Part.Movement or Part.Cargo) ||
            Main.netMode == NetmodeID.MultiplayerClient || level >= MaxLevel || !CheckRoom(true)) return false;
        if (!UpgradeBars.TrySpend(level, UpgradeStacks(level), fleet: true))
        {
            Main.NewText(Text("NeedBars", UpgradeLabel(level)));
            return false;
        }
        switch (part)
        {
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
        StationLog($"upgrade part={part} level={Level(part)} ticksPerHit={DigTicks} movement={TravelSpeed} cargo={CargoSize}");
        Main.NewText(Text("Upgraded", Text(part + "Section"), Level(part)));
        return true;
    }
}
