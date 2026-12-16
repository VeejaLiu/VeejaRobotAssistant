<script setup>
import { withBase } from 'vitepress'
import { items, materials } from '../catalog.mjs'
defineProps({ parts:Object, lang:Number })
</script>
<template>
  <ul class="branches">
    <li v-for="(n,id) in parts" :key="id">
      <details v-if="items[id]" open>
        <summary>
          <img :src="withBase('/'+id+'.png')" alt="" />
          {{ items[id].name[lang] }} ×{{ n }}
        </summary>
        <RecipeTree :parts="items[id].recipe" :lang="lang" />
      </details>
      <template v-else>{{ materials[id][lang] }} ×{{ n }}</template>
    </li>
  </ul>
</template>
<style scoped>
.vp-doc .branches {list-style:none; padding:0 0 0 14px; margin:0; border-left:1px solid var(--rim)}
.branches li {position:relative; margin:6px 0; font-size:14px; line-height:1.5}
.branches li::before {content:''; position:absolute; left:-14px; top:11px; width:10px; border-top:1px solid var(--rim)}
summary {cursor:pointer; color:var(--vp-c-brand-1); font-weight:650}
summary img {display:inline-block; vertical-align:middle; width:30px; height:30px; object-fit:contain}
</style>
