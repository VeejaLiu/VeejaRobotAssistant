using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace VeejaRobotAssistant.Content.Combat;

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

    internal static Recipe Station(Recipe recipe, int tier) =>
        recipe.AddTile(tier <= 1 ? TileID.Anvils : TileID.MythrilAnvil);
}

public abstract class CombatChip : CombatComponent
{
    internal abstract ChipBranch Branch { get; }
    internal abstract int Level { get; }
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.rare = Level >= 3 ? ItemRarityID.Yellow : Level == 2 ? ItemRarityID.Pink : ItemRarityID.Green;
    }
}

public sealed class CombatFolded : ModItem
{
    internal CombatLoadout Kit = new();
    public override string Texture => $"{Mod.Name}/Content/Combat/CombatFolded";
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
    }

    public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame,
        Color drawColor, Color itemColor, Vector2 origin, float scale)
    {
        if (Kit.Tier == 1)
            return true;
        Texture2D art = ModContent.Request<Texture2D>($"{Mod.Name}/Content/Combat/CombatFoldedTier{Kit.Tier}").Value;
        spriteBatch.Draw(art, position, frame, drawColor, 0f, origin, scale, SpriteEffects.None, 0f);
        return false;
    }

    public override bool? UseItem(Player player)
    {
        if (Main.netMode != NetmodeID.SinglePlayer)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient && player.whoAmI == Main.myPlayer)
                Main.NewText(CombatText.Get("SoloOnly"));
            return false;
        }
        foreach (NPC active in Main.ActiveNPCs)
            if (active.ModNPC is CombatSentinel)
            {
                Main.NewText(CombatText.Get("Limit"));
                return false;
            }

        int index = NPC.NewNPC(player.GetSource_ItemUse(Item), (int)player.Center.X,
            (int)player.Bottom.Y, ModContent.NPCType<CombatSentinel>());
        if (index >= Main.maxNPCs || Main.npc[index].ModNPC is not CombatSentinel robot)
            return false;
        robot.Deploy(Kit, player);
        Item.TurnToAir();
        return true;
    }

    public override void AddRecipes() =>
        CreateRecipe().AddRecipeGroup(RecipeGroupID.IronBar, 15)
            .AddRecipeGroup("VeejaRobotAssistant:BasicMetal", 10)
            .AddIngredient(ItemID.Lens, 2).AddIngredient(ItemID.FallenStar, 5)
            .AddTile(TileID.Anvils).DisableDecraft().Register();
}

public sealed class CombatRecipeGroups : ModSystem
{
    public override void AddRecipeGroups()
    {
        RecipeGroup.RegisterGroup("VeejaRobotAssistant:BasicMetal",
            new RecipeGroup(() => CombatText.Get("BasicMetal"), ItemID.CopperBar, ItemID.TinBar));
        RecipeGroup.RegisterGroup("VeejaRobotAssistant:MechSoul",
            new RecipeGroup(() => CombatText.Get("MechSoul"), ItemID.SoulofMight, ItemID.SoulofSight, ItemID.SoulofFright));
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
