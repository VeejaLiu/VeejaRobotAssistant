# Development setup

## Requirements

- macOS, Windows, or Linux with Steam and tModLoader installed.
- .NET SDK 8. The current Mac development environment uses .NET 8.
- VS Code or another C# editor.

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

`dotnet build VeejaRobotAssistant.csproj --no-restore` compiles the C# assembly. Packaging can require native FNA3D libraries from the tModLoader installation; if the command reports a missing `FNA3D.dylib`, use in-game Build + Reload while repairing or verifying the tModLoader installation. Do not treat a successful DLL compilation alone as a publishable package.

## Repository hygiene

Commit source, localization, documentation, and intentional art assets. Do not commit `bin/`, `obj/`, `.tmod` packages, editor state, logs, or the machine-specific `tModLoader.targets` file.
