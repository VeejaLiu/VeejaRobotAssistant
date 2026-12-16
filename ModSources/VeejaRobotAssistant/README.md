<p align="center">
  <img src="docs/workshop/robot-assistant.gif" width="192" alt="Robot Assistant animated logo">
</p>

<h1 align="center">Robot Assistant by Veeja</h1>

[English Wiki](https://veejaliu.github.io/VeejaTerrariaMods/en/robots.html) · [中文维基](https://veejaliu.github.io/VeejaTerrariaMods/robots.html)

<p align="center">Automate herb gardens, manage woodlands, fish, dig tunnels and bring a companion into combat.</p>

<p align="center">
  <a href="#getting-started">Getting started</a> · <a href="#fishing">Fishing</a> · <a href="#mining">Mining</a> · <a href="#combat">Combat</a> · <a href="#crafting-guide">Recipes</a> · <a href="#development">Development</a>
</p>

## Potion sharing

Combat robots use the active potions of their deployer. Wrath, Rage, Magic Power, Archery and Ammo Reservation affect compatible equipped weapons. Ironskin, Endurance, Regeneration and Obsidian Skin protect the chassis. See [combat details](docs/combat-sentinel.md#potion-effects).

The Mining Potion reduces normal drilling time by 25% without shortening water or falling-block waits. The Fishing Potion adds 15 fishing power and the Crate Potion enables the native crate bonus. Shared stations use the closest living player to the console and fishing robots use the closest living player to the fishing spot. Bonuses from different players never stack. Robots do not consume potions or store their effects.

## Multiplayer

All five robots use server-side actions in multiplayer. See the [multiplayer command guide / 联机操作说明](docs/multiplayer.md) for shared storage, equipment and mining. The window instructions below describe single-player controls.

## Meet the sentinels

| Garden Sentinel | Woodland Sentinel |
| :---: | :---: |
| ![Harvesting herbs and replanting seeds](docs/workshop/garden.gif) | ![Chopping trees and planting acorns](docs/workshop/woodland.gif) |
| Supply seeds to harvest and replant potion herbs. | Supply acorns to replace harvested trees. |
| **Mining Sentinel** | **Combat Sentinel** |
| ![Drilling through ore](docs/workshop/mining.gif) | ![Using the fallback laser](docs/workshop/combat.gif) |
| Plan tunnels and collect ore with a fleet of miners. | Choose Guard, Escort or Patrol and customize equipment. |

*Animated illustrations. Growth and movement are accelerated.*

## Getting started

Robot Assistant runs on tModLoader without any additional mods.

For your first garden or woodland, start with one folded robot.

1. Craft a Blank Robot at an anvil with 10 Iron or Lead Bars, 10 Copper or Tin Bars, 10 Wood and 1 Fallen Star. Add the specialty materials at the same anvil. The choice is permanent. Recall preserves the profession. No wire is needed.
2. Use it where the robot should work. That deployment position becomes its work-area center.
3. Talk to the robot and choose **Manage** to adjust its area and inventory.
4. Give the Garden Sentinel herb seeds, or give the Woodland Sentinel acorns. Dropping suitable items near the robot also lets it collect them.
5. Use **Recall** in the robot dialogue when you want to move it. The folded item retains its name and stored inventory.

**Manage** opens on **Work area**. Use the arrows to shift the center by one tile. The width and height show the full span, including the center. Each size button adjusts both edges by one tile. **Warehouse** opens your inventory for drag and Shift-click transfers. **Upgrades** shows repair costs, speed and storage upgrades. **Status** shows the current task, queue, health, supplies and rename button.

On **Work area**, click the Garden Sentinel's planting button to switch strategies. **Balanced** (default) chooses the least planted herb among seed types in stock, counting seedlings and mature plants in pots and planter boxes across the work area. Ties are random. Stack sizes do not affect priority. **Replant in place** reserves each harvested pot for the same herb and waits if its seeds run out. Unreserved pots use Balanced. Switching strategies or recalling clears reservations. The folded robot keeps its selected strategy.

Garden and Woodland Sentinels upgrade speed and storage independently. Fishing Sentinels upgrade storage only. Each storage level adds 20 slots (20 → 40 → 60 → 80). Each track costs 8 Iron or Lead Bars, then 10 Gold or Platinum Bars, then 10 Hellstone Bars. Both farming robots have a **Speed** button under **Manage → Upgrades**. Hover to see the next cost and click to upgrade that robot. Walking speed starts at 100% and rises to 150% (8 Iron or Lead Bars), 200% (10 Gold or Platinum Bars), then 250% (10 Hellstone Bars). Matching bars can be mixed. Upgrades use unfavorited items in your inventory and persist through recall. Patrol and travel speed increase while work animations keep their original timing.

Hover over a folded sentinel to inspect its upgrades and settings. Combat sentinels list equipped items and slot usage. Hold **Shift** to inspect stored items on combat, garden and woodland sentinels. In single player, the mining robot item shows the current world's shared fleet upgrades.

See [Gameplay guide](docs/gameplay.md) for recipes, controls, and testing notes.

<details>
<summary>Robot behavior, storage and repairs</summary>

- Deployed robots appear on the minimap, overlay map and full-screen map. Mobile robots survey visible tiles in loaded sections within an eight-tile radius as they travel. The local player map records the first solid surface along each line of sight and keeps brighter discoveries. Old routes are revealed only when revisited. Hover over a portrait to see the robot's name or the miner's name (single player also shows its number and status). Overlapping portraits list all robots under the pointer. The four portraits in `Content/Robots/Shared/RobotMapHeads.png` can be rebuilt with `node tools/draw_map_heads.cjs`.
- **Garden Sentinel** harvests mature potion herbs, clears unwanted planter growth, plants supplied seeds, and collects nearby supplies.
- **Woodland Sentinel** chops forest and Hallow trees, collects Wood, Pearlwood and acorns, and replants supplied acorns on suitable ground. It preserves Hallowed Grass. It clears grass only on the tile where it is about to plant a sapling.
- The robots have distinct pixel artwork and idle, movement and work animations: Garden uses copper/verdigris with a mint lens, while Woodland uses iron/wood with an amber lens. See [Robot animation](docs/robot-animation.md) for art provenance and timing.
- A separate world registry protects deployed Garden, Woodland and Fishing Sentinels. It records each deployment ID, position, work area, upgrades, repair state and inventory. The server or single-player world restores missing robots, retries when NPC slots are full, and removes the record on successful recall. Look for `[RobotRegistry]` in the log. This protection starts when the updated mod loads a robot. It cannot reconstruct robots already absent from both records or repair a lost world file.
- Garden Sentinels fly between rows through platforms. Solid floors require an opening at least two tiles wide. The planner checks the robot's full body and searches up to five tiles beyond the work area for detours. Use **Manage** to move or resize the blue rectangle to include the bases of both rows. Reachable pots and planter boxes are green. Red marks inaccessible planters and spaces. Terrain changes refresh the preview automatically. The color key appears below the controls.
- With Garden or Woodland Sentinel **Manage** open, walk or fly to inspect the work area beyond the screen. The selected overlay remains visible at a distance. With single-player Auto Pause enabled, the inventory starts closed so you can move. Press Esc or click Close to finish. Renaming temporarily captures keyboard input.
- Each robot has a persistent name and a 20–80 slot inventory. Recalling it preserves both in folded form.
- Both robots start repairing 10 seconds after taking damage and recover 1% of maximum HP per second. Below 20% HP they pause work until they recover to 20%.
- Click the health bar under **Manage → Upgrades** to spend one unfavorited Iron or Lead Bar from your backpack and restore 25% HP (rounded up). Recall preserves HP.
- A lethal hit disables the Garden or Woodland Sentinel in place for 60 seconds. It stays on the map, keeps its inventory and work area, and cannot take more damage during the rebuild. Each unfavorited Iron or Lead Bar used via **Manage** cuts 15 seconds off the timer. At full repair it rescans if automation was enabled. Saving retains the countdown. Manual recall pauses the countdown until redeployment, which sets a new work center as usual. Damage shutdown, manual repair, recovery and recall are logged even with debug logging off.
- The **Manage** panel lets you inspect inventory, move and resize the work area, rename the robot, and show the work-area overlay.
- Mod Configuration controls scan frequency, default work radii, debug logging, and default work-area visibility.

</details>

<details>
<summary>Navigation</summary>

## Fishing

**Single player** · The crafting pole and three worms start in the tackle slots. Deploy on shore. Open **Manage → Tackle** and drag or Shift-click a pole and bait into the dedicated slots. One pole and five bait stacks fit separately from the 20–80 cargo slots. Leave one cargo slot free. Fishing continues while Manage is open. With Auto Pause enabled the warehouse opens in live view. Use Inventory to transfer items, then close the player inventory to resume the world. A simulated angler uses the game renderer for the line, float and catch during retrieval. The rod follows the mechanical claw and the line attachment returned by the game. Positional sounds mark the cast, water entry, bite, retrieval and storage. No upgrades are needed to fish. Bait is used from left to right. Truffle Worms cannot be equipped. **Status** shows the effective fishing power, pool size and latest catch. Recall keeps the supplies and catches. The anglerfish chassis has its own 36-frame atlas, folded item and map portrait. Its lure flashes coral when a fish bites, and the reel turns as the arm lifts the rod. Run `py -3 tools/draw_fishing_art.py` with Pillow to regenerate the three sprites from the wrist poses in FishingAnimation.cs.

**Warehouse → Take all** transfers items from all pages without removing tackle. **Tackle → Unequip all** returns only the pole and bait. Anything that does not fit stays in its original slot. Older deployed and folded sentinels automatically move the first rod and up to five usable bait stacks into equipment when loaded. Extra supplies remain in cargo.

**Manage → Upgrades** expands the warehouse from 20 to 40, 60 and 80 slots. Each upgrade adds a page of 20 slots. The three costs are 8 Iron/Lead Bars, 10 Gold/Platinum Bars and 10 Hellstone Bars, taken from unfavorited stacks in your inventory. Use the arrows in Warehouse to change pages. All pages are available for fishing, and recall preserves capacity and contents.

The robot selects the nearest reachable liquid surface within 20 tiles horizontally and 12 vertically. It checks an arcing cast over pier edges as well as a direct path. A blocked cast has its own status message. It waits when the pond has fewer than 75 effective tiles, when supplies run out or when all unlocked slots are occupied. Honey counts 1.5 times. Lava needs a compatible pole or bait. Shimmer is excluded. Status shows current fishing power. The Fishing power tab breaks down rod and bait, multiplicative weather, time and lunar effects, other changes from GetFishingConditions, chum (+11/+17/+20), and points lost to pond size. It refreshes once per second before random rolls and catch-specific mod hooks. Full power normally requires 300 liquid tiles, fewer at high altitude. The actual roll uses Terraria's fishing check, including chum and fishing hooks. Fishing and Crate potions apply while active. The sentinel keeps its own tackle and luck. Bait is deducted only after the catch is stored.

The sentinel calls `Projectile.FishingCheck()` at the selected float, using a separate angler with copies of its rod and bait. Nearby tiles determine biome flags. Vanilla fish, crates and today's Angler quest fish follow the game's catch rules. The Angler must be present, the quest unfinished and the location suitable. A quest fish already in your inventory or that sentinel's warehouse prevents another copy. Turn it in yourself. Enemy rolls are released without spawning anything.

Fishing mods can participate via `ModifyFishingAttempt`, `CatchFish`, `ModifyCaughtFish`, stack and bait hooks. Mods requiring the local player, a real projectile in the world, specific player progression or a custom biome scanner may give different results. The adapter uses internal scene fields from the installed tModLoader version. If a fishing hook fails, check the client log. Use `/vjra fish` to try it with a Reinforced Fishing Pole and 50 Enchanted Nightcrawlers.

## Shared robot navigation

The four mobile robot types use a common bounded path search. A* handles fixed destinations and Dijkstra compares multiple mine jobs. Ground robots follow supported paths toward a position within working reach. They jump small steps and let game physics resolve landings. Flight checks the whole chassis on a straight route, finds a local detour when blocked and skips clear intermediate turns. The existing escort catch-up behavior remains available when no local route is found.

Miners use adjacent cells for doorways, tunnels and rope shafts. They compare walking and climbing time, keep a direct return trail and look for a cheaper path when the trail contains a detour. A blocked step can trigger a fresh search. Searches are bounded for frame time, so complex terrain can still require the existing retry or recovery behavior.

Run `py -X utf8 tools/check_robot_navigation.py` with Python and .NET 8 to check the navigation code on simulated maps.

</details>

## Mining

**Single player** · Craft a Mining Control Computer and a Folded Mining Sentinel. Place the computer on three flat blocks, connect it and deploy a miner nearby. Open **Mine controls** to preview the shaft before you start.

[Mining diagnostics](docs/mining-diagnostics.md)

Miners clear ordinary wild plants, plant debris and thorns from their path and from gaps where they need to place a platform. They stop before disturbing Plantera’s Bulbs, Queen Bee larvae or the blocks supporting them.

<details>
<summary>Set up the terminal, supply the fleet and troubleshoot excavation</summary>

Small chips and sparks mark the ore or gem block currently being drilled, including during vein tracking. Miners use Terraria's normal sounds for breaking tiles and placing blocks, ropes and torches.

For debugging, **Fast mining test** in Mining Sentinel Automation teleports miners along validated paths, checking up to 4,096 waypoints per miner per tick. Each miner can perform up to 64 work steps per tick, including drilling, laying rope and advancing the work face. Miners have unlimited standard torches, coral torches for underwater use, rope and wood platforms without drawing from inventory. Stone and wood blocks still require real supplies. Falling blocks and exposed liquids interrupt the batch so the world can update. While enabled, loading a world pauses mining until you press Start / Resume at the terminal. Progress is preserved. Turn it off after the test to restore normal speed and normal resume behavior.

Miners clear ordinary vines, flowering vines, bamboo, grass tufts, small and large piles and stalactites in the excavation path or a floor repair cell without a drilling delay. Nearby decorations alone do not block work. Removing their support can dislodge them. Drip decorations do not block nearby work. Miners gather exposed gems, mushroom plants and cattails touching the work face. They follow connected cobwebs and each kind of vine in eight directions within the mining bounds, independently of ore tracking. They cut obstructing vanilla trees, including gem trees, and recover fresh drops from the crown and hanging vines. They collect actual drops, respect protected tiles and harvest herbs growing on terrain. Miners clear dye plants and moss, reinforce falling sand roofs when possible and wait for settling. They recheck their current and next positions for fallen blocks when digging, changing jobs or returning home. Each recovery cut waits 15 ticks for more debris. After 12 clearing attempts at the same step, a miner defers the affected branch or tries to find another route home. Full miners can clear the exit and leave overflow on the ground. Remaining vanilla terrain uses normal break checks and, for unfamiliar blocks, the player's available pick power. Miners collect fresh drops from broken pots, cobwebs and herbs, including drops from removing their support. With automatic full returns enabled, miners unload and revisit overflow drops before resuming the job. Only the same live items near the break site can be recovered. Pausing or reloading clears outstanding pickup references.

With flood prevention enabled, miners leave lakes intact. More than 32 horizontally or vertically connected tiles of water, honey or lava count as a lake. Each liquid is counted separately, including cells outside the mine. Miners skip nearby ore cuts and try to reach the far side of a blocked branch through connected rope shafts. Other reachable work continues, and skipped branch gaps do not count as excavated. Use **Retry blocked routes** after clearing a path.

When the main shaft meets a lake, enable both flood prevention and rope placement for a detour. A miner starts from a cleared upper tunnel, digs a two-wide rope shaft beside the lake, then cuts back to the original shaft below it. This also works during flood repairs. The miner rejoins below the obstruction and resumes checking the old shaft without discarding deeper excavation progress. The lower levels unlock only after the landing is connected. The rope stays for travel and repairs. The depth display includes the bypassed stretch, but miners never use the lake as a passage or attempt to drain it during shaft repairs. The detour and construction progress persist on save. If a safe return to the center is unavailable, miners can extend existing side shafts below the blockage. The station also checks both sides for a dry shaft from a reachable landing, down to the mine limit where possible. The central shaft stays closed below the obstruction. Deep tunnels require an actual rope connection. The terminal shows the main shaft depth and the deepest excavated tunnel separately when the latter is deeper.

With rope placement enabled, a main shaft blocked by ore above the current drill power can also detour around the vein. Miners leave the ore intact and look for a dry route within the mine. Once the drill can mine the vein, the next available main shaft worker reopens the skipped section from above and restores the rope. Exposed ore tracking controls collection beyond the two shaft columns. A flooded or protected section waits until it is safe. The station saves both the deepest level reached and the progress of the return trip.

With rope placement enabled, miners look for dry ground between two lakes within the same 100-tile shaft interval. If at least four safe columns separate the lakes, miners try to connect the middle of that strip to a cleared tunnel one level above or below. The two-wide shaft uses real rope and stays in place for return trips. Miners can then dig both ways from the landing. If no safe connection is available, they leave the gap alone and check again as nearby tunnels open.

For thin lava flows (up to 32 of 255 liquid units per cell), miners release the job and recheck every 60 game ticks for up to 300 ticks. If the flow persists, normal sealing or lake protection applies. A protected pool that later drains is rechecked automatically.

On the way home miners check thin lava every 30 ticks for up to 300 ticks before trying another route. Dense lava triggers immediate route planning. Blocked miners retain the emergency recall fallback. Miners can brace a repeatedly collapsing tunnel roof with available building blocks, and clear sand or silt beside a small water pocket confined to an existing passage. Protected objects and lakes still take priority.

For smaller pools, miners work at the tunnel or shaft face. They pack wet passage cells with stone, line wet edges with stone or wood (stone only for lava), and place a temporary stone cap one step ahead. The normal drill reopens the passage after sealing. Wet construction steps are spaced 12 ticks apart even in fast testing. Miners check existing shaft rows for flooding, wait for miners below the leak to climb out, and repair from the first wet row down. With shaft ropes enabled they collect actual rope drops in the left shaft column, seal and reopen the passage, then replace the rope. The repair cursor persists separately from excavation progress. Only a successful seal displaces water in its own cell. Miners dismantle track segments in their path, recover their drops and treat submerged crossings like ordinary water. This breaks existing rail lines, including player-built ones. Miners recover individual platforms occupying a required seal after checking for construction supplies. Water outside the construction area follows normal game physics.

The station publishes available main shaft, tunnel and rope jobs together. Each reachable tunnel front has its own claim, material requests and obstruction record. Miners can work on separate stretches of the same branch and merge their progress when the cuts meet. Miners recover marble columns and protect Jungle Temple bricks and natural temple walls. With ropes enabled they can route the shaft around a temple. A protected altar, shadow orb, bulb or larva closes only the affected cut. A completed short shaft opens both sides of its landing. Before the last idle worker returns, the station checks the ropes and searches up to four levels above and below isolated stretches, starting with the nearest level. Each two-wide connection must be dry throughout. Completed landings can open intermediate tunnels. The station saves the full extent of each link. Each free miner searches from its current position and claims one reachable job. Walking, climbing and detours contribute to travel time. Crossing the main shaft adds a small penalty and older jobs gradually gain priority. Shaft repairs that require evacuation take precedence. Crews can still take reachable tunnel and rope jobs above the leak. When a planned shaft lacks a landing or a tunnel has no accessible work face, the station checks for a dry two-wide link from a reachable adjacent level. A worker keeps the current section until a stopping point, an obstacle or a supply shortage. Ore collection, floor repairs, lighting, falling blocks and liquid seals share the claim at the work face.

1. Craft a Mining Control Computer and at least one Folded Mining Sentinel at an Iron or Lead Anvil. Each miner accepts either an Iron Pickaxe or a Lead Pickaxe. See the [crafting guide](#crafting-guide) for quantities. For testing, `/vjra mine` gives a computer, three miners, wood, rope and torches.
2. Place the 3×5 floor terminal on three flat blocks, even before building the room. Right-click anywhere on the cabinet to check for an enclosed interior, complete background walls, an entrance (door, gate, trapdoor or boundary platform) and at least one chest in the same room. No table, chair, light or wood payment is required. The scan covers up to 8,192 interior tiles. All unlocked chests inside this room supply the fleet and receive its cargo. Locked chests and those in other rooms are excluded. Only one computer can control the fleet at a time.
3. Right-click the computer to connect it. Open **Mine controls**. You can deploy up to eight folded miners within 15 tiles of the computer before or after choosing the entrance. Before the first start the preview follows your feet, even on invalid ground. **Below room** previews the shaft entrance four tiles below the control room floor. The arrows nudge the preview one tile per click. **Follow feet** resumes tracking. A red cross indicates an invalid site and the panel explains why. Select solid ground outside the protected room, including ground level with the floor, with a clear 2×2 space above it and a walkable path with 2×2 clearance from the computer. Miners follow the route between the computer and the shaft in both directions. They step over one-tile changes in elevation, climb rope, cross platforms and open unlocked ordinary doors automatically if either side has room to swing. They try to close only doors they opened once the fleet is clear. Previewing a route never operates doors. Use **Confirm entrance** to save the position, depth and reach without starting or deploying a miner. Depth is capped at the selected site's limit. **Saved entrance** restores the saved selection after previewing another location. With no miners deployed, **Start on deployment** queues a start. You can cancel before deploying the first miner. Deployment rechecks the room and the path. Fast test mode keeps the selection but clears the queued start on world load. With miners deployed, **Start / resume** validates the preview and begins digging. Only starting work at a new entrance resets old route progress. Closing the panel discards unconfirmed location previews. Miners recheck the route during mining. Put Wood, Stone Blocks, ropes and torches directly into any connected chest. The terminal counts all usable variants together. Miners prefer regular Rope and Torches, then use other available variants from cargo or connected chests. Vine Rope, Silk Rope and Web Rope work in both main and side shafts. Throwable rope coils are excluded. All 24 vanilla torch styles retain their original appearance. Underwater placement uses only water-compatible torches (Cursed, Ichor or Coral). The panel shows combined supply counts and free slots. Start only when ready to change the terrain.
4. Adjust depth (default 120 tiles) and reach per side (default 50). The shaft is fixed at two tiles wide. Three-high tunnels start at floor depths 6, 12, 18 and continue every 6 tiles, leaving three rows of rock. Changing shaft width or layer spacing between versions resets route cursors. On resume, miners check the new layout from the entrance, traverse cleared cells and bridge missing floors when enabled. They leave old cavities outside the new paths open. With ropes enabled, two-wide shafts run from the first tunnel to the unlocked depth every 100 tiles on both sides, including an exact multiple at the outer edge. Any reachable tunnel can provide access to build upward or downward. On starting and every 60 ticks while running, miners inspect actual rope and clearance, including previously completed tunnels. They prioritize reachable gaps and defer blocked segments separately. Repair requires rope, light and a traversable approach. These also appear in the preview. Tracking starts at exposed ore and follows connected ore in eight directions within mining bounds. The drill rechecks its path through the vein. Loading a world does not rescan finished tunnels. The default total width is 102 tiles. The draggable panel opens at the middle right. **Mine preview** overlays the first three levels directly on world tiles. The preview opens immediately, even with no miners. The cyan fill and border cover the entire route, including open air. Blue cells mark planned excavation, red marks known obstructions and the gold cross marks the shaft. Empty spaces are left clear. The preview follows the plan and excludes ore detours. Changing depth or reach pauses work and preserves completed lengths by level and side, including sections temporarily outside a smaller plan. Moving the entrance resets this history. Older three-wide plans also pause and reset progress on upgrade. Existing terrain stays excavated. Each route has one owner. The **Live status** tab lists all miners together with cargo, progress, obstacles and retry controls.
5. Open **Mod Configuration → Mining Sentinel Automation** to change rope, automatic torch placement, floor repairs (platforms first), exposed ore tracking, collecting dirt and stone, return on missing supplies, return on full cargo and the preview. Flood prevention also defaults to on. All nine switches are enabled initially. These are client preferences for single-player worlds and replace the old world switches. Supplies are shared remotely. Each miner starts with 20 stackable slots. When a tunnel ends or is blocked, the miner follows cleared tunnels to another available job without unloading. Underground, miners compare walking and climbing time through the main shaft and connected rope shafts. A miner can start a branch at a side shaft and excavate in either direction. For example, with a reach of 220, it can descend at 200 and clear the last 20 tiles before heading inward. Outlying stretches are saved separately until they connect to the center. The terminal counts all completed columns on that side. If a rope disappears during a transfer, the miner replans. Miners salvage extra torches on the active work face, keeping existing lights at planned positions when lighting is enabled. While underground, miners also pick up visible loose items within three tiles inside the mining bounds, including fallen torches and items dropped by players after their pickup delay. The dirt and stone filter still applies. Miners do not make dedicated cleanup trips. Light sources are required at most 24 tiles apart along each passage. Main and side shafts can use lights along unobstructed rows of the nearest landing. If the shaft lacks a mount, miners also try nearby dry spots on that landing. If no mount is available, adding a light within range clears the lighting block on the next one-second check. A miner can use a carried torch while preparing a mounting point, but only advances after checking a fixed light. Missing torches defer the affected route until restocked or manually lit. With automatic placement disabled, provide lighting yourself. Miners first try existing mounts, including platforms. If necessary, they recover a platform blocking a torch or spend a Stone Block to build a support below a branch or beside a shaft, keeping travel lanes open. If no safe mount exists, add a light and retry the route. Previously completed passages are not retroactively relit. Missing rope or building material defers the affected route and frees the miner for other work. Restocking automatically makes deferred routes eligible again while mining is running. When no other job is available, miners return home by default or wait on site if return on missing supplies is disabled. The terminal lists routes waiting for materials separately from local obstructions such as locked storage or lava. Miners merge stacks across chests before using empty slots. If the chests fill up, miners retain excess cargo and retry automatically. Old depot stacks migrate into the chests as space becomes available. Packing the computer returns any remaining legacy stacks without emptying chests. Parked miners can unload even during the fast test pause after loading a world. Right-click a miner and choose **Pack this miner** with one free inventory slot. The miner deposits cargo across all connected unlocked chests first. Anything that does not fit stays inside the folded miner in your inventory. Its tooltip shows the remaining stack count. Deployment retries delivery and restores the remainder to the miner. If the new station has a lower cargo capacity, free enough chest slots to accept the excess before deploying. Other miners keep working. Packing the last miner pauses the fleet. You can then pack the computer at the terminal. The shelter remains.

With **Seal water, honey and lava** enabled, miners seal small lava pools with stone only, one cell at a time. They avoid larger lava pools using the same detours as for water. They leave surrounding pools intact. Turning the option off keeps the lava and honey exclusion zones. Miners skip wet off-route ore. For small water trickles behind a miner (up to 32/255 per cell), the miner waits up to five seconds before deferring the route. Larger flows, lava behind the miner, protected tiles or a persistent leak can still stop work.

Multiple miners can build and repair separate rope segments at the same time. A crew reserves both shaft columns for the segment and can follow a continuous gap across levels if the next segment is free. Branch crews yield at occupied crossings. Once a landing is open, newly reachable work can be claimed from either side. The main shaft miner places its own rope.

Mining can reach the Underworld. The terminal calculates maximum depth from the entrance and leaves the bottom 10 playable rows untouched, above the player's lower movement limit. An over-deep saved plan is shortened and paused on load. Existing excavations remain open. The same limit applies to side shafts, ore tracking, floor repairs and liquid seals. If sealing would enter the buffer, a shaft with a solid two-tile floor above the liquid finishes one row early. The rope inspection respects that floor.

For the outermost right shaft, miners can place a stone torch support in an empty, dry cell one tile outside the plan. The torch remains inside. Persistent small seeps in a rope shaft trigger a retreat and physical resealing attempt after a five-second wait. The terminal distinguishes locked or busy chests, missing inventory data, incomplete structures and denied removal.

At the outer edge, a miner may place a permanent stone seal in a wet cell directly beside the mine. It may clear a small pile, stalactite, cattail, seaweed or ordinary plant occupying that seal. This one-tile allowance excludes corners, wires, actuators and protected cells. Normal digging and travel stay inside the mine. When sealing lava around a salvageable multi-tile object, the miner checks the entire object inside the mine before removing it once and collecting its drops. Sealing then resumes one cell at a time.

Miners check the proposed work face for light before accepting a job and reserve a torch from the available stock during a dark approach. Restocking allows immediate reconsideration at the next dispatch. Without torches they periodically check for manual lighting. If a protected altar splits a branch, miners try to reach the other side through connected shafts. The protected gap stays visible and does not count as mined.

At a wet sand or silt roof and around exposed ore, miners seal individual liquid edges with stone before cutting. They leave cleared passages open. An unsafe optional ore cut can be reconsidered on a later scan after 600 ticks or as soon as the water recedes. In a flooded rope shaft a miner can back up along an intact rope within the current segment to seal and reopen the wet row. Persistent inflow or a missing escape path can still stop the job.

Miners harvest copper, silver, gold and platinum coin piles and store the actual drops. Vines, cobwebs and long moss in the open column no longer trigger shaft repair trips. Miners collect them in passing. Torch placement searches up to six tiles back along the open passage, including a shaft floor mount if no wall fits. Fixed lighting remains mandatory.

Dispatch and path searches share work across game updates. A blocked liquid repair keeps the damaged main shaft closed while miners can take connected rope shafts to deeper jobs. When the dock has no reachable work, **Live status** distinguishes completion, temporary obstructions and protected areas. Miners check for changes in batches and retry automatically. Use the retry button to request an immediate review.

The draggable terminal has four tabs. **Mining setup** contains the mine plan and entrance controls. **Warehouse** opens your inventory for supply transfers. **Upgrades** shows current and next levels for the drill, mobility and cargo, plus available bars. Each row shows its upgrade benefits directly. The drill row shows pickaxe power and the ores unlocked by the next upgrade. **Live status** shows the crew and blocked routes. Start and pause stay accessible on every tab. The first four supply rows reserve eight stacks each of placeable torches, ropes, stone materials and wood. Shift-click to deposit or withdraw, or use **Import from chests** to transfer eligible stacks once. Favorites and overflow stay in place. Existing worlds start with an empty reserve. Chest **Loot All** leaves the reserve untouched. Miners use their cargo first, then this shared reserve, then linked room chests. The sixth row stores eight stacks of platforms, including vanilla styles and compatible mod platforms. The fifth row accepts manually deposited Golden Keys and Shadow Keys only. A Golden Key is spent on a successful unlock. Shadow Keys are reusable. Supplying the missing key lets a running fleet retry that chest. Each row counts reserved items only. The **Live status** totals include linked chests. Miners unload ore in room chests. The reserve is saved with the world and survives mining and reconnecting the terminal. Packing the computer through the controls returns its supplies to the player.

Hover each supply category to check compatibility. Within each source, miners prefer stone materials to wood and basic blocks to variants. They place the actual block and style consumed. For new bridges and floor repairs, miners check cargo, the reserve and all linked chests for platforms before using any solid blocks. If there is no usable platform they fall back to stone or wood. Existing solid floors stay in place. Roof supports and ordinary water side walls require solid stone or wood. Temporary plugs, lava seals, boundary seals and torch supports require stone materials. Keep decorative stock you want to preserve outside linked room chests.

- Stone materials include Stone, Gray Brick, Stone Slab, Granite, Marble, Smooth Granite, Smooth Marble, Sandstone, Smooth Sandstone, Sandstone Brick and Sandstone Slab.
- Wood includes regular, Boreal, Palm, Ash, Dynasty and Spooky Wood, Rich Mahogany, Ebonwood, Shadewood and Pearlwood.

When the mouse points at a terminal within reach, it takes priority over other Sentinel types. Click directly on a parked miner to interact with it. Removing or locking the last available chest or breaking the room pauses mining. Repair the room and resume manually. If the computer is mined, place it again and right-click to reconnect the existing fleet to the chests in that room. Older automatic shelters return the computer as an item at the old station on upgrade. Existing 2×2 desks still work. Mine and replace one to upgrade it to the larger cabinet.

Shrinking the mine preserves return access through previously excavated tunnels and existing rope shafts. Outside the new limits, returning miners can clear safe falling blocks only in their current or next two-by-two footprint. When passage fails, the miner releases the job for ten seconds and looks for another reachable task if it has cargo space. If movement fails six times without completing a step, the miner is recalled to the dock with its inventory for normal unloading.

Miners walk to the shaft, climb down it, work from the last cleared cell and return via open passages to unload. The three fleet upgrades are independent and persist per world, even after packing the computer. Each track costs 8 Iron/Lead Bars for level II, 10 Gold/Platinum Bars for level III and 10 Hellstone Bars for level IV. All fleet upgrades use bars from your backpack first, then linked room chests. Favorite items are skipped. Mix either metal in a pair. Drill time averages 45, 27.5, 15 and 7.5 ticks per tile. Walking speeds are 3.2, 4.8, 6.4 and 8 pixels per tick. Climbing speeds are 2.5, 3.75, 5 and 6.25 pixels per tick. Each miner starts with 20 slots and gains 20 per level. At level IV each miner has 80 slots.

**Mining Sentinel Automation → Background mining log** is enabled by default. Filter `client.log` for `[Mining]` to inspect assignments, timing, returns and obstacles. Frequent tile events are sampled. Look for `dispatch-rest` for a summary of unfinished routes and `log-summary` for suppressed events. This setting sends no chat messages. It works independently of **Enable debug logging** and **Fast mining test**. See [Mining diagnostics (Chinese)](docs/mining-diagnostics.md). Ore tracking uses the fleet drill level, independently of the player's pickaxe. Each level includes the previous levels.

| Drill | Pickaxe power | Newly available ores and gems |
| --- | --- | --- |
| I | 45% | Copper, Tin, Iron, Lead, Silver, Tungsten, Gold, Platinum, natural gems, amber and sturdy fossils |
| II | 65% | Demonite, Crimtane, Meteorite and Hellstone |
| III | 110% | Cobalt, Palladium, Mythril and Orichalcum |
| IV | 225% | Adamantite, Titanium, Chlorophyte and placed Luminite |

Miners follow mod tiles registered in `TileID.Sets.Ore`, respect `ModTile.MinPick` and tile break restrictions, and collect actual drops. They skip veins that exceed the drill's power. Ore blocking a passage leaves an unmined gap. Miners try another accessible face and retry blocked routes after a sufficient upgrade. Upgrading does not rescan completed tunnels. Filter the background log for `ore-skip` to see coordinates, tile type, drill power and the required power.

Miners dismantle ordinary wood, beams, tombstones, statues and furnishings in the path, including player-built structures. They announce unlocked chests, transfer one live stack at a time and break the empty chest for collection. Full cargo triggers unloading when enabled. Remaining stacks stay in the original chest. Miners dismantle vanilla mechanisms, pressure plates, explosives and boulders encountered during excavation. They remove wires and actuators from passage cells, including player wiring, and collect actual drops. This can break circuits. A touching 2×2 boulder may extend beyond the side boundary. The control room, locks without matching keys, busy storage and unsupported tile entities remain protected. Retry skips unchanged structural obstacles. Click it again within four seconds for a forced retry. The terminal cycles through blocked sites every four seconds. Unsupported blocks, lava and other obstructions can stop individual routes. Inspect the reported tile and retry after clearing it. Ordinary placed soil, stone and ore can be mined too. Settings, inventories and route progress persist in the world. When loading a running mine, miners resume at their saved positions with their current routes, drill progress, transfer paths and return trips. Fast test mode holds them in place until you press Start. Paused fleets continue returning to base. Older saves without position data start at the control room once. Invalid paths or a changed layout fall back to the control room with cargo intact.

</details>

## Combat

**Single player** · Deploy a folded chassis and open **Manage** to equip your companion. If it has no usable weapon, it can still fire a short laser burst.

[Combat guide](docs/combat-sentinel.md)

<details>
<summary>Equipment, modes, durability and test commands</summary>

Deploy one folded chassis per sentinel. Multiple units can coexist, each with independent equipment, durability, settings and recall. Repeated deployments use nearby open positions. If no spot fits, move to a more open area and try again. The chassis stays in your inventory. Groups of escorts reserve distinct positions around the player, with three tiles between adjacent slots in open space. They switch to a vertical line in narrow shafts and hold back when slots run out. Guard and Patrol units keep their individual anchors and steer apart when close.

All three models face forward at rest with a scanning visor. They turn through four intermediate angles to face travel or combat, lean into flight and pulse on attack. After losing their target they retract their weapons and turn forward once settled. MK-III uses independent upper and lower arms. Each tracks its own target and attack timing. With two usable weapons, the shorter-range melee weapon drives pursuit regardless of slot, within the current mode's leash. The other arm prefers a different attackable enemy, but both can focus a lone target or a boss in Boss priority. A ranged weapon with no matching ammunition reserves no target.

Chip upgrades retain earlier abilities. Each tooltip shows the total bonus at its level. Fire Control II and III both remove chassis spread, predict movement and grant 10 percentage points of critical chance. MK-II and MK-III also predict movement by default.

Supply I, II and III grant an extra 20%, 35% and 50% chance to conserve ammo. When equipped ammo runs out, Supply II and III load the first compatible unfavorited stack from the robot’s backpack into an empty unlocked ammo slot on the next successful shot. Supply III also fires directly from the backpack when every unlocked slot holds another ammo type. Neither pulls from players or chests.

Base durability is 600 / 1,040 / 1,600 for MK-I / II / III. Equip one armor chip to increase maximum durability and reduce incoming damage. Alloy, Deflector and Nanorepair add 40%, 80% and 120% durability and subtract 12, 24 and 35 damage per hit respectively, with a minimum of 1 damage. Chassis upgrades alone do not increase damage reduction.

Select **Escort** in **Manage** to follow the player. Guard remains the default. The robot hovers near shoulder height at rest and looks for space in narrow tunnels. Escorts returning to their slot and guards returning to their anchor fly directly toward it and brake on approach. Hover animation is visual only. Moving slots, obstacles and nearby robots can still change the route. It changes sides only after sustained movement in the opposite direction. If blocked for about 0.3 seconds without a usable detour it can briefly cross terrain without attacking. Beyond 30 tiles it teleports to a clear spot near the player when one is available.

When no enemy is targeted, Patrol matches the farming robots' walking pace. Right-clicking the Sentinel holds it in place throughout dialogue and management. It resumes when you close the interaction.

The blue **Manage** window uses the same draggable title bar as the Garden and Woodland windows. Drag it to keep your inventory visible. The top bar shows durability. **Equipment** groups weapons, ammo and chips. **Combat settings** lets you select mode and target priority, move the anchor and adjust patrol range. **Upgrades** lists slot capacity, kit availability and the next recipe. Status and Recall remain visible across all four tabs. Slots marked × unlock with chassis upgrades. Use **Close** or Esc to leave the panel.

Open **Backpack** to Shift-click items into or out of the 20 onboard slots. Equip weapons and chips under **Equipment**. Matching ammo in unlocked ammo slots always takes priority. Contents survive recall and redeployment. Folded robots cannot be nested. The Sentinel accepts 21 of the 24 vanilla bullet weapons, 35 of 40 arrow weapons, 35 magic weapons and selected dart weapons and launchers that use the standard held pose and a native projectile. See [supported equipment](docs/combat-sentinel.md#supported-equipment). Older unsupported equipment stays in its slot for removal. Use the same build on every client and server.

At zero durability the Sentinel stops attacking and automatically repairs to full. A wrench taps the chassis and a countdown appears above the Sentinel and in Manage. MK-I takes 60 seconds, MK-II takes 30 seconds and MK-III takes 10 seconds. No materials are required. Folding pauses the timer and redeploying resumes it. The Sentinel only uses ammunition in its own slots.

The Combat Sentinel draws each equipped weapon over a third of a second. After losing its target and finishing its attack pose, it holds the weapon out for one second, then folds it away over half a second. A new target reverses the motion without delaying attacks.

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
| Blank Robot | 10 Iron/Lead Bars, 10 Copper/Tin Bars, 10 Wood, 1 Fallen Star |
| Folded Garden Sentinel | 1 Blank Robot, 3 Daybloom Seeds, 3 Clay Pots |
| Folded Woodland Sentinel | 1 Blank Robot, 1 Copper/Tin Axe, 10 Acorns |
| Folded Fishing Sentinel | 1 Blank Robot, 1 Wood Fishing Pole, 3 Worms |
| Mining Control Computer | 10 Iron/Lead Bars, 5 Copper/Tin Bars, 4 Glass, 1 Fallen Star |
| Folded Mining Sentinel | 1 Blank Robot, 1 Iron/Lead Pickaxe, 10 Torches |
| Folded Combat Sentinel | 1 Blank Robot, 2 Lenses |
| MK-II Retrofit | 10 Iron/Lead Bars, 4 Silver/Tungsten Bars, 2 Fallen Stars |
| MK-III Retrofit | 8 Iron/Lead Bars, 12 Gold/Platinum Bars, 4 Fallen Stars |
| Blank Chip Template | 3 Copper/Tin Bars, 2 Glass |
| Stabilizer Chip | 1 Blank Chip Template, 1 Lens |
| Predictive Fire Control Chip | 1 Stabilizer Chip, 1 Blank Chip Template, 10 Silver/Tungsten Bars, 2 gems |
| Quantum Overclock Chip | 1 Predictive Fire Control Chip, 1 Blank Chip Template, 20 Gold/Platinum Bars, 4 gems |
| Ammo Recycling Chip | 1 Blank Chip Template, either 25 Musket Balls or 25 Wooden Arrows |
| Precision Feed Chip | 1 Ammo Recycling Chip, 1 Blank Chip Template, 10 Silver/Tungsten Bars, 2 gems |
| Spatial Supply Chip | 1 Precision Feed Chip, 1 Blank Chip Template, 20 Gold/Platinum Bars, 4 gems |
| Alloy Armor Chip | 1 Blank Chip Template, 4 Iron/Lead Bars |
| Deflector Shield Chip | 1 Alloy Armor Chip, 1 Blank Chip Template, 10 Silver/Tungsten Bars, 2 gems |
| Nano Self-Repair Chip | 1 Deflector Shield Chip, 1 Blank Chip Template, 20 Gold/Platinum Bars, 4 gems |
| Sonar Scanner Chip | 1 Blank Chip Template, 5 Glowing Mushrooms |
| Spell Specialist Chip | 1 Blank Chip Template, 2 Fallen Stars |

All four pairs of basic metals are interchangeable within each pair, including in worlds with alternate ores. Every chip uses one Blank Chip Template. At the anvil combine the previous chip, one template, bars and gems. Mix any combination of Diamond, Ruby, Emerald, Sapphire, Topaz, Amethyst and Amber. Old Advanced Logic Circuits and Nano Core Matrices load as templates. Apply retrofit kits in order through **Manage** on a deployed Combat Sentinel. MK-II adds one chip slot and two ammo slots. MK-III adds one more chip slot and a second weapon slot. The folded icon and deployed chassis share the same silhouette. MK-I has a rounded copper shell, MK-II has a swept silver fin and twin blue jets, and MK-III has black and gold armor and three orange jets. Both upgraded models face their movement or target direction, with the visor at the front and the exhaust trailing behind. Upgrading keeps the current durability percentage including armor bonuses, rounded to the nearest point. A disabled robot keeps its repair progress.

</details>

## Languages

Translation files cover English, Simplified Chinese, German, Spanish, French, Italian, Polish, Brazilian Portuguese and Russian. See [Localization](docs/localization.md) before changing player-facing text.

## Development

From the [collection root](../../README.md), run `pwsh -File scripts/build.ps1 -Mod VeejaRobotAssistant`. For in-game development, link this folder to `ModSources/VeejaRobotAssistant` and use **Workshop → Develop Mods → Build + Reload** inside tModLoader during normal development.

- [Development setup](docs/development.md)
- [Five robot folders](Content/Robots/) and [architecture](docs/architecture.md)
- [Release checklist](docs/release.md)

## Project status

This is an early public release. Please report reproducible issues with your tModLoader version, whether the game was singleplayer or multiplayer, and the relevant portion of `client.log`.

## License and assets

Do not redistribute third-party assets without permission. The Workshop logo may be used only under the terms of the image-generation service and account that produced it.

The mod list uses `icon.png` (80×80) and the Workshop uses `icon_workshop.png` (512×512). The settings icon combines a transparent 120×120 subject (`tools/robot_badge.png`) with the shared 30×30 gold frame and V badge (`tools/veeja_frame.png`). Run `./tools/sync_mod_icon.ps1` on Windows to regenerate it, or add `-Check` to verify without writing files.
