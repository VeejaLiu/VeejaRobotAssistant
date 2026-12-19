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
using VeejaRobotAssistant.Common.Upgrades;

namespace VeejaRobotAssistant.Content.Robots.Shared;

// The job payload both robots queue: a typed position plus an optional world-item index for pickups.
public interface ISentinelJob
{
    Point16 Position { get; }
    int ItemIndex { get; }
    bool IsPickup { get; }
    byte TypeByte { get; }
}

// Shared implementation for the resident storage robots: paged inventory, job queue,
// patrol/stuck movement, pickup animation, dialogue buttons, persistence, and network sync.
// A subclass supplies its job struct, work scan, and job execution; robot-specific wording
// and localization keys stay in the subclass through the abstract hooks below.
public abstract partial class StorageRobotBase<TJob> : ModNPC, IStorageRobot where TJob : struct, ISentinelJob
{
    public string DeploymentId { get; private set; } = Guid.NewGuid().ToString("N");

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

    protected Item[] inventory = RobotCargo.Resize([], RobotCargo.PageSize);
    public int CargoLevel => inventory.Length / RobotCargo.PageSize;
    public virtual bool SupportsMovementUpgrade => true;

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
#if VEEJA_DEV
    private int aiHeartbeatTimer;
    private Vector2 lastMotionAnchor;
    private ulong lastMotionTick;
    private ulong logWindow;
    private readonly HashSet<string> recentLogs = new();
    private int suppressed;
#endif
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
    string IStorageRobot.CenterKey => CenterTagKey;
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
    protected abstract NetworkText GetActivityMessage();
    protected string GetActivityStatusText() => GetActivityMessage().ToString();
    protected static NetworkText Message(string key, params object[] args) =>
        NetworkText.FromKey("Mods.VeejaRobotAssistant." + key, args);
    public NetworkText ActivityMessage() => Rebuilding ? Message("UI.Rebuilding", RobotRepair.Seconds(RebuildTicks))
        : Recovering ? Message("UI.Recovering") : GetActivityMessage();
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

    private readonly ThrusterLight thruster = new();
    protected virtual Vector3 ExhaustColor => IsWoodlandArt ? ThrusterLight.Amber : ThrusterLight.Mint;
    protected virtual Vector2 ExhaustOffset => new(3, 15);

    public override void PostAI()
    {
        if (Main.dedServ || !Flies || Rebuilding) return;
        Vector2 offset = ExhaustOffset * NPC.scale;
        if (NPC.spriteDirection < 0) offset.X = -offset.X;
        thruster.Emit(NPC, SpritePosition(Vector2.Zero) + offset, ExhaustColor);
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

    public virtual RobotReport Report => Rebuilding ? new(RobotState.Repairing, RepairStatus)
        : Recovering ? new(RobotState.Waiting, Text("UI.Recovering"))
        : new(!enabled ? RobotState.Paused : NPC.velocity.LengthSquared() > .01f ? RobotState.Moving
            : currentJob.HasValue ? RobotState.Working : RobotState.Idle, ActivitySummary);

    public string ActivitySummary => GetActivityStatusText();
    public string SupplySummary => GetInventoryStatusText();
    public int PendingJobs => QueuedJobCount;
    public bool AutomationEnabled => enabled;

    public int MovementLevel { get; private set; } = 1;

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

#if VEEJA_DEV
    protected static bool DebugLogging => ModContent.GetInstance<RobotAssistantClientConfig>().Developer.EnableDebugLogging;
#else
    protected static bool DebugLogging => false;
#endif
    protected static RobotAssistantClientConfig RobotConfig => ModContent.GetInstance<RobotAssistantClientConfig>();
    protected virtual int JobScanFrames => RobotConfig.ScanIntervalSeconds * 60;

    [System.Diagnostics.Conditional("VEEJA_DEV")]
    protected void Log(string message)
    {
#if VEEJA_DEV
        if (!ModContent.GetInstance<RobotAssistantClientConfig>().Developer.MiningLogging) return;
        ulong tick = Main.GameUpdateCount;
        if (tick >= logWindow)
        {
            if (suppressed > 0)
                Mod.Logger.Info($"[{ErrorLogName}] tick={tick} npc={NPC.whoAmI} log-summary suppressed={suppressed}");
            recentLogs.Clear();
            suppressed = 0;
            logWindow = tick + 300;
        }
        if (recentLogs.Count >= 40 || !recentLogs.Add(message))
        {
            suppressed++;
            return;
        }
        Mod.Logger.Info($"[{ErrorLogName}] tick={tick} npc={NPC.whoAmI} pos={NPC.Center.ToTileCoordinates()} {message}");
#endif
    }

    [System.Diagnostics.Conditional("VEEJA_DEV")]
    protected void DebugChat(string message)
    {
#if VEEJA_DEV
        if (Main.netMode != NetmodeID.Server && DebugLogging)
            Main.NewText($"[{CustomDisplayName} #{NPC.whoAmI}] {message}", Color.LightSkyBlue);
#endif
    }

    protected void NotifyPlayer(string key, params object[] args)
    {
        if (Main.netMode != NetmodeID.Server)
            Main.NewText(Text(key, args), Color.LightGreen);
    }

    protected static string Text(string key, params object[] args) => Language.GetTextValue($"Mods.VeejaRobotAssistant.{key}", args);
}
