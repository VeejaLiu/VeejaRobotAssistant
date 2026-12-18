---
title: "Robot Assistant changelog and version history"
description: "Track Robot Assistant releases, Steam Workshop status, new sentinels and save migration notes."
---
# Robot Assistant · Updates

<ReleaseBadge mod="robots" />

## 0.2.1 · Unreleased {#v0-2-1}

Single-player test kits now use `/vjra get <kit>`. Use `/vjra get all` for five starter kits (up to 22 slots), `/vjra get robots` for the five robots and computer (6), or `/vjra get full` for the original loadout (44). Compatible stacks fill first. If the rest cannot fit, nothing is granted. Use `/vjra help` for individual kits.

## 0.2.0 · 2026-12-16 {#v0-2-0}

Fishing, Mining and Combat Sentinels join the workers. Shared commands, escort formations, mine supplies and potion bonuses are included.

### Mining fleet save migration {#mining-migration}

Older worlds keep unlocked movement and cargo levels (including legacy level IV compatibility). Former drill levels no longer apply and have been replaced by a shared pickaxe slot; insert an unfavorited pickaxe under **Upgrades** on the Mining Control Computer before restarting an old mine.

### Combat chip save migration {#combat-chip-migration}

Old tier III Fire Control, Supply and Armor chips convert to tier II in the same family, and the old Nanorepair chip becomes Armor II. Sonar, Spell Specialist and the retired Melee Specialist become Blank Chip Templates; equipped templates move to the robot backpack when possible, or can be removed from their original slots if full.

---

[Guide](./index.md) · [Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/VeejaRobotAssistant)
