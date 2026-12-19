---
title: "Combat Sentinel – equipment, escort and patrol"
description: "Compare MK-I to MK-III stats, recommended progression, four chip families and patrol settings in Robot Assistant for Terraria."
---
# Combat Sentinel

The Combat Sentinel equips weapons, ammo and chips to guard your base, escort you or patrol a defined range.

Combat Sentinels inherit the deployer’s active enemy banner bonuses to damage and protection. Protection covers contact and attributed enemy shots, including when Vacuum Bags is installed. Lava damage is unchanged.

<div class="recipe-card">

![Folded Combat Sentinel sprite](/CombatFolded.png) **[Folded Combat Sentinel recipe and total cost](./craft.md#combatfolded)** — 1 Blank Robot, 2 Lenses

</div>

## Recommended progression {#progression}

1. **Early game (MK-I, 1 chip slot)**: Start with [Armor Chip I](./craft.md#alloy) for uptime and fewer shutdowns.
2. **Mid game (MK-II, 2 chip slots)**: Add [Self-Repair Chip I](./craft.md#repairchipi) or [Supply Chip I](./craft.md#recycler) for sustain or ammo conservation.
3. **Late game (MK-III, 3 chip slots)**: Run Armor II + Self-Repair II + Fire Control II alongside dual weapon mounts.

<RobotDemo kind="combat" />

## Deployment {#deploy}

1. Craft a [Folded Combat Sentinel](./craft.md#combatfolded) at an Iron or Lead Anvil.
2. Use the folded item to deploy, then talk to it and select **Manage**.
3. Dialogue and management hold the sentinel in place until closed.

## Daily use {#daily-use}

1. Open **Manage → Equipment** and insert weapons, ammo and chips.
2. Slots marked `×` unlock as you upgrade the chassis.
3. Both weapon mounts share a cooldown, and the second takes over when the first cannot fire; without a usable weapon, the sentinel fires a fallback laser.

![Combat Sentinel management UI: Equipment tab and weapon, ammo and chip slots highlighted](/ui/equipment.png)

![Combat Sentinel escort and patrol diagram (animated illustration)](/combat.gif)

## Blades and returning weapons {#melee}

- Equip a **Falcon Blade** or another ordinary contact sword. The sentinel closes in and hits enemies along the swing arc. Tools, thrusts, channelled attacks and projectile-based swords are excluded.
- **Fruitcake Chakram, Thorn Chakram, Wooden Boomerang, Enchanted Boomerang, Ice Boomerang, Flamarang, Trimarang, Bananarang, Light Disc and Bloody Machete** share one return pattern. Each mount throws one at a time and waits for it to return after a hit, tile collision or maximum range. These weapons are reusable. Individual special effects are not simulated.

## Storage upgrades {#storage}

Open **Manage → Upgrades** at any chassis tier. Spend 8 Iron or Lead Bars to expand from 20 to 40 slots, then 8 Gold or Platinum Bars to reach 60. Mix either pair. Use the arrows on the Equipment page to switch between pages of 20 slots. In multiplayer, use `/robot 5 cargo` with the actual NPC ID.

## Auto-loot {#auto-loot}

Combat Sentinels can pull in multiple enemy drops while flying past, even in combat. When idle, they seek drops within 40 tiles. Idle sentinels move closer to submerged or stuck drops.

Enabled by default. Toggle it per robot under **Manage → Equipment → Backpack**. Drops fall naturally for half a second. Living players within 4 tiles get one second of priority. Items being picked up remain protected. After that, the nearest eligible sentinel within 14 tiles pulls in visible drops.

Sentinels approach the nearest drop. Once a normal drop is drawn within 8 tiles, they can head to the next one or return home. The search also stays within 40 tiles of the guard post, patrol route or escort position. Combat and keeping up with the player take priority. Unreachable drops are skipped temporarily.

All unlocked backpack pages are used. Excess stays on the ground. Player drops, health and mana pickups, boss treasure bags and private drops are excluded.

In multiplayer, use `/robot 5 loot off` or `/robot 5 loot on`. Replace 5 with the robot’s NPC ID.

## Settings {#settings}

Combat Sentinels start in **Escort** mode. Open **Manage → Combat settings** to switch modes and target priority:

| Mode | Behavior |
| --- | --- |
| **Guard** | Holds position near its deployment point and engages enemies in range |
| **Escort (default)** | Follows the player and assists in combat |
| **Patrol** | Patrols around a custom anchor with a radius of **6–40 tiles** |

Target priority can be set to **nearest**, **strongest** or **boss**. In Escort mode, Nearest prioritizes enemies closest to the protected player. Guard and Patrol measure from the sentinel. Only visible enemies in range qualify.

![Combat Sentinel management UI: Combat settings tab, mode/priority buttons and patrol anchor/range controls highlighted](/ui/patrol.png)

The deployer’s active potions can boost compatible weapons and chassis defenses. See [potion effects](https://github.com/VeejaLiu/VeejaTerrariaMods/blob/main/ModSources/VeejaRobotAssistant/docs/combat-sentinel.md#potion-effects).

## Upgrades {#upgrades}

### Chassis upgrades and slots {#chassis}

Craft [retrofits](./craft.md#upgradeii) at an Iron or Lead Anvil and keep them [unfavorited](./index.md#terms). Deploy the sentinel and apply MK-II, then MK-III under **Manage → Upgrades**. Durability and repair progress carry over proportionally, and every chassis starts at **80%** base damage.

![Combat Sentinel management UI: Upgrades tab and chassis retrofit button highlighted](/ui/upgrade.png)

<!-- specs:combat-chassis -->
| Chassis | Weapons / Ammo / Chips | Base HP | Recovery / s | Repair time | Retrofit at an anvil |
| --- | --- | --- | --- | --- | --- |
| ![MK-I](/CombatFolded.png) MK-I | 1 / 2 / 1 | 600 | 0.5% | 60 s | Initial |
| ![MK-II](/CombatFoldedTier2.png) MK-II | 1 / 4 / 2 | 1000 | 1% | 30 s | 10 Iron/Lead + 5 Silver/Tungsten Bars |
| ![MK-III](/CombatFoldedTier3.png) MK-III | 2 / 4 / 3 | 1600 | 1.5% | 15 s | 10 Gold/Platinum Bars + 3 gems |
<!-- /specs -->

### Four chip families {#chips}

Equip at most **1** chip per family; any chassis can use level II chips. See [Crafting & Calculator](./craft.md#group-blankboard) for full recipes. Upgrading to level II requires no second Blank Chip Template, and Diamonds can replace any or all required gems.

<!-- specs:combat-chip-effects -->
| Family & recipes | Level I | Level II (total) |
| --- | --- | --- |
| ![Fire Control I](/Stabilizer.png) ![Fire Control II](/Predictive.png) **Fire Control** ([I](./craft.md#stabilizer) / [II](./craft.md#predictive)) | Removes chassis spread, leads moving targets and adds 5% damage | Same aim benefits, +10% damage and +10 percentage points of critical chance |
| ![Supply I](/Recycler.png) ![Supply II](/PrecisionFeed.png) **Supply** ([I](./craft.md#recycler) / [II](./craft.md#precisionfeed)) | 25% extra ammo saving chance and auto-refill from the backpack | 50% extra chance, auto-refill and direct backpack use when slots are full |
| ![Armor I](/Alloy.png) ![Armor II](/Deflector.png) **Armor** ([I](./craft.md#alloy) / [II](./craft.md#deflector)) | +30% max HP, 10 less damage per hit | +60% max HP, 20 less damage per hit and knockback immunity |
| ![Self-Repair I](/RepairChipI.png) ![Self-Repair II](/RepairChipII.png) **Self-Repair** ([I](./craft.md#repairchipi) / [II](./craft.md#repairchipii)) | +50% out-of-combat recovery, 25% shorter downtime | Double out-of-combat recovery, half downtime, 0.5% max HP per second during combat |
<!-- /specs -->

- Armor chips no longer prevent lava damage.
- Moving-target prediction requires Fire Control on all chassis.
- For legacy chip conversion notes, see [Robot Assistant Updates](./updates.md#combat-chip-migration).

## Repair and downtime {#repair}

- Out-of-combat recovery begins **3 seconds** after the last attack or hit (MK-I **0.5%/s**, MK-II **1%/s**, MK-III **1.5%/s**).
- With Self-Repair II equipped, combat recovery restores **0.5%** max HP per second during combat (does not stack with ordinary recovery).
- Defeated sentinels enter repair downtime (MK-I **60 s**, MK-II **30 s**, MK-III **15 s**); swapping chips preserves repair progress.

## Troubleshooting {#troubleshooting}

### Why does it only fire a laser? {#fallback-laser}

Check weapons and ammo under **Manage → Equipment**. The fallback laser fires when no weapon is equipped, ammo runs out or the equipped weapon cannot attack the current target.

### Can I mix gems to upgrade a level II chip? {#chip-gems}

Yes. Diamonds can replace any or all three required gems when upgrading a level I chip to level II.

## Multiplayer {#multiplayer}

Find the sentinel ID with `/robot status`. For robot 5, run `/robot 5 mode patrol` and `/robot 5 range 24` to set a **24-tile** patrol radius (allowed range **6–40 tiles**). See [Multiplayer](./online.md).

## Related pages {#related}

[Crafting](./craft.md) · [Robot Assistant](./index.md) · [Multiplayer](./online.md) · [Updates](./updates.md)

---

[Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/VeejaRobotAssistant)
