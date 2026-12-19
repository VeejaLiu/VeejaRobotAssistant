using System;
using Microsoft.Xna.Framework;
using Terraria;
using VeejaRobotAssistant.Common.Navigation;

namespace VeejaRobotAssistant.Content.Robots.Combat;

public sealed partial class CombatSentinel
{
    private const float SearchRadius = 40 * 16;
    private Item? sweepTarget;
    private ulong nextSearch, deadline;
    private bool returning;

    private void ReleaseTarget(ulong retry = 0)
    {
        if (sweepTarget != null) CombatLoot.Release(sweepTarget, this, retry);
        sweepTarget = null;
        nextSearch = 0;
    }

    private void EndSweep()
    {
        ReleaseTarget();
        returning = false;
    }

    // Find room for the chassis while keeping a clear corridor for the smaller item.
    private Vector2 PickupPoint(Item item)
    {
        Vector2 center = item.Center;
        Vector2 above = center - new Vector2(0, NPC.height / 2f + 4);
        if (ClearAt(above) && ClearPull(item, above))
            return above;

        float y = MathF.Floor((center.Y + item.height * .5f) / 16f) * 16f - 16f;
        Vector2? fallback = null;
        int side = NPC.Center.X < center.X ? -1 : 1;
        for (int radius = 16; radius <= CombatLoot.Range - 16; radius += 16)
        {
            Vector2 top = above - new Vector2(0, radius);
            if (ClearAt(top) && ClearPull(item, top))
                return top;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector2 point = new(center.X - sign * side * radius, y);
                if (!ClearAt(point) || !ClearPull(item, point)) continue;
                fallback ??= point;
                if (FlightNavigator.Clear(NPC.Center, point, NPC.width, NPC.height))
                    return point;
            }
        }
        return fallback ?? above;
    }

    internal bool SweepLoot(Player player, Vector2 home, bool escort, ulong now)
    {
        // Keep an escort below the emergency teleport distance, even on the way back.
        bool leaving = escort && (player.velocity.LengthSquared() > 9f ||
            Vector2.DistanceSquared(player.Center, NPC.Center) > 448 * 448);
        if (!Kit.AutoLoot || leaving)
        {
            ReleaseTarget();
            nextSearch = now + 15;
        }

        bool Eligible(Item item)
        {
            Vector2 offset = item.Center - home;
            if (Kit.Mode == CombatMode.Patrol)
                offset.X -= Math.Clamp(offset.X, -Kit.PatrolTiles * 16, Kit.PatrolTiles * 16);
            return offset.LengthSquared() <= SearchRadius * SearchRadius &&
                CombatLoot.CanSeek(item, this, now);
        }

        if (sweepTarget != null && (!Eligible(sweepTarget) || now >= deadline))
            ReleaseTarget(now >= deadline ? now + 300 : 0);

        // Release only the flight reservation. Each drop keeps its own magnet lock.
        if (sweepTarget != null && CombatLoot.CanMoveOn(sweepTarget, this, now))
            ReleaseTarget();

        if (sweepTarget == null && now >= nextSearch)
        {
            nextSearch = now + 12;
            float best = SearchRadius * SearchRadius;
            foreach (Item item in Main.ActiveItems)
            {
                float d = Vector2.DistanceSquared(item.Center, NPC.Center);
                if (d > best || !Eligible(item)) continue;
                // Nearby visible drops already fly to us without a trip.
                if (d <= CombatLoot.Range * CombatLoot.Range && CanCollect(item) &&
                    !CombatLoot.NeedsApproach(item, this, now)) continue;
                best = d;
                sweepTarget = item;
            }
            if (sweepTarget != null)
            {
                returning = true;
                deadline = now + 240;
                NPC.netUpdate = true;
            }
        }
        if (!returning) return false;

        Vector2 goal = home;
        if (sweepTarget is Item target)
        {
            CombatLoot.Reserve(target, this, now);
            Vector2 delta = target.Center - NPC.Center;
            bool visible = CanCollect(target);
            bool close = CombatLoot.NeedsApproach(target, this, now);
            if (visible && !close)
                goal = NPC.Center + delta.SafeNormalize(Vector2.Zero) * Math.Max(0, delta.Length() - 160f);
            else if (visible && FlightNavigator.Clear(NPC.Center, target.Center, NPC.width, NPC.height))
                goal = NPC.Center + delta.SafeNormalize(Vector2.Zero) * Math.Max(0, delta.Length() - 32f);
            else
                goal = PickupPoint(target);
            if (escort && Vector2.DistanceSquared(goal, player.Center) > 440 * 440)
                goal = player.Center + (goal - player.Center).SafeNormalize(Vector2.Zero) * 440;
        }
        else if (Vector2.DistanceSquared(home, NPC.Center) < 16 && NPC.velocity.LengthSquared() < 1)
        {
            EndSweep();
            NPC.netUpdate = true;
            return false;
        }

        if (!flight.TryStep(NPC, Bound(goal), out Vector2 waypoint))
        {
            if (sweepTarget == null)
            {
                EndSweep();
                return false;
            }
            ReleaseTarget(now + 180);
            waypoint = NPC.Center;
        }

        // Limit acceleration in both axes so changing targets never flips velocity instantly.
        Vector2 desired = (waypoint - NPC.Center) * .085f;
        float speed = leaving ? 13f : Kit.Tier == 3 ? 8f : 6.5f;
        if (desired.LengthSquared() > speed * speed)
            desired = desired.SafeNormalize(Vector2.Zero) * speed;
        Vector2 change = (desired - NPC.velocity) * .26f;
        NPC.velocity += change.LengthSquared() > .64f ? change.SafeNormalize(Vector2.Zero) * .8f : change;
        if (Math.Abs(NPC.velocity.X) > .5f) facing = Math.Sign(NPC.velocity.X);
        return true;
    }
}
