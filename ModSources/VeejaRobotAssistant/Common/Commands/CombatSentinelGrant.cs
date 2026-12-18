#if VEEJA_DEV
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using VeejaRobotAssistant.Content.Robots.Combat;
using SentinelText = VeejaRobotAssistant.Content.Robots.Combat.CombatText;

namespace VeejaRobotAssistant.Common.Commands;

internal enum CombatGrantKind { Kit, Robot, Weapon, Ammo, Chip }

internal static class CombatSentinelGrant
{
    internal static void Grant(CommandCaller caller, CombatGrantKind kind)
    {
        if (Main.netMode != NetmodeID.SinglePlayer)
        {
            caller.Reply(SentinelText.Get("TestSolo"));
            return;
        }

        (int Type, int Stack)[] grant = kind switch
        {
            CombatGrantKind.Kit => TestKits.Combat,
            CombatGrantKind.Robot => [(ModContent.ItemType<CombatFolded>(), 1)],
            CombatGrantKind.Weapon => [(ItemID.WoodenBow, 1)],
            CombatGrantKind.Ammo => [(ItemID.WoodenArrow, 200)],
            CombatGrantKind.Chip => [(ModContent.ItemType<Stabilizer>(), 1)],
            _ => []
        };
        if (grant.Length == 0 || !TestKits.TryGrant(caller, grant, out Item[] items))
            return;

        if (kind == CombatGrantKind.Kit)
            caller.Reply(SentinelText.Get("StarterKitGranted"));
        else if (kind == CombatGrantKind.Robot)
            caller.Reply(SentinelText.Get("ChassisGranted"));
        else
        {
            List<string> labels = new(items.Length);
            foreach (Item item in items)
                labels.Add($"{item.Name} ×{item.stack}");
            caller.Reply(SentinelText.Get("SelectedItemsGranted", string.Join(", ", labels)));
        }
    }
}
#endif
