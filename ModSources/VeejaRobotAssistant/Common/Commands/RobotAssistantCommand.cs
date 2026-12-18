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

    internal const string MineUsage = "/vjra mine status | start [depth reach [dx dy]] | stop | pick | unpick | stock | supply | take <row> <column> | import | upgrade movement|cargo | retry [force] | recall [n]";

    public override string Command => "vjra";

#if VEEJA_DEV
    public override string Usage => "/vjra get <all|robots|garden|woodland|fish|mine|combat|seeds|chips|upgrade|full> | /vjra help | " + MineUsage;

    public override string Description => SentinelText.Get("CommandDescription");

#else
    public override string Usage => "/vjra status | recall | name <name> | help | " + MineUsage;
    public override string Description => SentinelText.Get("CommandGarden");

#endif
    public override void Action(CommandCaller caller, string input, string[] args)
    {
        if (args.FirstOrDefault()?.ToLowerInvariant() == "mine")
        {
            Network.RunMineCommand(caller, args);
            return;
        }
        string action = args.FirstOrDefault()?.ToLowerInvariant() ?? "help";
#if VEEJA_DEV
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

            var kit = target == "mine" ? TestKits.Mining(args.Select(a => a.ToLowerInvariant()).ToArray()) : (args.Length == 2 ? target : null) switch
            {
                "all" => TestKits.All,
                "robots" => TestKits.Robots,
                "garden" => TestKits.Garden,
                "woodland" => TestKits.Woodland,
                "fish" => TestKits.Fishing,
                "seeds" => TestKits.Seeds,
                "chips" => TestKits.Chips,
                "upgrade" => TestKits.Upgrade,
                "full" => TestKits.Full,
                _ => null
            };
            if (kit is null)
                ShowHelp(caller);
            else if (TestKits.TryGrant(caller, kit, out _))
                caller.Reply(SentinelText.Get("KitGranted", "/vjra " + string.Join(" ", args)));
            return;
        }

#endif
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
        caller.Reply(SentinelText.Get("CommandGarden"));
        caller.Reply(MineUsage);
#if VEEJA_DEV
        caller.Reply(SentinelText.Get("CommandUsage"));
        caller.Reply(SentinelText.Get("CommandKits"));
        caller.Reply(SentinelText.Get("CommandCombat"));
        caller.Reply(MiningStation.Text("Command"));
        caller.Reply("/vjra get mine robot [1–50] | computer | pick | supplies");
        caller.Reply("/vjra mine upgrade max | reset");
        caller.Reply(Language.GetTextValue("Mods.VeejaRobotAssistant.Fishing.Command"));
        caller.Reply(SentinelText.Get("CommandSupplies"));
#endif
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
