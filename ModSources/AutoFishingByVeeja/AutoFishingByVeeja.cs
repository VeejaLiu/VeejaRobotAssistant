using System.Collections.Generic;
using System.IO;
using System.ComponentModel;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace AutoFishingByVeeja;

public sealed class AutoFishingByVeeja : Mod
{
    internal static ModKeybind Toggle { get; private set; } = null!;
    public override void Load() => Toggle = KeybindLoader.RegisterKeybind(this, "ToggleAngling", "K");
    public override void HandlePacket(BinaryReader reader, int whoAmI) => NetPlayer.Receive(reader, whoAmI);
    public override void Unload() => Toggle = null!;
}

public enum CatchFilter { BaitOnly, All, Selected }

public enum BaitPriority { Highest, Lowest, GameOrder }

public sealed class AnglingConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    [Header("Behavior")]
    [DefaultValue(true)]
    public bool Enabled { get; set; } = true;

    [DefaultValue(false)]
    public bool FastMode { get; set; }

    [DefaultValue(BaitPriority.Highest)]
    public BaitPriority BaitOrder { get; set; } = BaitPriority.Highest;

    [Header("Messages")]
    [DefaultValue(true)]
    public bool ShowMessages { get; set; } = true;

    [DefaultValue(false)]
    public bool SharedMessages { get; set; }

    [DefaultValue(true)]
    public bool ShowItemIcons { get; set; } = true;

    [DefaultValue(false)]
    public bool ShowEscaped { get; set; }

    [DefaultValue(false)]
    public bool FilterSmallCatch { get; set; }

    [Header("AutomaticNet")]
    [DefaultValue(true)]
    public bool NetEnabled { get; set; } = true;

    [DefaultValue(CatchFilter.BaitOnly)]
    public CatchFilter CatchMode { get; set; } = CatchFilter.BaitOnly;

    public List<NPCDefinition> Creatures { get; set; } = new();
    public List<ItemDefinition> CatchItems { get; set; } = new();
    public List<NPCDefinition> ExcludedCreatures { get; set; } = new();
    public List<ItemDefinition> ExcludedItems { get; set; } = new();

    [DefaultValue(true)]
    public bool NetMessages { get; set; } = true;
}

public sealed class AnglingStatus : ModSystem
{
    public override void PostDrawInterface(SpriteBatch spriteBatch)
    {
        if (Main.gameMenu || Main.hideUI || Main.mapFullscreen)
            return;
        Player player = Main.LocalPlayer;
        if (!player.active || player.dead || !player.GetModPlayer<AnglingPlayer>().Running)
            return;

        Vector2 feet = Vector2.Transform(player.Bottom - Main.screenPosition,
            Main.GameViewMatrix.TransformationMatrix) / Main.UIScale;
        Utils.DrawBorderString(spriteBatch, Language.GetTextValue("Mods.AutoFishingByVeeja.Running"),
            feet + new Vector2(0f, 8f), new Color(128, 255, 217), .9f, .5f);
    }
}
