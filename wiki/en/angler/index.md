---
title: "The Suck-Up Angler – repeat quests and token shop prices"
description: "Complete multiple Angler quests per day, earn Angler Tokens, check token prices for all 11 vanilla fishing rods and accessories, and review multiplayer rules."
---
# The Suck-Up Angler

Gives the Angler polite, flattering dialogue, removes the daily fishing quest cap, and adds an Angler Token shop stocked with fishing rods, armor, accessories, bait and potions. Multiplayer requires matching builds on the server and all clients.

<ReleaseBadge mod="angler" />

<div class="recipe-card">

![Angler Token sprite](/AnglerToken.png) **[Angler Token rewards and shop](#shop)** — Earn 1 extra token per completed Angler quest and trade tokens for rods, armor and accessories

</div>

## Repeat quests and multiplayer {#quests}

1. Talk to the Angler and select **Quest**. He addresses you as prince or princess and announces the target fish and catch location.
2. Deliver the quest fish to collect normal vanilla rewards and completion progress plus **1** extra **Angler Token**.
3. Select **Quest** again right away for the next order. If single-player Autopause freezes world ticks during dialogue, close the window briefly and talk to him again.

- New quests follow vanilla selection rules and can request the same fish consecutively; unfinished quests still reset at dawn.
- In multiplayer, everyone shares the active quest: one delivery refreshes the quest for the whole world, while only the player who turns in the fish receives the **1** Angler Token. Coordinate with teammates before turning in.

## Angler Tokens and shop prices {#shop}

Select **Shop** when speaking with the Angler to spend tokens. Rods with equal base fishing power share the same price; above **30** fishing power, each five-point step adds **3, 4, 5 and 7** tokens. Wearable bonuses cost **1** token per fishing power point, and the three Shimmer-interchangeable accessories each cost **10** tokens.

| Gear | Effect | Tokens each |
| --- | --- | --- |
| Wood Fishing Pole | 5 fishing power | 1 |
| Reinforced Fishing Pole | 15 fishing power | 3 |
| Fisher of Souls | 20 fishing power | 5 |
| Fleshcatcher | 22 fishing power | 6 |
| Chum Caster | 25 fishing power | 8 |
| Fiberglass Fishing Pole | 30 fishing power | 11 |
| Scarab Fishing Rod | 30 fishing power | 11 |
| Mechanic's Rod | 35 fishing power | 14 |
| Sitting Duck's Fishing Pole | 40 fishing power | 18 |
| Hotline Fishing Hook | 45 fishing power | 23 |
| Golden Fishing Rod | 50 fishing power | 30 |
| Angler Hat, Vest, Pants | +5 each | 5 |
| Angler Earring | +10 | 10 |
| High Test Fishing Line | Prevents line breaks | 10 |
| Tackle Box | Saves bait | 10 |

- **Coin supplies**: Apprentice, Journeyman and Master Bait cost **10**, **30** and **80 Silver** before happiness discounts. Fishing and Sonar Potions cost **1 Gold** each, and Crate Potions cost **1 Gold 50 Silver**.
- **Compatibility**: The Golden Fishing Rod costs **30** tokens while remaining available as a vanilla milestone reward. If another mod already occupies the Angler's second dialogue button, its button takes priority.

## Mod configuration {#settings}

<!-- specs:angler-settings -->
| Option | Default | Effect | When to change |
| --- | --- | --- | --- |
| **Repeat quests** | On | Refreshes a new quest for everyone right after any turn-in (server config, applies from next turn-in) | Turn off to restore the daily quest limit while keeping Angler Token rewards |
<!-- /specs -->

[Vanilla fishing power](https://terraria.wiki.gg/wiki/Fishing) · [Fishing accessories](https://terraria.wiki.gg/wiki/Fishing_Accessories) · [Quest logic source](https://github.com/VeejaLiu/VeejaTerrariaMods/blob/main/ModSources/SuckUpAngler/QuestSystem.cs) · [Shop pricing source](https://github.com/VeejaLiu/VeejaTerrariaMods/blob/main/ModSources/SuckUpAngler/AnglerShop.cs)

---

[Installation](./install.md) · [FAQ](./faq.md) · [Updates](./updates.md) · [Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/SuckUpAngler)
