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

public sealed partial class MiningStation : ModSystem
{
    private static bool PlayerInBox(Rectangle box)
    {
        foreach (Player player in Main.ActivePlayers)
            if (player.Hitbox.Intersects(box)) return true;
        return false;
    }

    private static void SyncTerrain(Point p)
    {
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendTileSquare(-1, p.X, p.Y, 7);
    }

    internal static MiningStation Current => ModContent.GetInstance<MiningStation>();
    internal static string Text(string key, params object[] args) =>
        Language.GetTextValue("Mods.VeejaRobotAssistant.Mining." + key, args);
    internal static Item[] Empty(int count) => Enumerable.Range(0, count).Select(_ => new Item()).ToArray();
    internal Point Mouth;
    internal Point Desk;
    private bool legacy;
    private ControlRoom? room;
    internal bool Installed => Desk != Point.Zero;
    private Point Dock => new(Desk.X, Desk.Y + (Installed &&
        Main.tile[Desk.X, Desk.Y].TileType == ModContent.TileType<MiningConsole>() ? 3 : 0));
    internal Vector2 Home => Dock.ToWorldCoordinates(16, 16);
    internal bool Connected => Installed && Main.tile[Desk.X, Desk.Y] is { HasTile: true, TileFrameX: 0, TileFrameY: 0 } t
        && MiningControlTile.IsComputer(t);

    internal bool Connect(Point desk)
    {
        var found = ControlRoom.Inspect(desk);
        if (!found.Valid)
        {
            if (Desk == desk) Running = false;
            found.Report();
            return false;
        }
        if (Connected && Desk != desk) { Main.NewText(Text("Exists")); return false; }
        if (!Installed) Plan();
        if (Desk != desk) Running = false;
        Desk = desk;
        room = found;
        return true;
    }

    internal bool CheckRoom(bool report)
    {
        if (Connected)
        {
            room = ControlRoom.Inspect(Desk);
            if (room.Valid) return true;
            if (report) room.Report();
        }
        else if (report) Main.NewText(Text("Reconnect"));
        Running = false;
        return false;
    }

    // Mouth anchors the left column. On a three-wide console use its middle and right columns.
    internal Point DefaultMouth => new(Desk.X +
        (Main.tile[Desk.X, Desk.Y].TileType == ModContent.TileType<MiningConsole>() ? 1 : 0),
        room!.FloorY + 4);

    // Keep a selected entrance separate from the mine whose progress is saved.
    internal readonly record struct Layout(Point Site, int Depth, int Reach);
    private Layout? pendingLayout;
    internal Layout Selected => pendingLayout ?? new Layout(Mouth, Depth, Reach);
    internal bool AwaitingMiner { get; private set; }

    internal bool ConfirmMouth(Layout layout)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !CheckRoom(true) || !ValidateMouth(layout.Site)) return false;
        layout = layout with { Depth = Math.Clamp(layout.Depth, 10, MaxDepth(layout.Site)), Reach = Math.Clamp(layout.Reach, 5, 500) };
        AwaitingMiner = false;
        pendingLayout = layout == new Layout(Mouth, Depth, Reach) ? null : layout;
        if (pendingLayout != null) Running = false;
        StationLog($"site-confirmed site={layout.Site} depth={layout.Depth} reach={layout.Reach} fleet={Fleet.Count}");
        return true;
    }

    internal void ResizeSelected(Layout layout)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || layout.Site != Selected.Site) return;
        Running = false;
        AwaitingMiner = false;
        if (layout.Site != Mouth)
        {
            pendingLayout = layout;
            return;
        }
        pendingLayout = null;
        Depth = layout.Depth;
        Reach = layout.Reach;
        Plan(preserveProgress: true);
    }

    internal void StartWhenReady()
    {
        if (!AwaitingMiner || Fleet.Count == 0) return;
        AwaitingMiner = false;
        ToggleWork(Selected);
    }

    internal void ToggleWork(Layout layout)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        if (AwaitingMiner)
        {
            AwaitingMiner = false;
            StationLog("start-cancelled");
            return;
        }
        if (Running) Running = false;
        else
        {
            if (!HasPickaxe) { Main.NewText(Text("NeedPickaxe")); return; }
            if (!ConfirmMouth(layout)) return;
            if (Fleet.Count == 0)
            {
                AwaitingMiner = true;
                StationLog($"start-wait site={Selected.Site} reason=no-miners");
                return;
            }
            if (pendingLayout is Layout next)
            {
                bool sameSite = Mouth == next.Site;
                (Mouth, Depth, Reach) = (next.Site, next.Depth, next.Reach);
                pendingLayout = null;
                Plan(preserveProgress: sameSite);
            }
            holdForStart = false;
            Running = true;
        }
        CancelDispatch();
        if (Running && Automation.PreventFlooding) InspectShaft();
        if (Running && Automation.Rope) InspectSideShafts();
        StationLog($"running={Running} speed={TravelSpeed} fleet={Fleet.Count} depth={Depth} reach={Reach} pick={PickPower} movement={movement} cargo={CargoSize} " +
            $"ticksPerHit={DigTicks} workBudget={(Automation.FastMiningTest ? FastWorkLimit : 1)} sealTicks={WaterWorkTicks} interval={Interval} rope={Automation.Rope} lights={Automation.Lights} bridge={Automation.Bridge} " +
            $"track={Automation.Track} collect={Automation.CollectTerrain} supplyReturn={Automation.SupplyReturn} " +
            $"fullReturn={Automation.FullReturn} stock={StockSummary()}");
    }
    internal bool Running;
    private bool holdForStart;
    internal const int ShaftWidth = 2, TunnelHeight = 3, ScanRadius = 3;
    internal const int RopeSpacing = 100;
    internal const int RockGap = 3, Interval = TunnelHeight + RockGap;
    internal int TotalWidth => Reach * 2 + ShaftWidth;
    internal int Depth = 120, Reach = 50;
    internal const int BottomBuffer = 10;
    // Player.BordersMovement stops the player's feet two tiles above the
    // off-limits border. Reserve ten more playable rows, even in the Underworld.
    internal static int BottomLimit => Main.maxTilesY - Main.offLimitBorderTiles - 2 - BottomBuffer;
    internal static int MaxDepth(Point origin) => Math.Clamp(BottomLimit - origin.Y, 0, 2400);

    // Mouth is the left shaft tile. Level counts down to the last cleared row (inclusive).
    private readonly Dictionary<(int Level, int Side), int> progress = new();
    private readonly Dictionary<(int Level, int Side), HashSet<int>> stretches = new();
    private int repairAt = -1;
    private bool sideDescent;
    // A side shaft can unlock jobs, never the unexcavated part of the main shaft.
    internal int DeepestBranch
    {
        get
        {
            for (int level = Depth / Interval; level > 0 && level * 2 < Routes.Count; level--)
                if (Routes[level * 2 - 1].Completed > 0 || Routes[level * 2].Completed > 0)
                    return level * Interval;
            return 0;
        }
    }

    // Only the side network gets the extra depth. MainStandDepth still stops at the repair.
    private int SideLimit => Automation.Rope && (Repairing
        ? Routes[0].Obstacle != null && (sideDescent || Routes[0].FloodRisk ||
            Routes[0].ProblemKey is "LakeProtected" or "BypassUnavailable")
        : sideDescent) ? Depth : ShaftCursor;
    internal bool Repairing => repairAt >= 0 && Routes.Count > 0 && repairAt < Routes[0].Done;
    private int ShaftCursor => Repairing ? repairAt : Routes[0].Done;
    internal Point Face(Route route) => route.Detour is LakeBypass path ? Mouth + path.Face : new(Mouth.X + (route.Side switch
    {
        -1 => -route.Distance,
        1 => ShaftWidth - 1 + route.Distance,
        _ => route.Offset
    }), Mouth.Y + (route.Auxiliary ? route.Cursor : route.Side == 0 ? ShaftCursor : route.Level - 1));
    internal readonly List<Miner> Fleet = new();
    internal readonly List<Route> Routes = new();
    internal IEnumerable<Route> WorkRecords
    {
        get
        {
            foreach (Route route in Routes)
            {
                if (route.Side == 0) yield return route;
                else if (route.Fronts != null)
                    foreach (Route front in route.Fronts.Values) yield return front;
            }
        }
    }
    // Only pre-upgrade worlds have private storage. Never serialize live chest contents.
    private Item[] pending = [];
    internal int PendingStacks => pending.Count(i => !i.IsAir);
    private int tick;
    private readonly HashSet<Point> reservedOre = new();
    private readonly HashSet<Point> reservedGatherables = new();

    public override void ClearWorld()
    {
        Mouth = Desk = Point.Zero;
        pendingLayout = null;
        AwaitingMiner = false;
        room = null;
        legacy = false;
        Fleet.Clear();
        CancelDispatch();
        bypassPending = false;
        obstacleChecks.Clear();
        ClearTaskPool();
        Routes.Clear();
        ropeSegments.Clear();
        linkRows.Clear();
        bypasses.Clear();
        sideDescent = false;
        progress.Clear();
        stretches.Clear();
        repairAt = -1;
        reservedOre.Clear();
        deferredOre.Clear();
        reservedGatherables.Clear();
        reportedChests.Clear();
        Supplies = NewSupplies();
        pending = [];
        openedDoors.Clear();
        holdForStart = false;
        Running = false;
        pickaxe = new();
        probe = null;
        movement = cargoLevel = 1;
        Depth = 120;
        Reach = 50;
        tick = 0;
        logSamples.Clear();
        recentLogs.Clear();
        logWindow = suppressed = nextSummary = 0;
        budgetTick = -1;
        reportAfter = slices = completedSearches = 0;
        peakDispatch = 0;
    }

    public override void SaveWorldData(TagCompound tag)
    {
        if (movement > 1) tag["miningMovement"] = movement;
        if (cargoLevel > 1) tag["miningCargo"] = cargoLevel;
        if (!pickaxe.IsAir) tag["miningPickaxe"] = ItemIO.Save(pickaxe);
        if (!Installed) return;
        RememberProgress();
        var data = new TagCompound {
            ["deskX"] = Desk.X, ["deskY"] = Desk.Y, ["legacy"] = legacy,
            ["x"] = Mouth.X, ["y"] = Mouth.Y, ["running"] = Running,
            ["depth"] = Depth, ["reach"] = Reach, ["shaftWidth"] = ShaftWidth, ["interval"] = Interval,
            ["supplies"] = Supplies.SelectMany(row => row).Select(ItemIO.Save).ToList(),
            ["miners"] = Fleet.Select(SaveMiner).ToList(),
            ["holdForStart"] = holdForStart,
            ["repairAt"] = repairAt,
            ["lakeBypasses"] = bypasses.Select(b => b.Save()).ToList(),
            ["sideDescent"] = sideDescent,
            ["links"] = Routes.Where(r => r.ShortShaft).Select(r => new TagCompound {
                ["offset"] = r.Offset, ["top"] = r.Level, ["end"] = r.LinkEnd
            }).ToList(),
            ["routes"] = progress.Select(r => new TagCompound {
                ["level"] = r.Key.Level, ["side"] = r.Key.Side, ["done"] = r.Value,
                ["beyond"] = stretches.TryGetValue(r.Key, out var extra) ? extra.Order().ToList() : new List<int>()
            }).ToList()
        };
        if (pendingLayout != null || AwaitingMiner)
        {
            Layout selected = Selected;
            data["selectedSite"] = selected.Site;
            data["selectedDepth"] = selected.Depth;
            data["selectedReach"] = selected.Reach;
            data["awaitingMiner"] = AwaitingMiner;
        }
        if (PendingStacks > 0) data["depot"] = pending.Where(i => !i.IsAir).Select(ItemIO.Save).ToList();
        tag["mine"] = data;
    }

    private static Item[] ReadItems(TagCompound tag, string key, int size)
    {
        Item[] slots = Empty(size);
        int i = 0;
        foreach (var entry in tag.GetList<TagCompound>(key).Take(size))
            slots[i++] = ItemIO.Load(entry);
        return slots;
    }

    public override void LoadWorldData(TagCompound tag)
    {
        movement = Math.Clamp(tag.GetInt("miningMovement"), 1, Common.Upgrades.UpgradeBars.LegacyMaxLevel);
        cargoLevel = Math.Clamp(tag.GetInt("miningCargo"), 1, Common.Upgrades.UpgradeBars.LegacyMaxLevel);
        pickaxe = tag.ContainsKey("miningPickaxe") ? ItemIO.Load(tag.GetCompound("miningPickaxe")) : new();
        if (!tag.ContainsKey("mine")) return;
        var data = tag.GetCompound("mine");
        Mouth = new Point(data.GetInt("x"), data.GetInt("y"));
        legacy = !data.ContainsKey("deskX") || data.GetBool("legacy");
        Desk = legacy ? new Point(Mouth.X - 4, Mouth.Y - 2) : new Point(data.GetInt("deskX"), data.GetInt("deskY"));
        if (!WorldGen.InWorld(Desk.X, Desk.Y, 1)) { Desk = Point.Zero; return; }
        if (!WorldGen.InWorld(Mouth.X, Mouth.Y, 20)) Mouth = Point.Zero;
        Running = HasPickaxe && !legacy && Mouth != Point.Zero && data.GetBool("running") && !Automation.FastMiningTest;
        Depth = Math.Clamp(data.GetInt("depth"), 10, 2400);
        Reach = Math.Clamp(data.GetInt("reach"), 5, 500);

        pending = data.ContainsKey("depot") ? ReadItems(data, "depot", 40) : [];
        Supplies = NewSupplies();
        if (data.ContainsKey("supplies"))
        {
            var saved = ReadItems(data, "supplies", Supplies.Length * SupplyColumns);
            for (int i = 0; i < Supplies.Length; i++)
                Array.Copy(saved, i * SupplyColumns, Supplies[i], 0, SupplyColumns);
        }
        var miners = data.GetList<TagCompound>("miners").Take(8).ToArray();
        foreach (var entry in miners)
            Fleet.Add(new Miner { Position = Home, Cargo = ReadItems(entry, "cargo", CargoSize), Returning = true });
        Plan();
        // A different layout must inspect the actual terrain, even at overlapping levels.
        if (data.GetInt("shaftWidth") != ShaftWidth || data.GetInt("interval") != Interval)
        {
            Running = false;
            StationLog($"layout-replanned interval={Interval} height={TunnelHeight} gap={RockGap}");
            return;
        }
        sideDescent = data.GetBool("sideDescent");
        foreach (var link in data.GetList<TagCompound>("links"))
            AddShortShaft(link.GetInt("offset"), link.GetInt("top"), link.GetInt("end"));
        foreach (Point shaft in data.GetList<Point>("shortShafts"))
            AddShortShaft(shaft.X, shaft.Y);
        foreach (var entry in data.GetList<TagCompound>("routes"))
        {
            int side = entry.GetInt("side"), level = entry.GetInt("level");
            // Side shafts are reconstructed from actual ropes, including old saves.
            if (level == 0 ? side != 0 :
                side is not (-1 or 1) || level < Interval || level > 2400 || level % Interval != 0) continue;
            progress[(level, side)] = Math.Clamp(entry.GetInt("done"), 0, level == 0 ? 2400 : 500);
            if (level > 0 && entry.ContainsKey("beyond"))
                stretches[(level, side)] = entry.GetList<int>("beyond").Where(d => d is > 0 and <= 500).ToHashSet();
        }
        if (data.ContainsKey("repairAt")) repairAt = Math.Clamp(data.GetInt("repairAt"), -1, 2399);
        foreach (TagCompound saved in data.GetList<TagCompound>("lakeBypasses"))
            RestoreBypass(saved);
        RestoreProgress();
        if (!legacy && data.ContainsKey("selectedSite"))
        {
            Point site = data.Get<Point>("selectedSite");
            if (WorldGen.InWorld(site.X, site.Y, 20) && WorldGen.InWorld(site.X + ShaftWidth - 1, site.Y, 20) &&
                MaxDepth(site) >= 10)
            {
                pendingLayout = new Layout(site, Math.Clamp(data.GetInt("selectedDepth"), 10, MaxDepth(site)),
                    Math.Clamp(data.GetInt("selectedReach"), 5, 500));
                AwaitingMiner = HasPickaxe && data.GetBool("awaitingMiner") && !Automation.FastMiningTest && Fleet.Count == 0 && !Running;
            }
        }
        if (legacy || Mouth == Point.Zero) return;
        holdForStart = data.GetBool("holdForStart") || (Automation.FastMiningTest && data.GetBool("running"));
        for (int i = 0; i < miners.Length; i++)
            RestoreMiner(Fleet[i], miners[i]);
    }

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
        foreach (Route shaft in shortShafts) AddShortShaft(shaft.Offset, shaft.Level, shaft.LinkEnd);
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

    private IEnumerable<Item[]> Storage() =>
        Connected && room != null ? room.Storage() : Enumerable.Empty<Item[]>();

    internal string StockSummary() => StockMessage().ToString();

    internal static NetworkText MiningMessage(string key, params object[] args) =>
        NetworkText.FromKey("Mods.VeejaRobotAssistant.Mining." + key, args);

    internal NetworkText StockMessage()
    {
        int wood = 0, stone = 0, rope = 0, torch = 0, platforms = 0;
        foreach (var slots in SupplySources())
        foreach (var item in slots)
        {
            switch (SupplyRow(item))
            {
                case 0: torch += item.stack; break;
                case 1: rope += item.stack; break;
                case 2: stone += item.stack; break;
                case 3: wood += item.stack; break;
                case PlatformRow when !item.favorited: platforms += item.stack; break;
            }
        }
        if (Automation.FastMiningTest) return MiningMessage("TestStock", wood, stone);
        return MiningMessage("Stock", wood, stone, rope, torch, platforms);
    }

    internal string StorageSummary()
    {
        int count = 0, free = 0, total = 0;
        foreach (var slots in Storage())
        {
            count++;
            free += slots.Count(item => item.IsAir);
            total += slots.Length;
        }
        return PendingStacks > 0 ? Text("Migrating", PendingStacks) : Text("Chests", count, free, total);
    }

    internal void UnloadCargo(Item[] cargo)
    {
        // Use the same room inventory for both passes, across every unlocked chest.
        var boxes = Storage().ToArray();
        foreach (Item item in cargo)
        {
            if (item.IsAir) continue;
            // Merge across all boxes before taking an empty slot in any of them.
            foreach (var slots in boxes)
            {
                foreach (var target in slots)
                {
                    if (target.IsAir || target.type != item.type || target.stack >= target.maxStack) continue;
                    ItemLoader.TryStackItems(target, item, out _);
                    if (item.IsAir) break;
                }
                if (item.IsAir) break;
            }
            if (item.IsAir) continue;
            foreach (var slots in boxes)
            {
                int index = Array.FindIndex(slots, slot => slot.IsAir);
                if (index < 0) continue;
                slots[index] = item.Clone();
                item.TurnToAir();
                break;
            }
        }
    }

    internal bool Recall(Player player, Miner miner)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !Fleet.Contains(miner)) return false;
        int slot = Array.FindIndex(player.inventory, 0, 50, item => item.IsAir);
        if (slot < 0) { Main.NewText(Text("RecallNeedsSlot")); return false; }
        Item packed = new(ModContent.ItemType<MiningRemote>());
        if (packed.ModItem is not MiningRemote remote) return false;

        int before = miner.Cargo.Count(i => !i.IsAir);
        if (before > 0 && CheckRoom(false)) UnloadCargo(miner.Cargo);
        remote.PackCargo(miner.Cargo);
        int remaining = miner.Cargo.Count(i => !i.IsAir);
        Trace(miner, $"manual-recall cargoBefore={before} packed={remaining}");
        Release(miner);
        Fleet.Remove(miner);
        if (Fleet.Count == 0) Running = holdForStart = false;
        player.inventory[slot] = packed;
        Network.SyncSlot(player, slot);
        if (remaining > 0) Main.NewText(Text("PackedCargo", remaining));
        return true;
    }

    internal void PackComputer(Player player)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !Connected || Fleet.Count != 0 || Running) return;
        var source = player.GetSource_Misc("MiningRecall");
        WorldGen.KillTile(Desk.X, Desk.Y);
        if (Connected) return;
        foreach (var row in Supplies)
        foreach (var item in row)
            if (!item.IsAir) player.QuickSpawnItem(source, item, item.stack);
        foreach (var item in pending)
            if (!item.IsAir) player.QuickSpawnItem(source, item, item.stack);
        if (!pickaxe.IsAir) player.QuickSpawnItem(source, pickaxe, pickaxe.stack);
        var upgrades = (movement, cargoLevel);
        ClearWorld();
        (movement, cargoLevel) = upgrades;
    }

    private void ReturnHome(Miner m, string reason)
    {
        if (!m.Returning)
        {
            // After unloading, replay the verified approach to an isolated work face.
            if (m.Job != null && m.Trail.Count > 0 && (m.Transfer != null || m.Job.Cursor != 0))
            {
                var resume = new Queue<Point>(m.Trail.Reverse().Skip(1));
                if (m.Transfer != null)
                    foreach (Point step in m.Transfer) resume.Enqueue(step);
                m.Transfer = resume;
            }
            m.DrillTarget = null;
            m.DrillTime = 0;
            if (m.Trail.TryPeek(out Point start)) PlanReturn(m, start, blocked: false);
            Trace(m, $"return reason={reason} occupied={m.Cargo.Count(i => !i.IsAir)}/{m.Cargo.Length}");
        }
        m.ClaimedTorch = null;
        m.Returning = true;
        m.Switching = false;
    }

    private bool NeedsRope(Route route)
    {
        if (route.Direction != 0 || !Automation.Rope) return false;
        Point face = Face(route);
        if (!WorldGen.InWorld(face.X, face.Y, 12)) return false;
        Tile t = Main.tile[face.X, face.Y];
        return !t.HasTile || !RopeTile(t.TileType);
    }

    // Queue references, not live dictionary iterators. Fronts can disappear while a miner advances.
    private readonly Queue<Route> obstacleChecks = new();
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
            if (!r.FloodRisk || r.Obstacle is not Point p || WouldFlood(p)) continue;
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
            m.TravelRemaining = Automation.FastMiningTest ? FastTravelLimit : 0;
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
        int budget = Automation.FastMiningTest ? FastWorkLimit : 1;
        while (budget-- > 0 && m.Job is Route route && !m.Returning)
        {
            m.WorkAdvanced = false;
            Work(m, route);
            if (!m.WorkAdvanced || m.Job != route || m.PendingLoot.Count != 0 ||
                tick < m.SettleUntil || tick < m.WaterCheckAt || tick < m.RetryAt) break;
        }
    }

}
