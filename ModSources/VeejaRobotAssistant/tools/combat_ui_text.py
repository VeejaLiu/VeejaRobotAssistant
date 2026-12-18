"""Insert/update the stable combat UI keys in both shipped languages."""
import json
import re
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
STRINGS = {
    'SelectedItemsGranted': ("Granted: {0}", "已发放：{0}"),
    'WoodlandGranted': ("Granted a Folded Woodland Sentinel.", "已发放折叠林地巡卫。"),
    'CommandInventoryFull': ("Free {0} regular inventory slots before claiming the kit. Nothing was granted.", "请先空出 {0} 个普通背包格；本次未发放任何物品。"),
    'CommandDescription': ("Select robot test equipment, farming supplies, or robot actions under /vjra.", "使用 /vjra 领取机器人测试装备和农用物品，或执行机器人操作。"),
    'CommandUsage': ('/vjra get garden (gardening) | woodland (forestry) | seeds (7 seeds) | chips (8 chips) | upgrade (upgrades)', '/vjra get garden (种植) | woodland (伐木) | seeds (七种种子) | chips (八种芯片) | upgrade (升级材料)'),
    'CommandGarden': ('/vjra status (s) or recall (r) for the first Garden Sentinel | name <name> for the nearest within 12 tiles', '/vjra status (s) 查看第一台园艺机器人 | recall (r) 收回第一台 | name <名字> 重命名 12 格内最近的一台'),
    'CommandCombat': ('/vjra get combat kit (default, single player only) | robot for MK-I only', '/vjra get combat kit 完整套装（默认，仅单人） | robot 仅领取 MK-I 机体'),
    'CommandSupplies': ('/vjra get combat weapon (bow) | ammo (arrows) | chip (Fire Control I)', '/vjra get combat weapon 木弓 | ammo 木箭 | chip 火控芯片 I'),
    'ChassisGranted': ("Granted a folded MK-I Combat Sentinel. Use /vjra get combat for the full starter kit.", "已发放折叠战斗哨兵 MK-I。输入 /vjra get combat 可领取整套基础装备。"),
    'StarterKitGranted': ("Granted MK-I, a wooden bow, 200 wooden arrows and a Fire Control Chip I. Deploy it and open Manage to fit the bow and ammo.", "已发放 MK-I、木弓、200 支木箭、火控芯片 I。部署后右键管理，装入武器和弹药。"),
    'Tier': ('Combat chassis tier: MK-{0}', '战斗机体等级：MK-{0}'),
    'Title': ('Combat Sentinel  /  MK-{0}', '战斗哨兵  /  MK-{0}'),
    'Talk': ('Fit a weapon, load matching ammo, or choose a patrol mode.', '装配武器、放入匹配弹药，或切换战斗模式。'),
    'MultiplayerHelp': ('Use /robot {0} put to equip your held item, take 1 to remove slot 1, or mode escort to follow you.', '输入 /robot {0} put 装备手持物品，使用 take 1 取出第一格，使用 mode escort 切换跟随。'),
    'Limit': ('No clear space nearby. Move to an open area to deploy this sentinel.', '附近没有足够的部署空间，请移至开阔处。'),
    'NeedInventory': ('Free one inventory slot to recall safely. No items were moved.', '请空出一格背包再收回；本次未移动任何物品。'),
    'Manage': ('Manage', '管理'),
    'Recall': ('Recall', '收回'),
    'Durability': ('Durability', '耐久'),
    'Weapons': ('Weapons', '武器'),
    'Ammo': ('Ammo', '弹药'),
    'TabEquipment': ('Equipment', '装备'),
    'TabBackpack': ('Backpack', '背包'),
    'TabSettings': ('Combat settings', '战斗设置'),
    'TabUpgrades': ('Upgrades', '机体升级'),
    'EquipmentHelp': ('Drag items from your inventory to the matching slots.', '从玩家背包拖动物品到对应的装备槽。'),
    'SlotHelp': ('Counts show unlocked slots. Upgrade to unlock slots marked ×.', '数字表示已解锁槽位与总槽位，升级机体可解锁标有 × 的槽位。'),
    'BagUsed': ('{0}/{1} slots', '已用 {0}/{1} 格'),
    'ModeLabel': ('Mode', '战斗模式'),
    'PriorityLabel': ('Priority', '索敌优先级'),
    'Anchor': ('Anchor ({0}, {1})', '锚点（{0}，{1}）'),
    'PatrolRadius': ('Patrol range', '巡逻范围'),
    'Capacity': ('Weapons {0}   ·   Ammo {1}   ·   Chips {2}', '武器槽 {0}   ·   弹药槽 {1}   ·   芯片槽 {2}'),
    'KitReady': ('Kit ready', '套件已备齐'),
    'KitMissing': ('Need an unfavorited kit', '缺少未收藏的升级套件'),
    'UpgradeDone': ('Chassis upgraded', '机体升级完成'),
    'Backpack': ('Backpack  •  Shift-click to transfer', '背包  ·  Shift 点击快速存取'),
    'BackpackRejected': ('Backpack full or folded robot cannot be stored.', '背包已满或无法存放折叠机器人。'),
    'Chips': ('Chips', '芯片'),
    'Mode': ('Mode: {0}', '模式：{0}'),
    'Priority': ('Target: {0}', '索敌：{0}'),
    'Guard': ('Guard', '驻守'),
    'Escort': ('Escort', '护卫'),
    'Patrol': ('Patrol', '巡逻'),
    'Nearest': ('Nearest', '最近目标'),
    'Strongest': ('Highest HP', '血量最高'),
    'Boss': ('Boss first', 'Boss 优先'),
    'Reanchor': ('Anchor here', '锚点设为当前位置'),
    'Range': ('Range: ±{0} tiles', '范围：左右 {0} 格'),
    'UpgradeToII': ('MK-II · +1 chip, +2 ammo slots', '升至 MK-II · 芯片槽 +1，弹药槽 +2'),
    'UpgradeToIII': ('MK-III · +1 chip, +1 weapon slot', '升至 MK-III · 芯片槽 +1，武器槽 +1'),
    'MaxTier': ('MK-III · Fully upgraded', 'MK-III · 已满级'),
    'BaseVitals': ('Max HP {0} · Recovery {1}%/s · Repair {2} s', '生命上限 {0} · 脱战恢复 {1}%/秒 · 维修 {2} 秒'),
    'KitIIHint': ('MK-II · Iron/Lead ×10 · Silver/Tungsten ×5', 'MK-II · 铁/铅锭 ×10 · 银/钨锭 ×5'),
    'KitIIIHint': ('MK-III · Gold/Platinum ×10 · gems ×3', 'MK-III · 金/铂金锭 ×10 · 任意宝石 ×3'),
    'WeaponRejected': ('Unsupported weapon. Try a vanilla repeater, Molten Fury, Phoenix Blaster or Laser Rifle.', '暂不支持这件武器。可尝试原版矿石连弩、熔火之怒、凤凰爆破枪或激光步枪。'),
    'SlotRejected': ('Incompatible item or duplicate chip branch. Nothing was moved.', '物品不兼容，或同分支芯片已存在；未移动物品。'),
    'Ready': ('Ready', '已就绪'),
    'Fighting': ('Engaging target', '交战中'),
    'Empty': ('No weapon or matching ammo — automatic laser ready', '未装武器或缺少匹配弹药，自动使用应急激光'),
    'Unsupported': ('Weapon not supported', '不支持该武器'),
    'Disabled': ('Auto-repair in progress — {0}s remaining', '自动维修中，剩余 {0} 秒'),
    'Damaged': ('Chassis damaged', '机身受损'),
    'BasicMetal': ('Any Copper/Tin Bar', '任意铜锭／锡锭'),
    'SilverTier': ('Any Silver/Tungsten Bar', '任意银锭／钨锭'),
    'ChipGem': ('Any Gem', '任意宝石'),
    'GoldTier': ('Any Gold/Platinum Bar', '任意金锭／铂金锭'),
}
if __name__=='__main__':
    for i,lang in enumerate(('en-US','zh-Hans')):
        path=ROOT/f'Localization/{lang}_Mods.VeejaRobotAssistant.hjson'
        text=path.read_text()
        text=re.sub(r'(?ms)^Combat: \{\n.*?^\}\n?', '', text)
        text=re.sub(r'(?m)^\tCombatSentinel.DisplayName:.*\n', '', text)
        text=re.sub(r'(?m)^NPCs: \{', lambda m:m.group(0)+'\n\tCombatSentinel.DisplayName: '+json.dumps(('Combat Sentinel','战斗哨兵')[i],ensure_ascii=False), text)
        text=text.rstrip()+'\n\nCombat: {\n'+'\n'.join('\t'+k+': '+json.dumps(v[i], ensure_ascii=False) for k,v in STRINGS.items())+'\n}\n'
        path.write_text(text)
