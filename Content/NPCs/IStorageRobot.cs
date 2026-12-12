using Terraria;
using Terraria.ID;
using Terraria.DataStructures;

namespace VeejaRobotAssistant.Content.NPCs;

// Common surface for the shared robot storage window and the folded remote items.
public interface IStorageRobot
{
    string CustomDisplayName { get; }
    string CustomName { get; }
    Item[] InventoryItems { get; }
    bool AutomationEnabled { get; }
    bool ShowWorkArea { get; }
    int WorkAreaRadius { get; }
    int WorkAreaHeight { get; }
    Point16 WorkCenter { get; }
    Point16? ActiveJobPosition { get; }
    NPC NPC { get; }
    bool Recovering { get; }
    System.Collections.Generic.IReadOnlyList<Item> OverflowItems { get; }
    void Repair(Player player);
    void Rename(string name);
    void RestoreFromPackedItem(string name, Item[] packedInventory, bool packedEnabled = true, Item[]? packedOverflow = null);
    void ToggleWorkArea();
    void EnableWorkAreaOverlay();
    void HideWorkArea();
    void MoveWorkArea(int horizontalTiles, int verticalTiles);
    void AdjustWorkAreaSize(int horizontalTiles, int verticalTiles);
}

internal static class RobotRepair
{
    public static int FindBar(Player player)
    {
        for (int slot = 0; slot < 50; slot++)
        {
            Item bar = player.inventory[slot];
            if (!bar.IsAir && !bar.favorited && bar.type is ItemID.IronBar or ItemID.LeadBar)
                return slot;
        }
        return -1;
    }
}
