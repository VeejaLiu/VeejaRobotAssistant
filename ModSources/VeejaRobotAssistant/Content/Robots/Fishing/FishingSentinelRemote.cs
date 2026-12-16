using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria.DataStructures;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Common;
using Terraria;
using Terraria.ID;
using VeejaRobotAssistant.Content.Robots.Shared;

namespace VeejaRobotAssistant.Content.Robots.Fishing;

public sealed class FishingSentinelRemote : SentinelRemote<FishingSentinelRobot>
{
    protected override int ValueInSilver => 50;

    public override void AddRecipes() => CreateRecipe().Specialize()
        .AddIngredient(ItemID.WoodFishingPole).AddIngredient(ItemID.Worm, 3).Register();

    private FishingTackle tackle = new();
    protected override bool ShowMovement => false;

    public override void OnCreated(ItemCreationContext context)
    {
        if (context is not RecipeItemCreationContext craft) return;
        foreach (Item item in craft.ConsumedItems)
            if (item.type is ItemID.WoodFishingPole or ItemID.Worm)
                tackle.Deposit(item.Clone());
    }

    public override ModItem Clone(Item newEntity)
    {
        var clone = (FishingSentinelRemote)base.Clone(newEntity);
        clone.tackle = tackle.Copy();
        return clone;
    }

    protected override void RestoreSpecialty(FishingSentinelRobot robot) => robot.Tackle = tackle.Copy();
    protected override void PackSpecialty(FishingSentinelRobot robot) => tackle = robot.Tackle.Copy();
    protected override void SaveSpecialty(TagCompound tag) => tackle.Save(tag);
    protected override void LoadSpecialty(TagCompound tag) => tackle = FishingTackle.Load(tag, StoredInventory);
    protected override void SendSpecialty(BinaryWriter writer)
    {
        foreach (Item item in tackle.Slots) ItemIO.Send(item, writer, true, true);
    }
    protected override void ReceiveSpecialty(BinaryReader reader)
    {
        tackle = new FishingTackle();
        for (int i = 0; i < tackle.Slots.Length; i++)
            tackle.Slots[i] = ItemIO.Receive(reader, true, true);
    }
    protected override void SpecialtyTooltip(List<TooltipLine> lines)
    {
        Item? bait = tackle.Bait;
        lines.Add(new TooltipLine(Mod, "Tackle", Language.GetTextValue("Mods.VeejaRobotAssistant.Fishing.Tackle",
            tackle.Rod?.Name ?? "—", bait?.Name ?? "—", bait?.stack ?? 0)));
        RobotTooltip.AddItems(Mod, lines, "ReserveBait", tackle.Slots.SkipWhile(i => i != bait).Skip(1), equipment: true);
    }
}
