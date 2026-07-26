using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejasGardenSentinel.Content.NPCs;

namespace VeejasGardenSentinel.Content.Items;

public sealed class WoodlandSentinelRemote : ModItem
{
    private string customName = string.Empty;
    private readonly Item[] storedInventory = Enumerable.Range(0, 40).Select(_ => new Item()).ToArray();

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
        Item.value = Item.buyPrice(silver: 60);
        Item.maxStack = 1;
    }

    public override bool? UseItem(Player player)
    {
        if (player.whoAmI != Main.myPlayer)
            return true;

        int index = NPC.NewNPC(player.GetSource_ItemUse(Item), (int)player.Center.X, (int)player.Bottom.Y,
            ModContent.NPCType<WoodlandSentinelRobot>());
        if (index >= 0 && Main.npc[index].ModNPC is WoodlandSentinelRobot robot)
        {
            robot.RestoreFromPackedItem(customName, storedInventory);
            Item.TurnToAir();
        }
        return true;
    }

    public void StoreRobot(WoodlandSentinelRobot robot)
    {
        customName = robot.CustomName;
        for (int i = 0; i < storedInventory.Length; i++)
            storedInventory[i] = robot.InventoryItems[i].Clone();
        UpdateDisplayName();
    }

    public override void SaveData(TagCompound tag)
    {
        tag["customName"] = customName;
        tag["inventory"] = storedInventory.Select(ItemIO.Save).ToList();
    }

    public override void LoadData(TagCompound tag)
    {
        customName = tag.ContainsKey("customName") ? tag.GetString("customName") : string.Empty;
        if (tag.ContainsKey("inventory"))
        {
            IList<TagCompound> savedInventory = tag.GetList<TagCompound>("inventory");
            for (int i = 0; i < storedInventory.Length && i < savedInventory.Count; i++)
                storedInventory[i] = ItemIO.Load(savedInventory[i]);
        }
        UpdateDisplayName();
    }

    public override void UpdateInventory(Player player) => UpdateDisplayName();

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        string typeName = Language.GetTextValue("Mods.VeejasGardenSentinel.Items.WoodlandSentinelRemote.TypeName");
        TooltipLine? nameLine = tooltips.FirstOrDefault(line => line.Mod == "Terraria" && line.Name == "ItemName");
        if (nameLine is not null && !string.IsNullOrWhiteSpace(customName))
            nameLine.Text = $"{typeName} - {customName}";

        int occupiedSlots = storedInventory.Count(item => !item.IsAir);
        int storedItems = storedInventory.Where(item => !item.IsAir).Sum(item => item.stack);
        tooltips.Add(new TooltipLine(Mod, "PackedInventory", Language.GetTextValue("Mods.VeejasGardenSentinel.Items.WoodlandSentinelRemote.PackedInventory", occupiedSlots, 40, storedItems)));
    }

    private void UpdateDisplayName()
    {
        if (!string.IsNullOrWhiteSpace(customName))
            Item.SetNameOverride($"{Language.GetTextValue("Mods.VeejasGardenSentinel.Items.WoodlandSentinelRemote.TypeName")} - {customName}");
    }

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
