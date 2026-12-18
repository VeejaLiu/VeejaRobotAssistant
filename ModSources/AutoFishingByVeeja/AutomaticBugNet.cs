using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace AutoFishingByVeeja;

public sealed class AutomaticBugNet : ModItem
{
    private const string Gems = "AutoFishingByVeeja:AnyGem";

    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 1;
        ItemID.Sets.CatchingTool[Type] = true;
    }

    public override void SetDefaults()
    {
        Item.width = 32;
        Item.height = 32;
        Item.value = Item.sellPrice(silver: 10);
        Item.rare = ItemRarityID.LightPurple;
        Item.maxStack = 1;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.BugNet)
        .AddRecipeGroup(Gems)
        .Register();

    internal static void RegisterGems() => RecipeGroup.RegisterGroup(Gems, new RecipeGroup(
        () => Language.GetTextValue("Mods.AutoFishingByVeeja.AnyGem"),
        ItemID.Amethyst, ItemID.Topaz, ItemID.Sapphire, ItemID.Emerald,
        ItemID.Ruby, ItemID.Diamond, ItemID.Amber));
}

public sealed class NetRecipes : ModSystem
{
    public override void AddRecipeGroups() => AutomaticBugNet.RegisterGems();
}
