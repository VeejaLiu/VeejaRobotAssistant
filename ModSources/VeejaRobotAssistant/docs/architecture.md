# Architecture

## Content

All five robots ship in one `VeejaRobotAssistant` package. Start in [Content/Robots](../Content/Robots/).

| Folder | Entry points | Responsibility |
| --- | --- | --- |
| [Garden](../Content/Robots/Garden/) | GardenSentinelRobot, GardenSentinelRemote | Herb harvesting, planting and seeds |
| [Woodland](../Content/Robots/Woodland/) | WoodlandSentinelRobot, WoodlandSentinelRemote | Tree selection, cutting and replanting |
| [Fishing](../Content/Robots/Fishing/) | FishingSentinelRobot, FishingSentinelRemote, SentinelFishing | The deployed angler, tackle, cargo and animation. Player fishing belongs to the independent AutoFishingByVeeja mod. |
| [Mining](../Content/Robots/Mining/) | MiningTerminal.cs, Station/MiningStation.cs | Station, fleet and supplies. Navigation, Excavation and UI contain the other parts of MiningStation. |
| [Combat](../Content/Robots/Combat/) | CombatSentinel, CombatFolded | Combat behavior, Equipment and UI. Edit tools/combat_components.py to regenerate Equipment/CombatComponents.cs. |
| [Shared](../Content/Robots/Shared/) | StorageRobotBase, SentinelRemote, RobotRegistry | Garden, woodland and fishing storage, deployment and recovery. Shared map portraits also live here. |

Keep each concrete item's and NPC's namespace aligned with its sprite path. Files for partial classes can live in subfolders while retaining the owning feature namespace. Keep internal content names, save keys and packet IDs stable. The Wiki copies folded item icons from the same feature folders.

`Common/` contains management UI, configuration, commands and navigation utilities. [UpgradeBars](../Common/Upgrades/UpgradeBars.cs) defines production level costs, eligible bars and consumption. The worker inventory path syncs changed slots on the server. Mining checks the station and pays from the backpack followed by linked chests. Each feature owns its upgrade effects and persistence.

From this project directory run `python3 tools/check_robot_art.py`, `python3 tools/check_combat_assets.py` (Pillow) and the two scripts `python3 tools/check_robot_progression.py` and `python3 tools/check_robot_navigation.py` (.NET 8). Run the collection build and package checks from the repository root.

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
worker inventory packets, or use the worker HP system. Storage workers intercept lethal hits in CheckDead and retain their NPC through a server-authoritative rebuild. The remaining ticks persist with the deployed NPC or folded item. `CombatLoadout`
owns all nine persisted slots; `CombatSentinel` owns the deployed state machine;
`CombatWeapon` constrains the item/ammo adapters. Shutdown is a durability transition,
not NPC death. The retrofit consumes a kit rather than a chassis to avoid ambiguous
recipe ingredient selection. The management panel does not use the worker inventory.

## Robot progression

All five folded recipes call `RobotRecipes.Specialize`. A blank chassis is a crafting ingredient only. Disable decrafting of specialized items to protect their stored state. The mining computer has a separate recipe.

`IRobotStatus.Report` supplies a snapshot for management panels. Each profession owns its task selection. Storage workers share repair, deployment and recall through `StorageRobotBase` and `SentinelRemote`. Their specialty hooks preserve garden policy and fishing tackle. Keep existing center keys and NPC names compatible with `RobotRegistry`.

`RobotCargo` saves empty slots too, so old inventory lengths determine capacity. Preserve excess items separately. `RobotMovement` defines speed percentages. `UpgradeBars` checks costs before consuming eligible stacks. Mining supplies its own station storage and persists fleet levels per world. Combat retains its equipment, fixed backpack and retrofit tiers.

The mining station owns one serialized Item. Single-player cursor exchange and multiplayer commands both use `ExchangePickaxe`. The station reads pick power and use time directly. A separate player object isolates the hit buffer for Terraria's internal `GetPickaxeDamage` method. Recheck that signature when upgrading tModLoader. Normal terrain breaks after the number of hits needed for 100 damage. Fast mining remains a developer test setting.

## Testing

Run `python3 tests/mining/run.py "/path/to/tModLoader"` from the repository root with .NET 8 and Python 3. The harness builds a temporary mod copy and starts an isolated server to check drops, sealing, falling sand and shaft routing on synthetic tiles. It also checks the two config entries, legacy import, deployment limits and restores 32 miners with distinct cargo after lowering the limit. It loads no saved world.

For a developer package, run `dotnet run --project scripts -- build --mod VeejaRobotAssistant --dev` and install from `.artifacts/dev/Mods/`. Debug alone does not enable test tools.

In-game **Build + Reload** uses tModLoader’s compiler. To enable test tools locally, add `-define VEEJA_DEV` to `cli-argsConfig.txt` beside `tModLoader.dll`, then fully restart tModLoader and rebuild. Check for `/vjra get` in `/vjra help`. Both builds share the same ID, version and filename. For release, build without `--dev` and verify the package in `.artifacts/Mods/`. Never publish a developer build.

Under **Developer settings**, background logging starts on and the remaining options start off. Fast mining and unlimited supplies are independent and single-player only. Enable both to reproduce the previous fast test. Map updates follow validated steps in batches. Mining, garden and woodland share the MiningLogging setting. Chat summaries remain opt-in. Normal warnings and errors remain available in either build.

Use a disposable Journey character and world. Enable **Debug chat and details** with **Robot background log** for chat summaries and per-planter details in `client.log`. On macOS the usual log folder is `~/Library/Application Support/Steam/steamapps/common/tModLoader/tModLoader-Logs/`.

In the developer build only, use `/vjra get <kit>` in single player. Compatible stacks fill first. If the remaining items do not fit, the inventory stays unchanged. Run `/vjra help` for syntax.

| Kit | Contents |
| --- | --- |
| `all` / `robots` / `full` | Starter kits (22 slots), five robots and computer (6), or original loadout (44) |
| `garden` / `woodland` | Garden with 10 pots and 10 each of Daybloom, Moonglow and Blinkroot seeds, or Woodland with 10 acorns |
| `fish` / `mine` | Fishing with a reinforced pole and 20 bait, or 10 miners, computer, Solar Flare Pickaxe, chest and 9999 each of rope, torches, stone blocks and platforms (17 slots) |
| `combat` | MK-I, bow, arrows and Fire Control I. Append `robot`, `weapon`, `ammo` or `chip` for one item type. |
| `seeds` / `chips` / `upgrade` | 25 of each herb seed, all eight chips, or 70 iron bars, 70 gold bars and both retrofit kits |

`/vjra get mine robot [1–50]` grants individual miners (default 1). Use `computer`, `pick` or `supplies` instead for the other parts. The server deployment limit defaults to 8 and ranges from 1 to 32. `all` keeps the smaller starter kit. In developer single player, `/vjra mine upgrade max` and `/vjra mine upgrade reset` set both fleet levels to 3 or 1 without spending or refunding bars. Empty any cargo slots that would be removed first.

In both builds, `/vjra status` (`s`) and `/vjra recall` (`r`) target the first Garden Sentinel. `/vjra name <name>` targets the nearest within 12 tiles.

## Navigation and fishing

A* routes a robot to a destination. Dijkstra compares mining jobs. Ground movement checks support and jump clearance. Flight checks the whole chassis. Miners compare walking and climbing times and keep a return trail. Searches are bounded, so a blocked route may require a retry.

Fishing calls `Projectile.FishingCheck()` with a simulated angler and copies of the tackle. A quest fish requires the Angler, an unfinished quest and a suitable location. A matching fish in the player’s inventory or the sentinel’s warehouse prevents duplicates. Enemy rolls do not spawn enemies.

The adapter uses internal scene fields. When upgrading tModLoader, check biome detection and the `ModifyFishingAttempt`, `CatchFish`, `ModifyCaughtFish`, stack and bait hooks. Mods requiring a real bobber or local player can behave differently.

### Woodland flight diagnostics (developer build)

With **Robot background log** on, filter client.log for `[Woodland Sentinel]` and the NPC number. Each scan includes the inclusive soil bounds, eligible trees, blocked trees, planting jobs and acorns. The first three blocked trees and first unreachable planting site per scan include soil and target coordinates. Repeated messages share the existing five-second log limiter. A failed patrol or job also reports its target.

`start-disconnected` or `start-blocked` means the map could not start. `map-limit` denotes the flood area cap. `no-body-space` means no nearby grid position fits the chassis. `line-blocked` means none of the open positions has a clear work line. `disconnected` means usable positions exist outside the reachable component. `route-step-failed` means a position fits but the flight step failed. These are map observations, not proof of an enclosed room. The nearest reachable node uses tile-boundary coordinates. The 5×5 terrain samples run top to bottom with / between rows, # for solid collision, . for clear and ? outside safe bounds.
