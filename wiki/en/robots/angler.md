---
title: "Fishing Sentinel – tackle, pond size and cargo"
description: "Equip a Fishing Sentinel, check liquid range and pool size, then upgrade catch storage from 20 to 60 slots."
---
# Fishing Sentinel

The Fishing Sentinel casts from shore and collects catches automatically. For player casting with `K`, use [Auto Fishing](../fishing/index.md).

<div class="recipe-card">

![Folded Fishing Sentinel sprite](/FishingSentinelRemote.png) **[Folded Fishing Sentinel recipe and total cost](./craft.md#fishingsentinelremote)** — 1 Blank Robot, 1 Wood Fishing Pole, 3 Worms

</div>

## Deployment {#deploy}

1. Craft a [Folded Fishing Sentinel](./craft.md#fishingsentinelremote) at an Iron or Lead Anvil. Crafting equips the Wood Fishing Pole and **3** Worms in its Tackle tab automatically.
2. Stand on shore and use the folded item to deploy.

## Daily use {#daily-use}

1. Talk to the sentinel and open **Manage → Tackle** to swap the pole or restock up to **5 stacks** of bait.
2. Bait is consumed left to right; Truffle Worms cannot be equipped.
3. Open **Manage → Warehouse** and click **Take all** to collect catches across pages while leaving tackle equipped; excess stays in its original slots.

![Fishing Sentinel management UI: Tackle tab, pole slot and 5 bait slots highlighted](/ui/tackle.png)

![Fishing Sentinel management UI: Warehouse tab and Take all button highlighted](/ui/catch.png)

<RobotDemo kind="angler" />

The closest living player to the fishing spot supplies potion bonuses. Fishing Potion adds 15 fishing power and Crate Potion increases crate chances. Turn in quest fish yourself.

## Status and diagnostics {#status}

Open **Manage → Fishing power** and **Status** to inspect live readings:

- **Effective liquid tiles**: Continuous fishable tiles counted downward from the surface; requires at least **75 tiles**.
- **Fishing power**: Determined by the sentinel's own pole and bait, independent of your held fishing pole.
- **Last catch**: Shown under **Status** to confirm casts are completing normally.

![Fishing Sentinel management UI: Fishing power tab, current fishing power and effective pond size highlighted](/ui/power.png)

![Fishing Sentinel casting in-game](/live/angler.png)

## Upgrades {#upgrades}

Only storage can be upgraded. Expand twice under **Manage → Upgrades** for **8** Iron/Lead Bars and **8** Gold/Platinum Bars in total.

<!-- specs:angler-upgrades -->
| Tier | Cost | Storage |
| --- | --- | --- |
| I | Base | 20 slots |
| II | 8 Iron or Lead Bars | 40 slots |
| III | 8 Gold or Platinum Bars | 60 slots |
<!-- /specs -->

- Upgrades consume only [unfavorited](./index.md#terms) bars in your inventory.

## Repair and downtime {#repair}

- Base health is **250** HP; work pauses below **20%** health.
- After **10 seconds** without damage it recovers **1%** per second; click the health bar to spend **1** unfavorited Iron or Lead Bar for **25%** HP.
- Lethal damage starts a **60-second** rebuild in place (**15 seconds** saved per bar) while keeping tackle and catches.

## Troubleshooting {#troubleshooting}

### Why is the sentinel not casting? {#not-casting}

| Check | Requirement |
| --- | --- |
| **Surface** | Reachable within **20 tiles** horizontally and **12** vertically |
| **Pond** | At least **75** effective liquid tiles |
| **Warehouse** | At least **1** free cargo slot |
| **Tackle** | A fishing pole and usable bait equipped in Tackle |

## Multiplayer {#multiplayer}

Nearby players can run `/robot status` to find the ID, then use `/robot <id> take`, `/robot <id> cargo` and `/robot <id> recall`. See [Multiplayer](./online.md).

## Related pages {#related}

[Crafting](./craft.md) · [Robot Assistant](./index.md) · [Multiplayer](./online.md) · [Auto Fishing](../fishing/index.md)

---

[Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/VeejaRobotAssistant)
