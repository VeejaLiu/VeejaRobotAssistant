<p align="center">
  <img src="docs/workshop/robot-assistant.gif" width="192" alt="Robot Assistant animated logo">
</p>

<h1 align="center">Robot Assistant by Veeja</h1>

<p align="center">Automate herb gardens, manage woodlands, dig tunnels and bring a companion into combat.</p>

<p align="center">
  <a href="#getting-started">Getting started</a> · <a href="#mining">Mining</a> · <a href="#combat">Combat</a> · <a href="#crafting-guide">Recipes</a> · <a href="#development">Development</a>
</p>

## Meet the sentinels

| Garden Sentinel | Woodland Sentinel |
| :---: | :---: |
| ![Harvesting herbs and replanting seeds](docs/workshop/garden.gif) | ![Chopping trees and planting acorns](docs/workshop/woodland.gif) |
| Supply seeds to harvest and replant potion herbs. | Supply acorns to replace harvested trees. |
| **Mining Sentinel** · Single player | **Combat Sentinel** · Single player |
| ![Drilling through ore](docs/workshop/mining.gif) | ![Using the fallback laser](docs/workshop/combat.gif) |
| Plan tunnels and collect ore with a fleet of miners. | Choose Guard, Escort or Patrol and customize equipment. |

*Animated illustrations. Growth and movement are accelerated.*

## Getting started

For your first garden or woodland, start with one folded robot.

1. Craft a folded Garden Sentinel or Woodland Sentinel at an anvil.
2. Use it where the robot should work. That deployment position becomes its work-area center.
3. Talk to the robot and choose **Manage** to adjust its area and inventory.
4. Give the Garden Sentinel herb seeds, or give the Woodland Sentinel acorns. Dropping suitable items near the robot also lets it collect them.
5. Use **Recall** in the robot dialogue when you want to move it. The folded item retains its name and stored inventory.

See [Gameplay guide](docs/gameplay.md) for recipes, controls, and testing notes.

<details>
<summary>Robot behavior, storage and repairs</summary>

- Deployed robots appear on the minimap, overlay map and full-screen map. In single player, all four robot types survey visible tiles within an eight-tile radius as they travel. The local player map records the first solid surface along each line of sight and keeps brighter discoveries. Old routes are revealed only when revisited. Hover over a portrait to see the robot's name or a miner's number and current status. Overlapping portraits list all robots under the pointer. The four portraits in `Content/RobotMapHeads.png` can be rebuilt with `node tools/draw_map_heads.cjs`.
- **Garden Sentinel** harvests mature potion herbs, clears unwanted planter growth, plants supplied seeds, and collects nearby supplies.
- **Woodland Sentinel** chops eligible trees, plants supplied acorns, and collects nearby supplies. It clears grass only on the tile where it is about to plant a sapling.
- The robots have distinct pixel artwork and idle, movement and work animations: Garden uses copper/verdigris with a mint lens, while Woodland uses iron/wood with an amber lens. See [Robot animation](docs/robot-animation.md) for art provenance and timing.
- Each robot has a persistent name and a 20-slot inventory. Recalling it preserves both in folded form.
- Both robots start repairing 10 seconds after taking damage and recover 1% of maximum HP per second. Below 20% HP they pause work until they recover to 20%.
- Click the health bar in **Manage** to spend one unfavorited Iron or Lead Bar from your backpack and restore 25% HP (rounded up). Recall preserves HP. A destroyed robot drops its folded form with its name and inventory and redeploys at 1 HP.
- The **Manage** panel lets you inspect inventory, move and resize the work area, rename the robot, and show the work-area overlay.
- Mod Configuration controls scan frequency, default work radii, debug logging, and default work-area visibility.

</details>

## Mining

**Single player** · Craft a Mining Control Computer and a Folded Mining Sentinel. Place the computer on three flat blocks, connect it and deploy a miner nearby. Open **Mine controls** to preview the shaft before you start.

[Mining diagnostics](docs/mining-diagnostics.md)

<details>
<summary>Set up the terminal, supply the fleet and troubleshoot excavation</summary>

For debugging, **Fast mining test** in Mining Sentinel Automation allows two validated drill steps per tick at every tier, increases walking and climbing speed eightfold, and enables mining diagnostics. While enabled, loading a world pauses mining until you press Start / Resume at the terminal. Progress is preserved. Turn it off after the test to restore normal speed and normal resume behavior.

Miners clear ordinary vines, grass tufts, small and large piles and stalactites in the excavation path or a floor repair cell without a drilling delay. Nearby decorations alone do not block work. Removing their support can dislodge them. Drip decorations do not block nearby work. Miners gather exposed gems, mushroom plants and cattails touching the work face. They follow connected cobwebs and each kind of vine in eight directions within the mining bounds, independently of ore tracking. They cut obstructing vanilla trees, including gem trees, and recover fresh drops from the crown and hanging vines. Drills II and III mine and track Demonite and Crimtane independently of player pick power. Upgrading to Drill II releases routes waiting for that upgrade. They collect actual drops, respect protected tiles and harvest herbs growing on terrain. Miners clear dye plants and moss, reinforce falling sand roofs when possible and wait for settling. They recheck their current and next positions for fallen blocks when digging, changing jobs or returning home. Each recovery cut waits 15 ticks for more debris. After 12 attempts at the same step, a miner defers the affected branch or waits for a safe way back. Full miners can clear the exit and leave overflow on the ground. Remaining vanilla terrain uses normal break checks and, for unfamiliar blocks, the player's available pick power. Miners collect fresh drops from broken pots, cobwebs and herbs, including drops from removing their support. With automatic full returns enabled, miners unload and revisit overflow drops before resuming the job. Only the same live items near the break site can be recovered. Pausing or reloading clears outstanding pickup references.

With flood prevention enabled, miners work only at the tunnel or shaft face. They pack wet passage cells with stone, line wet edges with stone or wood, and place a temporary stone cap one step ahead. The normal drill reopens the passage after sealing. Wet construction steps are spaced 12 ticks apart, or 3 ticks in fast testing. Miners check existing shaft rows for flooding, wait for miners below the leak to climb out, and repair from the first wet row down. With shaft ropes enabled they collect actual rope drops in the left shaft column, seal and reopen the passage, then replace the rope. The repair cursor persists separately from excavation progress. Only a successful seal displaces water in its own cell. Miners dismantle track segments in their path, recover their drops and treat submerged crossings like ordinary water. This breaks existing rail lines, including player-built ones. Miners recover individual platforms occupying a required seal after checking for construction supplies. Water outside the construction area follows normal game physics.

After priority shaft repairs and auxiliary rope jobs, miners finish available branches on their current level first, then work from the shallowest open level downward, left before right. They skip completed, blocked and assigned branches. They deepen the shaft when no branch is available.

1. Craft a Mining Control Computer and at least one Folded Mining Sentinel at an Iron or Lead Anvil. Each miner accepts either an Iron Pickaxe or a Lead Pickaxe. See the [crafting guide](#crafting-guide) for quantities. For testing, `/vjra mine` gives a computer, three miners, wood, rope and torches.
2. Place the 3×5 floor terminal on three flat blocks, even before building the room. Right-click anywhere on the cabinet to check for an enclosed interior, complete background walls, an entrance (door, gate, trapdoor or boundary platform) and at least one chest in the same room. No table, chair, light or wood payment is required. The scan covers up to 8,192 interior tiles. All unlocked chests inside this room supply the fleet and receive its cargo. Locked chests and those in other rooms are excluded. Only one computer can control the fleet at a time.
3. Right-click the computer to connect it. Deploy up to eight folded miners within 15 tiles. Open **Mine controls**. Before the first confirmation the preview follows your feet, even on invalid ground. **Below room** previews two tiles below the floor. The arrows nudge the preview one tile per click. **Follow feet** resumes tracking. A red cross indicates an invalid site and the panel explains why. Select solid ground below the floor with a clear 2×2 space above it and a walkable path with 2×2 clearance from the computer. Miners follow the route between the computer and the shaft in both directions. They step over one-tile changes in elevation, climb rope, cross platforms and open unlocked ordinary doors automatically if either side has room to swing. They try to close only doors they opened once the fleet is clear. Previewing a route never operates doors. The bounded route check runs again at confirmation, startup and during mining. Only confirming a different location pauses work and resets progress. Close the panel to discard a draft. Put Wood, Stone Blocks, ropes and torches directly into any connected chest. The terminal counts all usable variants together. Miners prefer regular Rope and Torches, then use other available variants from cargo or connected chests. Vine Rope, Silk Rope and Web Rope work in both main and side shafts. Throwable rope coils are excluded. All 24 vanilla torch styles retain their original appearance. Underwater placement uses only water-compatible torches (Cursed, Ichor or Coral). The panel shows combined supply counts and free slots. Start only when ready to change the terrain.
4. Adjust depth (default 120 tiles) and reach per side (default 50). The shaft is fixed at two tiles wide. Three-high tunnels start at floor depths 6, 12, 18 and continue every 6 tiles, leaving three rows of rock. Changing shaft width or layer spacing between versions resets route cursors. On resume, miners check the new layout from the entrance, traverse cleared cells and bridge missing floors when enabled. They leave old cavities outside the new paths open. With ropes enabled, two-wide shafts run from the first tunnel to the unlocked depth every 100 tiles on both sides, including an exact multiple at the outer edge. Any reachable tunnel can provide access to build upward or downward. On starting and every 60 ticks while running, miners inspect actual rope and clearance, including previously completed tunnels. They prioritize reachable gaps and defer blocked segments separately. Repair requires rope, light and a traversable approach. These also appear in the preview. Tracking starts at exposed ore and follows connected ore in eight directions within mining bounds. The drill rechecks its path through the vein. Loading a world does not rescan finished tunnels. The default total width is 102 tiles. The draggable panel opens at the middle right. **Mine preview** overlays the first three levels directly on world tiles. The preview opens immediately, even with no miners. The cyan fill and border cover the entire route, including open air. Blue cells mark planned excavation, red marks known obstructions and the gold cross marks the shaft. Empty spaces are left clear. The preview follows the plan and excludes ore detours. Changing depth or reach pauses work and preserves completed lengths by level and side, including sections temporarily outside a smaller plan. Moving the entrance resets this history. Older three-wide plans also pause and reset progress on upgrade. Existing terrain stays excavated. Each route has one owner. The **Live status** tab lists all miners together with cargo, progress, obstacles and retry controls.
5. Open **Mod Configuration → Mining Sentinel Automation** to change rope, automatic torch placement, floor repairs (stone before wood), exposed ore tracking, collecting dirt and stone, return on missing supplies, return on full cargo and the preview. Flood prevention also defaults to on. All nine switches are enabled initially. These are client preferences for single-player worlds and replace the old world switches. Supplies are shared remotely. Each miner has 20 stackable slots. When a tunnel ends or is blocked, the miner follows cleared tunnels to another available job without unloading. Underground, miners compare walking and climbing time through the main shaft and connected rope shafts. A miner can start a branch at a side shaft and excavate in either direction. For example, with a reach of 220, it can descend at 200 and clear the last 20 tiles before heading inward. Outlying stretches are saved separately until they connect to the center. The terminal counts all completed columns on that side. If a rope disappears during a transfer, the miner replans. Miners salvage extra torches on the active work face, keeping existing lights at planned positions when lighting is enabled. While underground, miners also pick up visible loose items within three tiles inside the mining bounds, including fallen torches and items dropped by players after their pickup delay. The dirt and stone filter still applies. Miners do not make dedicated cleanup trips. Light sources are required at most 24 tiles apart along each passage. A miner can use a carried torch while preparing a mounting point, but only advances after checking a fixed light. Missing torches defer the affected route until restocked or manually lit. With automatic placement disabled, provide lighting yourself. Miners first try existing mounts, including platforms. If necessary, they recover a platform blocking a torch or spend a Stone Block to build a support below a branch or beside a shaft, keeping travel lanes open. If no safe mount exists, add a light and retry the route. Previously completed passages are not retroactively relit. Missing rope or building material defers the affected route and frees the miner for other work. Restocking automatically makes deferred routes eligible again while mining is running. When no other job is available, miners return home by default or wait on site if return on missing supplies is disabled. The terminal lists routes waiting for materials separately from local obstructions such as locked storage or lava. Miners merge stacks across chests before using empty slots. If the chests fill up, miners retain excess cargo and retry automatically. Old depot stacks migrate into the chests as space becomes available. Packing the computer returns any remaining legacy stacks without emptying chests. Pause and wait for docking before packing miners in reverse deployment order, then pack the computer. The shelter remains.

With **Seal water and lava** enabled, miners line exposed lava at the work face with stone only, one cell at a time. They leave surrounding pools intact. Turning the option off keeps the lava exclusion zone. Miners skip wet off-route ore. For small water trickles behind a miner (up to 32/255 per cell), the miner waits up to five seconds before deferring the route. Larger flows, lava behind the miner, protected tiles or a persistent leak can still stop work.

One miner at a time builds or repairs auxiliary rope shafts. It finishes the landing and follows a continuous gap across level boundaries without rerouting at every floor. When a run ends, that miner gets the first chance to take another reachable gap. Other miners work on the main shaft and branches, or return if no digging is available. The main shaft miner still places its own rope.

Mining can reach the Underworld. The terminal calculates maximum depth from the entrance and leaves the bottom 10 playable rows untouched, above the player's lower movement limit. An over-deep saved plan is shortened and paused on load. Existing excavations remain open. The same limit applies to side shafts, ore tracking, floor repairs and liquid seals. If sealing would enter the buffer, a shaft with a solid two-tile floor above the liquid finishes one row early. The rope inspection respects that floor.

For the outermost right shaft, miners can place a stone torch support in an empty, dry cell one tile outside the plan. The torch remains inside. Persistent small seeps in a rope shaft trigger a retreat and physical resealing attempt after a five-second wait. The terminal distinguishes locked or busy chests, missing inventory data, incomplete structures and denied removal.

At the outer edge, a miner may place a permanent stone seal in a wet cell directly beside the mine. It may clear a small pile, stalactite, cattail, seaweed or ordinary plant occupying that seal. This one-tile allowance excludes corners, wires, actuators and protected cells. Normal digging and travel stay inside the mine. When sealing lava around a salvageable multi-tile object, the miner checks the entire object inside the mine before removing it once and collecting its drops. Sealing then resumes one cell at a time.

Miners check the proposed work face for light before accepting a job and reserve a torch from the available stock during a dark approach. Restocking allows immediate reconsideration at the next dispatch. Without torches they periodically check for manual lighting. If a protected altar splits a branch, miners try to reach the other side through connected shafts. The protected gap stays visible and does not count as mined.

At a wet sand or silt roof and around exposed ore, miners seal individual liquid edges with stone before cutting. They leave cleared passages open. An unsafe optional ore cut can be reconsidered on a later scan after 600 ticks or as soon as the water recedes. In a flooded rope shaft a miner can back up along an intact rope within the current segment to seal and reopen the wet row. Persistent inflow or a missing escape path can still stop the job.

Miners harvest copper, silver, gold and platinum coin piles and store the actual drops. Vines, cobwebs and long moss in the open column no longer trigger shaft repair trips. Miners collect them in passing. Torch placement searches up to six tiles back along the open passage, including a shaft floor mount if no wall fits. Fixed lighting remains mandatory.

The draggable terminal has four tabs. **Mining setup** contains the mine plan and entrance controls. **Warehouse** opens your inventory for supply transfers. **Upgrades** shows current and next levels for the drill, mobility and cargo, plus available bars. Each row shows its upgrade benefits directly. The drill row shows Fast, Faster or Fastest and explains when Demonite and Crimtane mining and vein tracking unlock. **Live status** shows the crew and blocked routes. Start, pause and recall stay accessible on every tab. The first four supply rows reserve eight stacks each of placeable torches, ropes, stone materials and wood. Shift-click to deposit or withdraw, or use **Move supplies from room chests** to transfer eligible stacks once. Favorites and overflow stay in place. Existing worlds start with an empty reserve. Chest **Loot All** leaves the reserve untouched. Miners use their cargo first, then this shared reserve, then linked room chests. The fifth row accepts manually deposited Golden Keys and Shadow Keys only. A Golden Key is spent on a successful unlock. Shadow Keys are reusable. Supplying the missing key lets a running fleet retry that chest. Each row counts reserved items only. The total below includes linked chests. Ore unloading and upgrade bars still use room chests. The reserve is saved with the world and survives mining and reconnecting the terminal. Packing the computer through the controls returns its supplies to the player.

Hover each supply category to check compatibility. Within each source, miners prefer stone materials to wood and basic blocks to variants. They place the actual block and style consumed. Floors, roof supports and ordinary water side walls accept either group. Temporary plugs, lava seals, boundary seals and torch supports require stone materials. Keep decorative stock you want to preserve outside linked room chests.

- Stone materials include Stone, Gray Brick, Stone Slab, Granite, Marble, Smooth Granite, Smooth Marble, Sandstone, Smooth Sandstone, Sandstone Brick and Sandstone Slab.
- Wood includes regular, Boreal, Palm, Ash, Dynasty and Spooky Wood, Rich Mahogany, Ebonwood, Shadewood and Pearlwood.

When the mouse points at a terminal within reach, it takes priority over overlapping Sentinel dialogue. Removing or locking the last available chest or breaking the room pauses mining. Repair the room and resume manually. If the computer is mined, place it again and right-click to reconnect the existing fleet to the chests in that room. Older automatic shelters return the computer as an item at the old station on upgrade. Existing 2×2 desks still work. Mine and replace one to upgrade it to the larger cabinet.

Miners walk to the shaft, climb down it, work from the last cleared cell and retrace their steps to unload. The three fleet upgrades are independent and persist per world, even after packing the computer. Each track costs 8 Iron/Lead Bars for level II, then 10 Gold/Platinum Bars for level III, from linked room chests. Mix either metal in a pair. Drill time falls from 90 to 55 to 30 ticks per tile. Walking and climbing rise from 100% to 140% to 180%. Each miner starts with 20 slots and gains 20 per level. Cargo alone has level IV for 10 Hellstone Bars (80 slots). Fast test mode overrides movement and drilling with 8× movement and one tick per tile.

Enable debug logging and filter the client log for **[Mining]** to inspect assignments, timing, returns and obstacles. See [Mining diagnostics (Chinese)](docs/mining-diagnostics.md). Supported ores are Copper, Tin, Iron, Lead, Silver, Tungsten, Gold and Platinum. Vein tracking also follows natural Amethyst, Topaz, Sapphire, Emerald, Ruby, Diamond and Amber Stone blocks. Miners dismantle ordinary wood, beams, tombstones, statues and furnishings in the path, including player-built structures. They announce unlocked chests, transfer one live stack at a time and break the empty chest for collection. Full cargo triggers unloading when enabled. Remaining stacks stay in the original chest. Miners dismantle vanilla mechanisms, pressure plates, explosives and boulders encountered during excavation. They remove wires and actuators from passage cells, including player wiring, and collect actual drops. This can break circuits. A touching 2×2 boulder may extend beyond the side boundary. The control room, locks without matching keys, busy storage and unsupported tile entities remain protected. Retry skips unchanged structural obstacles. Click it again within four seconds for a forced retry. The terminal cycles through blocked sites every four seconds. Unsupported blocks, lava and other obstructions can stop individual routes. Inspect the reported tile and retry after clearing it. Ordinary placed soil, stone and ore can be mined too. Settings, inventories and route progress persist in the world. After loading, miners start at home and reassign unfinished jobs.

</details>

## Combat

**Single player** · Deploy a folded chassis and open **Manage** to equip your companion. If it has no usable weapon, it can still fire a short laser burst.

[Combat guide](docs/combat-sentinel.md)

<details>
<summary>Equipment, modes, durability and test commands</summary>

Deploy one folded chassis per sentinel. Multiple units can coexist, each with independent equipment, durability, settings and recall. Repeated deployments use nearby open positions. If no spot fits, move to a more open area and try again. The chassis stays in your inventory. Groups of escorts reserve distinct positions around the player, with three tiles between adjacent slots in open space. They switch to a vertical line in narrow shafts and hold back when slots run out. Guard and Patrol units keep their individual anchors and steer apart when close.

Base durability is 600 / 1,040 / 1,600 for MK-I / II / III. Equip one armor chip to increase maximum durability and reduce incoming damage. Alloy, Deflector and Nanorepair add 40%, 80% and 120% durability and subtract 12, 24 and 35 damage per hit respectively, with a minimum of 1 damage. Chassis upgrades alone do not increase damage reduction.

Select **Escort** in **Manage** to follow the player. Guard remains the default. The robot hovers near shoulder height at rest, eases into turns and falls, and looks for space in narrow tunnels. It changes sides only after sustained movement in the opposite direction. If blocked for about 0.3 seconds it can briefly cross terrain without attacking. Beyond 30 tiles it teleports to a clear spot near the player when one is available.

When no enemy is targeted, Patrol matches the farming robots' walking pace. Right-clicking the Sentinel holds it in place throughout dialogue and management. It resumes when you close the interaction.

The blue **Manage** window uses the same draggable title bar as the Garden and Woodland windows. Drag it to keep your inventory visible. The top bar shows durability. Equipment slots are grouped by weapon, ammo and chip. Slots marked × unlock with chassis upgrades. Use **Close** or Esc to leave the panel.

All tiers carry a 20-slot backpack beneath the equipment row. Shift-click to transfer items between your inventory and the backpack. Move spare equipment into the top row to activate it. Contents survive recall and redeployment. Folded robots cannot be nested. Umbrella, Tragic Umbrella and standard shortswords use a thrust animation. Standard spear, whip, boomerang and spinning flail styles also use simplified Sentinel attacks.

At zero durability the Sentinel stops attacking and automatically repairs to full. A wrench taps the chassis and a countdown appears above the Sentinel and in Manage. MK-I takes 60 seconds, MK-II takes 30 seconds and MK-III takes 10 seconds. No materials are required. Folding pauses the timer and redeploying resumes it. The Sentinel only uses ammunition in its own slots.

The Combat Sentinel runs indefinitely without charging. Durability and ammunition still apply. When unarmed or out of usable ammunition with no other usable weapon, the Sentinel automatically fires a brief blue-white laser pulse at nearby visible enemies. Like the Garden and Woodland Sentinels, the Combat Sentinel does not participate in town NPC happiness.

An outfit-ready companion with Guard, Escort and Patrol modes, weapon and ammo slots,
three chassis tiers, three chip upgrade branches, function chips and non-destructive
shutdown/recall. Use `/vjra help` to list commands in chat.

- Farming supplies: `/vjra garden` (default), `/vjra woodland`, `/vjra seeds` or `/vjra init` for both robots and supplies.
- Garden management: `/vjra status` (alias `s`) and `/vjra recall` (alias `r`) target the first Garden Sentinel. `/vjra name <name>` targets the nearest within 12 tiles.
- Single-player combat: `/vjra combat` grants the full kit. Append `robot`, `weapon`, `ammo` or `chip` to receive just that selection.

See [Combat Sentinel](docs/combat-sentinel.md) for controls, compatibility,
recipes and the in-game acceptance checklist.

</details>

## Crafting guide

<details>
<summary>Show recipes by crafting station</summary>

Each recipe makes one item. A slash separates interchangeable ingredients. The pickaxe and bars for a miner can be different metals.

### Iron or Lead Anvil

| Item | Ingredients |
| --- | --- |
| Folded Garden Sentinel | 12 Iron/Lead Bars, 20 Any Wood, 3 Daybloom Seeds |
| Folded Woodland Sentinel | 12 Iron/Lead Bars, 20 Any Wood, 10 Acorns |
| Mining Control Computer | 10 Iron/Lead Bars, 5 Wire, 4 Glass |
| Folded Mining Sentinel | 12 Iron/Lead Bars, 1 Iron Pickaxe/Lead Pickaxe, 3 Wire |
| Folded Combat Sentinel | 15 Iron/Lead Bars, 10 Copper/Tin Bars, 2 Lenses, 5 Fallen Stars |
| Blank Chip Board | 4 Copper/Tin Bars, 2 Glass, 1 Fallen Star |
| Stabilizer Chip | 1 Blank Chip Board, 2 Lenses |
| Ammo Recycling Chip | 1 Blank Chip Board, 2 Iron/Lead Bars, either 50 Musket Balls or 50 Wooden Arrows |
| Alloy Armor Chip | 1 Blank Chip Board, 8 Obsidian, 4 Iron/Lead Bars |
| Advanced Logic Circuit | 1 Blank Chip Board, 4 Wire, 2 Hellstone Bars |
| MK-II Retrofit | 1 Blank Chip Board, 8 Hellstone Bars, 6 Wire |
| Predictive Fire Control Chip | 1 Stabilizer Chip, 1 Advanced Logic Circuit, 2 Lenses |
| Sonar Scanner Chip | 1 Advanced Logic Circuit, 10 Glowing Mushrooms |
| Precision Feed Chip | 1 Ammo Recycling Chip, 1 Advanced Logic Circuit, 4 Wire |
| Melee Specialist Chip | 1 Advanced Logic Circuit, 5 Chains |
| Spell Specialist Chip | 1 Advanced Logic Circuit, 1 Mana Crystal |
| Deflector Shield Chip | 1 Alloy Armor Chip, 1 Advanced Logic Circuit, 4 Hellstone Bars |

### Mythril or Orichalcum Anvil

| Item | Ingredients |
| --- | --- |
| Nano Core Matrix | 1 Advanced Logic Circuit, 2 Hallowed Bars, 4 Crystal Shards |
| MK-III Retrofit | 1 Advanced Logic Circuit, 8 Hallowed Bars, 3 Souls of Might/Sight/Fright |
| Quantum Overclock Chip | 1 Predictive Fire Control Chip, 1 Nano Core Matrix, 6 Crystal Shards |
| Spatial Supply Chip | 1 Precision Feed Chip, 1 Nano Core Matrix, 5 Souls of Light |
| Nano Self-Repair Chip | 1 Deflector Shield Chip, 1 Nano Core Matrix, 5 Souls of Night |

Apply each retrofit through **Manage** on a deployed Combat Sentinel, in order. Only materials and crafting stations gate the recipes.

</details>

## Related mod

The town NPC price checklist is available separately as [NPC Happiness Display by Veeja](https://github.com/VeejaLiu/NPCHappinessDisplay). Both mods work independently. To keep the panel when upgrading from a bundled development build, enable NPC Happiness Display alongside this mod.

## Languages

Translation files cover English, Simplified Chinese, German, Spanish, French, Italian, Polish, Brazilian Portuguese and Russian. See [Localization](docs/localization.md) before changing player-facing text.

## Development

This is a tModLoader mod source project. Open this directory in VS Code, then use **Workshop → Develop Mods → Build + Reload** inside tModLoader during normal development.

- [Development setup](docs/development.md)
- [Architecture](docs/architecture.md)
- [Release checklist](docs/release.md)

## Project status

This is an early public release. Please report reproducible issues with your tModLoader version, whether the game was singleplayer or multiplayer, and the relevant portion of `client.log`.

## License and assets

Do not redistribute third-party assets without permission. The Workshop logo may be used only under the terms of the image-generation service and account that produced it.
