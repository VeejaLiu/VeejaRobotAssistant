using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using VeejaRobotAssistant.Common.UI;
using VeejaRobotAssistant.Common.Configs;
using Terraria.ModLoader.Config;
using System.Linq;
using VeejaRobotAssistant.Content.Robots.Mining;

internal static class WindowChecks
{
    private static void CheckConfigs()
    {
        var configs = typeof(RobotAssistantClientConfig).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(ModConfig).IsAssignableFrom(type)).ToArray();
        if (configs.Length != 2 || !configs.Contains(typeof(RobotAssistantClientConfig)) ||
            !configs.Contains(typeof(MiningFleetConfig))) throw new Exception("Config menu count");
        string directory = Directory.CreateDirectory(Path.Combine(Main.SavePath, "config-test")).FullName;
        string PathFor(string name) => Path.Combine(directory, $"VeejaRobotAssistant_{name}.json");
        File.WriteAllText(PathFor(nameof(MiningAutomationConfig)), """{"Rope":false,"Preview":false}""");
        var config = new RobotAssistantClientConfig { ScanIntervalSeconds = 3 };
        config.ImportLegacy(directory);
        if (config.Mining.Rope || config.Mining.Preview || !config.Mining.Lights ||
            config.ScanIntervalSeconds != 3) throw new Exception("Legacy mining options");
        File.WriteAllText(PathFor(nameof(RobotAssistantClientConfig)), """{"Mining":{}}""");
        config = new RobotAssistantClientConfig();
        config.ImportLegacy(directory);
        if (!config.Mining.Rope) throw new Exception("New config must override legacy options");
        Console.WriteLine("checked config menus and migration");
    }

    public static void Run()
    {
        CheckConfigs();
        string file = Path.Combine(Main.SavePath, "window-test.json");
        int warnings = 0;
        RobotWindowPositions Open() => new(file, _ => warnings++);
        var store = Open();
        store.Save("mining", new Vector2(.1f, .7f));
        store.Save("forestCenter", new Vector2(.5f, .25f));
        store = Open();
        if (store.Read("mining") != new Vector2(.1f, .7f) ||
            store.Read("forestCenter") != new Vector2(.5f, .25f) ||
            store.Read("farmCenter") != null || warnings != 0)
            throw new Exception("Window position reload");
        float x = RobotWindowPositions.Fraction(200, 800);
        if (Math.Abs(RobotWindowPositions.Offset(x, 800) - 200) > .01f ||
            RobotWindowPositions.Offset(x, 120) is < 8 or > 112 ||
            RobotWindowPositions.Offset(1, -80) != 8)
            throw new Exception("Window position scaling");
        File.WriteAllText(file, "{");
        if (Open().Read("mining") != null || warnings != 1) throw new Exception("Damaged layout");
        Console.WriteLine("checked independent window positions, reload, resize and invalid settings");

        var miner = new Miner { Cargo = MiningStation.Empty(20) };
        if (MinePanel.VisibleCargo(miner, 0).Length != 20 || MinePanel.CargoPages(40) != 1)
            throw new Exception("Base pack");
        miner.Cargo = MiningStation.Empty(80);
        miner.Cargo[79] = new Item(ItemID.StoneBlock, 55);
        if (MinePanel.CargoPages(80) != 2 || MinePanel.VisibleCargo(miner, 1)[39].stack != 55 ||
            !MinePanel.VisibleCargo(miner, 0)[39].IsAir) throw new Exception("Pack pages");
        miner.Cargo[79].TurnToAir();
        if (!MinePanel.VisibleCargo(miner, 1)[39].IsAir) throw new Exception("Stale cargo");
        Console.WriteLine("checked miner cargo, upgrades, page boundaries and unloading");
    }
}
