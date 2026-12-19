using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace VeejaRobotAssistant.Content.Robots.Garden;

public sealed partial class GardenSentinelRobot
{
    private static bool IsCollectibleFarmItem(Item item) =>
        Herbs.Any(h => item.type == h.SeedType || item.type == h.ProductType);

    protected override int JobPriority(FarmJob job) => job.Type switch
    {
        JobType.Pickup => 3,
        JobType.Plant when pendingStyles.ContainsKey(job.Position) => 2,
        JobType.ClearWeed when pendingStyles.ContainsKey(job.Position) => 2,
        _ => 0
    };

    // The two products compete for the same empty slots. Reserve room for
    // one herb and the largest normal seed drop before cutting the plant.
    private bool ReadyToHarvest(Tile tile)
    {
        if (!IsSupportedMatureHerb(tile)) return false;
        HerbDefinition herb = Herbs[tile.TileFrameX / 18];
        int empty = 0, product = 1, seeds = 3;
        foreach (Item slot in inventory)
        {
            if (slot.IsAir) { empty++; continue; }
            if (slot.prefix != 0 || slot.stack >= slot.maxStack) continue;
            if (slot.type != herb.ProductType && slot.type != herb.SeedType) continue;
            if (!ItemLoader.CanStack(slot, ContentSamples.ItemsByType[slot.type])) continue;
            if (slot.type == herb.ProductType) product -= slot.maxStack - slot.stack;
            else seeds -= slot.maxStack - slot.stack;
        }
        return empty >= (product > 0 ? 1 : 0) + (seeds > 0 ? 1 : 0);
    }

    private bool TryHarvest(Point16 point)
    {
        Tile plant = Framing.GetTileSafely(point.X, point.Y);
        if (!ReadyToHarvest(plant)) return false;
        int style = plant.TileFrameX / 18;
        HerbDefinition herb = Herbs[style];
        Point16 anchor = new(point.X, point.Y + 1);
        bool reserve = IsPlanterBase(Framing.GetTileSafely(anchor.X, anchor.Y)) &&
            (ReplantInPlace || PlantCounts()[style] <= 1);

        // Only collect new, nearby products of this exact harvest. Let ordinary
        // pickup jobs handle pre-existing drops and unexpected modded yields.
        System.Span<bool> occupied = stackalloc bool[Main.maxItems];
        for (int i = 0; i < occupied.Length; i++) occupied[i] = Main.item[i].active;
        WorldGen.KillTile(point.X, point.Y);
        if (plant.HasTile && Main.tileAlch[plant.TileType]) return false;
        NetMessage.SendTileSquare(-1, point.X, point.Y, 1);
        if (reserve && (IsEmptyPlanter(anchor) || IsUnwantedPlanterPlant(anchor)))
            pendingStyles[anchor] = style;

        for (int i = 0; i < occupied.Length; i++)
        {
            Item drop = Main.item[i];
            if (occupied[i] || !drop.active || (drop.type != herb.SeedType && drop.type != herb.ProductType) ||
                Vector2.DistanceSquared(drop.Center, point.ToWorldCoordinates()) > 48 * 48) continue;
            TryStorePickup(i);
        }
        if (IsEmptyPlanter(anchor) && CanPlant(anchor) && !HasQueuedJob(JobType.Plant, anchor))
            jobs.Add(new FarmJob(JobType.Plant, anchor));
        Log($"Harvested style={style} at {point.X},{point.Y} reserved={reserve} seeds={CountItem(herb.SeedType)}.");
        return true;
    }

    private bool HasSurplus(HerbDefinition herb) =>
        CountItem(herb.SeedType) > pendingStyles.Values.Count(style => style == herb.PlantStyle);

    private int[] PlantCounts()
    {
        // Count live seedlings and mature herbs at planting time, including earlier jobs.
        int[] counts = new int[Herbs.Length];
        foreach (Point16 pot in FarmTiles())
        {
            if (!IsPlanterBase(Framing.GetTileSafely(pot.X, pot.Y)))
                continue;
            Tile plant = Framing.GetTileSafely(pot.X, pot.Y - 1);
            if (plant.HasTile && Main.tileAlch[plant.TileType])
            {
                int plantedStyle = plant.TileFrameX / 18;
                if ((uint)plantedStyle < counts.Length)
                    counts[plantedStyle]++;
            }
        }

        return counts;
    }

    private bool HasSeed(HerbDefinition herb) =>
        inventory.Any(item => !item.IsAir && item.type == herb.SeedType && item.stack > 0);

    private bool CanPlant(Point16 anchor) =>
        pendingStyles.TryGetValue(anchor, out int style)
            ? Herbs.Any(h => h.PlantStyle == style && HasSeed(h))
            : Herbs.Any(HasSurplus);

    private HerbDefinition? SelectHerb(Point16 anchor)
    {
        if (pendingStyles.TryGetValue(anchor, out int style))
        {
            HerbDefinition original = Herbs.First(h => h.PlantStyle == style);
            return HasSeed(original) ? original : null;
        }

        int[] counts = PlantCounts();
        HerbDefinition? choice = null;
        int minimum = int.MaxValue;
        int ties = 0;
        foreach (HerbDefinition herb in Herbs)
        {
            int count = counts[herb.PlantStyle];
            if (count > minimum || !HasSurplus(herb))
                continue;
            if (count < minimum)
            {
                minimum = count;
                ties = 0;
            }
            if (Main.rand.Next(++ties) == 0)
                choice = herb;
        }
        return choice;
    }
}
