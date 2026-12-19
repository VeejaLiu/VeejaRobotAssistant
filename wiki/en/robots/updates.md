---
title: "Robot Assistant changelog and version history"
description: "Track Robot Assistant releases, Steam Workshop status, new sentinels and save migration notes."
---
# Robot Assistant · Updates

<ReleaseBadge mod="robots" />

## 0.2.1 · Unreleased {#v0-2-1}

The default Woodland Sentinel area shrinks from 121 × 61 to 41 × 21 tiles. Saved areas stay unchanged.

- Craft miners with spare pickaxes. Keep the strongest one for the shared slot. [Inspect each miner’s pack](./mining.md#cargo) in single player.
- Drag a window by its title bar to save its position for that robot type.
- Woodland Sentinels can fly over slopes and around obstacles. Flying robots illuminate nearby terrain.
- Developer builds log garden, woodland and mining activity by default. Chat summaries remain optional.

Standard builds retain automatic map exploration and robot management. Fast mining, unlimited supplies, diagnostic logs and test kits are exclusive to developer builds. Standard builds ignore old debug settings.

## 0.2.0 · 2026-12-16 {#v0-2-0}

Fishing, Mining and Combat Sentinels join the workers. Shared commands, escort formations, mine supplies and potion bonuses are included.

### Mining fleet save migration {#mining-migration}

Older worlds keep unlocked movement and cargo levels (including legacy level IV compatibility). Former drill levels no longer apply and have been replaced by a shared pickaxe slot; insert an unfavorited pickaxe under **Upgrades** on the Mining Control Computer before restarting an old mine.

### Combat chip save migration {#combat-chip-migration}

Old tier III Fire Control, Supply and Armor chips convert to tier II in the same family, and the old Nanorepair chip becomes Armor II. Sonar, Spell Specialist and the retired Melee Specialist become Blank Chip Templates; equipped templates move to the robot backpack when possible, or can be removed from their original slots if full.

---

[Guide](./index.md) · [Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/VeejaRobotAssistant)
