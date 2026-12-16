using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Robots.Shared;

internal static class RobotRepair
{
    internal static int Seconds(int ticks) => (System.Math.Max(0, ticks) + 59) / 60;
    public const int Duration = 60 * 60;
    public const int BarCredit = Duration / 4;

    public static int RebuildLife(int remaining, int maximum) =>
        System.Math.Max(1, maximum * (Duration - remaining) / Duration);

    public static int FindBar(Player player)
    {
        for (int slot = 0; slot < 50; slot++)
        {
            Item bar = player.inventory[slot];
            if (!bar.IsAir && !bar.favorited && bar.type is ItemID.IronBar or ItemID.LeadBar)
                return slot;
        }
        return -1;
    }
}
