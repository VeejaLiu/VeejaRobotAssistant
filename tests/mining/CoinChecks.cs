using System;
using System.Linq;
using Terraria;
using Terraria.ID;
using VeejaRobotAssistant.Common;
using VeejaRobotAssistant.Content.Robots.Combat;

namespace VeejaRobotAssistant.Content.Robots.Mining;

public sealed partial class MiningStation
{
    private static void CheckCoins()
    {
        static void Check(bool ok, string name)
        {
            if (!ok) throw new Exception("coin storage: " + name);
        }

        static long Value(Item item) => item.IsAir ? 0 : item.stack * (item.type switch
        {
            ItemID.CopperCoin => 1L,
            ItemID.SilverCoin => 100L,
            ItemID.GoldCoin => 10000L,
            ItemID.PlatinumCoin => 1000000L,
            _ => 0L
        });

        Item[] cargo = [new(ItemID.CopperCoin, 99), new(ItemID.SilverCoin, 99), new(ItemID.GoldCoin, 99)];
        var copper = new Item(ItemID.CopperCoin);
        InventoryTransfer.StoreCargo(cargo, copper);
        Check(copper.IsAir && cargo.Count(i => !i.IsAir) == 1 && cargo.Sum(Value) == 1000000 &&
            cargo.Any(i => i.type == ItemID.PlatinumCoin), "three carries in full cargo");

        var miner = new Miner { Cargo = [new(ItemID.GoldCoin, 99)] };
        var gold = new Item(ItemID.GoldCoin, 2);
        Stow(miner, gold);
        Check(gold.stack == 1 && miner.Cargo[0].type == ItemID.PlatinumCoin &&
            miner.Cargo[0].stack == 1, "miner leaves unaccepted coin at source");
        miner.Cargo = [miner.Cargo[0], new Item()];
        Stow(miner, gold);
        Check(gold.IsAir && miner.Cargo.Sum(Value) == 1010000, "retry remainder");

        // A modded stack limit can allow more than 100 gold in one slot.
        Item large = new(ItemID.GoldCoin, 99) { maxStack = 9999 };
        cargo = [large];
        InventoryTransfer.StoreCargo(cargo, new Item(ItemID.GoldCoin, 2));
        Check(cargo[0].type == ItemID.GoldCoin && cargo[0].stack == 101, "no change slot");

        var kit = new CombatLoadout();
        int start = CombatLoadout.BackpackStart;
        kit.Items[0] = new Item(ItemID.SilverCoin, 99);
        var silver = new Item(ItemID.SilverCoin, 100);
        Check(kit.Deposit(ref silver) && silver.IsAir && kit.Items[0].stack == 99 &&
            kit.Items[start].type == ItemID.GoldCoin, "equipment isolated");
        for (int i = start + 1; i < kit.Items.Length; i++) kit.Items[i] = new Item(ItemID.StoneBlock);
        kit.Items[start].stack = kit.Items[start].maxStack - 2;
        gold = new Item(ItemID.GoldCoin, 5);
        long before = kit.Items.Sum(Value) + Value(gold);
        Check(kit.StoreLoot(gold) == 2 && gold.stack == 3 && kit.Items.Sum(Value) + Value(gold) == before, "partial");
        Check(kit.StoreLoot(gold) == 0 && gold.stack == 3, "full");

        var platinum = new Item(ItemID.PlatinumCoin);
        platinum.stack = platinum.maxStack;
        Item favorite = new(ItemID.SilverCoin, 99) { favorited = true };
        cargo = [platinum, new Item(), favorite];
        InventoryTransfer.StoreCargo(cargo, new Item(ItemID.GoldCoin, 100));
        Check(cargo[1].type == ItemID.PlatinumCoin && cargo[1].stack == 1 &&
            ReferenceEquals(cargo[2], favorite) && favorite.stack == 99, "platinum overflow and favorite");

        int[] types = [ItemID.CopperCoin, ItemID.SilverCoin, ItemID.GoldCoin, ItemID.PlatinumCoin];
        var random = new Random(47);
        Item Stack()
        {
            Item item = new(types[random.Next(4)]);
            item.stack = random.Next(1, item.maxStack + 1);
            return item;
        }
        for (int n = 0; n < 500; n++)
        {
            cargo = Empty(random.Next(1, 21));
            for (int i = 0; i < cargo.Length; i++)
                if (random.Next(4) != 0) cargo[i] = Stack();
            var incoming = Stack();
            before = cargo.Sum(Value) + Value(incoming);
            var baseline = incoming.Clone();
            InventoryTransfer.Store(cargo.Select(i => i.Clone()).ToArray(), baseline);
            InventoryTransfer.StoreCargo(cargo, incoming);
            Check(incoming.stack == baseline.stack && cargo.Sum(Value) + Value(incoming) == before &&
                cargo.All(i => i.IsAir || i.stack <= i.maxStack), $"conservation {n}");
        }
        Console.WriteLine("checked robot coin carries, capacity, leftovers and 500 conserved deposits");
    }
}
