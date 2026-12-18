---
title: "How to install Veeja mods in tModLoader"
description: "Install a local .tmod or build from source. Check ModSources paths and resolve conflicts with newer Workshop subscriptions."
---
# Installation

The four mods work independently. Launch tModLoader once from Steam.

## Game languages {#languages}

All four mods follow the game language. Choose English, Simplified Chinese, German, Spanish, French, Italian, Polish, Brazilian Portuguese or Russian. In multiplayer, each player sees robot status messages and item names in their own language. Keep command words in English, as in `/robot mine status`.

## Local packages {#packages}

Open the Mods directory from Workshop → Manage Mods. Copy your `.tmod` file into it, enable the mod and reload. Check the active version if you also subscribe to a Workshop copy.

## From source {#source}

1. Extract the [source archive](https://github.com/VeejaLiu/VeejaTerrariaMods/archive/refs/heads/main.zip) and install .NET 8 SDK.
2. Choose Workshop → Develop Mods → Open Sources.
3. Copy the individual directory you need from ModSources, such as AutoFishingByVeeja. Keep the generated tModLoader.targets.
4. Select Build + Reload and confirm the mod is enabled. For multiplayer see [Robot Assistant commands](./robots/online.md) and [Auto Fishing multiplayer](./fishing/index.md#multiplayer).

## Missing mod? {#missing-mod}

Look for build.txt directly inside the mod folder. Temporarily unsubscribe from a newer Workshop copy if it takes precedence over your local build.

---

[Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods)
