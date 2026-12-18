using System.Linq;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria;
using VeejaRobotAssistant.Content.Robots.Garden;
using VeejaRobotAssistant.Content.Robots.Mining;
using SentinelText = VeejaRobotAssistant.Content.Robots.Combat.CombatText;

namespace VeejaRobotAssistant.Common.Commands;

public sealed class RobotAssistantCommand : ModCommand
{
    public override CommandType Type => CommandType.Chat;

    public override string Command => "vjra";

    public override string Usage => "/vjra get <all|robots|garden|woodland|fish|mine|combat|seeds|chips|upgrade|full> | /vjra help";

    public override string Description => SentinelText.Get("CommandDescription");

    public override void Action(CommandCaller caller, string input, string[] args)
    {
        string action = args.FirstOrDefault()?.ToLowerInvariant() ?? "help";
        if (action == "get")
        {
            if (Main.netMode != NetmodeID.SinglePlayer)
            {
                caller.Reply(SentinelText.Get("TestSolo"));
                return;
            }

            string? target = args.ElementAtOrDefault(1)?.ToLowerInvariant();
            if (target == "combat" && args.Length is 2 or 3)
            {
                CombatGrantKind? kind = (args.ElementAtOrDefault(2)?.ToLowerInvariant() ?? "kit") switch
                {
                    "kit" => CombatGrantKind.Kit,
                    "robot" => CombatGrantKind.Robot,
                    "weapon" => CombatGrantKind.Weapon,
                    "ammo" => CombatGrantKind.Ammo,
                    "chip" => CombatGrantKind.Chip,
                    _ => null
                };
                if (kind.HasValue)
                    CombatSentinelGrant.Grant(caller, kind.Value);
                else
                    ShowHelp(caller);
                return;
            }

            var kit = (args.Length == 2 ? target : null) switch
            {
                "all" => TestKits.All,
                "robots" => TestKits.Robots,
                "garden" => TestKits.Garden,
                "woodland" => TestKits.Woodland,
                "fish" => TestKits.Fishing,
                "mine" => TestKits.Mining,
                "seeds" => TestKits.Seeds,
                "chips" => TestKits.Chips,
                "upgrade" => TestKits.Upgrade,
                "full" => TestKits.Full,
                _ => null
            };
            if (kit is null)
                ShowHelp(caller);
            else if (TestKits.TryGrant(caller, kit, out _))
                caller.Reply(SentinelText.Get("KitGranted", "/vjra get " + target));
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

        ShowHelp(caller);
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
