---
title: "Robot Assistant for Terraria – overview and quick start"
description: "Get started with Terraria Robot Assistant in three steps, compare all five sentinels, and jump to each guide."
---
# Robot Assistant

Robot Assistant adds five deployable sentinels for gardening, forestry, fishing, mining and combat. No wire is needed at any step. Flying robots light up nearby terrain with their thrusters. The glow softens while hovering.

<ReleaseBadge mod="robots" />

All five robots exchange every 100 coins for one of the next denomination on deposit, up to platinum. If change needs more space, they keep the original coins.

Drag the title bar and release to save the position locally. Each robot type has its own position, shared across worlds. See [individual miner packs](./mining.md#cargo).

<div class="recipe-card">

![Blank Robot sprite](/BlankRobot.png) **[Blank Robot recipe and total cost](./craft.md#blankrobot)** — 10 Iron/Lead Bars, 10 Copper/Tin Bars, 10 Wood, 1 Fallen Star

</div>

## Quick start in three steps {#quick-start}

1. **Craft a Blank Robot**: Make a [Blank Robot](./craft.md#blankrobot) at an Iron or Lead Anvil.
2. **Choose a specialty**: Add specialty materials at the same anvil to craft a folded sentinel. The job is permanent; recalling preserves both job and inventory.
3. **Deploy and manage**: Use the folded item at your work site, then talk to the sentinel and open **Manage** to adjust area, supplies and upgrades.

<RobotDemo kind="robots" />

## Sentinel comparison {#comparison}

<!-- specs:overview -->
<div class="sentinel-overview">

| Sentinel | Role | Specialty materials | Upgrades | Prerequisites |
| --- | --- | --- | --- | --- |
| ![Garden Sentinel](/GardenSentinelRemote.png) [Garden Sentinel](./garden.md) | Harvests mature potion herbs and replants seeds | Blank Robot + 3 Daybloom Seeds + 3 Clay Pots | Speed, Storage | Clay pots or planter boxes in the area and herb seeds in Warehouse |
| ![Woodland Sentinel](/WoodlandSentinelRemote.png) [Woodland Sentinel](./woodland.md) | Fells forest and Hallow trees and replants acorns | Blank Robot + 1 Copper/Tin Axe + 10 Acorns | Speed, Storage | Cleared planting ground, acorns and free slots in Warehouse |
| ![Fishing Sentinel](/FishingSentinelRemote.png) [Fishing Sentinel](./angler.md) | Casts from shore and collects catches automatically | Blank Robot + 1 Wood Fishing Pole + 3 Worms | Storage only | Reachable pond (≥75 liquid tiles) and at least 1 free cargo slot |
| ![Mining Sentinel](/MiningRemote.png) [Mining Sentinel](./mining.md) | Digs shafts, side tunnels and ore veins with a control computer | Blank Robot + 1 standard pickaxe + 10 Torches | Fleet Speed, Fleet Storage | Mining Control Computer in a valid room with a shared pickaxe |
| ![Combat Sentinel](/CombatFolded.png) [Combat Sentinel](./combat.md) | Guards, escorts or patrols with weapons, ammo and chips | Blank Robot + 2 Lenses | Chassis MK-I–III, 4 chip families | Equip weapons and ammo (uses fallback laser if empty) |

</div>
<!-- /specs -->

## Managing workers {#manage}

Use **Warehouse** to drag or Shift-click items. **Upgrades** shows repairs and material costs. **Status** shows the current task and lets you rename the worker. Press Esc to close the panel and hide its overlay.

Garden and Woodland Sentinels can pick up visible drops just beyond the work area, but only work inside it. Recall preserves names and cargo. Redeploying sets a new center.

## Key terms {#terms}

- **Garden & Woodland vs. Fishing, Mining & Combat**: Garden and Woodland Sentinels handle recurring planting and harvesting, while Fishing, Mining and Combat Sentinels handle specialized tasks and defense.
- **Unfavorited items**: Inventory items not starred with `Alt + Left-click`. Upgrades, repairs and the shared pickaxe slot only use unfavorited items so protected gear is never consumed by mistake.

## Detailed guides {#guides}

- [Garden Sentinel](./garden.md) — Automatic herb harvesting, Balanced and Replant in place strategies
- [Woodland Sentinel](./woodland.md) — Forest and Hallow logging, acorn replanting and clearance
- [Fishing Sentinel](./angler.md) — Tackle setup, pond requirements and cargo expansion
- [Mining Sentinel](./mining.md) — Mining Control Computer, shared pickaxe, shaft planning and fleet upgrades
- [Combat Sentinel](./combat.md) — MK-I to MK-III chassis, four chip families, escort and patrol
- [Crafting & Calculator](./craft.md) — All 18 item recipes and material total calculator
- [Multiplayer](./online.md) — Server requirements and shared `/robot` chat commands
- [Installation](./install.md) — Steam Workshop subscription, local builds and server setup
- [FAQ](./faq.md) — Troubleshooting rebuilds, shared pickaxes, chip gems and unfavorited items
- [Updates & Migration](./updates.md) — Version history and save migration notes

---

[Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/VeejaRobotAssistant)
