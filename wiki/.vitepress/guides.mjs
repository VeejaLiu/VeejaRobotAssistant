import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'

// The published guide and its searchable text share one Markdown source.
export function guide(path, url) {
  const source = readFileSync(new URL('../' + path, import.meta.url), 'utf8')
  // Omit interactive widgets and heading anchors from the plain-text export.
  return source.replace(/^---\r?\n[\s\S]*?\r?\n---\r?\n/, '')
    .replace(/^<(?:Workbench|RobotDemo|SentinelSpecs|ReleaseBadge).*\/>$/gm, '')
    .replace(/^<!-- \/?specs(?::[\w-]+)? -->$/gm, '')
    .replace(/^<\/?div(?:\s+class="[^"]+")?>$/gm, '')
    .replace(/ \{#[\w-]+\}$/gm, '')
    .split(/\r?\n---\r?\n/)[0].trim()
    .replace(/!\[\]\([^)]+\) /g, '')
    .replace(/!\[([^\]]*)\]\([^)]+\)/g, '$1')
    .replace(/\]\((\.\.?\/[^)]+)\)/g, (_, href) =>
      '](' + new URL(href.replace(/\.md(?=#|$)/, '.html'), url).href + ')')
}

// FAQ sections consist of a question heading followed by its visible answer.
export function questions(path, url) {
  const plain = text => text.replace(/\[([^\]]+)\]\([^)]+\)/g, '$1').replace(/\*\*|`/g, '').trim()
  return guide(path, url).split(/^## /m).slice(1).map(section => {
    const [heading, ...body] = section.split('\n')
    const name = plain(heading)
    const text = plain(body.join(' '))
    assert(name && text, 'Incomplete FAQ: ' + path)
    return {'@type':'Question', name, acceptedAnswer:{'@type':'Answer', text}}
  })
}
