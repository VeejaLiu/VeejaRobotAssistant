using Terraria;

namespace VeejasGardenSentinel.Content.NPCs;

// Common surface for the shared robot storage window.
public interface IStorageRobot
{
    string CustomDisplayName { get; }
    string CustomName { get; }
    Item[] InventoryItems { get; }
    void Rename(string name);
}
