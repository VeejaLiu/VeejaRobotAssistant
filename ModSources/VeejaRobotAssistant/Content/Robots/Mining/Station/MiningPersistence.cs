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
#if VEEJA_DEV
        logSamples.Clear();
        recentLogs.Clear();
        logWindow = suppressed = 0;
#endif
        nextSummary = 0;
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
                ["offset"] = r.Offset, ["top"] = r.Level, ["end"] = r.LinkEnd, ["target"] = r.LinkTarget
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
        Running = HasPickaxe && !legacy && Mouth != Point.Zero && data.GetBool("running") && !Accelerated;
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
        // A lower deployment limit must never discard existing miners or their cargo.
        var miners = data.GetList<TagCompound>("miners").ToArray();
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
            AddShortShaft(link.GetInt("offset"), link.GetInt("top"), link.GetInt("end"), link.GetInt("target"));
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
                AwaitingMiner = HasPickaxe && data.GetBool("awaitingMiner") && !Accelerated && Fleet.Count == 0 && !Running;
            }
        }
        if (legacy || Mouth == Point.Zero) return;
        holdForStart = data.GetBool("holdForStart") || (Accelerated && data.GetBool("running"));
        for (int i = 0; i < miners.Length; i++)
            RestoreMiner(Fleet[i], miners[i]);
    }

    // Save world coordinates and route identities, never NPC slots or references to live drops.
    private TagCompound SaveMiner(Miner m)
    {
        var entry = new TagCompound
        {
            ["cargo"] = m.Cargo.Select(ItemIO.Save).ToList(),
            ["position"] = m.Position, ["facing"] = m.Facing,
            ["returning"] = m.Returning, ["switching"] = m.Switching,
            ["accessStep"] = m.AccessStep, ["trail"] = m.Trail.Reverse().ToList()
        };
        if (m.AccessPath != null) entry["access"] = m.AccessPath.ToList();
        if (m.Job is not Route r) return entry;

        entry["job"] = new TagCompound
        {
            ["level"] = r.Level, ["side"] = r.Side, ["offset"] = r.Offset,
            ["cursor"] = r.Cursor, ["inward"] = r.Inward,
            ["stand"] = r.StandDepth, ["step"] = r.VerticalStep
        };
        if (m.Transfer != null) entry["transfer"] = m.Transfer.ToList();
        if (m.DrillTarget is Point drill)
        {
            entry["drill"] = drill;
            entry["drillTime"] = m.DrillTime;
            entry["drillType"] = (int)Main.tile[drill.X, drill.Y].TileType;
        }
        if (m.Vein.Count > 0)
        {
            entry["vein"] = m.Vein.ToList();
            entry["links"] = m.DrillPath.SelectMany(pair => new[] { pair.Key, pair.Value }).ToList();
        }
        if (m.GatherQueue.Count > 0)
        {
            entry["gatherSite"] = m.GatherSite;
            entry["gather"] = m.GatherQueue.Select(g => g.Cell).ToList();
            entry["types"] = m.GatherQueue.Select(g => g.Type).ToList();
        }
        if (m.FloorRepairs.Count > 0) entry["floors"] = m.FloorRepairs.ToList();
        if (m.WaterFace is Point face)
        {
            entry["water"] = face;
            entry["waterActions"] = m.WaterActions;
            entry["waterDelay"] = Math.Max(0, m.WaterCheckAt - tick);
        }
        return entry;
    }

    private static bool ValidWalk(IList<Point> path)
    {
        for (int i = 0; i < path.Count; i++)
        {
            Point p = path[i];
            if (!WorldGen.InWorld(p.X, p.Y, 4)) return false;
            if (i > 0 && Math.Abs(p.X - path[i - 1].X) + Math.Abs(p.Y - path[i - 1].Y) > 1)
                return false;
        }
        return true;
    }

    private void RestoreMiner(Miner m, TagCompound entry)
    {
        if (!entry.ContainsKey("position")) return; // Older saves have only cargo.
        if (!RestorePosition(m, entry))
        {
            Trace(m, "resume-fallback reason=invalid-position-or-path");
            return;
        }
        if (entry.ContainsKey("job") && (Running || holdForStart))
        {
            if (RestoreJob(m, entry))
                RestoreWork(m, entry);
            else
                ReturnHome(m, "saved-route-invalid");
        }
        Trace(m, $"resume position={m.Position} trail={m.Trail.Count} returning={m.Returning} job={m.Job?.Key} cursor={m.Job?.Cursor} held={holdForStart}");
    }

    private bool RestorePosition(Miner m, TagCompound entry)
    {
        Vector2 pos = entry.Get<Vector2>("position");
        if (!float.IsFinite(pos.X) || !float.IsFinite(pos.Y) ||
            !WorldGen.InWorld((int)(pos.X / 16), (int)(pos.Y / 16), 4)) return false;
        var access = entry.GetList<Point>("access");
        var trail = entry.GetList<Point>("trail");
        int step = entry.GetInt("accessStep");
        Point entrance = new(Mouth.X, Mouth.Y - 2);
        if (!ValidWalk(access) || !ValidWalk(trail)) return false;
        if (access.Count == 0)
        {
            // Miners can be walking between the dock and a parking spot.
            if (trail.Count != 0 || pos.Y != Home.Y || Math.Abs(pos.X - Home.X) > 16 * 16) return false;
        }
        else
        {
            if (access[0] != entrance || access[^1] != Dock || step < -1 || step >= access.Count) return false;
            if (trail.Count > 0 && (trail[0] != entrance || step != -1)) return false;
            Point anchor = trail.Count > 0 ? trail[^1] : access[Math.Min(step + 1, access.Count - 1)];
            Vector2 delta = pos - anchor.ToWorldCoordinates(16, 16);
            if (Math.Abs(delta.X) + Math.Abs(delta.Y) > 16.1f) return false;
            m.AccessPath = access.ToList();
            m.AccessStep = step;
            foreach (Point p in trail) m.Trail.Push(p);
        }

        m.Position = pos;
        m.Facing = entry.GetInt("facing") < 0 ? -1 : 1;
        m.Returning = entry.GetBool("returning");
        return true;
    }

    private bool RestoreJob(Miner m, TagCompound entry)
    {
        var job = entry.GetCompound("job");
        int level = job.GetInt("level"), side = job.GetInt("side"), offset = job.GetInt("offset");
        Route? r = Routes.FirstOrDefault(r => r.Level == level && r.Side == side && r.Offset == offset);
        if (r == null || r.Owner != null || level > SideLimit) return false;
        int cursor = job.GetInt("cursor"), stand = job.GetInt("stand"), step = job.GetInt("step");
        if (r.Auxiliary)
        {
            if (!Automation.Rope || (Repairing && SegmentEnd(r) > SideLimit) || cursor < 0 || cursor >= Depth || SegmentAt(offset, cursor) != r ||
                stand < 0 || stand > Depth || step is < -1 or > 1 || cursor < stand - 3 || cursor > stand)
                return false;
        }
        else if (side != 0)
        {
            int distance = cursor == 0 ? r.Done + 1 : cursor;
            if (distance < 1 || distance > Reach || r.Cleared(distance)) return false;
            r = r.FrontAt(distance, tick);
            if (r.Owner != null) return false;
            cursor = distance;
        }
        else if (ShaftCursor >= Depth) return false;

        var transfer = entry.GetList<Point>("transfer");
        if (!ValidWalk(transfer)) return false;
        if (entry.ContainsKey("transfer")) m.Transfer = new Queue<Point>(transfer);
        r.Cursor = cursor;
        r.Inward = job.GetBool("inward");
        r.StandDepth = stand;
        r.VerticalStep = step;
        if (SiteTaken(r, Face(r), r.Direction, m))
        {
            if (r.Side == 0) r.Cursor = 0;
            r.Inward = false;
            m.Transfer = null;
            return false;
        }
        r.Owner = m;
        m.Job = r;
        m.Switching = entry.GetBool("switching");
        m.Status = m.Switching ? "Switching" : r.Auxiliary ? "SideShaft" :
            side == 0 ? "Shaft" : side < 0 ? "Left" : "Right";
        return true;
    }

    private void RestoreWork(Miner m, TagCompound entry)
    {
        // Parents were inserted before children. Reject broken links and cycles.
        var links = entry.GetList<Point>("links");
        for (int i = 0; i + 1 < links.Count; i += 2)
        {
            Point p = links[i], parent = links[i + 1];
            if (!InBounds(p) || (p != parent && (!m.DrillPath.ContainsKey(parent) ||
                Math.Abs(p.X - parent.X) > 1 || Math.Abs(p.Y - parent.Y) > 1))) continue;
            m.DrillPath.TryAdd(p, parent);
        }
        foreach (Point p in entry.GetList<Point>("vein"))
            if (m.DrillPath.ContainsKey(p) && reservedOre.Add(p)) m.Vein.Enqueue(p);

        var cells = entry.GetList<Point>("gather");
        var types = entry.GetList<int>("types");
        if (cells.Count > 0) m.GatherSite = entry.Get<Vector2>("gatherSite");
        for (int i = 0; i < Math.Min(cells.Count, types.Count); i++)
            if (InBounds(cells[i]) && Gatherable(types[i]) && reservedGatherables.Add(cells[i]))
                m.GatherQueue.Enqueue((cells[i], types[i]));
        foreach (Point p in entry.GetList<Point>("floors"))
            if (InBounds(p)) m.FloorRepairs.Enqueue(p);

        Point drill = entry.ContainsKey("drill") ? entry.Get<Point>("drill") : Point.Zero;
        if (InBounds(drill) &&
            Main.tile[drill.X, drill.Y] is { HasTile: true } tile && tile.TileType == entry.GetInt("drillType"))
        {
            m.DrillTarget = drill;
            m.DrillTime = Math.Clamp(entry.GetInt("drillTime"), 0, DigTicks * 100 - 1);
        }
        if (entry.ContainsKey("water") && entry.Get<Point>("water") == Face(m.Job!))
        {
            m.WaterFace = Face(m.Job!);
            m.WaterActions = Math.Clamp(entry.GetInt("waterActions"), 0, 24);
            m.WaterCheckAt = tick + Math.Clamp(entry.GetInt("waterDelay"), 0, WaterWorkTicks);
        }
    }
}
