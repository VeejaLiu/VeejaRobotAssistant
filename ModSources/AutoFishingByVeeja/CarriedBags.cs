using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Terraria;
using Terraria.ModLoader;

namespace AutoFishingByVeeja;

// Inspect only bags whose physical item is in the player's inventory. Storage
// providers may have a UI for a closed bank, or hold items without a carried bag.
public sealed class CarriedBags : ModSystem
{
    private PropertyInfo? bagTypes, storages, contents;
    private Type? storagePlayer;
    private FieldInfo? externalItems, configChanged;

    // Register the net as fishing gear in the belt's runtime list only. Respect
    // player exclusions and reapply after the bag provider rebuilds its lists.
    public override void PostSetupRecipes()
    {
        if (Main.dedServ || storagePlayer == null || !ModLoader.HasMod("VacuumBags")) return;
        configChanged = storagePlayer.GetField("OnAndroLibClientConfigChangedInGame");
        if (configChanged?.FieldType == typeof(Action))
            configChanged.SetValue(null, (Action?)configChanged.GetValue(null) + AllowNet);
        AllowNet();
    }

    public override void Unload()
    {
        if (configChanged?.FieldType == typeof(Action))
            configChanged.SetValue(null, (Action?)configChanged.GetValue(null) - AllowNet);
    }

    private void AllowNet()
    {
        try
        {
            if (!ModContent.TryFind<ModItem>("VacuumBags/FishingBelt", out var belt)) return;
            object? instance = belt.GetType().GetProperty("Instance")?.GetValue(null);
            if (instance?.GetType().GetProperty("BagStorageID")?.GetValue(instance) is not int id || id < 0) return;
            int net = ModContent.ItemType<AutomaticBugNet>();
            var denied = bagTypes?.DeclaringType?.GetMethod("GetPlayerBlackListSortedSet");
            if (denied?.Invoke(null, new object[] { id }) is SortedSet<int> list && !list.Contains(net))
                instance.GetType().GetMethod("UpdateAllowedList")?.Invoke(instance, new object[] { net, true });
        }
        catch (Exception e)
        {
            Mod.Logger.Warn($"Optional belt registration unavailable: {e.Message}");
        }
    }

    public override void PostSetupContent()
    {
        if (!ModLoader.TryGetMod("androLib", out var library)) return;
        var manager = library.Code.GetType("androLib.StorageManager");
        var storage = library.Code.GetType("androLib.Storage");
        bagTypes = manager?.GetProperty("VacuumStorageIndexesFromBagTypes");
        storagePlayer = library.Code.GetType("androLib.StoragePlayer");
        storages = storagePlayer?.GetProperty("Storages");
        contents = storage?.GetProperty("Items");
        externalItems = storage?.GetField("GetItems");
    }

    internal static Item? Find(Player player)
    {
        int type = ModContent.ItemType<AutomaticBugNet>();
        for (int i = 0; i < 58; ++i)
        {
            Item item = player.inventory[i];
            if (item.type == type && !item.IsAir) return item;
        }
        foreach (var items in Contents(player))
            foreach (var item in items)
                if (item?.type == type && !item.IsAir) return item;
        return null;
    }

    internal static IEnumerable<Item[]> Contents(Player player) =>
        ModContent.GetInstance<CarriedBags>().GetContents(player);

    private IEnumerable<Item[]> GetContents(Player player)
    {
        if (storagePlayer == null || storages == null || contents == null || externalItems == null || bagTypes == null) return Array.Empty<Item[]>();
        List<Item[]>? result = null;
        try
        {
            if (bagTypes.GetValue(null) is not IDictionary<int, int> ids) return Array.Empty<Item[]>();
            IList? bags = null;
            for (int i = 0; i < 58; ++i)
            {
                Item carrier = player.inventory[i];
                if (carrier.IsAir || !ids.TryGetValue(carrier.type, out int id)) continue;
                if (bags == null)
                {
                    foreach (ModPlayer data in player.ModPlayers)
                        if (data.GetType() == storagePlayer)
                            bags = storages.GetValue(data) as IList;
                }
                if (bags == null || id < 0 || id >= bags.Count || bags[id] is not object bag) continue;
                if (externalItems.GetValue(bag) != null || contents.GetValue(bag) is not Item[] items) continue;
                result ??= new();
                if (!result.Contains(items)) result.Add(items);
            }
        }
        catch (Exception e)
        {
            // An incompatible optional provider must not interrupt normal inventory use.
            storagePlayer = null;
            Mod.Logger.Warn($"Bag lookup disabled for this session: {e.Message}");
        }
        return result ?? (IEnumerable<Item[]>)Array.Empty<Item[]>();
    }
}
