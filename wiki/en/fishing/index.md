---
title: "Auto Fishing for Terraria – hotkeys, bait and bug nets"
description: "Start casting with K, check pool size and fishing power penalties, choose bait priority, enable fast mode and troubleshoot automatic critter catching on multiplayer servers."
---
# Auto Fishing

Toggle automatic casting, reeling and smart bait selection with one key, plus an Automatic Bug Net for restocking bait. Multiplayer requires matching builds on server and clients.

The first time the bobber lands, you’ll see the pool size and any fishing power penalty. If the pool is too small to fish, you’ll see how many tiles are missing.

<ReleaseBadge mod="fishing" />

<div class="recipe-card">

![Automatic Bug Net sprite](/AutomaticBugNet.png) **[Automatic Bug Net recipe](#automaticbugnet)** — By hand: 1 Bug Net, 1 Any gem

</div>

## Press K to start {#start}

1. Stand on shore with bait and a fishing pole, close dialogue and the fullscreen map, and put down any dragged item.
2. Press **`K`** to start. Without a pole in hand, the strongest pole on your hotbar is selected automatically.
3. You can sort your inventory while fishing as long as the pole stays in its slot; press **`K`** again to stop and reel in any remaining bobber manually.

![Auto Fishing bobber demonstration (animated illustration)](/bobber.gif)

- To resolve key conflicts, rebind under **Settings → Controls → Mod Controls**.

## Mod configuration {#settings}

All options below are client-side settings and take effect immediately:

<!-- specs:fishing-settings -->
| Option | Default | Effect | When to change |
| --- | --- | --- | --- |
| **Enable auto fishing** | On | Allows toggling automatic casting with K | Turn off to disable the hotkey temporarily |
| **Bait priority** | Highest | Choose Highest, Lowest or GameOrder | Switch to Lowest to use weak bait first |
| **Fast mode** | Off | Skips extra waits after bites and retrieval | Turn on for maximum catch speed |
| **Enable automatic net** | On | Catches nearby critters when carried in inventory | Turn off when you want to leave critters untouched |
| **Catch filter** | BaitOnly | Choose BaitOnly, All or Selected | Switch to All or Selected for non-bait critters |
<!-- /specs -->

**Casting and bait.** Normal mode searches ahead first. Fast mode compares both sides. Shimmer is skipped and lava requires suitable gear or bait. Ranked bait modes skip Truffle Worms and check ammo slots, inventory and compatible bags. Choose Game order for Terraria’s usual selection.

**Messages.** Catch notices are private by default. Disabling messages also disables sharing. Filtering common catches hides notices only.

## Automatic Bug Net {#automaticbugnet}

![Automatic Bug Net](/AutomaticBugNet.png) **By hand** · ![](/mat-BugNet.svg) Bug Net ×1 · ![](/mat-ChipGem.svg) Any gem ×1

- Carry it in your main inventory; catches bait critters by default.
- Catches up to **1** visible critter every **0.2 seconds** within **12 tiles**.
- Exclusion lists override capture lists, useful for protecting Truffle Worms.

![Automatic Bug Net catching critters in-game](/live/net.png)

Selected mode accepts matches from either list. Empty lists catch nothing. The net skips statue spawns, lava bait and the Mystic Frog. Compatible carried androLib bags work, including the Vacuum Bags Fishing Belt. Nets in Magic Storage, banks or the Void Vault stay inactive.

## Multiplayer {#multiplayer}

- Install matching Auto Fishing versions on the server and all clients.
- If an Automatic Bug Net inside a carried bag does not trigger on a server, move it to your main inventory.

---

[Installation](./install.md) · [FAQ](./faq.md) · [Updates](./updates.md) · [Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/AutoFishingByVeeja)
