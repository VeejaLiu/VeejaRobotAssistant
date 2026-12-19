# Terraria Mods by Veeja

**English** · [简体中文](README.zh-CN.md) · [Player guides](https://veejaliu.github.io/VeejaTerrariaMods/en/)

Five independent tModLoader mods. For published mods, **players** can subscribe on Steam, then enable the mod under **Workshop → Manage Mods** and reload. No developer tools are needed to play.

| Mod | Steam · GitHub | Install on |
| --- | --- | --- |
| [![Robot](ModSources/VeejaRobotAssistant/icon_small.png) Robot Assistant](ModSources/VeejaRobotAssistant/) — farming, forestry, fishing, mining and combat | [Subscribe](https://steamcommunity.com/sharedfiles/filedetails/?id=3784389223) · [v0.3.0](https://github.com/VeejaLiu/VeejaTerrariaMods/releases/tag/VeejaRobotAssistant/v0.3.0) | Client and server |
| [![NPC](ModSources/NPCHappinessDisplay/icon_small.png) NPC Happiness Display](ModSources/NPCHappinessDisplay/) — prices and neighbors | [Subscribe](https://steamcommunity.com/sharedfiles/filedetails/?id=3857681220) · [v1.0.0](https://github.com/VeejaLiu/VeejaTerrariaMods/releases/tag/NPCHappinessDisplay/v1.0.0) | Client |
| [![Clock](ModSources/KeepRunning/icon_small.png) Keep Running](ModSources/KeepRunning/) — keep a single-player world running in the background | [Subscribe](https://steamcommunity.com/sharedfiles/filedetails/?id=3857684647) · [v1.0.0](https://github.com/VeejaLiu/VeejaTerrariaMods/releases/tag/KeepRunning/v1.0.0) | Client, single player |
| [![Fishing](ModSources/AutoFishingByVeeja/icon_small.png) Auto Fishing](ModSources/AutoFishingByVeeja/) — press K to fish and use the automatic bug net for bait | [Subscribe](https://steamcommunity.com/sharedfiles/filedetails/?id=3857187725) · [v2.0.0](https://github.com/VeejaLiu/VeejaTerrariaMods/releases/tag/AutoFishingByVeeja/v2.0.0) | Client and server |
| [![Angler](ModSources/SuckUpAngler/icon_small.png) The Suck-Up Angler](ModSources/SuckUpAngler/) — repeat Angler quests in one day | [Subscribe](https://steamcommunity.com/sharedfiles/filedetails/?id=3859040133) · [v1.0.0](https://github.com/VeejaLiu/VeejaTerrariaMods/releases/tag/SuckUpAngler/v1.0.0) | Client and server |

## Install a local build

- **Package** — Open the Mods folder from **Workshop → Manage Mods**, copy in the selected `.tmod`, enable it and reload.
- **Source** — Open **Workshop → Develop Mods → Open Sources**. Copy one mod folder from [ModSources](ModSources/) into that directory. Keep the game-generated `tModLoader.targets`. Select **Build + Reload**. For ongoing development, use the links below instead of copying.

**Auto Fishing migration** — This checkout builds `AutoFishingByVeeja.tmod`. Disable the earlier `AutoAngling` package and the separate `AutoFishing` mod before enabling it. Check the K binding and settings after reloading. Old automatic bug nets may appear as unloaded items. Use matching builds in multiplayer.

## Develop on macOS, Windows or Linux

Install the **.NET 8 SDK** and tModLoader. Open **Workshop → Develop Mods** once to generate the targets file. Clone into a separate workspace and run the commands from the repository root.

```sh
git clone https://github.com/VeejaLiu/VeejaTerrariaMods.git
cd VeejaTerrariaMods
dotnet run --project scripts -- check
dotnet run --project scripts -- build --mod AutoFishingByVeeja
dotnet run --project scripts -- check --packages --mod AutoFishingByVeeja
```

Builds go to `.artifacts/Mods/`. They leave installed mods and saves untouched. Omit `--mod ID` from both build and package checks to cover all mods. For a translation-only check, run `dotnet run --project scripts -- check-localization`.

Robot Assistant omits developer tools by default. Use `--dev` for a [developer build](ModSources/VeejaRobotAssistant/docs/architecture.md#testing). In-game **Build + Reload** uses the local tModLoader launch settings. Never publish developer builds.

### Edit the same source in-game

```sh
dotnet run --project scripts -- link --dry-run
dotnet run --project scripts -- link
```

Use `--mod ID` to link one folder. The tool creates symlinks on macOS/Linux and junctions on Windows. It skips correct links and stops on conflicting folders. To switch a known link, pass `--previous-root` with the old checkout’s **ModSources** path and preview first. Use **Build + Reload** in-game to apply edits.

### Custom paths and checks

The tool finds `Terraria/tModLoader/ModSources/tModLoader.targets` under the following locations.

| macOS | Windows | Linux |
| --- | --- | --- |
| `~/Library/Application Support` | `Documents/My Games` | `$XDG_DATA_HOME` or `~/.local/share` |

Override with `--targets "/path/to/ModSources/tModLoader.targets"` or `TMLTargets`. Translation checks use the game's Hjson.dll (`--hjson` or `HJSON_DLL`) to compare nine runtime languages and three pending translations. Package checks include translations. Run `dotnet run --project tests/tools` to test the CLI in a temporary directory.

[Development guidelines](AGENTS.md) · [Versioning](VERSIONING.md) · [Artwork](branding/) · [Report a bug](https://github.com/VeejaLiu/VeejaTerrariaMods/issues) with the mod, build, tModLoader version and steps to reproduce.
