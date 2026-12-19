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
    protected int CountItem(int type) => inventory.Where(item => !item.IsAir && item.type == type).Sum(item => item.stack);

    // Keep any remainder in the world. A stale client-side drop can be picked up twice.
    protected int StoreWorldItem(int index)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return 0;
        Item item = Main.item[index];
        int before = item.stack;
        Common.InventoryTransfer.StoreCargo(inventory, item);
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
        RobotCargo.Save(tag, inventory, pendingOverflowItems, "pendingOverflowItems");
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
        inventory = RobotCargo.Load(tag, pendingOverflowItems, "pendingOverflowItems");
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((byte)MovementLevel);
        writer.Write((byte)inventory.Length);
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
        inventory = RobotCargo.Resize(inventory, RobotCargo.ReadSize(reader));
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
