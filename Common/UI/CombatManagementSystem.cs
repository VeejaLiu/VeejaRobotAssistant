using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader;
using Terraria.UI;
using VeejaRobotAssistant.Content.Combat;
using SentinelText = VeejaRobotAssistant.Content.Combat.CombatText;

namespace VeejaRobotAssistant.Common.UI;

[Autoload(Side = ModSide.Client)]
public sealed class CombatManagementSystem : ModSystem
{
    private UserInterface? userInterface;
    private CombatSentinel? current;
    private CombatSentinel? pendingRecall;
    private bool clearChat;
    private bool faultLogged;
    private string notice = string.Empty;
    private int noticeTicks;

    internal bool IsOpenFor(CombatSentinel robot) => ReferenceEquals(current, robot);
    internal bool HandleShiftDeposit(ref Item item)
    {
        if (current is not CombatSentinel robot || !Main.playerInventory || !robot.CanManage(Main.LocalPlayer))
            return false;
        if (robot.Kit.Deposit(ref item))
            SoundEngine.PlaySound(SoundID.Grab);
        else if (!item.favorited && !item.IsAir)
            Notify("BackpackRejected");
        // Consume the click even when full so it cannot fall through to quick trash.
        return true;
    }

    internal void RequestRecall(CombatSentinel robot) => pendingRecall = robot;

    internal void Open(CombatSentinel robot)
    {
        if (!robot.CanManage(Main.LocalPlayer))
            return;
        current = robot;
        userInterface ??= new UserInterface();
        userInterface.SetState(new CombatState(this, robot));
        Main.playerInventory = true;
        clearChat = true;
        noticeTicks = 0;
    }

    private void Close()
    {
        current = null;
        userInterface?.SetState(null);
    }

    private static void CloseChat()
    {
        Main.LocalPlayer.SetTalkNPC(-1);
        Main.npcChatCornerItem = 0;
        Main.npcChatText = string.Empty;
    }

    public override void OnWorldUnload()
    {
        Close();
        pendingRecall = null;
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
        {
            Close();
            return;
        }
        // Allow inventory transfers while suppressing item use in the world.
        Main.LocalPlayer.mouseInterface = true;
        try { userInterface?.Update(gameTime); }
        catch (Exception error) { HandleError(error); }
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
        try { userInterface?.Draw(Main.spriteBatch, new GameTime()); }
        catch (Exception error) { HandleError(error); }
        return true;
    }

    private void HandleError(Exception error)
    {
        if (!faultLogged)
            Mod.Logger.Error("Combat management UI was closed after an error.", error);
        faultLogged = true;
        Close();
    }

    private void Notify(string key)
    {
        notice = SentinelText.Get(key);
        noticeTicks = 235;
    }

    private sealed class CombatState(CombatManagementSystem owner, CombatSentinel robot) : UIState
    {
        public override void OnInitialize()
        {
            CombatLoadout kit = robot.Kit;
            RobotWindow window = new(442f, owner.Close);
            Append(window);

            void Add(UIElement element, int x, int y, int width, int height = 30)
            {
                element.Left.Set(x, 0);
                element.Top.Set(y, 0);
                element.Width.Set(width, 0);
                element.Height.Set(height, 0);
                window.Append(element);
            }

            void Button(int x, int y, int width, Func<string> text, Action action) =>
                Add(new RobotButton(text, action), x, y, width);

            void Group(string key, int start, int count, int left)
            {
                Add(new Caption(() => SentinelText.Get(key)), left, 44, count * 56, 22);
                for (int i = 0; i < count; i++)
                    Add(new EquipmentSlot(owner, robot, start + i), left + i * 56, 68, 52, 52);
            }

            Add(new Caption(() => SentinelText.Get("Title", kit.Tier), .9f), 12, 5, 240);
            Add(new DurabilityMeter(robot), 260, 6, 220);
            Group("Weapons", 0, 2, 12);
            Group("Ammo", CombatLoadout.AmmoStart, 4, 150);
            Group("Chips", CombatLoadout.ChipStart, 3, 400);

            Add(new Caption(() => SentinelText.Get("Backpack")), 12, 126, 552, 22);
            for (int i = 0; i < CombatLoadout.BackpackSize; i++)
                Add(new EquipmentSlot(owner, robot, CombatLoadout.BackpackStart + i),
                    12 + i % 10 * 56, 152 + i / 10 * 56, 52, 52);

            Button(12, 272, 270, () => SentinelText.Get("Mode", SentinelText.Get(kit.Mode.ToString())),
                () => kit.Mode = (CombatMode)(((int)kit.Mode + 1) % 3));
            Button(294, 272, 270, () => SentinelText.Get("Priority", SentinelText.Get(kit.Priority.ToString())),
                () => kit.Priority = (TargetPriority)(((int)kit.Priority + 1) % 3));
            Button(12, 309, 270, () => SentinelText.Get("Reanchor"), robot.Reanchor);
            Button(294, 309, 36, () => "−", () => kit.PatrolTiles = Math.Max(6, kit.PatrolTiles - 2));
            Add(new Caption(() => SentinelText.Get("Range", kit.PatrolTiles), centered: true), 330, 309, 198);
            Button(528, 309, 36, () => "+", () => kit.PatrolTiles = Math.Min(40, kit.PatrolTiles + 2));
            Button(12, 346, 270, () => SentinelText.Get("Upgrade"), () =>
            {
                if (!robot.Upgrade(Main.LocalPlayer)) owner.Notify("UpgradeHint");
            });
            Button(294, 346, 270, () => SentinelText.Get("Recall"), () => owner.RequestRecall(robot));
            Add(new Caption(() => owner.noticeTicks > 0 ? owner.notice :
                kit.Disabled ? robot.RepairStatus : SentinelText.Get(robot.Status.ToString()),
                highlight: () => owner.noticeTicks > 0), 12, 383, 552);
        }
    }

    private sealed class Caption(Func<string> text, float scale = .7f, bool centered = false,
        Func<bool>? highlight = null) : UIElement
    {
        protected override void DrawSelf(SpriteBatch batch)
        {
            CalculatedStyle box = GetDimensions();
            string label = text();
            float fit = Math.Min(scale, box.Width / Math.Max(1f, FontAssets.MouseText.Value.MeasureString(label).X));
            Vector2 position = box.Center();
            if (!centered) position.X = box.X;
            Utils.DrawBorderString(batch, label, position, highlight?.Invoke() == true ? Color.Gold : Color.White,
                fit, centered ? .5f : 0f, .45f);
        }
    }

    private sealed class DurabilityMeter(CombatSentinel robot) : UIPanel
    {
        protected override void DrawSelf(SpriteBatch batch)
        {
            base.DrawSelf(batch);
            Vector2 pos = GetDimensions().Position();
            Utils.DrawBorderString(batch, SentinelText.Get("Durability"), pos + new Vector2(10, 7), Color.White, .65f);
            RobotWindow.DrawMeter(batch, new Rectangle((int)pos.X + 80, (int)pos.Y + 6, 134, 18),
                robot.Kit.Durability, robot.MaxDurability, robot.Kit.Disabled);
        }
    }

    private sealed class EquipmentSlot(CombatManagementSystem owner, CombatSentinel robot, int index) : UIElement
    {
        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);
            if (!robot.Kit.IsUnlocked(index))
                return;
            ref Item item = ref robot.Kit.Items[index];
            if (index >= CombatLoadout.BackpackStart && ItemSlot.ShiftInUse && Main.mouseItem.IsAir && !item.IsAir)
            {
                item = Main.LocalPlayer.GetItem(Main.myPlayer, item.Clone(),
                    GetItemSettings.InventoryEntityToPlayerInventorySettings);
                Main.mouseLeftRelease = false;
                SoundEngine.PlaySound(SoundID.Grab);
                return;
            }
            Item held = Main.mouseItem;
            if (!robot.Kit.Accepts(index, held))
            {
                owner.Notify(index >= CombatLoadout.BackpackStart ? "BackpackRejected" : "SlotRejected");
                return;
            }

            if (!item.IsAir && !held.IsAir && item.type == held.type && ItemLoader.TryStackItems(item, held, out _))
            {
                if (held.stack <= 0) held.TurnToAir();
            }
            else
                (item, Main.mouseItem) = (held, item);
            robot.ClampVitals();
        }

        protected override void DrawSelf(SpriteBatch batch)
        {
            CalculatedStyle box = GetDimensions();
            if (!robot.Kit.IsUnlocked(index))
            {
                Utils.DrawInvBG(batch, box.ToRectangle(), new Color(44, 61, 110));
                Utils.DrawBorderString(batch, "×", box.Center(), Color.LightSteelBlue, 1f, .5f, .45f);
                return;
            }

            ref Item item = ref robot.Kit.Items[index];
            float originalScale = Main.inventoryScale;
            try
            {
                Main.inventoryScale = 1f;
                if (IsMouseHovering)
                    ItemSlot.MouseHover(ref item, ItemSlot.Context.BankItem);
                ItemSlot.Draw(batch, ref item, ItemSlot.Context.BankItem, box.Position());
            }
            finally { Main.inventoryScale = originalScale; }
        }
    }
}
