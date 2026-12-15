# Combat Sentinel · 战斗哨兵

Single player only. Garden and Woodland Sentinels retain their existing behavior. This feature does not publish to Steam Workshop or sync loadouts in multiplayer.

## Get started

1. At an Iron/Lead Anvil, craft **Folded Combat Sentinel** (12 iron/lead bars, 6 copper/tin bars, 2 fallen stars).
2. Use one folded chassis per unit. Deploy more to form a group. Each unit needs a clear nearby spot. Right-click a specific unit, choose **Manage**, pick up an item from your inventory and click the appropriate slot. Only that unit pauses while the panel is open.
3. Try a basic bow and wooden arrows first. Guard is the default. Escort follows the current single-player character; Patrol covers the selected radius around the anchor. Use **Anchor here** to reset that point.
4. With no weapon or no matching ammunition for any equipped ranged weapon and no other usable weapon, the built-in laser fires automatically at visible targets closer than 12.5 tiles. The pulse resolves in one tick and fades over nine ticks. It deals 4 base damage every 70 ticks. The Sentinel runs indefinitely without charging. At zero durability it stops attacking and repairs itself to full in 60/30/10 seconds for MK-I/II/III. The wrench animation and Manage countdown indicate progress.
5. Recall needs one free inventory slot. It does not drop the robot or its equipment into the world. A folded chassis stores exact ItemIO tags, durability, tier, mode and targeting priority. Remaining repair time is preserved while folded.

## Test commands (single player)

- Use `/vjra combat robot` repeatedly and deploy several from the same position. Check separate guard anchors. Set three or more to Escort and turn around in open space, then enter a two-tile shaft. Check that the formation spreads out again when you emerge. Recall one and save/reload to verify the rest keep their own settings.

All Robot Assistant commands use the `/vjra` prefix. Use `/vjra help` to see the available choices.

- `/vjra combat` (or `/vjra combat kit`): folded MK-I, wooden bow, 200 wooden arrows and a stabilizer chip.
- `/vjra combat robot`: folded MK-I only. Use `weapon`, `ammo`, or `chip` after `combat` to claim the bow, arrows, or chip separately.
- `/vjra` and `/vjra garden` give the Garden Sentinel; `/vjra woodland` gives the Woodland Sentinel; `/vjra seeds` gives seeds; `/vjra init` remains the garden/woodland test kit. Existing status, recall, and rename subcommands are unchanged.
- Deploy the combat chassis, right-click **Manage**, then put the bow in the weapon slot and arrows into an ammo slot. Combat grants require free regular inventory slots (four for the full kit, one for other grants). They never drop items on the ground.

## Progression and compatibility

- Craft one Blank Chip Template from 3 Copper or Tin Bars and 2 Glass at an Iron or Lead Anvil. Each upgrade takes the previous chip and one template plus 10 Silver/Tungsten Bars and 2 gems for II or 20 Gold/Platinum Bars and 4 gems for III. Any of the seven gems can be combined.
- MK-I **1 / 2 / 1**, MK-II **1 / 4 / 2**, MK-III **2 / 4 / 3** weapon/ammo/chip slots. Use an Iron or Lead Anvil for all combat recipes. MK-II takes 10 Iron/Lead Bars, 4 Silver/Tungsten Bars and 2 Fallen Stars. MK-III takes 8 Iron/Lead Bars, 12 Gold/Platinum Bars and 4 Fallen Stars. Apply each retrofit in order through **Manage** on the deployed robot. Retrofitting keeps equipment, the current durability percentage and repair progress.
- Three 3-tier chip branches plus Sonar, Melee and Spell specialists. Only one chip per upgrade branch and one copy of each function chip can be installed.
- Ammo Recycling, Precision Feed and Spatial Supply give 20%, 35% and 50% extra ammo conservation respectively. All models check every unlocked ammo slot first. Precision Feed and Spatial Supply load the first matching unfavorited onboard reserve stack into an empty slot on a successful shot. Spatial Supply can also draw directly from reserves when all unlocked slots hold other ammo.
- Weapons that consume ammo require a matching stack. Alongside arrows, bullets, darts and rockets, the robot recognizes stars, sand, gel, flares, Stynger Bolts, snowballs, candy corn, explosive pumpkins, stakes, nails and ale. Endless Quiver and Endless Musket Pouch are reusable. Special patterns such as Stormbow use one shot per activation.
- The **Backpack** tab holds 20 spare items across all tiers. Shift-click to store or retrieve. Only equipped weapons and chips are active. Supply II and III can use backpack ammunition. Backpacks retain slot order through recall and world saves.
- Flails spin up, extend and retract. Yoyos extend, hover and return. Only the swept head registers contact. A yoyo can repeat contact every 18 ticks. The server computes hits and replicates each hand's motion to clients.
- Swords follow a visible arc. Umbrellas, shortswords and spears thrust. Whips extend without summon tags. Each swing can register once per target. Boomerangs use a returning robot disc. Magic casts flash at the tip. Standard gem bolts, Water Bolt and Space Gun retain their projectile types. Vilethorn has its own short bolt.
- Sonar expands acquisition radius; it does **not** phase standard bullets. Vilethorn uses a short-phase bolt with Sonar. Stormbow still needs an open firing path above the target. Leaf-green ammo can home but does not ignore solid terrain.
- Unrecognized projectile effects use a Sentinel spark. A channeled spell fires in pulses. A projectile sword may emit a spark alongside the swing. Special effects, alternate fire and player-only hooks are not replayed. Minion and sentry summons, tools, coin spending and unknown ammo families remain unsupported. Modded items must expose a compatible damage class or recognized style.

## 0.2.2 fixed-target check

In an isolated tModLoader 2026.10.3.1 client, a temporary test scene equipped an MK-I with each accepted vanilla item and the first compatible ammo stack by item ID where needed. It assigned a stationary test NPC, invoked one attack and advanced contact and projectile updates. A pass required a decrease in target life. The gallery captures the game renderer with a test target overlay and flight markers.

| Action group | Items with a recorded hit |
| --- | ---: |
| Melee including yoyos, flails and boomerangs | 187 |
| Ranged | 92 |
| Magic | 75 |
| Thrown | 19 |
| Whip | 9 |

All 382 accepted items recorded a hit. Of these, 150 used a simplified spark for all or part of their effect. The other 46 screened candidates were unsupported, including summon and utility items. The screen excluded tools and standalone ammunition. This check does not cover movement, automatic targeting, all ammunition combinations, modded items or live multiplayer.

## Windows tModLoader acceptance (use a copy of the world and character)

- Open **Workshop → Develop Mods → Build + Reload**; verify no compiler errors. Deploy a basic bow plus a small first stack and a second compatible stack. Check consumption order, no fire through a wall, and the correct empty-ammo bubble.
- Exercise all 3 modes and target selectors. Test Escort at shoulder height, down a two-tile shaft, through a low tunnel and after a teleport beyond 30 tiles. Check that a blocked escort briefly crosses terrain without attacking and resumes collision in open space. Guard and Patrol should still respect walls. Check MK-I settles without getting stuck on the surface.
- With a prefixed weapon, 2 ammo stacks and a chip installed, take the robot to zero durability near lava. Save/reload and check that timed repair continues near hazards. Then try recall with full inventory (must refuse); clear one slot, recall, save/reload and redeploy. The weapon must have the same prefix, all equipment must be present once, and no item may have been spilled.
- Retrofit with a spare folded chassis in inventory and confirm only the kit was consumed. Equip two MK-III weapons and check independent aim and recoil against enemies on opposite sides. With only one target or Boss priority and a reachable boss, verify focus fire. Swap a sword and bow between slots and check pursuit in both orders. Verify a dry bow leaves the other arm free to attack. Check that a blocked target acquired with Sonar by Vilethorn does not divert a regular bow from a visible enemy.
- Compare the same fast gun and matching ammunition in MK-II and MK-III with an empty offhand: MK-III must not fire more slowly. Test again with an unloaded and then a loaded second ranged weapon. A 16-tick minimum per hand applies only while both ranged weapons have usable ammo; the single-ranged floor remains 12 ticks. Minishark saves one third of shots and Megashark one half before independent chip savings (Minishark with T1: approx. 46.7%).
- Check both umbrellas and a shortsword for a forward thrust. Empty the slots and check the automatic laser against a nearby target and a wall. Verify the cyan flash, impact sparks, sound, ammo counters and unchanged Vilethorn visuals. Check that unsupported summons and coin spending reject cleanly and that normal crop/forest features are unchanged.
- Inspect gameplay zoom and UI scale, names in English/Simplified Chinese, weapon draw against the body (especially a diagonal native item texture), status and tier, and paused/disabled sprites. Static image checks cannot confirm live UI or combat behavior.

For a quick repository-only check, run `python tools/check_combat_assets.py` with
Pillow installed. It validates logical pixels, frame boundaries, localization entries,
texture coverage and identical regeneration.
