"""Generate the in-game chip catalogue and localizations (no dependencies)."""
from pathlib import Path
import json
import re

root = Path(__file__).resolve().parents[1]
rows = [
    ('BlankBoard', 'Blank Chip Board', '空白芯片基板', '', 1, ['g:BasicMetal:4','Glass:2','FallenStar'], 'Component for tier-one chips.', '一级芯片通用底材。'),
    ('LogicCircuit', 'Advanced Logic Circuit', '高级逻辑电路', '', 2, ['m:BlankBoard','Cog:5','Wire:10','g:MechSoul:2'], 'Component for tier-two chips.', '二级芯片通用底材。'),
    ('NanoMatrix', 'Nano Core Matrix', '纳米核心矩阵', '', 3, ['m:LogicCircuit','Nanites:10','MartianConduitPlating:10'], 'Component for tier-three chips.', '三级芯片通用底材。'),
    ('CombatBattery', 'Sentinel Battery', '哨兵电池', '', 1, ['g:BasicMetal:2','Gel:5','FallenStar'], 'Restores 35% charge using the management panel.', '在管理面板中使用，恢复 35% 电量。'),
    ('CombatCharger', 'Sentinel Charging Station', '哨兵充电站', '', 1, ['g:IronBar:8','Glass:4','m:CombatBattery'], 'Place it to charge a Sentinel within 7 tiles.', '放置后为 7 格内的战斗哨兵充电。'),
    ('UpgradeII', 'MK-II Retrofit', 'MK-II 改装套件', '', 2, ['HallowedBar:12','SoulofMight:8','SoulofSight:8'], 'Fit to a deployed MK-I in its management panel. Keeps all equipment.', '在管理面板升级已部署的 MK-I，保留全部装备。'),
    ('UpgradeIII', 'MK-III Retrofit', 'MK-III 改装套件', '', 3, ['Nanites:20','MartianConduitPlating:25','ChlorophyteBar:12'], 'Fit to a deployed MK-II in its management panel. Keeps all equipment.', '在管理面板升级已部署的 MK-II，保留全部装备。'),
    ('Stabilizer', 'Stabilizer Chip', '稳定器芯片', 'Fire', 1, ['m:BlankBoard','Lens:3','SharkFin:2'], 'Removes chassis spread; +5% damage.', '消除机体散布；伤害 +5%。'),
    ('Predictive', 'Predictive Fire Control Chip', '预判火控芯片', 'Fire', 2, ['m:Stabilizer','m:LogicCircuit','SoulofSight:5'], 'Predictive aim; +10% damage and +10 crit chance.', '预判瞄准；伤害 +10%，暴击率 +10 个百分点。'),
    ('Quantum', 'Quantum Overclock Chip', '量子超频芯片', 'Fire', 3, ['m:Predictive','m:NanoMatrix','SniperScope'], '+25% projectile speed, +15% attack speed and damage, +10 armor penetration.', '射弹速度 +25%，攻速和伤害 +15%，护甲穿透 +10。'),
    ('Sonar', 'Sonar Scanner Chip', '声呐扫描芯片', 'Function', 2, ['m:LogicCircuit','MechanicalLens','GlowingMushroom:15'], '+40% scan radius. Acquires blocked targets; only suitable attacks fire through cover.', '扫描距离 +40%。可锁定被遮挡目标，但只有适用的攻击能穿墙。'),
    ('Capacity', 'High-Capacity Battery Chip', '高容电池芯片', 'Power', 1, ['m:BlankBoard','MeteoriteBar:6','ManaCrystal'], '+50% capacity; magic conversion costs 15% less.', '最大电量 +50%；魔法折算耗电降低 15%。'),
    ('Inverter', 'Efficiency Inverter Chip', '节能变频芯片', 'Power', 2, ['m:Capacity','m:LogicCircuit','ManaFlower'], '+100% capacity; attacks cost 30% less (magic 40%).', '最大电量 +100%；攻击耗电降低 30%（魔法 40%）。'),
    ('Fusion', 'Fusion Core Chip', '聚变核心芯片', 'Power', 3, ['m:Inverter','m:NanoMatrix','Ectoplasm:10|LunarTabletFragment:8'], '+200% capacity, half attack cost, fast charge after three seconds without fighting.', '最大电量 +200%，攻击耗电减半，脱战 3 秒后快速回电。'),
    ('Solar', 'Solar Charging Chip', '太阳能充电芯片', 'Function', 1, ['m:BlankBoard','Glass:10','Sunflower','HellstoneBar:4'], 'Slowly recharges above the surface in daylight with clear sky.', '白天地表无遮挡时缓慢回电。'),
    ('Recycler', 'Ammo Recycling Chip', '弹药回收芯片', 'Supply', 1, ['m:BlankBoard','MusketBall:50|WoodenArrow:50','Bone:10'], '20% extra chance to save ammo.', '额外 20% 概率不消耗弹药。'),
    ('PrecisionFeed', 'Precision Feed Chip', '精密供弹芯片', 'Supply', 2, ['m:Recycler','m:LogicCircuit','AmmoBox'], '35% extra chance to save ammo; automatically moves to the next compatible slot.', '额外 35% 概率省弹；当前槽耗尽后自动使用下一格匹配弹药。'),
    ('SpatialSupply', 'Spatial Supply Chip', '空间补给芯片', 'Supply', 3, ['m:PrecisionFeed','m:NanoMatrix','VoidLens|PiggyBank+ShroomiteBar:8'], '50% extra ammo saving; in Guard mode draws from an explicitly bound nearby chest.', '额外 50% 概率省弹；驻守时从明确绑定的附近箱子补弹。'),
    ('MeleeModule', 'Melee Specialist Chip', '近战特化芯片', 'Function', 2, ['m:LogicCircuit','HellstoneBar:6','Chain:5'], 'Melee reach +20%; melee attacks cost 15% less.', '近战攻击距离 +20%，耗电降低 15%。'),
    ('MagicModule', 'Spell Specialist Chip', '法术特化芯片', 'Function', 2, ['m:LogicCircuit','ManaCrystal:2','FallenStar:5'], 'Magic attack damage +10%; magic attacks cost 15% less.', '魔法攻击伤害 +10%，耗电降低 15%。'),
    ('Alloy', 'Alloy Armor Chip', '合金装甲芯片', 'Armor', 1, ['m:BlankBoard','Obsidian:10','HellstoneBar:6'], '+40% durability, +12 defense, thermal protection.', '耐久上限 +40%，防御 +12，获得热防护。'),
    ('Deflector', 'Deflector Shield Chip', '偏导护盾芯片', 'Armor', 2, ['m:Alloy','m:LogicCircuit','CobaltShield','SoulofFright:5'], '+80% durability, +24 defense, no knockback; 0.5-second hit cooldown.', '耐久上限 +80%，防御 +24，免疫击退；受击冷却 0.5 秒。'),
    ('Nanorepair', 'Nano Self-Repair Chip', '纳米自修芯片', 'Armor', 3, ['m:Deflector','m:NanoMatrix','TurtleShell'], '+120% durability, +35 defense, 2% repair per second in combat; 60% faster reboot.', '耐久上限 +120%，防御 +35%；作战每秒修复 2%，停机修复用时缩短 60%。'),
]
def ingredient(s):
    parts=s.split(':')
    kind = parts.pop(0) if parts[0] in ('g','m') else ''
    name=parts[0]
    count=', '+parts[1] if len(parts)>1 else ''
    if kind=='m':
        return f'.AddIngredient<{name}>({count[2:]})'
    if kind=='g':
        arg='RecipeGroupID.IronBar' if name=='IronBar' else f'"VeejaRobotAssistant:{name}"'
        return f'.AddRecipeGroup({arg}{count})'
    return f'.AddIngredient(ItemID.{name}{count})'

from itertools import product
def write_components():
    s = ['// Generated by tools/combat_components.py.', 'using Terraria;', 'using Terraria.ID;', 'using Terraria.ModLoader;', '', 'namespace VeejaRobotAssistant.Content.Combat;', '']
    for k,en,zh,b,t,ingredients,*_ in rows:
        s.append(f'public sealed class {k} : '+('CombatChip' if b else 'CombatComponent')+'\n{')
        if b:
            s += [f'    internal override ChipBranch Branch => ChipBranch.{b};', f'    internal override int Level => {t};']
        if k=='CombatCharger':
            s += ['    public override void SetDefaults()', '    {', '        base.SetDefaults();', '        Item.DefaultToPlaceableTile((ushort)ModContent.TileType<CombatChargerTile>());', '    }']
        s += ['    public override void AddRecipes()', '    {']
        for choice in product(*(x.split('|') for x in ingredients)):
            recipe='CreateRecipe()'+''.join(ingredient(x) for source in choice for x in source.split('+'))
            if k=='UpgradeII':
                recipe+='.AddCondition(Terraria.Localization.Language.GetText("Mods.VeejaRobotAssistant.Combat.MechGate"), () => NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3)'
            if k=='UpgradeIII':
                recipe+='.AddCondition(Terraria.Localization.Language.GetText("Mods.VeejaRobotAssistant.Combat.MartianGate"), () => NPC.downedGolemBoss && NPC.downedMartians)'
            if k=='Sonar':
                s.append(f'        {recipe}.AddTile(TileID.TinkerersWorkbench).Register();')
            else:
                s.append(f'        Station({recipe}, {t}).Register();')
        s += ['    }', '}', '']
    (root/'Content/Combat/CombatComponents.cs').write_text('\n'.join(s),encoding='utf-8')
if __name__ == '__main__':
    write_components()
    for i,lang in enumerate(('en-US','zh-Hans')):
        p=root/f'Localization/{lang}_Mods.VeejaRobotAssistant.hjson'
        loc = p.read_text()
        block = []
        items = [('CombatFolded','Folded Combat Sentinel','折叠战斗哨兵','Deploys one configurable combat robot. Single player only.','部署一台可配置的战斗机器人。仅限单人。')]
        items += [(k,en,zh,help_en,help_zh) for k,en,zh,b,t,recipe,help_en,help_zh in rows]
        for k,en,zh,help_en,help_zh in items:
            block += [f'\t{k}: {{',f'\t\tDisplayName: {json.dumps((en,zh)[i],ensure_ascii=False)}',f'\t\tTooltip: {json.dumps((help_en,help_zh)[i],ensure_ascii=False)}','\t}']
        for item_key,*_ in items:
            loc = re.sub(r'(?m)^\t'+re.escape(item_key)+r': \{\n(?:\t\t[^\n]*\n)*\t\}\n', '', loc)
        loc=re.sub(r'(?m)^Items:\s*\{',lambda m:m.group(0)+'\n'+'\n'.join(block),loc,count=1)
        p.write_text(loc)
