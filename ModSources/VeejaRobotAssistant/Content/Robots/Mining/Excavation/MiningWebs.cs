using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Robots.Mining;

public sealed partial class MiningStation
{
    // Opportunistic only. Do not start a chain or move the job's pickup site in transit.
    private void GatherInPassing(Miner m, Point cell)
    {
        if (m.Job == null || m.Returning || m.PendingLoot.Count != 0 || m.GatherQueue.Count != 0) return;
        for (int y = cell.Y + 1; y >= cell.Y - 1; y--)
        for (int x = cell.X; x < cell.X + ShaftWidth; x++)
        {
            Point p = new(x, y);
            if (!InBounds(p)) continue;
            Tile t = Main.tile[x, y];
            int type = t.TileType;
            if (y < cell.Y && !Vine(type) && type != TileID.Cobweb) continue;
            if (!t.HasTile || !(Vine(type) || type is TileID.Cobweb or TileID.LongMoss || CoinPile(type)) ||
                reservedGatherables.Contains(p) || !Safe(p) || WouldFlood(p) || !WorldGen.CanKillTile(x, y)) continue;
            BreakForLoot(m, p, Vine(type) ? "vine" : CoinPile(type) ? "coin" : "passing");
            CollectPending(m);
            return;
        }
    }

    private void QueueGatherables(Miner m, Point center, int? chainType = null)
    {
        for (int y = center.Y - 1; y <= center.Y + 1; y++)
        for (int x = center.X - 1; x <= center.X + 1; x++)
        {
            Point p = new(x, y);
            if (p == center || !InBounds(p)) continue;
            Tile t = Main.tile[x, y];
            if (!t.HasTile || !Gatherable(t.TileType) || (chainType.HasValue && t.TileType != chainType) ||
                m.GatherSeen.Contains(p) || !Safe(p) || !reservedGatherables.Add(p)) continue;
            m.GatherSeen.Add(p);
            if (m.GatherQueue.Count == 0) m.GatherSite = m.Position;
            m.GatherQueue.Enqueue((p, t.TileType));
        }
    }

    // Only webs and vines expand after removal. Revalidate the original type
    // so that a replacement tile is never harvested as part of the old chain.
    private void HarvestGatherable(Miner m)
    {
        var (p, type) = m.GatherQueue.Dequeue();
        reservedGatherables.Remove(p);
        Tile tile = Main.tile[p.X, p.Y];
        if (tile.HasTile && tile.TileType == type && Safe(p) && WorldGen.CanKillTile(p.X, p.Y))
            ClearDecoration(m, p);
        if (m.GatherQueue.Count == 0)
        {
            Trace(m, $"gather-end tile={p} checked={m.GatherSeen.Count}");
            m.GatherSeen.Clear();
        }
    }
}
