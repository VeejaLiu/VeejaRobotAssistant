# Veeja Robot Assistant

## First playable version

1. In tModLoader, open **Workshop -> Develop Mods** and use **Build + Reload** for this project.
2. At an anvil, craft the Garden Sentinel Remote from 12 Iron or Lead Bars, 20 Wood, and 3 Daybloom Seeds.
3. Stand at the center of a horizontal farm and use the remote. The robot patrols a work area 20 tiles to either side and 10 tiles above or below that point.
4. Drop herb seeds beside it. It stores nearby item drops, harvests mature vanilla potion herbs, and replants empty clay pots or planter boxes from its own seed stock.
5. Mine or defeat the robot to recover the remote and every stored item.

For Journey Mode testing, type `/vjgs` in chat to receive the first remote. Research it once to unlock duplication.

Type `/vjgs seeds` to receive 25 of each of the seven potion-herb seeds.

Type `/vjgs init` to receive the full test kit: the remote, 25 of each herb seed, 50 clay pots, and a Dirt Rod.

Type `/vjgs s` to see the farm center, current position, active or queued work, and seed stock. When idle, the robot scans every five seconds and wanders between the work-area endpoints, with random rests of 3 to 20 seconds. When a scan finds mature herbs, empty planters, or dropped herbs and seeds, it queues distinct jobs, selects the nearest target, and works continuously until the queue is empty. The robot walks to dropped items before picking them up. Each target is revalidated before execution, so a job already handled by a player is discarded rather than repeated. It jumps at walls and returns to the farm center after being stuck. Detailed job events are written to the tModLoader client log.

Right-click the robot and select **Manage** to open its 20 inventory slots in single-player. Your player inventory opens at the same time while the interaction menu remains visible and the robot stays paused: use normal click, right-click, or shift-click transfers. Press Esc to close the management window. Drop seeds and herbs near it to deposit them automatically. Right-click and select **Recall** to pack it up; its remote and every stored item will drop at the robot's location. The `/vjgs r` command remains available only as a development shortcut.

While its dialogue is open, the robot pauses in place and defers patrol and task execution until the dialogue closes.

## Debug logging

The Mod Configuration menu includes **Veeja Robot Assistant -> Enable debug logging**. It is disabled by default. When enabled, key scan/task summaries appear in chat while the full per-planter snapshot remains in the client log. Automation errors are logged even when this option is disabled.

The first version uses vanilla placeholder art (a wrench and a probe) while the automation loop is tested. The next milestone is a dedicated robot sprite and a storage/settings interface.

## Localization

All player-facing text is defined in `Localization` files from the first version. English (`en-US`) and Simplified Chinese (`zh-Hans`) are included; new text must be added to both files in the same change.
