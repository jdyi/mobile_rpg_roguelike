"""Extract the approved Ren 18 directly from the selection board and author his poses."""
import hashlib
from collections import deque
from pathlib import Path
import DrawGlasswake as art
from DrawGlasswake import Raster

BOARD = art.SOURCE/"RenSelection.png"
DIGEST = "aecf2142bf131ab25695fc74b06b121d0dc613813d94e6f411eaea7e6938bf7a"
LEFT, TOP, WIDTH, HEIGHT = 570,846,256,224
PW,PH=32,28

def extract():
    if hashlib.sha256(BOARD.read_bytes()).hexdigest()!=DIGEST:
        raise ValueError("Ren selection sheet does not match the approved source.")
    board=Raster.load(BOARD)
    sprite=Raster(WIDTH,HEIGHT)
    matte=set()
    for y in range(HEIGHT):
        for x in range(WIDTH):
            rgba=board.sample(LEFT+x,TOP+y)
            sprite.pixel(x,y,rgba)
            if min(rgba[:3])>76 and max(rgba[:3])-min(rgba[:3])<18:
                matte.add((x,y))
    # Remove only the contiguous grey sheet surrounding this character.
    edge=deque((x,y) for x,y in matte if x in (0,WIDTH-1) or y in (0,HEIGHT-1))
    while edge:
        point=edge.popleft()
        if point not in matte:continue
        matte.remove(point)
        x,y=point;sprite.pixel(x,y,(0,0,0,0))
        edge.extend(((x-1,y),(x+1,y),(x,y-1),(x,y+1)))
    return sprite

def logical(sprite):
    p=Raster(PW,PH)
    for y in range(PH):
        for x in range(PW): p.pixel(x,y,sprite.sample(x*8+4,y*8+4))
    return p


def iona():
    # The red split coat and bound copper ponytail carry through every pose.
    p=Raster(PW,PH)
    pal=dict(k="211b27",h="9a4938",l="d57549",s="f3b77f",d="c88663",e="40242c",
             c="b94e48",v="703743",b="48353e",g="edc17b",w="edcd9d")
    rows=[
      "           kkkkkk","         kklllhhhkk","   kkk  klhhhhhhhhhkk",
      "  klhlkkhlhhhhhhhhhhk"," khhhhkgkhhhhkkhhhhlhk"," khhhhkkhhhkksskkhhhhk",
      " khhhkkhhkksssssskhlhk"," khhhkkhkssssssssskhhk"," khhhkkkssseessseessk",
      "  khhhkkssseesssseksk","   khhhkdsssssssssssk","    khhkkddsssssssddk",
      "    khk  kddssssssdk","     k    kkddddddk","         kwwkkkkkk",
      "        kcwwwwvvvck","       kcccwwccvccck","       kcccvvccgkcck",
      "       ksskcccvvkssk","       kdskbbggbkddk","        kkcccvvcckk",
      "         kcvcvvck","        kccckkvcck","         kbbk kbbk","        kbbbk kbbbk",
      "        kkkkk kkkkk"]
    for y,row in enumerate(rows,1):
        for x,k in enumerate(row):
            if k!=" ":p.box(x,y,1,1,pal[k])
    return p

def walk_sprite(base, step, floor):
    """Flex each leg from its hip, keeping a planted sole on the same ground line."""
    if not step:
        return base
    w,h=base.w,base.h
    out=Raster(w,h)
    hip=round(h*.70)
    lift=abs(step)*h/56
    for x in range(w):
        moving_leg=(x<w/2)==(step>0)
        points=[]
        for y in range(h):
            if y<hip:
                offset=-lift if y<h*.57 else -lift*(hip-y)/(hip-h*.57)
            else:
                offset=-2*lift*min(1,(y-hip)/(floor-hip)) if moving_leg else 0
            points.append(round(y+offset))
        for y,last in enumerate(points):
            pixel=base.sample(x,y)
            if pixel[3]:
                for row in range(last,max(last+1,points[y+1] if y+1<h else last+1)):
                    if 0<=row<h:out.pixel(x,row,pixel)
    bottom=max(y for y in range(h) if any(out.sample(x,y)[3] for x in range(w)))
    grounded=Raster(w,h)
    grounded.stamp(out,0,floor-bottom)
    return grounded

def offsets(action,f):
    if action in ("down","up","side"):
        return 0,(0,-1,-2,-1,0,-1,-2,-1)[f],(0,1,2,1,0,-1,-2,-1)[f]
    shifts={"attack":((0,2,-3,-1),(0,1,-1,0)),"skill":((0,1,-1,0),(0,2,-2,0)),
            "guard":((0,-1,-1,0),(0,2,2,0)),"hit":((0,3,2,0),(0,-1,1,0))}
    if action in shifts:return shifts[action][0][f%4],shifts[action][1][f%4],0
    return 0,0,0

def grip(action,f):
    dx,dy,_=offsets(action,f)
    if action=="attack":return ((11,21),(14,19),(7,18),(10,21))[f%4]
    if action=="skill":return ((11,21),(12,17),(9,13),(10,20))[f%4]
    if action=="fallen":return 18,21
    if action in ("side","up","guard"):return 10+dx,21+dy
    return 21+dx,22+dy

def blade(p,hand,tip,kind,bright,body):
    import math
    x,y=hand;tx,ty=tip
    length=max(1,math.hypot(tx-x,ty-y));ux=(tx-x)/length;uy=(ty-y)/length
    def pt(along,across):
        return round(x+along*ux-across*uy),round(y+along*uy+across*ux)
    if kind=="wand":
        p.line(x,y,tx,ty,"362b3d");p.line(x+1,y,tx+1,ty,"9b6b51")
        p.shape([(tx,ty-3),(tx+2,ty),(tx,ty+2),(tx-2,ty)],body);p.box(tx,ty-1,1,1,bright)
    elif kind=="lance":
        p.line(x,y,tx,ty,"45303b");p.line(x,y+1,tx,ty+1,"a9774d")
        p.shape([pt(length,0),pt(length-4,-2),pt(length-3,1)],bright)
    else:
        p.shape([pt(2,-1),pt(length-3,-1),pt(length,0),pt(length-3,2),pt(2,1)],body)
        p.line(*pt(3,-1),*pt(length-1,0),bright)
        p.line(*pt(1,-2),*pt(1,2),"f3c079")

def weapon_tip(action,f,hand,kind,padded=False):
    x,y=hand
    delta={"attack":((-4,-9),(7,-11),(-12,0),(-7,4)),
           "skill":((-3,-9),(0,-10),(-4,-10),(-4,-7))}.get(action)
    a,b=delta[f%4] if delta else ((-8,0) if action=="fallen" else (-4,-11) if action in ("side","up","guard") else (4,-11))
    if kind=="lance":a,b=(round(a*1.45),round(b*1.45))
    if padded:return x+a,y+b
    return max(0,min(PW-1,x+a)),max(0,min(PH-1,y+b))

def figure(base,action,f,name,armed=True):
    pad=8 if name=='ren18' else 0
    p=Raster(PW+2*pad,PH+2*pad)
    dx,dy,step=offsets(action,f)
    mirror=action in ("side","attack","guard","skill","hit")
    if action=="fallen":
        for y in range(PH):
            for x in range(PW):
                px=base.sample(x,y)
                if px[3]:p.pixel(pad+2+y,pad+32-x,px)
        return p
    for y in range(PH):
        for x in range(PW):
            px=base.sample(x,y)
            if not px[3]:continue
            if action=="up":
                r,g,b,_=px
                if y<=16 and x>=9 and (r>g*1.25 or max(r,g,b)<80):
                    # Retain the traced silhouette and dark rim as the face turns away.
                    if 0<x<PW-1 and y>0 and all(base.sample(a,b)[3] for a,b in ((x-1,y),(x+1,y),(x,y-1),(x,y+1))):
                        tone=("632e2c" if name=="ren18" else "a9563d") if y<13 else ("452624" if name=="ren18" else "7c4136")
                        px=bytes.fromhex(tone+"ff")
            fx,fy=dx,dy
            if y>=24:
                sign=1 if x<16 else -1
                fx=(step*sign if action=="side" else 0)
                fy=-max(0,step*sign) if step else 0
            elif y>=21 and (x<11 or x>19):fy+=step//2 if x<11 else -step//2
            # Blend the torso offset into the planted leg across the hip.
            if not step and 21 <= y < 24:
                fx=round(dx*(24-y)/4);fy=round(dy*(24-y)/4)
            xx=(PW-1-x if mirror else x)+fx+pad; yy=y+fy+pad
            if 0<=xx<p.w and 0<=yy<p.h:p.pixel(xx,yy,px)
    if name=="ren18" and action in ("attack","skill"):
        # Bend both sleeves to the animated grips, including the mirrored off hand.
        hx,hy=grip(action,f)
        for shoulder,hand in ((12+dx,hx),(20+dx,PW-1-hx)):
            sx,sy=pad+shoulder,pad+18+dy
            tx,ty=pad+hand,pad+hy
            p.line(sx,sy,tx,ty,"372a29")
            p.line(sx,sy+1,tx,ty+1,"513a31")
            p.line(sx,sy,round((sx+tx)/2),round((sy+ty)/2),"916744")
            p.box(tx,ty,2,2,"edb37c")
    if armed and (name=="iona18" or action in ("attack","skill")):
        kind="lance" if name=="iona18" else "sword"
        hand=tuple(v+pad for v in grip(action,f));blade(p,hand,weapon_tip(action,f,hand,kind,padded=bool(pad)),kind,"f3e9c8","9eafbc")
        p.box(hand[0],hand[1],2,2,"f6b880")
    if name=="ren18" or action in ("down", "up", "side"):
        # Seal the transparent boot seam using adjacent original colors.
        # The original leg length, stride offsets and every opaque pixel stay intact.
        for x in range(p.w):
            for y in range(pad+19, pad+26):
                if p.sample(x,y)[3] or not p.sample(x,y-1)[3]:
                    continue
                for gap in (1,2):
                    if y+gap >= p.h or not p.sample(x,y+gap)[3]:
                        continue
                    for yy in range(y,y+gap):
                        if not p.sample(x,yy)[3]:
                            p.pixel(x,yy,p.sample(x,y+gap))
                    break
    return p

def gear(action,f,kind,tier):
    p=Raster(PW,PH)
    edge,body,bright,_,gem=art.GEAR_PALETTES[tier-1];dx,dy,_=offsets(action,f)
    hand=grip(action,f)
    if kind in ("sword","wand"):
        blade(p,hand,weapon_tip(action,f,hand,kind),kind,bright,body)
        p.box(*hand,2,2,"f6b880")
    elif kind=="shield":
        x,y=(15,21) if action=="fallen" else (20+dx,19+dy) if action in ("side","attack","guard","skill","hit") else (6+dx,19+dy)
        p.shape([(x,y),(x+6,y),(x+6,y+4),(x+3,y+7),(x,y+4)],body)
        p.box(x+1,y+1,5,1,bright);p.box(x+3,y+2,1,3,gem)
    else:
        x,y=(17,19) if action=="fallen" else (11+dx,8+dy)
        p.box(x,y,10,2,edge);p.box(x+1,y,8,1,bright);p.box(x+4,y-1,2,2,gem)
    return p

def sheet(draw):
    first=draw(art.MOTIONS[0],0)
    w,h=first.w,first.h
    atlas=Raster(w*8,h*9)
    for row,pose in enumerate(art.MOTIONS):
        for f in range(8):atlas.stamp(draw(pose,f),f*w,row*h)
    return atlas

def export():
    original=extract();original.save("ren18")
    for name,base in (("ren18",logical(original)),):
        for suffix,armed in (("",True),("_unarmed",False)):
            sheet(lambda pose,f:figure(base,pose,f,name,armed)).save("motion_"+name+suffix)
        if name=="iona18":figure(base,"idle",0,name).save(name)
    for kind in art.ITEM_ORDER:
        for tier in range(1,len(art.GEAR_PALETTES)+1):
            sheet(lambda pose,f:gear(pose,f,kind,tier)).save(f"gear_approved18_{kind}_{tier}")

if __name__=="__main__":
    export()
