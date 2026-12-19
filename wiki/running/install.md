---
title: "后台运行 Keep Running 安装与启用指南"
description: "在 tModLoader 中订阅或从源码安装后台运行 KeepRunning，了解单人客户端作用范围、默认开启状态与多语言配置。"
---
# 后台运行 · 安装指南

<ReleaseBadge mod="running" />

## 创意工坊订阅 {#workshop}

1. 打开[后台运行 Steam 创意工坊页面](https://steamcommunity.com/sharedfiles/filedetails/?id=3857684647)并点击「订阅」。
2. 启动 tModLoader，打开「创意工坊 → 管理模组」。
3. 启用 **Keep Running – No Pause on Focus Loss by Veeja** 并点击「重新加载模组」，功能默认开启，进入单人世界切出窗口即可保持运转。

## 作用范围与联机兼容 {#scope}

- 本模组为**纯客户端模组**（`side = Client`），仅控制本机单人世界失去窗口焦点时是否继续模拟。
- 多人联机世界原本就由服务端持续运行，不受本模组影响；加入任何服务器都无需停用，也不会向角色或世界存档写入数据。

## 本地包与源码构建 {#source}

1. **安装 `.tmod` 包**：从 [GitHub Release](https://github.com/VeejaLiu/VeejaTerrariaMods/releases) 下载 `KeepRunning.tmod`，放入「创意工坊 → 管理模组 → 打开模组目录」下的 `Mods` 文件夹，启用并重载。
2. **从源码构建**：在「创意工坊 → 开发模组 → 打开源码目录」将 `ModSources/KeepRunning` 复制到 `ModSources` 下（保留 `tModLoader.targets`），选择「构建并重载」。

## 支持语言 {#languages}

模组配置标题与开关说明支持英语、简体中文、德语、西班牙语、法语、意大利语、波兰语、巴西葡萄牙语和俄语，随游戏语言自动切换。

---

[使用指南](./index.md) · [常见问题](./faq.md) · [更新日志](./updates.md) · [源码与说明 · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/KeepRunning)
