---
title: "Mining Sentinel – control computer and shaft planning"
description: "Inspect individual miner packs. Set up the Mining Control Computer, equip a shared pickaxe, plan shafts and compare fleet upgrade costs in Terraria Robot Assistant."
---
# Mining Sentinel

Mining Sentinels pair with a Mining Control Computer to form a fleet that digs shafts, side tunnels and nearby ore veins automatically.

Mining robots reveal nearby visible tiles as they travel. Standard builds use the shared pickaxe and consume supplies from stock.

**Which pickaxe should I use?** Craft each miner with one spare pickaxe, such as Copper, Tin, Iron, Lead or Gold. Each type has a separate recipe. A stronger crafting ingredient gives no bonus. Save your best pickaxe for the computer’s shared slot.

The isolated 0.2.1 test registered 28 recipes. Mods can add more. Swing-style pickaxes with no axe or hammer power qualify. Drills and pickaxe axes are excluded from crafting. [Recipe source](https://github.com/VeejaLiu/VeejaTerrariaMods/blob/main/ModSources/VeejaRobotAssistant/Content/Robots/Mining/MiningTerminal.cs)

<div class="recipe-card">

![Folded Mining Sentinel sprite](/MiningRemote.png) **[Folded Mining Sentinel](./craft.md#miningremote) & [Mining Control Computer](./craft.md#miningcomputer) recipes** — crafting a miner consumes one standard pickaxe; bring another pickaxe for the computer

</div>

## Deployment {#deploy}

1. **Craft the computer and miners**: Make a [Mining Control Computer](./craft.md#miningcomputer) and at least one [Folded Mining Sentinel](./craft.md#miningremote) at an Iron or Lead Anvil.
2. **Build a valid control room**: The computer takes **3×5 tiles** on three flat blocks inside an enclosed room with full background walls, an entrance (door, trapdoor, gate or platform) and at least **1** unlocked chest.
3. **Connect and deploy**: Right-click the computer to connect the fleet, then deploy folded miners within **15 tiles** (default **8 miners**, adjustable from 1 to 32 in Server Settings. Lowering the limit keeps existing miners). Open the mining category in **Robot Settings** for ropes, lighting and returns.

<RobotDemo kind="mining" />

**Preview the route before starting.** Miners can remove player-built structures, wiring and mechanisms. They move items from unlocked chests before breaking them. Keep the mine clear of builds you want to preserve.

## Daily use {#daily-use}

1. Right-click the Mining Control Computer and open **Upgrades**.
2. Insert one [unfavorited](./index.md#terms) pickaxe; every miner shares its **pickaxe power** (the maximum block hardness it can mine) and time per hit.
3. Switch to Mine controls, preview the shaft and press **Start**.

Rules and exceptions:

- Swapping pickaxes: Click the slot with another pickaxe to swap directly.
- No speed buffs: Player equipment and Mining Potions do not accelerate the fleet.
- Packing the computer: Breaking or packing the computer returns the shared pickaxe.

The three panel captures below use the English 0.2.1 development interface with sample items.

![Mining Control Computer UI: Upgrades tab, shared pickaxe slot and fleet upgrade buttons highlighted](/ui/pickaxe.png)

![Mining Sentinel digging shafts diagram (animated illustration)](/mining.gif)

## Inspect a miner’s pack {#cargo}

In single player, talk to a miner and choose **Mine controls** to see its pack. From the computer, open **Miner packs** and select a number.

![Miner packs with miner 1 selected, eight of twenty slots occupied and page arrows highlighted](/ui/cargo.png)

Miner #1 has **8/20** slots in use. Hover for item details. Use the arrows to browse up to 40 slots per page. The view is read-only and updates as miners unload. **Warehouse** holds shared supplies.

## Settings {#settings}

Adjust mine depth and length per side with −10, +10 and +100 buttons. Values stop at the current limit.

Configure dig depth, length per side and the automation switches below in Mine controls (shown with current defaults):

<!-- specs:mining-settings -->
| Option | Default | Effect | When to change |
| --- | --- | --- | --- |
| **Mine preview** | On | Draws planned shaft and tunnel outlines in the world | Keep on while planning depth and reach |
| **Main and side ropes** | On | Places rope along main and detour shafts | Required for vertical access and lake detours |
| **Place torches** | On | Places torches along routes (waterproof underwater) | Keep on normally; turn off if lighting manually |
| **Fill floor gaps** | On | Bridges floor gaps with platforms, stone or wood | Keep on across caverns and drops |
| **Follow nearby ore** | On | Follows adjacent ore veins automatically | Keep on for ore; turn off for straight shafts only |
| **Prevent flooding** | On | Seals liquids or detours via side shafts | Keep on around underground lakes or lava |
| **Leave stone and dirt** | Off | Skips stone and dirt drops to save cargo space | Turn on to prioritize ore and reduce return trips |
| **Return for supplies** | On | Returns to the control room when supplies run out | Keep on for unattended mining |
| **Return when full** | On | Returns to unload into room chests when full | Keep on for normal operation |
<!-- /specs -->

![Mining Control Computer UI: Warehouse tab and Import from chests button highlighted](/ui/supplies.png)

## Upgrades {#upgrades}

Fleet movement and storage are paid separately and saved per world; adding more miners requires no repeat payment. Maxing both tracks costs **30** Iron/Lead Bars and **30** Gold/Platinum Bars once.

<!-- specs:mining-upgrades -->
| Tier | Cost per track | Storage per miner | Fleet speed |
| --- | --- | --- | --- |
| I | Base | 20 slots | 100% |
| II | 15 Iron or Lead Bars | 40 slots | 150% |
| III | 15 Gold or Platinum Bars | 60 slots | 200% |
<!-- /specs -->

- Upgrades draw unfavorited bars from your inventory first, then linked room chests.
- Fleet movement increases both walking and climbing speed (**100% → 150% → 200%**).

## Pausing and resuming {#pause}

- Removing the shared pickaxe pauses work immediately; reinsert a pickaxe and press **Start** to resume.
- Running out of rope, torches, stone or wood pauses affected routes with a supply prompt; restock and click **Retry blocked routes** to continue.

## Troubleshooting {#troubleshooting}

### Can miners recover ore beside a lake? {#shore-ore}

Enable ore tracking and flood prevention. Stock stone in the reserve or linked chests. For safe solid vanilla ore beside water, lava or honey, miners work from deeper branches outward and replace each mined tile with one stone block in the same tick. The lake stays in place.

If stone runs out, the ore stays intact until the crew can resume the work face after restocking. Insufficient pick power, wiring, occupied tiles or unsafe footing can prevent replacement. This runs during vein tracking and does not rescan completed tunnels.

### How do miners detour around underground lakes? {#lake-detour}

Miners skip unnecessary access shafts when supplies run out or another crew opens the tunnel.

Keep both **Prevent flooding** and **Main and side ropes** enabled, stock enough rope in the reserve or linked chests, and leave an upper horizontal tunnel clear so miners can route through a side shaft.

With flood prevention enabled, stock stone to plug lava released by Hellstone. Miners reuse active descents and can choose another route if a shaft is blocked.

### Why is my fleet idle after updating an older world? {#migration-note}

Former drill levels were replaced by the shared pickaxe slot; insert a pickaxe under **Upgrades** and press Start. See [Robot Assistant Updates](./updates.md#mining-migration) for full migration notes.

## Multiplayer {#multiplayer}

Hold an unfavorited pickaxe near the Mining Control Computer and run `/vjra mine pick` to equip or swap it, `/vjra mine unpick` to remove it, and `/vjra mine status` to check fleet stats. See [Multiplayer](./online.md).

## Related pages {#related}

[Crafting](./craft.md) · [Robot Assistant](./index.md) · [Multiplayer](./online.md) · [Updates](./updates.md)

---

[Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/VeejaRobotAssistant)
