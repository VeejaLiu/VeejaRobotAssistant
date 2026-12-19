#if VEEJA_DEV
using System.ComponentModel;

namespace VeejaRobotAssistant.Common.Configs;

public sealed class DeveloperConfig
{
    [DefaultValue(false)]
    public bool FastMiningTest { get; set; }

    [DefaultValue(false)]
    public bool UnlimitedSupplies { get; set; }

    [DefaultValue(false)]
    public bool EnableDebugLogging { get; set; }

    // Preserve the existing saved setting for the shared background log.
    [DefaultValue(true)]
    public bool MiningLogging { get; set; } = true;
}
#endif
