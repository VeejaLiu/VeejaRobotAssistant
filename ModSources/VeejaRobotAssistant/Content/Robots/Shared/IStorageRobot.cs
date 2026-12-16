using Terraria;
using Terraria.ID;
using Terraria.DataStructures;

namespace VeejaRobotAssistant.Content.Robots.Shared;

// Common surface for the shared robot storage window and the folded remote items.
public interface IStorageRobot : IRobotStatus
{
    string CenterKey { get; }
    string DeploymentId { get; }
    string CustomDisplayName { get; }
    string CustomName { get; }
    Item[] InventoryItems { get; }
    Terraria.Localization.NetworkText ActivityMessage();
    string ActivitySummary { get; }
    string SupplySummary { get; }
    int PendingJobs { get; }
    bool AutomationEnabled { get; }
    bool ShowWorkArea { get; }
    int WorkAreaRadius { get; }
    int WorkAreaHeight { get; }
    Point16 WorkCenter { get; }
    Point16? ActiveJobPosition { get; }
    NPC NPC { get; }
    bool Recovering { get; }
    int RebuildTicks { get; }
    System.Collections.Generic.IReadOnlyList<Item> OverflowItems { get; }
    void PackUp(IEntitySource source);
    bool SupportsMovementUpgrade { get; }
    int CargoLevel { get; }
    bool UpgradeCargo(Player player, int expectedLevel);
    int MovementLevel { get; }
    void UpgradeMovement(Player player, int expectedLevel);
    void Repair(Player player);
    void Rename(string name);
    void RestoreFromPackedItem(string name, Item[] packedInventory, bool packedEnabled = true, Item[]? packedOverflow = null, int rebuildTicks = 0, int movementLevel = 1);
    void ToggleWorkArea();
    void EnableWorkAreaOverlay();
    void HideWorkArea();
    void MoveWorkArea(int horizontalTiles, int verticalTiles);
    void AdjustWorkAreaSize(int horizontalTiles, int verticalTiles);
}
