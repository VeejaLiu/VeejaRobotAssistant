---
title: "自动钓鱼 Auto Fishing 安装与旧包迁移"
description: "在 tModLoader 中订阅或从源码构建自动钓鱼 AutoFishingByVeeja，处理旧版 AutoAngling 冲突、随身包联动与联机要求。"
---
# 自动钓鱼 · 安装指南

<ReleaseBadge mod="fishing" />

## 创意工坊订阅 {#workshop}

1. 打开[自动钓鱼 Steam 创意工坊页面](https://steamcommunity.com/sharedfiles/filedetails/?id=3857187725)并点击「订阅」。
2. 启动 tModLoader，进入「创意工坊 → 管理模组」。
3. 启用 **Auto Fishing by Veeja**，点击「重新加载模组」，进入世界即可按 **`K`** 启动自动钓鱼。

## 旧包迁移与同名冲突 {#migration}

- 当前模组内部 ID 为 `AutoFishingByVeeja`。启用前请先备份存档，并在模组管理列表中**停用旧版 `AutoAngling` 以及其他同名 `AutoFishing` 模组**。
- 重新加载后前往「设置 → 控制 → 模组控制」与模组配置核对 **`K`** 键绑定及选项。
- 旧角色或箱子中由 `AutoAngling` 创建的旧自动虫网可能显示为未加载物品，请保留原物品与旧安装包备份，新制作一把[自动虫网](./index.md#automaticbugnet)即可正常抓饵。

## 多人联机与可选联动 {#multiplayer}

- 本模组需**客户端与服务端同时加载**，服务端与所有加入的玩家必须安装**相同版本**；每位玩家的 `K` 键开关、选饵顺序和虫网筛选各自独立。
- 自动兼容 **androLib** 与 **Vacuum Bags**（钓鱼腰带等随身包）；未安装上述模组时同样可独立加载运行。

## 本地包与源码构建 {#source}

1. **安装 `.tmod` 包**：从 [GitHub Release](https://github.com/VeejaLiu/VeejaTerrariaMods/releases) 下载 `AutoFishingByVeeja.tmod`，放入「创意工坊 → 管理模组 → 打开模组目录」下的 `Mods` 文件夹，启用并重载。
2. **从源码构建**：在「创意工坊 → 开发模组 → 打开源码目录」将 `ModSources/AutoFishingByVeeja` 复制到 `ModSources` 下（保留 `tModLoader.targets`），选择「构建并重载」。若工坊订阅版版本号更高，测试本地源码时先暂时取消订阅。

## 支持语言 {#languages}

界面、配置说明与渔获通知自动跟随游戏切换英语、简体中文、德语、西班牙语、法语、意大利语、波兰语、巴西葡萄牙语和俄语。渔获与水量提示默认仅本机可见。

---

[使用指南](./index.md) · [常见问题](./faq.md) · [更新日志](./updates.md) · [源码与说明 · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/AutoFishingByVeeja)
