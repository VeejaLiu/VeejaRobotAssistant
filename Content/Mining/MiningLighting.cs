using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Mining;

public sealed partial class MiningStation
{
    private const int LightSpacing = 24;
    private readonly Terraria.Graphics.Light.TileLightScanner lightScanner = new();

    private bool Lit(Tile tile, int x, int y)
    {
        if (!tile.HasTile || tile.IsActuated || tile.IsTileInvisible) return false;
        // Check emitters in the world, even when the camera is far from the miner.
        if (tile.TileType == TileID.Torches) return tile.TileFrameX < 66;
        if (!Main.tileLighted[tile.TileType]) return false;
        lightScanner.GetTileLight(x, y, out Vector3 color);
        return color.LengthSquared() > .01f;
    }

    private bool HasLight(Point face, int direction, int start = 0, bool upward = false)
    {
        bool shaft = direction == 0;
        for (int d = start; d < LightSpacing; d++)
        {
            bool open = false;
            for (int i = 0; i < (shaft ? ShaftWidth : TunnelHeight); i++)
            {
                int x = shaft ? face.X + i : face.X - direction * d;
                int y = shaft ? face.Y + (upward ? d : -d) : face.Y - i;
                if (!WorldGen.InWorld(x, y, 2)) return false;
                Tile tile = Main.tile[x, y];
                if (Lit(tile, x, y)) return true;
                if (!WorldGen.SolidTile(x, y)) open = true;
            }
            if (d > 0 && !open) break;
        }
        if (shaft && start == 0)
            foreach (Point p in LandingCells(face, upward))
                if (Lit(Main.tile[p.X, p.Y], p.X, p.Y)) return true;
        return false;
    }

    // Look around the nearest landing, including the first cuts beyond it.
    // Each ray needs a clear vertical connection and a clear horizontal row.
    private IEnumerable<Point> LandingCells(Point face, bool upward)
    {
        if (face.Y < Mouth.Y) yield break;
        int row = (face.Y - Mouth.Y) % Interval;
        int bottom = face.Y + Interval - 1 - row;
        if (row < Interval - TunnelHeight && !upward) bottom -= Interval;
        if (bottom < Mouth.Y) yield break;
        for (int side = -1; side <= 1; side += 2)
        {
            int edge = side < 0 ? face.X : face.X + ShaftWidth - 1;
            for (int y = bottom; y > bottom - TunnelHeight; y--)
            {
                int turn = System.Math.Abs(face.Y - y);
                bool clear = true;
                for (int i = 0; i <= turn; i++)
                {
                    int sy = face.Y + (y < face.Y ? -i : i);
                    if (!WorldGen.InWorld(edge, sy, 2) || WorldGen.SolidTile(edge, sy))
                    {
                        clear = false;
                        break;
                    }
                }
                if (!clear) continue;
                for (int d = 0; d + turn + edge - face.X < LightSpacing; d++)
                {
                    int x = edge + side * d;
                    if (!WorldGen.InWorld(x, y, 2) || WorldGen.SolidTile(x, y)) break;
                    yield return new Point(x, y);
                }
            }
        }
    }

    private bool WaitForLight(Miner m, Route route, Point face, bool wet = false)
    {
        route.LightFace = face;
        route.LightDirection = route.Direction;
        route.LightUpward = route.VerticalStep < 0;
        route.LightRetryAt = tick + 120;
        SiteWork(m, "light", face);
        Need(m, wet ? SupplyNeed.WaterTorch : SupplyNeed.Torch);
        return false;
    }

    private bool EnsureLight(Miner m, Route route, Point face, bool beforeDig)
    {
        int dir = route.Direction;
        bool upward = route.VerticalStep < 0;
        if (HasLight(face, dir, upward: upward))
        {
            m.ClaimedTorch = null;
            return true;
        }
        // The mount may take several drill steps. Keep the claim until the
        // face is lit or the miner gives up the job, even after arrival.
        if (!Automation.Lights || FindSupply(m, rope: false) is not Item available)
            return WaitForLight(m, route, face);
        if (m.ClaimedTorch == null || m.ClaimedTorch.IsAir) m.ClaimedTorch = available;

        // Use a carried torch while opening the mounting space. A portable light
        // alone never authorizes advancing the route cursor.
        Lighting.AddLight(m.Position, 1f, .85f, .6f);
        if (beforeDig) return true;
        SiteWork(m, "light", face);
        bool needWaterTorch = false;
        Point? remove = null, support = null, temporaryMount = null;
        for (int d = 0; d < LightSpacing; d++)
        {
            Point column = dir == 0 ? new(face.X, face.Y + (upward ? d : -d)) : new(face.X - dir * d, face.Y);
            if (!InBounds(column) || (d > 0 && ClosedCrossSection(column, dir))) break;
            for (int i = 0; i < (dir == 0 ? 1 : TunnelHeight); i++)
            {
                Point p = dir == 0 ? new(column.X + 1, column.Y) : new(column.X, column.Y - i);
                if (!InBounds(p) || !Safe(p)) continue;
                Tile t = Main.tile[p.X, p.Y];
                if (t.HasTile && !PlatformTile(t.TileType)) continue;
                Point mount = dir == 0 ? new(p.X + 1, p.Y) : new(p.X, p.Y + 1);
                Tile baseTile = Main.tile[mount.X, mount.Y];
                bool anchored = t.WallType != WallID.None || WorldGen.SolidTile(mount.X, mount.Y) ||
                    (dir != 0 && WorldGen.SolidTile(p.X - dir, p.Y)) ||
                    (dir != 0 && baseTile.HasTile && !baseTile.IsActuated && PlatformTile(baseTile.TileType));
                // Use the next cut as an anchor only if no permanent mount is available.
                if (!anchored && !t.HasTile && (dir == 0
                    ? WorldGen.SolidTile(p.X, p.Y + 1)
                    : WorldGen.SolidTile(p.X + dir, p.Y)))
                    temporaryMount ??= p;
                if (!anchored && (i != 0 || !CanBuildLightSupport(mount, dir))) continue;
                bool wet = t.LiquidAmount > 0;
                Item? stack = FindSupply(m, rope: false, underwater: wet);
                if (stack == null) { needWaterTorch |= wet; continue; }
                if (!anchored) { support ??= mount; continue; }
                if (t.HasTile)
                {
                    if (WorldGen.CanKillTile(p.X, p.Y)) remove ??= p;
                    continue;
                }
                if (Mount(p, stack)) return true;
            }
        }
        // Reuse a nearby dry mount without dismantling the landing or occupying a rope column.
        if (dir == 0)
        {
            foreach (Point p in LandingCells(face, upward))
            {
                if (p.X == face.X || System.Math.Abs(p.X - face.X) > Interval || !InBounds(p) ||
                    ShaftAt(p.X - Mouth.X, p.Y - Mouth.Y + 1) || !Safe(p)) continue;
                Tile t = Main.tile[p.X, p.Y];
                if (t.HasTile || t.LiquidAmount != 0 || Wired(t) || t.HasActuator || t.IsActuated ||
                    TileEntity.ByPosition.ContainsKey(new Point16(p.X, p.Y))) continue;
                Tile floor = Main.tile[p.X, p.Y + 1];
                if (t.WallType == WallID.None && !WorldGen.SolidTile(p.X, p.Y + 1) &&
                    !(floor.HasTile && !floor.IsActuated && PlatformTile(floor.TileType)) &&
                    !WorldGen.SolidTile(p.X - 1, p.Y) && !WorldGen.SolidTile(p.X + 1, p.Y)) continue;
                if (available.IsAir) return WaitForLight(m, route, face);
                if (Mount(p, available)) return true;
            }
        }
        if (temporaryMount is Point temporary)
        {
            bool wet = Main.tile[temporary.X, temporary.Y].LiquidAmount > 0;
            if (FindSupply(m, rope: false, underwater: wet) is Item torch)
            {
                if (Mount(temporary, torch)) return true;
            }
            else needWaterTorch |= wet;
        }
        // Recheck the actual light next step after changing the mount.
        if (remove is Point platform)
        {
            Salvage(m, platform, allowPlatform: true);
            return false;
        }
        if (support is Point anchor)
        {
            Item? stone = BuildingMaterial(m, stoneOnly: true);
            if (stone == null)
            {
                route.LightFace = face;
                route.LightDirection = dir;
                route.LightUpward = upward;
                route.LightRetryAt = tick + 120;
                Need(m, SupplyNeed.LightStone);
                return false;
            }
            if (TryPlaceBlock(anchor, stone.createTile, stone, stone.placeStyle))
            {
                Trace(m, $"light-support tile={anchor} margin={!InBounds(anchor)}");
                return false;
            }
        }
        if (needWaterTorch) return WaitForLight(m, route, face, true);
        route.LightFace = face;
        route.LightDirection = dir;
        route.LightUpward = upward;
        Trace(m, $"no-light-site face={face} dir={dir} upward={upward} support={support} temporary={temporaryMount}");
        Block(m, face, "no-light-site");
        return false;

        bool Mount(Point p, Item stack)
        {
            int type = stack.type;
            if (!TryPlaceBlock(p, stack.createTile, stack, stack.placeStyle) ||
                !Lit(Main.tile[p.X, p.Y], p.X, p.Y) || !HasLight(face, dir, upward: upward))
            {
                Trace(m, $"light-mount-failed face={face} tile={p} item={type} {WaterSample(p)}");
                return false;
            }
            m.ClaimedTorch = null;
            Trace(m, $"light-placed tile={p} item={type}");
            return true;
        }
    }

    private static bool ClosedCrossSection(Point p, int direction)
    {
        for (int i = 0; i < (direction == 0 ? ShaftWidth : TunnelHeight); i++)
            if (direction == 0 ? !WorldGen.SolidTile(p.X + i, p.Y) : !WorldGen.SolidTile(p.X, p.Y - i))
                return false;
        return true;
    }

    private bool CanBuildLightSupport(Point p, int direction)
    {
        // The lamp stays inside the shaft. Only its stone backing may extend
        // one tile past the right edge, never into a floor or the safety buffer.
        bool margin = direction == 0 && p.X == Mouth.X + ShaftWidth + Reach &&
            InBounds(new(p.X - 1, p.Y));
        if ((!InBounds(p) && !margin) || !Safe(p) ||
            TileEntity.ByPosition.ContainsKey(new Point16(p.X, p.Y))) return false;
        Tile tile = Main.tile[p.X, p.Y];
        if (tile.HasTile || tile.LiquidAmount != 0 || Wired(tile) || tile.HasActuator || tile.IsActuated) return false;
        // Keep the entire two-wide shaft and all three rows of each branch open.
        int offset = p.X - Mouth.X;
        if (!margin && ((offset - (offset & 1)) % RopeSpacing == 0 ||
            SegmentAt(offset - (offset & 1), p.Y - Mouth.Y) != null ||
            (direction == 0 && (p.Y - Mouth.Y) % Interval >= Interval - TunnelHeight))) return false;
        Rectangle box = new(p.X * 16, p.Y * 16, 16, 16);
        return !Main.LocalPlayer.Hitbox.Intersects(box) &&
            !Fleet.Any(other => new Rectangle((int)other.Position.X - 16, (int)other.Position.Y - 16, 32, 32).Intersects(box));
    }
}
