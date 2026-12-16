using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Map;
using Terraria.ModLoader;
using Terraria.UI;
using VeejaRobotAssistant.Content.Robots.Combat;
using VeejaRobotAssistant.Content.Robots.Fishing;
using VeejaRobotAssistant.Content.Robots.Garden;
using VeejaRobotAssistant.Content.Robots.Mining;
using VeejaRobotAssistant.Content.Robots.Shared;
using VeejaRobotAssistant.Content.Robots.Woodland;

namespace VeejaRobotAssistant.Common.UI;

[Autoload(Side = ModSide.Client)]
public sealed class RobotMapLayer : ModMapLayer
{
    private enum Portrait : byte { Garden, Woodland, Mining, Combat, Fishing }
    private Asset<Texture2D> heads = null!;
    private Asset<Texture2D> fishingHead = null!;

    public override void Load()
    {
        heads = ModContent.Request<Texture2D>($"{Mod.Name}/Content/Robots/Shared/RobotMapHeads", AssetRequestMode.ImmediateLoad);
        fishingHead = ModContent.Request<Texture2D>($"{Mod.Name}/Content/Robots/Fishing/FishingMapHead", AssetRequestMode.ImmediateLoad);
    }

    private bool DrawHead(ref MapOverlayDrawContext context, Portrait portrait, Vector2 center)
    {
        if (portrait == Portrait.Fishing)
            return context.Draw(fishingHead.Value, center / 16f, Color.White, new SpriteFrame(1, 1, 0, 0)
                { PaddingX = 0, PaddingY = 0 }, 1f, 1.2f, Alignment.Center).IsMouseOver;
        SpriteFrame frame = new(4, 1, (byte)portrait, 0) { PaddingX = 0, PaddingY = 0 };
        return context.Draw(heads.Value, center / 16f, Color.White, frame, 1f, 1.2f, Alignment.Center).IsMouseOver;
    }

    public override void Draw(ref MapOverlayDrawContext context, ref string text)
    {
        string? hover = null;
        void Include(string label) => hover = hover == null ? label : hover + "\n" + label;

        foreach (NPC npc in Main.ActiveNPCs)
        {
            Portrait? portrait = npc.ModNPC switch
            {
                GardenSentinelRobot => Portrait.Garden,
                FishingSentinelRobot => Portrait.Fishing,
                WoodlandSentinelRobot => Portrait.Woodland,
                CombatSentinel => Portrait.Combat,
                MiningTerminal when Main.netMode == NetmodeID.MultiplayerClient => Portrait.Mining,
                _ => null
            };
            if (portrait.HasValue && DrawHead(ref context, portrait.Value, npc.Center))
                Include(npc.ModNPC is IStorageRobot robot ? robot.CustomDisplayName : npc.TypeName);
        }

        // The fleet is authoritative even before the moving NPC sprites spawn.
        if (Main.netMode == NetmodeID.SinglePlayer && MiningStation.Current is { Installed: true } station)
        {
            for (int i = 0; i < station.Fleet.Count; i++)
            {
                Miner miner = station.Fleet[i];
                if (DrawHead(ref context, Portrait.Mining, miner.Position))
                    Include(MiningStation.Text("MapMiner", i + 1, miner.StatusText));
            }
        }
        if (hover != null) text = hover;
    }
}
