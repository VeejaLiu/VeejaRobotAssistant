using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.UI;
using Terraria.ID;
using Terraria.ModLoader;

namespace SuckUpAngler;

public sealed class AnglerShop : ModSystem
{
    internal const string ShopName = "SuckUpAnglerSupplies";

    private int tokenCurrency;

    public override void PostSetupContent()
    {
        tokenCurrency = CustomCurrencyManager.RegisterCurrency(
            new CustomCurrencySingleCoin(ModContent.ItemType<AnglerToken>(), 999_999L)
            {
                CurrencyTextKey = "Mods.SuckUpAngler.Items.AnglerToken.DisplayName",
                CurrencyTextColor = new Color(255, 211, 85)
            });
    }

    // On this tML branch shop initialization clears earlier registrations.
    // Recipe setup runs between NPCShopDatabase.Initialize and FinishSetup.
    public override void AddRecipes()
    {
        var shop = new NPCShop(NPCID.Angler, ShopName);
        void Stock(int type, int silver) =>
            shop.Add(new Item(type) { shopCustomPrice = Item.buyPrice(silver: silver) });

        void Gear(int type, int tokens) =>
            shop.Add(new Item(type) { shopCustomPrice = tokens, shopSpecialCurrency = tokenCurrency });

        void Rod(int type)
        {
            var rod = new Item(type);
            // Keep starter rods affordable. Above 30 power each tier costs more to reach.
            rod.shopCustomPrice = rod.fishingPole switch
            {
                <= 5 => 1,
                <= 15 => 3,
                <= 20 => 5,
                <= 22 => 6,
                <= 25 => 8,
                <= 30 => 11,
                <= 35 => 14,
                <= 40 => 18,
                <= 45 => 23,
                _ => 30
            };
            rod.shopSpecialCurrency = tokenCurrency;
            shop.Add(rod);
        }

        Stock(ItemID.ApprenticeBait, 10);
        Stock(ItemID.JourneymanBait, 30);
        Stock(ItemID.MasterBait, 80);
        Stock(ItemID.FishingPotion, 100);
        Stock(ItemID.SonarPotion, 100);
        Stock(ItemID.CratePotion, 150);

        Rod(ItemID.WoodFishingPole);
        Rod(ItemID.ReinforcedFishingPole);
        Rod(ItemID.FisherofSouls);
        Rod(ItemID.Fleshcatcher);
        Rod(ItemID.BloodFishingRod);
        Rod(ItemID.FiberglassFishingPole);
        Rod(ItemID.ScarabFishingRod);
        Rod(ItemID.MechanicsRod);
        Rod(ItemID.SittingDucksFishingRod);
        Rod(ItemID.HotlineFishingHook);
        Rod(ItemID.GoldenFishingRod);

        Gear(ItemID.AnglerHat, 5);
        Gear(ItemID.AnglerVest, 5);
        Gear(ItemID.AnglerPants, 5);

        // Shimmer cycles these accessories, so price all three like the +10 earring.
        Gear(ItemID.HighTestFishingLine, 10);
        Gear(ItemID.AnglerEarring, 10);
        Gear(ItemID.TackleBox, 10);
        shop.Register();
    }
}
