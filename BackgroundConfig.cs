using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace KeepRunning;

public sealed class BackgroundConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    [DefaultValue(true)]
    public bool RunInBackground { get; set; } = true;
}
