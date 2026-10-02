# Robot animation

Garden uses copper, verdigris panels and a mint lens. Woodland uses iron, wood panels and an amber lens. Each has its own body, tools and exhaust, including matching folded-item art.

The current art is the approved simplified V2 style. Its source package is Library `libfile_04f516ccdf7c8191829b60fd30658b59` (`veeja-robot-animation-assets-v2.zip`). Shipped atlases, folded-item PNGs and the 80x80 icon are copied byte-for-byte from its replacement directory. Garden uses at most 12 opaque colors, Woodland 11, and the icon 9. Each idle first frame preserves the approved 48x48 image at offset (12,8); source pixels render at the existing scale. Keep the package's approved source images, manifest and assembly scripts when revising the art.

## Layout and timing

Both atlases have 80x72 cells facing right. Garden has 36 vertical frames (80x2592); Woodland has 32 (80x2304). The cell includes transparent tool clearance. It does not define the hitbox: both NPCs retain their 28x30 collision box, scale and existing ground movement. The body anchor is (29,30), drawn 30 pixels above `NPC.Bottom`; horizontal flipping also flips the anchor. The floating appearance comes from the exhaust and visual body offset.

| Robot/action | Atlas start | Frames | Tick durations |
| --- | ---: | ---: | --- |
| Garden idle | 0 | 6 | 7 each |
| Garden move | 6 | 6 | 5 each |
| Garden harvest/cleanup | 12 | 12 | 6 each |
| Garden replant | 24 | 12 | 6 each |
| Woodland idle | 0 | 6 | 8 each |
| Woodland move | 6 | 8 | 5 each |
| Woodland chop | 14 | 18 | 6,5,3,2,4,4 repeated three times |

Work ticks are zero-based at 60 Hz. Garden revalidates and performs planting once at tick 18, or harvest/cleanup once at tick 24, then completes recovery at tick 71. It still uses the existing herb rules, placement API and successful-placement seed consumption. Woodland still revalidates the tree throughout its 72-tick action and breaks the tree through vanilla logic at the end. Axe audio and wood particles align with poses at ticks 16, 40 and 64. Woodland acorn planting and weed cleanup retain their existing behavior and use the idle pose.

`RobotAnimation` maps simulation time to authored frames. `FindFrame` selects a cell; `PreDraw` draws the full body/tool/exhaust pose and suppresses the former Probe/vanilla Copper Axe rendering. Art uses binary alpha and pixel sampling. The arm/tool is a connected shoulder-rotation animation, not an independent elbow skeleton.

## Synchronization and persistence

Standard Terraria `NPC.ai` synchronization carries the work state, elapsed tick and authoritative pause flag. Start, impact, pause/resume and completion request synchronization. Clients predict only the presentation timer, clamping the final pose until completion arrives. A cue mask prevents repeated sounds/particles after timing corrections; joining mid-action does not replay previous strikes.

The job queue, world mutation and inventory remain server-authoritative. `SaveData`, `LoadData`, `SendExtraAI`, `ReceiveExtraAI`, management packets and folded-item storage formats are unchanged. Animation state is transient. Interaction/disabled pauses freeze playback; work-area changes, unreachable targets and job completion reset the action.

## Verification

Run `python3 tools/check_robot_art.py` to validate all five replacement images, dimensions, binary PNG alpha and palette limits. Compile normally using the development guide. V2 retains V1's C# behavior unchanged. V1 integration verification used a separate tModLoader save directory and disposable world, never the player's existing saves. Those earlier engine tests cover plant/harvest timing and single execution, changed-planter protection, pause/resume, chopping timing/poses, 20-slot storage, names, save/load, folded-item contents and ExtraAI readback; they are historical behavior evidence, not V2 visual validation. Client-presentation branch checks are not a live multiplayer session. V2 resource checks, timing checks, compilation and render probes have separate logs.

Before release, visually check both directions, turning, tools near different-height work targets, lighting/backgrounds and inventory icons. Listen to all three axe strikes, and test pause/dialogue, low frame rates, recall/redeploy and a live multiplayer session. Engine render probes and cloud GIFs should be labeled separately from playable-world captures.
