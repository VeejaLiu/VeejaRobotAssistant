using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace AutoFishingByVeeja;

public sealed class NetPlayer : ModPlayer
{
    private const int Radius = 12 * 16;
    private const int Interval = 12;
    private int scan, nextIndex;
    private ulong nextRequest;
    private static AnglingConfig Config => ModContent.GetInstance<AnglingConfig>();

    private static bool InRange(Player player, NPC npc)
    {
        int item = npc.catchItem;
        return player.active && !player.dead && !player.ghost && !player.CCed && !player.noItems &&
            npc.active && !npc.townNPC && !npc.SpawnedFromStatue && npc.type != NPCID.BoundTownSlimeYellow &&
            item > 0 && item < ItemLoader.ItemCount && !ItemID.Sets.IsLavaBait[item] &&
            Vector2.DistanceSquared(npc.Center, player.Center) <= Radius * Radius &&
            Collision.CanHitLine(player.Center, 1, 1, npc.Center, 1, 1);
    }

    private static bool Matches(NPC npc)
    {
        var cfg = Config;
        if (cfg.ExcludedCreatures.Exists(x => x?.Type == npc.type) ||
            cfg.ExcludedItems.Exists(x => x?.Type == npc.catchItem)) return false;

        return cfg.CatchMode switch
        {
            CatchFilter.All => true,
            CatchFilter.Selected => cfg.Creatures.Exists(x => x?.Type == npc.type) ||
                cfg.CatchItems.Exists(x => x?.Type == npc.catchItem),
            _ => ContentSamples.ItemsByType.TryGetValue(npc.catchItem, out var item) && item.bait > 0
        };
    }

    public override void PostUpdate()
    {
        if (Main.netMode == NetmodeID.Server || Player.whoAmI != Main.myPlayer ||
            !Config.NetEnabled || Player.dead || Player.ghost || Main.gameMenu) return;
        if (++scan < Interval) return;
        scan = 0;

        // Round-robin avoids a single vetoed critter blocking every other catch.
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            int index = (nextIndex + i) % Main.maxNPCs;
            NPC npc = Main.npc[index];
            if (!npc.active || npc.catchItem <= 0 || !InRange(Player, npc) || !Matches(npc)) continue;
            Item? net = CarriedBags.Find(Player);
            if (net == null) return;
            nextIndex = (index + 1) % Main.maxNPCs;
            if (Main.netMode == NetmodeID.SinglePlayer)
                Catch(npc, net);
            else
            {
                var packet = Mod.GetPacket();
                packet.Write((ushort)index);
                packet.Write(npc.type);
                packet.Write(npc.catchItem);
                packet.Send();
            }
            return;
        }
    }

    // Clients only nominate an NPC. The server owns the catch and chooses its reward.
    internal static void Receive(BinaryReader reader, int sender)
    {
        if (Main.netMode == NetmodeID.Server)
        {
            if (reader.BaseStream.Length - reader.BaseStream.Position < 10) return;
            int index = reader.ReadUInt16();
            int expectedNpc = reader.ReadInt32();
            int expectedItem = reader.ReadInt32();
            if ((uint)sender >= Main.maxPlayers || !Main.player[sender].active || index >= Main.maxNPCs) return;
            Player player = Main.player[sender];
            if (!player.TryGetModPlayer<NetPlayer>(out var state) || Main.GameUpdateCount < state.nextRequest) return;
            state.nextRequest = Main.GameUpdateCount + Interval / 2;

            NPC npc = Main.npc[index];
            if (expectedNpc != npc.type || expectedItem != npc.catchItem ||
                !InRange(player, npc) || CarriedBags.Find(player) is not Item net) return;
            state.Catch(npc, net);
        }
        else if (Main.netMode == NetmodeID.MultiplayerClient &&
            reader.BaseStream.Length - reader.BaseStream.Position >= 12)
        {
            int type = reader.ReadInt32();
            Vector2 from = new(reader.ReadSingle(), reader.ReadSingle());
            if (type > 0 && type < ItemLoader.ItemCount && float.IsFinite(from.X) && float.IsFinite(from.Y))
                Feedback(type, from);
        }
    }

    private void Catch(NPC npc, Item net)
    {
        int type = npc.catchItem;
        Vector2 from = npc.Center;
        if (!NPC.CheckCatchNPC(npc, npc.Hitbox, net, Player, false) || npc.active) return;
        if (Main.netMode == NetmodeID.SinglePlayer)
            Feedback(type, from);
        else if (Netplay.Clients[Player.whoAmI]?.IsConnected() == true)
        {
            var packet = Mod.GetPacket();
            packet.Write(type);
            packet.Write(from.X);
            packet.Write(from.Y);
            packet.Send(Player.whoAmI);
        }
    }

    private static void Feedback(int itemType, Vector2 from)
    {
        if (Config.NetMessages)
            Main.NewText(Language.GetTextValue("Mods.AutoFishingByVeeja.NetCaught",
                $"[i:{itemType}]", Lang.GetItemNameValue(itemType)), new Color(221, 178, 255));
        ModContent.GetInstance<NetEffects>().Start(itemType, from);
    }
}
