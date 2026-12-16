using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader.IO;

namespace VeejaRobotAssistant.Content.Robots.Mining;

// One main-shaft job owns all three legs. Coordinates are relative to the mouth.
// Stand uses floor depth, while Face is the first actual tile in a cross-section.
internal sealed class LakeBypass(int start, int top, int bottom, int offset)
{
    internal readonly int Start = start, Top = top, Bottom = bottom, Offset = offset;
    // Zero identifies a protected pool, including detours from older saves.
    internal int OrePower;
    internal int Opened = start;
    internal int Step;
    internal Route? Link;
    internal int Descent => Bottom - Top + 2; // Include both rope cells at the upper landing.
    private int Crossing => Step - Descent;
    internal int Length => Descent + Math.Abs(Offset) + 2;
    internal bool Complete => Step == Length;
    internal int Direction => Crossing >= 0 && Crossing < Math.Abs(Offset) ? -Math.Sign(Offset) : 0;
    internal Point Stand => Crossing < 0 ? new(Offset, Math.Max(Top, Top - 2 + Step)) :
        new(Offset + Math.Sign(-Offset) * Math.Min(Crossing, Math.Abs(Offset)), Bottom);
    internal Point Face => Crossing < 0 ? new(Offset, Top - 2 + Step) :
        Direction != 0 ? new(Stand.X + (Direction < 0 ? -1 : MiningStation.ShaftWidth), Bottom - 1) :
        new(0, Bottom - 2 + Crossing - Math.Abs(Offset));

    internal TagCompound Save() => new()
    {
        ["start"] = Start, ["top"] = Top, ["bottom"] = Bottom, ["offset"] = Offset, ["step"] = Step,
        ["orePower"] = OrePower, ["opened"] = Opened
    };
}

public sealed partial class MiningStation
{
    private readonly List<LakeBypass> bypasses = new();

    private bool NeedsBypassTravel(int depth) => bypasses.Count > 0 && depth > bypasses[0].Start;

    // A repair on the lower landing must approach horizontally, never from the lake.
    private int MainStandDepth
    {
        get
        {
            if (Repairing)
                foreach (var path in bypasses)
                    if (path.Complete && repairAt >= path.Bottom - 2 && repairAt < path.Bottom)
                        return path.Bottom;
            return ShaftCursor;
        }
    }

    private LakeBypass? OreReturn => Repairing ? bypasses.Find(p => p.Complete &&
        p.OrePower > 0 && p.Opened == repairAt && repairAt < p.Bottom - 2) : null;

    internal bool ReclaimingOre => OreReturn != null;

    private void TryReturnForOre()
    {
        Route shaft = Routes[0];
        if (Repairing || shaft.Owner != null || shaft.Detour != null || shaft.ProblemKey == "BypassOutside") return;
        foreach (var path in bypasses)
        {
            if (!path.Complete || path.OrePower <= 0 || path.OrePower > DrillPower(drive) ||
                path.Opened >= path.Bottom - 2 || path.Bottom > shaft.Done || path.Link == null) continue;
            // Never open a flooded gap or one that still contains harder ore.
            bool clear = true;
            for (int row = path.Opened; clear && row < path.Bottom - 2; row++)
            for (int col = 0; col < ShaftWidth; col++)
                if (!DryCut(col, row)) { clear = false; break; }
            if (!clear) continue;
            repairAt = path.Opened;
            shaft.Obstacle = null;
            shaft.ProblemKey = null;
            shaft.FloodRisk = false;
            shaft.Waiting = SupplyNeed.None;
            shaft.RetryPower = int.MaxValue;
            StationLog($"ore-return-start from={repairAt} rejoin={path.Bottom} depth={shaft.Done} drive={drive}");
            return;
        }
    }

    private void AdvanceRepair(Miner miner)
    {
        if (OreReturn is LakeBypass ore)
        {
            ore.Opened = ++repairAt;
            if (repairAt < ore.Bottom - 2) return;
            // The final two rope rows were built on the return landing.
            ore.Opened = ore.Bottom;
            repairAt = -1;
            StationLog($"ore-return-complete from={ore.Start} rejoin={ore.Bottom} depth={Routes[0].Done}");
            Release(miner);
            return;
        }
        repairAt++;
        ResumeBypass();
        if (Routes[0].Detour != null)
        {
            if (repairAt >= Routes[0].Done) repairAt = -1;
            Release(miner);
            return;
        }
        foreach (var path in bypasses)
        {
            if (!path.Complete || repairAt != path.Opened || path.Opened == path.Bottom) continue;
            repairAt = path.Bottom - 2;
            Release(miner);
            return;
        }
        if (Sample("shaft-repair-advance")) Trace(miner, $"shaft-repair-advance verified={repairAt} depth={Routes[0].Done}");
        if (repairAt < Routes[0].Done) return;
        repairAt = -1;
        ResumeBypass();
        Release(miner);
    }

    // An earlier leak can interrupt a partially built detour deeper in the mine.
    private void ResumeBypass()
    {
        foreach (var path in bypasses)
            if (!path.Complete && path.Start == ShaftCursor && path.Bottom <= Depth && Math.Abs(path.Offset) <= Reach)
            {
                Routes[0].Detour = path;
                return;
            }
    }

    private bool InMainGap(int depth)
    {
        foreach (var path in bypasses)
            if (depth > path.Opened && depth < path.Bottom) return true;
        return false;
    }

    private bool BypassedRow(int row)
    {
        foreach (var path in bypasses)
            if (path.Complete && row >= path.Opened && row < path.Bottom - 2) return true;
        return false;
    }

    private void RestoreBypass(TagCompound data)
    {
        int top = data.GetInt("top"), start = data.GetInt("start"), bottom = data.GetInt("bottom");
        int offset = data.GetInt("offset");
        if (top < Interval || top % Interval != 0 || start < top || start >= bottom - 2 ||
            bottom > 2400 || bottom % Interval != 0 || offset is < -500 or > 500 ||
            (offset & 1) != 0 || offset % RopeSpacing == 0 ||
            (bypasses.Count > 0 && top < bypasses[^1].Bottom)) return;
        LakeBypass path = new(start, top, bottom, offset) { Step = data.GetInt("step") };
        path.OrePower = Math.Max(0, data.GetInt("orePower"));
        int opened = data.GetInt("opened");
        if (path.Complete && path.OrePower > 0 && (opened == bottom || opened >= start && opened < bottom - 2))
            path.Opened = opened;
        if (path.Step >= 0 && path.Step <= path.Length) bypasses.Add(path);
    }

    private void BindBypasses()
    {
        Route shaft = Routes[0];
        foreach (var path in bypasses)
        {
            path.Link = null;
            if (shaft.Done < path.Start) continue;
            if (path.Bottom > Depth || Math.Abs(path.Offset) > Reach)
            {
                // Keep history for a later expansion, but never travel outside the current plan.
                shaft.Done = path.Start;
                shaft.Obstacle = new(Mouth.X, Mouth.Y + path.Start);
                shaft.ProblemLocation = shaft.Obstacle.Value;
                shaft.ProblemKey = "BypassOutside";
                continue;
            }
            if (path.Complete) RegisterBypass(path);
            else if (path.Start == ShaftCursor) shaft.Detour = path;
        }
    }

    private void RegisterBypass(LakeBypass path)
    {
        // Reuse the normal rope inspection and repair jobs for the completed link.
        Route link = new(path.Top, 0, path.Offset) { BypassEnd = path.Bottom };
        path.Link = link;
        ropeSegments.Add((path.Offset, path.Top), link);
        Routes.Add(link);
        Route landing = Routes[path.Bottom / Interval * 2 - (path.Offset < 0 ? 1 : 0)];
        landing.Done = Math.Max(landing.Done, Math.Abs(path.Offset));
        landing.Beyond.RemoveWhere(d => d <= landing.Done);
    }

    private void AdvanceBypass(Miner miner, LakeBypass path)
    {
        miner.DrillTarget = null;
        path.Step++;
        if (!path.Complete) return;
        if (RecheckDescent(path))
        {
            Release(miner);
            return;
        }
        Route shaft = Routes[0];
        RegisterBypass(path);
        // During repair the original excavation often extends far below this landing.
        repairAt = path.Bottom < shaft.Done ? path.Bottom : -1;
        shaft.Done = Math.Max(shaft.Done, path.Bottom);
        shaft.Detour = null;
        ResumeBypass();
        ClearTaskPool();
        StationLog($"bypass-complete top={path.Top} offset={path.Offset} rejoin={path.Bottom} skippedFrom={path.Start}");
        Release(miner);
        InspectSideShafts(path.Offset);
        // The drill may have been upgraded while the detour was under construction.
        TryReturnForOre();
    }

    // The unfinished side shaft is not in the regular rope repair queue yet.
    private bool RecheckDescent(LakeBypass path)
    {
        for (int i = 0; i < Math.Min(path.Step, path.Descent); i++)
        {
            int row = path.Top - 2 + i;
            if (RopeRowReady(path.Offset, row)) continue;
            path.Step = i;
            StationLog($"bypass-rope-gap offset={path.Offset} row={row}");
            return true;
        }
        return false;
    }

    private bool bypassPending;

    private IEnumerable<Route?> PlanBypass()
    {
        Route shaft = Routes[0];
        bool ore = shaft.ProblemKey is "NeedDrillII" or "NeedDrillIII" or "NeedDrillIV" or "BeyondDrillLimit";
        bool temple = shaft.ProblemKey == "TempleProtected";
        if (shaft.Owner != null || shaft.Detour != null || shaft.Obstacle == null ||
            (!ore && !temple && (shaft.ProblemKey != "LakeProtected" || !Automation.PreventFlooding))) yield break;
        int start = ShaftCursor;
        int top = start / Interval * Interval;
        // Fit the repair between existing detours without overwriting deeper links.
        int index = bypasses.FindIndex(path => path.Start >= start);
        if (index < 0) index = bypasses.Count;
        int earliest = index > 0 ? bypasses[index - 1].Bottom : Interval;
        int latest = index < bypasses.Count ? bypasses[index].Top : Depth;
        latest = Math.Min(latest, Depth);
        if (top < earliest)
        {
            BypassUnavailable(shaft);
            yield break;
        }
        Point origin = shaft.ProblemLocation;
        if (ore ? !HardOre(origin) : temple ? !Temple(origin) : !IsLake(origin))
        {
            shaft.Obstacle = null;
            shaft.ProblemKey = null;
            shaft.RetryPower = int.MaxValue;
            yield break;
        }

        // Measure only the connected obstacle. Never infer its bottom from a truncated search.
        int liquid = Main.tile[origin.X, origin.Y].LiquidType;
        int power = 0;
        var seen = new HashSet<Point> { origin };
        var queue = new Queue<Point>();
        queue.Enqueue(origin);
        int left = origin.X, right = left, floor = origin.Y;
        while (queue.TryDequeue(out Point cell))
        {
            if (seen.Count % 128 == 0)
            {
                yield return null;
                if (shaft.Obstacle == null || ShaftCursor != start || shaft.ProblemLocation != origin) yield break;
            }
            if (ore) power = Math.Max(power, OrePower(Main.tile[cell.X, cell.Y].TileType));
            left = Math.Min(left, cell.X);
            right = Math.Max(right, cell.X);
            floor = Math.Max(floor, cell.Y);
            if (seen.Count > 65536 || floor >= Mouth.Y + Depth - TunnelHeight - 1 ||
                (left <= Mouth.X - Reach + ShaftWidth && right >= Mouth.X + Reach - 1))
            {
                BypassUnavailable(shaft);
                yield break;
            }
            foreach (Point delta in WaterNeighbors)
            {
                Point next = cell + delta;
                if ((ore ? HardOre(next) : temple ? Temple(next) : IsPoolTile(next, liquid)) && seen.Add(next)) queue.Enqueue(next);
            }
        }

        // Leave one uncut row between the obstacle and the three-high return tunnel.
        int first = (Math.Max(floor - Mouth.Y, start) + TunnelHeight + 2 + Interval - 1) / Interval * Interval;
        bool waiting = false;
        HashSet<Point>? landings = null;
        // A blocked approach on the nearest level can still have an open tunnel above it.
        int highest = Math.Max(earliest, top - 3 * Interval);
        for (; top >= highest; top -= Interval)
        for (int bottom = first; bottom <= Math.Min(latest, first + 3 * Interval); bottom += Interval)
        for (int distance = 2; distance <= Reach; distance += 2)
        for (int x = -distance; x <= distance; x += distance * 2)
        {
            if (distance % RopeSpacing == 0 || (Mouth.X + x + ShaftWidth >= left && Mouth.X + x <= right + 1)) continue;
            Route entry = Routes[top / Interval * 2 - (x < 0 ? 1 : 0)];
            if (!entry.Cleared(distance) || !entry.Cleared(distance - 1))
            {
                waiting |= entry.Obstacle == null;
                continue;
            }
            if (landings == null)
            {
                landings = new();
                foreach (var step in FindTransfer(new Miner { Cargo = [], SeekOtherWork = true }, [],
                    static (_, _, _, _) => false, landings)) yield return step;
            }
            if (distance % 16 == 0) yield return null;
            if (shaft.Obstacle == null || ShaftCursor != start || shaft.ProblemLocation != origin ||
                shaft.Detour != null || !Automation.Rope) yield break;
            if (!landings.Contains(new(x, top))) { waiting = true; continue; }
            if (!DryBypass(x, top, bottom)) continue;
            LakeBypass path = new(start, top, bottom, x) { OrePower = power };
            bypasses.Insert(index, path);
            shaft.Detour = path;
            shaft.Obstacle = null;
            shaft.ProblemKey = null;
            shaft.RetryPower = int.MaxValue;
            StationLog($"bypass-plan {(ore ? "ore" : temple ? "temple" : "lake")}={seen.Count} top={top} offset={x} bottom={bottom} start={path.Start} required={power}");
            yield break;
        }
        if (!waiting) BypassUnavailable(shaft);
    }

    private bool HardOre(Point p) => WorldGen.InWorld(p.X, p.Y, 1) &&
        Main.tile[p.X, p.Y] is { HasTile: true, IsActuated: false } t && !DrillAllows(t.TileType);

    private void BypassUnavailable(Route shaft)
    {
        shaft.ProblemKey = "BypassUnavailable";
        if (Automation.Rope && shaft.Detour == null && !sideDescent)
        {
            sideDescent = true;
            ClearTaskPool();
            InspectSideShafts();
            StationLog($"side-descent-enabled main={ShaftCursor} limit={SideLimit}");
        }
        StationLog($"bypass-unavailable obstacle={shaft.ProblemLocation} depth={ShaftCursor} excavated={shaft.Done} reach={Reach}");
    }

    private bool DryBypass(int offset, int top, int bottom)
    {
        for (int level = top; level <= bottom; level += Interval)
            if (ShaftAt(offset, level)) return false;
        for (int row = top - 2; row < bottom; row++)
        for (int col = 0; col < ShaftWidth; col++)
            if (!DryCut(offset + col, row)) return false;
        for (int x = Math.Min(0, offset); x < Math.Max(0, offset) + ShaftWidth; x++)
        for (int row = bottom - TunnelHeight; row < bottom; row++)
            if (!DryCut(x, row)) return false;
        return true;
    }

    private bool DryCut(int x, int row)
    {
        Point p = new(Mouth.X + x, Mouth.Y + row);
        if (!InBounds(p) || !Safe(p) || Wet(p)) return false;
        foreach (Point delta in WaterNeighbors)
            if (Wet(p + delta)) return false;
        Tile t = Main.tile[p.X, p.Y];
        return !Wired(t) && !t.HasActuator && !t.IsActuated &&
            (!NeedsClearing(t) || CanPreviewDig(p, t));
    }
}
