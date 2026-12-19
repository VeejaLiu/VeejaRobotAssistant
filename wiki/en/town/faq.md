---
title: "NPC Happiness Display FAQ – housing distance and price caps"
description: "Understand why NPC shop prices stayed unchanged after moving houses, the 75% buy floor, readout indicator colors and multiplayer server rules."
---
# NPC Happiness Display · FAQ

## Why did moving an NPC have no effect on shop prices? {#price-unchanged}

Terraria measures neighbor proximity between assigned [housing flag coordinates](./index.md#neighbors) rather than where NPCs are currently standing. Confirm the two housing flags are **less than 25 tiles** apart and reopen dialogue to refresh; also note that Buy multipliers hit a hard floor at **75%**, so extra liked neighbors beyond 75% cannot lower prices further.

## Does a multiplayer server or teammate need to install this mod? {#server-not-needed}

No. NPC Happiness Display is a pure client-side readout mod that never writes to world or player saves, so you can use it freely when joining any tModLoader server.

## What do green checks, orange crosses and red lines mean? {#indicator-colors}

Green checks show active liked biome or neighbor bonuses that lower Buy prices and raise Sell rates; orange crosses list liked preferences that are not yet satisfied; red entries highlight crowding or disliked biome and neighbor penalties that raise prices.

## Why does a newly rescued or homeless town NPC show no panel? {#unhoused-npc}

Happiness calculations depend on assigned housing coordinates and nearby housed neighbors. Assign the NPC to a valid room in the housing menu first, then reopen dialogue to view the breakdown.

---

[Guide](./index.md) · [Installation](./install.md) · [Updates](./updates.md) · [Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/NPCHappinessDisplay)
