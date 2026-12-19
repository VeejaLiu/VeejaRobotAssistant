using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;
using VeejaRobotAssistant.Common.Upgrades;
using VeejaRobotAssistant.Content.Robots.Fishing;
using VeejaRobotAssistant.Content.Robots.Garden;
using VeejaRobotAssistant.Content.Robots.Shared;

namespace VeejaRobotAssistant.Common.UI;

public sealed partial class RobotManagementSystem
{
    private sealed class StorageState(RobotManagementSystem owner) : UIState
    {
        private enum Page { Area, Warehouse, Service, Status, Power, Tackle }
        private RobotWindow window = null!;
        private readonly UIElement content = new();
        private readonly UIElement tabs = new();
        private readonly RenamePopup rename = new(owner);
        private static readonly Color Accent = new(128, 226, 255);
        private static readonly Color Muted = new(195, 212, 243);
        private Page? page;
        private bool openedInventory;
        public bool InTackle => page == Page.Tackle;
        public bool InWarehouse => page == Page.Warehouse || InTackle;
        public bool LiveWarehouse => Main.autoPause && owner.GetRobot() is FishingSentinelRobot;
        private static string Text(string key, params object[] args) =>
            Language.GetTextValue("Mods.VeejaRobotAssistant.UI." + key, args);

        public override void OnInitialize()
        {
            window = new RobotWindow(350, owner.CloseFromButton)
            {
                BackgroundColor = new Color(43, 59, 102) * .96f,
                BorderColor = new Color(106, 137, 198)
            };
            Append(window);
            window.Append(new RobotLabel(10, 10, 478,
                () => Text("ManagementTitle", owner.GetRobot()?.CustomDisplayName ?? ""), alignLeft: true));
            Place(window, tabs, 0, 43, 576, 36);
            Place(window, content, 0, 89, 576, 237);
            rename.Width.Set(0, 1);
            rename.Height.Set(0, 1);
            Append(rename);
        }

        private static void Place(UIElement parent, UIElement element, int x, int y, int width, int height)
        {
            element.Left.Set(x, 0);
            element.Top.Set(y, 0);
            element.Width.Set(width, 0);
            element.Height.Set(height, 0);
            parent.Append(element);
        }

        private void Section(int x, int y, int width, int height)
        {
            var panel = new UIPanel
            {
                BackgroundColor = new Color(29, 42, 82) * .88f,
                BorderColor = new Color(84, 111, 172)
            };
            Place(content, panel, x, y, width, height);
        }

        private void Label(int x, int y, int width, Func<string> caption, Color? color = null, bool left = false) =>
            content.Append(new RobotLabel(x, y, width, caption, color: color, alignLeft: left));

        private void Button(int x, int y, int width, Func<string> caption, Action click) =>
            Place(content, new RobotButton(caption, click), x, y, width, 32);

        private void RestoreInventory()
        {
            if (openedInventory && Main.mouseItem.IsAir && Main.LocalPlayer.chest == -1 && Main.LocalPlayer.talkNPC < 0)
                Main.playerInventory = false;
            openedInventory = false;
        }

        public void ResetPages()
        {
            if (rename.IsOpen) rename.CloseFromParent();
            RestoreInventory();
            page = null;
            content.RemoveAllChildren();
        }

        public void Open()
        {
            ResetPages();
            if (owner.GetRobot() is IStorageRobot selected) window.RestorePosition(selected.CenterKey);
            tabs.RemoveAllChildren();
            bool fishing = owner.GetRobot() is FishingSentinelRobot;
            Page[] pages = fishing ? [Page.Tackle, Page.Warehouse, Page.Power, Page.Service, Page.Status]
                : [Page.Area, Page.Warehouse, Page.Service, Page.Status];
            int stride = 584 / pages.Length;
            int x = 0;
            foreach (Page target in pages)
            {
                Place(tabs, new RobotTab(() => Text("Tab" + target), () => page == target,
                    () => Select(target)), x, 0, stride - 8, 36);
                x += stride;
            }
            tabs.Recalculate();
            Select(pages[0]);
        }

        private void Select(Page next)
        {
            if (page == next || rename.IsOpen || owner.GetRobot() is not IStorageRobot robot) return;
            RestoreInventory();
            content.RemoveAllChildren();
            page = next;
            switch (next)
            {
                case Page.Area: ShowArea(robot); break;
                case Page.Tackle:
                case Page.Warehouse:
                    if (!LiveWarehouse)
                    {
                        openedInventory = !Main.playerInventory;
                        Main.playerInventory = true;
                    }
                    else if (Main.mouseItem.IsAir) Main.playerInventory = false;
                    if (next == Page.Tackle && robot is FishingSentinelRobot fish) ShowTackle(fish);
                    else ShowWarehouse(robot);
                    break;
                case Page.Service: ShowService(robot); break;
                case Page.Power when robot is FishingSentinelRobot angler:
                    Section(0, 0, 576, 75);
                    Label(14, 9, 548, () => angler.PowerInfo, Color.Gold, true);
                    Label(14, 40, 548, () => angler.Detail(0), Accent, true);
                    Section(0, 83, 576, 148);
                    for (int i = 1; i <= 4; i++)
                    {
                        int row = i;
                        Label(14, 61 + row * 33, 548, () => angler.Detail(row), row == 4 ? Accent : Color.White, true);
                    }
                    break;
                case Page.Status: ShowStatus(robot); break;
            }
            content.Recalculate();
        }

        private void ShowArea(IStorageRobot robot)
        {
            Section(0, 0, 283, 126);
            Section(293, 0, 283, 126);
            Label(14, 8, 254, () => Text("CenterTitle"), Accent, true);
            Label(307, 8, 255, () => Text("SizeTitle"), Accent, true);

            Label(14, 41, 70, () => Text("CenterX"), left: true);
            Label(86, 41, 46, () => robot.WorkCenter.X.ToString(), Color.Gold);
            Label(14, 83, 70, () => Text("CenterY"), left: true);
            Label(86, 83, 46, () => robot.WorkCenter.Y.ToString(), Color.Gold);

            // Match the inverted T of a keyboard. Tile Y increases downwards.
            Button(184, 36, 40, () => "↑", () => owner.MoveWorkArea(0, -1));
            Button(138, 78, 40, () => "←", () => owner.MoveWorkArea(-1, 0));
            Button(184, 78, 40, () => "↓", () => owner.MoveWorkArea(0, 1));
            Button(230, 78, 40, () => "→", () => owner.MoveWorkArea(1, 0));

            void SizeRow(int y, string key, Func<int> value, Action<int> change)
            {
                Label(307, y + 5, 88, () => Text(key), left: true);
                Button(399, y, 39, () => "−", () => change(-1));
                Label(439, y + 5, 83, () => value().ToString(), Color.Gold);
                Button(523, y, 39, () => "+", () => change(1));
            }
            SizeRow(36, "AreaWidth", () => robot.WorkAreaRadius * 2 + 1, d => owner.AdjustWorkAreaSize(d, 0));
            SizeRow(78, "AreaHeight", () => robot.WorkAreaHeight * 2 + 1, d => owner.AdjustWorkAreaSize(0, d));

            Button(0, 136, 283, () => Text(robot.ShowWorkArea ? "HideWorkArea" : "ShowWorkArea"), owner.ToggleWorkArea);
            if (robot is GardenSentinelRobot)
            {
                Place(content, new PlantingButton(owner), 297, 137, 270, 30);
                Label(0, 175, 188, () => Text("BlueArea"), Accent);
                Label(194, 175, 188, () => Text("GreenPots"), Color.SpringGreen);
                Label(388, 175, 188, () => Text("RedBlocked"), Color.Salmon);
            }
            else
            {
                Label(293, 141, 283, () => robot.SupplySummary, Color.Gold);
                Label(8, 175, 560, () => Text("AcornHint"), Muted);
            }
            Label(8, 205, 560, () => Text("AreaStep"), Muted);
        }

        private static string Capacity(IStorageRobot robot) =>
            Text("UsedSlots", RobotCargo.Used(robot.InventoryItems), robot.InventoryItems.Length);

        private void ShowTackle(FishingSentinelRobot fish)
        {
            Section(0, 0, 144, 114);
            Section(154, 0, 422, 114);
            Label(8, 10, 128, () => Text("TacklePole"), Accent);
            Label(164, 10, 402, () => Text("TackleBait"), Accent);
            Place(content, new InventoryGrid(owner) { Equipment = true }, 45, 46, 460, 56);
            Label(8, 123, 560, () => fish.TackleInfo, Color.Gold);
            Label(8, 155, 560, () => Text("TackleHint"), Muted);
            FishingActions(fish, true);
        }

        private void FishingActions(FishingSentinelRobot fish, bool equipment)
        {
            Button(LiveWarehouse ? 8 : 148, 196, 280, () => Text(equipment ? "UnequipTackle" : "TakeAllFish"), () =>
            {
                if (owner.GetRobot() != fish || Main.netMode != NetmodeID.SinglePlayer || !Main.mouseItem.IsAir) return;
                var (moved, remaining) = WithdrawAll(fish, equipment);
                if (moved) SoundEngine.PlaySound(SoundID.Grab);
                if (remaining) Main.NewText(Text("FishLeftovers"), Color.Gold);
            });
            if (LiveWarehouse)
                Button(300, 196, 268, () => Text(Main.playerInventory ? "WatchFishing" : "TransferFishing"), () =>
                {
                    if (!Main.mouseItem.IsAir) return;
                    openedInventory = Main.playerInventory = !Main.playerInventory;
                });
        }

        private void ShowWarehouse(IStorageRobot robot)
        {
            var grid = new InventoryGrid(owner);
            if (robot.CargoLevel > 1)
            {
                Label(10, 6, 190, () => Capacity(robot), Accent, true);
                Button(202, 0, 40, () => "‹", () => grid.Page = (grid.Page + robot.CargoLevel - 1) % robot.CargoLevel);
                Label(245, 6, 78, () => $"{grid.Page + 1} / {robot.CargoLevel}");
                Button(326, 0, 40, () => "›", () => grid.Page = (grid.Page + 1) % robot.CargoLevel);
                Label(372, 6, 198, () => robot.SupplySummary, Color.Gold);
            }
            else
            {
                Label(12, 6, 265, () => Capacity(robot), Accent, true);
                Label(297, 6, 265, () => robot.SupplySummary, Color.Gold);
            }
            Section(0, 38, 576, 130);
            Place(content, grid, 10, 48, 560, 112);
            if (robot is FishingSentinelRobot angler)
            {
                Label(8, 168, 560, () => angler.ActivitySummary, Color.Gold);
                FishingActions(angler, false);
            }
            else Label(10, 180, 556, () => Text("StorageHint"), Muted);
        }

        private void ShowService(IStorageRobot robot)
        {
            Section(0, 0, 576, 72);
            Label(14, 12, 258, () => robot.RebuildTicks > 0
                ? Text("Rebuilding", RobotRepair.Seconds(robot.RebuildTicks)) : Text("HealthTitle"), Accent, true);
            Place(content, new RepairButton(owner), 290, 6, 270, 30);
            Label(14, 43, 548, () => robot.RebuildTicks > 0
                ? Text("RebuildHint", RobotRepair.BarCredit / 60) : Text("RepairHint"), Muted, true);
            UpgradeRow(robot, 80, cargo: true);
            if (robot.SupportsMovementUpgrade) UpgradeRow(robot, 160, cargo: false);
        }

        private void UpgradeRow(IStorageRobot robot, int y, bool cargo)
        {
            int Level() => cargo ? robot.CargoLevel : robot.MovementLevel;
            Section(0, y, 576, 72);
            Label(14, y + 12, 270, () => cargo
                ? Text("FishCargo", Level(), robot.InventoryItems.Length)
                : Text("RobotSpeed", Level(), RobotMovement.Percent(Level())), Accent, true);
            Button(290, y + 5, 270, () => Level() >= UpgradeBars.MaxLevel ? Text("SpeedMax") :
                cargo ? Text("FishExpand", RobotCargo.Capacity(Level() + 1)) :
                $"{Text("SpeedUpgrade")}  {RobotMovement.Percent(Level() + 1)}%", () =>
            {
                int level = Level();
                if (owner.GetRobot() != robot || level >= UpgradeBars.MaxLevel ||
                    UpgradeBars.Available(Main.LocalPlayer, level) < UpgradeBars.Cost(level)) return;
                if (Main.netMode == NetmodeID.MultiplayerClient)
                {
                    ModPacket packet = owner.Mod.GetPacket();
                    packet.Write((byte)(cargo ? VeejaRobotAssistant.PacketType.UpgradeCargo :
                        VeejaRobotAssistant.PacketType.UpgradeMovement));
                    packet.Write(owner.robotIndex);
                    packet.Write((byte)level);
                    packet.Send();
                }
                else if (cargo)
                    SoundEngine.PlaySound(robot.UpgradeCargo(Main.LocalPlayer, level) ? SoundID.Item37 : SoundID.MenuClose);
                else robot.UpgradeMovement(Main.LocalPlayer, level);
            });
            Label(14, y + 43, 548, () =>
            {
                int level = Level();
                if (level >= UpgradeBars.MaxLevel) return Text(cargo ? "FishMax" : "SpeedMax");
                return Text("FishCost", Text("SpeedBars" + level), UpgradeBars.Available(Main.LocalPlayer, level),
                    UpgradeBars.Cost(level));
            }, Muted, true);
        }

        private void ShowStatus(IStorageRobot robot)
        {
            Section(0, 0, 576, 116);
            Label(14, 13, 392, () => robot.CustomDisplayName, Accent, true);
            Button(423, 8, 138, () => Text("Rename"), rename.Open);
            content.Append(new RobotLabel(14, 49, 548, () => "", alignLeft: true) { Status = () => robot.Report });
            if (robot is FishingSentinelRobot angler)
            {
                Label(14, 81, 548, () => angler.PowerInfo, left: true);
                Section(0, 126, 576, 105);
                Label(14, 136, 548, () => angler.PondInfo, Accent, true);
                Label(14, 166, 548, () => angler.CatchInfo, left: true);
                Place(content, new RepairButton(owner), 14, 194, 270, 30);
                Label(296, 198, 264, () => Capacity(robot));
                return;
            }
            Label(14, 81, 265, () => Text("PendingJobs", robot.PendingJobs), left: true);
            Label(300, 81, 260, () => Text("HealthValue", robot.NPC.life, robot.NPC.lifeMax), left: true);
            Section(0, 126, 576, 100);
            Label(14, 138, 265, () => Capacity(robot), left: true);
            Label(300, 138, 260, () => robot.SupplySummary, left: true);
            Label(14, 169, 546, () => Text("WorkAreaCenter", robot.WorkCenter.X, robot.WorkCenter.Y,
                robot.WorkAreaRadius, robot.WorkAreaHeight), Muted, true);
            Label(14, 196, 546, () => Text("InspectionHint"), Muted, true);
        }

        public void ProcessTextInput()
        {
            if (rename.IsOpen) rename.ProcessTextInput();
            else if (Main.keyState.IsKeyDown(Keys.Escape) && !Main.oldKeyState.IsKeyDown(Keys.Escape))
                owner.CloseFromButton();
        }
    }

    private static Item Withdraw(Item item) => Main.LocalPlayer.GetItem(Main.myPlayer, item.Clone(),
        GetItemSettings.InventoryEntityToPlayerInventorySettings);

    private static (bool Moved, bool Remaining) WithdrawAll(FishingSentinelRobot fish, bool equipment)
    {
        Item[] slots = equipment ? fish.Tackle.Slots : fish.InventoryItems;
        bool moved = false, remaining = false;
        for (int i = 0; i < slots.Length; i++)
        {
            Item item = slots[i];
            if (item.IsAir) continue;
            slots[i] = Withdraw(item);
            moved |= slots[i].IsAir || slots[i].stack < item.stack;
            remaining |= !slots[i].IsAir;
        }
        return (moved, remaining);
    }
}
