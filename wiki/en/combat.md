---
title: "Combat Sentinel – equipment, escort and patrol"
description: "Equip weapons, ammo and chips, choose a combat mode and set targeting priorities and multiplayer patrol range."
---
# Combat Sentinel – equipment, escort and patrol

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

![Combat Sentinel – equipment, escort and patrol](/combat.gif)

[Crafting](./craft.md) · [Robot Assistant](./robots.md) · [Multiplayer](./online.md)

---

[Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/VeejaRobotAssistant)
