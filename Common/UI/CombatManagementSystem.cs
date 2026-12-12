using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using VeejaRobotAssistant.Content.Combat;
using SentinelText = VeejaRobotAssistant.Content.Combat.CombatText;

namespace VeejaRobotAssistant.Common.UI;

[Autoload(Side = ModSide.Client)]
public sealed class CombatManagementSystem : ModSystem
{
    private CombatSentinel? current;
    private CombatSentinel? pendingRecall;
    private bool clearChat;
    private bool faultLogged;
    private string notice = string.Empty;
    private int noticeTicks;

    internal bool IsOpenFor(CombatSentinel robot) => ReferenceEquals(current, robot);
    internal void RequestRecall(CombatSentinel robot) => pendingRecall = robot;

    internal void Open(CombatSentinel robot)
    {
        if (!robot.CanManage(Main.LocalPlayer))
            return;
        current = robot;
        Main.playerInventory = true;
        clearChat = true;
        noticeTicks = 0;
    }

    private static void CloseChat()
    {
        Main.LocalPlayer.SetTalkNPC(-1);
        Main.npcChatCornerItem = 0;
        Main.npcChatText = string.Empty;
    }

    public override void OnWorldUnload()
    {
        current = pendingRecall = null;
        clearChat = false;
    }

    public override void UpdateUI(GameTime gameTime)
    {
        if (pendingRecall is CombatSentinel recall)
        {
            pendingRecall = null;
            CloseChat();
            recall.Recall(Main.LocalPlayer);
        }
        if (current is not CombatSentinel robot)
            return;
        if (clearChat)
        {
            CloseChat();
            clearChat = false;
        }
        if (!Main.playerInventory || !robot.CanManage(Main.LocalPlayer) ||
            (Main.keyState.IsKeyDown(Keys.Escape) && !Main.oldKeyState.IsKeyDown(Keys.Escape)))
            current = null;
        if (noticeTicks > 0)
            noticeTicks--;
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        if (current is null)
            return;
        int index = layers.FindIndex(layer => layer.Name == "Vanilla: Mouse Text");
        if (index >= 0)
            layers.Insert(index, new LegacyGameInterfaceLayer("Veeja Robot Assistant: Combat Management", DrawLayer, InterfaceScaleType.UI));
    }

    private bool DrawLayer()
    {
        if (current is not CombatSentinel robot || !robot.CanManage(Main.LocalPlayer))
            return true;
        try { DrawPanel(Main.spriteBatch, robot); }
        catch (Exception error)
        {
            if (!faultLogged)
                Mod.Logger.Error("Combat management UI was closed after an error.", error);
            faultLogged = true;
            current = null;
        }
        return true;
    }

    private void DrawPanel(SpriteBatch sb, CombatSentinel robot)
    {
        int width = 490, height = 344;
        float uiScale = Main.UIScale;
        int x = Math.Max(6, Math.Min((int)(Main.screenWidth / uiScale) - width - 10,
            ((int)(Main.screenWidth / uiScale) - width) / 2 + 100));
        int y = Math.Max(10, ((int)(Main.screenHeight / uiScale) - height) / 2);
        Rectangle panel = new(x, y, width, height);
        if (panel.Contains(Main.mouseX, Main.mouseY))
            Main.LocalPlayer.mouseInterface = true;
        Fill(sb, panel, new Color(59, 55, 72));
        Fill(sb, new Rectangle(x + 2, y + 2, width - 4, height - 4), new Color(24, 28, 41, 254));

        CombatLoadout kit = robot.Kit;
        Label(sb, SentinelText.Get("Title", kit.Tier), x + 14, y + 11, 1f, new Color(247, 206, 128));
        Button(sb, x + 452, y + 8, 28, 26, "×", () => current = null);
        Gauge(sb, x + 14, y + 43, 218, SentinelText.Get("Energy"), kit.Charge, robot.MaxCharge, new Color(105, 207, 162));
        Gauge(sb, x + 253, y + 43, 220, SentinelText.Get("Durability"), kit.Durability, robot.MaxDurability, new Color(226, 151, 106));

        Label(sb, SentinelText.Get("Weapons"), x + 16, y + 71);
        Label(sb, SentinelText.Get("Ammo"), x + 123, y + 71);
        Label(sb, SentinelText.Get("Chips"), x + 318, y + 71);
        for (int i = 0; i < 2; i++) Slot(sb, robot, i, x + 12 + 46 * i, y + 96);
        for (int i = 0; i < 4; i++) Slot(sb, robot, CombatLoadout.AmmoStart + i, x + 120 + 46 * i, y + 96);
        for (int i = 0; i < 3; i++) Slot(sb, robot, CombatLoadout.ChipStart + i, x + 315 + 46 * i, y + 96);

        Button(sb, x+12, y+153, 225, 27, SentinelText.Get("Mode", SentinelText.Get(kit.Mode.ToString())),
            () => kit.Mode = (CombatMode)(((int)kit.Mode + 1) % 3));
        Button(sb, x+251, y+153, 225, 27, SentinelText.Get("Priority", SentinelText.Get(kit.Priority.ToString())),
            () => kit.Priority = (TargetPriority)(((int)kit.Priority + 1) % 3));
        Button(sb, x+12, y+187, 225, 27, SentinelText.Get("Reanchor"), robot.Reanchor);
        Button(sb, x+251, y+187, 45, 27, "−", () => kit.PatrolTiles = Math.Max(6, kit.PatrolTiles - 2));
        Button(sb, x+430, y+187, 46, 27, "+", () => kit.PatrolTiles = Math.Min(40, kit.PatrolTiles + 2));
        Label(sb, SentinelText.Get("Range", kit.PatrolTiles), x+304, y+194, .70f);
        Button(sb, x+12, y+221, 225, 27, SentinelText.Get(kit.Emergency ? "FallbackOn" : "FallbackOff"),
            () => kit.Emergency = !kit.Emergency);
        Button(sb, x+251, y+221, 225, 27, SentinelText.Get(kit.ChestX < 0 ? "Bind" : "Unbind"), () =>
        {
            if (kit.ChestX >= 0)
                kit.ChestX = kit.ChestY = -1;
            else if (!robot.BindChest())
                Notify("BindHint");
        });

        Button(sb, x+12, y+257, 107, 28, SentinelText.Get("Charge"), () => { if (!robot.Battery(Main.LocalPlayer)) Notify("BatteryHint"); });
        Button(sb, x+127, y+257, 107, 28, SentinelText.Get("Repair"), () => { if (!robot.Repair(Main.LocalPlayer)) Notify("RepairHint"); });
        Button(sb, x+242, y+257, 107, 28, SentinelText.Get("Upgrade"), () => { if (!robot.Upgrade(Main.LocalPlayer)) Notify("UpgradeHint"); });
        Button(sb, x+357, y+257, 119, 28, SentinelText.Get("Recall"), () => RequestRecall(robot));
        Label(sb, noticeTicks > 0 ? notice : SentinelText.Get(robot.Status.ToString()), x+13, y+304, .72f,
            noticeTicks > 0 ? new Color(255, 188, 126) : Color.White);
    }

    private void Notify(string key) { notice = SentinelText.Get(key); noticeTicks = 235; }

    private void Slot(SpriteBatch sb, CombatSentinel robot, int index, int x, int y)
    {
        if (!robot.Kit.IsUnlocked(index))
        {
            Fill(sb, new Rectangle(x, y, 39, 39), new Color(47, 48, 60));
            Label(sb, "×", x+13, y+9, 1f, Color.Gray);
            return;
        }
        ref Item item = ref robot.Kit.Items[index];
        float originalScale = Main.inventoryScale;
        Main.inventoryScale = .74f;
        try
        {
            if (new Rectangle(x, y, 39, 39).Contains(Main.mouseX, Main.mouseY))
            {
                if (TakeClick())
                {
                    Item held = Main.mouseItem;
                    if (robot.Kit.Accepts(index, held))
                    {
                        // Do not swap full/mismatched stacks via implicit shift or bank shortcuts.
                        // Preserve the exact Item instances, including prefixes and mod-owned data.
                        if (!item.IsAir && !held.IsAir && item.type == held.type &&
                            ItemLoader.TryStackItems(item, held, out _))
                        {
                            if (held.stack <= 0) held.TurnToAir();
                        }
                        else
                            (item, Main.mouseItem) = (held, item);
                        robot.ClampVitals();
                    }
                    else
                        Notify("SlotRejected");
                }
                ItemSlot.MouseHover(ref item, ItemSlot.Context.BankItem);
            }
            ItemSlot.Draw(sb, ref item, ItemSlot.Context.BankItem, new Vector2(x, y));
        }
        finally { Main.inventoryScale = originalScale; }
    }

    private static bool TakeClick()
    {
        if (!Main.mouseLeft || !Main.mouseLeftRelease)
            return false;
        Main.mouseLeftRelease = false;
        return true;
    }

    private static void Button(SpriteBatch sb, int x, int y, int w, int h, string text, Action run)
    {
        Rectangle rect = new(x, y, w, h);
        bool hover = rect.Contains(Main.mouseX, Main.mouseY);
        Fill(sb, rect, hover ? new Color(83, 102, 119) : new Color(46, 57, 76));
        Utils.DrawBorderString(sb, text, new Vector2(x + w / 2f, y + h / 2f), Color.White, .72f, .5f, .45f);
        if (hover && TakeClick()) run();
    }

    private static void Gauge(SpriteBatch sb, int x, int y, int w, string name, float amount, float max, Color color)
    {
        Rectangle r = new(x, y, w, 21);
        Fill(sb, r, new Color(52, 50, 63));
        Fill(sb, new Rectangle(x, y, (int)(w * Math.Clamp(amount / max, 0, 1)), 21), color * .72f);
        Label(sb, $"{name}  {(int)Math.Ceiling(amount)} / {(int)max}", x + 5, y + 2, .68f);
    }

    private static void Label(SpriteBatch sb, string label, int x, int y, float size = .76f, Color? color = null) =>
        Utils.DrawBorderString(sb, label, new Vector2(x, y), color ?? Color.White, size);
    private static void Fill(SpriteBatch sb, Rectangle rect, Color color) => sb.Draw(TextureAssets.MagicPixel.Value, rect, color);
}
