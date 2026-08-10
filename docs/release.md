# Release checklist

## Before publishing

- [ ] Update `build.txt` version and concise in-game description.
- [ ] Update `description_workshop.txt` with English first and Chinese second.
- [ ] Verify every supported localization file has all new keys and matching placeholders.
- [ ] Test both robots: deployment, recall, inventory, rename, management, `Esc`, area movement and resizing, work overlay, pickups, and normal automation.
- [ ] Check `client.log` for new errors.
- [ ] Build a real `.tmod` package successfully; a DLL-only build is insufficient.
- [ ] Verify the 80×80 mod icon and prepare a clear square Workshop preview image.
- [ ] Commit the release candidate and push it to GitHub.

## Workshop publication

Publish from tModLoader's mod publishing UI. Start with an unlisted or private visibility setting, attach the preview image, choose accurate tags, and write concise release notes. Install the uploaded copy in a clean test setup before switching it to public.

## Release notes template

```text
Veeja Robot Assistant vX.Y.Z

- Added:
- Changed:
- Fixed:
- Languages:
```
