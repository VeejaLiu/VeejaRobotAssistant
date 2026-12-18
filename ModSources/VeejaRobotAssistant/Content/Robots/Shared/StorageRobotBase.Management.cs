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

public abstract partial class StorageRobotBase<TJob> where TJob : struct, ISentinelJob
{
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
        inventory = packedInventory.Select(item => item.Clone()).ToArray();
        if (Rebuilding) RepairLog("rebuild-redeployed");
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
    private string RepairStatus => Text("UI.Rebuilding", RobotRepair.Seconds(RebuildTicks));
    public bool Recovering => Rebuilding || NPC.life * 5 < NPC.lifeMax;

#if VEEJA_DEV
    private void RepairLog(string action) =>
        Log($"[{ErrorLogName} #{NPC.whoAmI}] {action} pos={NPC.Center.ToTileCoordinates()} " +
            $"hp={NPC.life}/{NPC.lifeMax} rebuildTicks={RebuildTicks} enabled={enabled}");

#else
    [System.Diagnostics.Conditional("VEEJA_DEV")]
    private void RepairLog(string action) { }

#endif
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

    private bool TryPay(Player player, int level, int expectedLevel) =>
        Main.netMode != NetmodeID.MultiplayerClient && player.active && !player.dead &&
        NPC.active && NPC.life > 0 && player.WithinRange(NPC.Center, 400f) &&
        level == expectedLevel && UpgradeBars.TrySpend(player, level);

    public void UpgradeMovement(Player player, int expectedLevel)
    {
        if (!SupportsMovementUpgrade || !TryPay(player, MovementLevel, expectedLevel)) return;
        MovementLevel++;
        UpgradeApplied();
    }

    public bool UpgradeCargo(Player player, int expectedLevel)
    {
        if (!TryPay(player, CargoLevel, expectedLevel)) return false;
        inventory = RobotCargo.Resize(inventory, RobotCargo.Capacity(CargoLevel + 1));
        UpgradeApplied();
        return true;
    }

    private void UpgradeApplied()
    {
        NPC.netUpdate = true;
        ModContent.GetInstance<RobotRegistry>().Track(this);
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
}
