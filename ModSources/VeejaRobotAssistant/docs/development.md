# Development setup

## Requirements

- macOS, Windows, or Linux with Steam and tModLoader installed.
- .NET 8 SDK for the command-line tools.
- A C# editor of your choice.

## Daily workflow

1. Open the `VeejaRobotAssistant` directory in your editor.
2. Launch tModLoader.
3. Use **Workshop → Develop Mods → Build + Reload**.
4. Test in a disposable world, preferably Journey Mode.
5. Inspect `client.log` after a warning, exception, freeze, or unexpected behavior.

The macOS client log is normally located at:

`~/Library/Application Support/Steam/steamapps/common/tModLoader/tModLoader-Logs/client.log`

When reviewing it, filter for this mod or errors first, then inspect only the relevant tail rather than dumping the entire log.

## Command-line build note

From the [collection root](../../../README.md), run `dotnet run --project scripts -- build --mod VeejaRobotAssistant`. This configures native library lookup for the build process and writes the package to `.artifacts/Mods/`. Run `dotnet run --project scripts -- check --packages --mod VeejaRobotAssistant` before installing it.

## Repository hygiene

Commit source, localization, documentation, and intentional art assets. Do not commit `bin/`, `obj/`, `.tmod` packages, editor state, logs, or the machine-specific `tModLoader.targets` file.
