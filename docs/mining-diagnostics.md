# 采矿哨兵排障

在「模组设置 → Veeja 的机器人助手」打开「启用调试日志」。在控制室点击开工，复现问题后暂停。在 tModLoader 的 `client.log` 中查找 `[Mining]`。复现结束后建议关闭调试日志。

## 从一次停工定位原因

启用「快速采矿测试」时，每刻最多钻进两块（`ticksPerTile=1`），行走和攀爬为 8 倍速。每次读档都会暂停采矿并保留进度。到控制室手动开工后再观察。日志中的 `decoration-cleared` 表示已清理施工位置的植物、小石堆或钟乳石。检查后续的 `advance` 或 `obstacle`，确认该处是否还有挡水块等障碍。

1. 找到最近的 `running=True`，核对井口、深度、单侧长度、钻头等级、移动等级、单机背包容量、开关和箱子库存。多人部署时用 `miner` 区分本次部署顺序。
2. 查看 `assign` 的层数和方向。方向 -1 是左侧，0 是主井，1 是右侧。`depart` 给出从电脑到井口的路径长度。
3. 对照 `drill-start`、`drill-end` 和 `advance`。单块钻进用时不包含走路、攀爬、铺绳、返航和等料。游戏正常速度下每秒 60 刻。
4. 查看 `obstacle` 后的 `sample`。采样覆盖目标和周围八格，跳过无水、无线的空格。坐标向右、向下增加。核对方块类型、背景墙、液体种类和数量、线路、执行器、房间保护标记。相同位置持续等待时不会每帧刷屏。

井下转场看 `transfer-plan`。机器人比较步行与攀爬用时，选择可达的空闲工作面。`from`、`to` 是相对井口的横向偏移和深度，`steps` 是移动格数，`shafts` 按经过顺序列出换层使用的井，0 为主井，负数在左。`distance` 是下一格距同侧主井边界的距离，`inward=True` 表示正从外侧向主井挖。绳子消失或道路变化时查看 `transfer-replan`。每侧总进度包含从辅助井开始的独立区段，未连通的空缺仍需施工。

从控制室出发或没有可用的辅助井路线时看 `route-choice`。`same-level` 表示优先完成当前层，`shallowest-open` 表示从浅到深选择剩余分支。同层先左后右，跳过已分配、受阻和已完成的分支。没有可选分支时才延伸主井。

`vein-start`、`vein-skip`、`vein-end` 记录连锁追矿。`web-chain-end` 记录相连蛛网的检查数量，采集独立于追矿开关，实际入包量看 `web-loot`。`pot-loot`、`web-loot`、`herb-loot` 和 `support-loot` 分别记录陶罐、蜘蛛网、药草和拆除支撑块引起的掉落。`remaining` 大于零时，开启满载返航的机器人会卸货后回到原处重试。`loot-unavailable` 表示原掉落无法继续跟踪。根据 reason 区分换槽、失活、空栈、类型改变和移出范围。对照来源、间隔刻数、位置及堆叠量，不能仅凭失活断定丢失。暂停或重载后不保留地面物品引用。

隔水和隔岩浆施工仅处理工作面。每步间隔 12 刻，快速测试时为 3 刻。`water-seal` 和 `lava-seal` 的 fill、wall、cap 分别表示填充通道、侧壁封边、前方封堵。岩浆只用石块。成功放置实心方块并消耗材料后才处理该格残液。`water-reopen` 表示逐格挖通。返程通道每格不超过 32/255 的少量积水触发 `seep-wait`，每 12 刻复查，最多等待 300 刻。超过时限、水量增加或退路有岩浆时，`water-stop` 记录 open-back。缺石块时查看 `supply-missing need=Stone`。

藤蔓、蛛网和长苔不触发副井维修。经过时拾取的掉落物可查 `vine-loot`、`passing-loot`，四种钱币堆查 `coin-loot`。补光沿已通行矿道向后搜索最多 6 格，优先使用固定侧壁，也能利用井底支撑。

矿区外紧邻边界的空液体格只允许用石块封边或封顶。成功时 `lava-seal` 或 `water-seal` 会记录 `margin=True`。检查后续 `advance` 是否推进到设定长度。岩浆中的多格物件通过整体验证后只拆一次，查看 `salvage`、`furniture-loot` 和后续封堵记录。`protected-footprint` 表示物件有组成格不满足拆除条件，`invalid-footprint` 表示物件范围与目标位置不符。

主井维修会记录 `shaft-repair-start`、`shaft-rope-recovered`、`shaft-rope-restored` 和 `shaft-repair-advance`。维修进度与已挖深度分别保存。返航原因 `shaft-repair` 表示先撤离待修井段。检查 `protection` 和 `water-stop` 中的保护原因与实际触发坐标。终端每 4 秒轮换一处受阻位置。

调整深度或单侧长度时暂停派工，按层和方向保留进度。缩小后再调大仍可恢复，变更井口才会清除原计划。

分支挖 3 格留 3 格，首三层深度为 6、12、18。层距或井宽不匹配时记录 `layout-replanned`，按新布局从井口重新检查，不沿用旧施工进度。已挖空处直接通过，开启填坑时补齐缺失的地面，通道外的旧洞不整片回填。

辅助绳井每侧每 100 格一条。开工和运行期间每 60 刻核对实际绳子与通道，水平矿道到达交叉口后立即检查该井。任意已通行层都可以作为入口。日志中 `rope-segment` 的 `offset` 为相对主井的横向偏移，`stand` 为机器人站立层深度，`row` 是目标行，`step` 为 1 向下、-1 向上、0 补脚下或身边的绳子。`rope-section-finished` 表示本次连续施工结束。`rope-gap` 表示之前完整的井段又出现缺口。缺料或受阻按井段单独处理。

施工面上的矿车轨道会被拆除，`rail-loot` 记录回收数量。水下交叉口拆轨后正常封水。检查 `sand-support`、`chest-loot`、`chest-body-loot`、`furniture-loot`、`salvage` 跟踪沙层加固和回收。建筑不区分来源，空箱才会拆除。重试时先跳过未变化的固定障碍，4 秒内再次点击可强制重试。

## 判断能否解决

| 日志特征 | 机器人行为 | 建议 |
|---|---|---|
| `player/water-barrier` | 保留挡水块，尝试其他工作面，每秒检查一次 | 排水或隔开水源后自动重试。关闭防水选项会允许挖通积水 |
| `passage-clear` / `passage-reopened` | 检查自身及下一步空间，清理落沙并等待 15 刻 | 查看 attempt、braced 和 returning，清障不增加进度 |
| `sand-unstable` / `retry/return-sand` | 落沙反复或无法安全清理 | 同一步最多连续尝试 12 次。前进时释放任务，退路不通时原地等待复查 |
| `retry/passage-obstructed` | 不穿墙，每 60 刻重试移动 | 检查新放的方块、门扇空间、通路净高。恢复后查找 `moving again` |
| `supply-missing` | 当前矿道缺料，机器人可转场 | Rope 需绳子，Floor、Roof、Wall 可用石块或木材，Stone 需石块。补给后看 `supply-resumed` |
| `attachments-cleared` / `attachments-loot` | 清理矿道内电线和执行器并收集实际掉落 | 玩家布线也可能被拆除 |
| `boulder-protected` | 巨石超出允许范围、不完整或游戏禁止拆除 | 普通 2×2 巨石可贴着矿区侧边，仍须避开保护区和世界底部 |
| `ground-loot` / `support-loot` | 沿途拾取 / 拆支撑方块时回收 | 查看 type、stored 和 remaining，地面拾取限矿区内可见的 3 格范围 |
| `rope-placed` / `light-placed` | 使用非常规绳子或放置火把 | item 为实际物品编号。水下只选防水火把，`rope-loot` 记录封水时回收的绳子 |
| `chest-stop` / `chest-unlocked` | 缺钥匙或已成功开锁 | gold-key 和 shadow-key 分别对应共享仓内的金钥匙和暗影钥匙。金钥匙仅在成功后消耗 |
| `light-mount-failed` | 候选挂点未能点亮工作面 | 核对坐标、火把类型和方块状态。机器人会继续尝试其他位置 |
| `no-light-site` | 当前段找不到可固定火把的位置 | 在工作面附近补光后重试。无固定照明时进度不会增加 |
| `supply-missing need=Torch` / `need=WaterTorch` | 需要火把或防水火把 | 开启自动照明并补货，或手动放灯。沿当前通道检查最多 24 格 |
| `storage-full` | 等待箱子空位 | 清理室内未上锁的箱子 |
| `site-rejected` 或 `access-failed` | 不开工或暂停 | 让控制室到井口之间有连续落脚点、台阶或绳子，留出两格宽、两格高净空 |
| `player/missing-floor` | 停止该分支 | 检查是否关闭填坑，补好地面后重试 |
| `player/placement-denied` | 放置失败，不扣物资 | 检查支撑面、液体和已有家具 |
| `player/protected-or-unsafe` | 避开控制室、矿区外线路、受保护物件和危险液体 | 优先改线，不要拆掉要保留的建筑 |
| `player/break-denied` 或 `player/tile-unchanged` | 停止破坏，保留现场 | 检查世界保护和其他模组限制 |
| `unsupported/unsupported-tile` | 当前采矿逻辑不支持该方块 | 记录名称和 ID，评估是否适合新增支持。检查是否有独立的钻头等级提示 |

处理完矿道障碍后点击「重试受阻矿道」。如果已暂停，还要点击「开工 / 继续」。以上是代码中的预期分类，判断具体世界的问题时应以对应的现场日志为准。

排查频繁返航时，按机器人编号查找 `return reason=`。其中 `missing-supplies` 表示有矿道缺料且当前没有可接手的任务，`cargo-full` 表示下一件掉落物无法放入背包，`no-available-route` 表示暂无可接手的矿道，`paused` 表示作业暂停。`occupied` 是已用格数。`assign` 中出现 `underground=True` 表示机器人在井下接手了新任务。
