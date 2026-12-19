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
    private sealed class InventoryGrid : UIElement
    {
        private const int Columns = 10;
        private const int Slots = RobotCargo.PageSize;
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
                        else
                        {
                            int type = item.type, stack = item.stack;
                            ItemSlot.Handle(ref item, ItemSlot.Context.BankItem);
                            if (!Equipment && !item.IsAir && (item.type != type || item.stack > stack))
                                RobotCoins.Compress(items, item.type);
                        }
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
