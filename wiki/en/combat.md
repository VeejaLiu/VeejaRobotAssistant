---
title: "Combat Sentinel – equipment, escort and patrol"
description: "Compare MK-I to MK-III stats, combat chip recipes, gem substitutions and patrol settings in Robot Assistant for Terraria."
---
# Combat Sentinel – equipment, escort and patrol

![Item](/CombatFolded.png) [Recipe and total cost](./craft.md#combatfolded)

<RobotDemo kind="combat" />

## Chassis and slots

| Folded chassis | Weapons | Ammo | Chips |
|---|---|---|---|
| ![MK-I](/CombatFolded.png) MK-I | 1 | 2 | 1 |
| ![MK-II](/CombatFoldedTier2.png) MK-II | 1 | 4 | 2 |
| ![MK-III](/CombatFoldedTier3.png) MK-III | 2 | 4 | 3 |

Craft the [retrofits](./craft.md#upgradeii) at an anvil. Keep them unfavorited in your inventory. Deploy the sentinel and apply MK-II, then MK-III in Manage → Upgrades. Durability and repair progress carry over proportionally.

### Example loadouts

Place chips in unlocked slots under Equipment. For uptime, start with Armor and add Self-Repair. For long patrols, swap one for Supply. Switch chassis in the diagram above to preview a progression.

- [![I](/Stabilizer.png) Fire Control I](./craft.md#stabilizer) → [![II](/Predictive.png) Fire Control II](./craft.md#predictive)
- [![I](/Recycler.png) Supply I](./craft.md#recycler) → [![II](/PrecisionFeed.png) Supply II](./craft.md#precisionfeed)
- [![I](/Alloy.png) Armor I](./craft.md#alloy) → [![II](/Deflector.png) Armor II](./craft.md#deflector)
- [![I](/RepairChipI.png) Self-Repair I](./craft.md#repairchipi) → [![II](/RepairChipII.png) Self-Repair II](./craft.md#repairchipii)

Combat Sentinels start in Guard mode. To follow the player, select Escort under Manage → Combat settings. Dialogue and management hold the robot in place until closed.

## How do I set patrol range?

Choose Patrol, move the anchor and select nearest, strongest or boss targeting. In multiplayer, find the ID with `/robot status`. For robot 5, use `/robot 5 mode patrol` and `/robot 5 range 24` for a 24-tile radius. The allowed range is 6–40 tiles.

## Why does it only fire a laser?

Check weapons and ammo in Equipment. The fallback laser fires when no usable weapon is available. Slots marked × require chassis upgrades. Equip chips on the same tab and check Upgrades for the next recipe.

## Chassis upgrades

| Chassis | Base HP | Recovery per second | Repair time | Retrofit at an anvil |
|---|---:|---:|---:|---|
| MK-I | 600 | 0.5% | 60 s | Initial |
| MK-II | 1000 | 1% | 30 s | 10 Iron/Lead + 5 Silver/Tungsten Bars |
| MK-III | 1600 | 1.5% | 15 s | 10 Gold/Platinum Bars + 3 gems |

Base recovery begins three seconds after the last attack or hit. Each chassis starts at 80% damage before bonuses. Both mounts share a cooldown. If the first cannot fire, the second can take over.

## Chip recipes and upgrades

![Left to right: Fire Control, Supply, Armor and Self-Repair. Level I above, level II below.](../assets/combat-chips.png)

Left to right: Fire Control, Supply, Armor and Self-Repair. Level I above, level II below.

| Family | Level I · add to 1 Blank Chip Template | Level II · add gems to level I and 5 Gold/Platinum Bars |
|---|---|---|
| Fire Control | 2 Lenses | 3 Rubies |
| Supply | 25 Wooden Arrows or 25 Musket Balls | 3 Topaz or Amber |
| Armor | 5 Iron/Lead Bars | 3 Sapphires |
| Self-Repair | 3 Lesser Healing Potions | 3 Emeralds |

Use an Iron or Lead Anvil. A blank template costs 3 Copper/Tin Bars and 2 Glass. Mix Diamonds into any gem requirement. Upgrade with the previous chip, without another template. MK-I, II and III have 1, 2 and 3 slots respectively. Equip at most one chip per family, at either level.

| Family | I | II (total benefits) |
|---|---|---|
| Fire Control | Removes chassis spread, leads moving targets and adds 5% damage | Same aim benefits, +10% damage and +10 percentage points of critical chance |
| Supply | 25% extra ammo saving chance and auto-refill from the backpack | 50% extra chance, auto-refill and direct backpack use when slots are full |
| Armor | +30% max HP, 10 less damage per hit | +60% max HP, 20 less damage per hit and knockback immunity |
| Self-Repair | +50% out-of-combat recovery, 25% shorter downtime | Double out-of-combat recovery, half downtime, 0.5% max HP per second during combat |

Combat recovery replaces ordinary recovery until three seconds after the last attack or hit. Swapping chips preserves repair progress. Armor no longer prevents lava damage. Moving-target prediction requires Fire Control on all chassis.

Old tier III Fire Control, Supply and Armor chips become tier II in the same family. The old Nanorepair chip therefore becomes Armor II. Sonar, Spell Specialist and the retired Melee Specialist become blank templates. Equipped templates move to the robot backpack when possible. If full, remove them from their original slots.

![Combat Sentinel – equipment, escort and patrol](/combat.gif)

[Crafting](./craft.md) · [Robot Assistant](./robots.md) · [Multiplayer](./online.md)

---

[Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/VeejaRobotAssistant)
