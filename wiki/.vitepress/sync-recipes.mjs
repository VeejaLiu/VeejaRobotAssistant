import { readFileSync, readdirSync, writeFileSync } from 'node:fs'
import { recipes } from './recipes.mjs'
import { replaceSpecs } from './specs.mjs'

for (const lang of [0, 1]) {
  const path = (lang ? 'en/' : '') + 'robots/craft.md'
  const text = readFileSync(path, 'utf8')
  const start = text.search(/^## .*\{#group-blankrobot\}/m)
  const end = text.lastIndexOf('\n---\n')
  if (start < 0 || end < start) throw new Error('Missing catalog delimiters in ' + path)
  writeFileSync(path, text.slice(0, start) + recipes(lang) + text.slice(end))
}

const files = readdirSync('.', { recursive: true })
  .map(p => p.replaceAll('\\', '/'))
  .filter(p => p.endsWith('.md') && !p.startsWith('.vitepress/') && !p.startsWith('node_modules/'))

for (const file of files) {
  const lang = file.startsWith('en/') ? 1 : 0
  const before = readFileSync(file, 'utf8')
  if (!before.includes('<!-- specs:')) continue
  const after = replaceSpecs(before, lang)
  if (after !== before) writeFileSync(file, after)
}
