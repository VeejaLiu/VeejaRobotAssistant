---
title: "自动钓鱼与自动虫网常见问题"
description: "排查自动钓鱼按 K 无反应、松露虫保护、水池格数不足与渔力惩罚、随身包虫网失效及多人联机安装问题。"
---
# 自动钓鱼 · 常见问题

## 按 K 键没有任何反应怎么办？ {#hotkey-no-response}

请先确认只启用了 **Auto Fishing by Veeja** 并已停用旧版 `AutoAngling` 与另一款 `AutoFishing`。随后检查「设置 → 控制 → 模组控制」中的 **`K`** 键绑定，确认快捷栏有鱼竿且背包有可用鱼饵，关闭全屏地图与 NPC 对话框，并放下鼠标正在拖拽的物品。

## 会不会误把松露虫当普通鱼饵用掉或被自动虫网误抓？ {#truffle-worm}

选饵顺序设为「最高饵力」或「最低饵力」时会自动跳过松露虫，不会误召猪龙鱼公爵。使用[自动虫网](./index.md#automaticbugnet)时，可将松露虫加入排除名单，排除名单始终优先于捕捉名单。

## 为什么抛竿前提示水量不足或入水后提示渔力惩罚？ {#pool-penalty}

浮漂首次入水会检测从液面垂直向下连续计算的有效液体格。不足 **75 格**的水池无法钓鱼，抛竿前就会提示当前格数与缺口；介于 **75** 到 **299 格**之间时仍可垂钓，但会按原版规则提示当前的渔力衰减比例。

## 自动虫网放在储物箱或随身包里为什么不抓小动物？ {#bag-inactive}

自动虫网需放在主背包或兼容的已携带 androLib / Vacuum Bags 钓鱼腰带内才能生效，存放在猪猪存钱罐、保险箱、护卫熔炉、虚空保险库或魔法存储中不会工作。多人联机下若随身包内的虫网未触发，请将其移回主物品栏。

## 多人联机时服务器和其他玩家也需要安装吗？ {#multiplayer-required}

需要。由于自动抛竿和自动虫网抓饵涉及服务端世界与实体结算，服务器和所有客户端必须安装相同版本的 `AutoFishingByVeeja`，具体要求见[安装指南](./install.md#multiplayer)。

---

[使用指南](./index.md) · [安装指南](./install.md) · [更新日志](./updates.md) · [源码与说明 · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/AutoFishingByVeeja)
