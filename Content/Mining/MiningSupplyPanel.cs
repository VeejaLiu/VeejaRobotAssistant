using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.UI;
using VeejaRobotAssistant.Common.UI;
using static VeejaRobotAssistant.Content.Mining.MiningStation;

namespace VeejaRobotAssistant.Content.Mining;

internal sealed class MiningSupplyPanel : MineSection
{
    private static readonly string[] Labels = ["SupplyTorches", "SupplyRopes", "SupplyStone", "SupplyWood", "SupplyKeys"];
    private const int Pitch = 44;
    private string message = string.Empty;
    private ulong messageUntil;
    internal MiningSupplyPanel() : base(0, 0, 576, 318, "SupplyTitle", "SupplyPriority")
    {
        Append(new MineLabel(106, 6, 248, () => Text("SupplyTransfer"), "SupplyPriority"));
        var import = new RobotButton(() => Text("ImportSupplies"), () =>
        {
            int count = Current.ImportSupplies();
            Notify(Text(count > 0 ? "SuppliesMoved" : "NoSuppliesMoved", count));
            if (count > 0) SoundEngine.PlaySound(SoundID.Grab);
        });
        import.Left.Set(360, 0);
        import.Top.Set(3, 0);
        import.Width.Set(208, 0);
        import.Height.Set(28, 0);
        Append(import);

        const int size = Pitch - 3;
        for (int row = 0; row < Labels.Length; row++)
        {
            int index = row, y = 40 + row * Pitch;
            Append(new MineLabel(6, y + (size - 22) / 2, 116, () =>
            {
                int count = Current.Supplies[index].Sum(i => i.IsAir ? 0 : i.stack);
                return $"{Text(Labels[index])}  {count}";
            }, Labels[index] + "Hint"));
            for (int col = 0; col < SupplyColumns; col++)
            {
                var slot = new SupplySlot(this, row, col);
                slot.Left.Set(128 + 55 * col + (55 - size) / 2, 0);
                slot.Top.Set(y, 0);
                slot.Width.Set(size, 0);
                slot.Height.Set(size, 0);
                Append(slot);
            }
        }
        Append(new MineLabel(8, 264, 560, Current.StockSummary, "SupplyPriority"));
        Append(new MineLabel(8, 290, 560, () =>
            Main.GameUpdateCount < messageUntil ? message : Current.StorageSummary()));
    }

    private void Notify(string text)
    {
        message = text;
        messageUntil = Main.GameUpdateCount + 180;
    }

    internal void Deposit(Item item)
    {
        if (item.IsAir || item.favorited) return;
        if (SupplyRow(item) < 0) { Notify(Text("SupplyRejected")); return; }
        int moved = Current.DepositSupply(item);
        if (moved > 0) SoundEngine.PlaySound(SoundID.Grab);
        if (!item.IsAir) Notify(Text("SupplyFull"));
    }

    private sealed class SupplySlot(MiningSupplyPanel panel, int row, int col) : UIElement
    {
        protected override void DrawSelf(SpriteBatch batch)
        {
            ref Item item = ref Current.Supplies[row][col];
            float scale = Main.inventoryScale;
            try
            {
                Main.inventoryScale = GetDimensions().Width / 52f;
                if (IsMouseHovering && Current.Connected && Main.netMode == NetmodeID.SinglePlayer)
                {
                    if (!Main.mouseItem.IsAir && SupplyRow(Main.mouseItem) != row)
                    {
                        if (Main.mouseLeft && Main.mouseLeftRelease)
                            panel.Notify(Text("SupplyRowOnly", Text(Labels[row])));
                    }
                    else if (ItemSlot.ShiftInUse && Main.mouseItem.IsAir)
                    {
                        if (Main.mouseLeft && Main.mouseLeftRelease && !item.IsAir)
                        {
                            item = Main.LocalPlayer.GetItem(Main.myPlayer, item.Clone(),
                                GetItemSettings.InventoryEntityToPlayerInventorySettings);
                            Main.mouseLeftRelease = false;
                            SoundEngine.PlaySound(SoundID.Grab);
                        }
                        ItemSlot.MouseHover(ref item, ItemSlot.Context.BankItem);
                    }
                    else ItemSlot.Handle(ref item, ItemSlot.Context.BankItem);
                }
                ItemSlot.Draw(batch, ref item, ItemSlot.Context.BankItem, GetDimensions().Position());
            }
            finally { Main.inventoryScale = scale; }
        }
    }
}
