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

internal enum SupplyNeed { None, Rope, Floor, Roof, Wall, Stone, Torch, WaterTorch, LightStone }

internal sealed class Route(int level, int side, int offset = 0, Route? branch = null)
{
    internal SupplyNeed Waiting;
    internal (Point Face, Point[] Queue, Dictionary<Point, Point> Links)? ShoreWork;
    internal Point LightFace;
    internal int LightDirection;
    internal bool LightUpward;
    internal int LightRetryAt;
    internal int PassageRetryAt;
    internal Point? LavaFace;
    internal int LavaDeadline;
    internal int PublishedAt = -1;
    internal bool RepairRope;
    internal (string Kind, Point Target, Point Face)? SiteTask;
    internal int RetryPower = int.MaxValue;
    // The level owns progress. Each exposed column has its own claim, supplies and blocker.
    internal Dictionary<int, Route>? Fronts;
    internal readonly HashSet<(int First, int Last)> LakeGaps = branch?.LakeGaps ?? new();
    internal Route FrontAt(int distance, int tick)
    {
        Fronts ??= new();
        if (!Fronts.TryGetValue(distance, out Route? front))
            Fronts[distance] = front = new(Level, Side, branch: this) { Cursor = distance, PublishedAt = tick };
        return front;
    }
    internal LakeBypass? Detour;
    internal int BypassEnd;
    internal int LinkEnd;
    // Positive = access destination, -1 = side descent, 0 = legacy link.
    internal int LinkTarget;
    internal bool SharedLanding;
    internal bool ShortShaft => Auxiliary && BypassEnd == 0 && Offset % MiningStation.RopeSpacing != 0;
    internal readonly int Level = level, Side = side;
    internal readonly int Offset = offset;
    internal int VerticalStep, StandDepth;
    internal bool Reachable;
    internal bool Auxiliary => Offset != 0;
    internal (int Level, int Side) Key => Auxiliary ? (0, Offset) : (Level, Side);
    private int done;
    internal int Done
    {
        get => branch?.Done ?? done;
        set { if (branch != null) branch.Done = value; else done = value; }
    }
    // Done is the contiguous prefix. A side shaft can open a separate stretch.
    internal readonly HashSet<int> Beyond = branch?.Beyond ?? new();
    internal int Cursor;
    internal bool Inward;
    internal int Direction => Detour?.Direction ?? (Inward ? -Side : Side);
    internal int Distance => Cursor == 0 ? Done + 1 : Cursor;
    internal int Completed => Done + Beyond.Count;
    internal bool Cleared(int distance) => distance <= Done || Beyond.Contains(distance);

    internal bool Advance(int limit)
    {
        if (Side == 0) return ++Done == limit;
        int d = Distance;
        branch?.Fronts?.Remove(d);
        Beyond.Add(d);
        while (Beyond.Remove(Done + 1)) Done++;
        Cursor = d + (Inward ? -1 : 1);
        if (Cursor < 1 || Cursor > limit || Cleared(Cursor)) return true;
        // Stop when two crews meet or the next column has its own pending dependency.
        return branch?.Fronts != null && !branch.Fronts.TryAdd(Cursor, this);
    }
    internal Miner? Owner;
    internal Point? Obstacle;
    internal string? BlockReason;
    internal bool FloodRisk;
    internal bool WaterBehind;
    internal string? ProblemKey;
    internal Point ProblemLocation;
    internal int? ObstacleSignature;
}

internal sealed class Miner : IRobotStatus
{
    internal Vector2 Position;
    internal required Item[] Cargo;
    internal Item? ClaimedTorch;
    internal readonly List<MiningDrop> PendingLoot = new();
    internal Route? Job;
    internal bool Returning;
    internal bool Switching;
    internal string Status = "Idle";
    private string StatusKey => Returning && Status is not
        ("DepotFull" or "Stalled" or "ClearingFall") ? "Returning" : Status;
    internal string StatusText => MiningStation.Text(StatusKey);
    public RobotReport Report => new(StatusKey switch
    {
        "DepotFull" or "Stalled" => RobotState.Blocked,
        "Supply" or "Full" => RobotState.Waiting,
        "Returning" => RobotState.Returning,
        "Switching" => RobotState.Moving,
        "Idle" => RobotState.Idle,
        _ => RobotState.Working
    }, StatusText);
    internal readonly Queue<Point> Vein = new();
    internal readonly HashSet<Point> LoggedOreSkips = new();
    internal readonly Queue<(Point Cell, int Type)> GatherQueue = new();
    internal readonly HashSet<Point> GatherSeen = new();
    internal Point? GatherScan;
    internal Vector2 GatherSite;
    internal readonly Dictionary<Point, Point> DrillPath = new();
    internal readonly Queue<Point> FloorRepairs = new();
    internal Point? WaterFace;
    internal Point? SeepFace;
    internal int SeepDeadline;
    internal int WaterActions, WaterCheckAt;
    internal int BackSteps;
    internal Point? CutTarget;
    internal (Point Site, int Type)? VeinSeal;
    internal int CutActions;
    internal Point? Scanned;
    internal List<Point>? AccessPath;
    internal int AccessStep, NextReturnSearch;
    internal readonly Stack<Point> Trail = new();
    internal Queue<Point>? Transfer;
    internal int Facing = 1, Motion, DrillTime, FrameTick;
    internal Point? DrillTarget;
    internal string? LastIssue;
    internal int RetryAt;
    internal int TravelRemaining;
    internal Point? ReturnLiquid;
    internal int ReturnLiquidUntil;
    internal bool WorkAdvanced;
    internal float MoveCredit;
    internal int LastMoveTick = -1;
    internal Point? SandFace;
    internal int SandChecks, SettleUntil;
    internal Point? RecoveryCell;
    internal int RecoveryAttempts;
    internal int PassageFailures;
    internal bool SeekOtherWork;
    internal bool DispatchDue;
    internal int LastDispatch = -1;
    internal (RobotSearch Search, Point Start, bool Blocked)? ReturnSearch;
}
