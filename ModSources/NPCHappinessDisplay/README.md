<p align="center">
  <img src="docs/workshop/happiness.gif" width="192" alt="NPC Happiness Display animated logo">
</p>

<h1 align="center">NPC Happiness Display by Veeja</h1>

[English Wiki](https://veejaliu.github.io/VeejaTerrariaMods/en/town/) · [中文维基](https://veejaliu.github.io/VeejaTerrariaMods/town/)

<p align="center">See what affects NPC prices and which neighbors to move closer.</p>

<p align="center">
  <a href="#read-the-panel">Read the panel</a> · <a href="#install-from-source">Installation</a> · <a href="#npc-幸福度显示">简体中文</a>
</p>

**Client-side · Terraria 1.4.4.9 · No mod dependencies**

Talk to a housed NPC. A checklist below the dialogue buttons explains the game's buy and sell prices without changing how trading or housing works.

## A better price in one move

<p align="center">
  <img src="docs/workshop/neighbors.gif" width="640" alt="The Dye Trader moves from 34 to 16 tiles from the Goblin Tinkerer. The buy price drops from 79% to 75%.">
</p>

Keep the Mechanic 15 tiles from the Goblin Tinkerer. Move the Dye Trader from **34 tiles to 16 tiles** away. In this example, the Goblin keeps his underground and spacious housing bonuses, gains a second preferred neighbor and reaches the **75%** price floor.

*Illustration based on housing coordinates. The animation is not a screenshot of the panel.*

## Read the panel

| Indicator | What it means |
| --- | --- |
| Green check | A discount is active. |
| Orange cross | A preference is unmet. Check the biome or housing distance. |
| Red entry | A penalty is raising the price. |

- **Buy** is what you pay. At 79%, an item worth 100 coins costs 79 before other discounts. **Sell** is what the NPC pays you.
- **Distance** uses housing coordinates. Neighbors must be **less than 25 tiles apart**. After moving a housing flag, close and reopen dialogue.
- **Discounts multiply** before rounding and price limits. Once Buy reaches 75%, you can leave the remaining orange crosses alone.

## Install from source

Use tModLoader for Terraria 1.4.4.9. For command-line builds, install the .NET 8 SDK.

- Open **Workshop → Develop Mods → Open Sources** in tModLoader.
- Link or copy only [this mod folder](.) from the [collection](../../README.md) into `ModSources/NPCHappinessDisplay`. The project imports the parent directory’s `tModLoader.targets`.
- Select **Build + Reload** and enable **NPC Happiness Display by Veeja** in the Mods menu. Alternatively, run `dotnet run --project scripts -- build --mod NPCHappinessDisplay` from the [collection root](../../README.md).

## Project layout

- `NPCHappinessDisplay.cs` is the mod entry point.
- `Common/UI/NPCHappinessSystem.cs` reads shop events and draws the checklist. The list of inactive preferences uses tModLoader’s internal personality database. Changes to that database or custom pricing rules can affect which details appear.
- `Localization/` contains English, Simplified Chinese, German, Spanish, French, Italian, Polish, Brazilian Portuguese and Russian translations. Keep keys and numbered placeholders aligned when adding text.

## NPC 幸福度显示

上图中，机械师与哥布林工匠保持 15 格间距。把染料商从 34 格外搬到 16 格处，哥布林工匠的买入倍率就从 79% 降到了 75%。

与城镇 NPC 对话时，面板会显示买入、卖出倍率以及影响价格的条件。绿色对号表示已享受的折扣，橙色叉号表示尚未生效的优惠，红色表示涨价原因。搬家后重新对话即可刷新。邻居的住房坐标间距须小于 25 格，达到 75% 的快乐度最低买入倍率后，无需追求全部打勾。

此客户端模组只显示 NPC 幸福度和价格明细，不改变交易价格或住房规则。无需安装其他模组。

从源码安装时，仅将合集内的 `ModSources/NPCHappinessDisplay` 目录链接或复制到游戏的 `ModSources/NPCHappinessDisplay`，在 tModLoader 的「创意工坊 → 开发模组」中生成并重新加载，然后启用模组。
