using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using VeejaRobotAssistant.Common.Commands;
using VeejaRobotAssistant.Content.Robots.Mining;

namespace VeejaRobotAssistant;

internal static partial class Network
{
    internal static void RunMineCommand(CommandCaller caller, string[] input)
    {
        var args = input.Select(a => a.ToLowerInvariant()).ToArray();
        if (args.Length == 1) args = ["mine", "status"];
        if (!ValidMineCommand(args))
        {
            caller.Reply(RobotAssistantCommand.MineUsage);
            return;
        }
        if (Main.netMode == NetmodeID.MultiplayerClient)
            Request(string.Join(' ', args));
        else if (Main.netMode == NetmodeID.SinglePlayer)
            ControlMine(caller.Player, args, caller.Player.selectedItem, caller.Player.selectedItem is >= 0 and < 50);
    }

    private static bool ValidMineCommand(string[] args) => args switch
    {
        ["mine", "status" or "start" or "stop" or "pick" or "unpick" or "stock" or "supply" or "import" or "retry" or "recall"] => true,
        ["mine", "start", ..] when args.Length is 3 or 4 or 6 => args.Skip(2).All(a => int.TryParse(a, out _)),
        ["mine", "take", _, _] or ["mine", "recall", _] => args.Skip(2).All(a => int.TryParse(a, out int n) && n > 0),
        ["mine", "retry", "force"] or ["mine", "upgrade", "movement" or "cargo"] => true,
#if VEEJA_DEV
        ["mine", "upgrade", "max" or "reset"] => Main.netMode == NetmodeID.SinglePlayer,
#endif
        _ => false
    };

    private static void ControlMine(Player p, string[] args, int selected, bool sameStack)
    {
        if (!ValidMineCommand(args)) return;
        var station = MiningStation.Current;
        if (!station.Installed || !p.WithinRange(station.Home, 240))
        {
            Reply(p, Local("Mining.Nearby"));
            return;
        }
        string action = args.ElementAtOrDefault(1) ?? "";
        if (action == "pick" && sameStack && !p.HeldItem.IsAir &&
            station.ExchangePickaxe(ref p.inventory[selected]))
            SyncSlot(p, selected);
        if (action == "unpick" && !station.Pickaxe.IsAir)
        {
            int free = Array.FindIndex(p.inventory, 0, 50, item => item.IsAir);
            if (free < 0) { Reply(p, Local("Mining.RecallNeedsSlot")); return; }
            if (station.ExchangePickaxe(ref p.inventory[free])) SyncSlot(p, free);
        }
        if (action == "start" && !station.HasPickaxe) { Reply(p, Local("Mining.NeedPickaxe")); return; }
        if (action == "start" && !station.Running && !station.AwaitingMiner && station.CheckRoom(false))
        {
            int depth = args.Length > 2 && int.TryParse(args[2], out int d) ? Math.Clamp(d, 10, 2400) : station.Mouth == Point.Zero ? 30 : station.Depth;
            int reach = args.Length > 3 && int.TryParse(args[3], out int r) ? Math.Clamp(r, 5, 500) : station.Mouth == Point.Zero ? 20 : station.Reach;
            Point mouth = station.Mouth == Point.Zero ? station.DefaultMouth : station.Mouth;
            if (args.Length >= 6 && int.TryParse(args[4], out int dx) && int.TryParse(args[5], out int dy))
                mouth = station.Desk + new Point(Math.Clamp(dx, -80, 80), Math.Clamp(dy, -80, 80));
            if (station.MouthMessage(mouth) is NetworkText reason) { Reply(p, reason); return; }
            station.ToggleWork(new(mouth, depth, reach));
        }
#if VEEJA_DEV
        if (action == "upgrade" && args.Length == 3 && args[2] is "max" or "reset")
        {
            if (Main.netMode != NetmodeID.SinglePlayer) return;
            station.SetTestLevels(args[2] == "max");
        }
#endif
        if (action == "upgrade" && args.Length == 3 &&
            Enum.TryParse<MiningStation.Part>(args[2], true, out var part) && Enum.IsDefined(part))
            station.Upgrade(part);
        if (action == "supply" && sameStack && station.CheckRoom(false))
        {
            station.DepositSupply(p.HeldItem);
            SyncSlot(p, p.selectedItem);
        }
        if (action == "import") station.ImportSupplies();
        if (action == "retry" && station.CheckRoom(false)) station.RetryObstacles(args.ElementAtOrDefault(2) == "force");
        if (action == "take" && args.Length == 4 && station.Connected &&
            int.TryParse(args[2], out int row) && row > 0 && row <= station.Supplies.Length &&
            int.TryParse(args[3], out int column))
            Withdraw(p, station.Supplies[row - 1], column);
        if (action == "stock" && station.CheckRoom(false))
        {
            for (int rowIndex = 0; rowIndex < station.Supplies.Length; rowIndex++)
            {
                Item[] rowItems = station.Supplies[rowIndex];
                if (rowItems.Any(item => !item.IsAir))
                    Reply(p, NetworkText.FromFormattable("#{0} · {1}", rowIndex + 1, InventoryList(rowItems)));
            }
            Reply(p, station.StockMessage());
            return;
        }
        if (action == "stop" && (station.Running || station.AwaitingMiner)) station.ToggleWork(station.Selected);
        if (action == "recall" && station.Fleet.Count > 0)
        {
            int miner = station.Fleet.Count;
            if (args.Length > 2 && !int.TryParse(args[2], out miner)) return;
            if (miner > 0 && miner <= station.Fleet.Count) station.Recall(p, station.Fleet[miner - 1]);
        }
        var plan = station.Selected;
        Reply(p, NetworkText.FromFormattable("{0} × {1} · {2} · {3} · {4} {5} · {6} {7} · {8} · {9} {10} · {11} {12}",
            Local("Mining.Robot"), station.Fleet.Count, Local(station.Running ? "Mining.WorkingNow" : "Mining.StoppedNow"),
            Local("Mining.MouthPosition", plan.Site.X, plan.Site.Y), Local("Mining.Depth"), plan.Depth,
            Local("Mining.Reach"), plan.Reach, station.HasPickaxe
                ? Local("Mining.PickStats", NetworkText.FromKey(Lang.GetItemName(station.Pickaxe.type).Key),
                    station.PickPower, station.DigTicks)
                : Local("Mining.NeedPickaxe"),
            Local("Mining.MovementSection"), station.Level(MiningStation.Part.Movement),
            Local("Mining.CargoSection"), station.Level(MiningStation.Part.Cargo)));
    }
}
