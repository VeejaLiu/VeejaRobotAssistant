# Workshop release guide

<p align="center">
  <img src="keep-running.gif" width="192" alt="Keep Running – No Pause on Focus Loss by Veeja animated logo">
</p>

![Illustrated comparison of vanilla pause and Keep Running – No Pause on Focus Loss by Veeja after Alt-Tab](alt-tab.gif)

Both GIFs are illustrations. The day in the comparison is accelerated for the animation.

## Listing materials

| File | Purpose |
| --- | --- |
| [icon_workshop.png](../../icon_workshop.png) | 512 × 512 static Workshop cover |
| [icon.png](../../icon.png) | 80 × 80 mod list icon |
| [icon_small.png](../../icon_small.png) | 30 × 30 text-free configuration icon |
| [keep-running.gif](keep-running.gif) | 256 × 256 animated logo for the README or gallery |
| [alt-tab.gif](alt-tab.gif) | 640 × 288 comparison for the README or gallery |
| [description.txt](../../description.txt) | Short bilingual in-game description |
| [description_workshop.txt](../../description_workshop.txt) | English and Simplified Chinese Steam BBCode |
| [release-notes.md](../../release-notes.md) | Bilingual release announcement |

## Before publishing

1. Keep the internal name `KeepRunning` and title **Keep Running – No Pause on Focus Loss by Veeja**. Check the version in `build.txt`, `changelog.txt` and the release notes.
2. Build from a clean checkout in `ModSources/KeepRunning`. Enable only Keep Running – No Pause on Focus Loss by Veeja. Confirm there is a configuration entry and that **Run in background** defaults to on.
3. Check an in-game clock with the game minimized and with another window active. Switch the option off, save, close the menu and repeat. Switch it back on without reloading. Verify Settings and inventory Auto Pause still pause the world.
4. In the tModLoader publishing screen, select **Keep Running – No Pause on Focus Loss by Veeja**. On first publication create its own Workshop entry. Check the cover, bilingual description, source link and visibility in the preview. Use the GIFs as optional gallery media where supported.
5. After publication, put the verified item URL in both README installation sections. Use that same Workshop item for future updates.

## Regenerate the artwork

The renderer draws the stopwatch, play button, lettering and landscape from scratch. The gold trim and by Veeja badge are included in the [shared branding folder](../../../../branding). The PNG icons and animated logo use the same artwork at different scales.

From this mod’s directory, use Node.js 22+ and pnpm 10.

```sh
pnpm --dir tools install --frozen-lockfile --ignore-scripts
pnpm --dir tools render
```

The renderer writes all three PNGs and both GIFs. Its JavaScript dependencies are only needed for artwork. The game build excludes the tools and promotional GIFs.
