using System;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace AutoFishingByVeeja;

// Both fishing power and consumption must refer to the actual, carried stack.
// Terraria still owns the consumption roll, item hooks and stack decrement.
public sealed class BaitSelection : ModSystem
{
    private bool installed;

    public override void PostSetupContent()
    {
        if (Main.dedServ) return;
        IL_Player.ItemCheck_CheckFishingBobber_PickAndConsumeBait += PatchConsumption;
        On_Player.Fishing_GetBait += ChooseBait;
    }

    private void ChooseBait(On_Player.orig_Fishing_GetBait orig, Player player, out Item bait)
    {
        orig(player, out bait);
        bait = Rank(player, bait)!;
    }

    private void PatchConsumption(ILContext il)
    {
        installed = false;
        var cursor = new ILCursor(il);
        // Vanilla returns before resolving an Item when the inventory has no bait.
        // A carried bag may be the only source. Join both paths at the same resolver.
        if (il.Body.Variables.Count < 2 || il.Body.Variables[1].VariableType.FullName != typeof(Item).FullName ||
            !cursor.TryGotoNext(MoveType.Before, i => i.MatchLdcI4(-1), i => i.MatchBgt(out _), i => i.MatchRet()))
        {
            Unavailable();
            return;
        }
        Instruction noBait = cursor.Next!.Next.Next;
        if (!cursor.TryGotoNext(MoveType.Before, i => i.MatchStloc(1),
                i => i.MatchLdcI4(0), i => i.MatchStloc(2)))
        {
            Unavailable();
            return;
        }
        cursor.Index++;
        Instruction roll = cursor.Next!;
        cursor.Emit(OpCodes.Ldarg_0);
        Instruction resolve = cursor.Prev!;
        cursor.Emit(OpCodes.Ldloc_1);
        cursor.EmitDelegate<Func<Player, Item?, Item?>>(Rank);
        cursor.Emit(OpCodes.Stloc_1);
        cursor.Emit(OpCodes.Ldloc_1);
        cursor.Emit(OpCodes.Brtrue, roll);
        cursor.Emit(OpCodes.Ret);

        cursor.Goto(noBait);
        cursor.Emit(OpCodes.Ldnull);
        cursor.Emit(OpCodes.Stloc_1);
        cursor.Emit(OpCodes.Br, resolve);
        installed = true;
    }

    private void Unavailable() =>
        Mod.Logger.Warn("Bait consumption hook unavailable. Using game order for both selection and consumption.");

    private Item? Rank(Player player, Item? original)
    {
        if (!installed || player.whoAmI != Main.myPlayer ||
            !player.TryGetModPlayer<AnglingPlayer>(out var angler) || !angler.Running)
            return original;

        var order = ModContent.GetInstance<AnglingConfig>().BaitOrder;
        Item? best = null, special = null;
        void Consider(Item item)
        {
            if (item == null || item.IsAir || item.bait <= 0) return;
            if (order == BaitPriority.GameOrder)
            {
                if (item == original) best = item;
                return;
            }
            if (item.type == ItemID.TruffleWorm)
            {
                special ??= item;
                return;
            }
            if (best == null || (order == BaitPriority.Highest ? item.bait > best.bait : item.bait < best.bait) ||
                (item.bait == best.bait && item == original))
                best = item;
        }

        for (int i = 54; i < 58; i++) Consider(player.inventory[i]);
        for (int i = 0; i < 50; i++) Consider(player.inventory[i]);
        foreach (var bag in CarriedBags.Contents(player))
            foreach (var item in bag) Consider(item);
        // Return a lone Truffle Worm so the caller can show its dedicated stop reason.
        return best ?? special;
    }
}
