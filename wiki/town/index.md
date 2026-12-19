---
title: "泰拉瑞亚 NPC 幸福度显示与商店折扣计算"
description: "用 NPC Happiness Display 查看房屋间距和邻居偏好，了解哥布林工匠买入价如何降至 75%。"
---
# NPC 幸福度显示 · NPC Happiness Display

与已入住的 NPC 对话时直接显示商店买卖倍率、附近邻居与住房建议。本模组**仅客户端运行**、无需配置，联机时服务器和其他玩家无需安装，可随时启停。

<ReleaseBadge mod="town" />

## 如何看折扣 {#discounts}

1. 与已入住的城镇 NPC 对话，在对话按钮下方即可看到价格与幸福度清单。
2. 绿色勾表示偏好已生效，橙色叉表示偏好未满足，红色表示涨价。
3. 买入 **79%** 意味着原价 100 铜币的商品（计入其他折扣前）需付 79 铜币；卖出指 NPC 收购物品的价格倍率。

![NPC 幸福度显示实机界面：邻居拥挤提示与价格倍率](/live/crowding.png)

## 邻居距离 {#neighbors}

- 邻居判定按**住房坐标**计算，两间房屋距离必须**小于 25 格**。
- 例如保持机械师距哥布林工匠 **15 格**、把染料商从 **34 格**移到 **16 格**，工匠买入价即可从 **79%** 降到下限 **75%**。
- 移动住房旗帜后，重新打开对话即可刷新计算。

![NPC 搬家与邻居距离示意（示意动画，含英文标题）](/neighbors.gif)

---

[安装指南](./install.md) · [常见问题](./faq.md) · [更新日志](./updates.md) · [源码与说明 · Veeja](https://github.com/VeejaLiu/VeejaTerrariaMods/tree/main/ModSources/NPCHappinessDisplay)
