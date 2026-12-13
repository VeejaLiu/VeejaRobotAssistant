using System;
using Terraria.ObjectData;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.ObjectInteractions;
using Terraria.ID;
using Terraria.ModLoader;
using VeejaRobotAssistant.Content.Combat;
using VeejaRobotAssistant.Content.NPCs;
using static VeejaRobotAssistant.Content.Mining.MiningStation;

namespace VeejaRobotAssistant.Content.Mining;

public abstract class MiningKit : ModItem
{
    private bool installed;
    public override bool ConsumeItem(Player player) => installed;

    public override void SetDefaults()
    {
        Item.width = Item.height = 28;
        Item.maxStack = 1;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useAnimation = Item.useTime = 22;
        Item.consumable = true;
        Item.rare = ItemRarityID.Green;
    }

    public override bool CanUseItem(Player player)
    {
        installed = false;
        if (Main.netMode == NetmodeID.SinglePlayer) return true;
        if (player.whoAmI == Main.myPlayer) Main.NewText(Text("Solo"));
        return false;
    }

    public override bool? UseItem(Player player)
    {
        if (Main.netMode != NetmodeID.SinglePlayer) return false;
        string? error = Install(Current, player);
        installed = error == null;
        if (error != null) Main.NewText(Text(error));
        return true;
    }

    internal abstract string? Install(MiningStation station, Player player);
}

public sealed class MiningComputer : ModItem
{
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<MiningConsole>());
        Item.width = Item.height = 28;
        Item.rare = ItemRarityID.Green;
    }

    public override void AddRecipes() => CreateRecipe().AddRecipeGroup(RecipeGroupID.IronBar, 10)
        .AddIngredient(ItemID.Wire, 5).AddIngredient(ItemID.Glass, 4).AddTile(TileID.Anvils).Register();
}

public abstract class MiningControlTile : ModTile
{
    public override bool HasSmartInteract(int i, int j, SmartInteractScanSettings settings) => true;

    internal static bool IsComputer(Tile tile) => tile.HasTile &&
        (tile.TileType == ModContent.TileType<MiningConsole>() || tile.TileType == ModContent.TileType<MiningDesk>());

    protected void RegisterFurniture()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileNoAttach[Type] = true;
        TileObjectData.addTile(Type);
        AddMapEntry(new Color(71, 166, 196), ModContent.GetInstance<MiningComputer>().DisplayName);
    }

    public override void MouseOver(int i, int j)
    {
        Main.LocalPlayer.noThrow = 2;
        Main.LocalPlayer.cursorItemIconEnabled = true;
        Main.LocalPlayer.cursorItemIconID = ModContent.ItemType<MiningComputer>();
    }

    public override bool RightClick(int i, int j)
    {
        if (Main.netMode != NetmodeID.SinglePlayer) { Main.NewText(Text("Solo")); return true; }
        Tile part = Main.tile[i, j];
        Point desk = new(i - part.TileFrameX / 18, j - part.TileFrameY / 18);
        if (Current.Connect(desk)) ModContent.GetInstance<MiningUI>().Open();
        return true;
    }

    public override void KillMultiTile(int i, int j, int frameX, int frameY)
    {
        if (Main.netMode == NetmodeID.SinglePlayer && Current.Desk == new Point(i, j))
            Current.Running = false;
    }
}

public sealed class MiningConsole : MiningControlTile
{
    public override void SetStaticDefaults()
    {
        TileObjectData.newTile.CopyFrom(TileObjectData.Style3x4);
        TileObjectData.newTile.Height = 5;
        TileObjectData.newTile.Origin = new Point16(1, 4);
        TileObjectData.newTile.CoordinateHeights = [16, 16, 16, 16, 16];
        TileID.Sets.HasOutlines[Type] = true;
        Main.tileLighted[Type] = true;
        RegisterFurniture();
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        Tile part = Main.tile[i, j];
        if (part.TileFrameX == 18 && part.TileFrameY == 18)
            (r, g, b) = (.12f, .46f, .25f);
    }
}

// Retain the original footprint in saved worlds. Replacing the item upgrades the cabinet.
public sealed class MiningDesk : MiningControlTile
{
    public override string Texture => "Terraria/Images/Tiles_" + TileID.MusicBoxes;
    public override void SetStaticDefaults()
    {
        TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
        RegisterFurniture();
        RegisterItemDrop(ModContent.ItemType<MiningComputer>());
    }

    public override bool PreDraw(int i, int j, SpriteBatch spriteBatch)
    {
        Tile part = Main.tile[i, j];
        if (part.TileFrameX != 0 || part.TileFrameY != 0) return false;
        Vector2 offset = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
        Vector2 pos = new Vector2(i * 16, j * 16) - Main.screenPosition + offset;
        var pixel = TextureAssets.MagicPixel.Value;
        void Rect(int x, int y, int w, int h, Color color) =>
            spriteBatch.Draw(pixel, new Rectangle((int)pos.X + x, (int)pos.Y + y, w, h), color);
        Color rim = Lighting.GetColor(i, j, new Color(80, 94, 112));
        Rect(12, 22, 8, 6, rim);
        Rect(4, 28, 24, 4, rim);
        Rect(0, 2, 32, 22, rim);
        Rect(2, 4, 28, 16, new Color(11, 39, 53));
        Rect(4, 6, 24, 2, Color.CadetBlue);
        Rect(14, 8, 2, 10, Color.Aquamarine);
        Rect(8, 12, 14, 2, Color.Aquamarine);
        Rect(26, 20, 2, 2, Color.LightGreen);
        return false;
    }
}

// Smart targeting and direct NPC hover are separate paths. Let Terraria dispatch the
// actual click to the tile once, including when the room still needs repairs.
public sealed class MiningDeskPriority : GlobalNPC
{
    public override bool AppliesToEntity(NPC entity, bool lateInstantiation) =>
        entity.ModNPC is CombatSentinel or MiningTerminal or IStorageRobot;

    private static bool AimingAtDesk()
    {
        if (Main.netMode != NetmodeID.SinglePlayer || Main.gameMenu || Main.mapFullscreen ||
            Terraria.GameInput.PlayerInput.UsingGamepad || Main.LocalPlayer.mouseInterface) return false;
        Point p = Main.MouseWorld.ToTileCoordinates();
        if (!WorldGen.InWorld(p.X, p.Y)) return false;
        Tile t = Main.tile[p.X, p.Y];
        return !t.IsActuated && MiningControlTile.IsComputer(t) &&
            Main.LocalPlayer.IsInTileInteractionRange(p.X, p.Y, TileReachCheckSettings.Simple);
    }

    public override bool? CanChat(NPC npc) => AimingAtDesk() ? false : null;
    public override bool PreHoverInteract(NPC npc, bool mouseIntersects) => !AimingAtDesk();
}

public sealed class MiningRemote : MiningKit
{
    public override void AddRecipes()
    {
        foreach (int pickaxe in new[] { ItemID.IronPickaxe, ItemID.LeadPickaxe })
        {
            CreateRecipe().AddRecipeGroup(RecipeGroupID.IronBar, 12)
                .AddIngredient(pickaxe).AddIngredient(ItemID.Wire, 3)
                .AddTile(TileID.Anvils).Register();
        }
    }

    internal override string? Install(MiningStation station, Player player)
    {
        if (!station.Installed || !player.WithinRange(station.Home, 240)) return "Nearby";
        if (!station.CheckRoom(true)) return "Repair";
        if (station.Fleet.Count >= 8) return "Limit";
        station.Fleet.Add(new Miner { Position = station.Home, Cargo = MiningStation.Empty(station.CargoSize) });
        return null;
    }
}

// World data owns the inventory and tasks. NPCs are disposable interaction and display proxies.
public sealed class MiningTerminal : ModNPC
{
    internal Miner? Unit;
    public override void SetStaticDefaults()
    {
        NPCID.Sets.NoTownNPCHappiness[Type] = true;
        Main.npcFrameCount[Type] = 40;
    }
    public override void SetDefaults()
    {
        NPC.width = NPC.height = 28;
        NPC.aiStyle = -1;
        NPC.friendly = NPC.noGravity = NPC.noTileCollide = NPC.dontTakeDamage = true;
        NPC.lifeMax = 100;
        NPC.npcSlots = 0;
    }
    public override bool CheckActive() => false;
    public override bool NeedSaving() => false;

    internal static void Ensure(MiningStation station)
    {
        void Spawn(Miner? unit)
        {
            foreach (NPC npc in Main.ActiveNPCs)
                if (npc.ModNPC is MiningTerminal existing && existing.Unit == unit) return;
            Vector2 pos = unit?.Position ?? station.Home;
            int id = NPC.NewNPC(new Terraria.DataStructures.EntitySource_Misc("Mine"), (int)pos.X, (int)pos.Y,
                ModContent.NPCType<MiningTerminal>());
            if (id < Main.maxNPCs && Main.npc[id].ModNPC is MiningTerminal terminal) terminal.Unit = unit;
        }
        foreach (var unit in station.Fleet) Spawn(unit);
    }

    public override void AI()
    {
        if (Main.netMode != NetmodeID.SinglePlayer || !Current.Installed ||
            (Unit == null || !Current.Fleet.Contains(Unit)))
        {
            NPC.active = false;
            return;
        }
        NPC.Center = Unit.Position;
        NPC.spriteDirection = Unit.Facing;
        Lighting.AddLight(NPC.Center, .18f, .30f, .34f);
    }

    public override bool PreDraw(SpriteBatch batch, Vector2 screenPos, Color drawColor)
    {
        if (Unit == null) return false;
        int period = Unit.Motion switch { 0 => 12, 1 => 4, 2 => 5, _ => 3 };
        int index = Unit.Motion * 8 + Unit.FrameTick / period % 8;
        Rectangle frame = new(0, index * RobotAnimation.FrameHeight, RobotAnimation.FrameWidth, RobotAnimation.FrameHeight);
        Vector2 feet = Unit.Position + new Vector2(0, 16) - screenPos;
        if (Unit.DrillTarget is Point drill && Unit.DrillPath.ContainsKey(drill))
        {
            Vector2 tip = drill.ToWorldCoordinates() - screenPos;
            while (Unit.DrillPath.TryGetValue(drill, out Point parent) && drill != parent)
            {
                Vector2 joint = parent.ToWorldCoordinates() - screenPos;
                DrawCable(tip, joint);
                tip = joint;
                drill = parent;
            }
            DrawCable(tip, Unit.Position - screenPos);
        }
        void DrawCable(Vector2 start, Vector2 end)
        {
            Vector2 segment = end - start;
            batch.Draw(TextureAssets.MagicPixel.Value, start, null, Color.Goldenrod, segment.ToRotation(),
                Vector2.Zero, new Vector2(segment.Length(), 2), SpriteEffects.None, 0);
        }
        batch.Draw(TextureAssets.Npc[Type].Value, feet, frame, drawColor, 0, new Vector2(Unit.Facing == 1 ? 30 : 50, 54), .75f,
            Unit.Facing == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally, 0);
        return false;
    }

    public override bool CanChat() => Main.netMode == NetmodeID.SinglePlayer;
    public override string GetChat() => Text("Robot");
    public override void SetChatButtons(ref string button, ref string button2) => button = Text("Manage");
    public override void OnChatButtonClicked(bool firstButton, ref string shop) => ModContent.GetInstance<MiningUI>().Open();
}
