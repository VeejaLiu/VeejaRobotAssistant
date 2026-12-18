---
title: "泰拉瑞亚模组常见问题与故障排查"
description: "按模组整理机器人助手、自动钓鱼、NPC 幸福度显示、后台运行与多人联机的常见问题和排查方法。"
---
# 泰拉瑞亚模组常见问题与故障排查

## 机器人助手：巡卫被击毁后库存还在吗？ {#robots-destroyed-inventory}

[花圃巡卫](./robots/garden.md)和[林地巡卫](./robots/woodland.md)受致命伤害后会原地重建 60 秒，保留库存和工作区。每个未收藏的铁锭或铅锭能缩短 15 秒。

## 机器人助手：更新后采矿哨兵为什么不工作？ {#robots-mining-pickaxe}

打开[采矿控制电脑](./robots/mining.md)的「升级」页，放入一把未收藏的镐子，再点击开始。整支矿队共用这把镐，采矿药水不会加速。

## 机器人助手：战斗哨兵芯片升级时宝石能混用吗？ {#robots-combat-gems}

可以。在砧上用同系一级芯片、5 个金锭或铂金锭和 3 颗对应宝石升级。钻石可替代其中任意几颗，也可全部使用钻石。各系宝石见[战斗哨兵芯片配方](./robots/combat.md#chips)。

## 自动钓鱼：按 K 没反应怎么办？ {#fishing-hotkey}

只启用一份 Veeja 的[自动钓鱼](./fishing/index.md)，停用另一款 `AutoFishing` 后重载。检查 K 键、鱼竿和鱼饵，关闭地图与对话框，放下拖动的物品。若使用独立工作的[钓鱼哨兵](./robots/angler.md)，请在渔具页装备鱼竿。

## NPC 幸福度显示：为什么搬家后商店价格没变？ {#town-prices}

检查[住房坐标](./town/index.md)之间的距离是否小于 25 格，关闭对话再打开。如果买入价已经到 75%，继续改善邻居关系不会再降低这个比例。

## 后台运行：切换窗口后时间还在走，如何暂停？ {#running-pause}

[后台运行](./running/index.md)开启时，在单人世界先打开设置菜单，再切换窗口。

## 多人联机：朋友加入服务器也要安装模组吗？ {#multiplayer-install}

机器人助手和自动钓鱼需要服主与玩家使用相同版本。查看[机器人联机](./robots/online.md)、[自动钓鱼联机](./fishing/index.md#multiplayer)或[安装步骤](./install.md)。

---

[源码与说明 · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods)
