using System.Collections.Generic;
using System.Linq;
using VeejaRobotAssistant.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Content.Robots.Shared;

namespace VeejaRobotAssistant.Content.Robots.Combat;

public abstract class CombatComponent : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 30;
        Item.height = 30;
        Item.maxStack = Item.CommonMaxStack;
        Item.rare = ItemRarityID.Green;
        Item.value = Item.sellPrice(silver: 30);
    }
}

public abstract class CombatChip : CombatComponent
{
    internal abstract ChipBranch Branch { get; }
    internal abstract int Level { get; }
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.rare = Level == 2 ? ItemRarityID.Pink : ItemRarityID.Green;
    }
}

public sealed class CombatFolded : ModItem
{
    internal CombatLoadout Kit = new();
    public override string Texture => $"{Mod.Name}/Content/Robots/Combat/CombatFolded";
    public override void SetDefaults()
    {
        Item.width = Item.height = 36;
        Item.maxStack = 1;
        Item.rare = ItemRarityID.Green;
        Item.value = Item.sellPrice(gold: 1);
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useAnimation = Item.useTime = 22;
        Item.UseSound = SoundID.Item4;
    }

    // Never let Journey duplicate an equipped chassis, or let Shimmer decraft one.
    public override bool CanResearch() => false;

    public override ModItem Clone(Item newEntity)
    {
        CombatFolded clone = (CombatFolded)base.Clone(newEntity);
        clone.Kit = Kit.Clone();
        return clone;
    }
    public override void SaveData(TagCompound tag) => Kit.Save(tag);
    public override void LoadData(TagCompound tag) => Kit = CombatLoadout.Load(tag);
    public override void ModifyTooltips(List<TooltipLine> lines)
    {
        lines.Add(new TooltipLine(Mod, "CombatTier", CombatText.Get("Tier", Kit.Tier)));
        lines.Add(new TooltipLine(Mod, "CombatSettings",
            CombatText.Get("Mode", CombatText.Get(Kit.Mode.ToString())) + "  ·  " +
            CombatText.Get("Priority", CombatText.Get(Kit.Priority.ToString()))));
        if (Kit.Disabled)
            lines.Add(new TooltipLine(Mod, "RepairTime", RobotTooltip.Text("Rebuilding", RobotRepair.Seconds(Kit.RemainingRepairTicks))));

        void AddSection(string key, int start, int capacity, bool equipment = true)
        {
            var items = Kit.Items.Skip(start).Take(capacity).Where(item => !item.IsAir).ToArray();
            string label = equipment ? CombatText.Get(key) : RobotTooltip.Text("PackedBag");
            lines.Add(new TooltipLine(Mod, key, RobotTooltip.Text("PackedSlots", label, items.Length, capacity)));
            RobotTooltip.AddItems(Mod, lines, key, items, equipment);
        }

        AddSection("Weapons", 0, Kit.WeaponCount);
        AddSection("Ammo", CombatLoadout.AmmoStart, Kit.AmmoCount);
        AddSection("Chips", CombatLoadout.ChipStart, Kit.ChipCount);
        AddSection("Backpack", CombatLoadout.BackpackStart, CombatLoadout.BackpackSize, false);
    }

    public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame,
        Color drawColor, Color itemColor, Vector2 origin, float scale)
    {
        if (Kit.Tier == 1)
            return true;
        Texture2D art = ModContent.Request<Texture2D>($"{Mod.Name}/Content/Robots/Combat/CombatFoldedTier{Kit.Tier}").Value;
        float fit = System.Math.Min((float)frame.Width / art.Width, (float)frame.Height / art.Height);
        spriteBatch.Draw(art, position, null, drawColor, 0f, art.Size() * .5f, scale * fit, SpriteEffects.None, 0f);
        return false;
    }

    public override bool? UseItem(Player player)
    {
        if (Main.netMode != NetmodeID.SinglePlayer)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient && player.whoAmI == Main.myPlayer)
                Network.RequestDeploy(player);
            return true;
        }
        return Deploy(player);
    }

    public override void NetSend(System.IO.BinaryWriter writer)
    {
        TagCompound tag = new();
        Kit.Save(tag);
        TagIO.Write(tag, writer);
    }

    public override void NetReceive(System.IO.BinaryReader reader) => Kit = CombatLoadout.Load(TagIO.Read(reader));

    internal bool Deploy(Player player)
    {
        if (!CombatSentinel.FindDeployment(player, out Vector2 position))
        {
            Main.NewText(CombatText.Get("Limit"));
            return false;
        }

        int index = NPC.NewNPC(player.GetSource_ItemUse(Item), (int)player.Center.X,
            (int)player.Bottom.Y, ModContent.NPCType<CombatSentinel>());
        if (index >= Main.maxNPCs || Main.npc[index].ModNPC is not CombatSentinel robot)
            return false;
        robot.Deploy(Kit, position);
        robot.FollowName = player.name;
        robot.NPC.netUpdate = true;
        Item.TurnToAir();
        return true;
    }

    public override void AddRecipes() =>
        CreateRecipe().Specialize().AddIngredient(ItemID.Lens, 2).Register();
}

public sealed class CombatRecipeGroups : ModSystem
{
    public override void AddRecipeGroups()
    {
        static void Gems(string key, params int[] types) =>
            RecipeGroup.RegisterGroup("VeejaRobotAssistant:" + key,
                new RecipeGroup(() => string.Join(" / ", types.Select(id => Lang.GetItemNameValue(id))), types));

        Gems("FireGem", ItemID.Ruby, ItemID.Diamond);
        Gems("SupplyGem", ItemID.Topaz, ItemID.Amber, ItemID.Diamond);
        Gems("ArmorGem", ItemID.Sapphire, ItemID.Diamond);
        Gems("RepairGem", ItemID.Emerald, ItemID.Diamond);
        RecipeGroup.RegisterGroup("VeejaRobotAssistant:SilverTier",
            new RecipeGroup(() => CombatText.Get("SilverTier"), ItemID.SilverBar, ItemID.TungstenBar));
        RecipeGroup.RegisterGroup("VeejaRobotAssistant:ChipGem",
            new RecipeGroup(() => CombatText.Get("ChipGem"), ItemID.Diamond, ItemID.Ruby, ItemID.Emerald,
                ItemID.Sapphire, ItemID.Topaz, ItemID.Amethyst, ItemID.Amber));
        RecipeGroup.RegisterGroup("VeejaRobotAssistant:GoldTier",
            new RecipeGroup(() => CombatText.Get("GoldTier"), ItemID.GoldBar, ItemID.PlatinumBar));
    }
}

internal static class CombatText
{
    public static string Get(string key, params object[] args) =>
        Language.GetTextValue($"Mods.VeejaRobotAssistant.Combat.{key}", args);
}

public sealed class CombatInventoryProtection : ModPlayer
{
    public override bool CanSellItem(NPC vendor, Item[] shopInventory, Item item) =>
        item.ModItem is not CombatFolded folded || !System.Array.Exists(folded.Kit.Items, x => !x.IsAir);
}
