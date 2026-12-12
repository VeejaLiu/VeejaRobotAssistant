using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace VeejaRobotAssistant.Content.Combat;

public sealed partial class CombatSentinel
{
    internal void Reanchor()
    {
        Anchor = Bound(NPC.Center);
        Kit.ChestX = Kit.ChestY = -1;
    }

    internal bool Battery(Player player)
    {
        if (!CanManage(player) || Kit.Charge >= MaxCharge || !Consume<CombatBattery>(player))
            return false;
        Kit.Charge = Math.Min(MaxCharge, Kit.Charge + MaxCharge * .35f);
        return true;
    }

    internal bool Repair(Player player)
    {
        if (!CanManage(player) || Kit.Durability >= MaxDurability)
            return false;
        int slot = Array.FindIndex(player.inventory, 0, 50,
            i => !i.IsAir && !i.favorited && i.type == ItemID.Wire);
        if (slot < 0)
            return false;
        Spend(player.inventory[slot]);
        Kit.Durability = Math.Min(MaxDurability, Kit.Durability + (MaxDurability + 3) / 4);
        Kit.Disabled = false;
        hurtCooldown = 60;
        return true;
    }

    internal bool Upgrade(Player player)
    {
        if (!CanManage(player))
            return false;
        if ((Kit.Tier == 1 && Consume<UpgradeII>(player)) || (Kit.Tier == 2 && Consume<UpgradeIII>(player)))
        {
            Kit.Tier++;
            SoundEngine.PlaySound(SoundID.Item4, NPC.Center);
            return true;
        }
        return false;
    }

    internal void ClampVitals()
    {
        Kit.Charge = Math.Min(Kit.Charge, MaxCharge);
        Kit.Durability = Math.Min(Kit.Durability, MaxDurability);
    }

    private static bool Consume<T>(Player player) where T : ModItem
    {
        int slot = Array.FindIndex(player.inventory, 0, 50, i => !i.IsAir && !i.favorited && i.ModItem is T);
        if (slot < 0)
            return false;
        Spend(player.inventory[slot]);
        return true;
    }

    private static void Spend(Item item)
    {
        if (--item.stack <= 0)
            item.TurnToAir();
    }

    internal bool BindChest()
    {
        if (Kit.Level(ChipBranch.Supply) != 3)
            return false;
        int selected = -1;
        float closest = 20f * 16f * (20f * 16f);
        for (int i = 0; i < Main.chest.Length; i++)
        {
            Chest? candidate = Main.chest[i];
            if (candidate is null || candidate.name != "VJ Ammo")
                continue;
            float d2 = Vector2.DistanceSquared(Anchor, ChestCenter(candidate));
            if (d2 <= closest)
            {
                closest = d2;
                selected = i;
            }
        }
        if (selected < 0)
            return false;
        Kit.ChestX = Main.chest[selected].x;
        Kit.ChestY = Main.chest[selected].y;
        return true;
    }

    private static Vector2 ChestCenter(Chest chest) => new(chest.x * 16f + 16, chest.y * 16f + 16);

    private void Resupply(Player player)
    {
        if (Kit.Mode != CombatMode.Guard || Kit.ChestX < 0 || Kit.Level(ChipBranch.Supply) != 3)
            return;
        int index = Chest.FindChest(Kit.ChestX, Kit.ChestY);
        if (index < 0 || index == player.chest || Main.chest[index] is not Chest chest || chest.name != "VJ Ammo" ||
            Vector2.DistanceSquared(NPC.Center, ChestCenter(chest)) > 320 * 320)
            return;
        // A designated chest, finite transfers and existing stacks first. Never mutate a
        // modded or prefixed stack in the chest unless it can be moved intact into an empty slot.
        foreach (Item stock in chest.item)
        {
            if (stock is null || stock.IsAir || stock.favorited || !CombatWeapon.SupportsAmmo(stock) || !stock.consumable)
                continue;
            bool usable = false;
            for (int hand = 0; hand < Kit.WeaponCount; hand++)
            {
                Item weapon = Kit.Items[hand];
                usable |= CombatWeapon.For(weapon) == WeaponKind.Ranged && weapon.useAmmo == stock.ammo;
            }
            if (!usable)
                continue;
            int empty = -1;
            for (int i = CombatLoadout.AmmoStart; i < CombatLoadout.AmmoStart + Kit.AmmoCount; i++)
            {
                Item reserve = Kit.Items[i];
                if (reserve.IsAir) { if (empty < 0) empty = i; continue; }
                if (reserve.type != stock.type || reserve.prefix != stock.prefix || reserve.stack >= reserve.maxStack)
                    continue;
                if (ItemLoader.CanStack(reserve, stock))
                {
                    ItemLoader.StackItems(reserve, stock, out _, numToTransfer: Math.Min(120, reserve.maxStack - reserve.stack));
                    if (stock.stack <= 0) stock.TurnToAir();
                    return;
                }
            }
            if (empty >= 0)
            {
                Kit.Items[empty] = ItemLoader.TransferWithLimit(stock, 120);
                if (stock.stack <= 0) stock.TurnToAir();
                return;
            }
        }
    }
}
