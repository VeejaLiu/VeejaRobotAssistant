<p align="center">
  <img src="docs/workshop/auto-fishing.gif" width="792" alt="Auto Fishing by Veeja. A red and white float dips into a lake at sunset.">
</p>

# Auto Fishing by Veeja

[简体中文](README.zh-CN.md) · [Build from source](#build-from-source) · [Report a problem](https://github.com/VeejaLiu/VeejaTerrariaMods/issues)

Stand by a pond and press <kbd>K</kbd>. The rod aims for reachable water, reels in each bite and casts again. Move the cursor wherever you like.

**Client-side** · **No required mods** · **English and Simplified Chinese**

## Your first cast

1. Enable **Auto Fishing by Veeja** in tModLoader and reload mods.
2. Bring bait. Hold your preferred fishing pole, or leave a pole on the hotbar. If your hands are empty or you are holding something else, the strongest pole on the hotbar wins.
3. You can keep your inventory open while the world is running. Close the full-screen map or dialogue and put down any item on your cursor. Press <kbd>K</kbd> near the water. **Auto-fishing** appears below your character while the mod is active.

Press <kbd>K</kbd> again to take control. A float already in the water stays there until you reel it in. Reeling manually or switching items also ends automatic fishing.

| To change | Where to look |
| --- | --- |
| Start and stop key | Settings → Controls → Mod Controls → Toggle automatic fishing |
| Automation and catch notifications | Mod Configuration → Auto Fishing by Veeja |

## Behavior and notifications

| Setting | Default | Effect |
| --- | --- | --- |
| Enable automatic fishing | On | Allow the hotkey to start a session. |
| Fast mode | Off | Normally wait about 0.13 seconds after each bite and return. Enable to skip both pauses and use the fastest entry into water. |
| Bait priority | Highest power first | Choose highest power, lowest power or game order. |
| Show messages | On | Show catches, hooked creatures and stop reasons. Turning this off also stops sharing. |
| Share in multiplayer chat | Off | Share catches and enabled escape notices with other players. Stop reasons stay private. |
| Show item icons | On | Display the catch and bait as icons. Turn off for item names. |
| Show escaped fish | Off | Report a snapped line when reeling in. |
| Filter small catches | Off | Only announce items above common rarity. You still collect common fish and junk. |

The status below your character stays visible while automatic fishing is active, even with messages off.

## Bait priority

Automatic fishing ranks bait by power across ammo slots, inventory and an accessible fishing belt. Ranked modes skip Truffle Worms and prefer the game's choice on a tie. Select **Game order** to retain the usual slot and favorite rules. Changes apply on the next bait selection. No stacks are moved. Manual fishing is unaffected.

## How it picks a spot

Before each cast, the mod compares flight times at your pole’s casting speed. By default it prefers the quickest cast at least six tiles away horizontally, with shorter casts available for small ponds. It checks for solid blocks and enough liquid, skips Shimmer and only considers lava if your gear or bait supports it. A pond on your right can win even when your cursor is on the left.

Terraria handles bait consumption and catches. The normal cast, bobber flight and reel animations play at game speed. Fishing power, bite chances and loot tables are unchanged. Inventory Auto Pause still pauses the world in single player. It stops if bait runs out or the game selects a Truffle Worm.

<details>
<summary>What if the rod stays still?</summary>

- **No cast** — check the key binding and the mod configuration. Close any dialogue or full-screen map and disable competing fishing automation.
- **No reachable water** — move closer to shore or clear the space above the bank. Poles with unusual bobber physics may land somewhere other than the predicted spot.
- **No bait** — check whether Terraria can select bait with your current equipment. Restock and press the key again.

When reporting a problem, include your tModLoader version, pole, bait, liquid type and a screenshot of the bank.

</details>

## Build from source

Use .NET 8 and tModLoader for Terraria 1.4.4.9. From the [collection root](../../README.md), run the following command with PowerShell 7.

```powershell
pwsh -File scripts/build.ps1 -Mod AutoAngling
```

The package is written to `.artifacts/Mods/AutoAngling.tmod`. For in-game development, link or copy only `ModSources/AutoAngling` into tModLoader’s own `ModSources` folder and select **Build + Reload**. The [artwork guide](docs/workshop/README.md) covers the optional graphics tools.
