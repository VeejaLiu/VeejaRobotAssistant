---
title: "泰拉瑞亚 tModLoader 模组安装与重载"
description: "从本地 .tmod 文件或 GitHub 源码安装 Veeja 模组，检查目录层级、启用状态与创意工坊版本冲突。"
---
# 安装指南

四个模组可分别在 Steam 创意工坊订阅。订阅后打开「创意工坊 → 管理模组」，启用并重载。

## 游戏语言 {#languages}

四个模组会跟随游戏切换英语、简体中文、德语、西班牙语、法语、意大利语、波兰语、巴西葡萄牙语和俄语。联机时，每位玩家按自己的语言查看机器人状态和物品名称。输入命令时保留英文命令字，例如 `/robot mine status`。

## 安装模组包 {#packages}

在「创意工坊 → 管理模组」打开模组目录，把对应的 `.tmod` 放入 Mods，返回列表启用并重载。若已订阅同名模组，检查实际启用的版本。

**自动钓鱼**：当前源码包是 `AutoFishingByVeeja.tmod`。使用它时停用旧包 `AutoAngling` 和另一款 `AutoFishing`，重载后检查快捷键和配置。详见[迁移说明](./fishing/updates.md)。

## 从源码安装 {#source}

1. 下载[仓库源码](https://github.com/VeejaLiu/VeejaTerrariaMods/archive/refs/heads/main.zip)并解压。命令行构建需要 .NET 8 SDK。
2. 进入「创意工坊 → 开发模组 → 打开源码目录」。
3. 从仓库的 ModSources 复制需要的单个文件夹，例如 AutoFishingByVeeja。保留游戏生成的 tModLoader.targets。
4. 选择「构建并重载」，在管理模组中确认启用。联机请查看[机器人联机命令](./robots/online.md)与[自动钓鱼联机说明](./fishing/index.md#multiplayer)。

## 找不到模组？ {#missing-mod}

检查 build.txt 是否直接位于模组文件夹内。若订阅版比本地版新，测试本地源码前可暂时取消同名订阅。

---

[源码与说明 · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods)
