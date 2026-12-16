using VeejaRobotAssistant.Common.Upgrades;

namespace VeejaRobotAssistant.Content.Robots.Shared;

internal static class RobotMovement
{
    internal const int MaxLevel = UpgradeBars.LegacyMaxLevel;
    internal static int Clamp(int level) => System.Math.Clamp(level, 1, MaxLevel);
    internal static float Speed(float initial, int level) => initial * Percent(level) / 100f;
    internal static int Percent(int level) => 100 + (Clamp(level) - 1) * 50;
}
