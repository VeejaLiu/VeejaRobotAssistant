using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace VeejaRobotAssistant.Content.Robots.Garden;

public sealed partial class GardenSentinelRobot
{
    internal static void CheckSeeds()
    {
        static void Check(bool ok, string name)
        {
            if (!ok) throw new Exception("garden: " + name);
        }
        NPC n = Main.npc[10];
        n.SetDefaults(ModContent.NPCType<GardenSentinelRobot>());
        var r = (GardenSentinelRobot)n.ModNPC;
        r.OnSpawn(new EntitySource_Misc("test"));
        r.workCenter = new Point16(800, 500);
        Point16 a = new(800, 500), b = new(801, 500);
        for (int i = 0; i < 10; i++)
        {
            int x = 796 + i;
            Main.tile[x, 500].ResetToType(TileID.PlanterBox);
            if (x == 800 || x == 801) continue;
            Tile plant = Main.tile[x, 499];
            plant.ResetToType(TileID.ImmatureHerbs);
            plant.TileFrameX = (short)(18 * (i < 4 ? i : i == 9 ? 0 : i - 2));
        }
        r.inventory[0] = new Item(ItemID.DaybloomSeeds);
        r.inventory[1] = new Item(ItemID.MoonglowSeeds);
        Check(r.SelectHerb(a)?.PlantStyle == 1, "seven species, two seed types");
        r.SetReplantInPlace(true);
        r.pendingStyles[a] = 2;
        Check(r.JobPriority(new FarmJob(JobType.Pickup, b)) > r.JobPriority(new FarmJob(JobType.Plant, a)) &&
            r.JobPriority(new FarmJob(JobType.Plant, a)) > r.JobPriority(new FarmJob(JobType.Plant, b)),
            "pickup, reserved, ordinary priority");
        Check(!r.CanPlant(a) && r.SelectHerb(b)?.PlantStyle == 1, "wait for matching seed");
        r.inventory[0] = new Item(ItemID.BlinkrootSeeds);
        r.inventory[1].TurnToAir();
        Check(r.SelectHerb(a)?.PlantStyle == 2 && !r.CanPlant(b) && r.SelectHerb(b) == null, "last seed protected");
        r.inventory[0].stack = 2;
        Check(r.CanPlant(b), "spare seed usable");
        r.pendingStyles[new Point16(802, 500)] = 2;
        Check(!r.CanPlant(b), "one seed per reservation");
        r.SetReplantInPlace(false);
        Main.tile[805, 499].ClearEverything();
        Main.dayTime = true;
        Tile last = Main.tile[796, 499];
        last.ResetToType(TileID.BloomingHerbs);
        Point16 point = new(796, 499), pot = new(796, 500);
        for (int i = 0; i < r.inventory.Length; i++) r.inventory[i] = new Item(ItemID.StoneBlock);
        r.inventory[0].TurnToAir();
        Check(!r.TryHarvest(point) && last.HasTile, "one slot cannot hold two products");
        r.inventory[1].TurnToAir();
        Check(r.TryHarvest(point) && !last.HasTile, "harvest");
        Check(r.pendingStyles.TryGetValue(pot, out int style) && style == 0, $"last plant protected base={Main.tile[796,500].HasTile} count={r.PlantCounts()[0]} style={style}");
        Check(r.CountItem(ItemID.Daybloom) > 0 && r.CountItem(ItemID.DaybloomSeeds) > 0, "collect both products");
        var save = new TagCompound();
        r.SaveData(save);
        r.pendingStyles.Clear();
        r.LoadData(save);
        Check(r.pendingStyles.ContainsKey(pot), "reload balanced reservation");
        int seeds = r.CountItem(ItemID.DaybloomSeeds);
        Check(r.TryPlant(pot) && !r.pendingStyles.ContainsKey(pot) && last.TileFrameX == 0 &&
            r.CountItem(ItemID.DaybloomSeeds) == seeds - 1, "replant once");
        r.SetReplantInPlace(true);
        Point16 clay = new(792, 500);
        Main.tile[792, 501].ResetToType(TileID.Stone);
        WorldGen.PlaceTile(792, 500, TileID.ClayPot, mute: true, forced: true);
        Check(r.IsEmptyPlanter(clay), "supported clay pot");
        WorldGen.PlaceAlch(792, 499, 0);
        Tile bloom = Main.tile[792, 499];
        bloom.TileType = TileID.BloomingHerbs;
        r.inventory[2].TurnToAir();
        r.inventory[3].TurnToAir();
        Check(r.TryHarvest(new Point16(792, 499)) && r.pendingStyles.ContainsKey(clay) && r.TryPlant(clay),
            "clay pot harvest and matching replant");
        Console.WriteLine("checked mixed herb beds, reserved seeds, storage, harvest, reload and replant");
        // A job on the half-length upper row interrupted a long idle rest.
        r.workCenter = new Point16(900, 400);
        for (int x = 880; x <= 920; x++)
        {
            Main.tile[x, 403].ResetToType(TileID.PlanterBox);
            if (x >= 900) Main.tile[x, 397].ResetToType(TileID.PlanterBox);
        }
        n.Center = new Microsoft.Xna.Framework.Vector2(904 * 16, 395 * 16);
        r.idleResting = true;
        r.idleBehaviorTimer = 900;
        void Idle(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                n.velocity = default;
                r.IdlePatrol();
                n.position += n.velocity;
                Check(!Collision.SolidCollision(n.position, n.width, n.height), "idle collision");
            }
        }
        Idle(120);
        Check(n.Center.Y == 401 * 16, "return to lower planter while resting");
        Player nearby = Main.player[0];
        nearby.active = true;
        nearby.dead = false;
        nearby.velocity = default;
        nearby.Center = new Microsoft.Xna.Framework.Vector2(896 * 16, 403 * 16 - 21);
        n.Center = new Microsoft.Xna.Framework.Vector2(904 * 16, 395 * 16);
        Idle(200);
        Check(nearby.WithinRange(n.Center, 56) && n.velocity == default, "hover within interaction range");
        nearby.active = false;
        Check(r.IdleFlight.FlyTo(n, new Microsoft.Xna.Framework.Vector2(904 * 16, 396 * 16), r.TravelSpeed) &&
            n.velocity.Y < 0, "upper row still accessible");
        Console.WriteLine("checked two-row idle descent, player greeting and upper row access");
        n.active = false;
    }
}
