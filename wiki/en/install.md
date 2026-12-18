---
title: "How to install Veeja mods in tModLoader"
description: "Install a local .tmod or build from source. Check ModSources paths and resolve conflicts with newer Workshop subscriptions."
---
# Installation

Subscribe to each mod you want on Steam. In tModLoader, select Workshop → Manage Mods, enable it and reload.

## Game languages {#languages}

All four mods follow the game language. Choose English, Simplified Chinese, German, Spanish, French, Italian, Polish, Brazilian Portuguese or Russian. In multiplayer, each player sees robot status messages and item names in their own language. Keep command words in English, as in `/robot mine status`.

## Local packages {#packages}

Open the Mods directory from Workshop → Manage Mods. Copy your `.tmod` file into it, enable the mod and reload. Check the active version if you also subscribe to a Workshop copy.

**Auto Fishing** — When using `AutoFishingByVeeja.tmod` from source, disable the old `AutoAngling` package and the separate `AutoFishing` mod. Check key bindings and settings after reloading. See [migration notes](./fishing/updates.md).

## From source {#source}

1. Extract the [source archive](https://github.com/VeejaLiu/VeejaTerrariaMods/archive/refs/heads/main.zip). Command-line builds require the .NET 8 SDK.
2. Choose Workshop → Develop Mods → Open Sources.
3. Copy the individual directory you need from ModSources, such as AutoFishingByVeeja. Keep the generated tModLoader.targets.
4. Select Build + Reload and confirm the mod is enabled. For multiplayer see [Robot Assistant commands](./robots/online.md) and [Auto Fishing multiplayer](./fishing/index.md#multiplayer).

## Missing mod? {#missing-mod}

Look for build.txt directly inside the mod folder. Temporarily unsubscribe from a newer Workshop copy if it takes precedence over your local build.

---

[Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods)
