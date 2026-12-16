// Original robot portraits for the map. Run with Node 24 to rebuild the atlas.
const { deflateSync, crc32 } = require('node:zlib');
const { writeFileSync } = require('node:fs');
const { join } = require('node:path');

// Each portrait is at most 13 x 13 logical pixels. A light rim and an ink
// silhouette keep the faces readable against explored and unexplored tiles.
const worker = [
    '     m',
    '     p',
    '   mHHHHm',
    '  mHHHmmmmd',
    ' mHmmmmmkkkd',
    ' HmkkkkkSSGk',
    ' mmkPPPksGGgk',
    'dmMkpppkGGGgk',
    'dmmkppbkgggk',
    ' dmkbbbkakkd',
    '  dmmmmmad',
    '    dddd',
];
const heads = [
    [worker, 'f9b75b cd6837 7e3f32 99e475 45a66a 21634e 95fa75 39ae75'],
    [worker, 'e2ded2 918989 534d58 f6bc6b c1753e 814226 ffc449 ea732b'],
    [[
        '    HHHHkkk',
        '  HHHHmmkSSk',
        ' mHHmmmmkSGk',
        'mHHHHHHHHHHHm',
        ' ddddddddddd',
        ' pmkkkkkkkkb',
        ' PmkPPPkSSGk',
        ' pmkpppkGGGk',
        ' bmkppbkGGgk',
        ' bmkbbbkggk',
        '  bmpppbbd',
        '   bbbbb',
    ], 'ffe578 f19827 a4502e b0c6cc 537688 28344b 61f4f0 149bbd'],
    [[
        '    mmmmm',
        '  mHHHHHHmm',
        ' mHHHmmmmmmd',
        ' PmmmmmmmmdP',
        'pPkkkkkkkkkPp',
        'bpkSSGGGGGkpb',
        'bpkGGGGGGgkpb',
        ' pkkgggggkkp',
        '  bPPpppppb',
        '   bbbbbbb',
        '     mHm',
        '      m',
    ], 'ffdb90 f59a49 b66439 b8bacc 666184 38334e 6bffda 20baa9'],
];
const size=17, scale=2, w=size*heads.length*scale, h=size*scale;
const bytes=Buffer.alloc((w*4+1)*h);
heads.forEach(([rows,colors], index) => {
    const palette = Object.fromEntries([... 'HmdPpbGg'].map((k,i)=>[k,colors.split(' ')[i]]));
    Object.assign(palette,{k:'201d2b', S:'eeffff', s:'e4fff9', a:'ad6636', M:'b16d43'});
    const pixels = new Map();
    const set = (x,y,c) => pixels.set(x+size*y,c);
    const left=Math.floor((size-Math.max(...rows.map(r=>r.length)))/2);
    const top=Math.floor((size-rows.length)/2);
    rows.forEach((r,y)=>[...r].forEach((c,x)=>{
        if(c===' ') return;
        if(!palette[c]) throw Error(c);
        set(left+x, top+y, palette[c]);
    }));
    for(const rim of ['fffcf2','100f19']){
        for(const key of [...pixels.keys()]){
            for(const d of [-1,1,-size,size]){
                if(!pixels.has(key+d)) pixels.set(key+d,rim);
            }
        }
    }
    for(const [key,color] of pixels){
        const x=index*size+key%size, y=Math.floor(key/size);
        for(let j=0;j<scale;j++) for(let i=0;i<scale;i++)
            bytes.writeUInt32BE(parseInt(color+'ff',16),(scale*y+j)*(w*4+1)+1+(scale*x+i)*4);
    }
});
function u32(n) { const b=Buffer.alloc(4); b.writeUInt32BE(n); return b; }
function chunk(type,data) {
    const part=Buffer.concat([Buffer.from(type),data]);
    return Buffer.concat([u32(data.length),part,u32(crc32(part))]);
}
writeFileSync(join(__dirname,'..','Content','Robots','Shared','RobotMapHeads.png'),Buffer.concat([
    Buffer.from('89504e470d0a1a0a','hex'),
    chunk('IHDR',Buffer.concat([u32(w),u32(h),Buffer.from([8,6,0,0,0])])),
    chunk('IDAT',deflateSync(bytes)),chunk('IEND',Buffer.alloc(0))]));
