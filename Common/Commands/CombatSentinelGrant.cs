using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using VeejaRobotAssistant.Content.Combat;
using SentinelText = VeejaRobotAssistant.Content.Combat.CombatText;

namespace VeejaRobotAssistant.Common.Commands;

internal enum CombatGrantKind { Kit, Robot, Weapon, Ammo, Power, Chip }

internal static class CombatSentinelGrant
{
    internal static void Grant(CommandCaller caller, CombatGrantKind kind)
    {
        if (Main.netMode != NetmodeID.SinglePlayer)
        {
            caller.Reply(SentinelText.Get("SoloOnly"));
            return;
        }

        Player player = caller.Player;
        (int Type, int Stack)[] grant = kind switch
        {
            CombatGrantKind.Kit => [
                (ModContent.ItemType<CombatFolded>(), 1),
                (ItemID.WoodenBow, 1), (ItemID.WoodenArrow, 200),
                (ModContent.ItemType<Stabilizer>(), 1), (ModContent.ItemType<CombatBattery>(), 3),
                (ModContent.ItemType<CombatCharger>(), 1), (ItemID.Wire, 10)
            ],
            CombatGrantKind.Robot => [(ModContent.ItemType<CombatFolded>(), 1)],
            CombatGrantKind.Weapon => [(ItemID.WoodenBow, 1)],
            CombatGrantKind.Ammo => [(ItemID.WoodenArrow, 200)],
            CombatGrantKind.Power => [
                (ModContent.ItemType<CombatBattery>(), 3), (ModContent.ItemType<CombatCharger>(), 1), (ItemID.Wire, 10)
            ],
            CombatGrantKind.Chip => [(ModContent.ItemType<Stabilizer>(), 1)],
            _ => []
        };
        if (grant.Length == 0)
            return;

        // All or nothing, never spill the kit onto the ground.
        List<int> freeSlots = new(grant.Length);
        for (int slot = 0; slot < 50 && freeSlots.Count < grant.Length; slot++)
            if (player.inventory[slot].IsAir)
                freeSlots.Add(slot);
        if (freeSlots.Count < grant.Length)
        {
            caller.Reply(SentinelText.Get("CommandInventoryFull", grant.Length));
            return;
        }

        Item[] items = new Item[grant.Length];
        for (int i = 0; i < grant.Length; i++)
        {
            items[i] = new Item();
            items[i].SetDefaults(grant[i].Type);
            items[i].stack = grant[i].Stack;
        }
        for (int i = 0; i < grant.Length; i++)
            player.inventory[freeSlots[i]] = items[i];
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
