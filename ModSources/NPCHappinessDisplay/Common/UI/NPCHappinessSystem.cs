using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.Personalities;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace NPCHappinessDisplay.Common.UI;

[Autoload(Side = ModSide.Client)]
public sealed class NPCHappinessSystem : ModSystem
{
    private const string Prefix = "Mods.NPCHappinessDisplay.HappinessDetails.";
    private readonly record struct Row(string Text, Color Tint, bool? Applied = null);
    private readonly List<Row> rows = new();
    private readonly Dictionary<string, double> active = new();
    // tML exposes the registered traits, but not the live database accessor.
    private static readonly FieldInfo? Database = typeof(ShopHelper).GetField("_database",
        BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    private NPC? subject;
    private bool collecting;
    private int nearby;
    private bool forced;

    public override void Load()
    {
        On_Main.DrawNPCChatButtons += DrawPrices;
        On_ShopHelper.GetShoppingSettings += Collect;
        On_ShopHelper.GetNearbyResidentNPCs += CountNeighbors;
        On_ShopHelper.AddHappinessReportText += Record;
    }

    private ShoppingSettings Collect(On_ShopHelper.orig_GetShoppingSettings orig, ShopHelper self,
        Player player, NPC npc)
    {
        if (collecting || player != Main.LocalPlayer || npc == null)
            return orig(self, player, npc);

        subject = npc;
        rows.Clear();
        active.Clear();
        forced = false;
        nearby = -1;
        collecting = true;
        try
        {
            ShoppingSettings result = orig(self, player, npc);
            if (npc.townNPC && !NPCID.Sets.NoTownNPCHappiness[npc.type] && !NPCID.Sets.IsTownPet[npc.type])
                BuildChecklist(self, npc);
            return result;
        }
        finally { collecting = false; }
    }

    private void BuildChecklist(ShopHelper helper, NPC npc)
    {
        if (npc.type != NPCID.Princess)
            Bonus(Language.GetTextValue(Prefix + "Space"), 0.95);

        if (Database?.GetValue(helper) is PersonalityDatabase db &&
            db.TryGetProfileByNPCID(npc.type, out var profile))
        {
            foreach (var trait in profile.ShopModifiers)
            {
                if (trait is BiomePreferenceListTrait biomes)
                    foreach (var pref in biomes.Preferences)
                        Preference(pref.Affection, ShopHelper.BiomeNameByKey(pref.Biome.NameKey));
                if (trait is NPCPreferenceTrait neighbor)
                    Neighbor(npc, neighbor.NpcId, neighbor.Level);
            }
        }

        // Princess relationships are handled separately by AllPersonalitiesModifier.
        if (npc.type != NPCID.Princess)
            Neighbor(npc, NPCID.Princess, AffectionLevel.Like);
        foreach (var effect in active)
            ShowBonus(effect.Key, effect.Value, true);
        if (npc.type == NPCID.Princess)
            for (int i = active.Count; i < 3; i++)
                ShowBonus(Language.GetTextValue(Prefix + "AnyNeighbor"),
                    NPCHappiness.AffectionLevelToPriceMultiplier[AffectionLevel.Love], false);
    }

    private void Neighbor(NPC npc, int type, AffectionLevel level)
    {
        if (level is not (AffectionLevel.Like or AffectionLevel.Love))
            return;
        int index = NPC.FindFirstNPC(type);
        string hint = Language.GetTextValue(Prefix + "Absent");
        if (index >= 0)
        {
            NPC other = Main.npc[index];
            float distance = Vector2.Distance(new Vector2(npc.homeTileX, npc.homeTileY),
                new Vector2(other.homeTileX, other.homeTileY));
            hint = npc.homeless || other.homeless ? Language.GetTextValue(Prefix + "Housing")
                : Language.GetTextValue(Prefix + "Distance", distance.ToString("0.##"),
                    distance < 25 ? "<" : "≥");
        }
        Preference(level, NPC.GetFullnameByID(type), hint);
    }

    private void Preference(AffectionLevel level, string name, string hint = "")
    {
        if (level is AffectionLevel.Love or AffectionLevel.Like &&
            NPCHappiness.AffectionLevelToPriceMultiplier.TryGetValue(level, out float factor))
            Bonus(Language.GetTextValue(Prefix + level, name), factor, hint);
    }

    private void Bonus(string name, double factor, string hint = "")
    {
        bool applied = active.Remove(name, out double actual);
        ShowBonus(name, applied ? actual : factor, applied, hint);
    }

    private void ShowBonus(string name, double factor, bool applied, string hint = "")
    {
        string delta = ((factor - 1) * 100).ToString("+0.##;-0.##;0") + "%";
        string amount = applied ? delta : Language.GetTextValue(Prefix + "Potential", delta);
        rows.Add(new($"{name}   {amount}   {hint}".TrimEnd(),
            applied ? Color.LightGreen : Color.Orange, applied));
    }

    private List<NPC> CountNeighbors(On_ShopHelper.orig_GetNearbyResidentNPCs orig,
        ShopHelper self, NPC npc, out int close, out int village)
    {
        var residents = orig(self, npc, out close, out village);
        if (collecting && npc == subject)
        {
            nearby = close;
            rows.Add(new(Language.GetTextValue(Prefix + "Counts", close, village), Color.LightBlue));
        }
        return residents;
    }

    private void Record(On_ShopHelper.orig_AddHappinessReportText orig, ShopHelper self,
        string key, object args, int otherType)
    {
        orig(self, key, args, otherType);
        if (!collecting || forced)
            return;

        // Read the game's report events, never parse translated dialogue.
        // Dangerous biomes are checked before counting residents. Ordinary
        // disliked biomes are reported later, with the same HateBiome key.
        if (key is "NoHome" or "FarFromHome" or "HateLonely" ||
            (key == "HateBiome" && nearby < 0))
        {
            forced = true;
            rows.Add(new(Language.GetTextValue(Prefix + key), Color.LightSalmon));
            return;
        }
        if (key == "LoveSpace")
            AddEffect(Language.GetTextValue(Prefix + "Space"), 0.95);
        else if (key is "HateCrowded" or "DislikeCrowded")
        {
            if (subject?.type != NPCID.Princess)
                AddEffect(Language.GetTextValue(Prefix + "Crowded"), Math.Pow(1.05, nearby - 3));
        }
        else if (args != null)
        {
            string kind = key.Contains("Biome") ? "Biome" : "NPC";
            int end = key.IndexOf(kind, StringComparison.Ordinal);
            if (end < 1)
                return;
            string mood = key == "Princess_LovesNPC" ? "Love" : key[..end];
            if (Enum.TryParse(mood, out AffectionLevel level) &&
                NPCHappiness.AffectionLevelToPriceMultiplier.TryGetValue(level, out float multiplier) &&
                args.GetType().GetProperty(kind + "Name")?.GetValue(args) is string name)
                AddEffect(Language.GetTextValue(Prefix + mood, name), multiplier);
        }
    }

    private void AddEffect(string reason, double multiplier)
    {
        string delta = ((multiplier - 1) * 100).ToString("+0.##;-0.##;0");
        if (multiplier < 1)
            active[reason] = multiplier;
        else
            rows.Add(new($"{reason}   {delta}%", Color.LightSalmon));
    }

    private void DrawPrices(On_Main.orig_DrawNPCChatButtons orig, int superColor,
        Color chatColor, int numLines, string focusText, string focusText3)
    {
        orig(superColor, chatColor, numLines, focusText, focusText3);

        Player player = Main.LocalPlayer;
        int index = player.talkNPC;
        if ((uint)index >= Main.maxNPCs || Main.npcShop != 0 || Main.InReforgeMenu)
            return;

        NPC npc = Main.npc[index];
        if (!npc.active || !npc.townNPC || NPCID.Sets.NoTownNPCHappiness[npc.type]
            || NPCID.Sets.IsTownPet[npc.type])
            return;

        // SetTalkNPC already calculated this player's happiness multiplier.
        double price = player.currentShoppingSettings.PriceAdjustment;
        if (!double.IsFinite(price) || price <= 0)
            return;

        string label = Language.GetTextValue("Mods.NPCHappinessDisplay.HappinessPrices",
            Math.Round(price * 100), Math.Round(100 / price));
        Color color = price < 1 ? Color.LightGreen : price > 1 ? Color.LightSalmon : Color.White;

        // Vanilla places its button row at 130 + 30 * numLines in UI coordinates.
        int y = 130 + 30 * numLines + 40;
        float width = FontAssets.MouseText.Value.MeasureString(label).X;
        int count = npc == subject ? rows.Count : 0;
        for (int i = 0; i < count; i++)
            width = Math.Max(width, FontAssets.MouseText.Value.MeasureString(rows[i].Text).X);
        int available = Main.screenHeight - y - 42;
        int columns = count * 18 > available && count > 1 ? 2 : 1;
        int lines = (count + columns - 1) / columns;
        float maxWidth = Math.Min(470f, (Main.screenWidth - 48f) / columns - 24);
        float scale = Math.Min(0.9f, maxWidth / Math.Max(width, 1f));
        int step = Math.Clamp(available / Math.Max(lines, 1), 16, 24);
        scale = Math.Min(scale, step / 24f);
        int columnWidth = (int)Math.Ceiling(width * scale) + 22;
        int panelWidth = columnWidth * columns + 30;
        var bounds = new Rectangle((Main.screenWidth - panelWidth) / 2, y, panelWidth, 38 + step * lines);
        Utils.DrawInvBG(Main.spriteBatch, bounds, new Color(44, 48, 108));
        Utils.DrawBorderString(Main.spriteBatch, label, new Vector2(bounds.X + 16, y + 8), color, scale);
        for (int i = 0; i < count; i++)
        {
            Row row = rows[i];
            int left = bounds.X + 16 + columnWidth * (i / lines);
            int top = y + 8 + step * (i % lines + 1);
            if (row.Applied is bool applied)
                DrawMark(left, top + step / 2, applied, row.Tint);
            Utils.DrawBorderString(Main.spriteBatch, row.Text,
                new Vector2(left + (row.Applied.HasValue ? 20 : 0), top), row.Tint, scale);
        }
    }

    // Draw the marks independently of the active language's font coverage.
    private static void DrawMark(int x, int y, bool check, Color tint)
    {
        // MagicPixel is a texture strip. Size each stroke in UI pixels, not texture multiples.
        void Stroke(int dx, int dy, int length, float angle) =>
            Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value,
                new Rectangle(x + dx, y + dy, length, 2), new Rectangle(0, 0, 1, 1),
                tint, angle, Vector2.Zero, 0, 0);
        Stroke(1, check ? 0 : -5, check ? 7 : 14, MathHelper.PiOver4);
        Stroke(check ? 4 : 0, 4, check ? 13 : 14, -MathHelper.PiOver4);
    }
}
