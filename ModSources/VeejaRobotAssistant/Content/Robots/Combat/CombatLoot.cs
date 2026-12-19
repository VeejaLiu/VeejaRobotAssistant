using System;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace VeejaRobotAssistant.Content.Robots.Combat;

// Track the actual world object, never a reusable world slot or an inventory clone.
public sealed class CombatLoot : GlobalItem
{
    internal const float Range = 14 * 16;
    private const float Contact = 17f;
    private sealed class Drop(int type)
    {
        public readonly int Type = type;
        public int Index = -1;
        public readonly ulong Created = Main.GameUpdateCount;
        public CombatSentinel? Collector, Seeker;
        public ulong Lease, Retry;
    }

    private static readonly ConditionalWeakTable<Item, Drop> drops = new();

    public override void OnSpawn(Item item, IEntitySource source)
    {
        drops.Remove(item);
        if (Main.netMode != NetmodeID.MultiplayerClient &&
            source is EntitySource_Loot { Entity: NPC { friendly: false, townNPC: false } } &&
            !item.IsAir && !ItemID.Sets.IsAPickup[item.type] && !ItemID.Sets.BossBag[item.type])
            drops.Add(item, new Drop(item.type));
    }

    public override void OnStack(Item destination, Item source, int numToTransfer)
    {
        // A stack mixed with a player drop is no longer exclusively enemy loot.
        if (drops.TryGetValue(destination, out _) && !drops.TryGetValue(source, out _))
            drops.Remove(destination);
    }

    internal static Vector2 Pull(Vector2 velocity, Vector2 delta)
    {
        // Ease into motion, then slow on approach. Preserve the original drop arc.
        float distance = delta.Length();
        if (distance < .001f) return Vector2.Zero;
        float speed = Math.Min(10f, distance * .18f);
        return Vector2.Lerp(velocity, delta * (speed / distance), .19f);
    }

    private static bool Unavailable(Item item, ulong age) =>
        age < 30 || item.noGrabDelay > 0 || item.beingGrabbed ||
            (Main.netMode == NetmodeID.Server && item.playerIndexTheItemIsReservedFor != Main.maxPlayers);

    internal static bool CanSeek(Item item, CombatSentinel robot, ulong now)
    {
        if (!drops.TryGetValue(item, out var drop) || !item.active || item.IsAir ||
            item.type != drop.Type || item.instanced || item.favorited || now < drop.Retry ||
            Unavailable(item, now - drop.Created) || !robot.Kit.HasLootSpace(item) ||
            (drop.Collector != null && drop.Collector != robot) ||
            (drop.Lease > now && drop.Seeker != robot)) return false;
        foreach (Player player in Main.ActivePlayers)
            if (!player.dead && player.WithinRange(item.Center, 64f)) return false;
        return true;
    }

    internal static void Reserve(Item item, CombatSentinel robot, ulong now)
    {
        if (!drops.TryGetValue(item, out var drop)) return;
        drop.Seeker = robot;
        drop.Lease = now + 3;
    }

    internal static void Release(Item item, CombatSentinel robot, ulong retry)
    {
        if (!drops.TryGetValue(item, out var drop) || drop.Seeker != robot) return;
        drop.Seeker = null;
        drop.Lease = 0;
        drop.Retry = retry;
    }

    public override void PostUpdate(Item item) => UpdateDrop(item, Main.GameUpdateCount);

    internal void UpdateDrop(Item item, ulong now)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !drops.TryGetValue(item, out Drop? drop)) return;
        if (!item.active || item.IsAir || item.type != drop.Type || item.instanced || item.favorited)
        {
            drops.Remove(item);
            return;
        }
        ulong age = now - drop.Created;
        if (Unavailable(item, age))
        {
            drop.Collector = null;
            return;
        }

        // A freshly spawned world item can still have a stale whoAmI before its first update.
        int index = drop.Index;
        if ((uint)index >= Main.maxItems || !ReferenceEquals(Main.item[index], item))
        {
            index = item.whoAmI;
            if ((uint)index >= Main.maxItems || !ReferenceEquals(Main.item[index], item))
                index = Array.IndexOf(Main.item, item, 0, Main.maxItems);
            if (index < 0) return;
            drop.Index = index;
        }

        // Stagger searches across drops. Keep a valid lock so passing robots never tug in turns.
        if (drop.Collector == null)
        {
            if ((age + (ulong)index) % 6 != 0) return;
            float best = Range * Range;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.ModNPC is not CombatSentinel candidate) continue;
                float distance = Vector2.DistanceSquared(item.Center, npc.Center);
                if (distance > best || !candidate.CanCollect(item)) continue;
                best = distance;
                drop.Collector = candidate;
            }
            if (drop.Collector == null) return;
        }
        else if (!drop.Collector.CanCollect(item) ||
            Vector2.DistanceSquared(drop.Collector.NPC.Center, item.Center) > Range * Range)
        {
            drop.Collector = null;
            return;
        }

        foreach (Player player in Main.ActivePlayers)
            if (!player.dead && player.WithinRange(item.Center, 64f))
            {
                drop.Collector = null;
                return;
            }

        Vector2 delta = drop.Collector.NPC.Center - item.Center;
        if (delta.LengthSquared() > Contact * Contact)
        {
            item.velocity = Pull(item.velocity, delta);
            if (Main.netMode == NetmodeID.Server && age % 6 == 0)
                NetMessage.SendData(MessageID.SyncItem, number: index);
            return;
        }

        Vector2 pickup = item.Center;
        int moved = drop.Collector.Kit.StoreLoot(item);
        drop.Collector = null;
        if (moved <= 0) return;
        if (item.stack <= 0)
        {
            drops.Remove(item);
            item.TurnToAir();
            item.active = false;
        }
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncItem, number: index);
        else
            for (int i = 0; i < 3; i++)
                Dust.NewDustPerfect(pickup, DustID.GoldFlame, -delta * .04f, 120, default, .7f).noGravity = true;
    }
}

public sealed partial class CombatSentinel
{
    internal bool CanCollect(Item item) =>
        NPC.active && ReferenceEquals(NPC.ModNPC, this) && initialized && phaseTicks <= 0 &&
        !Kit.Disabled && Kit.AutoLoot && Kit.HasLootSpace(item) &&
        Collision.CanHitLine(item.position, item.width, item.height, NPC.position, NPC.width, NPC.height);
}
