using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Robots.Mining;

public sealed partial class MiningStation
{
    private readonly List<(Point Hinge, int Frame, int Opened)> openedDoors = new();

    // Check both swing directions without changing tiles during site selection.
    private static bool CanSwing(int x, int y, int direction)
    {
        int top = y - Main.tile[x, y].TileFrameY % 54 / 18;
        for (int row = top; row < top + 3; row++)
        {
            Tile adjacent = Main.tile[x + direction, row];
            if (adjacent.HasTile && !Main.tileCut[adjacent.TileType]) return false;
        }
        return true;
    }

    private bool OpenPassage(Point cell, int direction)
    {
        if (!ClearForMiner(cell.X, cell.Y)) return false;
        for (int x = cell.X; x < cell.X + 2; x++)
        for (int y = cell.Y; y < cell.Y + 2; y++)
        {
            Tile tile = Main.tile[x, y];
            if (!tile.HasTile || tile.IsActuated || tile.TileType != TileID.ClosedDoor) continue;
            int top = y - tile.TileFrameY % 54 / 18;
            if (!(CanSwing(x, y, direction) && WorldGen.OpenDoor(x, y, direction)) &&
                !(CanSwing(x, y, -direction) && WorldGen.OpenDoor(x, y, -direction))) return false;
            SyncTerrain(new Point(x, top));
            openedDoors.Add((new Point(x, top), Main.tile[x, top].TileFrameX, tick));
        }
        return true;
    }

    private void ClosePassedDoors()
    {
        for (int i = openedDoors.Count - 1; i >= 0; i--)
        {
            var (hinge, frame, opened) = openedDoors[i];
            Tile t = Main.tile[hinge.X, hinge.Y];
            if (!t.HasTile || t.TileType != TileID.OpenDoor || t.TileFrameX != frame)
            {
                openedDoors.RemoveAt(i);
                continue;
            }
            if (tick - opened < 30 || tick % 10 != 0) continue;
            Vector2 center = hinge.ToWorldCoordinates(8, 24);
            if (Fleet.Exists(m => Vector2.DistanceSquared(m.Position, center) < 48 * 48 &&
                (m.AccessPath != null || Math.Abs(m.Position.X - center.X) < 22))) continue;
            // Vanilla checks for players and other entities in the doorway.
            if (WorldGen.CloseDoor(hinge.X, hinge.Y, false)) { SyncTerrain(hinge); openedDoors.RemoveAt(i); }
        }
    }

    private bool FollowAccess(Miner miner, bool homeward)
    {
        int before;
        do
        {
            before = miner.TravelRemaining;
            if (FollowAccessStep(miner, homeward)) return true;
        } while (miner.TravelRemaining > 0 && miner.TravelRemaining < before);
        return false;
    }

    private bool FollowAccessStep(Miner miner, bool homeward)
    {
        if (miner.AccessPath == null)
        {
            if (homeward) return true;
            var path = new List<Point>();
            string? problem = AccessProblem(new Point(Mouth.X, Mouth.Y - 2), path)?.ToString();
            if (problem != null)
            {
                Trace(miner, $"access-failed reason={problem}");
                Running = false;
                Main.NewText(problem);
                return false;
            }
            miner.AccessPath = path;
            Trace(miner, $"depart steps={path.Count} from={Dock} to={path[0]}");
            miner.AccessStep = path.Count - 1;
        }

        // AccessStep is the next outbound waypoint. Reverse from the last reached
        // waypoint if recalled halfway through the trip.
        int index = miner.AccessStep + (homeward ? 1 : 0);
        if (index < 0) return true;
        if (index >= miner.AccessPath.Count)
        {
            miner.AccessPath = null;
            return true;
        }
        Point next = miner.AccessPath[index];
        if (tick < miner.RetryAt) return false;
        if (!ClearForMiner(next.X, next.Y))
        {
            // Keep the travelled half for recall and saves. If partway through a step,
            // return to its last safe endpoint before taking the detour.
            int anchor = index + (homeward ? -1 : 1);
            if ((uint)anchor < miner.AccessPath.Count && !Walk(miner, miner.AccessPath[anchor]))
                return false;
            var detour = new List<Point>();
            if ((uint)anchor < miner.AccessPath.Count &&
                AccessRoute(miner.AccessPath[anchor], homeward ? Dock : miner.AccessPath[0], detour) == null)
            {
                if (homeward)
                {
                    detour.Reverse();
                    miner.AccessPath.RemoveRange(anchor, miner.AccessPath.Count - anchor);
                    miner.AccessPath.AddRange(detour);
                    miner.AccessStep = anchor - 1;
                }
                else
                {
                    miner.AccessPath.RemoveRange(0, anchor + 1);
                    miner.AccessPath.InsertRange(0, detour);
                    miner.AccessStep = detour.Count - 2;
                }
                Trace(miner, $"access-replan blocked={next} homeward={homeward} steps={detour.Count}");
                return false;
            }
        }
        if (Walk(miner, next)) miner.AccessStep += homeward ? 1 : -1;
        return false;
    }
}
