using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace SuckUpAngler;

public sealed class QuestSystem : ModSystem
{
    public override void PostUpdateWorld()
    {
        // Vanilla records the player name on the server and sets the flag in single player.
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        bool completed = Main.netMode == NetmodeID.Server
            ? Main.anglerWhoFinishedToday.Count > 0
            : Main.anglerQuestFinished;

        // Vanilla clears both completion markers and broadcasts the next quest.
        if (completed && ModContent.GetInstance<QuestConfig>().RepeatQuests)
            Main.AnglerQuestSwap();
    }
}
