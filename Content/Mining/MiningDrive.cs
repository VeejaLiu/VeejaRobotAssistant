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
    private int drive = 1, movement = 1, cargoLevel = 1;
    internal int CargoSize => cargoLevel * SlotsPerLevel;
    private static int MovePercent(int level) => 100 + 40 * (level - 1);
    private float MoveMultiplier => Automation.FastMiningTest ? 8f : MovePercent(movement) / 100f;
    internal static int BaseDigTicks(int level) => level switch { 3 => 30, 2 => 55, _ => 90 };
    internal int DigTicks => Automation.FastMiningTest ? 1 : BaseDigTicks(drive);

    internal int Level(Part part) => part switch { Part.Drill => drive, Part.Movement => movement, _ => cargoLevel };
    internal static int MaxLevel(Part part) => part == Part.Cargo ? 4 : 3;
    internal static string UpgradeBenefit(Part part, int level)
    {
        bool max = level == MaxLevel(part);
        if (part == Part.Movement) return Text(max ? "MovementMax" : "MovementGain");
        if (part == Part.Cargo)
            return max ? Text("CargoMax", level * SlotsPerLevel)
                : Text("CargoGain", level * SlotsPerLevel, (level + 1) * SlotsPerLevel);

        return Text(level switch { 1 => "DrillUnlock", 2 => "DrillFaster", _ => "DrillMax" });
    }

    internal static int UpgradeCost(int level) => level == 1 ? 8 : 10;
    internal static string UpgradeLabel(int level) =>
        Text(level switch { 1 => "UpgradeIron", 2 => "UpgradeGold", _ => "UpgradeHell" }, UpgradeCost(level));

    private System.Collections.Generic.IEnumerable<Item> UpgradeStacks(int level) =>
        Storage().SelectMany(slots => slots).Where(item => !item.IsAir && !item.favorited && (level switch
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
        if (Main.netMode != NetmodeID.SinglePlayer || level >= MaxLevel(part) || !CheckRoom(true)) return false;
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
                foreach (Route route in Routes)
                    if (route.ProblemKey == "NeedDrillII") route.Obstacle = null;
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
        StationLog($"upgrade part={part} level={Level(part)} ticksPerTile={DigTicks} movement={MoveMultiplier} cargo={CargoSize}");
        Main.NewText(Text("Upgraded", Text(part + "Section"), Level(part)));
        return true;
    }
}
