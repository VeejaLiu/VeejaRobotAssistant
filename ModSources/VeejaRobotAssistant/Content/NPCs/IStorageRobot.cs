using Terraria;
using Terraria.ID;
using Terraria.DataStructures;

namespace VeejaRobotAssistant.Content.NPCs;

// Common surface for the shared robot storage window and the folded remote items.
public interface IStorageRobot
{
    string DeploymentId { get; }
    string CustomDisplayName { get; }
    string CustomName { get; }
    Item[] InventoryItems { get; }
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

internal static class RobotMovement
{
    internal const int MaxLevel = 4;
    internal static int Clamp(int level) => System.Math.Clamp(level, 1, MaxLevel);
    internal static int Percent(int level) => 100 + (Clamp(level) - 1) * 50;
    internal static int Cost(int level) => level == 1 ? 8 : 10;

    internal static bool Accepts(Item item, int level) =>
        !item.IsAir && !item.favorited && (level switch
        {
            1 => item.type is ItemID.IronBar or ItemID.LeadBar,
            2 => item.type is ItemID.GoldBar or ItemID.PlatinumBar,
            3 => item.type == ItemID.HellstoneBar,
            _ => false
        });

    internal static int Available(Player player, int level)
    {
        int count = 0;
        for (int slot = 0; slot < 50; slot++)
            if (Accepts(player.inventory[slot], level))
                count += player.inventory[slot].stack;
        return count;
    }
}

internal static class RobotRepair
{
    public const int Duration = 60 * 60;
    public const int BarCredit = Duration / 4;

    public static int RebuildLife(int remaining, int maximum) =>
        System.Math.Max(1, maximum * (Duration - remaining) / Duration);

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
