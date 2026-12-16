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
  const title = page.title + ' | Veeja Mods Wiki'
  const description = page.description
  const mod = mods.find(([, key]) => slug === key + '/index' || slug.startsWith(key + '/'))
  const image = root + (mod ? mod[1] : 'valley') + '.png'
  const author = {'@type':'Person', name:'Veeja', url:'https://github.com/VeejaLiu'}
  const graph = [{
    '@type': path ? 'WebPage' : 'WebSite',
    name:title, url, description, inLanguage:lang, author, image,
    dateModified:page.lastUpdated ? new Date(page.lastUpdated).toISOString() : undefined
  }]
  if (path) {
    graph[0].isPartOf = {'@type':'WebSite', url:home, name:'Veeja Mods Wiki'}
    graph[0].isBasedOn = repo + '/blob/main/wiki/' + page.relativePath
    if (slug === 'faq') {
      graph[0]['@type'] = 'FAQPage'
      graph[0].mainEntity = questions(page.relativePath, url)
    }
    const crumbs = [{'@type':'ListItem', position:1, name:'Veeja Mods Wiki', item:home}]
    if (mod && slug !== mod[1] + '/index') {
      crumbs.push({'@type':'ListItem', position:2, name:mod[en ? 3 : 2], item:home + mod[1] + '/'})
      crumbs.push({'@type':'ListItem', position:3, name:page.title, item:url})
    } else {
      crumbs.push({'@type':'ListItem', position:2, name:page.title, item:url})
    }
    graph.push({'@type':'BreadcrumbList', itemListElement:crumbs})
  }
  if (mod) {
    const [id, key, zhName, enName] = mod
    const appId = root + key + '/#mod'
    if (slug === key + '/index') {
      graph[0].mainEntity = {'@id':appId}
      graph.push({
        '@type':'SoftwareApplication', '@id':appId, name:en ? enName : zhName, author, description,
        applicationCategory:'GameApplication', softwareRequirements:'Terraria, tModLoader',
        softwareVersion:versions[key], url:repo + '/tree/main/ModSources/' + id, image
      })
    } else {
      graph[0].about = {'@id':appId}
    }
  }
  const social = {
    'og:title':title, 'og:description':description, 'og:site_name':'Veeja Mods Wiki',
    'og:url':url, 'og:type':path ? 'article' : 'website',
    'og:locale':lang.replace('-', '_'), 'og:image':root+'valley.png',
    'og:image:alt':en ? 'Moonlit valley and cottage' : '月光下的山谷与木屋'
  }
  page.frontmatter.head = [
    ...(page.frontmatter.head || []),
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
