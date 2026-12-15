using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Common;
using VeejaRobotAssistant.Common.Navigation;
using VeejaRobotAssistant.Content.Items;

namespace VeejaRobotAssistant.Content.NPCs;

public sealed class GardenSentinelRobot : StorageRobotBase<GardenSentinelRobot.FarmJob>
{
    private readonly GardenNavigator flight = new();
    private ulong mapExpiry;
    private readonly List<(Rectangle Tiles, bool? Accessible)> preview = new();
    private bool previewDirty = true;

    internal IReadOnlyList<(Rectangle Tiles, bool? Accessible)> Preview()
    {
        RefreshMap();
        if (!previewDirty) return preview;
        preview.Clear();
        // Combine adjacent inaccessible air cells into strips. Keep each planter distinct.
        for (int y = workCenter.Y - WorkHeight; y <= workCenter.Y + WorkHeight; y++)
        {
            int start = -1;
            int right = workCenter.X + WorkRadius;
            for (int x = workCenter.X - WorkRadius; x <= right; x++)
            {
                Tile tile = Framing.GetTileSafely(x, y);
                bool pot = IsPlanterBase(tile);
                bool blocked = !pot && !flight.Covers(x, y) && !WorldGen.SolidTile(x, y);
                if (blocked && start < 0) start = x;
                if (start >= 0 && (!blocked || x == right))
                {
                    preview.Add((new Rectangle(start, y, x - start + (blocked ? 1 : 0), 1), null));
                    start = -1;
                }
                if (pot)
                    preview.Add((new Rectangle(x, y, 1, 1), Accessible(PlantTarget(new Point16(x, y)))));
            }
        }
        previewDirty = false;
        return preview;
    }
    private (Point16 Center, int Radius, int Height) mappedArea;
    protected override bool Flies => true;
    public override bool? CanFallThroughPlatforms() => true;

    private void RefreshMap(bool force = false)
    {
        var area = (workCenter, WorkRadius, WorkHeight);
        if (!force && mappedArea.Equals(area) && Main.GameUpdateCount < mapExpiry) return;
        flight.Map(NPC, new Point(workCenter.X, workCenter.Y), WorkRadius, WorkHeight);
        previewDirty = true;
        mappedArea = area;
        mapExpiry = Main.GameUpdateCount + 45;
    }

    // Planting and harvesting use the same cell, immediately above the planter base.
    private static Vector2 PlantTarget(Point16 pot) => pot.ToWorldCoordinates() - new Vector2(0, 16);
    private bool Accessible(Vector2 target) =>
        GardenNavigator.InReach(NPC.Center, target) || flight.TryStand(target, out _);

    private readonly Dictionary<Point16, int> pendingStyles = new();
    internal bool ReplantInPlace { get; private set; }

    internal void SetReplantInPlace(bool value)
    {
        if (ReplantInPlace == value)
            return;
        ReplantInPlace = value;
        pendingStyles.Clear();
        NPC.netUpdate = true;
    }

    public override void SaveData(TagCompound tag)
    {
        base.SaveData(tag);
        tag["replantInPlace"] = ReplantInPlace;
        tag["pendingHerbs"] = pendingStyles.Select(pair => new TagCompound
        {
            ["anchor"] = pair.Key, ["style"] = pair.Value
        }).ToList();
    }

    public override void LoadData(TagCompound tag)
    {
        base.LoadData(tag);
        ReplantInPlace = tag.GetBool("replantInPlace");
        pendingStyles.Clear();
        foreach (TagCompound entry in tag.GetList<TagCompound>("pendingHerbs"))
        {
            int style = entry.GetInt("style");
            if (ReplantInPlace && Herbs.Any(h => h.PlantStyle == style))
                pendingStyles[entry.Get<Point16>("anchor")] = style;
        }
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        base.SendExtraAI(writer);
        writer.Write(ReplantInPlace);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        base.ReceiveExtraAI(reader);
        ReplantInPlace = reader.ReadBoolean();
    }

    private bool workApplied;
    private bool workCompleted;

    public enum JobType : byte { Harvest, ClearWeed, Plant, Pickup }

    public readonly record struct FarmJob(JobType Type, Point16 Position, int ItemIndex = -1) : ISentinelJob
    {
        public bool IsPickup => Type == JobType.Pickup;
        public byte TypeByte => (byte)Type;
    }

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

    protected override int DefaultWorkRadius => RobotConfig.GardenWorkRadius;
    // Potion-herb planters are normally arranged in a shallow band. Start compact and let the
    // player extend this one tile at a time from Manage when a taller farm needs it.
    protected override int DefaultWorkAreaHeight => 3;
    protected override string CenterTagKey => "farmCenter";
    protected override string ErrorLogName => "Garden Sentinel";
    protected override string LogKeyPrefix => "Logs.Garden";

    public override void SetDefaults()
    {
        NPC.width = 28;
        NPC.height = 30;
        NPC.aiStyle = -1;
        NPC.noGravity = true;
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

    protected override void LogDeployed()
    {
        Log($"Deployed at {workCenter.X},{workCenter.Y}. Work area is +/- {WorkRadius} x {WorkHeight} tiles.");
    }

    protected override void DiscoverJobs()
    {
        RefreshMap(true);
        foreach (Point16 anchor in pendingStyles.Keys.ToArray())
            if (!WorldGen.InWorld(anchor.X, anchor.Y, 1) ||
                (!IsEmptyPlanter(anchor) && !IsUnwantedPlanterPlant(anchor)))
                pendingStyles.Remove(anchor);
        if (DebugLogging)
            LogFarmSnapshot();
        int added = 0;
        foreach (Point16 point in FarmTiles())
        {
            Tile tile = Framing.GetTileSafely(point.X, point.Y);
            if (DebugLogging && IsPlanterBase(tile))
                LogPlanterDecision(point);

            // Include the herb above a pot on the top boundary, even outside the scan rectangle.
            if (IsPlanterBase(tile))
            {
                if (!Accessible(PlantTarget(point))) continue;
                if (point.Y == workCenter.Y - WorkHeight)
                {
                    Point16 above = new(point.X, point.Y - 1);
                    if (IsSupportedMatureHerb(Framing.GetTileSafely(above.X, above.Y)) &&
                        !HasQueuedJob(JobType.Harvest, above))
                    {
                        jobs.Add(new FarmJob(JobType.Harvest, above));
                        added++;
                    }
                }
            }

            if (IsSupportedMatureHerb(tile) && Accessible(point.ToWorldCoordinates()) && !HasQueuedJob(JobType.Harvest, point))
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

            if (IsEmptyPlanter(point) && CanPlant(point) && !HasQueuedJob(JobType.Plant, point))
            {
                jobs.Add(new FarmJob(JobType.Plant, point));
                added++;
                Log($"Found empty planter at {point.X},{point.Y}; queued a planting job.");
            }
        }

        for (int itemIndex = 0; itemIndex < Main.maxItems; itemIndex++)
        {
            Item item = Main.item[itemIndex];
            if (!item.active || item.IsAir || !IsCollectibleFarmItem(item) || !IsWithinPickupRange(item.Center.ToTileCoordinates()) || HasQueuedPickup(itemIndex))
                continue;

            // Skip drops the storage cannot fully absorb; otherwise the job would be
            // re-queued every scan and the robot would keep walking to it forever.
            if (!CanStore(item))
            {
                if (DebugLogging)
                    Log($"Skipped pickup item #{itemIndex}; storage cannot hold {item.stack}x {Lang.GetItemNameValue(item.type)}.");
                continue;
            }

            if (!Accessible(item.Center)) continue;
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
        Log($"Scan started. Center={workCenter.X},{workCenter.Y}; range=+/-{WorkRadius}x{WorkHeight}; active={DescribeJob(currentJob)}; queued={jobs.Count}; seeds={SeedCount()}. ");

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
            decision = CanPlant(anchor) ? "Plant (empty planter; seed available)" : "Wait (empty planter; no suitable seed)";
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

    private bool IsWithinFarm(Point position) => position.X >= workCenter.X - WorkRadius && position.X <= workCenter.X + WorkRadius
        && position.Y >= workCenter.Y - WorkHeight && position.Y <= workCenter.Y + WorkHeight;

    protected override string DescribeJob(FarmJob? job)
    {
        return job is FarmJob value
            ? value.Type == JobType.Pickup ? $"Pickup#{value.ItemIndex}@{value.Position.X},{value.Position.Y}" : $"{value.Type}@{value.Position.X},{value.Position.Y}"
            : "none";
    }

    protected override void LogJobSelected(FarmJob job)
    {
        Log($"Selected {job.Type} job at {job.Position.X},{job.Position.Y}; {jobs.Count} queued.");
        DebugChat(Text("Logs.Garden.Selected", DescribeJob(job), jobs.Count));
    }

    protected override string JobFinishedMessage(FarmJob job, bool completed)
    {
        return completed
            ? $"Completed {job.Type} job at {job.Position.X},{job.Position.Y}."
            : $"Discarded invalid {job.Type} job at {job.Position.X},{job.Position.Y}.";
    }

    protected override void ExecuteJob(FarmJob job)
    {
        if (job.IsPickup && !IsValidPickupIndex(job.ItemIndex))
        {
            FinishJob(job, false);
            return;
        }

        Vector2 target = job.IsPickup && IsValidPickupIndex(job.ItemIndex)
            ? Main.item[job.ItemIndex].Center
            : job.Type == JobType.Harvest ? job.Position.ToWorldCoordinates() : PlantTarget(job.Position);
        if (!GardenNavigator.InReach(NPC.Center, target))
        {
            ResetWorkAnimation();
            RefreshMap();
            if (!FlyTo(target))
            {
                // A new wall may have split the component since the last overlay refresh.
                RefreshMap(true);
                if (!FlyTo(target)) FinishJob(job, false);
            }
            return;
        }

        NPC.velocity = Vector2.Zero;
        if (job.IsPickup)
        {
            AnimatePickup(job);
            return;
        }

        RobotWorkAnimation state = job.Type == JobType.Plant ? RobotWorkAnimation.Replant : RobotWorkAnimation.Harvest;
        if (BeginWorkAnimation(state))
        {
            workApplied = workCompleted = false;
            NPC.direction = NPC.spriteDirection = NPC.Center.X <= target.X ? 1 : -1;
        }
        int tick = AdvanceWorkAnimation();
        int actionTick = state == RobotWorkAnimation.Replant ? RobotAnimation.SeedRelease : RobotAnimation.HarvestImpact;
        if (!workApplied && tick >= actionTick)
        {
            // Revalidate and mutate once at the tool pose, then let the recovery frames finish.
            workApplied = true;
            workCompleted = job.Type switch
            {
                JobType.Harvest => TryHarvest(job.Position),
                JobType.ClearWeed => TryClearWeed(job.Position),
                JobType.Plant => TryPlant(job.Position),
                _ => false
            };
            NPC.netUpdate = true;
        }
        if (tick >= RobotAnimation.WorkDuration - 1)
            FinishJob(job, workCompleted);
    }

    protected override void OnJobFinishing(FarmJob job)
    {
        workApplied = workCompleted = false;
    }

    private bool FlyTo(Vector2 target)
    {
        if (!flight.TryStand(target, out Point goal) || !flight.Step(NPC, goal, out Vector2 waypoint))
            return false;
        Vector2 delta = waypoint - NPC.Center;
        NPC.velocity = delta.LengthSquared() <= TravelSpeed * TravelSpeed
            ? delta : Vector2.Normalize(delta) * TravelSpeed;
        if (System.Math.Abs(delta.X) > .1f)
            NPC.direction = NPC.spriteDirection = System.Math.Sign(delta.X);
        return true;
    }

    private bool TryHarvest(Point16 point)
    {
        if (!IsSupportedMatureHerb(Framing.GetTileSafely(point.X, point.Y)))
            return false;

        int style = Framing.GetTileSafely(point.X, point.Y).TileFrameX / 18;
        WorldGen.KillTile(point.X, point.Y);
        Point16 anchor = new(point.X, point.Y + 1);
        if (ReplantInPlace && IsEmptyPlanter(anchor))
            pendingStyles[anchor] = style;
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
        if (CanPlant(anchor) && !HasQueuedJob(JobType.Plant, anchor))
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

        HerbDefinition? herb = SelectHerb(anchor);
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

        pendingStyles.Remove(anchor);
        RemoveOne(herb.Value.SeedType);
        NetMessage.SendTileSquare(-1, anchor.X, plantY, 1);
        Log($"Planted {Lang.GetItemNameValue(herb.Value.SeedType)} at {anchor.X},{plantY} (tile {planted.TileType}, herb style {herb.Value.PlantStyle}); seed stock is now {SeedCount()}.");
        return true;
    }

    protected override bool TryStorePickup(int itemIndex)
    {
        if (!IsValidPickupIndex(itemIndex) || !CanStore(Main.item[itemIndex]))
            return false;

        Item item = Main.item[itemIndex];
        int stackBefore = item.stack;
        string name = Lang.GetItemNameValue(item.type);
        InventoryTransfer.Store(inventory, item);
        item.TurnToAir();
        item.active = false;
        Log($"Picked up {stackBefore}x {name} from item #{itemIndex}.");
        DebugChat(Text("Logs.Garden.PickedUp", stackBefore, name));
        return true;
    }

    protected override bool IsValidPickupIndex(int itemIndex)
    {
        return itemIndex >= 0 && itemIndex < Main.maxItems && Main.item[itemIndex].active && !Main.item[itemIndex].IsAir
            && IsCollectibleFarmItem(Main.item[itemIndex])
            && IsWithinPickupRange(Main.item[itemIndex].Center.ToTileCoordinates());
    }

    private bool IsWithinPickupRange(Point position) => position.X >= workCenter.X - WorkRadius - PickupRangeMargin
        && position.X <= workCenter.X + WorkRadius + PickupRangeMargin
        && position.Y >= workCenter.Y - WorkHeight - PickupRangeMargin
        && position.Y <= workCenter.Y + WorkHeight + PickupRangeMargin;

    protected override void OnMovementStuck()
    {
        currentJob = null;
        Log("Could not clear an obstacle; discarded the unreachable job and resumed patrol.");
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
        for (int x = workCenter.X - WorkRadius; x <= workCenter.X + WorkRadius; x++)
        for (int y = workCenter.Y - WorkHeight; y <= workCenter.Y + WorkHeight; y++)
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

    private bool HasSeed(HerbDefinition herb) =>
        inventory.Any(item => !item.IsAir && item.type == herb.SeedType && item.stack > 0);

    private bool CanPlant(Point16 anchor) =>
        pendingStyles.TryGetValue(anchor, out int style)
            ? Herbs.Any(h => h.PlantStyle == style && HasSeed(h))
            : Herbs.Any(HasSeed);

    private HerbDefinition? SelectHerb(Point16 anchor)
    {
        if (pendingStyles.TryGetValue(anchor, out int style))
        {
            HerbDefinition original = Herbs.First(h => h.PlantStyle == style);
            return HasSeed(original) ? original : null;
        }

        // Count live seedlings and mature herbs at planting time, including earlier jobs.
        int[] counts = new int[Herbs.Length];
        foreach (Point16 pot in FarmTiles())
        {
            if (!IsPlanterBase(Framing.GetTileSafely(pot.X, pot.Y)))
                continue;
            Tile plant = Framing.GetTileSafely(pot.X, pot.Y - 1);
            if (plant.HasTile && Main.tileAlch[plant.TileType])
            {
                int plantedStyle = plant.TileFrameX / 18;
                if ((uint)plantedStyle < counts.Length)
                    counts[plantedStyle]++;
            }
        }

        HerbDefinition? choice = null;
        int minimum = int.MaxValue;
        int ties = 0;
        foreach (HerbDefinition herb in Herbs)
        {
            int count = counts[herb.PlantStyle];
            if (count > minimum || !HasSeed(herb))
                continue;
            if (count < minimum)
            {
                minimum = count;
                ties = 0;
            }
            if (Main.rand.Next(++ties) == 0)
                choice = herb;
        }
        return choice;
    }

    protected override string GetActivityStatusText()
    {
        if (!enabled)
            return Language.GetTextValue("Mods.VeejaRobotAssistant.Dialogue.ActivityPaused");
        if (currentJob is FarmJob job)
            return Language.GetTextValue($"Mods.VeejaRobotAssistant.Dialogue.GardenActivity.{job.Type}", job.Position.X, job.Position.Y);
        return Language.GetTextValue(idleResting
            ? "Mods.VeejaRobotAssistant.Dialogue.Resting"
            : "Mods.VeejaRobotAssistant.Dialogue.Patrolling");
    }

    protected override string GetInventoryStatusText() => Language.GetTextValue("Mods.VeejaRobotAssistant.Dialogue.SeedInventory", SeedCount());

    protected override bool TryDropPackedRemote(IEntitySource source)
    {
        int index = Item.NewItem(source, NPC.Hitbox, ModContent.ItemType<GardenSentinelRemote>(), noBroadcast: true);
        if (index >= 0 && index < Main.maxItems && Main.item[index].ModItem is GardenSentinelRemote packed)
        {
            packed.StoreRobot(this);
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncItem, number: index);
            return true;
        }
        return false;
    }

    protected override FarmJob ReadJobExtraAI(BinaryReader reader)
    {
        return new FarmJob((JobType)reader.ReadByte(), new Point16(reader.ReadInt16(), reader.ReadInt16()));
    }
}
