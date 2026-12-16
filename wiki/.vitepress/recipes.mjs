import { items, materials } from './catalog.mjs'

export function recipes(lang) {
  const t = (a,b) => lang ? b : a
  const sections = {
    BlankRobot:t('机器人与控制电脑','Robots and computer'),
    AutomaticBugNet:t('自动虫网','Automatic Bug Net'),
    UpgradeII:t('机体改装','Chassis retrofits'),
    BlankBoard:t('芯片模板与四系芯片','Template and four chip families')
  }
  const out = []
  for (const item of Object.values(items)) {
    if (sections[item.id]) out.push('## ' + sections[item.id] + ' {#group-' + item.id.toLowerCase() + '}','')
    const name = item.name[lang]
    const station = item.id === 'AutomaticBugNet' ? t('徒手','By hand') : t('铁砧或铅砧','Iron or Lead Anvil')
    const ingredients = Object.entries(item.recipe).map(([key,n])=>{
      const child = items[key]
      const label = child ? '[' + child.name[lang] + '](#' + key.toLowerCase() + ')' : '![](/mat-' + key + '.svg) ' + materials[key][lang]
      return label + ' ×' + n
    })
    out.push('### ' + name + ' {#' + item.id.toLowerCase() + '}','',
      '![' + name + '](/' + item.id + '.png) **' + station + '** · [' + t('使用指南','Guide') + '](./' + item.page + '.md) · [' + t('计算总量','Calculate') + '](#calc-' + item.id.toLowerCase() + ')','',
      ingredients.join(t('、',' · ')),'')
  }
  return out.join('\n')
}
