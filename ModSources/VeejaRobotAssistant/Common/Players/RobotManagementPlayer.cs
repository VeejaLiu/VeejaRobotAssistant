using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using VeejaRobotAssistant.Common.UI;
using VeejaRobotAssistant.Content.Robots.Combat;
using VeejaRobotAssistant.Content.Robots.Mining;

namespace VeejaRobotAssistant.Common.Players;

// Uses the same ModPlayer hook Magic Storage uses for Shift-depositing vanilla inventory slots.
public sealed class RobotManagementPlayer : ModPlayer
{
    public override bool ShiftClickSlot(Item[] inventory, int context, int slot)
    {
        if (context is not (ItemSlot.Context.InventoryItem or ItemSlot.Context.InventoryCoin or ItemSlot.Context.InventoryAmmo))
            return false;

        ref Item item = ref inventory[slot];
        if (Main.netMode == NetmodeID.SinglePlayer && ModContent.GetInstance<MiningUI>().HandleShiftDeposit(item))
            return true;
        if (Main.netMode == NetmodeID.SinglePlayer && ModContent.GetInstance<CombatManagementSystem>().HandleShiftDeposit(ref item))
            return true;
        if (!RobotManagementSystem.IsWarehouseOpen() || item.IsAir || item.favorited)
            return false;

        // A full robot inventory must not turn a deposit into vanilla quick trash.
        if (ModContent.GetInstance<RobotManagementSystem>().TryDeposit(ref item))
            SoundEngine.PlaySound(SoundID.Grab);
        return true;
    }
}
