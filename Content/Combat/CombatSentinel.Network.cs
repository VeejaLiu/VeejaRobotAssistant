using System.IO;
using Terraria.ModLoader.IO;

namespace VeejaRobotAssistant.Content.Combat;

public sealed partial class CombatSentinel
{
    internal string FollowName = "";
    private int syncTicks;

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((byte)Kit.Tier);
        writer.Write(Kit.Durability);
        writer.Write(Kit.RepairTicks);
        writer.Write((byte)Kit.Mode);
        writer.Write((byte)Status);
        writer.Write(facing);
        for (int i = 0; i < 2; ++i)
        {
            ItemIO.Send(Kit.Items[i], writer, true, true);
            writer.Write(aims[i].X);
            writer.Write(aims[i].Y);
            writer.Write(targets[i]);
            writer.Write(swings[i]);
            writer.Write(mountSides[i]);
            writer.Write(swingLength[i]);
        }
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        Kit.Tier = reader.ReadByte();
        Kit.Durability = reader.ReadInt32();
        Kit.RepairTicks = reader.ReadInt32();
        Kit.Mode = (CombatMode)reader.ReadByte();
        Status = (CombatStatus)reader.ReadByte();
        facing = reader.ReadInt32();
        for (int i = 0; i < 2; ++i)
        {
            Kit.Items[i] = ItemIO.Receive(reader, true, true);
            aims[i] = new(reader.ReadSingle(), reader.ReadSingle());
            targets[i] = reader.ReadInt32();
            swings[i] = reader.ReadInt32();
            mountSides[i] = reader.ReadInt32();
            swingLength[i] = reader.ReadSingle();
        }
    }
}
