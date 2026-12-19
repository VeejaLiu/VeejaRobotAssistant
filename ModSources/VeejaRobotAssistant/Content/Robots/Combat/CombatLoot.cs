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
        public ulong Lease, Retry, LastProgress;
        public ulong? PlayerSince;
        public float BestDistance;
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

    internal static Vector2 Pull(Vector2 velocity, Vector2 delta, Vector2 robotVelocity)
    {
        // Ease into motion, then slow on approach. Preserve the original drop arc.
        float distance = delta.Length();
        if (distance < .001f) return Vector2.Zero;
        Vector2 direction = delta / distance;
        // Do not brake below the sentinel's receding speed during a fly-by.
        float receding = Math.Max(0f, Vector2.Dot(robotVelocity, direction));
        float speed = Math.Min(10f, distance * .18f + receding);
        return Vector2.Lerp(velocity, direction * speed, .19f);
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
        return !PlayerPriority(item, drop, now);
    }

    private static bool PlayerPriority(Item item, Drop drop, ulong now)
    {
        foreach (Player player in Main.ActivePlayers)
        {
            if (player.dead || !player.WithinRange(item.Center, 64f)) continue;
            drop.PlayerSince ??= now;
            return now - drop.PlayerSince.Value < 60;
        }
        drop.PlayerSince = null;
        return false;
    }

    internal static bool NeedsApproach(Item item, CombatSentinel robot, ulong now) =>
        item.wet || (drops.TryGetValue(item, out var drop) && drop.Collector == robot &&
            now - drop.LastProgress >= 30);

    // Leave enough range for the magnet to keep its lock through a turn.
    internal static bool CanMoveOn(Item item, CombatSentinel robot, ulong now) =>
        drops.TryGetValue(item, out var drop) && drop.Collector == robot &&
        !item.wet && now - drop.LastProgress < 30 &&
        Vector2.DistanceSquared(item.Center, robot.NPC.Center) <= 128f * 128f &&
        robot.CanCollect(item);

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
        if (Unavailable(item, age) || PlayerPriority(item, drop, now))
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
                float distanceSquared = Vector2.DistanceSquared(item.Center, npc.Center);
                if (distanceSquared > best || !candidate.CanCollect(item)) continue;
                best = distanceSquared;
                drop.Collector = candidate;
            }
            if (drop.Collector == null) return;
            drop.BestDistance = float.MaxValue;
        }
        else if (!drop.Collector.CanCollect(item) ||
            Vector2.DistanceSquared(drop.Collector.NPC.Center, item.Center) > Range * Range)
        {
            drop.Collector = null;
            return;
        }

        Vector2 delta = drop.Collector.NPC.Center - item.Center;
        float distance = delta.Length();
        if (distance < drop.BestDistance - 4f)
        {
            drop.BestDistance = distance;
            drop.LastProgress = now;
        }
        if (distance > Contact && !item.Hitbox.Intersects(drop.Collector.NPC.Hitbox))
        {
            item.velocity = Pull(item.velocity, delta, drop.Collector.NPC.velocity);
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
    // A coin resting flush against the floor has no spare pixel for rounding.
    private static bool ClearPull(Item item, Vector2 point)
    {
        Vector2 delta = point - item.Center;
        int steps = Math.Max(1, (int)MathF.Ceiling(delta.Length() / 4f));
        for (int i = 0; i <= steps; i++)
            if (Collision.SolidCollision(item.position + delta * (i / (float)steps), item.width, item.height))
                return false;
        return true;
    }

    internal bool CanCollect(Item item) =>
        NPC.active && ReferenceEquals(NPC.ModNPC, this) && initialized && phaseTicks <= 0 &&
        !Kit.Disabled && Kit.AutoLoot && Kit.HasLootSpace(item) &&
        (Collision.CanHitLine(item.position, item.width, item.height, NPC.position, NPC.width, NPC.height) ||
            (item.wet && ClearPull(item, NPC.Center)));
}
