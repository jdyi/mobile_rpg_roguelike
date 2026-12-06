"""Render the selection loops at native resolution and enlarge with nearest-neighbor."""
from pathlib import Path
import subprocess
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from DrawGlasswake import Raster

OUT = Path(__file__).parent
INK, PAPER, FLOOR = "211f32", "ffe4a8", "757186"
DIGITS = ("111101101101111","010110010010111","111001111100111","111001111001111",
          "101101111001001","111100111001111","111100111101111","111001010010010",
          "111101111101111","111101111001111")
# Top contours of the hair, from swept forelocks to shaggy curls and blunt crops.
HAIR = [
    [(-7,0),(-6,-5),(-3,-6),(-4,-8),(0,-7),(5,-8),(7,-5),(8,-1),(5,1),(1,-2),(-2,1),(-3,-2)],
    [(-7,0),(-7,-5),(-5,-7),(3,-7),(6,-6),(7,-3),(7,1),(4,0),(4,-2),(-4,-2)],
    [(-8,0),(-7,-4),(-4,-5),(-6,-7),(1,-6),(5,-8),(4,-6),(8,-6),(6,-2),(7,1),(2,0),(-1,-2),(-4,1)],
    [(-7,0),(-8,-3),(-6,-6),(-3,-6),(-2,-8),(2,-8),(4,-6),(7,-6),(8,-3),(7,1),(4,0),(3,-2),(0,0),(-3,-2)],
    [(-8,0),(-7,-5),(-4,-7),(2,-7),(6,-5),(7,-1),(5,2),(3,-2),(0,-2),(-3,1),(-5,2)]
]
# Variant: hair, build (compact/lean/broad/round), clothing cut, action accent.
DESIGNS=[(0,0,0,0),(1,2,1,1),(4,1,2,2),(3,1,3,0),(2,0,1,3),
         (2,1,0,1),(4,1,3,2),(3,3,0,3),(0,1,2,1),(1,1,3,0),
         (2,2,2,2),(1,0,0,0),(1,3,2,1),(3,2,3,2),(0,0,3,3),
         (4,2,0,3),(3,0,2,0),(2,2,1,3),(4,3,3,1),(0,3,1,2)]
BLUE=[("375979","6798b4"),("374775","6b77bb"),("2a616c","5bada3"),("4b5675","8799ad")]
RED=[("9a4554","e07b69"),("8d513e","db9767"),("83475b","cc7892"),("a24d3e","ed8b59")]

def actor(p,x,ground,i,iona,t):
    hair,build,cut,accent=DESIGNS[i]
    if iona: hair=(hair+2+i//5)%5
    t=(t-(3 if iona else 0))%32
    walk=4<=t<14
    stride=(0,2,0,-2,0)[(t-4)//2] if walk else 0
    prep=15<=t<=18
    hit=19<=t<=21
    settle=22<=t<=24
    base=x
    x+=(-2 if prep else 5+accent if hit else 2 if settle else 0)
    x+=stride//2 if walk else 0
    tall=(0,2,0,-1)[build]
    w=(4,3,5,5)[build]
    dy=2 if prep else -1 if hit else -abs(stride)//2 if walk else int(t in (1,2,28,29))
    cy=ground-17-tall+dy
    cloth,bright=(RED if iona else BLUE)[accent]
    h,hlight=(("994737","e4894d") if iona else ("373147","625776"))
    skin,shade="ffcc99","cc8672"
    def shp(points,c):
        p.shape([(x+a,cy+b) for a,b in points],c)
    p.box(base-7,ground,15,1,"494457")
    # Feet separate during a stride and brace in opposite directions on impact.
    for side in (-1,1):
        fx=x+side*(3+(2 if hit else 0))+side*stride
        fy=ground-(1 if walk and side*stride>0 else 0)
        p.box(fx-2,fy-6,4,6,INK);p.box(fx-1,fy-5,2,3,"655264")
        p.box(fx-2,fy-2,5,3,INK);p.box(fx-1,fy-1,3,1,"ad8170")
    hem=13+tall if cut==2 else 12+tall
    shp([(-w,5),(w,5),(w+1,8),(w,hem-2),(w+int(cut==2),hem),(-w-1,hem),(-w,10)],cloth)
    p.box(x-w+1,cy+7,w+1,2,bright)
    if cut==0: p.box(x-w,cy+10,w*2,1,"654554");p.box(x,cy+10,2,1,PAPER)
    elif cut==1: p.line(x-w,cy+6,x+2,cy+10,bright)
    elif cut==2: p.line(x+1,cy+8,x+1,cy+hem,bright)
    else: shp([(-w-1,5),(w,5),(w+2,8),(0,9),(-w-2,10)],bright)
    if iona:
        tail=i%5
        tx=x-7; ty=cy-4
        flick=2 if hit else -1 if prep else int(stride!=0)
        tails=[[(0,0),(-3,-3),(-6,-2),(-7,1),(-6,6+flick),(-3,4),(0,2)],
               [(1,0),(-1,-5),(-5,-6),(-7,-4),(-7,-1),(-4,2)],
               [(0,0),(-3,-1),(-4,2),(-3,5),(-5,7+flick),(-4,10+flick),(-2,9),(0,4)],
               [(1,-2),(-3,-3),(-5,0),(-4,3),(-6,5),(-4,7),(-1,5),(1,2)],
               [(0,-2),(-3,-2),(-5,1),(-5,6),(-3,8+flick),(-1,6),(0,2)]]
        p.shape([(tx+a,ty+b) for a,b in tails[tail]],h)
        p.box(tx-1,ty,2,2,PAPER)
    shp([(-7,-2),(-5,-5),(3,-5),(6,-3),(7,0),(7,4),(4,6),(-2,6),(-6,4)],shade)
    p.poly([(x-4,cy-3),(x+4,cy-3),(x+6,cy),(x+6,cy+3),(x+3,cy+5),(x-3,cy+4)],skin)
    shp(HAIR[hair],h)
    p.line(x-5,cy-4,x-2,cy-6,hlight)
    for ex in (0,5):
        p.box(x+ex,cy+1,2,1 if t==30 or prep else 3,INK)
        if not prep and t!=30:p.box(x+ex,cy+1,1,1,"fff0c6")
    p.box(x+4,cy+4,1,1,"985f5b")
    p.box(x-w-3,cy+8,4,4,INK);p.box(x-w-2,cy+9,2,2,shade)
    hand=(x+(8 if hit else 3 if prep else 5),cy+(7 if hit else 9))
    hx,hy=hand
    tip=(hx+(15 if iona else 10),hy-1) if hit else (hx+(1 if iona else -5),hy-(20 if iona else 10)) if prep else (hx+7,hy-(21 if iona else 9))
    tx,ty=tip
    for d in (-1,0,1):p.line(hx+d,hy,tx+d,ty,INK)
    p.line(hx,hy,tx,ty,"bd926e" if iona else "c8dadd")
    if iona:
        pts=[(tx-4,ty-2),(tx+1,ty-2),(tx+4,ty),(tx,ty+2),(tx-4,ty+1)] if hit else [(tx-2,ty+3),(tx,ty-3),(tx+2,ty),(tx+1,ty+3)]
        p.shape(pts,"c8dbd9")
    else:p.line(hx-2,hy-1,hx+2,hy+1,PAPER)
    p.box(hx-2,hy-1,4,4,INK);p.box(hx-1,hy,2,2,skin)
    if t==19:
        p.line(tx+3,ty-1,tx+5,ty-3,PAPER);p.box(tx+4,ty+2,2,1,PAPER)

def render(group,t):
    p=Raster(5*91,51);p.box(0,0,p.w,p.h,"363044")
    for col in range(5):
        x=91*col;i=5*group+col
        p.box(x+1,1,89,49,"645e75");p.box(x+1,40,89,10,"575368")
        p.box(x+1,40,89,1,FLOOR)
        for j,c in enumerate(f"{i+1:02}"):
            for k,v in enumerate(DIGITS[int(c)]):
                if v=="1":p.box(x+3+j*4+k%3,3+k//3,1,1,PAPER)
        actor(p,x+21,40,i,False,t);actor(p,x+59,40,i,True,t)
    return p

if __name__=="__main__":
    for group in range(4):
        frames=b"".join(render(group,t).data for t in range(32))
        subprocess.run(["ffmpeg","-loglevel","error","-y","-f","rawvideo","-pixel_format","rgba","-video_size","455x51","-framerate","12","-i","-","-filter_complex","scale=1365:153:flags=neighbor,split[a][b];[a]palettegen[p];[b][p]paletteuse=dither=none","-loop","0",str(OUT/f"pairs-{group*5+1:02}-{group*5+5:02}.gif")],input=frames,check=True)
