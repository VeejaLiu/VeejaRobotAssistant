---
title: "泰拉瑞亚多人游戏安装与 /robot 联机命令"
description: "核对四个模组的服务端安装要求，学习查询机器人编号、共享库存、维修和召回命令。"
---
# 多人游戏

机器人助手和自动钓鱼需要服务器和所有玩家安装同一版本。NPC 幸福度显示只需客户端安装。后台运行只影响单人世界。

## 共享机器人

附近玩家可以取物、召回机器人，请在可信好友间使用。先输入 `/robot status` 查看 20 格内最近的工作或战斗机器人。将下表中的 5 换成实际编号，重新进服后要再确认。

| 命令 | 作用 |
|---|---|
| `/robot 5 area` | 切换本机工作区显示 |
| `/robot 5 put` | 存入手持物品 |
| `/robot 5 take 1` | 整组取出第 1 格，预留空位 |
| `/robot 5 repair` | 消耗材料维修 |
| `/robot 5 cargo` | 花圃、伐木或钓鱼机器人扩容 |
| `/robot 5 recall` | 召回 |

[矿站与战斗命令表](https://github.com/VeejaLiu/VeejaTerrariaMods/blob/main/ModSources/VeejaRobotAssistant/docs/multiplayer.md)

手持未收藏的镐，在采矿电脑附近用 `/robot mine pick` 装入或更换，用 `/robot mine unpick` 卸下，用 `/robot mine status` 查看镐力和速度。

---

[源码与说明 · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods)
