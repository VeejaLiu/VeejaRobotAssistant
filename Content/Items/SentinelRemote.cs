using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Content.NPCs;
using VeejaRobotAssistant.Common;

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
    private FishingTackle? tackle;
    private int rebuildTicks;
    private int movementLevel = 1;
    private int storedLife; // Zero denotes a new item or a legacy save.
    private bool automationEnabled = true;
    private bool replantInPlace;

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
        if (typeof(TRobot) == typeof(FishingSentinelRobot) && Main.netMode != NetmodeID.SinglePlayer)
        {
            if (player.whoAmI == Main.myPlayer)
                Main.NewText(Language.GetTextValue("Mods.VeejaRobotAssistant.Fishing.Solo"));
            return false;
        }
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
        if (typeof(TRobot) == typeof(FishingSentinelRobot) && Main.netMode != NetmodeID.SinglePlayer)
            return;
        int index = NPC.NewNPC(player.GetSource_ItemUse(Item), (int)player.Center.X, (int)player.Bottom.Y,
            ModContent.NPCType<TRobot>());
        if (index >= 0 && index < Main.maxNPCs && Main.npc[index].ModNPC is TRobot spawned)
        {
            if (storedLife > 0)
                spawned.NPC.life = System.Math.Min(storedLife, spawned.NPC.lifeMax);
            // Every deployment establishes a new work area around the player's current position.
            if (spawned is GardenSentinelRobot garden)
                garden.SetReplantInPlace(replantInPlace);
            if (spawned is FishingSentinelRobot angler && tackle != null)
                angler.Tackle = tackle.Copy();
            spawned.RestoreFromPackedItem(customName, storedInventory, automationEnabled, overflowInventory.ToArray(), rebuildTicks, movementLevel);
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
        clone.movementLevel = movementLevel;
        clone.replantInPlace = replantInPlace;
        clone.tackle = tackle?.Copy();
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
        replantInPlace = robot is GardenSentinelRobot { ReplantInPlace: true };
        tackle = (robot as FishingSentinelRobot)?.Tackle.Copy();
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
        tag["replantInPlace"] = replantInPlace;
        tag["inventory"] = storedInventory.Select(ItemIO.Save).ToList();
        tackle?.Save(tag);
        if (overflowInventory.Count > 0)
            tag["overflowInventory"] = overflowInventory.Select(ItemIO.Save).ToList();
    }

    public override void LoadData(TagCompound tag)
    {
        storedLife = tag.GetInt("robotLife");
        rebuildTicks = System.Math.Clamp(tag.GetInt("rebuildTicks"), 0, RobotRepair.Duration);
        customName = tag.ContainsKey("customName") ? tag.GetString("customName") : string.Empty;
        movementLevel = RobotMovement.Clamp(tag.GetInt("movementLevel"));
        replantInPlace = tag.GetBool("replantInPlace");
        automationEnabled = !tag.ContainsKey("automationEnabled") || tag.GetBool("automationEnabled");
        if (tag.ContainsKey("inventory"))
        {
            IList<TagCompound> savedInventory = tag.GetList<TagCompound>("inventory");
            if (typeof(TRobot) == typeof(FishingSentinelRobot))
                storedInventory = FishingSentinelRobot.ResizeCargo(storedInventory, savedInventory.Count);
            for (int i = 0; i < storedInventory.Length && i < savedInventory.Count; i++)
                storedInventory[i] = ItemIO.Load(savedInventory[i]);
            for (int i = storedInventory.Length; i < savedInventory.Count; i++)
                overflowInventory.Add(ItemIO.Load(savedInventory[i]));
        }
        if (typeof(TRobot) == typeof(FishingSentinelRobot))
            tackle = FishingTackle.Load(tag, storedInventory);
        if (tag.ContainsKey("overflowInventory"))
            overflowInventory.AddRange(tag.GetList<TagCompound>("overflowInventory").Select(ItemIO.Load));
        UpdateDisplayName();
    }

    public override void NetSend(BinaryWriter writer)
    {
        writer.Write(storedLife);
        writer.Write((ushort)rebuildTicks);
        writer.Write(customName);
        writer.Write(automationEnabled);
        writer.Write((byte)movementLevel);
        writer.Write(replantInPlace);
        if (typeof(TRobot) == typeof(FishingSentinelRobot))
        {
            writer.Write((byte)storedInventory.Length);
            foreach (Item item in (tackle ?? new FishingTackle()).Slots)
                ItemIO.Send(item, writer, true, true);
        }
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
        replantInPlace = reader.ReadBoolean();
        if (typeof(TRobot) == typeof(FishingSentinelRobot))
        {
            int size = reader.ReadByte();
            if (size < StorageSlots || size > FishingSentinelRobot.MaxCargoLevel * StorageSlots || size % StorageSlots != 0)
                throw new InvalidDataException("Invalid fishing cargo size.");
            storedInventory = FishingSentinelRobot.ResizeCargo(storedInventory, size);
            tackle = new FishingTackle();
            for (int i = 0; i < tackle.Slots.Length; i++)
                tackle.Slots[i] = ItemIO.Receive(reader, true, true);
        }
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
        string state = rebuildTicks > 0
            ? Language.GetTextValue("Mods.VeejaRobotAssistant.UI.Rebuilding", (rebuildTicks + 59) / 60)
            : Language.GetTextValue(LocKey(automationEnabled ? "StateWorking" : "StatePaused"));
        if (typeof(TRobot) == typeof(FishingSentinelRobot))
        {
            Item? rod = tackle?.Rod;
            Item? bait = tackle?.Bait;
            tooltips.Add(new TooltipLine(Mod, "Tackle", Language.GetTextValue("Mods.VeejaRobotAssistant.Fishing.Tackle",
                rod?.Name ?? "—", bait?.Name ?? "—", bait?.stack ?? 0)));
            if (tackle != null)
                RobotTooltip.AddItems(Mod, tooltips, "ReserveBait", tackle.Slots.SkipWhile(i => i != bait).Skip(1), equipment: true);
        }
        else
            tooltips.Add(new TooltipLine(Mod, "Movement", Language.GetTextValue("Mods.VeejaRobotAssistant.UI.RobotSpeed", movementLevel, RobotMovement.Percent(movementLevel))));
        if (typeof(TRobot) == typeof(GardenSentinelRobot))
            tooltips.Add(new TooltipLine(Mod, "Planting", RobotTooltip.Text(replantInPlace ? "PlantOriginal" : "PlantBalanced")));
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
