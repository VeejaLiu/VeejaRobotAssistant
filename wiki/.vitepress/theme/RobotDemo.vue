<script setup>
import { computed, ref, onMounted } from 'vue'
import { useData, withBase } from 'vitepress'
import { items } from '../catalog.mjs'
const props=defineProps({kind:String})
const {lang}=useData()
const l=computed(()=>Number(lang.value==='en-US'))
const ready=ref(false)
onMounted(()=>{ ready.value=true })
const step=ref(0)
const level=ref(1)
const stored=ref(false)
const steps={
  robots:[
    ['GardenSentinelRemote','管理','Manage','和已部署的机器人对话，选择管理。','Talk to a deployed sentinel and open Manage.'],
    ['WoodlandSentinelRemote','仓库','Warehouse','按住 Shift 点击存取。给林地巡卫留橡实和空格。','Shift-click to transfer. Leave acorns and free slots for a Woodland Sentinel.'],
    ['WoodlandSentinelRemote','升级与维护','Upgrades','移速和仓库分开升级。试着扩容，再返回仓库查看容量。','Speed and storage are separate. Expand, then check the Warehouse tab.']
  ],
  mining:[
    ['MiningComputer','连接','Connect','右键检查封闭房间、背景墙、出入口和箱子。','Right-click to check enclosure, back walls, entrance and chest.'],
    ['MiningRemote','部署','Deploy','在电脑附近使用折叠采矿哨兵，加入矿队。','Use the folded miner near the computer to join the fleet.'],
    ['MiningComputer','共享镐','Pickaxe','升级页放入未收藏的镐。取下会暂停开采。','Insert an unfavorited pickaxe in Upgrades. Removing it pauses mining.'],
    ['MiningRemote','开工','Start','预览竖井，确认线路和补给，再点击开始。','Preview the shaft, check the route and supplies, then select Start.']
  ],
  combat:[
    ['CombatFolded','MK-I','MK-I','1 个芯片槽。示例装入装甲 II，生命上限 600 → 960。','One slot. Armor II raises maximum HP from 600 to 960.'],
    ['CombatFoldedTier2','MK-II','MK-II','2 个槽。保留装甲 II，再装自修 II，战斗中也能恢复。','Two slots. Keep Armor II and add Self-Repair II for recovery during combat.'],
    ['CombatFoldedTier3','MK-III','MK-III','3 个槽。加装火控 II，获得预判、伤害与暴击加成。','Three slots. Add Fire Control II for prediction, damage and critical chance.']
  ],
  angler:[
    ['FishingSentinelRemote','抛竿','Cast','管理 → 渔具。检查钓竿和鱼饵。','Check the pole and bait in Manage → Tackle.'],
    ['FishingSentinelRemote','等漂','Wait','在状态页检查水池大小与渔力。','Check pool size and fishing power in Status.'],
    ['FishingSentinelRemote','收线','Reel','仓库 → 全部取出。渔具仍然保留。','Warehouse → Take all leaves the tackle equipped.']
  ]
}
const row=computed(()=>steps[props.kind][step.value])
const loadout=['Deflector','RepairChipII','Predictive']
</script>
<template>
  <figure class="walk">
    <figcaption>{{ l?'Interactive diagram · mod sprites':'交互示意 · 模组原图' }}</figcaption>
    <div class="switches">
      <button v-for="(s,i) in steps[kind]" :key="i" :disabled="!ready" :aria-pressed="step===i" @click="step=i">
        {{ i+1 }} · {{ s[l+1] }}
      </button>
    </div>
    <div class="scene" aria-live="polite">
      <div v-if="kind==='angler'" class="atlas" :key="step" :class="'phase'+step"
        :style="{backgroundImage:'url('+withBase('/FishingSentinelRobot.png')+')'}"></div>
      <img v-else :src="withBase('/'+row[0]+'.png')" alt="" />
      <div>
        <div class="sockets" v-if="kind==='combat'">
          <span v-for="(chip,i) in loadout" :key="chip">
            <img v-if="i<=step" :src="withBase('/'+chip+'.png')" :alt="items[chip].name[l]" />
            <template v-else>×</template>
          </span>
        </div>
        {{ row[l+3] }}
        <div v-if="kind==='robots' && step===1" class="example">
          <button @click="stored=!stored">
            <img :src="withBase('/mat-Acorn.svg')" alt="" />
            {{ stored ? (l?'Take acorns':'取出橡实') : (l?'Store acorns':'存入橡实') }}
          </button>
          {{ l?'Slots used':'已占格数' }} {{ stored?1:0 }}/{{ level*20 }}
        </div>
        <div v-if="kind==='robots' && step===2" class="example">
          <button @click="level=level===3?1:level+1">
            {{ level===3 ? (l?'Reset':'重置') : (l?'Expand':'扩容') }}
            <template v-if="level!==3">
              {{ level===1 ? (l?'Iron/Lead':'铁或铅锭') : (l?'Gold/Platinum':'金或铂金锭') }} ×8
            </template>
          </button>
          {{ level*20 }} {{ l?'slots':'格' }}
        </div>
      </div>
    </div>
  </figure>
</template>
<style scoped>
.walk {margin:14px 0; background:var(--card); border:1px solid var(--rim); border-radius:8px; padding:10px 14px}
figcaption {font-size:13px; color:var(--vp-c-text-2)}
.switches,.scene,.sockets {display:flex; align-items:center; gap:10px}
.switches {flex-wrap:wrap; margin:6px 0 10px}
button {border-bottom:3px solid transparent; padding:6px 4px; font-size:14px; font-weight:600}
button[aria-pressed=true] {border-color:var(--gold);color:var(--gold)}
button:disabled {opacity:.6}
@media(max-width:650px) {
  button {min-height:44px}
  .walk .switches {gap:4px 8px}
  .walk .scene {gap:10px}
}
button:focus-visible {outline:2px solid var(--vp-c-brand-1)}
.scene {min-height:72px; gap:14px; font-size:15px}
.scene>img {width:60px; height:56px; object-fit:contain; flex:none}
.example {display:flex; gap:8px; flex-wrap:wrap; align-items:center; margin-top:10px}
.example button {border:1px solid var(--rim); color:var(--vp-c-brand-1); padding:5px 8px}
.example img {display:inline-block; width:20px; height:20px; vertical-align:middle}
.sockets {margin-bottom:10px}
.sockets span {display:grid; place-items:center; background:var(--vp-c-bg); border:1px solid var(--rim); width:40px; height:40px}
.sockets img {width:32px; height:32px; object-fit:contain}
.atlas {width:80px; height:72px; flex:none; image-rendering:pixelated; background-size:80px 2592px; background-repeat:no-repeat;
  background-position:0 var(--start);animation:frames 1.3s steps(8) 3}
.phase0 {--start:-576px;--end:-1152px}
.phase1 {--start:-1152px;--end:-1728px}
.phase2 {--start:-1728px;--end:-2592px;animation-timing-function:steps(12)}
@keyframes frames {to{background-position:0 var(--end)}}
@media(prefers-reduced-motion:reduce){.atlas{animation:none}}
</style>
