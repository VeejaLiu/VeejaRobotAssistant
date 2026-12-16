<script setup>
import { useData, withBase } from 'vitepress'
import { computed } from 'vue'
import { Search, ArrowUpRight, BookOpen, Boxes, Hammer, Users, ScrollText, Download, ChevronRight } from 'lucide-vue-next'
import { releaseLabel } from '../catalog.mjs'

const { lang } = useData()
const en = computed(() => lang.value === 'en-US')
const l = computed(() => Number(en.value))
const t = (zh, english) => en.value ? english : zh
const link = slug => withBase((en.value ? '/en/' : '/') + (slug.includes('/') || slug.endsWith('.html') ? slug : slug + '/'))
const mods = [
  ['robots','机器人助手','Robot Assistant','部署五种机器人，打理花圃、林地、钓鱼、采矿和战斗。','Deploy five sentinels for gardening, forestry, fishing, mining and combat.'],
  ['fishing','自动钓鱼','Auto Fishing','一键抛竿、收线和选饵，用自动虫网补充鱼饵。','Cast, reel and pick bait with one key. Restock with the automatic bug net.'],
  ['town','NPC 幸福度显示','NPC Happiness Display','查看邻居距离与商店折扣，找出最合适的住房安排。','Check housing distances and shop discounts before moving your NPCs.'],
  ['running','后台运行','Keep Running','切换窗口时让单人世界继续运转，随时控制暂停。','Keep your world moving while you switch windows in single player.']
]
const guides = [
  ['install.html',Download,'安装指南','Installation'],
  ['robots/craft.html',Hammer,'机器人配方','Robot Crafting'],
  ['robots/online.html',Users,'机器人联机','Robot Multiplayer'],
  ['updates.html',ScrollText,'更新日志','Updates']
]
function search() {
  document.querySelector('.VPNavBarSearch .DocSearch-Button')?.click()
}
</script>

<template>
  <main class="wiki">
    <header class="valley">
      <h1>Veeja Mods <span>Wiki</span></h1>
      <p>{{ t('泰拉瑞亚 · 模组百科与玩家指南','Terraria mods & player guides') }}</p>
      <button class="find" @click="search">
        <Search :size="21"/>{{t('搜索模组、物品、合成配方…','Search mods, items and recipes…')}}<kbd>Ctrl K</kbd>
      </button>
    </header>
    <div class="shelf">
      <h2><Boxes/>{{t('模组百科','Explore mods')}}</h2>
      <div class="tiles">
        <a class="mod" v-for="[slug,zh,name,desc,english] in mods" :key="slug" :href="link(slug)">
          <div class="item"><img :src="withBase('/'+slug+'.png')" alt="" width="72" height="72">
            <small>{{releaseLabel(slug, l)}}</small></div>
          <h3>{{t(zh,name)}}<ArrowUpRight :size="19"/></h3>
          <p>{{t(desc,english)}}</p>
        </a>
      </div>
      <h2><BookOpen/>{{t('玩家指南','Player guides')}}</h2>
      <div class="tiles">
        <a class="guide" v-for="[slug,icon,zh,name] in guides" :key="slug" :href="link(slug)">
          <component :is="icon" :size="20"/>{{t(zh,name)}}<ChevronRight :size="16"/>
        </a>
      </div>
      <footer>Veeja Mods Wiki · {{t('卡片显示创意工坊发布状态，源码版本见更新日志','Cards show Steam Workshop status; see Updates for source builds')}}
        <a href="https://github.com/VeejaLiu/VeejaTerrariaMods/issues">{{t('反馈问题','Report an issue')}} ↗</a>
      </footer>
    </div>
  </main>
</template>
