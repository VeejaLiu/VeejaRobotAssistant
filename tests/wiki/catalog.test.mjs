import { test } from 'node:test'
import assert from 'node:assert/strict'
import { readFileSync, readdirSync } from 'node:fs'
import { items, materials, totals, plan, tracks, chips, shoppingList } from '../../wiki/.vitepress/catalog.mjs'
import { recipes } from '../../wiki/.vitepress/recipes.mjs'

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
  assert.deepEqual(new Set(ids),new Set(Object.keys(items)))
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
  assert.equal(checked,ids.length+1,'Supply I has two recipes')
  for (const token of ['ItemID.CopperAxe, ItemID.TinAxe','ItemID.IronPickaxe, ItemID.LeadPickaxe',
    'ItemID.CopperBar, ItemID.TinBar','ItemID.SilverBar, ItemID.TungstenBar','ItemID.GoldBar, ItemID.PlatinumBar',
    'recipe.AddIngredient<BlankRobot>().AddTile(TileID.Anvils)','ItemID.WoodenArrow, 25','ItemID.MusketBall, 25',
    'Gems("FireGem", ItemID.Ruby, ItemID.Diamond)','Gems("SupplyGem", ItemID.Topaz, ItemID.Amber, ItemID.Diamond)',
    'Gems("ArmorGem", ItemID.Sapphire, ItemID.Diamond)','Gems("RepairGem", ItemID.Emerald, ItemID.Diamond)'])
    assert(code.includes(token),token)
})

test('Published recipes match both locales and every material resolves',()=>{
  for(const l of [0,1]) {
    const dir='wiki/'+(l?'en/':'')
    assert(read(dir+'craft.md').includes(recipes(l)),dir+'craft.md is stale')
    for(const {id,name,page} of Object.values(items)) {
      const mod=id==='AutomaticBugNet'?'AutoAngling':'VeejaRobotAssistant'
      const locale=read('ModSources/'+mod+'/Localization/'+(l?'en-US':'zh-Hans')+'_Mods.'+mod+'.hjson')
      assert(locale.includes('DisplayName: '+name[l]),name[l])
      assert(read(dir+page+'.md').includes('./craft.md'),page)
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
  for(const [id,cost] of Object.entries(tracks)){
    assert.equal(cost,id==='MiningRemote'?15:8)
    for(const l of [0,1]){
      const doc=read('wiki/'+(l?'en/':'')+items[id].page+'.md')
      for(const [tier,n] of [['II',40],['III',60]]) {
        const row=doc.split('\n').find(line=>line.startsWith('| '+tier+' |'))
        assert(row?.includes(String(cost)) && row.includes(String(n)),id+' '+tier)
      }
    }
  }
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
