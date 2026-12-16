using System;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace VeejaRobotAssistant.Content.Robots.Mining;

public sealed partial class MiningStation
{
    private Item pickaxe = new();
    internal Item Pickaxe => pickaxe;
    private static bool IsPickaxe(Item item) =>
        !item.IsAir && item.stack == 1 && item.pick > 0 && item.useTime > 0;
    internal bool HasPickaxe => IsPickaxe(pickaxe);
    internal int PickPower => HasPickaxe ? pickaxe.pick : 0;
    internal int DigTicks => HasPickaxe ? pickaxe.useTime : 1;
    internal string ToolSummary => HasPickaxe
        ? Text("PickStats", pickaxe.HoverName, PickPower, DigTicks) : Text("NeedPickaxe");

    // Use Terraria's per-hit calculation (including tile resistance and mod tiles).
    // Some tiles update a hit buffer. Keep that buffer separate from every real player.
    private Player? probe;
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "GetPickaxeDamage")]
    private static extern int DamagePerHit(Player player, int x, int y, int power, int hitIndex, Tile tile);

    private int PickDamage(Point p, int? power = null) =>
        DamagePerHit(probe ??= new Player(), p.X, p.Y, power ?? PickPower, 0, Main.tile[p.X, p.Y]);

    // Exchange the original item, including its prefix and mod data. No copies or auto-consumption.
    internal bool ExchangePickaxe(ref Item incoming)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !Connected ||
            (incoming.IsAir ? pickaxe.IsAir : incoming.favorited || !IsPickaxe(incoming))) return false;
        (pickaxe, incoming) = (incoming, pickaxe);
        CancelDispatch();
        if (!HasPickaxe) Running = AwaitingMiner = false;
        foreach (Miner miner in Fleet)
        {
            miner.Scanned = null;
            miner.DrillTarget = null;
            miner.DrillTime = 0;
        }
        if (HasPickaxe)
        {
            foreach (Route route in WorkRecords)
            {
                if (route.RetryPower > PickPower) continue;
                route.RetryPower = int.MaxValue;
                route.Obstacle = null;
                route.ProblemKey = null;
            }
            WakeDispatch();
            if (Running && Automation.Rope && Routes.Count > 0) TryReturnForOre();
        }
        return true;
    }
}
