using Terraria.ID;
using VeejaRobotAssistant.Content.Robots.Shared;

namespace VeejaRobotAssistant.Content.Robots.Woodland;

public sealed class WoodlandSentinelRemote : SentinelRemote<WoodlandSentinelRobot>
{
    protected override int ValueInSilver => 60;

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddRecipeGroup(RecipeGroupID.IronBar, 12)
            .AddRecipeGroup(RecipeGroupID.Wood, 20)
            .AddIngredient(ItemID.Acorn, 10)
            .AddTile(TileID.Anvils)
            .Register();
    }
}
