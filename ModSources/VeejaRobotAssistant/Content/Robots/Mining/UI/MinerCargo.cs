using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.UI;
using VeejaRobotAssistant.Common.UI;
using VeejaRobotAssistant.Content.Robots.Shared;
using static VeejaRobotAssistant.Content.Robots.Mining.MiningStation;

namespace VeejaRobotAssistant.Content.Robots.Mining;

internal sealed partial class MinePanel
{
    private readonly Miner? cargoOwner = selected;
    private const int SlotsPerView = RobotCargo.PageSize * 2;
    private int cargoPage;
    internal static int CargoPages(int slots) => Math.Max(1, (slots + SlotsPerView - 1) / SlotsPerView);
    private int PageCount => CargoPages(cargoOwner?.Cargo.Length ?? 0);

    internal static ReadOnlySpan<Item> VisibleCargo(Miner unit, int page)
    {
        Item[] items = unit.Cargo;
        int first = Math.Clamp(page, 0, CargoPages(items.Length) - 1) * SlotsPerView;
        return items.AsSpan(first, Math.Min(SlotsPerView, items.Length - first));
    }

    private string CargoStatus()
    {
        int index = cargoOwner == null ? -1 : mine.Fleet.IndexOf(cargoOwner);
        return index < 0 ? string.Empty : Status(index);
    }

    private void ShowCargo()
    {
        Button(content, 432, 0, 38, () => "<", () => cargoPage = (cargoPage + PageCount - 1) % PageCount);
        content.Append(new MineLabel(470, 4, 60, () => $"{cargoPage + 1}/{PageCount}"));
        Button(content, 530, 0, 38, () => ">", () => cargoPage = (cargoPage + 1) % PageCount);
        content.Append(new MineLabel(8, 40, 560, CargoStatus));
        var grid = new CargoGrid(this);
        grid.Left.Set(10, 0);
        grid.Top.Set(76, 0);
        grid.Width.Set(556, 0);
        grid.Height.Set(220, 0);
        content.Append(grid);
    }

    private sealed class CargoGrid(MinePanel panel) : UIElement
    {
        protected override void DrawSelf(SpriteBatch batch)
        {
            if (panel.cargoOwner is not Miner unit || !panel.mine.Fleet.Contains(unit)) return;
            // Read the live array each frame. Unloading and upgrades can replace slots.
            var items = VisibleCargo(unit, panel.cargoPage);
            Vector2 origin = GetDimensions().Position();
            float scale = Main.inventoryScale;
            try
            {
                Main.inventoryScale = 1f;
                for (int i = 0; i < items.Length; i++)
                {
                    Vector2 pos = origin + new Vector2(i % 10 * 56, i / 10 * 56);
                    Item shown = items[i];
                    Vector2 mouse = Main.MouseScreen - pos;
                    if (!shown.IsAir && mouse.X is >= 0 and < 52 && mouse.Y is >= 0 and < 52)
                        ItemSlot.MouseHover(ref shown, ItemSlot.Context.BankItem);
                    ItemSlot.Draw(batch, ref shown, ItemSlot.Context.BankItem, pos);
                }
            }
            finally { Main.inventoryScale = scale; }
        }
    }
}
