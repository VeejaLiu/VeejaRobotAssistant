# Veeja的泰拉瑞亚 mod

[Veeja Mods Wiki · 中英文玩家指南](https://veejaliu.github.io/VeejaTerrariaMods/)

Four independent Terraria mods for tModLoader by Veeja · [English Wiki](https://veejaliu.github.io/VeejaTerrariaMods/en/)

四个可单独安装的 tModLoader 模组。点击图标查看使用说明、配置和演示。

<table>
<tr>
<td align="center" width="25%"><a href="ModSources/VeejaRobotAssistant/"><img src="ModSources/VeejaRobotAssistant/icon_workshop.png" width="176" alt="Robot Assistant by Veeja"></a></td>
<td align="center" width="25%"><a href="ModSources/NPCHappinessDisplay/"><img src="ModSources/NPCHappinessDisplay/icon_workshop.png" width="176" alt="NPC Happiness Display by Veeja"></a></td>
<td align="center" width="25%"><a href="ModSources/KeepRunning/"><img src="ModSources/KeepRunning/icon_workshop.png" width="176" alt="Keep Running – No Pause on Focus Loss by Veeja"></a></td>
<td align="center" width="25%"><a href="ModSources/AutoFishingByVeeja/README.zh-CN.md"><img src="ModSources/AutoFishingByVeeja/icon_workshop.png" width="176" alt="Auto Fishing by Veeja"></a></td>
</tr>
<tr>
<td align="center"><b>机器人助手</b><br><a href="https://veejaliu.github.io/VeejaTerrariaMods/robots.html">中文指南</a> · <a href="https://veejaliu.github.io/VeejaTerrariaMods/en/robots.html">English</a><br>种植、伐木、钓鱼、采矿和战斗</td>
<td align="center"><b>NPC 幸福度显示</b><br><a href="https://veejaliu.github.io/VeejaTerrariaMods/town.html">中文指南</a> · <a href="https://veejaliu.github.io/VeejaTerrariaMods/en/town.html">English</a><br>查看价格倍率和邻居影响</td>
<td align="center"><b>后台运行</b><br><a href="https://veejaliu.github.io/VeejaTerrariaMods/running.html">中文指南</a> · <a href="https://veejaliu.github.io/VeejaTerrariaMods/en/running.html">English</a><br>切换窗口时单人世界继续运行</td>
<td align="center"><b>自动钓鱼</b><br><a href="https://veejaliu.github.io/VeejaTerrariaMods/fishing.html">中文指南</a> · <a href="https://veejaliu.github.io/VeejaTerrariaMods/en/fishing.html">English</a><br>按 K 自动钓鱼，随身虫网自动抓饵</td>
</tr>
</table>

| 模组与说明 | 内部 ID | 安装范围 |
| --- | --- | --- |
| [Robot Assistant by Veeja](ModSources/VeejaRobotAssistant/) | `VeejaRobotAssistant` | 单人或多人，联机时服务端与客户端均需安装 |
| [NPC Happiness Display by Veeja](ModSources/NPCHappinessDisplay/) | `NPCHappinessDisplay` | 客户端 |
| [Keep Running – No Pause on Focus Loss by Veeja](ModSources/KeepRunning/) | `KeepRunning` | 客户端，仅影响单人世界 |
| [Auto Fishing by Veeja](ModSources/AutoFishingByVeeja/) · [中文说明](ModSources/AutoFishingByVeeja/README.zh-CN.md) | `AutoFishingByVeeja` | 单人或多人，联机时服务端与客户端均需安装 |

## 游戏语言

所有模组随游戏语言切换。当前 tModLoader 支持英语、简体中文、法语、德语、意大利语、西班牙语、波兰语、巴西葡萄牙语和俄语。日语、韩语和繁体中文译稿保存在各模组的 `docs/localization/` 中，等待加载器支持。新增译文经过自动翻译和部分人工校对，欢迎反馈具体界面与术语问题。

## 只安装一个模组

已有安装包时，把对应的 `.tmod` 文件放入 tModLoader 的 `Mods` 目录，在「创意工坊 → 管理模组」中启用并重载。自动钓鱼的文件名是 `AutoFishingByVeeja.tmod`。请停用旧包和其他自动钓鱼模组，重载后检查快捷键与配置。

从源码安装时，打开「创意工坊 → 开发模组 → 打开源码目录」，将本仓库 `ModSources` 下需要的**单个模组文件夹**复制进去。保留游戏生成的 `tModLoader.targets`，然后选择「构建并重载」。四个项目互相独立。

## 本地开发

机器人助手的开发入口是 [ModSources/VeejaRobotAssistant](ModSources/VeejaRobotAssistant/)。五种机器人集中在 [Content/Robots](ModSources/VeejaRobotAssistant/Content/Robots/)，详见[代码目录说明](ModSources/VeejaRobotAssistant/docs/architecture.md)。玩家按键自动钓鱼由独立的 [AutoFishingByVeeja](ModSources/AutoFishingByVeeja/) 提供。核对开发版本时请使用合集的 Git 提交号。

开发环境为 .NET 8、tModLoader 和 PowerShell 7。先运行一次 tModLoader 并打开开发模组界面。将仓库克隆到游戏目录以外的位置。

```powershell
git clone https://github.com/VeejaLiu/VeejaTerrariaMods.git
cd VeejaTerrariaMods
pwsh -File scripts/check.ps1
pwsh -File scripts/check-localization.ps1
pwsh -File scripts/build.ps1 -Mod AutoFishingByVeeja
```

语言检查使用 tModLoader 自带的 Hjson.dll，按英文基准检查键名、非空文本、参数和聊天标记。用 `TMLTargets` 指定游戏生成的目标文件，或用 `HJSON_DLL` 直接指定该程序集。运行 `scripts/check.ps1 -Packages` 时也会执行语言检查。

安装包写入 `.artifacts/Mods/`，构建脚本不会替换正在玩的模组或改动游戏存档。省略 `-Mod` 可构建全部项目。使用自定义存档位置、macOS 或 Linux 时，用 `-Targets` 指向游戏生成的 `ModSources/tModLoader.targets`，或设置环境变量 `TMLTargets`。

```powershell
pwsh -File scripts/build.ps1
pwsh -File scripts/check.ps1 -Packages
```

**Windows 游戏内开发**可用目录联接让游戏读取仓库源码。先预览，再创建。省略 `-Mod` 可连接全部项目。脚本遇到同名实体目录会停止，不会删除原有项目。macOS 和 Linux 可为所需目录创建符号链接。

```powershell
pwsh -File scripts/link.ps1 -Mod AutoFishingByVeeja -WhatIf
pwsh -File scripts/link.ps1 -Mod AutoFishingByVeeja
```

## 维护与发布

- [开发约定](AGENTS.md) 涵盖目录结构、命名、本地化、联机安全、测试及发布。
- [全语言本地化规则](AGENTS.md#全语言本地化)适用于所有现有和新增模组，区分原版翻译范围和 tModLoader 实际可加载的语言。
- [图标规范与模板](branding/) 提供金边、署名铭牌、尺寸和四个成品示例。
- [版本管理规则](VERSIONING.md)规定各模组如何按创意工坊发布记录独立升版。提交问题时请注明模组名、版本和复现步骤。

## English

Each mod builds and installs independently. Choose a project above for its English guide. To build in-game, copy only the desired directory under `ModSources` into tModLoader’s own `ModSources` folder, keep the game-generated targets file and select **Build + Reload**. To report a bug, [open an issue](https://github.com/VeejaLiu/VeejaTerrariaMods/issues) with the mod name and reproduction steps.
