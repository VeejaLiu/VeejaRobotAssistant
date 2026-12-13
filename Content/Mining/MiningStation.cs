using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace VeejaRobotAssistant.Content.Mining;

internal enum SupplyNeed { None, Rope, Floor, Roof, Wall, Stone, Torch, WaterTorch, LightStone }

internal sealed class Route(int level, int side, int offset = 0)
{
    internal SupplyNeed Waiting;
    internal Point LightFace;
    internal int LightDirection;
    internal bool LightUpward;
    internal int LightRetryAt;
    internal int BypassRetryAt;
    // An altar can split a branch. Keep the real gap, and try other reachable fronts.
    internal readonly HashSet<int> AltarStops = new();
    internal readonly int Level = level, Side = side;
    internal readonly int Offset = offset;
    internal int VerticalStep, StandDepth;
    internal bool Reachable;
    internal bool Auxiliary => Offset != 0;
    internal (int Level, int Side) Key => Auxiliary ? (0, Offset) : (Level, Side);
    internal int Done;
    // Done is the contiguous prefix. A side shaft can open a separate stretch.
    internal readonly HashSet<int> Beyond = new();
    internal int Cursor;
    internal bool Inward;
    internal int Direction => Inward ? -Side : Side;
    internal int Distance => Cursor == 0 ? Done + 1 : Cursor;
    internal int Completed => Done + Beyond.Count;
    internal bool Cleared(int distance) => distance <= Done || Beyond.Contains(distance);

    internal bool Advance(int limit)
    {
        if (Side == 0) return ++Done == limit;
        int d = Distance;
        Beyond.Add(d);
        while (Beyond.Remove(Done + 1)) Done++;
        Cursor = d + (Inward ? -1 : 1);
        return Cursor < 1 || Cursor > limit || Cleared(Cursor);
    }
    internal Miner? Owner;
    internal Point? Obstacle;
    internal bool FloodRisk;
    internal bool WaterBehind;
    internal string? ProblemKey;
    internal Point ProblemLocation;
    internal int? ObstacleSignature;
}

internal sealed class Miner
{
    internal Vector2 Position;
    internal required Item[] Cargo;
    internal Item? ClaimedTorch;
    internal readonly List<MiningDrop> PendingLoot = new();
    internal Route? Job;
    internal bool Returning;
    internal bool Switching;
    internal bool ContinueRopeWork;
    internal string Status = "Idle";
    internal string StatusText => MiningStation.Text(Returning && Status is not
        ("DepotFull" or "Stalled" or "ClearingFall") ? "Returning" : Status);
    internal readonly Queue<Point> Vein = new();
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
    internal int AccessStep;
    internal readonly Stack<Point> Trail = new();
    internal Queue<Point>? Transfer;
    internal int Facing = 1, Motion, DrillTime, FrameTick;
    internal Point? DrillTarget;
    internal string? LastIssue;
    internal int RetryAt;
    internal bool Drilled;
    internal float MoveCredit;
    internal int LastMoveTick = -1;
    internal Point? SandFace;
    internal int SandChecks, SettleUntil;
    internal Point? RecoveryCell;
    internal int RecoveryAttempts;
}

public sealed partial class MiningStation : ModSystem
{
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
        room!.FloorY + 2);

    internal bool SetMouth(Point p)
    {
        if (!CheckRoom(true) || !ValidateMouth(p)) return false;
        if (Mouth == p) return true;
        Running = false;
        Mouth = p;
        Depth = Math.Max(10, Depth);
        Plan();
        return true;
    }

    internal void ToggleWork()
    {
        if (Running) Running = false;
        else if (Mouth == Point.Zero) Main.NewText(Text("Pick"));
        else if (CheckRoom(true)) Running = ValidateMouth(Mouth);
        if (Running && Automation.PreventFlooding) InspectShaft();
        if (Running && Automation.Rope) InspectSideShafts();
        StationLog($"running={Running} speed={MoveMultiplier}x fleet={Fleet.Count} depth={Depth} reach={Reach} drive={drive} movement={movement} cargo={CargoSize} " +
            $"ticksPerTile={DigTicks} drillBudget={(Automation.FastMiningTest ? 2 : 1)} sealTicks={WaterWorkTicks} interval={Interval} rope={Automation.Rope} lights={Automation.Lights} bridge={Automation.Bridge} " +
            $"track={Automation.Track} collect={Automation.CollectTerrain} supplyReturn={Automation.SupplyReturn} " +
            $"fullReturn={Automation.FullReturn} stock={StockSummary()}");
    }
    internal bool Running;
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
    internal bool Repairing => repairAt >= 0 && Routes.Count > 0 && repairAt < Routes[0].Done;
    private int ShaftCursor => Repairing ? repairAt : Routes[0].Done;
    internal Point Face(Route route) => new(Mouth.X + (route.Side switch
    {
        -1 => -route.Distance,
        1 => ShaftWidth - 1 + route.Distance,
        _ => route.Offset
    }), Mouth.Y + (route.Auxiliary ? route.Cursor : route.Side == 0 ? ShaftCursor : route.Level - 1));
    internal readonly List<Miner> Fleet = new();
    internal readonly List<Route> Routes = new();
    // Only pre-upgrade worlds have private storage. Never serialize live chest contents.
    private Item[] pending = [];
    internal int PendingStacks => pending.Count(i => !i.IsAir);
    private int tick;
    private readonly HashSet<Point> reservedOre = new();
    private readonly HashSet<Point> reservedGatherables = new();

    public override void ClearWorld()
    {
        Mouth = Desk = Point.Zero;
        room = null;
        legacy = false;
        Fleet.Clear();
        Routes.Clear();
        ropeSegments.Clear();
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
        Running = false;
        drive = movement = cargoLevel = 1;
        Depth = 120;
        Reach = 50;
        tick = 0;
    }

    public override void SaveWorldData(TagCompound tag)
    {
        if (movement > 1) tag["miningMovement"] = movement;
        if (cargoLevel > 1) tag["miningCargo"] = cargoLevel;
        if (drive > 1) tag["miningDrive"] = drive;
        if (!Installed) return;
        RememberProgress();
        var data = new TagCompound {
            ["deskX"] = Desk.X, ["deskY"] = Desk.Y, ["legacy"] = legacy,
            ["x"] = Mouth.X, ["y"] = Mouth.Y, ["running"] = Running,
            ["depth"] = Depth, ["reach"] = Reach, ["shaftWidth"] = ShaftWidth, ["interval"] = Interval,
            ["supplies"] = Supplies.SelectMany(row => row).Select(ItemIO.Save).ToList(),
            ["miners"] = Fleet.Select(m => new TagCompound {
                ["cargo"] = m.Cargo.Select(ItemIO.Save).ToList()
            }).ToList(),
            ["repairAt"] = repairAt,
            ["routes"] = progress.Select(r => new TagCompound {
                ["level"] = r.Key.Level, ["side"] = r.Key.Side, ["done"] = r.Value,
                ["beyond"] = stretches.TryGetValue(r.Key, out var extra) ? extra.Order().ToList() : new List<int>()
            }).ToList()
        };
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
        movement = Math.Clamp(tag.GetInt("miningMovement"), 1, 3);
        cargoLevel = Math.Clamp(tag.GetInt("miningCargo"), 1, 4);
        drive = tag.ContainsKey("miningDrive") ? Math.Clamp(tag.GetInt("miningDrive"), 1, 3) : 1;
        if (!tag.ContainsKey("mine")) return;
        var data = tag.GetCompound("mine");
        Mouth = new Point(data.GetInt("x"), data.GetInt("y"));
        legacy = !data.ContainsKey("deskX") || data.GetBool("legacy");
        Desk = legacy ? new Point(Mouth.X - 4, Mouth.Y - 2) : new Point(data.GetInt("deskX"), data.GetInt("deskY"));
        if (!WorldGen.InWorld(Desk.X, Desk.Y, 1)) { Desk = Point.Zero; return; }
        if (!WorldGen.InWorld(Mouth.X, Mouth.Y, 20)) Mouth = Point.Zero;
        Running = !legacy && Mouth != Point.Zero && data.GetBool("running") && !Automation.FastMiningTest;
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
        foreach (var entry in data.GetList<TagCompound>("miners").Take(8))
            Fleet.Add(new Miner { Position = Home, Cargo = ReadItems(entry, "cargo", CargoSize), Returning = true });
        Plan();
        // A different layout must inspect the actual terrain, even at overlapping levels.
        if (data.GetInt("shaftWidth") != ShaftWidth || data.GetInt("interval") != Interval)
        {
            Running = false;
            StationLog($"layout-replanned interval={Interval} height={TunnelHeight} gap={RockGap}");
            return;
        }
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
        RestoreProgress();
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
    }

    internal void Plan(bool preserveProgress = false)
    {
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
            repairAt = -1;
        }
        foreach (var m in Fleet)
        {
            Release(m);
            if (m.AccessPath != null) m.Returning = true;
        }
        Routes.Clear();
        Routes.Add(new Route(0, 0));
        for (int level = Interval; level <= Depth; level += Interval)
        {
            Routes.Add(new Route(level, -1));
            Routes.Add(new Route(level, 1));
        }
        ropeSegments.Clear();
        for (int offset = RopeSpacing; offset <= Reach; offset += RopeSpacing)
        for (int level = Interval; level <= Depth; level += Interval)
        for (int x = -offset; x <= offset; x += 2 * offset)
        {
            Route segment = new(level, 0, x);
            ropeSegments.Add((x, level), segment);
            Routes.Add(segment);
        }
        if (preserveProgress) RestoreProgress();
    }

    private void Release(Miner m)
    {
        m.ContinueRopeWork = false;
        m.ClaimedTorch = null;
        if (m.Job != null)
        {
            m.Job.Owner = null;
            if (!m.Job.Auxiliary) m.Job.Cursor = 0;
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
        foreach (var r in Routes)
        {
            if (r.Obstacle == null) continue;
            if (!force && r.ObstacleSignature is int old && SiteSignature(r) == old)
            {
                skipped++;
                continue;
            }
            r.Obstacle = null;
            r.AltarStops.Clear();
        }
        StationLog($"retry-obstacles force={force} unchanged={skipped}");
        return skipped;
    }

    private IEnumerable<Item[]> Storage() =>
        Connected && room != null ? room.Storage() : Enumerable.Empty<Item[]>();

    internal string StockSummary()
    {
        int wood = 0, stone = 0, rope = 0, torch = 0;
        foreach (var slots in SupplySources())
        foreach (var item in slots)
        {
            switch (SupplyRow(item))
            {
                case 0: torch += item.stack; break;
                case 1: rope += item.stack; break;
                case 2: stone += item.stack; break;
                case 3: wood += item.stack; break;
            }
        }
        return Text("Stock", wood, stone, rope, torch);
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

    private void Unload(Item[] cargo)
    {
        foreach (Item item in cargo)
        {
            if (item.IsAir) continue;
            // Merge across all boxes before taking an empty slot in any of them.
            foreach (var slots in Storage())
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
            foreach (var slots in Storage())
            {
                int index = Array.FindIndex(slots, slot => slot.IsAir);
                if (index < 0) continue;
                slots[index] = item.Clone();
                item.TurnToAir();
                break;
            }
        }
    }

    internal void Recall(Player player)
    {
        if (Running || Fleet.Any(m => !Docked(m))) return;
        var source = player.GetSource_Misc("MiningRecall");
        if (Fleet.Count > 0)
        {
            var last = Fleet[^1];
            Release(last);
            foreach (var item in last.Cargo)
                if (!item.IsAir) player.QuickSpawnItem(source, item, item.stack);
            Fleet.RemoveAt(Fleet.Count - 1);
            player.QuickSpawnItem(source, ModContent.ItemType<MiningRemote>());
        }
        else
        {
            if (!Connected) return;
            WorldGen.KillTile(Desk.X, Desk.Y);
            if (Connected) return;
            foreach (var row in Supplies)
            foreach (var item in row)
                if (!item.IsAir) player.QuickSpawnItem(source, item, item.stack);
            foreach (var item in pending)
                if (!item.IsAir) player.QuickSpawnItem(source, item, item.stack);
            var upgrades = (drive, movement, cargoLevel);
            ClearWorld();
            (drive, movement, cargoLevel) = upgrades;
        }
    }

    private void ReturnHome(Miner m, string reason)
    {
        m.ContinueRopeWork = false;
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
            Trace(m, $"return reason={reason} occupied={m.Cargo.Count(i => !i.IsAir)}/{m.Cargo.Length}");
        }
        m.ClaimedTorch = null;
        m.Returning = true;
        m.Switching = false;
    }

    private bool NeedsRope(Route route)
    {
        if (route.Side != 0 || !Automation.Rope) return false;
        Point face = Face(route);
        if (!WorldGen.InWorld(face.X, face.Y, 12)) return false;
        Tile t = Main.tile[face.X, face.Y];
        return !t.HasTile || !RopeTile(t.TileType);
    }

    private Route? NextRoute(Miner miner)
    {
        // A finished run holds first refusal only until this dispatch. If the
        // worker cannot reach another gap, the rest of the fleet may take over.
        miner.ContinueRopeWork = false;
        // A miner can spend its own cargo or shared stock. Cache misses only for this dispatch.
        int missing = 0;
        bool? torches = null, ropes = null;
        bool CanStart(Route r, Point face, int direction, bool upward)
        {
            if (!InBounds(face)) return true; // Work reports the world boundary.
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
        var shaft = Routes[0];
        if (Repairing && shaft.Owner == null && shaft.Obstacle == null && Ready(shaft) && CanStart(shaft, Face(shaft), 0, false))
        {
            if (!RepairAccessClear()) return null;
            Trace(miner, $"route-choice reason=shaft-repair from={repairAt} depth={shaft.Done}");
            return shaft;
        }
        int depth = miner.Trail.TryPeek(out var at) ? at.Y + 2 - Mouth.Y : 0;
        var jobs = new HashSet<Route>();
        if (Automation.Rope && !Repairing && ShaftCursor >= Interval &&
            !Fleet.Any(other => other != miner &&
                (other.Job?.Auxiliary == true || other.ContinueRopeWork)))
        {
            foreach (Route link in ropeSegments.Values)
            {
                if (link.Owner != null || link.Obstacle != null || link.Done >= Limit(link) ||
                    link.Level > ShaftCursor || !link.Reachable || !Ready(link)) continue;
                jobs.Add(link);
            }
            if (jobs.Count > 0 && FindTransfer(miner, jobs, CanStart, shaftsOnly: true) is Route repair) return repair;
            jobs.Clear();
        }
        Route? best = null;
        // Plan lists unlocked levels from shallow to deep, left before right.
        foreach (var r in Routes.Skip(1))
        {
            if (r.Auxiliary) continue;
            if (r.Level > ShaftCursor) break;
            if (r.Owner != null || r.Done >= Reach || (r.Obstacle != null &&
                (r.AltarStops.Count == 0 || tick < r.BypassRetryAt)) || !Ready(r)) continue;
            jobs.Add(r);
            if (r.AltarStops.Contains(r.Distance) || !CanStart(r, Face(r), r.Side, false)) continue;
            best ??= r;
            if (r.Level == depth && best.Level != depth) best = r;
        }
        if (FindTransfer(miner, jobs, CanStart) is Route nearby) return nearby;
        foreach (Route r in jobs)
            if (r.AltarStops.Contains(r.Distance)) r.BypassRetryAt = tick + 300;
        if (best != null)
        {
            Trace(miner, $"route-choice depth={depth} level={best.Level} side={best.Side} branch={best.Done} reason={(depth == best.Level ? "same-level" : "shallowest-open")}");
            return best;
        }
        if (Repairing || shaft.Owner != null || shaft.Obstacle != null || shaft.Done >= Limit(shaft) || !Ready(shaft) ||
            !CanStart(shaft, Face(shaft), 0, false)) return null;
        jobs.Clear();
        jobs.Add(shaft);
        if (FindTransfer(miner, jobs, CanStart) is Route main) return main;
        Trace(miner, $"route-choice depth={depth} shaft={shaft.Done} reason=no-open-branch");
        return shaft;
    }

    public override void PostUpdateWorld()
    {
        if (Main.netMode != NetmodeID.SinglePlayer) return;
        ClosePassedDoors();
        if (!Installed) return;
        if (Running && Automation.Rope && tick % 60 == 0) InspectSideShafts();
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
            if (valid && PendingStacks > 0) Unload(pending);
            if (Running && valid) Running = ValidateMouth(Mouth);
            foreach (Route r in Routes)
            {
                if (r.Obstacle != null && (r.ProblemKey == "NeedGoldKey" && RoomKey(ItemID.GoldenKey) != null ||
                    r.ProblemKey == "NeedShadowKey" && RoomKey(ItemID.ShadowKey) != null))
                {
                    r.Obstacle = null;
                    r.ProblemKey = null;
                }
                if (!r.FloodRisk || r.Obstacle is not Point p || WouldFlood(p)) continue;
                r.Obstacle = null;
                r.FloodRisk = false;
                StationLog($"water-barrier cleared at={p} level={r.Level} side={r.Side}");
            }
        }
        foreach (var m in Fleet)
        {
            m.Motion = 0;
            m.FrameTick++;
            if (m.Trail.Count > 0 && m.FrameTick % 3 == 0 && m.PendingLoot.Count == 0)
                CollectNearby(m);
            if (!Running || m.Returning)
            {
                if (!Running && m.Job != null) Release(m);
                if (!m.Returning && !Docked(m)) ReturnHome(m, "paused");
                if (!Retrace(m) || !FollowAccess(m, true) || !WalkFloor(m, Parking(m))) continue;
                if (m.Status == "DepotFull" && tick % 30 != 0) continue;
                bool carrying = m.Cargo.Any(i => !i.IsAir);
                if (carrying) Unload(m.Cargo);
                if (m.Cargo.Any(i => !i.IsAir))
                {
                    if (m.Status != "DepotFull") Trace(m, "retry=storage-full");
                    m.Status = "DepotFull";
                    m.Returning = true;
                    continue;
                }
                if (carrying) Trace(m, "unloaded");
                m.Returning = false;
                m.Status = "Idle";
                if (!Running) continue;
            }
            if (m.Job == null)
            {
                if (tick % 15 != 0) continue;
                var next = NextRoute(m);
                if (next == null)
                {
                    bool waiting = Routes.Any(WaitingForStock);
                    if (waiting && m.Status != "Supply" && Logging)
                        Trace(m, $"dispatch-wait needs={string.Join(",", Routes.Where(WaitingForStock)
                            .GroupBy(r => r.Waiting).Select(g => $"{g.Key}={g.Count()}"))} {StockSummary()}");
                    m.Status = waiting ? "Supply" : "Idle";
                    if (waiting && !Automation.SupplyReturn && !Repairing) continue;
                    if (m.AccessPath != null || m.Position != Parking(m).ToWorldCoordinates(16, 16))
                        ReturnHome(m, waiting ? "missing-supplies" : "no-available-route");
                    continue;
                }
                m.Switching = m.Trail.Count > 0;
                Trace(m, $"assign level={next.Level} side={next.Side} done={next.Completed} underground={m.Switching} drive={drive} ticksPerTile={DigTicks} offset={next.Offset}");
                m.LastIssue = null;
                if (next.Waiting != SupplyNeed.None)
                    Trace(m, $"supply-resumed need={next.Waiting} level={next.Level} side={next.Side} offset={next.Offset}");
                if (next.AltarStops.Count > 0)
                    Trace(m, $"altar-bypass level={next.Level} side={next.Side} distance={next.Distance} inward={next.Inward}");
                SupplyNeed required = next.Waiting;
                next.Waiting = SupplyNeed.None;
                next.Owner = m;
                m.Job = next;
                Point planned = Face(next);
                if (next.Auxiliary && NeedsRope(next) && FindSupply(m, rope: true) == null)
                {
                    Need(m, SupplyNeed.Rope);
                    continue;
                }
                if (InBounds(planned) && !HasLight(planned, next.Direction, upward: next.VerticalStep < 0))
                {
                    // Reserve one real unit during travel. No inventory mutation until placement.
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
            m.Drilled = false;
            Work(m, m.Job);
            // Only a successful drill permits a second step. It revalidates the
            // work face and cannot advance movement, water or return timers twice.
            if (Automation.FastMiningTest && m.Drilled && !m.Returning && m.Job != null &&
                m.PendingLoot.Count == 0 && tick >= m.WaterCheckAt)
                Work(m, m.Job);
        }
    }

}
