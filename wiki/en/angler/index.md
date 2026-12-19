---
title: "The Suck-Up Angler · Repeat fishing quests in one day"
description: "Earn Angler Tokens, check gear prices and repeat fishing quests in multiplayer."
---
# The Suck-Up Angler

[Subscribe](https://steamcommunity.com/sharedfiles/filedetails/?id=3859040133) · 1.0.0

Select Quest, catch the requested fish and return it to the Angler. Select Quest again after collecting your reward. If dialogue pauses your world, close it briefly before talking again.

Vanilla handles rewards and completion counts. The next quest can ask for the same fish. Unfinished quests still refresh at dawn.

Enable the mod on the server and all clients. One turn-in changes the quest for everyone, so agree on who will deliver the fish first.

Repeat quests is enabled by default in the server settings. Turn it off and save to restore the daily limit starting with the next turn-in.

[Quest logic](https://github.com/VeejaLiu/VeejaTerrariaMods/blob/main/ModSources/SuckUpAngler/QuestSystem.cs)

## Angler Tokens and the shop

The Angler calls you prince or princess. Select Quest for the fish and location. The player who delivers it receives one extra Angler Token, even with repeat quests disabled. Earlier quests do not award tokens retroactively.

Select Shop to exchange tokens. Rods with equal base fishing power cost the same. Above 30 power, successive five-point upgrades add 3, 4, 5 and 7 tokens to the price. Wearable bonuses cost one per point. Shimmer can turn the three accessories into each other, so all cost the same.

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

Apprentice, Journeyman and Master Bait cost 10, 30 and 80 silver before discounts. Fishing and Sonar Potions cost 1 gold each. Crate Potions cost 1 gold 50 silver.

The Golden Fishing Rod costs 30 tokens and remains a quest reward. If another mod uses the second dialogue button, its button takes priority.

[Fishing power](https://terraria.wiki.gg/wiki/Fishing) · [Accessories](https://terraria.wiki.gg/wiki/Fishing_Accessories) · [Shop source](https://github.com/VeejaLiu/VeejaTerrariaMods/blob/main/ModSources/SuckUpAngler/AnglerShop.cs)
