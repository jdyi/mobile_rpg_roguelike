"""Draw Glasswake tiles and combine original illustrations with hand-authored pixel art."""
from pathlib import Path
from collections import deque
import argparse
import json
import math
import random
import struct
import zlib

OUT = Path(__file__).resolve().parents[1] / "Assets/Resources/Glasswake/Pixel"
SOURCE = Path(__file__).resolve().parent / "Source"
OUT.mkdir(parents=True, exist_ok=True)
INK = "201e30"
STONE = ("46465e", "646880", "8c91a3", "bcbac4")
W, H, TILE = 128, 96, 12

def color(hex_code):
    return bytes.fromhex(hex_code + "ff")

class Raster:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.data = bytearray(w*h*4)

    def box(self, x, y, w, h, tone):
        start, end = max(0,x), min(self.w,x+w)
        if start >= end:
            return
        row = color(tone)*(end-start)
        for j in range(max(y,0), min(y+h,self.h)):
            offset = (j*self.w+start)*4
            self.data[offset:offset+len(row)] = row

    def line(self, x, y, a, b, tone):
        dx, dy = abs(x-a), -abs(y-b)
        sx, sy = (1 if x<a else -1), (1 if y<b else -1)
        err = dx+dy
        while True:
            self.box(x,y,1,1,tone)
            if x==a and y==b:
                break
            e = 2*err
            if e>=dy: err+=dy; x+=sx
            if e<=dx: err+=dx; y+=sy

    def poly(self, points, tone):
        for y in range(max(0,min(y for _,y in points)), min(self.h,max(y for _,y in points)+1)):
            crossings = sorted(x+(y+.5-v)*(u-x)/(w-v) for (x,v),(u,w) in
                               zip(points,points[1:]+points[:1]) if min(v,w)<=y+.5<max(v,w))
            for left,right in zip(crossings[::2],crossings[1::2]):
                x = math.ceil(left-.5)
                self.box(x,y,math.ceil(right-.5)-x,1,tone)
        for (x,y),(a,b) in zip(points,points[1:]+points[:1]):
            self.line(x,y,a,b,tone)

    def shape(self, points, tone):
        self.poly(points,tone)
        for (x,y),(a,b) in zip(points,points[1:]+points[:1]):
            self.line(x,y,a,b,INK)

    def stamp(self, picture, x, y, mirror=False):
        for row in range(picture.h):
            for col in range(picture.w):
                start=(row*picture.w+col)*4
                v=picture.data[start:start+4]
                tx=x+(picture.w-1-col if mirror else col)
                if v[-1] and 0<=tx<self.w and 0<=y+row<self.h:
                    at=((y+row)*self.w+tx)*4
                    self.data[at:at+4]=v

    def sample(self,x,y):
        i=(y*self.w+x)*4
        return self.data[i:i+4]

    def pixel(self,x,y,rgba):
        i=(y*self.w+x)*4
        self.data[i:i+4]=bytes(rgba)

    def save(self, name):
        def chunk(kind, payload):
            return struct.pack(">I",len(payload))+kind+payload+struct.pack(">I",zlib.crc32(kind+payload))
        lines=b"".join(b"\0"+self.data[y*self.w*4:(y+1)*self.w*4] for y in range(self.h))
        (OUT/(name+".png")).write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">IIBBBBB",self.w,self.h,8,6,0,0,0))+
                    chunk(b"IDAT",zlib.compress(lines,9))+chunk(b"IEND",b""))

    @classmethod
    def load(cls,path):
        src=path.read_bytes()
        offset=8
        chunks=[]
        while offset<len(src):
            size,kind=struct.unpack_from(">I4s",src,offset)
            payload=src[offset+8:offset+8+size]
            if kind==b"IHDR":
                w,h,bits,channels,_,_,interlace=struct.unpack(">IIBBBBB",payload)
            if kind==b"IDAT":
                chunks.append(payload)
            offset+=size+12
        assert bits==8 and channels in (2,6) and not interlace, path
        count=3 if channels==2 else 4
        stride=w*count
        rows=zlib.decompress(b"".join(chunks))
        result=cls(w,h)
        previous=[0]*stride
        for y in range(h):
            marker=y*(stride+1)
            mode=rows[marker]
            row=list(rows[marker+1:marker+1+stride])
            for i in range(stride):
                left=row[i-count] if i>=count else 0
                upper=previous[i]
                corner=previous[i-count] if i>=count else 0
                if mode==1: row[i]+=left
                if mode==2: row[i]+=upper
                if mode==3: row[i]+=(left+upper)//2
                if mode==4:
                    pivot=left+upper-corner
                    row[i]+=min((left,upper,corner),key=lambda value:abs(value-pivot))
                row[i]%=256
            for x in range(w):
                rgba=row[x*count:(x+1)*count]
                result.pixel(x,y,rgba if count==4 else rgba+[255])
            previous=row
        return result

def trim_palette(colors, limit):
    buckets=[list(colors)]
    while len(buckets)<limit:
        ranges=[max(max(c[i] for c in b)-min(c[i] for c in b) for i in range(3)) for b in buckets]
        index=max(range(len(buckets)),key=lambda i:ranges[i])
        if ranges[index]==0: break
        group=buckets.pop(index)
        channel=max(range(3),key=lambda i:max(c[i] for c in group)-min(c[i] for c in group))
        group.sort(key=lambda c:c[channel])
        middle=len(group)//2
        buckets.extend((group[:middle],group[middle:]))
    return [tuple(sum(c[i] for c in b)//len(b) for i in range(3)) for b in buckets]

def mid_pixel_sprite(name, height, tones, flip=False):
    original=Raster.load(SOURCE/(name+".png"))
    width=round(height*original.w/original.h)
    result=Raster(width,height)
    samples={}
    colors=[]
    for y in range(height):
        for x in range(width):
            source_x=width-1-x if flip else x
            sx,ex=source_x*original.w//width,(source_x+1)*original.w//width
            sy,ey=y*original.h//height,(y+1)*original.h//height
            pixels=[original.sample(i,j) for j in range(sy,ey) for i in range(sx,ex)]
            visible=[c for c in pixels if c[3]>100]
            if not visible or len(visible)<len(pixels)*.48:
                continue
            mean=tuple(round(sum(c[i] for c in visible)/len(visible)) for i in range(3))
            samples[x,y]=mean
            colors.append(mean)
    palette=trim_palette(colors,tones)
    for (x,y),sample in samples.items():
        best=min(palette,key=lambda p:sum((a-b)**2 for a,b in zip(p,sample)))
        contour=any((x+dx,y+dy) not in samples for dx,dy in ((0,1),(0,-1),(1,0),(-1,0)))
        if contour and sum(best)>260:
            best=tuple(round(c*.62) for c in best)
        result.pixel(x,y,(*best,255))
    return result

PARTY_WIDTH, PARTY_HEIGHT = 48, 60
DIRECTIONS = ("front", "back", "side")

def pose_samples(sheet, bounds, height, flip=False):
    left,top,right,bottom=bounds
    width_in=right-left
    opaque={
        (y-top)*width_in+x-left
        for y in range(top,bottom) for x in range(left,right)
        if sheet.data[(y*sheet.w+x)*4+3]>=112
    }
    # Keep the largest connected silhouette to exclude stray marks in the gutters.
    largest=set()
    while opaque:
        origin=opaque.pop()
        found={origin}
        queue=deque([origin])
        while queue:
            point=queue.popleft()
            x=point%width_in
            y=point//width_in
            for dx,dy in ((-1,-1),(0,-1),(1,-1),(-1,0),(1,0),(-1,1),(0,1),(1,1)):
                if not (0<=x+dx<width_in and 0<=y+dy<bottom-top):
                    continue
                near=point+dx+dy*width_in
                if near in opaque:
                    opaque.remove(near)
                    found.add(near)
                    queue.append(near)
        if len(found)>len(largest): largest=found
    if not largest:
        raise ValueError(f"Sprite bounds {bounds} have no visible figure.")
    sx=min(i%width_in for i in largest)
    ex=max(i%width_in for i in largest)+1
    sy=min(i//width_in for i in largest)
    ey=max(i//width_in for i in largest)+1
    width=round(height*(ex-sx)/(ey-sy))
    if width>PARTY_WIDTH-6:
        height=round(height*(PARTY_WIDTH-6)/width)
        width=PARTY_WIDTH-6
    shift=(PARTY_WIDTH-width)//2
    baseline=PARTY_HEIGHT-3
    samples={}
    for y in range(height):
        y0,y1=sy+y*(ey-sy)//height,sy+(y+1)*(ey-sy)//height
        for x in range(width):
            step=width-1-x if flip else x
            x0,x1=sx+step*(ex-sx)//width,sx+(step+1)*(ex-sx)//width
            visible=[sheet.sample(left+a,top+b) for b in range(y0,y1) for a in range(x0,x1)
                     if b*width_in+a in largest]
            if visible and len(visible)*2>=max(1,(x1-x0)*(y1-y0)):
                samples[x+shift,y+baseline-height]=tuple(sum(c[i] for c in visible)//len(visible) for i in range(3))
    return samples

def render_pose(samples, palette):
    result=Raster(PARTY_WIDTH,PARTY_HEIGHT)
    swatches={}
    for (x,y),sample in samples.items():
        nearest=min(palette,key=lambda p:sum((a-b)**2 for a,b in zip(p,sample)))
        if nearest not in swatches:
            luminance=sum(nearest)/3
            swatches[nearest]=tuple(
                max(0,min(255,round(255*(value/255)**.89+(value-luminance)*.1)))
                for value in nearest
            )
        result.pixel(x,y,(*swatches[nearest],255))
    return result

def step_pose(idle, facing):
    result=Raster(idle.w,idle.h)
    # Keep the head, hands, and equipment anchor points steady as the boots alternate.
    for y in range(idle.h):
        for x in range(idle.w):
            source=idle.sample(x,y)
            if source[3]==0: continue
            if y>=39 and x<idle.w//2:
                lift=min(2,(y-38)//5)
                reach=min(2,(y-38)//5) if facing=="side" else 0
                result.pixel(x-reach,y-lift,source)
            else:
                result.pixel(x,y,source)
    return result

def house_key():
    p=Raster(20,20)
    p.shape([(4,2),(7,1),(11,3),(12,6),(11,9),(16,14),(17,13),(19,15),
             (18,18),(16,17),(15,19),(12,16),(13,15),(8,11),(5,11),(2,8),(2,4)],"9b5d42")
    p.poly([(4,3),(7,2),(10,4),(11,6),(9,9),(15,15),(17,14),(18,15),
            (16,17),(14,16),(8,10),(5,10),(3,7),(3,5)],"d3985d")
    p.box(5,4,3,4,INK)
    p.box(4,3,3,1,"ffe0a1"); p.box(4,4,1,2,"ffe0a1")
    p.line(9,9,15,15,"efbe7b"); p.box(16,15,2,1,"ffe0a1")
    return p
GEAR_PALETTES = (
    ("59586d","8699a5","d9dcd1","8e674f","996e51"),
    ("425777","7ba6c1","d0e6e5","a58061","73bac8"),
    ("584b80","aa93ca","ead9ef","ad896c","bf81cc"),
    ("80506a","d3a562","fff0b0","b98055","d77280"),
)

def worn_gear(style, tier, facing, stepping=False):
    p=Raster(PARTY_WIDTH,PARTY_HEIGHT)
    edge,main,shine,handle,jewel=GEAR_PALETTES[tier-1]
    side=facing=="side"
    back=facing=="back"
    stride=1 if stepping else 0
    # All poses share the same baseline and the hand/waist band.
    x,y=(14,38) if side else (13,38)
    if style=="sword":
        length=18+tier
        if back:
            # Field rear view shows the blade sheathed across the back.
            p.shape([(16,43),(14,41),(28,18),(31,14),(34,16),(32,19),
                     (29,22),(19,42)],edge)
            p.line(19,37,30,19,main)
            p.line(29,18,32,15,handle)
            p.box(30,15,3,1,shine)
        else:
            x-=stride
            p.shape([(x-2,y+1),(x-4,y-1),(x-3,y-4),(x-8,y-length),(x-8,y-length-3),
                     (x-5,y-length-2),(x+1,y-4),(x+4,y-3),(x+4,y),
                     (x+2,y+1),(x,y+4)],edge)
            p.poly([(x-7,y-length-1),(x-5,y-length),(x-3,y-12),(x,y-5),
                    (x-2,y-4),(x-5,y-12)],main)
            p.line(x-7,y-length-1,x-2,y-6,shine)
            p.line(x-3,y-2,x+3,y-3,handle)
            p.box(x-1,y+1,2,2,handle)
            if tier>=3: p.box(x+1,y-3,2,1,jewel)
    elif style=="wand":
        ox,oy=x-5,y-17-tier
        p.line(x+2,y+5,ox,oy,INK)
        p.line(x+1,y+4,ox,oy,handle)
        p.line(x-1,y-2,x-3,y-10,main)
        radius=3+(tier>=3)
        p.shape([(ox,oy-radius),(ox+radius,oy-2),(ox+radius,oy+2),
                 (ox,oy+radius),(ox-radius,oy+2),(ox-radius,oy-2)],edge)
        p.poly([(ox-2,oy-1),(ox,oy-3),(ox+2,oy-1),(ox+2,oy+1),
                (ox,oy+2),(ox-2,oy+1)],jewel)
        p.box(ox-1,oy-1,2,1,shine)
    elif style=="shield":
        if tier>=3:
            cloak="654865" if tier==3 else "813a4e"
            lining="a87191" if tier==3 else "c07d6d"
            if side:
                p.shape([(29,24),(34,25),(35,34),(36,40),(40,50),(37,54),
                         (32,53),(30,47),(30,39)],cloak)
                p.line(34,35,37,49,lining)
                p.line(33,45,35,51,lining)
            else:
                p.shape([(28,25),(33,25),(34,33),(35,46),(38,51),(34,53),
                         (29,51),(28,44)],cloak)
                p.line(32,35,35,49,lining)
        if not back:
            p.shape([(18,26),(22,24),(27,25),(30,28),(29,34),(26,38),(20,37),(18,34)],edge)
            p.poly([(19,28),(23,26),(27,27),(28,30),(25,35),(21,34),(19,32)],main)
            p.line(21,28,25,27,shine)
            p.line(21,33,24,34,edge)
        x,y=(27,29) if side else (30,31)
        span=11+(tier>=3)
        p.shape([(x,y+1),(x+span-3,y),(x+span,y+3),(x+span-1,y+10),
                 (x+span//2,y+15),(x+1,y+11),(x-1,y+6)],edge)
        p.poly([(x+1,y+2),(x+span-3,y+2),(x+span-2,y+4),(x+span-3,y+9),
                (x+span//2,y+12),(x+2,y+9)],main)
        p.line(x+2,y+2,x+span-4,y+2,shine)
        p.line(x+1,y+5,x+3,y+9,shine)
        p.box(x+span//2-1,y+5,2,3,jewel)
        p.box(x+span//2-1,y+5,1,1,shine)
    elif style=="circlet":
        p.poly([(17,13),(20,12),(24,12),(29,12),(30,14),(27,14),
                (23,14),(19,14),(17,15)],edge)
        p.line(18,13,28,13,main)
        p.box(18,13,2,1,shine)
        if not back:
            x=20 if side else 23
            p.box(x,12,2,2,jewel)
            if tier>=2: p.box(x,11,1,1,shine)
            if tier>=3: p.box(x+4,12,2,1,shine)
    return p
def ambience(kind, frame):
    p=Raster(7,5)
    if kind=="butterfly":
        wing=(2 if frame else 3)
        p.line(3,1,3,4,"655059")
        p.box(3-wing,1,wing,2,"e7aeb2")
        p.box(4,1,wing,2,"e7aeb2")
        p.box(3-wing,1,1,1,"fff0c5")
        p.box(3+wing,1,1,1,"fff0c5")
    elif kind=="leaf":
        p.box(2,2-frame,3,2,"c28363"); p.box(3,1,2,1,"eed29b")
    elif kind=="snow":
        p.box(3,1+frame,1,3,"c8d8dd"); p.box(2,2+frame,3,1,"e8ede5")
    else:
        p.box(3,2,1,1,"fff1bc")
        if frame: p.box(2,2,3,1,"f3c385"); p.box(3,1,1,3,"f3c385")
    return p
def icon(name):
    p=Raster(14,14)
    if name=="sword":
        p.shape([(3,10),(10,2),(12,1),(12,4),(6,11),(8,12),(7,13),(4,11),(2,13),(1,12)],"b7c7d1")
        p.line(6,8,11,2,"f1e7d6"); p.line(3,8,7,12,"d59a5f")
    elif name=="shield":
        p.shape([(2,2),(11,2),(12,4),(11,9),(7,13),(3,10),(1,5)],"7d8fa7")
        p.shape([(3,4),(10,4),(10,8),(7,11),(4,9)],"bec9c6"); p.box(6,5,2,4,"c38855")
    elif name=="circlet":
        p.shape([(1,5),(4,7),(7,3),(10,7),(12,5),(12,9),(10,11),(3,11),(1,9)],"ddaa60")
        p.box(6,7,3,2,"e39088"); p.line(3,10,10,10,"f8d581")
    else:
        p.line(2,12,10,4,INK); p.line(3,12,10,5,"b48668")
        p.shape([(8,2),(11,1),(13,3),(12,6),(9,7),(7,5)],"ab70a1"); p.box(9,3,2,2,"f0afd3")
    return p

REGIONS = [
    ("overworld", ("2e584a","42734e","648c53","81a95f","a8be70"),("364a50","345d70","4e8290","6c9da0"),"b57b54","d1a676","eed092"),
    ("copperwood", ("583e40","715044","916044","ad794c","cf995a"),("463744","564a63","71657d","a38287"),"80654b","d09b61","e4b275"),
    ("frostmere", ("486777","66858b","8ca7a7","acc0bc","d4d7c7"),("35455e","486981","668da2","92b9bb"),"73828a","a9ab96","d4c9a8"),
    ("sunfall", ("583749","744356","93505c","a66064","cd7972"),("3a3049","4e3d64","775879","b37e9b"),"765850","b48365","dca785"),
]
def walk_line(a,b):
    count=max(abs(a[0]-b[0]),abs(a[1]-b[1]))
    return [(round(a[0]+(b[0]-a[0])*i/count),round(a[1]+(b[1]-a[1])*i/count)) for i in range(count+1)] if count else [a]

def make_map(index, region):
    name,grass,water,dirt,path,light=region
    rng=random.Random(8431+index)
    terrain=[list("g"*W) for _ in range(H)]
    # The two road loops cross the river on walkable bridges.
    for y in range(H):
        river=86+round(6*math.sin(y/10+index)+3*math.sin(y/5))
        for x in range(W):
            if min(x,y,W-1-x,H-1-y)<3 or x>123-round(7*math.sin(y/12)**2) or abs(x-river)<3:
                terrain[y][x]="w"
    lake_x,lake_y,lake_w,lake_h=[(46,47,9,6),(15,49,6,12),(52,62,12,10),(108,46,9,6)][index]
    for y in range(lake_y-lake_h,lake_y+lake_h+1):
        for x in range(lake_x-lake_w,lake_x+lake_w+1):
            if ((x-lake_x)/lake_w)**2+((y-lake_y)/lake_h)**2 < 1:
                terrain[y][x]="w"
    west,east,low=[(31,106,64),(24,112,59),(37,105,69),(28,101,57)][index]
    roads=[
        [(64,19),(64,25),(61,35),(63,48),(63,low),(67,78),(64,90)],
        [(11,28),(west,25),(48,27),(64,25),(77,27),(96,26),(116,30)],
        [(13,65),(west-5,low-2),(42,low),(63,low),(77,low-4),(97,low-2),(115,68)],
        [(west-3,12),(west,25),(west+3,43),(west-5,low-2),(29,87)],
        [(111,12),(east,22),(east+3,38),(east+2,51),(115,68),(105,87)],
    ]
    road_points=set()
    for road in roads:
        for a,b in zip(road,road[1:]):
            road_points.update(walk_line(a,b))
    for x,y in road_points:
        for dx,dy in ((0,0),(0,1),(0,-1),(1,0),(-1,0)):
            xx,yy=x+dx,y+dy
            terrain[yy][xx]="b" if terrain[yy][xx] in "wb" else "p"

    tree=Raster(12,12); tree.box(5,8,3,4,grass[0])
    tree.shape([(1,8),(2,4),(5,1),(8,1),(10,4),(11,8),(9,10),(3,10)],grass[1])
    tree.poly([(2,6),(5,2),(8,2),(9,6),(7,8),(3,8)],grass[3])
    tree.box(4,3,3,1,grass[4]); tree.box(3,6,2,1,grass[2]); tree.box(7,7,2,1,grass[2])
    rock=Raster(12,12)
    rock.shape([(1,9),(2,5),(6,3),(9,4),(11,8),(9,10),(3,10)],STONE[1])
    rock.poly([(3,6),(6,4),(8,5),(8,7),(4,7)],STONE[2])
    rock.box(4,5,3,1,STONE[3])
    moss=Raster.load(SOURCE/"overworld.png")
    swatches=[]
    for variation in range(13):
        patch=Raster(12,12)
        base=bytes.fromhex(grass[2])
        for yy in range(12):
            for xx in range(12):
                pigment=moss.sample(54+variation*16+xx,143+(variation%3)*11+yy)
                shade=(sum(pigment[:3])//41-8)*4
                if variation in (6,11): shade+=6
                patch.pixel(xx,yy,tuple(max(0,min(255,c+shade)) for c in base)+(255,))
        swatches.append(patch)
    groves=[(15,14,9),(43,11,8),(22,43,11),(48,78,9),(72,43,8),(101,47,8),(116,16,6),(104,80,10),(22,81,8),(72,11,6)]
    for y in range(4,H-4):
        for x in range(4,W-4):
            if terrain[y][x]!="g" or (50<x<77 and 7<y<24):
                continue
            thicket=any((x-a)**2+(y-b)**2 < r*r for a,b,r in groves)
            if rng.random() < (.51 if thicket else .037):
                terrain[y][x]="t"
            elif rng.random() < .025:
                terrain[y][x]="r"
    # Six buildings and ruins punctuate each road network.
    for x,y in [(15,24),(41,30),(43,60),(99,29),(104,66),(28,74)]:
        for yy in range(y-1,y+2):
            for xx in range(x-1,x+2):
                terrain[yy][xx]="h"
    for y in range(9,19):
        for x in range(57,72):
            terrain[y][x]="c"
    for x in (59,69):
        terrain[21][x]="r"

    # Check bridges and connected traversable area whenever the source layouts change.
    reachable={(64,20)}
    queue=deque(reachable)
    while queue:
        x,y=queue.popleft()
        for ax,ay in [(x-1,y),(x+1,y),(x,y-1),(x,y+1)]:
            if 0<=ax<W and 0<=ay<H and terrain[ay][ax] in "gpb" and (ax,ay) not in reachable:
                reachable.add((ax,ay))
                queue.append((ax,ay))
    assert len(reachable)>7000 and (110,65) in reachable, f"{name} roads are disconnected"

    p=Raster(W*TILE,H*TILE)
    garden_colors = [
        ("d9a3a1","f0c6aa","e9d48c"), ("c27962","e6ab71","f1c58b"),
        ("9eaabd","d4d4d1","d6e7e7"), ("be81a4","e5a688","eed1a3"),
    ][index]
    for y,row in enumerate(terrain):
        for x,k in enumerate(row):
            xx,yy=x*TILE,y*TILE
            variation=(x*73+y*29+x*y*11)%13
            if k=="w":
                edge=any(terrain[j][i]!="w" for i,j in [(x-1,y),(x+1,y),(x,y-1),(x,y+1)] if 0<=i<W and 0<=j<H)
                p.box(xx,yy,12,12,water[1])
                if edge:
                    p.box(xx,yy,12,12,water[2])
                if variation%3==0:
                    p.box(xx+2,yy+4,5,1,water[3]); p.box(xx+6,yy+8,3,1,water[0])
                if edge and variation%2==0:
                    p.box(xx+4,yy+10,3,1,water[3]); p.box(xx+8,yy+5,2,1,water[3])
            elif k in "pb":
                p.box(xx,yy,12,12,path)
                if k=="b":
                    p.box(xx,yy,12,1,dirt); p.box(xx,yy+6,12,1,dirt); p.box(xx,yy+1,12,1,light)
                else:
                    p.box(xx+variation%7,yy+3,3,1,dirt); p.box(xx+5,yy+8,2,1,light)
                    p.box(xx+7,yy+variation%9,2,1,light)
                    if y>0 and terrain[y-1][x] not in "pb": p.box(xx,yy,12,1,dirt)
                    if y+1<H and terrain[y+1][x] not in "pb": p.box(xx,yy+11,12,1,dirt)
                    if x>0 and terrain[y][x-1] not in "pb": p.box(xx,yy,1,12,dirt)
                    if x+1<W and terrain[y][x+1] not in "pb": p.box(xx+11,yy,1,12,dirt)
            else:
                p.stamp(swatches[variation],xx,yy)
                p.box(xx+variation%8,yy+4,2,1,grass[3]); p.box(xx+4,yy+8,2,1,grass[1])
                if variation%4==0:
                    p.line(xx+2,yy+8,xx+3,yy+6,grass[1])
                    p.box(xx+3,yy+6,1,2,grass[3])
                    p.box(xx+8,yy+2,2,1,grass[4])
                if k=="t": p.stamp(tree,xx,yy)
                if k=="r": p.stamp(rock,xx,yy)
                if variation==7 and k=="g":
                    p.box(xx+7,yy+6,1,2,grass[0]); p.box(xx+7,yy+5,1,1,light)
                    p.box(xx+3,yy+7,1,1,"dfaaa3"); p.box(xx+10,yy+9,1,1,"e9d9a3")
                richness=math.sin(x*.49+y*.16)+math.cos(y*.62-x*.14)
                if k=="g" and richness>.68 and variation%3!=0:
                    for ox,oy in ((2,7),(7,4),(9,9)):
                        stem=xx+(ox+variation)%11
                        yy_flower=yy+oy
                        p.box(stem,yy_flower+1,1,2,grass[1])
                        p.box(stem+1,yy_flower+2,1,1,grass[4])
                        p.box(stem-1,yy_flower,3,1,garden_colors[(x+y+ox)%3])
                        p.box(stem,yy_flower-1,1,2,light)
    roofs=[("373d69","565f91","899bc3"),("70404e","a95852","d58b62"),("44637a","739baa","b0c2c0"),("693e61","a45e79","d58d94")]
    roof=roofs[index]
    for x,y in [(15,24),(41,30),(43,60),(99,29),(104,66),(28,74)]:
        xx,yy=x*TILE-15,y*TILE-10
        p.box(xx,yy+11,32,21,INK); p.box(xx+1,yy+11,30,19,STONE[2])
        p.shape([(xx,yy+13),(xx+15,yy),(xx+31,yy+13)],roof[1])
        p.line(xx+6,yy+10,xx+16,yy+2,roof[2]); p.box(xx+13,yy+19,6,11,INK)
        p.box(xx+4,yy+18,4,4,roof[0]); p.box(xx+23,yy+18,4,4,roof[0])
    cx,cy=57*TILE,9*TILE
    p.box(cx,cy+37,180,83,STONE[0]); p.box(cx+4,cy+37,172,79,STONE[2])
    for y in range(39,116,7):
        p.box(cx+4,cy+y,172,1,STONE[1])
        for x in range(8+(y%2)*6,170,15): p.box(cx+x,cy+y,1,7,STONE[1])
    p.box(cx+68,cy+15,44,75,INK); p.box(cx+72,cy+21,36,66,STONE[3])
    p.shape([(cx+64,cy+31),(cx+90,cy+4),(cx+116,cy+31)],roof[1])
    p.line(cx+69,cy+28,cx+90,cy+7,roof[2])
    for dx in (-12,-6,0,6,12):
        p.line(cx+90+dx,cy+20+abs(dx)//2,cx+90+dx,cy+28,roof[0])
    p.box(cx+74,cy+35,30,3,STONE[2])
    p.box(cx+74,cy+76,30,4,STONE[2])
    p.shape([(cx+83,cy+67),(cx+83,cy+53),(cx+90,cy+46),(cx+97,cy+53),(cx+97,cy+67)],roof[0])
    p.box(cx+89,cy+52,2,13,roof[2])
    p.box(cx+86,cy+58,8,2,roof[2])
    for x in (0,141):
        p.box(cx+x,cy+35,39,85,INK); p.box(cx+x+2,cy+34,35,82,STONE[1])
        p.box(cx+x+6,cy+41,24,71,STONE[2])
        p.shape([(cx+x,cy+41),(cx+x+20,cy+15),(cx+x+39,cy+41)],roof[1])
        for offset in range(23,41,4):
            span=(offset-16)//2
            p.box(cx+x+20-span,cy+offset,2*span,1,roof[0])
        p.line(cx+x+4,cy+37,cx+x+20,cy+17,roof[2]); p.box(cx+x+17,cy+56,6,15,roof[0])
        p.box(cx+x+17,cy+56,1,14,roof[2])
        for y in range(48,111,9):
            p.box(cx+x+6,cy+y,10+(y%3)*3,1,STONE[3])
            p.box(cx+x+19,cy+y+3,11,1,STONE[1])
        p.box(cx+x+3,cy+107,32,3,STONE[3])
        p.box(cx+x+2,cy+113,34,3,STONE[0])
    p.shape([(cx+74,cy+116),(cx+74,cy+96),(cx+81,cy+88),(cx+99,cy+88),(cx+106,cy+96),(cx+106,cy+116)],INK)
    p.box(cx+83,cy+96,14,18,roof[0]); p.box(cx+84,cy+100,1,14,"c69562")
    for x in (55,117):
        p.box(cx+x-2,cy+59,12,2,INK)
        p.shape([(cx+x,cy+61),(cx+x+8,cy+61),(cx+x+8,cy+79),(cx+x+4,cy+83),(cx+x,cy+79)],roof[1])
        p.box(cx+x+3,cy+66,3,8,"dbad71")
        p.box(cx+x+1,cy+68,7,2,"dbad71")
    for y in (119,123,127):
        p.box(cx+70,cy+y,40,2,STONE[1])
        p.box(cx+73,cy+y,34,1,STONE[3])
    stone_values={color(tone) for tone in STONE}
    for y in range(36,119):
        for x in range(180):
            tone=p.sample(cx+x,cy+y)
            if bytes(tone) not in stone_values:
                continue
            pigment=moss.sample(101+x*5//6,y*2//3-9)
            variance=(sum(pigment[:3])//88-4)*2
            if (x*17+y*19+x*y)%43<4:
                variance+=8
            p.pixel(cx+x,cy+y,tuple(max(0,min(255,value+variance)) for value in tone[:3])+(255,))
    for gx in (59,69):
        xx,yy=gx*TILE,21*TILE
        p.box(xx-16,yy-6,44,25,grass[1])
        p.box(xx-13,yy-4,38,1,grass[4])
        p.box(xx-13,yy+17,38,1,grass[3])
        for n in range(12):
            fx=xx-12+(n*13)%35
            fy=yy-2+(n*7)%17
            p.box(fx,fy,2,2,("e6b295","e3ca86","b68fa0")[n%3])
            p.box(fx+1,fy+2,1,2,grass[0])
        p.shape([(xx+1,yy+9),(xx+2,yy+5),(xx+5,yy+2),(xx+8,yy+5),(xx+10,yy+9)],STONE[2])
        p.box(xx+5,yy+4,2,2,water[3])
    p.save(name)
    (OUT/(name+"_terrain.txt")).write_text("\n".join("".join(row) for row in terrain), encoding="ascii")
    return p

def arena(index, region):
    _,grass,water,dirt,path,light=region
    p=Raster(320,104)
    p.box(0,0,320,104,grass[0])
    p.box(0,0,320,17,water[0]); p.box(0,9,320,11,water[1])
    for x,h in [(0,19),(32,25),(68,21),(107,27),(144,19),(177,23),(213,25),(258,22),(288,19)]:
        p.poly([(x,39),(x+21,h-12),(x+44,39)],grass[1]); p.poly([(x+10,31),(x+21,h-12),(x+27,29)],grass[2])
    scenic=Raster.load(SOURCE/"battlefield.png")
    climate=bytes.fromhex(water[2])
    for y in range(41):
        for x in range(320):
            vista=scenic.sample(x*scenic.w//320, y*108//41)
            backdrop=p.sample(x,y)
            tint=(sum(vista[:3])//45-7)*4
            colors=tuple(round(.69*v+.22*b+.09*c)+tint for v,b,c in zip(vista[:3],backdrop[:3],climate))
            p.pixel(x,y,tuple(max(0,min(255,(c//7)*7)) for c in colors)+(255,))
    p.box(0,40,320,64,path); p.box(0,40,320,4,light); p.box(0,44,320,4,dirt)
    rng=random.Random(392+index)
    accent=bytes.fromhex(path)
    for _ in range(1130):
        x,y=rng.randrange(320),rng.randrange(47,104)
        delta=rng.choice((-20,-11,-6,6,11,16))
        tone="".join(f"{max(0,min(255,v+delta)):02x}" for v in accent)
        p.box(x,y,rng.randint(1,5),1,tone)
    for y in (51,63,78,95):
        p.box(0,y,320,1,dirt)
        spacing=20 if y<75 else 26
        for x in range((y%3)*9,320,spacing):
            p.box(x,y,1,9 if y<75 else 14,dirt); p.box(x+2,y+1,4,1,light)
    for x in (10,45,93,214,262,299):
        p.box(x,31,6,15,STONE[0]); p.box(x+1,31,4,12,STONE[2]); p.box(x,31,6,2,STONE[3])
    if index in (0,3):
        wall = ("4f4c65","676581","a09aac") if index==0 else ("613c58","865674","b7798b")
        p.box(0,15,320,30,wall[0])
        p.box(0,17,320,23,wall[1])
        for y in range(16,43,5):
            p.box(0,y,320,1,wall[0])
            for x in range((y%2)*6,320,12):
                p.box(x,y,1,5,wall[0]); p.box(x+1,y+1,rng.randint(2,8),1,wall[2])
                p.box(x+5,y+3,3,1,rng.choice((wall[1],wall[0],wall[2])))
        for x in (15,78,230,296):
            p.box(x,5,12,40,STONE[0]); p.box(x+2,7,8,34,wall[2]); p.box(x+6,8,4,32,wall[1])
        p.shape([(137,44),(137,28),(145,20),(172,20),(181,28),(181,44)],wall[2])
        p.poly([(143,43),(143,29),(150,24),(168,24),(175,29),(175,43)],INK)
        for x in range(145,176,4):
            p.box(x,28,2,15,wall[0])
        for x in (57,103,206,260):
            p.shape([(x,30),(x,23),(x+4,19),(x+8,23),(x+8,30)],INK)
            p.box(x+4,23,1,6,"8ba4bf")
    else:
        for x,y in [(7,27),(36,29),(62,25),(89,28),(118,33),(174,27),(204,31),(237,26),(264,34),(293,28)]:
            p.box(x+4,y-5,3,17,dirt)
            p.poly([(x-3,y+3),(x+1,y-10),(x+6,y-16),(x+10,y-11),(x+14,y+3)],grass[0])
            p.poly([(x-1,y+2),(x+3,y-9),(x+6,y-13),(x+11,y+1)],grass[2])
            p.box(x+4,y-5,4,1,grass[4])
    for x,y in [(21,60),(68,74),(127,53),(159,91),(187,59),(222,83),(293,67)]:
        p.box(x,y,6,1,grass[2]); p.box(x+2,y-2,1,2,grass[1]); p.box(x+5,y-1,1,1,grass[4])
    p.save("arena"+str(index))

def draw_party():
    directory=SOURCE/"Party"
    layout=json.loads((directory/"layout.json").read_text(encoding="utf-8"))
    for atlas in layout:
        sheet=Raster.load(directory/(atlas["file"]+".png"))
        row_edges=atlas.get("rowEdges",[0,sheet.h//3,sheet.h*2//3,sheet.h])
        column_edges=atlas.get("columnEdges",[0,sheet.w//3,sheet.w*2//3,sheet.w])
        for row,(name,height) in enumerate(atlas["characters"]):
            samples=[]
            for column in range(3):
                bounds=(column_edges[column],row_edges[row],column_edges[column+1],row_edges[row+1])
                samples.append(pose_samples(sheet,bounds,height,name in atlas.get("mirrorSide",[]) and column==2))
            palette=trim_palette([color for pose in samples for color in pose.values()],38)
            for facing,pose in zip(DIRECTIONS,samples):
                idle=render_pose(pose,palette)
                idle.save(name+"_"+facing)
                step_pose(idle,facing).save(name+"_"+facing+"_walk")
                if facing=="side": idle.save(name)
    for name in ("sword","shield","circlet","wand"):
        for tier in range(1,5):
            poses=Raster(PARTY_WIDTH*len(DIRECTIONS)*2,PARTY_HEIGHT)
            for index,facing in enumerate(DIRECTIONS):
                for step in range(2):
                    poses.stamp(worn_gear(name,tier,facing,step!=0),PARTY_WIDTH*(2*index+step),0)
            poses.save(f"gear_{name}_{tier}")
    house_key().save("house_key")

if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--cast-only",action="store_true",help="Regenerate party poses and worn gear.")
    options=parser.parse_args()
    draw_party()
    if options.cast_only:
        raise SystemExit(0)
    for name in ("slime","beetle","bat","ghost","stag","knight","wyvern","phoenix"):
        boss=name in ("stag","knight","wyvern","phoenix")
        mid_pixel_sprite(name,48 if boss else 31,29 if boss else 19, name in ("beetle","stag")).save(name)
    for name in ("sword","shield","circlet","wand"):
        icon(name).save(name)
    for kind in ("butterfly","leaf","snow","ember"):
        for frame in range(2):
            ambience(kind,frame).save(f"air_{kind}_{frame}")
    for i,region in enumerate(REGIONS):
        world=make_map(i,region)
        arena(i,region)
        if i==0:
            # The title puts the castle on the left of the menu panel.
            title=Raster(320,180)
            title.stamp(world,-650,-103)
            title.save("arrival")
