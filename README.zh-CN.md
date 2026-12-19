# Veeja 的泰拉瑞亚模组

[English](README.md) · **简体中文** · [玩家指南](https://veejaliu.github.io/VeejaTerrariaMods/)

五个模组都能独立使用。已发布的模组在 Steam 订阅后，进入 tModLoader「创意工坊 → 管理模组」，启用并重载即可，无需安装开发工具。

| 模组 | Steam · GitHub | 安装范围 |
| --- | --- | --- |
| [![机器人](ModSources/VeejaRobotAssistant/icon_small.png) 机器人助手](ModSources/VeejaRobotAssistant/) — 种植、伐木、钓鱼、采矿和战斗 | [订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3784389223) · [v0.3.0](https://github.com/VeejaLiu/VeejaTerrariaMods/releases/tag/VeejaRobotAssistant/v0.3.0) | 客户端和服务端 |
| [![NPC](ModSources/NPCHappinessDisplay/icon_small.png) NPC 幸福度显示](ModSources/NPCHappinessDisplay/) — 查看价格和邻居影响 | [订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3857681220) · [v1.0.0](https://github.com/VeejaLiu/VeejaTerrariaMods/releases/tag/NPCHappinessDisplay/v1.0.0) | 客户端 |
| [![时钟](ModSources/KeepRunning/icon_small.png) 后台运行](ModSources/KeepRunning/) — 切换窗口时单人世界继续运行 | [订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3857684647) · [v1.0.0](https://github.com/VeejaLiu/VeejaTerrariaMods/releases/tag/KeepRunning/v1.0.0) | 客户端，仅单人 |
| [![钓鱼](ModSources/AutoFishingByVeeja/icon_small.png) 自动钓鱼](ModSources/AutoFishingByVeeja/README.zh-CN.md) — 按 K 钓鱼，自动虫网抓饵 | [订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3857187725) · [v2.0.0](https://github.com/VeejaLiu/VeejaTerrariaMods/releases/tag/AutoFishingByVeeja/v2.0.0) | 客户端和服务端 |
| [![Angler](ModSources/SuckUpAngler/icon_small.png) 舔狗渔夫](ModSources/SuckUpAngler/) — 同一天连续完成渔夫任务 | [订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3859040133) · [v1.0.0](https://github.com/VeejaLiu/VeejaTerrariaMods/releases/tag/SuckUpAngler/v1.0.0) | 客户端和服务端 |

## 本地安装

- **已有安装包** — 从「创意工坊 → 管理模组」打开模组目录，把需要的 `.tmod` 放入其中，启用并重载。
- **从源码构建** — 进入「创意工坊 → 开发模组 → 打开源码目录」，从 [ModSources](ModSources/) 复制单个模组文件夹进去。保留游戏生成的 `tModLoader.targets`，选择「构建并重载」。长期开发建议用下方的目录链接。

**自动钓鱼迁移** — 本仓库生成 `AutoFishingByVeeja.tmod`。启用前请停用旧包 `AutoAngling` 和另一款模组 `AutoFishing`。重载后检查 K 键和配置。旧自动虫网可能显示为未加载物品。联机双方需使用相同的包。

## 在 macOS、Windows 或 Linux 上开发

安装 **.NET 8 SDK** 和 tModLoader。首次打开「创意工坊 → 开发模组」以生成目标文件。建议把仓库克隆到独立工作目录，在仓库根目录执行命令。

```sh
git clone https://github.com/VeejaLiu/VeejaTerrariaMods.git
cd VeejaTerrariaMods
dotnet run --project scripts -- check
dotnet run --project scripts -- build --mod AutoFishingByVeeja
dotnet run --project scripts -- check --packages --mod AutoFishingByVeeja
```

安装包输出到 `.artifacts/Mods/`，不会替换已安装的模组或改动存档。构建和验包时都省略 `--mod ID` 即可处理全部模组。单独检查翻译可运行 `dotnet run --project scripts -- check-localization`。

机器人助手默认构建正式版。脚本加 `--dev` 可生成开发版。游戏内「构建并重载」取决于[本机启动配置](ModSources/VeejaRobotAssistant/docs/mining-diagnostics.md#游戏内构建开发版)。开发包禁止发布。

### 让游戏直接使用仓库源码

```sh
dotnet run --project scripts -- link --dry-run
dotnet run --project scripts -- link
```

添加 `--mod ID` 可只关联一个模组。macOS 和 Linux 使用符号链接，Windows 使用目录联接。工具会跳过正确链接，遇到同名实体目录会停止。迁移旧链接时，用 `--previous-root` 指定旧仓库的 **ModSources** 路径，先预览再执行。修改后在游戏里选择「构建并重载」。

### 自定义路径与检查

工具会在以下位置查找 `Terraria/tModLoader/ModSources/tModLoader.targets`。

| macOS | Windows | Linux |
| --- | --- | --- |
| `~/Library/Application Support` | `文档/My Games` | `$XDG_DATA_HOME` 或 `~/.local/share` |

可用 `--targets "/路径/ModSources/tModLoader.targets"` 或环境变量 `TMLTargets` 指定文件。语言检查使用游戏自带的 Hjson.dll（可用 `--hjson` 或 `HJSON_DLL` 指定），核对 9 种运行语言和 3 份待接入译稿。验包包含语言检查。运行 `dotnet run --project tests/tools` 可在临时目录测试命令行工具。

[开发约定](AGENTS.md) · [版本管理](VERSIONING.md) · [美术规范](branding/) · [反馈问题](https://github.com/VeejaLiu/VeejaTerrariaMods/issues)时请附模组名称、构建版本、tModLoader 版本和复现步骤。
