<p align="center">
  <img src="docs/workshop/robot-assistant.gif" width="192" alt="Robot Assistant animated logo">
</p>

<h1 align="center">Robot Assistant by Veeja</h1>

[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3784389223) · [Guide](https://veejaliu.github.io/VeejaTerrariaMods/en/robots/) · [中文指南](https://veejaliu.github.io/VeejaTerrariaMods/robots/)

Craft a **Blank Robot** at an Iron or Lead Anvil. Add materials at the same anvil to choose a permanent specialty. Deploy the folded robot and open **Manage** in single player.

All five robots exchange every 100 coins for one of the next denomination on deposit, up to platinum. If change needs more space, they keep the original coins.

Drag the title bar to save a window position for each robot type on this device. Miners skip unnecessary access shafts when supplies run out or another crew opens the tunnel. Adjust mine depth and length per side with −10, +10 and +100 buttons. With ore tracking and flood prevention enabled, miners replace safe shoreline ore with one stone block per tile as they mine it. Robot Settings groups local preferences and mining automation. Server Settings allows 1–32 deployed miners per world (default 8). In single player, right-click a miner and choose Pack to inspect its cargo. Flying robots light up nearby terrain with their thrusters. The glow softens while hovering.

| Robot | Getting started |
| --- | --- |
| Garden | Idle Garden and Woodland Sentinels descend after high jobs and hover beside nearby players who stop in the work area. Place pots or planters and supply herb seeds. Garden Sentinels collect harvests first and wait for storage space. Balanced protects the last plant of each kind. Replant in place reserves one matching seed per harvested pot. |
| Woodland | The default area is 41 × 21 tiles. Leave a clear flight path over slopes and supply acorns for replanting. |
| Fishing | Deploy by a pond and check the rod and bait in **Tackle**. |
| Mining | Craft with a spare standard pickaxe. Connect a Mining Control Computer in a room with a chest. Insert one shared pickaxe and stock stone for sealing water and lava before mining Hellstone. |
| Combat | Equip a bow and arrows or use the built-in laser. New Combat Sentinels follow you in Escort mode by default. In Escort mode, Nearest prioritizes enemies closest to the protected player. Combat Sentinels inherit the deployer’s active enemy banner bonuses to damage and protection. Upgrade the backpack independently from 20 to 40 to 60 slots. Equip a Falcon Blade for close combat or a Fruitcake Chakram or boomerang for returning throws. Place Throwing Knives, Poisoned Knives or Shuriken in a weapon slot. Each successful throw uses one from the stack. Combat Sentinels can pull in multiple enemy drops while flying past, even in combat. When idle, they seek drops within 40 tiles. Idle sentinels move closer to submerged or stuck drops. |

**Check the mining area first.** Miners can dismantle buildings and wiring.

Use `/vjra mine status` near the computer in single player or multiplayer. In multiplayer, install the same build on the server and clients. Use `/robot status` for other robots. See the [command reference](docs/multiplayer.md).

## Development

Standard builds include garden management via `/vjra status`, `/vjra recall` and `/vjra name`. Only [developer builds](docs/architecture.md#testing) include **Developer settings** and test kits. See the [Chinese build and testing guide](docs/mining-diagnostics.md).

[Architecture](docs/architecture.md) · [Mining diagnostics](docs/mining-diagnostics.md) · [Combat equipment](docs/combat-sentinel.md) · [Animation](docs/robot-animation.md)

Do not redistribute third-party assets without permission. Use the Workshop logo only under the terms of the image-generation service and account that produced it.

[Install or build](../../README.md#install-a-local-build) · [Changelog](changelog.txt)
