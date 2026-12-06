"""Draw native pose atlases used by the opt-in Unity gameplay rehearsal."""
import math
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
import DrawGlasswake as art
from CastDesigns import REN, IONA, DIMS, SKINS, head, costume
from DrawGlasswake import Raster

# Sword/spear trajectories are angles in screen space (0 points right).
# Each row covers ready, gather, load, passing, contact, follow-through, settle, rest.
MOVES = {
 "cut": (224,252,298,259,175,142,173,225),
 "rising": (229,175,100,132,208,270,252,224),
 "stab": (231,191,174,178,183,180,194,225),
 "cleave": (224,268,310,276,145,100,153,225),
 "reverse": (225,130,75,102,210,260,240,225),
 "vault": (224,143,103,256,147,113,159,225),
 "spin": (225,280,343,28,173,231,284,225),
 "draw": (225,107,48,69,193,226,190,225),
 "feint": (225,186,144,234,179,154,196,225),
 "hook": (225,185,238,273,151,104,137,225)
}
# Name, Ren / Iona trajectory, stride, hop, anticipation lean, release lift, follow-through.
STYLES = [
 ("Quickdraw","draw","stab",2,1,2,0,1),("Hammer fall","cleave","cleave",2,1,4,1,4),
 ("Skip lunge","stab","vault",4,3,2,4,2),("Low sweep","reverse","hook",3,1,4,0,3),
 ("Cross-step","cut","feint",3,2,2,1,2),("Vault strike","vault","vault",3,3,4,7,4),
 ("Backhand","reverse","reverse",2,1,3,2,2),("Running thrust","stab","stab",5,2,1,1,1),
 ("Pivot cut","spin","hook",3,1,4,1,3),("Rising edge","rising","rising",3,2,3,4,3),
 ("Planted chop","cleave","stab",2,0,5,0,4),("Slip counter","feint","draw",3,1,5,0,1),
 ("Spiral leap","spin","vault",4,3,3,6,4),("Flick cut","cut","rising",2,1,1,2,1),
 ("Drop thrust","vault","cleave",4,2,3,5,4),("Low draw","draw","reverse",2,0,4,0,3),
 ("Switchback","feint","feint",4,2,5,2,2),("Hook and return","hook","hook",3,1,3,1,4),
 ("Spring stab","rising","stab",4,3,4,4,1),("Wheel cut","spin","spin",3,2,4,2,4)]
W,H=52,44
INK="211c30"
def point(a,r):
    return round(math.cos(math.radians(a))*r),round(math.sin(math.radians(a))*r)
def limb(p,a,b,edge,fill,width):
    for j in range(-width,width+1):
        for k in range(-width,width+1):
            if abs(j)+abs(k)<=width:p.line(a[0]+j,a[1]+k,b[0]+j,b[1]+k,edge)
    p.line(*a,*b,fill)
def pose(style,iona,row,f):
    _,rm,im,stride,hop,load,lift,drag=style
    move=im if iona else rm
    p=Raster(W,H)
    walking=row<3; fight=row in (3,4)
    cycle=(0,1,2,1,0,-1,-2,-1)[f]
    step=round(cycle*stride/2) if walking else 0
    bob=(0,-1,-hop,-1,0,-1,-hop,-1)[f] if walking else 0
    sink=(0,1,load,1,-lift,-lift//2,2,0)[f] if fight else bob
    lean=(0,1,load,1,-4,-drag,-1,0)[f] if fight else 0
    if row==5:sink,lean=2,-2
    if row==6:lean,sink=3,-2
    if row==8:sink=int(f in (3,4));lean=0
    x=28+lean; y=24+sink
    spec=(IONA if iona else REN)[STYLES.index(style)]
    from CastDesigns import CLOTH
    tunic,hi,shade=CLOTH[spec[-1]]
    y-=DIMS[spec[1]][3]
    skin=SKINS[spec[2]][0]
    if row==7:
        p.shape([(13,34),(18,30),(29,30),(36,33),(36,36),(14,36)],shade)
        p.box(18,31,6,3,tunic);p.stamp(head(spec,2,True,0),21,17);return p
    for sign in (1,-1):
        hip=(x+sign*2,y+4)
        spread=4+(2 if fight and f in (4,5) else 0)
        fx=28+sign*spread+(sign*step if row==2 else 0)
        fy=37-(max(0,sign*step) if walking else max(0,-sink-1))
        knee=(round((fx+hip[0])/2)-1,fy-4)
        limb(p,hip,knee,INK,"586076",2);limb(p,knee,(fx,fy-1),INK,"505068",2)
        p.box(fx-3,fy-2,5,3,INK);p.box(fx-2,fy-2,3,1,"a67862")
    costume(p,x,y,spec,step)
    direction=row if walking else 2
    if fight and move=="spin":direction=(2,0,1,1,2,0,0,2)[f]
    elif fight and move in ("reverse","hook","draw") and f in (1,2):direction=0
    portrait=head(spec,direction,row==6 or row==8 and f==7,
                  1 if step>0 else -1 if step<0 else int(fight and f==4)*2)
    if fight and f==2:portrait=art.scale_sprite(portrait,portrait.w+2,portrait.h-2)
    elif fight and f==4 and lift>=3:portrait=art.scale_sprite(portrait,portrait.w-1,portrait.h+2)
    p.stamp(portrait,x-portrait.w//2,y+4-portrait.h)
    # The far fist and boot counterbalance the weapon swing.
    far=(x+4+(3 if fight and f==4 else 0),y+2+(step//2 if walking else 0))
    limb(p,(x+3,y-2),far,INK,shade,2);p.box(far[0],far[1],2,2,skin)
    angle=MOVES[move][f] if fight else (237+step*2 if iona else 135+step*3)
    reach=(1,0,-1,3,7,6,3,1)[f] if fight else 1
    hand=(x-4-reach,y+1+(1 if step>0 else 0))
    wx,wy=point(angle,16 if iona else 10)
    tip=(hand[0]+wx,hand[1]+wy)
    if row!=1 and (iona or not walking):
        limb(p,hand,tip,INK,"c99368" if iona else "daede5",1)
        if iona:
            ax,ay=point(angle+90,2);bx,by=point(angle,5)
            p.shape([tip,(tip[0]-bx+ax,tip[1]-by+ay),(tip[0]-bx-ax,tip[1]-by-ay)],"dbddd1")
        else:
            ax,ay=point(angle+90,2)
            bx,by=point(angle,3)
            p.shape([(hand[0]+ax,hand[1]+ay),(tip[0]-bx+ax,tip[1]-by+ay),tip,
                     (hand[0]-ax,hand[1]-ay)],"a1c5c7")
            p.line(hand[0]+ax,hand[1]+ay,tip[0],tip[1],"f4e9ca")
            gx,gy=point(angle+90,2);p.line(hand[0]-gx,hand[1]-gy,hand[0]+gx,hand[1]+gy,"f0b965")
    limb(p,(x-3,y-1),hand,INK,tunic,2);p.box(hand[0]-1,hand[1],2,2,skin)
    if fight and f==4 and move not in ('stab','feint'):
        # Tapered motion streak behind the blade; keep the release silhouette visible.
        previous=None
        for offset in (12,20,30,43,58,74):
            ax,ay=point(angle+offset,13 if iona else 10)
            pt=(hand[0]+ax,hand[1]+ay)
            if previous and offset<60:p.line(*previous,*pt,"f3c482" if offset<40 else "e29560")
            if offset<30:p.box(*pt,2,2,"fff0ad")
            previous=pt
    return p

if __name__=="__main__":
    art.OUT=Path(__file__).parent
    for i,style in enumerate(STYLES,1):
        sheet=Raster(W*8,H*18)
        for c in range(2):
            for row in range(9):
                for f in range(8):sheet.stamp(pose(style,c,row,f),W*f,H*(9*c+row))
        sheet.save(f"study-{i:02}")
