# Architecture

## Content

- `Content/Items/` contains the folded robot items.
- `Content/NPCs/` contains the deployed robots and shared storage-robot behavior.
- `Common/UI/` contains the management panel and work-area overlay.
- `Common/Configs/` contains client configuration.

`StorageRobotBase` owns the shared inventory persistence, work-area state, scanning cadence, queue lifecycle, item attraction, safety boundaries, and network synchronization. Garden and woodland robots implement their own scan rules and task execution.

## Work-area invariants

- Deployment establishes the center.
- Moving or resizing an area clears stale work and requests a new scan.
- A queued job is revalidated before execution; changed tiles and items are discarded rather than executed again.
- Pickup range is slightly larger than the work area, but specialized work never crosses the area boundary.
- Unexpected automation exceptions are contained by the robot and reported to the log instead of intentionally propagating into the game loop.

## UI safety

The management panel must block world interaction while open, close with `Esc`, and hide the work-area overlay when closed. Rendering code must own its SpriteBatch `Begin`/`End` pair and keep an error boundary around optional overlays, because an invalid world-draw call can crash the game.

## Combat Sentinel (single player)

The combat chassis is separate from `StorageRobotBase`: it does not scan farms, handle
worker inventory packets, or use the worker HP system. Both worker types intercept lethal hits in CheckDead and retain their NPC through a server-authoritative rebuild. The remaining ticks persist with the deployed NPC or folded item. `CombatLoadout`
owns all nine persisted slots; `CombatSentinel` owns the deployed state machine;
`CombatWeapon` constrains the item/ammo adapters. Shutdown is a durability transition,
not NPC death. The retrofit consumes a kit rather than a chassis to avoid ambiguous
recipe ingredient selection. The management panel does not use the worker inventory.
