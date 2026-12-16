# Release checklist

## Before publishing

- [ ] Follow the [collection media and link checks](../../../VERSIONING.md#工坊素材与链接核对) before and after every upload. Check the separate Steam gallery, including the English recipe slide and videos, against the current Wiki and recipes.

- [ ] Update `build.txt` version and concise in-game description.
- [ ] Update `description_workshop.txt` with English first and Chinese second.
- [ ] Verify every supported localization file has all new keys and matching placeholders.
- [ ] Test all five professions: deployment, recall, inventory, rename, management, `Esc`, area movement and resizing, work overlay, pickups, and normal automation.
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
