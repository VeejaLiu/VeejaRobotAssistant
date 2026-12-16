#!/usr/bin/env python3
"""Draw combat sprites on a logical pixel grid; export nearest-neighbor game PNGs."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Content/Robots/Combat'
INK = '#251d2e'
DARK = '#46314a'
SHADE = '#7c4b59'
STEEL = '#557279'
LIT = '#8db4a5'
PALE = '#c9dcb0'
COPPER = '#a45f45'
GOLD = '#e39954'
SUN = '#ffd375'
LIGHT = '#fff0a4'
RUST = '#743650'
TEAL = '#427b78'
CYAN = '#83e3be'
BLUE = '#6d8de5'

def canvas(w, h):
    im = Image.new('RGBA', (w, h))
    return im, ImageDraw.Draw(im)

def save(im, name):
    im.resize((im.width*2, im.height*2), Image.Resampling.NEAREST).save(OUT / (name + '.png'), optimize=True)

def upgraded_body(frame, tier):
    a,d=canvas(40,36)
    state,f=divmod(frame,4)
    off=2 if state==3 else 0
    heavy=tier==3
    # One logical pixel is two world pixels. Pivot stays at (26,19).
    colors={'#':INK,'d':'#38314d','s':'#575879','m':'#909fc1','w':'#d3e4f3',
            'h':'#fffde7','b':'#35538b','c':'#409fdf','i':'#88f8ff',
            'g':'#e39234','y':'#ffdb68','r':'#ad4834','o':'#ff6438'}
    if state==3:
        colors.update(i='#546587',c='#465373',o='#8b3748')
    def stamp(x,y,*rows):
        for v,row in enumerate(rows,y+off):
            for u,key in enumerate(row,x):
                if key!='.':
                    d.point((u,v),fill=colors[key])
    # All frames face right. Keep the eye above the forward equipment pivot.
    # Rear exhaust angles down in hover and stretches back in flight.
    if state==3:
        stamp(8-f,6-f,'...s','..m.','dds.','.s..')
    else:
        outer,mid=('o','y') if heavy else ('c','i')
        for j,v in enumerate((13,18,23) if heavy else (15,21)):
            length=(3,4,5,4)[(f+j)%4]+(2 if state==1 else (2,1,0,0)[f] if state==2 else 0)
            for k in range(length):
                drop=k//4 if state==1 else (k+1)//2
                core='h' if k<2 else mid
                if k==length-1:
                    stamp(8-k,v+drop,outer)
                else:
                    stamp(8-k,v+drop-1,outer,core,mid)
    if not heavy:
        # Swept dorsal fin, silver fairing and recessed blue side bearing.
        stamp(8,6,'###',
                  '#hw###',
                  '.#whwc###',
                  '..#mwiccb##',
                  '...#mbbbcms#',
                  '....#sbccbbs#')
        for v in (13,19):
            stamp(9,v,'.######','#mwwwwm#','#ibbbbs#','#cscccs#','.######')
        stamp(12,10,'.....#########',
                    '...##mwwwhhhhh##',
                    '..#shwwwwwwwwwmm##',
                    '.#mwwbccbbmmmmwwwm#',
                    '#mwbbsbbbsbbbbbbbbb#',
                    '#mbs######d#########',
                    '#bs#mmwwmm#dbciihh#',
                    '#bs#mbbbbm#dbcciii#',
                    '#bs#wbiibw#dddddd#',
                    '#ms#mbccbm#bmmwwm#',
                    '#wm#smmmm#bbsbbb#',
                    '.#ws#####bmwwmm#',
                    '..#mmmbbbmms###',
                    '...##sssss##',
                    '.....#####')
    else:
        # Stepped tail vanes, triple exhaust and an armored brow.
        stamp(8,5,'####',
                  '#hyy###',
                  '.#ygssm###',
                  '..#rgddssmg###',
                  '...#ygdddgyygg##',
                  '....#rgssdddggr#')
        stamp(7,9,'#######','#yyggss###','.#ggddddsg##','..##rrggggg#')
        for v in (11,16,21):
            stamp(9,v,'.######','#gygggs#','#orddds#','#rggggs#','.######')
        stamp(12,9,'.......########',
                   '.....##gyyyyhhy##',
                   '...##gsmmsddgggyy##',
                   '..#gssdddddssddggyy#',
                   '.#ysddsggggggggggggy#',
                   '#yssdggyyyyyyyyyyyyyg#',
                   '#gs########dr#########',
                   '#rd#gyyyyg#ddrooyyhh#',
                   '#gd#ysssdg#ddrooooyy#',
                   '#yd#ysorgd#dddddddd#',
                   '#gd#gsrrdg#sggggggg#',
                   '#rs#gggggr#dssdddg#',
                   '.#gs######sgggyyg#',
                   '..#yggdddsmmssgg#',
                   '...#rgyyyyyygg##',
                   '....##ddddds##',
                   '......######')
    if state==3:
        stamp(24,16,'dddddd','drrrrd')
    else:
        # A travelling visor glint, a steady flight strip, or a bright pulse that decays.
        hue='y' if heavy else 'i'
        x=26 if heavy else 25
        if state==0:
            stamp(x,16,hue*5)
            stamp(x+(3,2,0,1)[f],16,'hh')
        elif state==1:
            stamp(x,16,hue*2+'hhh')
            stamp(10,13 if heavy else 15,('y' if heavy else 'i')*(1,2,3,2)[f])
        else:
            stamp(x,16,'h'*(5-f)+hue*f)
            stamp(x,17,hue*(5-f))
            stamp(17,18,('hh','hy','yy','or')[f] if heavy else ('hh','hi','ii','ic')[f])
    return a

def front_view(tier, yaw, beat):
    """Draw a frontal pose or one of four quarter turns on the logical grid."""
    im,d=canvas(40,36)
    basic,heavy=tier==1,tier==3
    shadow,plate,edge,shine,lens,glow=[
        (SHADE,COPPER,GOLD,SUN,TEAL,CYAN),
        ('#35538b','#909fc1','#d3e4f3','#fffde7','#35538b','#88f8ff'),
        ('#ad4834','#575879','#e39234','#ffdb68','#ad4834','#ff6438')
    ][tier-1]
    def box(x,y,w,h,c):
        if w>0 and h>0: d.rectangle((x,y,x+w-1,y+h-1),fill=c)
    def panel(x,y,w,h,c):
        box(x+1,y,w-2,h,c)
        box(x,y+1,w,h-2,c)
    # The far fin disappears behind the dome as the near bearing comes into view.
    if not basic:
        for side in (-1,1):
            root=(14 if side<0 else 25)-yaw
            tip=(7 if side<0 else 32)-(yaw*3 if side>0 else 0)
            top=(5 if heavy else 6)+(yaw if side>0 else 0)
            d.polygon([(tip,top),(tip-3*side,top),(root-3*side,13),(root,15)],fill=INK)
            d.line([(tip-side,top+1),(root,13)],fill=edge,width=2)
            d.line([(tip-2*side,top+1),(root-side,12)],fill=shine)
            if heavy:
                d.line([(tip,top+4),(root-side,14)],fill=INK,width=3)
                d.line([(tip,top+4),(root-side,13)],fill=edge)
    # Pivot the exhaust outlets from below the hull to the rear.
    engines=[(19,24)] if basic else [(13,23),(26,23)]
    if heavy: engines.insert(1,(19,25))
    for j,(x,y) in enumerate(engines):
        if not basic and yaw>=2:
            continue
        if not basic:
            x-=round((x-9)*yaw/4)
            y+=round(((11 if heavy else 14)+j*5-y)*yaw/4)
        panel(x-3,y-2,7,5,INK)
        box(x-2,y,5,1,edge)
        for k in range((2 if basic else 4)+(0,2,1,1)[(beat+j)%4]):
            dx=0 if basic else round(k*yaw/4)
            dy=k if basic else k-dx
            width=2 if k<2 else 1 if k<4 else 0
            box(x-dx-width,y+2+dy,width*2+1,1,glow if not basic else GOLD)
            if k<3: box(x-dx,y+2+dy,1,1,LIGHT)
    top=(12,10,9)[tier-1]
    width=(14,18,20)[tier-1]+yaw//2*2
    left=20-width//2+round(yaw*.5)
    bottom=25 if heavy else 24
    for j in range(bottom-top+1):
        cut=(4,2,1,1)[j] if j<4 else max(0,3-(bottom-top-j)*2)
        box(left+cut,top+j,width-2*cut,1,INK)
        if 0<j<bottom-top:
            box(left+cut+1,top+j,width-2*cut-2,1,plate if j<5 else DARK)
    box(left+4,top+1,width-8,1,shine)
    box(left+3,top+2,width-6,2,edge if not heavy else DARK)
    box(left+2,top+4,width-4,1,edge if heavy or basic else shadow)
    # The brow, scanner and chin turn together, with a foreshortened visor.
    eye=20+(1 if basic else 2)*yaw
    eye=min(eye,left+width-4)
    if heavy:
        box(eye-2,top+1,4,4,edge)
        box(eye-1,top+1,2,4,shine)
        box(left+2,top+5,width-4,1,shine)
    elif not basic:
        box(eye-2,top+1,4,3,shadow)
        box(eye-1,top+1,2,3,glow)
    v=17 if basic else 15
    half=6-yaw//2 if basic else 8-yaw
    panel(eye-half,v,2*half,6,INK)
    box(eye-half+1,v+1,2*half-2,4,lens if basic else DARK)
    box(eye-half+1,v+2,2*half-2,2,lens)
    scan=0 if yaw else (-2,0,2,0)[beat]
    span=min(half-1,3 if basic else 4)
    box(eye-span+scan,v+2,span*2,2,glow)
    box(eye-1+scan,v+2,2,1,LIGHT if tier!=2 else '#fffde7')
    box(eye-half+2,v+6,2*half-4,1,edge)
    if not basic:
        box(eye-half+3,v+7,2*half-6,1,plate)
        box(eye-1,v+6,2,2,shine)
    for side in (-1,1):
        size=4 if basic else 6
        w=size+(yaw//2 if basic else yaw) if side<0 else size-yaw*2
        if w<3: continue
        x=left-2+(yaw if basic else 0) if side<0 else left+width+2-w
        y=16 if basic else 15
        panel(x,y,w,8 if basic else 9,INK)
        panel(x+1,y+1,w-2,6 if basic else 7,STEEL if basic else edge if heavy else plate)
        box(x+1,y+2,w-2,1,LIT if basic else shine)
        box(x+1,y+4,w-2,2,DARK)
        if w>=5:
            box(x+2,y+4,w-4,2,glow)
    if basic:
        box(16,24,8,1,COPPER)
        box(17,25,6,1,DARK)
    if yaw and not basic:
        # Near nacelles emerge at the back while the far jets pass behind the shell.
        for j in range(tier):
            x=max(9,left-2-yaw//2)
            y=(22 if heavy else 21)-round((tier-1-j)*5*yaw/4)
            if j and yaw<3: continue
            panel(x-1,y-2,4,5,INK)
            box(x,y-1,2,3,edge)
            box(x,y,1,1,glow)
            for k in range(yaw+1):
                dy=round(k*(5-yaw)/4)
                box(x-2-k,y+dy,1,2 if k<yaw else 1,glow)
                if k<2: box(x-2-k,y+dy,1,1,LIGHT)
    return im

def body(frame, tier=1):
    if frame>=16:
        return front_view(tier,max(0,frame-19),frame%4)
    if tier>1:
        return upgraded_body(frame,tier)
    a,d=canvas(40,36)
    state, f=divmod(frame,4)
    y=2 if state==3 else 0
    def p(coords,c): d.polygon([(x,v+y) for x,v in coords],fill=c)
    def r(box,c): d.rectangle((box[0],box[1]+y,box[2],box[3]+y),fill=c)
    # One character per 2x2 block. Keep the side pivot at (26,19).
    if state == 3:
        r((16-f,9-f,18-f,10-f),DARK)
        r((17-f,9-f,17-f,9-f),SHADE)
        r((19-f,7-f,19-f,7-f),STEEL)
    else:
        tip=28+(0,2,1,0)[f]+(2 if state==1 else (2,1,0,0)[f] if state==2 else 0)
        tail=19-((3,4,3,2)[f] if state==1 else 0)
        p([(17,24),(22,24),(21,27),(tail,tip),(18,27)],COPPER)
        p([(18,25),(21,25),(tail,tip-1)],SUN)
        r((19,25,20,26),LIGHT)
    shell=(
        ".....########.....",
        "....#sscccccs#....",
        "...#cgggggggcs#...",
        "..#cglllllgggc#...",
        ".##cgggggggggc##..",
        "#s#c###########s#.",
        "#m##ttttttttt####.",
        "#m#mtteeeehtt#mm##",
        "#m#stteeeeee#mllm#",
        "#d##stttttt#mlsdm#",
        ".##s########mmsdm#",
        "...#cgggggcs#mmm#.",
        "....##dddddd####..",
        "......######......",
    )
    colors={'#':INK,'s':SHADE,'c':COPPER,'g':GOLD,'l':SUN,'m':STEEL,
            'd':DARK,'t':TEAL,'e':(CYAN,SUN,PALE,RUST)[state],
            'h':LIGHT if state!=3 else SHADE}
    for v,row in enumerate(shell,12):
        for x,key in enumerate(row,11):
            if key!='.':
                r((x,v,x,v),colors[key])
    if state==0:
        r((17,19,21,19),CYAN)
        x=(21,19,17,18)[f]
        r((x,19,x,19),LIGHT)
    elif state==2:
        r((17,19,22-f,19),LIGHT)
        if f<2:
            r((13-f,11-f,14-f,11-f),SUN)
            r((12-f,10-f,12-f,10-f),LIGHT)
    return a

# Seven-pixel indicator masks and nine-pixel cut stones share the same socket.
# Keep silhouettes distinct even when the inventory UI is scaled down.
CORES = {
    'Fire': (('#591e40','#b72b49','#ff4655','#ff9c83','#fff2d0'),
             ['...3...', '.22322.', '.1...1.', '33.4.33', '.1...1.', '.11211.', '...3...'],
             ['....3....','...343...','..33422..','.3412221.','332222111','.2211110.','..21000..','...101...','....1....']),
    'Supply': (('#833322','#d56114','#ff9a16','#ffda49','#ffffcb'),
               ['.3...3.', '343.343', '232.232', '121.121', '121.121', '.......', '333.333'],
               ['.........','.3444433.','343333322','322222221','333333332','.2222111.','..11100..','...110...','....1....']),
    'Armor': (('#183578','#2256c1','#2c92ff','#6ee4ff','#ebffff'),
              ['3334333','3222221','3222221','1222221','.12221.','..121..','...1...'],
              ['....3....','.3344332.','343322221','332222211','322222211','.3222110.','..32110..','...210...','....1....']),
    'Repair': (('#08534e','#05916a','#1ed78a','#87ffbc','#edffeb'),
               ['..343..','..333..','3333333','3322222','1222221','..221..','..111..'],
               ['..34443..','.3433332.','343222321','332222211','322222211','322222211','122111110','.1111110.','..10000..']),
}


def board(branch, level):
    image, pen = canvas(21,21)
    colors, basic, gem = CORES[branch]
    high = level == 2
    shade, edge, glint = (('#a3522e','#f2a339','#ffed92') if high else
                          ('#394062','#7787a0','#c1deea'))
    def plate(offset, color):
        x,y = 2+offset, 18-offset
        pen.polygon([(x+3,x),(y-3,x),(y,x+3),(y,y-3),(y-3,y),(x+3,y),(x,y-3),(x,x+3)],fill=color)
    for pin in (6,10,14):
        for x in (0,18):
            pen.rectangle((x,pin-1,x+2,pin+1),fill=INK)
            pen.line((x,pin,x+2,pin),fill=GOLD)
        for y in (0,18):
            pen.rectangle((pin-1,y,pin+1,y+2),fill=INK)
            pen.line((pin,y,pin,y+2),fill=GOLD)
    plate(0,INK)
    plate(1,shade)
    pen.line([(3,14),(3,6),(6,3),(14,3),(17,6)],fill=glint)
    pen.line([(4,14),(4,6),(6,4),(14,4),(16,6),(16,14),(14,16),(6,16),(4,14)],fill=edge)
    plate(3,'#172039')
    for x in (5,15):
        for y in (5,15):
            pen.point((x,y), fill=glint)
    for z in (5,15):
        for pos in (7,10,13):
            pen.point((pos,z), fill=colors[2] if high else edge)
            pen.point((z,pos), fill=colors[2] if high else edge)
    mask=gem if high else basic
    start=6 if high else 7
    for y,line in enumerate(mask,start):
        for x,t in enumerate(line,start):
            if t != '.':
                pen.point((x,y),fill=colors[int(t)])
    if high:
        # A hot reflection on the upper-left bezel, with a colored rim under the stone.
        pen.line((4,5,8,5),fill=LIGHT)
        pen.line((6,3,6,7),fill=LIGHT)
        pen.point((6,5),fill='white')
        pen.line((9,15,11,15),fill=colors[2])
    else:
        pen.rectangle((9,15,11,15),fill=colors[3])
    return image


def chip_icon(branch, level, key):
    if branch:
        return board(branch, level)
    a,d=canvas(18,18)
    base,upper,glow=DARK,COPPER,SUN
    def r(box,col): d.rectangle(box,fill=col)
    if key.startswith('Upgrade'):
        d.polygon([(3,5),(6,2),(11,2),(14,5),(14,13),(11,16),(6,16),(3,13)],fill=INK)
        d.polygon([(4,6),(7,3),(10,3),(13,6),(13,12),(10,15),(7,15),(4,12)],fill=base)
        r((5,6,12,11),upper)
        for i in range(level): r((6+2*i,7,6+2*i,10),CYAN if level==2 else SUN)
        r((7,4,10,4), glow)
        return a
    d.polygon([(2,5),(5,2),(12,2),(15,5),(15,12),(12,15),(5,15),(2,12)],fill=INK)
    d.polygon([(3,6),(6,3),(11,3),(14,6),(14,11),(11,14),(6,14),(3,11)],fill=base)
    r((6,4,11,4),upper); r((4,6,4,11),upper)
    for pin in (6,9,12):
        r((1,pin,3,pin),INK); r((2,pin,3,pin),GOLD); r((14,pin,16,pin),INK); r((14,pin,15,pin),GOLD)
    r((6,6,11,11),INK); r((7,7,10,10),base)
    return a

def bubble(row):
    a,d=canvas(12,12)
    d.polygon([(2,0),(9,0),(11,2),(11,8),(9,10),(7,10),(5,11),(5,10),(2,10),(0,8),(0,2)],fill=INK)
    d.polygon([(2,1),(9,1),(10,2),(10,7),(9,9),(6,9),(5,10),(5,9),(2,9),(1,8),(1,2)],fill='#ffefc6')
    if row==0:
        d.rectangle((5,3,6,7),fill=RUST); d.line([(4,5),(7,5)],fill=GOLD); d.line([(3,7),(7,3)],fill=COPPER)
    elif row==1:
        d.line([(3,3),(7,7)],fill=RUST,width=2); d.line([(7,3),(3,7)],fill=RUST,width=2)
    elif row==2:
        d.line([(2,7),(4,7),(5,5),(7,5),(8,2)],fill=SHADE,width=2)
    else:
        d.line([(3,7),(7,3),(8,4)],fill=RUST,width=2); d.rectangle((3,6,4,7),fill=GOLD)
    return a

def save_chassis():
    for tier in range(1,4):
        atlas=Image.new('RGBA',(40,36*24))
        for i in range(24):
            atlas.paste(body(i,tier),(0,36*i))
        suffix='' if tier==1 else f'Tier{tier}'
        save(atlas,'CombatSentinel'+suffix)
        icon=body(0,tier)
        save(icon.crop((10,11,30,30) if tier==1 else icon.getbbox()),'CombatFolded'+suffix)

def main():
    save_chassis()
    states=Image.new('RGBA',(12,48))
    for n in range(4): states.paste(bubble(n),(0,12*n))
    save(states,'CombatBubbles')
    a,d=canvas(6,5)
    d.polygon([(0,2),(2,0),(4,0),(5,2),(4,4),(2,4)],fill=TEAL)
    d.rectangle((1,1,4,3),fill=CYAN); d.rectangle((2,2,4,2),fill=LIGHT)
    save(a,'CombatSpark')
    a,d=canvas(8,8)
    d.polygon([(0,1),(5,0),(7,2),(7,4),(4,7),(2,7),(3,5),(4,3),(1,4)],fill=INK)
    d.line([(1,2),(5,1),(6,3),(3,6)],fill=GOLD,width=2)
    save(a,'CombatReturnDisc')
    from combat_components import rows
    for key,en,zh,b,level,*_ in rows:
        save(chip_icon(b,level,key),key)

    if len(sys.argv)>1:
        dest=Path(sys.argv[1]); dest.mkdir(parents=True, exist_ok=True)
        sheet=Image.new('RGB',(860,642),'#202134')
        d=ImageDraw.Draw(sheet); title=ImageFont.truetype('DejaVuSans-Bold.ttf',24); small=ImageFont.truetype('DejaVuSans.ttf',13)
        d.text((28,20),'COMBAT SENTINEL  /  PIXEL ASSET SHEET',font=title,fill=LIGHT)
        for i,name in enumerate(('Hover','Patrol','Attack','Disabled')):
            x=28+i*210
            d.rounded_rectangle((x,65,x+190,237),radius=8,fill='#302b46')
            model=body(i*4).resize((160,144),Image.Resampling.NEAREST)
            sheet.paste(model,(x+15,71),model)
            if i==2:
                gun, gd = canvas(14,9)
                gd.polygon([(1,3),(3,1),(9,1),(10,2),(13,2),(13,5),(7,5),(6,8),(3,8),(3,6),(1,6)],fill=INK)
                gd.polygon([(2,3),(4,2),(9,2),(10,3),(12,3),(12,4),(6,4),(5,7),(4,7),(4,5),(2,5)],fill=STEEL)
                gd.rectangle((5,2,8,2),fill=LIT)
                gd.rectangle((8,3,9,3),fill=SUN)
                gun=gun.resize((56,36),Image.Resampling.NEAREST)
                sheet.paste(gun,(x+116,135),gun)
            d.text((x+12,214),name,font=small,fill='white')
        for i,(key,en,*_) in enumerate(rows):
            x=28+(i%5)*168; y=263+(i//5)*63
            d.rounded_rectangle((x,y,x+154,y+53),radius=6,fill='#302b46')
            im=Image.open(OUT/(key+'.png')).convert('RGBA')
            sheet.paste(im,(x+5,y+7),im)
            name=(en.replace(' Chip','').replace('Sentinel ','').replace('Advanced ',''))
            parts=name.split(' ')
            first=parts.pop(0)
            while parts and d.textlength(first+' '+parts[0],font=small)<=106:
                first+=' '+parts.pop(0)
            tail=' '.join(parts)
            d.text((x+43,y+10),first,font=small,fill='white')
            if tail: d.text((x+43,y+27),tail,font=small,fill='#ccbedb')
        d.text((28,590),'STATUS',font=small,fill=LIGHT)
        for i in range(4):
            im=bubble(i).resize((24,24),Image.Resampling.NEAREST)
            sheet.paste(im,(99+34*i,585),im)
        d.text((340,590),'2× logical pixel grid • animation sheets from source art',font=small,fill='#c9bdd8')
        sheet.save(dest/'Combat-Sentinel-Pixel-Art.png')
        frames=[]
        for i in range(16):
            frame=Image.new('RGB',(232,182),'#29243b')
            art=body(i).resize((160,144),Image.Resampling.NEAREST)
            frame.paste(art,(36,14),art)
            dd=ImageDraw.Draw(frame)
            dd.text((12,157),('Hover','Patrol','Attack','Disabled')[i//4],font=small,fill='white')
            frames.append(frame)
        frames[0].save(dest/'Combat-Sentinel-Animation.gif',save_all=True,append_images=frames[1:],
                       duration=[120,120,120,280]*4,loop=0,disposal=2)
if __name__=='__main__':
    main()
