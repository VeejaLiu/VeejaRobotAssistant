using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using VeejaRobotAssistant.Common.Configs;

namespace VeejaRobotAssistant.Content.Mining;

public sealed partial class MiningStation
{
    private Point Parking(Miner m)
    {
        int remaining = Fleet.IndexOf(m);
        if (remaining <= 0 || room == null) return Dock;
        bool left = true, right = true;
        for (int distance = 1; distance <= 16 && (left || right); distance++)
        {
            Point a = new(Dock.X - distance, Dock.Y), b = new(Dock.X + distance, Dock.Y);
            left &= room.Contains(a) && Ground(a) && ClearForMiner(a.X, a.Y);
            right &= room.Contains(new Point(b.X + 1, b.Y)) && Ground(b) && ClearForMiner(b.X, b.Y);
            if (distance % 2 != 0) continue;
            if (right && --remaining == 0) return b;
            if (left && --remaining == 0) return a;
        }
        return Dock;
    }

    internal bool Docked(Miner m) => m.AccessPath == null && m.Trail.Count == 0 &&
        (m.Position == Home || m.Position == Parking(m).ToWorldCoordinates(16, 16));

    private bool WalkFloor(Miner m, Point goal)
    {
        int x = (int)Math.Round(m.Position.X / 16) - 1;
        if (m.Position.X < (goal.X + 1) * 16) x = (int)Math.Floor(m.Position.X / 16);
        if (m.Position.X > (goal.X + 1) * 16) x = (int)Math.Ceiling(m.Position.X / 16) - 2;
        return Walk(m, new Point(x, goal.Y)) && x == goal.X;
    }

    private static bool Logging => Automation.FastMiningTest ||
        ModContent.GetInstance<RobotAssistantClientConfig>().EnableDebugLogging;

    private void StationLog(string message)
    {
        if (Logging) Mod.Logger.Info($"[Mining] tick={tick} desk={Desk} shaft={Mouth} {message}");
    }

    private void Trace(Miner m, string message)
    {
        if (!Logging) return;
        Mod.Logger.Info($"[Mining] tick={tick} miner={Fleet.IndexOf(m)+1} pos={m.Position.ToTileCoordinates()} {message}");
    }

    private void Obstacle(Miner m, Point p, string category, string reason)
    {
        string key = $"{category}/{reason}@{p}";
        if (m.LastIssue == key) return;
        m.LastIssue = key;
        if (!Logging) return;
        Trace(m, $"obstacle={key} job={m.Job?.Side}/{m.Job?.Level} progress={m.Job?.Completed} target={m.DrillTarget} " +
            $"rope={Automation.Rope} lights={Automation.Lights} bridge={Automation.Bridge} track={Automation.Track}");
        for (int y = p.Y - 1; y <= p.Y + 1; y++)
        for (int x = p.X - 1; x <= p.X + 1; x++)
        {
            if (!WorldGen.InWorld(x, y, 1)) continue;
            Tile t = Main.tile[x, y];
            if (!t.HasTile && !Unsafe(t) && t.LiquidAmount == 0) continue;
            string name = !t.HasTile ? "air" : t.TileType < TileID.Count ? TileID.Search.GetName(t.TileType) :
                TileLoader.GetTile(t.TileType)?.FullName ?? "unknown";
            Trace(m, $"sample=({x},{y}) tile={name} id={t.TileType} " +
                $"wall={t.WallType} liquid={t.LiquidType}/{t.LiquidAmount} wire={t.RedWire || t.BlueWire || t.GreenWire || t.YellowWire} " +
                $"actuator={t.HasActuator} protected={room?.Protects(new Point(x,y))}");
        }
    }

    // Every step is between adjacent, validated 2x2 footprints. Never snap through an obstruction.
    private bool Walk(Miner m, Point cell)
    {
        Vector2 target = cell.ToWorldCoordinates(16, 16);
        Vector2 delta = target - m.Position;
        if (tick < m.RetryAt) return false;
        if (m.Trail.Count > 0 && Math.Abs(delta.X) <= 16.1f && Math.Abs(delta.Y) <= 16.1f &&
            RecoverPassage(m, cell)) return false;
        if (delta == Vector2.Zero) return true;
        if (Math.Abs(delta.X) > 16.1f || Math.Abs(delta.Y) > 16.1f ||
            (delta.X != 0 && delta.Y != 0) || !WorldGen.InWorld(cell.X, cell.Y, 4) ||
            !OpenPassage(cell, delta.X < 0 ? -1 : 1))
        {
            Obstacle(m, cell, "retry", "passage-obstructed");
            m.Status = "Stalled";
            m.RetryAt = tick + 60;
            return false;
        }
        if (m.LastIssue != null && m.LastIssue.StartsWith("retry/", StringComparison.Ordinal))
        {
            Trace(m, $"moving again after={m.LastIssue}");
            m.LastIssue = null;
        }
        bool climbing = delta.Y != 0;
        if (!climbing) m.Facing = Math.Sign(delta.X);
        m.Motion = climbing ? 2 : 1;
        float speed = (climbing ? 1.25f : 1.6f) * MoveMultiplier;
        // Carry fractional travel through consecutive steps, never through a wait.
        if (m.LastMoveTick == tick - 1) speed += m.MoveCredit;
        m.LastMoveTick = tick;
        m.MoveCredit = 0;
        if (delta.LengthSquared() <= speed * speed)
        {
            m.MoveCredit = Math.Min(15f, speed - delta.Length());
            m.Position = target;
            return true;
        }
        m.Position += Vector2.Normalize(delta) * speed;
        return false;
    }

    private bool Approach(Miner m, Route route, Point face)
    {
        Point goal = route.Auxiliary ? PassageCell(new(route.Offset, route.StandDepth)) :
            route.Side == 0 ? new(face.X, face.Y - 2) :
            new(face.X + (route.Direction < 0 ? 1 : -2), face.Y - 1);
        int entryY = goal.Y;
        if (m.Trail.Count == 0) m.Trail.Push(new Point(Mouth.X, Mouth.Y - 2));
        Point at = m.Trail.Peek();
        if (m.Transfer != null)
        {
            if (m.Transfer.TryPeek(out Point waypoint))
            {
                m.Status = "Switching";
                bool lostRope = waypoint.X != Mouth.X && waypoint.Y != at.Y &&
                    !HasClimbingRope(waypoint, waypoint.Y - at.Y);
                if (lostRope)
                {
                    // Release only the reservation. Pending drops remain live in the world.
                    Trace(m, $"transfer-replan reason=missing-rope cell={waypoint}");
                    Release(m);
                }
                else if (StepThroughMine(m, at, waypoint) && m.Transfer != null)
                {
                    m.Transfer.Dequeue();
                    if (at != waypoint) GatherInPassing(m, waypoint);
                }
                else if (m.Transfer != null && m.Status == "Stalled" && m.PendingLoot.Count == 0)
                {
                    Trace(m, $"transfer-replan reason=obstructed cell={waypoint}");
                    Release(m);
                }
                return false;
            }
            m.Transfer = null;
            m.Switching = false;
        }
        // Retain the shared part of the shaft trail for the eventual trip home.
        if (m.Switching)
        {
            m.Status = "Switching";
            if (!Walk(m, at)) return false;
            if (at.X != Mouth.X || at.Y > entryY)
            {
                m.Trail.Pop();
                return false;
            }
            m.Switching = false;
            return false;
        }
        if (at == goal) return !RecoverPassage(m, at);
        if (route.Auxiliary && (at.X != goal.X || Math.Abs(at.Y - goal.Y) != 1 ||
            !HasClimbingRope(goal, goal.Y - at.Y)))
        {
            Release(m);
            return false;
        }
        int destinationY = at.X == goal.X ? goal.Y : entryY;
        Point next = at.Y != destinationY ? new(at.X, at.Y + Math.Sign(destinationY - at.Y)) :
            new(at.X + Math.Sign(goal.X - at.X), at.Y);
        if (StepThroughMine(m, at, next)) GatherInPassing(m, next);
        return false;
    }

    private bool StepThroughMine(Miner m, Point at, Point next)
    {
        if (next == at) return Walk(m, at);
        if (next.X != Mouth.X && next.Y == at.Y && !Ground(next) && !Ladder(next) && !CrossesRopeShaft(next))
        {
            Point floor = new(next.X < at.X ? next.X : next.X + 1, next.Y + 2);
            Tile support = Main.tile[floor.X, floor.Y];
            if (Automation.Bridge && ExcavatedFloor(floor) && (!support.HasTile || Decoration(support.TileType) || Salvageable(support.TileType)))
            {
                RepairFloor(m, floor);
                return false;
            }
            Block(m, new Point(next.X, next.Y + 2), "missing-floor");
            return false;
        }
        if (!Walk(m, next)) return false;
        // Erase loops at a previously visited cell so retracing never repeats
        // an entire tour of the mine.
        if (m.Trail.Contains(next))
            while (m.Trail.Peek() != next) m.Trail.Pop();
        else m.Trail.Push(next);
        return true;
    }

    private bool Retrace(Miner m)
    {
        if (m.Trail.Count == 0) return true;
        if (Walk(m, m.Trail.Peek())) m.Trail.Pop();
        return m.Trail.Count == 0;
    }
}
