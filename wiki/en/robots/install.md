---
title: "Robot Assistant installation and server setup"
description: "Subscribe to Robot Assistant on Steam Workshop, install local .tmod packages or build from source, and verify multiplayer version requirements."
---
# Robot Assistant · Installation

<ReleaseBadge mod="robots" />

## Steam Workshop subscription {#workshop}

1. Open the [Robot Assistant Steam Workshop page](https://steamcommunity.com/sharedfiles/filedetails/?id=3784389223) and click **Subscribe**.
2. Launch tModLoader and open **Workshop → Manage Mods**.
3. Enable **Robot Assistant by Veeja** and select **Reload Mods** to start crafting sentinels in your world.

## Multiplayer setup {#multiplayer}

- Robot Assistant runs on **both client and server**. Hosts, dedicated servers and all connected players must run the **exact same version**.
- When testing unreleased builds in multiplayer, compare the SHA-256 checksum of `VeejaRobotAssistant.tmod` across server and clients.
- See [Multiplayer](./online.md) for ownership rules and shared commands.

## Local packages and source builds {#source}

1. **Install a `.tmod` file**: Download `VeejaRobotAssistant.tmod` from [GitHub Releases](https://github.com/VeejaLiu/VeejaTerrariaMods/releases), click **Open Mods Folder** under **Workshop → Manage Mods**, place the file inside `Mods`, enable it and reload.
2. **Build from source**: Open **Workshop → Develop Mods → Open Sources**, copy `ModSources/VeejaRobotAssistant` into your `ModSources` folder while keeping the generated `tModLoader.targets`, and select **Build + Reload**.
3. **Version precedence**: Make sure `build.txt` sits directly inside `VeejaRobotAssistant`. If a subscribed Workshop copy has a higher version than your local build, temporarily unsubscribe while testing locally.

## Supported languages {#languages}

All menus, item tooltips and sentinel status messages follow the active game language across English, Simplified Chinese, German, Spanish, French, Italian, Polish, Brazilian Portuguese and Russian. In multiplayer, each player sees localized UI text while chat command keywords remain in English, such as `/robot status` and `/vjra mine status`.

---

[Guide](./index.md) · [FAQ](./faq.md) · [Updates](./updates.md) · [Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/VeejaRobotAssistant)
