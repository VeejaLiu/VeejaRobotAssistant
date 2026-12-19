using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace SuckUpAngler;

public sealed class AnglerToken : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 28;
        Item.height = 28;
        Item.maxStack = Item.CommonMaxStack;
        Item.rare = ItemRarityID.Blue;
        Item.value = 0;
    }
}

public sealed class AnglerRewards : ModPlayer
{
    // Vanilla delivers this list to the player turning in the fish, including overflow.
    public override void AnglerQuestReward(float rareMultiplier, List<Item> rewardItems)
    {
        rewardItems.Add(new Item(ModContent.ItemType<AnglerToken>(), 1));
    }
}
