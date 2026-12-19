using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using VeejaRobotAssistant.Content.Robots.Combat;

internal static class CombatLootChecks
{
    public static void Run()
    {
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("combat loot: " + label);
        }
        var kit = new CombatLoadout();
        int first = CombatLoadout.BackpackStart;
        var stack = new Item(ItemID.Gel, 15);
        for (int i = first; i < kit.Items.Length; i++) kit.Items[i] = new Item(ItemID.StoneBlock);
        Check(kit.StoreLoot(stack) == 0 && stack.stack == 15, "full");
        kit.Items[first] = new Item(ItemID.Gel, stack.maxStack - 4);
        Check(kit.StoreLoot(stack) == 4 && stack.stack == 11 && kit.Items[first].stack == stack.maxStack, "partial");
        Check(kit.Items[0].IsAir, "equipment reserved");
        kit.AutoLoot = false;
        var saved = new TagCompound();
        kit.Save(saved);
        var restored = CombatLoadout.Load(saved);
        Check(!restored.AutoLoot && restored.Items[first].stack == stack.maxStack, "restore");
        saved.Remove("autoLoot");
        Check(CombatLoadout.Load(saved).AutoLoot, "old save");

        var hook = ModContent.GetInstance<CombatLoot>();
        NPC robot = Main.npc[0];
        robot.SetDefaults(ModContent.NPCType<CombatSentinel>());
        robot.active = true;
        var ai = (CombatSentinel)robot.ModNPC;
        ai.Deploy(new CombatLoadout(), new Vector2(5000, 2000));
        var source = new EntitySource_Loot(new NPC { friendly = false });
        int index = Item.NewItem(source, robot.Hitbox, ItemID.Gel, 12, noBroadcast: true);
        Item drop = Main.item[index];
        drop.Center = robot.Center - new Vector2(180, 0);
        drop.velocity = Vector2.Zero;
        ulong start = Main.GameUpdateCount;
        void Step(int frame) => hook.UpdateDrop(drop, start + (ulong)frame);
        for (int i = 0; i < 30; i++) Step(i);
        Check(drop.velocity == Vector2.Zero, "grace");
        ai.Kit.AutoLoot = false;
        for (int i = 30; i < 42; i++) Step(i);
        Check(drop.velocity == Vector2.Zero, "disabled");
        ai.Kit.AutoLoot = true;
        Tile wall = Main.tile[307,125];
        wall.HasTile = true;
        wall.TileType = TileID.Stone;
        for (int i = 42; i < 54; i++) Step(i);
        Check(drop.velocity == Vector2.Zero, "wall");
        wall.ClearEverything();
        Main.player[0].active = true;
        Main.player[0].Center = drop.Center;
        for (int i = 54; i < 66; i++) Step(i);
        Check(drop.velocity == Vector2.Zero, "player priority");
        Main.player[0].active = false;
        NPC second = Main.npc[1];
        second.SetDefaults(robot.type);
        second.active = true;
        var otherAI = (CombatSentinel)second.ModNPC;
        otherAI.Deploy(new CombatLoadout(), drop.Center - new Vector2(200, 0));
        for (int i = 66; i < 130 && drop.active; i++)
        {
            Step(i);
            Check(drop.velocity.Length() <= 10.01f, "speed");
            if (i == 73) second.Center = drop.Center;
            drop.position += drop.velocity;
        }
        Check(!drop.active && ai.Kit.Items[first].stack == 12, $"pickup active={drop.active} reserved={drop.playerIndexTheItemIsReservedFor} grab={drop.noGrabDelay} eligible={ai.CanCollect(drop)}");
        Check(otherAI.Kit.Items[first].IsAir, "collector lock");
        second.active = false;
        int other = Item.NewItem(new EntitySource_Parent(Main.player[0]), robot.Hitbox, ItemID.Gel, 9, noBroadcast: true);
        for (int i = 130; i < 144; i++) hook.UpdateDrop(Main.item[other], start + (ulong)i);
        Check(Main.item[other].active && ai.Kit.Items[first].stack == 12, "non-loot");
        Main.item[other].TurnToAir();
        foreach (int type in new[] { ItemID.Heart, ItemID.Star, ItemID.KingSlimeBossBag })
        {
            int slot = Item.NewItem(source, robot.Hitbox, type, noBroadcast: true);
            Item excluded = Main.item[slot];
            for (int i = 150; i < 162; i++) hook.UpdateDrop(excluded, start + (ulong)i);
            Check(excluded.active, $"protected pickup {type}");
            excluded.TurnToAir();
        }
        ai.Kit.Mode = CombatMode.Guard;
        Vector2 home = robot.Center;
        Item Place(float x, float y)
        {
            Item item = Main.item[Item.NewItem(source, robot.Hitbox, ItemID.Gel, 1, noBroadcast: true)];
            item.Center = home + new Vector2(x, y);
            item.velocity = Vector2.Zero;
            return item;
        }
        Item near = Place(420, 0), far = Place(480, 360), outside = Place(670, 0);
        bool back = false, earlyTurn = false;
        for (ulong i = 200; i < 800; i++)
        {
            var before = robot.velocity;
            bool sweeping = ai.SweepLoot(Main.player[0], home, false, start + i);
            if (i == 200)
            {
                Check(sweeping && robot.velocity.X > 0 && robot.velocity.Y == 0, "nearest first");
                Check(!CombatLoot.CanSeek(near, otherAI, start + i), "exclusive flight");
            }
            earlyTurn |= near.active && robot.velocity.Y > .1f;
            Check(Vector2.Distance(before, robot.velocity) <= .801f, "smooth turn");
            robot.position += robot.velocity;
            foreach (Item item in new[] { near, far, outside })
            {
                if (!item.active) continue;
                hook.UpdateDrop(item, start + i);
                item.position += item.velocity;
            }
            if (!sweeping) { back = true; break; }
        }
        Check(earlyTurn, "turn toward next drop before first reaches backpack");
        Check(back && Vector2.Distance(home, robot.Center) < 6, "return home");
        Check(!near.active && !far.active && outside.active && ai.Kit.Items[first].stack == 14, $"sweep range near={near.active} far={far.active} out={outside.active} count={ai.Kit.Items[first].stack} pos={far.Center}");
        outside.TurnToAir();
        Console.WriteLine("checked nearest, smooth sweep, 40-tile boundary and return");
        // No network clients exist during PostSetupRecipes. Exercise single-player payment and attacks.
        int mode = Main.netMode;
        try
        {
            Main.netMode = NetmodeID.SinglePlayer;
            Player owner = Main.player[0];
            owner.active = true;
            owner.dead = false;
            owner.Center = robot.Center;
            ai.Kit.Tier = 3;
            owner.inventory[0] = new Item(ItemID.IronBar, 7);
            Check(!ai.UpgradeCargo(owner) && owner.inventory[0].stack == 7, "short payment");
            owner.inventory[1] = new Item(ItemID.LeadBar);
            Check(ai.UpgradeCargo(owner) && ai.Kit.BackpackSize == 40 && owner.inventory[1].IsAir, "page two");
            owner.inventory[0] = new Item(ItemID.PlatinumBar, 16);
            Check(ai.UpgradeCargo(owner) && !ai.UpgradeCargo(owner) && owner.inventory[0].stack == 8, "max cargo");
            ai.Kit.Items[^1] = new Item(ItemID.Gel, 31);
            var data = new TagCompound();
            ai.Kit.Clone().Save(data);
            var copy = CombatLoadout.Load(data);
            Check(copy.BackpackSize == 60 && copy.Items[^1].stack == 31 && copy.Items[first].stack == 14, "all pages");
            Console.WriteLine("checked combat warehouse, mixed payment and reload");

            NPC dummy = Main.npc[2];
            dummy.SetDefaults(NPCID.BlueSlime);
            dummy.active = true;
            ai.CheckTargetPriority(owner, dummy);
            ai.CheckBanners(owner, dummy);
            robot.velocity = Vector2.Zero;
            foreach (int id in new[] { ItemID.FruitcakeChakram, ItemID.WoodenBoomerang, ItemID.FalconBlade })
            {
                Item weapon = ai.Kit.Items[0] = new Item(id);
                WeaponKind kind = CombatWeapon.For(weapon);
                bool blade = id == ItemID.FalconBlade;
                Check(kind == (blade ? WeaponKind.Blade : WeaponKind.Returning), $"weapon {id} kind {kind}");
                Vector2 grip = ai.Grip(0);
                dummy.Center = grip + new Vector2(150, 0);
                bool Launch() => ai.LaunchMounted(0, kind, owner, dummy, grip, new Vector2(10, 0), 20, 2, 0, 4);
                if (blade)
                {
                    Check(!Launch(), "blade range");
                    dummy.Center = grip + new Vector2(28, 0);
                }
                Check(Launch() && !Launch(), "one attack per mount");
                bool touched = false;
                foreach (Projectile shot in Main.ActiveProjectiles)
                {
                    if (shot.ModProjectile is not CombatMountedAttack attack) continue;
                    for (int f = 0; f < 140 && shot.active; f++)
                    {
                        attack.AI();
                        if (!shot.active) break;
                        if (attack.ShouldUpdatePosition()) shot.position += shot.velocity;
                        if (attack.Colliding(shot.Hitbox, dummy.Hitbox) ?? shot.Hitbox.Intersects(dummy.Hitbox))
                        {
                            touched = true;
                            attack.OnHitNPC(dummy, default, 20);
                        }
                    }
                    Check(!shot.active && (blade || Vector2.Distance(shot.Center, grip) < 23), "returned");
                }
                Check(touched && !ai.MountedAttack(0) && weapon.stack == 1, $"hit and recover {id}");
            }
            Console.WriteLine("checked fruitcake chakram, wooden boomerang, falcon blade and return");
            owner.active = dummy.active = false;
        }
        finally { Main.netMode = mode; }
        robot.Center = home;
        // No sweep calls: a moving sentinel must collect several drops passively.
        Item[] row = [Place(72, 90), Place(128, -80), Place(192, 64), Place(256, -96)];
        int initial = ai.Kit.Items[first].stack;
        robot.velocity = new Vector2(8, 0);
        bool simultaneous = false;
        for (ulong i = 0; i < 100; i++)
        {
            robot.position += robot.velocity;
            int moving = 0;
            foreach (Item item in row)
            {
                if (!item.active) continue;
                hook.UpdateDrop(item, start + 800 + i);
                if (!item.active) continue;
                if (item.velocity != Vector2.Zero) moving++;
                item.position += item.velocity;
            }
            simultaneous |= moving > 1;
        }
        Check(simultaneous && Array.TrueForAll(row, item => !item.active) &&
            ai.Kit.Items[first].stack == initial + row.Length, "moving multi-pickup");
        robot.Center = home;
        robot.velocity = Vector2.Zero;
        Console.WriteLine("checked simultaneous pickup during uninterrupted flight");
        Item stalled = Place(140, 0);
        for (ulong tick = 810; tick < 850; tick++)
        {
            hook.UpdateDrop(stalled, start + tick);
            if (tick == 820)
                Check(!CombatLoot.NeedsApproach(stalled, ai, start + tick), "normal magnet");
        }
        Check(CombatLoot.NeedsApproach(stalled, ai, start + 850), "stalled magnet");
        stalled.TurnToAir();
        Item priority = Place(100, 0);
        Main.player[0].active = true;
        Main.player[0].Center = priority.Center;
        Check(!CombatLoot.CanSeek(priority, ai, start + 900), "player first");
        priority.beingGrabbed = true;
        Check(!CombatLoot.CanSeek(priority, ai, start + 961), "active grab protected");
        priority.beingGrabbed = false;
        Check(CombatLoot.CanSeek(priority, ai, start + 962), "idle player releases loot");
        priority.TurnToAir();
        Main.player[0].active = false;

        foreach (string shape in new[] { "pool", "corner", "notch", "ledge" })
        {
            robot.SetDefaults(ModContent.NPCType<CombatSentinel>());
            robot.active = true;
            ai = (CombatSentinel)robot.ModNPC;
            ai.Deploy(new CombatLoadout(), home);
            ai.Kit.Mode = CombatMode.Guard;
            robot.Center = home + new Vector2(34, 156);
            robot.velocity = Vector2.Zero;
            void Terrain(bool clear)
            {
                Point origin = home.ToTileCoordinates();
                for (int x = -8; x <= 8; x++)
                for (int y = 1; y <= 22; y++)
                {
                    Tile tile = Main.tile[origin.X + x, origin.Y + y];
                    tile.ClearEverything();
                    if (clear) continue;
                    if (y == 22 || shape == "corner" && x == -1 && y >= 10 ||
                        shape == "notch" && Math.Abs(x) == 1 && y >= 19 ||
                        shape == "ledge" && x >= -1 && x <= 2 && y == 19)
                    {
                        tile.HasTile = true;
                        tile.TileType = TileID.Stone;
                    }
                    else tile.LiquidAmount = 255;
                }
            }
            Terrain(false);
            Item coin = Main.item[Item.NewItem(source, robot.Hitbox, ItemID.SilverCoin, 7, noBroadcast: true)];
            coin.Center = home + new Vector2(0, 352 - coin.height / 2f);
            coin.velocity = Vector2.Zero;
            coin.wet = true;
            if (shape == "ledge") Check(!ai.CanCollect(coin), "submerged wall");
            for (ulong tick = 0; tick < 240 && coin.active; tick++)
            {
                ai.SweepLoot(Main.player[0], home, false, start + tick);
                robot.position += Collision.TileCollision(robot.position, robot.velocity, robot.width, robot.height);
                hook.UpdateDrop(coin, start + tick);
                if (coin.active)
                    coin.position += Collision.TileCollision(coin.position, coin.velocity * .5f, coin.width, coin.height);
            }
            Check(!coin.active && ai.Kit.Items[first].type == ItemID.SilverCoin &&
                ai.Kit.Items[first].stack == 7, "wet coins " + shape);
            Terrain(true);
        }
        Console.WriteLine("checked wet coins, corner, notch, ledge and player grab");
        robot.active = false;
        Console.WriteLine("checked combat loot, grace, wall, speed, capacity, persistence and source");
    }
}

namespace VeejaRobotAssistant.Content.Robots.Combat
{
    public sealed partial class CombatSentinel
    {
        internal void CheckTargetPriority(Player player, NPC nearRobot)
        {
            NPC nearPlayer = Main.npc[3];
            nearPlayer.SetDefaults(NPCID.BlueSlime);
            nearPlayer.active = true;
            nearRobot.Center = NPC.Center + new Vector2(32, 0);
            nearPlayer.Center = NPC.Center + new Vector2(160, 0);
            player.Center = NPC.Center + new Vector2(180, 0);
            void Expect(CombatMode mode, TargetPriority priority, NPC expected)
            {
                Kit.Mode = mode;
                Kit.Priority = priority;
                SelectTargets(NPC.Center, player);
                if (TargetFor(leadHand) != expected)
                    throw new Exception($"target {mode} {priority}: expected {expected.whoAmI}, got {targets[leadHand]}");
            }

            Expect(CombatMode.Escort, TargetPriority.Nearest, nearPlayer);
            Expect(CombatMode.Guard, TargetPriority.Nearest, nearRobot);
            Expect(CombatMode.Patrol, TargetPriority.Nearest, nearRobot);
            nearRobot.life = nearPlayer.life + 1;
            Expect(CombatMode.Escort, TargetPriority.Strongest, nearRobot);
            nearRobot.boss = true;
            Expect(CombatMode.Escort, TargetPriority.Boss, nearRobot);
            nearRobot.boss = false;
            Tile wall = Main.tile[(int)NPC.Center.X / 16 + 5, (int)NPC.Center.Y / 16];
            wall.HasTile = true;
            wall.TileType = TileID.Stone;
            Expect(CombatMode.Escort, TargetPriority.Nearest, nearRobot);
            wall.ClearEverything();
            player.Center = nearPlayer.Center = NPC.Center + new Vector2(416, 0);
            Expect(CombatMode.Escort, TargetPriority.Nearest, nearRobot);
            player.Center = NPC.Center;
            nearPlayer.active = false;
            Kit.Mode = CombatMode.Guard;
            Array.Fill(targets, -1);
            Console.WriteLine("checked escort targeting, guard, patrol, strongest, boss, wall and range");
        }
    }
}
