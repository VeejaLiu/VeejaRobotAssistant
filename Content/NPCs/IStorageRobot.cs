using Terraria;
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
    void Rename(string name);
    void RestoreFromPackedItem(string name, Item[] packedInventory, bool packedEnabled = true, Item[]? packedOverflow = null);
    void ToggleWorkArea();
    void EnableWorkAreaOverlay();
    void HideWorkArea();
    void MoveWorkArea(int horizontalTiles, int verticalTiles);
    void AdjustWorkAreaSize(int horizontalTiles, int verticalTiles);
}
