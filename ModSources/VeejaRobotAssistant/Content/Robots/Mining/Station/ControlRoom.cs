using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Robots.Mining;

// A mining room need not qualify as NPC housing. Only the connected interior counts.
internal sealed class ControlRoom
{
    private const int ScanLimit = 8192;
    private readonly HashSet<Point> interior = new();
    private readonly HashSet<Point> entrances = new();
    internal bool Closed { get; private set; } = true;
    internal bool Walls { get; private set; } = true;
    private readonly List<(int Index, Terraria.Chest Box)> boxes = new();
    internal bool Chest => boxes.Count > 0;

    internal IEnumerable<Item[]> Storage()
    {
        if (!Valid) yield break;
        foreach (var (index, box) in boxes)
        {
            // A destroyed chest's index can be reused elsewhere before the next room scan.
            if (!ReferenceEquals(Main.chest[index], box) || (Main.dedServ && Terraria.Chest.UsingChest(index) >= 0)) continue;
            Tile t = Main.tile[box.x, box.y];
            if (t.HasTile && !t.IsActuated && TileID.Sets.BasicChest[t.TileType] &&
                !Terraria.Chest.IsLocked(box.x, box.y))
                yield return box.item;
        }
    }
    internal bool Exit { get; private set; }
    internal int FloorY { get; private set; }
    internal bool Valid => Closed && Walls && Chest && Exit;
    internal bool Contains(Point cell) => interior.Contains(cell);

    internal bool Protects(Point p) => interior.Contains(p) || entrances.Contains(p) ||
        entrances.Contains(new Point(p.X, p.Y - 1)) ||
        interior.Contains(new Point(p.X - 1, p.Y)) || interior.Contains(new Point(p.X + 1, p.Y)) ||
        interior.Contains(new Point(p.X, p.Y - 1)) || interior.Contains(new Point(p.X, p.Y + 1));

    internal static ControlRoom Inspect(Point origin)
    {
        var room = new ControlRoom();
        Queue<Point> pending = new();
        pending.Enqueue(origin);
        while (pending.TryDequeue(out var p))
        {
            if (room.interior.Contains(p)) continue;
            if (room.interior.Count >= ScanLimit || !WorldGen.InWorld(p.X, p.Y, 2))
            {
                room.Closed = false;
                break;
            }
            Tile t = Main.tile[p.X, p.Y];
            if (t.HasTile && !t.IsActuated)
            {
                int type = t.TileType;
                if (type is TileID.OpenDoor or TileID.ClosedDoor or TileID.TrapdoorOpen or TileID.TrapdoorClosed
                    or TileID.TallGateClosed or TileID.TallGateOpen || TileID.Sets.Platforms[type])
                {
                    room.entrances.Add(p);
                    continue;
                }
                if (Main.tileSolid[type] && !Main.tileSolidTop[type]) continue;
                if (TileID.Sets.BasicChest[type])
                {
                    // FindChest matches only the top-left tile of a multi-tile chest.
                    int index = Terraria.Chest.FindChest(p.X, p.Y);
                    if (index >= 0 && Main.chest[index] is { } box && !Terraria.Chest.IsLocked(p.X, p.Y))
                        room.boxes.Add((index, box));
                }
            }
            room.interior.Add(p);
            room.FloorY = System.Math.Max(room.FloorY, p.Y + 1);
            if (t.WallType == WallID.None) room.Walls = false;
            pending.Enqueue(new Point(p.X - 1, p.Y));
            pending.Enqueue(new Point(p.X + 1, p.Y));
            pending.Enqueue(new Point(p.X, p.Y - 1));
            pending.Enqueue(new Point(p.X, p.Y + 1));
        }
        // A shelf inside a sealed room is not an exit through its boundary.
        foreach (Point p in room.entrances)
        {
            if (!TileID.Sets.Platforms[Main.tile[p.X, p.Y].TileType] ||
                room.interior.Contains(new Point(p.X, p.Y - 1)) != room.interior.Contains(new Point(p.X, p.Y + 1)))
            {
                room.Exit = true;
                break;
            }
        }
        return room;
    }

    internal void Report()
    {
        Main.NewText(MiningStation.Text("RoomRequired"), Color.Gold);
        if (!Closed) Main.NewText(MiningStation.Text("Enclose"));
        if (!Walls) Main.NewText(MiningStation.Text("Walls"));
        if (!Exit) Main.NewText(MiningStation.Text("Exit"));
        if (!Chest) Main.NewText(MiningStation.Text("Chest"));
    }
}
