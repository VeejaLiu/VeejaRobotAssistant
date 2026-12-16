using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace VeejaRobotAssistant.Content.Robots.Mining;

public sealed partial class MiningStation
{
    // Ore is the shared vanilla/mod registry. Placed Luminite, sturdy fossils and
    // natural gem blocks are not all included. Spelunker glow also marks furniture.
    private static bool IsOre(int type) => TileID.Sets.Ore[type] || type is
        TileID.LunarOre or TileID.FossilOre or TileID.Amethyst or TileID.Topaz or
        TileID.Sapphire or TileID.Emerald or TileID.Ruby or TileID.Diamond or TileID.AmberStoneBlock;

    private static int DrillPower(int level) => level switch { 1 => 45, 2 => 65, 3 => 110, _ => 225 };

    private static int OrePower(int type) => type switch
    {
        TileID.Demonite or TileID.Crimtane or TileID.Meteorite => 50,
        TileID.Hellstone => 65,
        TileID.Cobalt or TileID.Palladium => 100,
        TileID.Mythril or TileID.Orichalcum => 110,
        TileID.Adamantite or TileID.Titanium => 150,
        TileID.Chlorophyte => 200,
        TileID.LunarOre => 225,
        _ when type >= TileID.Count => TileLoader.GetTile(type)?.MinPick ?? int.MaxValue,
        _ => 0
    };

    private bool DrillAllows(int type) => !IsOre(type) || DrillPower(drive) >= OrePower(type);

    private static string DrillProblem(int power)
    {
        if (power <= DrillPower(2)) return "NeedDrillII";
        if (power <= DrillPower(3)) return "NeedDrillIII";
        return power <= DrillPower(4) ? "NeedDrillIV" : "BeyondDrillLimit";
    }

    private void LogOreSkip(Miner m, Point p, int type, string reason, bool onRoute)
    {
        // Overlapping scans of a single face can see the same ore many times.
        if (!Logging || (!onRoute && !m.LoggedOreSkips.Add(p))) return;
        string name = type < TileID.Count ? TileID.Search.GetName(type) :
            TileLoader.GetTile(type)?.FullName ?? "unknown";
        Trace(m, $"ore-skip reason={reason} tile={p} ore={name} id={type} drive={drive} " +
            $"power={DrillPower(drive)} required={OrePower(type)} onRoute={onRoute}");
    }
}
