using System;
using System.Collections;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using VeejaRobotAssistant.Common;

namespace VeejaRobotAssistant.Content.Robots.Fishing;

// Run only on the authority. FishingCheck reads Main.player[owner] even for a detached bobber.
// Give each sentinel its own tackle, biome flags and ModPlayer instances.
internal sealed class SentinelFishing
{
    private readonly Player fisher = new();
    private readonly SceneMetrics scene = new();
    private Projectile? floatProjectile;

    private static int FreeSlot()
    {
        int slot = Main.maxPlayers - 1;
        while (slot >= 0 && (slot == Main.myPlayer || Main.player[slot].active)) slot--;
        return slot;
    }

    // Split DrawProj_Inner at the point where vanilla returns the pole coordinates.
    // Both stages still use the game's own drawing hooks and the current sprite batch.
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "DrawProj_DrawExtras")]
    private static extern void DrawExtras(Main game, Projectile projectile, Vector2 center, ref float x, ref float y);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "DrawProj_Inner_DoDrawProj")]
    private static extern void DrawFloat(Main game, Projectile projectile, Vector2 center, float x, float y);

    private int lastPole, lastDirection;
    private Vector2 lineOffset;

    internal Vector2 Draw(Item pole, int direction, Vector2 tip, Vector2 position, int catchType, bool wet)
    {
        int slot = FreeSlot();
        if (slot < 0 || pole.shoot <= ProjectileID.None || pole.shoot >= ProjectileLoader.ProjectileCount) return tip;
        Player previous = Main.player[slot];
        try
        {
            Main.player[slot] = fisher;
            fisher.whoAmI = slot;
            fisher.direction = direction;
            fisher.selectedItem = 0;
            if (fisher.inventory[0].type != pole.type || fisher.inventory[0].prefix != pole.prefix)
                fisher.inventory[0] = pole.Clone();
            // ItemCheck_HackHoldStyles only sees bobbers in Main.projectile. Our
            // detached float still needs HoldFront for DrawProj_DrawExtras to draw
            // its line. Roll replaces this clone, so set the pose on every draw.
            fisher.inventory[0].holdStyle = ItemHoldStyleID.HoldFront;
            if (lastPole != pole.type || lastDirection != direction)
            {
                lastPole = pole.type;
                lastDirection = direction;
                lineOffset = pole.type < ItemID.Count ? new Vector2(direction > 0 ? 44 : -57, -32) : Vector2.Zero;
            }
            Vector2 padding = TextureAssets.FishingLine.Value.Size() * .5f;
            fisher.Center = tip - padding - lineOffset;
            if (floatProjectile == null || floatProjectile.type != pole.shoot)
            {
                var next = new Projectile { owner = slot };
                next.SetDefaults(pole.shoot);
                next.Center = position;
                floatProjectile = next;
            }
            Projectile bobber = floatProjectile;
            bobber.owner = slot;
            bobber.bobber = true;
            bobber.direction = bobber.spriteDirection = direction;
            bobber.velocity = position - bobber.Center;
            bobber.Center = position;
            bobber.wet = wet;
            bobber.ai[0] = catchType > 0 ? 1 : 0;
            bobber.ai[1] = catchType;
            if (catchType > 0) Main.instance.LoadItem(catchType);
            Main.instance.LoadProjectile(bobber.type);
            Vector2 center = fisher.MountedCenter;
            Vector2 polePos = Vector2.Zero;
            bool extras = ProjectileLoader.PreDrawExtras(bobber);
            if (extras)
            {
                DrawExtras(Main.instance, bobber, center, ref polePos.X, ref polePos.Y);
                lineOffset = polePos - center;
            }
            DrawFloat(Main.instance, bobber, center, polePos.X, polePos.Y);
            return extras ? polePos + padding : tip;
        }
        finally
        {
            Main.player[slot] = previous;
        }
    }

    // The normal screen scan also runs NearbyEffects, changes music and resets nearby
    // systems. Only count tiles and use tML's own tile weights and biome thresholds.
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_tileCounts")]
    private static extern ref int[] TileCounts(SceneMetrics metrics);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "ExportTileCountsToMain")]
    private static extern void ExportCounts(SceneMetrics metrics);

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "modBiomeFlags")]
    private static extern ref BitArray BiomeFlags(Player player);

    private void Scan(Point16 spot)
    {
        scene.Reset();
        int[] counts = TileCounts(scene);
        int left = spot.X - Main.buffScanAreaWidth / 2;
        int top = spot.Y - Main.buffScanAreaHeight / 2;
        for (int x = Math.Max(1, left); x < Math.Min(Main.maxTilesX - 1, left + Main.buffScanAreaWidth); x++)
        for (int y = Math.Max(1, top); y < Math.Min(Main.maxTilesY - 1, top + Main.buffScanAreaHeight); y++)
        {
            Tile tile = Main.tile[x, y];
            if (!tile.HasTile) continue;
            if (TileID.Sets.isDesertBiomeSand[tile.TileType] && WorldGen.oceanDepths(x, y)) continue;
            counts[tile.TileType]++;
        }
        ExportCounts(scene);
        fisher.Center = spot.ToWorldCoordinates();
        fisher.ZoneCorrupt = scene.EnoughTilesForCorruption;
        fisher.ZoneCrimson = scene.EnoughTilesForCrimson;
        fisher.ZoneHallow = scene.EnoughTilesForHallow;
        fisher.ZoneJungle = scene.EnoughTilesForJungle && spot.Y < Main.UnderworldLayer;
        fisher.ZoneSnow = scene.EnoughTilesForSnow;
        fisher.ZoneDesert = scene.EnoughTilesForDesert;
        fisher.ZoneGlowshroom = scene.EnoughTilesForGlowingMushroom;
        fisher.ZoneDungeon = scene.DungeonTileCount >= 250 && spot.Y > Main.worldSurface &&
            Main.wallDungeon[Main.tile[spot.X, spot.Y].WallType];
        fisher.ZoneBeach = WorldGen.oceanDepths(spot.X, spot.Y);
        fisher.ZoneSkyHeight = spot.Y <= Main.worldSurface * .35;
        fisher.ZoneOverworldHeight = !fisher.ZoneSkyHeight && spot.Y <= Main.worldSurface;
        fisher.ZoneDirtLayerHeight = spot.Y > Main.worldSurface && spot.Y <= Main.rockLayer;
        fisher.ZoneRockLayerHeight = spot.Y > Main.rockLayer && spot.Y < Main.UnderworldLayer;
        fisher.ZoneUnderworldHeight = spot.Y >= Main.UnderworldLayer;
        fisher.ZoneRain = Main.raining && spot.Y <= Main.worldSurface;
        fisher.ZoneMeteor = scene.EnoughTilesForMeteor;
        fisher.ZoneGraveyard = scene.EnoughTilesForGraveyard;
    }

    [UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "GetFishingPondState")]
    private static extern void Pond(Projectile _, int x, int y, out bool lava, out bool honey, out int tiles, out int chum);

    internal readonly record struct Power(int Level, int Chum, int Size, int Required)
    {
        public int Total => FishingRules.Effective(Level + Chum, Size, Required);
    }

    internal Power? Inspect(Point16 spot, Item rod, Item bait, Item[] storage)
    {
        Run(spot, rod, bait, storage, true, out _, out Power? power);
        return power;
    }

    internal Item? Roll(Point16 spot, Item rod, Item bait, Item[] storage, out bool consume) =>
        Run(spot, rod, bait, storage, false, out consume, out _);

    private Item? Run(Point16 spot, Item rod, Item bait, Item[] storage, bool inspect, out bool consume, out Power? powerInfo)
    {
        powerInfo = null;
        consume = false;
        if (Main.netMode == NetmodeID.MultiplayerClient || bait.type == ItemID.TruffleWorm) return null;
        int slot = FreeSlot();
        if (slot < 0) return null;

        fisher.whoAmI = slot;
        fisher.selectedItem = 0;
        fisher.inventory[0] = rod.Clone();
        fisher.inventory[54] = bait.Clone();
        // ProbeForQuestFish checks the angler, today's completion state and HasItem.
        int quest = Main.anglerQuestItemNetIDs[Main.anglerQuest];
        bool held = (!Main.dedServ && Main.LocalPlayer.HasItem(quest)) || Array.Exists(storage, i => !i.IsAir && i.type == quest);
        fisher.inventory[1] = held ? new Item(quest) : new Item();
        RobotPotions.ApplyFishing(fisher, spot.ToWorldCoordinates());
        Scan(spot);

        Player previous = Main.player[slot];
        SceneMetrics original = Main.SceneMetrics;
        try
        {
            Main.player[slot] = fisher;
            Main.SceneMetrics = scene;
            SystemLoader.TileCountsAvailable(TileCounts(scene));
            // Query biome membership without entering the biome or running its visual effects.
            BitArray flags = BiomeFlags(fisher);
            flags.SetAll(false);
            foreach (ModBiome biome in ModContent.GetContent<ModBiome>())
                flags[((ModSceneEffect)biome).Type] = biome.IsBiomeActive(fisher);

            Projectile bobber = new()
            {
                type = rod.shoot, owner = slot, bobber = true, width = 14, height = 14,
                Center = spot.ToWorldCoordinates()
            };
            if (inspect)
            {
                Pond(bobber, spot.X, spot.Y, out _, out _, out int size, out int chum);
                int level = fisher.GetFishingConditions().FinalFishingLevel;
                int bonus = level <= 0 ? 0 : chum switch { >= 3 => 20, 2 => 17, 1 => 11, _ => 0 };
                powerInfo = new(level, bonus, size, FishingRules.Required(bobber.position.Y / 16f));
                return null;
            }
            // Includes pond, luck and rarity checks, ModifyFishingAttempt, the quest
            // probe, vanilla drops and CatchFish. A negative result denotes an NPC.
            bobber.FishingCheck();
            int type = (int)bobber.localAI[1];
            if (bobber.ai[1] >= 0 || type <= 0 || type >= ItemLoader.ItemCount || (held && type == quest))
                return null;

            Item caught = new(type);
            if (type is ItemID.BombFish or ItemID.FrostDaggerfish)
            {
                int power = fisher.GetFishingConditions().FinalFishingLevel;
                int min = type == ItemID.BombFish ? (power / 20 + 3) / 2 : (power / 4 + 15) / 2;
                int max = type == ItemID.BombFish ? (power / 10 + 6) / 2 : (power / 2 + 40) / 2;
                for (int limit = 50; limit <= 200; limit += 50)
                    if (Main.rand.Next(limit) < power) max += type == ItemID.BombFish ? 1 : 6;
                caught.stack = Main.rand.Next(min, max + 1);
            }
            PlayerLoader.ModifyCaughtFish(fisher, caught);
            if (caught.IsAir || caught.stack <= 0) return null;
            ItemLoader.CaughtFishStack(caught);
            if (caught.IsAir || caught.stack <= 0) return null;
            bool useBait = caught.rare >= ItemRarityID.White && Main.rand.NextFloat() * (1 + bait.bait / 6f) < 1;
            if (bait.type == ItemID.GoldWorm) useBait = Main.rand.Next(20) == 0;
            consume = CombinedHooks.CanConsumeBait(fisher, fisher.inventory[54]) ?? (bait.consumable && useBait);
            return caught;
        }
        finally
        {
            Main.player[slot] = previous;
            Main.SceneMetrics = original;
            SystemLoader.TileCountsAvailable(TileCounts(original));
        }
    }
}
