---
title: "Auto Fishing installation and package migration"
description: "Subscribe to Auto Fishing on Steam Workshop, migrate from legacy AutoAngling builds, configure optional bag support and check multiplayer requirements."
---
# Auto Fishing · Installation

<ReleaseBadge mod="fishing" />

## Steam Workshop subscription {#workshop}

1. Open the [Auto Fishing Steam Workshop page](https://steamcommunity.com/sharedfiles/filedetails/?id=3857187725) and click **Subscribe**.
2. Launch tModLoader and open **Workshop → Manage Mods**.
3. Enable **Auto Fishing by Veeja** and select **Reload Mods**, then press **`K`** near water to start fishing.

## Migrating from legacy packages {#migration}

- The current internal mod ID is `AutoFishingByVeeja`. Back up your saves and **disable any older `AutoAngling` build as well as the separate `AutoFishing` mod** before reloading.
- After reloading, verify the **`K`** hotkey under **Settings → Controls → Mod Controls** and review Mod Configuration.
- Automatic Bug Nets crafted under `AutoAngling` may show as unloaded items; keep those items and the legacy package backed up, and craft a fresh [Automatic Bug Net](./index.md#automaticbugnet) by hand.

## Multiplayer and optional bag mods {#multiplayer}

- Auto Fishing runs on **both client and server**. Install matching versions on the server and every connected client; each player controls their own `K` toggle, bait priority and catch filter independently.
- Optional integration with **androLib** and **Vacuum Bags** (such as the Fishing Belt) activates automatically when present and is not required to load the mod.

## Local packages and source builds {#source}

1. **Install a `.tmod` file**: Download `AutoFishingByVeeja.tmod` from [GitHub Releases](https://github.com/VeejaLiu/VeejaTerrariaMods/releases), place it inside `Mods` via **Workshop → Manage Mods → Open Mods Folder**, enable it and reload.
2. **Build from source**: Copy `ModSources/AutoFishingByVeeja` into **Workshop → Develop Mods → Open Sources** while keeping `tModLoader.targets`, then select **Build + Reload**. Temporarily unsubscribe from a newer Workshop build if it overrides your local copy.

## Supported languages {#languages}

Configuration labels, tooltips and catch notices follow the game language across English, Simplified Chinese, German, Spanish, French, Italian, Polish, Brazilian Portuguese and Russian. Catch and pool notifications stay local to your screen by default.

---

[Guide](./index.md) · [FAQ](./faq.md) · [Updates](./updates.md) · [Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/AutoFishingByVeeja)
