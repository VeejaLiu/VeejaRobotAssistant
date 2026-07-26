using Terraria.ID;
using VeejaRobotAssistant.Content.NPCs;

namespace VeejaRobotAssistant.Content.Items;

public sealed class WoodlandSentinelRemote : SentinelRemote<WoodlandSentinelRobot>
{
    protected override int ValueInSilver => 60;

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient(ItemID.IronBar, 12)
            .AddIngredient(ItemID.Wire, 20)
            .AddIngredient(ItemID.Acorn, 10)
            .AddTile(TileID.Anvils)
            .Register();
    }
}
