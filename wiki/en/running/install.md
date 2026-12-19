---
title: "Keep Running installation and single-player setup"
description: "Subscribe to Keep Running on Steam Workshop, review single-player client scope and multiplayer compatibility, or build locally from source."
---
# Keep Running · Installation

<ReleaseBadge mod="running" />

## Steam Workshop subscription {#workshop}

1. Open the [Keep Running Steam Workshop page](https://steamcommunity.com/sharedfiles/filedetails/?id=3857684647) and click **Subscribe**.
2. Launch tModLoader and open **Workshop → Manage Mods**.
3. Enable **Keep Running – No Pause on Focus Loss by Veeja** and select **Reload Mods**—background running is enabled by default for single-player worlds.

## Scope and multiplayer compatibility {#scope}

- Keep Running is a **pure client-side mod** (`side = Client`) that only prevents single-player worlds from pausing when the game window loses focus.
- Multiplayer worlds already run continuously on the server and remain unchanged; servers never need this mod, and it never alters player or world save files.

## Local packages and source builds {#source}

1. **Install a `.tmod` file**: Download `KeepRunning.tmod` from [GitHub Releases](https://github.com/VeejaLiu/VeejaTerrariaMods/releases), copy it into `Mods` via **Workshop → Manage Mods → Open Mods Folder**, enable it and reload.
2. **Build from source**: Copy `ModSources/KeepRunning` into **Workshop → Develop Mods → Open Sources** while keeping `tModLoader.targets`, then select **Build + Reload**.

## Supported languages {#languages}

Mod Configuration titles and tooltips follow your active game language across English, Simplified Chinese, German, Spanish, French, Italian, Polish, Brazilian Portuguese and Russian.

---

[Guide](./index.md) · [FAQ](./faq.md) · [Updates](./updates.md) · [Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/KeepRunning)
