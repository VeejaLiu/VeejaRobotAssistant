# Combat Sentinel · 战斗哨兵

Single player only. Garden and Woodland Sentinels retain their existing behavior. This feature does not publish to Steam Workshop or sync loadouts in multiplayer.

## Get started

1. At an Iron/Lead Anvil, craft **Folded Combat Sentinel** (15 iron/lead bars, 10 copper/tin bars, 2 lenses, 5 fallen stars).
2. Use it to deploy one unit. Right-click it, choose **Manage**, pick up an item from your inventory and click the appropriate slot. It pauses while the panel is open.
3. Try a basic bow and wooden arrows first. Guard is the default. Escort follows the current single-player character; Patrol covers the selected radius around the anchor. Use **Anchor here** to reset that point.
4. No reserve ammo means no fire by default. The optional emergency shot does 4 base damage and costs 3 energy. Place a charging station within 7 tiles, or use a battery from the panel. A wire repairs 25% durability and can reboot a disabled Sentinel.
5. Recall needs one free inventory slot. It does not drop the robot or its equipment into the world. A folded chassis stores exact ItemIO tags, charge, durability, tier, mode and targeting priority. Existing world-space chest bindings are cleared on deployment.

## Test commands (single player)

All Robot Assistant commands use the `/vjgs` prefix. Use `/vjgs help` to see the available choices.

- `/vjgs combat` (or `/vjgs combat kit`): folded MK-I, wooden bow, 200 wooden arrows, stabilizer chip, three batteries, one charging station and ten wires.
- `/vjgs combat robot`: folded MK-I only. Use `weapon`, `ammo`, `power`, or `chip` after `combat` to claim the bow, arrows, charging and repair supplies, or chip separately.
- `/vjgs` and `/vjgs garden` give the Garden Sentinel; `/vjgs woodland` gives the Woodland Sentinel; `/vjgs seeds` gives seeds; `/vjgs init` remains the garden/woodland test kit. Existing status, recall, and rename subcommands are unchanged.
- Deploy the combat chassis, right-click **Manage**, then put the bow in the weapon slot and arrows into an ammo slot. Combat grants require free regular inventory slots (seven for the full kit, three for power, one for other grants). They never drop items on the ground.

## Progression and compatibility

- MK-I **1 / 2 / 1**, MK-II **1 / 4 / 2**, MK-III **2 / 4 / 3** weapon/ammo/chip slots. Craft a retrofit at the hardmode anvil: MK-II after all mechanical bosses, MK-III after Golem and Martian Madness. Apply it to the deployed robot through Manage; there is no recipe that consumes an arbitrary equipped chassis. Retrofitting does not refill energy or restore damage.
- Four 3-tier chip branches plus Sonar, Solar, Melee and Spell specialists. Only one chip per upgrade branch and one copy of each function chip can be installed.
- Spatial Supply: name a world chest `VJ Ammo`, place it within 20 tiles of the anchor, then bind it explicitly from the panel. In Guard mode, and with the chest closed, limited batches of matching consumable ammo transfer from that one chest. The robot never mines or searches unbound chests for ammo.
- Regular bows/guns/dart weapons and Rocket Launcher with non-terrain-destroying Rocket I/III use matching allowed ammo. Endless Quiver and Endless Musket Pouch cost energy only. Stormbow performs a single-arrow top-down attack, not the full player pattern.
- Routine sword swings, selected spears and whips, selected boomerangs, gem staves, Water Bolt, Space Gun, Vilethorn, and basic thrown items have adapters. Robot spears/whips apply a short-range strike without player-held animation, whip tags, or summon bonuses. Boomerangs return toward the chassis with a safe projectile; Vilethorn uses its own short bolt. Some media and special attacks are deliberately simplified.
- Sonar expands acquisition radius; it does **not** phase standard bullets. Vilethorn uses a short-phase bolt with Sonar. Stormbow still needs an open firing path above the target. Leaf-green ammo can home but does not ignore solid terrain.
- Channeled weapons, summons, flails, yoyos, unreviewed scripted weapons/ammunition, and unverified alternate-fire behavior are out of scope. The implementation does not call player-only shooting hooks or promise full behavior for arbitrary modded weapons. Damage starts with the installed item and ammo, not the player's armor/accessories.

## Windows tModLoader acceptance (use a copy of the world and character)

- Open **Workshop → Develop Mods → Build + Reload**; verify no compiler errors. Deploy a basic bow plus a small first stack and a second compatible stack. Check consumption order, no fire through a wall, loss of energy only on firing plus low idle drain, and correct empty/low-charge bubble.
- Exercise all 3 modes and target selectors. Test escort catch-up into open air, and that a solid wall prevents shots/terrain traversal. Check MK-I settles without getting stuck on the surface.
- With a prefixed weapon, 2 ammo stacks and a chip installed, take the robot to zero durability near lava. Save/reload; repair; try recall with full inventory (must refuse); clear one slot, recall, save/reload and redeploy. The weapon must have the same prefix, all equipment must be present once, and no item may have been spilled.
- Retrofit with a spare folded chassis in inventory and confirm only the kit was consumed. Fill both MK-III weapons with different ammo selectors. Check mutual exclusion and that removing a capacity chip cannot create energy on reinstall.
- Compare the same fast gun and matching ammunition in MK-II and MK-III with an empty offhand: MK-III must not fire more slowly. Test again with an unloaded and then a loaded second ranged weapon. A 16-tick minimum per hand applies only while both ranged weapons have usable ammo; the single-ranged floor remains 12 ticks. Minishark saves one third of shots and Megashark one half before independent chip savings (Minishark with T1: approx. 46.7%).
- Verify the named chest supply, ammo counters, solar shade/night behavior, charging-station range and safe projectile choices. Check that explosive or channeled weapons not listed here reject cleanly and that normal crop/forest features are unchanged.
- Inspect gameplay zoom and UI scale, names in English/Simplified Chinese, weapon draw against the body (especially a diagonal native item texture), status and tier, and paused/disabled sprites. Static image checks cannot confirm live UI or combat behavior.

For a quick repository-only check, run `python tools/check_combat_assets.py` with
Pillow installed. It validates logical pixels, frame boundaries, localization entries,
texture coverage and identical regeneration.
