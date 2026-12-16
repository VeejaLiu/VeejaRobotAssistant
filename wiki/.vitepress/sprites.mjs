import { cpSync } from 'node:fs'
import { items } from './catalog.mjs'

export function copySprites() {
  const robots = '../ModSources/VeejaRobotAssistant/Content/Robots/'
  for (const {id,folder} of Object.values(items)) {
    const dir = folder ? robots + folder : '../ModSources/AutoAngling'
    cpSync(dir + '/' + id + '.png', 'public/' + id + '.png')
  }
  for (const name of ['Combat/CombatFoldedTier2','Combat/CombatFoldedTier3','Fishing/FishingSentinelRobot'])
    cpSync(robots + name + '.png','public/' + name.split('/')[1] + '.png')
}
