# Localization

Follow the [collection language policy](../../../AGENTS.md#全语言本地化). Keep Japanese, Korean and Traditional Chinese translations in this directory’s `localization/` subfolder until the target loader supports them.

## Runtime cultures

| Culture | File |
| --- | --- |
| English | `en-US_Mods.VeejaRobotAssistant.hjson` |
| Simplified Chinese | `zh-Hans_Mods.VeejaRobotAssistant.hjson` |
| German | `de-DE_Mods.VeejaRobotAssistant.hjson` |
| Spanish | `es-ES_Mods.VeejaRobotAssistant.hjson` |
| French | `fr-FR_Mods.VeejaRobotAssistant.hjson` |
| Italian | `it-IT_Mods.VeejaRobotAssistant.hjson` |
| Polish | `pl-PL_Mods.VeejaRobotAssistant.hjson` |
| Portuguese (Brazil) | `pt-BR_Mods.VeejaRobotAssistant.hjson` |
| Russian | `ru-RU_Mods.VeejaRobotAssistant.hjson` |

## Rules

1. Never display a hard-coded player-facing string from C#.
2. Update every runtime locale and pending translation together in the same change.
3. Keep format placeholders identical across languages: `{0}`, `{1}`, and format specifiers such as `{0:0.0}` are code, not text to translate.
4. Preserve HJSON nesting and key names. Only the values should be translated.
5. Use Terraria's established item and mechanic terminology wherever possible.

If a culture lacks a key, tModLoader safely falls back to English. That is a resilience measure, not a reason to leave a release translation incomplete. Diagnostic log text should follow the same policy as menus and notifications. New languages must be written in multi-line HJSON and validated in-game before release.
