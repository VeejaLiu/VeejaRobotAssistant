---
title: "Keep Running for Terraria – play in the background"
description: "Keep single-player Terraria running when switching apps, pause on demand, and toggle the live configuration switch."
---
# Keep Running

Keeps single-player worlds running when you switch windows, with instant pause controls. **Client-side only**—applies to single player and leaves multiplayer unchanged.

<ReleaseBadge mod="running" />

## Switching windows {#alt-tab}

1. Close the Settings menu in a single-player world.
2. Switch apps with `⌘ Tab` on macOS or `Alt + Tab` on Windows. Time, farms and robots continue at normal speed.
3. Return to the game and check the clock. Enemies also remain active, so stay in a safe spot first.

![Background time progression diagram (animated illustration, sped up)](/alt-tab.gif)

## How to pause {#pause}

- **Pause on demand**: Open the in-game **Settings** menu before switching windows; with vanilla Autopause enabled, opening your inventory also pauses.
- **Restore vanilla behavior**: Turn off **Run in background** in Mod Configuration and save; it takes effect immediately.

## Mod configuration {#settings}

<!-- specs:running-settings -->
| Option | Default | Effect | When to change |
| --- | --- | --- | --- |
| **Run in background** | On | Keeps single-player worlds running while unfocused (client-side, live toggle) | Turn off to restore vanilla pause-on-unfocus |
<!-- /specs -->

![Keep Running Mod Configuration toggle enabled](/live/switch-on.png)

---

[Installation](./install.md) · [FAQ](./faq.md) · [Updates](./updates.md) · [Source and documentation · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/KeepRunning)
