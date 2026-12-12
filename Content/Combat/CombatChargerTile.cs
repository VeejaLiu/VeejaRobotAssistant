using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace VeejaRobotAssistant.Content.Combat;

public sealed class CombatChargerTile : ModTile
{
    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileLavaDeath[Type] = true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
        TileObjectData.addTile(Type);
        DustType = DustID.Electric;
        AddMapEntry(new Color(63, 163, 160), ModContent.GetInstance<CombatCharger>().DisplayName);
        RegisterItemDrop(ModContent.ItemType<CombatCharger>());
    }
}
