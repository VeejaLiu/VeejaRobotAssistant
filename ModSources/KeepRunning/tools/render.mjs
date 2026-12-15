// Render the in-game icons and both animated Workshop illustrations.
import { readFileSync, writeFileSync } from 'node:fs';
import { PNG } from 'pngjs';
import gifenc from 'gifenc';
const { GIFEncoder, quantize, applyPalette } = gifenc;
const path = name => new URL(name, import.meta.url);
const save = (name, pic) => writeFileSync(path('../' + name), PNG.sync.write(pic));
const ink = 0x100623, white = 0xfffce4, gold = 0xffcf35, mint = 0x83ffcd;
const tau = 2 * Math.PI, round = Math.round;
let pic, unit;
const trim = PNG.sync.read(readFileSync(new URL('../../../branding/gold-frame.png', import.meta.url)));
const mini = PNG.sync.read(readFileSync(new URL('../../../branding/mini-frame.png', import.meta.url)));

function overlay(image, layer) {
  for (let i = 0; i < layer.data.length; i += 4) {
    if (layer.data[i+3]) image.data.writeUInt32BE(layer.data.readUInt32BE(i), i);
  }
  return image;
}
function canvas(w, h, scale = 1) {
  pic = new PNG({width:w, height:h});
  unit = scale;
}
function rect(x, y, w, h, color) {
  const a = Math.max(0, round(x*unit)), b = Math.min(pic.width, round((x+w)*unit));
  for (let j=Math.max(0,round(y*unit)); j<Math.min(pic.height,round((y+h)*unit)); j++)
    for (let i=a; i<b; i++) pic.data.writeUInt32BE(color*256+255, (j*pic.width+i)*4);
}
function disc(x, y, r, color) {
  for (let j=-r; j<=r; j++) {
    const half = Math.floor(Math.sqrt((r+0.35)**2-j*j));
    rect(x-half,y+j,half*2+1,1,color);
  }
}
function star(x, y, r, color) {
  if (r<1) return;
  rect(x-r,y,2*r+1,1,color);
  rect(x,y-r,1,2*r+1,color);
  rect(x,y,1,1,white);
}
function hand(x,y,len,angle,width,color) {
  for(let n=0; n<=len; n+=0.5)
    disc(x+round(n*Math.sin(angle)),y-round(n*Math.cos(angle)),width,color);
}
function watch(t, small=false) {
  const x=49, y=35;
  if (!small) {
    for (const [u,v,w,phase] of [[14,24,17,0],[13,34,15,1],[16,44,14,2]]) {
      const dx = round(3*Math.cos(t*3+phase));
      rect(u+dx,v,w,3,0x2bc8ae);
      rect(u+dx,v,w,2,mint);
      rect(u+dx-5,v,3,3,mint);
    }
    for (const [u,v,p] of [[23,12,0],[16,53,2],[72,10,4],[84,31,3]])
      star(u,v,round(1.8+1.7*Math.cos(t*2+p)),gold);
  }
  // Winding crown, then concentric gold, copper and enamel rings.
  rect(45,7,9,8,ink); rect(47,8,5,5,0xd87922);
  rect(42,3,15,8,ink); rect(44,5,11,4,gold);
  rect(44,5,10,1,white); rect(44,8,11,1,0xd56513);
  for (const [dy,r,c] of [[1,25,ink],[0,23,0xa4411d],[-1,22,0xed8317],[-2,21,gold],
                           [-1,19,ink],[-1,17,0x125671],[0,16,0x19315a]]) disc(x,y+dy,r,c);
  for (let a=-1.2;a<-.12;a+=.02)
    disc(x+round(20*Math.sin(a)),y-2-round(20*Math.cos(a)),1,white);
  for (let n=0;n<12;n++) {
    const a=n*tau/12;
    disc(x+round(14*Math.sin(a)),y-1-round(14*Math.cos(a)),n%3===0?1:0,n%3===0?gold:0x6fd3d7);
  }
  hand(x,y-1,8,-.98+t/12,1,white);
  hand(x,y-1,11,.77+t,1,mint);
  disc(x,y-1,3,ink); disc(x,y-1,2,gold); disc(x-1,y-2,0,white);
  // Bright play badge remains legible without lettering at 30 px.
  disc(68,48,14,ink); disc(68,48,12,0x068364);
  disc(68,47,11,0x29e59e); disc(68,46,10,0x67ffc1);
  for (let j=-7;j<=7;j++) rect(64,47+j,12-Math.floor(1.5*Math.abs(j)),1,0x082b3a);
}
const glyph = {
  K:['110011','110110','111100','111000','111100','110110','110011'],
  e:['00000','00000','01110','11011','11111','11000','01111'],
  p:['00000','00000','11110','11011','11011','11011','11110','11000','11000'],
  R:['111110','110011','110011','111110','111100','110110','110011'],
  u:['00000','00000','11011','11011','11011','11011','01111'],
  n:['00000','00000','11110','11011','11011','11011','11011'],
  i:['11','00','11','11','11','11','11'],
  g:['00000','00000','01111','11011','11011','11011','01111','00011','11110'],
  ' ':['000']
};
function title() {
  const word='Keep Running', colors=[white,white,white,0xfff2ad,0xffde59,0xffc82a,0xffae0a,0xff9706,0xe97806];
  const width = [...word].reduce((sum,k)=>sum+glyph[k][0].length+1,-1);
  const step=455/width;
  for (const [pad,dy,c] of [[7,7,ink],[6,0,ink],[0,4,0xa04200],[0,0,null]]) {
    let left=28;
    for (const k of word) {
      glyph[k].forEach((line,row)=>[...line].forEach((v,col)=>{
        if (v==='1') rect(left+col*step-pad,336+dy+row*8-pad,step+pad*2,8+pad*2,c??colors[row]);
      }));
      left+=(glyph[k][0].length+1)*step;
    }
  }
}
// A layered twilight sky behind the timer. Keep the lower band dark for lettering.
function twilight(t) {
  for (let i=0;i<16;i++) rect(0,5*i,103,5,mix(0x081832,0x3189a0,i/15));
  for (const [x,y,p] of [[8,10,0],[40,6,2],[87,13,1],[95,39,3],[8,49,4],[79,5,0]])
    star(x,y,round(1.5+Math.sin(t*2+p)),0xb2f9ff);
  for (let k=0;k<32;k++) rect((k*47+4)%102,(k*13+8)%48,1,1,0x659ab8);
  for (let x=0;x<103;x++) {
    const back=round(55+6*Math.sin(x/5)+3*Math.sin(x/2));
    const near=round(61+4*Math.sin(x/6)+2*Math.cos(x/3));
    rect(x,back,1,103-back,0x1a546c);
    rect(x,near,1,103-near,0x103452);
  }
  for (const [x,h] of [[0,29],[6,21],[13,15],[18,12],[29,9],[85,15],[92,20],[99,27]]) {
    for (let j=0;j<h;j++) {
      const w=Math.floor(j/5+(j%6)/2);
      rect(x-w,70-h+j,2*w+1,1,0x091d37);
    }
  }
  for (let x=0;x<103;x++) {
    const h=round(64+4*Math.sin(Math.PI*x/102)+Math.sin(x/5));
    rect(x,h,1,103-h,0x091d37);
  }
}
function logo(i) {
  canvas(512,512,5);
  const t=i*tau/48;
  twilight(t);
  watch(t);
  unit=1;
  title();
  return overlay(pic, trim);
}
function scaled(img, w, h, left=0, top=0, size=img.width) {
  const out = new PNG({width:w,height:h});
  for (let j=0;j<h;j++) for (let i=0;i<w;i++) {
    const x=left+Math.floor((i+.5)*size/w), y=top+Math.floor((j+.5)*size/h);
    out.data.writeUInt32BE(img.data.readUInt32BE(4*(y*img.width+x)),4*(j*w+i));
  }
  return out;
}
function render(name, count, delay, frame) {
  const gif=GIFEncoder();
  for(let i=0;i<count;i++) {
    const {width,height,data}=frame(i);
    const palette=quantize(data,128,{format:'rgb565'});
    gif.writeFrame(applyPalette(data,palette,'rgb565'),width,height,{palette,delay,repeat:0});
  }
  gif.finish();
  writeFileSync(path('../docs/workshop/'+name+'.gif'),gif.bytes());
}
save('icon_workshop.png',logo(0));
save('icon.png',scaled(pic,80,80));
canvas(512,512,5);
rect(0,0,103,103,0x102e4c);
watch(0,true);
const tiny=scaled(pic,30,30,105,0,340);
save('icon_small.png',overlay(tiny, mini));
render('keep-running',48,80,i=>scaled(logo(i),256,256));

// Side-by-side time lapse. The two clocks diverge when the keys are pressed.
const font = {
  A:'699f99', B:'e9e99e', D:'e9999e', E:'f8e88f', F:'f8e888', G:'78b997',
  I:'e4444e', K:'9aca99', L:'88888f', N:'9ddb99', P:'e99e88', R:'e99ea9',
  T:'e44444', U:'999996', V:'999996', '+':'004e40', ':':'040040',
  '0':'699996','1':'4c444e','2':'e1168f','3':'e1611e','4':'99f111',
  '5':'f8e11e','6':'68e996','7':'f11244','8':'696996','9':'699711',' ':'000000'
};
function label(text, cx, y, c) {
  let x=cx-Math.floor(text.length*5/2);
  for (const ch of text) {
    [...font[ch]].forEach((n,j)=>{
      for (let k=0;k<4;k++) if (parseInt(n,16)&(8>>k)) rect(x+k,y+j,1,1,c);
    });
    x+=5;
  }
}
function mix(a,b,t) {
  let c=0;
  for(const shift of [16,8,0]) c+=round(((a>>shift)&255)*(1-t)+((b>>shift)&255)*t)<<shift;
  return c;
}
function landscape(x,t,accent) {
  const dusk=Math.max(0,1-Math.abs(t-.66)*3);
  const night=Math.max(0, Math.min(1,(t-.62)*3.7));
  const tint=(day,sunset,dark)=>mix(mix(day,sunset,dusk),dark,night);
  const sky=tint(0x4796ed,0xab588d,0x171741);
  const horizon=tint(0xabf7ff,0xffb855,0x4d478e);
  rect(x-2,30,148,106,accent);
  rect(x-1,31,146,104,0x171338);
  for(let i=0;i<12;i++) rect(x,47+i*6,144,6,mix(sky,horizon,i/11));
  if (night>.25) for (let k=0;k<18;k++)
    star(x+3+(k*61)%138,50+(k*17)%32,1,mix(sky,white,night));
  if (t<.82){
    const u=x+round(16+139*t), v=round(76-19*Math.sin(t*5)+20*t);
    disc(u,v,10,0xffcc3a);disc(u,v,8,0xfff9bb);
  } else {
    const v=round(86-(t-.82)*155);
    disc(x+38,v,8,white);disc(x+41,v-3,7,mix(sky,horizon,(v-50)/72));
  }
  for (const [u,v] of [[19,66],[79,58],[111,74]]) {
    const p=x+u+round(10*t), c=tint(0xedfbff,0xffb683,0x504d92);
    rect(p-10,v,22,3,c);rect(p-6,v-3,14,4,c);rect(p,v-5,5,3,c);
  }
  for(let j=0;j<144;j++) {
    const h=round(19+9*Math.cos(j/14)+6*Math.sin(j/8));
    rect(x+j,111-h,1,h,tint(0x518dba,0x9c5172,0x303261));
    const k=round(13+4*Math.sin(j/13)+3*Math.cos(j/5));
    rect(x+j,111-k,1,k,tint(0x266683,0x633d6b,0x222447));
  }
  for(const u of [12,26,119,133]) {
    const y=u%2?74:80+u%7;
    rect(x+u-1,y+7,3,111-y-7,0x502639);
    for(let k=2;k>=0;k--) for(let j=0;j<12;j++){
      const w=round(j*(.5+.1*k));
      rect(x+u-w,y+k*6+j,2*w+1,1,tint(0x147362,0x384863,0x111934));
      rect(x+u-w,y+k*6+j,w,1,tint(0x35ab75,0x79506a,0x272952));
    }
  }
  rect(x,110,144,9,0x47243a);rect(x,109,144,3,tint(0x56ba56,0x96963c,0x244d55));
  rect(x,109,144,1,tint(0xb4fa69,0xffc857,0x57b5a5));
  for(let j=0;j<20;j++) rect(x+2+j*7,113+j%4,3,2,0x723646);
  // Timber cabin with lanterns that light up at dusk.
  const a=x+55;
  rect(a+23,78,5,14,ink);
  for(let k=0;k<3;k++) disc(a+25+round(2*Math.sin(t*20+k)),75-k*6,1+k, mix(sky,white,.5));
  rect(a,87,34,23,ink);
  for(let j=0;j<5;j++) rect(a+2,90+j*4,30,3,tint(0xbf7546,0xae5c3f,0x763645));
  for(let j=0;j<14;j++) {
    const w=3+round(j*1.35);
    rect(a+17-w,76+j,w*2,2,ink);
    if(j>1) rect(a+19-w,76+j,w*2-4,1,j%4===0?0x9c392f:0xe26235);
  }
  rect(a+12,95,10,15,ink);rect(a+14,97,6,13,0x854633);rect(a+18,103,1,2,gold);
  for (const u of [3,24]) {
    rect(a+u,95,7,9,ink);
    rect(a+u+1,96,5,7,t>.51?0xffcc56:0x88dcee);rect(a+u+3,96,1,7,ink);rect(a+u,99,7,1,ink);
  }
  const minutes=480+Math.floor(780*t/10)*10;
  const clock=[Math.floor(minutes/60),minutes%60].map(v=>String(v).padStart(2,'0')).join(':');
  label(clock,x+72,124,accent);
}
function compare(i) {
  canvas(640,288,2);
  rect(0,0,320,144,0x100c29);
  const down=i>=8, c=down?gold:white;
  for(const [x,key] of [[119,'ALT'],[169,'TAB']]) {
    rect(x,8,32,16,0x62528a);
    rect(x,down?10:6,32,14,c);
    label(key,x+16,down?14:10,ink);
  }
  label('+',160,12,white);
  landscape(10,0,gold); landscape(166,Math.min(1,Math.max(0,(i-8)/56)),mint);
  label('DEFAULT',82,36,white);label('KEEP RUNNING',238,36,white);
  if(down) {
    rect(47,124,2,6,gold);rect(51,124,2,6,gold);
    for(let j=-3;j<=3;j++) rect(204,127+j,6-Math.abs(j)*1.5,1,mint);
  }
  return pic;
}
render('alt-tab',76,100,compare);
