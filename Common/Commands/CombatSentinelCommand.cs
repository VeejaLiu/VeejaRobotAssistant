using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using VeejaRobotAssistant.Content.Combat;
using SentinelText = VeejaRobotAssistant.Content.Combat.CombatText;

namespace VeejaRobotAssistant.Common.Commands;

public sealed class CombatSentinelCommand : ModCommand
{
    public override CommandType Type => CommandType.Chat;
    public override string Command => "vjcs";
    public override string Usage => "/vjcs [init]";
    public override string Description => SentinelText.Get("CommandDescription");

    public override void Action(CommandCaller caller, string input, string[] args)
    {
        if (args.Length == 0)
            Grant(caller, starterKit: false);
        else if (args.Length == 1 && args[0].Equals("init", StringComparison.OrdinalIgnoreCase))
            Grant(caller, starterKit: true);
        else
            caller.Reply(SentinelText.Get("CommandUsage"));
    }

    internal static void Grant(CommandCaller caller, bool starterKit)
    {
        if (Main.netMode != NetmodeID.SinglePlayer)
        {
            caller.Reply(SentinelText.Get("SoloOnly"));
            return;
        }

        Player player = caller.Player;
        (int Type, int Stack)[] grant = starterKit
            ? [
                (ModContent.ItemType<CombatFolded>(), 1),
                (ItemID.WoodenBow, 1), (ItemID.WoodenArrow, 200),
                (ModContent.ItemType<Stabilizer>(), 1), (ModContent.ItemType<CombatBattery>(), 3),
                (ModContent.ItemType<CombatCharger>(), 1), (ItemID.Wire, 10)
              ]
            : [(ModContent.ItemType<CombatFolded>(), 1)];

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
        caller.Reply(SentinelText.Get(starterKit ? "StarterKitGranted" : "ChassisGranted"));
    }
}
