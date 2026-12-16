// Original simplified material symbols. The game sprites are not distributed here.
import { writeFileSync } from 'node:fs'
import { materials } from './catalog.mjs'

const bar='M2 13L5 6H18L22 10L19 17H5Z M2 13H16L18 6M16 13L19 17'
const gem='M2 9L7 4H17L22 9L12 21Z M2 9H22M7 4L9 9L12 21L15 9L17 4'
const symbols={
  IronBar:['b0baca',bar], BasicMetal:['ea925f',bar], SilverTier:['cfe7ff',bar], GoldTier:['ffd45d',bar],
  ChipGem:['cc9aff',gem], FireGem:['fa6376',gem], SupplyGem:['ffbc48',gem],
  ArmorGem:['639cff',gem], RepairGem:['4ad192',gem],
  Wood:['c58a55','M3 13L15 3Q22 2 22 10L10 21Q2 22 3 13ZM3 13Q10 11 10 21M9 13L18 5'],
  FallenStar:['ffe985','M12 2L15 9L22 10L17 15L18 22L12 18L6 22L7 15L2 10L9 9Z'],
  Glass:['9ee6fa','M4 3H20V21H4ZM7 11L12 6M9 15L16 8'],
  DaybloomSeeds:['a2df6e','M12 19V10Q2 12 3 4Q11 3 12 10Q14 4 21 5Q21 13 12 12M6 20Q12 15 18 20Z'],
  ClayPot:['de825d','M4 8H20L17 20H7ZM3 4H21V9H3Z'],
  axe:['d49157','M4 20L17 3L20 5L7 22ZM12 6L6 3L2 10L9 13Z'],
  Acorn:['c99056','M6 9Q5 17 12 21Q19 17 18 9ZM4 10Q5 1 12 5L14 2L15 5Q20 6 20 10Z'],
  WoodFishingPole:['f2bb79','M2 21L15 3H17L5 22ZM17 3L20 17Q20 21 17 18'],
  Worm:['f593a1','M2 16Q6 5 12 12T19 6L22 7Q20 22 12 16T5 19Z'],
  pickaxe:['adbbc9','M3 20L15 5L18 8L6 22ZM5 4Q19 0 21 17L14 9Z'],
  Torch:['ffad48','M10 11H14V22H10ZM12 2Q24 14 12 14Q4 14 8 6L10 8Z'],
  Lens:['efaaba','M2 12Q12 0 22 12Q12 24 2 12ZM9 12A3 3 0 1 0 15 12A3 3 0 1 0 9 12'],
  BugNet:['d2e8ef','M3 20L12 11L14 13L5 22ZM9 10Q9 1 21 3Q23 17 14 15ZM12 6L18 12M13 11L18 6'],
  Ammo:['e6cf99','M2 17L5 18L16 7L13 5L22 2L19 11L17 9L7 19L7 22L2 22Z'],
  LesserHealingPotion:['ff7786','M9 3H15V9Q26 19 15 21H9Q0 19 9 9ZM7 12H17M8 6H16']
}
export function drawMaterials(){
  for(const id of Object.keys(materials)){
    const [color,path]=symbols[id]
    writeFileSync('public/mat-'+id+'.svg',
      '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24"><path fill="#'+color+'" stroke="#29324b" stroke-width="1.5" stroke-linejoin="round" d="'+path+'"/></svg>')
  }
}
