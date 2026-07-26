using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using System.IO;
using VeejaRobotAssistant.Content.NPCs;

namespace VeejaRobotAssistant;

public sealed class VeejaRobotAssistant : Mod
{
	internal enum PacketType : byte
	{
		RecallRobot,
		RenameRobot,
		MoveWorkArea,
		AdjustWorkAreaSize
	}

	// Recall/rename are dialogue interactions; anything beyond normal NPC chat range is rejected.
	private const float InteractionRange = 400f;

	public override void HandlePacket(BinaryReader reader, int whoAmI)
	{
		if (Main.netMode != NetmodeID.Server)
			return;

		PacketType type = (PacketType)reader.ReadByte();
		int npcIndex = reader.ReadInt32();
		if (npcIndex < 0 || npcIndex >= Main.maxNPCs)
			return;

		NPC npc = Main.npc[npcIndex];
		Player sender = Main.player[whoAmI];
		if (!npc.active || !sender.active || Vector2.Distance(sender.Center, npc.Center) > InteractionRange)
			return;

		switch (type)
		{
			case PacketType.RecallRobot:
				if (npc.ModNPC is GardenSentinelRobot garden)
					garden.PackUp(sender.GetSource_GiftOrReward());
				else if (npc.ModNPC is WoodlandSentinelRobot woodland)
					woodland.PackUp(sender.GetSource_GiftOrReward());
				break;
			case PacketType.RenameRobot:
				string name = reader.ReadString();
				if (npc.ModNPC is IStorageRobot robot)
					robot.Rename(name);
				break;
			case PacketType.MoveWorkArea:
				int horizontalTiles = reader.ReadInt32();
				int verticalTiles = reader.ReadInt32();
				if (npc.ModNPC is IStorageRobot movableRobot)
					movableRobot.MoveWorkArea(horizontalTiles, verticalTiles);
				break;
			case PacketType.AdjustWorkAreaSize:
				int horizontalSizeChange = reader.ReadInt32();
				int verticalSizeChange = reader.ReadInt32();
				if (npc.ModNPC is IStorageRobot resizableRobot)
					resizableRobot.AdjustWorkAreaSize(horizontalSizeChange, verticalSizeChange);
				break;
		}
	}
}
