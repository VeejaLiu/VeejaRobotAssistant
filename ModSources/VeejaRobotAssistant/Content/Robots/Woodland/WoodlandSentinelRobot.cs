using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using VeejaRobotAssistant.Common;
using VeejaRobotAssistant.Common.Navigation;
using VeejaRobotAssistant.Content.Robots.Shared;

namespace VeejaRobotAssistant.Content.Robots.Woodland;

// Conservative first pass: manages only ordinary vanilla trees rooted in dirt or grass.
public sealed class WoodlandSentinelRobot : StorageRobotBase<WoodlandSentinelRobot.Job>
{
    private const int MinimumSaplingClearance = 9;
    private const int MaximumTreeTrunkSearchHeight = 60;
    private readonly GardenNavigator flight = new();
    private ulong mapExpiry;
    // Allow a full crossing plus a climb and descent before the normal work timeout.
    protected override int JobTimeoutTicks => 1200 + (int)(32f * (WorkRadius + WorkHeight) / TravelSpeed);
    protected override bool Flies => true;
    public override bool? CanFallThroughPlatforms() => true;

    [System.Diagnostics.Conditional("VEEJA_DEV")]
    private void LogBlocked(string context, Vector2 target)
    {
#if VEEJA_DEV
        if (ModContent.GetInstance<Common.Configs.RobotAssistantClientConfig>().Developer.MiningLogging)
            Log($"{context} {flight.Diagnose(NPC, target)}");
#endif
    }

    private void MapForest()
    {
        flight.Map(NPC, new Point(workCenter.X, workCenter.Y), WorkRadius, WorkHeight);
        mapExpiry = Main.GameUpdateCount + 45;
    }

    // Jobs store the soil coordinate. Approach the trunk or sapling above it.
    private static Vector2 WorkTarget(Point16 soil) => soil.ToWorldCoordinates() - new Vector2(0, 16);
    private bool Accessible(Vector2 target) =>
        GardenNavigator.InReach(NPC.Center, target) || flight.TryStand(target, out _);

    public enum JobType : byte { ChopTree, PlantAcorn = 2, Pickup = 3 }

    public readonly record struct Job(JobType Type, Point16 Position, int ItemIndex = -1) : ISentinelJob
    {
        public bool IsPickup => Type == JobType.Pickup;
        public byte TypeByte => (byte)Type;
    }

    // A failed placement is skipped only while its surrounding terrain is unchanged. Players
    // can clear an obstruction or reshape soil, which automatically makes the site eligible
    // for the next scan instead of being permanently blacklisted.
    private readonly Dictionary<Point16, int> rejectedPlantSiteSignatures = new();
    protected override bool IsWoodlandArt => true;

    protected override int DefaultWorkRadius => RobotConfig.WoodlandWorkRadius;
    protected override int DefaultWorkAreaHeight => 10;
    protected override string CenterTagKey => "forestCenter";
    protected override string ErrorLogName => "Woodland Sentinel";
    protected override string LogKeyPrefix => "Logs.Woodland";

    public override void SetDefaults()
    {
        NPC.width = 28;
        NPC.height = 30;
        NPC.aiStyle = -1;
        NPC.noGravity = true;
        NPC.damage = 0;
        NPC.defense = 14;
        NPC.lifeMax = 300;
        NPC.knockBackResist = 0.35f;
        NPC.friendly = true;
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.NPCDeath14;
        NPCID.Sets.NoTownNPCHappiness[Type] = true;
    }

    protected override void LogDeployed()
    {
        Log(Text("Logs.Woodland.Deployed", workCenter.X, workCenter.Y));
        DebugChat(Text("Logs.Woodland.Deployed", workCenter.X, workCenter.Y));
    }

    protected override void DiscoverJobs()
    {
        MapForest();
        int trees = 0, blockedTrees = 0;
        int added = 0;
        Log(Text("Logs.Woodland.ScanStarted", workCenter.X, workCenter.Y, CountItem(ItemID.Acorn)));
        DebugChat(Text("Logs.Woodland.ScanStarted", workCenter.X, workCenter.Y, CountItem(ItemID.Acorn)));
        for (int x = workCenter.X - WorkRadius; x <= workCenter.X + WorkRadius; x++)
        for (int y = workCenter.Y - WorkHeight; y <= workCenter.Y + WorkHeight; y++)
        {
            Point16 point = new(x, y);
            if (TryGetTreeRoot(point, out int height))
            {
                trees++;
                if (!Accessible(WorkTarget(point)))
                {
                    blockedTrees++;
                    if (blockedTrees <= 3)
                        LogBlocked($"tree-blocked soil={x},{y} height={height}", WorkTarget(point));
                    continue;
                }
                if (!HasJob(JobType.ChopTree, point))
                {
                    jobs.Add(new Job(JobType.ChopTree, point));
                    added++;
                    if (DebugLogging)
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
            if (!item.active || item.IsAir || !IsForestItem(item) || !IsWithinPickupRange(item.Center.ToTileCoordinates()) || HasPickup(i) || !Accessible(item.Center))
                continue;
            jobs.Add(new Job(JobType.Pickup, item.Center.ToTileCoordinates16(), i));
            added++;
            if (DebugLogging)
                Log($"Queued pickup #{i}: {item.stack}x {Lang.GetItemNameValue(item.type)} at {item.Center.ToTileCoordinates().X},{item.Center.ToTileCoordinates().Y}.");
        }

        int plantingSites = 0, blockedSites = 0;
        if (HasAcorn())
        {
            // Do not queue thousands of bare tiles when the robot only owns a handful of acorns.
            // A later idle scan fills the next batch after pickups or new seed stock arrive.
            int plantingBudget = CountItem(ItemID.Acorn) - jobs.Count(job => job.Type == JobType.PlantAcorn);
            foreach (Point16 point in ForestTiles())
            {
                if (plantingBudget <= 0)
                    break;
                if (!CanQueueSaplingAt(point) || HasJob(JobType.PlantAcorn, point))
                    continue;
                if (!Accessible(WorkTarget(point)))
                {
                    if (++blockedSites == 1) LogBlocked($"plant-blocked soil={point.X},{point.Y}", WorkTarget(point));
                    continue;
                }

                jobs.Add(new Job(JobType.PlantAcorn, point));
                plantingSites++;
                added++;
                plantingBudget--;
            }
            if (DebugLogging)
                Log($"Reforestation scan found {plantingSites} open dirt/grass site(s) for acorns.");
        }

        Log($"scan trees={trees} blocked={blockedTrees} added={added} queued={jobs.Count} " +
            $"plant={plantingSites} plantBlocked={blockedSites} acorns={CountItem(ItemID.Acorn)} " +
            $"bounds={workCenter.X - WorkRadius},{workCenter.Y - WorkHeight}..{workCenter.X + WorkRadius},{workCenter.Y + WorkHeight}");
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
        Tile trunk = Framing.GetTileSafely(point.X, point.Y - 1);
        if (!IsPlantableSoil(point) || !trunk.HasTile || trunk.TileType != TileID.Trees)
            return false;

        height = GetTrunkHeight(point);
        // A vanilla tree's bottom can span several adjacent soil columns.  Only its tallest
        // vertical trunk is the actual chop point; the short side-root columns otherwise got
        // queued as separate "trees" and left an unnatural pole after the first chop.
        for (int offset = -1; offset <= 1; offset++)
        {
            if (offset == 0)
                continue;

            Point16 neighbor = new(point.X + offset, point.Y);
            int neighborHeight = GetTrunkHeight(neighbor);
            if (neighborHeight > height || (neighborHeight == height && neighborHeight > 0 && neighbor.X < point.X))
                return false;
        }
        // A trunk tile means the sapling has already matured. Vanilla can generate short trees,
        // so do not leave them indefinitely just because they are below an arbitrary height.
        return height > 0;
    }

    private static int GetTrunkHeight(Point16 point)
    {
        if (!IsPlantableSoil(point))
            return 0;

        int height = 0;
        for (int y = point.Y - 1; y >= point.Y - MaximumTreeTrunkSearchHeight && Framing.GetTileSafely(point.X, y).HasTile
             && Framing.GetTileSafely(point.X, y).TileType == TileID.Trees; y--)
            height++;
        return height;
    }

    private static bool IsPlantableSoil(Point16 point)
    {
        Tile soil = Framing.GetTileSafely(point.X, point.Y);
        if (!soil.HasTile)
            return false;
        return (soil.TileType is TileID.Dirt or TileID.Grass or TileID.HallowedGrass) && !Framing.GetTileSafely(point.X, point.Y - 1).IsHalfBlock;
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
        if (point.Y >= Main.worldSurface)
            return false;

        for (int x = point.X - 2; x <= point.X + 2; x++)
        {
            if (!IsPlantableSoil(new Point16(x, point.Y)))
                return false;
            for (int y = point.Y - 1; y >= point.Y - MinimumSaplingClearance; y--)
            {
                // Low grass beside a sapling can stay. Only its own tile needs clearing.
                if (y == point.Y - 1 && IsClearableForestWeed(new Point16(x, point.Y)))
                    continue;
                if (Framing.GetTileSafely(x, y).HasTile)
                    return false;
            }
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
        return above.HasTile && above.TileType is TileID.Plants or TileID.Plants2 or TileID.HallowedPlants or TileID.HallowedPlants2;
    }

    private IEnumerable<Point16> ForestTiles()
    {
        for (int x = workCenter.X - WorkRadius; x <= workCenter.X + WorkRadius; x++)
        for (int y = workCenter.Y - WorkHeight; y <= workCenter.Y + WorkHeight; y++)
            yield return new Point16(x, y);
    }

    protected override void LogJobSelected(Job job)
    {
        Log($"Selected {job.Type} at {job.Position.X},{job.Position.Y}; {jobs.Count} queued.");
        DebugChat(Text("Logs.Woodland.Selected", DescribeJob(job), jobs.Count));
    }

    protected override string JobFinishedMessage(Job job, bool completed)
    {
        return completed
            ? $"Completed {job.Type} at {job.Position.X},{job.Position.Y}."
            : $"Discarded changed {job.Type} at {job.Position.X},{job.Position.Y}.";
    }

    protected override void ExecuteJob(Job job)
    {
        if (job.IsPickup && !IsValidPickupIndex(job.ItemIndex))
        {
            FinishJob(job, false);
            return;
        }

        Vector2 target = job.IsPickup ? Main.item[job.ItemIndex].Center : WorkTarget(job.Position);
        if (!GardenNavigator.InReach(NPC.Center, target))
        {
            bool refreshed = Main.GameUpdateCount >= mapExpiry;
            if (refreshed) MapForest();
            if (flight.FlyTo(NPC, target, TravelSpeed)) return;
            if (!refreshed)
            {
                MapForest();
                if (flight.FlyTo(NPC, target, TravelSpeed)) return;
            }
            LogBlocked($"job-blocked job={DescribeJob(job)}", target);
            FinishJob(job, false);
            return;
        }
        NPC.velocity = Vector2.Zero;
        if (job.IsPickup)
        {
            AnimatePickup(job);
            return;
        }

        if (job.Type == JobType.ChopTree)
        {
            AnimateChop(job);
            return;
        }

        bool completed = job.Type == JobType.PlantAcorn && PlantAcorn(job.Position);
        FinishJob(job, completed);
    }

    private void AnimateChop(Job job)
    {
        if (!HasFreeStorage() || !TryGetTreeRoot(job.Position, out _))
        {
            FinishJob(job, false);
            return;
        }

        if (BeginWorkAnimation(RobotWorkAnimation.Chop))
        {
            NPC.direction = NPC.spriteDirection = NPC.Center.X <= job.Position.ToWorldCoordinates().X ? 1 : -1;
            Log($"Reached tree at {job.Position.X},{job.Position.Y}; beginning axe animation.");
            DebugChat(Text("Logs.Woodland.Cutting", job.Position.X, job.Position.Y));
        }

        NPC.velocity.X = 0f;
        int tick = AdvanceWorkAnimation();
        // Let clients correct their presentation clock at each authored impact.
        if (RobotAnimation.IsChopImpact(tick))
            NPC.netUpdate = true;
        if (tick < RobotAnimation.WorkDuration - 1)
            return;

        bool completed = ChopTree(job.Position);
        FinishJob(job, completed);
    }

    protected override void OnPickupAnimationStarted(int itemIndex)
    {
        DebugChat(Text("Logs.Woodland.Collecting", Lang.GetItemNameValue(Main.item[itemIndex].type)));
    }

    private bool ChopTree(Point16 root)
    {
        if (!HasFreeStorage() || !TryGetTreeRoot(root, out int height))
            return false;
        for (int i = 0; i < 10; i++)
            Dust.NewDust(root.ToWorldCoordinates(), 16, 16, DustID.WoodFurniture);
        // Break the lower trunk tile through vanilla tile logic. Vanilla propagates a normal tree
        // break and spawns its usual wood/acorn drops, which then enter the pickup queue.
        WorldGen.KillTile(root.X, root.Y - 1);
        if (Main.netMode == NetmodeID.Server)
        {
            int left = Math.Max(1, root.X - 4);
            int top = Math.Max(1, root.Y - height - 3);
            NetMessage.SendTileSquare(-1, left, top, Math.Min(9, Main.maxTilesX - left - 1), root.Y - top + 1);
        }
        bool felled = !Framing.GetTileSafely(root.X, root.Y - 1).HasTile;
        if (felled)
        {
            // Tree drops launch upward before falling. Do not make a walking robot chase them
            // in midair; the next normal five-second scan collects them once they settle.
            Log($"Tree fell at {root.X},{root.Y}; waiting for its drops to settle before pickup.");
        }
        return felled;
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

        int plantY = point.Y - 1;
        if (IsClearableForestWeed(point))
        {
            WorldGen.KillTile(point.X, plantY, noItem: true);
            NetMessage.SendTileSquare(-1, point.X, plantY, 1);
            if (Framing.GetTileSafely(point.X, plantY).HasTile)
            {
                rejectedPlantSiteSignatures[point] = GetSaplingTerrainSignature(point);
                return false;
            }
        }

        WorldGen.PlaceTile(point.X, plantY, TileID.Saplings, mute: true);
        Tile planted = Framing.GetTileSafely(point.X, point.Y - 1);
        if (!planted.HasTile || planted.TileType != TileID.Saplings)
        {
            rejectedPlantSiteSignatures[point] = GetSaplingTerrainSignature(point);
            Log($"Plant placement failed at {point.X},{point.Y - 1}: tile={planted.TileType}, hasTile={planted.HasTile}.");
            return false;
        }
        RemoveOne(ItemID.Acorn);
        SoundEngine.PlaySound(SoundID.Grass, NPC.Center);
        NetMessage.SendTileSquare(-1, point.X, point.Y - 1, 3);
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
            if (!soil.HasTile || soil.TileType is not (TileID.Dirt or TileID.Grass or TileID.HallowedGrass))
                return false;
            if (soil.TileType == TileID.Dirt)
                WorldGen.SpreadGrass(x, point.Y, TileID.Dirt, TileID.Grass, repeat: false);
        }

        NetMessage.SendTileSquare(-1, point.X, point.Y, 5);
        return Framing.GetTileSafely(point.X, point.Y).TileType is TileID.Grass or TileID.HallowedGrass;
    }

    protected override bool TryStorePickup(int index)
    {
        if (!IsValidPickupIndex(index) || !CanStore(Main.item[index]))
            return false;
        Item item = Main.item[index];
        string name = Lang.GetItemNameValue(item.type);
        int stack = StoreWorldItem(index);
        if (stack == 0) return false;
        Log($"Picked up {stack}x {name}.");
        DebugChat(Text("Logs.Woodland.PickedUp", stack, name));
        return true;
    }

    private static bool IsForestItem(Item item) => item.type is ItemID.Wood or ItemID.Pearlwood or ItemID.Acorn;
    protected override bool IsValidPickupIndex(int index) => index >= 0 && index < Main.maxItems && Main.item[index].active && !Main.item[index].IsAir
        && IsForestItem(Main.item[index]) && IsWithinPickupRange(Main.item[index].Center.ToTileCoordinates());
    private bool InForest(Point point) => point.X >= workCenter.X - WorkRadius && point.X <= workCenter.X + WorkRadius && point.Y >= workCenter.Y - WorkHeight && point.Y <= workCenter.Y + WorkHeight;
    private bool IsWithinPickupRange(Point point) => point.X >= workCenter.X - WorkRadius - PickupRangeMargin
        && point.X <= workCenter.X + WorkRadius + PickupRangeMargin
        && point.Y >= workCenter.Y - WorkHeight - PickupRangeMargin
        && point.Y <= workCenter.Y + WorkHeight + PickupRangeMargin;
    private bool HasJob(JobType type, Point16 position) => (currentJob is Job active && active.Type == type && active.Position.Equals(position)) || jobs.Any(job => job.Type == type && job.Position.Equals(position));
    private bool HasPickup(int index) => (currentJob is Job active && active.Type == JobType.Pickup && active.ItemIndex == index) || jobs.Any(job => job.Type == JobType.Pickup && job.ItemIndex == index);
    private bool HasAcorn() => CountItem(ItemID.Acorn) > 0;

    protected override void FlyPatrol()
    {
        if (Main.GameUpdateCount >= mapExpiry) MapForest();
        // Prefer the current altitude, then climb over rising ground.
        for (int up = 0; up <= WorkHeight * 2 + 2; up++)
        {
            Vector2 target = new(idleTargetX, NPC.Center.Y - up * 16);
            if (!flight.TryStand(target, out Point goal)) continue;
            if (flight.FlyTo(NPC, new Vector2(goal.X * 16, goal.Y * 16), TravelSpeed)) return;
            LogBlocked($"patrol-step-failed goal={goal}", target);
            idleBehaviorTimer = 0;
            return;
        }
        LogBlocked($"patrol-no-stand climbLimit={WorkHeight * 2 + 2}", new Vector2(idleTargetX, NPC.Center.Y));
        idleBehaviorTimer = 0;
    }

    protected override void OnIdleRestStarted()
    {
        Log($"Patrol reached a rest point; pausing for {idleBehaviorTimer / 60f:0.0}s.");
        DebugChat(Text("Logs.Woodland.Resting", idleBehaviorTimer / 60f));
    }

    protected override void OnIdleWalkChosen()
    {
        Log($"Patrol heading to {idleTargetX / 16f:0.0}; walking for up to {idleBehaviorTimer / 60f:0.0}s.");
        DebugChat(Text("Logs.Woodland.Heading", Language.GetTextValue(patrolDirection < 0 ? "Mods.VeejaRobotAssistant.Dialogue.Left" : "Mods.VeejaRobotAssistant.Dialogue.Right"), idleBehaviorTimer / 60f));
    }

    protected override void OnMovementStuck()
    {
        if (currentJob is Job job)
        {
            currentJob = null;
            Log($"Could not clear an obstacle while approaching {DescribeJob(job)}; discarded the unreachable job and resumed patrol.");
            DebugChat(Text("Logs.Woodland.Obstacle", DescribeJob(job)));
        }
        else
        {
            Log("Could not clear an obstacle while patrolling; reversing patrol direction.");
            DebugChat(Text("Logs.Woodland.PatrolObstacle"));
        }
    }

    protected override NetworkText GetActivityMessage()
    {
        if (!enabled)
            return Message("Dialogue.ActivityPaused");
        if (currentJob is Job job)
            return Message($"Dialogue.WoodlandActivity.{job.Type}", job.Position.X, job.Position.Y);
        return Message(idleResting
            ? "Dialogue.Resting"
            : "Dialogue.Patrolling");
    }

    protected override string GetInventoryStatusText() => Language.GetTextValue("Mods.VeejaRobotAssistant.Dialogue.AcornInventory", CountItem(ItemID.Acorn));

    protected override string DescribeJob(Job? job)
    {
        if (job is not Job value)
            return Text("Logs.Woodland.Job.None");
        string key = value.Type switch
        {
            JobType.ChopTree => "Logs.Woodland.Job.ChopTree",
            JobType.PlantAcorn => "Logs.Woodland.Job.PlantAcorn",
            JobType.Pickup => "Logs.Woodland.Job.Pickup",
            _ => "Logs.Woodland.Job.None"
        };
        return value.Type == JobType.Pickup
            ? Text(key, value.ItemIndex, value.Position.X, value.Position.Y)
            : Text(key, value.Position.X, value.Position.Y);
    }

    protected override bool TryDropPackedRemote(IEntitySource source)
    {
        int index = Item.NewItem(source, NPC.Hitbox, ModContent.ItemType<WoodlandSentinelRemote>(), noBroadcast: true);
        if (index >= 0 && index < Main.maxItems && Main.item[index].ModItem is WoodlandSentinelRemote packed)
        {
            packed.StoreRobot(this);
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncItem, number: index);
            return true;
        }
        return false;
    }

    protected override Job ReadJobExtraAI(BinaryReader reader)
    {
        return new Job((JobType)reader.ReadByte(), new Point16(reader.ReadInt16(), reader.ReadInt16()));
    }
}
