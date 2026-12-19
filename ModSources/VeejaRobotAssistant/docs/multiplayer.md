# Multiplayer testing · 联机测试

Use the same Robot Assistant build on the server and all clients. Test with a disposable world and characters. Robots and the mine are shared. Nearby players can transfer items and recall robots. Use this build on a trusted server. The single-player management windows still use their original controls.

服务端与所有客户端要使用同一份机器人模组。请先用测试角色和测试世界。机器人和采矿站为共享资源，附近玩家可存取、召回。当前仅建议在可信好友之间测试。单人管理窗口保持原有操作，联机用聊天命令管理。

| Chat command | Behavior / 用途 |
| --- | --- |
| `/robot status` | Nearest worker or combat robot within 20 tiles. 查看最近机器人编号和有物品的格子。 |
| `/robot 5 area` | Toggle a worker’s work area on this client only. 只切换本机的工作区显示。 |
| `/robot 5 put` | Select the item in your hotbar first. 存入手持物品，鱼竿和鱼饵自动装配。数字 5 是示例 NPC 编号，重进后可能变。 |
| `/robot 5 take 1` | Withdraw stack 1 into an empty inventory slot. 取回第 1 格整组物品。 |
| `/robot 5 gear 1` | Remove fishing rod. 取回鱼竿，鱼饵在第 2 至 6 格。 |
| `/robot 5 take all` / `gear all` | Collect fishing cargo or tackle into empty slots. 背包空位不足时，剩下的整组物品留在钓鱼机器人里。 |
| `/robot 5 cargo` | Expand combat storage by 20 slots, up to 60. 战斗哨兵背包扩容一级，物品编号为 10–29、30–49、50–69。 |
| `/robot 5 loot on` / `off` | Toggle combat auto-loot. 开关战斗哨兵自动拾取。 |
| `/robot 5 range 24` | Set patrol radius from 6 to 40 tiles. 设置战斗机器人的巡逻半径，范围为 6 至 40 格。 |
| `/robot 5 name Daisy` | Rename a worker. 名称不含空格。 |
| `/robot 5 move 1 0` / `/robot 5 size 0 -1` | Shift or resize by one tile along one axis. 横纵两个参数中只有一个为 1 或 -1。 |
| `/robot 5 plant same` / `/robot 5 plant auto` | Toggle replanting strategy. 原地补种或自动选种。 |
| `/robot 5 repair` / `/robot 5 upgrade` / `/robot 5 cargo` | Worker repair, speed or combat upgrade, garden, woodland or fishing cargo upgrade. 按原有规则消耗材料。 |
| `/robot 5 mode escort` / `guard` / `patrol` | Follow, guard or patrol. 跟随、驻守或巡逻。 |
| `/robot 5 priority nearest` / `strongest` / `boss` | Combat priority. 选择目标优先级。 |
| `/robot 5 recall` | Fold a worker or combat robot. 召回前请预留背包空位，工作机器人会掉落折叠物品。 |

## Mining / 采矿

`/vjra mine` works in both modes. 单人和多人均可使用。

Right-click a computer in an enclosed control room with walls, a door and an unlocked chest. Use a folded miner nearby. Stand within 15 tiles of the station. 在合格矿房右键电脑，附近部署矿机。关上箱子，站在控制台附近操作。

- `/vjra mine start 20 8 10 5` sets depth 20, side reach 8, and a shaft 10 tiles right and 5 down from the top left of the console. 后两个参数是相对电脑左上角的偏移，井口须可达，留出两格净空。坐标为测试示例。
- `/vjra mine stop` pauses work. Resume with `/vjra mine start` to keep the saved depth and reach. 首次省略参数时使用深度 30、单侧长度 20。已有矿井沿用原参数。
- `/vjra mine pick` installs the held unfavorited pickaxe and returns the old tool to the same slot. `/vjra mine unpick` needs an empty slot and pauses mining. 手持未收藏的镐换装，旧镐回到手持栏。卸下需要一个空位，矿队会暂停。
- `/vjra mine status` shows the shared tool, power and ticks per hit. 查看共享镐、镐力和每击间隔。
- `/vjra mine supply` deposits held supplies. `/vjra mine upgrade movement` and `/vjra mine upgrade cargo` consume 15 Iron/Lead or 15 Gold/Platinum Bars from closed storage. 全队移速和仓库分别升至三级，依次消耗 15 铁/铅锭、15 金/铂金锭。
- `/vjra mine recall` recalls the last miner. Use `/vjra mine recall 1` to recall the first miner. 省略序号时取回最后一台。
- `/vjra mine stock` lists supply rows. `/vjra mine take 1 2` withdraws row 1, column 2. 查询补给后按行和列取回整组物品，序号从 1 开始。
- `/vjra mine import` moves eligible supplies from closed storage, excluding keys. 从已关闭的箱子导入补给，保留钥匙。
- `/vjra mine retry` retries changed obstacles. Add `force` to include unchanged ones. 重新检查障碍物，附加 force 时也重试未变化的障碍物。

Wait for the result before moving the selected item. The server controls inventory and work. Concurrent inventory rearrangement under high latency, internet hosting and third-party mod combinations remain unverified. 等待服务器回复再移动物品。跨网高延迟、多人同时整理同一背包、其他模组组合尚未验收。
