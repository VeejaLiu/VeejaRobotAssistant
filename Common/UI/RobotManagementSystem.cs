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
using VeejaRobotAssistant.Content.NPCs;

namespace VeejaRobotAssistant.Common.UI;

// This is a real tModLoader UIState, following the same event-driven window model used by mature UI mods.
[Autoload(Side = ModSide.Client)]
public sealed class RobotManagementSystem : ModSystem
{
    private UserInterface? userInterface;
    private StorageState? storageState;
    private int robotIndex = -1;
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
        storageState?.CloseRenamePopup();
        userInterface = null;
        storageState = null;
        robotIndex = -1;
        closeChatNextUpdate = false;
        storageOpen = false;
    }

    public void Open(int npcIndex)
    {
        robotIndex = npcIndex;
        storageOpen = true;
        GetRobot()?.EnableWorkAreaOverlay();
        // This call originates from an NPC chat button. Defer closing vanilla chat by one UI tick;
        // closing it during GUIChatDrawInner can make vanilla index its just-cleared button array.
        closeChatNextUpdate = true;
        Main.playerInventory = true;
        userInterface?.SetState(storageState);
    }

    private void Close()
    {
        // A parent close can bypass the modal's own cancel path (recall, reload, or NPC removal).
        storageState?.CloseRenamePopup();
        IStorageRobot? robot = GetRobot();
        robot?.HideWorkArea();
        if (storageOpen && robot is not null)
        {
            Main.NewText(Language.GetTextValue("Mods.VeejaRobotAssistant.Messages.ManagementClosed", robot.CustomDisplayName),
                Color.LightGreen);
        }
        robotIndex = -1;
        closeChatNextUpdate = false;
        storageOpen = false;
        Main.blockInput = false;
        userInterface?.SetState(null);
    }

    public static bool IsOpenFor(int npcIndex)
    {
        RobotManagementSystem storage = ModContent.GetInstance<RobotManagementSystem>();
        return storage.IsStorageUiActive() && storage.robotIndex == npcIndex;
    }

    public static bool IsOpen()
    {
        RobotManagementSystem storage = ModContent.GetInstance<RobotManagementSystem>();
        return storage.IsStorageUiActive();
    }

    internal IStorageRobot? GetRobot()
    {
        return HasOpenRobot() ? Main.npc[robotIndex].ModNPC as IStorageRobot : null;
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
        if (robot is null || item.IsAir)
            return false;

        int originalStack = item.stack;
        InventoryTransfer.Store(robot.InventoryItems, item);
        if (item.stack <= 0)
            item.TurnToAir();
        return item.stack != originalStack;
    }

    public override void UpdateUI(GameTime gameTime)
    {
        if (!storageOpen || !HasOpenRobot() || !Main.playerInventory)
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
        if (HasOpenRobot() && Main.playerInventory)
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
            // Draw this local visual after tiles so it is legible, but keep it near the player to
            // avoid painting a distant robot's entire work area across the map.
            List<IStorageRobot> visibleRobots = [];
            for (int index = 0; index < Main.maxNPCs; index++)
            {
                if (Main.npc[index].ModNPC is not IStorageRobot robot || !robot.ShowWorkArea
                    || Vector2.DistanceSquared(Main.LocalPlayer.Center, Main.npc[index].Center) > 2400f * 2400f)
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
        Rectangle viewport = new(-32, -32, Main.screenWidth + 64, Main.screenHeight + 64);
        if (!area.Intersects(viewport))
            return;

        Texture2D pixel = TextureAssets.MagicPixel.Value;
        Color border = new(94, 226, 255, 220);
        Color fill = new(64, 180, 230, 28);
        Main.spriteBatch.Draw(pixel, area, fill);
        Main.spriteBatch.Draw(pixel, new Rectangle(area.X, area.Y, area.Width, 2), border);
        Main.spriteBatch.Draw(pixel, new Rectangle(area.X, area.Bottom - 2, area.Width, 2), border);
        Main.spriteBatch.Draw(pixel, new Rectangle(area.X, area.Y, 2, area.Height), border);
        Main.spriteBatch.Draw(pixel, new Rectangle(area.Right - 2, area.Y, 2, area.Height), border);

        Vector2 center = robot.WorkCenter.ToWorldCoordinates() - Main.screenPosition;
        Main.spriteBatch.Draw(pixel, new Rectangle((int)center.X - 7, (int)center.Y, 15, 2), Color.Gold);
        Main.spriteBatch.Draw(pixel, new Rectangle((int)center.X, (int)center.Y - 7, 2, 15), Color.Gold);
        if (robot.ActiveJobPosition is Point16 target)
        {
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
            && Main.npc[robotIndex].ModNPC is IStorageRobot;
    }

    // Main.playerInventory is a vanilla-wide flag: it can remain true for a player's ordinary
    // inventory after this window has gone away.  Track our actual state as Magic Storage does.
    private bool IsStorageUiActive() => storageOpen && HasOpenRobot()
        && userInterface is not null && ReferenceEquals(userInterface.CurrentState, storageState);

    private sealed class StorageState : UIState
    {
        private readonly RobotManagementSystem owner;
        private RenamePopup? renamePopup;

        public StorageState(RobotManagementSystem owner)
        {
            this.owner = owner;
        }

        public override void OnInitialize()
        {
            InputShield shield = new();
            shield.Width.Set(0f, 1f);
            shield.Height.Set(0f, 1f);
            Append(shield);

            StoragePanel panel = new();
            // 10 native inventory slots are 56 pixels apart.  Keep the window only slightly
            // wider than that grid so it has no large inactive right-hand area.
            panel.Width.Set(600f, 0f);
            panel.Height.Set(268f, 0f);
            panel.HAlign = 0.5f;
            // Default to the bottom centre so it stays out of the way of dialogue and most UI.
            // Dragging the title bar still lets each player choose another position.
            panel.VAlign = 1f;
            // VAlign already places the panel's bottom on the parent bottom. Only apply the
            // desired 16px inset; subtracting the panel height here would move it far upward.
            panel.Top.Set(-16f, 0f);
            panel.SetPadding(12f);
            Append(panel);

            RobotTitle title = new(owner);
            title.Left.Set(12f, 0f);
            title.Top.Set(8f, 0f);
            panel.Append(title);

            UIText hint = new(Language.GetText("Mods.VeejaRobotAssistant.UI.StorageHint"), 0.65f);
            hint.Left.Set(12f, 0f);
            hint.Top.Set(31f, 0f);
            panel.Append(hint);

            WorkCenterLabel workCenter = new(owner);
            workCenter.HAlign = 1f;
            workCenter.Left.Set(-12f, 0f);
            workCenter.Top.Set(35f, 0f);
            panel.Append(workCenter);

            renamePopup = new RenamePopup(owner);
            renamePopup.Width.Set(0f, 1f);
            renamePopup.Height.Set(0f, 1f);

            RepairButton repair = new(owner);
            repair.Left.Set(12f, 0f);
            repair.Top.Set(180f, 0f);
            panel.Append(repair);

            RenameButton rename = new(renamePopup.Open);
            rename.Left.Set(12f, 0f);
            rename.Top.Set(214f, 0f);
            panel.Append(rename);

            WorkAreaButton workArea = new(owner);
            workArea.Left.Set(132f, 0f);
            workArea.Top.Set(214f, 0f);
            panel.Append(workArea);

            WorkAreaMoveButton up = new(owner, 0, -1, "^", "MoveWorkAreaUp");
            up.Left.Set(330f, 0f);
            up.Top.Set(180f, 0f);
            panel.Append(up);

            WorkAreaMoveButton left = new(owner, -1, 0, "<", "MoveWorkAreaLeft");
            left.Left.Set(296f, 0f);
            left.Top.Set(214f, 0f);
            panel.Append(left);

            WorkAreaMoveButton down = new(owner, 0, 1, "v", "MoveWorkAreaDown");
            down.Left.Set(330f, 0f);
            down.Top.Set(214f, 0f);
            panel.Append(down);

            WorkAreaMoveButton right = new(owner, 1, 0, ">", "MoveWorkAreaRight");
            right.Left.Set(364f, 0f);
            right.Top.Set(214f, 0f);
            panel.Append(right);

            UIText horizontalWorkArea = new(Language.GetText("Mods.VeejaRobotAssistant.UI.HorizontalWorkArea"), 0.55f);
            horizontalWorkArea.Left.Set(404f, 0f);
            horizontalWorkArea.Top.Set(187f, 0f);
            panel.Append(horizontalWorkArea);

            WorkAreaSizeButton narrower = new(owner, -1, 0, "-", "HorizontalShrinkHint");
            narrower.Left.Set(510f, 0f);
            narrower.Top.Set(180f, 0f);
            panel.Append(narrower);

            WorkAreaSizeButton wider = new(owner, 1, 0, "+", "HorizontalExpandHint");
            wider.Left.Set(544f, 0f);
            wider.Top.Set(180f, 0f);
            panel.Append(wider);

            UIText verticalWorkArea = new(Language.GetText("Mods.VeejaRobotAssistant.UI.VerticalWorkArea"), 0.55f);
            verticalWorkArea.Left.Set(404f, 0f);
            verticalWorkArea.Top.Set(221f, 0f);
            panel.Append(verticalWorkArea);

            WorkAreaSizeButton shorter = new(owner, 0, -1, "-", "VerticalShrinkHint");
            shorter.Left.Set(510f, 0f);
            shorter.Top.Set(214f, 0f);
            panel.Append(shorter);

            WorkAreaSizeButton taller = new(owner, 0, 1, "+", "VerticalExpandHint");
            taller.Left.Set(544f, 0f);
            taller.Top.Set(214f, 0f);
            panel.Append(taller);

            CloseButton close = new(owner.CloseFromButton);
            close.HAlign = 1f;
            close.Left.Set(-12f, 0f);
            close.Top.Set(7f, 0f);
            panel.Append(close);

            InventoryGrid grid = new(owner);
            grid.Left.Set(12f, 0f);
            grid.Top.Set(58f, 0f);
            grid.Width.Set(560f, 0f);
            grid.Height.Set(112f, 0f);
            panel.Append(grid);

            // Appended last so this modal receives mouse input before the storage beneath it.
            Append(renamePopup);
        }

        public void ProcessTextInput()
        {
            if (renamePopup?.IsOpen == true)
            {
                renamePopup.ProcessTextInput();
                return;
            }

            // The management window intentionally blocks vanilla input while open, so it must
            // own the normal Escape-to-close behavior rather than relying on player inventory.
            if (KeyTyped(Keys.Escape))
                owner.CloseFromButton();
        }
        public void CloseRenamePopup() => renamePopup?.CloseFromParent();

        private static bool KeyTyped(Keys key) => Main.keyState.IsKeyDown(key) && !Main.oldKeyState.IsKeyDown(key);

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            // The management window is modal: its input must not leak into world actions or
            // the vanilla UI behind it.
            Main.LocalPlayer.mouseInterface = true;
            Main.blockInput = true;
        }
    }

    private sealed class InputShield : UIElement
    {
        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            Main.LocalPlayer.mouseInterface = true;
            Main.blockInput = true;
        }
    }

    private sealed class RobotTitle : UIText
    {
        private readonly RobotManagementSystem owner;
        private string lastText = string.Empty;

        public RobotTitle(RobotManagementSystem owner) : base(string.Empty, 0.9f)
        {
            this.owner = owner;
        }

        public override void Update(GameTime gameTime)
        {
            string name = owner.GetRobot()?.CustomDisplayName ?? string.Empty;
            string next = Language.GetTextValue("Mods.VeejaRobotAssistant.UI.ManagementTitle", name);
            if (next != lastText)
            {
                SetText(next);
                lastText = next;
            }
            base.Update(gameTime);
        }
    }

    private sealed class StoragePanel : UIPanel
    {
        private Vector2 dragOffset;
        private bool dragging;

        public StoragePanel()
        {
            BackgroundColor = new Color(54, 74, 125) * 0.97f;
            BorderColor = new Color(112, 144, 210);
        }

        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);
            // Only the top bar drags. Controls in the body must keep their own clicks.
            if (evt.MousePosition.Y <= GetDimensions().Y + 42f)
            {
                dragOffset = evt.MousePosition - GetDimensions().Position();
                dragging = true;
            }
        }

        public override void LeftMouseUp(UIMouseEvent evt)
        {
            base.LeftMouseUp(evt);
            dragging = false;
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            if (IsMouseHovering)
                Main.LocalPlayer.mouseInterface = true;

            if (!dragging)
                return;
            if (!Main.mouseLeft)
            {
                dragging = false;
                return;
            }

            CalculatedStyle dimensions = GetDimensions();
            Vector2 next = Main.MouseScreen - dragOffset;
            float maxX = Math.Max(8f, Main.screenWidth - dimensions.Width - 8f);
            float maxY = Math.Max(8f, Main.screenHeight - dimensions.Height - 8f);
            Left.Set(MathHelper.Clamp(next.X, 8f, maxX), 0f);
            Top.Set(MathHelper.Clamp(next.Y, 8f, maxY), 0f);
            HAlign = 0f;
            VAlign = 0f;
            Recalculate();
            Main.LocalPlayer.mouseInterface = true;
        }
    }

    private sealed class WorkCenterLabel : UIText
    {
        private readonly RobotManagementSystem owner;
        private string lastText = string.Empty;
        private bool localizationFaultLogged;

        public WorkCenterLabel(RobotManagementSystem owner) : base(string.Empty, 0.6f)
        {
            this.owner = owner;
        }

        public override void Update(GameTime gameTime)
        {
            IStorageRobot? robot = owner.GetRobot();
            Point16 center = robot?.WorkCenter ?? Point16.Zero;
            int radius = robot?.WorkAreaRadius ?? 0;
            int height = robot?.WorkAreaHeight ?? 0;
            string next;
            try
            {
                // Pass an explicit object array so this remains correct if tModLoader exposes
                // fixed-arity overloads alongside its params overload.
                next = Language.GetTextValue("Mods.VeejaRobotAssistant.UI.WorkAreaCenter",
                    new object[] { center.X, center.Y, radius, height });
            }
            catch (Exception exception)
            {
                if (!localizationFaultLogged)
                {
                    localizationFaultLogged = true;
                    ModContent.GetInstance<VeejaRobotAssistant>().Logger.Error(
                        "Could not format the work-area label. Using a safe fallback until the UI is reloaded.", exception);
                }
                next = $"Center: {center.X}, {center.Y} | Range: +/-{radius} x +/-{height}";
            }
            if (next != lastText)
            {
                SetText(next);
                lastText = next;
            }
            base.Update(gameTime);
        }
    }

    private sealed class InventoryGrid : UIElement
    {
        private const int Columns = 10;
        private const int Slots = 20;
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
            float scale = MathHelper.Clamp(originalInventoryScale + 0.2f, 0.95f, 1f);
            Main.inventoryScale = scale;
            try
            {
                for (int slot = 0; slot < Slots; slot++)
                {
                    Vector2 position = dimensions.Position() + new Vector2(slot % Columns * SlotPitch * scale, slot / Columns * SlotPitch * scale);
                    ref Item item = ref robot.InventoryItems[slot];
                    Rectangle hitbox = new((int)position.X, (int)position.Y, (int)(SlotPitch * scale), (int)(SlotPitch * scale));
                    if (hitbox.Contains(Main.mouseX, Main.mouseY))
                    {
                        Main.LocalPlayer.mouseInterface = true;
                        if (ItemSlot.ShiftInUse && Main.mouseLeft && Main.mouseLeftRelease && !item.IsAir)
                        {
                            // Match Magic Storage's Shift-withdraw path: vanilla chooses the best
                            // player inventory stack and returns any remainder to this slot.
                            Item withdrawn = item.Clone();
                            item = Main.LocalPlayer.GetItem(Main.myPlayer, withdrawn,
                                GetItemSettings.InventoryEntityToPlayerInventorySettings);
                            Main.mouseLeftRelease = false;
                            SoundEngine.PlaySound(SoundID.Grab);
                            continue;
                        }
                        ItemSlot.Handle(ref item, ItemSlot.Context.BankItem);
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
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, bar, Color.Black * 0.6f);
            bar.Width = (int)(bar.Width * Math.Clamp(npc.life / (float)npc.lifeMax, 0f, 1f));
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, bar, robot.Recovering ? Color.IndianRed : Color.SeaGreen);
            Utils.DrawBorderString(spriteBatch, $"{npc.life} / {npc.lifeMax}", origin + new Vector2(76, 7),
                Color.White, 0.7f, 0.5f);
            bool available = npc.life < npc.lifeMax && RobotRepair.FindBar(Main.LocalPlayer) >= 0;
            Utils.DrawBorderString(spriteBatch, Language.GetTextValue("Mods.VeejaRobotAssistant.UI.Repair"),
                origin + new Vector2(208, 7), available ? Color.White : Color.Silver, 0.7f, 0.5f);
            if (IsMouseHovering)
            {
                string hint = Language.GetTextValue("Mods.VeejaRobotAssistant.UI.RepairHint");
                if (robot.Recovering)
                    hint += "\n" + Language.GetTextValue("Mods.VeejaRobotAssistant.UI.Recovering");
                Main.instance.MouseText(hint);
            }
        }
    }

    private sealed class RenameButton : UIPanel
    {
        private readonly Action openPopup;

        public RenameButton(Action openPopup)
        {
            this.openPopup = openPopup;
            Width.Set(112f, 0f);
            Height.Set(30f, 0f);
            SetPadding(6f);
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            base.LeftClick(evt);
            openPopup();
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            CalculatedStyle dimensions = GetDimensions();
            // Resolve at draw time because UIState is constructed before localization is finalized.
            Utils.DrawBorderString(spriteBatch, Language.GetTextValue("Mods.VeejaRobotAssistant.UI.Rename"),
                dimensions.Position() + new Vector2(10f, 8f), Color.White, 0.7f);
        }
    }

    private sealed class CloseButton : UIPanel
    {
        private readonly Action close;

        public CloseButton(Action close)
        {
            this.close = close;
            Width.Set(66f, 0f);
            Height.Set(28f, 0f);
            SetPadding(5f);
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            base.LeftClick(evt);
            close();
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            Utils.DrawBorderString(spriteBatch, Language.GetTextValue("Mods.VeejaRobotAssistant.UI.Close"),
                GetDimensions().Position() + new Vector2(9f, 7f), Color.White, 0.65f);
        }
    }

    private sealed class WorkAreaButton : UIPanel
    {
        private readonly RobotManagementSystem owner;

        public WorkAreaButton(RobotManagementSystem owner)
        {
            this.owner = owner;
            Width.Set(132f, 0f);
            Height.Set(30f, 0f);
            SetPadding(6f);
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            base.LeftClick(evt);
            owner.ToggleWorkArea();
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            bool shown = owner.GetRobot()?.ShowWorkArea == true;
            string key = shown ? "Mods.VeejaRobotAssistant.UI.HideWorkArea" : "Mods.VeejaRobotAssistant.UI.ShowWorkArea";
            Utils.DrawBorderString(spriteBatch, Language.GetTextValue(key), GetDimensions().Position() + new Vector2(9f, 8f), Color.White, 0.65f);
        }
    }

    private sealed class WorkAreaMoveButton : UIPanel
    {
        private readonly RobotManagementSystem owner;
        private readonly int horizontalTiles;
        private readonly int verticalTiles;
        private readonly string symbol;
        private readonly string tooltipKey;

        public WorkAreaMoveButton(RobotManagementSystem owner, int horizontalTiles, int verticalTiles, string symbol, string tooltipKey)
        {
            this.owner = owner;
            this.horizontalTiles = horizontalTiles;
            this.verticalTiles = verticalTiles;
            this.symbol = symbol;
            this.tooltipKey = tooltipKey;
            Width.Set(30f, 0f);
            Height.Set(30f, 0f);
            SetPadding(4f);
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            base.LeftClick(evt);
            owner.MoveWorkArea(horizontalTiles, verticalTiles);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            CalculatedStyle dimensions = GetDimensions();
            Utils.DrawBorderString(spriteBatch, symbol, dimensions.Position() + new Vector2(10f, 7f), Color.White, 0.7f);
            if (IsMouseHovering)
                Main.instance.MouseText(Language.GetTextValue($"Mods.VeejaRobotAssistant.UI.{tooltipKey}"));
        }
    }

    private sealed class WorkAreaSizeButton : UIPanel
    {
        private readonly RobotManagementSystem owner;
        private readonly int horizontalTiles;
        private readonly int verticalTiles;
        private readonly string symbol;
        private readonly string tooltipKey;

        public WorkAreaSizeButton(RobotManagementSystem owner, int horizontalTiles, int verticalTiles, string symbol, string tooltipKey)
        {
            this.owner = owner;
            this.horizontalTiles = horizontalTiles;
            this.verticalTiles = verticalTiles;
            this.symbol = symbol;
            this.tooltipKey = tooltipKey;
            Width.Set(30f, 0f);
            Height.Set(30f, 0f);
            SetPadding(4f);
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            base.LeftClick(evt);
            owner.AdjustWorkAreaSize(horizontalTiles, verticalTiles);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            CalculatedStyle dimensions = GetDimensions();
            Utils.DrawBorderString(spriteBatch, symbol, dimensions.Position() + new Vector2(10f, 7f), Color.White, 0.7f);
            if (IsMouseHovering)
                Main.instance.MouseText(Language.GetTextValue($"Mods.VeejaRobotAssistant.UI.{tooltipKey}"));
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
