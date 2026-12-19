# 机器人助手开发版与采矿排障

## 选择安装包

正式版支持常规采矿、自动开图和 `/vjra mine`。测试物品指令和开发者设置仅在开发版中提供。

在仓库根目录选择一条命令执行。

| 用途 | 构建命令 | 安装包目录 |
| --- | --- | --- |
| 正常游玩、发布 | `dotnet run --project scripts -- build --mod VeejaRobotAssistant` | `.artifacts/Mods/` |
| 开发测试 | `dotnet run --project scripts -- build --mod VeejaRobotAssistant --dev` | `.artifacts/dev/Mods/` |

脚本只构建，不自动安装。将所选的 `VeejaRobotAssistant.tmod` 放入 `Mods` 并重载。发布时只用脚本生成的正式包，运行 `dotnet run --project scripts -- check --packages --mod VeejaRobotAssistant` 核验。禁止发布开发包。

## 游戏内构建开发版

游戏内编译器直接读取 tModLoader 启动参数。未配置时，「构建并重载」会用正式版覆盖已安装的开发包。

1. 在 Steam 中浏览 tModLoader 本地文件，找到与 `tModLoader.dll` 同级的 `cli-argsConfig.txt`，没有就新建。
2. 添加一行 `-define VEEJA_DEV`。已有 `-define` 时，在原行末尾追加 `;VEEJA_DEV`，保留其他参数。
3. 完全退出并重新启动 tModLoader，再进入「创意工坊 → 开发模组」，对机器人助手点击「构建并重载」。
4. 在单人测试世界输入 `/vjra help`，确认列出 `/vjra get`。预留一个背包空格，用 `/vjra get mine pick` 验证能领取日耀镐。

两种包的 ID、文件名和版本号相同。排查时先看指令帮助或「开发者设置」。此配置对本机游戏内编译的所有模组生效。要恢复默认行为，移除 `VEEJA_DEV`（若为唯一符号则删除该行），重启并重新构建。

## 开发者设置

单选 Debug 不会开启开发功能。加载开发包后进入「模组配置 → 机器人设置 → 开发者设置」，默认折叠。后台日志默认开启，其余三项默认关闭。

| 开关 | 作用 |
| --- | --- |
| 快速采矿测试 | 单人加速移动与挖掘。按实际路径分批开图，长距离移动后地图可能稍晚更新。 |
| 无限采矿耗材 | 单人免耗普通火把、水下火把、绳子和木平台。石材、木材仍正常消耗。 |
| 启用调试日志 | 记录机器人巡查和任务事件，在聊天框显示摘要。 |
| 采矿后台日志 | 在 `client.log` 中搜索 `[Mining]` 查看派工、施工、返程和障碍。不会发聊天消息或改变速度。 |

要恢复旧版快速测试体验，同时开启前两项。要测试真实库存消耗，只开快速采矿。开发包单人模式下可直接用 `/vjra get mine` 领取 10 台矿机（默认同时部署 8 台，可配置为 1–32 台）、采矿电脑、日耀镐、箱子和绳子、火把、石块、木平台各 9999 个，用 `/vjra help` 查看[其他测试套装](architecture.md#testing)。领取指令独立于四个开关。

单领用 `/vjra get mine robot 5`、`computer`、`pick` 或 `supplies`。开发版单人可用 `/vjra mine upgrade max` 或 `/vjra mine upgrade reset` 将全队移速和背包设为 3 级或 1 级，不消耗或返还材料。请先清空将被移除的货格。

## 确定井口与回收

- `site-confirmed` 表示井口已验证并保存。没有机器人时，`start-wait` 代表已预约开工，`start-cancelled` 代表取消预约。部署第一台后会重新检查井口和通路。
- `manual-recall` 中的 `cargoBefore` 是收回前的货物组数，`packed` 是入箱后仍保留在折叠机器人内的组数。重新部署时会再次尝试入箱。

## 从一次停工定位原因

启用「快速采矿测试」时，机器人沿检查通过的路线瞬移（`speed=instant`），每台每刻最多检查 4096 个路径点，最多执行 64 步施工（`workBudget=64`），挖块、铺绳和推进工作面都计入步数。遇到落沙等待 15 刻，挖开液体附近的方块至少等待 12 刻，再重新检查现场。每次读档都会暂停采矿并保留进度。到控制室手动开工后再观察。日志中的 `decoration-cleared` 表示已清理施工位置的植物、小石堆或钟乳石。检查后续的 `advance` 或 `obstacle`，确认该处是否还有挡水块等障碍。

读档时查看 `resume position=`，核对每台机器人的位置、路线长度、任务和返航状态。`held=True` 表示原地等待手动开工。`resume-fallback` 表示坐标或路径不合法，保留背包并回到控制室。旧存档缺少机器人坐标，首次读档仍从控制室出发。

常规模式下每格耗时为共享镐的每击间隔 `ticksPerHit` 乘以击数。按方块硬度计算单击进度，累计达到 100 即挖开。落沙、封水和移动耗时单独计算。

1. 找到最近的 `running=True`，核对井口、深度、单侧长度、共享镐力 `pick`、移动等级、单机背包容量、开关和箱子库存。多人部署时用 `miner` 区分本次部署顺序。
2. 查看 `assign` 的层数和方向。方向 -1 是左侧，0 是主井，1 是右侧。`depart` 给出从电脑到井口的路径长度。
3. `drill-start`、`drill-end` 和 `advance` 等高频事件每类每 60 刻最多采样一次，不能按出现顺序配对。`log-summary` 汇总省略的日志条数。单块钻进用时不包含走路、攀爬、铺绳、返航和等料。游戏正常速度下每秒 60 刻。
4. 查看 `obstacle` 后的 `sample`。采样覆盖目标和周围八格，跳过无水、无线的空格。坐标向右、向下增加。核对方块类型、背景墙、液体种类和数量、线路、执行器、房间保护标记。相同位置持续等待时不会每帧刷屏。

主井、横向矿道、辅助井和临时绳井共同派工。不同井段可以同时施工，交叉口冲突时查看 `task-yield`。补光、清障、封液、追矿和修地板随工作面一起认领。需要撤离的主井维修优先。每次 `transfer-plan` 中，`task` 表示任务类型，`travel` 表示预计通行成本，`score` 越低越优先，`age` 为等待刻数。横移一格计 25，爬绳一格计 32，横跨主井加 300。等待超过 10 秒后，每多等一秒抵扣一格横移成本，最多抵扣 2400 格。

同层同侧的各施工位置分别领取和重试。最后一台空闲机器人返航前，`dispatch-review` 记录复查深度和新增短井数。全队返航且井口无可领任务时，查看 `dispatch-rest`。其中 `remaining` 是未完成路线数，`protected`、`locked` 和 `other` 分别统计已确认受保护、深度受限和其他受阻路线。只有全部剩余工作都能确认受保护才显示 `ProtectedOnly`，其他未完工情况显示 `WorkBlocked`，全部完成显示 `Complete`。具体物件查 `protection` 和 `sample`。

派工与绕行搜索分帧执行，每刻以 2 毫秒为目标，返航寻路全队每刻最多扩展 1024 个节点。`dispatch-cost` 记录本次统计期间完成的派工请求数、分帧执行次数及单刻派工耗时峰值 `peakUs`（微秒）。此值不含挖掘、返航及其他游戏逻辑。每刻最多复查 16 个障碍。主井维修被液体挡住时，机器人可以沿已连通的侧井继续施工。待命期间，障碍消失或手动重试会唤醒派工，常规兜底检查间隔最多 600 刻。开花藤蔓和普通竹子可清理，暗影珠、祭坛、世纪之花花苞和蜂王幼虫仍受保护。

井下转场看 `transfer-plan`。机器人比较步行与攀爬用时，选择可达的空闲工作面。`from`、`to` 是相对井口的横向偏移和深度，`steps` 是移动格数，`shafts` 按经过顺序列出换层使用的井，0 为主井，负数在左。`distance` 是下一格距同侧主井边界的距离，`inward=True` 表示正从外侧向主井挖。绳子消失或道路变化时查看 `transfer-replan`。每侧总进度包含从辅助井开始的独立区段，未连通的空缺仍需施工。

从控制室出发时，`transfer-plan` 的起点为井口。用同一机器人的 `assign` 和 `rope-segment` 对照实际领取的矿道或井段。普通绳井加权相当于少走 1 格，补绳、短井、绕行和待恢复的现场任务相当于少走 4 格。施工期间保持任务归属，缺料或受阻时释放。跨井转场仍可能发生，例如同侧工作面都已被认领。

查找 `ore-skip` 定位未采矿石。`reason=drill-tier` 表示共享镐力不足，比较当前 `power` 和所需 `required`。`ore` 是原版矿名或模组完整名称，`tile` 是坐标。`onRoute=False` 表示跳过旁边的矿脉，`onRoute=True` 表示矿石挡住了通道，换上镐力足够的镐子后重新检查通道。已完工矿道不会因换镐整段重扫。`reason=break-denied` 表示游戏或模组拒绝开采，实际收获看 `ore-loot`。模组矿石需注册到 `TileID.Sets.Ore`，挖掘力取自 `ModTile.MinPick`。

`vein-start`、`vein-skip`、`vein-end` 记录连锁追矿。`web-chain-end` 记录相连蛛网的检查数量，采集独立于追矿开关，实际入包量看 `web-loot`。`pot-loot`、`web-loot`、`herb-loot` 和 `support-loot` 分别记录陶罐、蜘蛛网、药草和拆除支撑块引起的掉落。`remaining` 大于零时，开启满载返航的机器人会卸货后回到原处重试。`loot-unavailable` 表示原掉落无法继续跟踪。根据 reason 区分换槽、失活、空栈、类型改变和移出范围。对照来源、间隔刻数、位置及堆叠量，不能仅凭失活断定丢失。暂停或重载后不保留地面物品引用。

主井遇到钻力不足的矿脉时，开启自动铺绳即可绕行。`bypass-plan ore=...` 记录连通矿格数，`required` 是这片矿脉所需的最高钻力。升级后查看 `ore-return-start` 和 `ore-return-complete`。两条记录中的 `depth` 是已达到的主井深度，`from` 和 `rejoin` 是待补采井段的起点与接回深度。原井段进液或遇到受保护物件时会暂缓补采。

主井遇湖时同时开启自动隔水和铺绳。查看 `bypass-plan` 的 lake（水域格数）、top（出发层深度）、offset（左负右正）和 bottom（接回深度）。机器人从已开通的上层矿道打副井，在湖底横挖回原井，铺好接入口的绳子后记录 `bypass-complete` 并解锁下层。`bypass-rope-gap` 表示施工期间发现缺绳，退回缺口补铺。`bypass-unavailable` 表示规划范围内未找到安全路线，检查上层通道、单侧长度和剩余深度后重试。巡检会跳过未开挖的湖区。植物残骸（`PlantDetritus`）占用施工格时按装饰物清除，仍保护世纪之花花苞和蜂王幼虫。

开启自动隔水时，同种液体上下左右连通超过 32 格会触发 `lake-protected`。日志中 `liquid=0` 代表水，1 代表岩浆，2 代表蜂蜜。同一段内两片湖泊间至少有 4 列安全空间时，开启铺绳的矿工会尝试从相邻已开通的矿层接入。查看 `lake-shaft` 的 offset、top、entry 和 gap 确认位置，查看 `landing-open` 和后续 `transfer-plan` 确认从哪一侧继续施工。补给等待和临时寻路失败不会触发新井。查看 `access-shaft` 确认补通位置，`access-cancel` 表示已取消多余的待建短井。下层需要继续绕行时优先沿用已完工的井列。

积水、蜂蜜和岩浆的封堵仅处理工作面。水、蜂蜜和岩浆按同种液体上下左右连通计数，超过 32 格时绕行。每步间隔 12 刻，快速测试也保留该间隔。`water-seal`、`honey-seal` 和 `lava-seal` 的 fill、wall、cap 分别表示填充通道、侧壁封边、前方封堵。岩浆只用石块。成功放置实心方块并消耗材料后才处理该格残液。`water-reopen` 表示逐格挖通。返程通道每格不超过 32/255 的少量积水触发 `seep-wait`，每 12 刻复查，最多等待 300 刻。超过时限、水量增加或退路有岩浆时，`water-stop` 记录 open-back。缺石块时查看 `supply-missing need=Stone`。

藤蔓、蛛网和长苔不触发副井维修。经过时拾取的掉落物可查 `vine-loot`、`passing-loot`，四种钱币堆查 `coin-loot`。补光沿已通行矿道向后搜索最多 6 格，优先使用固定侧壁，也能利用井底支撑。

矿区外紧邻边界的空液体格只允许用石块封边或封顶。成功时 `lava-seal` 或 `water-seal` 会记录 `margin=True`。检查后续 `advance` 是否推进到设定长度。岩浆中的多格物件通过整体验证后只拆一次，查看 `salvage`、`furniture-loot` 和后续封堵记录。`protected-footprint` 表示物件有组成格不满足拆除条件，`invalid-footprint` 表示物件范围与目标位置不符。

主井维修会记录 `shaft-repair-start`、`shaft-rope-recovered`、`shaft-rope-restored` 和 `shaft-repair-advance`。维修进度与已挖深度分别保存。返航原因 `shaft-repair` 表示先撤离待修井段。检查 `protection` 和 `water-stop` 中的保护原因与实际触发坐标。终端每 4 秒轮换一处受阻位置。

调整深度或单侧长度时暂停派工，按层和方向保留进度。缩小后再调大仍可恢复，变更井口才会清除原计划。

分支挖 3 格留 3 格，首三层深度为 6、12、18。层距或井宽不匹配时记录 `layout-replanned`，按新布局从井口重新检查，不沿用旧施工进度。已挖空处直接通过，开启填坑时补齐缺失的地面，通道外的旧洞不整片回填。

辅助绳井每侧每 100 格一条。开工和运行期间每 60 刻核对实际绳子与通道，水平矿道到达交叉口后立即检查该井。任意已通行层都可以作为入口。日志中 `rope-segment` 的 `offset` 为相对主井的横向偏移，`stand` 为机器人站立层深度，`row` 是目标行，`step` 为 1 向下、-1 向上、0 补脚下或身边的绳子。`rope-run-finished` 表示本次连续施工结束。`rope-gap` 表示之前完整的井段又出现缺口。缺料或受阻按井段单独处理。

施工面上的矿车轨道会被拆除，`rail-loot` 记录回收数量。水下交叉口拆轨后正常封水。检查 `sand-support`、`chest-loot`、`chest-body-loot`、`furniture-loot`、`salvage` 跟踪沙层加固和回收。建筑不区分来源，空箱才会拆除。重试时先跳过未变化的固定障碍，4 秒内再次点击可强制重试。

## 主井维修与补建绳井

- `lava-wait` 表示薄层岩浆暂时阻挡施工。单格岩浆量不超过 32 时，机器人释放任务，每 60 个游戏刻重新检查，最多等 300 刻。之后按实际液体决定封堵或绕行。`lake-recheck` 表示原来的大型液体池已不再满足保护条件，任务可重新检查。
- `shaft-repair-start` 的 `from` 是维修起点，`depth` 是已挖深度。维修期间上方安全矿道和绳井仍可接单。`bypass-plan` 和 `bypass-complete` 分别记录绕行和接回，接回后继续核查原有主井。没有安全出口时会保留障碍。
- `access-shaft` 表示调度器复查时从井口可达的相邻层补建短绳井，处理缺少落脚点或没有可达工作面的区段。每轮最多新增 12 条这类连接。
- `TempleProtected` 表示保留丛林蜥蜴砖或天然神庙墙所在区域。大理石柱按可回收物件处理。

## 侧井下挖与返航

- `side-descent-enabled` 表示原井下方无法安全接回，允许从现有辅助井向下拓展。`side-descent` 记录新增偏移井的入口和计划终点。调度复查中的 `depth` 为主井当前核查深度，`sideLimit` 为允许搜索的深度上限，`deepestBranch` 为已有施工进度的最深横向矿层。
- `access-shaft` 从近到远搜索上下各四层，`top` 和 `end` 表示连接区间。`landing-open` 表示该层绳路已经打通。
- `return-lava-wait` 表示返航时遇到单格液量不超过 32 的岩浆，每 30 刻复查，最多等 300 刻。持续受阻时尝试改道，最终仍可紧急召回。
- `passage-brace` 表示已加固空出的顶棚。`passage-clear` 的 `braced=True` 表示清理落沙时已原位加固。祭坛等保护物旁的泥沙仍可能需要绕行。

## 判断能否解决

| 日志特征 | 机器人行为 | 建议 |
|---|---|---|
| `player/water-barrier` | 保留挡水块，尝试其他工作面，每秒检查一次 | 排水或隔开水源后自动重试。关闭防水选项会允许挖通积水 |
| `passage-clear` / `passage-reopened` | 检查自身及下一步空间，清理落沙并等待 15 刻 | 查看 attempt、braced 和 returning，清障不增加进度 |
| `sand-unstable` / `retry/return-sand` | 落沙反复或无法安全清理 | 同一步最多连续清理 12 次。缩小矿区后，返航时仍可清理原路上挡住自身或下一步的落沙 |
| `passage-reassign` | 通行受阻后改接可达任务 | 原任务暂缓 600 刻，查看新任务的 level、side 和 offset |
| `emergency-recall` | 连续 6 次通行失败后紧急召回 | 查看 blocked 和 reason。背包随机器人返回控制室，沿用正常卸货流程 |
| `access-replan` | 控制室与井口之间的下一格被堵，已重新规划 | 查看 blocked、homeward 和 steps |
| `return-path` | 已更换井下返航路线 | 查看 old、new 和 blocked，比较改道前后的路径格数 |
| `retry/passage-obstructed` | 不穿墙，每 60 刻重试移动 | 检查新放的方块、门扇空间、通路净高。恢复后查找 `moving again` |
| `supply-missing` | 当前矿道缺料，机器人可转场 | Rope 需绳子，Floor 优先使用平台，缺少平台时用石材或木材，Roof、Wall 只用实体石材或木材，Stone 需石块。补给后看 `supply-resumed` |
| `attachments-cleared` / `attachments-loot` | 清理矿道内电线和执行器并收集实际掉落 | 玩家布线也可能被拆除 |
| `boulder-protected` | 巨石超出允许范围、不完整或游戏禁止拆除 | 普通 2×2 巨石可贴着矿区侧边，仍须避开保护区和世界底部 |
| `ground-loot` / `support-loot` | 沿途拾取 / 拆支撑方块时回收 | 查看 type、stored 和 remaining，地面拾取限矿区内可见的 3 格范围 |
| `cut-plug` / `cut-seal-failed` | 开挖时出现液体，已立即封堵或封堵失败 | 核对石材储备和放置位置。开发版无限耗材不含石材 |
| `falling-inlet` | 挖开支撑可能让液体沿沙柱流下 | 检查 `source` 坐标，先隔离液体再重试 |
| `platform-placed` | 搭桥或修复地面 | type 和 style 分别记录平台方块类型和样式 |
| `rope-placed` / `light-placed` | 使用非常规绳子或放置火把 | item 为实际物品编号。水下只选防水火把，`rope-loot` 记录封水时回收的绳子 |
| `chest-stop` / `chest-unlocked` | 缺钥匙或已成功开锁 | gold-key 和 shadow-key 分别对应共享仓内的金钥匙和暗影钥匙。金钥匙仅在成功后消耗 |
| `light-mount-failed` | 候选挂点未能点亮工作面 | 核对坐标、火把类型和方块状态。机器人会继续尝试其他位置 |
| `no-light-site` | 当前段找不到可固定火把的位置，主井和侧井也已检查附近的横向矿道 | 在工作面附近补光后每秒自动复查。无固定照明时进度不会增加 |
| `supply-missing need=Torch` / `need=WaterTorch` | 需要火把或防水火把 | 开启自动照明并补货，或手动放灯。沿当前通道检查最多 24 格 |
| `storage-full` | 等待箱子空位 | 清理室内未上锁的箱子 |
| `site-rejected` 或 `access-failed` | 不开工或暂停 | 让控制室到井口之间有连续落脚点、台阶或绳子，留出两格宽、两格高净空 |
| `player/missing-floor` | 停止该分支 | 检查是否关闭填坑，补好地面后重试 |
| `player/placement-denied` | 放置失败，不扣物资 | 检查支撑面、液体和已有家具 |
| `player/protected-or-unsafe` | 避开控制室、矿区外线路、受保护物件和危险液体 | 优先改线，不要拆掉要保留的建筑 |
| `player/break-denied` 或 `player/tile-unchanged` | 停止破坏，保留现场 | 检查世界保护和其他模组限制 |
| `unsupported/unsupported-tile` | 当前采矿逻辑不支持该方块 | 记录名称和 ID，评估是否适合新增支持。检查是否有独立的共享镐力 `pick`提示 |

处理完矿道障碍后点击「重试受阻矿道」。如果已暂停，还要点击「开工 / 继续」。以上是代码中的预期分类，判断具体世界的问题时应以对应的现场日志为准。

排查频繁返航时，按机器人编号查找 `return reason=`。其中 `missing-supplies` 表示有矿道缺料且当前没有可接手的任务，`cargo-full` 表示下一件掉落物无法放入背包，`no-available-route` 表示暂无可接手的矿道，`paused` 表示作业暂停。`occupied` 是已用格数。`assign` 中出现 `underground=True` 表示机器人在井下接手了新任务。

临水矿脉可查 `shore-wait`（缺少石料）、`shore-resume`（重新认领工作面）、`shore-replace`（原位回填成功）及 `shore-skip`（保护或地形变化）。对照 `ore-loot` 查看实际收取数量。
