// Ingredient IDs match the C# recipe types or recipe groups.
export const materials = {
  IronBar:['铁锭或铅锭','Iron or Lead Bar'], BasicMetal:['铜锭或锡锭','Copper or Tin Bar'],
  Wood:['任意木材','Any wood'], FallenStar:['坠落之星','Fallen Star'], Glass:['玻璃','Glass'],
  DaybloomSeeds:['太阳花种子','Daybloom Seeds'], ClayPot:['黏土盆','Clay Pot'],
  axe:['铜斧或锡斧','Copper or Tin Axe'], Acorn:['橡实','Acorn'],
  WoodFishingPole:['木制钓竿','Wood Fishing Pole'], Worm:['蠕虫','Worm'],
  pickaxe:['普通镐','standard pickaxe'], Torch:['火把','Torch'], Lens:['晶状体','Lens'],
  BugNet:['虫网','Bug Net'], ChipGem:['任意宝石','Any gem'],
  SilverTier:['银锭或钨锭','Silver or Tungsten Bar'], GoldTier:['金锭或铂金锭','Gold or Platinum Bar'],
  FireGem:['红宝石或钻石','Ruby or Diamond'], SupplyGem:['黄玉、琥珀或钻石','Topaz, Amber or Diamond'],
  ArmorGem:['蓝宝石或钻石','Sapphire or Diamond'], RepairGem:['翡翠或钻石','Emerald or Diamond'],
  Ammo:['木箭或火枪子弹（任选一种）','Wooden Arrow or Musket Ball (one kind)'],
  LesserHealingPotion:['弱效治疗药水','Lesser Healing Potion']
}

export const questRewards = {
  AnglerToken: { mod:'SuckUpAngler', page:'angler/index', name:['渔夫之证','Angler Token'] }
}

export const items = {}
function item(id, mod, folder, page, zh, en, recipe) {
  items[id] = { id, mod, folder, page, name:[zh,en], recipe }
}
item('BlankRobot','VeejaRobotAssistant','Shared','robots/index','空白机器人','Blank Robot',{IronBar:10,BasicMetal:10,Wood:10,FallenStar:1})
item('GardenSentinelRemote','VeejaRobotAssistant','Garden','robots/garden','折叠花圃巡卫','Folded Garden Sentinel',{BlankRobot:1,DaybloomSeeds:3,ClayPot:3})
item('WoodlandSentinelRemote','VeejaRobotAssistant','Woodland','robots/woodland','折叠林地巡卫','Folded Woodland Sentinel',{BlankRobot:1,axe:1,Acorn:10})
item('FishingSentinelRemote','VeejaRobotAssistant','Fishing','robots/angler','折叠钓鱼哨兵','Folded Fishing Sentinel',{BlankRobot:1,WoodFishingPole:1,Worm:3})
item('MiningComputer','VeejaRobotAssistant','Mining','robots/mining','采矿控制电脑','Mining Control Computer',{IronBar:10,BasicMetal:5,Glass:4,FallenStar:1})
item('MiningRemote','VeejaRobotAssistant','Mining','robots/mining','折叠采矿哨兵','Folded Mining Sentinel',{BlankRobot:1,pickaxe:1,Torch:10})
item('CombatFolded','VeejaRobotAssistant','Combat','robots/combat','折叠战斗哨兵','Folded Combat Sentinel',{BlankRobot:1,Lens:2})
item('AutomaticBugNet','AutoFishingByVeeja','','fishing/index','自动虫网','Automatic Bug Net',{BugNet:1,ChipGem:1})
const part = (id,zh,en,recipe) => item(id,'VeejaRobotAssistant','Combat','robots/combat',zh,en,recipe)
part('UpgradeII','MK-II 改装套件','MK-II Retrofit',{IronBar:10,SilverTier:5})
part('UpgradeIII','MK-III 改装套件','MK-III Retrofit',{GoldTier:10,ChipGem:3})
part('BlankBoard','空白芯片模板','Blank Chip Template',{BasicMetal:3,Glass:2})
part('Stabilizer','火控芯片 I','Fire Control Chip I',{BlankBoard:1,Lens:2})
part('Predictive','火控芯片 II','Fire Control Chip II',{Stabilizer:1,GoldTier:5,FireGem:3})
part('Recycler','供弹芯片 I','Supply Chip I',{BlankBoard:1,Ammo:25})
part('PrecisionFeed','供弹芯片 II','Supply Chip II',{Recycler:1,GoldTier:5,SupplyGem:3})
part('Alloy','装甲芯片 I','Armor Chip I',{BlankBoard:1,IronBar:5})
part('Deflector','装甲芯片 II','Armor Chip II',{Alloy:1,GoldTier:5,ArmorGem:3})
part('RepairChipI','自修芯片 I','Self-Repair Chip I',{BlankBoard:1,LesserHealingPotion:3})
part('RepairChipII','自修芯片 II','Self-Repair Chip II',{RepairChipI:1,GoldTier:5,RepairGem:3})

export const tracks = {
  GardenSentinelRemote:8, WoodlandSentinelRemote:8, FishingSentinelRemote:8, MiningRemote:15
}
export const chips = ['Predictive','PrecisionFeed','Deflector','RepairChipII']
export function plan(id, {speed=1,storage=1,tier=1,computer=false,selected=[]}={}) {
  const parts = {[id]:1}
  if (tracks[id]) {
    const levels = id === 'FishingSentinelRemote' ? [storage] : [speed,storage]
    for (const level of levels) {
      if (level >= 2) parts.IronBar = (parts.IronBar || 0) + tracks[id]
      if (level >= 3) parts.GoldTier = (parts.GoldTier || 0) + tracks[id]
    }
    if (id === 'MiningRemote' && computer) parts.MiningComputer = 1
  }
  if (id === 'CombatFolded') {
    if (tier >= 2) parts.UpgradeII = 1
    if (tier >= 3) parts.UpgradeIII = 1
    for (const chip of selected.slice(0,tier)) parts[chip] = 1
  }
  return parts
}
export function totals(parts, count=1) {
  const result = {}
  function visit(recipe,n) {
    for (const [id,amount] of Object.entries(recipe)) {
      if (items[id]) visit(items[id].recipe,amount*n)
      else result[id] = (result[id] || 0) + amount*n
    }
  }
  visit(parts,count)
  return result
}

// Only the folded miner scales with crew size. The station and fleet upgrades are shared.
export function shoppingList(parts, count) {
  if (parts.MiningRemote) return totals({...parts, MiningRemote:count})
  return totals(parts,count)
}

export const modCatalog = [
  {
    id: 'VeejaRobotAssistant',
    slug: 'robots',
    zh: '机器人助手',
    en: 'Robot Assistant',
    gifs: 'garden woodland mining combat',
    summary: [
      '部署五种机器人，打理花圃、林地、钓鱼、采矿和战斗。',
      'Deploy five sentinels for gardening, forestry, fishing, mining and combat.'
    ]
  },
  {
    id: 'AutoFishingByVeeja',
    slug: 'fishing',
    zh: '自动钓鱼',
    en: 'Auto Fishing',
    gifs: 'bobber',
    summary: [
      '一键抛竿、收线和选饵，用自动虫网补充鱼饵。',
      'Cast, reel and pick bait with one key. Restock with the automatic bug net.'
    ]
  },
  {
    id: 'SuckUpAngler',
    slug: 'angler',
    zh: '舔狗渔夫',
    en: 'The Suck-Up Angler',
    gifs: '',
    summary: [
      '一天连续完成渔夫任务，赚取渔夫之证兑换钓竿、套装与配饰。',
      'Repeat Angler quests all day and spend Angler Tokens on rods and gear.'
    ]
  },
  {
    id: 'NPCHappinessDisplay',
    slug: 'town',
    zh: 'NPC 幸福度显示',
    en: 'NPC Happiness Display',
    gifs: 'neighbors',
    summary: [
      '查看邻居距离与商店折扣，找出最合适的住房安排。',
      'Check housing distances and shop discounts before moving your NPCs.'
    ]
  },
  {
    id: 'KeepRunning',
    slug: 'running',
    zh: '后台运行',
    en: 'Keep Running',
    gifs: 'alt-tab',
    summary: [
      '切换窗口时让单人世界继续运转，随时控制暂停。',
      'Keep your world moving while you switch windows in single player.'
    ]
  }
]

export const releases = {
  robots: {
    workshopVersion: '0.3.0',
    status: 'published',
    date: '2026-12-20',
    workshopUrl: 'https://steamcommunity.com/sharedfiles/filedetails/?id=3784389223',
    videoUrl: 'https://youtu.be/OYOBNlyNP2w',
    statusText: ['已上架', 'Published']
  },
  fishing: {
    workshopVersion: '2.0.0',
    status: 'published',
    date: '2026-12-20',
    workshopUrl: 'https://steamcommunity.com/sharedfiles/filedetails/?id=3857187725',
    videoUrl: null,
    statusText: ['已上架', 'Published']
  },
  angler: {
    workshopVersion: '1.0.0',
    status: 'published',
    date: '2026-12-20',
    workshopUrl: 'https://steamcommunity.com/sharedfiles/filedetails/?id=3859040133',
    videoUrl: null,
    statusText: ['已上架', 'Published']
  },
  town: {
    workshopVersion: '1.0.0',
    status: 'review',
    date: '2026-12-17',
    workshopUrl: 'https://steamcommunity.com/sharedfiles/filedetails/?id=3857681220',
    videoUrl: null,
    statusText: ['已提交审核', 'Submitted for review']
  },
  running: {
    workshopVersion: '1.0.0',
    status: 'review',
    date: '2026-12-17',
    workshopUrl: 'https://steamcommunity.com/sharedfiles/filedetails/?id=3857684647',
    videoUrl: null,
    statusText: ['已提交审核', 'Submitted for review']
  }
}

export function releaseLabel(mod, lang) {
  const rel = releases[mod]
  if (!rel) return ''
  return rel.workshopVersion ? `v${rel.workshopVersion} · ${rel.statusText[lang]}` : rel.statusText[lang]
}

export const sentinels = {
  garden: {
    itemId: 'GardenSentinelRemote',
    slug: 'garden',
    name: ['花圃巡卫', 'Garden Sentinel'],
    role: ['自动收获成熟草药并按策略补种', 'Harvests mature potion herbs and replants seeds'],
    materials: ['空白机器人 + 太阳花种子 ×3 + 黏土盆 ×3', 'Blank Robot + 3 Daybloom Seeds + 3 Clay Pots'],
    tracks: ['speed', 'storage'],
    trackLabel: ['移速、仓库', 'Speed, Storage'],
    prerequisite: ['工作区内摆放黏土盆或种植盆，仓库放入草药种子', 'Clay pots or planter boxes in the area and herb seeds in Warehouse'],
    hp: 250,
    fleet: false,
    costPerStep: 8
  },
  woodland: {
    itemId: 'WoodlandSentinelRemote',
    slug: 'woodland',
    name: ['林地巡卫', 'Woodland Sentinel'],
    role: ['砍伐森林与神圣之地树木并补种橡实', 'Fells forest and Hallow trees and replants acorns'],
    materials: ['空白机器人 + 铜/锡斧 ×1 + 橡实 ×10', 'Blank Robot + 1 Copper/Tin Axe + 10 Acorns'],
    tracks: ['speed', 'storage'],
    trackLabel: ['移速、仓库', 'Speed, Storage'],
    prerequisite: ['地表预留合适净空，仓库放入橡实并留空位', 'Cleared planting ground, acorns and free slots in Warehouse'],
    hp: 300,
    fleet: false,
    costPerStep: 8
  },
  angler: {
    itemId: 'FishingSentinelRemote',
    slug: 'angler',
    name: ['钓鱼哨兵', 'Fishing Sentinel'],
    role: ['在岸边自动抛竿钓鱼并收集渔获', 'Casts from shore and collects catches automatically'],
    materials: ['空白机器人 + 木制钓竿 ×1 + 蠕虫 ×3', 'Blank Robot + 1 Wood Fishing Pole + 3 Worms'],
    tracks: ['storage'],
    trackLabel: ['仅仓库', 'Storage only'],
    prerequisite: ['岸边可达液面（≥75 有效液体格）且至少留 1 个空货位', 'Reachable pond (≥75 liquid tiles) and at least 1 free cargo slot'],
    hp: 250,
    fleet: false,
    costPerStep: 8
  },
  mining: {
    itemId: 'MiningRemote',
    slug: 'mining',
    name: ['采矿哨兵', 'Mining Sentinel'],
    role: ['配合控制电脑挖掘竖井与矿道、追踪矿脉', 'Digs shafts, side tunnels and ore veins with a control computer'],
    materials: ['空白机器人 + 普通镐 ×1 + 火把 ×10', 'Blank Robot + 1 standard pickaxe + 10 Torches'],
    tracks: ['speed', 'storage'],
    trackLabel: ['全队移速、全队货仓', 'Fleet Speed, Fleet Storage'],
    prerequisite: ['合格控制室内安装采矿控制电脑并装入共享镐', 'Mining Control Computer in a valid room with a shared pickaxe'],
    hp: null,
    fleet: true,
    costPerStep: 15
  },
  combat: {
    itemId: 'CombatFolded',
    slug: 'combat',
    name: ['战斗哨兵', 'Combat Sentinel'],
    role: ['驻守、护卫或巡逻作战，装备武器、弹药与芯片', 'Guards, escorts or patrols with weapons, ammo and chips'],
    materials: ['空白机器人 + 晶状体 ×2', 'Blank Robot + 2 Lenses'],
    tracks: ['chassis'],
    trackLabel: ['机体 MK-I–III、四系芯片', 'Chassis MK-I–III, 4 chip families'],
    prerequisite: ['放入武器与弹药（无武器时使用备用激光）', 'Equip weapons and ammo (uses fallback laser if empty)'],
    hp: 600,
    fleet: false,
    costPerStep: null
  }
}

export const upgradeTiers = [
  { tier: 'I', slots: 20, speed: 100, bar: null },
  { tier: 'II', slots: 40, speed: 150, bar: 'IronBar' },
  { tier: 'III', slots: 60, speed: 200, bar: 'GoldTier' }
]

export const combatChassis = [
  {
    tier: 'MK-I', sprite: '/CombatFolded.png', weapons: 1, ammo: 2, chips: 1,
    hp: 600, regen: '0.5%', repairSec: 60,
    retrofit: ['初始', 'Initial']
  },
  {
    tier: 'MK-II', sprite: '/CombatFoldedTier2.png', weapons: 1, ammo: 4, chips: 2,
    hp: 1000, regen: '1%', repairSec: 30,
    retrofit: ['铁/铅锭 ×10、银/钨锭 ×5', '10 Iron/Lead + 5 Silver/Tungsten Bars']
  },
  {
    tier: 'MK-III', sprite: '/CombatFoldedTier3.png', weapons: 2, ammo: 4, chips: 3,
    hp: 1600, regen: '1.5%', repairSec: 15,
    retrofit: ['金/铂金锭 ×10、任意宝石 ×3', '10 Gold/Platinum Bars + 3 gems']
  }
]

export const combatChips = [
  {
    family: ['火控', 'Fire Control'],
    t1Id: 'Stabilizer', t2Id: 'Predictive',
    t1Recipe: ['晶状体 ×2', '2 Lenses'],
    t2Recipe: ['红宝石 ×3', '3 Rubies'],
    t1Effect: ['消除机体散布，预判移动，伤害 +5%', 'Removes chassis spread, leads moving targets and adds 5% damage'],
    t2Effect: ['保留瞄准效果，伤害 +10%，暴击率 +10 个百分点', 'Same aim benefits, +10% damage and +10 percentage points of critical chance']
  },
  {
    family: ['供弹', 'Supply'],
    t1Id: 'Recycler', t2Id: 'PrecisionFeed',
    t1Recipe: ['木箭 ×25 或火枪子弹 ×25', '25 Wooden Arrows or 25 Musket Balls'],
    t2Recipe: ['黄玉或琥珀共 3 颗', '3 Topaz or Amber'],
    t1Effect: ['额外 25% 概率省弹，自动从背包补充空槽', '25% extra ammo saving chance and auto-refill from the backpack'],
    t2Effect: ['额外 50% 概率省弹，自动补充，槽满时可直接使用背包弹药', '50% extra chance, auto-refill and direct backpack use when slots are full']
  },
  {
    family: ['装甲', 'Armor'],
    t1Id: 'Alloy', t2Id: 'Deflector',
    t1Recipe: ['铁锭或铅锭 ×5', '5 Iron/Lead Bars'],
    t2Recipe: ['蓝宝石 ×3', '3 Sapphires'],
    t1Effect: ['生命上限 +30%，固定减伤 10', '+30% max HP, 10 less damage per hit'],
    t2Effect: ['生命上限 +60%，固定减伤 20，免疫击退', '+60% max HP, 20 less damage per hit and knockback immunity']
  },
  {
    family: ['自修', 'Self-Repair'],
    t1Id: 'RepairChipI', t2Id: 'RepairChipII',
    t1Recipe: ['弱效治疗药水 ×3', '3 Lesser Healing Potions'],
    t2Recipe: ['翡翠 ×3', '3 Emeralds'],
    t1Effect: ['脱战恢复 +50%，停机维修时间缩短 25%', '+50% out-of-combat recovery, 25% shorter downtime'],
    t2Effect: ['脱战恢复翻倍，维修时间减半，战斗中每秒恢复最大生命值的 0.5%', 'Double out-of-combat recovery, half downtime, 0.5% max HP per second during combat']
  }
]

export const configs = {
  mining: [
    { key: 'Preview', name: ['矿井预览', 'Mine preview'], defaultVal: ['开', 'On'], effect: ['在世界中绘制竖井与矿道规划线', 'Draws planned shaft and tunnel outlines in the world'], when: ['调整深度和单侧长度时开启确认路线', 'Keep on while planning depth and reach'] },
    { key: 'Rope', name: ['主井与辅助绳井', 'Main and side ropes'], defaultVal: ['开', 'On'], effect: ['自动在主井与绕行井铺设绳索', 'Places rope along main and detour shafts'], when: ['需要下井通行或绕行湖泊时必须开启', 'Required for vertical access and lake detours'] },
    { key: 'Lights', name: ['自动照明', 'Place torches'], defaultVal: ['开', 'On'], effect: ['沿途放置火把（水下需防水火把）', 'Places torches along routes (waterproof underwater)'], when: ['常规开采保持开启；自带照明可关闭省火把', 'Keep on normally; turn off if lighting manually'] },
    { key: 'Bridge', name: ['填坑搭桥', 'Fill floor gaps'], defaultVal: ['开', 'On'], effect: ['用平台、石材或木材补平矿道底面缺口', 'Bridges floor gaps with platforms, stone or wood'], when: ['洞穴空洞较多时保持开启', 'Keep on across caverns and drops'] },
    { key: 'Track', name: ['追踪附近矿脉', 'Follow nearby ore'], defaultVal: ['开', 'On'], effect: ['发现邻近矿石时顺路挖完整条矿脉', 'Follows adjacent ore veins automatically'], when: ['以采矿为主时开启；只想直挖井道可关闭', 'Keep on for ore; turn off for straight shafts only'] },
    { key: 'PreventFlooding', name: ['防洪绕行', 'Prevent flooding'], defaultVal: ['开', 'On'], effect: ['遇到液体时尝试封堵或从辅助绳井绕行', 'Seals liquids or detours via side shafts'], when: ['地下湖泊或岩浆较多时保持开启', 'Keep on around underground lakes or lava'] },
    { key: 'CollectTerrain', name: ['不收集石块和泥土', 'Leave stone and dirt'], defaultVal: ['关', 'Off'], effect: ['开启后跳过收集石块与泥土，节省货仓', 'Skips stone and dirt drops to save cargo space'], when: ['只想保留矿物、减少满载返航时开启', 'Turn on to prioritize ore and reduce return trips'] },
    { key: 'SupplyReturn', name: ['缺料返航', 'Return for supplies'], defaultVal: ['开', 'On'], effect: ['耗材用尽时自动返回控制室补给', 'Returns to the control room when supplies run out'], when: ['挂机自动开采时保持开启', 'Keep on for unattended mining'] },
    { key: 'FullReturn', name: ['满载返航', 'Return when full'], defaultVal: ['开', 'On'], effect: ['货仓装满时自动回城卸货到箱子', 'Returns to unload into room chests when full'], when: ['常规开采保持开启', 'Keep on for normal operation'] }
  ],
  fishing: [
    { key: 'Enabled', name: ['启用自动钓鱼', 'Enable auto fishing'], defaultVal: ['开', 'On'], effect: ['允许按 K 启动或停止自动抛竿与收线', 'Allows toggling automatic casting with K'], when: ['临时停用快捷键时关闭', 'Turn off to disable the hotkey temporarily'] },
    { key: 'BaitOrder', name: ['选饵顺序', 'Bait priority'], defaultVal: ['最高饵力', 'Highest'], effect: ['可选最高饵力、最低饵力或游戏默认顺序', 'Choose Highest, Lowest or GameOrder'], when: ['想先消耗低级鱼饵时改为最低饵力', 'Switch to Lowest to use weak bait first'] },
    { key: 'FastMode', name: ['极速模式', 'Fast mode'], defaultVal: ['关', 'Off'], effect: ['省去咬钩和收线后的额外等待间隔', 'Skips extra waits after bites and retrieval'], when: ['追求最高钓鱼效率时开启', 'Turn on for maximum catch speed'] },
    { key: 'NetEnabled', name: ['启用自动虫网', 'Enable automatic net'], defaultVal: ['开', 'On'], effect: ['背包携带自动虫网时自动捕捉附近小动物', 'Catches nearby critters when carried in inventory'], when: ['不想自动抓小动物时关闭', 'Turn off when you want to leave critters untouched'] },
    { key: 'CatchMode', name: ['虫网捕捉模式', 'Catch filter'], defaultVal: ['仅捕捉鱼饵', 'BaitOnly'], effect: ['可选仅捕捉鱼饵、全部小动物或仅指定列表', 'Choose BaitOnly, All or Selected'], when: ['需要收集非鱼饵小动物时切换为全部或指定', 'Switch to All or Selected for non-bait critters'] }
  ],
  angler: [
    { key: 'RepeatQuests', name: ['连续发布任务', 'Repeat quests'], defaultVal: ['开', 'On'], effect: ['任意玩家交鱼后立即为全服刷新下一单（服务端配置，保存后从下一次交鱼生效）', 'Refreshes a new quest for everyone right after any turn-in (server config, applies from next turn-in)'], when: ['想恢复每天仅一次任务但保留渔夫之证奖励时关闭', 'Turn off to restore the daily quest limit while keeping Angler Token rewards'] }
  ],
  running: [
    { key: 'RunInBackground', name: ['后台运行', 'Run in background'], defaultVal: ['开', 'On'], effect: ['单人世界切出窗口时保持游戏运转（客户端配置，保存后即时生效）', 'Keeps single-player worlds running while unfocused (client-side, live toggle)'], when: ['希望恢复原版切窗自动暂停时关闭', 'Turn off to restore vanilla pause-on-unfocus'] }
  ]
}
