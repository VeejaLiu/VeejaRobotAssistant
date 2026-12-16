using Terraria.ID;
using VeejaRobotAssistant.Content.Robots.Shared;

namespace VeejaRobotAssistant.Content.Robots.Garden;

public sealed class GardenSentinelRemote : SentinelRemote<GardenSentinelRobot>
{
    protected override int ValueInSilver => 50;

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddRecipeGroup(RecipeGroupID.IronBar, 12)
            .AddRecipeGroup(RecipeGroupID.Wood, 20)
            .AddIngredient(ItemID.DaybloomSeeds, 3)
            .AddTile(TileID.Anvils)
            .Register();
    }
}
