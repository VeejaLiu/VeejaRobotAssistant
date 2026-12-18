---
title: "Robot Assistant changelog and version history"
description: "Track Robot Assistant releases, Steam Workshop status, new sentinels and save migration notes."
---
# Robot Assistant · Updates

<ReleaseBadge mod="robots" />

## 0.3.0 · Unreleased {#v0-3-0}

In single player, use `/vjra all` for all five robot types, a blank chassis, all eight combat chips, both upgrades and supplies. Leave 44 regular inventory slots empty. Use `/vjra init garden` or `/vjra init woodland` for one farming kit. Plain `/vjra init` still gives both. The mining kit (`/vjra mine`) includes a shared Gold Pickaxe and 30 each of Iron Bars and Gold Bars for both fleet upgrades.

## 0.2.0 · 2026-12-16 {#v0-2-0}

Fishing, Mining and Combat Sentinels join the workers. Shared commands, escort formations, mine supplies and potion bonuses are included.

### Mining fleet save migration {#mining-migration}

Older worlds keep unlocked movement and cargo levels (including legacy level IV compatibility). Former drill levels no longer apply and have been replaced by a shared pickaxe slot; insert an unfavorited pickaxe under **Upgrades** on the Mining Control Computer before restarting an old mine.

### Combat chip save migration {#combat-chip-migration}

Old tier III Fire Control, Supply and Armor chips convert to tier II in the same family, and the old Nanorepair chip becomes Armor II. Sonar, Spell Specialist and the retired Melee Specialist become Blank Chip Templates; equipped templates move to the robot backpack when possible, or can be removed from their original slots if full.

---

[Guide](./index.md) · [Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/VeejaRobotAssistant)
