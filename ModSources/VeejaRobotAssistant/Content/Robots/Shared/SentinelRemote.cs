using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Common;

namespace VeejaRobotAssistant.Content.Robots.Shared;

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
    private Item[] storedInventory = RobotCargo.Resize([], RobotCargo.PageSize);
    private List<Item> overflowInventory = [];
    protected Item[] StoredInventory => storedInventory;
    private int rebuildTicks;
    private int movementLevel = 1;
    private int storedLife; // Zero denotes a new item or a legacy save.
    private bool automationEnabled = true;

    protected virtual bool ShowMovement => true;
    protected virtual void PackSpecialty(TRobot robot) { }
    protected virtual void RestoreSpecialty(TRobot robot) { }
    protected virtual void SaveSpecialty(TagCompound tag) { }
    protected virtual void LoadSpecialty(TagCompound tag) { }
    protected virtual void SendSpecialty(BinaryWriter writer) { }
    protected virtual void ReceiveSpecialty(BinaryReader reader) { }
    protected virtual void SpecialtyTooltip(List<TooltipLine> lines) { }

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
            Network.RequestDeploy(player);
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
            RestoreSpecialty(spawned);
            spawned.RestoreFromPackedItem(customName, storedInventory, automationEnabled, overflowInventory.ToArray(), rebuildTicks, movementLevel);
            // The folded robot becomes the deployed robot; it cannot exist in both places.
            Item.TurnToAir();
            if (Main.netMode == NetmodeID.Server)
                Network.SyncSlot(player, player.selectedItem);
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
        clone.movementLevel = movementLevel;
        clone.storedInventory = storedInventory.Select(item => item.Clone()).ToArray();
        clone.overflowInventory = overflowInventory.Select(item => item.Clone()).ToList();
        return clone;
    }

    public void StoreRobot(TRobot robot)
    {
        movementLevel = robot.MovementLevel;
        rebuildTicks = robot.RebuildTicks;
        storedLife = System.Math.Max(1, robot.NPC.life);
        overflowInventory = robot.OverflowItems.Select(item => item.Clone()).ToList();
        customName = robot.CustomName;
        automationEnabled = robot.AutomationEnabled;
        PackSpecialty(robot);
        storedInventory = robot.InventoryItems.Select(item => item.Clone()).ToArray();
        UpdateDisplayName();
    }

    public override void SaveData(TagCompound tag)
    {
        tag["robotLife"] = storedLife;
        tag["rebuildTicks"] = rebuildTicks;
        tag["customName"] = customName;
        tag["automationEnabled"] = automationEnabled;
        tag["movementLevel"] = movementLevel;
        RobotCargo.Save(tag, storedInventory, overflowInventory, "overflowInventory");
        SaveSpecialty(tag);
    }

    public override void LoadData(TagCompound tag)
    {
        storedLife = tag.GetInt("robotLife");
        rebuildTicks = System.Math.Clamp(tag.GetInt("rebuildTicks"), 0, RobotRepair.Duration);
        customName = tag.ContainsKey("customName") ? tag.GetString("customName") : string.Empty;
        movementLevel = RobotMovement.Clamp(tag.GetInt("movementLevel"));
        automationEnabled = !tag.ContainsKey("automationEnabled") || tag.GetBool("automationEnabled");
        storedInventory = RobotCargo.Load(tag, overflowInventory, "overflowInventory");
        LoadSpecialty(tag);
        UpdateDisplayName();
    }

    public override void NetSend(BinaryWriter writer)
    {
        writer.Write(storedLife);
        writer.Write((ushort)rebuildTicks);
        writer.Write(customName);
        writer.Write(automationEnabled);
        writer.Write((byte)movementLevel);
        writer.Write((byte)storedInventory.Length);
        SendSpecialty(writer);
        foreach (Item item in storedInventory)
            ItemIO.Send(item, writer, true, true);
        writer.Write(overflowInventory.Count);
        foreach (Item item in overflowInventory)
            ItemIO.Send(item, writer, true, true);
    }

    public override void NetReceive(BinaryReader reader)
    {
        storedLife = reader.ReadInt32();
        rebuildTicks = System.Math.Min((int)reader.ReadUInt16(), RobotRepair.Duration);
        customName = reader.ReadString();
        automationEnabled = reader.ReadBoolean();
        movementLevel = RobotMovement.Clamp(reader.ReadByte());
        storedInventory = RobotCargo.Resize([], RobotCargo.ReadSize(reader));
        ReceiveSpecialty(reader);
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

        int occupiedSlots = RobotCargo.Used(storedInventory);
        int storedItems = storedInventory.Where(item => !item.IsAir).Sum(item => item.stack);
        string state = rebuildTicks > 0
            ? Language.GetTextValue("Mods.VeejaRobotAssistant.UI.Rebuilding", RobotRepair.Seconds(rebuildTicks))
            : Language.GetTextValue(LocKey(automationEnabled ? "StateWorking" : "StatePaused"));
        SpecialtyTooltip(tooltips);
        if (ShowMovement)
            tooltips.Add(new TooltipLine(Mod, "Movement", Language.GetTextValue("Mods.VeejaRobotAssistant.UI.RobotSpeed", movementLevel, RobotMovement.Percent(movementLevel))));
        tooltips.Add(new TooltipLine(Mod, "PackedState", Language.GetTextValue(LocKey("PackedState"), state)));
        tooltips.Add(new TooltipLine(Mod, "PackedInventory", Language.GetTextValue(LocKey("PackedInventory"), occupiedSlots, storedInventory.Length, storedItems)));
        if (overflowInventory.Count > 0)
            tooltips.Add(new TooltipLine(Mod, "Overflow", RobotTooltip.Text("PackedOverflow", overflowInventory.Count)));
        RobotTooltip.AddItems(Mod, tooltips, "Contents", storedInventory.Concat(overflowInventory));
    }

    private void UpdateDisplayName()
    {
        if (!string.IsNullOrWhiteSpace(customName))
            Item.SetNameOverride($"{TypeName} - {customName}");
    }
}
