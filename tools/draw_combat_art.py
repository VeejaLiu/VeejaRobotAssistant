#!/usr/bin/env python3
"""Draw combat sprites on a logical pixel grid; export nearest-neighbor game PNGs."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Content/Combat'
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

def body(frame, tier=0):
    a,d=canvas(40,36)
    state, f=divmod(frame,4)
    y=0 if state == 3 else (0,-1,-1,0)[f]
    y+=2 if state==3 else 0
    def p(coords,c): d.polygon([(x,v+y) for x,v in coords],fill=c)
    def r(box,c): d.rectangle((box[0],box[1]+y,box[2],box[3]+y),fill=c)
    # Exposed suspension and a hard-edged underside exhaust.
    if state != 3:
        n=(2,4,3,2)[f] + (2 if state==1 else 0)
        p([(15,25),(23,25),(23,28),(21,30),(20,27+n),(17,30),(16,28)],COPPER)
        p([(17,26),(21,26),(20,29+n//2),(18,29+n//2)],SUN)
        r((18,26,20,27),LIGHT)
    else:
        n=(0,1,2,3)[f]
        p([(12-n,9-n//2),(13-n,7-n//2),(16-n,7-n//2),(18-n,9-n//2),(17-n,11-n//2),(13-n,11-n//2)], DARK)
        r((14-n,8-n//2,15-n,9-n//2), SHADE)
        r((9-n,4-n//2,10-n,5-n//2), STEEL)
    p([(13,7),(24,7),(25,9),(28,10),(28,12),(31,13),(31,20),(28,21),(28,24),(24,24),(23,27),(15,27),(13,25),(10,24),(10,21),(8,20),(8,13),(10,11),(10,9),(13,9)], INK)
    p([(13,9),(23,9),(25,11),(27,11),(27,13),(29,14),(29,18),(26,21),(26,23),(22,23),(21,25),(16,25),(15,23),(12,23),(12,19),(10,19),(10,14),(12,12),(12,10)], SHADE)
    p([(13,10),(23,10),(25,12),(25,14),(24,17),(22,17),(21,20),(15,21),(13,18),(11,18),(11,14)],COPPER)
    p([(14,10),(22,10),(24,12),(23,14),(14,14),(12,16),(12,14)],GOLD)
    r((15,10,20,10),SUN)
    r((13,11,14,12),SUN)
    p([(11,15),(15,14),(21,14),(24,15),(26,17),(25,21),(22,22),(15,22),(12,20)],INK)
    p([(12,16),(21,16),(23,17),(22,20),(15,21),(13,19)],TEAL)
    eye=[CYAN,SUN,PALE,RUST][state]
    r((17,17,22,18),eye)
    r((19,17,21,17), LIGHT if state<3 else SHADE)
    r((14,18,15,19),STEEL)
    # Armor plate and a single mechanical pivot (weapon texture drawn separately).
    r((9,13,11,21),INK); r((10,14,11,19),STEEL)
    p([(24,16),(28,15),(30,16),(30,19),(27,21),(24,21),(23,19)],INK)
    p([(25,17),(29,17),(29,19),(26,20),(24,19),(24,18)],STEEL)
    r((26,17,28,17),LIT)
    r((15,24,21,25),DARK)
    if state==2:
        p([(12,7),(9,6),(10,5),(14,7)],SUN)
    if tier:
        r((13,15,13,15), [GOLD,CYAN,LIGHT][tier-1])
        if tier>1: r((14,15,14,15),CYAN)
        if tier>2: r((15,15,15,15),LIGHT)
    return a

def chip_icon(branch, level, key):
    a,d=canvas(18,18)
    base,upper,glow={'Fire':(RUST,COPPER,SUN),'Power':(TEAL,STEEL,CYAN),'Supply':('#4f5382',BLUE,'#c2cdff'),
        'Armor':('#625333','#9d7b4e',PALE),'Function':('#604276','#9765a0','#e5b6f0'),'':(DARK,COPPER,SUN)}[branch]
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
    if key in ('BlankBoard','LogicCircuit','NanoMatrix'):
        r((6,6,11,11),INK if level==1 else upper); r((7,7,10,10),base if level==1 else glow)
        if level==3: r((8,8,9,9),LIGHT)
    elif key=='CombatBattery':
        r((6,5,11,12),INK); r((7,6,10,11),TEAL); r((8,7,9,10),CYAN); r((8,4,9,5),SUN)
    elif branch=='Armor':
        d.polygon([(5,6),(12,6),(12,9),(9,12),(8,12),(5,9)],fill=glow)
        d.line([(7,8),(8,9),(10,7)],fill=INK)
    elif branch=='Power' or key=='Solar':
        d.polygon([(9,5),(6,9),(8,9),(8,12),(11,8),(9,8)],fill=glow)
    elif branch=='Fire':
        d.line([(9,5),(9,12)],fill=glow); d.line([(5,8),(12,8)],fill=glow); r((8,7,10,9),INK); r((9,8,9,8),LIGHT)
    elif branch=='Supply':
        for x in (6,9,12): r((x,8,x,11),glow); r((x,7,x,7),GOLD)
    elif key=='Sonar':
        d.line([(5,11),(5,8),(8,5),(12,5)],fill=glow); d.line([(7,11),(7,9),(9,7),(12,7)],fill=glow); r((9,10,10,11),glow)
    elif key=='MeleeModule':
        d.line([(6,12),(11,7),(11,6)],fill=LIGHT,width=2); d.line([(5,8),(8,11)],fill=glow)
    else:
        r((8,5,9,12),glow); r((5,8,12,9),glow); r((8,8,9,9),LIGHT)
    if branch and branch!='Function':
        for i in range(level): r((6+i*2,13,6+i*2,13),LIGHT)
    return a

def charger():
    a,d=canvas(16,16)
    d.polygon([(2,13),(2,10),(4,10),(4,7),(6,5),(9,5),(11,7),(11,10),(13,10),(13,13),(15,13),(15,15),(0,15),(0,13)],fill=INK)
    d.polygon([(3,13),(3,11),(5,11),(5,8),(7,6),(8,6),(10,8),(10,11),(12,11),(12,13),(14,13),(14,14),(1,14),(1,13)],fill=TEAL)
    d.rectangle((6,9,9,11),fill=CYAN); d.rectangle((6,12,9,13),fill=GOLD)
    d.rectangle((7,1,8,2),fill=CYAN); d.rectangle((7,4,8,4),fill=CYAN)
    return a

def bubble(row):
    a,d=canvas(12,12)
    d.polygon([(2,0),(9,0),(11,2),(11,8),(9,10),(7,10),(5,11),(5,10),(2,10),(0,8),(0,2)],fill=INK)
    d.polygon([(2,1),(9,1),(10,2),(10,7),(9,9),(6,9),(5,10),(5,9),(2,9),(1,8),(1,2)],fill='#ffefc6')
    if row==0:
        d.rectangle((5,3,6,7),fill=RUST); d.line([(4,5),(7,5)],fill=GOLD); d.line([(3,7),(7,3)],fill=COPPER)
    elif row==1:
        d.rectangle((3,3,8,7),outline=DARK); d.rectangle((9,4,9,6),fill=DARK); d.rectangle((4,4,5,6),fill=COPPER)
    elif row==2:
        d.line([(3,3),(7,7)],fill=RUST,width=2); d.line([(7,3),(3,7)],fill=RUST,width=2)
    elif row==3:
        d.line([(2,7),(4,7),(5,5),(7,5),(8,2)],fill=SHADE,width=2)
    else:
        d.line([(3,7),(7,3),(8,4)],fill=RUST,width=2); d.rectangle((3,6,4,7),fill=GOLD)
    return a

def main():
    atlas=Image.new('RGBA',(40,36*16))
    for i in range(16): atlas.paste(body(i),(0,36*i))
    save(atlas,'CombatSentinel')
    for i in range(1,4):
        im=body(0,i)
        save(im.crop((7,6,33,32)), 'CombatFolded' if i==1 else f'CombatFoldedTier{i}')
    states=Image.new('RGBA',(12,60))
    for n in range(5): states.paste(bubble(n),(0,12*n))
    save(states,'CombatBubbles')
    a,d=canvas(18,7)
    d.rectangle((0,0,17,3),fill=INK)
    d.rectangle((1,1,16,2),fill=DARK)
    d.rectangle((1,5,16,6),fill=TEAL)
    d.rectangle((1,5,16,5),fill=CYAN)
    save(a,'CombatMeters')
    a,d=canvas(6,5)
    d.polygon([(0,2),(2,0),(4,0),(5,2),(4,4),(2,4)],fill=TEAL)
    d.rectangle((1,1,4,3),fill=CYAN); d.rectangle((2,2,4,2),fill=LIGHT)
    save(a,'CombatSpark')
    a,d=canvas(8,8)
    d.polygon([(0,1),(5,0),(7,2),(7,4),(4,7),(2,7),(3,5),(4,3),(1,4)],fill=INK)
    d.line([(1,2),(5,1),(6,3),(3,6)],fill=GOLD,width=2)
    save(a,'CombatReturnDisc')
    save(charger(),'CombatCharger')
    base=charger().resize((32,32),Image.Resampling.NEAREST)
    a=Image.new('RGBA',(36,36))
    for y in range(2):
        for x in range(2): a.paste(base.crop((16*x,16*y,16*x+16,16*y+16)),(18*x,18*y))
    a.save(OUT/'CombatChargerTile.png',optimize=True)

    from combat_components import rows
    for key,en,zh,b,level,*_ in rows:
        if key!='CombatCharger': save(chip_icon(b,level,key),key)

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
        for i in range(5):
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
