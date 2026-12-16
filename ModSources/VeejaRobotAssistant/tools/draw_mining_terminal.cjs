// Original 24 x 40 pixel art. Each pixel spans two game pixels.
// Run with Node 24. No external assets or dependencies.
const { deflateSync, crc32 } = require('node:zlib');
const { writeFileSync } = require('node:fs');
const { join } = require('node:path');
const grid = Array.from({ length: 40 }, () => Array(24).fill(''));
function rect(x, y, w, h, color) {
    for (let j = y; j < y+h; j++) grid[j].fill(color, x, x+w);
}
function round(x, y, w, h, c) {
    rect(x+1,y,w-2,h,c);
    rect(x,y+1,w,h-2,c);
}
const ink='171923', seam='24323b', deep='30474c', steel='476868', jade='69928a',
    mint='a1beb0', ivory='ead9ad', tan='b18e69', rust='92563e', orange='eb8b42',
    amber='ffdf72', glass='082823', glow='86ff91', phosphor='38bc76';
// Rubber feet and rolled enamel housing
for(const x of [3,16]) rect(x,37,5,3,ink);
rect(4,0,16,1,ink);
round(2,1,20,38,ink);
round(1,3,22,17,ink);
round(3,2,18,35,deep);
round(2,3,20,16,steel);
round(3,1,18,17,jade);
rect(4,1,15,1,mint);
rect(3,2,1,14,mint);
rect(4,3,16,2,deep);
for (let x=5;x<=12;x+=2) rect(x,3,1,2,ink);
rect(15,3,4,1,orange); rect(16,3,2,1,amber);
// CRT bezel with a shaft diagram and a blinking-style block prompt
round(3,5,18,14,seam);
round(4,5,16,13,tan);
rect(5,5,14,1,ivory); rect(4,6,1,10,ivory);
round(5,6,14,11,ink);
round(6,7,12,9,glass);
for(let y=8;y<16;y+=2) rect(7,y,10,1,'103f30');
rect(7,8,8,1,phosphor); rect(8,8,3,1,glow);
rect(11,9,1,6,glow); rect(8,10,7,1,phosphor);
rect(9,12,7,1,glow); rect(14,13,1,1,phosphor);
rect(15,14,2,1,glow); rect(7,11,1,1,glow);
// Angled control tray
rect(2,19,20,6,ink);
round(1,20,22,5,ink); rect(2,20,20,3,steel);
rect(3,19,17,1,mint); rect(2,23,20,1,deep);
rect(3,20,11,3,seam);
for(let y=20;y<=22;y++) for(let x=4;x<14;x+=2) rect(x-y%2,y,1,1,y===20?ivory:jade);
rect(15,21,2,2,rust); rect(15,21,2,1,orange);
rect(18,20,3,3,ink); rect(19,20,1,2,amber);
// Lower service hatch, porcelain handle, vents and scuffed plinth
rect(3,25,18,12,steel); rect(3,25,1,11,jade);
rect(5,26,15,10,seam); rect(6,27,13,8,jade);
rect(7,28,11,7,steel); rect(6,27,10,1,mint);
rect(6,28,2,5,deep); rect(6,28,1,4,ivory); rect(7,29,1,3,tan);
rect(11,28,5,1,tan); rect(11,28,3,1,ivory);
for(let y=30;y<=34;y+=2) {
    rect(10,y,7,1,seam); rect(11,y,5,1,ink);
}
rect(3,34,1,2,rust); rect(4,35,1,1,tan);
rect(18,34,1,1,rust); rect(2,37,20,1,ink); rect(4,36,15,1,jade);
rect(4,37,15,1,deep); rect(4,38,4,1,steel); rect(16,38,4,1,steel);

function u32(n) { const b=Buffer.alloc(4); b.writeUInt32BE(n); return b; }
function chunk(type,data) {
    const part=Buffer.concat([Buffer.from(type),data]);
    return Buffer.concat([u32(data.length),part,u32(crc32(part))]);
}
function png(path, scale, tiled=false, outline=false) {
    const w=tiled?54:24*scale, h=tiled?90:40*scale;
    const bytes=Buffer.alloc((w*4+1)*h);
    grid.forEach((row,y)=>row.forEach((pixel,x)=>{
        if (!pixel) return;
        if (outline && grid[y-1]?.[x] && grid[y+1]?.[x] && row[x-1] && row[x+1]) return;
        const color=outline?0xffffffff:parseInt(pixel+'ff',16);
        const i=x*scale+(tiled?2*Math.floor(x/8):0), j=y*scale+(tiled?2*Math.floor(y/8):0);
        for(let v=j;v<j+scale;v++) for(let u=i;u<i+scale;u++)
            bytes.writeUInt32BE(color,v*(w*4+1)+1+4*u);
    }));
    writeFileSync(path,Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
        chunk('IHDR',Buffer.concat([u32(w),u32(h),Buffer.from([8,6,0,0,0])])),
        chunk('IDAT',deflateSync(bytes)),chunk('IEND',Buffer.alloc(0))]));
}
const out=join(__dirname,'..','Content','Robots','Mining');
png(join(out,'MiningComputer.png'),2);
png(join(out,'MiningConsole.png'),2,true);
png(join(out,'MiningConsole_Highlight.png'),2,true,true);
if(process.argv[2]) png(process.argv[2],10);
