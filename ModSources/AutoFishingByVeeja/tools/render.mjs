// Pixel art for Auto Fishing. All drawing coordinates refer to the logical grid.
import { readFileSync, writeFileSync } from 'node:fs';
import { PNG } from 'pngjs';
import gifenc from 'gifenc';

const { GIFEncoder, quantize, applyPalette } = gifenc;
const output = (file, bytes) => writeFileSync(new URL('../' + file, import.meta.url), bytes);
const ink = 0x091d35, foam = 0xfff9dc, lemon = 0xffda59, aqua = 0x74fff6;
const { cos, sin, round, PI } = Math;
let frame;
const trim = PNG.sync.read(readFileSync(new URL('../../../branding/gold-frame.png', import.meta.url)));
const mini = PNG.sync.read(readFileSync(new URL('../../../branding/mini-frame.png', import.meta.url)));

function overlay(image, layer) {
  for (let i = 0; i < layer.data.length; i += 4) {
    if (layer.data[i+3]) image.data.writeUInt32BE(layer.data.readUInt32BE(i), i);
  }
  return image;
}

function start(width, height) {
  frame = new PNG({ width, height });
}
function box(x, y, w, h, color) {
  const x0 = Math.max(0, round(x)), x1 = Math.min(frame.width, round(x + w));
  const y0 = Math.max(0, round(y)), y1 = Math.min(frame.height, round(y + h));
  for (let j = y0; j < y1; j++)
    for (let i = x0; i < x1; i++)
      frame.data.writeUInt32BE(color * 256 + 255, (j * frame.width + i) * 4);
}
function oval(x, y, rx, ry, color) {
  for (let j = -ry; j <= ry; j++) {
    const half = round(rx * Math.sqrt(1 - (j / (ry + .35)) ** 2));
    box(x - half, y + j, half * 2 + 1, 1, color);
  }
}
function sparkle(x, y, size, color) {
  box(x - size, y, size * 2 + 1, 1, color);
  box(x, y - size, 1, size * 2 + 1, color);
  if (size >= 3) box(x - 1, y - 1, 3, 3, color);
  box(x, y, 1, 1, foam);
}
function exportFrame(width, height) {
  const out = new PNG({ width, height });
  for (let y = 0; y < height; y++) {
    const row = Math.floor((y + .5) * frame.height / height) * frame.width;
    for (let x = 0; x < width; x++) {
      const col = Math.floor((x + .5) * frame.width / width);
      out.data.writeUInt32BE(frame.data.readUInt32BE((row + col) * 4), (y * width + x) * 4);
    }
  }
  return out;
}
function saveIcon(file, size) {
  output(file, PNG.sync.write(exportFrame(size, size)));
}

// Sunset, distant hills, firs, then broken bands of sunlight on the lake.
function lake(cx, time) {
  const w = frame.width;
  const sky = [0x534584, 0x795890, 0xa26590, 0xd67384, 0xfc9074, 0xffb66d, 0xffda8b];
  sky.forEach((color, i) => box(0, i * 6, w, 6, color));
  const sun = cx - 17;
  oval(sun, 29, 14, 14, 0xffc87b);
  oval(sun, 29, 11, 11, 0xffed9e);
  for (let x = 3; x < w; x += 29) {
    const y = 5 + x * 11 % 22;
    box(x, y, 13, 1, 0xffac8c);
    box(x + 4, y - 1, 6, 1, 0xffac8c);
  }
  for (let x = 0; x < w; x++) {
    const u = x - cx;
    const h = 34 + round(4 * sin(u / 8) - 4 * cos(u / 5) + 2 * sin(u / 3));
    const near = 40 + round(4 * cos(u / 11) + 2 * sin(u / 4));
    box(x, h, 1, 48 - h, 0x885578);
    box(x, near, 1, 48 - near, 0x403d67);
  }
  for (let x = 0; x < w; x += 4) {
    const h = round(4 + (x * 7 % 9) + 5 * cos((x - cx) / 6));
    for (let i = 0; i < h; i++) {
      const b = Math.floor(i * .17 + i % 4 * .27);
      box(x - b, 47 - h + i, b * 2 + 1, 1, 0x1d3754);
    }
  }
  box(0, 46, w, 34, 0x17acbc);
  box(0, 49, w, 31, 0x087d9b);
  box(0, 56, w, 24, 0x106188);
  box(0, 63, w, 17, 0x104570);
  box(0, 72, w, 8, 0x0c3054);
  for (let j = 0; j < 65; j++) {
    const x = (j * 37 % w) + 3 * cos(time + j), y = 47 + (j * 17 % 32);
    box(x, y, 2 + j % 9, 1, y < 62 ? 0x36cddd : 0x126c91);
  }
  for (let j = 0; j < 8; j++)
    box(sun - 7 + 4 * sin(time + j), 46 + 2 * j, 15 - j, 1, j < 4 ? 0xffd491 : 0x65dedd);
}

function float(cx, cy, time, dip) {
  // Rotate the painted float around its center, independently of the fishing line.
  const a = .23 + .055 * sin(time) - dip * .17;
  const topX = cx + 26 * sin(a), topY = cy - 26 * cos(a);
  for (let i = 0; i <= 120; i++) {
    const u = i / 120;
    const x = topX - 40 * u, y = topY - 2 * u - 26 * u * u;
    box(x - 1, y - 1, 3, 3, ink);
  }
  for (let i = 0; i <= 120; i++) {
    const u = i / 120;
    box(topX - 40 * u, topY - 2 * u - 26 * u * u, 1, 1, foam);
  }
  for (let j = -30; j <= 27; j++) for (let i = -22; i <= 22; i++) {
    const x = round(i * cos(a) + j * sin(a)), y = round(j * cos(a) - i * sin(a));
    const r = x * x + y * y;
    let color;
    if (Math.abs(x) <= 3 && y >= -28 && y < 26) color = ink;
    if (Math.abs(x) <= 1 && y >= -26 && y < 24) color = y < 0 ? lemon : 0xff8853;
    if (r <= 20 ** 2) color = ink;
    if (r <= 17 ** 2) {
      if (y < 0) {
        color = x > 9 ? 0xc22c44 : x < -9 ? 0xff855b : 0xff463a;
        if (y < -12 && x < 5) color = 0xff9762;
        if (x > -13 && x < -6 && y > -12 && y < -7) color = foam;
        if (x > -7 && x < -3 && y === -12) color = foam;
      } else {
        color = y > 12 || x > 10 ? 0x78bcd3 : y > 8 || x > 6 ? 0xb8e8e9 : foam;
      }
    }
    if (color !== undefined && cy + j <= 56) box(cx + i, cy + j, 1, 1, color);
  }
}
function splash(cx, t, dip) {
  const y = 54 + round(sin(t));
  for (const side of [-1, 1]) {
    for (let i = 0; i < 12; i++) {
      const x = cx + side * (12 + i), h = round(10 * (i / 11) ** 2 + 3 * dip);
      box(x, y - h, 1, h + 2, 0x2bd5e4);
      box(x, y - h, 1, 2, foam);
    }
    for (let i = 0; i < 3; i++) {
      const x = cx + side * (24 + 4 * i);
      const v = round(3 * sin(t * 2 + i + side));
      oval(x, y - 16 + v + 4 * i - round(5 * dip), i === 0 ? 2 : 1, i === 0 ? 3 : 1, aqua);
      box(x, y - 17 + v + 4 * i - round(5 * dip), 1, 1, foam);
    }
  }
  oval(cx, y + 5, 29, 5, aqua);
  oval(cx, y + 5, 25, 4, 0x09567d);
  oval(cx, y + 3, 19, 3, 0x129fbd);
  box(cx - 21, y + 1, 36, 2, foam);
  box(cx - 11, y + 3, 31, 1, 0x54efe5);
  box(cx + 2, y + 8, 9, 1, foam);
  box(cx - 14 + 4 * sin(t), y + 13, 18, 2, 0x1cb1bf);
  box(cx + 5 - 3 * sin(t), y + 17, 11, 1, 0x32b5ca);
}
function bite(cx, y) {
  box(cx - 5, y, 11, 15, ink);
  box(cx - 4, y + 15, 9, 8, ink);
  box(cx - 3, y + 2, 7, 10, lemon);
  box(cx - 2, y + 12, 5, 2, lemon);
  box(cx - 2, y + 17, 5, 4, lemon);
  box(cx - 2, y + 2, 2, 6, foam);
}
function scene(cx, t, dip, showBite) {
  lake(cx, t);
  float(cx, 37 + round(2 * sin(t * 2) + dip * 11), t, dip);
  splash(cx, t, dip);
  if (showBite) bite(cx + 23, 5 + round(2 * sin(t * 3)));
  sparkle(cx - 29, 17, 2 + round(cos(t * 2)), foam);
  sparkle(cx + 26, 69, 2, aqua);
  sparkle(cx - 24, 65, 1, foam);
}

start(80, 80);
scene(39, 0, 0, true);
frame = overlay(exportFrame(30, 30), mini);

saveIcon('icon_small.png', 30);

// Draw the wordmark on a five-column grid, with a one-pixel forward slant.
const letters = {
  F: [31, 31, 24, 30, 24, 24, 24],
  H: [27, 27, 27, 31, 27, 27, 27],
  S: [15, 24, 24, 14, 3, 3, 30],
  A: [14, 27, 27, 31, 27, 27, 27],
  G: [15, 24, 16, 23, 19, 27, 15],
  I: [15, 6, 6, 6, 6, 6, 15],
  L: [24, 24, 24, 24, 24, 24, 31],
  N: [25, 25, 29, 21, 23, 19, 19],
  O: [14, 27, 27, 27, 27, 27, 14],
  T: [31, 31, 6, 6, 6, 6, 6],
  ' ': [0, 0, 0, 0, 0, 0, 0],
  U: [27, 27, 27, 27, 27, 27, 14],
};
function word(text, left, top, colors, scale = 4) {
  for (const [radius, shift, paint] of [[3, 3, ink], [2, 0, ink], [0, 2, 0x075073], [0, 0, 0]]) {
    [...text].forEach((letter, n) => {
      letters[letter].forEach((mask, row) => {
        for (let col = 0; col < 5; col++) {
          if (!(mask & (16 >> col))) continue;
          const x = left + (n * 6 + col) * scale + Math.floor((6 - row) / 2);
          box(x - radius, top + row * scale + shift - radius,
            scale + radius * 2, scale + radius * 2, paint || colors[row]);
        }
      });
    });
  }
}
function wordmark() {
  word('AUTO', 16, 7, [foam, foam, 0xffedab, 0xffd671, 0xffc352, 0xffab40, 0xff8e35]);
  word('FISHING', 10, 41, [foam, foam, 0xd4fff6, 0xa2fff5, 0x83f6ef, 0x59e5e8, 0x38c3da]);
}

// Stretch only the straight sections of the trim. Keep the plaque at its own aspect ratio.
function bannerFrame() {
  const out = exportFrame(792, 240);
  const copy = (x, y, u, v) => {
    const i = 4 * (v * 512 + u);
    if (trim.data[i+3]) out.data.writeUInt32BE(trim.data.readUInt32BE(i), 4 * (y * 792 + x));
  };
  for (let y = 0; y < 240; y++) for (let x = 0; x < 792; x++) {
    if (x > 20 && x < 771 && y > 6 && y < 233) continue;
    const u = x < 22 ? x*2 : x >= 770 ? 511-(791-x)*2 : 256;
    const v = y < 120 ? y*2 : 511-(239-y)*2;
    copy(x, y, u, v);
  }
  for (let y = 0; y < 54; y++) for (let x = 0; x < 240; x++)
    copy(341+x, 34+y, 106+Math.floor(x*1.25), 429+Math.floor(y*1.25));
  return out;
}

function cover(t, dip, showBite) {
  start(124, 80);
  scene(61, t, dip, showBite);
  const view = exportFrame(512, 330);
  start(160, 128);
  box(0, 0, 160, 128, 0x0c3054);
  word('AUTO FISHING', 8, 85, [foam, foam, 0xffeda7, lemon, 0xffca42, 0xffab40, 0xff8e35], 2);
  frame = exportFrame(512, 512);
  view.data.copy(frame.data);
  overlay(frame, trim);
}
cover(0, 0, true);
saveIcon('icon_workshop.png', 512);
saveIcon('icon.png', 80);

function animation(file, banner) {
  const gif = GIFEncoder();
  for (let i = 0; i < 56; i++) {
    const t = i * 2 * PI / 56;
    const dip = Math.max(0, 1 - Math.abs(i - 35) / 6) ** 2;
    const showBite = i >= 24 && i <= 39;
    if (banner) {
      start(264, 80);
      scene(223, t, dip, showBite);
      wordmark();
    } else {
      cover(t, dip, showBite);
    }
    const { width, height, data } = banner ? bannerFrame() : exportFrame(240, 240);
    const palette = quantize(data, 160);
    gif.writeFrame(applyPalette(data, palette), width, height, { palette, delay: 80, repeat: 0 });
  }
  gif.finish();
  output('docs/workshop/' + file + '.gif', gif.bytes());
}

animation('auto-fishing', true);
animation('bobber', false);
