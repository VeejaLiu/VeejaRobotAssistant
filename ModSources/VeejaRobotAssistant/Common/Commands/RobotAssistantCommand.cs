using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using VeejaRobotAssistant.Content.Robots.Mining;
using SentinelText = VeejaRobotAssistant.Content.Robots.Combat.CombatText;
using VeejaRobotAssistant.Content.Robots.Fishing;
using VeejaRobotAssistant.Content.Robots.Garden;
using VeejaRobotAssistant.Content.Robots.Woodland;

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

    public override string Command => "vjra";

    public override string Usage => "/vjra [help|garden|woodland|fish|seeds|init|mine|combat [kit|robot|weapon|ammo|chip]|status|s|recall|r|name <name>]";

    public override string Description => SentinelText.Get("CommandDescription");

    public override void Action(CommandCaller caller, string input, string[] args)
    {
        string action = args.Length == 0 ? "garden" : args[0].ToLowerInvariant();
        if (action == "help")
        {
            ShowHelp(caller);
            return;
        }

        if (action == "fish" && args.Length == 1)
        {
            if (Main.netMode != NetmodeID.SinglePlayer)
            {
                caller.Reply(Language.GetTextValue("Mods.VeejaRobotAssistant.Fishing.Solo"));
                return;
            }
            var source = caller.Player.GetSource_Misc("FishingTest");
            caller.Player.QuickSpawnItem(source, ModContent.ItemType<FishingSentinelRemote>());
            caller.Player.QuickSpawnItem(source, ItemID.ReinforcedFishingPole);
            caller.Player.QuickSpawnItem(source, ItemID.EnchantedNightcrawler, 50);
            return;
        }

        if (action == "mine" && args.Length == 1)
        {
            if (Main.netMode != NetmodeID.SinglePlayer)
            {
                caller.Reply(MiningStation.Text("Solo"));
                return;
            }
            var source = caller.Player.GetSource_Misc("MiningTest");
            caller.Player.QuickSpawnItem(source, ModContent.ItemType<MiningComputer>());
            for (int i = 0; i < 3; i++)
                caller.Player.QuickSpawnItem(source, ModContent.ItemType<MiningRemote>());
            caller.Player.QuickSpawnItem(source, ItemID.Wood, 200);
            caller.Player.QuickSpawnItem(source, ItemID.Rope, 200);
            caller.Player.QuickSpawnItem(source, ItemID.Torch, 80);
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

        if (args.Length == 1 && action == "seeds")
        {
            foreach (int seedType in HerbSeeds)
                caller.Player.QuickSpawnItem(caller.Player.GetSource_GiftOrReward(), seedType, 25);

            caller.Reply(Language.GetTextValue("Mods.VeejaRobotAssistant.Messages.SeedsGranted"));
            return;
        }

        if (args.Length == 1 && action == "init")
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
