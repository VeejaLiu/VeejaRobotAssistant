using VeejaRobotAssistant.Content.Robots.Shared;
using System;
using VeejaRobotAssistant.Common.Upgrades;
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
using VeejaRobotAssistant.Common.UI;
using SentinelText = VeejaRobotAssistant.Content.Robots.Combat.CombatText;

namespace VeejaRobotAssistant.Content.Robots.Combat;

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
        if (userInterface?.CurrentState is not CombatState { UsesInventory: true } ||
            current is not CombatSentinel robot || !Main.playerInventory || !robot.CanManage(Main.LocalPlayer))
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
        clearChat = true;
        noticeTicks = 0;
    }

    private void Close()
    {
        if (userInterface?.CurrentState is CombatState state) state.RestoreInventory();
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
        if ((userInterface?.CurrentState is CombatState { UsesInventory: true } && !Main.playerInventory) ||
            Main.LocalPlayer.chest != -1 || Main.LocalPlayer.talkNPC >= 0 || !robot.CanManage(Main.LocalPlayer) ||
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
        private enum Page { Equipment, Settings, Upgrades }
        private readonly UIElement content = new();
        private readonly CombatLoadout kit = robot.Kit;
        private static readonly Color Accent = new(128, 226, 255);
        private Page? page;
        private bool openedInventory;
        internal bool UsesInventory => page == Page.Equipment;
        private static string Text(string key, params object[] args) => SentinelText.Get(key, args);

        internal void RestoreInventory()
        {
            if (openedInventory && Main.mouseItem.IsAir && Main.LocalPlayer.chest == -1 && Main.LocalPlayer.talkNPC < 0)
                Main.playerInventory = false;
            openedInventory = false;
        }

        private static void Place(UIElement parent, UIElement child, int x, int y, int w, int h)
        {
            child.Left.Set(x, 0);
            child.Top.Set(y, 0);
            child.Width.Set(w, 0);
            child.Height.Set(h, 0);
            parent.Append(child);
        }

        public override void OnInitialize()
        {
            RobotWindow window = new(350, owner.Close)
            {
                BackgroundColor = new Color(43, 59, 102) * .96f,
                BorderColor = new Color(106, 137, 198)
            };
            window.RestorePosition("combat");
            Append(window);
            window.Append(new RobotLabel(10, 10, 240, () => Text("Title", kit.Tier), alignLeft: true));
            Place(window, new DurabilityMeter(robot), 260, 6, 220, 30);
            foreach (Page target in Enum.GetValues<Page>())
                Place(window, new RobotTab(() => Text("Tab" + target), () => page == target,
                    () => Select(target)), (int)target * 194, 43, 188, 36);
            Place(window, content, 0, 89, 576, 190);
            var footer = new UIElement { VAlign = 1f };
            Place(window, footer, 0, 0, 576, 36);
            footer.Append(new RobotLabel(8, 6, 428, () => "", alignLeft: true)
            {
                Status = () => owner.noticeTicks > 0 ? new(RobotState.Idle, owner.notice) : robot.Report
            });
            Place(footer, new RobotButton(() => Text("Recall"), () => owner.RequestRecall(robot)), 448, 0, 128, 32);
            Select(Page.Equipment);
        }

        private void Select(Page next, bool refresh = false)
        {
            if (page == next && !refresh) return;
            bool hadInventory = UsesInventory;
            page = next;
            if (!UsesInventory) RestoreInventory();
            else if (!hadInventory)
            {
                openedInventory = !Main.playerInventory;
                Main.playerInventory = true;
            }
            owner.noticeTicks = 0;
            content.Parent.Height.Set(next == Page.Settings ? 350 : 492, 0);
            content.Height.Set(next == Page.Settings ? 190 : 332, 0);
            content.RemoveAllChildren();
            switch (next)
            {
                case Page.Equipment: Equipment(); Backpack(); break;
                case Page.Settings: Settings(); break;
                case Page.Upgrades: Upgrades(); break;
            }
            content.Parent.Recalculate();
        }

        private void Section(int x, int y, int width, int height) =>
            Place(content, new UIPanel { BackgroundColor = new Color(29, 42, 82) * .88f,
                BorderColor = new Color(84, 111, 172) }, x, y, width, height);

        private void Equipment()
        {
            void Group(string key, int x, int width, int start, int count, int unlocked)
            {
                Section(x, 0, width, 104);
                content.Append(new RobotLabel(x + 4, 10, width - 8,
                    () => Text(key) + $"  {unlocked}/{count}", color: Accent));
                int first = x + (width - count * 56 + 4) / 2;
                for (int i = 0; i < count; i++)
                    Place(content, new EquipmentSlot(owner, robot, start + i), first + i * 56, 40, 52, 52);
            }
            Group("Weapons", 0, 134, 0, 2, kit.WeaponCount);
            Group("Ammo", 142, 242, CombatLoadout.AmmoStart, 4, kit.AmmoCount);
            Group("Chips", 392, 184, CombatLoadout.ChipStart, 3, kit.ChipCount);
            content.Append(new RobotLabel(8, 284, 560, () => Text("EquipmentHelp")));
            content.Append(new RobotLabel(8, 308, 560, () => Text("SlotHelp"), color: Accent));
        }

        private int bagPage;

        private void TurnPage(int step)
        {
            bagPage = (bagPage + step + kit.CargoLevel) % kit.CargoLevel;
            Select(Page.Equipment, true);
        }

        private void Backpack()
        {
            content.Append(new RobotLabel(10, 114, 104, () => Text("Backpack"), color: Accent, alignLeft: true));
            if (kit.CargoLevel > 1)
            {
                Place(content, new RobotButton(() => "‹", () => TurnPage(-1)), 116, 110, 36, 30);
                content.Append(new RobotLabel(152, 114, 64, () => $"{bagPage + 1}/{kit.CargoLevel}"));
                Place(content, new RobotButton(() => "›", () => TurnPage(1)), 216, 110, 36, 30);
            }
            Place(content, new RobotButton(() => Text(kit.AutoLoot ? "LootOn" : "LootOff"),
                () => kit.AutoLoot = !kit.AutoLoot), 260, 110, 158, 30);
            content.Append(new RobotLabel(424, 114, 140, () =>
            {
                int used = 0;
                for (int i = CombatLoadout.BackpackStart; i < kit.Items.Length; i++)
                    if (!kit.Items[i].IsAir) used++;
                return Text("BagUsed", used, kit.BackpackSize);
            }));
            Section(0, 146, 576, 134);
            for (int i = 0; i < RobotCargo.PageSize; i++)
                Place(content, new EquipmentSlot(owner, robot, CombatLoadout.BackpackStart + bagPage * RobotCargo.PageSize + i),
                    10 + i % 10 * 56, 159 + i / 10 * 56, 52, 52);
        }

        private void Settings()
        {
            void Choices<T>(int y, string title, Func<T> value, Action<T> set) where T : struct, Enum
            {
                content.Append(new RobotLabel(8, y + 6, 114, () => Text(title), color: Accent, alignLeft: true));
                int x = 128;
                foreach (T option in Enum.GetValues<T>())
                {
                    Place(content, new RobotTab(() => Text(option.ToString()), () => value().Equals(option),
                        () => set(option)), x, y, 144, 34);
                    x += 152;
                }
            }
            Choices(0, "ModeLabel", () => kit.Mode, v => kit.Mode = v);
            Choices(43, "PriorityLabel", () => kit.Priority, v => kit.Priority = v);
            Section(0, 88, 576, 98);
            content.Append(new RobotLabel(12, 101, 260, () => Text("Anchor", (int)robot.Anchor.X / 16, (int)robot.Anchor.Y / 16)));
            Place(content, new RobotButton(() => Text("Reanchor"), robot.Reanchor), 12, 139, 260, 32);
            content.Append(new RobotLabel(292, 101, 272, () => Text("PatrolRadius"), color: Accent));
            Place(content, new RobotButton(() => "−", () => kit.PatrolTiles = Math.Max(6, kit.PatrolTiles - 2)), 292, 139, 40, 32);
            content.Append(new RobotLabel(336, 144, 184, () => Text("Range", kit.PatrolTiles)));
            Place(content, new RobotButton(() => "+", () => kit.PatrolTiles = Math.Min(40, kit.PatrolTiles + 2)), 524, 139, 40, 32);
        }

        private void Upgrades()
        {
            Section(0, 0, 576, 90);
            content.Append(new RobotLabel(10, 1, 556, () => Text("Tier", kit.Tier), color: Accent));
            content.Append(new RobotLabel(10, 29, 556, () => Text("BaseVitals", robot.MaxDurability,
                ChipRules.Recovery(kit.RecoveryPercent, kit.Level(ChipBranch.Repair), false),
                ChipRules.RepairTime(kit.RepairDuration, kit.Level(ChipBranch.Repair)) / 60f), color: Color.LightGreen));
            content.Append(new RobotLabel(10, 56, 556, () => Text("Capacity", kit.WeaponCount, kit.AmmoCount, kit.ChipCount)));
            string Cargo(string key, params object[] args) =>
                Terraria.Localization.Language.GetTextValue("Mods.VeejaRobotAssistant.UI." + key, args);
            int level = kit.CargoLevel;
            Section(0, 202, 576, 98);
            content.Append(new RobotLabel(14, 219, 270, () => Cargo("FishCargo", level, kit.BackpackSize), color: Accent));
            if (level < UpgradeBars.MaxLevel)
            {
                Place(content, new RobotButton(() => Cargo("FishExpand", RobotCargo.Capacity(level + 1)), () =>
                {
                    if (kit.CargoLevel != level || !robot.UpgradeCargo(Main.LocalPlayer))
                    {
                        SoundEngine.PlaySound(SoundID.MenuClose);
                        return;
                    }
                    SoundEngine.PlaySound(SoundID.Item37);
                    Select(Page.Upgrades, true);
                }), 290, 212, 270, 36);
                content.Append(new RobotLabel(14, 259, 548, () => Cargo("FishCost", Cargo("SpeedBars" + level),
                    UpgradeBars.Available(Main.LocalPlayer, level), UpgradeBars.Cost(level))));
            }
            else content.Append(new RobotLabel(290, 219, 270, () => Cargo("FishMax"), color: Color.Gold));
            if (kit.Tier >= 3)
            {
                content.Append(new RobotLabel(10, 125, 556, () => Text("MaxTier"), color: Color.Gold));
                return;
            }
            Place(content, new RobotButton(() => Text(kit.Tier == 1 ? "UpgradeToII" : "UpgradeToIII"), () =>
            {
                if (!robot.Upgrade(Main.LocalPlayer)) { owner.Notify("KitMissing"); return; }
                SelectAfterUpgrade();
            }), 0, 102, 362, 36);
            content.Append(new RobotLabel(370, 109, 204, () => Text(robot.HasUpgradeKit(Main.LocalPlayer) ? "KitReady" : "KitMissing"), color: Color.Gold));
            content.Append(new RobotLabel(6, 154, 564, () => Text(kit.Tier == 1 ? "KitIIHint" : "KitIIIHint")));
        }

        private void SelectAfterUpgrade()
        {
            page = null;
            Select(Page.Upgrades);
            owner.Notify("UpgradeDone");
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
                owner.Notify(index < CombatLoadout.AmmoStart ? "WeaponRejected" :
                    index >= CombatLoadout.BackpackStart ? "BackpackRejected" : "SlotRejected");
                return;
            }

            if (!item.IsAir && !held.IsAir && item.type == held.type && ItemLoader.TryStackItems(item, held, out _))
            {
                if (held.stack <= 0) held.TurnToAir();
            }
            else
                (item, Main.mouseItem) = (held, item);
            if (index >= CombatLoadout.BackpackStart && !item.IsAir)
                robot.Kit.CompressCoins(item.type);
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
