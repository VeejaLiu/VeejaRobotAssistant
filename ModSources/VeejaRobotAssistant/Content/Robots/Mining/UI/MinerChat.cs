using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.UI.Chat;
using static VeejaRobotAssistant.Content.Robots.Mining.MiningStation;

namespace VeejaRobotAssistant.Content.Robots.Mining;

public sealed partial class MiningUI
{
    public override void Load() => On_Main.DrawNPCChatButtons += DrawMinerButtons;

    private void DrawMinerButtons(On_Main.orig_DrawNPCChatButtons orig, int brightness, Color color,
        int lines, string first, string second)
    {
        orig(brightness, color, lines, first, second);
        Player player = Main.LocalPlayer;
        int index = player.talkNPC;
        if (Main.netMode != NetmodeID.SinglePlayer || (uint)index >= Main.maxNPCs ||
            !Main.npc[index].active || Main.npc[index].ModNPC is not MiningTerminal { Unit: Miner unit } ||
            !Current.Fleet.Contains(unit) || first != Text("Manage") || second != Text("Recall")) return;

        // Vanilla exposes two actions plus Close. Align the extra action with the same row.
        string label = Text("TabCargo");
        var font = FontAssets.MouseText.Value;
        Vector2 size = ChatManager.GetStringSize(font, label, new Vector2(.9f));
        Vector2 pos = new(Main.screenWidth / 2 + 228 - size.X, 130 + lines * 30);
        bool hover = new Rectangle((int)pos.X, (int)pos.Y, (int)size.X, (int)size.Y)
            .Contains(Main.mouseX, Main.mouseY);
        ChatManager.DrawColorCodedStringWithShadow(Main.spriteBatch, font, label, pos,
            hover ? Color.White : color, 0f, Vector2.Zero, new Vector2(.9f));
        if (!hover) return;
        player.mouseInterface = true;
        if (!Main.mouseLeft || !Main.mouseLeftRelease) return;
        Main.mouseLeftRelease = false;
        Open(unit);
    }
}
