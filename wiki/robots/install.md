---
title: "机器人助手安装与服务器部署"
description: "在 tModLoader 中订阅、本地安装或从源码构建机器人助手，配置联机同版本要求与多语言界面。"
---
# 机器人助手 · 安装指南

<ReleaseBadge mod="robots" />

## 创意工坊订阅 {#workshop}

1. 打开[机器人助手 Steam 创意工坊页面](https://steamcommunity.com/sharedfiles/filedetails/?id=3784389223)并点击「订阅」。
2. 启动 tModLoader，进入「创意工坊 → 管理模组」。
3. 启用 **Robot Assistant by Veeja**，点击「重新加载模组」即可进入世界制作空白机器人。

## 多人联机部署 {#multiplayer}

- 本模组需**客户端与服务端同时加载**，开服主机、独立服务端与所有加入的玩家必须使用**完全相同的版本**。
- 测试未上架的内部构建时，请核对服务端与客户端 `VeejaRobotAssistant.tmod` 的 SHA-256 校验值一致。
- 联机权限与共享命令见[多人联机与命令](./online.md)。

## 本地包与源码构建 {#source}

1. **安装 `.tmod` 包**：从 [GitHub Release](https://github.com/VeejaLiu/VeejaTerrariaMods/releases) 下载 `VeejaRobotAssistant.tmod`，在「创意工坊 → 管理模组 → 打开模组目录」放入 `Mods` 文件夹，返回列表启用并重载。
2. **从源码构建**：打开「创意工坊 → 开发模组 → 打开源码目录」，将仓库中的 `ModSources/VeejaRobotAssistant` 文件夹复制到 `ModSources` 下（保留游戏生成的 `tModLoader.targets`），点击「构建并重载」。
3. **版本优先级**：若已订阅的创意工坊版本高于本地构建，验证本地包前请先在管理列表中停用或暂时取消工坊订阅，并确认 `build.txt` 直接位于 `VeejaRobotAssistant` 目录内。

## 支持语言 {#languages}

模组界面、物品说明与机器人状态自动跟随游戏切换英语、简体中文、德语、西班牙语、法语、意大利语、波兰语、巴西葡萄牙语和俄语。联机时每位玩家按各自客户端语言查看提示，聊天命令保留英文关键字（如 `/robot status` 与 `/vjra mine status`）。

---

[使用指南](./index.md) · [常见问题](./faq.md) · [更新日志](./updates.md) · [源码与说明 · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/VeejaRobotAssistant)
