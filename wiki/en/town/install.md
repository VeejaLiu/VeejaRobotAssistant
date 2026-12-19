---
title: "NPC Happiness Display installation and client compatibility"
description: "Subscribe to NPC Happiness Display on Steam Workshop, use it as a pure client-side mod on any multiplayer server, or build locally from source."
---
# NPC Happiness Display · Installation

<ReleaseBadge mod="town" />

## Steam Workshop subscription {#workshop}

1. Open the [NPC Happiness Display Steam Workshop page](https://steamcommunity.com/sharedfiles/filedetails/?id=3857681220) and click **Subscribe**.
2. Launch tModLoader and open **Workshop → Manage Mods**.
3. Enable **NPC Happiness Display by Veeja** and select **Reload Mods**—no configuration is needed, and happiness breakdowns appear immediately when talking to housed NPCs.

## Client-only operation and multiplayer {#client-only}

- NPC Happiness Display runs **strictly on the client** (`side = Client`) to read and display vanilla happiness modifiers locally.
- When joining multiplayer worlds, **neither the server nor other players need to install it**, and toggling it on or off never modifies player or world save files.

## Local packages and source builds {#source}

1. **Install a `.tmod` file**: Download `NPCHappinessDisplay.tmod` from [GitHub Releases](https://github.com/VeejaLiu/VeejaTerrariaMods/releases), place it inside `Mods` via **Workshop → Manage Mods → Open Mods Folder**, enable it and reload.
2. **Build from source**: Copy `ModSources/NPCHappinessDisplay` into **Workshop → Develop Mods → Open Sources** while keeping `tModLoader.targets`, then select **Build + Reload**.

## Supported languages {#languages}

Buy and sell multipliers, biome preferences, neighbor distance hints and crowding warnings follow the active game language across English, Simplified Chinese, German, Spanish, French, Italian, Polish, Brazilian Portuguese and Russian.

---

[Guide](./index.md) · [FAQ](./faq.md) · [Updates](./updates.md) · [Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/NPCHappinessDisplay)
