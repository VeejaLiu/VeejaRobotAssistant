---
title: "舔狗渔夫安装、联机与旧版升级指南"
description: "在 tModLoader 中订阅或本地安装舔狗渔夫 SuckUpAngler，查看多人联机同版本要求与旧版 PopularAngler 存档迁移注意事项。"
---
# 舔狗渔夫 · 安装指南

<ReleaseBadge mod="angler" />

## 创意工坊订阅 {#workshop}

1. 打开[舔狗渔夫 Steam 创意工坊页面](https://steamcommunity.com/sharedfiles/filedetails/?id=3859040133)并点击「订阅」。
2. 启动 tModLoader，打开「创意工坊 → 管理模组」。
3. 启用 **The Suck-Up Angler（舔狗渔夫）** 并点击「重新加载模组」，进入世界与渔夫对话即可体验新台词与商店。

## 多人联机部署 {#multiplayer}

- 本模组涉及任务刷新、渔夫之证发放与商店交易，需**服务端与所有客户端同时启用相同版本**。
-「连续发布任务」属于服务端配置，由主机或管理员在模组配置中保存后对全服生效。

## 从旧版 PopularAngler 升级 {#migration}

- 若此前测试过早期内部包 `PopularAngler`，切换前请先备份角色与世界存档，并尽量花完旧版渔夫之证（更改内部 ID 为 `SuckUpAngler` 后旧物品可能显示为未加载物品）。
- 在管理列表中先停用 `PopularAngler`，再启用 `SuckUpAngler` 并重新加载。

## 本地包与源码构建 {#source}

1. **安装 `.tmod` 包**：从 [GitHub Release](https://github.com/VeejaLiu/VeejaTerrariaMods/releases) 下载 `SuckUpAngler.tmod`，放入「创意工坊 → 管理模组 → 打开模组目录」的 `Mods` 文件夹，启用并重载。
2. **从源码构建**：在「创意工坊 → 开发模组 → 打开源码目录」将 `ModSources/SuckUpAngler` 复制到 `ModSources` 下（保留 `tModLoader.targets`），选择「构建并重载」。

## 支持语言 {#languages}

渔夫礼貌台词、尊称、渔夫之证说明与模组设置全面支持英语、简体中文、德语、西班牙语、法语、意大利语、波兰语、巴西葡萄牙语和俄语，随客户端语言自动切换。

---

[使用指南](./index.md) · [常见问题](./faq.md) · [更新日志](./updates.md) · [源码与说明 · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/SuckUpAngler)
