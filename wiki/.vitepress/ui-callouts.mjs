import { mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import { deflateSync, inflateSync } from 'node:zlib'

// CRC32 table for lossless PNG chunk writing.
const crcTable = new Uint32Array(256)
for (let n = 0; n < 256; n++) {
  let c = n
  for (let k = 0; k < 8; k++) c = (c & 1) ? (0xedb88320 ^ (c >>> 1)) : (c >>> 1)
  crcTable[n] = c >>> 0
}
function crc32(buf) {
  let c = 0xffffffff
  for (let i = 0; i < buf.length; i++) c = crcTable[(c ^ buf[i]) & 0xff] ^ (c >>> 8)
  return (c ^ 0xffffffff) >>> 0
}
function chunk(type, data) {
  const len = Buffer.alloc(4)
  len.writeUInt32BE(data.length, 0)
  const body = Buffer.concat([Buffer.from(type, 'ascii'), data])
  const crc = Buffer.alloc(4)
  crc.writeUInt32BE(crc32(body), 0)
  return Buffer.concat([len, body, crc])
}

function decodePng(buf) {
  let pos = 8
  let w = 0, h = 0, bpp = 4, ihdr = null
  const idats = []
  while (pos < buf.length) {
    const len = buf.readUInt32BE(pos)
    const type = buf.toString('ascii', pos + 4, pos + 8)
    const data = buf.subarray(pos + 8, pos + 8 + len)
    pos += 12 + len
    if (type === 'IHDR') {
      ihdr = Buffer.from(data)
      w = data.readUInt32BE(0)
      h = data.readUInt32BE(4)
      const ct = data[9]
      bpp = ct === 6 ? 4 : 3
    } else if (type === 'IDAT') {
      idats.push(data)
    }
  }
  const raw = inflateSync(Buffer.concat(idats))
  const stride = w * bpp
  const pixels = Buffer.alloc(w * h * 4)
  let i = 0
  let prev = Buffer.alloc(stride)
  for (let y = 0; y < h; y++) {
    const flt = raw[i++]
    const row = Buffer.from(raw.subarray(i, i + stride))
    i += stride
    if (flt === 1) {
      for (let x = bpp; x < stride; x++) row[x] = (row[x] + row[x - bpp]) & 0xff
    } else if (flt === 2) {
      for (let x = 0; x < stride; x++) row[x] = (row[x] + prev[x]) & 0xff
    } else if (flt === 3) {
      for (let x = 0; x < stride; x++) {
        const a = x >= bpp ? row[x - bpp] : 0
        row[x] = (row[x] + ((a + prev[x]) >> 1)) & 0xff
      }
    } else if (flt === 4) {
      for (let x = 0; x < stride; x++) {
        const a = x >= bpp ? row[x - bpp] : 0
        const b = prev[x]
        const c = x >= bpp ? prev[x - bpp] : 0
        const p = a + b - c
        const pa = Math.abs(p - a), pb = Math.abs(p - b), pc = Math.abs(p - c)
        const pr = (pa <= pb && pa <= pc) ? a : (pb <= pc ? b : c)
        row[x] = (row[x] + pr) & 0xff
      }
    }
    for (let x = 0; x < w; x++) {
      const dst = (y * w + x) * 4
      const src = x * bpp
      pixels[dst] = row[src]
      pixels[dst + 1] = row[src + 1]
      pixels[dst + 2] = row[src + 2]
      pixels[dst + 3] = bpp === 4 ? row[src + 3] : 255
    }
    prev = row
  }
  ihdr[9] = 6 // RGBA output
  return { w, h, ihdr, pixels }
}

function encodePng({ w, h, ihdr, pixels }) {
  const stride = w * 4
  const raw = Buffer.alloc(h * (1 + stride))
  for (let y = 0; y < h; y++) {
    const outOff = y * (1 + stride)
    raw[outOff] = 0 // filter: None
    pixels.copy(raw, outOff + 1, y * stride, (y + 1) * stride)
  }
  const sig = Buffer.from([137, 80, 78, 71, 13, 10, 26, 10])
  return Buffer.concat([
    sig,
    chunk('IHDR', ihdr),
    chunk('IDAT', deflateSync(raw, { level: 9 })),
    chunk('IEND', Buffer.alloc(0))
  ])
}

function setPx(pixels, w, h, x, y, r, g, b) {
  if (x < 0 || y < 0 || x >= w || y >= h) return
  const o = (y * w + x) * 4
  pixels[o] = r
  pixels[o + 1] = g
  pixels[o + 2] = b
  pixels[o + 3] = 255
}

function drawRect(pixels, w, h, x1, y1, x2, y2, [r, g, b]) {
  for (let x = x1; x <= x2; x++) {
    setPx(pixels, w, h, x, y1, r, g, b)
    setPx(pixels, w, h, x, y2, r, g, b)
  }
  for (let y = y1; y <= y2; y++) {
    setPx(pixels, w, h, x1, y, r, g, b)
    setPx(pixels, w, h, x2, y, r, g, b)
  }
}

// Pixel-aligned 2x-grid callout box: 2px dark navy outer rim + 2px gold highlight + 1px dark inner rim.
function drawCalloutBox(img, [x1, y1, x2, y2]) {
  const dark = [13, 20, 40]
  const gold = [255, 212, 119]
  const bright = [255, 243, 196]
  drawRect(img.pixels, img.w, img.h, x1 - 3, y1 - 3, x2 + 3, y2 + 3, dark)
  drawRect(img.pixels, img.w, img.h, x1 - 2, y1 - 2, x2 + 2, y2 + 2, gold)
  drawRect(img.pixels, img.w, img.h, x1 - 1, y1 - 1, x2 + 1, y2 + 1, bright)
  drawRect(img.pixels, img.w, img.h, x1, y1, x2, y2, dark)
}

export const callouts = {
  area: [
    [21, 70, 177, 110],   // Work area tab
    [478, 162, 661, 246], // Width / Height - + buttons
    [360, 281, 667, 320]  // Planting · Balanced strategy button
  ],
  warehouse: [
    [187, 70, 344, 110],  // Warehouse tab
    [34, 180, 283, 238]   // Seed / acorn cargo slots
  ],
  service: [
    [354, 70, 510, 110],  // Upgrades tab
    [352, 134, 660, 162], // Health bar / Repair button
    [352, 219, 660, 258], // Expand storage button
    [352, 311, 660, 345]  // Upgrade speed button
  ],
  tackle: [
    [21, 70, 143, 110],   // Tackle tab
    [73, 177, 131, 235],  // Pole slot
    [280, 177, 616, 235]  // 5 Bait slots
  ],
  catch: [
    [153, 70, 275, 110],  // Warehouse tab
    [190, 352, 508, 389]  // Take all (all cargo pages) button
  ],
  power: [
    [285, 70, 408, 110],  // Fishing power tab
    [36, 136, 310, 165],  // Current fishing power at float
    [36, 336, 650, 368]   // Effective pond tiles readout
  ],
  pickaxe: [
    [371, 74, 527, 114],  // Upgrades tab
    [65, 162, 124, 222],  // Shared pickaxe slot
    [336, 315, 684, 358], // Fleet Mobility upgrade button
    [336, 440, 684, 483]  // Fleet Cargo upgrade button
  ],
  supplies: [
    [204, 74, 361, 114],  // Warehouse tab
    [448, 130, 685, 161]  // Import from chests button
  ],
  equipment: [
    [21, 70, 177, 110],   // Equipment tab
    [36, 179, 162, 237],  // Weapon slots
    [196, 179, 442, 237], // Ammo slots
    [478, 179, 664, 237]  // Chip slots
  ],
  patrol: [
    [354, 70, 510, 110],  // Combat settings tab
    [168, 124, 678, 209], // Mode & Priority buttons
    [35, 282, 665, 322]   // Anchor & Patrol range controls
  ],
  upgrade: [
    [520, 70, 677, 110],  // Upgrades tab
    [21, 240, 433, 279]   // Apply MK-II retrofit button
  ]
}

export function drawCallouts() {
  mkdirSync('public/ui', { recursive: true })
  for (const [name, boxes] of Object.entries(callouts)) {
    const img = decodePng(readFileSync(`public/live/${name}.png`))
    for (const box of boxes) drawCalloutBox(img, box)
    writeFileSync(`public/ui/${name}.png`, encodePng(img))
  }
}
