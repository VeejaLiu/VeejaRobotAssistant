---
title: "Auto Fishing and Automatic Bug Net FAQ"
description: "Fix K hotkey issues, protect Truffle Worms, understand pool size and fishing power warnings, and troubleshoot Automatic Bug Nets in multiplayer."
---
# Auto Fishing · FAQ

## Why does pressing K do nothing? {#hotkey-no-response}

Confirm that only **Auto Fishing by Veeja** is enabled and that legacy `AutoAngling` or the separate `AutoFishing` mod is disabled. Verify the **`K`** key under **Settings → Controls → Mod Controls**, carry a fishing pole on your hotbar with usable bait, close the fullscreen map and NPC dialogue, and put down any item held on the cursor.

## Will Auto Fishing consume or catch Truffle Worms by mistake? {#truffle-worm}

Both **Highest** and **Lowest** bait priority modes automatically skip Truffle Worms so Duke Fishron is not summoned accidentally. For the [Automatic Bug Net](./index.md#automaticbugnet), add Truffle Worm to the exclusion list, which always overrides capture lists.

## Why do I see a pool size shortfall or fishing power penalty warning? {#pool-penalty}

The first bobber splash counts continuous effective liquid tiles below the surface. Pools smaller than **75 tiles** cannot be fished and display the exact tile shortfall before casting, while pools between **75** and **299 tiles** report the vanilla fishing power penalty.

## Why is my Automatic Bug Net inactive inside a bag or vault? {#bag-inactive}

The Automatic Bug Net works from your main inventory and compatible carried androLib bags such as the Vacuum Bags Fishing Belt, while nets stored in a Piggy Bank, Safe, Defender's Forge, Void Vault or Magic Storage remain inactive. On multiplayer servers, move the net to your main inventory if a carried bag does not trigger.

## Do servers and friends need to install Auto Fishing too? {#multiplayer-required}

Yes. Because casting and critter catching settle items on the server, the server and every client must install matching `AutoFishingByVeeja` builds; see [Installation](./install.md#multiplayer).

---

[Guide](./index.md) · [Installation](./install.md) · [Updates](./updates.md) · [Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/AutoFishingByVeeja)
