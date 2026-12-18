using System.Linq;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria;
using VeejaRobotAssistant.Content.Robots.Fishing;
using VeejaRobotAssistant.Content.Robots.Garden;
using VeejaRobotAssistant.Content.Robots.Mining;
using VeejaRobotAssistant.Content.Robots.Woodland;
using SentinelText = VeejaRobotAssistant.Content.Robots.Combat.CombatText;

namespace VeejaRobotAssistant.Common.Commands;

// A development shortcut lets Journey characters research the first remote without gathering materials.
public sealed class RobotAssistantCommand : ModCommand
{
    public override CommandType Type => CommandType.Chat;

    public override string Command => "vjra";

    public override string Usage => "/vjra [help|garden|woodland|fish|seeds|init [garden|woodland]|all|mine|combat [kit|robot|weapon|ammo|chip]|status|s|recall|r|name <name>]";

    public override string Description => SentinelText.Get("CommandDescription");

    public override void Action(CommandCaller caller, string input, string[] args)
    {
        string action = args.Length == 0 ? "garden" : args[0].ToLowerInvariant();
        if (action == "help")
        {
            ShowHelp(caller);
            return;
        }

        if (action is "init" or "all" or "fish" or "mine" or "seeds")
        {
            var kit = (action, args.Length, args.ElementAtOrDefault(1)?.ToLowerInvariant()) switch
            {
                ("init", 1, _) => TestKits.Farming,
                ("init", 2, "garden") => TestKits.Garden,
                ("init", 2, "woodland") => TestKits.Woodland,
                ("all", 1, _) => TestKits.All,
                ("fish", 1, _) => TestKits.Fishing,
                ("mine", 1, _) => TestKits.Mining,
                ("seeds", 1, _) => TestKits.Seeds,
                _ => null
            };
            if (kit is null)
            {
                ShowHelp(caller);
                return;
            }

            if (Main.netMode != NetmodeID.SinglePlayer)
            {
                // Preserve the existing multiplayer behavior of plain init and seeds.
                if (args.Length != 1 || action is not ("init" or "seeds"))
                {
                    caller.Reply(SentinelText.Get("TestSolo"));
                    return;
                }
                foreach (var item in kit)
                    caller.Player.QuickSpawnItem(caller.Player.GetSource_GiftOrReward(), item.Type, item.Stack);
            }
            else if (!TestKits.TryGrant(caller, kit, out _))
                return;

            caller.Reply(SentinelText.Get("KitGranted", "/vjra " + string.Join(" ", args)));
            return;
        }

        if (action == "combat")
        {
            if (args.Length > 2)
            {
                ShowHelp(caller);
                return;
            }

            string choice = args.Length == 1 ? "kit" : args[1].ToLowerInvariant();
            CombatGrantKind? selection = choice switch
            {
                "kit" => CombatGrantKind.Kit,
                "robot" => CombatGrantKind.Robot,
                "weapon" => CombatGrantKind.Weapon,
                "ammo" => CombatGrantKind.Ammo,
                "chip" => CombatGrantKind.Chip,
                _ => null
            };
            if (selection is CombatGrantKind grant)
                CombatSentinelGrant.Grant(caller, grant);
            else
                ShowHelp(caller);
            return;
        }

        if (args.Length >= 2 && action == "name")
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

        if (args.Length == 1 && (action is "status" or "s"))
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

        if (args.Length == 1 && (action is "recall" or "r"))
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

        if (action == "garden" && args.Length <= 1)
        {
            caller.Player.QuickSpawnItem(caller.Player.GetSource_GiftOrReward(), ModContent.ItemType<GardenSentinelRemote>());
            caller.Reply(Language.GetTextValue("Mods.VeejaRobotAssistant.Messages.RemoteGranted"));
        }
        else if (action == "woodland" && args.Length == 1)
        {
            caller.Player.QuickSpawnItem(caller.Player.GetSource_GiftOrReward(), ModContent.ItemType<WoodlandSentinelRemote>());
            caller.Reply(SentinelText.Get("WoodlandGranted"));
        }
        else
        {
            ShowHelp(caller);
        }
    }

    private static void ShowHelp(CommandCaller caller)
    {
        caller.Reply(SentinelText.Get("CommandUsage"));
        caller.Reply(SentinelText.Get("CommandKits"));
        caller.Reply(SentinelText.Get("CommandGarden"));
        caller.Reply(SentinelText.Get("CommandCombat"));
        caller.Reply(MiningStation.Text("Command"));
        caller.Reply(Language.GetTextValue("Mods.VeejaRobotAssistant.Fishing.Command"));
        caller.Reply(SentinelText.Get("CommandSupplies"));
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
