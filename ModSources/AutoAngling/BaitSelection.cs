using System;
using System.Collections.Generic;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace AutoAngling;

// Terraria queries fishing power and chooses a stack to consume in separate methods.
// Use the same ranking at both points. Leave the actual consumption roll to Terraria.
public sealed class BaitSelection : ModSystem
{
    private delegate bool BeltAccess(Player player, int type, out IList<Item> storage,
        out int slot, out int parent, bool exact);
    private BeltAccess? hasBelt;
    private Func<int, Item[]>? getItems;
    private int beltType, storageId;
    private bool installed;

    public override void PostSetupContent()
    {
        if (Main.dedServ) return;
        LinkBelt();
        IL_Player.ItemCheck_CheckFishingBobber_PickAndConsumeBait += PatchConsumption;
        On_Player.Fishing_GetBait += ChooseBait;
    }

    private void LinkBelt()
    {
        if (!ModContent.TryFind<ModItem>("VacuumBags/FishingBelt", out var belt) ||
            !ModLoader.TryGetMod("androLib", out var library))
            return;
        try
        {
            var manager = library.Code.GetType("androLib.StorageManager", true)!;
            var instance = belt.GetType().GetProperty("Instance")?.GetValue(null);
            if (instance?.GetType().GetProperty("BagStorageID")?.GetValue(instance) is not int id || id < 0)
                return;
            beltType = belt.Type;
            storageId = id;
            getItems = manager.GetMethod("GetItems", new[] { typeof(int) })?.CreateDelegate<Func<int, Item[]>>();
            hasBelt = manager.GetMethod("HasRequiredItemToUseStorageFromBagType")?.CreateDelegate<BeltAccess>();
        }
        catch (Exception e)
        {
            Mod.Logger.Warn($"Optional bait storage unavailable. Using the game's selected stack. {e.Message}");
        }
    }

    private void ChooseBait(On_Player.orig_Fishing_GetBait orig, Player player, out Item bait)
    {
        orig(player, out bait);
        bait = Rank(player, bait);
    }

    private void PatchConsumption(ILContext il)
    {
        installed = false;
        var cursor = new ILCursor(il);
        // Patch after other storage providers resolve the stack and before the bait power roll.
        if (!cursor.TryGotoNext(MoveType.After, i => i.MatchStloc(1),
            i => i.MatchLdcI4(0), i => i.MatchStloc(2)) ||
            il.Body.Variables[1].VariableType.FullName != typeof(Item).FullName)
        {
            Mod.Logger.Warn("Bait consumption hook unavailable. Using game order for both selection and consumption.");
            return;
        }
        cursor.Emit(OpCodes.Ldarg_0);
        cursor.Emit(OpCodes.Ldloc_1);
        cursor.EmitDelegate<Func<Player, Item, Item>>(Rank);
        cursor.Emit(OpCodes.Stloc_1);
        installed = true;
    }

    private Item Rank(Player player, Item original)
    {
        if (!installed || player.whoAmI != Main.myPlayer || original == null || original.IsAir ||
            !player.TryGetModPlayer<AnglingPlayer>(out var angler) || !angler.Running)
            return original!;
        var order = ModContent.GetInstance<AnglingConfig>().BaitOrder;
        if (order == BaitPriority.GameOrder) return original;

        // Ties retain the game's selection. Never promote a boss-summoning worm.
        Item? best = original.type == ItemID.TruffleWorm ? null : original;
        void Consider(Item item)
        {
            if (item == null || item.IsAir || item.bait <= 0 || item.type == ItemID.TruffleWorm)
                return;
            if (best == null || (order == BaitPriority.Highest ? item.bait > best.bait : item.bait < best.bait))
                best = item;
        }

        for (int i = 54; i < 58; i++) Consider(player.inventory[i]);
        for (int i = 0; i < 50; i++) Consider(player.inventory[i]);
        if (getItems != null && hasBelt != null &&
            hasBelt(player, beltType, out _, out _, out _, false))
        {
            foreach (Item item in getItems(storageId)) Consider(item);
        }
        return best ?? original;
    }
}
