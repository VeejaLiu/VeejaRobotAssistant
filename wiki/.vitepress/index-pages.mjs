import { guide } from './guides.mjs'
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
const full = ['# Veeja Mods Wiki', '', 'Terraria / tModLoader · Source builds may differ from Steam Workshop releases.', '']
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
  const lang = file.startsWith('en/') ? 'en-US' : 'zh-CN'
  assert(title && !titles.has(title), file + ': missing or duplicate title')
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
  if (localPath === 'faq.html') {
    assert.equal(graph[0]['@type'], 'FAQPage')
    const faq = graph[0].mainEntity
    const main = tags('main')[0]
    const headings = [...elements(main)].filter(node => node.tagName === 'h2')
    assert.equal(faq.length, headings.length)
    assert(faq.length > 0)
    const content = visible(main).replace(/\s+/g,' ')
    faq.forEach((item, index) => {
      assert.equal(item.name, visible(headings[index]).trim())
      assert(content.includes(item.acceptedAnswer.text), item.name)
    })
  }
  if (localPath !== 'index.html') {
    const body = guide(file.replace(/\.html$/, '.md'), url)
    full.push(body.split('\n')[0], '', url, graph[0].dateModified || '', '', body.slice(body.indexOf('\n')).trim(), '')
  }
  anchors.set(file,new Set(nodes.map(node=>attribute(node,'id')).filter(Boolean)))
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
  pages.push({url, lang, description, title:title.replace(' | Veeja Mods Wiki',''), date:graph[0].dateModified})
}

for (const [file,dest,id] of references)
  assert(anchors.get(dest)?.has(id), file + ': broken anchor ' + dest + '#' + id)
for (const [file,images] of illustrations) {
  if (!file.startsWith('en/')) assert.deepEqual(images,illustrations.get('en/'+file),file + ': translation image mismatch')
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
  '> Terraria mods by Veeja for tModLoader. Source versions can differ from Steam Workshop releases.', '']
lines.push('## Guides', '', '- [Full bilingual guides](' + root + 'llms-full.txt)', '')
writeFileSync(new URL('llms-full.txt', dist), full.join('\n'))
for (const [lang,heading] of [['zh-CN','简体中文'],['en-US','English']]) {
  lines.push('## ' + heading,'')
  for (const page of pages.filter(page => page.lang === lang))
    lines.push('- [' + page.title + '](' + page.url + '): ' + page.description)
  lines.push('')
}
writeFileSync(new URL('llms.txt',dist), lines.join('\n'))
console.log('Verified and indexed ' + pages.length + ' pages')
