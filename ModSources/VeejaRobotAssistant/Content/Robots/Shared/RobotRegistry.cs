using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Content.Robots.Fishing;
using VeejaRobotAssistant.Content.Robots.Garden;
using VeejaRobotAssistant.Content.Robots.Woodland;

namespace VeejaRobotAssistant.Content.Robots.Shared;

// A second world record survives loss of the NPC slot. Never serialize every item each tick.
public sealed class RobotRegistry : ModSystem
{
    private sealed class Entry
    {
        internal string Kind = "";
        internal Vector2 Position;
        internal IStorageRobot? Live;
        internal TagCompound Data = new();
        internal bool Seen;
        internal int Retry;

        internal void Capture()
        {
            if (Live is not ModNPC robot)
                return;
            TagCompound snapshot = new();
            robot.SaveData(snapshot);
            Data = snapshot;
        }
    }

    private readonly Dictionary<string, Entry> records = new();

    public override void ClearWorld() => records.Clear();
    public override void PostWorldLoad()
    {
        if (Main.netMode != NetmodeID.MultiplayerClient)
            Reconcile();
    }

    internal void Forget(string id)
    {
        lock (records)
            records.Remove(id);
        Mod.Logger.Info($"[RobotRegistry] Recalled {id}");
    }

    internal void Track(IStorageRobot robot)
    {
        lock (records)
            Register(robot);
    }

    private void Register(IStorageRobot robot)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;
        if (!records.TryGetValue(robot.DeploymentId, out Entry? entry))
        {
            entry = new Entry { Kind = robot.GetType().Name };
            records.Add(robot.DeploymentId, entry);
            Mod.Logger.Info($"[RobotRegistry] Registered {entry.Kind} {robot.DeploymentId}");
        }
        entry.Live = robot;
        entry.Position = robot.NPC.position;
        entry.Seen = true;
        entry.Retry = 0;
    }

    private void Reconcile()
    {
        foreach (Entry entry in records.Values)
            entry.Seen = false;
        foreach (NPC npc in Main.ActiveNPCs)
            if (npc.ModNPC is IStorageRobot robot)
                Register(robot);
        foreach (Entry entry in records.Values)
        {
            if (entry.Seen || entry.Live == null)
                continue;
            // The old ModNPC still owns its inventory even if the slot has been reused.
            entry.Capture();
            Mod.Logger.Warn($"[RobotRegistry] Missing {entry.Kind} {entry.Live.DeploymentId} at {entry.Position}");
            entry.Live = null;
        }
    }

    public override void SaveWorldData(TagCompound tag)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;
        lock (records)
            WriteRegistry(tag);
    }

    private void WriteRegistry(TagCompound tag)
    {
        Reconcile();
        List<TagCompound> saved = new();
        foreach (Entry entry in records.Values)
        {
            entry.Capture();
            saved.Add(new TagCompound
            {
                ["kind"] = entry.Kind, ["x"] = entry.Position.X, ["y"] = entry.Position.Y,
                ["data"] = entry.Data
            });
        }
        if (saved.Count > 0)
            tag["robots"] = saved;
    }

    public override void LoadWorldData(TagCompound tag)
    {
        foreach (TagCompound saved in tag.GetList<TagCompound>("robots"))
        {
            TagCompound data = saved.GetCompound("data");
            string kind = saved.GetString("kind");
            if (kind is not (nameof(GardenSentinelRobot) or nameof(WoodlandSentinelRobot) or nameof(FishingSentinelRobot)) ||
                !Guid.TryParseExact(data.GetString("deploymentId"), "N", out Guid id))
                continue;
            records.TryAdd(id.ToString("N"), new Entry
            {
                Kind = kind, Position = new Vector2(saved.GetFloat("x"), saved.GetFloat("y")), Data = data
            });
        }
    }

    public override void PostUpdateNPCs()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;
        lock (records)
            RecoverMissing();
    }

    private void RecoverMissing()
    {
        // Wait until world loading has finished, then prefer every surviving NPC over its backup.
        Reconcile();
        foreach (var pair in records)
        {
            Entry entry = pair.Value;
            if (entry.Seen || entry.Retry-- > 0)
                continue;
            entry.Retry = 300;
            bool garden = entry.Kind == nameof(GardenSentinelRobot);
            bool fishing = entry.Kind == nameof(FishingSentinelRobot);
            Vector2 position = entry.Position;
            if (!WorldGen.InWorld((int)(position.X / 16), (int)(position.Y / 16), 2))
                position = entry.Data.Get<Point16>(garden ? "farmCenter" : fishing ? "fishingCenter" : "forestCenter").ToWorldCoordinates();
            if (!WorldGen.InWorld((int)(position.X / 16), (int)(position.Y / 16), 2))
                continue;
            int type = garden ? ModContent.NPCType<GardenSentinelRobot>() :
                fishing ? ModContent.NPCType<FishingSentinelRobot>() : ModContent.NPCType<WoodlandSentinelRobot>();
            int slot = NPC.NewNPC(new EntitySource_Misc("RobotRegistry"), (int)position.X, (int)position.Y, type);
            if (slot < 0 || slot >= Main.maxNPCs)
                continue;
            NPC npc = Main.npc[slot];
            try
            {
                npc.position = position;
                npc.ModNPC.LoadData(entry.Data);
                if (npc.ModNPC is not IStorageRobot restored || restored.DeploymentId != pair.Key)
                    throw new InvalidOperationException("Robot identity mismatch");
                Register(restored);
                npc.netUpdate = true;
                Mod.Logger.Info($"[RobotRegistry] Restored {entry.Kind} {pair.Key} at {position}");
            }
            catch (Exception error)
            {
                npc.active = false;
                Mod.Logger.Error($"[RobotRegistry] Failed to restore {pair.Key}, retaining snapshot.", error);
            }
        }
    }
}
