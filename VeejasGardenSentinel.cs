using Terraria.ModLoader;
using System.IO;
using Terraria;
using VeejasGardenSentinel.Content.NPCs;

namespace VeejasGardenSentinel;

public sealed class VeejasGardenSentinel : Mod
{
	internal enum PacketType : byte
	{
		RecallRobot
	}

	public override void HandlePacket(BinaryReader reader, int whoAmI)
	{
		if ((PacketType)reader.ReadByte() != PacketType.RecallRobot || Main.netMode != Terraria.ID.NetmodeID.Server)
			return;

		int npcIndex = reader.ReadInt32();
		if (npcIndex < 0 || npcIndex >= Main.maxNPCs)
			return;

		if (Main.npc[npcIndex].ModNPC is GardenSentinelRobot garden)
			garden.PackUp(Main.player[whoAmI].GetSource_GiftOrReward());
		else if (Main.npc[npcIndex].ModNPC is WoodlandSentinelRobot woodland)
			woodland.PackUp(Main.player[whoAmI].GetSource_GiftOrReward());
	}
}
