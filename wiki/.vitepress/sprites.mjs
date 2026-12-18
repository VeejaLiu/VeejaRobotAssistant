import { cpSync, existsSync, mkdirSync } from 'node:fs'
import { items } from './catalog.mjs'

export function copySprites() {
  const robots = '../ModSources/VeejaRobotAssistant/Content/Robots/'
  for (const {id,folder} of Object.values(items)) {
    const dir = folder ? robots + folder : '../ModSources/AutoFishingByVeeja'
    cpSync(dir + '/' + id + '.png', 'public/' + id + '.png')
  }
  for (const name of ['Combat/CombatFoldedTier2','Combat/CombatFoldedTier3','Fishing/FishingSentinelRobot'])
    cpSync(robots + name + '.png','public/' + name.split('/')[1] + '.png')
  mkdirSync('public/live', { recursive: true })
  const gallery = '../ModSources/VeejaRobotAssistant/docs/workshop/gallery/'
  for (const shot of ['area','catch','equipment','patrol','pickaxe','power','service','supplies','tackle','upgrade','warehouse']) {
    if (existsSync(gallery + shot + '.png')) cpSync(gallery + shot + '.png', 'public/live/' + shot + '.png')
  }
}
