using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using VeejaRobotAssistant.Common;

namespace VeejaRobotAssistant.Content.Mining;

public sealed partial class MiningStation
{
    // Ordinary soil, early ores and natural gem blocks only.
    private static int Ore(int tile) => tile switch
    {
        TileID.Copper => ItemID.CopperOre, TileID.Tin => ItemID.TinOre,
        TileID.Iron => ItemID.IronOre, TileID.Lead => ItemID.LeadOre,
        TileID.Silver => ItemID.SilverOre, TileID.Tungsten => ItemID.TungstenOre,
        TileID.Gold => ItemID.GoldOre, TileID.Platinum => ItemID.PlatinumOre,
        TileID.Demonite => ItemID.DemoniteOre, TileID.Crimtane => ItemID.CrimtaneOre,
        TileID.Amethyst => ItemID.Amethyst, TileID.Topaz => ItemID.Topaz,
        TileID.Sapphire => ItemID.Sapphire, TileID.Emerald => ItemID.Emerald,
        TileID.Ruby => ItemID.Ruby, TileID.Diamond => ItemID.Diamond,
        TileID.AmberStoneBlock => ItemID.Amber,
        _ => 0
    };

    private static int Yield(int tile) => tile switch
    {
        TileID.Dirt or TileID.Grass => ItemID.DirtBlock,
        TileID.Stone => ItemID.StoneBlock, TileID.Mud => ItemID.MudBlock,
        TileID.SnowBlock => ItemID.SnowBlock, TileID.IceBlock => ItemID.IceBlock,
        TileID.ClayBlock => ItemID.ClayBlock,
        _ => Ore(tile)
    };

    private static bool Unsafe(Tile t) => t.LiquidAmount > 0 && t.LiquidType != LiquidID.Water;

    private static bool Wired(Tile t) => t.RedWire || t.BlueWire || t.GreenWire || t.YellowWire;

    // These decorations do not seal water. Keep the list narrow so furniture stays protected.
    private static bool Herb(int type) => type is TileID.ImmatureHerbs or TileID.MatureHerbs or TileID.BloomingHerbs;

    private static bool Vine(int type) => type is TileID.Vines or TileID.MushroomVines or TileID.JungleVines
        or TileID.HallowedVines or TileID.CrimsonVines or TileID.CorruptVines or TileID.AshVines;

    private static bool CoinPile(int type) => type is TileID.CopperCoinPile or TileID.SilverCoinPile
        or TileID.GoldCoinPile or TileID.PlatinumCoinPile;

    private static bool Gatherable(int type) => CoinPile(type) || Vine(type) || type is TileID.Cobweb or TileID.ExposedGems
        or TileID.MushroomPlants or TileID.Cattail or TileID.Seaweed;

    private static bool Decoration(int type) => Herb(type) || Gatherable(type) || SealDecoration(type) || type is TileID.WaterDrip or TileID.HoneyDrip or TileID.LavaDrip or TileID.SandDrip
        or TileID.DyePlants
        or TileID.LargePiles or TileID.LargePiles2 or TileID.Pots;

    private bool Safe(Point p) => ProtectionAt(p, out _) == null;

    private string? ProtectionAt(Point p, out Point at, bool sealingLava = false)
    {
        at = p;
        if (p.Y >= BottomLimit) return "BottomProtected";
        if (!WorldGen.InWorld(p.X, p.Y, 12) || room?.Protects(p) == true) return "WaterProtected";
        Tile center = Main.tile[p.X, p.Y];
        if (Unsafe(center) && !(sealingLava && Automation.PreventFlooding &&
            center.LiquidType == LiquidID.Lava && (InBounds(p) || CanSealMargin(p)))) return "WaterLiquid";
        if (!InBounds(p))
        {
            if (center.HasActuator || center.IsActuated) return "WaterActuator";
            if (Wired(center)) return "WaterWiring";
        }
        for (int x = p.X - 1; x <= p.X + 1; x++)
        for (int y = p.Y - 1; y <= p.Y + 1; y++)
        {
            Tile t = Main.tile[x, y];
            at = new(x, y);
            // With sealing enabled, ManageWater isolates the exposed edges before Dig.
            // A diagonal pool behind intact rock cannot flow into the cut.
            if (!Automation.PreventFlooding && t.LiquidAmount > 0 && t.LiquidType == LiquidID.Lava)
                return "WaterLiquid";
            if (!t.HasTile) continue;
            if (MiningControlTile.IsComputer(t)) return "WaterProtected";
            if (Main.tileFrameImportant[t.TileType] && !Decoration(t.TileType) && !Salvageable(t.TileType) &&
                NeedsClearing(t))
                return "WaterFurniture";
        }
        return null;
    }

    internal static bool NeedsClearing(Tile tile) => tile.HasTile &&
        !RopeTile(tile.TileType) && !TorchTile(tile.TileType) && tile.TileType is not (TileID.Platforms or TileID.Bubble);

    // Avoid invoking other mods' CanKillTile hooks on every frame. Dig revalidates on use.
    internal bool CanPreviewDig(Point p, Tile tile) => Safe(p) && DrillAllows(tile.TileType) &&
        (Decoration(tile.TileType) || Salvageable(tile.TileType) ||
            ((Yield(tile.TileType) != 0 || NativeTerrain(tile.TileType)) && !WouldFlood(p)));

    // Also cap lava immediately below a cut before opening the floor.
    private static bool WouldFlood(Point p)
    {
        return Automation.PreventFlooding && (Wet(p) || Wet(new(p.X, p.Y - 1)) ||
            Wet(new(p.X - 1, p.Y)) || Wet(new(p.X + 1, p.Y)) || ExposedLava(new(p.X, p.Y + 1)));
    }

    private void Block(Miner m, Point p, string reason = "protected-or-unsafe", bool waterBehind = false)
    {
        if (reason != "water-barrier")
        {
            Route r = m.Job!;
            r.ProblemKey = ProtectionAt(p, out Point cause);
            r.ProblemLocation = r.ProblemKey == null ? p : cause;
            r.ProblemKey = reason switch
            {
                "gold-key" => "NeedGoldKey",
                "shadow-key" => "NeedShadowKey",
                "chest-locked" => "ChestLocked",
                "chest-busy" => "ChestBusy",
                "chest-missing" => "ChestMissing",
                "chest-incomplete" => "ChestIncomplete",
                "chest-removal-denied" => "ChestRemovalDenied",
                _ => r.ProblemKey
            };
            if (reason == "sand-unstable") r.ProblemKey = "UnstableSand";
            if (reason == "no-light-site") r.ProblemKey = "NoLightSite";
            if (reason == "drill-tier") r.ProblemKey = "NeedDrillII";
            if (r.ProblemKey != null)
                Trace(m, $"protection reason={r.ProblemKey} face={p} {WaterSample(r.ProblemLocation)}");
        }
        Route job = m.Job!;
        Point causeTile = job.ProblemLocation;
        if (job.ProblemKey == "WaterFurniture" && WorldGen.InWorld(causeTile.X, causeTile.Y, 12) &&
            Main.tile[causeTile.X, causeTile.Y] is { HasTile: true, TileType: TileID.DemonAltar })
        {
            job.ProblemKey = "AltarProtected";
            if (job.Side != 0) job.AltarStops.Add(job.Distance);
            Trace(m, $"altar-protected tile={causeTile} level={job.Level} distance={job.Distance}");
        }
        else job.AltarStops.Clear();
        Obstacle(m, p, reason == "unsupported-tile" ? "unsupported" : "player", reason);
        m.Job!.Obstacle = p;
        m.Job.ObstacleSignature = m.Job.ProblemKey is "WaterWiring" or "WaterActuator" or "WaterFurniture" or "WaterProtected" or "AltarProtected" ||
            reason is "unsupported-tile" or "missing-floor" ? SiteSignature(m.Job) : null;
        m.Job.FloodRisk = reason == "water-barrier" && job.ProblemKey != "AltarProtected";
        m.Job.WaterBehind = waterBehind;
        Release(m);
    }

    private void Need(Miner m, SupplyNeed need)
    {
        Trace(m, $"supply-missing need={need} action=defer autoReturn={Automation.SupplyReturn}");
        m.Job!.Waiting = need;
        Release(m);
        m.Status = "Supply";
    }

    private void Place(Miner m, Point p, Item stack, bool sealingLava = false)
    {
        if (ProtectionAt(p, out _, sealingLava) != null || Main.tile[p.X, p.Y].HasTile) { Block(m, p); return; }
        if (!TryPlaceBlock(p, stack.createTile, stack, stack.placeStyle)) Block(m, p, "placement-denied");
    }

    private static bool TryPlaceBlock(Point p, int type, Item stack, int style = 0)
    {
        WorldGen.PlaceTile(p.X, p.Y, type, mute: true, forced: true, style: style);
        Tile placed = Main.tile[p.X, p.Y];
        if (!placed.HasTile || placed.TileType != type) return false;
        if (--stack.stack == 0) stack.TurnToAir();
        return true;
    }

    private void ClearDecoration(Miner m, Point p, bool sealingLava = false)
    {
        if (ProtectionAt(p, out _, sealingLava) != null) { Block(m, p); return; }
        Tile tile = Main.tile[p.X, p.Y];
        int type = tile.TileType;
        if (!tile.HasTile || !Decoration(type)) return;
        if (!WorldGen.CanKillTile(p.X, p.Y)) { Block(m, p, "break-denied"); return; }
        m.DrillTarget = null;
        if (type is TileID.Pots or TileID.DyePlants || Herb(type) || Gatherable(type))
        {
            BreakForLoot(m, p, type switch
            {
                TileID.Pots => "pot", TileID.Cobweb => "web", TileID.DyePlants => "dye",
                TileID.ExposedGems => "gem", TileID.MushroomPlants or TileID.Cattail or TileID.Seaweed => "plant",
                TileID.LongMoss => "moss", _ when Vine(type) => "vine", _ when CoinPile(type) => "coin", _ => "herb"
            });
            CollectPending(m);
        }
        else WorldGen.KillTile(p.X, p.Y, noItem: true);
        if (Main.tile[p.X, p.Y].HasTile && Main.tile[p.X, p.Y].TileType == type)
        {
            Block(m, p, "tile-unchanged");
            return;
        }
        if (type == TileID.Cobweb || Vine(type)) QueueGatherables(m, p, type);
        if (Logging) Trace(m, $"decoration-cleared tile={p} type={TileID.Search.GetName(type)}");
    }

    private bool DrillReady(Miner m, Point p, int type)
    {
        if (m.DrillTarget != p)
        {
            m.DrillTarget = p;
            m.DrillTime = 0;
            Trace(m, $"drill-start tile={p} type={type} duration={DigTicks}");
        }
        Vector2 offset = p.ToWorldCoordinates() - m.Position;
        m.Facing = offset.X < 0 ? -1 : 1;
        m.Motion = offset.Y > Math.Abs(offset.X) ? 4 : 3;
        if (++m.DrillTime < DigTicks) return false;
        m.DrillTarget = null;
        return true;
    }

    private bool DrillAllows(int type) => drive >= 2 || type is not (TileID.Demonite or TileID.Crimtane);

    private void Dig(Miner m, Point p)
    {
        Tile t = Main.tile[p.X, p.Y];
        int drop = Yield(t.TileType);
        if (WorldGen.InWorld(p.X, p.Y, 12) && WouldFlood(p))
        {
            Block(m, p, "water-barrier");
            return;
        }
        // Clear a touching rolling object before tile framing can dislodge it.
        ReadOnlySpan<Point> neighbors = [new(p.X, p.Y - 1), new(p.X, p.Y + 1),
            new(p.X - 1, p.Y), new(p.X + 1, p.Y)];
        foreach (Point neighbor in neighbors)
        {
            Tile adjacent = Main.tile[neighbor.X, neighbor.Y];
            if (adjacent.HasTile && Gatherable(adjacent.TileType) && InBounds(neighbor) &&
                Safe(neighbor) && WorldGen.CanKillTile(neighbor.X, neighbor.Y))
            {
                ClearDecoration(m, neighbor);
                return;
            }
            if (!adjacent.HasTile || !RollingObject(adjacent.TileType)) continue;
            Salvage(m, neighbor);
            return;
        }
        Tile above = Main.tile[p.X, p.Y - 1];
        if (above.HasTile && Salvageable(above.TileType) && !IsTorch(above) && InBounds(new(p.X, p.Y - 1)))
        {
            Salvage(m, new(p.X, p.Y - 1));
            return;
        }
        if (!DrillAllows(t.TileType)) { Block(m, p, "drill-tier"); return; }
        bool native = t.TileType is TileID.Demonite or TileID.Crimtane || (drop == 0 && NativeTerrain(t.TileType));
        if (!t.HasTile || !Safe(p) || !WorldGen.CanKillTile(p.X, p.Y) ||
            (drop == 0 && (!native || !CanMineTerrain(p, t.TileType))))
        {
            Block(m, p, drop == 0 ? "unsupported-tile" : "break-denied");
            return;
        }
        bool leave = !Automation.CollectTerrain && drop is (ItemID.DirtBlock or ItemID.StoneBlock);
        if (!leave && !m.Cargo.Any(i => i.IsAir || (i.type == drop && i.stack < i.maxStack)))
        {
            m.Status = "Full";
            if (Automation.FullReturn) ReturnHome(m, "cargo-full");
            return;
        }
        if (!DrillReady(m, p, t.TileType)) return;
        int original = t.TileType;
        if (native)
            BreakForLoot(m, p, "terrain");
        else if ((above.HasTile && (Herb(above.TileType) || above.TileType is TileID.Pots or TileID.DyePlants)) ||
            IsTorch(above) || IsTorch(Main.tile[p.X - 1, p.Y]) || IsTorch(Main.tile[p.X + 1, p.Y]))
            BreakForLoot(m, p, "support", noItem: !leave, ignore: leave ? drop : 0);
        else WorldGen.KillTile(p.X, p.Y, noItem: !leave);
        Trace(m, $"drill-end tile={p} ticks={m.DrillTime} cleared={!Main.tile[p.X,p.Y].HasTile} drop={drop}");
        if (Main.tile[p.X,p.Y].HasTile && Main.tile[p.X,p.Y].TileType == original)
        {
            Block(m, p, "tile-unchanged");
            return;
        }
        if (!native && !Main.tile[p.X, p.Y].HasTile && !leave)
            InventoryTransfer.Store(m.Cargo, new Item(drop));
        m.Drilled = !Main.tile[p.X, p.Y].HasTile;
        if (TileID.Sets.Falling[original] || (above.HasTile && TileID.Sets.Falling[above.TileType]))
        {
            m.SettleUntil = tick + 15;
            m.Drilled = false;
        }
        if (m.PendingLoot.Count > 0) CollectPending(m);
    }

    private bool InBounds(Point p) => p.Y < BottomLimit && WorldGen.InWorld(p.X, p.Y, 12) &&
        p.X >= Mouth.X - Reach && p.X < Mouth.X + ShaftWidth + Reach && p.Y >= Mouth.Y && p.Y < Mouth.Y + Depth;

    private static bool WithinToolReach(Miner miner, Point target)
    {
        Vector2 end = target.ToWorldCoordinates();
        Vector2 delta = end - miner.Position;
        if (delta.LengthSquared() > 48 * 48) return false;
        for (int i = 1; i < 12; i++)
        {
            Point p = (miner.Position + delta * (i / 12f)).ToTileCoordinates();
            if (p != target && NeedsClearing(Main.tile[p.X,p.Y])) return false;
        }
        return true;
    }

    private void FindOre(Miner m, Point center, bool extending = false)
    {
        int radius = extending ? 1 : ScanRadius;
        for (int y = center.Y - radius; y <= center.Y + radius; y++)
        for (int x = center.X - radius; x <= center.X + radius; x++)
        {
            Point p = new(x, y);
            if (!InBounds(p) || m.DrillPath.ContainsKey(p) || DeferredOre(p)) continue;
            Tile t = Main.tile[x, y];
            if (!t.HasTile || Ore(t.TileType) == 0 || !DrillAllows(t.TileType) || !Safe(p)) continue;
            if (!extending && !WithinToolReach(m, p)) continue;
            if (!reservedOre.Add(p)) continue;
            m.DrillPath[p] = extending ? center : p;
            m.Vein.Enqueue(p);
        }
    }

    // The drill follows the cleared vein. Recheck its entire path if terrain changes.
    private static bool DrillConnected(Miner m, Point p)
    {
        while (m.DrillPath.TryGetValue(p, out Point parent) && parent != p)
        {
            if (NeedsClearing(Main.tile[parent.X, parent.Y])) return false;
            p = parent;
        }
        return WithinToolReach(m, p);
    }

    internal bool WaitingForStock(Route route) => route.Waiting != SupplyNeed.None &&
        (!route.Auxiliary || Automation.Rope) && (route.Side == 0 || route.Level <= ShaftCursor);

    private bool CanSupply(Miner m, SupplyNeed need)
    {
        bool Support() => BuildingMaterial(m) != null;
        bool Stone() => BuildingMaterial(m, stoneOnly: true) != null;
        return need switch
        {
            SupplyNeed.Rope => !Automation.Rope || FindSupply(m, rope: true) != null,
            SupplyNeed.Torch => Automation.Lights && FindSupply(m, rope: false) != null,
            SupplyNeed.WaterTorch => Automation.Lights && FindSupply(m, rope: false, underwater: true) != null,
            SupplyNeed.Floor => !Automation.Bridge || Support(),
            SupplyNeed.Roof => Support(),
            SupplyNeed.Wall => !Automation.PreventFlooding || Support(),
            SupplyNeed.Stone => !Automation.PreventFlooding || Stone(),
            SupplyNeed.LightStone => Automation.Lights && Stone(),
            _ => true
        };
    }

    private bool ExcavatedFloor(Point p)
    {
        int level = p.Y - Mouth.Y;
        int side = p.X < Mouth.X ? -1 : 1;
        int distance = side < 0 ? Mouth.X - p.X : p.X - Mouth.X - ShaftWidth + 1;
        return distance > 0 && level > 0 && level % Interval == 0 && !InRopeShaft(p) &&
            Routes.Any(r => r.Level == level && r.Side == side && r.Cleared(distance));
    }

    private bool InRopeShaft(Point p)
    {
        int x = p.X - Mouth.X;
        int offset = x - (x & 1);
        if (offset == 0 || offset % RopeSpacing != 0 || p.Y < Mouth.Y + Interval - TunnelHeight) return false;
        int row = p.Y - Mouth.Y;
        return SegmentAt(offset, row) is Route segment &&
            (RopeRowReady(offset, row) || segment.Owner != null &&
                (segment.Cursor == row || segment.StandDepth == row));
    }

    private bool CrossesRopeShaft(Point p) => InRopeShaft(p) || InRopeShaft(new(p.X + 1, p.Y));

    private void RepairFloor(Miner m, Point floor)
    {
        Tile t = Main.tile[floor.X, floor.Y];
        if (t.HasTile && Salvageable(t.TileType))
        {
            Salvage(m, floor);
            return;
        }
        if (t.HasTile && Decoration(t.TileType))
        {
            ClearDecoration(m, floor);
            return;
        }
        if (BuildingMaterial(m) is Item support) Place(m, floor, support);
        else Need(m, SupplyNeed.Floor);
    }

    private void Work(Miner m, Route route)
    {
        bool shaft = route.Side == 0;
        bool main = shaft && !route.Auxiliary;
        if (route.Auxiliary && !Automation.Rope) { Release(m); return; }
        Point face = Face(route);
        int x = face.X, y = face.Y;
        if (!InBounds(face)) { Block(m, face); return; }
        if (m.PendingLoot.Count > 0 && AtPickupSite(m) && !CollectPending(m)) return;
        // A cap may have just been built by the previous water step.
        if (shaft && y == BottomLimit - 1 && y - Mouth.Y >= ShaftEnd(route.Offset))
        {
            Trace(m, $"shaft-bottom-finished offset={route.Offset} depth={y - Mouth.Y} floor={y}");
            if (main && Repairing) repairAt = -1;
            Release(m);
            if (route.Auxiliary) InspectSideShafts(route.Offset);
            return;
        }
        if (m.GatherQueue.Count > 0 && Vector2.DistanceSquared(m.Position, m.GatherSite) <= 16 * 16)
        {
            if (EnsureLight(m, route, face, beforeDig: true)) HarvestGatherable(m);
            return;
        }
        if (!Automation.Track) ClearVein(m);
        if (!Approach(m, route, face)) return;
        if (m.PendingLoot.Count > 0 && !CollectPending(m)) return;
        if (Automation.PreventFlooding && tick < m.WaterCheckAt) return;
        if (tick < m.SettleUntil) return;
        if (!EnsureLight(m, route, face, beforeDig: true)) return;
        Point target = m.Vein.TryPeek(out var vein) ? vein : face;
        m.Status = route.Auxiliary ? "SideShaft" : shaft ? "Shaft" : route.Side < 0 ? "Left" : "Right";


        if (m.Vein.Count > 0)
        {
            Tile ore = Main.tile[target.X, target.Y];
            if (!ore.HasTile || Ore(ore.TileType) == 0 || !DrillAllows(ore.TileType) || !Safe(target) || !DrillConnected(m, target) ||
                (!Automation.Bridge && ExcavatedFloor(target)))
            {
                Trace(m, $"vein-skip tile={target} reason=changed-or-protected");
                reservedOre.Remove(m.Vein.Dequeue());
                return;
            }
            if (WouldFlood(target))
            {
                SealCut(m, target, optional: true);
                return;
            }
            Dig(m, target);
            if (m.Job != null && !Main.tile[target.X, target.Y].HasTile)
            {
                reservedOre.Remove(m.Vein.Dequeue());
                if (ExcavatedFloor(target)) m.FloorRepairs.Enqueue(target);
                FindOre(m, target, true);
                if (m.Vein.Count == 0) Trace(m, $"vein-end face={face} last={target}");
            }
            return;
        }

        // Backfill only after the drill has withdrawn from deeper ore.
        if (m.FloorRepairs.TryPeek(out Point repair))
        {
            Tile t = Main.tile[repair.X, repair.Y];
            if (Automation.Bridge && (!t.HasTile || Decoration(t.TileType) || Salvageable(t.TileType)))
                RepairFloor(m, repair);
            else m.FloorRepairs.Dequeue();
            return;
        }
        if (NeedsRope(route) && FindSupply(m, rope: true) == null)
        {
            Need(m, SupplyNeed.Rope);
            return;
        }
        if (Automation.PreventFlooding && ManageWater(m, face)) return;
        if (!shaft && StabilizeSand(m, face)) return;
        for (int i = 0; i < (shaft ? ShaftWidth : TunnelHeight); i++)
        {
            Point p = shaft ? new(x + i, y) : new(x, y - i);
            if (!Safe(p)) { Block(m, p); return; }
            Tile t = Main.tile[p.X, p.Y];
            if (ClearAttachments(m, p)) return;
            if (shaft && i == 0 && Automation.Rope && t.HasTile && t.TileType == TileID.Platforms)
            {
                Salvage(m, p, allowPlatform: true);
                return;
            }
            if (IsTorch(t) && ((shaft && i == 0 && Automation.Rope) ||
                (Automation.Lights && (!Lit(t, p.X, p.Y) || HasLight(face, route.Direction, 1, route.VerticalStep < 0)))))
            {
                Salvage(m, p);
                return;
            }
            if (!NeedsClearing(t)) continue;
            if (Decoration(t.TileType)) ClearDecoration(m, p);
            else if (Salvageable(t.TileType)) Salvage(m, p);
            else
            {
                Dig(m, p);
                if (m.Job != null && m.WaterFace == face && !Main.tile[p.X, p.Y].HasTile)
                {
                    m.WaterCheckAt = tick + WaterWorkTicks;
                    Trace(m, $"water-reopen tile={p} delay={WaterWorkTicks}");
                }
            }
            return;
        }
        if (m.GatherScan != face)
        {
            m.GatherScan = face;
            for (int i = 0; i < (shaft ? ShaftWidth : TunnelHeight); i++)
                QueueGatherables(m, shaft ? new(x + i, y) : new(x, y - i));
            if (m.GatherQueue.Count > 0) return;
        }
        if (Automation.Track && !(main && Repairing) && m.Scanned != face)
        {
            m.Scanned = face;
            m.DrillPath.Clear();
            for (int i = 0; i < (shaft ? ShaftWidth : TunnelHeight); i++)
            {
                Point origin = shaft ? new(x + i, y) : new(x, y - i);
                FindOre(m, origin);
                // The full tunnel height is accessible from the cleared face.
                m.DrillPath[origin] = origin;
                FindOre(m, origin, true);
            }
            if (m.Vein.Count > 0)
            {
                Trace(m, $"vein-start face={face} exposed={m.Vein.Count}");
                return;
            }
        }

        if (shaft && Automation.Rope && !Main.tile[x, y].HasTile)
        {
            if (route.Auxiliary && !EnsureLight(m, route, face, beforeDig: false)) return;
            PlaceRope(m, face);
            if (Main.tile[x, y].HasTile && RopeTile(Main.tile[x, y].TileType) && (Repairing || m.WaterFace == face))
                Trace(m, $"shaft-rope-restored tile={face}");
            return;
        }
        Point floor = new(x, y + 1);
        Tile support = Main.tile[x, y + 1];
        if (!shaft && floor.Y < BottomLimit && Automation.Bridge && !InRopeShaft(floor) &&
            (!support.HasTile || Decoration(support.TileType) || Salvageable(support.TileType)))
        {
            RepairFloor(m, floor);
            return;
        }
        if (!EnsureLight(m, route, face, beforeDig: false)) return;

        if (route.Auxiliary)
        {
            if (!RopeRowReady(route.Offset, route.Cursor))
            {
                Block(m, face, "rope-not-secured");
                return;
            }
            if (ContinueRopeRun(m, route)) return;
            Trace(m, $"rope-run-finished offset={route.Offset} row={route.Cursor} step={route.VerticalStep}");
            Release(m);
            m.ContinueRopeWork = true;
            InspectSideShafts(route.Offset);
            return;
        }

        m.DrillTarget = null;
        if (main && Repairing)
        {
            repairAt++;
            Trace(m, $"shaft-repair-advance verified={repairAt} depth={route.Done}");
            if (repairAt == route.Done)
            {
                repairAt = -1;
                Release(m);
            }
            return;
        }
        int offset = route.Side * route.Distance;
        bool intersection = !shaft && Automation.Rope && offset % RopeSpacing == 0;
        bool finished = route.Advance(Limit(route));
        if (intersection) InspectSideShafts(offset);
        Trace(m, $"advance face={face} progress={route.Completed}/{Limit(route)}");
        if (finished || intersection || route.AltarStops.Contains(route.Distance) ||
            (shaft && route.Done % Interval == 0 && Fleet.Count == 1))
            Release(m);
    }
}
