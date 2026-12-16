"""Author robot animation sprites on a strict 40x36 logical pixel canvas.

Each frame is exported exactly 2x (nearest neighbor) into the existing atlas.
Run from any directory: python tools/draw_robot_atlases.py
Use --miner to build only the mining robot. Requires Pillow.
"""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
CELL = (40, 36)
NN = Image.Resampling.NEAREST
# One tinted outline; three hard steps per material. Shared eye/exhaust colors.
PALETTES = {
    "Mining": dict(k="#262033", met0="#91492c", met1="#ed902f", met2="#ffdc78",
                   pan0="#263344", pan1="#476377", pan2="#95abac", joint="#ac7042",
                   glow0="#179cbb", glow1="#62eced", shine="#e3ffff"),
    "Garden": dict(k="#2c2328", met0="#763b33", met1="#bd6239", met2="#f0a356",
                   pan0="#235747", pan1="#378865", pan2="#72bd78", joint="#9d542f",
                   glow0="#4dac76", glow1="#9cf28a", shine="#eaffb0"),
    "Woodland": dict(k="#302529", met0="#50484d", met1="#847e7b", met2="#c9c8b9",
                     pan0="#78422d", pan1="#b96936", pan2="#e3a25a", joint="#ad6636",
                     glow0="#d76b2e", glow1="#ffb740", shine="#fff1a1"),
}

# The coarse, hand-posed arm follows discrete poses rather than a rotated bitmap.
# Entries are (elbow x,y, wrist x,y, tool angle category); each is a logical cell.
REST = (22, 19, 25, 20, "reach")
GARDEN_REACH = [
    REST, (22, 19, 25, 20, "open"), (22, 18, 26, 19, "open"),
    (22, 19, 27, 20, "open"), (23, 20, 27, 22, "low"),
    (23, 21, 27, 23, "closed"), (23, 21, 26, 23, "closed"),
    (22, 20, 26, 22, "closed"), (22, 19, 25, 21, "reach"),
    (22, 18, 25, 20, "reach"), (22, 19, 25, 20, "reach"), REST,
]
GARDEN_PLANT = [
    REST, (22, 19, 25, 20, "seed"), (23, 19, 26, 21, "seed"),
    (23, 20, 26, 22, "drop"), (23, 20, 26, 22, "drop"),
    (23, 21, 26, 22, "drop"), (23, 21, 26, 22, "drop"),
    (22, 20, 25, 21, "drop"), (22, 19, 25, 20, "reach"),
    (22, 18, 25, 20, "reach"), REST, REST,
]
CHOP = [
    (21, 17, 23, 15, "raise"), (22, 15, 23, 12, "high"),
    (23, 15, 26, 15, "forward"), (23, 18, 27, 19, "strike"),
    (23, 21, 27, 23, "follow"), (22, 20, 25, 21, "rest"),
]

def make_frame(kind, pose, bob=0, lean=0, flame=0, blink=False, recoil=0):
    p = PALETTES[kind]
    wood = kind == "Woodland"
    im = Image.new("RGBA", CELL)
    d = ImageDraw.Draw(im)
    def poly(points, col, *, dx=0, dy=0):
        d.polygon([(x + dx, y + dy) for x, y in points], fill=p[col])
    def rect(shape, col, *, dx=0, dy=0):
        x0, y0, x1, y1 = shape
        d.rectangle((x0 + dx, y0 + dy, x1 + dx, y1 + dy), fill=p[col])
    def segmented_outlined(points, inside):
        mask = Image.new("L", CELL)
        md = ImageDraw.Draw(mask)
        md.line(points, fill=255, width=3, joint="curve")
        for x, y in points:
            md.rectangle((x-1,y-1,x+1,y+1),fill=255)
        im.paste(p["k"], mask=mask)
        d.line(points, fill=p[inside], width=1)
    dx, dy = lean + recoil, bob
    def P(pts,c): poly(pts,c,dx=dx,dy=dy)
    def R(box,c): rect(box,c,dx=dx,dy=dy)

    # Exhaust, tank and body are separately drawn so their silhouettes stay legible.
    if kind != "Mining":
        P([(13,20),(17,20),(17,22),(16,22),(16,23+flame),(15,24+flame),(14,23+flame),(14,22),(13,22)],"k")
        P([(14,21),(16,21),(16,22),(15,23+flame),(14,22)],"glow0")
        R((15,21,15,22+flame),"glow1")
    P([(7,12),(10,12),(11,13),(11,18),(10,19),(7,19),(6,18),(6,13)],"k")
    R((7,13,9,18),"pan0"); R((7,14,8,16),"pan1")
    R((7,13,9,13),"met2"); R((7,18,9,18),"met1")
    # Single, weighty contour; warm dark line at true logical-pixel weight.
    P([(11,9),(17,9),(17,10),(19,10),(19,11),(20,11),(20,12),
       (22,13),(22,16),(21,17),(20,18),(19,18),(19,19),(17,19),
       (17,20),(12,20),(12,19),(10,19),(10,18),(9,18),(9,12),
       (10,11),(10,10),(11,10)],"k")
    P([(11,11),(17,10),(19,11),(19,12),(21,13),(21,16),(19,17),(18,18),
       (17,18),(17,19),(12,19),(11,18),(10,17),(10,12)],"met0")
    P([(12,11),(17,11),(19,12),(19,16),(17,18),(12,18),(11,17),(11,12)],"met1")
    P([(12,11),(16,11),(18,12),(16,12),(15,13),(12,13),(11,14),(11,12)],"met2")
    # Main panel: three graphic steps. Forestry is warm wood, gardening green patina.
    P([(12,13),(15,13),(16,14),(16,17),(15,18),(12,18),(11,17),(11,14)],"k")
    P([(12,14),(15,14),(15,17),(12,17)],"pan0")
    R((12,14,14,16),"pan1")
    R((12,14,14,14),"pan2")
    if wood: R((13,16,15,16),"pan2")
    # Face/lens stays a distinct bright cluster, not a halo or a gradient.
    P([(18,12),(20,12),(21,13),(21,16),(20,17),(18,17),(17,16),(17,13)],"k")
    if blink:
        R((18,14,20,15),"met0"); R((18,14,20,14),"glow1")
    else:
        R((18,13,20,16),"glow0"); R((18,13,19,15),"glow1"); R((18,13,18,14),"shine")
    R((13,7,13,9),"k"); R((12,6,14,7),"k"); R((13,7,13,7),"pan2")

    ex,ey,wx,wy,tool = pose
    pts = [(18+dx,18+dy),(ex+dx,ey+dy),(wx+dx,wy+dy)]
    segmented_outlined(pts,"joint")
    rect((17,17,19,19),"k",dx=dx,dy=dy)
    rect((18,18,18,18),"met2",dx=dx,dy=dy)
    tx,ty=wx+dx,wy+dy
    def T(pts,c): poly(pts,c,dx=tx,dy=ty)
    def Q(box,c): rect(box,c,dx=tx,dy=ty)
    if kind == "Mining":
        # Hard hat, headlamp and two articulated steel boots.
        R((10,8,20,10),"k"); R((11,8,19,9),"met1"); R((12,8,16,8),"met2")
        R((9,10,22,10),"k"); R((10,10,21,10),"met2")
        R((18,7,21,10),"k"); R((19,8,20,9),"shine")
        for side in (-1,1):
            step = ((flame + (4 if side < 0 else 0)) % 8)
            stride = (2,2,1,0,-2,-2,-1,0)[step] if tool == "walk" else 0
            lift = (0,0,0,0,0,1,2,1)[step] if tool in ("walk","climb") else 0
            foot=15+side*3+stride
            base=25-lift*(2 if tool=="climb" else 1)
            segmented_outlined([(15+side*2+dx,20+dy),(foot+1,base-2),(foot,base)],"pan2")
            rect((foot-2,base-1,foot+3,base+1),"k")
            rect((foot-1,base-1,foot+2,base),"pan1")
            rect((foot,base-1,foot+2,base-1),"met1")
        def drill(x0,y0,x1,y1,c):
            if tool=="down": Q((-y1,x0,-y0,x1),c)
            else: Q((x0,y0,x1,y1),c)
        drill(-2,-3,3,3,"k"); drill(-1,-2,2,2,"pan1")
        drill(0,-2,1,2,"met1"); drill(-1,-2,2,-2,"met2")
        for k in range(7):
            a=(6-k)//3
            drill(4+k,-a-1,4+k,a+1,"k")
            drill(4+k,-a,4+k,a,"pan2" if (k+flame)%3 else "pan1")
    elif wood:
        # Broad axe head: deliberately hand drawn in each orientation.
        axes = {
            "rest": ([(0,-1),(2,-1),(2,-2),(4,-2),(4,-1),(5,-1),(5,3),(4,4),(2,4),(2,2),(0,1)],
                     [(3,-1),(4,0),(4,3),(3,3),(3,1),(2,0)],[(4,0),(4,3)]),
            "raise": ([(-1,-1),(-1,-3),(0,-3),(0,-4),(4,-4),(5,-3),(5,-1),(3,0),(1,0),(1,1),(-1,1)],
                      [(1,-3),(4,-3),(4,-2),(3,-1),(1,-1)],[(2,-3),(4,-3)]),
            "high": ([(-1,1),(-1,-2),(0,-2),(0,-4),(1,-5),(5,-5),(6,-4),(6,-2),(5,-1),(2,-1),(1,1)],
                     [(1,-3),(2,-4),(5,-4),(5,-2),(2,-2)],[(2,-4),(5,-4)]),
            "forward": ([(0,-1),(2,-1),(2,-3),(3,-4),(6,-4),(7,-3),(7,-1),(5,1),(1,1),(1,2),(0,2)],
                        [(3,-2),(4,-3),(6,-3),(6,-1),(5,0),(3,0)],[(6,-3),(6,-1)]),
            "strike": ([(0,-1),(2,-1),(3,-3),(5,-3),(6,-2),(6,2),(5,3),(3,3),(2,2),(0,2)],
                       [(3,0),(4,-2),(5,-2),(5,2),(4,2),(3,1)],[(5,-2),(5,2)]),
            "follow": ([(0,-1),(2,-1),(3,0),(5,0),(6,1),(6,3),(5,4),(3,4),(2,3),(1,2),(0,2)],
                       [(3,1),(5,1),(5,3),(3,3),(2,2)],[(5,1),(5,3)]),
        }
        outline, metal, edge=axes.get(tool,axes["rest"])
        T(outline,"k"); T(metal,"met1")
        d.line([(x+tx,y+ty) for x,y in edge], fill=p["met2"])
        Q((0,0,1,0),"joint")
    else:
        # Garden silhouettes show opening/closing the pincer and pointing the chute.
        if tool in ("seed","drop"):
            T([(-1,-1),(4,-1),(4,0),(3,0),(3,2),(2,2),(2,4),(0,4),(0,2),(-1,2)],"k")
            Q((0,0,2,1),"pan1"); Q((0,0,2,0),"pan2"); Q((1,2,1,3),"met2")
            if tool=="seed": Q((3,0,3,0),"glow1")
        else:
            openjaw=tool in ("open","low")
            T([(-1,-1),(2,-1),(3,-2-int(openjaw)),(5,-2-int(openjaw)),(5,-1-int(openjaw)),(4,-int(openjaw)),(3,0),(3,1),(5,1+int(openjaw)),(5,2+int(openjaw)),(3,2+int(openjaw)),(1,2),(-1,2)],"k")
            Q((0,0,1,1),"pan1"); Q((1,0,2,0),"pan2")
            Q((3,-1-int(openjaw),4,-1-int(openjaw)),"met2")
            Q((3,1+int(openjaw),4,1+int(openjaw)),"met1")
    return im


def frames(kind):
    wood=kind=="Woodland"
    idle = [make_frame(kind, REST, bob=b, flame=f, blink=i==4)
            for i,(b,f) in enumerate(zip((0,-1,-1,0,1,1),(0,1,0,1,0,1)))]
    m = 8 if wood else 6
    move=[make_frame(kind, (22,19,24+(i%3==0),21 if i%3==1 else 20,"rest"),
                     bob=(0,0,-1,-1,0,1,1,0)[i],lean=1,flame=i%2) for i in range(m)]
    if wood:
        chop=[make_frame(kind, CHOP[i%6],bob=(0,-1,-1,0,1,0)[i%6],
                         flame=(i//6+i)%2,recoil=1 if i%6 in (3,4) else 0) for i in range(18)]
        return idle+move+chop
    harvest=[make_frame(kind, a, bob=(0,0,-1,-1,0,1,1,0,0,0,-1,0)[i],
                        flame=i%2,recoil=1 if i in (4,5) else 0) for i,a in enumerate(GARDEN_REACH)]
    plant=[make_frame(kind,a,bob=(0,-1,-1,0,0,0,1,1,0,0,-1,0)[i],flame=i%2)
           for i,a in enumerate(GARDEN_PLANT)]
    return idle+move+harvest+plant


def main():
    for kind,want in (("Garden",36),("Woodland",32)):
        masks=frames(kind)
        assert len(masks)==want
        atlas=Image.new("RGBA",(80,72*want))
        for i,f in enumerate(masks):
            x0,y0,x1,y1=f.getbbox()
            assert x0>0 and y0>0 and x1<CELL[0] and y1<CELL[1], (kind, i, f.getbbox())
            atlas.paste(f.resize((80,72),NN),(0,i*72))
        file=ROOT/"Content"/"Robots"/kind/f"{kind}SentinelRobot.png"
        atlas.save(file,optimize=True)
        print(file.relative_to(ROOT), atlas.size)


def mining():
    atlas=Image.new("RGBA",(80,72*40))
    for group,tool in enumerate(("idle","walk","climb","bore","down")):
        for i in range(8):
            thrust=(0,1,2,2,3,2,1,0)[i]
            pose={"down":(21,19,21,21+thrust,tool),"bore":(21,18,24+thrust,16,tool)}.get(tool,(21,18,22,19,tool))
            frame=make_frame("Mining",pose,bob=-int(group in (1,2) and i%4==2),
                             flame=i if group else 0,blink=group==0 and i==6)
            assert frame.getbbox()[3] < CELL[1]
            atlas.paste(frame.resize((80,72),NN),(0,72*(group*8+i)))
            if group==i==0:
                frame.crop(frame.getbbox()).resize((48,36),NN).save(ROOT/"Content/Robots/Mining/MiningRemote.png")
    atlas.save(ROOT/"Content/Robots/Mining/MiningTerminal.png",optimize=True)


if __name__ == "__main__":
    import sys
    mining() if "--miner" in sys.argv else main()
