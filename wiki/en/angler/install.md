---
title: "The Suck-Up Angler installation and multiplayer setup"
description: "Subscribe to The Suck-Up Angler on Steam Workshop, configure server-side quest settings, migrate from PopularAngler and build from source."
---
# The Suck-Up Angler · Installation

<ReleaseBadge mod="angler" />

## Steam Workshop subscription {#workshop}

1. Open [The Suck-Up Angler Steam Workshop page](https://steamcommunity.com/sharedfiles/filedetails/?id=3859040133) and click **Subscribe**.
2. Launch tModLoader and open **Workshop → Manage Mods**.
3. Enable **The Suck-Up Angler（舔狗渔夫）** and click **Reload Mods**, then talk to the Angler in-game to access repeat quests and his shop.

## Multiplayer setup {#multiplayer}

- Because quest rotation, Angler Token rewards and shop purchases run across world and player state, **the server and all clients must enable the same version**.
- **Repeat quests** is a server-side configuration toggle; changes saved by the host apply to everyone in the world.

## Upgrading from PopularAngler {#migration}

- If you previously tested an early `PopularAngler` build, back up your player and world files and spend remaining old tokens before switching, as changing the internal ID to `SuckUpAngler` leaves old items unrecognized.
- Disable `PopularAngler` under **Manage Mods** before enabling `SuckUpAngler` and reloading.

## Local packages and source builds {#source}

1. **Install a `.tmod` file**: Download `SuckUpAngler.tmod` from [GitHub Releases](https://github.com/VeejaLiu/VeejaTerrariaMods/releases), copy it into `Mods` via **Workshop → Manage Mods → Open Mods Folder**, enable it and reload.
2. **Build from source**: Copy `ModSources/SuckUpAngler` into **Workshop → Develop Mods → Open Sources** while keeping `tModLoader.targets`, then click **Build + Reload**.

## Supported languages {#languages}

Flattering Angler dialogue, royal titles, Angler Token tooltips and configuration labels support English, Simplified Chinese, German, Spanish, French, Italian, Polish, Brazilian Portuguese and Russian automatically based on your game language.

---

[Guide](./index.md) · [FAQ](./faq.md) · [Updates](./updates.md) · [Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/SuckUpAngler)
