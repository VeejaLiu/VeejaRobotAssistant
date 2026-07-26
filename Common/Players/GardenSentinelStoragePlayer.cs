using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using VeejasGardenSentinel.Common.UI;

namespace VeejasGardenSentinel.Common.Players;

// Uses the same ModPlayer hook Magic Storage uses for Shift-depositing vanilla inventory slots.
public sealed class GardenSentinelStoragePlayer : ModPlayer
{
    public override bool ShiftClickSlot(Item[] inventory, int context, int slot)
    {
        if (context is not (ItemSlot.Context.InventoryItem or ItemSlot.Context.InventoryCoin or ItemSlot.Context.InventoryAmmo)
            || !GardenSentinelStorageSystem.IsOpen())
            return false;

        ref Item item = ref inventory[slot];
        if (item.IsAir || item.favorited)
            return false;

        if (!ModContent.GetInstance<GardenSentinelStorageSystem>().TryDeposit(ref item))
            return false;

        SoundEngine.PlaySound(SoundID.Grab);
        return true;
    }
}
