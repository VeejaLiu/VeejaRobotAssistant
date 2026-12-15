using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Common;

internal static class RobotPotions
{
    // Stations and fishing robots are shared. Choose one player before checking any effects.
    internal static Player? Nearest(Vector2 position)
    {
        if (Main.netMode == NetmodeID.SinglePlayer)
            return Main.LocalPlayer is { active: true, dead: false } local ? local : null;

        Player? result = null;
        float best = float.MaxValue;
        foreach (Player player in Main.ActivePlayers)
        {
            if (player.dead) continue;
            float distance = Vector2.DistanceSquared(position, player.Center);
            if (distance >= best) continue;
            result = player;
            best = distance;
        }
        return result;
    }

    internal static int FishingBonus(Player? player) => player?.HasBuff(BuffID.Fishing) == true ? 15 : 0;

    internal static void ApplyFishing(Player fisher, Vector2 spot)
    {
        Player? player = Nearest(spot);
        fisher.fishingSkill = FishingBonus(player);
        fisher.cratePotion = player?.HasBuff(BuffID.Crate) == true;
    }
}
