---
title: "NPC 幸福度显示安装与客户端兼容说明"
description: "在 tModLoader 中订阅或从源码构建 NPC 幸福度显示 NPCHappinessDisplay，了解纯客户端运行、随时启停与多人联机零负担特性。"
---
# NPC 幸福度显示 · 安装指南

<ReleaseBadge mod="town" />

## 创意工坊订阅 {#workshop}

1. 打开[NPC 幸福度显示 Steam 创意工坊页面](https://steamcommunity.com/sharedfiles/filedetails/?id=3857681220)并点击「订阅」。
2. 启动 tModLoader，打开「创意工坊 → 管理模组」。
3. 启用 **NPC Happiness Display by Veeja** 并点击「重新加载模组」，无需任何额外设置即可在城镇 NPC 对话中查看折扣与邻居明细。

## 纯客户端运行与联机 {#client-only}

- 本模组为**纯客户端模组**（`side = Client`），仅在本地界面计算并展示原版幸福度明细。
- 加入多人服务器时，**服务器和其他玩家均无需安装**，也不会向角色或世界存档写入任何模组数据，可随时启用或停用。

## 本地包与源码构建 {#source}

1. **安装 `.tmod` 包**：从 [GitHub Release](https://github.com/VeejaLiu/VeejaTerrariaMods/releases) 下载 `NPCHappinessDisplay.tmod`，放入「创意工坊 → 管理模组 → 打开模组目录」的 `Mods` 文件夹，启用并重载。
2. **从源码构建**：在「创意工坊 → 开发模组 → 打开源码目录」将 `ModSources/NPCHappinessDisplay` 复制到 `ModSources` 下（保留 `tModLoader.targets`），点击「构建并重载」。

## 支持语言 {#languages}

价格倍率、群落偏好、邻居关系与拥挤提示自动跟随游戏切换英语、简体中文、德语、西班牙语、法语、意大利语、波兰语、巴西葡萄牙语和俄语。

---

[使用指南](./index.md) · [常见问题](./faq.md) · [更新日志](./updates.md) · [源码与说明 · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/NPCHappinessDisplay)
