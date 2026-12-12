using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using VeejaRobotAssistant.Content.Items;
using VeejaRobotAssistant.Content.NPCs;

namespace VeejaRobotAssistant.Common.Commands;

// A development shortcut lets Journey characters research the first remote without gathering materials.
public sealed class RobotAssistantCommand : ModCommand
{
    private static readonly int[] HerbSeeds =
    {
        ItemID.DaybloomSeeds,
        ItemID.MoonglowSeeds,
        ItemID.BlinkrootSeeds,
        ItemID.DeathweedSeeds,
        ItemID.WaterleafSeeds,
        ItemID.FireblossomSeeds,
        ItemID.ShiverthornSeeds
    };

    public override CommandType Type => CommandType.Chat;

    public override string Command => "vjgs";

    public override string Usage => "/vjgs [s|r|seeds|init|combat|name <name>]";

    public override string Description => "Gives the remote, seeds, a test kit (combat for the combat kit), status, packs up, or names a robot.";

    public override void Action(CommandCaller caller, string input, string[] args)
    {
        if (args.Length == 1 && args[0].Equals("combat", System.StringComparison.OrdinalIgnoreCase))
        {
            CombatSentinelCommand.Grant(caller, starterKit: true);
            return;
        }

        if (args.Length >= 2 && args[0].Equals("name", System.StringComparison.OrdinalIgnoreCase))
        {
            GardenSentinelRobot? robot = FindNearestRobot(caller.Player);
            if (robot is null)
            {
                caller.Reply(Language.GetTextValue("Mods.VeejaRobotAssistant.Messages.NoRobot"));
                return;
            }

            string name = string.Join(" ", args.Skip(1)).Trim();
            if (name.Length > 20)
                name = name[..20];
            robot.Rename(name);
            // In multiplayer the rename is applied server-side, so reply with the requested name.
            caller.Reply(Language.GetTextValue("Mods.VeejaRobotAssistant.Messages.RobotRenamed", name));
            return;
        }

        if (args.Length == 1 && args[0].Equals("s", System.StringComparison.OrdinalIgnoreCase))
        {
            int index = NPC.FindFirstNPC(ModContent.NPCType<GardenSentinelRobot>());
            if (index < 0)
            {
                caller.Reply(Language.GetTextValue("Mods.VeejaRobotAssistant.Messages.NoRobot"));
                return;
            }

            caller.Reply(((GardenSentinelRobot)Main.npc[index].ModNPC).GetStatusText());
            return;
        }

        if (args.Length == 1 && args[0].Equals("r", System.StringComparison.OrdinalIgnoreCase))
        {
            int index = NPC.FindFirstNPC(ModContent.NPCType<GardenSentinelRobot>());
            if (index < 0)
            {
                caller.Reply(Language.GetTextValue("Mods.VeejaRobotAssistant.Messages.NoRobot"));
                return;
            }

            ((GardenSentinelRobot)Main.npc[index].ModNPC).PackUp(caller.Player.GetSource_GiftOrReward());
            caller.Reply(Language.GetTextValue("Mods.VeejaRobotAssistant.Messages.RobotPacked"));
            return;
        }

        if (args.Length == 1 && args[0].Equals("seeds", System.StringComparison.OrdinalIgnoreCase))
        {
            foreach (int seedType in HerbSeeds)
                caller.Player.QuickSpawnItem(caller.Player.GetSource_GiftOrReward(), seedType, 25);

            caller.Reply(Language.GetTextValue("Mods.VeejaRobotAssistant.Messages.SeedsGranted"));
            return;
        }

        if (args.Length == 1 && args[0].Equals("init", System.StringComparison.OrdinalIgnoreCase))
        {
            caller.Player.QuickSpawnItem(caller.Player.GetSource_GiftOrReward(), ModContent.ItemType<GardenSentinelRemote>());
            caller.Player.QuickSpawnItem(caller.Player.GetSource_GiftOrReward(), ModContent.ItemType<WoodlandSentinelRemote>());
            foreach (int seedType in HerbSeeds)
                caller.Player.QuickSpawnItem(caller.Player.GetSource_GiftOrReward(), seedType, 25);
            caller.Player.QuickSpawnItem(caller.Player.GetSource_GiftOrReward(), ItemID.Acorn, 50);
            caller.Player.QuickSpawnItem(caller.Player.GetSource_GiftOrReward(), ItemID.ClayPot, 50);
            caller.Player.QuickSpawnItem(caller.Player.GetSource_GiftOrReward(), ItemID.DirtRod);
            caller.Reply(Language.GetTextValue("Mods.VeejaRobotAssistant.Messages.TestKitGranted"));
            return;
        }

        caller.Player.QuickSpawnItem(caller.Player.GetSource_GiftOrReward(), ModContent.ItemType<GardenSentinelRemote>());
        caller.Reply(Language.GetTextValue("Mods.VeejaRobotAssistant.Messages.RemoteGranted"));
    }

    private static GardenSentinelRobot? FindNearestRobot(Player player)
    {
        GardenSentinelRobot? nearest = null;
        float bestDistance = 16f * 16f * 12f * 12f;
        foreach (NPC npc in Main.npc)
        {
            if (!npc.active || npc.ModNPC is not GardenSentinelRobot robot)
                continue;
            float distance = Microsoft.Xna.Framework.Vector2.DistanceSquared(player.Center, npc.Center);
            if (distance < bestDistance)
            {
                nearest = robot;
                bestDistance = distance;
            }
        }
        return nearest;
    }
}
