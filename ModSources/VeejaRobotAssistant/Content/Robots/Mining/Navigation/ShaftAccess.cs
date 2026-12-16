using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using VeejaRobotAssistant.Common.Navigation;

namespace VeejaRobotAssistant.Content.Robots.Mining;

public sealed partial class MiningStation
{
    // Both preview and start validate the two columns against the actual room boundary.
    internal string? MouthProblem(Point p) => MouthMessage(p)?.ToString();

    internal NetworkText? MouthMessage(Point p)
    {
        if (!Connected || room is not { Valid: true }) return MiningMessage("Repair");
        if (!WorldGen.InWorld(p.X, p.Y, 20) || !WorldGen.InWorld(p.X + ShaftWidth - 1, p.Y, 20))
            return MiningMessage("Edge");
        if (MaxDepth(p) < 10) return MiningMessage("BottomTooClose", BottomBuffer);
        for (int i = 0; i < ShaftWidth; i++)
            if (room.Protects(new Point(p.X + i, p.Y))) return MiningMessage("RoomBoundary");
        if (!ClearForMiner(p.X, p.Y - 2)) return MiningMessage("Headroom");

        // An existing shaft naturally loses its surface as the miner advances.
        if (p != Mouth && !WorldGen.SolidTile(p.X, p.Y)) return MiningMessage("Ground");
        for (int i = 0; i < ShaftWidth; i++)
        {
            Point cell = new(p.X + i, p.Y);
            Tile t = Main.tile[cell.X, cell.Y];
            if (!Safe(cell) || (NeedsClearing(t) && (!DrillAllows(cell, t.TileType) ||
                (!Gatherable(t.TileType) && !TreeTrunk(t.TileType) && t.TileType != TileID.MinecartTrack &&
                    !IsOre(t.TileType) && Yield(t.TileType) == 0 &&
                    !(NativeTerrain(t.TileType) && CanMineTerrain(cell, t.TileType))))))
                return MiningMessage("Blocked", cell.X, cell.Y);
        }
        return AccessProblem(new Point(p.X, p.Y - 2), null);
    }

    private static bool ClearForMiner(int x, int y, bool allowFallen = false)
    {
        for (int dx = 0; dx < 2; dx++)
        for (int dy = 0; dy < 2; dy++)
        {
            Tile t = Main.tile[x + dx, y + dy];
            if (t.LiquidAmount > 0 && t.LiquidType != LiquidID.Water) return false;
            if (!t.HasTile || t.IsActuated) continue;
            int type = t.TileType;
            // Search may include a fallen block on a recorded passage. Walk still
            // requires a clear footprint after RecoverPassage validates and removes it.
            if (allowFallen && TileID.Sets.Falling[type] && NativeTerrain(type) &&
                !Wired(t) && !t.HasActuator && t.LiquidAmount == 0) continue;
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

    private NetworkText? AccessProblem(Point goal, List<Point>? path)
    {
        if (!ClearForMiner(Dock.X, Dock.Y)) return MiningMessage("NoAccess");
        return AccessRoute(Dock, goal, path);
    }

    private static NetworkText? AccessRoute(Point start, Point goal, List<Point>? path)
    {
        var search = new RobotSearch(start, 16384);
        if (search.Grid(goal, Allowed, path)) return null;
        return MiningMessage(search.Limited ? "AccessLimit" : "NoAccess");

        bool Supported(Point q) => q == goal || Ground(q) || Ladder(q);
        bool Allowed(Point from, Point next)
        {
            if (!WorldGen.InWorld(next.X, next.Y, 4) || !ClearForMiner(next.X, next.Y)) return false;
            return Supported(next) || (Supported(from) && Supported(new Point(next.X, next.Y + 1)));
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
