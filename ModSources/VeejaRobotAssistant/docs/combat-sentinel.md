# Combat Sentinel · 战斗哨兵

In multiplayer, the server manages equipment, targeting and formations. Use the [multiplayer commands](multiplayer.md) to control individual robots. The panel instructions below apply to single player.

## Get started

1. At an Iron/Lead Anvil, craft **Folded Combat Sentinel** (12 iron/lead bars, 6 copper/tin bars, 2 fallen stars).
2. Use one folded chassis per unit. Deploy more to form a group. Each unit needs a clear nearby spot. Right-click a specific unit, choose **Manage**, pick up an item from your inventory and click the appropriate slot. Only that unit pauses while the panel is open.
3. Try a basic bow and wooden arrows first. Guard is the default. Escort follows the current single-player character; Patrol covers the selected radius around the anchor. Use **Anchor here** to reset that point.
4. With no weapon or no matching ammunition for any equipped ranged weapon and no other usable weapon, the built-in laser fires automatically at visible targets closer than 12.5 tiles. The pulse resolves in one tick and fades over nine ticks. It deals 4 base damage every 70 ticks. The Sentinel runs indefinitely without charging. At zero durability it stops attacking and repairs itself to full in 60/30/10 seconds for MK-I/II/III. The wrench animation and Manage countdown indicate progress.
5. Recall needs one free inventory slot. It does not drop the robot or its equipment into the world. A folded chassis stores exact ItemIO tags, durability, tier, mode and targeting priority. Remaining repair time is preserved while folded.

## Test commands (single player)

- Use `/vjra combat robot` repeatedly and deploy several from the same position. Check separate guard anchors. Set three or more to Escort and turn around in open space, then enter a two-tile shaft. Check that the formation spreads out again when you emerge. Recall one and save/reload to verify the rest keep their own settings.

Single-player test commands use the `/vjra` prefix. Use `/vjra help` to see the available choices.

- `/vjra combat` (or `/vjra combat kit`): folded MK-I, wooden bow, 200 wooden arrows and a stabilizer chip.
- `/vjra combat robot`: folded MK-I only. Use `weapon`, `ammo`, or `chip` after `combat` to claim the bow, arrows, or chip separately.
- `/vjra` and `/vjra garden` give the Garden Sentinel; `/vjra woodland` gives the Woodland Sentinel; `/vjra seeds` gives seeds; `/vjra init` remains the garden/woodland test kit. Existing status, recall, and rename subcommands are unchanged.
- Deploy the combat chassis, right-click **Manage**, then put the bow in the weapon slot and arrows into an ammo slot. Combat grants require free regular inventory slots (four for the full kit, one for other grants). They never drop items on the ground.

## Progression and compatibility

- Craft one Blank Chip Template from 3 Copper or Tin Bars and 2 Glass at an Iron or Lead Anvil. Each upgrade takes the previous chip and one template plus 10 Silver/Tungsten Bars and 2 gems for II or 20 Gold/Platinum Bars and 4 gems for III. Any of the seven gems can be combined.
- MK-I **1 / 2 / 1**, MK-II **1 / 4 / 2**, MK-III **2 / 4 / 3** weapon/ammo/chip slots. Use an Iron or Lead Anvil for all combat recipes. MK-II takes 10 Iron/Lead Bars, 4 Silver/Tungsten Bars and 2 Fallen Stars. MK-III takes 8 Iron/Lead Bars, 12 Gold/Platinum Bars and 4 Fallen Stars. Apply each retrofit in order through **Manage** on the deployed robot. Retrofitting keeps equipment, the current durability percentage and repair progress.
- Three 3-tier chip branches plus Sonar and Spell specialists. Only one chip per upgrade branch and one copy of each function chip can be installed.
- Ammo Recycling, Precision Feed and Spatial Supply give 20%, 35% and 50% extra ammo conservation respectively. All models check every unlocked ammo slot first. Precision Feed and Spatial Supply load the first matching unfavorited onboard reserve stack into an empty slot on a successful shot. Spatial Supply can also draw directly from reserves when all unlocked slots hold other ammo.
- The **Backpack** tab holds 20 spare items across all tiers. Shift-click to store or retrieve. Only equipped weapons and chips are active. Supply II and III can use backpack ammunition. Backpacks retain slot order through recall and world saves.

## Supported equipment

The combat robot accepts only vanilla items with a standard Shoot pose and one or more direct native projectiles. The robot aims and extends its own arms. Terraria draws the item texture and handles the projectile's movement, appearance and effects. The robot retains its own cadence, damage scaling and chip bonuses.

| Group | Accepted items |
| --- | --- |
| Bows | Wooden, Boreal Wood, Palm Wood, Rich Mahogany, Ebonwood, Shadewood, Pearlwood, Ash Wood, Copper, Tin, Iron, Lead, Silver, Tungsten, Gold, Platinum, Demon and Tendon |
| Special bows | Molten Fury, Marrow, Ice Bow, Pulse Bow, Shadowflame Bow, The Bee’s Knees, Hellwing Bow, Tsunami and Aerial Bane |
| Repeaters | Cobalt, Palladium, Mythril, Orichalcum, Adamantite, Titanium, Hallowed and Chlorophyte Shotbow |
| Guns | Flintlock Pistol, Musket, The Undertaker, Handgun, Minishark, Megashark, Phoenix Blaster, Red Ryder, Revolver, Sniper Rifle, Venus Magnum, Uzi, Chain Gun, Gatligator, S.D.M.G. and Pew-matic Horn |
| Shotguns | Boomstick, Shotgun, Tactical Shotgun, Quad-Barrel Shotgun and Onyx Blaster |
| Dart weapons | Blowpipe, Blowgun, Dart Pistol and Dart Rifle |
| Dedicated ammo | Candy Corn Rifle with Candy Corn, Stake Launcher with Stakes, Jack 'O Lantern Launcher with Explosive Jack 'O Lanterns |
| Magic | Seven gem staves, Water Bolt, Space Gun, Laser Rifle, Heat Ray, Gray and Orange Zapinators, Demon Scythe, Cursed Flames, Unholy Trident, Book of Skulls, Leaf Blower, Shadowbeam Staff, Spectre Staff, Inferno Fork, Razorblade Typhoon, Crystal Serpent, Thunder Zapper, Staff of Earth, Crystal Storm, Frost Staff, Bee Gun, Wasp Gun, Poison Staff, Venom Staff, Bat Scepter, Razorpine, Bubble Gun and Nebula Arcanum |
| Arrows | Wooden, Flaming, Frostburn, Unholy, Jester's, Cursed, Ichor, Venom, Chlorophyte, Bone, Shimmer, Holy, Hellfire and Luminite Arrows, Endless Quiver |
| Bullets | Musket Balls, Silver, Tungsten, Cursed, Ichor, Venom, High Velocity, Chlorophyte, Party, Nano, Golden, Crystal, Luminite and Exploding Bullets, Meteor Shot, Endless Musket Pouch |
| Darts | Seeds, Poison, Crystal, Cursed and Ichor Darts |

Molten Fury lights wooden arrows, including those from the Endless Quiver. Other arrows retain their own projectile. Marrow, Ice Bow, Pulse Bow and Shadowflame Bow always fire their signature projectile. Sniper Rifle, Venus Magnum and Uzi convert ordinary musket ball projectiles to high velocity bullets.

The robot accepts standard single-use vanilla bullet weapons. It controls spread and shot count, including the Onyx Blaster's extra Black Bolt. Every volley makes one ammo consumption roll. Three guns remain unsupported because they require a timed burst (Clockwork Assault Rifle), cursor-directed bubbles (Xenopopper) or a sustained player-held projectile (Vortex Beater).

The Bee’s Knees and Hellwing Bow transform wooden arrows, including endless ones. Chlorophyte Shotbow and Tsunami consume at most one arrow per volley and suppress arrow recovery. Aerial Bane fires six native arrows. Channeling, cursor placement and timed bursts are excluded.

Melee, yoyos, flails, thrown items, summoning, scripted attacks and modded equipment are disabled. No generic bolt substitutes for unsupported effects. Sonar increases scan range while requiring line of sight. The built-in emergency pulse remains available when unarmed or out of ammunition.

Older equipment and the retired Melee Specialist Chip stay in saved slots for removal. The chip has no effect or crafting recipe. The archived development build 0.2.2 gallery describes the previous experimental implementation.

## Potion effects

While the deployer is alive, Wrath adds 10% damage, Magic Power adds 20% magic damage, and Rage adds 10 percentage points of critical chance. Archery multiplies arrow and stake damage by 1.1 and raises speeds below 20 by up to 20%, capped at 20. Ammo Reservation adds an independent 20% conservation chance per volley. The emergency pulse keeps its base stats.

Ironskin adds 8 points of flat protection. Endurance reduces the remaining durability loss by 10%, with a minimum loss of one. Regeneration restores two durability per second even during combat. Obsidian Skin prevents lava contact damage. Disabled robots still complete the normal repair timer. A nearby player cannot supply buffs to an absent deployer's combat robot.

## Windows tModLoader acceptance (use a copy of the world and character)

- Open **Workshop → Develop Mods → Build + Reload**; verify no compiler errors. Deploy a basic bow plus a small first stack and a second compatible stack. Check consumption order, no fire through a wall, and the correct empty-ammo bubble.
- Exercise all 3 modes and target selectors. Test Escort at shoulder height, down a two-tile shaft, through a low tunnel and after a teleport beyond 30 tiles. Check that a blocked escort briefly crosses terrain without attacking and resumes collision in open space. Guard and Patrol should still respect walls. Check MK-I settles without getting stuck on the surface.
- With a prefixed weapon, 2 ammo stacks and a chip installed, take the robot to zero durability near lava. Save/reload and check that timed repair continues near hazards. Then try recall with full inventory (must refuse); clear one slot, recall, save/reload and redeploy. The weapon must have the same prefix, all equipment must be present once, and no item may have been spilled.
- Equip a bow and gem staff on MK-III. Check independent targeting and verify that running out of arrows leaves the staff active. Test Sonar with a wall between the robot and target.
- Test all 24 vanilla bullet weapons against the table above. For each accepted gun, try a stack of two Musket Balls and then an Endless Musket Pouch. With no chips, verify one ammo cost per shotgun volley, including the extra Black Bolt. Check that a prefixed Uzi converts ordinary rounds and preserves Meteor Shot.
- Compare the same fast gun and matching ammunition in MK-II and MK-III with an empty offhand: MK-III must not fire more slowly. Test again with an unloaded and then a loaded second ranged weapon. A 16-tick minimum per hand applies only while both ranged weapons have usable ammo; the single-ranged floor remains 12 ticks. Minishark saves one third of shots and S.D.M.G. two thirds. Megashark, Chain Gun and Gatligator save one half before independent chip savings (Minishark with T1: approx. 46.7%).
- Verify that unsupported items are rejected before transfer. Load a previous save with a yoyo equipped, confirm it stays inactive, and remove it. Verify the built-in pulse with both hands empty.
- Inspect gameplay zoom and UI scale, names in English/Simplified Chinese, weapon draw against the body (especially a diagonal native item texture), status and tier, and paused/disabled sprites. Static image checks cannot confirm live UI or combat behavior.

For a quick repository-only check, run `python tools/check_combat_assets.py` with
Pillow installed. It validates logical pixels, frame boundaries, localization entries,
texture coverage and identical regeneration.
