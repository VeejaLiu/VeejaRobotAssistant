// Compiled only into an isolated copy of the mod by run.py.
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Robots.Mining;

public sealed partial class MiningStation
{
    public override void PostSetupRecipes()
    {
        if (!Main.dedServ || Environment.GetEnvironmentVariable("VEEJA_MINING_CHECK") != "1") return;
        try
        {
            CheckMiningRecipes();
            CheckFleetLimit();
            CheckMine();
            CheckAccessShafts();
            CheckCoins();
            FlightChecks.Run();
            WindowChecks.Run();
            CombatLootChecks.Run();
            global::VeejaRobotAssistant.Content.Robots.Garden.GardenSentinelRobot.CheckSeeds();
            Console.WriteLine("MINING-CHECK PASS");
        }
        catch (Exception ex) { Console.WriteLine("MINING-CHECK FAIL " + ex); }
    }

    private static void CheckMiningRecipes()
    {
        int result = Terraria.ModLoader.ModContent.ItemType<MiningRemote>();
        var picks = new HashSet<int>();
        foreach (var recipe in Main.recipe.Take(Recipe.numRecipes).Where(r => r.createItem.type == result))
        {
            Item pick = recipe.requiredItem.Single(item => item.pick > 0);
            if (pick.stack != 1 || pick.axe != 0 || pick.hammer != 0 || pick.useStyle != ItemUseStyleID.Swing ||
                !picks.Add(pick.type) || recipe.requiredItem.Count != 3 ||
                !recipe.requiredItem.Any(i => i.type == ItemID.Torch && i.stack == 10) ||
                !recipe.requiredItem.Any(i => i.ModItem is Shared.BlankRobot && i.stack == 1) ||
                !recipe.requiredTile.Contains(TileID.Anvils))
                throw new Exception($"Invalid miner recipe for {pick.type}");
        }
        foreach (int type in new[] { ItemID.CopperPickaxe, ItemID.TinPickaxe, ItemID.IronPickaxe,
            ItemID.LeadPickaxe, ItemID.GoldPickaxe, ItemID.MoltenPickaxe, ItemID.SolarFlarePickaxe })
            if (!picks.Contains(type)) throw new Exception($"Missing pickaxe {type}");
        if (picks.Contains(ItemID.CobaltDrill) || picks.Contains(ItemID.PickaxeAxe))
            throw new Exception("Unexpected drill or hybrid");
        Console.WriteLine($"checked {picks.Count} miner recipes");
    }

    private static void CheckFleetLimit()
    {
        var config = Terraria.ModLoader.ModContent.GetInstance<Common.Configs.MiningFleetConfig>();
        int previous = config.DeploymentLimit;
        try
        {
            if (previous != 8 || !config.CanDeploy(7) || config.CanDeploy(8))
                throw new Exception("Default deployment limit");
            config.DeploymentLimit = 33;
            if (config.DeploymentLimit != 32 || !config.CanDeploy(31) || config.CanDeploy(32))
                throw new Exception("Maximum deployment limit");
            var station = new MiningStation { Desk = new Point(100, 100), Mouth = new Point(104, 102) };
            for (int i = 1; i <= 32; i++)
            {
                var miner = new Miner { Cargo = Empty(20), Position = station.Home };
                miner.Cargo[0] = new Item(ItemID.StoneBlock, i);
                station.Fleet.Add(miner);
            }
            var tag = new Terraria.ModLoader.IO.TagCompound();
            station.SaveWorldData(tag);
            config.DeploymentLimit = 0;
            var restored = Current;
            restored.LoadWorldData(tag);
            if (config.DeploymentLimit != 1 || config.CanDeploy(restored.Fleet.Count) ||
                !restored.Fleet.Select(m => m.Cargo[0].stack).SequenceEqual(Enumerable.Range(1, 32)))
                throw new Exception("Lower limit must preserve 32 miners and cargo");
            Console.WriteLine("checked deployment limits and 32 miners with cargo after reload");
        }
        finally { config.DeploymentLimit = previous; Current.ClearWorld(); }
    }

    private void CheckMine()
    {
        static void Check(bool ok, string name)
        {
            if (!ok) throw new Exception(name);
            Console.WriteLine("checked " + name);
        }
        Console.WriteLine($"dimensions {Main.maxTilesX} x {Main.maxTilesY}");
        Mouth = new(100, Main.UnderworldLayer + 2);
        Depth = 39;
        Reach = 50;
        Point p = Mouth + new Point(10, 10);
        pickaxe = new Item(ItemID.SolarFlarePickaxe);
        var miner = new Miner { Cargo = Empty(20), Position = (p - new Point(2, 1)).ToWorldCoordinates() };
        miner.Cargo[0] = new Item(ItemID.StoneBlock, 4);
        Routes.Add(new Route(0, 0));
        miner.Job = Routes[0];
        static void Set(Point cell, int type)
        {
            Tile t = Main.tile[cell.X, cell.Y];
            t.ClearEverything();
            if (type >= 0) { t.HasTile = true; t.TileType = (ushort)type; }
        }
        Point underworld = Mouth;
        Mouth = new(100, 400); // Water evaporates in the Underworld.
        foreach (int liquid in new[] { LiquidID.Water, LiquidID.Lava, LiquidID.Honey })
        {
            // A 12 x 4 lake against a one-tile gold wall. The last cell is beyond direct tool reach.
            Point top = Mouth + new Point(30, 8);
            for (int dx = -13; dx <= 2; dx++)
            for (int dy = -1; dy <= 4; dy++)
            {
                Point q = top + new Point(dx, dy);
                Set(q, dy is -1 or 4 || dx == -13 ? TileID.Stone : dx == 0 ? TileID.Gold : -1);
                Tile t = Main.tile[q.X, q.Y];
                if (dx is >= -12 and < 0 && dy is >= 0 and < 4)
                {
                    t.LiquidType = liquid;
                    t.LiquidAmount = 255;
                }
            }
            miner.Position = (top + new Point(2, 0)).ToWorldCoordinates();
            miner.Cargo = Empty(20);
            miner.Job = Routes[0];
            FindOre(miner, top);
            OrderExposedOre(miner);
            Check(miner.Vein.Count == 3, "discover exposed shore ore");
            WorkVein(miner, miner.Vein.Peek(), Face(Routes[0]));
            Check(Routes[0].Waiting == SupplyNeed.Stone && miner.Job == null &&
                Main.tile[top.X,top.Y].TileType == TileID.Gold, "shore waits without breach");
            miner.Cargo[0] = new Item(ItemID.StoneBlock, 2);
            miner.Job = Routes[0];
            Routes[0].Waiting = SupplyNeed.None;
            ResumeShore(miner, Routes[0], Face(Routes[0]));
            int steps = 0;
            bool restocked = false;
            for (int row = 0; row < 4; row++) Liquid.AddWater(top.X - 1, top.Y + row);
            while (miner.Vein.Count > 0 && ++steps < 500)
            {
                WorkVein(miner, miner.Vein.Peek(), Face(Routes[0]));
                tick += WaterWorkTicks;
                if (miner.Job == null)
                {
                    Check(!restocked && Routes[0].Waiting == SupplyNeed.Stone &&
                        Main.tile[top.X, top.Y + 1].TileType == TileID.Gold, "mid-vein safe wait");
                    restocked = true;
                    miner.Cargo[0] = new Item(ItemID.StoneBlock, 3);
                    miner.Job = Routes[0];
                    Routes[0].Waiting = SupplyNeed.None;
                    ResumeShore(miner, Routes[0], Face(Routes[0]));
                }
                for (int n = 0; n < 8; n++) Liquid.UpdateLiquid();
                for (int row = 0; row < 4; row++)
                {
                    int y = top.Y + row;
                    Tile barrier = Main.tile[top.X, y];
                    if (!WorldGen.SolidTile(top.X,y) || barrier.LiquidAmount != 0 ||
                        Main.tile[top.X-1,y].LiquidAmount != 255 || Main.tile[top.X+1,y].LiquidAmount != 0 ||
                        (barrier.TileType == TileID.Stone && row < 3 && Main.tile[top.X,y+1].TileType != TileID.Stone))
                        throw new Exception($"shore {liquid} row={row} step={steps} tile={barrier.TileType} source={Main.tile[top.X-1,y].LiquidAmount} inside={barrier.LiquidAmount} lane={Main.tile[top.X+1,y].LiquidAmount}");
                }
            }
            Check(restocked && steps > 4 && steps < 500 && miner.Cargo[0].stack == 1 &&
                miner.Cargo.Sum(i => i.type == ItemID.GoldOre ? i.stack : 0) == 4 &&
                reservedOre.Count == 0, $"shore {liquid} deep first, four drops, four stones steps={steps} stock={miner.Cargo[0].stack}");
            ClearVein(miner);
        }
        Mouth = underworld;
        miner.Position = (p - new Point(2, 1)).ToWorldCoordinates();
        miner.Cargo = Empty(20);
        miner.Cargo[0] = new Item(ItemID.StoneBlock, 4);
        Set(p, TileID.Hellstone);
        for (int i = 0; i < 100 && miner.Job != null && Main.tile[p.X,p.Y].TileType == TileID.Hellstone; i++)
            Dig(miner, p);
        Tile site = Main.tile[p.X, p.Y];
        Console.WriteLine($"plug {site.HasTile} type={site.TileType} liquid={site.LiquidAmount} job={miner.Job != null} stone={miner.Cargo[0].stack}");
        Check(site.HasTile && site.TileType == TileID.Stone && site.LiquidAmount == 0 && miner.Cargo[0].stack == 3, "immediate hellstone plug");
        Check(miner.Cargo.Sum(i => i.type == ItemID.Hellstone ? i.stack : 0) +
            Main.item.Where(i => i.active && i.type == ItemID.Hellstone).Sum(i => i.stack) == 1, "one ore drop");
        tick += WaterWorkTicks;
        for (int i = 0; i < 100 && miner.Job != null && site.HasTile; i++) Dig(miner, p);
        Check(!site.HasTile && !Wet(p), "dry reopening");
        Set(p, TileID.Cobweb);
        site.LiquidType = LiquidID.Water;
        site.LiquidAmount = 255;
        int before = miner.Cargo[0].stack;
        BuildSeal(miner, p, p, "cap");
        Check(site.HasTile && site.TileType == TileID.Stone && site.LiquidAmount == 0 &&
            miner.Cargo[0].stack == before - 1, "clear and seal wet decoration in one tick");
        Set(p, TileID.Stone);
        site.LiquidType = LiquidID.Water;
        site.LiquidAmount = 255;
        for (int i = 0; i < 100 && miner.Job != null && site.LiquidAmount != 0; i++) Dig(miner, p);
        Check(site.HasTile && site.LiquidAmount == 0, "water retained inside a block");
        Set(p, TileID.Stone);
        Point sand = p - new Point(0,1);
        Set(sand, TileID.Sand);
        Set(p - new Point(0,2), TileID.Sand);
        Point water = p - new Point(0,3);
        Tile source = Main.tile[water.X, water.Y];
        source.LiquidAmount = 255;
        Check(FallingInlet(p) == water, "water over sand");
        miner.Vein.Enqueue(p);
        Check(!PrepareCut(miner, p, site, true, out _) && miner.Vein.Count == 0 &&
            site.HasTile && miner.Job != null, "unsafe vein skipped without blocking work");
        Automation.PreventFlooding = false;
        Check(FallingInlet(p) == null, "protection toggle");
        Automation.PreventFlooding = true;
        source.LiquidType = LiquidID.Lava;
        Check(FallingInlet(p) == water, "lava over sand");
        Set(sand, TileID.Stone);
        Check(FallingInlet(p) == null, "solid barrier");
        Set(sand, -1);
        Set(p, TileID.Stone);
        miner.Cargo = Empty(20);
        for (int i = 0; i < 100 && miner.Job != null && site.HasTile; i++) Dig(miner, p);
        Check(!site.HasTile && miner.Job != null, "normal dry mining");
        Set(p, TileID.Hellstone);
        miner.Cargo = Empty(20);
        Dig(miner, p);
        Check(site.HasTile && site.TileType == TileID.Hellstone && Routes[0].Waiting == SupplyNeed.Stone, "no stone no breach");
        var reachable = new HashSet<Point> { new(2, 6), new(4, 6), new(6, 6), new(8, 6) };
        Check(AddShortShaft(8,6,36), "initial link");
        Route link = Routes.Last();
        link.Reachable = true;
        Check(DescentPending(2,6,30,reachable), "reuse in-progress descent");
        sideDescent = true;
        _ = PlanSideDescent(reachable).ToArray();
        Check(Routes.Count == 2, "no duplicate side shaft");
        link.PublishedAt = tick;
        tick += 601;
        Check(!DescentPending(2,6,30,reachable), "stalled link permits retry");
        link.Waiting = SupplyNeed.Rope;
        _ = PlanSideDescent(reachable).ToArray();
        Check(Routes.Count == 2, "no parallel shaft while waiting for rope");
        link.Waiting = SupplyNeed.None;
        link.PassageRetryAt = tick + 60;
        Check(DescentPending(2,6,30,reachable), "defer parallel shaft during retry");
        link.PassageRetryAt = 0;
        link.PublishedAt = -1;
        link.Obstacle = p;
        _ = PlanSideDescent(reachable).ToArray();
        Check(Routes.Count == 3 && Routes.Last().LinkEnd == 36, "bypass to last full level");
        Check(Routes.Last().Offset == 4, "prefer a rock divider");
        Check(ShaftEnd(0) == 39, "main shaft retains exact depth");
        Check(!DescentPending(2,6,30,reachable), "blocked link permits bypass");
        Routes.Last().Obstacle = p;
        link.Obstacle = null;
        reachable.Remove(new(4,6));
        Check(!DescentPending(2,6,30,reachable), "disconnected bank");
        link.Obstacle = p;
        _ = PlanSideDescent(new HashSet<Point> { new(6, 6) }).ToArray();
        Check(Routes.Last().Offset == 6, "allow narrow bypass when needed");
    }

    private static void CheckAccessShafts()
    {
        static void Check(bool ok, string name)
        {
            if (!ok) throw new Exception("access shaft: " + name);
        }
        var mine = Current;
        mine.ClearWorld();
        mine.Desk = new Point(706, 418);
        mine.Mouth = new Point(710, 420);
        mine.Depth = 30;
        mine.Reach = 100;
        mine.pickaxe = new Item(ItemID.SolarFlarePickaxe);
        mine.Plan();
        mine.Routes[0].Done = 30;
        Route upper = mine.Routes[2], branch = mine.Routes[4];
        upper.Done = 100;
        var landings = new HashSet<Point>();
        for (int x = 0; x <= 100; x += 2) landings.Add(new(x, 6));
        int original = mine.Routes.Count;
        void Review() => _ = mine.PlanMissingLinks(landings).ToArray();
        branch.Done = 10;
        Review();
        Check(mine.Routes.Count == original, "ordinary uncut ground");
        var front = branch.FrontAt(11, 0);
        front.Waiting = SupplyNeed.Rope;
        Review();
        front.Waiting = SupplyNeed.None;
        front.PassageRetryAt = 100;
        Review();
        Check(mine.Routes.Count == original, "missing supplies and retry");
        front.PassageRetryAt = 0;
        front.Obstacle = new Point(722,431);
        front.ProblemKey = "NoLightSite";
        Review();
        Check(mine.Routes.Count == original, "temporary lighting failure");
        front.ProblemKey = "TempleProtected";
        branch.Beyond.UnionWith([61,62]);
        landings.Add(new(62,12));
        Review();
        Check(mine.Routes.Count == original, "reachable opposite bank");
        landings.Remove(new(62,12));
        Review();
        Check(mine.Routes.Count == original + 1, "protected barrier");
        Route pending = mine.Routes.Last();
        pending.Waiting = SupplyNeed.Rope;
        Review();
        Check(mine.Routes.Count == original + 1 && !mine.ObsoleteAccess(pending), "one pending entrance");
        branch.Done = 60;
        mine.RetireUnusedAccess();
        Check(mine.Routes.Count == original && mine.SegmentAt(pending.Offset, 8) == null, "stale resupply");
        Check(mine.AddShortShaft(20, 6, 12), "legacy access");
        Route old = mine.Routes.Last();
        old.Done = 2;
        mine.RetireUnusedAccess();
        Check(!mine.Routes.Contains(old) && mine.SegmentAt(100, 6) != null, "keep fixed shafts");
        Check(mine.AddShortShaft(24, 6, 12, -1), "side descent");
        Route descent = mine.Routes.Last();
        mine.RetireUnusedAccess();
        Check(mine.Routes.Contains(descent), "preserve side descent");
        descent.Done = mine.Limit(descent);
        Route bottom = mine.Routes[6];
        bottom.Done = 10;
        bottom.FrontAt(11,0).Obstacle = new Point(722,437);
        Check(mine.TryConnectGap(bottom, 12, 50), "extend above");
        Route extension = mine.Routes.Last();
        Check(extension.Offset == 24 && extension.SharedLanding && mine.SegmentAt(24,11) == descent &&
            mine.SegmentAt(24,12) == extension && mine.Limit(extension) == Interval, "aligned, no overlap");
        mine.Plan(preserveProgress: true);
        Check(mine.SegmentAt(24,11)?.LinkTarget == -1 && mine.SegmentAt(24,12)?.LinkTarget == 18 &&
            mine.SegmentAt(24,12)?.SharedLanding == true, "replan");
        Check(mine.AddShortShaft(-20, 6, 12), "legacy left link");
        Check(mine.AddShortShaft(-30, 6, 12), "partly built link");
        Tile rope = Main.tile[mine.Mouth.X - 30, mine.Mouth.Y + 7];
        rope.HasTile = true;
        rope.TileType = TileID.Rope;
        var save = new Terraria.ModLoader.IO.TagCompound();
        mine.SaveWorldData(save);
        foreach (var entry in save.GetCompound("mine").GetList<Terraria.ModLoader.IO.TagCompound>("links"))
            if (entry.GetInt("offset") < 0) entry.Remove("target");
        mine.ClearWorld();
        mine.LoadWorldData(save);
        Check(mine.SegmentAt(24,11)?.LinkTarget == -1 && mine.SegmentAt(24,12)?.SharedLanding == true &&
            mine.SegmentAt(-20,7) != null, "restore current and legacy layouts");
        mine.PublishTasks();
        Check(mine.SegmentAt(-20,7) == null && mine.SegmentAt(-30,7) != null && rope.HasTile &&
            rope.TileType == TileID.Rope, "retire only unused legacy plans");
        rope.ClearEverything();
        mine.ClearWorld();
        Console.WriteLine("checked access shafts, temporary waits, resupply, fixed shafts and aligned continuation");
    }
}
