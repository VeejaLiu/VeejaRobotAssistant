using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Common.Navigation;
using VeejaRobotAssistant.Content.Robots.Shared;

namespace VeejaRobotAssistant.Content.Robots.Mining;

public sealed partial class MiningStation
{
    private void RememberProgress()
    {
        foreach (Route r in Routes)
        {
            if (r.Auxiliary) continue;
            var key = r.Key;
            progress[key] = Math.Max(r.Done, progress.GetValueOrDefault(key));
            if (r.Beyond.Count > 0)
            {
                if (!stretches.TryGetValue(key, out var extra)) stretches[key] = extra = new();
                extra.UnionWith(r.Beyond);
            }
            if (stretches.TryGetValue(key, out var saved))
                saved.RemoveWhere(d => d <= progress[key]);
        }
    }

    private void RestoreProgress()
    {
        foreach (Route r in Routes)
        {
            if (r.Auxiliary) continue;
            r.Done = Math.Clamp(progress.GetValueOrDefault(r.Key), 0, Limit(r));
            if (stretches.TryGetValue(r.Key, out var extra))
                r.Beyond.UnionWith(extra.Where(d => d > r.Done && d <= Reach));
            while (r.Beyond.Remove(r.Done + 1)) r.Done++;
        }
        BindBypasses();
    }

    internal void Plan(bool preserveProgress = false)
    {
        holdForStart = false;
        if (Mouth != Point.Zero && Depth > MaxDepth(Mouth))
        {
            int limit = MaxDepth(Mouth);
            StationLog($"depth-limited requested={Depth} max={limit} bottomExclusive={BottomLimit}");
            Depth = limit;
            Running = false;
        }
        deferredOre.Clear();
        if (preserveProgress) RememberProgress();
        else
        {
            progress.Clear();
            stretches.Clear();
            bypasses.Clear();
            sideDescent = false;
            repairAt = -1;
        }
        foreach (var m in Fleet)
        {
            Release(m);
            m.SeekOtherWork = false;
            if (m.AccessPath != null) m.Returning = true;
        }
        var shortShafts = Routes.Where(r => preserveProgress && r.ShortShaft).ToArray();
        CancelDispatch();
        bypassPending = false;
        obstacleChecks.Clear();
        ClearTaskPool();
        Routes.Clear();
        Routes.Add(new Route(0, 0));
        for (int level = Interval; level <= Depth; level += Interval)
        {
            Routes.Add(new Route(level, -1));
            Routes.Add(new Route(level, 1));
        }
        ropeSegments.Clear();
        linkRows.Clear();
        for (int offset = RopeSpacing; offset <= Reach; offset += RopeSpacing)
        for (int level = Interval; level <= Depth; level += Interval)
        for (int x = -offset; x <= offset; x += 2 * offset)
        {
            Route segment = new(level, 0, x);
            ropeSegments.Add((x, level), segment);
            Routes.Add(segment);
        }
        foreach (Route shaft in shortShafts) AddShortShaft(shaft.Offset, shaft.Level, shaft.LinkEnd, shaft.LinkTarget);
        if (preserveProgress) RestoreProgress();
    }

    private void Release(Miner m)
    {
        if (dispatcher == m) CancelDispatch();
        m.DispatchDue = false;
        m.ReturnSearch = null;
        m.ClaimedTorch = null;
        if (m.Job != null)
        {
            WakeDispatch();
            if (m.Job.Waiting == SupplyNeed.None) m.Job.SiteTask = null;
            m.Job.Owner = null;
            if (m.Job.Side == 0 && !m.Job.Auxiliary) m.Job.Cursor = 0;
            m.Job.Inward = false;
        }
        m.Transfer = null;
        m.DrillTime = 0;
        m.DrillTarget = null;
        m.Job = null;
        m.Switching = false;
        ClearVein(m);
        while (m.GatherQueue.TryDequeue(out var entry)) reservedGatherables.Remove(entry.Cell);
        m.GatherSeen.Clear();
        m.GatherScan = null;
        m.FloorRepairs.Clear();
        m.PendingLoot.Clear();
        m.WaterFace = null;
        m.BackSteps = 0;
        m.CutTarget = null;
        m.SeepFace = null;
        m.WaterCheckAt = 0;
        m.SandFace = null;
        m.SettleUntil = 0;
    }

    private void ClearVein(Miner m)
    {
        m.VeinSeal = null;
        while (m.Vein.TryDequeue(out Point p)) reservedOre.Remove(p);
        m.DrillPath.Clear();
        m.LoggedOreSkips.Clear();
        m.Scanned = null;
    }

    internal int Limit(Route r) => r.Auxiliary ? SegmentEnd(r) - SegmentStart(r) : r.Side == 0 ? ShaftEnd(0) : Reach;

    internal bool PlanComplete()
    {
        int end = ShaftEnd(0);
        return !Repairing && Routes.All(r => r.Level > end || r.Auxiliary && !Automation.Rope || r.Done >= Limit(r));
    }

    private static int SiteSignature(Route route)
    {
        HashCode h = new();
        Point p = route.ProblemLocation;
        if (!WorldGen.InWorld(p.X, p.Y, 2)) return 0;
        for (int x = p.X - 1; x <= p.X + 1; x++)
        for (int y = p.Y - 1; y <= p.Y + 1; y++)
        {
            Tile t = Main.tile[x,y];
            h.Add(t.HasTile ? t.TileType : -1);
            h.Add(t.WallType);
            h.Add(t.IsActuated);
            h.Add(t.HasActuator);
            h.Add(t.RedWire || t.GreenWire || t.BlueWire || t.YellowWire);
            h.Add(t.LiquidAmount);
            h.Add(t.LiquidType);
        }
        return h.ToHashCode();
    }

    internal int RetryObstacles(bool force)
    {
        int skipped = 0;
        foreach (var r in WorkRecords)
        {
            if (r.Obstacle == null || r.ProblemKey == "BypassOutside") continue;
            if (!force && r.ObstacleSignature is int old && SiteSignature(r) == old)
            {
                skipped++;
                continue;
            }
            r.Obstacle = null;
            r.RetryPower = int.MaxValue;
        }
        ClearTaskPool();
        StationLog($"retry-obstacles force={force} unchanged={skipped}");
        return skipped;
    }

    private bool NeedsRope(Route route)
    {
        if (route.Direction != 0 || !Automation.Rope) return false;
        Point face = Face(route);
        if (!WorldGen.InWorld(face.X, face.Y, 12)) return false;
        Tile t = Main.tile[face.X, face.Y];
        return !t.HasTile || !RopeTile(t.TileType);
    }

    private void CheckObstacles()
    {
        if (tick % 60 == 1 && obstacleChecks.Count == 0)
            foreach (Route r in WorkRecords)
                if (r.Obstacle != null) obstacleChecks.Enqueue(r);
        for (int n = 0; n < 16 && obstacleChecks.TryDequeue(out Route? r); n++)
        {
            if (r.Obstacle == null) continue;
            if (r.ObstacleSignature is int old && SiteSignature(r) != old)
            {
                r.Obstacle = null;
                r.RetryPower = int.MaxValue;
                WakeDispatch();
                continue;
            }
            if (r.ProblemKey == "NeedGoldKey" && RoomKey(ItemID.GoldenKey) != null ||
                r.ProblemKey == "NeedShadowKey" && RoomKey(ItemID.ShadowKey) != null ||
                r.ProblemKey == "NoLightSite" && HasLight(r.LightFace, r.LightDirection, upward: r.LightUpward))
            {
                r.Obstacle = null;
                r.ProblemKey = null;
                WakeDispatch();
                continue;
            }
            // The flow can drain after the initial observation window.
            if (r.BlockReason == "lake-protected" &&
                r.ProblemKey is "LakeProtected" or "BypassUnavailable" &&
                !IsLake(r.ProblemLocation))
            {
                r.Obstacle = null;
                r.ProblemKey = null;
                r.LavaFace = null;
                WakeDispatch();
                StationLog($"lake-recheck cleared={r.ProblemLocation} level={r.Level} side={r.Side}");
            }
            if (!r.FloodRisk || r.Obstacle is not Point p || WouldFlood(p) || FallingInlet(p) != null) continue;
            r.Obstacle = null;
            r.FloodRisk = false;
            WakeDispatch();
            StationLog($"water-barrier cleared at={p} level={r.Level} side={r.Side}");
        }
    }

    public override void PostUpdateWorld()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        returnNodes = 1024;
        ClosePassedDoors();
        if (!Installed) return;
        if (dispatcher != null && (!Running || dispatcher.Job != null || dispatcher.Returning && !dispatcher.SeekOtherWork))
            CancelDispatch();
        if (Running && Automation.Rope && tick % (tick < sleepUntil ? 300 : 60) == 0)
        {
            if (tick % 300 == 0 && dispatch == null && tick >= sleepUntil)
            {
                TryReturnForOre();
                bypassPending = true;
            }
            InspectSideShafts();
        }
        if (Running && Automation.PreventFlooding && tick % 60 == 0) InspectShaft();
        if (legacy)
        {
            // Old outposts used an NPC in place of the furniture. Return the computer once.
            int id = Item.NewItem(new Terraria.DataStructures.EntitySource_Misc("MiningUpgrade"),
                (int)Home.X, (int)Home.Y, 16, 16, ModContent.ItemType<MiningComputer>());
            if (id < Main.maxItems) legacy = false;
        }
        if (tick++ % 60 == 0)
        {
            MiningTerminal.Ensure(this);
            bool valid = CheckRoom(Running);
            if (valid && PendingStacks > 0) UnloadCargo(pending);
            // Reloading in fast test mode suspends movement, not delivery at the dock.
            if (valid)
                foreach (Miner parked in Fleet)
                {
                    if ((!holdForStart && (parked.Returning || parked.Job != null)) ||
                        !parked.Cargo.Any(item => !item.IsAir) || !Docked(parked)) continue;
                    UnloadCargo(parked.Cargo);
                    if (parked.Cargo.Any(item => !item.IsAir))
                    {
                        parked.Returning = true;
                        parked.Status = "DepotFull";
                    }
                    else
                    {
                        if (parked.Status == "DepotFull") parked.Status = "Idle";
                        Trace(parked, $"unloaded parked=true held={holdForStart}");
                    }
                }
            if (Running && valid) Running = ValidateMouth(Mouth);
        }
        if (Running) CheckObstacles();
        else if (dispatcher != null) CancelDispatch();
        if (holdForStart) return;
        foreach (var m in Fleet)
        {
            m.Motion = 0;
            m.FrameTick++;
            m.TravelRemaining = TravelBudget;
            if (m.Trail.Count > 0 && m.FrameTick % 3 == 0 && m.PendingLoot.Count == 0)
                CollectNearby(m);
            Route? alternate = null;
            if (m.SeekOtherWork)
            {
                if (Running && m.Job == null && m.Cargo.Any(item => item.IsAir) && !TryDispatch(m, out alternate)) continue;
                if (dispatcher == m) CancelDispatch();
                m.SeekOtherWork = false;
                if (alternate != null)
                {
                    Trace(m, $"passage-reassign level={alternate.Level} side={alternate.Side} offset={alternate.Offset}");
                    m.Returning = false;
                    m.Status = "Switching";
                    m.RetryAt = 0;
                }
            }
            if (!Running || m.Returning)
            {
                if (!Running && m.Job != null) Release(m);
                if (!m.Returning && !Docked(m)) ReturnHome(m, "paused");
                if (!Retrace(m) || !FollowAccess(m, true)) continue;
                // Delivery starts at the dock even if the final walk to parking takes longer.
                bool parked = WalkFloor(m, Parking(m));
                if (m.Status == "DepotFull" && tick % 30 != 0) continue;
                bool carrying = m.Cargo.Any(i => !i.IsAir);
                if (carrying) UnloadCargo(m.Cargo);
                if (m.Cargo.Any(i => !i.IsAir))
                {
                    if (m.Status != "DepotFull") Trace(m, $"retry=storage-full remaining={m.Cargo.Count(item => !item.IsAir)} {StorageSummary()}");
                    m.Status = "DepotFull";
                    m.Returning = true;
                    continue;
                }
                if (carrying) Trace(m, "unloaded");
                if (!parked) continue;
                m.Returning = false;
                m.PassageFailures = 0;
                m.Status = "Idle";
                if (!Running) continue;
            }
            if (m.Job == null)
            {
                Route? next = alternate;
                if (next == null)
                {
                    if (tick % 15 == 0) m.DispatchDue = true;
                    if (!m.DispatchDue || !TryDispatch(m, out next)) continue;
                }
                m.DispatchDue = false;
                if (next == null)
                {
                    bool waiting = WorkRecords.Any(WaitingForStock);
                    if (waiting && m.Status != "Supply" && Logging)
                        Trace(m, $"dispatch-wait needs={string.Join(",", WorkRecords.Where(WaitingForStock)
                            .GroupBy(r => r.Waiting).Select(g => $"{g.Key}={g.Count()}"))} {StockSummary()}");
                    m.Status = waiting ? "Supply" : "Idle";
                    if (waiting && !Automation.SupplyReturn && !Repairing) continue;
                    if (m.AccessPath != null || m.Position != Parking(m).ToWorldCoordinates(16, 16))
                        ReturnHome(m, waiting ? "missing-supplies" : "no-available-route");
                    continue;
                }
                m.Switching = m.Trail.Count > 0;
                Trace(m, $"assign level={next.Level} side={next.Side} done={next.Completed} underground={m.Switching} pick={PickPower} ticksPerHit={DigTicks} offset={next.Offset}");
                m.LastIssue = null;
                if (next.Waiting != SupplyNeed.None)
                    Trace(m, $"supply-resumed need={next.Waiting} level={next.Level} side={next.Side} offset={next.Offset}");
                SupplyNeed required = next.Waiting;
                next.Waiting = SupplyNeed.None;
                taskPool.Remove(next);
                next.PublishedAt = -1;
                next.Owner = m;
                m.Job = next;
                Point planned = Face(next);
                if (next.SiteTask is { } task && task.Face != planned) next.SiteTask = null;
                if (next.Auxiliary && NeedsRope(next) && FindSupply(m, rope: true) == null)
                {
                    Need(m, SupplyNeed.Rope);
                    continue;
                }
                if (InBounds(planned) && !HasLight(planned, next.Direction, upward: next.VerticalStep < 0))
                {
                    // Claim the light source during travel. Only placement consumes real stock.
                    m.ClaimedTorch = Automation.Lights ? FindSupply(m, rope: false,
                        underwater: required == SupplyNeed.WaterTorch) : null;
                    if (m.ClaimedTorch == null)
                    {
                        WaitForLight(m, next, planned, required == SupplyNeed.WaterTorch);
                        continue;
                    }
                }
            }
            if (m.AccessPath == null && !WalkFloor(m, Dock)) continue;
            if (!FollowAccess(m, false)) continue;
            RunWork(m);
        }
    }

    private void RunWork(Miner m)
    {
        // Revalidate each cut. Only explicit progress earns another step this tick.
        int budget = WorkBudget;
        while (budget-- > 0 && m.Job is Route route && !m.Returning)
        {
            m.WorkAdvanced = false;
            Work(m, route);
            if (!m.WorkAdvanced || m.Job != route || m.PendingLoot.Count != 0 ||
                tick < m.SettleUntil || tick < m.WaterCheckAt || tick < m.RetryAt) break;
        }
    }
}
