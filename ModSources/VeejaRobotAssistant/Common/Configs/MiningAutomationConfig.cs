using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace VeejaRobotAssistant.Common.Configs;

public sealed class MiningAutomationConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    [DefaultValue(false)]
    public bool FastMiningTest { get; set; }

    [DefaultValue(true)]
    public bool MiningLogging { get; set; } = true;

    [DefaultValue(true)]
    public bool Rope { get; set; } = true;

    [DefaultValue(true)]
    public bool Lights { get; set; } = true;

    [DefaultValue(true)]
    public bool Bridge { get; set; } = true;

    [DefaultValue(true)]
    public bool Track { get; set; } = true;

    [DefaultValue(true)]
    public bool PreventFlooding { get; set; } = true;

    [DefaultValue(true)]
    public bool CollectTerrain { get; set; } = true;

    [DefaultValue(true)]
    public bool SupplyReturn { get; set; } = true;

    [DefaultValue(true)]
    public bool FullReturn { get; set; } = true;

    [DefaultValue(true)]
    public bool Preview { get; set; } = true;
}
