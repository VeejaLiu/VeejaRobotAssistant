<p align="center">
  <img src="docs/workshop/auto-fishing.gif" width="792" alt="Auto Fishing by Veeja. A red and white float dips into a lake at sunset.">
</p>

# Auto Fishing by Veeja

The development build now uses `AutoFishingByVeeja` instead of `AutoAngling`. Disable the previous package and the separate `AutoFishing` mod. Use matching packages on clients and servers. Check the K binding and settings after reloading. Existing Automatic Bug Nets may appear as unloaded items. Keep the items and the old package.

[English Wiki](https://veejaliu.github.io/VeejaTerrariaMods/en/fishing.html) · [中文维基](https://veejaliu.github.io/VeejaTerrariaMods/fishing.html)

[简体中文](README.zh-CN.md) · [Build from source](#build-from-source) · [Report a problem](https://github.com/VeejaLiu/VeejaTerrariaMods/issues)

Stand by a pond and press <kbd>K</kbd>. The rod aims for reachable water, reels in each bite and casts again. Move the cursor wherever you like.

**Multiplayer requires the same version on the server and clients** · **No required mods** · **9 in-game languages**

## Your first cast

1. Enable **Auto Fishing by Veeja** in tModLoader and reload mods.
2. Bring bait. Hold your preferred fishing pole, or leave a pole on the hotbar. If your hands are empty or you are holding something else, the strongest pole on the hotbar wins.
3. You can keep your inventory open while the world is running. Close the full-screen map or dialogue and put down any item on your cursor. Press <kbd>K</kbd> near the water. **Auto-fishing** appears below your character while the mod is active.

Once fishing starts, you can pick up and move items in your inventory. Leave the rod in its slot. The float stays in the water until a bite, and the rod can reel and cast again while you hold another item on the cursor.

Press <kbd>K</kbd> again to take control. A float already in the water stays there until you reel it in. Reeling manually or switching items also ends automatic fishing.

| To change | Where to look |
| --- | --- |
| Start and stop key | Settings → Controls → Mod Controls → Toggle automatic fishing |
| Automation and catch notifications | Mod Configuration → Auto Fishing by Veeja |

## Automatic Bug Net

![Automatic Bug Net](AutomaticBugNet.png)

Craft **one Bug Net and one gem** by hand, including beside a work bench. Amethyst, Topaz, Sapphire, Emerald, Ruby, Diamond and Amber all work. Just carry the net in your inventory. You can leave your hands free and fishing turned off.

Open **Mod Configuration → Auto Fishing by Veeja → Automatic Bug Net → Catch filter**. Your choices apply on the next scan after saving and are personal to you.

| Filter | Targets |
| --- | --- |
| Bait only (default) | Critters whose catch item has positive bait power. A worm qualifies, a bunny stays put. |
| All catchable critters | Critters safe to catch with a regular net. |
| Selected creatures or items | Match either the creature or its catch item. Two empty lists catch nothing. |

Exclusions take priority for every filter. For example, keep **Bait only** and exclude Truffle Worms to leave them alone. The item filter checks what a critter yields. Loose items on the ground are unaffected.

The net catches up to one visible critter within 12 tiles every 0.2 seconds. It skips statue spawns, lava bait and the Mystic Frog. A violet trail draws the catch toward you and a net flashes overhead. The private message in the lower left shows the icon and name. You can turn off messages or disable the net independently.

Compatible androLib bags must accept the net and be in your inventory. Chests, personal banks and the Void Vault do not count. In multiplayer, the server must be able to check the bag contents. Keep the net directly in your inventory if the bag does not sync.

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

## Mod compatibility

- **Magic Storage** can find the Automatic Bug Net in its crafting interface. Show all recipes if ingredients are missing. Stored nets stay inactive and automated fishing never draws bait from the storage network.
- **Recipe Browser** lists the Automatic Bug Net by output and as a use for the Bug Net. The recipe accepts any of the seven gems.
- **Vacuum Bags** can store the net in the Fishing Belt unless you exclude it. Carry the belt or a compatible bag in your inventory to use its bait.

## Bait priority

Automatic fishing ranks bait by power across ammo slots, inventory and compatible carried bags. Ranked modes skip Truffle Worms and prefer the game's choice on a tie. Select **Game order** to retain the usual slot and favorite rules. Changes apply on the next bait selection. No stacks are moved. Manual fishing is unaffected.

## How it picks a spot

Before each cast, the mod compares flight times at your pole’s casting speed. By default it searches the side you face first, preferring a cast at least six tiles away horizontally. It accepts shorter casts in small ponds and turns around only if it finds no spot ahead. Fast mode compares both sides and prefers your facing direction on ties. It checks for solid blocks and enough liquid, skips Shimmer and only considers lava if your gear or bait supports it. A pond on your right can win even when your cursor is on the left.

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
pwsh -File scripts/build.ps1 -Mod AutoFishingByVeeja
```

The package is written to `.artifacts/Mods/AutoFishingByVeeja.tmod`. For in-game development, link or copy only `ModSources/AutoFishingByVeeja` into tModLoader’s own `ModSources` folder and select **Build + Reload**. The [artwork guide](docs/workshop/README.md) covers the optional graphics tools.
