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
		AdjustWorkAreaSize,
		RepairRobot,
		DeployRobot,
		SetPlantingStrategy,
		UpgradeMovement
	}

	// Recall/rename are dialogue interactions; anything beyond normal NPC chat range is rejected.
	private const float InteractionRange = 400f;

	public override void HandlePacket(BinaryReader reader, int whoAmI)
	{
		if (Main.netMode != NetmodeID.Server || whoAmI < 0 || whoAmI >= Main.maxPlayers)
			return;

		PacketType type = (PacketType)reader.ReadByte();
		Player sender = Main.player[whoAmI];
		if (type == PacketType.DeployRobot)
		{
			int slot = reader.ReadByte();
			if (sender.active && !sender.dead && slot < sender.inventory.Length && sender.selectedItem == slot
				&& sender.inventory[slot].ModItem is Content.Items.IRobotRemote remote)
				remote.Deploy(sender);
			return;
		}

		int npcIndex = reader.ReadInt32();
		if (npcIndex < 0 || npcIndex >= Main.maxNPCs)
			return;

		NPC npc = Main.npc[npcIndex];
		if (!npc.active || !sender.active || Vector2.Distance(sender.Center, npc.Center) > InteractionRange)
			return;

		switch (type)
		{
			case PacketType.UpgradeMovement:
				int expectedLevel = reader.ReadByte();
				if (npc.ModNPC is IStorageRobot mobile)
					mobile.UpgradeMovement(sender, expectedLevel);
				break;
			case PacketType.SetPlantingStrategy:
				byte mode = reader.ReadByte();
				if (!sender.dead && mode <= 1 && npc.ModNPC is GardenSentinelRobot gardener)
					gardener.SetReplantInPlace(mode == 1);
				break;
			case PacketType.RepairRobot:
				if (npc.ModNPC is IStorageRobot damaged)
					damaged.Repair(sender);
				break;
			case PacketType.RecallRobot:
				if (npc.ModNPC is GardenSentinelRobot garden)
					garden.PackUp(sender.GetSource_GiftOrReward());
				else if (npc.ModNPC is FishingSentinelRobot fishing)
					fishing.PackUp(sender.GetSource_GiftOrReward());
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
