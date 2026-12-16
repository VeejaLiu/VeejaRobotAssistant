using Terraria.ID;
using VeejaRobotAssistant.Content.Robots.Shared;

namespace VeejaRobotAssistant.Content.Robots.Woodland;

public sealed class WoodlandSentinelRemote : SentinelRemote<WoodlandSentinelRobot>
{
    protected override int ValueInSilver => 60;

    public override void AddRecipes()
    {
        foreach (int axe in new[] { ItemID.CopperAxe, ItemID.TinAxe })
            CreateRecipe().Specialize().AddIngredient(axe).AddIngredient(ItemID.Acorn, 10).Register();
    }
}
