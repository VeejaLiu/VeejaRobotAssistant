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

    private bool DrillAllows(Point p, int type) => HasPickaxe && (!IsOre(type) || PickDamage(p) > 0);

    // Only resolve the threshold for a blocked route or diagnostic. Native pick checks
    // can depend on depth as well as tile type (e.g. shallow Demonite).
    private int OrePower(Point p)
    {
        int low = 1, high = 225;
        if (PickDamage(p, high) <= 0)
        {
            int type = Main.tile[p.X, p.Y].TileType;
            return type >= TileID.Count ? System.Math.Max(226, TileLoader.GetTile(type)?.MinPick ?? 226) : 226;
        }
        while (low < high)
        {
            int mid = (low + high) / 2;
            if (PickDamage(p, mid) > 0) high = mid;
            else low = mid + 1;
        }
        return low;
    }

    private void LogOreSkip(Miner m, Point p, int type, string reason, bool onRoute)
    {
        // Overlapping scans of a single face can see the same ore many times.
        if (!Logging || (!onRoute && !m.LoggedOreSkips.Add(p))) return;
        string name = type < TileID.Count ? TileID.Search.GetName(type) :
            TileLoader.GetTile(type)?.FullName ?? "unknown";
        Trace(m, $"ore-skip reason={reason} tile={p} ore={name} id={type} " +
            $"power={PickPower} required={OrePower(p)} onRoute={onRoute}");
    }
}
