# Veeja Robot Assistant

Deploy configurable resident robots for potion-herb farms and managed woodlands.

![Veeja Robot Assistant icon](icon.png)

## What it does

- **Garden Sentinel** harvests mature potion herbs, clears unwanted planter growth, plants supplied seeds, and collects nearby supplies.
- **Woodland Sentinel** chops eligible trees, plants supplied acorns, and collects nearby supplies. It clears grass only on the tile where it is about to plant a sapling.
- The robots have distinct pixel artwork and idle, movement and work animations: Garden uses copper/verdigris with a mint lens, while Woodland uses iron/wood with an amber lens. See [Robot animation](docs/robot-animation.md) for art provenance and timing.
- Each robot has a persistent name and a 20-slot inventory. Recalling it preserves both in folded form.
- Both robots start repairing 10 seconds after taking damage and recover 1% of maximum HP per second. Below 20% HP they pause work until they recover to 20%.
- Click the health bar in **Manage** to spend one unfavorited Iron or Lead Bar from your backpack and restore 25% HP (rounded up). Recall preserves HP. A destroyed robot drops its folded form with its name and inventory and redeploys at 1 HP.
- The **Manage** panel lets you inspect inventory, move and resize the work area, rename the robot, and show the work-area overlay.
- Mod Configuration controls scan frequency, default work radii, debug logging, and default work-area visibility.

## Getting started

1. Craft a folded Garden Sentinel or Woodland Sentinel at an anvil.
2. Use it where the robot should work. That deployment position becomes its work-area center.
3. Talk to the robot and choose **Manage** to adjust its area and inventory.
4. Give the Garden Sentinel herb seeds, or give the Woodland Sentinel acorns. Dropping suitable items near the robot also lets it collect them.
5. Use **Recall** in the robot dialogue when you want to move it. The folded item retains its name and stored inventory.

See [Gameplay guide](docs/gameplay.md) for recipes, controls, and testing notes.

## Languages

The project includes English and Simplified Chinese. Additional official Terraria interface languages are planned after native-speaker review. See [Localization](docs/localization.md) before changing player-facing text.

## Development

This is a tModLoader mod source project. Open this directory in VS Code, then use **Workshop → Develop Mods → Build + Reload** inside tModLoader during normal development.

- [Development setup](docs/development.md)
- [Architecture](docs/architecture.md)
- [Release checklist](docs/release.md)

## Project status

This is an early public release. Please report reproducible issues with your tModLoader version, whether the game was singleplayer or multiplayer, and the relevant portion of `client.log`.

## License and assets

Do not redistribute third-party assets without permission. The Workshop logo may be used only under the terms of the image-generation service and account that produced it.

### Combat Sentinel (single player)

An outfit-ready companion with Guard, Escort and Patrol modes, weapon and ammo slots,
three chassis tiers, four chip branches, batteries, charging stations and non-destructive
shutdown/recall. Use `/vjgs help` for the unified testing commands. See [Combat Sentinel](docs/combat-sentinel.md) for controls, compatibility,
recipes and the in-game acceptance checklist.
