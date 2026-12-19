import { test } from 'node:test'
import assert from 'node:assert/strict'
import { existsSync, readFileSync, readdirSync } from 'node:fs'
import { modCatalog, items, questRewards, materials, totals, plan, tracks, chips, shoppingList, sentinels, upgradeTiers, combatChassis, combatChips, releases, configs, releaseLabel } from '../../wiki/.vitepress/catalog.mjs'
import { recipes } from '../../wiki/.vitepress/recipes.mjs'
import { replaceSpecs } from '../../wiki/.vitepress/specs.mjs'

const root = new URL('../../', import.meta.url)
const read = path => readFileSync(new URL(path,root),'utf8')
const robot = 'ModSources/VeejaRobotAssistant/'
const sources = readdirSync(new URL('ModSources/',root),{recursive:true})
  .filter(path=>path.endsWith('.cs') && !/(^|[\\/])(obj|bin)[\\/]/.test(path))
  .map(path=>read('ModSources/'+path).replace(/\/\/[^\n]*/g,''))
const code = sources.join('\n')

test('Every concrete item and registered recipe has a bilingual catalog entry',()=>{
  const classes = [...code.matchAll(/\bclass (\w+)(?:<[^>]*>)?\s*:\s*(\w+)/g)]
  const bases = new Set(['ModItem'])
  for (let size=0; size!==bases.size;) {
    size=bases.size
    for(const [,name,parent] of classes) if(bases.has(parent)) bases.add(name)
  }
  const ids = [...code.matchAll(/(?<!abstract )class (\w+)(?:<[^>]*>)?\s*:\s*(\w+)/g)]
    .filter(([,id,parent])=>bases.has(parent)).map(m=>m[1])
  assert.deepEqual(new Set(ids),new Set([...Object.keys(items), ...Object.keys(questRewards)]))
  assert.doesNotMatch(code,/\bRecipe\.Create\s*\(/,'Review new recipe registration syntax')
  let checked=0
  for (const source of sources) {
    for (const match of source.matchAll(/\bCreateRecipe\(\)([^;]+);/g)) {
      const id=[...source.slice(0,match.index).matchAll(/class (\w+)/g)].at(-1)[1]
      const body=match[1]
      const recipe=body.includes('.Specialize()') ? {BlankRobot:1} : {}
      assert.equal(body.includes('TileID.Anvils') || !!recipe.BlankRobot,id!=='AutomaticBugNet',id)
      assert.match(body,/\.Register\(\)/)
      for(const m of body.matchAll(/\.Add(?:Ingredient|RecipeGroup)(?:<(\w+)>)?\(([^)]*)\)/g)) {
        const [raw,n]=m[2].split(',').map(x=>x.trim())
        const key=m[1] || raw.replaceAll('"','').split(/[.:]/).pop()
        const name=({Gems:'ChipGem',WoodenArrow:'Ammo',MusketBall:'Ammo'})[key] || key
        assert(!recipe[name],id+' duplicate ingredient '+name)
        recipe[name]=Number(n || 1)
      }
      assert.deepEqual(recipe,items[id]?.recipe,id)
      checked++
    }
  }
  assert.equal(checked,Object.keys(items).length+1,'Supply I has two recipes')
  for (const token of ['ItemID.CopperAxe, ItemID.TinAxe','.Where(IsCraftingPickaxe)',
    'ItemID.CopperBar, ItemID.TinBar','ItemID.SilverBar, ItemID.TungstenBar','ItemID.GoldBar, ItemID.PlatinumBar',
    'recipe.AddIngredient<BlankRobot>().AddTile(TileID.Anvils)','ItemID.WoodenArrow, 25','ItemID.MusketBall, 25',
    'Gems("FireGem", ItemID.Ruby, ItemID.Diamond)','Gems("SupplyGem", ItemID.Topaz, ItemID.Amber, ItemID.Diamond)',
    'Gems("ArmorGem", ItemID.Sapphire, ItemID.Diamond)','Gems("RepairGem", ItemID.Emerald, ItemID.Diamond)'])
    assert(code.includes(token),token)
})

test('Published recipes match both locales and every material resolves',()=>{
  for(const l of [0,1]) {
    const dir='wiki/'+(l?'en/':'')
    assert(read(dir+'robots/craft.md').includes(recipes(l,'VeejaRobotAssistant')),dir+'robots/craft.md is stale')
    assert(!read(dir+'robots/craft.md').includes('AutomaticBugNet'),dir+'robots/craft.md must not include AutomaticBugNet')
    assert(read(dir+'fishing/index.md').includes('#automaticbugnet'),dir+'fishing/index.md missing #automaticbugnet')
    for (const [id,{mod,name,page}] of Object.entries(questRewards)) {
      const locale=read('ModSources/'+mod+'/Localization/'+(l?'en-US':'zh-Hans')+'_Mods.'+mod+'.hjson')
      assert(locale.includes('DisplayName: "'+name[l]+'"'),id)
      assert(read(dir+page+'.md').includes(name[l]),page)
      assert(code.includes('rewardItems.Add(new Item(ModContent.ItemType<'+id+'>(), 1))'),id)
      assert(!items[id],id+' must not appear in crafting recipes')
    }
    for(const {id,mod,name,page} of Object.values(items)) {
      const locale=read('ModSources/'+mod+'/Localization/'+(l?'en-US':'zh-Hans')+'_Mods.'+mod+'.hjson')
      assert(locale.includes('DisplayName: '+name[l]),name[l])
      if (mod==='VeejaRobotAssistant') assert(read(dir+page+'.md').includes('./craft.md'),page)
      for(const key of Object.keys(totals({[id]:1}))) assert(materials[key]?.[l],key)
    }
  }
})

test('Upgrade amounts, capacity, chassis and chip limits',()=>{
  const bars=read(robot+'Common/Upgrades/UpgradeBars.cs')
  assert.match(bars,/MaxLevel = 3;/)
  assert.match(bars,/level is 1 or 2 \? \(fleet \? 15 : 8\) : 0/)
  assert.match(bars,/1 => item.type is ItemID.IronBar or ItemID.LeadBar/)
  assert.match(bars,/2 => item.type is ItemID.GoldBar or ItemID.PlatinumBar/)
  assert(code.includes('100 + (Clamp(level) - 1) * 50'))
  assert(code.includes('1 => 600, 2 => 1000, _ => 1600'))
  assert(code.includes('WeaponCount => Tier == 3 ? 2 : 1'))
  assert(code.includes('AmmoCount => Tier == 1 ? 2 : 4'))
  assert(code.includes('ChipCount => Tier;'))
  assert(code.includes('PageSize = 20;'))
  assert.deepEqual(upgradeTiers.map(r => r.slots), [20, 40, 60])
  assert.deepEqual(upgradeTiers.map(r => r.speed), [100, 150, 200])
  assert.deepEqual(combatChassis.map(c => c.hp), [600, 1000, 1600])
  assert.deepEqual(combatChassis.map(c => c.weapons), [1, 1, 2])
  assert.deepEqual(combatChassis.map(c => c.ammo), [2, 4, 4])
  assert.deepEqual(combatChassis.map(c => c.chips), [1, 2, 3])
  assert.equal(combatChips.length, 4)
  for(const [id,cost] of Object.entries(tracks)){
    assert.equal(cost,id==='MiningRemote'?15:8)
    const entry = Object.values(sentinels).find(s => s.itemId === id)
    assert(entry, id)
    assert.equal(entry.costPerStep, cost, id)
    for(const l of [0,1]){
      const doc=read('wiki/'+(l?'en/':'')+items[id].page+'.md')
      assert(doc.includes('<!-- specs:'+entry.slug+'-upgrades -->'), id+' missing upgrade spec marker')
    }
  }
  for (const l of [0, 1]) {
    const dir = 'wiki/' + (l ? 'en/' : '')
    assert(read(dir + 'robots/index.md').includes('<!-- specs:overview -->'))
    assert(read(dir + 'robots/mining.md').includes('<!-- specs:mining-settings -->'))
    assert(read(dir + 'fishing/index.md').includes('<!-- specs:fishing-settings -->'))
    assert(read(dir + 'angler/index.md').includes('<!-- specs:angler-settings -->'))
    assert(read(dir + 'running/index.md').includes('<!-- specs:running-settings -->'))
    const combatDoc = read(dir + 'robots/combat.md')
    for (const mode of ['combat-chassis', 'combat-chip-effects'])
      assert(combatDoc.includes('<!-- specs:' + mode + ' -->'), dir + 'robots/combat.md missing ' + mode)
    for (const retired of ['install.md', 'faq.md', 'updates.md']) {
      assert(!existsSync(new URL(dir + retired, root)), dir + retired + ' must not exist as a coupled global page')
    }
    for (const mod of modCatalog) {
      for (const pillar of ['index.md', 'install.md', 'faq.md', 'updates.md']) {
        assert(existsSync(new URL(`${dir}${mod.slug}/${pillar}`, root)), `Missing ${dir}${mod.slug}/${pillar}`)
      }
    }
  }
  for (const mod of modCatalog) {
    assert(releaseLabel(mod.slug, 0) && releaseLabel(mod.slug, 1), mod.slug + ' release metadata')
  }
  const mineCfg = read(robot + 'Common/Configs/MiningAutomationConfig.cs')
  for (const opt of configs.mining) assert(mineCfg.includes('public bool ' + opt.key), 'MiningAutomationConfig missing ' + opt.key)
  const fishCfg = read('ModSources/AutoFishingByVeeja/AutoFishingByVeeja.cs')
  for (const opt of configs.fishing) assert(fishCfg.includes(opt.key + ' { get; set; }'), 'AnglingConfig missing ' + opt.key)
  const anglerCfg = read('ModSources/SuckUpAngler/QuestConfig.cs')
  for (const opt of configs.angler) assert(anglerCfg.includes(opt.key + ' { get; set; }'), 'QuestConfig missing ' + opt.key)
  const runCfg = read('ModSources/KeepRunning/BackgroundConfig.cs')
  for (const opt of configs.running) assert(runCfg.includes(opt.key + ' { get; set; }'), 'BackgroundConfig missing ' + opt.key)
  assert.deepEqual(plan('FishingSentinelRemote',{speed:3,storage:2}),{FishingSentinelRemote:1,IronBar:8})
  assert.deepEqual(plan('WoodlandSentinelRemote',{speed:3,storage:3}),{WoodlandSentinelRemote:1,IronBar:16,GoldTier:16})
  assert.deepEqual(totals(plan('CombatFolded',{tier:3})),{
    IronBar:20,BasicMetal:10,Wood:10,FallenStar:1,Lens:2,SilverTier:5,GoldTier:10,ChipGem:3
  })
  assert.deepEqual(plan('CombatFolded',{tier:1,selected:chips}),{CombatFolded:1,Predictive:1})
  assert.deepEqual(totals({PrecisionFeed:2}),{BasicMetal:6,Glass:4,Ammo:50,GoldTier:10,SupplyGem:6})
})

test('Three miners share one computer and one pair of fleet upgrades',()=>{
  const parts=plan('MiningRemote',{speed:3,storage:3,computer:true})
  assert.deepEqual(shoppingList(parts,3),{
    IronBar:70,BasicMetal:35,Wood:30,FallenStar:4,pickaxe:3,Torch:30,GoldTier:30,Glass:4
  })
  assert.deepEqual(shoppingList(plan('FishingSentinelRemote',{storage:3}),2),{
    IronBar:36,BasicMetal:20,Wood:20,FallenStar:2,WoodFishingPole:2,Worm:6,GoldTier:16
  })
})

test('Wiki terminology consistency, generated specs, and forbidden terms',()=>{
  const wikiFiles = readdirSync(new URL('wiki/', root), {recursive:true})
    .map(p => p.replaceAll('\\', '/'))
    .filter(p => p.endsWith('.md') && !p.startsWith('.vitepress/') && !p.startsWith('node_modules/'))
  const forbiddenZh = ['粘土盆', '花圃机器人', '伐木机器人', '钓鱼机器人', '采矿机器人', '战斗机器人', 'GitHub · Veeja']
  const forbiddenEn = ['Garden Robot', 'Woodland Robot', 'Fishing Robot', 'Mining Robot', 'Combat Robot', 'GitHub · Veeja']
  for (const file of wikiFiles) {
    const text = read('wiki/' + file)
    const lang = file.startsWith('en/') ? 1 : 0
    if (text.includes('<!-- specs:')) {
      assert.equal(text, replaceSpecs(text, lang), file + ': generated spec block is stale; run npm run sync')
    }
    const forbidden = lang ? forbiddenEn : forbiddenZh
    for (const word of forbidden) {
      assert(!text.includes(word), file + ': forbidden term "' + word + '"')
    }
  }
})
