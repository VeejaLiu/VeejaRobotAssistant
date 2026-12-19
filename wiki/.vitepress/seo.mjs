import { questions } from './guides.mjs'

export const root = 'https://veejaliu.github.io/VeejaTerrariaMods/'
export const repo = 'https://github.com/VeejaLiu/VeejaTerrariaMods'
export const languages = {'zh-CN':'', 'en-US':'en/', 'x-default':''}

export function metadata(page, mods, versions) {
  if (page.relativePath === '404.md') return
  const en = page.relativePath.startsWith('en/')
  const lang = en ? 'en-US' : 'zh-CN'
  const slug = page.relativePath.replace(/^en\//, '').replace(/\.md$/, '')
  const path = slug === 'index' ? '' : slug.endsWith('/index') ? slug.slice(0, -5) : slug + '.html'
  const home = root + languages[lang]
  const url = home + path
  const mod = mods.find(m => slug === m.slug + '/index' || slug.startsWith(m.slug + '/'))
  const modName = mod ? (en ? mod.en : mod.zh) : null
  const title = modName ? `${page.title} · ${modName}` : `${page.title} | Veeja Mods Wiki`
  const description = page.description
  const image = root + (mod ? mod.slug : 'valley') + '.png'
  const iconHref = '/VeejaTerrariaMods/' + (mod ? mod.slug : 'valley') + '.png'
  const author = {'@type':'Person', name:'Veeja', url:'https://github.com/VeejaLiu'}
  const graph = [{
    '@type': path ? 'WebPage' : 'WebSite',
    name:title, url, description, inLanguage:lang, author, image,
    dateModified:page.lastUpdated ? new Date(page.lastUpdated).toISOString() : undefined
  }]
  if (path) {
    const modHomeUrl = mod ? home + mod.slug + '/' : home
    graph[0].isPartOf = {'@type':'WebSite', url:modHomeUrl, name:modName || 'Veeja Mods Wiki'}
    graph[0].isBasedOn = repo + '/blob/main/wiki/' + page.relativePath
    if (slug.endsWith('/faq')) {
      graph[0]['@type'] = 'FAQPage'
      graph[0].mainEntity = questions(page.relativePath, url)
    }
    const crumbs = mod
      ? (slug === mod.slug + '/index'
          ? [
              {'@type':'ListItem', position:1, name:'Veeja Mods Wiki', item:home},
              {'@type':'ListItem', position:2, name:modName, item:url}
            ]
          : [
              {'@type':'ListItem', position:1, name:modName, item:modHomeUrl},
              {'@type':'ListItem', position:2, name:page.title, item:url}
            ])
      : [
          {'@type':'ListItem', position:1, name:'Veeja Mods Wiki', item:home},
          {'@type':'ListItem', position:2, name:page.title, item:url}
        ]
    graph.push({'@type':'BreadcrumbList', itemListElement:crumbs})
  }
  if (mod) {
    const appId = root + mod.slug + '/#mod'
    if (slug === mod.slug + '/index') {
      graph[0].mainEntity = {'@id':appId}
      graph.push({
        '@type':'SoftwareApplication', '@id':appId, name:modName, author, description,
        applicationCategory:'GameApplication', softwareRequirements:'Terraria, tModLoader',
        softwareVersion:versions[mod.slug], url:repo + '/tree/main/ModSources/' + mod.id, image
      })
    } else {
      graph[0].about = {'@id':appId}
    }
  }
  const social = {
    'og:title':title,
    'og:description':description,
    'og:site_name':modName || 'Veeja Mods Wiki',
    'og:url':url,
    'og:type':path ? 'article' : 'website',
    'og:locale':lang.replace('-', '_'),
    'og:image':image,
    'og:image:alt':modName || (en ? 'Moonlit valley and cottage' : '月光下的山谷与木屋')
  }
  page.frontmatter.head = [
    ...(page.frontmatter.head || []),
    ['link',{rel:'icon', href:iconHref}],
    ['link',{rel:'canonical', href:url}],
    ['link',{rel:'sitemap', type:'application/xml', href:root + 'sitemap.xml'}],
    ...[['google-site-verification', process.env.GOOGLE_SITE_VERIFICATION],
        ['msvalidate.01', process.env.BING_SITE_VERIFICATION]]
      .filter(([,token]) => token && /^[A-Za-z0-9_-]+$/.test(token))
      .map(([name,content]) => ['meta',{name,content}]),
    ...Object.entries(languages).map(([hreflang,prefix]) =>
      ['link',{rel:'alternate', hreflang, href:root+prefix+path}]),
    ...Object.entries(social).map(([property,content]) => ['meta',{property,content}]),
    ['meta',{name:'twitter:card',content:'summary_large_image'}],
    ['meta',{name:'author',content:author.name}],
    ['script',{type:'application/ld+json'}, JSON.stringify({
      '@context':'https://schema.org','@graph':graph
    }).replaceAll('<','\\u003c')]
  ]
}
