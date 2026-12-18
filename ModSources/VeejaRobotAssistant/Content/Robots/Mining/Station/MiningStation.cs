using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Common.Navigation;
using VeejaRobotAssistant.Content.Robots.Shared;

namespace VeejaRobotAssistant.Content.Robots.Mining;

public sealed partial class MiningStation : ModSystem
{
    private static bool PlayerInBox(Rectangle box)
    {
        foreach (Player player in Main.ActivePlayers)
            if (player.Hitbox.Intersects(box)) return true;
        return false;
    }

    private static void SyncTerrain(Point p)
    {
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendTileSquare(-1, p.X, p.Y, 7);
    }

    internal static MiningStation Current => ModContent.GetInstance<MiningStation>();
    internal static string Text(string key, params object[] args) =>
        Language.GetTextValue("Mods.VeejaRobotAssistant.Mining." + key, args);
    internal static Item[] Empty(int count) => Enumerable.Range(0, count).Select(_ => new Item()).ToArray();
    internal Point Mouth;
    internal Point Desk;
    private bool legacy;
    private ControlRoom? room;
    internal bool Installed => Desk != Point.Zero;
    private Point Dock => new(Desk.X, Desk.Y + (Installed &&
        Main.tile[Desk.X, Desk.Y].TileType == ModContent.TileType<MiningConsole>() ? 3 : 0));
    internal Vector2 Home => Dock.ToWorldCoordinates(16, 16);
    internal bool Connected => Installed && Main.tile[Desk.X, Desk.Y] is { HasTile: true, TileFrameX: 0, TileFrameY: 0 } t
        && MiningControlTile.IsComputer(t);

    internal bool Connect(Point desk)
    {
        var found = ControlRoom.Inspect(desk);
        if (!found.Valid)
        {
            if (Desk == desk) Running = false;
            found.Report();
            return false;
        }
        if (Connected && Desk != desk) { Main.NewText(Text("Exists")); return false; }
        if (!Installed) Plan();
        if (Desk != desk) Running = false;
        Desk = desk;
        room = found;
        return true;
    }

    internal bool CheckRoom(bool report)
    {
        if (Connected)
        {
            room = ControlRoom.Inspect(Desk);
            if (room.Valid) return true;
            if (report) room.Report();
        }
        else if (report) Main.NewText(Text("Reconnect"));
        Running = false;
        return false;
    }

    // Mouth anchors the left column. On a three-wide console use its middle and right columns.
    internal Point DefaultMouth => new(Desk.X +
        (Main.tile[Desk.X, Desk.Y].TileType == ModContent.TileType<MiningConsole>() ? 1 : 0),
        room!.FloorY + 4);

    // Keep a selected entrance separate from the mine whose progress is saved.
    internal readonly record struct Layout(Point Site, int Depth, int Reach);
    private Layout? pendingLayout;
    internal Layout Selected => pendingLayout ?? new Layout(Mouth, Depth, Reach);
    internal bool AwaitingMiner { get; private set; }

    internal bool ConfirmMouth(Layout layout)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !CheckRoom(true) || !ValidateMouth(layout.Site)) return false;
        layout = layout with { Depth = Math.Clamp(layout.Depth, 10, MaxDepth(layout.Site)), Reach = Math.Clamp(layout.Reach, 5, 500) };
        AwaitingMiner = false;
        pendingLayout = layout == new Layout(Mouth, Depth, Reach) ? null : layout;
        if (pendingLayout != null) Running = false;
        StationLog($"site-confirmed site={layout.Site} depth={layout.Depth} reach={layout.Reach} fleet={Fleet.Count}");
        return true;
    }

    internal void ResizeSelected(Layout layout)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || layout.Site != Selected.Site) return;
        Running = false;
        AwaitingMiner = false;
        if (layout.Site != Mouth)
        {
            pendingLayout = layout;
            return;
        }
        pendingLayout = null;
        Depth = layout.Depth;
        Reach = layout.Reach;
        Plan(preserveProgress: true);
    }

    internal void StartWhenReady()
    {
        if (!AwaitingMiner || Fleet.Count == 0) return;
        AwaitingMiner = false;
        ToggleWork(Selected);
    }

    internal void ToggleWork(Layout layout)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        if (AwaitingMiner)
        {
            AwaitingMiner = false;
            StationLog("start-cancelled");
            return;
        }
        if (Running) Running = false;
        else
        {
            if (!HasPickaxe) { Main.NewText(Text("NeedPickaxe")); return; }
            if (!ConfirmMouth(layout)) return;
            if (Fleet.Count == 0)
            {
                AwaitingMiner = true;
                StationLog($"start-wait site={Selected.Site} reason=no-miners");
                return;
            }
            if (pendingLayout is Layout next)
            {
                bool sameSite = Mouth == next.Site;
                (Mouth, Depth, Reach) = (next.Site, next.Depth, next.Reach);
                pendingLayout = null;
                Plan(preserveProgress: sameSite);
            }
            holdForStart = false;
            Running = true;
        }
        CancelDispatch();
        if (Running && Automation.PreventFlooding) InspectShaft();
        if (Running && Automation.Rope) InspectSideShafts();
        StationLog($"running={Running} speed={TravelSpeed} fleet={Fleet.Count} depth={Depth} reach={Reach} pick={PickPower} movement={movement} cargo={CargoSize} " +
            $"ticksPerHit={DigTicks} workBudget={(Automation.FastMiningTest ? FastWorkLimit : 1)} sealTicks={WaterWorkTicks} interval={Interval} rope={Automation.Rope} lights={Automation.Lights} bridge={Automation.Bridge} " +
            $"track={Automation.Track} collect={Automation.CollectTerrain} supplyReturn={Automation.SupplyReturn} " +
            $"fullReturn={Automation.FullReturn} stock={StockSummary()}");
    }
    internal bool Running;
    private bool holdForStart;
    internal const int ShaftWidth = 2, TunnelHeight = 3, ScanRadius = 3;
    internal const int RopeSpacing = 100;
    internal const int RockGap = 3, Interval = TunnelHeight + RockGap;
    internal int TotalWidth => Reach * 2 + ShaftWidth;
    internal int Depth = 120, Reach = 50;
    internal const int BottomBuffer = 10;
    // Player.BordersMovement stops the player's feet two tiles above the
    // off-limits border. Reserve ten more playable rows, even in the Underworld.
    internal static int BottomLimit => Main.maxTilesY - Main.offLimitBorderTiles - 2 - BottomBuffer;
    internal static int MaxDepth(Point origin) => Math.Clamp(BottomLimit - origin.Y, 0, 2400);

    // Mouth is the left shaft tile. Level counts down to the last cleared row (inclusive).
    private readonly Dictionary<(int Level, int Side), int> progress = new();
    private readonly Dictionary<(int Level, int Side), HashSet<int>> stretches = new();
    private int repairAt = -1;
    private bool sideDescent;
    // A side shaft can unlock jobs, never the unexcavated part of the main shaft.
    internal int DeepestBranch
    {
        get
        {
            for (int level = Depth / Interval; level > 0 && level * 2 < Routes.Count; level--)
                if (Routes[level * 2 - 1].Completed > 0 || Routes[level * 2].Completed > 0)
                    return level * Interval;
            return 0;
        }
    }

    // Only the side network gets the extra depth. MainStandDepth still stops at the repair.
    private int SideLimit => Automation.Rope && (Repairing
        ? Routes[0].Obstacle != null && (sideDescent || Routes[0].FloodRisk ||
            Routes[0].ProblemKey is "LakeProtected" or "BypassUnavailable")
        : sideDescent) ? Depth : ShaftCursor;
    internal bool Repairing => repairAt >= 0 && Routes.Count > 0 && repairAt < Routes[0].Done;
    private int ShaftCursor => Repairing ? repairAt : Routes[0].Done;
    internal Point Face(Route route) => route.Detour is LakeBypass path ? Mouth + path.Face : new(Mouth.X + (route.Side switch
    {
        -1 => -route.Distance,
        1 => ShaftWidth - 1 + route.Distance,
        _ => route.Offset
    }), Mouth.Y + (route.Auxiliary ? route.Cursor : route.Side == 0 ? ShaftCursor : route.Level - 1));
    internal readonly List<Miner> Fleet = new();
    internal readonly List<Route> Routes = new();
    internal IEnumerable<Route> WorkRecords
    {
        get
        {
            foreach (Route route in Routes)
            {
                if (route.Side == 0) yield return route;
                else if (route.Fronts != null)
                    foreach (Route front in route.Fronts.Values) yield return front;
            }
        }
    }
    // Only pre-upgrade worlds have private storage. Never serialize live chest contents.
    private Item[] pending = [];
    internal int PendingStacks => pending.Count(i => !i.IsAir);
    private int tick;
    private readonly HashSet<Point> reservedOre = new();
    private readonly HashSet<Point> reservedGatherables = new();

    // Queue references, not live dictionary iterators. Fronts can disappear while a miner advances.
    private readonly Queue<Route> obstacleChecks = new();

    private IEnumerable<Item[]> Storage() =>
        Connected && room != null ? room.Storage() : Enumerable.Empty<Item[]>();

    internal string StockSummary() => StockMessage().ToString();

    internal static NetworkText MiningMessage(string key, params object[] args) =>
        NetworkText.FromKey("Mods.VeejaRobotAssistant.Mining." + key, args);

    internal NetworkText StockMessage()
    {
        int wood = 0, stone = 0, rope = 0, torch = 0, platforms = 0;
        foreach (var slots in SupplySources())
        foreach (var item in slots)
        {
            switch (SupplyRow(item))
            {
                case 0: torch += item.stack; break;
                case 1: rope += item.stack; break;
                case 2: stone += item.stack; break;
                case 3: wood += item.stack; break;
                case PlatformRow when !item.favorited: platforms += item.stack; break;
            }
        }
        if (Automation.FastMiningTest) return MiningMessage("TestStock", wood, stone);
        return MiningMessage("Stock", wood, stone, rope, torch, platforms);
    }

    internal string StorageSummary()
    {
        int count = 0, free = 0, total = 0;
        foreach (var slots in Storage())
        {
            count++;
            free += slots.Count(item => item.IsAir);
            total += slots.Length;
        }
        return PendingStacks > 0 ? Text("Migrating", PendingStacks) : Text("Chests", count, free, total);
    }

    internal void UnloadCargo(Item[] cargo)
    {
        // Use the same room inventory for both passes, across every unlocked chest.
        var boxes = Storage().ToArray();
        foreach (Item item in cargo)
        {
            if (item.IsAir) continue;
            // Merge across all boxes before taking an empty slot in any of them.
            foreach (var slots in boxes)
            {
                foreach (var target in slots)
                {
                    if (target.IsAir || target.type != item.type || target.stack >= target.maxStack) continue;
                    ItemLoader.TryStackItems(target, item, out _);
                    if (item.IsAir) break;
                }
                if (item.IsAir) break;
            }
            if (item.IsAir) continue;
            foreach (var slots in boxes)
            {
                int index = Array.FindIndex(slots, slot => slot.IsAir);
                if (index < 0) continue;
                slots[index] = item.Clone();
                item.TurnToAir();
                break;
            }
        }
    }

    internal bool Recall(Player player, Miner miner)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !Fleet.Contains(miner)) return false;
        int slot = Array.FindIndex(player.inventory, 0, 50, item => item.IsAir);
        if (slot < 0) { Main.NewText(Text("RecallNeedsSlot")); return false; }
        Item packed = new(ModContent.ItemType<MiningRemote>());
        if (packed.ModItem is not MiningRemote remote) return false;

        int before = miner.Cargo.Count(i => !i.IsAir);
        if (before > 0 && CheckRoom(false)) UnloadCargo(miner.Cargo);
        remote.PackCargo(miner.Cargo);
        int remaining = miner.Cargo.Count(i => !i.IsAir);
        Trace(miner, $"manual-recall cargoBefore={before} packed={remaining}");
        Release(miner);
        Fleet.Remove(miner);
        if (Fleet.Count == 0) Running = holdForStart = false;
        player.inventory[slot] = packed;
        Network.SyncSlot(player, slot);
        if (remaining > 0) Main.NewText(Text("PackedCargo", remaining));
        return true;
    }

    internal void PackComputer(Player player)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !Connected || Fleet.Count != 0 || Running) return;
        var source = player.GetSource_Misc("MiningRecall");
        WorldGen.KillTile(Desk.X, Desk.Y);
        if (Connected) return;
        foreach (var row in Supplies)
        foreach (var item in row)
            if (!item.IsAir) player.QuickSpawnItem(source, item, item.stack);
        foreach (var item in pending)
            if (!item.IsAir) player.QuickSpawnItem(source, item, item.stack);
        if (!pickaxe.IsAir) player.QuickSpawnItem(source, pickaxe, pickaxe.stack);
        var upgrades = (movement, cargoLevel);
        ClearWorld();
        (movement, cargoLevel) = upgrades;
    }

    private void ReturnHome(Miner m, string reason)
    {
        if (!m.Returning)
        {
            // After unloading, replay the verified approach to an isolated work face.
            if (m.Job != null && m.Trail.Count > 0 && (m.Transfer != null || m.Job.Cursor != 0))
            {
                var resume = new Queue<Point>(m.Trail.Reverse().Skip(1));
                if (m.Transfer != null)
                    foreach (Point step in m.Transfer) resume.Enqueue(step);
                m.Transfer = resume;
            }
            m.DrillTarget = null;
            m.DrillTime = 0;
            if (m.Trail.TryPeek(out Point start)) PlanReturn(m, start, blocked: false);
            Trace(m, $"return reason={reason} occupied={m.Cargo.Count(i => !i.IsAir)}/{m.Cargo.Length}");
        }
        m.ClaimedTorch = null;
        m.Returning = true;
        m.Switching = false;
    }
}
