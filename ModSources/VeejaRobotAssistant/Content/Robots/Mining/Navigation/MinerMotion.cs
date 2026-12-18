using System;
using VeejaRobotAssistant.Common.UI;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace VeejaRobotAssistant.Content.Robots.Mining;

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
        do
        {
            int x = (int)Math.Round(m.Position.X / 16) - 1;
            if (m.Position.X < (goal.X + 1) * 16) x = (int)Math.Floor(m.Position.X / 16);
            if (m.Position.X > (goal.X + 1) * 16) x = (int)Math.Ceiling(m.Position.X / 16) - 2;
            if (!Walk(m, new Point(x, goal.Y))) return false;
            if (x == goal.X) return true;
        } while (m.TravelRemaining > 0);
        return false;
    }

#if VEEJA_DEV
    private static bool Logging => Developer.MiningLogging;

    // Sample high-volume tile events before constructing their messages.
    private readonly System.Collections.Generic.Dictionary<string, int> logSamples = new();
    private readonly System.Collections.Generic.HashSet<string> recentLogs = new();
    private int logWindow, suppressed;

    private bool Sample(string kind)
    {
        if (!Logging) return false;
        if (logSamples.TryGetValue(kind, out int next) && tick < next)
        {
            suppressed++;
            return false;
        }
        logSamples[kind] = tick + 60;
        return true;
    }

    private bool LogOnce(string message)
    {
        if (!Logging) return false;
        if (tick >= logWindow)
        {
            if (suppressed > 0)
                Mod.Logger.Info($"[Mining] tick={tick} log-summary suppressed={suppressed}");
            recentLogs.Clear();
            suppressed = 0;
            logWindow = tick + 300;
        }
        if (recentLogs.Count < 1024 && recentLogs.Add(message)) return true;
        suppressed++;
        return false;
    }

    private void StationLog(string message)
    {
        if (LogOnce(message)) Mod.Logger.Info($"[Mining] tick={tick} desk={Desk} shaft={Mouth} {message}");
    }

    private void Trace(Miner m, string message)
    {
        if (!Logging) return;
        int split = message.IndexOf(' ');
        ReadOnlySpan<char> kind = message.AsSpan(0, split < 0 ? message.Length : split);
        if (kind is not ("manual-recall" or "unloaded" or "return" or "assign" or "emergency-recall") &&
            !LogOnce($"{Fleet.IndexOf(m)} {message}")) return;
        Mod.Logger.Info($"[Mining] tick={tick} miner={Fleet.IndexOf(m)+1} pos={m.Position.ToTileCoordinates()} {message}");
    }

#else
    private static bool Logging => false;
    private static bool Sample(string kind) => false;
    [System.Diagnostics.Conditional("VEEJA_DEV")]
    private void StationLog(string message) { }
    [System.Diagnostics.Conditional("VEEJA_DEV")]
    private void Trace(Miner m, string message) { }

#endif
    private void Obstacle(Miner m, Point p, string category, string reason)
    {
        string key = $"{category}/{reason}@{p}";
        if (m.LastIssue == key) return;
        m.LastIssue = key;
#if VEEJA_DEV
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
#endif
    }

    private void PassageBlocked(Miner m, Point cell, string reason)
    {
        Obstacle(m, cell, "retry", reason);
        if (m.Job is Route route)
        {
            // Let other jobs run before dispatching another miner to this same blockage.
            route.PassageRetryAt = tick + 600;
            Release(m);
        }
        m.Returning = true;
        m.RecoveryCell = null;
        m.RecoveryAttempts = 0;
        m.DrillTarget = null;
        m.SeekOtherWork = false;
        if (++m.PassageFailures >= 6)
        {
            // Keep the actual cargo stacks. The normal dock loop handles unloading and full storage.
            Trace(m, $"emergency-recall reason={reason} attempts={m.PassageFailures} blocked={cell}");
            Release(m);
            m.Trail.Clear();
            m.AccessPath = null;
            m.AccessStep = -1;
            m.Position = Home;
            m.PassageFailures = m.RetryAt = m.NextReturnSearch = 0;
            m.ReturnLiquid = null;
            m.Status = "Returning";
            return;
        }
        m.Status = "Stalled";
        m.RetryAt = tick + 60;
        if (!Running || !m.Trail.TryPeek(out Point anchor) ||
            m.Position.X % 16 != 0 || m.Position.Y % 16 != 0) return;
        Point here = new((int)m.Position.X / 16 - 1, (int)m.Position.Y / 16 - 1);
        // Retrace pops the last reached cell. A new transfer must start at the actual position.
        if (Math.Abs(anchor.X - here.X) + Math.Abs(anchor.Y - here.Y) > 1 ||
            !ClearForMiner(here.X, here.Y)) return;
        if (anchor != here) m.Trail.Push(here);
        m.SeekOtherWork = true;
    }

    // Every step is between adjacent, validated 2x2 footprints.
    private bool Walk(Miner m, Point cell)
    {
        Vector2 target = cell.ToWorldCoordinates(16, 16);
        Vector2 delta = target - m.Position;
        if (tick < m.RetryAt) return false;
        if (m.Trail.Count > 0 && Math.Abs(delta.X) <= 16.1f && Math.Abs(delta.Y) <= 16.1f &&
            RecoverPassage(m, cell)) return false;
        if (delta == Vector2.Zero)
        {
            // Transfer and return paths can start with the current waypoint.
            if (m.TravelRemaining > 0) m.TravelRemaining--;
            return true;
        }
        if (Math.Abs(delta.X) > 16.1f || Math.Abs(delta.Y) > 16.1f ||
            (delta.X != 0 && delta.Y != 0) || !WorldGen.InWorld(cell.X, cell.Y, 4) ||
            !OpenPassage(cell, delta.X < 0 ? -1 : 1))
        {
            PassageBlocked(m, cell, "passage-obstructed");
            return false;
        }
        if (m.LastIssue != null && m.LastIssue.StartsWith("retry/", StringComparison.Ordinal))
        {
            Trace(m, $"moving again after={m.LastIssue}");
            m.LastIssue = null;
        }
        if (m.Status == "Stalled") m.Status = m.Returning ? "Returning" : "Switching";
        bool climbing = delta.Y != 0;
        if (!climbing) m.Facing = Math.Sign(delta.X);
        m.Motion = climbing ? 2 : 1;
#if VEEJA_DEV
        if (Accelerated)
        {
            if (m.TravelRemaining == 0) return false;
            m.TravelRemaining--;
            m.MoveCredit = 0;
            m.PassageFailures = 0;
            if (Main.netMode == NetmodeID.SinglePlayer && Main.mapEnabled)
                RobotExploration.RecordStep(m, m.Position.ToTileCoordinates(), target.ToTileCoordinates());
            m.Position = target;
            return true;
        }
#endif
        float speed = (climbing ? 1.25f : 1.6f) * MoveSpeed(movement);
        // Carry fractional travel through consecutive steps, never through a wait.
        if (m.LastMoveTick == tick - 1) speed += m.MoveCredit;
        m.LastMoveTick = tick;
        m.MoveCredit = 0;
        if (delta.LengthSquared() <= speed * speed)
        {
            m.PassageFailures = 0;
            m.MoveCredit = Math.Min(15f, speed - delta.Length());
            m.Position = target;
            return true;
        }
        m.Position += Vector2.Normalize(delta) * speed;
        return false;
    }

    private bool Approach(Miner m, Route route, Point face)
    {
        int before;
        do
        {
            before = m.TravelRemaining;
            if (ApproachStep(m, route, face)) return true;
        } while (m.TravelRemaining > 0 && m.TravelRemaining < before &&
            m.Job == route && !m.Returning && m.PendingLoot.Count == 0 && m.GatherQueue.Count == 0);
        return false;
    }

    private bool ApproachStep(Miner m, Route route, Point face)
    {
        Point goal = route.Detour is LakeBypass path ? PassageCell(path.Stand) :
            route.Auxiliary ? PassageCell(new(route.Offset, route.StandDepth)) :
            route.Side == 0 ? PassageCell(new(0, MainStandDepth)) :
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
                    Trace(m, $"transfer-replan reason=missing-rope cell={waypoint}");
                    PassageBlocked(m, waypoint, "missing-rope");
                }
                else if (StepThroughMine(m, at, waypoint) && m.Transfer != null)
                {
                    m.Transfer.Dequeue();
                    if (at != waypoint) GatherInPassing(m, waypoint);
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
        int before;
        do
        {
            before = m.TravelRemaining;
            if (RetraceStep(m)) return true;
        } while (m.TravelRemaining > 0 && m.TravelRemaining < before);
        return false;
    }

    private bool WaitForReturnFlow(Miner m, Point next)
    {
        if (!WorldGen.InWorld(next.X, next.Y, 4)) return false;
        int amount = 0;
        for (int dx = 0; dx < ShaftWidth; dx++)
        for (int dy = 0; dy < 2; dy++)
        {
            Tile tile = Main.tile[next.X + dx, next.Y + dy];
            if (tile.LiquidType == LiquidID.Lava) amount = Math.Max(amount, (int)tile.LiquidAmount);
        }
        if (amount == 0)
        {
            m.ReturnLiquid = null;
            return false;
        }
        if (amount > 32) return false;
        if (m.ReturnLiquid != next)
        {
            m.ReturnLiquid = next;
            m.ReturnLiquidUntil = tick + 300;
            Trace(m, $"return-lava-wait cell={next} amount={amount} until={m.ReturnLiquidUntil}");
        }
        if (tick >= m.ReturnLiquidUntil) return false;
        m.RetryAt = Math.Min(tick + 30, m.ReturnLiquidUntil);
        return true;
    }

    private bool RetraceStep(Miner m)
    {
        if (m.ReturnSearch is { } pending && PlanReturn(m, pending.Start, pending.Blocked) == null) return false;
        if (m.Trail.Count == 0) return true;
        Point next = m.Trail.Peek();
        if (tick < m.RetryAt) return false;
        if (m.Position != next.ToWorldCoordinates(16, 16) && WaitForReturnFlow(m, next)) return false;
        if (tick >= m.NextReturnSearch && !ClearForMiner(next.X, next.Y) &&
            m.Position.X % 16 == 0 && m.Position.Y % 16 == 0)
        {
            Point here = new((int)m.Position.X / 16 - 1, (int)m.Position.Y / 16 - 1);
            m.NextReturnSearch = tick + 60;
            if (next != here)
            {
                bool? found = PlanReturn(m, here, blocked: true);
                if (found == null) return false;
                if (found.Value) next = m.Trail.Peek();
            }
        }
        if (Walk(m, next))
        {
            m.ReturnLiquid = null;
            m.Trail.Pop();
        }
        return m.Trail.Count == 0;
    }
}
