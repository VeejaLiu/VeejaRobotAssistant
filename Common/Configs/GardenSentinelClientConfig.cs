using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace VeejasGardenSentinel.Common.Configs;

public sealed class GardenSentinelClientConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    [DefaultValue(true)]
    public bool EnableDebugLogging { get; set; } = true;
}
