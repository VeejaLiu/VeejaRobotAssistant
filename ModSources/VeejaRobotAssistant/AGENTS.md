# Robot Assistant by Veeja

Apply the [collection conventions](../../AGENTS.md) alongside these project notes. Run shared scripts from the repository root. Run this project's artwork tools from this directory. See [architecture](docs/architecture.md) and [gameplay](docs/gameplay.md) for the current systems.

## Project overview

A **tModLoader mod for Terraria** (C#, .NET). It adds garden, woodland, fishing, mining and combat automation. The farming robots share the following behavior.

- **Garden Sentinel** — the gardening robot variant. It patrols a configurable work area, stores nearby item drops, harvests mature vanilla potion herbs, and replants empty clay pots / planter boxes from its own seed stock.
- **Woodland Sentinel** — the forestry robot variant (tree-cutting), sharing the same storage infrastructure.
- Each farming robot has a 20–60 slot inventory (80 in legacy saves) accessible through the right-click "Manage" window, can be renamed, and can be recalled into a folded item that preserves its name and inventory.

Mod metadata lives in `build.txt` (displayName, author, version). Long-form usage and gameplay details are documented in `README.md` — keep it in sync when behavior changes.

## Technology stack

- **C#** with `LangVersion=latest` and `<Nullable>enable</Nullable>` (nullable reference types are on — respect them).
- **tModLoader / Terraria.ModLoader API**. The repository targets file imports the game-generated targets. For in-game work, link this folder using `dotnet run --project scripts -- link --mod VeejaRobotAssistant` from the collection root.
- No third-party NuGet dependencies.

## Build and run

Run the offline checks listed in [architecture](docs/architecture.md#content), then verify in-game:

1. In tModLoader, open **Workshop → Develop Mods** and use **Build + Reload** for this project. For isolated packaging, run `dotnet run --project scripts -- build --mod VeejaRobotAssistant` from the collection root.
2. Debug chat commands (see `Common/Commands/RobotAssistantCommand.cs`):
   - `/vjra get all` — basic kits, up to 22 slots. `/vjra get full` — original 44-slot kit.
   - `/vjra get robots` — five robots and a mining computer. Use `/vjra help` for individual kits.
   - `/vjra get combat [kit|robot|weapon|ammo|chip]` — single-player combat equipment.
   - `/vjra status` or `/vjra s` — status dump (farm center, position, queued work, seed stock)
   - `/vjra recall` or `/vjra r` — recall shortcut (development only)
3. Debug logging: client config **Veeja Robot Assistant → Enable debug logging** writes scan/task summaries to chat and a full per-planter snapshot to the tModLoader client log. It is disabled by default; automation errors are always logged.

## Code organization

- `VeejaRobotAssistant.cs` — the `Mod` entry point. Validates server requests and receives inventory slot updates on clients.
- `Content/Robots/` — one folder per feature (Garden, Woodland, Fishing, Mining, Combat). Keep each robot's folded item, implementation and sprites together. See [the source map](docs/architecture.md#content).
- `Content/Robots/Shared/` — storage worker base, folded remote base, registry, movement, repair and common artwork.
- `Common/Upgrades/UpgradeBars.cs` — shared production upgrade rules. Mining also draws on linked chests. Combat uses its own kits.
- `Common/InventoryTransfer.cs` — shared stack-merge used by robot pickup and the deposit UI.
- `Common/UI/RobotManagementSystem.cs` — the robot management window UI (drag/shift-click transfers; robot pauses while dialogue is open).
- `Common/Players/RobotManagementPlayer.cs` — per-player management interaction state.
- `Common/Configs/RobotAssistantClientConfig.cs` — client-side `ModConfig` (debug logging toggle).
- `Common/Commands/RobotAssistantCommand.cs` — the `/vjra` debug command.
- `Localization/` contains nine runtime locales. Keep three pending translations in `docs/localization/`.

## Conventions

- File-scoped namespaces (`namespace VeejaRobotAssistant.Content.Robots.Garden;`), `sealed` classes where applicable.
- **Localization is mandatory**. Apply the [collection language policy](../../AGENTS.md#全语言本地化) to every text change. Update all runtime locales and pending translations together.
- **Multiplayer safety**: cross-instance actions go through `Mod.HandlePacket` with server-side validation (bounds checks, netmode checks). Follow this pattern for new network actions.
- Robot jobs are revalidated before execution — a job already handled by a player is discarded, not repeated.
- Artwork follows [the shared icon specification](../../branding/README.md). Check the sprite atlases and map heads when changing a robot.

## Known repository hygiene issue

Older local checkouts may contain local `GardenSentinelRemote.cs.bakNNNN` backup files. They are not referenced by the build (csproj only globs `*.cs`), but they are clutter — confirm with the owner before deleting.

## Security considerations

- The project is a game mod with no secrets, network services, or external endpoints. For inbound mod packets, keep the strict validation in `HandlePacket` (packet direction, index bounds, expected sender) intact when extending it.
- Do not commit real save data, logs, or anything outside this mod folder.
