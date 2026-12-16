namespace VeejaRobotAssistant.Content.Robots.Combat;

internal static class ChipRules
{
    internal static float Recovery(float basePercent, int level, bool inCombat) =>
        inCombat ? (level == 2 ? .5f : 0f) : basePercent * (1f + level * .5f);

    internal static int RepairTime(int work, int level) => (work * (4 - level) + 3) / 4;

    // Consume enough work to move the rounded ETA by exactly one tick. This
    // handles fractional rates without adding another save or network field.
    internal static int AdvanceRepair(int work, int level)
    {
        if (work <= 1) return 0;
        int next = work - 1;
        if (RepairTime(next, level) == RepairTime(work, level)) next--;
        return next;
    }
}
