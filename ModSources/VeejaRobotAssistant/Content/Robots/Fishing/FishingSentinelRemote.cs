using Terraria;
using Terraria.ID;
using VeejaRobotAssistant.Content.Robots.Shared;

namespace VeejaRobotAssistant.Content.Robots.Fishing;

public sealed class FishingSentinelRemote : SentinelRemote<FishingSentinelRobot>
{
    protected override int ValueInSilver => 50;

    public override void AddRecipes() => CreateRecipe()
        .AddRecipeGroup(RecipeGroupID.IronBar, 12)
        .AddRecipeGroup(RecipeGroupID.Wood, 20)
        .AddIngredient(ItemID.Wire, 5)
        .AddTile(TileID.Anvils).Register();
}
