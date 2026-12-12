using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Content.NPCs;

namespace VeejaRobotAssistant.Content.Items;

internal interface IRobotRemote
{
    void Deploy(Player player);
}

// Shared folded-robot item: deploys TRobot at the player's position and preserves the robot's
// name, automation state, and inventory when it is recalled into folded form.
// Localization keys resolve from the concrete class name (Items.<ClassName>.<Key>).
public abstract class SentinelRemote<TRobot> : ModItem, IRobotRemote where TRobot : ModNPC, IStorageRobot
{
    private string customName = string.Empty;
    private const int StorageSlots = 20;
    private Item[] storedInventory = Enumerable.Range(0, StorageSlots).Select(_ => new Item()).ToArray();
    private List<Item> overflowInventory = [];
    private int storedLife; // Zero denotes a new item or a legacy save.
    private bool automationEnabled = true;

    // Folded items keep the corresponding body art without using a padded animation atlas.
    public override string Texture => $"{Mod.Name}/Content/Items/{Name}";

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

        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            ModPacket packet = Mod.GetPacket();
            packet.Write((byte)VeejaRobotAssistant.PacketType.DeployRobot);
            packet.Write((byte)player.selectedItem);
            packet.Send();
        }
        else
            Deploy(player);
        return true;
    }

    public void Deploy(Player player)
    {
        int index = NPC.NewNPC(player.GetSource_ItemUse(Item), (int)player.Center.X, (int)player.Bottom.Y,
            ModContent.NPCType<TRobot>());
        if (index >= 0 && index < Main.maxNPCs && Main.npc[index].ModNPC is TRobot spawned)
        {
            if (storedLife > 0)
                spawned.NPC.life = System.Math.Min(storedLife, spawned.NPC.lifeMax);
            // Every deployment establishes a new work area around the player's current position.
            spawned.RestoreFromPackedItem(customName, storedInventory, automationEnabled, overflowInventory.ToArray());
            // The folded robot becomes the deployed robot; it cannot exist in both places.
            Item.TurnToAir();
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncEquipment, number: player.whoAmI, number2: player.selectedItem);
        }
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
        storedLife = System.Math.Max(1, robot.NPC.life);
        overflowInventory = robot.OverflowItems.Select(item => item.Clone()).ToList();
        customName = robot.CustomName;
        automationEnabled = robot.AutomationEnabled;
        for (int i = 0; i < storedInventory.Length; i++)
            storedInventory[i] = robot.InventoryItems[i].Clone();
        UpdateDisplayName();
    }

    public override void SaveData(TagCompound tag)
    {
        tag["robotLife"] = storedLife;
        tag["customName"] = customName;
        tag["automationEnabled"] = automationEnabled;
        tag["inventory"] = storedInventory.Select(ItemIO.Save).ToList();
        if (overflowInventory.Count > 0)
            tag["overflowInventory"] = overflowInventory.Select(ItemIO.Save).ToList();
    }

    public override void LoadData(TagCompound tag)
    {
        storedLife = tag.GetInt("robotLife");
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

    public override void NetSend(BinaryWriter writer)
    {
        writer.Write(storedLife);
        writer.Write(customName);
        writer.Write(automationEnabled);
        foreach (Item item in storedInventory)
            ItemIO.Send(item, writer, true, true);
        writer.Write(overflowInventory.Count);
        foreach (Item item in overflowInventory)
            ItemIO.Send(item, writer, true, true);
    }

    public override void NetReceive(BinaryReader reader)
    {
        storedLife = reader.ReadInt32();
        customName = reader.ReadString();
        automationEnabled = reader.ReadBoolean();
        for (int i = 0; i < storedInventory.Length; i++)
            storedInventory[i] = ItemIO.Receive(reader, true, true);
        overflowInventory.Clear();
        int count = reader.ReadInt32();
        for (int i = 0; i < count; i++)
            overflowInventory.Add(ItemIO.Receive(reader, true, true));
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
