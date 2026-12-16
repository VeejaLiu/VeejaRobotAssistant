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

// This is a real tModLoader UIState, following the same event-driven window model used by mature UI mods.
[Autoload(Side = ModSide.Client)]
public sealed class RobotManagementSystem : ModSystem
{
    private UserInterface? userInterface;
    private StorageState? storageState;
    private int robotIndex = -1;
    private IStorageRobot? selectedRobot;
    private bool closeChatNextUpdate;
    private bool storageOpen;
    private bool uiFaultLogged;

    public override void Load()
    {
        userInterface = new UserInterface();
        storageState = new StorageState(this);
        storageState.Activate();
    }

    public override void Unload()
    {
        storageState?.ResetPages();
        userInterface = null;
        storageState = null;
        robotIndex = -1;
        selectedRobot = null;
        closeChatNextUpdate = false;
        storageOpen = false;
    }

    public void Open(int npcIndex)
    {
        if (npcIndex < 0 || npcIndex >= Main.maxNPCs || !Main.npc[npcIndex].active ||
            Main.npc[npcIndex].ModNPC is not IStorageRobot selected)
            return;
        if (storageOpen) Close();
        robotIndex = npcIndex;
        selectedRobot = selected;
        storageOpen = true;
        if (selected is FishingSentinelRobot) selected.HideWorkArea();
        else selected.EnableWorkAreaOverlay();
        // This call originates from an NPC chat button. Defer closing vanilla chat by one UI tick;
        // closing it during GUIChatDrawInner can make vanilla index its just-cleared button array.
        closeChatNextUpdate = true;
        storageState?.Open();
        userInterface?.SetState(storageState);
    }

    public override void OnWorldUnload()
    {
        if (storageOpen)
            Close();
    }

    private void Close()
    {
        // A parent close can bypass the modal's own cancel path (recall, reload, or NPC removal).
        storageState?.ResetPages();
        IStorageRobot? robot = GetRobot();
        robot?.HideWorkArea();
        if (storageOpen && robot is not null)
        {
            Main.NewText(Language.GetTextValue("Mods.VeejaRobotAssistant.Messages.ManagementClosed", robot.CustomDisplayName),
                Color.LightGreen);
        }
        robotIndex = -1;
        selectedRobot = null;
        closeChatNextUpdate = false;
        storageOpen = false;
        userInterface?.SetState(null);
    }

    public static bool IsOpenFor(int npcIndex)
    {
        RobotManagementSystem storage = ModContent.GetInstance<RobotManagementSystem>();
        return storage.IsStorageUiActive() && storage.robotIndex == npcIndex;
    }

    public static bool IsWarehouseOpen()
    {
        RobotManagementSystem storage = ModContent.GetInstance<RobotManagementSystem>();
        return storage.IsStorageUiActive() && storage.storageState?.InWarehouse == true && Main.playerInventory;
    }

    internal IStorageRobot? GetRobot()
    {
        return HasOpenRobot() ? selectedRobot : null;
    }

    internal void RenameOpenRobot(string name)
    {
        GetRobot()?.Rename(name);
    }

    private void CloseFromButton() => Close();

    private void ToggleWorkArea() => GetRobot()?.ToggleWorkArea();

    private void MoveWorkArea(int horizontalTiles, int verticalTiles) => GetRobot()?.MoveWorkArea(horizontalTiles, verticalTiles);

    private void AdjustWorkAreaSize(int horizontalTiles, int verticalTiles) => GetRobot()?.AdjustWorkAreaSize(horizontalTiles, verticalTiles);

    internal bool TryDeposit(ref Item item)
    {
        IStorageRobot? robot = GetRobot();
        if (robot is null || item.IsAir || !IsWarehouseOpen())
            return false;

        if (robot is FishingSentinelRobot angler && (storageState?.InTackle == true ||
            item.fishingPole > 0 || item.bait > 0))
            return angler.Tackle.Deposit(item);
        int originalStack = item.stack;
        InventoryTransfer.Store(robot.InventoryItems, item);
        if (item.stack <= 0)
            item.TurnToAir();
        return item.stack != originalStack;
    }

    public override void UpdateUI(GameTime gameTime)
    {
        if (!storageOpen)
            return;
        if (!HasOpenRobot() || Main.LocalPlayer.dead || (storageState?.InWarehouse == true && !Main.playerInventory
            && !storageState.LiveWarehouse)
            || (!closeChatNextUpdate && (Main.LocalPlayer.talkNPC >= 0 || Main.LocalPlayer.chest != -1)))
        {
            Close();
            return;
        }

        if (closeChatNextUpdate)
        {
            Main.LocalPlayer.SetTalkNPC(-1);
            Main.npcChatCornerItem = 0;
            Main.npcChatText = string.Empty;
            closeChatNextUpdate = false;
        }

        try
        {
            userInterface?.Update(gameTime);
        }
        catch (Exception exception)
        {
            CloseAfterUiFault("updating", exception);
        }
    }

    public override void PostUpdateInput()
    {
        // Terraria consumes text input after the normal UI update. Reading it here follows the
        // lifecycle used by Magic Storage and prevents the game from swallowing typed characters.
        if (storageOpen && HasOpenRobot())
            storageState?.ProcessTextInput();
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int mouseTextIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Mouse Text"));
        if (mouseTextIndex < 0)
            return;

        layers.Insert(mouseTextIndex, new LegacyGameInterfaceLayer(
            "Veeja Robot Assistant: Management",
            () => {
                try
                {
                    userInterface?.Draw(Main.spriteBatch, new GameTime());
                }
                catch (Exception exception)
                {
                    CloseAfterUiFault("drawing", exception);
                }
                return true;
            },
            InterfaceScaleType.UI));
    }

    private void CloseAfterUiFault(string operation, Exception exception)
    {
        if (!uiFaultLogged)
        {
            uiFaultLogged = true;
            Mod.Logger.Error($"Management UI failed while {operation}; the window was closed to protect the game session.", exception);
        }
        Close();
    }

    public override void PostDrawTiles()
    {
        if (Main.dedServ)
            return;

        try
        {
            // The selected work area can span more than the usual overlay cutoff.
            List<IStorageRobot> visibleRobots = [];
            for (int index = 0; index < Main.maxNPCs; index++)
            {
                if (!Main.npc[index].active || Main.npc[index].ModNPC is not IStorageRobot robot || !robot.ShowWorkArea)
                    continue;
                if (!(storageOpen && index == robotIndex)
                    && Vector2.DistanceSquared(Main.LocalPlayer.Center, Main.npc[index].Center) > 2400f * 2400f)
                    continue;

                visibleRobots.Add(robot);
            }

            if (visibleRobots.Count == 0)
                return;

            // PostDrawTiles does not provide an active SpriteBatch. Use the world transform so this
            // overlay follows camera movement and zoom, then always restore the batch state.
            Main.spriteBatch.Begin(
                SpriteSortMode.Deferred,
                BlendState.AlphaBlend,
                SamplerState.PointClamp,
                DepthStencilState.None,
                RasterizerState.CullNone,
                null,
                Main.GameViewMatrix.TransformationMatrix);
            try
            {
                foreach (IStorageRobot robot in visibleRobots)
                    DrawWorkArea(robot);
            }
            finally
            {
                Main.spriteBatch.End();
            }
        }
        catch (Exception exception)
        {
            Mod.Logger.Error("Work-area overlay failed and was disabled to protect the render loop.", exception);
            for (int index = 0; index < Main.maxNPCs; index++)
                if (Main.npc[index].ModNPC is IStorageRobot robot)
                    robot.HideWorkArea();
        }
    }

    private static void DrawWorkArea(IStorageRobot robot)
    {
        Vector2 topLeft = new Vector2((robot.WorkCenter.X - robot.WorkAreaRadius) * 16f, (robot.WorkCenter.Y - robot.WorkAreaHeight) * 16f) - Main.screenPosition;
        int width = (robot.WorkAreaRadius * 2 + 1) * 16;
        int height = (robot.WorkAreaHeight * 2 + 1) * 16;
        Rectangle area = new((int)topLeft.X, (int)topLeft.Y, width, height);
        if (!WorkAreaOverlay.DrawArea(Main.spriteBatch, area))
            return;

        if (robot is GardenSentinelRobot garden)
        {
            foreach (var (tiles, accessible) in garden.Preview())
            {
                Rectangle bounds = new((int)(tiles.X * 16 - Main.screenPosition.X),
                    (int)(tiles.Y * 16 - Main.screenPosition.Y), tiles.Width * 16, 16);
                Texture2D marker = TextureAssets.MagicPixel.Value;
                if (accessible is null)
                {
                    Main.spriteBatch.Draw(marker, bounds, Color.Red * .23f);
                    continue;
                }
                Color tint = accessible.Value ? Color.SpringGreen : Color.OrangeRed;
                bounds.Inflate(-1, -1);
                Main.spriteBatch.Draw(marker, bounds, tint * .45f);
                Main.spriteBatch.Draw(marker, new Rectangle(bounds.X, bounds.Bottom - 3, bounds.Width, 3), tint);
            }
        }
        WorkAreaOverlay.DrawCenter(Main.spriteBatch, robot.WorkCenter.ToWorldCoordinates() - Main.screenPosition);
        if (robot is not GardenSentinelRobot && robot.ActiveJobPosition is Point16 target)
        {
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Vector2 targetPosition = target.ToWorldCoordinates() - Main.screenPosition;
            Main.spriteBatch.Draw(pixel, new Rectangle((int)targetPosition.X - 8, (int)targetPosition.Y - 8, 16, 2), Color.OrangeRed);
            Main.spriteBatch.Draw(pixel, new Rectangle((int)targetPosition.X - 8, (int)targetPosition.Y + 6, 16, 2), Color.OrangeRed);
            Main.spriteBatch.Draw(pixel, new Rectangle((int)targetPosition.X - 8, (int)targetPosition.Y - 8, 2, 16), Color.OrangeRed);
            Main.spriteBatch.Draw(pixel, new Rectangle((int)targetPosition.X + 6, (int)targetPosition.Y - 8, 2, 16), Color.OrangeRed);
        }
    }

    private bool HasOpenRobot()
    {
        return robotIndex >= 0 && robotIndex < Main.maxNPCs && Main.npc[robotIndex].active
            && selectedRobot != null && ReferenceEquals(Main.npc[robotIndex].ModNPC, selectedRobot);
    }

    // Main.playerInventory is a vanilla-wide flag: it can remain true for a player's ordinary
    // inventory after this window has gone away.  Track our actual state as Magic Storage does.
    private bool IsStorageUiActive() => storageOpen && HasOpenRobot()
        && userInterface is not null && ReferenceEquals(userInterface.CurrentState, storageState);

    private sealed class StorageState(RobotManagementSystem owner) : UIState
    {
        private enum Page { Area, Warehouse, Service, Status, Power, Tackle }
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
            var window = new RobotWindow(350, owner.CloseFromButton)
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

            void Row(int x, int y, string key, Func<int> value, string less, string more, Action<int> change)
            {
                Label(x, y + 5, 88, () => Text(key), left: true);
                Button(x + 92, y, 39, () => less, () => change(-1));
                Label(x + 132, y + 5, 83, () => value().ToString(), Color.Gold);
                Button(x + 216, y, 39, () => more, () => change(1));
            }
            Row(14, 36, "CenterX", () => robot.WorkCenter.X, "←", "→", d => owner.MoveWorkArea(d, 0));
            Row(14, 78, "CenterY", () => robot.WorkCenter.Y, "↑", "↓", d => owner.MoveWorkArea(0, d));
            Row(307, 36, "AreaWidth", () => robot.WorkAreaRadius * 2 + 1, "−", "+", d => owner.AdjustWorkAreaSize(d, 0));
            Row(307, 78, "AreaHeight", () => robot.WorkAreaHeight * 2 + 1, "−", "+", d => owner.AdjustWorkAreaSize(0, d));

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

        private static string Capacity(IStorageRobot robot)
        {
            int used = 0;
            foreach (Item item in robot.InventoryItems)
                if (!item.IsAir) used++;
            return Text("UsedSlots", used, robot.InventoryItems.Length);
        }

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
            if (robot is FishingSentinelRobot { CargoLevel: > 1 } fish)
            {
                Label(10, 6, 190, () => Capacity(robot), Accent, true);
                Button(202, 0, 40, () => "‹", () => grid.Page = (grid.Page + fish.CargoLevel - 1) % fish.CargoLevel);
                Label(245, 6, 78, () => $"{grid.Page + 1} / {fish.CargoLevel}");
                Button(326, 0, 40, () => "›", () => grid.Page = (grid.Page + 1) % fish.CargoLevel);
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
            Section(0, 0, 576, 105);
            Section(0, 116, 576, 112);
            Label(16, 19, 256, () => robot.RebuildTicks > 0
                ? Text("Rebuilding", (robot.RebuildTicks + 59) / 60) : Text("HealthTitle"), Accent, true);
            Place(content, new RepairButton(owner), 290, 15, 270, 30);
            Label(16, 59, 544, () => robot.RebuildTicks > 0
                ? Text("RebuildHint", RobotRepair.BarCredit / 60) : Text("RepairHint"), Muted, true);
            if (robot is FishingSentinelRobot angler)
            {
                Label(16, 137, 255, () => Text("FishCargo", angler.CargoLevel, angler.InventoryItems.Length), Accent, true);
                Button(282, 132, 278, () => angler.CargoLevel == FishingSentinelRobot.MaxCargoLevel
                    ? Text("SpeedMax") : Text("FishExpand", angler.InventoryItems.Length + 20), () =>
                {
                    if (owner.GetRobot() != angler || angler.CargoLevel >= FishingSentinelRobot.MaxCargoLevel) return;
                    SoundEngine.PlaySound(angler.UpgradeCargo() ? SoundID.Item37 : SoundID.MenuClose);
                });
                Label(16, 180, 544, () =>
                {
                    int level = angler.CargoLevel;
                    return level == FishingSentinelRobot.MaxCargoLevel ? Text("FishMax") :
                        Text("FishCost", Text("SpeedBars" + level), UpgradeBars.Available(Main.LocalPlayer, level),
                            UpgradeBars.Cost(level));
                }, Muted, true);
                return;
            }
            Label(16, 137, 245, () => Text("DriveTitle"), Accent, true);
            Place(content, new MovementButton(owner), 282, 132, 278, 30);
            Label(16, 180, 544, () =>
            {
                int level = robot.MovementLevel;
                return level >= RobotMovement.MaxLevel ? Text("SpeedMax") :
                    Text("NextSpeed", RobotMovement.Percent(level + 1), Text("SpeedBars" + level),
                        UpgradeBars.Available(Main.LocalPlayer, level), UpgradeBars.Cost(level));
            }, Muted, true);
        }

        private void ShowStatus(IStorageRobot robot)
        {
            Section(0, 0, 576, 116);
            Label(14, 13, 392, () => robot.CustomDisplayName, Accent, true);
            Button(423, 8, 138, () => Text("Rename"), rename.Open);
            Label(14, 49, 548, () => robot.RebuildTicks > 0 ? Text("Rebuilding", (robot.RebuildTicks + 59) / 60)
                : robot.Recovering ? Text("Recovering") : robot.ActivitySummary, Color.Gold, true);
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

    private sealed class InventoryGrid : UIElement
    {
        private const int Columns = 10;
        private const int Slots = 20;
        internal int Page { get; set; }
        internal bool Equipment { get; init; }
        private const float SlotPitch = 56f;
        private readonly RobotManagementSystem owner;

        public InventoryGrid(RobotManagementSystem owner)
        {
            this.owner = owner;
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            if (ContainsPoint(Main.MouseScreen))
                Main.LocalPlayer.mouseInterface = true;
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            IStorageRobot? robot = owner.GetRobot();
            if (robot is null)
                return;

            CalculatedStyle dimensions = GetDimensions();
            float originalInventoryScale = Main.inventoryScale;
            // ItemSlot.Draw reads this global scale.  Raise it only while drawing this small
            // robot grid, then restore it so the player's normal inventory setting is untouched.
            const float scale = 1f;
            Main.inventoryScale = scale;
            try
            {
                Item[] items = Equipment && robot is FishingSentinelRobot fish ? fish.Tackle.Slots : robot.InventoryItems;
                for (int slot = 0; slot < (Equipment ? FishingTackle.SlotCount : Slots); slot++)
                {
                    Vector2 position = dimensions.Position() + new Vector2(slot % Columns * SlotPitch * scale, slot / Columns * SlotPitch * scale);
                    if (Equipment && slot > 0) position.X += 126;
                    ref Item item = ref items[Page * Slots + slot];
                    Rectangle hitbox = new((int)position.X, (int)position.Y, (int)(SlotPitch * scale), (int)(SlotPitch * scale));
                    if (hitbox.Contains(Main.mouseX, Main.mouseY))
                    {
                        Main.LocalPlayer.mouseInterface = true;
                        bool reject = robot is FishingSentinelRobot && !Main.mouseItem.IsAir &&
                            (Equipment ? !FishingTackle.Accepts(slot, Main.mouseItem)
                                : Main.mouseItem.fishingPole > 0 || Main.mouseItem.bait > 0);
                        if (!Main.playerInventory || reject)
                        {
                            if (!item.IsAir) ItemSlot.MouseHover(ref item, ItemSlot.Context.BankItem);
                        }
                        else if (ItemSlot.ShiftInUse && Main.mouseLeft && Main.mouseLeftRelease && !item.IsAir)
                        {
                            // Match Magic Storage's Shift-withdraw path: vanilla chooses the best
                            // player inventory stack and returns any remainder to this slot.
                            item = Withdraw(item);
                            Main.mouseLeftRelease = false;
                            SoundEngine.PlaySound(SoundID.Grab);
                            continue;
                        }
                        else ItemSlot.Handle(ref item, ItemSlot.Context.BankItem);
                    }
                    ItemSlot.Draw(spriteBatch, ref item, ItemSlot.Context.BankItem, position);
                }
            }
            finally
            {
                Main.inventoryScale = originalInventoryScale;
            }
        }
    }

    private sealed class RepairButton : UIPanel
    {
        private readonly RobotManagementSystem owner;

        public RepairButton(RobotManagementSystem owner)
        {
            this.owner = owner;
            Width.Set(270f, 0f);
            Height.Set(30f, 0f);
            SetPadding(0f);
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            base.LeftClick(evt);
            if (owner.GetRobot() is not IStorageRobot robot || robot.NPC.life >= robot.NPC.lifeMax || RobotRepair.FindBar(Main.LocalPlayer) < 0)
                return;
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ModPacket packet = owner.Mod.GetPacket();
                packet.Write((byte)VeejaRobotAssistant.PacketType.RepairRobot);
                packet.Write(owner.robotIndex);
                packet.Send();
            }
            else
                robot.Repair(Main.LocalPlayer);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            if (owner.GetRobot() is not IStorageRobot robot)
                return;
            NPC npc = robot.NPC;
            Vector2 origin = GetDimensions().Position();
            Rectangle bar = new((int)origin.X + 6, (int)origin.Y + 6, 140, 18);
            RobotWindow.DrawMeter(spriteBatch, bar, npc.life, npc.lifeMax, robot.Recovering);
            bool available = npc.life < npc.lifeMax && RobotRepair.FindBar(Main.LocalPlayer) >= 0;
            Utils.DrawBorderString(spriteBatch, Language.GetTextValue("Mods.VeejaRobotAssistant.UI.Repair"),
                origin + new Vector2(208, 7), available ? Color.White : Color.Silver, 0.7f, 0.5f);
            if (IsMouseHovering)
            {
                string hint = Language.GetTextValue("Mods.VeejaRobotAssistant.UI.RepairHint");
                if (robot.RebuildTicks > 0)
                    hint = Language.GetTextValue("Mods.VeejaRobotAssistant.UI.RebuildHint", RobotRepair.BarCredit / 60);
                else if (robot.Recovering)
                    hint += "\n" + Language.GetTextValue("Mods.VeejaRobotAssistant.UI.Recovering");
                Main.instance.MouseText(hint);
            }
        }
    }

    private sealed class MovementButton : UIPanel
    {
        private readonly RobotManagementSystem owner;
        private const string Keys = "Mods.VeejaRobotAssistant.UI.";

        public MovementButton(RobotManagementSystem owner)
        {
            this.owner = owner;
            Width.Set(278f, 0f);
            Height.Set(30f, 0f);
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            base.LeftClick(evt);
            if (owner.GetRobot() is not IStorageRobot robot)
                return;
            int level = robot.MovementLevel;
            if (level >= RobotMovement.MaxLevel || UpgradeBars.Available(Main.LocalPlayer, level) < UpgradeBars.Cost(level))
                return;
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ModPacket packet = owner.Mod.GetPacket();
                packet.Write((byte)VeejaRobotAssistant.PacketType.UpgradeMovement);
                packet.Write(owner.robotIndex);
                packet.Write((byte)level);
                packet.Send();
            }
            else
                robot.UpgradeMovement(Main.LocalPlayer, level);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            if (owner.GetRobot() is not IStorageRobot robot)
                return;
            int level = robot.MovementLevel;
            bool max = level >= RobotMovement.MaxLevel;
            int available = UpgradeBars.Available(Main.LocalPlayer, level);
            int cost = UpgradeBars.Cost(level);
            string label = Language.GetTextValue(Keys + "RobotSpeed", level, RobotMovement.Percent(level));
            label += "   " + Language.GetTextValue(Keys + (max ? "SpeedMax" : "SpeedUpgrade"));
            Utils.DrawBorderString(spriteBatch, label, GetDimensions().Position() + new Vector2(139f, 7f),
                max ? Color.Gold : available >= cost ? Color.LightGreen : Color.Silver, 0.7f, 0.5f);
            if (IsMouseHovering && !max)
            {
                string material = Language.GetTextValue(Keys + "SpeedBars" + level);
                Main.instance.MouseText(Language.GetTextValue(Keys + "SpeedHint",
                    RobotMovement.Percent(level + 1), material, available, cost));
            }
        }
    }

    private sealed class PlantingButton : UIPanel
    {
        private readonly RobotManagementSystem owner;

        public PlantingButton(RobotManagementSystem owner)
        {
            this.owner = owner;
            Width.Set(270f, 0f);
            Height.Set(30f, 0f);
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            base.LeftClick(evt);
            if (owner.GetRobot() is not GardenSentinelRobot garden)
                return;
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ModPacket packet = owner.Mod.GetPacket();
                packet.Write((byte)VeejaRobotAssistant.PacketType.SetPlantingStrategy);
                packet.Write(owner.robotIndex);
                packet.Write(!garden.ReplantInPlace);
                packet.Send();
            }
            else
                garden.SetReplantInPlace(!garden.ReplantInPlace);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            if (owner.GetRobot() is not GardenSentinelRobot garden)
                return;
            string key = "Mods.VeejaRobotAssistant.UI." + (garden.ReplantInPlace ? "PlantOriginal" : "PlantBalanced");
            Utils.DrawBorderString(spriteBatch, Language.GetTextValue(key),
                GetDimensions().Position() + new Vector2(135f, 7f), Color.White, 0.7f, 0.5f);
            if (IsMouseHovering)
                Main.instance.MouseText(Language.GetTextValue(key + "Hint"));
        }
    }

    private sealed class RenamePopup : UIElement
    {
        private readonly RobotManagementSystem owner;
        private string value = string.Empty;
        private bool open;
        private int cursorTimer;

        public RenamePopup(RobotManagementSystem owner)
        {
            this.owner = owner;
            // A full-screen modal remains in the UI tree so it can be shown instantly, but it
            // must not become the click target while hidden.
            IgnoresMouseInteraction = true;
        }

        public void Open()
        {
            value = owner.GetRobot()?.CustomDisplayName ?? string.Empty;
            open = true;
            IgnoresMouseInteraction = false;
            Main.clrInput();
        }

        public bool IsOpen => open;

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            if (!open)
                return;

            // Mirrors mature search bars: only a focused text field blocks keyboard gameplay input.
            Main.blockInput = true;
            Main.LocalPlayer.mouseInterface = true;
            cursorTimer = (cursorTimer + 1) % 60;
        }

        public void ProcessTextInput()
        {
            if (!open)
                return;

            PlayerInput.WritingText = true;
            Main.instance.HandleIME();
            value = Main.GetInputText(value);
            if (value.Length > 20)
                value = value[..20];

            if (KeyTyped(Keys.Enter))
                Confirm();
            else if (KeyTyped(Keys.Escape))
                Cancel();
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            if (!open)
                return;

            CalculatedStyle dimensions = GetDimensions();
            Rectangle shade = new((int)dimensions.X, (int)dimensions.Y, (int)dimensions.Width, (int)dimensions.Height);
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, shade, Color.Black * 0.45f);
            Rectangle dialog = new((int)(dimensions.X + dimensions.Width * 0.5f - 190f), (int)(dimensions.Y + dimensions.Height * 0.5f - 88f), 380, 176);
            Utils.DrawInvBG(spriteBatch, dialog, new Color(44, 61, 110));
            Utils.DrawBorderString(spriteBatch, Language.GetTextValue("Mods.VeejaRobotAssistant.UI.RenameTitle"), new Vector2(dialog.X + 18, dialog.Y + 15), Color.White, 0.9f);
            Utils.DrawBorderString(spriteBatch, Language.GetTextValue("Mods.VeejaRobotAssistant.UI.RenameHint"), new Vector2(dialog.X + 18, dialog.Y + 45), Color.LightGray, 0.6f);
            Rectangle input = new(dialog.X + 18, dialog.Y + 72, dialog.Width - 36, 32);
            Utils.DrawInvBG(spriteBatch, input, new Color(22, 29, 53));
            string cursor = cursorTimer < 30 ? "|" : string.Empty;
            Utils.DrawBorderString(spriteBatch, value + cursor, new Vector2(input.X + 8, input.Y + 8), Color.White, 0.7f);
            DrawButton(spriteBatch, ConfirmBounds(dialog), Language.GetTextValue("Mods.VeejaRobotAssistant.UI.Confirm"));
            DrawButton(spriteBatch, CancelBounds(dialog), Language.GetTextValue("Mods.VeejaRobotAssistant.UI.Cancel"));
            Main.LocalPlayer.mouseInterface = true;
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            base.LeftClick(evt);
            if (!open)
                return;
            Rectangle dialog = GetDialogBounds();
            if (ConfirmBounds(dialog).Contains(evt.MousePosition.ToPoint()))
                Confirm();
            else if (CancelBounds(dialog).Contains(evt.MousePosition.ToPoint()))
                Cancel();
        }

        private static void DrawButton(SpriteBatch spriteBatch, Rectangle bounds, string text)
        {
            Utils.DrawInvBG(spriteBatch, bounds, new Color(72, 92, 150));
            Utils.DrawBorderString(spriteBatch, text, new Vector2(bounds.X + 9, bounds.Y + 7), Color.White, 0.65f);
        }

        private Rectangle GetDialogBounds()
        {
            CalculatedStyle dimensions = GetDimensions();
            return new Rectangle((int)(dimensions.X + dimensions.Width * 0.5f - 190f), (int)(dimensions.Y + dimensions.Height * 0.5f - 88f), 380, 176);
        }

        private static Rectangle ConfirmBounds(Rectangle dialog) => new(dialog.X + 92, dialog.Bottom - 48, 92, 30);
        private static Rectangle CancelBounds(Rectangle dialog) => new(dialog.X + 198, dialog.Bottom - 48, 92, 30);

        private void Confirm()
        {
            if (!string.IsNullOrWhiteSpace(value))
                owner.RenameOpenRobot(value);
            Close();
        }

        private void Cancel() => Close();

        private void Close()
        {
            open = false;
            IgnoresMouseInteraction = true;
            // Match Magic Storage: release only the block this focused modal acquired. Do not
            // clear Terraria's global text state here, or it steals the normal chat box input.
            Main.blockInput = false;
        }

        public void CloseFromParent() => Close();

        private static bool KeyTyped(Keys key) => Main.keyState.IsKeyDown(key) && !Main.oldKeyState.IsKeyDown(key);
    }
}
