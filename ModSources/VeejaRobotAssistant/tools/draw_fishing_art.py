"""Original anglerfish drone sprites. Run with py -3 tools/draw_fishing_art.py (Pillow)."""
from pathlib import Path
import re
from PIL import Image, ImageDraw

root = Path(__file__).resolve().parents[1] / "Content" / "Robots" / "Fishing"
poses = [(int(x), int(y)) for x, y in re.findall(r"new\((\d+),(\d+)\)", (root/"FishingAnimation.cs").read_text())]
assert len(poses) == 36
ink, navy, blue, sea, foam, ice, white, rust, red, peach, gold, light = (
    "#16172f", "#263960", "#176793", "#10abb7", "#42f3dc", "#a5dbe1",
    "#efffff", "#87354a", "#ef5640", "#ffa357", "#ffda63", "#fffac1")

def frame(i, folded=False, icon=False):
    im = Image.new("RGBA", (40,36))
    d = ImageDraw.Draw(im)
    phase = i % 8
    x = 19 + ([0,-1,-2,-1,0,1,1,0][phase] if 8<=i<16 else
              [1,1,2,1,-1,-2,-2,-2,-1,-1,0,0][i-24] if i>=24 else 0)
    y = 17 + ([0,-1,-1,-1,0,1,1,1][phase] if i<8 or 16<=i<24 else
              [0,0,-1,-1,0,1,1,0][phase] if i<16 else [1,2,3,1,0,-1,-2,-2,-1,-1,0,0][i-24])
    def box(a,b,c,e,color):
        d.rectangle((x+a,y+b,x+c,y+e),color)
    def dot(a,b,color): d.point((x+a,y+b),color)
    def poly(points,color,border=ink):
        d.polygon([(x+a,y+b) for a,b in points],color,border)
    def line(points,color,width=1):
        d.line([(x+a,y+b) for a,b in points],color,width)
    # Split rudder and ceramic tail coupling
    sway = [0,1,2,1,0,-1,-2,-1][phase]
    if not (folded or icon):
        poly([(-7,-1),(-12,-5+sway),(-13,-5+sway),(-12,sway),(-13,5+sway),(-10,4+sway),(-7,1)],red)
        line([(-12,-4+sway),(-10,-2+sway)],peach)
        line([(-12,4+sway),(-10,2+sway)],rust)
        box(-10,-2,-6,2,ink);box(-9,-1,-8,1,blue);dot(-9,-1,foam)
    elif folded:
        poly([(-6,-1),(-10,-4),(-9,1),(-10,4),(-6,2)],red)
    # Twin hydrojets
    if not (folded or icon):
        for a in (-4,3):
            box(a-2,4,a+1,7,ink);box(a-1,6,a,6,ice)
            length = [2,3,2,1,3,3,4,2][phase] + (1 if 26<=i<32 else 0)
            box(a-1,7,a,7+length,sea);box(a-1,7,a,7+length//2,foam)
            dot(a,8+length,ice)
    # High dorsal vane and arched luminous lure
    if not icon:
        poly([(-6,-3),(-7,-8),(-4,-8),(1,-4)],red)
        line([(-6,-7),(-4,-7)],peach)
    dx = 0 if folded or icon else sway//2
    ly = -6 if icon else -7 if folded else -9 + (1 if i in (2,3,12,13,25,26) else 0)
    lx = 5 + dx
    if not icon:
        stem=[(0,-4),(0,ly),(2,ly-2),(lx-1,ly-2),(lx,ly-1),(lx,ly)]
        line(stem,ink,3);line(stem,ice)
    box(lx-2,ly-1,lx+2,ly+1,ink);box(lx-1,ly-2,lx+1,ly+2,ink)
    box(lx-1,ly-1,lx+1,ly+1,red if 24<=i<28 else gold)
    dot(lx-1,ly-1,light);dot(lx,ly,white);dot(lx,ly+1,peach)
    # Pressure hull, white belly, panoramic smoked visor
    poly([(-7,-3),(-4,-6),(3,-6),(7,-3),(8,1),(6,4),(3,6),(-4,6),(-8,2),(-8,-1)],navy)
    poly([(-7,-1),(-4,-5),(3,-5),(6,-3),(1,0),(-5,2)],sea,None)
    line([(-5,-4),(-3,-5),(2,-5),(4,-4)],foam)
    line([(-4,-4),(-2,-4)],white)
    poly([(-6,2),(6,2),(3,5),(-3,5)],ice,None)
    box(0,3,5,3,white);box(2,4,4,4,white)
    poly([(-2,-2),(0,-4),(5,-4),(8,-1),(8,1),(6,3),(0,3),(-2,1)],ink)
    box(0,-3,5,-3,navy);box(-1,-2,0,-1,blue);dot(1,-3,ice)
    for a in (2,6):
        if i in (6,19) and not icon: box(a-1,1,a,1,foam)
        else:
            box(a-1,-1,a,1,gold if 24<=i<28 else foam)
            box(a-1,-1,a,-1,white)
    # Brass reel, rotating crank and articulated gripper
    if not (icon or folded):
        u,v=poses[i];u-=x;v-=y
        elbow=(8,2) if i in (9,10,11,29,30,31) else (max(2,u-4),v+2)
        arm=[(-4,3),(0,6),elbow,(u,v)]
        line(arm,ink,4);line(arm,blue,2);line(arm,ice)
        for a,b in (elbow,(u,v)):
            box(a-1,b-1,a+1,b+1,ink);dot(a,b,peach)
        dot(u+1,v-1,ice);dot(u+1,v+1,ice)
    a,b=-4,2
    for radius,color in [(3,ink),(2,peach),(1,rust)]:
        d.ellipse((x+a-radius,y+b-radius,x+a+radius,y+b+radius),color)
    dot(-5,0,light);dot(-4,0,gold);dot(-4,2,white)
    cx,cy=[(2,0),(1,1),(0,2),(-1,1),(-2,0),(-1,-1),(0,-2),(1,-1)][phase if i>=28 or 8<=i<16 else 3]
    line([(a,b),(a+cx,b+cy)],ink);dot(a+cx,b+cy,red)
    return im

def export(im,path):
    im.resize((im.width*2,im.height*2),Image.Resampling.NEAREST).save(root/path)

atlas=Image.new("RGBA",(40,36*len(poses)))
for i in range(len(poses)): atlas.paste(frame(i),(0,i*36))
export(atlas,"FishingSentinelRobot.png")
export(frame(0,folded=True).crop((8,6,30,26)),"FishingSentinelRemote.png")
export(frame(0,icon=True).crop((11,9,28,26)),"FishingMapHead.png")
