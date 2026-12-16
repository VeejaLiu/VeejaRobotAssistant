using System.Collections.Generic;
using System.IO;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Common;
using Terraria.ID;
using VeejaRobotAssistant.Content.Robots.Shared;

namespace VeejaRobotAssistant.Content.Robots.Garden;

public sealed class GardenSentinelRemote : SentinelRemote<GardenSentinelRobot>
{
    protected override int ValueInSilver => 50;

    public override void AddRecipes() => CreateRecipe().Specialize()
        .AddIngredient(ItemID.DaybloomSeeds, 3).AddIngredient(ItemID.ClayPot, 3).Register();

    private bool replantInPlace;
    protected override void RestoreSpecialty(GardenSentinelRobot robot) => robot.SetReplantInPlace(replantInPlace);
    protected override void PackSpecialty(GardenSentinelRobot robot) => replantInPlace = robot.ReplantInPlace;
    protected override void SaveSpecialty(TagCompound tag) => tag["replantInPlace"] = replantInPlace;
    protected override void LoadSpecialty(TagCompound tag) => replantInPlace = tag.GetBool("replantInPlace");
    protected override void SendSpecialty(BinaryWriter writer) => writer.Write(replantInPlace);
    protected override void ReceiveSpecialty(BinaryReader reader) => replantInPlace = reader.ReadBoolean();
    protected override void SpecialtyTooltip(List<TooltipLine> lines) =>
        lines.Add(new TooltipLine(Mod, "Planting", RobotTooltip.Text(replantInPlace ? "PlantOriginal" : "PlantBalanced")));
}
