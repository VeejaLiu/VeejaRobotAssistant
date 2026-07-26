using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejasGardenSentinel.Common.Configs;
using VeejasGardenSentinel.Content.Items;

namespace VeejasGardenSentinel.Content.NPCs;

// Conservative first pass: manages only ordinary vanilla trees rooted in dirt or grass.
public sealed class WoodlandSentinelRobot : ModNPC, IStorageRobot
{
    private const int WorkRadius = 60;
    private const int WorkHeight = 30;
    private const int ScanInterval = 300;
    private const int MinimumSaplingClearance = 9;
    private const int IdleWalkMinimum = 45;
    private const int IdleWalkMaximum = 210;
    private const int IdleRestMinimum = 180;
    private const int IdleRestMaximum = 1200;
    private const float TaskReachHorizontalDistance = 24f;
    private const float TaskReachVerticalDistance = 96f;
    private const int PickupAnimationFrames = 20;
    private const int ChopAnimationFrames = 72;
    private enum JobType : byte { ChopTree, ClearWeed, PlantAcorn, Pickup }
    private readonly record struct Job(JobType Type, Point16 Position, int ItemIndex = -1);

    private readonly Item[] inventory = Enumerable.Range(0, 40).Select(_ => new Item()).ToArray();
    private readonly List<Job> jobs = new();
    // A failed placement is skipped only while its surrounding terrain is unchanged. Players
    // can clear an obstruction or reshape soil, which automatically makes the site eligible
    // for the next scan instead of being permanently blacklisted.
    private readonly Dictionary<Point16, int> rejectedPlantSiteSignatures = new();
    private Point16 forestCenter;
    private Job? currentJob;
    private int scanTimer;
    private int idleBehaviorTimer = IdleWalkMinimum;
    private float idleTargetX;
    private int stuckTimer;
    private int noProgressTimer;
    private int movementLogTimer;
    private Vector2 lastProgressPosition;
    private int patrolDirection = 1;
    private bool idleResting;
    private int pickupAnimationTimer;
    private int pickupAnimationItemIndex = -1;
    private int chopAnimationTimer;
    private Point16 chopAnimationRoot;
    private string customName = string.Empty;
    private bool enabled = true;

    public override string Texture => $"Terraria/Images/NPC_{NPCID.Probe}";
    public Item[] InventoryItems => inventory;
    public string CustomName => customName;
    public string CustomDisplayName => string.IsNullOrWhiteSpace(customName) ? NPC.TypeName : customName;

    public override void SetDefaults()
    {
        NPC.width = 28;
        NPC.height = 30;
        NPC.aiStyle = -1;
        NPC.damage = 0;
        NPC.defense = 14;
        NPC.lifeMax = 300;
        NPC.knockBackResist = 0.35f;
        NPC.friendly = true;
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.NPCDeath14;
        NPCID.Sets.NoTownNPCHappiness[Type] = true;
    }

    public override void OnSpawn(IEntitySource source)
    {
        forestCenter = NPC.Center.ToTileCoordinates16();
        patrolDirection = NPC.direction == 0 ? 1 : NPC.direction;
        if (Main.netMode != NetmodeID.MultiplayerClient)
            ChooseIdleWalk();
        Log(Text("Logs.Woodland.Deployed", forestCenter.X, forestCenter.Y));
        DebugChat(Text("Logs.Woodland.Deployed", forestCenter.X, forestCenter.Y));
    }

    public override bool NeedSaving() => true;

    public override void ModifyTypeName(ref string typeName)
    {
        if (!string.IsNullOrWhiteSpace(customName))
            typeName = customName;
    }

    public void Rename(string name)
    {
        customName = name.Trim();
        NPC.netUpdate = true;
        Log($"Renamed to {CustomDisplayName}.");
    }

    public void RestoreFromPackedItem(string name, Item[] packedInventory)
    {
        customName = name;
        for (int i = 0; i < inventory.Length && i < packedInventory.Length; i++)
            inventory[i] = packedInventory[i].Clone();
        NPC.netUpdate = true;
    }

    public override void AI()
    {
        NPC.timeLeft = 750;
        if (Main.netMode != NetmodeID.Server && (Main.LocalPlayer.talkNPC == NPC.whoAmI
            || Common.UI.GardenSentinelStorageSystem.IsOpenFor(NPC.whoAmI)))
        {
            NPC.velocity.X = 0f;
            return;
        }
        if (!enabled || Main.netMode == NetmodeID.MultiplayerClient)
            return;

        try { RunServerAI(); }
        catch (Exception exception)
        {
            enabled = false;
            NPC.velocity = Vector2.Zero;
            NPC.netUpdate = true;
            Mod.Logger.Error($"[Woodland Sentinel #{NPC.whoAmI}] Paused after an automation error.", exception);
        }
    }

    // This deliberately mirrors GardenSentinelRobot: scan only when idle, then execute a
    // stable nearest-first queue. World changes invalidate a job instead of retrying forever.
    private void RunServerAI()
    {
        if (currentJob is null && jobs.Count == 0 && ++scanTimer >= ScanInterval)
        {
            scanTimer = 0;
            DiscoverJobs();
        }

        if (currentJob is null && jobs.Count > 0)
            SelectNearestJob();

        if (currentJob is Job job)
        {
            ExecuteJob(job);
            return;
        }

        IdlePatrol();
    }

    private void DiscoverJobs()
    {
        int trees = 0;
        int added = 0;
        Log(Text("Logs.Woodland.ScanStarted", forestCenter.X, forestCenter.Y, CountItem(ItemID.Acorn)));
        DebugChat(Text("Logs.Woodland.ScanStarted", forestCenter.X, forestCenter.Y, CountItem(ItemID.Acorn)));
        for (int x = forestCenter.X - WorkRadius; x <= forestCenter.X + WorkRadius; x++)
        for (int y = forestCenter.Y - WorkHeight; y <= forestCenter.Y + WorkHeight; y++)
        {
            Point16 point = new(x, y);
            if (TryGetTreeRoot(point, out int height))
            {
                trees++;
                if (!HasJob(JobType.ChopTree, point))
                {
                    jobs.Add(new Job(JobType.ChopTree, point));
                    added++;
                    Log($"Queued ordinary tree at {x},{y}; height={height}.");
                }
                continue;
            }

        }

        // Pick up wood and acorns before planting. This gives freshly felled drops a chance to
        // become the next seed supply instead of making the robot walk through a long plant list.
        for (int i = 0; i < Main.maxItems; i++)
        {
            Item item = Main.item[i];
            if (!item.active || item.IsAir || !IsForestItem(item) || !InForest(item.Center.ToTileCoordinates()) || HasPickup(i))
                continue;
            jobs.Add(new Job(JobType.Pickup, item.Center.ToTileCoordinates16(), i));
            added++;
            Log($"Queued pickup #{i}: {item.stack}x {Lang.GetItemNameValue(item.type)} at {item.Center.ToTileCoordinates().X},{item.Center.ToTileCoordinates().Y}.");
        }

        int weeds = 0;
        foreach (Point16 point in ForestTiles())
        {
            if (!IsClearableForestWeed(point) || HasJob(JobType.ClearWeed, point))
                continue;

            jobs.Add(new Job(JobType.ClearWeed, point));
            weeds++;
            added++;
            Log($"Queued grass cleanup at {point.X},{point.Y}; tile above is {Framing.GetTileSafely(point.X, point.Y - 1).TileType}.");
        }
        if (weeds > 0)
            Log($"Reforestation scan found {weeds} clearable grass/weed site(s).");

        if (HasAcorn())
        {
            int plantingSites = 0;
            // Do not queue thousands of bare tiles when the robot only owns a handful of acorns.
            // A later idle scan fills the next batch after pickups or new seed stock arrive.
            int plantingBudget = CountItem(ItemID.Acorn) - jobs.Count(job => job.Type == JobType.PlantAcorn);
            foreach (Point16 point in ForestTiles())
            {
                if (plantingBudget <= 0)
                    break;
                if (!CanQueueSaplingAt(point) || HasJob(JobType.PlantAcorn, point))
                    continue;

                jobs.Add(new Job(JobType.PlantAcorn, point));
                plantingSites++;
                added++;
                plantingBudget--;
            }
            Log($"Reforestation scan found {plantingSites} open dirt/grass site(s) for acorns.");
        }

        Log($"Scan inspected {trees} eligible tree root(s), added {added} job(s).");
        if (added > 0)
        {
            idleResting = false;
            DebugChat(Text("Logs.Woodland.ScanFound", added, trees, jobs.Count));
            NPC.netUpdate = true;
        }
        else
        {
            DebugChat(Text("Logs.Woodland.ScanIdle", trees));
        }
    }

    private bool TryGetTreeRoot(Point16 point, out int height)
    {
        height = 0;
        Tile soil = Framing.GetTileSafely(point.X, point.Y);
        Tile trunk = Framing.GetTileSafely(point.X, point.Y - 1);
        if (!IsPlantableSoil(point) || !trunk.HasTile || trunk.TileType != TileID.Trees)
            return false;

        for (int y = point.Y - 1; y >= point.Y - WorkHeight && Framing.GetTileSafely(point.X, y).HasTile
             && Framing.GetTileSafely(point.X, y).TileType == TileID.Trees; y--)
            height++;
        // A trunk tile means the sapling has already matured. Vanilla can generate short trees,
        // so do not leave them indefinitely just because they are below an arbitrary height.
        return height > 0;
    }

    private static bool IsPlantableSoil(Point16 point)
    {
        Tile soil = Framing.GetTileSafely(point.X, point.Y);
        if (!soil.HasTile)
            return false;
        // Dirt and grass are intentionally the only initial whitelist: no special-biome trees.
        return soil.TileType is TileID.Dirt or TileID.Grass && !Framing.GetTileSafely(point.X, point.Y - 1).IsHalfBlock;
    }

    private bool CanQueueSaplingAt(Point16 point)
    {
        int terrainSignature = GetSaplingTerrainSignature(point);
        if (rejectedPlantSiteSignatures.TryGetValue(point, out int rejectedSignature))
        {
            if (rejectedSignature == terrainSignature)
                return false;
            rejectedPlantSiteSignatures.Remove(point);
            Log($"Rechecking planting site {point.X},{point.Y}: surrounding terrain changed.");
        }

        if (!IsPlantableSoil(point))
            return false;

        // Terraria Wiki's tree rules: ordinary saplings need suitable open ground on both
        // sides, a five-tile-wide branch column, 9+ tiles of height, and surface elevation.
        if (point.Y >= Main.worldSurface || Math.Abs(point.Y * 16f - NPC.Center.Y) > TaskReachVerticalDistance)
            return false;

        for (int x = point.X - 2; x <= point.X + 2; x++)
        {
            if (!IsPlantableSoil(new Point16(x, point.Y)))
                return false;
            for (int y = point.Y - 1; y >= point.Y - MinimumSaplingClearance; y--)
                if (Framing.GetTileSafely(x, y).HasTile)
                    return false;
        }
        return true;
    }

    private static int GetSaplingTerrainSignature(Point16 point)
    {
        unchecked
        {
            int hash = 17;
            for (int x = point.X - 2; x <= point.X + 2; x++)
            for (int y = point.Y - MinimumSaplingClearance; y <= point.Y; y++)
            {
                Tile tile = Framing.GetTileSafely(x, y);
                hash = hash * 31 + (tile.HasTile ? 1 : 0);
                hash = hash * 31 + tile.TileType;
                hash = hash * 31 + (int)tile.Slope;
                hash = hash * 31 + (tile.IsHalfBlock ? 1 : 0);
            }
            return hash;
        }
    }

    private static bool IsClearableForestWeed(Point16 point)
    {
        if (!IsPlantableSoil(point))
            return false;

        // Only vanilla decorative grass occupies an otherwise valid sapling location. Do not
        // treat all cuttable tiles as weeds: that would risk destroying player-made objects.
        Tile above = Framing.GetTileSafely(point.X, point.Y - 1);
        return above.HasTile && above.TileType is TileID.Plants or TileID.Plants2;
    }

    private IEnumerable<Point16> ForestTiles()
    {
        for (int x = forestCenter.X - WorkRadius; x <= forestCenter.X + WorkRadius; x++)
        for (int y = forestCenter.Y - WorkHeight; y <= forestCenter.Y + WorkHeight; y++)
            yield return new Point16(x, y);
    }

    private void SelectNearestJob()
    {
        int index = 0;
        float best = float.MaxValue;
        for (int i = 0; i < jobs.Count; i++)
        {
            float distance = Vector2.DistanceSquared(NPC.Center, jobs[i].Position.ToWorldCoordinates());
            if (distance < best) { best = distance; index = i; }
        }
        currentJob = jobs[index];
        jobs.RemoveAt(index);
        Log($"Selected {currentJob.Value.Type} at {currentJob.Value.Position.X},{currentJob.Value.Position.Y}; {jobs.Count} queued.");
        DebugChat(Text("Logs.Woodland.Selected", DescribeJob(currentJob), jobs.Count));
    }

    private void ExecuteJob(Job job)
    {
        Vector2 target = job.Type == JobType.Pickup && IsValidPickup(job.ItemIndex) ? Main.item[job.ItemIndex].Center : job.Position.ToWorldCoordinates();
        // Forest terrain is uneven. Requiring the robot's center to overlap a soil tile makes
        // it endlessly reverse on slopes, even though it can work from beside the target.
        if (!IsWithinWorkReach(target))
        {
            // The robot can only walk horizontally. Once it reaches the correct column, a
            // distant height is a terrain-access failure, not something it can solve by turning.
            if (Math.Abs(NPC.Center.X - target.X) <= TaskReachHorizontalDistance
                && Math.Abs(NPC.Center.Y - target.Y) > TaskReachVerticalDistance)
            {
                Log($"Discarded unreachable {DescribeJob(job)}: vertical gap is {Math.Abs(NPC.Center.Y - target.Y):0}px.");
                DebugChat(Text("Logs.Woodland.Unreachable", DescribeJob(job)));
                FinishJob(job, false);
                return;
            }

            MoveToward(target.X);
            return;
        }
        NPC.velocity.X = 0f;
        if (job.Type == JobType.Pickup)
        {
            AnimatePickup(job);
            return;
        }

        if (job.Type == JobType.ChopTree)
        {
            AnimateChop(job);
            return;
        }

        bool completed = job.Type switch
        {
            JobType.ClearWeed => ClearWeed(job.Position),
            JobType.PlantAcorn => PlantAcorn(job.Position),
            _ => false
        };
        FinishJob(job, completed);
    }

    private bool IsWithinWorkReach(Vector2 target)
    {
        return Math.Abs(NPC.Center.X - target.X) <= TaskReachHorizontalDistance
            && Math.Abs(NPC.Center.Y - target.Y) <= TaskReachVerticalDistance;
    }

    // A normal tree still uses vanilla's final break logic, but the robot visibly works at the
    // trunk first. This prevents a queued tree from vanishing the moment the robot arrives.
    private void AnimateChop(Job job)
    {
        if (!HasFreeStorage() || !TryGetTreeRoot(job.Position, out _))
        {
            FinishJob(job, false);
            return;
        }

        if (chopAnimationTimer == 0 || !chopAnimationRoot.Equals(job.Position))
        {
            chopAnimationRoot = job.Position;
            chopAnimationTimer = ChopAnimationFrames;
            NPC.direction = NPC.spriteDirection = NPC.Center.X <= job.Position.ToWorldCoordinates().X ? 1 : -1;
            Log($"Reached tree at {job.Position.X},{job.Position.Y}; beginning axe animation.");
            DebugChat(Text("Logs.Woodland.Cutting", job.Position.X, job.Position.Y));
            NPC.netUpdate = true;
        }

        NPC.velocity.X = 0f;
        // Three audible strikes, spaced like a player repeatedly swinging an axe.
        if (chopAnimationTimer is 54 or 30 or 6)
        {
            SoundEngine.PlaySound(SoundID.Item1, NPC.Center);
            for (int i = 0; i < 5; i++)
                Dust.NewDust(job.Position.ToWorldCoordinates(0, -16), 16, 24, DustID.WoodFurniture);
        }

        if (--chopAnimationTimer > 0)
            return;

        chopAnimationRoot = default;
        bool completed = ChopTree(job.Position);
        FinishJob(job, completed);
    }

    private void AnimatePickup(Job job)
    {
        if (!IsValidPickup(job.ItemIndex))
        {
            FinishJob(job, false);
            return;
        }

        if (pickupAnimationItemIndex != job.ItemIndex)
        {
            pickupAnimationItemIndex = job.ItemIndex;
            pickupAnimationTimer = PickupAnimationFrames;
            Log($"Reached pickup item #{job.ItemIndex}; beginning collection animation.");
            DebugChat(Text("Logs.Woodland.Collecting", Lang.GetItemNameValue(Main.item[job.ItemIndex].type)));
        }

        Item item = Main.item[job.ItemIndex];
        item.velocity = (NPC.Center - item.Center) * 0.18f;
        item.noGrabDelay = 0;
        if (--pickupAnimationTimer > 0)
            return;

        bool completed = Pickup(job.ItemIndex);
        if (completed)
        {
            SoundEngine.PlaySound(SoundID.Grab, NPC.Center);
            for (int i = 0; i < 8; i++)
            {
                Dust dust = Dust.NewDustPerfect(NPC.Center, DustID.TintableDustLighted,
                    Main.rand.NextVector2Circular(1.5f, 1.5f), 0, new Color(151, 215, 255), 0.8f);
                dust.noGravity = true;
            }
        }

        pickupAnimationTimer = 0;
        pickupAnimationItemIndex = -1;
        FinishJob(job, completed);
    }

    private void FinishJob(Job job, bool completed)
    {
        if (job.Type == JobType.ChopTree)
        {
            chopAnimationTimer = 0;
            chopAnimationRoot = default;
        }
        Log(completed ? $"Completed {job.Type} at {job.Position.X},{job.Position.Y}." : $"Discarded changed {job.Type} at {job.Position.X},{job.Position.Y}.");
        DebugChat(completed ? Text("Logs.Woodland.Completed", DescribeJob(job)) : Text("Logs.Woodland.Discarded", DescribeJob(job)));
        currentJob = null;
        NPC.netUpdate = true;
    }

    private bool ChopTree(Point16 root)
    {
        if (!HasFreeStorage() || !TryGetTreeRoot(root, out int height))
            return false;
        for (int i = 0; i < 10; i++)
            Dust.NewDust(root.ToWorldCoordinates(), 16, 16, DustID.WoodFurniture);
        SoundEngine.PlaySound(SoundID.Dig, NPC.Center);
        // Break the lower trunk tile through vanilla tile logic. Vanilla propagates a normal tree
        // break and spawns its usual wood/acorn drops, which then enter the pickup queue.
        WorldGen.KillTile(root.X, root.Y - 1);
        NetMessage.SendTileSquare(-1, root.X, root.Y - 1, Math.Min(height + 2, WorkHeight));
        bool felled = !Framing.GetTileSafely(root.X, root.Y - 1).HasTile;
        if (felled)
        {
            // Tree drops launch upward before falling. Do not make a walking robot chase them
            // in midair; the next normal five-second scan collects them once they settle.
            Log($"Tree fell at {root.X},{root.Y}; waiting for its drops to settle before pickup.");
        }
        return felled;
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (chopAnimationTimer <= 0)
            return true;

        // Overlay a vanilla axe on the probe sprite for each swing; no custom sprite sheet is
        // needed while still making the work legible at the exact tree being cut.
        float progress = 1f - chopAnimationTimer / (float)ChopAnimationFrames;
        float swing = (float)Math.Sin(progress * MathHelper.Pi * 6f);
        float rotation = NPC.direction * (0.35f + swing * 1.15f);
        Texture2D axe = TextureAssets.Item[ItemID.CopperAxe].Value;
        Vector2 position = NPC.Center - screenPos + new Vector2(NPC.direction * 10f, -4f);
        Vector2 origin = new(axe.Width * 0.2f, axe.Height * 0.8f);
        SpriteEffects effects = NPC.direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        spriteBatch.Draw(axe, position, null, drawColor, rotation, origin, 0.8f, effects, 0f);
        return true;
    }

    private bool PlantAcorn(Point16 point)
    {
        if (!HasAcorn())
        {
            Log($"Could not plant at {point.X},{point.Y}: no acorns in storage.");
            return false;
        }
        if (!CanQueueSaplingAt(point))
        {
            Log($"Could not plant at {point.X},{point.Y}: location no longer meets sapling placement rules.");
            return false;
        }

        if (!PrepareGrassForSapling(point))
        {
            Log($"Could not prepare grass for planting at {point.X},{point.Y}.");
            return false;
        }

        WorldGen.PlaceTile(point.X, point.Y - 1, TileID.Saplings, mute: true);
        Tile planted = Framing.GetTileSafely(point.X, point.Y - 1);
        if (!planted.HasTile || planted.TileType != TileID.Saplings)
        {
            rejectedPlantSiteSignatures[point] = GetSaplingTerrainSignature(point);
            Log($"Plant placement failed at {point.X},{point.Y - 1}: tile={planted.TileType}, hasTile={planted.HasTile}.");
            return false;
        }
        RemoveOne(ItemID.Acorn);
        SoundEngine.PlaySound(SoundID.Grass, NPC.Center);
        NetMessage.SendTileSquare(-1, point.X, point.Y - 1, 1);
        Log($"Planted an acorn at {point.X},{point.Y - 1}; remaining acorns={CountItem(ItemID.Acorn)}.");
        DebugChat(Text("Logs.Woodland.Planted", point.X, point.Y - 1));
        return true;
    }

    private bool PrepareGrassForSapling(Point16 point)
    {
        // Ordinary acorns use Terraria's grass-based planting rule.  A player may level a
        // forest into bare dirt, so restore the five-tile grass foundation before planting
        // instead of trying to force a sapling directly into an invalid dirt tile.
        for (int x = point.X - 2; x <= point.X + 2; x++)
        {
            Tile soil = Framing.GetTileSafely(x, point.Y);
            if (!soil.HasTile || soil.TileType is not (TileID.Dirt or TileID.Grass))
                return false;
            if (soil.TileType == TileID.Dirt)
                WorldGen.SpreadGrass(x, point.Y, TileID.Dirt, TileID.Grass, repeat: false);
        }

        NetMessage.SendTileSquare(-1, point.X, point.Y, 5);
        return Framing.GetTileSafely(point.X, point.Y).TileType == TileID.Grass;
    }

    private bool ClearWeed(Point16 point)
    {
        if (!IsClearableForestWeed(point))
            return false;

        int plantY = point.Y - 1;
        WorldGen.KillTile(point.X, plantY, noItem: true);
        NetMessage.SendTileSquare(-1, point.X, plantY, 1);
        SoundEngine.PlaySound(SoundID.Grass, NPC.Center);
        for (int i = 0; i < 4; i++)
            Dust.NewDust(point.ToWorldCoordinates(0, -16), 16, 16, DustID.Grass);

        Log($"Cleared decorative grass at {point.X},{plantY}.");
        if (HasAcorn() && CanQueueSaplingAt(point) && !HasJob(JobType.PlantAcorn, point))
        {
            jobs.Add(new Job(JobType.PlantAcorn, point));
            Log($"Queued acorn planting after grass cleanup at {point.X},{point.Y}.");
        }
        return true;
    }

    private bool Pickup(int index)
    {
        if (!IsValidPickup(index) || !CanStore(Main.item[index]))
            return false;
        Item item = Main.item[index];
        int stack = item.stack;
        string name = Lang.GetItemNameValue(item.type);
        Store(item);
        item.TurnToAir();
        item.active = false;
        Log($"Picked up {stack}x {name}.");
        DebugChat(Text("Logs.Woodland.PickedUp", stack, name));
        return true;
    }

    private static bool IsForestItem(Item item) => item.type is ItemID.Wood or ItemID.Acorn;
    private bool IsValidPickup(int index) => index >= 0 && index < Main.maxItems && Main.item[index].active && !Main.item[index].IsAir && IsForestItem(Main.item[index]);
    private bool InForest(Point point) => point.X >= forestCenter.X - WorkRadius && point.X <= forestCenter.X + WorkRadius && point.Y >= forestCenter.Y - WorkHeight && point.Y <= forestCenter.Y + WorkHeight;
    private bool HasJob(JobType type, Point16 position) => (currentJob is Job active && active.Type == type && active.Position.Equals(position)) || jobs.Any(job => job.Type == type && job.Position.Equals(position));
    private bool HasPickup(int index) => (currentJob is Job active && active.Type == JobType.Pickup && active.ItemIndex == index) || jobs.Any(job => job.Type == JobType.Pickup && job.ItemIndex == index);
    private bool HasAcorn() => CountItem(ItemID.Acorn) > 0;
    private int CountItem(int type) => inventory.Where(item => !item.IsAir && item.type == type).Sum(item => item.stack);

    private bool CanStore(Item item)
    {
        int remaining = item.stack;
        foreach (Item slot in inventory)
            if (!slot.IsAir && slot.type == item.type)
                remaining -= Math.Max(0, slot.maxStack - slot.stack);
        remaining -= inventory.Count(slot => slot.IsAir) * item.maxStack;
        return remaining <= 0;
    }

    private bool HasFreeStorage() => inventory.Any(slot => slot.IsAir || slot.stack < slot.maxStack);

    private void Store(Item item)
    {
        for (int i = 0; i < inventory.Length && item.stack > 0; i++)
        {
            Item slot = inventory[i];
            if (slot.IsAir || slot.type != item.type || slot.stack >= slot.maxStack) continue;
            int moved = Math.Min(item.stack, slot.maxStack - slot.stack);
            slot.stack += moved; item.stack -= moved;
        }
        for (int i = 0; i < inventory.Length && item.stack > 0; i++)
            if (inventory[i].IsAir) { inventory[i] = item.Clone(); inventory[i].stack = item.stack; item.stack = 0; }
    }

    private void RemoveOne(int type)
    {
        Item? item = inventory.FirstOrDefault(slot => !slot.IsAir && slot.type == type && slot.stack > 0);
        if (item is null) return;
        if (--item.stack == 0) item.TurnToAir();
    }

    private void IdlePatrol()
    {
        if (idleResting)
        {
            NPC.velocity.X = 0f;
            if (--idleBehaviorTimer <= 0)
                ChooseIdleWalk();
            return;
        }

        bool reachedTarget = patrolDirection < 0 ? NPC.Center.X <= idleTargetX : NPC.Center.X >= idleTargetX;
        if (reachedTarget || --idleBehaviorTimer <= 0)
        {
            idleResting = true;
            idleBehaviorTimer = Main.rand.Next(IdleRestMinimum, IdleRestMaximum + 1);
            NPC.velocity.X = 0f;
            Log($"Patrol reached a rest point; pausing for {idleBehaviorTimer / 60f:0.0}s.");
            DebugChat(Text("Logs.Woodland.Resting", idleBehaviorTimer / 60f));
            NPC.netUpdate = true;
            return;
        }
        MoveToward(idleTargetX);
    }

    private void ChooseIdleWalk()
    {
        float left = (forestCenter.X - WorkRadius) * 16f;
        float right = (forestCenter.X + WorkRadius) * 16f;
        patrolDirection = Main.rand.NextBool() ? 1 : -1;
        float maximumDistance = Main.rand.Next(4, WorkRadius + 1) * 16f;
        idleTargetX = MathHelper.Clamp(NPC.Center.X + patrolDirection * maximumDistance, left, right);
        if (Math.Abs(idleTargetX - NPC.Center.X) < 8f)
            idleTargetX = MathHelper.Clamp(NPC.Center.X - patrolDirection * maximumDistance, left, right);
        patrolDirection = NPC.Center.X <= idleTargetX ? 1 : -1;
        idleResting = false;
        idleBehaviorTimer = Main.rand.Next(IdleWalkMinimum, IdleWalkMaximum + 1);
        Log($"Patrol heading to {idleTargetX / 16f:0.0}; walking for up to {idleBehaviorTimer / 60f:0.0}s.");
        DebugChat(Text("Logs.Woodland.Heading", Language.GetTextValue(patrolDirection < 0 ? "Mods.VeejasGardenSentinel.Dialogue.Left" : "Mods.VeejasGardenSentinel.Dialogue.Right"), idleBehaviorTimer / 60f));
        NPC.netUpdate = true;
    }

    private void MoveToward(float targetX)
    {
        float horizontalDistance = targetX - NPC.Center.X;
        if (Math.Abs(horizontalDistance) <= TaskReachHorizontalDistance)
        {
            NPC.velocity.X = 0f;
            stuckTimer = 0;
            noProgressTimer = 0;
            lastProgressPosition = NPC.Center;
            return;
        }

        int desiredDirection = horizontalDistance > 0f ? 1 : -1;
        NPC.direction = desiredDirection;
        NPC.spriteDirection = desiredDirection;
        NPC.velocity.X = desiredDirection * 1.25f;

        if (++movementLogTimer >= 60)
        {
            movementLogTimer = 0;
            string job = currentJob is Job active ? DescribeJob(active) : "patrol";
            Log($"Moving {job}: x gap={horizontalDistance:0}px, position={NPC.Center.ToTileCoordinates().X},{NPC.Center.ToTileCoordinates().Y}, collision={NPC.collideX}.");
        }

        if (NPC.collideX && NPC.velocity.Y == 0f)
        {
            NPC.velocity.Y = -5f;
            stuckTimer++;
        }
        else
        {
            stuckTimer = 0;
        }

        // Collision flags alone do not catch slopes and one-tile ledges. Measure real progress
        // toward the target so the worker retreats rather than vibrating indefinitely.
        if (Vector2.DistanceSquared(NPC.Center, lastProgressPosition) >= 16f)
        {
            lastProgressPosition = NPC.Center;
            noProgressTimer = 0;
        }
        else
        {
            noProgressTimer++;
        }

        if (stuckTimer >= 45 || noProgressTimer >= 90)
        {
            NPC.Center = forestCenter.ToWorldCoordinates();
            NPC.velocity = Vector2.Zero;
            stuckTimer = 0;
            noProgressTimer = 0;
            movementLogTimer = 0;
            lastProgressPosition = NPC.Center;
            if (currentJob is Job job)
            {
                currentJob = null;
                Log($"Could not clear an obstacle while approaching {DescribeJob(job)}; returned to forest center and discarded the changed job.");
                DebugChat(Text("Logs.Woodland.Obstacle", DescribeJob(job)));
            }
            else
            {
                Log("Could not clear an obstacle while patrolling; returned to forest center.");
                DebugChat(Text("Logs.Woodland.PatrolObstacle"));
            }
            ChooseIdleWalk();
        }
    }

    public override bool CanChat() => true;
    public override string GetChat() => GetStatusText();
    public override void SetChatButtons(ref string button, ref string button2)
    {
        button = Language.GetTextValue("Mods.VeejasGardenSentinel.UI.Storage");
        button2 = Language.GetTextValue("Mods.VeejasGardenSentinel.UI.Recall");
    }

    public override void OnChatButtonClicked(bool firstButton, ref string shop)
    {
        if (firstButton && Main.netMode == NetmodeID.SinglePlayer)
            ModContent.GetInstance<Common.UI.GardenSentinelStorageSystem>().Open(NPC.whoAmI);
        else if (!firstButton && Main.netMode != NetmodeID.MultiplayerClient)
            PackUp(Main.LocalPlayer.GetSource_GiftOrReward());
    }

    public string GetStatusText()
    {
        Point position = NPC.Center.ToTileCoordinates();
        string mode = currentJob is Job job ? job.Type.ToString() : "patrolling";
        return Language.GetTextValue("Mods.VeejasGardenSentinel.Dialogue.WoodlandStatus", CustomDisplayName, forestCenter.X, forestCenter.Y, position.X, position.Y, mode, jobs.Count, CountItem(ItemID.Acorn));
    }

    public void PackUp(IEntitySource source)
    {
        if (!NPC.active || Main.netMode == NetmodeID.MultiplayerClient) return;
        int index = Item.NewItem(source, NPC.Hitbox, ModContent.ItemType<WoodlandSentinelRemote>());
        if (index >= 0 && Main.item[index].ModItem is WoodlandSentinelRemote packed) packed.StoreRobot(this);
        NPC.active = false;
        NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
    }

    private void Log(string message)
    {
        if (ModContent.GetInstance<GardenSentinelClientConfig>().EnableDebugLogging)
            Mod.Logger.Info($"[{CustomDisplayName} #{NPC.whoAmI}] {message}");
    }

    private void DebugChat(string message)
    {
        if (Main.netMode != NetmodeID.Server && ModContent.GetInstance<GardenSentinelClientConfig>().EnableDebugLogging)
            Main.NewText($"[{CustomDisplayName} #{NPC.whoAmI}] {message}", Color.LightSkyBlue);
    }

    private static string DescribeJob(Job? job)
    {
        if (job is not Job value)
            return Text("Logs.Woodland.Job.None");
        string key = value.Type switch
        {
            JobType.ChopTree => "Logs.Woodland.Job.ChopTree",
            JobType.ClearWeed => "Logs.Woodland.Job.ClearWeed",
            JobType.PlantAcorn => "Logs.Woodland.Job.PlantAcorn",
            JobType.Pickup => "Logs.Woodland.Job.Pickup",
            _ => "Logs.Woodland.Job.None"
        };
        return value.Type == JobType.Pickup
            ? Text(key, value.ItemIndex, value.Position.X, value.Position.Y)
            : Text(key, value.Position.X, value.Position.Y);
    }

    private static string Text(string key, params object[] args) => Language.GetTextValue($"Mods.VeejasGardenSentinel.{key}", args);

    public override void SaveData(TagCompound tag)
    {
        tag["forestCenter"] = forestCenter;
        tag["inventory"] = inventory.Select(ItemIO.Save).ToList();
        tag["customName"] = customName;
    }

    public override void LoadData(TagCompound tag)
    {
        forestCenter = tag.Get<Point16>("forestCenter");
        customName = tag.ContainsKey("customName") ? tag.GetString("customName") : string.Empty;
        IList<TagCompound> saved = tag.GetList<TagCompound>("inventory");
        for (int i = 0; i < inventory.Length && i < saved.Count; i++) inventory[i] = ItemIO.Load(saved[i]);
    }
}
