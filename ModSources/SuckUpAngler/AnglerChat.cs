using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace SuckUpAngler;

public sealed class AnglerChat : GlobalNPC
{
    internal static string Praise(string key, string fish = "")
    {
        string title = Main.LocalPlayer.Male ? "Prince" : "Princess";
        return Language.GetTextValue("Mods.SuckUpAngler.Chat." + key,
            Language.GetTextValue("Mods.SuckUpAngler.Chat." + title), fish);
    }

    public override void GetChat(NPC npc, ref string chat)
    {
        if (npc.type == NPCID.Angler)
            chat = Praise(Main.rand.NextBool() ? "Welcome" : "Greeting");
    }

    public override bool PreChatButtonClicked(NPC npc, bool firstButton)
    {
        if (firstButton || npc.type != NPCID.Angler || !SuckUpAngler.ShopVisible)
            return true;

        Main.playerInventory = true;
        Main.stackSplit = 9999;
        Main.npcChatText = string.Empty;
        Main.npcChatCornerItem = 0;
        Main.SetNPCShopIndex(1);
        Main.instance.shop[Main.npcShop].SetupShop(
            NPCShopDatabase.GetShopName(npc.type, AnglerShop.ShopName), npc);
        return false;
    }
}
