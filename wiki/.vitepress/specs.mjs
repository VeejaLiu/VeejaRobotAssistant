import { materials, sentinels, upgradeTiers, combatChassis, combatChips, configs } from './catalog.mjs'

function costLabel(sentinel, bar, l) {
  if (!bar) return l ? 'Base' : '初始'
  const count = sentinel.costPerStep
  const mat = materials[bar][l]
  return l ? `${count} ${mat}s` : `${mat} ×${count}`
}

export function renderSpec(key, l) {
  const t = (zh, en) => (l ? en : zh)

  if (key === 'overview') {
    const header = `| ${t('机器人', 'Sentinel')} | ${t('用途', 'Role')} | ${t('职业材料', 'Specialty materials')} | ${t('升级线', 'Upgrades')} | ${t('前置条件', 'Prerequisites')} |`
    const sep = '| --- | --- | --- | --- | --- |'
    const rows = Object.values(sentinels).map(s =>
      `| ![${s.name[l]}](/${s.itemId}.png) [${s.name[l]}](./${s.slug}.md) | ${s.role[l]} | ${s.materials[l]} | ${s.trackLabel[l]} | ${s.prerequisite[l]} |`
    )
    return ['<div class="sentinel-overview">', '', header, sep, ...rows, '', '</div>'].join('\n')
  }

  if (key.endsWith('-upgrades')) {
    const slug = key.replace(/-upgrades$/, '')
    const info = sentinels[slug]
    if (!info) throw new Error('Unknown sentinel spec: ' + key)
    const hasSpeed = info.tracks.includes('speed')
    const isFleet = Boolean(info.fleet)
    const costHead = hasSpeed
      ? (isFleet ? t('每条升级线本级消耗', 'Cost per track') : t('每条路线本级消耗', 'Cost per track'))
      : t('本级消耗', 'Cost')
    const storageHead = isFleet ? t('仓储线每台容量', 'Storage per miner') : t('仓库', 'Storage')
    const speedHead = isFleet ? t('全队移速', 'Fleet speed') : t('移速', 'Speed')
    const cols = hasSpeed
      ? [t('等级', 'Tier'), costHead, storageHead, speedHead]
      : [t('等级', 'Tier'), costHead, storageHead]
    const rows = upgradeTiers.map(row => {
      const cells = [row.tier, costLabel(info, row.bar, l), `${row.slots} ${t('格', 'slots')}`]
      if (hasSpeed) cells.push(`${row.speed}%`)
      return '| ' + cells.join(' | ') + ' |'
    })
    return ['| ' + cols.join(' | ') + ' |', '| ' + cols.map(() => '---').join(' | ') + ' |', ...rows].join('\n')
  }

  if (key === 'combat-chassis') {
    const cols = [
      t('机体', 'Chassis'),
      t('武器 / 弹药 / 芯片槽', 'Weapons / Ammo / Chips'),
      t('基础生命', 'Base HP'),
      t('脱战恢复', 'Recovery / s'),
      t('停机维修', 'Repair time'),
      t('砧上制作改装套件', 'Retrofit at an anvil')
    ]
    const rows = combatChassis.map(c =>
      `| ![${c.tier}](${c.sprite}) ${c.tier} | ${c.weapons} / ${c.ammo} / ${c.chips} | ${c.hp} | ${c.regen} | ${c.repairSec} ${t('秒', 's')} | ${c.retrofit[l]} |`
    )
    return ['| ' + cols.join(' | ') + ' |', '| ' + cols.map(() => '---').join(' | ') + ' |', ...rows].join('\n')
  }

  if (key === 'combat-chip-effects') {
    const cols = [
      t('系列与配方', 'Family & recipes'),
      t('I 级效果', 'Level I'),
      t('II 级总效果', 'Level II (total)')
    ]
    const rows = combatChips.map(c =>
      `| ![${c.family[l]} I](/${c.t1Id}.png) ![${c.family[l]} II](/${c.t2Id}.png) **${c.family[l]}** ([I](./craft.md#${c.t1Id.toLowerCase()}) / [II](./craft.md#${c.t2Id.toLowerCase()})) | ${c.t1Effect[l]} | ${c.t2Effect[l]} |`
    )
    return ['| ' + cols.join(' | ') + ' |', '| ' + cols.map(() => '---').join(' | ') + ' |', ...rows].join('\n')
  }

  if (key.endsWith('-settings')) {
    const mod = key.replace(/-settings$/, '')
    const list = configs[mod]
    if (!list) throw new Error('Unknown config spec: ' + key)
    const cols = [t('选项', 'Option'), t('默认', 'Default'), t('作用', 'Effect'), t('何时调整', 'When to change')]
    const rows = list.map(item =>
      `| **${item.name[l]}** | ${item.defaultVal[l]} | ${item.effect[l]} | ${item.when[l]} |`
    )
    return ['| ' + cols.join(' | ') + ' |', '| ' + cols.map(() => '---').join(' | ') + ' |', ...rows].join('\n')
  }

  throw new Error('Unknown spec key: ' + key)
}

export function replaceSpecs(text, l) {
  return text.replace(/<!-- specs:([\w-]+) -->[\s\S]*?<!-- \/specs -->/g, (_, key) =>
    `<!-- specs:${key} -->\n${renderSpec(key, l)}\n<!-- /specs -->`
  )
}
