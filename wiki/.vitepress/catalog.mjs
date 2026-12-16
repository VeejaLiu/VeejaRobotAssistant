// Ingredient IDs match the C# recipe types or recipe groups.
export const materials = {
  IronBar:['铁锭或铅锭','Iron or Lead Bar'], BasicMetal:['铜锭或锡锭','Copper or Tin Bar'],
  Wood:['任意木材','Any wood'], FallenStar:['坠落之星','Fallen Star'], Glass:['玻璃','Glass'],
  DaybloomSeeds:['太阳花种子','Daybloom Seeds'], ClayPot:['粘土盆','Clay Pot'],
  axe:['铜斧或锡斧','Copper or Tin Axe'], Acorn:['橡实','Acorn'],
  WoodFishingPole:['木制钓竿','Wood Fishing Pole'], Worm:['蠕虫','Worm'],
  pickaxe:['铁镐或铅镐','Iron or Lead Pickaxe'], Torch:['火把','Torch'], Lens:['晶状体','Lens'],
  BugNet:['虫网','Bug Net'], ChipGem:['任意宝石','Any gem'],
  SilverTier:['银锭或钨锭','Silver or Tungsten Bar'], GoldTier:['金锭或铂金锭','Gold or Platinum Bar'],
  FireGem:['红宝石或钻石','Ruby or Diamond'], SupplyGem:['黄玉、琥珀或钻石','Topaz, Amber or Diamond'],
  ArmorGem:['蓝宝石或钻石','Sapphire or Diamond'], RepairGem:['翡翠或钻石','Emerald or Diamond'],
  Ammo:['木箭或火枪子弹（任选一种）','Wooden Arrow or Musket Ball (one kind)'],
  LesserHealingPotion:['弱效治疗药水','Lesser Healing Potion']
}

export const items = {}
function item(id, folder, page, zh, en, recipe) {
  items[id] = { id, folder, page, name:[zh,en], recipe }
}
item('BlankRobot','Shared','robots','空白机器人','Blank Robot',{IronBar:10,BasicMetal:10,Wood:10,FallenStar:1})
item('GardenSentinelRemote','Garden','garden','折叠花圃巡卫','Folded Garden Sentinel',{BlankRobot:1,DaybloomSeeds:3,ClayPot:3})
item('WoodlandSentinelRemote','Woodland','woodland','折叠林地巡卫','Folded Woodland Sentinel',{BlankRobot:1,axe:1,Acorn:10})
item('FishingSentinelRemote','Fishing','angler','折叠钓鱼哨兵','Folded Fishing Sentinel',{BlankRobot:1,WoodFishingPole:1,Worm:3})
item('MiningComputer','Mining','mining','采矿控制电脑','Mining Control Computer',{IronBar:10,BasicMetal:5,Glass:4,FallenStar:1})
item('MiningRemote','Mining','mining','折叠采矿哨兵','Folded Mining Sentinel',{BlankRobot:1,pickaxe:1,Torch:10})
item('CombatFolded','Combat','combat','折叠战斗哨兵','Folded Combat Sentinel',{BlankRobot:1,Lens:2})
item('AutomaticBugNet','','fishing','自动虫网','Automatic Bug Net',{BugNet:1,ChipGem:1})
const part = (id,zh,en,recipe) => item(id,'Combat','combat',zh,en,recipe)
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
