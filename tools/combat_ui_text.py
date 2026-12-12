"""Insert/update the stable combat UI keys in both shipped languages."""
import json
import re
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
STRINGS = {
    'SelectedItemsGranted': ("Granted: {0}", "已发放：{0}"),
    'WoodlandGranted': ("Granted a Folded Woodland Sentinel.", "已发放折叠林地巡卫。"),
    'CommandInventoryFull': ("Free {0} regular inventory slots before claiming the kit. Nothing was granted.", "请先空出 {0} 个普通背包格；本次未发放任何物品。"),
    'CommandDescription': ("Select robot test equipment, farming supplies, or robot actions under /vjgs.", "使用 /vjgs 领取机器人测试装备和农用物品，或执行机器人操作。"),
    'CommandUsage': ("Usage: /vjgs garden|woodland|seeds|init; /vjgs combat [kit|robot|weapon|ammo|power|chip]; /vjgs s|r|name <name>.", "用法：/vjgs garden、woodland、seeds 或 init；/vjgs combat [kit|robot|weapon|ammo|power|chip]；/vjgs s、r 或 name <名字>。"),
    'ChassisGranted': ("Granted a folded MK-I Combat Sentinel. Use /vjgs combat for the full starter kit.", "已发放折叠战斗哨兵 MK-I。输入 /vjgs combat 可领取整套基础装备。"),
    'StarterKitGranted': ("Granted MK-I, a wooden bow, 200 wooden arrows, a stabilizer chip, 3 batteries, a charging station and 10 wires. Deploy it and open Manage to fit the bow and ammo.", "已发放 MK-I、木弓、200 支木箭、稳定器芯片、3 块电池、充电站和 10 根电线。部署后右键管理，装入武器和弹药。"),
    'Tier': ('Combat chassis tier: MK-{0}', '战斗机体等级：MK-{0}'),
    'Title': ('Combat Sentinel  /  MK-{0}', '战斗哨兵  /  MK-{0}'),
    'Talk': ('Fit a weapon, load matching ammo, or choose a patrol mode.', '装配武器、放入匹配弹药，或切换战斗模式。'),
    'SoloOnly': ('Combat Sentinels can only deploy and manage equipment in single player.', '战斗哨兵目前只在单人模式下部署与装配。'),
    'Limit': ('Recall the active Combat Sentinel before deploying another.', '请先收回已部署的战斗哨兵。'),
    'NeedInventory': ('Free one inventory slot to recall safely. No items were moved.', '请空出一格背包再收回；本次未移动任何物品。'),
    'Manage': ('Manage', '管理'),
    'Recall': ('Recall', '收回'),
    'Energy': ('Battery', '电量'),
    'Durability': ('Durability', '耐久'),
    'Weapons': ('Weapons', '武器'),
    'Ammo': ('Ammo', '弹药'),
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
    'FallbackOn': ('Emergency laser: on', '应急激光：开启'),
    'FallbackOff': ('Emergency laser: off', '应急激光：关闭'),
    'Bind': ('Bind ammo chest', '绑定补弹箱'),
    'Unbind': ('Unbind ammo chest', '解绑补弹箱'),
    'Charge': ('Use battery', '使用电池'),
    'Repair': ('Repair', '维修'),
    'Upgrade': ('Retrofit', '升级机体'),
    'BindHint': ('Needs Spatial Supply and a chest named VJ Ammo within 20 tiles.', '需装备空间补给，且锚点 20 格内有名为 VJ Ammo 的箱子。'),
    'BatteryHint': ('Needs a Sentinel Battery and room for more charge.', '需要背包里有哨兵电池，且电量未满。'),
    'RepairHint': ('Needs one Wire and missing durability.', '需要背包里有电线，且耐久未满。'),
    'UpgradeHint': ('Needs the next-tier retrofit kit in your inventory.', '需要背包里有下一阶的机体改装套件。'),
    'SlotRejected': ('Incompatible item or duplicate chip branch. Nothing was moved.', '物品不兼容，或同分支芯片已存在；未移动物品。'),
    'Ready': ('Ready', '已就绪'),
    'Fighting': ('Engaging target', '交战中'),
    'Empty': ('No compatible ammunition or weapon loaded', '未装武器或缺少匹配弹药'),
    'Battery': ('Not enough battery to fire', '电量不足，无法攻击'),
    'Unsupported': ('Weapon not supported', '不支持该武器'),
    'Disabled': ('Disabled; gear remains installed', '停机中，装备仍保留'),
    'Damaged': ('Chassis damaged', '机身受损'),
    'BasicMetal': ('Any Copper/Tin Bar', '任意铜锭／锡锭'),
    'MechSoul': ('Any Mechanical Boss Soul', '任意机械 Boss 魂'),
    'MechGate': ('Defeat all three mechanical bosses', '击败全部三位机械 Boss'),
    'MartianGate': ('Defeat Golem and complete Martian Madness', '击败石巨人并完成火星暴乱'),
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
