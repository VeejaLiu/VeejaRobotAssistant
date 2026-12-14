# NPC Happiness Display by Veeja

![NPC Happiness Display icon](icon.png)

See why a Terraria town NPC charges a particular price and which housing changes could lower it. The checklist appears beneath the normal dialogue buttons. It reads the game’s price calculation and leaves shopping, housing and dialogue controls unchanged.

## Using the panel

1. Talk to a housed NPC and check the buy and sell percentages. A buy value of 79% means you pay 79 coins for an item normally priced at 100, before other discounts.
2. Green checks mark active bonuses. Orange crosses show potential discounts. Red entries explain penalties. The percentages multiply before the game rounds and limits prices.
3. Check the distance to a preferred neighbor. Housed residents must be **less than 25 tiles apart** by housing coordinates. Move a housing flag, then close and reopen dialogue to refresh.
4. Stop optimizing once you reach the 75% happiness price floor. Some preferences compete, so a good layout can still show crosses.

For example, if the Goblin Tinkerer lives 34 tiles from the Dye Trader, move their homes within 25 tiles while keeping the Mechanic nearby. Look for the new green check before moving more residents.

## Install from source

The internal mod ID remains `TownAssistant` so existing installations keep working. Use tModLoader for Terraria 1.4.4.9 and .NET 8. The mod is client-side and has no other mod dependencies.

- Open **Workshop → Develop Mods → Open Sources** in tModLoader.
- Clone this repository into a directory named `TownAssistant` directly inside `ModSources`. The project imports the parent directory’s `tModLoader.targets`.
- Select **Build + Reload** and enable **NPC Happiness Display by Veeja** in the Mods menu. You can also run `dotnet build` from the project directory.

If you used a development build with a bundled happiness panel, update that mod first to avoid two panels.

## Project layout

- `TownAssistant.cs` is the mod entry point.
- `Common/UI/TownHappinessSystem.cs` reads shop events and draws the checklist. The list of inactive preferences uses tModLoader’s internal personality database. Changes to that database or custom pricing rules can affect which details appear.
- `Localization/` contains English, Simplified Chinese, German, Spanish, French, Italian, Polish, Brazilian Portuguese and Russian translations. Keep keys and numbered placeholders aligned when adding text.

## NPC 幸福度显示

与城镇 NPC 对话时，面板会显示买入、卖出倍率以及影响价格的条件。绿色对号表示已享受的折扣，橙色叉号表示尚未生效的优惠，红色表示涨价原因。搬家后重新对话即可刷新。邻居的住房坐标间距须小于 25 格，达到 75% 的快乐度最低买入倍率后，无需追求全部打勾。

此客户端模组只显示 NPC 幸福度和价格明细，不改变交易价格或住房规则。为兼容已有安装，内部标识仍为 `TownAssistant`。将仓库放到 tModLoader 的 `ModSources/TownAssistant`，在「创意工坊 → 开发模组」中生成并重新加载，然后启用模组。升级旧版整合包时，请先更新包含旧面板的模组，以免重复显示。
