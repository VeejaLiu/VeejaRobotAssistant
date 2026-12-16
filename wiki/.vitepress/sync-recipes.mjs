import { readFileSync, writeFileSync } from 'node:fs'
import { recipes } from './recipes.mjs'

for(const lang of [0,1]){
  const path = (lang?'en/':'')+'craft.md'
  const text = readFileSync(path,'utf8')
  const start = text.search(/^## .*\{#group-blankrobot\}/m)
  const end = text.lastIndexOf('\n---\n')
  if (start<0 || end<start) throw new Error('Missing catalog delimiters in '+path)
  writeFileSync(path,text.slice(0,start)+recipes(lang)+text.slice(end))
}
