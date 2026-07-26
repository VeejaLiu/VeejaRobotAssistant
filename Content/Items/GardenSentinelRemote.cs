using Terraria.ID;
using VeejaRobotAssistant.Content.NPCs;

namespace VeejaRobotAssistant.Content.Items;

public sealed class GardenSentinelRemote : SentinelRemote<GardenSentinelRobot>
{
    protected override int ValueInSilver => 50;

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient(ItemID.IronBar, 12)
            .AddIngredient(ItemID.Wire, 20)
            .AddIngredient(ItemID.DaybloomSeeds, 3)
            .AddTile(TileID.Anvils)
            .Register();
    }
}
