using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using VeejaRobotAssistant.Common.UI;

namespace VeejaRobotAssistant.Content.Robots.Combat;

public sealed class CombatFormation : ModSystem
{
    private readonly List<CombatSentinel> escorts = new();
    private readonly List<Vector2> occupied = new();

    public override void PreUpdateNPCs()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            CombatSentinel.Arrange(Main.LocalPlayer, escorts, occupied);
            return;
        }

        // Assign each player's escorts independently. A later player must not
        // clear an earlier group's destinations, including when standing together.
        foreach (NPC npc in Main.ActiveNPCs)
            if (npc.ModNPC is CombatSentinel robot) robot.ResetFormation();
        foreach (Player player in Main.ActivePlayers)
            if (!player.dead) CombatSentinel.Arrange(player, escorts, occupied);
    }

    public override void OnWorldUnload()
    {
        escorts.Clear();
        occupied.Clear();
    }
}

public sealed partial class CombatSentinel
{
    private const int Spacing = 48;
    private const int BodyWidth = 32, BodyHeight = 30;
    private Vector2? formationHome;
    private Vector2? lastSlot;
    internal void ResetFormation() => formationHome = null;
    private static readonly Vector2[] Slots = BuildSlots();

    // Symmetric pairs in world space keep escorts from swapping sides on turns.
    private static Vector2[] BuildSlots()
    {
        List<Vector2> slots = new();
        for (int ring = 1; ring <= 6; ring++)
        {
            for (int height = 0; height < ring; height++)
            {
                int x = (ring - height) * Spacing;
                slots.Add(new(-x, -height * Spacing - 8));
                slots.Add(new(x, -height * Spacing - 8));
            }
            slots.Add(new(0, -ring * Spacing));
            slots.Add(new(0, ring * Spacing));
            for (int height = 1; height < ring; height++)
            {
                int x = (ring - height) * Spacing;
                slots.Add(new(-x, height * Spacing));
                slots.Add(new(x, height * Spacing));
            }
        }
        return slots.ToArray();
    }

    private static bool Available(Vector2 center, Vector2 point, List<Vector2> occupied)
    {
        foreach (Vector2 other in occupied)
            if (Vector2.DistanceSquared(other, point) < 42 * 42) return false;
        return !Collision.SolidCollision(point - new Vector2(BodyWidth, BodyHeight) * .5f, BodyWidth, BodyHeight) &&
            Collision.CanHitLine(center, 1, 1, point, 1, 1);
    }

    private static Vector2 SlotPoint(Vector2 center, Vector2 offset)
    {
        // Center vertical slots on the tile grid to fit two-wide shafts.
        if (offset.X == 0) center.X = MathF.Round(center.X / 16f) * 16f;
        return Bound(center + offset);
    }

    internal static bool FindDeployment(Player player, out Vector2 position)
    {
        List<Vector2> occupied = new();
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.ModNPC is not CombatSentinel robot) continue;
            occupied.Add(npc.Center);
            if (robot.Kit.Mode != CombatMode.Escort) occupied.Add(robot.Anchor);
            if (robot.formationHome is Vector2 home) occupied.Add(home);
        }
        position = Bound(player.Center - new Vector2(0, 14));
        if (Available(player.Center, position, occupied)) return true;
        foreach (Vector2 offset in Slots)
        {
            position = SlotPoint(player.Center, offset);
            if (Available(player.Center, position, occupied)) return true;
        }
        position = Bound(player.Center);
        return Available(player.Center, position, occupied);
    }

    internal static void Arrange(Player player, List<CombatSentinel> escorts, List<Vector2> occupied)
    {
        escorts.Clear();
        occupied.Clear();
        var menu = Main.dedServ ? null : ModContent.GetInstance<CombatManagementSystem>();
        // Reserve paused and stationary units before assigning movable escorts.
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.ModNPC is not CombatSentinel robot) continue;
            if (Main.netMode == NetmodeID.Server && robot.FollowName != player.name)
            {
                if (Vector2.DistanceSquared(npc.Center, player.Center) < 352 * 352)
                    occupied.Add(npc.Center);
                if (robot.formationHome is Vector2 destination) occupied.Add(destination);
                continue;
            }
            robot.ResetFormation();
            if (robot.Escorting(player) && !robot.Kit.Disabled && player.talkNPC != npc.whoAmI && menu?.IsOpenFor(robot) != true)
                escorts.Add(robot);
            else
            {
                robot.lastSlot = null;
                if (Vector2.DistanceSquared(npc.Center, player.Center) < 352 * 352)
                    occupied.Add(npc.Center);
            }
        }
        if (escorts.Count == 0) return;
        if (escorts.Count == 1 && occupied.Count == 0)
        {
            escorts[0].lastSlot = null;
            return;
        }
        int next = 0;
        foreach (Vector2 offset in Slots)
        {
            Vector2 point = SlotPoint(player.Center, offset);
            if (!Available(player.Center, point, occupied)) continue;
            // Keep existing slots on turns. For a free slot prefer a short move.
            int nearest = next;
            float best = float.MaxValue;
            for (int i = next; i < escorts.Count; i++)
            {
                CombatSentinel unit = escorts[i];
                if (unit.lastSlot == offset) { nearest = i; break; }
                float cost = Vector2.DistanceSquared(point, unit.NPC.Center);
                if (cost < best) { nearest = i; best = cost; }
            }
            (escorts[next], escorts[nearest]) = (escorts[nearest], escorts[next]);
            escorts[next].lastSlot = offset;
            escorts[next++].formationHome = point;
            occupied.Add(point);
            if (next == escorts.Count) return;
        }
        // In a packed passage, hold back instead of teleporting onto another unit.
        for (; next < escorts.Count; next++)
        {
            escorts[next].lastSlot = null;
            escorts[next].formationHome = escorts[next].NPC.Center;
        }
    }

    private void KeepSpacing()
    {
        foreach (NPC other in Main.ActiveNPCs)
        {
            if (other == NPC || other.ModNPC is not CombatSentinel) continue;
            Vector2 delta = NPC.Center - other.Center;
            if (delta.LengthSquared() >= 44 * 44) continue;
            float distance = delta.Length();
            Vector2 normal = distance > .01f ? delta / distance :
                (NPC.whoAmI < other.whoAmI ? -Vector2.UnitX : Vector2.UnitX);
            float closing = Vector2.Dot(NPC.velocity, normal);
            float correction = Math.Min(2f, (44 - distance) * .18f);
            if (closing < correction)
            {
                NPC.velocity += normal * (correction - closing);
                if (closing < -.2f)
                {
                    Vector2 tangent = new(-normal.Y, normal.X);
                    if (ClearAt(NPC.Center + tangent * 8)) NPC.velocity += tangent * .65f;
                }
            }
        }
    }
}
