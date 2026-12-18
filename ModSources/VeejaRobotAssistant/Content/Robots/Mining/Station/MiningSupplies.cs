using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Robots.Mining;

public sealed partial class MiningStation
{
    private const int KeyRow = 4;
    private const int PlatformRow = 5;
    internal const int SupplyColumns = 8;
    internal Item[][] Supplies { get; private set; } = NewSupplies();
    private static Item[][] NewSupplies() =>
        [Empty(SupplyColumns), Empty(SupplyColumns), Empty(SupplyColumns),
         Empty(SupplyColumns), Empty(SupplyColumns), Empty(SupplyColumns)];

    // Append new rows so existing worlds keep their original slot assignments.
    internal static int SupplyRow(Item item) => item.IsAir ? -1 :
        item.type is ItemID.GoldenKey or ItemID.ShadowKey ? KeyRow : !item.consumable ? -1 :
        TorchSupply(item) ? 0 : RopeSupply(item) ? 1 :
        StoneTile(item.createTile) ? 2 : WoodTile(item.createTile) ? 3 :
        PlatformTile(item.createTile) ? PlatformRow : -1;

    private static bool PlatformTile(int type) => type == TileID.Platforms ||
        (type >= TileID.Count && type < TileID.Sets.Platforms.Length && TileID.Sets.Platforms[type]);

#if VEEJA_DEV
    // Reuse placement templates across dispatch scans. They never enter a saved inventory.
    private readonly Dictionary<int, Item> testSupplies = new();

    private Item TestSupply(int type)
    {
        if (!testSupplies.TryGetValue(type, out Item? item))
            testSupplies[type] = item = new Item(type);
        return item;
    }

    private bool IsTestSupply(Item stack) =>
        testSupplies.TryGetValue(stack.type, out Item? item) && ReferenceEquals(item, stack);

#endif
    // For walkways, search every platform source before spending even carried stone.
    private Item? FindPlatform(Miner m)
    {
#if VEEJA_DEV
        if (FreeMaterials) return TestSupply(ItemID.WoodPlatform);
#endif

        static Item? Scan(Item[] slots)
        {
            foreach (Item item in slots)
                if (!item.favorited && SupplyRow(item) == PlatformRow) return item;
            return null;
        }

        if (Scan(m.Cargo) is Item carried) return carried;
        if (!Connected || room?.Valid != true) return null;
        if (Scan(Supplies[PlatformRow]) is Item reserved) return reserved;
        foreach (var slots in Storage())
            if (Scan(slots) is Item platform) return platform;
        return null;
    }

    // Only inert, non-falling blocks that can be dug back out of a temporary seal.
    private static bool StoneTile(int tile) => tile is TileID.Stone or TileID.GrayBrick or TileID.StoneSlab
        or TileID.Granite or TileID.GraniteBlock or TileID.Marble or TileID.MarbleBlock
        or TileID.Sandstone or TileID.SmoothSandstone or TileID.SandstoneBrick or TileID.SandStoneSlab;

    private static bool WoodTile(int tile) => tile is TileID.WoodBlock or TileID.BorealWood
        or TileID.RichMahogany or TileID.PalmWood or TileID.Ebonwood or TileID.Shadewood
        or TileID.Pearlwood or TileID.AshWood or TileID.DynastyWood or TileID.SpookyWood;

    private Item? BuildingMaterial(Miner m, bool stoneOnly = false)
    {
        Item? wood = null, alternativeStone = null;
        Item? Scan(Item[] slots)
        {
            foreach (Item item in slots)
            {
                switch (SupplyRow(item))
                {
                    case 2:
                        if (item.type == ItemID.StoneBlock) return item;
                        alternativeStone ??= item;
                        break;
                    case 3 when !stoneOnly:
                        if (wood == null || item.type == ItemID.Wood) wood = item;
                        break;
                }
            }
            return null;
        }

        if ((Scan(m.Cargo) ?? alternativeStone ?? wood) is Item carried) return carried;
        if (Connected && room?.Valid == true)
        {
            if ((Scan(Supplies[2]) ?? alternativeStone) is Item stone) return stone;
            if (!stoneOnly && (Scan(Supplies[3]) ?? wood) is Item timber) return timber;
        }
        foreach (var slots in Storage())
            if (Scan(slots) is Item stored) return stored;
        return alternativeStone ?? wood;
    }

    private IEnumerable<Item[]> SupplySources()
    {
        if (!Connected || room?.Valid != true) yield break;
        foreach (var row in Supplies) yield return row;
        foreach (var chest in Storage()) yield return chest;
    }

    internal int DepositSupply(Item item)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !Connected || item.favorited) return 0;
        int row = SupplyRow(item);
        if (row < 0) return 0;
        int before = item.stack;
        Stow(Supplies[row], item);
        return before - (item.IsAir ? 0 : item.stack);
    }

    internal int ImportSupplies()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !Connected || !CheckRoom(true)) return 0;
        int moved = 0;
        foreach (var chest in Storage())
        foreach (var item in chest)
            if (!item.IsAir && SupplyRow(item) != KeyRow) moved += DepositSupply(item);
        return moved;
    }

    private static bool RopeTile(int type) =>
        type is TileID.Rope or TileID.VineRope or TileID.SilkRope or TileID.WebRope ||
        (type >= TileID.Count && type < Main.tileRope.Length && Main.tileRope[type]);

    private static bool TorchTile(int type) => type == TileID.Torches ||
        (type >= TileID.Count && type < TileID.Sets.Torch.Length && TileID.Sets.Torch[type]);

    private static bool IsTorch(Tile tile) => tile.HasTile && TorchTile(tile.TileType);

    // Only spend directly placeable consumables. In particular, throwing a coil
    // and placing one rope segment are different operations.
    private static bool RopeSupply(Item item) => item.consumable && RopeTile(item.createTile);
    private static bool TorchSupply(Item item) => item.consumable && TorchTile(item.createTile);

    private Item? FindSupply(Miner m, bool rope, bool underwater = false)
    {
        int preferred = rope ? ItemID.Rope : ItemID.Torch;
#if VEEJA_DEV
        if (FreeMaterials)
            return TestSupply(!rope && underwater ? ItemID.CoralTorch : preferred);
#endif

        Item? other = null;
        Item? Scan(Item[] slots)
        {
            foreach (Item item in slots)
            {
                if (item.IsAir || !(rope ? RopeSupply(item) : TorchSupply(item))) continue;
                if (underwater && !ItemID.Sets.WaterTorches[item.type]) continue;
                if (!rope && item.stack < Fleet.Count)
                {
                    int available = item.stack;
                    foreach (Miner otherMiner in Fleet)
                        if (otherMiner != m && ReferenceEquals(otherMiner.ClaimedTorch, item)) available--;
                    if (available <= 0) continue;
                }
                if (item.type == preferred || underwater) return item;
                other ??= item;
            }
            return null;
        }
        if ((Scan(m.Cargo) ?? other) is Item carried) return carried;
        if (Connected && room?.Valid == true && (Scan(Supplies[rope ? 1 : 0]) ?? other) is Item reserved)
            return reserved;
        foreach (var slots in Storage())
            if (Scan(slots) is Item stored) return stored;
        return other;
    }

    private void PlaceRope(Miner m, Point p)
    {
        if (!Safe(p) || Main.tile[p.X, p.Y].HasTile) { Block(m, p); return; }
        Item? stack = FindSupply(m, rope: true);
        if (stack == null) { Need(m, SupplyNeed.Rope); return; }
        int type = stack.type;
        if (!TryPlaceBlock(p, stack.createTile, stack, stack.placeStyle))
            Block(m, p, "placement-denied");
        else if (type != ItemID.Rope) Trace(m, $"rope-placed tile={p} item={type}");
    }
}
