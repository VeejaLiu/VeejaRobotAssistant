// Sprite grid: one logical pixel occupies 2x2 game pixels.
import { PNG } from 'pngjs';
import { writeFileSync } from 'node:fs';

const size = 32;
const pixels = Array.from({ length: size }, () => Array(size).fill(0));
const ink = 0x211138, dark = 0x4b217a, plum = 0x7538c9, violet = 0xa452fd;
const pink = 0xe6a2ff, light = 0xffedff, blue = 0x86fbff, gold = 0xffcf5b;
function dot(x, y, c) {
  if (x >= 0 && x < size && y >= 0 && y < size) pixels[y][x] = c;
}
function stroke(x, y, endX, endY, color, width = 0) {
  const n = Math.max(Math.abs(endX - x), Math.abs(endY - y), 1);
  for (let i = 0; i <= n; ++i) {
    const a = Math.round(x + (endX - x) * i / n);
    const b = Math.round(y + (endY - y) * i / n);
    for (let dx = -width; dx <= width; ++dx)
      for (let dy = -width; dy <= width; ++dy)
        if (dx * dx + dy * dy <= width * width + 1) dot(a + dx, b + dy, color);
  }
}
function path(p, color, width = 0) {
  for (let i = 1; i < p.length; i++) stroke(...p[i-1], ...p[i], color, width);
}
function sparkle(x, y, c, s) {
  stroke(x-s,y,x+s,y,c);
  stroke(x,y-s-1,x,y+s+1,c);
  dot(x,y,light);
}

// Crystal-tipped handle.
stroke(3,28,16,15,ink,2);
stroke(3,28,16,15,plum,1);
stroke(3,27,15,15,pink);
stroke(4,29,15,18,dark);
for (const i of [5,9,12]) {
  stroke(i-1,30-i,i+1,32-i,0x813f47,1);
  stroke(i-1,30-i,i+1,32-i,gold);
  dot(i-1,30-i,light);
}
dot(2,28,blue);
dot(3,29,violet);

// Curved silk net with an amethyst diamond mesh behind the lip.
const outline = [[14,6],[18,5],[23,6],[27,10],[29,15],[29,19],[27,22],[23,22],[19,20],[14,16],[12,11],[14,6]];
path(outline,ink,1);
for (let y=5; y<=22; ++y) {
  const cuts=[];
  for (let i=1;i<outline.length;++i) {
    const [a,b]=outline[i-1], [u,v]=outline[i];
    if ((b>y)!=(v>y)) cuts.push(Math.round(a+(u-a)*(y-b)/(v-b)));
  }
  if (cuts.length!==2) continue;
  for (let x=Math.min(...cuts); x<=Math.max(...cuts); ++x) {
    let color = y>17 ? dark : plum;
    if ((x+y)%5===0 || (x-y)%5===0) color = y>17 ? violet : pink;
    dot(x,y,color);
  }
}
path(outline,violet);
path([[26,10],[28,14],[28,18]],pink);
path([[21,20],[24,21],[27,21]],plum);

// Tilted ellipse with a bright inner bevel and a deep violet opening.
const hoop=[[10,10],[11,7],[15,3],[18,2],[20,2],[23,5],[23,8],[21,12],[18,15],[14,16],[12,15],[10,12],[10,10]];
path(hoop,ink,2);
for(let x=10;x<=23;++x) for(let y=2;y<=16;++y) {
  const u=(x-16.5)+(y-9), v=(x-16.5)-(y-9);
  if (u*u/51 + v*v/139 < 1) dot(x,y,(x+y<24) ? dark : 0x341852);
}
path(hoop,plum,1);
path(hoop,pink);
path([[10,12],[10,10],[11,7],[15,3],[18,2],[20,2]],light);
path([[14,15],[17,14],[20,11],[22,7]],blue);
stroke(11,15,14,18,ink,1);
stroke(11,15,14,18,gold);
stroke(12,16,13,17,light);
sparkle(17,8,0xc875ff,2);
sparkle(6,9,0xcb82ff,1);
sparkle(27,4,blue,1);
sparkle(20,25,pink,1);
dot(8,13,blue);
dot(25,26,violet);
dot(6,16,pink);

const scale = 2;
const png = new PNG({ width: size * scale, height: size * scale });
for (let y = 0; y < png.height; ++y) for (let x = 0; x < png.width; ++x) {
  const c = pixels[Math.floor(y / scale)][Math.floor(x / scale)];
  if (c) png.data.writeUInt32BE(c * 256 + 255, (y * png.width + x) * 4);
}
writeFileSync(new URL('../AutomaticBugNet.png', import.meta.url), PNG.sync.write(png));
