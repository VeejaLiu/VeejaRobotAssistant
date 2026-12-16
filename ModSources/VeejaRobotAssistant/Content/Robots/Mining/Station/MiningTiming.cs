namespace VeejaRobotAssistant.Content.Robots.Mining;

internal static class MiningTiming
{
    // A tile breaks at 100 accumulated damage. The station uses the equipped
    // item's useTime, independent of any player's pickSpeed or buffs.
    internal static int BreakTicks(int useTime, int damage) =>
        damage <= 0 ? int.MaxValue : useTime * (1 + 99 / damage);
}
