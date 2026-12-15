# Auto Fishing by Veeja

<p align="center">
  <img src="bobber.gif" width="240" alt="A bite pulls the float down at sunset">
</p>

The [Steam listing draft](../../description_workshop.txt) contains the English and Simplified Chinese text in BBCode. The [short description](../../description.txt) appears in tModLoader.

| Artwork | Size | Use |
| --- | --- | --- |
| [Workshop cover](../../icon_workshop.png) | 512 × 512 | Static preview |
| [Mod icon](../../icon.png) | 80 × 80 | Mod list |
| [Automatic Bug Net](../../AutomaticBugNet.png) | 64 × 64 | In-game item and catch effect |
| [Miniature](../../icon_small.png) | 30 × 30 | Configuration |
| [Animated logo](bobber.gif) | 240 × 240 | Gallery |
| [Banner](auto-fishing.gif) | 792 × 240 | README |

The animations illustrate the bite. They are drawn in pixel art and use an independent clock.

## Regenerate the art

Run from this mod’s directory with Node.js 22+ and pnpm 10. The renderer draws the lake, float, lettering and water animation and adds the [shared gold frame](../../../../branding) and by Veeja badge.

```sh
pnpm --dir tools install --frozen-lockfile --ignore-scripts
pnpm --dir tools render
```

The same command runs `tools/net.mjs` to draw the transparent purple net sprite.

## Before publishing

Build a clean copy under `ModSources/AutoAngling`. Check the K binding, cast direction with the cursor behind you, bait selection, catch messages, both timing modes and all three bait priorities. With a float in the water, pick up a stack, put it down and pick it up again. Verify the same float remains deployed until a bite. Keep the stack on the cursor through a bite and the next cast, then return it and verify its count. Check that manually reeling or switching away from the rod still stops automation.

Starting with 0.3.0, install the mod on the server and clients. Check the net recipe, default bait filter, both selection lists, exclusions and private feedback. Test with and without an optional bag. Confirm two players targeting one critter receive only one drop between them. Verify the English and Chinese listing previews, static cover and source link. Use the title **Auto Fishing by Veeja** and keep the internal ID `AutoAngling`.
