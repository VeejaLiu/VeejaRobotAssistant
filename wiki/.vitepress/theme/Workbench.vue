<script setup>
import { computed, ref, watch, onMounted, onUnmounted } from 'vue'
import { useData, withBase } from 'vitepress'
import { chips, items, materials, plan, shoppingList, tracks } from '../catalog.mjs'
import RecipeTree from './RecipeTree.vue'

const props = defineProps({ mod: { type: String, default: 'VeejaRobotAssistant' } })
const scopedItems = computed(() => Object.fromEntries(Object.entries(items).filter(([, item]) => item.mod === props.mod)))
const {lang} = useData()
const l = computed(()=>Number(lang.value === 'en-US'))
const t = (a,b)=>l.value ? b : a
const ready = ref(false)
const target = ref(Object.keys(scopedItems.value).includes('CombatFolded') ? 'CombatFolded' : Object.keys(scopedItems.value)[0])
const speed = ref(3), storage = ref(3), tier = ref(3), qty = ref(1)
const computer = ref(true), selected = ref([])
const count = computed(()=>Math.max(1,Math.min(99,Math.trunc(Number(qty.value)||1))))
watch(tier,n=>{selected.value=selected.value.slice(0,n)})
const parts = computed(()=>plan(target.value,{
  speed:speed.value, storage:storage.value, tier:tier.value, computer:computer.value, selected:selected.value
}))
const bill = computed(()=>shoppingList(parts.value,count.value))
function selectFragment() {
  const id=Object.keys(scopedItems.value).find(key=>key.toLowerCase()===location.hash.replace(/^#(calc-)?/,''))
  if(id) target.value=id
}
// VitePress skips hashchange for a repeated link. Keep the current URL
// aligned with manual picks so returning to an earlier recipe always works.
function pickItem(event) {
  target.value = event.target.value
  history.replaceState(history.state, '', '#calc-' + target.value.toLowerCase())
}
onMounted(()=>{
  selectFragment()
  window.addEventListener('hashchange',selectFragment)
  ready.value = true
})
onUnmounted(()=>window.removeEventListener('hashchange',selectFragment))
</script>
<template>
  <fieldset class="bench" id="calculator" :disabled="!ready" :aria-busy="!ready">
    <span v-for="item in scopedItems" :key="item.id" :id="'calc-'+item.id.toLowerCase()" class="jump" aria-hidden="true"></span>
    <div class="picker">
      <img :src="withBase('/'+target+'.png')" alt="" />
      <label>{{ t('选择成品','Item') }}
        <select :value="target" @change="pickItem">
          <option v-for="item in scopedItems" :key="item.id" :value="item.id">{{ item.name[l] }}</option>
        </select>
      </label>
      <label>{{ t('数量','Count') }}
        <input v-model.number="qty" type="number" min="1" max="99" step="1" @change="qty=count" />
      </label>
    </div>
    <div v-if="tracks[target]" class="options">
      <label v-if="target!=='FishingSentinelRemote'">{{ t('移速','Speed') }}
        <select v-model.number="speed"><option v-for="i in 3" :key="i" :value="i">{{ 50+i*50 }}%</option></select>
      </label>
      <label>{{ t('仓库','Storage') }}
        <select v-model.number="storage"><option v-for="i in 3" :key="i" :value="i">{{ i*20 }}</option></select>
      </label>
      <label v-if="target==='MiningRemote'"><input type="checkbox" v-model="computer" /> {{ t('含一台电脑','Include one computer') }}</label>
    </div>
    <div v-if="target==='CombatFolded'" class="options">
      <label>{{ t('机体','Chassis') }}
        <select v-model.number="tier"><option v-for="i in 3" :key="i" :value="i">MK-{{ 'I'.repeat(i) }}</option></select>
      </label>
      <span>{{ t('二级芯片','Tier II chips') }} · {{ selected.length }}/{{ tier }}</span>
      <label v-for="id in chips" :key="id">
        <input type="checkbox" :value="id" v-model="selected" :disabled="selected.length>=tier && !selected.includes(id)" />
        <img :src="withBase('/'+id+'.png')" alt="" /> {{ items[id].name[l] }}
      </label>
    </div>
    <div class="ledger">
      <div>
        <strong>{{ t('单件合成树与升级','One item + upgrades') }}</strong>
        <RecipeTree :parts="parts" :lang="l" />
      </div>
      <div aria-live="polite">
        <strong>{{ t('备料总计','Shopping list') }} · ×{{ count }}</strong>
        <div class="line" v-for="(n,id) in bill" :key="id"><span><img :src="withBase('/mat-'+id+'.svg')" alt="" />{{ materials[id][l] }}</span><b>×{{ n }}</b></div>
      </div>
    </div>
    <small v-if="target==='MiningRemote'">{{ t('所有矿工共用升级，电脑最多算一台。另备一把工作镐。','Fleet upgrades and optional computer count once. Bring a separate working pickaxe.') }}</small>
    <a :href="'#'+target.toLowerCase()">{{ t('查看配方和制作站','See recipe and station') }} ↓</a>
  </fieldset>
</template>
<style scoped>
.jump {display:block; height:0; scroll-margin-top:110px}
.bench {min-inline-size:0; margin:0; background:var(--card); border:1px solid var(--rim); border-radius:10px; padding:16px; box-shadow:0 4px var(--lift)}
.bench:disabled {opacity:.7}
.picker {display:grid; grid-template-columns:54px minmax(0,1fr) 68px; gap:12px; align-items:end}
.picker img {width:54px; height:54px; object-fit:contain}
.bench label,.options,.bench small,.bench a {font-size:14px}
.bench select,.picker input {display:block; width:100%; padding:7px; background:var(--vp-c-bg); border:1px solid var(--rim); border-radius:5px; color:inherit; appearance:auto}
.bench :focus-visible {outline:2px solid var(--vp-c-brand-1); outline-offset:2px}
.options,.options label,.line {display:flex; align-items:center; gap:6px}
.options {flex-wrap:wrap; gap:10px 18px; margin-top:14px}
.options select {width:auto}
.options img {width:26px; height:26px; object-fit:contain}
.options input {appearance:auto; width:17px; height:17px}
.options label:has(:disabled) {opacity:.6}
.ledger {display:grid; grid-template-columns:1fr 1fr; gap:20px; margin:16px 0; padding-top:12px; border-top:1px solid var(--rim)}
.ledger strong,.bench small {display:block; margin-bottom:10px}
.line {justify-content:space-between; padding:4px 0; border-bottom:1px dotted var(--rim); font-size:14px}
.line img {display:inline-block; width:22px; height:22px; vertical-align:middle; margin-right:5px}
.line b {color:var(--gold); font-variant-numeric:tabular-nums}
@media(max-width:650px) {
  .ledger {grid-template-columns:minmax(0,1fr)}
  .picker {grid-template-columns:minmax(0,1fr) 68px}
  .picker img {display:none}
  .bench {padding:12px}
  .bench select,.picker input {font-size:16px; min-height:44px}
  .options label {min-height:44px}
  .options {gap:4px 12px}
}
@media(max-width:440px) {
  .picker {grid-template-columns:minmax(0,1fr)}
  .picker label:last-child {display:flex; align-items:center; gap:10px}
  .picker input {width:84px}
}
</style>
