<p align="center">
  <img src="docs/workshop/happiness.gif" width="192" alt="NPC Happiness Display animated logo">
</p>

<h1 align="center">NPC Happiness Display by Veeja</h1>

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

The internal mod ID remains `TownAssistant` so existing installations keep working. Use tModLoader for Terraria 1.4.4.9 and .NET 8. The mod is client-side and has no other mod dependencies.

- Open **Workshop → Develop Mods → Open Sources** in tModLoader.
- Clone this repository into a directory named `TownAssistant` directly inside `ModSources`. The project imports the parent directory’s `tModLoader.targets`.
- Select **Build + Reload** and enable **NPC Happiness Display by Veeja** in the Mods menu. You can also run `dotnet build` from the project directory.

If you used a development build with a bundled happiness panel, update [Robot Assistant](https://github.com/VeejaLiu/VeejaRobotAssistant) first to avoid two panels.

## Project layout

- `TownAssistant.cs` is the mod entry point.
- `Common/UI/TownHappinessSystem.cs` reads shop events and draws the checklist. The list of inactive preferences uses tModLoader’s internal personality database. Changes to that database or custom pricing rules can affect which details appear.
- `Localization/` contains English, Simplified Chinese, German, Spanish, French, Italian, Polish, Brazilian Portuguese and Russian translations. Keep keys and numbered placeholders aligned when adding text.

## NPC 幸福度显示

上图中，机械师与哥布林工匠保持 15 格间距。把染料商从 34 格外搬到 16 格处，哥布林工匠的买入倍率就从 79% 降到了 75%。

与城镇 NPC 对话时，面板会显示买入、卖出倍率以及影响价格的条件。绿色对号表示已享受的折扣，橙色叉号表示尚未生效的优惠，红色表示涨价原因。搬家后重新对话即可刷新。邻居的住房坐标间距须小于 25 格，达到 75% 的快乐度最低买入倍率后，无需追求全部打勾。

此客户端模组只显示 NPC 幸福度和价格明细，不改变交易价格或住房规则。为兼容已有安装，内部标识仍为 `TownAssistant`。将仓库放到 tModLoader 的 `ModSources/TownAssistant`，在「创意工坊 → 开发模组」中生成并重新加载，然后启用模组。升级旧版整合包时，请先更新包含旧面板的模组，以免重复显示。
