using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;
using VeejasGardenSentinel.Content.NPCs;

namespace VeejasGardenSentinel.Common.UI;

// This is a real tModLoader UIState, following the same event-driven window model used by mature UI mods.
[Autoload(Side = ModSide.Client)]
public sealed class GardenSentinelStorageSystem : ModSystem
{
    private UserInterface? userInterface;
    private StorageState? storageState;
    private int robotIndex = -1;
    private bool closeChatNextUpdate;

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
    }

    public void Open(int npcIndex)
    {
        robotIndex = npcIndex;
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
        robotIndex = -1;
        userInterface?.SetState(null);
    }

    public static bool IsOpenFor(int npcIndex)
    {
        GardenSentinelStorageSystem storage = ModContent.GetInstance<GardenSentinelStorageSystem>();
        return storage.robotIndex == npcIndex && storage.HasOpenRobot() && Main.playerInventory;
    }

    public static bool IsOpen()
    {
        GardenSentinelStorageSystem storage = ModContent.GetInstance<GardenSentinelStorageSystem>();
        return storage.HasOpenRobot() && Main.playerInventory;
    }

    internal IStorageRobot? GetRobot()
    {
        return HasOpenRobot() ? Main.npc[robotIndex].ModNPC as IStorageRobot : null;
    }

    internal void RenameOpenRobot(string name)
    {
        GetRobot()?.Rename(name);
    }

    internal bool TryDeposit(ref Item item)
    {
        IStorageRobot? robot = GetRobot();
        if (robot is null || item.IsAir)
            return false;

        int originalStack = item.stack;
        Item[] slots = robot.InventoryItems;
        for (int i = 0; i < slots.Length && item.stack > 0; i++)
        {
            Item target = slots[i];
            if (target.IsAir || target.type != item.type || target.stack >= target.maxStack)
                continue;
            int moved = Math.Min(item.stack, target.maxStack - target.stack);
            target.stack += moved;
            item.stack -= moved;
        }
        for (int i = 0; i < slots.Length && item.stack > 0; i++)
        {
            if (!slots[i].IsAir)
                continue;
            slots[i] = item.Clone();
            slots[i].stack = item.stack;
            item.TurnToAir();
        }
        return item.stack != originalStack;
    }

    public override void UpdateUI(GameTime gameTime)
    {
        if (!HasOpenRobot() || !Main.playerInventory)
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

        userInterface?.Update(gameTime);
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
            "Veeja's Garden Sentinel: Storage",
            () => {
                userInterface?.Draw(Main.spriteBatch, new GameTime());
                return true;
            },
            InterfaceScaleType.UI));
    }

    private bool HasOpenRobot()
    {
        return robotIndex >= 0 && robotIndex < Main.maxNPCs && Main.npc[robotIndex].active
            && Main.npc[robotIndex].ModNPC is IStorageRobot;
    }

    private sealed class StorageState : UIState
    {
        private readonly GardenSentinelStorageSystem owner;
        private RenamePopup? renamePopup;

        public StorageState(GardenSentinelStorageSystem owner)
        {
            this.owner = owner;
        }

        public override void OnInitialize()
        {
            StoragePanel panel = new();
            panel.Width.Set(626f, 0f);
            panel.Height.Set(344f, 0f);
            panel.HAlign = 0.5f;
            panel.VAlign = 0.33f;
            panel.SetPadding(12f);
            Append(panel);

            UIText title = new(Language.GetText("Mods.VeejasGardenSentinel.UI.StorageTitle"), 0.9f);
            title.Left.Set(12f, 0f);
            title.Top.Set(8f, 0f);
            panel.Append(title);

            UIText hint = new(Language.GetText("Mods.VeejasGardenSentinel.UI.StorageHint"), 0.65f);
            hint.HAlign = 1f;
            hint.Left.Set(-12f, 0f);
            hint.Top.Set(11f, 0f);
            panel.Append(hint);

            renamePopup = new RenamePopup(owner);
            renamePopup.Width.Set(0f, 1f);
            renamePopup.Height.Set(0f, 1f);

            RenameButton rename = new(renamePopup.Open);
            rename.Left.Set(12f, 0f);
            rename.Top.Set(296f, 0f);
            panel.Append(rename);

            InventoryGrid grid = new(owner);
            grid.Left.Set(12f, 0f);
            grid.Top.Set(47f, 0f);
            grid.Width.Set(-24f, 1f);
            grid.Height.Set(-59f, 1f);
            panel.Append(grid);

            // Appended last so this modal receives mouse input before the storage beneath it.
            Append(renamePopup);
        }

        public void ProcessTextInput() => renamePopup?.ProcessTextInput();
        public void CloseRenamePopup() => renamePopup?.CloseFromParent();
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

    private sealed class InventoryGrid : UIElement
    {
        private const int Columns = 10;
        private const int Slots = 40;
        private const float SlotPitch = 56f;
        private readonly GardenSentinelStorageSystem owner;

        public InventoryGrid(GardenSentinelStorageSystem owner)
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
            float scale = Main.inventoryScale;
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
            Utils.DrawBorderString(spriteBatch, Language.GetTextValue("Mods.VeejasGardenSentinel.UI.Rename"),
                dimensions.Position() + new Vector2(10f, 8f), Color.White, 0.7f);
        }
    }

    private sealed class RenamePopup : UIElement
    {
        private readonly GardenSentinelStorageSystem owner;
        private string value = string.Empty;
        private bool open;
        private int cursorTimer;

        public RenamePopup(GardenSentinelStorageSystem owner)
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
            Utils.DrawBorderString(spriteBatch, Language.GetTextValue("Mods.VeejasGardenSentinel.UI.RenameTitle"), new Vector2(dialog.X + 18, dialog.Y + 15), Color.White, 0.9f);
            Utils.DrawBorderString(spriteBatch, Language.GetTextValue("Mods.VeejasGardenSentinel.UI.RenameHint"), new Vector2(dialog.X + 18, dialog.Y + 45), Color.LightGray, 0.6f);
            Rectangle input = new(dialog.X + 18, dialog.Y + 72, dialog.Width - 36, 32);
            Utils.DrawInvBG(spriteBatch, input, new Color(22, 29, 53));
            string cursor = cursorTimer < 30 ? "|" : string.Empty;
            Utils.DrawBorderString(spriteBatch, value + cursor, new Vector2(input.X + 8, input.Y + 8), Color.White, 0.7f);
            DrawButton(spriteBatch, ConfirmBounds(dialog), Language.GetTextValue("Mods.VeejasGardenSentinel.UI.Confirm"));
            DrawButton(spriteBatch, CancelBounds(dialog), Language.GetTextValue("Mods.VeejasGardenSentinel.UI.Cancel"));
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
