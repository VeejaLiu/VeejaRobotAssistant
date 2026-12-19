using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;

namespace VeejaRobotAssistant.Content.Robots.Mining;

public sealed partial class MiningStation
{
    // Routes are the durable job records. Share one eligibility snapshot across the fleet,
    // but recheck ownership, material and physical access for each individual claim.
    private readonly HashSet<Route> taskPool = new();
    private int poolTick = -1;
    private int maxBonus;
    private bool noDockWork;
    private bool reviewPending = true;
    private int networkRevision;

    // One cooperative search at a time. null means a checkpoint, never "no path".
    private IEnumerator<Route?>? dispatch;
    private Miner? dispatcher;
    private long dispatchSpent;
    private long peakDispatch;
    private int reportAfter, slices, completedSearches;
    private int budgetTick = -1, sleepUntil;
    internal string? RestState { get; private set; }

    private void WakeDispatch()
    {
        sleepUntil = 0;
        RestState = null;
        reviewPending = true;
    }

    private void CancelDispatch()
    {
        dispatch?.Dispose();
        dispatch = null;
        dispatcher = null;
        WakeDispatch();
    }

    private void ClearTaskPool()
    {
        networkRevision++;
        taskPool.Clear();
        poolTick = -1;
        WakeDispatch();
    }

    private bool TryDispatch(Miner miner, out Route? result)
    {
        result = null;
        if (dispatcher != null && dispatcher != miner) return false;
        if (dispatcher == null && !miner.SeekOtherWork &&
            Fleet.Any(other => other.DispatchDue && other.LastDispatch < miner.LastDispatch &&
                other.Job == null && !other.Returning)) return false;
        if (dispatch == null && tick < sleepUntil && miner.Trail.Count == 0 && !miner.SeekOtherWork)
            return true;
        if (budgetTick != tick)
        {
            budgetTick = tick;
            dispatchSpent = 0;
        }
        long budget = System.Diagnostics.Stopwatch.Frequency / 500; // 2 ms shared by the fleet
        if (dispatchSpent >= budget) return false;
        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        slices++;
        dispatcher = miner;
        dispatch ??= Dispatch(miner).GetEnumerator();
        while (true)
        {
            bool more = dispatch.MoveNext();
            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            dispatchSpent += now - start;
            start = now;
            peakDispatch = Math.Max(peakDispatch, dispatchSpent);
            if (!more || dispatch.Current != null)
            {
                miner.LastDispatch = tick;
                completedSearches++;
                if (tick >= reportAfter)
                {
                    if (Logging)
                        StationLog($"dispatch-cost requests={completedSearches} slices={slices} peakUs={peakDispatch * 1000000 / System.Diagnostics.Stopwatch.Frequency}");
                    reportAfter = tick + 300;
                    slices = completedSearches = 0;
                    peakDispatch = 0;
                }
                if (more) result = dispatch.Current;
                dispatch.Dispose();
                dispatch = null;
                dispatcher = null;
                return true;
            }
            if (dispatchSpent >= budget) return false;
        }
    }

    private IEnumerable<Route?> Dispatch(Miner miner)
    {
        if (bypassPending && Automation.Rope)
        {
            bypassPending = false;
            if (Automation.PreventFlooding)
                foreach (var step in PlanLakeShafts(review: false)) yield return step;
            foreach (var step in PlanBypass()) yield return step;
        }
        foreach (var step in NextRoute(miner))
        {
            if (step != null) WakeDispatch();
            yield return step;
            if (step != null) yield break;
        }
        if (miner.SeekOtherWork) yield break;
        if (Fleet.Any(m => m.Job != null))
        {
            if (miner.Trail.Count == 0) sleepUntil = tick + 60;
            yield break;
        }
        if (reviewPending)
        {
            int previous = Routes.Count, reviewedLimit = SideLimit;
            if (Automation.Rope)
            {
                InspectSideShafts();
                yield return null;
                if (Automation.PreventFlooding)
                    foreach (var step in PlanLakeShafts(review: true)) yield return step;
                foreach (var step in PlanBypass()) yield return step;
                if (Routes[0] is { Obstacle: not null, ProblemKey: "LakeProtected" or "BypassUnavailable" })
                    sideDescent = true;
                if (Routes[0].Detour == null && (sideDescent && SideLimit > ShaftCursor ||
                    Routes.Count == previous && Routes.Any(r => r.Side != 0 && r.Level <= SideLimit && r.Completed < Reach)))
                {
                    var landings = new HashSet<Point>();
                    foreach (var step in FindTransfer(new Miner { Cargo = [], SeekOtherWork = true }, [],
                        static (_, _, _, _) => false, landings)) yield return step;
                    foreach (var step in PlanSideDescent(landings)) yield return step;
                    if (Routes.Count == previous)
                        foreach (var step in PlanMissingLinks(landings)) yield return step;
                }
                InspectSideShafts();
            }
            poolTick = -1;
            reviewPending = false;
            StationLog($"dispatch-review depth={ShaftCursor} sideLimit={SideLimit} deepestBranch={DeepestBranch} linksAdded={Routes.Count - previous}");
            if (Routes.Count != previous || Routes[0].Detour != null || SideLimit != reviewedLimit ||
                Routes[0].Obstacle == null && Repairing)
                foreach (var step in NextRoute(miner))
                {
                    if (step != null) WakeDispatch();
                    yield return step;
                    if (step != null) yield break;
                }
        }
        // A stranded miner cannot prove that the dock has no work.
        if (miner.Trail.Count != 0 || Fleet.Any(m => m.Job != null || m.Trail.Count != 0)) yield break;
        if (reviewPending) yield break;
        RestState = SummarizeRemaining();
        sleepUntil = tick + 600;
        foreach (var r in WorkRecords)
        {
            if (r.PassageRetryAt > tick) sleepUntil = Math.Min(sleepUntil, r.PassageRetryAt);
            if (r.Waiting != SupplyNeed.None) sleepUntil = Math.Min(sleepUntil, tick + 60);
        }
    }

    private string SummarizeRemaining()
    {
        int remaining = 0, locked = 0, guarded = 0;
        int end = ShaftEnd(0);
        static bool Protected(Route r) => r.Obstacle != null && r.ProblemKey is
            "LakeProtected" or "AltarProtected" or "TempleProtected" or "WaterProtected";
        foreach (Route r in Routes)
        {
            if (r.Level > end || r.Auxiliary && !Automation.Rope ||
                r.Completed >= Limit(r) && !(r == Routes[0] && Repairing)) continue;
            remaining++;
            if (r.Level > SideLimit) locked++;
            else if (r.Side == 0 ? Protected(r) : r.Fronts is { Count: > 0 } faces &&
                faces.Values.All(Protected) && faces.Count == Reach - r.Completed) guarded++;
        }
        string state = remaining == 0 ? "Complete" : guarded == remaining ? "ProtectedOnly" : "WorkBlocked";
        if (RestState != state || tick >= nextSummary)
        {
            nextSummary = tick + 1800;
            StationLog($"dispatch-rest state={state} remaining={remaining} protected={guarded} locked={locked} other={remaining - guarded - locked}");
        }
        return state;
    }
    private int nextSummary;

    private string TaskKind(Route r) => r switch
    {
        { SiteTask: { } task } => task.Kind,
        { RepairRope: true } => "rope-repair",
        { ShortShaft: true } => "short-shaft",
        { Auxiliary: true } => "rope-shaft",
        { Side: not 0 } => "branch",
        { Detour: not null } => "bypass",
        _ when ReclaimingOre => "ore-return",
        _ when Repairing => "shaft-repair",
        _ => "main-shaft"
    };

    // Local work shares its parent's claim. A supply wait keeps the dependency
    // on the route so a different miner can resume it after checking the live face.
    private void SiteWork(Miner miner, string kind, Point target)
    {
        if (miner.Job is not Route route || miner.Returning) return;
        route.SiteTask = (kind, target, Face(route));
    }

    // Costs use the same units as the search (25 per horizontal tile, 32 per vertical tile).
    private int TaskBonus(Route r)
    {
        int age = r.PublishedAt < 0 ? 0 : Math.Clamp((tick - r.PublishedAt) / 60 - 10, 0, 2400);
        int priority = r.RepairRope || r.ShortShaft || r.Detour != null || r.SiteTask != null ? 4 : r.Auxiliary ? 1 : 0;
        return (age + priority) * 25;
    }

    private void PublishTasks()
    {
        if (poolTick == tick) return;
        poolTick = tick;
        taskPool.Clear();
        noDockWork = false;
        maxBonus = 0;
        RetireUnusedAccess();
        foreach (Route r in Routes)
        {
            bool eligible = r.Owner == null && r.Obstacle == null && tick >= r.PassageRetryAt &&
                r.Level <= SideLimit && (r.Auxiliary
                    ? Automation.Rope && r.Reachable && (!Repairing || SegmentEnd(r) <= SideLimit) && r.Done < Limit(r)
                    : r.Side != 0 ? r.Completed < Reach
                    : (Repairing || r.Done < Limit(r)) && (Automation.Rope || r.Detour == null && !ReclaimingOre));
            if (!eligible)
            {
                r.PublishedAt = -1;
                continue;
            }
            if (r.PublishedAt < 0) r.PublishedAt = tick;
            if (r.Detour is LakeBypass detour) RecheckDescent(detour);
            taskPool.Add(r);
            if (r.Side == 0) maxBonus = Math.Max(maxBonus, TaskBonus(r));
            else if (r.Fronts != null)
                foreach (Route front in r.Fronts.Values)
                    if (front.Owner == null && front.Obstacle == null)
                        maxBonus = Math.Max(maxBonus, TaskBonus(front));
        }
    }

    // A shaft crew reserves its two columns for the current segment. A branch
    // keeps moving until its next cut would enter another miner's work area.
    private Rectangle WorkArea(Route route, Point face, int direction)
    {
        if (route.Auxiliary)
        {
            int first = SegmentStart(route);
            return new(Mouth.X + route.Offset, Mouth.Y + first, ShaftWidth, SegmentEnd(route) - first);
        }
        return direction == 0 ? new(face.X, face.Y, ShaftWidth, 1) :
            new(face.X, face.Y - TunnelHeight + 1, 1, TunnelHeight);
    }

    private bool SiteTaken(Route route, Point face, int direction, Miner? self = null)
    {
        Rectangle area = WorkArea(route, face, direction);
        foreach (Miner other in Fleet)
        {
            if (other == self || other.Job is not Route job || job == route) continue;
            if (area.Intersects(WorkArea(job, Face(job), job.Direction))) return true;
            if (job.SiteTask is { } task && area.Contains(task.Target)) return true;
        }
        return false;
    }

    private IEnumerable<Route?> NextRoute(Miner miner)
    {
        PublishTasks();
        if (taskPool.Count == 0) yield break;
        // Empty miners at the entrance have identical routes and stock in this dispatch.
        bool atDock = miner.Trail.Count == 0 && Array.TrueForAll(miner.Cargo, item => item.IsAir);
        if (atDock && noDockWork) yield break;
        // A miner can spend its own cargo or shared stock. Cache misses only for this dispatch.
        int missing = 0;
        bool? torches = null, ropes = null;
        bool CanStart(Route r, Point face, int direction, bool upward)
        {
            if (r == Routes[0] && Repairing && !RepairAccessClear()) return false;
            if (r.ShortShaft && ObsoleteAccess(r)) return false;
            if (r.Owner != null || !InBounds(face) || SiteTaken(r, face, direction) || !Ready(r)) return false;
            if (r.Auxiliary &&
                !(Main.tile[face.X, face.Y].HasTile && RopeTile(Main.tile[face.X, face.Y].TileType)) &&
                !(ropes ??= CanSupply(miner, SupplyNeed.Rope)))
            {
                r.Waiting = SupplyNeed.Rope;
                return false;
            }
            if ((torches ??= CanSupply(miner, SupplyNeed.Torch)) || HasLight(face, direction, upward: upward))
                return true;
            if (r.Waiting is not (SupplyNeed.WaterTorch or SupplyNeed.LightStone))
            {
                r.Waiting = SupplyNeed.Torch;
                r.LightFace = face;
                r.LightDirection = direction;
                r.LightUpward = upward;
                r.LightRetryAt = tick + 120;
            }
            return false;
        }
        bool Ready(Route r)
        {
            if (tick < r.PassageRetryAt) return false;
            SupplyNeed need = r.Waiting;
            if (r.Auxiliary && need == SupplyNeed.None) return true;
            if (need is SupplyNeed.None or SupplyNeed.Rope)
            {
                if (!NeedsRope(r)) return true;
                need = SupplyNeed.Rope;
            }
            int bit = 1 << (int)need;
            if ((missing & bit) == 0 && CanSupply(miner, need)) return true;
            missing |= bit;
            if (need is SupplyNeed.Torch or SupplyNeed.WaterTorch or SupplyNeed.LightStone &&
                tick >= r.LightRetryAt)
            {
                r.LightRetryAt = tick + 120;
                // A side shaft can offer a different lit face of this same route.
                // CanStart checks each offered direction before it can be assigned.
                if (need == SupplyNeed.Torch || HasLight(r.LightFace, r.LightDirection, upward: r.LightUpward))
                    return true;
            }
            if (r.Waiting != need)
            {
                r.Waiting = need;
                Trace(miner, $"supply-missing need={need} action=defer offset={r.Offset} depth={r.Done}");
            }
            return false;
        }
        Route shaft = Routes[0];
        // Flood repair needs an empty lower shaft. All ordinary work competes in one search.
        if (Repairing && taskPool.Contains(shaft) && shaft.Owner == null && CanStart(shaft, Face(shaft), 0, false))
        {
            foreach (var step in FindTransfer(miner, [shaft], CanStart))
            {
                yield return step;
                if (step != null) yield break;
            }
        }
        foreach (var step in FindTransfer(miner, taskPool, CanStart))
        {
            yield return step;
            if (step != null) yield break;
        }
        if (atDock) noDockWork = true;
    }
}
