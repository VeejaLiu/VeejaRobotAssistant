<p align="center">
  <img src="docs/workshop/keep-running.gif" width="192" alt="Gold stopwatch with a green play button">
</p>

<h1 align="center">Keep Running – No Pause on Focus Loss by Veeja</h1>

[English Wiki](https://veejaliu.github.io/VeejaTerrariaMods/en/running.html) · [中文维基](https://veejaliu.github.io/VeejaTerrariaMods/running.html)

<p align="center">Switch windows without pausing your single-player Terraria world.</p>
<p align="center">
  <a href="#getting-started">Getting started</a> · <a href="#when-does-the-game-pause">Pause rules</a> · <a href="#简体中文">简体中文</a> · <a href="#build-from-source">Build</a>
</p>

<p align="center">
  <img src="docs/workshop/alt-tab.gif" width="640" alt="After Alt-Tab, the default world stays at 08:00 while the world continues through sunset to 21:00.">
</p>

<p align="center"><em>Illustrated time lapse. The mod keeps the normal game speed.</em></p>

## Getting started

**Client-side · Single player · No other mods required**

1. Install [from source](#build-from-source) or place a built `KeepRunning.tmod` in your tModLoader `Mods` folder.
2. Open **Workshop → Manage Mods**, enable **Keep Running – No Pause on Focus Loss by Veeja** and reload mods.
3. Enter a single-player world. Close Settings and switch to another app. Check your in-game clock when you come back.

**Run in background** is on by default. To change it, open **Mod Configuration → Keep Running – No Pause on Focus Loss by Veeja → Run in background**. Save and close the menu. You can change it mid-session without reloading.

> [!WARNING]
> Enemies keep moving, too. Your character can take damage or die while you are away. Open Settings before switching windows if you want to pause.

## When does the game pause?

| While playing single player | Run in background on | Off |
| --- | --- | --- |
| Switch windows or minimize during play | World keeps running | Pauses |
| Open Settings | Pauses | Pauses |
| Open inventory with Auto Pause enabled | Pauses | Pauses |

Multiplayer, background frame limits and game speed are unchanged. The mod leaves the actual window focus state intact.

<details>
<summary>Still paused?</summary>

- Check that **Keep Running – No Pause on Focus Loss by Veeja** is enabled in Manage Mods. A local file alone does not activate the mod.
- Close the settings and configuration screens. If Auto Pause is enabled, close your inventory too.
- Disable other focus or pause mods while testing. Check `client.log` for `[KeepRunning]: Installed single-player focus pause hook.`
- If the problem persists, [open an issue](https://github.com/VeejaLiu/VeejaTerrariaMods/issues) with your tModLoader version, enabled mods, window mode and the relevant log lines.

</details>

## 简体中文

**切换窗口，世界照常运转。** 在单人游戏中按 Alt + Tab 或最小化游戏，时间照常流逝，农场也能继续工作。只需在客户端安装，无需其他模组。

1. [从源码构建](#build-from-source)，或将编译好的 `KeepRunning.tmod` 放入 tModLoader 的 `Mods` 文件夹。
2. 进入 **创意工坊 → 管理模组**，启用 **Keep Running – No Pause on Focus Loss by Veeja**，然后重载模组。
3. 进入单人世界，关闭设置，切换到其他窗口。回来后可以通过游戏内的时钟确认时间是否推进。

**模组配置 → Keep Running – No Pause on Focus Loss by Veeja → 后台运行** 默认开启。修改后保存并关闭菜单，立即生效，无需重载。关闭开关后，游戏恢复失焦暂停。

**离开窗口后，角色仍可能受伤或死亡。** 需要暂停时，请先打开游戏内设置。启用原版自动暂停后，打开背包也可以暂停。多人游戏规则保持不变。上方动图是加速示意，模组不会加快游戏时间。

## Build from source

Use .NET 8 and tModLoader for Terraria 1.4.4.9. From the [collection root](../../README.md), run the following command with PowerShell 7.

```powershell
pwsh -File scripts/build.ps1 -Mod KeepRunning
```

The package is written to `.artifacts/Mods/KeepRunning.tmod`. For in-game development, link or copy only `ModSources/KeepRunning` into tModLoader’s own `ModSources` folder and select **Build + Reload**. The [artwork guide](docs/workshop/README.md) covers the optional graphics tools.

The mod hooks the inactive single-player branch of `Main.DoUpdate`, after input cleanup and before the normal pause checks. If it cannot locate the expected instructions, it logs a warning and leaves game behavior unchanged.
