---
title: "战斗哨兵装备、护卫与巡逻配置"
description: "查看泰拉瑞亚战斗哨兵 MK-I 至 MK-III 属性、推荐配装路线、四系芯片效果与巡逻设置。"
---
# 战斗哨兵

战斗哨兵可装备武器、弹药与芯片，在基地驻守、跟随护卫或按范围巡逻作战。

<div class="recipe-card">

![折叠战斗哨兵图标](/CombatFolded.png) **[折叠战斗哨兵配方与总成本](./craft.md#combatfolded)** — 空白机器人 ×1、晶状体 ×2

</div>

## 推荐养成路线 {#progression}

1. **前期（MK-I，1 芯片槽）**：先装[装甲芯片 I](./craft.md#alloy)提升生存，减少停机。
2. **中期（MK-II，2 芯片槽）**：补装[自修芯片 I](./craft.md#repairchipi)或[供弹芯片 I](./craft.md#recycler)，兼顾续航与省弹。
3. **后期（MK-III，3 芯片槽）**：三槽配齐「装甲 II + 自修 II + 火控 II」，解锁双武器槽与暴击加成。

<RobotDemo kind="combat" />

## 部署 {#deploy}

1. 在铁砧或铅砧制作[折叠战斗哨兵](./craft.md#combatfolded)。
2. 使用折叠物品部署，右键对话打开「管理」。
3. 对话和管理期间哨兵会停在原位，关闭界面后恢复行动。

## 日常使用 {#daily-use}

1. 打开「管理 → 装备」，放入武器、弹药和芯片。
2. 带 `×` 的槽位需要升级机体后才会解锁。
3. 两个武器槽共享冷却，主槽无法攻击时副槽接替；无可用武器时会自动发射备用激光。

![战斗哨兵管理界面：装备标签以及武器、弹药与芯片槽位（黄框标出）](/ui/equipment.png)

![战斗哨兵护卫与巡逻示意（示意动画，含英文标题）](/combat.gif)

## 设置选项 {#settings}

战斗哨兵默认处于「驻守」模式。打开「管理 → 战斗设置」可切换模式与目标优先级：

| 模式 | 行为 |
| --- | --- |
| **驻守（默认）** | 守在部署位置附近攻击进入射程的敌人 |
| **护卫** | 跟随玩家移动并协助作战 |
| **巡逻** | 围绕自定义锚点巡逻，半径可设 **6–40 格** |

目标优先级可在**最近**、**最强**或**首领**之间切换。

![战斗哨兵管理界面：战斗设置标签、模式/优先级按钮及巡逻锚点与范围控制（黄框标出）](/ui/patrol.png)

战斗哨兵继承部署者身上适用于武器和机体的药水效果。详见[药水加成表](https://github.com/VeejaLiu/VeejaTerrariaMods/blob/main/ModSources/VeejaRobotAssistant/docs/combat-sentinel.md#potion-effects)。

## 升级 {#upgrades}

### 机体升级与槽位 {#chassis}

在铁砧或铅砧制作[改装套件](./craft.md#upgradeii)并保持[未收藏](./index.md#terms)，部署后在「管理 → 升级」依次使用 MK-II、MK-III 套件。升级按比例保留当前耐久与维修进度，各级基础伤害倍率均为 **80%**。

![战斗哨兵管理界面：升级标签与改装套件升级按钮（黄框标出）](/ui/upgrade.png)

<!-- specs:combat-chassis -->
| 机体 | 武器 / 弹药 / 芯片槽 | 基础生命 | 脱战恢复 | 停机维修 | 砧上制作改装套件 |
| --- | --- | --- | --- | --- | --- |
| ![MK-I](/CombatFolded.png) MK-I | 1 / 2 / 1 | 600 | 0.5% | 60 秒 | 初始 |
| ![MK-II](/CombatFoldedTier2.png) MK-II | 1 / 4 / 2 | 1000 | 1% | 30 秒 | 铁/铅锭 ×10、银/钨锭 ×5 |
| ![MK-III](/CombatFoldedTier3.png) MK-III | 2 / 4 / 3 | 1600 | 1.5% | 15 秒 | 金/铂金锭 ×10、任意宝石 ×3 |
<!-- /specs -->

### 四系芯片效果 {#chips}

每系限装 **1** 颗，任意机体均可装入二级芯片；完整制作材料见[合成图鉴与计算器](./craft.md#group-blankboard)。升级二级芯片无需第二个空白模板，且钻石可替换任意几颗或全部指定宝石。

<!-- specs:combat-chip-effects -->
| 系列与配方 | I 级效果 | II 级总效果 |
| --- | --- | --- |
| ![火控 I](/Stabilizer.png) ![火控 II](/Predictive.png) **火控** ([I](./craft.md#stabilizer) / [II](./craft.md#predictive)) | 消除机体散布，预判移动，伤害 +5% | 保留瞄准效果，伤害 +10%，暴击率 +10 个百分点 |
| ![供弹 I](/Recycler.png) ![供弹 II](/PrecisionFeed.png) **供弹** ([I](./craft.md#recycler) / [II](./craft.md#precisionfeed)) | 额外 25% 概率省弹，自动从背包补充空槽 | 额外 50% 概率省弹，自动补充，槽满时可直接使用背包弹药 |
| ![装甲 I](/Alloy.png) ![装甲 II](/Deflector.png) **装甲** ([I](./craft.md#alloy) / [II](./craft.md#deflector)) | 生命上限 +30%，固定减伤 10 | 生命上限 +60%，固定减伤 20，免疫击退 |
| ![自修 I](/RepairChipI.png) ![自修 II](/RepairChipII.png) **自修** ([I](./craft.md#repairchipi) / [II](./craft.md#repairchipii)) | 脱战恢复 +50%，停机维修时间缩短 25% | 脱战恢复翻倍，维修时间减半，战斗中每秒恢复最大生命值的 0.5% |
<!-- /specs -->

- 装甲芯片不免疫熔岩伤害。
- 所有机体均需装入火控芯片才能预判移动目标。
- 旧版芯片转换规则见[机器人助手更新日志](./updates.md#combat-chip-migration)。

## 维修与停机 {#repair}

- 停止攻击且未受伤满 **3 秒**后开始脱战恢复（MK-I **0.5%/秒**、MK-II **1%/秒**、MK-III **1.5%/秒**）。
- 装有自修芯片 II 时，战斗中每秒恢复最大生命值的 **0.5%**（与脱战恢复不叠加）。
- 被击毁后进入停机维修（MK-I **60 秒**、MK-II **30 秒**、MK-III **15 秒**），更换芯片会保留维修进度。

## 常见问题 {#troubleshooting}

### 为什么只发射激光？ {#fallback-laser}

检查「管理 → 装备」中的武器和弹药是否齐全。未装备武器、弹药耗尽或武器无法攻击当前目标时，战斗哨兵会自动改用备用激光。

### 宝石不够能升级二级芯片吗？ {#chip-gems}

可以。升级二级芯片时，钻石可以替代任意几颗或全部指定宝石。

## 联机 {#multiplayer}

先输入 `/robot status` 查询编号。例如编号为 5 时，输入 `/robot 5 mode patrol` 和 `/robot 5 range 24` 可设为半径 **24 格**的巡逻模式（允许范围 **6–40 格**）。详见[多人联机与命令](./online.md)。

## 相关页面 {#related}

[合成配方](./craft.md) · [机器人助手](./index.md) · [联机命令](./online.md) · [更新日志](./updates.md)

---

[源码与说明 · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/VeejaRobotAssistant)
