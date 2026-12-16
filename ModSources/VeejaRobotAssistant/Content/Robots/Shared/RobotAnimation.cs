using System;

namespace VeejaRobotAssistant.Content.Robots.Shared;

// Timing is in simulation ticks (60 Hz), independent of rendering rate.
internal enum RobotWorkAnimation { None, Harvest, Replant, Chop }

internal static class RobotAnimation
{
    public const int FrameWidth = 80;
    public const int FrameHeight = 72;
    public const int WorkDuration = 72;
    public const int HarvestImpact = 24;
    public const int SeedRelease = 18;

    public static bool IsChopImpact(int tick) => tick is 16 or 40 or 64;

    public static int Frame(bool woodland, RobotWorkAnimation work, int tick, bool moving)
    {
        tick = Math.Max(0, tick);
        if (work == RobotWorkAnimation.Chop)
        {
            // Each 24-tick swing has six nonuniform frames: 6,5,3,2,4,4.
            int local = Math.Min(tick, WorkDuration - 1) % 24;
            int pose = local < 6 ? 0 : local < 11 ? 1 : local < 14 ? 2 : local < 16 ? 3 : local < 20 ? 4 : 5;
            return 14 + Math.Min(tick, WorkDuration - 1) / 24 * 6 + pose;
        }
        if (work is RobotWorkAnimation.Harvest or RobotWorkAnimation.Replant)
            return (work == RobotWorkAnimation.Harvest ? 12 : 24) + Math.Min(tick, WorkDuration - 1) / 6;
        if (moving)
            return 6 + tick / 5 % (woodland ? 8 : 6);
        return tick / (woodland ? 8 : 7) % 6;
    }
}
