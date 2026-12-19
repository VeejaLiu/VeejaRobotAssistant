import { guide } from './guides.mjs'
import { modCatalog } from './catalog.mjs'
import assert from 'node:assert/strict'
import { readFileSync, readdirSync, writeFileSync } from 'node:fs'
import { parse } from 'parse5'
import { languages, root } from './seo.mjs'

const dist = new URL('./dist/', import.meta.url)
const files = new Set(readdirSync(dist, {recursive:true}).map(file => file.replaceAll('\\', '/')))
const titles = new Set()
const descriptions = new Set()
const pages = []
const anchors = new Map()
const references = []
const illustrations = new Map()
const structure = new Map()
const modSlugsPattern = new RegExp(`^(${modCatalog.map(m => m.slug).join('|')})/`)
const full = ['# Veeja Mods Wiki', '', 'Terraria / tModLoader · Independent mod wikis. Source builds may differ from Steam Workshop releases.', '']

function visible(node) {
  if (node.nodeName === '#text') return node.value
  if (node.tagName && attribute(node, 'class') === 'header-anchor') return ''
  return (node.childNodes || []).map(visible).join('')
}

function* elements(node) {
  if (node.tagName) yield node
  for (const child of node.childNodes || []) yield* elements(child)
}

function attribute(node, name) {
  return node.attrs.find(attr => attr.name === name)?.value
}

function hasClass(node, cls) {
  return (attribute(node, 'class') || '').split(/\s+/).includes(cls)
}

for (const retired of ['install.html', 'faq.html', 'updates.html', 'en/install.html', 'en/faq.html', 'en/updates.html']) {
  assert(!files.has(retired), 'Coupled global page must not be built: ' + retired)
}

for (const file of [...files].sort()) {
  if (!file.endsWith('.html') || file === '404.html') continue
  const nodes = [...elements(parse(readFileSync(new URL(file, dist), 'utf8')))]
  const tags = tag => nodes.filter(node => node.tagName === tag)
  const meta = name => attribute(tags('meta').find(node =>
    attribute(node,'name') === name || attribute(node,'property') === name), 'content')
  const title = tags('title')[0].childNodes[0].value
  const description = meta('description')
  const url = root + file.replace(/(^|\/)index\.html$/, '$1')
  const localPath = file.replace(/^en\//,'')
  const en = file.startsWith('en/')
  const lang = en ? 'en-US' : 'zh-CN'
  assert(title && !titles.has(title), file + ': missing or duplicate title: ' + title)
  assert(description && !descriptions.has(description), file + ': missing or duplicate description')
  titles.add(title)
  descriptions.add(description)
  assert.equal(attribute(tags('html')[0],'lang'), lang, file)
  assert.equal(tags('h1').length, 1, file)
  const links = tags('link')
  const canonical = links.filter(node => attribute(node,'rel') === 'canonical')
  assert.equal(canonical.length, 1, file)
  assert.equal(attribute(canonical[0],'href'), url, file)
  for (const [code, prefix] of Object.entries(languages)) {
    const target = prefix + localPath
    const alternate = links.find(node => attribute(node,'hreflang') === code)
    assert(files.has(target) && alternate, file + ': missing translation ' + code)
    assert.equal(attribute(alternate,'href'),root + target.replace(/(^|\/)index\.html$/, '$1'),file)
  }
  assert.equal(meta('og:url'), url, file)
  assert.equal(meta('og:description'), description, file)
  assert.equal(meta('og:title'), title, file)
  const script = tags('script').find(node => attribute(node,'type') === 'application/ld+json')
  const graph = JSON.parse(script.childNodes[0].value)['@graph']
  assert.equal(graph[0].url, url, file)
  assert.equal(graph[0].inLanguage, lang, file)
  if (localPath !== 'index.html')
    assert(graph.some(node => node['@type'] === 'BreadcrumbList'), file)
  assert(links.some(link => attribute(link,'rel') === 'sitemap' && attribute(link,'href') === root + 'sitemap.xml'))
  if (localPath.endsWith('/faq.html')) {
    assert.equal(graph[0]['@type'], 'FAQPage', file + ': expected FAQPage schema')
    const faq = graph[0].mainEntity
    const main = tags('main')[0]
    const headings = [...elements(main)].filter(node => node.tagName === 'h2')
    assert.equal(faq.length, headings.length, file + ': FAQ question count mismatch')
    assert(faq.length > 0, file + ': empty FAQ')
    const content = visible(main).replace(/\s+/g,' ')
    faq.forEach((item, index) => {
      assert.equal(item.name, visible(headings[index]).trim())
      assert(content.includes(item.acceptedAnswer.text), file + ': FAQ answer mismatch for ' + item.name)
    })
  }
  if (localPath !== 'index.html') {
    const body = guide(file.replace(/\.html$/, '.md'), url)
    full.push(body.split('\n')[0], '', url, graph[0].dateModified || '', '', body.slice(body.indexOf('\n')).trim(), '')
  }
  anchors.set(file,new Set(nodes.map(node=>attribute(node,'id')).filter(Boolean)))
  const mainEl = tags('main')[0]
  if (mainEl) {
    const mainNodes = [...elements(mainEl)]
    const h2 = mainNodes.filter(node => node.tagName === 'h2')
    const h3 = mainNodes.filter(node => node.tagName === 'h3')
    const explicitIds = [...h2, ...h3].map(node => attribute(node, 'id')).filter(id => id && /^[a-z0-9-]+$/.test(id))
    structure.set(file, { h2: h2.length, h3: h3.length, explicitIds })
  }
  const modMatch = localPath.match(modSlugsPattern)
  if (modMatch) {
    const modSlug = modMatch[1]
    const modInfo = modCatalog.find(m => m.slug === modSlug)
    const modPrefix = new URL(root).pathname + (en ? 'en/' : '') + modSlug + '/'

    const navTitleWrap = nodes.find(node => hasClass(node, 'VPNavBarTitle'))
    const navTitleLink = navTitleWrap && [...elements(navTitleWrap)].find(node => node.tagName === 'a')
    assert.equal(attribute(navTitleLink, 'href'), modPrefix, file + ': navbar title must link to mod home')
    assert.equal(visible(navTitleLink).trim(), en ? modInfo.en : modInfo.zh, file + ': navbar title must show mod name')

    const sidebarEl = nodes.find(node => hasClass(node, 'VPSidebar'))
    assert(sidebarEl, file + ': missing mod sidebar')
    for (const sideLink of [...elements(sidebarEl)].filter(node => node.tagName === 'a')) {
      const href = attribute(sideLink, 'href') || ''
      assert(href.startsWith(modPrefix), file + ': sidebar link crosses mod boundary -> ' + href)
    }

    const pagers = tags('a').filter(node => (attribute(node, 'class') || '').includes('pager-link'))
    for (const pager of pagers) {
      const href = attribute(pager, 'href') || ''
      assert(href.startsWith(modPrefix), file + ': pager link crosses mod boundary -> ' + href)
    }

    if (mainEl) {
      for (const link of [...elements(mainEl)].filter(node => node.tagName === 'a')) {
        const href = attribute(link, 'href')
        if (!href || href.startsWith('#')) continue
        const target = new URL(href, url)
        if (target.origin !== new URL(root).origin) continue
        assert(target.pathname.startsWith(modPrefix), file + ': content link crosses mod boundary -> ' + target.pathname)
      }
    }
  }
  const sprites = tags('img').map(node=>attribute(node,'src')).filter(src=>src && !src.startsWith('data:'))
  illustrations.set(file,sprites.sort())
  const resources = [meta('og:image'), ...tags('img').map(img => attribute(img,'src')),
    ...tags('a').map(link => attribute(link,'href')).filter(Boolean)]
  for (const resource of resources) {
    const target = new URL(resource,url)
    if (target.origin !== new URL(root).origin) continue
    const path = target.pathname
    assert(path.startsWith(new URL(root).pathname), file + ': invalid base ' + path)
    const relative = decodeURIComponent(path.slice(new URL(root).pathname.length))
    const dest = relative + (path.endsWith('/') ? 'index.html' : '')
    assert(files.has(dest), file + ': broken link ' + path)
    if (target.hash.length>1 && dest.endsWith('.html'))
      references.push([file,dest,decodeURIComponent(target.hash.slice(1))])
  }
  const cleanTitle = title.replace(/ \| Veeja Mods Wiki$/, '')
  pages.push({url, lang, mod: modMatch?.[1] || null, description, title:cleanTitle, date:graph[0].dateModified})
}

for (const [file,dest,id] of references)
  assert(anchors.get(dest)?.has(id), file + ': broken anchor ' + dest + '#' + id)
for (const [file,images] of illustrations) {
  if (!file.startsWith('en/')) assert.deepEqual(images,illustrations.get('en/'+file),file + ': translation image mismatch')
}
for (const [file,zhStruct] of structure) {
  if (file.startsWith('en/')) continue
  const enStruct = structure.get('en/' + file)
  assert(enStruct, file + ': missing English structure')
  assert.equal(zhStruct.h2, enStruct.h2, file + ': h2 count mismatch with en/' + file)
  assert.equal(zhStruct.h3, enStruct.h3, file + ': h3 count mismatch with en/' + file)
  for (const id of zhStruct.explicitIds) {
    assert(enStruct.explicitIds.includes(id), file + ': explicit anchor #' + id + ' missing in en/' + file)
  }
}
assert(pages.length, 'No wiki pages')
const entries = pages.map(({url,date}) => {
  const modified = date ? '<lastmod>' + date + '</lastmod>' : ''
  return '  <url><loc>' + url.replaceAll('&','&amp;') + '</loc>' + modified + '</url>'
})
writeFileSync(new URL('sitemap.xml',dist), [
  '<?xml version="1.0" encoding="UTF-8"?>',
  '<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">',
  ...entries, '</urlset>', ''
].join('\n'))

const lines = ['# Veeja Mods Wiki', '',
  '> Independent Terraria mods by Veeja for tModLoader. Source versions can differ from Steam Workshop releases.', '']
lines.push('## Guides', '', '- [Full bilingual guides](' + root + 'llms-full.txt)', '')
const llmsFull = full.join('\n')
for (const token of ['1600', '60 格', '60 slots', '防洪绕行', 'Prevent flooding']) {
  assert(llmsFull.includes(token), 'llms-full.txt missing spec data: ' + token)
}
writeFileSync(new URL('llms-full.txt', dist), llmsFull)
for (const [lang,heading] of [['zh-CN','简体中文'],['en-US','English']]) {
  lines.push('## ' + heading,'')
  const portal = pages.find(p => p.lang === lang && !p.mod)
  if (portal) lines.push('- [' + portal.title + '](' + portal.url + '): ' + portal.description)
  for (const mod of modCatalog) {
    lines.push('', '### ' + (lang === 'en-US' ? mod.en : mod.zh), '')
    for (const page of pages.filter(p => p.lang === lang && p.mod === mod.slug))
      lines.push('- [' + page.title + '](' + page.url + '): ' + page.description)
  }
  lines.push('')
}
writeFileSync(new URL('llms.txt',dist), lines.join('\n'))

const legacyRedirects = [
  ['robots.html', './robots/'],
  ['garden.html', './robots/garden.html'],
  ['woodland.html', './robots/woodland.html'],
  ['angler.html', './robots/angler.html'],
  ['mining.html', './robots/mining.html'],
  ['combat.html', './robots/combat.html'],
  ['online.html', './robots/online.html'],
  ['fishing.html', './fishing/'],
  ['town.html', './town/'],
  ['running.html', './running/'],
  ['craft.html', './robots/craft.html'],
  ['install.html', './'],
  ['faq.html', './'],
  ['updates.html', './']
]
for (const prefix of ['', 'en/']) {
  for (const [oldFile, relPath] of legacyRedirects) {
    assert(!/^https?:\/\//.test(relPath), oldFile + ': redirect must be relative')
    const targetUrl = root + prefix + relPath.replace(/^\.\//, '')
    const bugNetRel = './fishing/#automaticbugnet'
    const script = oldFile === 'craft.html'
      ? `var h=location.hash||'';location.replace((h==='#automaticbugnet'||h==='#calc-automaticbugnet')?'${bugNetRel}':'${relPath}'+h);`
      : `location.replace('${relPath}'+(location.hash||''));`
    writeFileSync(new URL(prefix + oldFile, dist), [
      '<!DOCTYPE html>',
      '<html><head>',
      '<meta charset="utf-8">',
      `<link rel="canonical" href="${targetUrl}">`,
      `<meta http-equiv="refresh" content="0; url=${relPath}">`,
      `<script>${script}</script>`,
      `<title>Redirecting…</title>`,
      '</head><body>',
      `<p>Moved to <a href="${relPath}">${relPath}</a>.</p>`,
      '</body></html>'
    ].join('\n'))
  }
}
const searchChunks = [...files].filter(f => f.startsWith('assets/chunks/@localSearchIndex') && f.endsWith('.js'))
assert.equal(searchChunks.length, 2, 'Expected zh and en local search index chunks')
for (const chunk of searchChunks) {
  const isEn = chunk.includes('@localSearchIndexen.')
  const validMods = new Set(modCatalog.map(m => (isEn ? m.en : m.zh)))
  const mod = await import(new URL(chunk, dist).href)
  const idx = JSON.parse(mod.default)
  const stored = Object.values(idx.storedFields)
  assert(stored.length > 0, chunk + ': empty search index')
  for (const entry of stored) {
    assert(entry.titles?.length >= 1 && validMods.has(entry.titles[0]),
      `${chunk}: search entry "${entry.title}" missing mod badge in titles: ${JSON.stringify(entry.titles)}`)
  }
}

console.log('Verified and indexed ' + pages.length + ' pages')
