---
title: "Robot Assistant changelog and version history"
description: "Track Robot Assistant releases, Steam Workshop status, new sentinels and save migration notes."
---
# Robot Assistant · Updates

<ReleaseBadge mod="robots" />

## 0.3.0 · 2026-12-20 {#v0-3-0}

- All five robots now exchange every 100 coins deposited for one coin of the next denomination, up to platinum. They keep the original coins if there is no room for change.
- Drag the title bar to save a separate window position for each robot type.
- Robot thrusters now light nearby terrain during flight and dim while hovering.
- Garden and Woodland Sentinels now descend after working overhead and approach stationary players in their work area.
- Garden Sentinels now collect herbs and seeds first and pause harvesting when storage is full.
- Balanced mode now protects the last pot of each herb type. Replant in place reserves one matching seed per harvested pot.
- Woodland Sentinels now fly over slopes, steer around obstacles and skip unreachable targets in sealed rooms.
- Reduced the default Woodland Sentinel work area from 121 × 61 to 41 × 21 tiles. Saved areas are unchanged.
- Rearranged work area controls for Garden and Woodland Sentinels into an inverted T.
- Each Mining Sentinel now costs one standard pickaxe to craft. The shared pickaxe in the Mining Computer still determines mining power and speed.
- In single player, right-click a Mining Sentinel and select Pack to inspect its cargo.
- Added pages to the miner list and a server setting for deployed miners per world. The default is 8, adjustable from 1 to 32.
- Added −10, +10 and +100 buttons for mine depth and tunnel length on each side.
- Miners now reuse active shafts, avoid starting extra shafts when supplies run out and cancel redundant shafts once a tunnel opens.
- With ore tracking and flood prevention enabled, miners now replace each safe shoreline ore tile with one stone block as they mine it.
- Miners now check for water and lava above loose sand and seal freshly exposed lava with stone.
- New Combat Sentinels now follow the player in Escort mode by default.
- In Escort mode, Nearest now prioritizes enemies closest to the protected player.
- Combat Sentinels now inherit the deploying player’s active enemy banner bonuses to damage and defense.
- Combined equipment and inventory in one panel. Combat Sentinel packs can now be upgraded independently from 20 to 40 and then 60 slots.
- Combat Sentinels can now use the Falcon Blade, Fruitcake Chakram and boomerangs. They wait for returning weapons before throwing again.
- Throwing Knives, Poisoned Knives and Shuriken now go directly in the weapon slot. Each successful throw consumes one.
- Combat Sentinels can now collect multiple drops while flying or fighting. When idle, they retrieve enemy drops within 40 tiles.
- Improved collection of submerged drops and items stuck near obstacles.
- Single player and multiplayer now use /vjra mine. Robot Settings groups local preferences and mining automation.
- Standard builds retain automatic exploration and robot management. Fast mining, unlimited supplies, diagnostic logs and test commands require a developer build. Standard builds ignore old debug settings.
- Developer builds now log garden, woodland and mining activity in the background, with optional chat summaries. Developers can grant individual supplies and adjust fleet levels.

## 0.2.0 · 2026-12-16 {#v0-2-0}

Fishing, Mining and Combat Sentinels join the workers. Shared commands, escort formations, mine supplies and potion bonuses are included.

### Mining fleet save migration {#mining-migration}

Older worlds keep unlocked movement and cargo levels (including legacy level IV compatibility). Former drill levels no longer apply and have been replaced by a shared pickaxe slot; insert an unfavorited pickaxe under **Upgrades** on the Mining Control Computer before restarting an old mine.

### Combat chip save migration {#combat-chip-migration}

Old tier III Fire Control, Supply and Armor chips convert to tier II in the same family, and the old Nanorepair chip becomes Armor II. Sonar, Spell Specialist and the retired Melee Specialist become Blank Chip Templates; equipped templates move to the robot backpack when possible, or can be removed from their original slots if full.

---

[Guide](./index.md) · [Installation](./install.md) · [FAQ](./faq.md) · [Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/VeejaRobotAssistant)
