using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace VeejaRobotAssistant.Common.Configs;

public sealed class RobotAssistantClientConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    [DefaultValue(false)]
    public bool EnableDebugLogging { get; set; }

    [DefaultValue(5)]
    [Terraria.ModLoader.Config.Range(1, 30)]
    public int ScanIntervalSeconds { get; set; } = 5;

    [DefaultValue(20)]
    [Terraria.ModLoader.Config.Range(5, 60)]
    public int GardenWorkRadius { get; set; } = 20;

    [DefaultValue(60)]
    [Terraria.ModLoader.Config.Range(10, 100)]
    public int WoodlandWorkRadius { get; set; } = 60;

    [DefaultValue(false)]
    public bool ShowWorkAreaByDefault { get; set; }
}
