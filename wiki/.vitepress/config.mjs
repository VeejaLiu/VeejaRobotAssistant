import { drawMaterials } from './materials.mjs'
import { copySprites } from './sprites.mjs'
import { defineConfig } from 'vitepress'
import { cpSync, readFileSync } from 'node:fs'

import { metadata, repo } from './seo.mjs'
const mods = [
  ['VeejaRobotAssistant','robots','机器人助手','Robot Assistant','garden woodland mining combat'],
  ['AutoAngling','fishing','自动钓鱼','Auto Fishing','bobber'],
  ['NPCHappinessDisplay','town','NPC 幸福度显示','NPC Happiness Display','neighbors'],
  ['KeepRunning','running','后台运行','Keep Running','alt-tab']
]
copySprites()
drawMaterials()
const versions = {}
for (const [id, slug,,, gifs] of mods) {
  const src = '../ModSources/' + id
  versions[slug] = readFileSync(src + '/build.txt','utf8').match(/^version\s*=\s*(\S+)/m)[1]
  cpSync(src + '/icon.png', 'public/' + slug + '.png')
  for (const gif of gifs.split(' '))
    cpSync(src + '/docs/workshop/' + gif + '.gif', 'public/' + gif + '.gif')
}
// Keep existing public image URLs valid for external guide links.
for (const kind of ['Garden','Woodland','Fishing'])
  cpSync('public/'+kind+'SentinelRemote.png','public/'+kind+'Remote.png')

function locale(en) {
  const prefix = en ? '/en/' : '/'
  const page = (slug,zh,english) => ({text: en ? english : zh, link: prefix + slug})
  const guides = [page('install','安装指南','Installation'),page('craft','合成配方','Crafting'),page('online','多人游戏','Multiplayer'),page('updates','更新日志','Updates'),page('faq','常见问题','FAQ')]
  const robots = [
    page('garden','花圃机器人','Garden Sentinel'),
    page('woodland','伐木机器人','Woodland Sentinel'),
    page('angler','钓鱼机器人','Fishing Sentinel'),
    page('mining','采矿机器人','Mining Sentinel'),
    page('combat','战斗机器人','Combat Sentinel')
  ]
  const catalog = mods.map(([,slug,zh,name])=>page(slug,zh,name))
  return {
    label: en ? 'English' : '简体中文', lang: en ? 'en-US' : 'zh-CN',
    themeConfig: {
      lastUpdated:{text:en?'Last updated':'最后更新'},
      nav:[page('','首页','Home'),{text:en?'Mods':'模组百科', items:catalog},...guides.slice(0,2),guides[3],guides[4]],
      sidebar:[{text:en?'Mods':'模组百科',items:catalog},{text:en?'Sentinels':'机器人图鉴',items:robots},{text:en?'Guides':'玩家指南',items:guides}],
      outline:{label:en?'On this page':'本页目录'},
      docFooter:{prev:en?'Previous':'上一篇',next:en?'Next':'下一篇'},
      sidebarMenuLabel:en?'Menu':'目录', returnToTopLabel:en?'Top':'回到顶部'
    }
  }
}
export default defineConfig({
  lastUpdated:true,
  transformPageData(page) { metadata(page, mods, versions) },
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
