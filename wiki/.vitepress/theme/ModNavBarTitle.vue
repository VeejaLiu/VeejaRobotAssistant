<script setup>
import { computed } from 'vue'
import { useData, withBase } from 'vitepress'
import { useSidebar } from 'vitepress/theme'
import { modCatalog } from '../catalog.mjs'

const { page, lang, site } = useData()
const { hasSidebar } = useSidebar()

const en = computed(() => lang.value === 'en-US')
const prefix = computed(() => (en.value ? '/en/' : '/'))
const currentMod = computed(() => {
  const rel = (page.value.relativePath || '').replace(/^en\//, '')
  return modCatalog.find(m => rel.startsWith(m.slug + '/')) || null
})
const href = computed(() =>
  withBase(currentMod.value ? `${prefix.value}${currentMod.value.slug}/` : prefix.value)
)
const label = computed(() =>
  currentMod.value ? (en.value ? currentMod.value.en : currentMod.value.zh) : site.value.title
)
</script>

<template>
  <div class="VPNavBarTitle" :class="{ 'has-sidebar': hasSidebar }">
    <a class="title" :href="href">
      <img
        v-if="currentMod"
        class="logo"
        :src="withBase('/' + currentMod.slug + '.png')"
        alt=""
        width="32"
        height="32"
      />
      <span class="mod-nav-title">{{ label }}</span>
    </a>
  </div>
</template>

<style scoped>
.title {
  display: flex;
  align-items: center;
  gap: 10px;
  border-bottom: 1px solid transparent;
  width: 100%;
  height: var(--vp-nav-height);
  font-size: 17px;
  font-weight: 700;
  color: var(--vp-c-text-1);
  transition: opacity 0.25s;
}

.mod-nav-title {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

@media (min-width: 960px) {
  .title {
    flex-shrink: 0;
  }

  .VPNavBarTitle.has-sidebar .title {
    border-bottom-color: var(--vp-c-divider);
  }
}

.logo {
  flex-shrink: 0;
  width: 32px;
  height: 32px;
  object-fit: contain;
}
</style>
