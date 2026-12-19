import { drawMaterials } from './materials.mjs'
import { copySprites } from './sprites.mjs'
import { drawCallouts } from './ui-callouts.mjs'
import { defineConfig } from 'vitepress'
import { cpSync, readFileSync } from 'node:fs'

import { metadata, repo } from './seo.mjs'
const mods = [
  ['VeejaRobotAssistant','robots','机器人助手','Robot Assistant','garden woodland mining combat'],
  ['AutoFishingByVeeja','fishing','自动钓鱼','Auto Fishing','bobber'],
  ['SuckUpAngler','angler','舔狗渔夫','The Suck-Up Angler',''],
  ['NPCHappinessDisplay','town','NPC 幸福度显示','NPC Happiness Display','neighbors'],
  ['KeepRunning','running','后台运行','Keep Running','alt-tab']
]
copySprites()
drawMaterials()
drawCallouts()
const versions = {}
for (const [id, slug,,, gifs] of mods) {
  const src = '../ModSources/' + id
  versions[slug] = readFileSync(src + '/build.txt','utf8').match(/^version\s*=\s*(\S+)/m)[1]
  cpSync(src + '/icon.png', 'public/' + slug + '.png')
  for (const gif of gifs.split(' ').filter(Boolean))
    cpSync(src + '/docs/workshop/' + gif + '.gif', 'public/' + gif + '.gif')
}
// Keep existing public image URLs valid for external guide links.
for (const kind of ['Garden','Woodland','Fishing'])
  cpSync('public/'+kind+'SentinelRemote.png','public/'+kind+'Remote.png')

function locale(en) {
  const prefix = en ? '/en/' : '/'
  const page = (slug,zh,english) => ({text: en ? english : zh, link: prefix + slug})
  const modHome = (slug,zh,english) => ({text: en ? english : zh, link: prefix + slug + '/'})
  const hubGuides = [page('install','安装指南','Installation'),page('updates','更新日志','Updates'),page('faq','常见问题','FAQ')]
  const catalog = mods.map(([,slug,zh,name])=>modHome(slug,zh,name))
  const robotOverview = [page('robots/','总览与入门','Overview')]
  const robotMeta = [
    page('robots/craft','合成配方与计算器','Crafting & Calculator'),
    page('robots/online','多人联机与命令','Multiplayer'),
    page('robots/updates','更新日志','Updates')
  ]
  const sentinels = [
    page('robots/garden','花圃巡卫','Garden Sentinel'),
    page('robots/woodland','林地巡卫','Woodland Sentinel'),
    page('robots/angler','钓鱼哨兵','Fishing Sentinel'),
    page('robots/mining','采矿哨兵','Mining Sentinel'),
    page('robots/combat','战斗哨兵','Combat Sentinel')
  ]
  const globalGroup = {text:en?'Wiki Guides':'全站指南',items:hubGuides}
  return {
    label: en ? 'English' : '简体中文', lang: en ? 'en-US' : 'zh-CN',
    themeConfig: {
      lastUpdated:{text:en?'Last updated':'最后更新'},
      nav:[page('','首页','Home'),{text:en?'Mods':'模组百科', items:catalog},...hubGuides],
      sidebar:{
        [prefix+'robots/']:[
          {text:en?'Robot Assistant':'机器人助手',items:robotOverview},
          {text:en?'Sentinels':'五种机器人',items:sentinels},
          {text:en?'Reference':'配方与联机',items:robotMeta},
          globalGroup
        ],
        [prefix+'fishing/']:[{text:en?'Auto Fishing':'自动钓鱼',items:[page('fishing/','使用指南与自动虫网','Guide & Bug Net'),page('fishing/updates','更新日志','Updates')]},globalGroup],
        [prefix+'town/']:[{text:en?'NPC Happiness Display':'NPC 幸福度显示',items:[page('town/','使用指南','Guide'),page('town/updates','更新日志','Updates')]},globalGroup],
        [prefix+'running/']:[{text:en?'Keep Running':'后台运行',items:[page('running/','使用指南','Guide'),page('running/updates','更新日志','Updates')]},globalGroup],
        [prefix]:[{text:en?'Mods':'模组百科',items:catalog},{text:en?'Guides':'玩家指南',items:hubGuides}]
      },
      outline:{label:en?'On this page':'本页目录'},
      docFooter:{prev:en?'Previous':'上一篇',next:en?'Next':'下一篇'},
      sidebarMenuLabel:en?'Menu':'目录', returnToTopLabel:en?'Top':'回到顶部'
    }
  }
}
export default defineConfig({
  lastUpdated:true,
  transformPageData(page) {
    metadata(page, mods, versions)
    const slug = page.relativePath.replace(/^en\//, '').replace(/\.md$/, '')
    if (/^(robots|fishing|town|running)\/index$/.test(slug)) page.frontmatter.prev = false
    if (/^(robots|fishing|town|running)\/updates$/.test(slug)) page.frontmatter.next = false
  },
  base:'/VeejaTerrariaMods/', title:'Veeja Mods Wiki', appearance:'dark',
  head:[['link',{rel:'icon',href:'/VeejaTerrariaMods/robots.png'}]],
  description:'Veeja 的泰拉瑞亚模组百科 · Terraria mod guides for tModLoader',
  locales:{root:locale(false),en:locale(true)},
  themeConfig:{
    versions,logo:'/robots.png',socialLinks:[{icon:'github',link:repo}],
    search:{provider:'local',options:{locales:{root:{translations:{
      button:{buttonText:'搜索',buttonAriaLabel:'搜索百科'},
      modal:{noResultsText:'没有匹配的条目',resetButtonTitle:'清空',footer:{selectText:'打开',navigateText:'切换',closeText:'关闭'}}
    }}}}}
  }
})
