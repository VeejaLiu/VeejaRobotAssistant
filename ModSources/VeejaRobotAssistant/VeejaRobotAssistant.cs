using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using System.IO;
using VeejaRobotAssistant.Content.Robots.Combat;
using VeejaRobotAssistant.Content.Robots.Garden;
using VeejaRobotAssistant.Content.Robots.Shared;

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
		UpgradeMovement,
		Slot,
		Control,
		Console,
		UpgradeCargo,
		CombatBanners
	}

	// Recall/rename are dialogue interactions; anything beyond normal NPC chat range is rejected.
	private const float InteractionRange = 400f;

	public override void HandlePacket(BinaryReader reader, int whoAmI)
	{
		PacketType type = (PacketType)reader.ReadByte();
		if (Main.netMode == NetmodeID.MultiplayerClient && type == PacketType.Slot)
		{
			Network.ReceiveSlot(reader);
			return;
		}
		if (Main.netMode != NetmodeID.Server || whoAmI < 0 || whoAmI >= Main.maxPlayers)
			return;

		Player sender = Main.player[whoAmI];
		if (type == PacketType.CombatBanners)
		{
			sender.GetModPlayer<CombatBannerPlayer>().Receive(reader);
			return;
		}
		if (!sender.active || sender.dead) return;
		if (type is PacketType.Control or PacketType.Console)
		{
			Network.Control(sender, reader, type);
			return;
		}
		if (type == PacketType.DeployRobot)
		{
			int slot = reader.ReadByte();
			int expected = reader.ReadInt32();
			if (slot < 58 && sender.selectedItem == slot && sender.inventory[slot].type == expected)
				Network.Deploy(sender, slot);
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
			case PacketType.UpgradeCargo:
				int cargoLevel = reader.ReadByte();
				if (npc.ModNPC is IStorageRobot carrier)
					carrier.UpgradeCargo(sender, cargoLevel);
				break;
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
				if (npc.ModNPC is IStorageRobot worker)
					worker.PackUp(sender.GetSource_GiftOrReward());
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
