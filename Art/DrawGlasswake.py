"""Draw Glasswake tiles and combine original illustrations with hand-authored pixel art."""
from pathlib import Path
from collections import deque
from functools import lru_cache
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

WORLD=SOURCE/"World"

@lru_cache(maxsize=None)
def atlas(name):
    return Raster.load(WORLD/(name+".png"))

def cell(sheet, column, row, cols, rows):
    return (sheet.w*column//cols,sheet.h*row//rows,sheet.w*(column+1)//cols,sheet.h*(row+1)//rows)

def resample(sheet, bounds, width, height, solid=False):
    left,top,right,bottom=bounds
    result=Raster(width,height)
    for y in range(height):
        y0=top+y*(bottom-top)//height
        y1=max(y0+1,top+(y+1)*(bottom-top)//height)
        for x in range(width):
            x0=left+x*(right-left)//width
            x1=max(x0+1,left+(x+1)*(right-left)//width)
            red=green=blue=alpha=0
            for j in range(y0,y1):
                for i in range(x0,x1):
                    r,g,b,a=sheet.sample(i,j)
                    if not solid and a<112: continue
                    weight=255 if solid else a
                    red+=r*weight; green+=g*weight; blue+=b*weight; alpha+=weight
            count=(x1-x0)*(y1-y0)
            if alpha>=count*104:
                result.pixel(x,y,(red//alpha,green//alpha,blue//alpha,255))
    return result

def cutout(sheet, bounds, width, height):
    left,top,right,bottom=bounds
    xs=[]; ys=[]
    for y in range(top,bottom):
        for x in range(left,right):
            if sheet.data[(y*sheet.w+x)*4+3]>=144:
                xs.append(x); ys.append(y)
    if not xs:
        raise ValueError(f"No opaque artwork in cell {bounds}.")
    box=(min(xs),min(ys),max(xs)+1,max(ys)+1)
    scale=min(width/(box[2]-box[0]),height/(box[3]-box[1]))
    return resample(sheet,box,max(1,round((box[2]-box[0])*scale)),max(1,round((box[3]-box[1])*scale)))

def stamp_at_feet(canvas, asset, x, y, mirror=False):
    canvas.stamp(asset,x-asset.w//2,y-asset.h,mirror)


PARTY_WIDTH, PARTY_HEIGHT = 48, 60
SOURCE_CAST_WIDTH, SOURCE_CAST_HEIGHT = 56, 70
DIRECTIONS = ("front", "back", "side")

def source_party_sprite(name):
    original=Raster.load(SOURCE/(name+".png"))
    canvas=Raster(SOURCE_CAST_WIDTH,SOURCE_CAST_HEIGHT)
    if original.w>canvas.w or original.h>canvas.h-2:
        raise ValueError(f"{name} exceeds the {canvas.w} by {canvas.h-2} source-pose area.")
    canvas.stamp(original,(canvas.w-original.w)//2,canvas.h-original.h-2)
    canvas.save(name)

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
    textures=atlas("terrain")
    ground_xy=[(0,0),(0,1),(1,1),(2,1)][index]
    road_xy=[(1,0),(1,2),(0,2),(0,2)][index]
    materials={
        "g":resample(textures,cell(textures,*ground_xy,3,3),100,100,solid=True),
        "p":resample(textures,cell(textures,*road_xy,3,3),96,96,solid=True),
        "w":resample(textures,cell(textures,2,0,3,3),88,88,solid=True),
        "b":resample(textures,cell(textures,2,2,3,3),84,84,solid=True),
        "c":resample(textures,cell(textures,0,2,3,3),88,88,solid=True),
    }
    meadow=materials["g"]
    grass_base=bytes.fromhex(grass[2])
    for y in range(meadow.h):
        for x in range(meadow.w):
            pixel=meadow.sample(x,y)
            meadow.pixel(x,y,tuple((3*c+base)//4 for c,base in zip(pixel[:3],grass_base))+(255,))
    props=atlas("props")
    tree_xy=[(2,0),(0,1),(1,1),(2,1)][index]
    tree=cutout(props,cell(props,*tree_xy,3,3),27,26)
    flower=cutout(props,cell(props,0,2,3,3),10,9)
    stone=cutout(props,cell(props,1,2,3,3),13,19)
    cottage=cutout(props,cell(props,1,0,3,3),36,34)
    fountain=cutout(props,cell(props,2,2,3,3),25,23)
    castle=cutout(props,cell(props,0,0,3,3),194,149)
    for y,row in enumerate(terrain):
        for x,kind in enumerate(row):
            surface=kind if kind in ("p","w","b") else "g"
            if kind=="p" and 62<=x<=66 and 19<=y<=22:
                surface="c"
            material=materials[surface]
            origin_x,origin_y=x*TILE,y*TILE
            # Mirrored repetition removes a hard seam at the texture boundary.
            for dy in range(TILE):
                wy=origin_y+dy
                cy=wy%(material.h*2)
                sy=min(cy,2*material.h-1-cy)
                for dx in range(TILE):
                    wx=origin_x+dx
                    cx=wx%(material.w*2)
                    sx=min(cx,2*material.w-1-cx)
                    pixel=material.sample(sx,sy)
                    p.pixel(wx,wy,pixel)

            # One-pixel bank and road edges keep the level readable without a tile grid.
            if kind in "wpb":
                line_color=water[3] if kind=="w" else dirt
                neighbor="w" if kind=="w" else "pb"
                if x>0 and row[x-1] not in neighbor:
                    p.line(origin_x,origin_y+1,origin_x,origin_y+TILE-2,line_color)
                if x+1<W and row[x+1] not in neighbor:
                    p.line(origin_x+TILE-1,origin_y+1,origin_x+TILE-1,origin_y+TILE-2,line_color)
                if y>0 and terrain[y-1][x] not in neighbor:
                    p.line(origin_x+1,origin_y,origin_x+TILE-2,origin_y,line_color)
                if y+1<H and terrain[y+1][x] not in neighbor:
                    p.line(origin_x+1,origin_y+TILE-1,origin_x+TILE-2,origin_y+TILE-1,line_color)

    scenery=[]
    for y,row in enumerate(terrain):
        for x,kind in enumerate(row):
            px,py=x*TILE+TILE//2,(y+1)*TILE
            variant=(x*31+y*19+x*y*13)%23
            if kind=="t":
                scenery.append((py,px,tree,variant%2==0))
            elif kind=="r" and not (y==21 and x in (59,69)):
                scenery.append((py,px,stone if variant<4 else flower,variant%2==0))
            elif kind=="g" and variant==8 and math.sin(x*.26-y*.21)>.36:
                scenery.append((py-2,px,flower,variant%2==0))
    for x,y in [(15,24),(41,30),(43,60),(99,29),(104,66),(28,74)]:
        scenery.append(((y+2)*TILE,x*TILE+6,cottage,x%2==0))
    scenery.append((19*TILE,64*TILE+6,castle,False))
    for x in (59,69):
        scenery.append((22*TILE,x*TILE+6,fountain,False))
    for py,px,asset,mirror in sorted(scenery,key=lambda placement:placement[0]):
        stamp_at_feet(p,asset,px,py,mirror)
    p.save(name)
    (OUT/(name+"_terrain.txt")).write_text("\n".join("".join(row) for row in terrain), encoding="ascii")
    return p

def arena(index):
    sheet=atlas("arenas")
    left,top,right,bottom=cell(sheet,index%2,index//2,2,2)
    bounds=(left,top+70,right,bottom-105)
    resample(sheet,bounds,480,160,solid=True).save("arena"+str(index))


CAST_ORDER=("wayfarer","lancer","healer","archer","warden","duelist","seer","hunt","sentinel")
ENEMY_ORDER=("slime","beetle","bat","ghost","stag","knight","wyvern","phoenix")
ITEM_ORDER=("sword","shield","circlet","wand")
MOTIONS=("down","up","side","attack","skill","guard","hit","fallen")

def directional_pose(name, facing):
    if facing=="down" or name not in CAST_ORDER:
        return Raster.load(OUT/(name+".png"))
    sheet=atlas("rear" if facing=="up" else "side")
    index=CAST_ORDER.index(name)
    sprite=cutout(sheet,cell(sheet,index%3,index//3,3,3),52,58)
    result=Raster(SOURCE_CAST_WIDTH,SOURCE_CAST_HEIGHT)
    stamp_at_feet(result,sprite,result.w//2,result.h-2)
    return result

def deform(source, action, frame):
    if action in ("down","up","side") and frame==0:
        return source
    target=Raster(source.w,source.h)
    center=source.w//2
    for y in range(source.h):
        for x in range(source.w):
            r,g,b,alpha=source.sample(x,y)
            if not alpha: continue
            dx=dy=0
            leg=max(0,min(1,(y-source.h*.60)/(source.h*.32)))
            upper=max(0,min(1,(source.h*.62-y)/(source.h*.5)))
            wing=-1 if x<center else 1
            if action in ("down","up","side"):
                swing=(0,1,0,-1)[frame]
                if action=="side":
                    dx=round(wing*leg*swing*4)
                    dy=-round(max(0,wing*swing)*leg*3)
                else:
                    dy=-round(max(0,wing*swing)*leg*5)
                    dx=round(wing*leg*abs(swing)*1)
                if frame in (1,3) and y<source.h*.64:
                    dx=round(upper*swing)
                    dy=-1
            elif action=="attack":
                shoulder=(0,4,-6,-2)[frame]
                weapon=(0,-7,6,2)[frame]
                dx=round(upper*shoulder)-round(leg*wing*(frame==2)*4)
                if x<center-6 and y>source.h*.23:
                    dy+=weapon
                    dx+=(-1 if frame==2 else 1)
            elif action=="skill":
                dy=-(0,3,5,2)[frame]
                dx=round((x-center)*upper*(0,.04,.09,.03)[frame])
            elif action=="guard":
                dy=round(upper*(1,5,6,3)[frame])
                dx=round(upper*(-1,-3,-4,-2)[frame])
            elif action=="hit":
                dx=round(upper*(2,7,4,1)[frame])
                dy=round(upper*(0,-2,2,1)[frame])
                if frame==1:
                    r,g,b=(r*2+255)//3,(g*2+168)//3,(b*2+176)//3
            elif action=="fallen":
                dy=round(upper*(2,4,7,10)[frame])
                r,g,b=r*3//4,g*3//4,b*3//4
            if 0<=x+dx<target.w and 0<=y+dy<target.h:
                target.pixel(x+dx,y+dy,(r,g,b,alpha))
    return target

def motion_atlas(name):
    originals={facing:directional_pose(name,facing) for facing in ("down","up","side")}
    sheet=Raster(SOURCE_CAST_WIDTH*4,SOURCE_CAST_HEIGHT*len(MOTIONS))
    for row,action in enumerate(MOTIONS):
        source=originals[action] if action in originals else originals["down"]
        for frame in range(4):
            sheet.stamp(deform(source,action,frame),frame*source.w,row*source.h)
    sheet.save("motion_"+name)

def combat_effect(kind):
    p=Raster(44,36)
    if kind in ("slash","cleave","claw"):
        edge,shine={
            "slash":("659fd4","e5f4f6"),
            "cleave":("e89750","ffe09a"),
            "claw":("b45371","ff96a0"),
        }[kind]
        offsets=(0,7) if kind=="claw" else (0,)
        for dx in offsets:
            p.poly([(4+dx,28),(14+dx,25),(28+dx,14),(38+dx,4),(34+dx,14),(24+dx,25),(13+dx,31)],edge)
            p.poly([(9+dx,28),(24+dx,20),(34+dx,9),(30+dx,17),(19+dx,27)],shine)
        p.box(11,10,2,2,shine); p.box(31,26,3,2,edge)
    elif kind=="ward":
        p.shape([(22,3),(36,8),(34,22),(22,33),(10,22),(8,8)],"477eab")
        p.poly([(22,6),(33,10),(30,22),(22,29),(13,20),(11,10)],"769bc1")
        p.poly([(22,10),(29,12),(27,22),(22,26),(16,20),(15,12)],"35577a")
        p.line(11,10,22,6,"d8eff1"); p.line(22,7,32,10,"addbe6")
    elif kind in ("pierce","volley"):
        lanes=(12,23) if kind=="volley" else (18,)
        for y in lanes:
            p.poly([(3,y),(22,y-2),(34,y-2),(40,y),(34,y+2),(22,y+2)],"ac7bcf")
            p.line(10,y,38,y,"faf1e7")
            p.line(39,y,33,y-4,"f5c975"); p.line(39,y,33,y+4,"f5c975")
    else:
        edge,shine=("75aa88","eaf0b1") if kind=="heal" else ("a45795","ffc1b2")
        for x,y in [(22,15),(8,10),(35,8),(10,26),(33,26)]:
            half=9 if x==22 else 3
            p.poly([(x,y-half),(x+2,y-2),(x+half,y),(x+2,y+2),
                    (x,y+half),(x-2,y+2),(x-half,y),(x-2,y-2)],edge)
            p.line(x,y-half+2,x,y+half-2,shine)
            p.line(x-half+2,y,x+half-2,y,shine)
    return p

def draw_party_and_enemies():
    catalog=json.loads((OUT.parent/"Catalog.json").read_text(encoding="utf-8-sig"))
    recruits=[catalog["starter"],*(entry for entry in catalog["rewards"] if entry["category"]=="Recruit")]
    for name in sorted({entry["art"] for entry in recruits if entry.get("fixedPose")}):
        source_party_sprite(name)
        motion_atlas(name)
    enemies=atlas("monsters")
    for index,name in enumerate(ENEMY_ORDER):
        # The two rows leave asymmetric gutters around the broad bosses.
        columns=[0,423,889,1335,1774] if index<4 else [0,417,830,1328,1774]
        top,bottom=(0,411) if index<4 else (411,887)
        col=index%4
        cutout(enemies,(columns[col],top,columns[col+1],bottom),
               112 if index>=4 else 82,112 if index>=4 else 68).save(name)
    extra={enemy["art"] for wave in catalog["waves"] for enemy in [*wave["encounters"],wave["boss"]]}
    for name in sorted(extra.difference(ENEMY_ORDER)):
        (OUT/(name+".png")).write_bytes((SOURCE/(name+".png")).read_bytes())
    items=atlas("items")
    for index,item in enumerate(ITEM_ORDER):
        cutout(items,cell(items,index%2,index//2,2,2),44,44).save(item)
    for effect in ("slash","cleave","claw","ward","pierce","volley","heal","omen"):
        combat_effect(effect).save("fx_"+effect)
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
    parser.add_argument("--cast-only",action="store_true",help="Regenerate party animation, monsters, equipment, and combat effects.")
    options=parser.parse_args()
    draw_party_and_enemies()
    if options.cast_only:
        raise SystemExit(0)
    for kind in ("butterfly","leaf","snow","ember"):
        for frame in range(2):
            ambience(kind,frame).save(f"air_{kind}_{frame}")
    for i,region in enumerate(REGIONS):
        world=make_map(i,region)
        arena(i)
        if i==0:
            # The title puts the castle on the left of the menu panel.
            title=Raster(320,180)
            title.stamp(world,-650,-72)
            title.save("arrival")
