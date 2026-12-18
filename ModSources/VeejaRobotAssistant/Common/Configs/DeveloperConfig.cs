#if VEEJA_DEV
using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace VeejaRobotAssistant.Common.Configs;

public sealed class DeveloperConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    [DefaultValue(false)]
    public bool FastMiningTest { get; set; }

    [DefaultValue(false)]
    public bool UnlimitedSupplies { get; set; }

    [DefaultValue(false)]
    public bool EnableDebugLogging { get; set; }

    [DefaultValue(false)]
    public bool MiningLogging { get; set; }
}
#endif
