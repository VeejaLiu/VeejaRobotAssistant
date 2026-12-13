using Microsoft.Xna.Framework;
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
        // A lit branch can illuminate its own three-row landing. Do not extend
        // that light through the rock separating two branch levels.
        if (shaft && start == 0 && face.X != Mouth.X && face.Y >= Mouth.Y &&
            WorldGen.InWorld(face.X, face.Y, 4) && !WorldGen.SolidTile(face.X, face.Y))
        {
            int row = (face.Y - Mouth.Y) % Interval;
            if (row >= Interval - TunnelHeight)
            {
                Point landing = new(face.X, face.Y + Interval - 1 - row);
                if (HasLight(landing, 1) || HasLight(landing, -1)) return true;
            }
        }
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
        return false;
    }

    private bool WaitForLight(Miner m, Route route, Point face, bool wet = false)
    {
        route.LightFace = face;
        route.LightDirection = route.Direction;
        route.LightUpward = route.VerticalStep < 0;
        route.LightRetryAt = tick + 120;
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
                if (t.HasTile && t.TileType != TileID.Platforms) continue;
                Point mount = dir == 0 ? new(p.X + 1, p.Y) : new(p.X, p.Y + 1);
                Tile baseTile = Main.tile[mount.X, mount.Y];
                bool anchored = t.WallType != WallID.None || WorldGen.SolidTile(mount.X, mount.Y) ||
                    (dir != 0 && WorldGen.SolidTile(p.X - dir, p.Y)) ||
                    (dir != 0 && baseTile is { HasTile: true, TileType: TileID.Platforms, IsActuated: false });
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
            (direction == 0 && (p.Y - Mouth.Y) % Interval >= Interval - TunnelHeight))) return false;
        Rectangle box = new(p.X * 16, p.Y * 16, 16, 16);
        return !Main.LocalPlayer.Hitbox.Intersects(box) &&
            !Fleet.Any(other => new Rectangle((int)other.Position.X - 16, (int)other.Position.Y - 16, 32, 32).Intersects(box));
    }
}
