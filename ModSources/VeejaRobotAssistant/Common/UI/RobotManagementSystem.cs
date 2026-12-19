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
public sealed partial class RobotManagementSystem : ModSystem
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
        InventoryTransfer.StoreCargo(robot.InventoryItems, item);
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
}
