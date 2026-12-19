import { drawMaterials } from './materials.mjs'
import { copySprites } from './sprites.mjs'
import { drawCallouts } from './ui-callouts.mjs'
import { modCatalog } from './catalog.mjs'
import { metadata, repo } from './seo.mjs'
import { defineConfig } from 'vitepress'
import { cpSync, readFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

copySprites()
drawMaterials()
drawCallouts()
const versions = {}
for (const { id, slug, gifs } of modCatalog) {
  const src = '../ModSources/' + id
  versions[slug] = readFileSync(src + '/build.txt', 'utf8').match(/^version\s*=\s*(\S+)/m)[1]
  cpSync(src + '/icon.png', 'public/' + slug + '.png')
  for (const gif of gifs.split(' ').filter(Boolean))
    cpSync(src + '/docs/workshop/' + gif + '.gif', 'public/' + gif + '.gif')
}
// Keep existing public image URLs valid for external guide links.
for (const kind of ['Garden', 'Woodland', 'Fishing'])
  cpSync('public/' + kind + 'SentinelRemote.png', 'public/' + kind + 'Remote.png')

const modSlugsPattern = new RegExp(`^(${modCatalog.map(m => m.slug).join('|')})/`)
const headingRegex = /<h(\d*).*?>(.*?<a.*? href="#.*?".*?>.*?<\/a>)<\/h\1>/gi
const headingContentRegex = /(.*?)<a.*? href="#(.*?)".*?>.*?<\/a>/i
const stripHtml = s => s.replace(/<[^>]*>/g, '').replace(/&ZeroWidthSpace;|&#8203;/g, '').trim()

function* splitModSections(file, html) {
  const rel = file.replaceAll('\\', '/').split('/wiki/').pop() || ''
  if (rel === 'index.md' || rel === 'en/index.md') return
  const en = rel.startsWith('en/')
  const cleanRel = rel.replace(/^en\//, '')
  const mod = modCatalog.find(m => cleanRel.startsWith(m.slug + '/'))
  const modLabel = mod ? (en ? mod.en : mod.zh) : null

  const parts = html.split(headingRegex)
  parts.shift()
  let parentTitles = []
  for (let i = 0; i < parts.length; i += 3) {
    const level = parseInt(parts[i], 10) - 1
    const heading = parts[i + 1]
    const match = headingContentRegex.exec(heading)
    const title = stripHtml(match?.[1] ?? '')
    const anchor = match?.[2] ?? ''
    const content = stripHtml(parts[i + 2] ?? '')
    if (!title) continue
    if (level === 0) {
      parentTitles = [title]
    } else {
      parentTitles = parentTitles.slice(0, level)
      parentTitles[level] = title
    }
    if (!content) continue
    const titles = parentTitles.filter(Boolean)

    if (modLabel) {
      let scoped = [...titles]
      if (cleanRel === mod.slug + '/index.md') {
        scoped[0] = en ? 'Guide' : '使用指南'
      } else if (scoped[0]?.startsWith(modLabel)) {
        const rest = scoped[0].slice(modLabel.length).replace(/^[\s·–—-]+/, '').trim()
        scoped[0] = rest || (en ? 'Guide' : '使用指南')
      }
      yield { anchor, titles: [modLabel, ...scoped], text: content }
    } else {
      yield { anchor, titles, text: content }
    }
  }
}

function locale(en) {
  const prefix = en ? '/en/' : '/'
  const page = (slug, zh, english) => ({ text: en ? english : zh, link: prefix + slug })
  const modHome = (slug, zh, english) => ({ text: en ? english : zh, link: prefix + slug + '/' })
  const catalog = modCatalog.map(({ slug, zh, en: name }) => modHome(slug, zh, name))
  const switcherItems = [
    ...catalog,
    { text: '', items: [{ text: en ? 'All Mods Overview' : '全部模组总览', link: prefix }] }
  ]
  const standardPages = slug => [
    page(slug + '/', '使用指南', 'Guide'),
    page(slug + '/install', '安装指南', 'Installation'),
    page(slug + '/faq', '常见问题', 'FAQ'),
    page(slug + '/updates', '更新日志', 'Updates')
  ]
  const sentinels = [
    page('robots/garden', '花圃巡卫', 'Garden Sentinel'),
    page('robots/woodland', '林地巡卫', 'Woodland Sentinel'),
    page('robots/angler', '钓鱼哨兵', 'Fishing Sentinel'),
    page('robots/mining', '采矿哨兵', 'Mining Sentinel'),
    page('robots/combat', '战斗哨兵', 'Combat Sentinel')
  ]
  const robotMeta = [
    page('robots/craft', '合成配方与计算器', 'Crafting & Calculator'),
    page('robots/online', '多人联机与命令', 'Multiplayer')
  ]
  const robotSupport = [
    page('robots/install', '安装指南', 'Installation'),
    page('robots/faq', '常见问题', 'FAQ'),
    page('robots/updates', '更新日志', 'Updates')
  ]
  return {
    label: en ? 'English' : '简体中文',
    lang: en ? 'en-US' : 'zh-CN',
    themeConfig: {
      lastUpdated: { text: en ? 'Last updated' : '最后更新' },
      nav: [{ text: en ? 'Switch Mod' : '切换模组', items: switcherItems }],
      sidebar: {
        [prefix + 'robots/']: [
          { text: en ? 'Robot Assistant' : '机器人助手', items: [page('robots/', '使用指南', 'Guide')] },
          { text: en ? 'Sentinels' : '五种机器人', items: sentinels },
          { text: en ? 'Crafting & Multiplayer' : '配方与联机', items: robotMeta },
          { text: en ? 'Setup & Updates' : '安装与版本', items: robotSupport }
        ],
        [prefix + 'fishing/']: [{ text: en ? 'Auto Fishing' : '自动钓鱼', items: standardPages('fishing') }],
        [prefix + 'angler/']: [{ text: en ? 'The Suck-Up Angler' : '舔狗渔夫', items: standardPages('angler') }],
        [prefix + 'town/']: [{ text: en ? 'NPC Happiness Display' : 'NPC 幸福度显示', items: standardPages('town') }],
        [prefix + 'running/']: [{ text: en ? 'Keep Running' : '后台运行', items: standardPages('running') }]
      },
      outline: { label: en ? 'On this page' : '本页目录' },
      docFooter: { prev: en ? 'Previous' : '上一篇', next: en ? 'Next' : '下一篇' },
      sidebarMenuLabel: en ? 'Menu' : '目录',
      returnToTopLabel: en ? 'Top' : '回到顶部'
    }
  }
}

export default defineConfig({
  lastUpdated: true,
  vite: {
    resolve: {
      alias: [
        {
          find: /^.*\/VPNavBarTitle\.vue$/,
          replacement: fileURLToPath(new URL('./theme/ModNavBarTitle.vue', import.meta.url))
        }
      ]
    }
  },
  transformPageData(page) {
    const en = page.relativePath.startsWith('en/')
    const slug = page.relativePath.replace(/^en\//, '').replace(/\.md$/, '')
    const mod = modCatalog.find(m => slug === m.slug + '/index' || slug.startsWith(m.slug + '/'))
    if (mod) {
      page.titleTemplate = `:title · ${en ? mod.en : mod.zh}`
    }
    metadata(page, modCatalog, versions)
    if (modSlugsPattern.test(slug) && slug.endsWith('/index')) page.frontmatter.prev = false
    if (modSlugsPattern.test(slug) && slug.endsWith('/updates')) page.frontmatter.next = false
  },
  base: '/VeejaTerrariaMods/',
  title: 'Veeja Mods Wiki',
  appearance: 'dark',
  description: 'Veeja 的泰拉瑞亚模组百科 · Terraria mod guides for tModLoader',
  locales: { root: locale(false), en: locale(true) },
  themeConfig: {
    versions,
    socialLinks: [{ icon: 'github', link: repo }],
    search: {
      provider: 'local',
      options: {
        miniSearch: {
          _splitIntoSections: splitModSections
        },
        locales: {
          root: {
            translations: {
              button: { buttonText: '搜索', buttonAriaLabel: '搜索百科' },
              modal: {
                noResultsText: '没有匹配的条目',
                resetButtonTitle: '清空',
                footer: { selectText: '打开', navigateText: '切换', closeText: '关闭' }
              }
            }
          }
        }
      }
    }
  }
})
