using Terraria;
using Terraria.ID;
using Terraria.ModLoader.IO;
using Terraria.ModLoader;
using VeejasGardenSentinel.Content.NPCs;
using System.Collections.Generic;
using System.Linq;
using Terraria.Localization;

namespace VeejasGardenSentinel.Content.Items;

public sealed class GardenSentinelRemote : ModItem
{
    private string customName = string.Empty;
    private readonly Item[] storedInventory = Enumerable.Range(0, 40).Select(_ => new Item()).ToArray();
    private bool automationEnabled = true;

    // The folded item uses the same robot sprite as its deployed form, not the old wrench placeholder.
    public override string Texture => $"Terraria/Images/NPC_{NPCID.Probe}";

    public override void SetDefaults()
    {
        Item.width = 26;
        Item.height = 26;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useTime = 20;
        Item.useAnimation = 20;
        Item.UseSound = SoundID.Item4;
        Item.rare = ItemRarityID.Green;
        Item.value = Item.buyPrice(silver: 50);
        Item.maxStack = 1;
    }

    public override bool? UseItem(Player player)
    {
        if (player.whoAmI != Main.myPlayer)
            return true;

        int index = NPC.NewNPC(player.GetSource_ItemUse(Item), (int)player.Center.X, (int)player.Bottom.Y,
            ModContent.NPCType<GardenSentinelRobot>());
        if (index >= 0 && Main.npc[index].ModNPC is GardenSentinelRobot spawned)
        {
            // Every deployment establishes a new farm around the player's current position.
            spawned.RestoreFromPackedItem(customName, storedInventory, automationEnabled);
            // The folded robot becomes the deployed robot; it cannot exist in both places.
            Item.TurnToAir();
        }
        return true;
    }

    public override void UpdateInventory(Player player) => UpdateDisplayName();

    public void StoreRobot(GardenSentinelRobot robot)
    {
        customName = robot.CustomName;
        automationEnabled = robot.AutomationEnabled;
        for (int i = 0; i < storedInventory.Length; i++)
            storedInventory[i] = robot.GetInventoryItem(i).Clone();
        UpdateDisplayName();
    }

    public override void SaveData(TagCompound tag)
    {
        tag["customName"] = customName;
        tag["automationEnabled"] = automationEnabled;
        tag["inventory"] = storedInventory.Select(ItemIO.Save).ToList();
    }

    public override void LoadData(TagCompound tag)
    {
        customName = tag.ContainsKey("customName") ? tag.GetString("customName") : string.Empty;
        automationEnabled = !tag.ContainsKey("automationEnabled") || tag.GetBool("automationEnabled");
        if (!tag.ContainsKey("inventory"))
            return;
        IList<TagCompound> savedInventory = tag.GetList<TagCompound>("inventory");
        for (int i = 0; i < storedInventory.Length && i < savedInventory.Count; i++)
            storedInventory[i] = ItemIO.Load(savedInventory[i]);
        UpdateDisplayName();
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        string typeName = Language.GetTextValue("Mods.VeejasGardenSentinel.Items.GardenSentinelRemote.TypeName");
        string displayName = string.IsNullOrWhiteSpace(customName)
            ? typeName
            : $"{typeName} - {customName}";
        TooltipLine? nameLine = tooltips.FirstOrDefault(line => line.Mod == "Terraria" && line.Name == "ItemName");
        if (nameLine is not null)
            nameLine.Text = displayName;

        int occupiedSlots = storedInventory.Count(item => !item.IsAir);
        int storedItems = storedInventory.Where(item => !item.IsAir).Sum(item => item.stack);
        string state = Language.GetTextValue(automationEnabled
            ? "Mods.VeejasGardenSentinel.Items.GardenSentinelRemote.StateWorking"
            : "Mods.VeejasGardenSentinel.Items.GardenSentinelRemote.StatePaused");
        tooltips.Add(new TooltipLine(Mod, "PackedState", Language.GetTextValue("Mods.VeejasGardenSentinel.Items.GardenSentinelRemote.PackedState", state)));
        tooltips.Add(new TooltipLine(Mod, "PackedInventory", Language.GetTextValue("Mods.VeejasGardenSentinel.Items.GardenSentinelRemote.PackedInventory", occupiedSlots, 40, storedItems)));
    }

    private void UpdateDisplayName()
    {
        if (!string.IsNullOrWhiteSpace(customName))
            Item.SetNameOverride($"{Language.GetTextValue("Mods.VeejasGardenSentinel.Items.GardenSentinelRemote.TypeName")} - {customName}");
    }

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
