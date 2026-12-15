using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.GameContent;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Common.Configs;
using VeejaRobotAssistant.Common.Navigation;

namespace VeejaRobotAssistant.Content.NPCs;

// The job payload both robots queue: a typed position plus an optional world-item index for pickups.
public interface ISentinelJob
{
    Point16 Position { get; }
    int ItemIndex { get; }
    bool IsPickup { get; }
    byte TypeByte { get; }
}

// Shared implementation for the resident storage robots: 40-slot inventory, job queue,
// patrol/stuck movement, pickup animation, dialogue buttons, persistence, and network sync.
// A subclass supplies its job struct, work scan, and job execution; robot-specific wording
// and localization keys stay in the subclass through the abstract hooks below.
public abstract class StorageRobotBase<TJob> : ModNPC, IStorageRobot where TJob : struct, ISentinelJob
{
    public string DeploymentId { get; private set; } = Guid.NewGuid().ToString("N");

    protected const int InventorySlots = 20;
    protected const int IdleWalkMinimum = 45;
    private const int IdleWalkMaximum = 210;
    private const int IdleRestMinimum = 180;
    private const int IdleRestMaximum = 1200;
    protected const float TaskReachHorizontalDistance = 24f;
    // Drops can land just outside a managed tile rectangle. This buffer only applies to pickup
    // jobs; planting, harvesting, and forestry work remain inside the configured work area.
    protected const int PickupRangeMargin = 3;
    private const float ItemAttractionRange = 160f;
    private const float ItemAbsorbRange = 20f;
    private const int MinimumWorkAreaRadius = 5;
    private const int MaximumWorkAreaRadius = 100;
    private const int MinimumWorkAreaHeight = 3;
    private const int MaximumWorkAreaHeight = 60;

    protected Item[] inventory = Enumerable.Range(0, InventorySlots).Select(_ => new Item()).ToArray();

    private void RestoreCapacity(int savedSlots)
    {
        if (this is FishingSentinelRobot)
            inventory = FishingSentinelRobot.ResizeCargo(inventory, savedSlots);
    }
    private readonly List<Item> pendingOverflowItems = [];
    protected readonly List<TJob> jobs = new();
    protected Point16 workCenter;
    protected TJob? currentJob;
    private int scanTimer;
    protected int idleBehaviorTimer = IdleWalkMinimum;
    protected float idleTargetX;
    private readonly GroundNavigator navigation = new();
    private int stuckTimer;
    private int noProgressTimer;
    private int movementLogTimer;
    // Movement progress must be measured along the requested horizontal route.  A robot that
    // jumps against a wall changes Y every frame, but has made no progress toward its target.
    private float lastHorizontalDistance = float.MaxValue;
    private float lastMovementTargetX = float.NaN;
    protected int patrolDirection = 1;
    protected bool idleResting;
    private int pickupAnimationItemIndex = -1;
    private int interactionPauseLogTimer;
    private bool interactionWasOpen;
    private int activeJobTimer;
    private int aiHeartbeatTimer;
    private bool showWorkArea;
    private int workAreaRadius;
    private int workAreaHeight;
    protected string customName = string.Empty;
    protected bool enabled = true;
    // Clients never hold the real job queue; this is the last synced count for status text.
    private int syncedJobCount;

    // Robot-specific hooks.
    protected abstract int DefaultWorkRadius { get; }
    protected abstract int DefaultWorkAreaHeight { get; }
    protected abstract string CenterTagKey { get; }
    protected abstract string ErrorLogName { get; }
    protected abstract string LogKeyPrefix { get; }
    protected abstract void LogDeployed();
    protected abstract void DiscoverJobs();
    protected abstract void ExecuteJob(TJob job);
    protected abstract bool IsValidPickupIndex(int itemIndex);
    protected abstract bool TryStorePickup(int itemIndex);
    protected abstract string DescribeJob(TJob? job);
    protected abstract void LogJobSelected(TJob job);
    protected abstract string JobFinishedMessage(TJob job, bool completed);
    protected abstract TJob ReadJobExtraAI(BinaryReader reader);
    protected abstract bool TryDropPackedRemote(IEntitySource source);
    protected abstract void OnMovementStuck();
    protected abstract string GetActivityStatusText();
    protected abstract string GetInventoryStatusText();
    protected virtual void OnIdleRestStarted() { }
    protected virtual void OnIdleWalkChosen() { }
    protected virtual void OnPickupAnimationStarted(int itemIndex) { }
    protected virtual void OnJobFinishing(TJob job) { }

    // Standard NPC.ai fields synchronize presentation without changing ExtraAI or save data.
    // ai[0]: work state, ai[1]: elapsed work tick, ai[2]: authoritative pause flag.
    private int loopAnimationTick;
    private bool wasMoving;
    private RobotWorkAnimation lastPresentedWork;
    private int lastPresentedTick = -1;
    private int presentedCueMask;
    private Point16? presentedJobPosition;
    protected virtual bool IsWoodlandArt => false;
    protected virtual Vector2 SpriteAnchor => new(29, 30);
    private protected RobotWorkAnimation WorkAnimation => (RobotWorkAnimation)(int)NPC.ai[0];
    protected int WorkAnimationTick => (int)NPC.ai[1];

    public override string Texture => $"{Mod.Name}/Content/NPCs/{Name}";

    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = IsWoodlandArt ? 32 : 36;
    }

    private protected bool BeginWorkAnimation(RobotWorkAnimation state)
    {
        if (WorkAnimation == state)
            return false;
        NPC.ai[0] = (int)state;
        NPC.ai[1] = -1;
        NPC.netUpdate = true;
        return true;
    }

    protected int AdvanceWorkAnimation() => (int)++NPC.ai[1];

    protected void ResetWorkAnimation()
    {
        if (WorkAnimation == RobotWorkAnimation.None)
            return;
        NPC.ai[0] = NPC.ai[1] = 0;
        NPC.netUpdate = true;
    }

    private void UpdateAnimation()
    {
        bool paused = !enabled || Recovering || interactionWasOpen || NPC.ai[2] != 0;
        if (Main.netMode == NetmodeID.MultiplayerClient && !paused && WorkAnimation != RobotWorkAnimation.None)
            NPC.ai[1] = Math.Min(NPC.ai[1] + 1, RobotAnimation.WorkDuration - 1);
        bool moving = Math.Abs(NPC.velocity.X) > 0.1f || Flies && Math.Abs(NPC.velocity.Y) > 0.1f;
        if (moving != wasMoving)
            loopAnimationTick = 0;
        wasMoving = moving;
        if (!paused)
            loopAnimationTick++;

        // Only presenting clients create cues. A late-joining client doesn't replay old strikes.
        int tick = WorkAnimationTick;
        Point16? position = ActiveJobPosition;
        if (WorkAnimation != lastPresentedWork || presentedJobPosition != position)
        {
            presentedCueMask = 0;
            lastPresentedTick = tick - 1;
        }
        else if (tick < lastPresentedTick)
            lastPresentedTick = tick - 1;
        if (!paused && Main.netMode != NetmodeID.Server && WorkAnimation != RobotWorkAnimation.None)
        {
            for (int cue = lastPresentedTick + 1; cue <= tick; cue++)
            {
                bool chop = WorkAnimation == RobotWorkAnimation.Chop && RobotAnimation.IsChopImpact(cue);
                bool cut = WorkAnimation == RobotWorkAnimation.Harvest && cue == RobotAnimation.HarvestImpact;
                bool seed = WorkAnimation == RobotWorkAnimation.Replant && cue == RobotAnimation.SeedRelease;
                if (!chop && !cut && !seed)
                    continue;
                int cueBit = 1 << (chop ? cue / 24 : 0);
                if ((presentedCueMask & cueBit) != 0)
                    continue;
                presentedCueMask |= cueBit;
                SoundEngine.PlaySound(chop || cut ? SoundID.Item1 : SoundID.Grass, NPC.Center);
                Vector2 target = currentJob is TJob job ? job.Position.ToWorldCoordinates() : NPC.Center;
                if (chop || seed || (currentJob is TJob active && active.TypeByte == 1))
                    target.Y -= 16;
                if (chop)
                    SoundEngine.PlaySound(SoundID.Dig, target);
                for (int i = 0; i < (chop ? 5 : 3); i++)
                    Dust.NewDust(target - new Vector2(8), 16, 16, chop ? DustID.WoodFurniture : DustID.Grass);
            }
        }
        presentedJobPosition = position;
        lastPresentedWork = WorkAnimation;
        lastPresentedTick = tick;
    }

    public override void FindFrame(int frameHeight)
    {
        int frame = RobotAnimation.Frame(IsWoodlandArt, WorkAnimation,
            WorkAnimation == RobotWorkAnimation.None ? loopAnimationTick : WorkAnimationTick, wasMoving);
        NPC.frame = new Rectangle(0, frame * RobotAnimation.FrameHeight, RobotAnimation.FrameWidth, RobotAnimation.FrameHeight);
    }

    protected Vector2 SpritePosition(Vector2 screenPos) =>
        (NPC.Bottom - screenPos + new Vector2(0, -30 + NPC.gfxOffY)).Floor();

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        Texture2D texture = TextureAssets.Npc[Type].Value;
        bool left = NPC.spriteDirection < 0;
        // Keep the body anchor fixed through turns; the padded cell is never the hitbox.
        Vector2 origin = SpriteAnchor;
        if (left) origin.X = RobotAnimation.FrameWidth - origin.X;
        Vector2 position = SpritePosition(screenPos);
        spriteBatch.Draw(texture, position, NPC.frame, drawColor, 0f, origin, NPC.scale,
            left ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        if (Rebuilding)
            Common.UI.RobotRepairAnimation.Draw(spriteBatch, position + new Vector2(0, 15), RepairStatus,
                RobotRepair.Duration - RebuildTicks);
        return false;
    }

    public override void OnSpawn(IEntitySource source)
    {
        previousLife = NPC.life;
        workAreaRadius = Math.Clamp(DefaultWorkRadius, MinimumWorkAreaRadius, MaximumWorkAreaRadius);
        workAreaHeight = Math.Clamp(DefaultWorkAreaHeight, MinimumWorkAreaHeight, MaximumWorkAreaHeight);
        workCenter = NPC.Center.ToTileCoordinates16();
        ClampWorkCenterToWorld();
        patrolDirection = NPC.direction == 0 ? 1 : NPC.direction;
        showWorkArea = RobotConfig.ShowWorkAreaByDefault;
        if (Main.netMode != NetmodeID.MultiplayerClient)
            ChooseIdleWalk();
    }

    public override bool CheckActive() => false;
    public override bool NeedSaving() => true;

    public string CustomDisplayName => string.IsNullOrWhiteSpace(customName) ? NPC.TypeName : customName;
    public string CustomName => customName;
    public Item[] InventoryItems => inventory;
    public bool ShowWorkArea => showWorkArea;
    protected int WorkRadius => workAreaRadius;
    protected int WorkHeight => workAreaHeight;
    public int WorkAreaRadius => workAreaRadius;
    public int WorkAreaHeight => workAreaHeight;
    public Point16 WorkCenter => workCenter;
    public Point16? ActiveJobPosition => currentJob is TJob job ? job.Position : null;

    public override void ModifyTypeName(ref string typeName)
    {
        if (!string.IsNullOrWhiteSpace(customName))
            typeName = customName;
    }

    public void Rename(string name)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            ModPacket packet = Mod.GetPacket();
            packet.Write((byte)VeejaRobotAssistant.PacketType.RenameRobot);
            packet.Write(NPC.whoAmI);
            packet.Write(name.Trim());
            packet.Send();
            return;
        }
        customName = name.Trim();
        NPC.netUpdate = true;
        Log($"Renamed to {CustomDisplayName}.");
    }

    public string ActivitySummary => GetActivityStatusText();
    public string SupplySummary => GetInventoryStatusText();
    public int PendingJobs => QueuedJobCount;
    public bool AutomationEnabled => enabled;

    public void ToggleWorkArea() => showWorkArea = !showWorkArea;

    public void EnableWorkAreaOverlay() => showWorkArea = true;

    public void HideWorkArea() => showWorkArea = false;

    public void MoveWorkArea(int horizontalTiles, int verticalTiles)
    {
        // Each UI press is one tile. Reject arbitrary packet values so a multiplayer client
        // cannot move a robot's work area across the world in one request.
        if ((Math.Abs(horizontalTiles) + Math.Abs(verticalTiles) != 1)
            || Math.Abs(horizontalTiles) > 1 || Math.Abs(verticalTiles) > 1)
            return;

        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            ModPacket packet = Mod.GetPacket();
            packet.Write((byte)VeejaRobotAssistant.PacketType.MoveWorkArea);
            packet.Write(NPC.whoAmI);
            packet.Write(horizontalTiles);
            packet.Write(verticalTiles);
            packet.Send();
            return;
        }

        int minX = WorkRadius + 1;
        int maxX = Main.maxTilesX - WorkRadius - 2;
        int minY = WorkAreaHeight + 1;
        int maxY = Main.maxTilesY - WorkAreaHeight - 2;
        int nextX = Math.Clamp(workCenter.X + horizontalTiles, minX, maxX);
        int nextY = Math.Clamp(workCenter.Y + verticalTiles, minY, maxY);
        if (nextX == workCenter.X && nextY == workCenter.Y)
            return;

        workCenter = new Point16((short)nextX, (short)nextY);
        ResetJobsForRescan();
        Log(Text("Logs.WorkAreaMoved", workCenter.X, workCenter.Y));
        DebugChat(Text("Logs.WorkAreaMoved", workCenter.X, workCenter.Y));
        NotifyPlayer("Messages.WorkAreaMoved", CustomDisplayName, workCenter.X, workCenter.Y);
    }

    public void AdjustWorkAreaSize(int horizontalTiles, int verticalTiles)
    {
        if ((Math.Abs(horizontalTiles) + Math.Abs(verticalTiles) != 1)
            || Math.Abs(horizontalTiles) > 1 || Math.Abs(verticalTiles) > 1)
            return;

        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            ModPacket packet = Mod.GetPacket();
            packet.Write((byte)VeejaRobotAssistant.PacketType.AdjustWorkAreaSize);
            packet.Write(NPC.whoAmI);
            packet.Write(horizontalTiles);
            packet.Write(verticalTiles);
            packet.Send();
            return;
        }

        int maxHorizontalAtCenter = Math.Max(MinimumWorkAreaRadius, Math.Min(MaximumWorkAreaRadius, Math.Min(workCenter.X - 1, Main.maxTilesX - workCenter.X - 2)));
        int maxVerticalAtCenter = Math.Max(MinimumWorkAreaHeight, Math.Min(MaximumWorkAreaHeight, Math.Min(workCenter.Y - 1, Main.maxTilesY - workCenter.Y - 2)));
        int nextRadius = horizontalTiles == 0 ? WorkRadius : Math.Clamp(WorkRadius + horizontalTiles, MinimumWorkAreaRadius, maxHorizontalAtCenter);
        int nextHeight = verticalTiles == 0 ? WorkHeight : Math.Clamp(WorkHeight + verticalTiles, MinimumWorkAreaHeight, maxVerticalAtCenter);
        if (nextRadius == WorkRadius && nextHeight == WorkHeight)
            return;

        workAreaRadius = nextRadius;
        workAreaHeight = nextHeight;
        ResetJobsForRescan();
        Log(Text("Logs.WorkAreaResized", WorkRadius, WorkHeight));
        DebugChat(Text("Logs.WorkAreaResized", WorkRadius, WorkHeight));
        NotifyPlayer("Messages.WorkAreaResized", CustomDisplayName, WorkRadius, WorkHeight);
    }

    private void ResetJobsForRescan()
    {
        // Revalidate terrain and inventory after moving the work area or rebuilding.
        if (currentJob is TJob job) OnJobFinishing(job);
        stuckTimer = noProgressTimer = 0;
        ResetMovementProgress(float.NaN);
        ResetWorkAnimation();
        jobs.Clear();
        currentJob = null;
        activeJobTimer = 0;
        pickupAnimationItemIndex = -1;
        scanTimer = JobScanFrames - 1;
        idleResting = true;
        idleBehaviorTimer = 0;
        NPC.velocity = Vector2.Zero;
        NPC.netUpdate = true;
    }

    private void ClampWorkCenterToWorld()
    {
        int minX = WorkRadius + 1;
        int maxX = Main.maxTilesX - WorkRadius - 2;
        int minY = WorkHeight + 1;
        int maxY = Main.maxTilesY - WorkHeight - 2;
        workCenter = new Point16(
            (short)Math.Clamp(workCenter.X, minX, maxX),
            (short)Math.Clamp(workCenter.Y, minY, maxY));
    }

    public void RestoreFromPackedItem(string name, Item[] packedInventory, bool packedEnabled = true, Item[]? packedOverflow = null, int rebuildTicks = 0, int movementLevel = 1)
    {
        customName = name;
        enabled = packedEnabled;
        MovementLevel = RobotMovement.Clamp(movementLevel);
        RestoreRebuild(rebuildTicks);
        RestoreCapacity(packedInventory.Length);
        if (Rebuilding) RepairLog("rebuild-redeployed");
        for (int i = 0; i < inventory.Length && i < packedInventory.Length; i++)
            inventory[i] = packedInventory[i].Clone();
        if (packedOverflow is not null)
            pendingOverflowItems.AddRange(packedOverflow.Where(item => !item.IsAir).Select(item => item.Clone()));
        NPC.netUpdate = true;
        NotifyPlayer("Messages.RobotDeployed", CustomDisplayName, workCenter.X, workCenter.Y);
        // NPC.NewNPC invokes OnSpawn before the folded item restores the custom name.  Log only
        // after that restore so every entry for this robot uses the same final display name.
        ModContent.GetInstance<RobotRegistry>().Track(this);
        LogDeployed();
    }

    public IReadOnlyList<Item> OverflowItems => pendingOverflowItems;
    public int RebuildTicks { get; private set; }
    private bool Rebuilding => RebuildTicks > 0;
    private string RepairStatus => Text("UI.Rebuilding", (RebuildTicks + 59) / 60);
    public bool Recovering => Rebuilding || NPC.life * 5 < NPC.lifeMax;

    private void RepairLog(string action) =>
        Mod.Logger.Info($"[{ErrorLogName} #{NPC.whoAmI}] {action} pos={NPC.Center.ToTileCoordinates()} " +
            $"hp={NPC.life}/{NPC.lifeMax} rebuildTicks={RebuildTicks} enabled={enabled}");

    public override bool CheckDead()
    {
        // Keep the same NPC slot alive. Only the authority starts or finishes repairs.
        NPC.life = Math.Max(1, NPC.life);
        if (Main.netMode != NetmodeID.MultiplayerClient && !Rebuilding)
        {
            ResetJobsForRescan();
            RestoreRebuild(RobotRepair.Duration);
            RepairLog("disabled");
            NPC.netUpdate = true;
        }
        return false;
    }

    private void RestoreRebuild(int remaining)
    {
        RebuildTicks = Math.Clamp(remaining, 0, RobotRepair.Duration);
        NPC.dontTakeDamage = Rebuilding;
        NPC.noGravity = Rebuilding || Flies;
        if (Rebuilding)
        {
            repairDelay = repairProgress = 0;
            NPC.velocity = Vector2.Zero;
            NPC.life = RobotRepair.RebuildLife(RebuildTicks, NPC.lifeMax);
        }
        previousLife = NPC.life;
    }

    private void AdvanceRebuild(int ticks)
    {
        RestoreRebuild(RebuildTicks - ticks);
        if (!Rebuilding)
        {
            NPC.life = previousLife = NPC.lifeMax;
            ResetJobsForRescan();
            RepairLog("rebuild-complete");
        }
        if (RebuildTicks % 60 == 0 || ticks > 1) NPC.netUpdate = true;
    }

    private int previousLife;
    private int repairDelay;
    private int repairProgress;

    private void TrackDamage()
    {
        if (NPC.life < previousLife)
        {
            repairDelay = 600;
            repairProgress = 0;
        }
        previousLife = NPC.life;
    }

    private void UpdateRepairs()
    {
        // Replace the friendly NPC heal with fractional HP accumulated at 60 ticks/sec.
        NPC.friendlyRegen = 0;
        if (Rebuilding)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                RestoreRebuild(Math.Max(1, RebuildTicks - 1));
            else
                AdvanceRebuild(1);
            return;
        }
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;
        TrackDamage();
        if (NPC.life >= NPC.lifeMax || NPC.life <= 0)
        {
            repairProgress = 0;
            return;
        }
        if (repairDelay > 0)
        {
            repairDelay--;
            return;
        }
        repairProgress += NPC.lifeMax;
        if (repairProgress >= 6000)
        {
            NPC.life = Math.Min(NPC.lifeMax, NPC.life + repairProgress / 6000);
            repairProgress %= 6000;
            previousLife = NPC.life;
            NPC.netUpdate = true;
        }
    }

    public int MovementLevel { get; private set; } = 1;

    public void UpgradeMovement(Player player, int expectedLevel)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !player.active || player.dead ||
            !NPC.active || NPC.life <= 0 || player.Distance(NPC.Center) > 400f ||
            this is FishingSentinelRobot || expectedLevel != MovementLevel || MovementLevel >= RobotMovement.MaxLevel)
            return;

        if (!SpendUpgradeBars(player, MovementLevel)) return;
        MovementLevel++;
        NPC.netUpdate = true;
    }

    protected static bool SpendUpgradeBars(Player player, int level)
    {
        int remaining = RobotMovement.Cost(level);
        if (RobotMovement.Available(player, level) < remaining)
            return false;

        for (int slot = 0; slot < 50 && remaining > 0; slot++)
        {
            Item item = player.inventory[slot];
            if (!RobotMovement.Accepts(item, level))
                continue;
            int used = Math.Min(remaining, item.stack);
            remaining -= used;
            item.stack -= used;
            if (item.stack == 0)
                item.TurnToAir();
            if (Main.netMode == NetmodeID.Server)
                Network.SyncSlot(player, slot);
        }
        return true;
    }

    public void Repair(Player player)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !player.active || player.dead || !NPC.active ||
            NPC.life <= 0 || NPC.life >= NPC.lifeMax || player.Distance(NPC.Center) > 400f)
            return;

        int slot = RobotRepair.FindBar(player);
        if (slot < 0)
            return;
        Item bar = player.inventory[slot];
        if (--bar.stack == 0)
            bar.TurnToAir();
        if (Rebuilding)
            AdvanceRebuild(RobotRepair.BarCredit);
        else
        {
            TrackDamage();
            NPC.life = Math.Min(NPC.lifeMax, NPC.life + (NPC.lifeMax + 3) / 4);
            previousLife = NPC.life;
        }
        RepairLog($"manual-repair player={player.whoAmI}");
        NPC.netUpdate = true;
        if (Main.netMode == NetmodeID.Server)
            Network.SyncSlot(player, slot);
    }

    protected virtual bool Flies => false;
    protected float TravelSpeed => 1.25f * RobotMovement.Percent(MovementLevel) / 100f;

    public override void AI()
    {
        if (Flies && Main.netMode != NetmodeID.MultiplayerClient)
            NPC.velocity = Vector2.Zero;
        UpdateRepairs();
        RunAutomationAI();
        if (Main.netMode != NetmodeID.MultiplayerClient)
        {
            float pause = !enabled || Recovering || interactionWasOpen ? 1 : 0;
            if (NPC.ai[2] != pause)
            {
                NPC.ai[2] = pause;
                NPC.netUpdate = true;
            }
        }
        UpdateAnimation();
    }

    protected virtual bool PauseForInteraction => true;
    private void RunAutomationAI()
    {
        NPC.timeLeft = 750;
        if (Rebuilding) return;
        ReleasePendingOverflowItems();
        // Keep the robot still while its dialogue or storage is open so players can interact reliably.
        bool dialogueOpen = Main.netMode != NetmodeID.Server && Main.LocalPlayer.talkNPC == NPC.whoAmI;
        bool storageOpen = Main.netMode != NetmodeID.Server && Common.UI.RobotManagementSystem.IsOpenFor(NPC.whoAmI);
        if (Recovering)
        {
            NPC.velocity.X = 0f;
            return;
        }
        if (PauseForInteraction && (dialogueOpen || storageOpen))
        {
            NPC.velocity.X = 0f;
            // This is deliberately throttled: it makes a genuine interaction pause visible in
            // the debug log without turning an idle robot into a log flood.
            if (!interactionWasOpen || ++interactionPauseLogTimer >= 300)
            {
                interactionWasOpen = true;
                interactionPauseLogTimer = 0;
                Log($"Automation paused for player interaction ({(storageOpen ? "storage" : "dialogue")}).");
            }
            return;
        }

        interactionWasOpen = false;
        interactionPauseLogTimer = 0;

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
            Mod.Logger.Error($"[{ErrorLogName} #{NPC.whoAmI}] Paused after an unexpected automation error.", exception);
        }
    }

    // Scan only when idle, then execute a stable nearest-first queue. World changes
    // invalidate a job instead of retrying forever.
    private void RunServerAI()
    {
        // Nearby drops behave like vanilla player pickups: items visibly fly toward the robot
        // and are only transferred after reaching it. Distant drops still become walk-to jobs.
        AttractNearbyItems();

        // A compact heartbeat makes it clear in the debug log whether this NPC is still receiving
        // AI ticks, without producing the per-frame noise that hid earlier movement faults.
        if (++aiHeartbeatTimer >= 300)
        {
            aiHeartbeatTimer = 0;
            Log($"AI heartbeat: position={NPC.Center.ToTileCoordinates().X},{NPC.Center.ToTileCoordinates().Y}; active={DescribeJob(currentJob)}; queued={jobs.Count}; idleResting={idleResting}.");
        }

        if (currentJob is null && jobs.Count == 0 && ++scanTimer >= JobScanFrames)
        {
            scanTimer = 0;
            DiscoverJobs();
        }

        if (currentJob is null && jobs.Count > 0)
            SelectNearestJob();

        if (currentJob is TJob job)
        {
            // A malformed item/tile state must never hold the sole active-job slot forever.
            // This is a last-resort guard; normal walking, chopping, and pickup work finish far sooner.
            if (++activeJobTimer >= 1200)
            {
                Log($"Timed out after 20s while executing {DescribeJob(job)}; discarded the job and resumed patrol.");
                FinishJob(job, false);
                return;
            }
            ExecuteJob(job);
            return;
        }

        activeJobTimer = 0;
        ResetWorkAnimation();
        IdlePatrol();
    }

    private void SelectNearestJob()
    {
        // Nearest-target routing is predictable and inexpensive in these work areas.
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
        activeJobTimer = 0;
        LogJobSelected(currentJob.Value);
    }

    protected void AnimatePickup(TJob job)
    {
        if (!IsValidPickupIndex(job.ItemIndex))
        {
            pickupAnimationItemIndex = -1;
            FinishJob(job, false);
            return;
        }

        if (pickupAnimationItemIndex != job.ItemIndex)
        {
            pickupAnimationItemIndex = job.ItemIndex;
            Log($"Reached pickup item #{job.ItemIndex}; beginning item attraction.");
            OnPickupAnimationStarted(job.ItemIndex);
        }

        Item item = Main.item[job.ItemIndex];
        if (!AttractItem(item, out float distance) || distance > ItemAbsorbRange)
            return;

        bool completed = TryStorePickup(job.ItemIndex);
        if (completed)
            PlayPickupEffects();

        pickupAnimationItemIndex = -1;
        FinishJob(job, completed);
    }

    private void AttractNearbyItems()
    {
        for (int itemIndex = 0; itemIndex < Main.maxItems; itemIndex++)
        {
            if (!IsValidPickupIndex(itemIndex))
                continue;

            Item item = Main.item[itemIndex];
            if (!CanStore(item) || !AttractItem(item, out float distance) || distance > ItemAbsorbRange)
                continue;

            if (TryStorePickup(itemIndex))
                PlayPickupEffects();
        }
    }

    private bool AttractItem(Item item, out float distance)
    {
        Vector2 offset = NPC.Center - item.Center;
        distance = offset.Length();
        if (distance > ItemAttractionRange
            || !Collision.CanHitLine(item.position, item.width, item.height, NPC.position, NPC.width, NPC.height))
            return false;

        item.noGrabDelay = 0;
        float speed = MathHelper.Lerp(5f, 15f, 1f - distance / ItemAttractionRange);
        Vector2 targetVelocity = offset.SafeNormalize(Vector2.Zero) * speed;
        item.velocity = Vector2.Lerp(item.velocity, targetVelocity, 0.3f);
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncItem, number: item.whoAmI);
        return true;
    }

    private void PlayPickupEffects()
    {
        SoundEngine.PlaySound(SoundID.Grab, NPC.Center);
        for (int i = 0; i < 8; i++)
        {
            Dust dust = Dust.NewDustPerfect(NPC.Center, DustID.TintableDustLighted, Main.rand.NextVector2Circular(1.5f, 1.5f), 0, new Color(151, 215, 255), 0.8f);
            dust.noGravity = true;
        }
    }

    protected void FinishJob(TJob job, bool completed)
    {
        // A target can be altered by the player, growth, or another mod while waiting in the queue.
        // Either result consumes the job, preventing duplicate execution and an infinite retry loop.
        ResetWorkAnimation();
        OnJobFinishing(job);
        Log(JobFinishedMessage(job, completed));
        DebugChat(Text($"{LogKeyPrefix}.{(completed ? "Completed" : "Discarded")}", DescribeJob(job)));
        currentJob = null;
        activeJobTimer = 0;
        NPC.netUpdate = true;
    }

    protected virtual void IdlePatrol()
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
            OnIdleRestStarted();
            NPC.netUpdate = true;
            return;
        }

        if (Flies)
        {
            NPC.velocity.X = Math.Clamp(idleTargetX - NPC.Center.X, -TravelSpeed, TravelSpeed);
            NPC.direction = NPC.spriteDirection = patrolDirection;
            if (NPC.collideX) idleBehaviorTimer = 0;
        }
        else
            MoveToward(new Vector2(idleTargetX, workCenter.Y * 16), float.PositiveInfinity);
    }

    private void ChooseIdleWalk(bool preferOppositeDirection = false)
    {
        float left = (workCenter.X - WorkRadius) * 16f;
        float right = (workCenter.X + WorkRadius) * 16f;
        patrolDirection = preferOppositeDirection ? -patrolDirection : (Main.rand.NextBool() ? 1 : -1);
        float maximumDistance = Main.rand.Next(4, WorkRadius + 1) * 16f;
        idleTargetX = MathHelper.Clamp(NPC.Center.X + patrolDirection * maximumDistance, left, right);
        // If the selected side is already at the boundary, walk toward a random point on the other side instead.
        if (Math.Abs(idleTargetX - NPC.Center.X) < 8f)
            idleTargetX = MathHelper.Clamp(NPC.Center.X - patrolDirection * maximumDistance, left, right);
        patrolDirection = NPC.Center.X <= idleTargetX ? 1 : -1;
        idleResting = false;
        idleBehaviorTimer = Main.rand.Next(IdleWalkMinimum, IdleWalkMaximum + 1);
        OnIdleWalkChosen();
        NPC.netUpdate = true;
    }

    protected void MoveToward(Vector2 target, float verticalReach)
    {
        float targetX = target.X;
        ResetWorkAnimation();
        float horizontalDistance = targetX - NPC.Center.X;
        if (Math.Abs(horizontalDistance) <= TaskReachHorizontalDistance && Math.Abs(target.Y - NPC.Center.Y) <= verticalReach)
        {
            NPC.velocity.X = 0f;
            stuckTimer = 0;
            noProgressTimer = 0;
            ResetMovementProgress(targetX);
            return;
        }

        int desiredDirection = navigation.Direction(NPC, target, TaskReachHorizontalDistance, verticalReach, out bool jump);
        if (desiredDirection != 0)
            NPC.direction = NPC.spriteDirection = desiredDirection;
        NPC.velocity.X = desiredDirection * TravelSpeed;

        if (++movementLogTimer >= 60)
        {
            movementLogTimer = 0;
            string job = currentJob is TJob active ? DescribeJob(active) : "patrol";
            Log($"Moving {job}: x gap={horizontalDistance:0}px, position={NPC.Center.ToTileCoordinates().X},{NPC.Center.ToTileCoordinates().Y}, collision={NPC.collideX}.");
        }

        if ((jump || NPC.collideX && desiredDirection != 0) && NPC.velocity.Y == 0f)
        {
            NPC.velocity.Y = -5f;
            stuckTimer++;
        }
        else
        {
            stuckTimer = 0;
        }

        // Do not count vertical jumping as route progress.  It previously reset this counter
        // while a robot repeatedly jumped into a wall, leaving it vibrating at the patrol edge.
        float distanceToTarget = Math.Abs(horizontalDistance);
        if (Math.Abs(targetX - lastMovementTargetX) > 2f)
        {
            lastMovementTargetX = targetX;
            lastHorizontalDistance = distanceToTarget;
            noProgressTimer = 0;
        }
        else if (distanceToTarget < lastHorizontalDistance - 0.25f)
        {
            lastHorizontalDistance = distanceToTarget;
            noProgressTimer = 0;
        }
        else
        {
            noProgressTimer++;
        }

        if (stuckTimer >= 45 || noProgressTimer >= 90)
        {
            bool wasExecutingJob = currentJob is not null;
            // Never relocate a visible NPC to recover from terrain.  An unreachable task is
            // discarded at the robot's actual position, then it resumes a natural patrol.
            NPC.velocity = Vector2.Zero;
            stuckTimer = 0;
            noProgressTimer = 0;
            movementLogTimer = 0;
            ResetMovementProgress(float.NaN);
            Log($"Movement stalled while {(wasExecutingJob ? DescribeJob(currentJob) : "patrolling")}; {(wasExecutingJob ? "discarded the unreachable job and resumed patrol" : "reversing patrol direction")}.");
            if (wasExecutingJob)
                OnMovementStuck();
            ChooseIdleWalk(preferOppositeDirection: !wasExecutingJob);
        }
    }

    private void ResetMovementProgress(float targetX)
    {
        lastMovementTargetX = targetX;
        lastHorizontalDistance = float.MaxValue;
    }

    protected int CountItem(int type) => inventory.Where(item => !item.IsAir && item.type == type).Sum(item => item.stack);

    // Keep any remainder in the world. A stale client-side drop can be picked up twice.
    protected int StoreWorldItem(int index)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return 0;
        Item item = Main.item[index];
        int before = item.stack;
        Common.InventoryTransfer.Store(inventory, item);
        int moved = before - item.stack;
        if (moved <= 0) return 0;
        if (item.stack == 0)
        {
            item.TurnToAir();
            item.active = false;
        }
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncItem, number: index);
        return moved;
    }

    protected bool CanStore(Item item)
    {
        int remaining = item.stack;
        foreach (Item slot in inventory)
            if (!slot.IsAir && slot.type == item.type && slot.prefix == item.prefix && ItemLoader.CanStack(slot, item))
                remaining -= Math.Max(0, slot.maxStack - slot.stack);
        remaining -= inventory.Count(slot => slot.IsAir) * item.maxStack;
        return remaining <= 0;
    }

    protected bool HasFreeStorage() => inventory.Any(slot => slot.IsAir || slot.stack < slot.maxStack);

    protected void RemoveOne(int type)
    {
        Item? item = inventory.FirstOrDefault(slot => !slot.IsAir && slot.type == type && slot.stack > 0);
        if (item is null)
            return;
        if (--item.stack == 0)
            item.TurnToAir();
    }

    public override bool CanChat() => true;
    public override string GetChat() => GetStatusText();

    public string GetStatusText()
    {
        if (Rebuilding) return CustomDisplayName + " · " + RepairStatus;
        string state = Language.GetTextValue(enabled
            ? "Mods.VeejaRobotAssistant.Dialogue.Working"
            : "Mods.VeejaRobotAssistant.Dialogue.Paused");
        return Text("Dialogue.StatusCard", CustomDisplayName, state, GetActivityStatusText(),
            workCenter.X, workCenter.Y, WorkRadius, WorkHeight, QueuedJobCount, GetInventoryStatusText());
    }

    public ref Item GetInventoryItem(int slot) => ref inventory[slot];

    public override void SetChatButtons(ref string button, ref string button2)
    {
        button = Language.GetTextValue("Mods.VeejaRobotAssistant.UI.Storage");
        button2 = Language.GetTextValue("Mods.VeejaRobotAssistant.UI.Recall");
    }

    public override void OnChatButtonClicked(bool firstButton, ref string shop)
    {
        if (firstButton)
        {
            if (Main.netMode == NetmodeID.SinglePlayer)
            {
                ModContent.GetInstance<Common.UI.RobotManagementSystem>().Open(NPC.whoAmI);
            }
            else
            {
                Network.Request($"{NPC.whoAmI} status");
                Main.npcChatText = Language.GetTextValue("Mods.VeejaRobotAssistant.Messages.MultiplayerHelp", NPC.whoAmI);
            }
            return;
        }

        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            ModPacket packet = Mod.GetPacket();
            packet.Write((byte)VeejaRobotAssistant.PacketType.RecallRobot);
            packet.Write(NPC.whoAmI);
            packet.Send();
        }
        else
        {
            PackUp(Main.LocalPlayer.GetSource_GiftOrReward());
        }
    }

    // The authoritative queue lives on the server; clients report the last synced count.
    protected int QueuedJobCount => Main.netMode == NetmodeID.MultiplayerClient ? syncedJobCount : jobs.Count;

    protected static bool DebugLogging => ModContent.GetInstance<RobotAssistantClientConfig>().EnableDebugLogging;
    protected static RobotAssistantClientConfig RobotConfig => ModContent.GetInstance<RobotAssistantClientConfig>();
    protected virtual int JobScanFrames => RobotConfig.ScanIntervalSeconds * 60;

    protected void Log(string message)
    {
        if (ModContent.GetInstance<RobotAssistantClientConfig>().EnableDebugLogging)
            Mod.Logger.Info($"[{CustomDisplayName} #{NPC.whoAmI}] {message}");
    }

    protected void DebugChat(string message)
    {
        if (Main.netMode != NetmodeID.Server && ModContent.GetInstance<RobotAssistantClientConfig>().EnableDebugLogging)
            Main.NewText($"[{CustomDisplayName} #{NPC.whoAmI}] {message}", Color.LightSkyBlue);
    }

    protected void NotifyPlayer(string key, params object[] args)
    {
        if (Main.netMode != NetmodeID.Server)
            Main.NewText(Text(key, args), Color.LightGreen);
    }

    protected static string Text(string key, params object[] args) => Language.GetTextValue($"Mods.VeejaRobotAssistant.{key}", args);

    public void PackUp(IEntitySource source)
    {
        if (!NPC.active || Main.netMode == NetmodeID.MultiplayerClient)
            return;
        ReleasePendingOverflowItems();
        if (pendingOverflowItems.Count > 0)
        {
            Mod.Logger.Warn($"[{ErrorLogName} #{NPC.whoAmI}] Recall deferred because migration overflow could not be dropped safely.");
            return;
        }
        if (!TryDropPackedRemote(source))
        {
            Mod.Logger.Warn($"[{ErrorLogName} #{NPC.whoAmI}] Recall failed to create a folded item. Robot retained.");
            return;
        }
        NPC.active = false;
        ModContent.GetInstance<RobotRegistry>().Forget(DeploymentId);
        RepairLog("recall");
        NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
    }

    public override void SaveData(TagCompound tag)
    {
        tag["deploymentId"] = DeploymentId;
        tag["movementLevel"] = MovementLevel;
        tag["robotLife"] = NPC.life;
        tag["repairDelay"] = repairDelay;
        tag["rebuildTicks"] = RebuildTicks;
        tag[CenterTagKey] = workCenter;
        tag["workAreaRadius"] = workAreaRadius;
        tag["workAreaHeight"] = workAreaHeight;
        tag["inventory"] = inventory.Select(ItemIO.Save).ToList();
        if (pendingOverflowItems.Count > 0)
            tag["pendingOverflowItems"] = pendingOverflowItems.Select(ItemIO.Save).ToList();
        tag["patrolDirection"] = patrolDirection;
        tag["enabled"] = enabled;
        tag["idleBehaviorTimer"] = idleBehaviorTimer;
        tag["idleResting"] = idleResting;
        tag["idleTargetX"] = idleTargetX;
        tag["customName"] = customName;
    }

    public override void LoadData(TagCompound tag)
    {
        if (Guid.TryParseExact(tag.GetString("deploymentId"), "N", out Guid id))
            DeploymentId = id.ToString("N");
        if (tag.ContainsKey("robotLife"))
            NPC.life = Math.Clamp(tag.GetInt("robotLife"), 1, NPC.lifeMax);
        previousLife = NPC.life;
        repairDelay = tag.GetInt("repairDelay");
        MovementLevel = RobotMovement.Clamp(tag.GetInt("movementLevel"));
        RestoreRebuild(tag.GetInt("rebuildTicks"));
        workCenter = tag.Get<Point16>(CenterTagKey);
        workAreaRadius = tag.ContainsKey("workAreaRadius") ? tag.GetInt("workAreaRadius") : Math.Clamp(DefaultWorkRadius, MinimumWorkAreaRadius, MaximumWorkAreaRadius);
        workAreaHeight = tag.ContainsKey("workAreaHeight") ? tag.GetInt("workAreaHeight") : Math.Clamp(DefaultWorkAreaHeight, MinimumWorkAreaHeight, MaximumWorkAreaHeight);
        ClampWorkCenterToWorld();
        patrolDirection = tag.ContainsKey("patrolDirection") ? tag.GetInt("patrolDirection") : 1;
        enabled = !tag.ContainsKey("enabled") || tag.GetBool("enabled");
        idleBehaviorTimer = tag.ContainsKey("idleBehaviorTimer") ? tag.GetInt("idleBehaviorTimer") : IdleWalkMinimum;
        idleResting = tag.ContainsKey("idleResting") && tag.GetBool("idleResting");
        idleTargetX = tag.ContainsKey("idleTargetX") ? tag.GetFloat("idleTargetX") : NPC.Center.X;
        customName = tag.ContainsKey("customName") ? tag.GetString("customName") : string.Empty;
        if (Rebuilding) RepairLog("rebuild-loaded");
        IList<TagCompound> savedInventory = tag.GetList<TagCompound>("inventory");
        RestoreCapacity(savedInventory.Count);
        for (int i = 0; i < Math.Min(inventory.Length, savedInventory.Count); i++)
            inventory[i] = ItemIO.Load(savedInventory[i]);
        for (int i = inventory.Length; i < savedInventory.Count; i++)
            pendingOverflowItems.Add(ItemIO.Load(savedInventory[i]));
        if (tag.ContainsKey("pendingOverflowItems"))
            pendingOverflowItems.AddRange(tag.GetList<TagCompound>("pendingOverflowItems").Select(ItemIO.Load));
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((byte)MovementLevel);
        writer.Write((ushort)RebuildTicks);
        writer.Write(workCenter.X);
        writer.Write(workCenter.Y);
        writer.Write(workAreaRadius);
        writer.Write(workAreaHeight);
        writer.Write(patrolDirection);
        writer.Write(enabled);
        writer.Write(idleBehaviorTimer);
        writer.Write(idleResting);
        writer.Write(idleTargetX);
        writer.Write(customName);
        writer.Write(jobs.Count);
        writer.Write(currentJob.HasValue);
        if (currentJob is TJob job)
        {
            writer.Write(job.TypeByte);
            writer.Write(job.Position.X);
            writer.Write(job.Position.Y);
        }
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        MovementLevel = RobotMovement.Clamp(reader.ReadByte());
        RestoreRebuild(reader.ReadUInt16());
        workCenter = new Point16(reader.ReadInt16(), reader.ReadInt16());
        workAreaRadius = reader.ReadInt32();
        workAreaHeight = reader.ReadInt32();
        patrolDirection = reader.ReadInt32();
        enabled = reader.ReadBoolean();
        idleBehaviorTimer = reader.ReadInt32();
        idleResting = reader.ReadBoolean();
        idleTargetX = reader.ReadSingle();
        customName = reader.ReadString();
        syncedJobCount = reader.ReadInt32();
        bool hasJob = reader.ReadBoolean();
        currentJob = hasJob ? ReadJobExtraAI(reader) : null;
        // Clients receive status only; the authoritative queue remains on the server.
        jobs.Clear();
    }

    private void ReleasePendingOverflowItems()
    {
        if (pendingOverflowItems.Count == 0 || Main.netMode == NetmodeID.MultiplayerClient)
            return;

        for (int i = pendingOverflowItems.Count - 1; i >= 0; i--)
        {
            Item item = pendingOverflowItems[i];
            if (item.IsAir || Item.NewItem(NPC.GetSource_FromAI(), NPC.Hitbox, item.type, item.stack) >= 0)
                pendingOverflowItems.RemoveAt(i);
        }
    }
}
