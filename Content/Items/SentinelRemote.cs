using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Content.NPCs;

namespace VeejaRobotAssistant.Content.Items;

// Shared folded-robot item: deploys TRobot at the player's position and preserves the robot's
// name, automation state, and inventory when it is recalled into folded form.
// Localization keys resolve from the concrete class name (Items.<ClassName>.<Key>).
public abstract class SentinelRemote<TRobot> : ModItem where TRobot : ModNPC, IStorageRobot
{
    private string customName = string.Empty;
    private const int StorageSlots = 20;
    private Item[] storedInventory = Enumerable.Range(0, StorageSlots).Select(_ => new Item()).ToArray();
    private List<Item> overflowInventory = [];
    private bool automationEnabled = true;

    // The folded item uses the same robot sprite as its deployed form, not the old wrench placeholder.
    public override string Texture => $"Terraria/Images/NPC_{NPCID.Probe}";

    protected abstract int ValueInSilver { get; }

    private string TypeName => Language.GetTextValue(LocKey("TypeName"));
    private string LocKey(string suffix) => $"Mods.VeejaRobotAssistant.Items.{GetType().Name}.{suffix}";

    public override void SetDefaults()
    {
        Item.width = 26;
        Item.height = 26;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useTime = 20;
        Item.useAnimation = 20;
        Item.UseSound = SoundID.Item4;
        Item.rare = ItemRarityID.Green;
        Item.value = Item.buyPrice(silver: ValueInSilver);
        Item.maxStack = 1;
    }

    public override bool? UseItem(Player player)
    {
        if (player.whoAmI != Main.myPlayer)
            return true;

        int index = NPC.NewNPC(player.GetSource_ItemUse(Item), (int)player.Center.X, (int)player.Bottom.Y,
            ModContent.NPCType<TRobot>());
        if (index >= 0 && Main.npc[index].ModNPC is TRobot spawned)
        {
            // Every deployment establishes a new work area around the player's current position.
            spawned.RestoreFromPackedItem(customName, storedInventory, automationEnabled, overflowInventory.ToArray());
            // The folded robot becomes the deployed robot; it cannot exist in both places.
            Item.TurnToAir();
        }
        return true;
    }

    public override void UpdateInventory(Player player) => UpdateDisplayName();

    // Item instances are cloned by recipes, stack operations, Journey duplication, and other
    // vanilla workflows. The packed inventories must be deep-copied so one folded robot cannot
    // mutate another folded robot's stored items.
    public override ModItem Clone(Item newEntity)
    {
        SentinelRemote<TRobot> clone = (SentinelRemote<TRobot>)base.Clone(newEntity);
        clone.customName = customName;
        clone.automationEnabled = automationEnabled;
        clone.storedInventory = storedInventory.Select(item => item.Clone()).ToArray();
        clone.overflowInventory = overflowInventory.Select(item => item.Clone()).ToList();
        return clone;
    }

    public void StoreRobot(TRobot robot)
    {
        customName = robot.CustomName;
        automationEnabled = robot.AutomationEnabled;
        for (int i = 0; i < storedInventory.Length; i++)
            storedInventory[i] = robot.InventoryItems[i].Clone();
        UpdateDisplayName();
    }

    public override void SaveData(TagCompound tag)
    {
        tag["customName"] = customName;
        tag["automationEnabled"] = automationEnabled;
        tag["inventory"] = storedInventory.Select(ItemIO.Save).ToList();
        if (overflowInventory.Count > 0)
            tag["overflowInventory"] = overflowInventory.Select(ItemIO.Save).ToList();
    }

    public override void LoadData(TagCompound tag)
    {
        customName = tag.ContainsKey("customName") ? tag.GetString("customName") : string.Empty;
        automationEnabled = !tag.ContainsKey("automationEnabled") || tag.GetBool("automationEnabled");
        if (tag.ContainsKey("inventory"))
        {
            IList<TagCompound> savedInventory = tag.GetList<TagCompound>("inventory");
            for (int i = 0; i < storedInventory.Length && i < savedInventory.Count; i++)
                storedInventory[i] = ItemIO.Load(savedInventory[i]);
            for (int i = storedInventory.Length; i < savedInventory.Count; i++)
                overflowInventory.Add(ItemIO.Load(savedInventory[i]));
        }
        if (tag.ContainsKey("overflowInventory"))
            overflowInventory.AddRange(tag.GetList<TagCompound>("overflowInventory").Select(ItemIO.Load));
        UpdateDisplayName();
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        string typeName = TypeName;
        string displayName = string.IsNullOrWhiteSpace(customName)
            ? typeName
            : $"{typeName} - {customName}";
        TooltipLine? nameLine = tooltips.FirstOrDefault(line => line.Mod == "Terraria" && line.Name == "ItemName");
        if (nameLine is not null)
            nameLine.Text = displayName;

        int occupiedSlots = storedInventory.Count(item => !item.IsAir);
        int storedItems = storedInventory.Where(item => !item.IsAir).Sum(item => item.stack);
        string state = Language.GetTextValue(LocKey(automationEnabled ? "StateWorking" : "StatePaused"));
        tooltips.Add(new TooltipLine(Mod, "PackedState", Language.GetTextValue(LocKey("PackedState"), state)));
        tooltips.Add(new TooltipLine(Mod, "PackedInventory", Language.GetTextValue(LocKey("PackedInventory"), occupiedSlots, StorageSlots, storedItems)));
    }

    private void UpdateDisplayName()
    {
        if (!string.IsNullOrWhiteSpace(customName))
            Item.SetNameOverride($"{TypeName} - {customName}");
    }
}
