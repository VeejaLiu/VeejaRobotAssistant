using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Robots.Mining;

// A reference to a live drop, never a copy of uncollected items.
internal readonly record struct MiningDrop(int Slot, Item Item, int Type, Point Tile, Vector2 Site, string Source, ulong Created, int InitialStack);

public sealed partial class MiningStation
{
    // Delayed drops and items already on the ground have no matching break event.
    private void CollectNearby(Miner m)
    {
        const int range = 3 * 16;
        for (int i = 0; i < Main.maxItems; i++)
        {
            Item item = Main.item[i];
            if (!item.active || item.IsAir || item.noGrabDelay > 0 || ItemID.Sets.IsAPickup[item.type] ||
                Vector2.DistanceSquared(m.Position, item.Center) > range * range) continue;
            if (!Automation.CollectTerrain && item.type is ItemID.DirtBlock or ItemID.StoneBlock) continue;
            Point tile = item.Center.ToTileCoordinates();
            if (!InBounds(tile) || room?.Protects(tile) == true ||
                !Collision.CanHitLine(m.Position, 1, 1, item.position, item.width, item.height)) continue;
            // Let the original miner finish its tracked pickup, including after unloading.
            if (Fleet.Any(other => other.PendingLoot.Any(d => d.Slot == i && ReferenceEquals(d.Item, item)))) continue;
            int type = item.type, before = item.stack;
            Stow(m, item);
            int left = item.IsAir ? 0 : item.stack;
            if (left == 0) item.TurnToAir();
            if (left != before && Main.dedServ) NetMessage.SendData(MessageID.SyncItem, number: i);
            if (left != before && (left > 0 || Sample("ground-loot")))
                Trace(m, $"ground-loot tile={tile} type={type} stored={before - left} remaining={left}");
            if (left > 0 && !m.Returning && m.Job != null && Automation.FullReturn)
            {
                CargoFull(m);
                return;
            }
        }
    }

    private bool ClearAttachments(Miner m, Point p, bool sealingLiquid = false)
    {
        Tile t = Main.tile[p.X, p.Y];
        if ((!Wired(t) && !t.HasActuator) || !InBounds(p)) return false;
        // Validate storage and furniture before
        // touching their wiring, then revisit the cleared cell on the next step.
        if (t.HasTile && (NeedsClearing(t) || !WorldGen.CanKillTile(p.X, p.Y))) return false;
        if (ProtectionAt(p, out _, sealingLiquid) != null) { Block(m, p); return true; }
        Span<bool> occupied = stackalloc bool[Main.maxItems];
        for (int i = 0; i < occupied.Length; i++) occupied[i] = Main.item[i].active;
        if (t.RedWire) WorldGen.KillWire(p.X, p.Y);
        if (t.BlueWire) WorldGen.KillWire2(p.X, p.Y);
        if (t.GreenWire) WorldGen.KillWire3(p.X, p.Y);
        if (t.YellowWire) WorldGen.KillWire4(p.X, p.Y);
        if (t.HasActuator) WorldGen.KillActuator(p.X, p.Y);
        SyncTerrain(p);
        bool cleared = !Wired(t) && !t.HasActuator;
        Trace(m, $"attachments-cleared tile={p} success={cleared}");
        TrackDrops(m, p, "attachments", occupied, 0);
        if (CollectPending(m) && !cleared) Block(m, p, "attachment-unchanged");
        return true;
    }

    private static void BreakForLoot(Miner m, Point p, string source, bool noItem = false, int ignore = 0)
    {
        // Restrict collection to drops from this synchronous break, including
        // plants or pots that lose support when the terrain beneath them breaks.
        Span<bool> occupied = stackalloc bool[Main.maxItems];
        for (int i = 0; i < occupied.Length; i++) occupied[i] = Main.item[i].active;
        WorldGen.KillTile(p.X, p.Y, noItem: noItem);
        SyncTerrain(p);
        TrackDrops(m, p, source, occupied, ignore);
    }

    private static void TrackDrops(Miner m, Point p, string source, ReadOnlySpan<bool> occupied, int ignore)
    {
        for (int i = 0; i < occupied.Length; i++)
        {
            Item item = Main.item[i];
            if (occupied[i] || !item.active || item.IsAir || item.type == ignore) continue;
            Point origin = p;
            if (Vector2.DistanceSquared(item.Center, p.ToWorldCoordinates()) > 64 * 64)
            {
                // Felling a tree or breaking a hanging vine can drop the entire column.
                origin = item.Center.ToTileCoordinates();
                int dx = Math.Abs(origin.X - p.X), dy = origin.Y - p.Y;
                if (!(source == "tree" && dx <= 5 && dy is >= -64 and <= 2) &&
                    !(source == "vine" && dx <= 1 && dy >= 0)) continue;
            }
            m.PendingLoot.Add(new(i, item, item.type, origin, m.Position, source, Main.GameUpdateCount, item.stack));
        }
    }

    private static bool AtPickupSite(Miner m) =>
        Vector2.DistanceSquared(m.Position, m.PendingLoot[0].Site) <= 16 * 16;

    private bool CollectPending(Miner m)
    {
        for (int i = m.PendingLoot.Count - 1; i >= 0; i--)
        {
            MiningDrop drop = m.PendingLoot[i];
            Item item = Main.item[drop.Slot];
            if (!ReferenceEquals(item, drop.Item) || !item.active || item.IsAir || item.type != drop.Type ||
                Vector2.DistanceSquared(item.Center, drop.Tile.ToWorldCoordinates()) > 80 * 80)
            {
                string reason = !ReferenceEquals(item, drop.Item) ? "slot-replaced" :
                    !item.active ? "inactive" : item.IsAir ? "empty" : item.type != drop.Type ? "type-changed" : "moved";
                Trace(m, $"loot-unavailable reason={reason} source={drop.Source} tile={drop.Tile} type={drop.Type} " +
                    $"slot={drop.Slot} age={Main.GameUpdateCount - drop.Created} initial={drop.InitialStack} " +
                    $"currentType={item.type} stack={item.stack} position={item.Center} active={item.active}");
                m.PendingLoot.RemoveAt(i);
                continue;
            }
            int before = item.stack;
            Stow(m, item);
            int left = item.IsAir ? 0 : item.stack;
            if (left == 0) item.TurnToAir();
            if (left != before && Main.dedServ) NetMessage.SendData(MessageID.SyncItem, number: drop.Slot);
            if ((before != left || m.Status != "Full") && (left > 0 || Sample("loot")))
                Trace(m, $"{drop.Source}-loot tile={drop.Tile} type={drop.Type} stored={before - left} remaining={left}");
            if (left != 0) continue;
            item.TurnToAir();
            m.PendingLoot.RemoveAt(i);
        }
        if (m.PendingLoot.Count == 0) return true;
        m.Status = "Full";
        if (Automation.FullReturn) ReturnHome(m, "cargo-full");
        return false;
    }
}
