using System.ComponentModel;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Terraria;
using Terraria.ModLoader.Config;

namespace VeejaRobotAssistant.Common.Configs;

public sealed class RobotAssistantClientConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    [Header("General")]
    [DefaultValue(5)]
    [Range(1, 30)]
    public int ScanIntervalSeconds { get; set; } = 5;

    [DefaultValue(false)]
    public bool ShowWorkAreaByDefault { get; set; }

    [Header("Garden")]
    [DefaultValue(20)]
    [Range(5, 60)]
    public int GardenWorkRadius { get; set; } = 20;

    [Header("Woodland")]
    [DefaultValue(20)]
    [Range(10, 100)]
    public int WoodlandWorkRadius { get; set; } = 20;

    [Expand(false)]
    public MiningAutomationConfig Mining { get; set; } = new();

#if VEEJA_DEV
    [Expand(false)]
    public DeveloperConfig Developer { get; set; } = new();
#endif

    public override void OnLoaded()
    {
        if (Main.dedServ) return;
        ImportLegacy(Path.Combine(Main.SavePath, "ModConfigs"));
    }

    // Old files stay intact. Once a group has been saved, even an empty group wins.
    internal void ImportLegacy(string directory)
    {
        string FileFor(string name) => Path.Combine(directory, $"VeejaRobotAssistant_{name}.json");
        void Import(string key, object group)
        {
            string source = FileFor(group.GetType().Name);
            if (!File.Exists(source)) return;
            try
            {
                string current = FileFor(nameof(RobotAssistantClientConfig));
                if (File.Exists(current) && JObject.Parse(File.ReadAllText(current)).ContainsKey(key)) return;
                JsonConvert.PopulateObject(File.ReadAllText(source), group);
            }
            catch (System.Exception ex) when (ex is IOException or System.UnauthorizedAccessException or JsonException)
            {
                Mod.Logger.Warn($"Could not import {key} settings", ex);
            }
        }
        Import(nameof(Mining), Mining);
#if VEEJA_DEV
        Import(nameof(Developer), Developer);
#endif
    }
}
