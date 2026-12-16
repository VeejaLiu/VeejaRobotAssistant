using System;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Common;
using VeejaRobotAssistant.Content.Robots.Combat;
using VeejaRobotAssistant.Content.Robots.Mining;
using Op = VeejaRobotAssistant.VeejaRobotAssistant.PacketType;
using VeejaRobotAssistant.Content.Robots.Fishing;
using VeejaRobotAssistant.Content.Robots.Garden;
using VeejaRobotAssistant.Content.Robots.Shared;

namespace VeejaRobotAssistant;

public sealed class RobotCommand : ModCommand
{
    public override CommandType Type => CommandType.Chat;
    public override string Command => "robot";
    public override string Usage => "/robot [NPC] status|area|put|take|gear|mode|range|priority|recall|upgrade|cargo|repair|name|move|size|plant; /robot mine start|stop|pick|unpick|status|stock|supply|take|import|upgrade|retry|recall";
    public override void Action(CommandCaller caller, string input, string[] args)
    {
        if (Main.netMode != NetmodeID.MultiplayerClient || args.Length == 0)
        {
            caller.Reply(Usage);
            return;
        }
        // Work area visibility is a local display preference.
        if (args.Length == 2 && args[1] == "area" && int.TryParse(args[0], out int index))
        {
            if ((uint)index < Main.maxNPCs && Main.npc[index] is { active: true, ModNPC: IStorageRobot robot })
                robot.ToggleWorkArea();
            return;
        }
        Network.Request(string.Join(' ', args));
    }
}

internal static class Network
{
    private static ModPacket Packet(Op op)
    {
        var packet = ModContent.GetInstance<VeejaRobotAssistant>().GetPacket();
        packet.Write((byte)op);
        return packet;
    }

    internal static void RequestDeploy(Player player)
    {
        var packet = Packet(Op.DeployRobot);
        packet.Write((byte)player.selectedItem);
        packet.Write(player.HeldItem.type);
        packet.Send();
    }

    internal static void Request(string command)
    {
        var packet = Packet(Op.Control);
        packet.Write(command);
        Player player = Main.LocalPlayer;
        packet.Write((byte)player.selectedItem);
        packet.Write(player.HeldItem.type);
        packet.Write(player.HeldItem.stack);
        packet.Write((int)player.HeldItem.prefix);
        packet.Send();
    }

    internal static void Console(Point desk)
    {
        var packet = Packet(Op.Console);
        packet.Write(desk.X);
        packet.Write(desk.Y);
        packet.Send();
    }

    // Vanilla ignores equipment echoes for the local character on non-SSC worlds.
    internal static void SyncSlot(Player p, int slot)
    {
        if (Main.netMode != NetmodeID.Server) return;
        var packet = Packet(Op.Slot);
        packet.Write((byte)slot);
        ItemIO.Send(p.inventory[slot], packet, true, true);
        packet.Send(p.whoAmI);
        NetMessage.SendData(MessageID.SyncEquipment, -1, p.whoAmI, number: p.whoAmI, number2: slot);
    }

    internal static void ReceiveSlot(BinaryReader reader)
    {
        int slot = reader.ReadByte();
        if (slot < 58) Main.LocalPlayer.inventory[slot] = ItemIO.Receive(reader, true, true);
    }

    // Send keys and parameters. Each player resolves the reply in their own language.
    private static NetworkText Local(string key, params object[] args) =>
        NetworkText.FromKey("Mods.VeejaRobotAssistant." + key, args);

    private static void Reply(Player p, NetworkText text) =>
        ChatHelper.SendChatMessageToClient(text, Color.LightGreen, p.whoAmI);

    private static NetworkText InventoryList(Item[] bag)
    {
        var slots = bag.Select((item, i) => (item, i)).Where(slot => !slot.item.IsAir).ToArray();
        if (slots.Length == 0) return NetworkText.FromLiteral("");
        string format = string.Join(", ", slots.Select((slot, n) =>
            $"{slot.i + 1}:{{{n}}}×{slot.item.stack}"));
        return NetworkText.FromFormattable(format, slots.Select(slot =>
            NetworkText.FromKey(Lang.GetItemName(slot.item.type).Key)).ToArray());
    }

    // Only the server moves whole stacks. Concurrent requests recheck the source
    // and a full inventory leaves the original stack in place.
    private static void Withdraw(Player player, Item[] source, int number)
    {
        if (number <= 0 || number > source.Length || source[number - 1].IsAir) return;
        int free = Array.FindIndex(player.inventory, 0, 50, item => item.IsAir);
        if (free < 0) return;
        player.inventory[free] = source[number - 1];
        source[number - 1] = new();
        SyncSlot(player, free);
    }

    internal static void Deploy(Player p, int slot)
    {
        Item item = p.inventory[slot];
        switch (item.ModItem)
        {
            case IRobotRemote remote:
                remote.Deploy(p);
                return;
            case CombatFolded combat:
                if (combat.Deploy(p)) SyncSlot(p, slot);
                break;
            case MiningRemote miner:
                string? error = miner.Install(MiningStation.Current, p);
                if (error == null) item.TurnToAir();
                else Reply(p, Local("Mining." + error));
                SyncSlot(p, slot);
                break;
        }
    }

    internal static void Control(Player p, BinaryReader reader, Op op)
    {
        var station = MiningStation.Current;
        if (op == Op.Console)
        {
            Point desk = new(reader.ReadInt32(), reader.ReadInt32());
            if (!WorldGen.InWorld(desk.X, desk.Y, 10) || !p.WithinRange(desk.ToWorldCoordinates(), 240)) return;
            Tile t = Main.tile[desk.X, desk.Y];
            if (!MiningControlTile.IsComputer(t) || t.TileFrameX != 0 || t.TileFrameY != 0) return;
            Reply(p, station.Connect(desk) ? NetworkText.FromLiteral("/robot mine start | stop | recall") : Local("Mining.Repair"));
            return;
        }

        string command = reader.ReadString();
        if (command.Length > 96) return;
        // Refuse a stale deposit if the player has already changed the hotbar
        // selection or moved the stack before the server processes the request.
        int selected = reader.ReadByte();
        int type = reader.ReadInt32();
        int count = reader.ReadInt32();
        int prefix = reader.ReadInt32();
        bool sameStack = selected < 50 && selected == p.selectedItem &&
            type == p.HeldItem.type && count == p.HeldItem.stack && prefix == p.HeldItem.prefix;
        string[] args = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (args.Length == 0) return;
        if (args[0] == "mine")
        {
            if (!station.Installed || !p.WithinRange(station.Home, 240)) return;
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
            Reply(p, NetworkText.FromFormattable("{0} × {1} · {2} · {3} · {4} {5} · {6} {7} · {8}",
                Local("Mining.Robot"), station.Fleet.Count, Local(station.Running ? "Mining.WorkingNow" : "Mining.StoppedNow"),
                Local("Mining.MouthPosition", plan.Site.X, plan.Site.Y), Local("Mining.Depth"), plan.Depth,
                Local("Mining.Reach"), plan.Reach, station.HasPickaxe
                    ? Local("Mining.PickStats", NetworkText.FromKey(Lang.GetItemName(station.Pickaxe.type).Key),
                        station.PickPower, station.DigTicks)
                    : Local("Mining.NeedPickaxe")));
            return;
        }

        int i = int.TryParse(args[0], out int id) ? 1 : 0;
        var npc = Main.npc.Where(n => n.active && n.ModNPC is IStorageRobot or CombatSentinel &&
            (i == 0 || n.whoAmI == id) && p.WithinRange(n.Center, 320))
            .OrderBy(n => p.DistanceSQ(n.Center)).FirstOrDefault();
        if (npc == null) { Reply(p, Local("Messages.NoRobotNearby", 20)); return; }
        string verb = args.ElementAtOrDefault(i) ?? "status";
        string value = args.ElementAtOrDefault(i + 1) ?? "";
        int number = int.TryParse(value, out int v) ? v : 0;
        int other = int.TryParse(args.ElementAtOrDefault(i + 2), out int y) ? y : 0;
        var worker = npc.ModNPC as IStorageRobot;
        var combat = npc.ModNPC as CombatSentinel;
        var fish = worker as FishingSentinelRobot;
        Item[] slots = worker?.InventoryItems ?? combat!.Kit.Items;
        int slot = p.selectedItem;
        if (slot < 0 || slot >= 50) return;
        Item held = p.inventory[slot];
        switch (verb)
        {
            case "recall":
                if (combat != null) combat.Recall(p);
                else worker?.PackUp(p.GetSource_GiftOrReward());
                return;
            case "put" when sameStack && !held.IsAir && !held.favorited && held.ModItem is not (IRobotRemote or CombatFolded or MiningRemote):
                if (fish != null && (held.fishingPole > 0 || held.bait > 0)) fish.Tackle.Deposit(held);
                else if (combat != null)
                {
                    int target = -1;
                    for (int j = 0; j < CombatLoadout.BackpackStart; j++)
                        if (slots[j].IsAir && combat.Kit.Accepts(j, held)) { target = j; break; }
                    if (target >= 0) { slots[target] = held; p.inventory[slot] = new(); }
                    else combat.Kit.Deposit(ref p.inventory[slot]);
                }
                else InventoryTransfer.Store(slots, held);
                if (held.stack <= 0) held.TurnToAir();
                SyncSlot(p, slot);
                break;
            case "gear" when fish != null:
            case "take":
                if (verb == "gear") slots = fish!.Tackle.Slots;
                if (fish != null && value == "all")
                {
                    for (int n = 1; n <= slots.Length; n++) Withdraw(p, slots, n);
                }
                else Withdraw(p, slots, number);
                combat?.ClampVitals();
                slots = worker?.InventoryItems ?? combat!.Kit.Items;
                break;
            case "range" when combat != null && number is >= 6 and <= 40:
                combat.Kit.PatrolTiles = number;
                break;
            case "mode" when combat != null && value is "escort" or "guard" or "patrol":
                combat.Kit.Mode = Enum.Parse<CombatMode>(value, true);
                combat.FollowName = p.name;
                combat.Reanchor();
                break;
            case "cargo" when worker != null: worker.UpgradeCargo(p, worker.CargoLevel); break;
            case "priority" when combat != null && value is "nearest" or "strongest" or "boss":
                combat.Kit.Priority = Enum.Parse<TargetPriority>(value, true);
                break;
            case "name" when value.Length is > 0 and <= 24: worker?.Rename(value); break;
            case "move": worker?.MoveWorkArea(Math.Clamp(number, -1, 1), Math.Clamp(other, -1, 1)); break;
            case "size": worker?.AdjustWorkAreaSize(Math.Clamp(number, -1, 1), Math.Clamp(other, -1, 1)); break;
            case "plant" when worker is GardenSentinelRobot garden && value is "same" or "auto": garden.SetReplantInPlace(value == "same"); break;
            case "repair": worker?.Repair(p); break;
            case "upgrade":
                if (worker != null) worker.UpgradeMovement(p, worker.MovementLevel);
                else combat?.Upgrade(p);
                break;
        }
        npc.netUpdate = true;
        slots = worker?.InventoryItems ?? combat!.Kit.Items;
        NetworkText name = worker != null && !string.IsNullOrWhiteSpace(worker.CustomName)
            ? NetworkText.FromLiteral(worker.CustomName)
            : NetworkText.FromKey(Lang.GetNPCName(npc.type).Key);
        NetworkText settings = worker != null
            ? NetworkText.FromFormattable("{0} · {1}/{2}", worker.ActivityMessage(), RobotCargo.Used(slots), slots.Length)
            :
            NetworkText.FromFormattable("{0} · {1} · {2}",
                Local("Combat." + combat!.Kit.Mode), Local("Combat." + combat.Kit.Priority),
                Local("Combat.Range", combat.Kit.PatrolTiles));
        NetworkText gear = fish == null ? NetworkText.FromLiteral("") :
            NetworkText.FromFormattable(" | {0} {1}", Local("UI.TabTackle"), InventoryList(fish.Tackle.Slots));
        Reply(p, NetworkText.FromFormattable("#{0} {1} {2} {3}{4}", npc.whoAmI, name, settings, InventoryList(slots), gear));
    }
}
