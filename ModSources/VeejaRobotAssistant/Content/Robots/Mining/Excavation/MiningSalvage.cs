using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace VeejaRobotAssistant.Content.Robots.Mining;

// Vanilla can spawn a rolling boulder synchronously while removing its 2x2 tile.
// Match only the robot's current tile-break source, never an existing projectile.
public sealed class MiningBoulderCleanup : GlobalProjectile
{
    internal static Point16? Site;

    public override void OnSpawn(Projectile projectile, IEntitySource source)
    {
        if (Site is not Point16 site || source is not EntitySource_TileBreak origin ||
            origin.TileCoords.X != site.X || origin.TileCoords.Y != site.Y) return;
        if (projectile.type is ProjectileID.Boulder or ProjectileID.BouncyBoulder or
            ProjectileID.LifeCrystalBoulder or ProjectileID.RollingCactus or ProjectileID.TNTBarrel)
            projectile.active = false;
    }
}

public sealed partial class MiningStation
{
    private readonly HashSet<Point> reportedChests = new();

    private static bool Container(int type) => TileID.Sets.BasicChest[type] || TileID.Sets.BasicDresser[type];

    private static bool NativeTerrain(int type) => type < TileID.Count &&
        !Main.tileFrameImportant[type] && !TileID.Sets.Boulders[type] && !TileID.Sets.IsAMechanism[type] &&
        !TileID.Sets.IsATrigger[type] && (Main.tileSolid[type] || Main.tileBrick[type] || Main.tileMoss[type] ||
        type is TileID.WoodenBeam or TileID.BorealBeam or TileID.RichMahoganyBeam or TileID.MushroomBeam);

    private static bool CanMineTerrain(Point p, int type) => Main.tileMoss[type] || StoneTile(type) || WoodTile(type) ||
        type is TileID.WoodenBeam or TileID.BorealBeam or TileID.RichMahoganyBeam or
            TileID.MushroomBeam or TileID.Sand or TileID.Silt or TileID.Slush or TileID.HardenedSand ||
        (!Main.dedServ && Main.LocalPlayer.HasEnoughPickPowerToHurtTile(p.X, p.Y));

    private bool StabilizeSand(Miner m, Point face)
    {
        Point roof = new(face.X, face.Y - TunnelHeight);
        if (!InBounds(roof)) return false;
        Tile t = Main.tile[roof.X, roof.Y];
        if (!t.HasTile) return BraceOpenRoof(m, roof);
        if (!TileID.Sets.Falling[t.TileType]) return false;
        if (m.SandFace != face) { m.SandFace = face; m.SandChecks = 0; }
        if (m.SandChecks >= 12) { Block(m, roof, "sand-unstable"); return true; }
        if (!Safe(roof) || Wired(t) || t.HasActuator || t.IsActuated)
        { Block(m, roof, "sand-unstable"); return true; }
        if (WouldFlood(roof)) { SealCut(m, roof, optional: false); return true; }
        if (BuildingMaterial(m) is not Item support)
        { Need(m, SupplyNeed.Roof); return true; }
        // Replace the lowest falling roof block before opening the three-high passage.
        Dig(m, roof);
        if (m.Job == null || m.Returning || m.SettleUntil <= tick) return true;
        m.SandChecks++;
        if (!Main.tile[roof.X,roof.Y].HasTile)
            Place(m, roof, support);
        Trace(m, $"sand-support tile={roof} attempt={m.SandChecks}");
        return true;
    }

    private static bool RollingObject(int type) => type < TileID.Count &&
        (TileID.Sets.Boulders[type] || type == TileID.TNTBarrel);

    private static bool TreeTrunk(int type) => type is TileID.Trees or TileID.PalmTree or TileID.MushroomTrees
        or TileID.TreeAsh or TileID.VanityTreeSakura or TileID.VanityTreeYellowWillow
        or TileID.TreeTopaz or TileID.TreeAmethyst or TileID.TreeSapphire or TileID.TreeEmerald
        or TileID.TreeRuby or TileID.TreeDiamond or TileID.TreeAmber;

    private static bool Salvageable(int type)
    {
        if (type is TileID.MinecartTrack or TileID.MarbleColumn || TreeTrunk(type)) return true;
        if (RopeTile(type) || PlatformTile(type) || type == TileID.Bubble ||
            type == ModContent.TileType<MiningConsole>() || Decoration(type)) return false;
        if (type is TileID.DemonAltar or TileID.ShadowOrbs or TileID.PlanteraBulb or TileID.Larva) return false;
        if (type is TileID.WoodenBeam or TileID.MushroomBeam or TileID.RichMahoganyBeam or TileID.BorealBeam)
            return true;
        if (Container(type)) return true;
        if (Main.tileContainer[type] || TileID.Sets.BasicChestFake[type]) return false;
        if (type is TileID.Statues or TileID.AlphabetStatues or TileID.MushroomStatue or TileID.Tombstones ||
            TileID.Sets.Torch[type]) return true;
        if (type >= TileID.Count) return false;
        if (TileID.Sets.IsAMechanism[type] || TileID.Sets.IsATrigger[type] || RollingObject(type) ||
            type is TileID.ActiveStoneBlock or TileID.InactiveStoneBlock or TileID.Explosives or TileID.PressurePlates)
            return true;
        return Main.tileFrameImportant[type] && TileObjectData.GetTileData(type, 0) != null;
    }

    // Only dismantle the object touched by the work face. Verify its full footprint first.
    private void Salvage(Miner m, Point p, bool allowPlatform = false, bool sealingLiquid = false)
    {
        Tile tile = Main.tile[p.X, p.Y];
        int type = tile.TileType;
        bool platform = allowPlatform && PlatformTile(type);
        // Only a touching vanilla boulder may extend beyond a side wall.
        bool EdgeBoulder(Point cell) => type == TileID.Boulder && !sealingLiquid &&
            (InBounds(new(cell.X - 1, cell.Y)) || InBounds(new(cell.X + 1, cell.Y)));
        if ((!InBounds(p) && !EdgeBoulder(p)) || !tile.HasTile || (!platform && !Salvageable(type)) ||
            ProtectionAt(p, out _, sealingLiquid) != null) { Block(m, p); return; }
        // Rail frames encode connections, not a furniture footprint.
        bool rail = type == TileID.MinecartTrack;
        bool tree = TreeTrunk(type);
        var data = rail || tree || platform ? null : TileObjectData.GetTileData(tile);
        Point16 top = data == null ? new Point16(p.X, p.Y) : TileObjectData.TopLeft(p.X, p.Y);
        int width = data?.Width ?? 1, height = data?.Height ?? 1;
        bool boulder = RollingObject(type);
        if (boulder && data == null)
        {
            top = new Point16(p.X - tile.TileFrameX / 18 % 2, p.Y - tile.TileFrameY / 18 % 2);
            width = height = 2;
        }
        if (!WorldGen.InWorld(top.X, top.Y, 12) || !WorldGen.InWorld(top.X + width - 1, top.Y + height - 1, 12))
        { Block(m, p); return; }
        bool allowEdge = width == 2 && height == 2 && type == TileID.Boulder && !sealingLiquid &&
            (InBounds(p) || EdgeBoulder(p)) && p.X >= top.X && p.X < top.X + 2 && p.Y >= top.Y && p.Y < top.Y + 2;
        bool chest = Container(type);
        // Validate every piece before a single native break. Other cells of the
        // same object may be submerged too. Leave their liquid to the seal pass.
        if (sealingLiquid && (p.X < top.X || p.X >= top.X + width || p.Y < top.Y || p.Y >= top.Y + height))
        { Block(m, p, "invalid-footprint"); return; }
        for (int x = top.X; x < top.X + width; x++)
        for (int y = top.Y; y < top.Y + height; y++)
        {
            Tile part = Main.tile[x,y];
            if (boulder && ((!InBounds(new(x, y)) && (!allowEdge || y < Mouth.Y || y >= Mouth.Y + Depth ||
                    ProtectionAt(new(x, y), out _) != null)) || !part.HasTile || part.TileType != type ||
                !WorldGen.CanKillTile(x, y)))
            { Block(m, p, "boulder-protected"); return; }
            Point cell = new(x, y);
            if (cell.Y >= BottomLimit || Temple(cell)) { Block(m, cell); return; }
            if (sealingLiquid && (!InBounds(cell) || !part.HasTile || part.TileType != type ||
                ProtectionAt(cell, out _, sealingLiquid: true) != null ||
                (data != null && !TileObjectData.TopLeft(x, y).Equals(top)) ||
                (!chest && !WorldGen.CanKillTile(x, y))))
            { Block(m, cell, "protected-footprint"); return; }
            if (room?.Protects(cell) == true || (Unsafe(part) && !sealingLiquid) ||
                TileEntity.ByPosition.ContainsKey(new Point16(x,y)))
            { Block(m, new(x, y)); return; }
        }

        if (chest)
        {
            int index = Chest.FindChest(top.X, top.Y);
            void StopChest(string reason)
            {
                Trace(m, $"chest-stop reason={reason} tile={p} origin={top} type={type} index={index} frame={tile.TileFrameX},{tile.TileFrameY}");
                Block(m, p, reason);
            }
            if (index < 0 || index >= Main.chest.Length || Main.chest[index] is not Chest box)
            { StopChest("chest-missing"); return; }
            for (int x = top.X; x < top.X + width; x++)
            for (int y = top.Y; y < top.Y + height; y++)
            {
                Tile part = Main.tile[x, y];
                if (!part.HasTile || part.TileType != type || !TileObjectData.TopLeft(x, y).Equals(top))
                { StopChest("chest-incomplete"); return; }
            }
            if ((!Main.dedServ && Main.LocalPlayer.chest == index) || Chest.UsingChest(index) >= 0)
            { StopChest("chest-busy"); return; }
            if (Chest.IsLocked(top.X, top.Y))
            {
                int style = Main.tile[top.X, top.Y].TileFrameX / 36;
                if (type != TileID.Containers || width != 2 || height != 2 || style is not (2 or 4))
                { StopChest("chest-locked"); return; }
                int keyType = style == 2 ? ItemID.GoldenKey : ItemID.ShadowKey;
                if (RoomKey(keyType) is not Item key)
                { StopChest(style == 2 ? "gold-key" : "shadow-key"); return; }
                if (!Chest.Unlock(top.X, top.Y) || Chest.IsLocked(top.X, top.Y))
                { StopChest("chest-locked"); return; }
                if (style == 2 && --key.stack == 0) key.TurnToAir();
                Trace(m, $"chest-unlocked tile={top} key={keyType} consumed={style == 2}");
                return;
            }
            if (reportedChests.Add(new(top.X, top.Y))) Main.NewText(Text("ChestFound", top.X, top.Y));
            // Transfer directly from the live slot, never a saved copy. Recheck
            // use and lock state on each visit and leave any overflow in place.
            foreach (Item stack in box.item)
            {
                if (stack.IsAir) continue;
                int before = stack.stack, itemType = stack.type;
                Stow(m, stack);
                int left = stack.IsAir ? 0 : stack.stack;
                Trace(m, $"chest-loot tile={top} type={itemType} stored={before-left} remaining={left}");
                if (left > 0) CargoFull(m);
                return;
            }
            if (!Chest.CanDestroyChest(top.X, top.Y) || !WorldGen.CanKillTile(p.X, p.Y))
            { StopChest("chest-removal-denied"); return; }
        }
        if (!m.Cargo.Any(i => i.IsAir)) { CargoFull(m); return; }
        if (!WorldGen.CanKillTile(p.X, p.Y)) { Block(m, p, "break-denied"); return; }
        if (boulder)
        {
            MiningBoulderCleanup.Site = top;
            try { BreakForLoot(m, p, "boulder"); }
            finally { MiningBoulderCleanup.Site = null; }
        }
        else BreakForLoot(m, p, chest ? "chest-body" : rail ? "rail" : tree ? "tree" : "furniture");
        if (Main.tile[p.X, p.Y].HasTile && Main.tile[p.X,p.Y].TileType == type)
        { Block(m, p, "tile-unchanged"); return; }
        Trace(m, $"salvage tile={p} type={type} chest={chest}");
        CollectPending(m);
    }

    private Item? RoomKey(int type) => Connected && room?.Valid == true
        ? Supplies[KeyRow].FirstOrDefault(item => !item.IsAir && !item.favorited && item.type == type)
        : null;

    private void CargoFull(Miner m)
    {
        m.Status = "Full";
        if (Automation.FullReturn) ReturnHome(m, "cargo-full");
    }

    private static void Stow(Miner m, Item item) => Stow(m.Cargo, item);

    private static void Stow(Item[] slots, Item item)
    {
        foreach (Item stored in slots)
        {
            if (stored.IsAir || stored.type != item.type || stored.stack >= stored.maxStack) continue;
            ItemLoader.TryStackItems(stored, item, out _);
            if (item.IsAir) { item.TurnToAir(); return; }
        }
        int slot = Array.FindIndex(slots, s => s.IsAir);
        if (slot < 0) return;
        slots[slot] = item.Clone();
        item.TurnToAir();
    }
}
