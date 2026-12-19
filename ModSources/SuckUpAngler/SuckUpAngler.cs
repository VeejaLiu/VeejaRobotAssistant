using System;
using MonoMod.Cil;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace SuckUpAngler;

public sealed class SuckUpAngler : Mod
{
    internal static bool ShopVisible { get; private set; }

    public override void Load()
    {
        if (Main.dedServ)
            return;

        IL_Main.GUIChatDrawInner += ModifyDialogue;
        On_Lang.AnglerQuestChat += QuestChat;
    }

    public override void Unload()
    {
        if (Main.dedServ)
            return;

        IL_Main.GUIChatDrawInner -= ModifyDialogue;
        On_Lang.AnglerQuestChat -= QuestChat;
        ShopVisible = false;
    }

    private static string QuestChat(On_Lang.orig_AnglerQuestChat original, bool turnIn)
    {
        // Vanilla sets the item preview and supplies the localized fishing location.
        string text = original(turnIn);
        if (turnIn)
            return AnglerChat.Praise(Main.rand.NextBool() ? "Thanks" : "Tribute");
        if (Main.anglerQuestFinished)
            return AnglerChat.Praise("Rest");

        int fish = Main.anglerQuestItemNetIDs[Main.anglerQuest];
        int split = text.LastIndexOf('\n');
        string hint = split >= 0 ? text[(split + 1)..].Trim() : string.Empty;
        if (split < 0 && fish >= ItemID.Count)
            hint = text;

        return AnglerChat.Praise("Request", Lang.GetItemNameValue(fish))
            + (hint.Length == 0 ? string.Empty : "\n" + hint);
    }

    private void ModifyDialogue(ILContext il)
    {
        var cursor = new ILCursor(il);
        // The last argument is the second action. Leave other mods' buttons alone.
        if (cursor.TryGotoNext(i => i.MatchCall<Main>("DrawNPCChatButtons")))
        {
            cursor.EmitDelegate<Func<string, string>>(button =>
            {
                ShopVisible = Main.LocalPlayer.TalkNPC?.type == NPCID.Angler
                    && string.IsNullOrEmpty(button);
                return ShopVisible ? Lang.inter[28].Value : button;
            });
        }
        else
            Logger.Warn("Could not add the Angler shop button.");

        cursor.Index = 0;
        if (cursor.TryGotoNext(MoveType.After, i => i.MatchLdfld<ShoppingSettings>("HappinessReport")))
            cursor.EmitDelegate<Func<string, string>>(report =>
                Main.LocalPlayer.TalkNPC?.type == NPCID.Angler
                    ? AnglerChat.Praise("Happiness") + "\n" + report : report);
    }
}
