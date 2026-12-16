---
title: "Robot Assistant for Terraria – deployment and repairs"
description: "Deploy five tModLoader sentinels, adjust work areas, manage supplies, repair disabled workers and share robots in multiplayer."
---
# Robot Assistant

![Item](/BlankRobot.png) [Recipe and total cost](./craft.md#blankrobot)

<RobotDemo kind="robots" />

Craft a Blank Robot at an anvil with 10 Iron or Lead Bars, 10 Copper or Tin Bars, 10 Wood and 1 Fallen Star. Add the specialty materials at the same anvil. The choice is permanent. Recall preserves the profession. No wire is needed.

- [Garden Sentinel – automatic herb farms](./garden.md)
- [Woodland Sentinel – automatic logging and replanting](./woodland.md)
- [Fishing Sentinel – tackle, pond size and cargo](./angler.md)
- [Mining Sentinel – control computer and shaft planning](./mining.md)
- [Combat Sentinel – equipment, escort and patrol](./combat.md)

## Garden and Woodland Sentinels

[Craft a folded robot](./craft.md) at an anvil. Use it at the center of the desired area. Talk to it and select **Manage**. Adjust the area with the arrows and Shift-click supplies into the Warehouse.

![Harvesting and replanting](/garden.gif)

Provide herb seeds and place clay pots or planter boxes for the gardener. Supply acorns to the Woodland Sentinel so it can replant after felling trees and gathering drops.

![Woodland work](/woodland.gif)

## Upgrades

Garden and Woodland Sentinels recover 1% per second after 10 seconds without damage. Work pauses below 20% health. Click the health bar under **Manage → Upgrades** to spend one unfavorited Iron or Lead Bar for 25% HP.

Lethal damage starts a 60-second rebuild in place. Inventory and area survive. Each bar saves 15 seconds. Recall pauses the timer and redeployment resets the work center.

## Fishing Sentinel

Deploy on shore. Under **Manage → Tackle**, swap the pole or restock up to five bait stacks. Leave one cargo slot free. Check for a reachable surface within 20 tiles horizontally and 12 vertically and at least 75 effective liquid tiles. For player casting see [Auto Fishing](./fishing.md).

## Mining and combat

Place the Mining Control Computer on three flat blocks, connect it and deploy a miner nearby. Preview the shaft in Mine controls before starting.

![Mining illustration](/mining.gif)

Choose Guard, Escort or Patrol and target the nearest, strongest or boss enemy. The Combat Sentinel uses a fallback laser without a usable weapon. See [multiplayer commands](./online.md).

![Combat illustration](/combat.gif)

---

[Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/VeejaRobotAssistant)
