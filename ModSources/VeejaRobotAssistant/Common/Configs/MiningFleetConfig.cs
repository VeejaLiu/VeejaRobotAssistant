using System;
using System.ComponentModel;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader.Config;

namespace VeejaRobotAssistant.Common.Configs;

public sealed class MiningFleetConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ServerSide;

    private const int Maximum = 32;
    private const int DefaultLimit = 8;
    private int limit = DefaultLimit;

    [DefaultValue(DefaultLimit), Range(1, Maximum), Slider]
    public int DeploymentLimit
    {
        get => limit;
        set => limit = Math.Clamp(value, 1, Maximum);
    }

    internal bool CanDeploy(int deployed) => deployed < DeploymentLimit;

    public override bool AcceptClientChanges(ModConfig pendingConfig, int whoAmI, ref NetworkText message)
    {
        if (NetMessage.DoesPlayerSlotCountAsAHost(whoAmI)) return true;
        message = NetworkText.FromKey("Mods.VeejaRobotAssistant.Configs.MiningFleetConfig.HostOnly");
        return false;
    }
}
