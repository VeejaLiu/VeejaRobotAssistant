using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace VeejaRobotAssistant.Content.Robots.Mining;

public sealed partial class MiningStation
{
    private const int WaterWorkTicks = 12;

    // Verify from the surface down. Repair has a separate cursor so that the
    // shaft and its branches retain their completed lengths across a reload.
    private void InspectShaft()
    {
        if (Routes.Count == 0 || Mouth == Point.Zero) return;
        int verified = ShaftCursor;
        for (int row = 0; row < verified; row++)
        {
            if (BypassedRow(row)) continue;
            Point p = new(Mouth.X, Mouth.Y + row);
            if (!WorldGen.InWorld(p.X, p.Y, 12)) return;
            if (!Wet(p) && !Wet(new(p.X + 1, p.Y))) continue;
            repairAt = row;
            Route shaft = Routes[0];
            shaft.Detour = null;
            shaft.ProblemKey = null;
            shaft.LavaFace = null;
            shaft.PassageRetryAt = 0;
            ClearTaskPool();
            shaft.Waiting = SupplyNeed.None;
            shaft.Obstacle = null;
            shaft.FloodRisk = false;
            StationLog($"shaft-repair-start from={row} depth={shaft.Done}");
            foreach (Miner m in Fleet)
            {
                if (m.Job == null || (m.Job != shaft &&
                    (m.Job.Auxiliary ? SegmentEnd(m.Job) : m.Job.Level) <= row &&
                    m.Position.Y + 16 <= (Mouth.Y + row) * 16)) continue;
                Release(m);
                ReturnHome(m, "shaft-repair");
            }
            return;
        }
    }

    private bool RepairAccessClear()
    {
        int top = (Mouth.Y + repairAt) * 16;
        return !Fleet.Any(m => m.Trail.Count > 0 && m.Position.Y + 16 > top);
    }

    private static bool Wet(Point p)
    {
        Tile t = Main.tile[p.X, p.Y];
        if (t.HasTile && t.TileType == TileID.Bubble) return false;
        return t.LiquidAmount > 0 && t.LiquidType is LiquidID.Water or LiquidID.Lava or LiquidID.Honey &&
            !(t.HasTile && !t.IsActuated && WorldGen.SolidTile(p.X, p.Y));
    }

    private static bool ExposedHazard(Point p) => Main.tile[p.X, p.Y].LiquidType is (LiquidID.Lava or LiquidID.Honey) && Wet(p);

    private const int MaxPuddleTiles = 32;
    private static readonly Point[] WaterNeighbors = [new(-1, 0), new(1, 0), new(0, -1), new(0, 1)];

    private static bool IsPoolTile(Point p, int liquid) => WorldGen.InWorld(p.X, p.Y, 1) &&
        Main.tile[p.X, p.Y].LiquidType == liquid && Wet(p);

    // Follow one liquid type beyond the planned mine, but stop as soon as it exceeds the limit.
    private static bool IsLake(Point start)
    {
        // Use the same liquids for sealing and avoidance. Never mix adjacent pools.
        if (!WorldGen.InWorld(start.X, start.Y, 1) || !Wet(start)) return false;
        int liquid = Main.tile[start.X, start.Y].LiquidType;
        Span<Point> queue = stackalloc Point[MaxPuddleTiles];
        queue[0] = start;
        int count = 1;
        for (int i = 0; i < count; i++)
        foreach (Point delta in WaterNeighbors)
        {
            Point next = queue[i] + delta;
            if (!IsPoolTile(next, liquid) || queue[..count].Contains(next)) continue;
            if (count == queue.Length) return true;
            queue[count++] = next;
        }
        return false;
    }

    private static Point? LakeAtCut(Point p)
    {
        if (IsLake(p)) return p;
        foreach (Point delta in WaterNeighbors)
            if (IsLake(p + delta)) return p + delta;
        return null;
    }

    // A thin stream can connect dozens of tiles to a lake for just a few ticks.
    // Store the deadline on the job so changing workers cannot restart the wait.
    private bool WaitForLava(Miner m, Point liquid)
    {
        Tile tile = Main.tile[liquid.X, liquid.Y];
        if (tile.LiquidType != LiquidID.Lava || tile.LiquidAmount is 0 or > 32 || !Wet(liquid)) return false;
        Route route = m.Job!;
        Point face = Face(route);
        if (route.LavaFace != face)
        {
            route.LavaFace = face;
            route.LavaDeadline = tick + 300;
            Trace(m, $"lava-wait face={face} at={liquid} amount={tile.LiquidAmount} until={route.LavaDeadline}");
        }
        if (tick >= route.LavaDeadline) return false;
        route.PassageRetryAt = Math.Min(route.LavaDeadline, tick + 60);
        Release(m);
        return true;
    }

    private void AvoidLake(Miner m, Point target, Point water)
    {
        if (WaitForLava(m, water)) return;
        Route route = m.Job!;
        route.ProblemKey = "LakeProtected";
        route.ProblemLocation = water;
        if (route.Side != 0)
            FindLakeGap(route);
        Trace(m, $"lake-protected face={target} water={water} level={route.Level} distance={route.Distance} liquid={Main.tile[water.X, water.Y].LiquidType}");
        Block(m, target, "lake-protected");
        if (route == Routes[0] && Automation.Rope) bypassPending = true;
    }

    // Build one cross-section at a time. The next end cap becomes the next face.
    private bool ManageWater(Miner m, Point face)
    {
        int side = m.Job!.Direction;
        bool shaft = side == 0;
        Point forward = shaft ? new(0, m.Job.VerticalStep < 0 ? -1 : 1) : new(side, 0);
        Point across = shaft ? new(1, 0) : new(0, -1);
        int width = shaft ? ShaftWidth : TunnelHeight;
        Point last = face + new Point(across.X * (width - 1), across.Y * (width - 1));
        // Check the whole cross-section before salvaging tracks or placing the first seal.
        for (int i = 0; i < width; i++)
        {
            Point p = face + new Point(across.X * i, across.Y * i);
            if (LakeAtCut(p) is not Point lake) continue;
            AvoidLake(m, p, lake);
            return true;
        }
        Point? risk = null;
        for (int i = 0; i < width; i++)
        {
            Point p = face + new Point(across.X * i, across.Y * i);
            if (!WorldGen.InWorld(p.X, p.Y, 12)) { Block(m, p); return true; }
            if (Main.tile[p.X, p.Y] is { HasTile: true, TileType: TileID.MinecartTrack } track && !Unsafe(track))
            {
                Salvage(m, p);
                return true;
            }
            if (WaitForLava(m, p)) return true;
            if (WouldFlood(p)) risk ??= p;
        }
        // Once construction starts, finish the floor or bottom cap before reopening.
        if (risk == null && m.WaterFace == face)
        {
            Point below = new(face.X, face.Y + (shaft ? forward.Y : 1));
            if (Wet(below)) risk = below;
            else if (shaft && Wet(new(face.X + 1, below.Y))) risk = new(face.X + 1, below.Y);
        }
        if (risk is not Point target)
        {
            m.SeepFace = null;
            return false;
        }
        if (ProtectionAt(target, out _, sealingLiquid: true) != null)
            return WaterStop(m, target, target, "protected-face");

        // Do not build inside the miner or close off the open return corridor.
        Point? seep = null;
        for (int i = 0; i < width; i++)
        {
            Point p = face + new Point(across.X * i, across.Y * i);
            Point back = p - forward;
            if (!Wet(back)) continue;
            if (WaitForLava(m, back)) return true;
            Tile liquid = Main.tile[back.X, back.Y];
            if (shaft && liquid.LiquidType == LiquidID.Water && liquid.LiquidAmount > 32 &&
                RetreatForSeal(m, face, forward.Y)) return true;
            if (liquid.LiquidType != LiquidID.Water || liquid.LiquidAmount > 32)
                return WaterStop(m, p, back, "open-back");
            seep ??= back;
        }
        if (seep is Point trickle)
        {
            if (m.SeepFace != face)
            {
                m.SeepFace = face;
                m.SeepDeadline = tick + 300;
                Trace(m, $"seep-wait face={face} {WaterSample(trickle)}");
            }
            if (tick >= m.SeepDeadline)
            {
                if (shaft && RetreatForSeal(m, face, forward.Y)) return true;
                return WaterStop(m, target, trickle, "open-back");
            }
            m.WaterCheckAt = tick + 12;
            return true;
        }
        m.SeepFace = null;

        if (m.WaterFace != face)
        {
            m.WaterFace = face;
            m.WaterActions = 0;
        }
        if (++m.WaterActions > 24) return WaterStop(m, target, target, "continuous-inflow");

        // Fill the wet passage, line the two exposed edges, then move the cap ahead.
        // Only the passage and cap are dug again, so both must use mineable stone.
        for (int i = 0; i < width; i++)
        {
            Point p = face + new Point(across.X * i, across.Y * i);
            if (Wet(p)) return BuildSeal(m, target, p, "fill");
        }
        if (Wet(face - across)) return BuildSeal(m, target, face - across, "wall");
        if (Wet(last + across)) return BuildSeal(m, target, last + across, "wall");
        for (int i = 0; i < width; i++)
        {
            Point p = face + new Point(across.X * i, across.Y * i) + forward;
            if (Wet(p)) return BuildSeal(m, target, p, "cap");
        }
        return WaterStop(m, target, target, "unsealed");
    }

    // Move the actual work face back onto the flooded row. Approach must climb
    // away before BuildSeal can recover the rope, plug the row and reopen it.
    private bool RetreatForSeal(Miner m, Point face, int step)
    {
        Route r = m.Job!;
        if (r.Detour != null || !Automation.Rope || m.BackSteps >= Interval || (r.VerticalStep == 0 && r.Auxiliary)) return false;
        int row = face.Y - Mouth.Y - step;
        if (row < 2 || row >= (r.Auxiliary ? SideLimit : ShaftCursor)) return false;
        int stand = r.Auxiliary ? r.StandDepth - step : row;
        Point cell = PassageCell(new(r.Offset, stand));
        if (!WorldGen.InWorld(cell.X, cell.Y, 12) || !ClearForMiner(cell.X, cell.Y) ||
            !HasClimbingRope(cell, -step)) return false;
        if (r.Auxiliary)
        {
            if (SegmentAt(r.Offset, row) != r || !RopeRowReady(r.Offset, row)) return false;
            r.Cursor = row;
            r.StandDepth = stand;
        }
        else repairAt = row;
        m.BackSteps++;
        m.WaterFace = null;
        m.SeepFace = null;
        Trace(m, $"water-retreat face={face} row={row} stand={stand} attempt={m.BackSteps}");
        return true;
    }

    private bool WaterStop(Miner m, Point target, Point at, string reason)
    {
        Route route = m.Job!;
        string? protection = ProtectionAt(at, out Point cause);
        route.ProblemLocation = protection == null ? at : cause;
        route.ProblemKey = protection ?? (reason switch
        {
            "open-back" => "WaterBehind",
            "player-at-seal" or "miner-at-seal" => "WaterOccupied",
            "rope-disabled" => "WaterRope",
            "occupied-seal" or "rope-locked" => "WaterObject",
            "continuous-inflow" => "WaterInflow",
            _ => "WaterBarrier"
        });
        if (Logging && route.ProblemKey is "WaterFurniture" or "WaterObject")
        {
            Point p = route.ProblemLocation;
            Tile t = Main.tile[p.X, p.Y];
            int id = t.TileType;
            Trace(m, $"water-blocker face={target} seal={at} {WaterSample(p)} modTile={TileLoader.GetTile(id)?.FullName} " +
                $"frame={t.TileFrameX},{t.TileFrameY} important={Main.tileFrameImportant[id]} solid={Main.tileSolid[id]} " +
                $"container={Main.tileContainer[id]} entity={TileEntity.ByPosition.ContainsKey(new Point16(p.X, p.Y))} " +
                $"wire={Wired(t)} actuator={t.HasActuator} actuated={t.IsActuated} inBounds={InBounds(p)} " +
                $"salvage={Salvageable(id)} canKill={WorldGen.CanKillTile(p.X, p.Y)}");
        }
        Trace(m, $"water-stop reason={reason} face={target} {WaterSample(at)} cause={route.ProblemKey} at={route.ProblemLocation}");
        Block(m, target, "water-barrier", waterBehind: reason == "open-back");
        return true;
    }

    // The one-cell margin is only for permanent seals, never general excavation.
    private static bool SealDecoration(int type) => type is TileID.SmallPiles or TileID.Stalactite
        or TileID.Cattail or TileID.Seaweed or TileID.LongMoss or TileID.Plants or TileID.Plants2
        or TileID.VineFlowers or TileID.Bamboo;

    private bool CanSealMargin(Point p)
    {
        if (p.Y >= BottomLimit || !Automation.PreventFlooding || !WorldGen.InWorld(p.X, p.Y, 12) || InBounds(p)) return false;
        Tile t = Main.tile[p.X, p.Y];
        if ((t.HasTile && !SealDecoration(t.TileType)) || !Wet(p) || Wired(t) || t.HasActuator || t.IsActuated ||
            room?.Protects(p) == true || TileEntity.ByPosition.ContainsKey(new Point16(p.X, p.Y))) return false;
        return InBounds(new(p.X - 1, p.Y)) || InBounds(new(p.X + 1, p.Y)) ||
            InBounds(new(p.X, p.Y - 1)) || InBounds(new(p.X, p.Y + 1));
    }

    private bool BuildSeal(Miner m, Point target, Point p, string kind)
    {
        if (WaitForLava(m, p)) return true;
        SiteWork(m, "seal", p);
        bool margin = !InBounds(p);
        if (margin && (kind is not ("cap" or "wall") || !CanSealMargin(p)))
            return WaterStop(m, target, p, "protected-seal");
        Tile t = Main.tile[p.X, p.Y];
        Rectangle box = new(p.X * 16, p.Y * 16, 16, 16);
        int liquid = t.LiquidType;
        bool hazardous = ExposedHazard(p);
        string fluid = liquid switch { LiquidID.Honey => "honey", LiquidID.Lava => "lava", _ => "water" };
        if (ProtectionAt(p, out _, sealingLiquid: hazardous) != null)
            return WaterStop(m, target, p, "protected-seal");
        if (PlayerInBox(box)) return WaterStop(m, target, p, "player-at-seal");
        if (Fleet.Any(other => new Rectangle((int)other.Position.X - 16, (int)other.Position.Y - 16, 32, 32)
            .Intersects(box))) return WaterStop(m, target, p, "miner-at-seal");
        bool rope = t.HasTile && RopeTile(t.TileType) && m.Job!.Side == 0 &&
            p.X == Mouth.X + m.Job.Offset && p.Y >= Mouth.Y && p.Y < Mouth.Y + Depth && kind != "wall";
        if (rope && !Automation.Rope) return WaterStop(m, target, p, "rope-disabled");
        bool stoneOnly = liquid == LiquidID.Lava || margin || kind != "wall";
        Item? stack = BuildingMaterial(m, stoneOnly);
        if (stack == null)
        {
            Need(m, stoneOnly ? SupplyNeed.Stone : SupplyNeed.Wall);
            return true;
        }
        bool platform = t.HasTile && PlatformTile(t.TileType);
        bool salvage = t.HasTile && Salvageable(t.TileType);
        if (t.HasTile && !rope && !platform && !salvage && !Decoration(t.TileType))
            return WaterStop(m, target, p, "occupied-seal");
        if (!salvage && ClearAttachments(m, p, sealingLiquid: hazardous)) return true;

        m.WaterCheckAt = tick + WaterWorkTicks;
        m.DrillTarget = null;
        if (salvage || platform)
            Salvage(m, p, allowPlatform: platform, sealingLiquid: hazardous);
        else if (rope)
        {
            int ropeType = t.TileType;
            if (!m.Cargo.Any(i => i.IsAir || (i.createTile == ropeType && i.stack < i.maxStack)))
            {
                m.WaterActions--;
                m.Status = "Full";
                if (Automation.FullReturn) ReturnHome(m, "cargo-full");
                return true;
            }
            if (!WorldGen.CanKillTile(p.X, p.Y)) return WaterStop(m, target, p, "rope-locked");
            BreakForLoot(m, p, "rope");
            if (Main.tile[p.X, p.Y].HasTile) return WaterStop(m, target, p, "rope-locked");
            CollectPending(m);
            Trace(m, $"shaft-rope-recovered tile={p} type={ropeType} mode={kind}");
        }
        else if (t.HasTile)
        {
            Trace(m, $"water-clear {WaterSample(p)}");
            ClearDecoration(m, p, sealingLiquid: hazardous);
        }

        // Do not leave a wet hole for the entire work delay after clearing a cell.
        // Loot collection may have released the worker or changed its supplies.
        if (m.Job == null || Main.tile[p.X, p.Y].HasTile || !Wet(p) || stack.IsAir ||
            Main.tile[p.X, p.Y].LiquidType != liquid) return true;
        int type = stack.createTile, material = stack.type;
        Place(m, p, stack, sealingLiquid: hazardous);
        Tile placed = Main.tile[p.X, p.Y];
        if (m.Job == null || !placed.HasTile || placed.TileType != type || !WorldGen.SolidTile(p.X, p.Y))
        {
            Trace(m, $"water-placement-failed {WaterSample(p)}");
            return true;
        }
        DisplaceSealedLiquid(p, liquid);
        Trace(m, $"{fluid}-seal mode={kind} tile={p} material={material} delay={WaterWorkTicks} margin={margin}");
        return true;
    }

    private static void DisplaceSealedLiquid(Point p, int liquid)
    {
        Tile placed = Main.tile[p.X, p.Y];
        // Terraria can retain liquid inside a forced placement. Only the newly
        // occupied cell is displaced, and only after Place consumed a real block.
        if (placed.LiquidType == liquid && liquid is LiquidID.Water or LiquidID.Lava or LiquidID.Honey)
            placed.LiquidAmount = 0;
        Liquid.AddWater(p.X - 1, p.Y);
        Liquid.AddWater(p.X + 1, p.Y);
        Liquid.AddWater(p.X, p.Y - 1);
        Liquid.AddWater(p.X, p.Y + 1);
        SyncTerrain(p);
    }

    private static string WaterSample(Point p)
    {
        Tile tile = Main.tile[p.X, p.Y];
        string name = !tile.HasTile ? "air" : tile.TileType < TileID.Count ? TileID.Search.GetName(tile.TileType) : "modded";
        return $"candidate={p} tile={name} id={tile.TileType} liquid={tile.LiquidType}/{tile.LiquidAmount}";
    }
}
