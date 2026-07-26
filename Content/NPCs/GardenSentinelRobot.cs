using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria.Audio;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejasGardenSentinel.Common.Configs;
using VeejasGardenSentinel.Content.Items;

namespace VeejasGardenSentinel.Content.NPCs;

public sealed class GardenSentinelRobot : ModNPC, IStorageRobot
{
    private const int WorkRadius = 20;
    private const int WorkHeight = 10;
    private const int InventorySlots = 40;
    private const int IdleScanInterval = 300;
    private const int IdleWalkMinimum = 45;
    private const int IdleWalkMaximum = 210;
    private const int IdleRestMinimum = 180;
    private const int IdleRestMaximum = 1200;
    private const float TaskReachDistance = 24f;
    private const int PickupAnimationFrames = 20;

    private enum JobType : byte { Harvest, ClearWeed, Plant, Pickup }

    private readonly record struct FarmJob(JobType Type, Point16 Position, int ItemIndex = -1);

    // These are the vanilla TileID.Plants herb styles, explicitly paired with their seed items.
    // Keeping this table avoids accidental dependence on the ItemID declaration order.
    private static readonly HerbDefinition[] Herbs =
    {
        new(ItemID.DaybloomSeeds, 0),
        new(ItemID.MoonglowSeeds, 1),
        new(ItemID.BlinkrootSeeds, 2),
        new(ItemID.DeathweedSeeds, 3),
        new(ItemID.WaterleafSeeds, 4),
        new(ItemID.FireblossomSeeds, 5),
        new(ItemID.ShiverthornSeeds, 6)
    };

    private readonly record struct HerbDefinition(int SeedType, int PlantStyle);

    private readonly Item[] inventory = Enumerable.Range(0, InventorySlots).Select(_ => new Item()).ToArray();
    private readonly List<FarmJob> jobs = new();
    private Point16 farmCenter;
    private int idleScanTimer;
    private int idleBehaviorTimer = IdleWalkMinimum;
    private float idleTargetX;
    private int stuckTimer;
    private int patrolDirection = 1;
    private bool enabled = true;
    private bool idleResting;
    private FarmJob? currentJob;
    private int pickupAnimationTimer;
    private int pickupAnimationItemIndex = -1;
    private string customName = string.Empty;

    public override string Texture => $"Terraria/Images/NPC_{NPCID.Probe}";

    public override void SetDefaults()
    {
        NPC.width = 28;
        NPC.height = 30;
        NPC.aiStyle = -1;
        NPC.damage = 0;
        NPC.defense = 12;
        NPC.lifeMax = 250;
        NPC.knockBackResist = 0.4f;
        NPC.friendly = true;
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.NPCDeath14;
        // The robot has a dialogue UI but is not a resident town NPC.
        NPCID.Sets.NoTownNPCHappiness[Type] = true;
    }

    public override void OnSpawn(IEntitySource source)
    {
        farmCenter = NPC.Center.ToTileCoordinates16();
        patrolDirection = NPC.direction == 0 ? 1 : NPC.direction;
        if (Main.netMode != NetmodeID.MultiplayerClient)
            ChooseIdleWalk();
        Log($"Deployed at {farmCenter.X},{farmCenter.Y}. Work area is +/- {WorkRadius} x {WorkHeight} tiles.");
    }

    public override bool NeedSaving() => true;

    public string CustomDisplayName => string.IsNullOrWhiteSpace(customName) ? NPC.TypeName : customName;
    public string CustomName => customName;
    public Item[] InventoryItems => inventory;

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

    public bool AutomationEnabled => enabled;
    public void RestoreFromPackedItem(string name, Item[] packedInventory, bool packedEnabled = true)
    {
        customName = name;
        enabled = packedEnabled;
        for (int i = 0; i < inventory.Length && i < packedInventory.Length; i++)
            inventory[i] = packedInventory[i].Clone();
        NPC.netUpdate = true;
    }

    public override void AI()
    {
        NPC.timeLeft = 750;
        // Keep the robot still while its dialogue or storage is open so players can interact reliably.
        if (Main.netMode != NetmodeID.Server && (Main.LocalPlayer.talkNPC == NPC.whoAmI
            || Common.UI.GardenSentinelStorageSystem.IsOpenFor(NPC.whoAmI)))
        {
            NPC.velocity.X = 0f;
            return;
        }

        if (!enabled || Main.netMode == NetmodeID.MultiplayerClient)
            return;

        // Keep all mutable world work inside this boundary: a bad tile/item state pauses this robot, not the game.
        try
        {
            RunServerAI();
        }
        catch (Exception exception)
        {
            enabled = false;
            NPC.velocity = Vector2.Zero;
            NPC.netUpdate = true;
            Mod.Logger.Error($"[Garden Sentinel #{NPC.whoAmI}] Paused after an unexpected automation error.", exception);
        }
    }

    private void RunServerAI()
    {
        if (currentJob is null && jobs.Count == 0 && ++idleScanTimer >= IdleScanInterval)
        {
            idleScanTimer = 0;
            DiscoverJobs();
        }

        if (currentJob is null && jobs.Count > 0)
            ChooseNearestJob();

        if (currentJob is FarmJob job)
        {
            ExecuteJob(job);
            return;
        }

        IdlePatrol();
    }

    private void DiscoverJobs()
    {
        LogFarmSnapshot();
        int added = 0;
        foreach (Point16 point in FarmTiles())
        {
            Tile tile = Framing.GetTileSafely(point.X, point.Y);
            if (IsPlanterBase(tile))
                LogPlanterDecision(point);

            if (IsSupportedMatureHerb(tile) && !HasQueuedJob(JobType.Harvest, point))
            {
                jobs.Add(new FarmJob(JobType.Harvest, point));
                added++;
                Log($"Found harvestable herb at {point.X},{point.Y}: {DescribeHerb(tile)}.");
                continue;
            }

            if (IsUnwantedPlanterPlant(point) && !HasQueuedJob(JobType.ClearWeed, point))
            {
                jobs.Add(new FarmJob(JobType.ClearWeed, point));
                added++;
                Log($"Found unwanted planter growth at {point.X},{point.Y}: {DescribeHerb(Framing.GetTileSafely(point.X, point.Y - 1))}; queued a cleanup job.");
                continue;
            }

            if (IsEmptyPlanter(point) && HasAnySeed() && !HasQueuedJob(JobType.Plant, point))
            {
                jobs.Add(new FarmJob(JobType.Plant, point));
                added++;
                Log($"Found empty planter at {point.X},{point.Y}; queued a planting job.");
            }
        }

        for (int itemIndex = 0; itemIndex < Main.maxItems; itemIndex++)
        {
            Item item = Main.item[itemIndex];
            if (!item.active || item.IsAir || !IsCollectibleFarmItem(item) || !IsWithinFarm(item.Center.ToTileCoordinates()) || HasQueuedPickup(itemIndex))
                continue;

            jobs.Add(new FarmJob(JobType.Pickup, item.Center.ToTileCoordinates16(), itemIndex));
            added++;
            Log($"Found pickup item #{itemIndex} at {item.Center.ToTileCoordinates().X},{item.Center.ToTileCoordinates().Y}: {item.stack}x {Lang.GetItemNameValue(item.type)}.");
        }

        if (added > 0)
        {
            idleResting = false;
            Log($"Scan found {added} job(s); queue now contains {jobs.Count}.");
            DebugChat(Text("Logs.Garden.ScanFound", added, jobs.Count));
            NPC.netUpdate = true;
        }
        else
        {
            Log("Scan found no new jobs.");
            DebugChat(Text("Logs.Garden.ScanIdle"));
        }
    }

    private void LogFarmSnapshot()
    {
        int planters = 0;
        Log($"Scan started. Center={farmCenter.X},{farmCenter.Y}; range=+/-{WorkRadius}x{WorkHeight}; active={DescribeJob(currentJob)}; queued={jobs.Count}; seeds={SeedCount()}. ");

        foreach (Point16 anchor in FarmTiles())
        {
            Tile soil = Framing.GetTileSafely(anchor.X, anchor.Y);
            if (!soil.HasTile || (soil.TileType != TileID.ClayPot && soil.TileType != TileID.PlanterBox))
                continue;

            planters++;
            Tile plant = Framing.GetTileSafely(anchor.X, anchor.Y - 1);
            Log($"Planter {planters}: {DescribePlanter(anchor, soil, plant)}");
        }

        Log($"Scan inspected {planters} planter(s).");
    }

    private static string DescribePlanter(Point16 anchor, Tile soil, Tile plant)
    {
        string planterType = soil.TileType == TileID.ClayPot ? "ClayPot" : "PlanterBox";
        if (!plant.HasTile)
            return $"at {anchor.X},{anchor.Y}; base={planterType}; above=empty";

        if (Main.tileAlch[plant.TileType])
            return $"at {anchor.X},{anchor.Y}; base={planterType}; above={DescribeHerb(plant)}";

        return $"at {anchor.X},{anchor.Y}; base={planterType}; above=tile {plant.TileType}, frame={plant.TileFrameX},{plant.TileFrameY}";
    }

    private void LogPlanterDecision(Point16 anchor)
    {
        Tile plant = Framing.GetTileSafely(anchor.X, anchor.Y - 1);
        string decision;
        if (!plant.HasTile)
        {
            decision = HasAnySeed() ? "Plant (empty planter; seed available)" : "Wait (empty planter; no supported seed)";
        }
        else if (plant.TileType is TileID.Plants or TileID.Plants2)
        {
            decision = plant.TileType == TileID.Plants2
                ? "ClearWeed (vanilla decorative plant type 2)"
                : "ClearWeed (vanilla decorative plant)";
        }
        else if (Main.tileAlch[plant.TileType])
        {
            int style = plant.TileFrameX / 18;
            bool supported = Herbs.Any(herb => herb.PlantStyle == style);
            decision = !supported ? "ClearWeed (unsupported alchemy plant)"
                : WorldGen.IsHarvestableHerbWithSeed(plant.TileType, style) ? "Harvest (supported mature herb)"
                : "Preserve (supported growing herb)";
        }
        else
        {
            decision = "Ignore (non-plant obstruction; never destroy automatically)";
        }

        Log($"Planter decision at {anchor.X},{anchor.Y}: {decision}; {DescribePlanter(anchor, Framing.GetTileSafely(anchor.X, anchor.Y), plant)}");
    }

    private static string DescribeHerb(Tile tile)
    {
        int style = tile.TileFrameX / 18;
        bool knownHerb = Herbs.Any(candidate => candidate.PlantStyle == style);
        string seed = knownHerb ? Lang.GetItemNameValue(Herbs.First(candidate => candidate.PlantStyle == style).SeedType) : "unknown herb style";
        bool mature = knownHerb && WorldGen.IsHarvestableHerbWithSeed(tile.TileType, style);
        return $"tile={tile.TileType}, style={style}, seed={seed}, mature={mature}, frame={tile.TileFrameX},{tile.TileFrameY}";
    }

    private int SeedCount() => inventory.Where(item => !item.IsAir && Herbs.Any(herb => herb.SeedType == item.type)).Sum(item => item.stack);

    private bool HasQueuedJob(JobType type, Point16 position) => jobs.Any(job => job.Type == type && job.Position.Equals(position));

    private bool HasQueuedPickup(int itemIndex) => (currentJob is FarmJob active && active.Type == JobType.Pickup && active.ItemIndex == itemIndex)
        || jobs.Any(job => job.Type == JobType.Pickup && job.ItemIndex == itemIndex);

    private bool IsWithinFarm(Point position) => position.X >= farmCenter.X - WorkRadius && position.X <= farmCenter.X + WorkRadius
        && position.Y >= farmCenter.Y - WorkHeight && position.Y <= farmCenter.Y + WorkHeight;

    private static string DescribeJob(FarmJob? job)
    {
        return job is FarmJob value
            ? value.Type == JobType.Pickup ? $"Pickup#{value.ItemIndex}@{value.Position.X},{value.Position.Y}" : $"{value.Type}@{value.Position.X},{value.Position.Y}"
            : "none";
    }

    private void ChooseNearestJob()
    {
        // A potion farm is normally a level platform, so nearest-target routing is predictable and inexpensive.
        int index = 0;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < jobs.Count; i++)
        {
            float distance = Vector2.DistanceSquared(NPC.Center, jobs[i].Position.ToWorldCoordinates());
            if (distance < bestDistance)
            {
                bestDistance = distance;
                index = i;
            }
        }

        currentJob = jobs[index];
        jobs.RemoveAt(index);
        Log($"Selected {currentJob.Value.Type} job at {currentJob.Value.Position.X},{currentJob.Value.Position.Y}; {jobs.Count} queued.");
        DebugChat(Text("Logs.Garden.Selected", DescribeJob(currentJob), jobs.Count));
    }

    private void ExecuteJob(FarmJob job)
    {
        Vector2 target = job.Type == JobType.Pickup && IsValidPickupIndex(job.ItemIndex)
            ? Main.item[job.ItemIndex].Center
            : job.Position.ToWorldCoordinates();
        if (Vector2.DistanceSquared(NPC.Center, target) > TaskReachDistance * TaskReachDistance)
        {
            MoveToward(target.X);
            return;
        }

        NPC.velocity.X = 0f;
        if (job.Type == JobType.Pickup)
        {
            AnimatePickup(job);
            return;
        }

        bool completed = job.Type switch
        {
            JobType.Harvest => TryHarvest(job.Position),
            JobType.ClearWeed => TryClearWeed(job.Position),
            JobType.Plant => TryPlant(job.Position),
            _ => false
        };

        // A target can be altered by the player, growth, or another mod while waiting in the queue.
        // Either result consumes the job, preventing duplicate execution and an infinite retry loop.
        Log(completed
            ? $"Completed {job.Type} job at {job.Position.X},{job.Position.Y}."
            : $"Discarded invalid {job.Type} job at {job.Position.X},{job.Position.Y}.");
        DebugChat(completed
            ? Text("Logs.Garden.Completed", DescribeJob(job))
            : Text("Logs.Garden.Discarded", DescribeJob(job)));
        currentJob = null;
        NPC.netUpdate = true;
    }

    private void AnimatePickup(FarmJob job)
    {
        if (!IsValidPickupIndex(job.ItemIndex))
        {
            FinishJob(job, false);
            return;
        }

        if (pickupAnimationItemIndex != job.ItemIndex)
        {
            pickupAnimationItemIndex = job.ItemIndex;
            pickupAnimationTimer = PickupAnimationFrames;
            Log($"Reached pickup item #{job.ItemIndex}; beginning collection animation.");
        }

        Item item = Main.item[job.ItemIndex];
        Vector2 toRobot = NPC.Center - item.Center;
        item.velocity = toRobot * 0.18f;
        item.noGrabDelay = 0;

        if (--pickupAnimationTimer > 0)
            return;

        bool completed = TryPickup(job.ItemIndex);
        if (completed)
        {
            SoundEngine.PlaySound(SoundID.Grab, NPC.Center);
            for (int i = 0; i < 8; i++)
            {
                Dust dust = Dust.NewDustPerfect(NPC.Center, DustID.TintableDustLighted, Main.rand.NextVector2Circular(1.5f, 1.5f), 0, new Color(151, 215, 255), 0.8f);
                dust.noGravity = true;
            }
        }

        pickupAnimationTimer = 0;
        pickupAnimationItemIndex = -1;
        FinishJob(job, completed);
    }

    private void FinishJob(FarmJob job, bool completed)
    {
        // A target can be altered by the player, growth, or another mod while waiting in the queue.
        // Either result consumes the job, preventing duplicate execution and an infinite retry loop.
        Log(completed
            ? $"Completed {job.Type} job at {job.Position.X},{job.Position.Y}."
            : $"Discarded invalid {job.Type} job at {job.Position.X},{job.Position.Y}.");
        DebugChat(completed
            ? Text("Logs.Garden.Completed", DescribeJob(job))
            : Text("Logs.Garden.Discarded", DescribeJob(job)));
        currentJob = null;
        NPC.netUpdate = true;
    }

    private bool TryHarvest(Point16 point)
    {
        if (!IsSupportedMatureHerb(Framing.GetTileSafely(point.X, point.Y)))
            return false;

        WorldGen.KillTile(point.X, point.Y);
        NetMessage.SendTileSquare(-1, point.X, point.Y, 1);
        return true;
    }

    private bool TryClearWeed(Point16 anchor)
    {
        if (!IsUnwantedPlanterPlant(anchor))
            return false;

        int plantY = anchor.Y - 1;
        // Decorative growth in a managed planter is discarded rather than dropped as clutter.
        WorldGen.KillTile(anchor.X, plantY, noItem: true);
        NetMessage.SendTileSquare(-1, anchor.X, plantY, 1);
        Log($"Cleared unwanted planter growth at {anchor.X},{plantY}: tile {Framing.GetTileSafely(anchor.X, plantY).TileType}.");
        if (HasAnySeed() && !HasQueuedJob(JobType.Plant, anchor))
        {
            jobs.Add(new FarmJob(JobType.Plant, anchor));
            Log($"Queued a follow-up planting job at {anchor.X},{anchor.Y} after cleanup.");
        }
        return true;
    }

    private bool TryPlant(Point16 anchor)
    {
        if (!IsEmptyPlanter(anchor))
        {
            // The target may have changed while the robot was walking.  Never overwrite what
            // the player planted; clean only verified wild growth, then revisit it as a plant job.
            if (IsUnwantedPlanterPlant(anchor) && !HasQueuedJob(JobType.ClearWeed, anchor))
            {
                jobs.Add(new FarmJob(JobType.ClearWeed, anchor));
                Log($"Plant target {anchor.X},{anchor.Y} grew unwanted foliage before arrival; requeued as cleanup.");
            }
            else
            {
                Log($"Skipped planting at {anchor.X},{anchor.Y}; the planter changed before arrival.");
            }
            return false;
        }

        HerbDefinition? herb = FirstAvailableHerb();
        if (herb is null)
            return false;

        int plantY = anchor.Y - 1;
        // PlaceAlch is vanilla's dedicated herb API. PlaceTile(TileID.Plants) instead chooses
        // a random decorative plant style, which is why the previous implementation made weeds.
        WorldGen.PlaceAlch(anchor.X, plantY, herb.Value.PlantStyle);
        Tile planted = Framing.GetTileSafely(anchor.X, plantY);
        int actualStyle = planted.TileFrameX / 18;
        if (!planted.HasTile || !Main.tileAlch[planted.TileType] || actualStyle != herb.Value.PlantStyle)
        {
            // Never consume a seed if the tile API created a different plant than requested.
            if (planted.HasTile && Main.tileAlch[planted.TileType])
                WorldGen.KillTile(anchor.X, plantY, noItem: true);
            Mod.Logger.Error($"[Garden Sentinel #{NPC.whoAmI}] Rejected invalid herb placement at {anchor.X},{plantY}. Requested seed {herb.Value.SeedType}, style {herb.Value.PlantStyle}; got tile {planted.TileType}, style {actualStyle}.");
            return false;
        }

        RemoveOneSeed(herb.Value.SeedType);
        NetMessage.SendTileSquare(-1, anchor.X, plantY, 1);
        Log($"Planted {Lang.GetItemNameValue(herb.Value.SeedType)} at {anchor.X},{plantY} (tile {planted.TileType}, herb style {herb.Value.PlantStyle}); seed stock is now {SeedCount()}.");
        return true;
    }

    private bool TryPickup(int itemIndex)
    {
        if (!IsValidPickupIndex(itemIndex))
            return false;

        Item item = Main.item[itemIndex];
        int itemType = item.type;
        int stackBefore = item.stack;
        Store(item);
        if (item.stack > 0)
        {
            Log($"Could only store part of item #{itemIndex}; robot storage is full for {Lang.GetItemNameValue(itemType)}.");
            return false;
        }

        item.TurnToAir();
        item.active = false;
        Log($"Picked up {stackBefore}x {Lang.GetItemNameValue(itemType)} from item #{itemIndex}.");
        DebugChat(Text("Logs.Garden.PickedUp", stackBefore, Lang.GetItemNameValue(itemType)));
        return true;
    }

    private static bool IsValidPickupIndex(int itemIndex)
    {
        return itemIndex >= 0 && itemIndex < Main.maxItems && Main.item[itemIndex].active && !Main.item[itemIndex].IsAir
            && IsCollectibleFarmItem(Main.item[itemIndex]);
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
            NPC.netUpdate = true;
            return;
        }

        MoveToward(idleTargetX);
    }

    private void ChooseIdleWalk()
    {
        float left = (farmCenter.X - WorkRadius) * 16f;
        float right = (farmCenter.X + WorkRadius) * 16f;
        patrolDirection = Main.rand.NextBool() ? 1 : -1;
        float maximumDistance = Main.rand.Next(4, WorkRadius + 1) * 16f;
        idleTargetX = MathHelper.Clamp(NPC.Center.X + patrolDirection * maximumDistance, left, right);
        // If the selected side is already at the boundary, walk toward a random point on the other side instead.
        if (Math.Abs(idleTargetX - NPC.Center.X) < 8f)
            idleTargetX = MathHelper.Clamp(NPC.Center.X - patrolDirection * maximumDistance, left, right);
        patrolDirection = NPC.Center.X <= idleTargetX ? 1 : -1;
        idleResting = false;
        idleBehaviorTimer = Main.rand.Next(IdleWalkMinimum, IdleWalkMaximum + 1);
        NPC.netUpdate = true;
    }

    private void MoveToward(float targetX)
    {
        int desiredDirection = NPC.Center.X < targetX ? 1 : -1;
        NPC.direction = desiredDirection;
        NPC.spriteDirection = desiredDirection;
        NPC.velocity.X = desiredDirection * 1.25f;

        if (NPC.collideX && NPC.velocity.Y == 0f)
        {
            NPC.velocity.Y = -5f;
            stuckTimer++;
        }
        else
        {
            stuckTimer = 0;
        }

        if (stuckTimer >= 45)
        {
            NPC.Center = farmCenter.ToWorldCoordinates();
            NPC.velocity = Vector2.Zero;
            stuckTimer = 0;
            currentJob = null;
            Log("Could not clear an obstacle; returned to the farm center and cleared the active job.");
        }
    }

    private bool IsEmptyPlanter(Point16 anchor)
    {
        Tile soil = Framing.GetTileSafely(anchor.X, anchor.Y);
        return IsPlanterBase(soil)
            && !Framing.GetTileSafely(anchor.X, anchor.Y - 1).HasTile;
    }

    private static bool IsPlanterBase(Tile tile) => tile.HasTile && (tile.TileType == TileID.ClayPot || tile.TileType == TileID.PlanterBox);

    private static bool IsUnwantedPlanterPlant(Point16 anchor)
    {
        Tile soil = Framing.GetTileSafely(anchor.X, anchor.Y);
        if (!IsPlanterBase(soil))
            return false;

        Tile plant = Framing.GetTileSafely(anchor.X, anchor.Y - 1);
        if (!plant.HasTile)
            return false;

        // Vanilla pot foliage uses both Plants and Plants2. Potion herbs use the alchemy plant
        // set; only the supported herb styles are preserved. Other obstructions stay untouched.
        if (plant.TileType is TileID.Plants or TileID.Plants2)
            return true;
        if (!Main.tileAlch[plant.TileType])
            return false;

        int style = plant.TileFrameX / 18;
        return !Herbs.Any(herb => herb.PlantStyle == style);
    }

    private IEnumerable<Point16> FarmTiles()
    {
        for (int x = farmCenter.X - WorkRadius; x <= farmCenter.X + WorkRadius; x++)
        for (int y = farmCenter.Y - WorkHeight; y <= farmCenter.Y + WorkHeight; y++)
            yield return new Point16(x, y);
    }

    private static bool IsSupportedMatureHerb(Tile tile)
    {
        if (!tile.HasTile || !Main.tileAlch[tile.TileType])
            return false;

        int style = tile.TileFrameX / 18;
        return Herbs.Any(herb => herb.PlantStyle == style) && WorldGen.IsHarvestableHerbWithSeed(tile.TileType, style);
    }

    private static bool IsCollectibleFarmItem(Item item)
    {
        return Herbs.Any(herb => herb.SeedType == item.type) || item.type is ItemID.Daybloom or ItemID.Moonglow or ItemID.Blinkroot
            or ItemID.Deathweed or ItemID.Waterleaf or ItemID.Fireblossom or ItemID.Shiverthorn;
    }

    private void Store(Item item)
    {
        for (int i = 0; i < inventory.Length && item.stack > 0; i++)
        {
            Item stored = inventory[i];
            if (stored.IsAir || stored.type != item.type || stored.stack >= stored.maxStack)
                continue;
            int moved = Math.Min(item.stack, stored.maxStack - stored.stack);
            stored.stack += moved;
            item.stack -= moved;
        }
        for (int i = 0; i < inventory.Length && item.stack > 0; i++)
        {
            if (!inventory[i].IsAir)
                continue;
            inventory[i] = item.Clone();
            inventory[i].stack = item.stack;
            item.stack = 0;
        }
    }

    private bool HasAnySeed() => FirstAvailableHerb() is not null;

    private HerbDefinition? FirstAvailableHerb()
    {
        foreach (HerbDefinition herb in Herbs)
            if (inventory.Any(item => !item.IsAir && item.type == herb.SeedType && item.stack > 0))
                return herb;
        return null;
    }

    private void RemoveOneSeed(int seedType)
    {
        Item? seed = inventory.FirstOrDefault(item => !item.IsAir && item.type == seedType && item.stack > 0);
        if (seed is null)
            return;
        seed.stack--;
        if (seed.stack == 0)
            seed.TurnToAir();
    }

    public override bool CanChat() => true;
    public override string GetChat() => GetStatusText();

    public ref Item GetInventoryItem(int slot) => ref inventory[slot];

    public override void SetChatButtons(ref string button, ref string button2)
    {
        button = Language.GetTextValue("Mods.VeejasGardenSentinel.UI.Storage");
        button2 = Language.GetTextValue("Mods.VeejasGardenSentinel.UI.Recall");
    }

    public override void OnChatButtonClicked(bool firstButton, ref string shop)
    {
        if (firstButton)
        {
            if (Main.netMode == NetmodeID.SinglePlayer)
            {
                ModContent.GetInstance<Common.UI.GardenSentinelStorageSystem>().Open(NPC.whoAmI);
            }
            else
            {
                Main.npcChatText = Language.GetTextValue("Mods.VeejasGardenSentinel.Messages.StorageMultiplayerUnavailable");
            }
            return;
        }

        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            ModPacket packet = Mod.GetPacket();
            packet.Write((byte)VeejasGardenSentinel.PacketType.RecallRobot);
            packet.Write(NPC.whoAmI);
            packet.Send();
        }
        else
        {
            PackUp(Main.LocalPlayer.GetSource_GiftOrReward());
        }
    }

    public string GetStatusText()
    {
        int seeds = SeedCount();
        string state = Language.GetTextValue(enabled ? "Mods.VeejasGardenSentinel.Dialogue.Working" : "Mods.VeejasGardenSentinel.Dialogue.Paused");
        string mode = currentJob is FarmJob job
            ? Language.GetTextValue("Mods.VeejasGardenSentinel.Dialogue.Executing", Language.GetTextValue($"Mods.VeejasGardenSentinel.Dialogue.Job.{job.Type}"), job.Position.X, job.Position.Y)
            : Language.GetTextValue(idleResting ? "Mods.VeejasGardenSentinel.Dialogue.Resting" : "Mods.VeejasGardenSentinel.Dialogue.Patrolling");
        Point position = NPC.Center.ToTileCoordinates();
        return $"{CustomDisplayName}: " + Language.GetTextValue("Mods.VeejasGardenSentinel.Dialogue.Status", state, mode, farmCenter.X, farmCenter.Y, position.X, position.Y, jobs.Count, seeds);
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

    private static string Text(string key, params object[] args) => Language.GetTextValue($"Mods.VeejasGardenSentinel.{key}", args);

    public override void OnKill()
    {
        if (Main.netMode != NetmodeID.MultiplayerClient)
            DropContents(NPC.GetSource_Death());
    }

    public void PackUp(IEntitySource source)
    {
        if (!NPC.active || Main.netMode == NetmodeID.MultiplayerClient)
            return;
        DropContents(source);
        NPC.active = false;
        NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
    }

    private void DropContents(IEntitySource source)
    {
        int itemIndex = Item.NewItem(source, NPC.Hitbox, ModContent.ItemType<GardenSentinelRemote>());
        if (itemIndex >= 0 && Main.item[itemIndex].ModItem is GardenSentinelRemote packedRobot)
            packedRobot.StoreRobot(this);
    }

    public override void SaveData(TagCompound tag)
    {
        tag["farmCenter"] = farmCenter;
        tag["inventory"] = inventory.Select(ItemIO.Save).ToList();
        tag["patrolDirection"] = patrolDirection;
        tag["enabled"] = enabled;
        tag["idleBehaviorTimer"] = idleBehaviorTimer;
        tag["idleResting"] = idleResting;
        tag["idleTargetX"] = idleTargetX;
        tag["customName"] = customName;
    }

    public override void LoadData(TagCompound tag)
    {
        farmCenter = tag.Get<Point16>("farmCenter");
        patrolDirection = tag.GetInt("patrolDirection");
        enabled = tag.GetBool("enabled");
        idleBehaviorTimer = tag.ContainsKey("idleBehaviorTimer") ? tag.GetInt("idleBehaviorTimer") : IdleWalkMinimum;
        idleResting = tag.ContainsKey("idleResting") && tag.GetBool("idleResting");
        idleTargetX = tag.ContainsKey("idleTargetX") ? tag.GetFloat("idleTargetX") : NPC.Center.X;
        customName = tag.ContainsKey("customName") ? tag.GetString("customName") : string.Empty;
        IList<TagCompound> savedInventory = tag.GetList<TagCompound>("inventory");
        for (int i = 0; i < Math.Min(inventory.Length, savedInventory.Count); i++)
            inventory[i] = ItemIO.Load(savedInventory[i]);
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(farmCenter.X);
        writer.Write(farmCenter.Y);
        writer.Write(patrolDirection);
        writer.Write(enabled);
        writer.Write(idleBehaviorTimer);
        writer.Write(idleResting);
        writer.Write(idleTargetX);
        writer.Write(customName);
        writer.Write(jobs.Count);
        writer.Write(currentJob.HasValue);
        if (currentJob is FarmJob job)
        {
            writer.Write((byte)job.Type);
            writer.Write(job.Position.X);
            writer.Write(job.Position.Y);
        }
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        farmCenter = new Point16(reader.ReadInt16(), reader.ReadInt16());
        patrolDirection = reader.ReadInt32();
        enabled = reader.ReadBoolean();
        idleBehaviorTimer = reader.ReadInt32();
        idleResting = reader.ReadBoolean();
        idleTargetX = reader.ReadSingle();
        customName = reader.ReadString();
        int syncedQueueCount = reader.ReadInt32();
        bool hasJob = reader.ReadBoolean();
        currentJob = hasJob ? new FarmJob((JobType)reader.ReadByte(), new Point16(reader.ReadInt16(), reader.ReadInt16())) : null;
        // Clients receive status only; the authoritative queue remains on the server.
        jobs.Clear();
        for (int i = 0; i < syncedQueueCount; i++)
            jobs.Add(default);
    }
}
