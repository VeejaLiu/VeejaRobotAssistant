using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace VeejaRobotAssistant.Content.Robots.Shared;

public sealed class BlankRobot : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 40;
        Item.height = 36;
        Item.maxStack = Item.CommonMaxStack;
        Item.rare = ItemRarityID.Blue;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddRecipeGroup(RecipeGroupID.IronBar, 10)
        .AddRecipeGroup(RobotRecipes.BasicMetal, 10)
        .AddRecipeGroup(RecipeGroupID.Wood, 10)
        .AddIngredient(ItemID.FallenStar)
        .AddTile(TileID.Anvils).Register();
}

internal static class RobotRecipes
{
    internal const string BasicMetal = "VeejaRobotAssistant:BasicMetal";

    // A deployed and recalled item may contain cargo. Never decraft it into a new chassis.
    internal static Recipe Specialize(this Recipe recipe) =>
        recipe.AddIngredient<BlankRobot>().AddTile(TileID.Anvils).DisableDecraft();
}

public sealed class RobotRecipeGroups : ModSystem
{
    public override void AddRecipeGroups() =>
        RecipeGroup.RegisterGroup(RobotRecipes.BasicMetal,
            new RecipeGroup(() => Terraria.Localization.Language.GetTextValue("Mods.VeejaRobotAssistant.Combat.BasicMetal"),
                ItemID.CopperBar, ItemID.TinBar));
}
