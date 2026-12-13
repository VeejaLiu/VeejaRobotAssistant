using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Mining;

public sealed partial class MiningStation
{
    // A preview may be anywhere. Only a confirmed site can change the excavation plan.
    internal string? MouthProblem(Point p)
    {
        if (!Connected || room is not { Valid: true }) return Text("Repair");
        if (!WorldGen.InWorld(p.X, p.Y, 20) || !WorldGen.InWorld(p.X + ShaftWidth - 1, p.Y, 20))
            return Text("Edge");
        if (MaxDepth(p) < 10) return Text("BottomTooClose", BottomBuffer);
        if (p.Y <= room.FloorY) return Text("TooHigh", room.FloorY - p.Y + 1);
        if (!ClearForMiner(p.X, p.Y - 2)) return Text("Headroom");

        // An existing shaft naturally loses its surface as the miner advances.
        if (p != Mouth && !WorldGen.SolidTile(p.X, p.Y)) return Text("Ground");
        for (int i = 0; i < ShaftWidth; i++)
        {
            Point cell = new(p.X + i, p.Y);
            Tile t = Main.tile[cell.X, cell.Y];
            if (!Safe(cell) || (NeedsClearing(t) && (!DrillAllows(t.TileType) ||
                (!Gatherable(t.TileType) && !TreeTrunk(t.TileType) && t.TileType != TileID.MinecartTrack && Yield(t.TileType) == 0))))
                return Text("Blocked", cell.X, cell.Y);
        }
        return AccessProblem(new Point(p.X, p.Y - 2), null);
    }

    private static bool ClearForMiner(int x, int y)
    {
        for (int dx = 0; dx < 2; dx++)
        for (int dy = 0; dy < 2; dy++)
        {
            Tile t = Main.tile[x + dx, y + dy];
            if (t.LiquidAmount > 0 && t.LiquidType != LiquidID.Water) return false;
            if (!t.HasTile || t.IsActuated) continue;
            int type = t.TileType;
            if (type is TileID.MinecartTrack or TileID.Bubble or TileID.Cobweb or TileID.LongMoss || Vine(type)) continue;
            if (TileID.Sets.Platforms[type] || type is TileID.OpenDoor or TileID.TrapdoorOpen or TileID.TallGateOpen)
                continue;
            if (type == TileID.ClosedDoor)
            {
                if (WorldGen.IsLockedDoor(t) || !CanSwing(x + dx, y + dy, 1) && !CanSwing(x + dx, y + dy, -1))
                    return false;
                continue;
            }
            if (type is TileID.TrapdoorClosed or TileID.TallGateClosed ||
                (Main.tileSolid[type] && !Main.tileSolidTop[type])) return false;
        }
        return true;
    }

    // Keep both feet close to a floor. A one-tile step has one intermediate raised cell.
    private static bool Ground(Point p)
    {
        for (int i = 0; i < 2; i++)
        {
            Tile foot = Main.tile[p.X + i, p.Y + 1];
            if (foot.HasTile && !foot.IsActuated && foot.TileType == TileID.MinecartTrack) return true;
            Tile t = Main.tile[p.X + i, p.Y + 2];
            if (t.HasTile && !t.IsActuated && (Main.tileSolid[t.TileType] || TileID.Sets.Platforms[t.TileType] ||
                t.TileType == TileID.MinecartTrack)) return true;
        }
        return false;
    }

    private static bool Ladder(Point p)
    {
        for (int i = 0; i < 2; i++)
        for (int j = 0; j < 2; j++)
        {
            Tile t = Main.tile[p.X + i, p.Y + j];
            if (t.HasTile && RopeTile(t.TileType)) return true;
        }
        return false;
    }

    private string? AccessProblem(Point goal, List<Point>? path)
    {
        if (!ClearForMiner(Dock.X, Dock.Y)) return Text("NoAccess");
        var frontier = new PriorityQueue<Point, int>();
        var visited = new HashSet<Point> { Dock };
        var previous = path == null ? null : new Dictionary<Point, Point>();
        frontier.Enqueue(Dock, 0);
        while (frontier.TryDequeue(out Point p, out _))
        {
            if (p == goal)
            {
                if (path != null)
                {
                    path.Add(p);
                    while (p != Dock)
                    {
                        p = previous![p];
                        path.Add(p);
                    }
                    // Store from the mine back to the desk for return trips.
                }
                return null;
            }
            if (visited.Count > 16384) return Text("AccessLimit");
            Visit(p, p.X - 1, p.Y);
            Visit(p, p.X + 1, p.Y);
            Visit(p, p.X, p.Y - 1);
            Visit(p, p.X, p.Y + 1);
        }
        return Text("NoAccess");

        void Visit(Point from, int x, int y)
        {
            Point next = new(x, y);
            if (!WorldGen.InWorld(x, y, 4) || visited.Contains(next) || !ClearForMiner(x, y)) return;
            bool Supported(Point q) => q == goal || Ground(q) || Ladder(q);
            if (!Supported(next) && (!Supported(from) || !Supported(new Point(x, y + 1)))) return;
            visited.Add(next);
            previous?.Add(next, from);
            frontier.Enqueue(next, Math.Abs(goal.X - x) + Math.Abs(goal.Y - y));
        }
    }

    private bool ValidateMouth(Point p)
    {
        string? reason = MouthProblem(p);
        if (reason == null) return true;
        StationLog($"site-rejected candidate={p} reason={reason}");
        Main.NewText(reason);
        return false;
    }
}
