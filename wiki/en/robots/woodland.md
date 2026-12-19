---
title: "Woodland Sentinel – automatic logging and replanting"
description: "Learn about flight over slopes. Harvest forest and Hallow trees, stock acorns, check sapling clearance, and upgrade Woodland Sentinel speed and storage."
---
# Woodland Sentinel

The Woodland Sentinel harvests forest and Hallow trees, collects Wood, Pearlwood and acorns, and replants suitable ground.

Idle sentinels descend with the terrain after crossing hills. Stop within 12 tiles of an idle sentinel inside its work area. It will try to hover two or three tiles beside you for interaction. New jobs take priority.

The Woodland Sentinel flies over slopes, routes around obstacles and skips targets inside sealed rooms.

<div class="recipe-card">

![Folded Woodland Sentinel sprite](/WoodlandSentinelRemote.png) **[Folded Woodland Sentinel recipe and total cost](./craft.md#woodlandsentinelremote)** — 1 Blank Robot, 1 Copper/Tin Axe, 10 Acorns

</div>

## Deployment {#deploy}

The default Woodland Sentinel area shrinks from 121 × 61 to 41 × 21 tiles. Saved areas stay unchanged.

1. Craft a [Folded Woodland Sentinel](./craft.md#woodlandsentinelremote) at an Iron or Lead Anvil.
2. Stand at the center of your grove and use the folded item to deploy.
3. Talk to the sentinel and open **Manage → Work area**. Click an arrow to shift the center by one tile. The up arrow sits above the row of left, down and right arrows. Use − and + on the right to resize the area.

## Daily use {#daily-use}

1. Open **Manage → Warehouse**, hold `Shift` and click acorns into storage, leaving free cargo slots.
2. The sentinel fells trees, gathers wood and acorns, and replants valid ground automatically.
3. Only weeds on the exact planting tile are cleared; nearby grass and Hallowed Grass are preserved.

![Woodland Sentinel management UI: Warehouse tab and cargo slots highlighted](/ui/warehouse.png)

![Woodland Sentinel logging and replanting diagram (animated illustration)](/woodland.gif)

## Upgrades {#upgrades}

Open **Manage → Upgrades** to upgrade speed and storage separately. Maxing both tracks costs **16** Iron/Lead Bars and **16** Gold/Platinum Bars in total.

<!-- specs:woodland-upgrades -->
| Tier | Cost per track | Storage | Speed |
| --- | --- | --- | --- |
| I | Base | 20 slots | 100% |
| II | 8 Iron or Lead Bars | 40 slots | 150% |
| III | 8 Gold or Platinum Bars | 60 slots | 200% |
<!-- /specs -->

- Upgrades consume only [unfavorited](./index.md#terms) bars in your inventory.

![Woodland Sentinel management UI: Upgrades tab, health repair bar and storage/speed upgrade buttons highlighted](/ui/service.png)

## Repair and downtime {#repair}

- Base health is **300** HP; work pauses below **60** HP (**20%**).
- After **10 seconds** without damage, it recovers **3** HP (**1%**) per second.
- Click the health bar under **Manage → Upgrades** to spend **1** unfavorited Iron or Lead Bar for **75** HP (**25%**).
- Lethal damage starts a **60-second** rebuild in place while keeping inventory and area (**15 seconds** saved per bar). Recall pauses the timer and redeployment resets the work center.

## Troubleshooting {#troubleshooting}

### Why does the sentinel chop but never replant? {#no-replant}

1. Check acorn stock and verify the ground is inside the work area with a clear flight path.
2. Confirm **5 adjacent** suitable surface tiles with **9 tiles** of clearance above; nearby saplings or buildings can block a site.
3. Only weeds on the exact planting tile are cleared; other obstacles must be cleared manually.

## Multiplayer {#multiplayer}

Nearby players can run `/robot status` to find the ID, then use `/robot <id> area`, `/robot <id> cargo` and `/robot <id> repair`. See [Multiplayer](./online.md).

## Related pages {#related}

[Crafting](./craft.md) · [Robot Assistant](./index.md) · [Multiplayer](./online.md)

---

[Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/VeejaRobotAssistant)
