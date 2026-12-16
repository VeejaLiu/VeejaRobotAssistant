---
title: "Multiplayer mod setup and /robot commands"
description: "Check which Veeja mods need a server install. Find robot IDs, share cargo, repair workers and recall robots using chat commands."
---
# Multiplayer

Install matching Robot Assistant and Auto Fishing versions on the server and all clients when using either mod. NPC Happiness Display is client-only. Keep Running affects single player only.

## Shared robots

Nearby players can withdraw supplies and recall robots. Play with trusted friends. Use `/robot status` within 20 tiles of a worker or combat robot. Replace 5 with its current ID and check again after reconnecting.

| Command | Action |
|---|---|
| `/robot 5 area` | Toggle local overlay |
| `/robot 5 put` | Deposit selected item |
| `/robot 5 take 1` | Withdraw stack 1 into a free slot |
| `/robot 5 repair` | Spend materials to repair |
| `/robot 5 cargo` | Expand garden, woodland or fishing storage |
| `/robot 5 recall` | Recall |

[Mining and combat commands](https://github.com/VeejaLiu/VeejaTerrariaMods/blob/main/ModSources/VeejaRobotAssistant/docs/multiplayer.md)

Use `/robot mine pick` to swap in the held pickaxe, `/robot mine unpick` to remove it and `/robot mine status` to check its stats.

---

[Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods)
