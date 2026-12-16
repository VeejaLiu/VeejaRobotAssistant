"""Render looping Workshop previews from the mod's own sprite sheets (Pillow 10+)."""
from pathlib import Path
from math import sin, cos, tau
from random import Random
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'docs' / 'workshop'
OUT.mkdir(exist_ok=True)
NEAREST = Image.Resampling.NEAREST
GOLD, MINT = '#ffcf44', '#94ffca'


def star(draw, x, y, r, color):
    if r < 1:
        return
    draw.rectangle((x-r,y-r//4,x+r,y+r//4),color)
    draw.rectangle((x-r//4,y-r,x+r//4,y+r),color)
    draw.point((x,y),'white')


def render(name, frames, delay):
    # A single palette prevents flashing between frames.
    sample = Image.new('RGB', (256, 144*8))
    for i in range(8):
        sample.paste(frames[i*len(frames)//8].resize((256,144), NEAREST), (0,144*i))
    palette = sample.quantize(72 if name == 'robot-assistant' else 160)
    images = [f.quantize(palette=palette, dither=Image.Dither.NONE) for f in frames]
    path = OUT / (name+'.gif')
    images[0].save(path, save_all=True, append_images=images[1:], duration=delay,
                   loop=0, disposal=1, optimize=True)
    with Image.open(path) as check:
        assert check.info['loop'] == 0 and check.n_frames > 10
        print(name, check.size, check.n_frames, path.stat().st_size)


def cover():
    art = Image.open(ROOT/'icon_workshop.png').convert('RGB')
    assert art.size == (512,512)
    # The lettering, plaque and frame stay completely still.
    base = art.copy()
    ink = '#200565'
    ImageDraw.Draw(base).rectangle((58,15,448,332),ink)
    body = art.crop((112,17,397,302))
    mask = Image.new('L',body.size,255)
    ImageDraw.Draw(mask).rectangle((248,0,284,96),0)
    signal = art.crop((360,24,446,113))
    frames = []
    for i in range(48):
        t = tau*i/48
        dy = round(5-7*cos(t*2))
        f = base.copy()
        d = ImageDraw.Draw(f)
        radius = round(83+dy*.8)
        d.ellipse((256-radius,310,256+radius,326),'#0d032e')
        f.paste(body,(112,17+dy),mask)
        # Thruster particles and a short double confirmation flash.
        for j in range(4):
            u = ((i+j*4)%16)/16
            x,y = round(139-69*u),round(254+dy+26*u-7*sin(u*3))
            r = round(8*(1-u))
            d.rectangle((x-r,y-r,x+r,y+r),MINT if j%2 else '#50ddbf')
        if i < 5 or 7 <= i < 12:
            f.paste(signal,(360,24+dy))
        if i in (0,1,7,8,9):
            star(d,232,43+dy,14,'#fffab5')
        for x,y,phase in [(69,127,14),(429,230,34),(114,458,40),(394,457,24)]:
            star(d,x,y,10-2*abs(i-phase),GOLD)
        # Scanner traverses the glass, then the shutter briefly closes.
        if 13 <= i <= 23:
            v = 150+dy+(i-13)*7
            w = round(31*sin((i-12)*3.14159/12)**.5)
            d.rectangle((342-w,v,342+w,v+3),'#edfff6')
        if 30 <= i <= 34:
            h = [15,32,42,32,15][i-30]
            for x in range(303,381):
                q = round(45*(1-((x-342)/40)**2)**.5)
                for sign in (-1,1):
                    d.line((x,186+dy+sign*q,x,186+dy+sign*min(q,45-h)),'#184435')
            if i==32:
                d.rectangle((311,184+dy,373,188+dy),MINT)
        frames.append(f)
    render('robot-assistant', frames, 80)


def backdrop(forest):
    rng = Random(14)
    sky = Image.new('RGB',(320,180),'#171138')
    d = ImageDraw.Draw(sky)
    for y in range(145):
        u=y/145
        d.line((0,y,320,y),(int(21+66*u),int(15+63*u),int(64+57*u)))
    for _ in range(110):
        d.point((rng.randrange(320),rng.randrange(120)),'#aaa4ff')
    d.ellipse((237,34,266,63),'#ffe9ad')
    d.ellipse((232,31,259,58),'#33265d')
    for layer,color in enumerate(['#42396e','#302f5e','#192144']):
        for x in range(-10,340,8):
            base=89+19*layer+int(9*sin(x/26+layer))
            d.rectangle((x,base,x+9,148),color)
            h=rng.randint(12,43)
            for k in range(h):
                w=int((k%13)*.47+k*.13)
                d.line((x-w,base-h+k,x+w,base-h+k), color)
    d.rectangle((0,144,319,179),'#211332')
    for x in range(0,320,4):
        d.rectangle((x,144,x+3,146),rng.choice(['#69bf72','#9ad564']))
        d.rectangle((x,147,x+3,rng.randint(148,153)),'#28755c')
    for _ in range(145):
        x,y=rng.randrange(320),rng.randrange(154,180)
        d.rectangle((x,y,x+2,y+1),'#392143')
    for x in (0,26,279,309):
        for k in range(22):
            px=x+rng.randrange(-18,19)
            py=rng.randrange(121,145)
            d.ellipse((px-8,py-6,px+8,py+6),'#103845')
            d.line((px-4,py-6,px+3,py-6),'#22735c')
    return branded(sky,'WOODLAND' if forest else 'GARDEN')


def branded(sky,kind):
    d=ImageDraw.Draw(sky)
    d.rectangle((0,0,319,23),'#100c2f')
    d.line((0,23,319,23),'#996436')
    d.line((0,178,319,178),GOLD)
    font=ImageFont.load_default(size=14)
    d.text((10,4),kind+' SENTINEL',GOLD,font)
    d.text((310,5),'by Veeja',MINT,ImageFont.load_default(size=12),anchor='rt')
    return sky


def plant(d,x,y,age):
    if age <= 0:
        return
    h=min(22,age*3)
    d.rectangle((x-1,y-h,x+1,y),'#5fc86b')
    for side in (-1,1):
        a=y-h//2+side*2
        d.polygon([(x,a),(x+side*8,a-7),(x+side*5,a),(x,a+2)],'#9fee72')
    if age >= 9:
        for dx,dy in [(0,4),(0,-4),(-4,0),(4,0)]:
            d.rectangle((x+dx-2,y-h+dy-2,x+dx+2,y-h+dy+2),'#fff6c5')
        d.rectangle((x-2,y-h-2,x+2,y-h+2),GOLD)


def scene(forest):
    kind='Woodland' if forest else 'Garden'
    atlas=Image.open(ROOT/'Content'/'Robots'/kind/(kind+'SentinelRobot.png')).convert('RGBA')
    sprites=[atlas.crop((0,y,80,y+72)).resize((120,108),NEAREST) for y in range(0,atlas.height,72)]
    sky=backdrop(forest)
    frames=[]
    for i in range(60):
        f=sky.copy()
        d=ImageDraw.Draw(f)
        for j in range(13):
            x=int(21+j*23+5*sin(tau*i/60+j))
            y=int(86+32*sin(tau*i/60+j*11))
            star(d,x,y,1 if (i+5*j)%23<17 else 2,'#ffe480')
        if forest:
            x=183
            age=1 if i<27 else min(1,max(0,(i-36)/20))
            h=int(81*age)
            if h:
                d.rectangle((x-8,144-h,x+9,143),'#431e2a')
                d.rectangle((x-5,144-h,x+6,143),'#a85530')
                for k in range(0,h-7,9):
                    d.rectangle((x-4,136-k,x-2,142-k),'#e99143')
                for dx,dy,r in [(-15,7,22),(17,5,22),(0,-8,22)]:
                    a=x+round(dx*age)
                    b=144-h+round(dy*age)
                    w=max(1,round(r*age))
                    for dy2,color in [(4,'#0a2432'),(1,'#097054'),(-3,'#41b969')]:
                        d.ellipse((a-w,b-w+dy2,a+w,b+w+dy2),color)
                    d.line((a-w//2,b-w-2,a+w//2,b-w-2),'#a5df62',2)
                    for leaf in range(12):
                        lx=a+int(w*.77*cos(leaf*8))
                        ly=b-3+int(w*.66*sin(leaf*7))
                        d.rectangle((lx,ly,lx+3,ly+1),'#86d761' if leaf%3 else '#229a52')
            if 27<=i<37:
                plant(d,x,143,2)
            for hit in [12,18,24,27]:
                a=i-hit
                if 0<=a<9:
                    for j in range(6):
                        xx=174+a*(j-1)
                        yy=115-a*(j%3+3)+a*a//2
                        d.rectangle((xx,yy,xx+3,yy+2),GOLD if j%2 else '#dc8844')
            idx=14+i-9 if 9<=i<27 else i%6
            caption='Chop mature trees' if i<27 else 'Replant acorns'
            pos=(71,49)
        else:
            for x in (60,182,242):
                d.rectangle((x-10,128,x+10,143),'#9e4634')
                d.rectangle((x-13,125,x+13,130),'#ed8750')
                d.line((x-12,125,x+12,125),'#ffce86',2)
                plant(d,x,124,12 if x!=182 or i<16 else max(0,i-37))
            if 16<=i<26:
                a=i-16
                for j in range(6):
                    star(d,182-4*a+j*2,102-4*a+j*3,3-a//4,GOLD)
            if 33<=i<38:
                d.rectangle((179,116+2*(i-33),183,119+2*(i-33)),GOLD)
            idx=12+i-10 if 10<=i<22 else 24+i-28 if 28<=i<40 else i%6
            caption='Harvest ripe herbs' if i<24 else 'Plant seeds'
            pos=(94,41)
        f.paste(sprites[idx],pos,sprites[idx])
        d.text((160,164),caption,'#fff2bc',ImageFont.load_default(size=14),anchor='mm')
        frames.append(f.resize((640,360),NEAREST))
    render(kind.lower(),frames,100)


def sprite(sheet,index):
    return sheet.crop((0,72*index,80,72*index+72))


def finish(frames,f,caption):
    ImageDraw.Draw(f).text((160,164),caption,'#fff2bc',ImageFont.load_default(size=14),anchor='mm')
    frames.append(f.resize((640,360),NEAREST))


def mining():
    sheet=Image.open(ROOT/'Content/Robots/Mining/MiningTerminal.png').convert('RGBA')
    cave=Image.new('RGB',(320,180),'#191638')
    d=ImageDraw.Draw(cave)
    rng=Random(31)
    for x in range(0,320,4):
        h=rng.randrange(28,66)
        d.rectangle((x,24,x+3,h),'#302958')
        d.rectangle((x,130-rng.randrange(34),x+3,144),'#302958')
    for x in (23,77,159,267):
        for dx,h in [(-9,18),(6,26),(0,39)]:
            a=x+dx
            d.polygon([(a-6,144),(a-5,150-h),(a,144-h),(a+5,150-h),(a+6,144)],'#24638a')
            d.line((a-4,151-h,a,145-h,a,139),'#60d4df',2)
    d.rectangle((0,144,319,179),'#16102a')
    branded(cave,'MINING')
    frames=[]
    # Five repeating columns move past the camera in one loop.
    for i in range(60):
        f=cave.copy()
        d=ImageDraw.Draw(f)
        t=i%12
        face=186-round(max(0,t-7)*16/5)
        for col in range(-12,12):
            x=face+16*col
            for row in range(8):
                if col<int(t>=8) and 2<=row<=6:
                    continue
                y=32+16*row
                r=Random((col+i//12)%5+row*11)
                d.rectangle((x,y,x+15,y+15),'#241932')
                d.rectangle((x+1,y+1,x+14,y+14),r.choice(['#57405a','#483653','#664854']))
                d.line((x+2,y+1,x+12,y+1),'#957075')
                for _ in range(4):
                    u,v=x+r.randrange(2,12),y+r.randrange(3,12)
                    ore=row in (4,5) or row==3 and r.random()<.4
                    d.rectangle((u,v,u+3,v+2),'#c76529' if ore else '#382741')
                    if ore:
                        d.line((u,v,u+2,v),'#ffe883')
        for x in range(face-240,face,80):
            d.rectangle((x,77,x+3,95),'#925446')
            star(d,x+1,77,3+i%2,GOLD)
        s=sprite(sheet,24+t if t<8 else 8+i%8)
        f.paste(s,(114,90),s)
        if t<8:
            star(d,186,117,2+t%4,'#ffec91')
            for j in range(9):
                a=(t+j*3)%8
                x,y=185-a*(j%3+1),117-a*(j%6)+a*a//2
                d.rectangle((x,y,x+2,y+2),GOLD if j%2 else '#df8561')
        for j in range(3):
            a=(t-j-7)%12
            if a<7:
                x,y=186-7*a,97+j*13-3*a+a*a//2
                d.rectangle((x,y,x+6,y+5),'#9f4c29')
                d.rectangle((x+1,y,x+5,y+3),GOLD)
                d.line((x+1,y,x+3,y),'white')
        finish(frames,f,'Dig tunnels and collect ore')
    render('mining',frames,100)


def combat():
    sheet=Image.open(ROOT/'Content/Robots/Combat/CombatSentinel.png').convert('RGBA')
    night=branded(backdrop(False),'COMBAT')
    frames=[]
    for i in range(60):
        f=night.copy()
        d=ImageDraw.Draw(f)
        t=i%30
        x,y=round(92+12*sin(tau*i/60)),round(83+7*sin(tau*i/30))
        u=330-5*min(t,20)
        v=round(105+13*sin(tau*t/20)) if i<30 else round(81+12*cos(tau*t/20))
        if t<=20:
            # A little winged night wisp.
            for direction in (-1,1):
                wing=u+direction*23
                d.polygon([(u,v),(wing,v-12+5*(t%3)),(wing-direction*5,v+6),(u,v+10)],'#bb77ea')
            d.ellipse((u-12,v-12,u+12,v+12),'#25163c','#ee94ff',2)
            d.ellipse((u-7,v-7,u+6,v+6),'#ec5789')
            d.rectangle((u-4,v-4,u,v+2),'#fff0a7')
        if 16<=t<=20:
            star(d,x+17,y,t-14,'#8cfaff')
        if 19<=t<=20:
            d.line((x+15,y,u,v),'#278bfe',6)
            d.line((x+15,y,u,v),'#acffff',3)
            d.line((x+15,y,u,v),'white')
        if t>=20:
            a=t-20
            star(d,u,v,11-2*a,'#e1ffff')
            for j in range(12):
                angle=j*tau/12
                radius=6+a*(2+j%3)
                star(d,u+round(radius*cos(angle)),v+round(radius*sin(angle)),3-a//3,MINT if j%2 else GOLD)
        s=sprite(sheet,i%4)
        f.paste(s,(x-40,y-36),s)
        finish(frames,f,'Automatic laser fallback')
    render('combat',frames,100)


if __name__=='__main__':
    cover()
    scene(False)
    scene(True)
    mining()
    combat()
