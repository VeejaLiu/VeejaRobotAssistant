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
    public override void PostSetupContent()
    {
        if (!Main.dedServ || Environment.GetEnvironmentVariable("VEEJA_MINING_CHECK") != "1") return;
        try
        {
            CheckMine();
            Console.WriteLine("MINING-CHECK PASS");
        }
        catch (Exception ex) { Console.WriteLine("MINING-CHECK FAIL " + ex); }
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
}
