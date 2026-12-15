# Gameplay guide

## Robots

| Robot | Purpose | Supply it needs |
| --- | --- | --- |
| Garden Sentinel | Manages potion-herb planters | Potion-herb seeds |
| Fishing Sentinel (single player) | Fishes from shore | Fishing pole and bait |
| Woodland Sentinel | Manages trees in its assigned area | Acorns |

Craft each folded robot at an anvil. The recipes accept either iron or lead bars and any vanilla wood, so worlds with either ore type are supported.

## Deploying and managing

Use a folded robot at the desired work-area center. Talk to the deployed robot and choose **Manage**.

| Manage tab | Controls |
| --- | --- |
| Work area | Move the center one tile, adjust the full width and height, and toggle the overlay. Garden Sentinels also have a planting strategy selector and a color key. |
| Warehouse | Drag items or Shift-click to transfer between the 20 robot slots and your inventory. |
| Maintenance | Repair damage, check material costs and upgrade movement speed. |
| Status | Check the current task, queue, supplies and health, or rename the robot. |

Click **Close** or press `Esc` to finish. Closing Manage also hides the work-area overlay. Recalling a robot turns it back into its folded item and keeps its custom name and stored items. Deploying it again deliberately creates a new work-area center at the new location.

## Pickup behavior

Robots attract suitable nearby drops when they have line of sight, then store them on contact. Their pickup area extends a few tiles beyond the work area so items that fall just outside the boundary can still be collected. Planting, harvesting, and chopping remain restricted to the actual work area.

## Testing

Journey Mode is convenient for testing because crafted folded robots can be researched and duplicated. The mod also provides development chat commands beginning with `/vjra`; treat these as development aids, not the normal gameplay path.

Enable **Debug logging** in Mod Configuration when diagnosing a robot. Key summaries appear in chat and detailed information is written to tModLoader's `client.log`.
