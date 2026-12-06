"""Draw Glasswake's maps, sprites, and animation atlases at native pixel scale."""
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
INK = "1a1a29"
# Shared swatches sampled from the approved board's Ren, Bramble, and backdrop.
REN_NAVY, REN_BLUE, REN_CYAN = "252a48","2c4594","75bfe5"
BRAMBLE_GREEN, BLOSSOM, BRAMBLE_PINK = "4db787","f7e7be","f69d92"
BOARD_TAN = "c69f75"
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
APPROVED_SPRITES={
    # Origins also align the exact crops with the grip and baseline of existing gear.
    "wayfarer":(775,173,504,630),
    "slime":(184,143,662,662),
}
APPROVED_SUBJECT_BOUNDS={
    "wayfarer":(822,280,1194,765),
    "slime":(325,423,705,765),
}

@lru_cache(maxsize=1)
def approved_board():
    return Raster.load(SOURCE/"ApprovedOption01.png")

def approved_sprite(name):
    board=approved_board()
    left,top,width,height=APPROVED_SPRITES[name]
    x0,y0,x1,y1=APPROVED_SUBJECT_BOUNDS[name]
    sprite=Raster(width,height)
    background=bytearray(b"\1")*(width*height)
    for y in range(y0-top,y1-top):
        for x in range(x0-left,x1-left):
            pixel=board.sample(left+x,top+y)
            offset=y*width+x
            # Sample the board's tan matte without changing any retained color.
            background[offset]=max(abs(pixel[i]-tone) for i,tone in enumerate((199,159,117)))<=18
            sprite.pixel(x,y,pixel)
    perimeter=deque([(x,y) for x in range(width) for y in (0,height-1)] +
                    [(x,y) for x in (0,width-1) for y in range(1,height-1)])
    while perimeter:
        x,y=perimeter.popleft()
        index=y*width+x
        if not background[index]:
            continue
        background[index]=0
        sprite.data[index*4:index*4+4]=b"\0\0\0\0"
        perimeter.extend((nx,ny) for nx,ny in ((x-1,y),(x+1,y),(x,y-1),(x,y+1))
                         if 0<=nx<width and 0<=ny<height and background[ny*width+nx])
    return sprite

def approved_ren_unarmed(ren):
    result=Raster(ren.w,ren.h)
    result.data[:]=ren.data
    left,top,_,_=APPROVED_SPRITES["wayfarer"]
    # Knock out only the sword and hilt so equipment can occupy the original grip.
    sword_edge=((620,925),(638,929),(662,926),(678,936),(714,913))
    start=617
    for end,right in sword_edge:
        for y in range(start,end):
            for x in range(819,right):
                result.pixel(x-left,y-top,b"\0\0\0\0")
        start=end
    return result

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

def scale_sprite(sprite, width, height):
    """Move whole source colors and alpha through a pose without creating mixed pixels."""
    result=Raster(width,height)
    for y in range(height):
        for x in range(width):
            result.pixel(x,y,sprite.sample(x*sprite.w//width,y*sprite.h//height))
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


def reduce_colors(raster, step=16):
    for at in range(0,len(raster.data),4):
        if not raster.data[at+3]: continue
        for channel in range(3):
            value=raster.data[at+channel]
            raster.data[at+channel]=min(255,round(value/step)*step)
    return raster

def outlined(sprite):
    result=Raster(sprite.w+2,sprite.h+2)
    for y in range(sprite.h):
        for x in range(sprite.w):
            if sprite.sample(x,y)[3]:
                result.box(x+1,y,1,3,INK)
                result.box(x,y+1,3,1,INK)
    result.stamp(sprite,1,1)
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
    ("8f4b4b","f28b4a","fff1b3","d5a05d","ff685e"),
)

def ambience(kind, frame):
    p=Raster(7,5)
    if kind=="ripple":
        offset=frame%3
        p.box(2-offset//2,2,3+offset,1,"98c3c3")
        p.box(3+offset//2,3,2+offset//2,1,"6e98af")
    elif kind=="butterfly":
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
    ("overworld", ("284e48","377759","589370","79b17d","adca88"),("273b54","3c657a","598995","84b0aa"),"a47957",BOARD_TAN,"e5be91"),
    ("copperwood", ("533d45","745142","9b6b4f","b77d58","dda470"),("423b54","5f536c","867087","ad90a0"),"906a50","c4976d","e2b68b"),
    ("frostmere", ("3f6177","658791","8eaeb0","b5c9c5","d8ddd3"),("34465f","4a6983","6e94af","a8c6cd"),"748497","a3aab1","ccc9bc"),
    ("sunfall", ("56384c","774a57","a45d64","bb746a","dd9579"),("3c314d","553f64","805e7a","b8859b"),"7e5754","bd8c72","dbab8d"),
]

def masonry(p, x, y, w, h, colors):
    dark,shade,face,light=colors
    p.box(x,y,w,h,dark)
    p.box(x+1,y+1,w-2,h-2,face)
    p.box(x+w-5,y+2,4,h-3,shade)
    for course,row in enumerate(range(y+8,y+h-1,8)):
        p.box(x+1,row,w-2,1,shade)
        for col,offset in enumerate(range(5 if course%2 else 12,w-5,15)):
            p.box(x+offset,row-6,1,6,shade)
            if (col+course)%3 != 2:
                p.box(x+offset+2,row-5,min(5,w-5-offset),1,light)

def stone_gate(p, x, y, w, h, stone):
    arch=[(x,y+h),(x,y+11),(x+7,y+4),(x+w//2,y),
          (x+w-7,y+4),(x+w,y+11),(x+w,y+h)]
    p.shape(arch,stone[3])
    p.poly([(x+4,y+h),(x+4,y+13),(x+9,y+7),(x+w//2,y+4),
            (x+w-9,y+7),(x+w-4,y+13),(x+w-4,y+h)],stone[1])
    p.poly([(x+8,y+h),(x+8,y+15),(x+12,y+10),(x+w//2,y+8),
            (x+w-12,y+10),(x+w-8,y+15),(x+w-8,y+h)],INK)
    for rib in range(x+12,x+w-10,6):
        p.box(rib,y+16,1,h-17,stone[1])

STONE=(REN_NAVY,"45516d","758098","adb4bf")
KEEP_STONE=("263248","536378","8b9da7","c1c4af")
KEEP_STONE_SHADE=("253044","48566d","718697","a4b6b6")
KEEP_ROOF=("172f44","244e60","387b7e","76af9e")
KEEP_BRASS=("7d543f","d9a768","ffdc9a")

def keep_lancet(p, x, y, half_width, height, pane="f2b975"):
    p.shape([(x-half_width,y+height),(x-half_width,y+half_width+2),(x,y),
             (x+half_width,y+half_width+2),(x+half_width,y+height)],KEEP_STONE[3])
    p.poly([(x-half_width+2,y+height-2),(x-half_width+2,y+half_width+2),(x,y+4),
            (x+half_width-2,y+half_width+2),(x+half_width-2,y+height-2)],INK)
    p.box(x-1,y+half_width+2,2,height-half_width-4,pane)
    p.box(x-half_width-2,y+height,half_width*2+5,2,KEEP_STONE[1])
    p.box(x-half_width-1,y+height,half_width*2+3,1,KEEP_STONE[3])

def keep_roof(p, x, top, width, height):
    half=width//2
    bottom=top+height
    p.shape([(x,top),(x+6,top+height//3),(x+half-5,bottom-7),(x+half,bottom),
             (x-half,bottom),(x-half+5,bottom-7),(x-6,top+height//3)],KEEP_ROOF[1])
    p.poly([(x,top+3),(x-5,top+height//3+2),(x-half+3,bottom-2),(x-7,bottom-2)],KEEP_ROOF[2])
    p.poly([(x,top+6),(x+5,top+height//3+4),(x+half-4,bottom-2),(x+7,bottom-2)],KEEP_ROOF[0])
    for row in range(top+13,bottom-1,6):
        span=max(3,(half-3)*(row-top)//height)
        p.line(x-span,row,x-2,row,KEEP_ROOF[1])
        p.line(x+4,row,x+span,row,KEEP_ROOF[1])
    p.line(x-1,top+3,x-6,top+height//3+2,KEEP_ROOF[3])
    p.line(x-6,top+height//3+2,x-half+6,bottom-7,KEEP_ROOF[3])
    p.box(x-half+1,bottom,width-1,2,KEEP_ROOF[0])
    p.box(x-half+2,bottom-1,width-3,1,KEEP_ROOF[2])
    p.box(x-1,top-6,3,8,KEEP_BRASS[1])
    p.box(x-2,top-4,5,2,KEEP_BRASS[2])

def keep_banner(p, x, y):
    p.shape([(x-7,y),(x+7,y),(x+6,y+24),(x,y+32),(x-6,y+24)],KEEP_ROOF[1])
    p.line(x-5,y+2,x-5,y+22,KEEP_ROOF[3])
    p.line(x+5,y+2,x+5,y+22,KEEP_ROOF[0])
    p.box(x-9,y-1,19,2,KEEP_BRASS[0])
    p.box(x-7,y-1,15,1,KEEP_BRASS[1])
    p.poly([(x,y+7),(x+4,y+13),(x,y+19),(x-4,y+13)],KEEP_BRASS[1])
    p.line(x,y+9,x,y+15,KEEP_BRASS[2])

def keep_gate(p, x, y, width, height):
    stone_gate(p,x,y,width,height,KEEP_STONE)
    center=x+width//2
    for side in (-1,1):
        pillar=center+side*(width//2+4)
        p.box(pillar-2,y+13,5,height-13,KEEP_STONE[1])
        p.box(pillar-1,y+13,2,height-13,KEEP_STONE[3])
        p.box(pillar-4,y+22,9,3,KEEP_BRASS[0])
        p.box(pillar-2,y+17,5,6,KEEP_BRASS[1])
        p.box(pillar,y+17,2,4,KEEP_BRASS[2])
    p.poly([(center,y-3),(center+4,y+2),(center,y+7),(center-4,y+2)],KEEP_BRASS[1])
    p.box(center-1,y,2,3,KEEP_BRASS[2])

def opening_keep():
    p=Raster(204,183)
    masonry(p,20,97,164,80,KEEP_STONE_SHADE)
    for x in range(23,182,15):
        p.box(x,91,9,10,KEEP_STONE_SHADE[0])
        p.box(x+1,92,7,6,KEEP_STONE_SHADE[2])
        p.box(x+1,92,7,1,KEEP_STONE_SHADE[3])

    # The bell tower rises behind the gatehouse and ends in a narrow copper spire.
    masonry(p,77,45,51,102,KEEP_STONE_SHADE)
    keep_roof(p,102,9,65,45)
    p.box(81,56,42,3,KEEP_STONE[3])
    keep_lancet(p,102,65,10,22,"9ce7db")
    for center in (54,150):
        masonry(p,center-15,71,30,83,KEEP_STONE_SHADE)
        keep_roof(p,center,42,38,38)
        keep_lancet(p,center,85,5,16)

    # Angle the sides of the bastions into shadow to keep the footprint readable.
    for center in (30,174):
        x=center-21
        p.shape([(x,106),(x+8,97),(x+36,97),(x+42,107),
                 (x+42,168),(x+36,178),(x+8,178),(x,168)],KEEP_STONE_SHADE[1])
        masonry(p,x+7,103,29,74,KEEP_STONE)
        p.line(x+1,113,x+1,167,KEEP_STONE_SHADE[3])
        p.box(x+4,106,34,3,KEEP_STONE[3])
        keep_roof(p,center,58,52,43)
        keep_lancet(p,center,118,6,17)
        p.box(x+4,165,34,3,KEEP_STONE[1])
        p.box(x+5,166,32,1,KEEP_STONE[3])

    masonry(p,58,105,89,73,KEEP_STONE)
    p.shape([(53,117),(53,111),(68,103),(77,101),(92,93),(102,89),
             (113,93),(128,101),(137,103),(152,111),(152,117)],KEEP_ROOF[1])
    p.line(54,112,102,90,KEEP_ROOF[3])
    p.line(102,91,149,112,KEEP_ROOF[2])
    p.box(61,117,83,2,KEEP_STONE[3])
    keep_banner(p,65,126)
    keep_banner(p,139,126)
    keep_gate(p,81,135,42,42)
    p.box(12,178,180,3,KEEP_STONE[0])
    p.box(12,181,180,2,KEEP_STONE[1])
    p.box(76,178,52,2,KEEP_STONE[3])
    p.box(72,181,60,2,KEEP_STONE[3])
    return p

def castle_sprite(region):
    roof=region[2]
    p=Raster(194,149)
    masonry(p,35,46,122,97,STONE)
    for x in range(36,154,12):
        p.box(x,42,8,9,STONE[0]); p.box(x+1,43,6,5,STONE[3])
    for x,y,w in ((10,52,41),(144,52,41),(62,22,68)):
        masonry(p,x,y,w,144-y,STONE)
        p.shape([(x-4,y+4),(x+5,y-8),(x+w//2,y-21),(x+w-2,y-5),(x+w+4,y+4)],roof[1])
        ridge=x+w//2
        p.poly([(ridge,y-18),(ridge+2,y-9),(x+w-1,y-1),(x+w+2,y+3),(ridge,y+3)],roof[0])
        p.line(x,y,ridge,y-19,roof[3]); p.box(x+2,y+2,w-3,2,roof[0])
        p.box(x+6,y+5,w-13,2,STONE[3])
        p.shape([(ridge-4,y+29),(ridge-4,y+20),(ridge,y+15),(ridge+4,y+20),(ridge+4,y+29)],STONE[1])
        p.box(ridge-2,y+21,5,8,INK); p.box(ridge-1,y+22,2,5,"efb47b")
        p.box(ridge-5,y+29,11,2,STONE[3])
    stone_gate(p,73,104,48,38,STONE)
    for x in (57,127):
        p.shape([(x,80),(x+9,80),(x+9,104),(x+4,110),(x,104)],roof[2])
        p.line(x+4,83,x+4,99,"f8c97a")
        p.line(x+2,91,x+6,91,"f8c97a")
    p.box(66,142,62,3,STONE[1]); p.box(63,146,68,2,STONE[3])
    return p

def field_props(region):
    grass,water,dirt,path,light=region[1:]
    tree=Raster(25,26)
    tree.shape([(10,15),(15,15),(15,24),(10,24)],dirt)
    tree.shape([(2,15),(4,10),(7,9),(8,5),(14,3),(18,6),(20,9),(23,12),(23,18),
                (19,21),(12,20),(5,21),(2,18)],grass[1])
    tree.poly([(4,14),(8,8),(14,5),(18,8),(21,13),(19,17),(12,16),(6,17)],grass[2])
    tree.box(7,9,5,2,grass[3]); tree.box(10,8,4,1,grass[3]); tree.box(15,12,4,2,grass[3])
    tree.box(7,17,4,2,grass[1]); tree.box(17,16,4,2,grass[1]); tree.box(11,5,3,1,grass[4])
    flower=Raster(8,8)
    flower.box(3,3,1,4,grass[0]); flower.box(4,5,2,1,grass[1])
    flower.box(2,2,3,2,BLOSSOM); flower.box(3,1,1,3,light)
    stone=Raster(12,12)
    stone.shape([(1,9),(2,5),(5,3),(9,4),(11,8),(9,10),(3,10)],STONE[2])
    stone.box(4,5,4,1,STONE[3]); stone.box(3,9,6,1,STONE[1])
    cottage=Raster(36,34)
    masonry(cottage,4,14,29,19,(INK,"714f45","bb9065","dcb387"))
    cottage.shape([(1,16),(8,7),(12,5),(25,5),(33,13),(35,17)],dirt)
    cottage.box(10,8,15,2,path); cottage.box(5,15,25,2,light)
    cottage.box(13,22,10,10,INK); cottage.box(15,23,6,9,"694839")
    cottage.box(19,27,2,1,light); cottage.box(6,22,4,4,"f7be77")
    fountain=Raster(24,20)
    fountain.shape([(1,13),(4,10),(19,10),(22,13),(21,17),(17,19),(5,19),(2,17)],STONE[2])
    fountain.box(5,13,14,3,water[2]); fountain.box(10,4,3,10,STONE[3]); fountain.box(7,6,9,2,water[3])
    return tree,flower,stone,cottage,fountain
def walk_line(a,b):
    count=max(abs(a[0]-b[0]),abs(a[1]-b[1]))
    return [(round(a[0]+(b[0]-a[0])*i/count),round(a[1]+(b[1]-a[1])*i/count)) for i in range(count+1)] if count else [a]

def terrain_border(p,px,py,edges,tones):
    top,right,bottom,left=edges
    nw,ne,se,sw=(3 if pair[0] and pair[1] else 0 for pair in ((top,left),(top,right),(bottom,right),(bottom,left)))
    last=TILE-1
    p.poly([(px+nw,py),(px+last-ne,py),(px+last,py+ne),(px+last,py+last-se),
            (px+last-se,py+last),(px+sw,py+last),(px,py+last-sw),(px,py+nw)],tones[0])
    for active,(x,y,a,b) in zip(edges,((nw,0,last-ne,0),(last,ne,last,last-se),(sw,last,last-se,last),(0,nw,0,last-sw))):
        if active:
            p.line(px+x,py+y,px+a,py+b,tones[1])
    for radius,(x,y,a,b) in zip((nw,ne,se,sw),((nw,0,0,nw),(last-ne,0,last,ne),
                         (last,last-se,last-se,last),(sw,last,0,last-sw))):
        if radius:
            p.line(px+x,py+y,px+a,py+b,tones[1])

def make_map(index, region, wave=None, review_art=None):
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
        [(11,28),(west,25),(48,27),(64,25),(74,27),(99,27),(116,30)],
        [(13,65),(west-5,low-2),(42,low),(63,low),(74,low-3),(100,low-3),(115,68)],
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

    # Give river crossings a continuous three-tile deck even beside a curved bank.
    for crossing in (27,low-3):
        water_columns=[x for y in range(crossing-1,crossing+2) for x in range(75,100)
                       if terrain[y][x] in "wb"]
        if water_columns:
            left,right=min(water_columns),max(water_columns)
            for y in range(crossing-1,crossing+2):
                for x in range(left,right+1):
                    terrain[y][x]="b"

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
    houses=[(site["x"],site["y"]) for site in wave["houses"]] if wave else []
    specials=[(site["x"],site["y"]) for site in wave["specials"]] if wave else []
    for x,y in houses:
        for yy in range(y-1,y+2):
            for xx in range(x-1,x+2):
                terrain[yy][xx]="g"
        for yy in range(y+2,y+5):
            if terrain[yy][x]!="w":
                terrain[yy][x]="p"
    for x,y in specials:
        if terrain[y][x] in "tr":
            terrain[y][x]="g"
    for y in range(9,19):
        for x in range(57,72):
            terrain[y][x]="c"
    for x in (59,69):
        terrain[21][x]="f"

    # Check bridges and connected traversable area whenever the source layouts change.
    reachable={(64,20)}
    queue=deque(reachable)
    while queue:
        x,y=queue.popleft()
        for ax,ay in [(x-1,y),(x+1,y),(x,y-1),(x,y+1)]:
            if 0<=ax<W and 0<=ay<H and terrain[ay][ax] in "gpbr" and (ax,ay) not in reachable:
                reachable.add((ax,ay))
                queue.append((ax,ay))
    assert len(reachable)>7000 and (110,65) in reachable, f"{name} roads are disconnected"
    assert all((x,y+2) in reachable for x,y in houses), f"{name} has an unreachable house"
    assert all(location in reachable for location in specials), f"{name} has an unreachable field encounter"
    assert not wave or all((site["x"],site["y"]) in reachable for site in wave.get("supplies", [])), f"{name} has an unreachable supply"

    p=Raster(W*TILE,H*TILE)
    p.box(0,0,p.w,p.h,grass[2])
    for _ in range(270):
        x,y=rng.randrange(p.w),rng.randrange(p.h)
        w,h=rng.randrange(13,63),rng.randrange(8,31)
        tone=rng.choice((grass[1],grass[2],grass[3]))
        p.poly([(x,y+h//2),(x+w//5,y+2),(x+3*w//5,y),(x+w,y+h//3),
                (x+4*w//5,y+h),(x+w//4,y+h)],tone)
    tree,flower,stone,cottage,fountain=field_props(region)
    castle=opening_keep() if index==0 else castle_sprite(region)
    if review_art:
        tree, castle = review_art
    for y,row in enumerate(terrain):
        for x,kind in enumerate(row):
            px,py=x*TILE,y*TILE
            variant=(43*x+67*y+19*x*y)%23
            if kind in "wpb":
                neighbor="wb" if kind=="w" else "pb"
                edges=(y>0 and terrain[y-1][x] not in neighbor,x+1<W and row[x+1] not in neighbor,
                       y+1<H and terrain[y+1][x] not in neighbor,x>0 and row[x-1] not in neighbor)
                terrain_border(p,px,py,edges,(water[1],water[2]) if kind=="w" else (path,dirt))
                if kind=="w":
                    if variant%3!=0: p.box(px+3,py+3+variant%5,3+variant%5,1,water[2])
                    if variant<4: p.box(px+5,py+8,4,1,water[3])
                elif kind=="b":
                    above_bridge=y>0 and terrain[y-1][x]=="b"
                    below_bridge=y+1<H and terrain[y+1][x]=="b"
                    for offset in (2,6,10):
                        p.box(px,py+offset,TILE,1,dirt)
                        p.box(px+(x+offset)%3,py+offset+1,9,1,light)
                    if not above_bridge:
                        p.box(px,py,TILE,2,dirt)
                        p.box(px+1,py+1,TILE-2,1,light)
                    if not below_bridge:
                        p.box(px,py+TILE-2,TILE,2,dirt)
                        p.box(px+1,py+TILE-2,TILE-2,1,light)
                elif 62<=x<=66 and 19<=y<=22:
                    p.box(px+1,py+1,TILE-2,TILE-2,STONE[1])
                    p.box(px+2,py+2,TILE-4,TILE-4,STONE[2])
                    p.box(px+3,py+2,5,1,STONE[3])
                elif variant<12:
                    p.box(px+3,py+4+variant%4,2+variant%5,1,light)
            elif variant<7:
                xx,yy=px+2+variant%6,py+2+variant%7
                p.box(xx,yy,1,3,grass[0]); p.box(xx+1,yy+2,2,1,grass[1])
                p.box(xx+2,yy+1,1,1,grass[3])
    scenery=[]
    for y,row in enumerate(terrain):
        for x,kind in enumerate(row):
            px,py=x*TILE+TILE//2,(y+1)*TILE
            variant=(x*31+y*19+x*y*13)%23
            if kind=="t":
                scenery.append((py,px,tree,variant%2==0))
            elif kind=="r":
                scenery.append((py,px,stone if variant<4 else flower,variant%2==0))
            elif kind=="g" and variant==8 and math.sin(x*.26-y*.21)>.36:
                scenery.append((py-2,px,flower,variant%2==0))
    scenery.append((19*TILE,64*TILE+6,castle,False))
    for x in (59,69):
        scenery.append((22*TILE,x*TILE+6,fountain,False))
    for py,px,asset,mirror in sorted(scenery,key=lambda placement:placement[0]):
        stamp_at_feet(p,asset,px,py,mirror)
    if review_art:
        p.save("review_castle_green")
        return
    p.save(name)
    (OUT/(name+"_terrain.txt")).write_text("\n".join("".join(row) for row in terrain), encoding="ascii")
    cottage.save("field_cottage_" + name)

def opening_title():
    p=Raster(320,180)
    for top,bottom,tone in ((0,24,"243b58"),(24,44,"335671"),(44,64,"467d8a"),(64,98,"73a69d")):
        p.box(0,top,320,bottom-top,tone)
    for x,y,width in ((26,21,26),(105,34,23),(149,17,44),(226,26,40),(287,36,23)):
        p.poly([(x,y+5),(x+width//4,y+2),(x+width//2,y),(x+width-5,y+3),
                (x+width,y+6),(x+4,y+7)],"90b4a8")
        p.line(x+4,y+6,x+width-3,y+6,"6b979b")
    p.poly([(0,80),(24,61),(39,65),(57,49),(78,63),(97,61),(125,76),(145,60),
            (162,65),(184,53),(211,69),(235,52),(270,73),(300,60),(319,72),
            (319,127),(0,127)],"507b81")
    p.poly([(0,93),(25,76),(56,86),(72,78),(112,90),(160,76),(180,86),
            (215,72),(252,85),(275,77),(319,94),(319,143),(0,143)],"416c6e")
    p.box(0,114,320,66,"377759")
    p.poly([(0,126),(24,121),(60,127),(104,118),(147,125),(170,117),(225,123),
            (254,118),(319,126),(319,179),(0,179)],"589370")
    p.poly([(77,145),(98,145),(97,151),(128,179),(48,179),(75,152)],"7e6659")
    p.poly([(79,145),(95,145),(94,152),(119,179),(54,179),(78,152)],"ab8b70")
    for row,left,right in ((157,77,99),(166,69,106),(177,62,116)):
        p.line(left,row,right,row,"d4b68a")
    tree=field_props(REGIONS[0])[0]
    for x,y in ((10,121),(27,132),(151,129),(179,120),(186,147),(207,128),(243,149),(286,115),(309,134)):
        stamp_at_feet(p,tree,x,y,x%2==0)
    stamp_at_feet(p,scale_sprite(opening_keep(),154,138),87,151)
    for x,y in ((9,174),(24,155),(146,172),(177,174),(229,172),(290,167)):
        stamp_at_feet(p,tree,x,y,x%2==0)
    p.save("arrival")

def house_art():
    room=Raster(240,160)
    room.box(0,0,240,160,"242033")
    room.box(12,17,216,139,"4b3643")
    room.box(22,30,196,116,"9b684e")
    for row in range(31,146,7):
        room.box(23,row,194,1,"794e43")
        for x in range(24+(row%3)*9,216,37):
            room.box(x,row,1,6,"794e43")
            room.box(x+2,row+2,12,1,"ad7e5b")
    room.box(19,17,202,4,"cf9b66"); room.box(18,21,4,123,"63434a"); room.box(218,21,4,123,"63434a")
    room.box(105,145,30,10,"d3a477"); room.box(108,147,24,6,"aa7454")
    room.box(90,67,60,50,"674552"); room.box(93,70,54,44,"a05e61")
    room.box(97,74,46,36,"b3756b")
    for x in (42,168):
        room.box(x,30,25,11,"593847"); room.box(x+1,30,23,3,"c08a58")
        room.box(x+3,32,4,4,"f1bf82"); room.box(x+13,34,9,3,"729499")
    room.save("house_interior")
    for opened in (False,True):
        chest=Raster(24,22)
        chest.shape([(3,8),(20,8),(22,12),(22,18),(2,18),(2,12)],"a36742")
        if opened:
            chest.shape([(4,5),(19,5),(21,11),(20,13),(3,13),(2,10)],"714044")
            chest.box(5,9,14,4,"2a2334")
        else:
            chest.shape([(4,5),(19,5),(21,10),(2,10)],"cb8a4f")
        chest.box(5,12,14,1,"f3bd6f"); chest.box(10,10,4,5,"f6d17f")
        chest.box(11,12,2,2,"634138")
        chest.save("chest_open" if opened else "chest_closed")
    marker=Raster(24,13)
    marker.shape([(6,2),(17,2),(22,5),(22,8),(17,10),(6,10),(1,8),(1,5)],"935460")
    marker.box(7,3,10,1,"e4a36d"); marker.box(6,8,12,1,"e4a36d")
    marker.save("elite_marker")

def arena(index):
    _,grass,water,dirt,path,light=REGIONS[index]
    p=Raster(320,104)
    p.box(0,0,320,104,grass[0])
    p.box(0,0,320,31,water[2])
    p.box(0,16,320,22,water[3])
    for i,x in enumerate((3,39,97,146,208,266,302)):
        y=4+(i*7)%11
        p.box(x,y+2,22,2,light); p.box(x+5,y,12,2,light)
        p.box(x+2,y+4,16,1,water[3])
    p.box(0,44,320,60,path)
    for course,(row,bottom,step) in enumerate(((49,57,19),(57,68,23),(68,83,29),(83,103,36))):
        p.box(0,row,320,1,dirt)
        for col,x in enumerate(range(2+step//2*(course%2),320,step)):
            p.box(x,row+1,1,bottom-row-1,dirt)
            if (col+course)%3==0:
                p.box(x+2,row+2,min(10,step//2),1,light)
                p.box(x+4,row+3,4,1,light)
    for x,y in ((21,64),(58,91),(109,74),(244,71),(289,91)):
        p.box(x,y,5,1,grass[0]); p.box(x+1,y-2,1,2,grass[2]); p.box(x+3,y-3,1,3,grass[3])
    if index in (0,3):
        wall=KEEP_STONE if index==0 else ("392c44","5d405b","8e6779","c28c91")
        masonry(p,0,15,320,31,wall)
        for x in (19,84,223,287):
            masonry(p,x,8,14,38,KEEP_STONE_SHADE if index==0 else wall)
            p.box(x-2,8,18,3,wall[3])
            p.box(x-1,42,16,3,wall[3])
        if index==0:
            p.box(0,13,320,2,KEEP_STONE[3])
            for x in (51,106,211,268):
                keep_lancet(p,x,21,5,13,"9ce7db")
            for x in (72,244):
                keep_banner(p,x,15)
            keep_gate(p,135,18,50,27)
            p.box(128,45,65,2,KEEP_STONE[1])
            p.box(126,47,69,1,KEEP_STONE[3])
        else:
            for x in (48,102,200,258):
                p.shape([(x,33),(x,25),(x+4,21),(x+8,25),(x+8,33)],INK)
                p.box(x+4,25,1,6,water[3])
            stone_gate(p,136,20,48,24,wall)
            for x in (121,192):
                p.box(x,28,3,12,wall[1]); p.box(x-2,27,7,3,"bf714d")
                p.box(x,24,3,5,"ffb45e"); p.box(x+1,26,1,3,"fff1ac")
    else:
        tree=field_props(REGIONS[index])[0]
        # Layer larger square canopy clusters behind the foreground tree line.
        for x,y,w in ((-4,23,49),(35,25,58),(79,17,53),(116,20,52),(151,26,44),
                      (186,21,55),(229,18,42),(267,25,60)):
            p.box(x,y+8,w,43-y-8,grass[1])
            p.box(x+6,y+3,w-12,8,grass[1])
            p.box(x+13,y,w-24,4,grass[2])
        for x,ground in ((13,47),(36,50),(63,44),(91,48),(119,46),
                         (202,46),(227,49),(257,44),(285,49),(312,46)):
            stamp_at_feet(p,tree,x,ground,x%2==0)
        p.box(0,49,320,1,grass[1])
    p.save("arena"+str(index))

def local_arena(index, terrain):
    region=REGIONS[index]
    _,grass,water,dirt,path,light=region
    p=Raster(320,104)
    p.box(0,0,320,104,grass[2])
    p.box(0,0,320,39,water[2])
    p.box(0,26,320,13,water[3])
    for x,y,w in ((8,11,18),(62,6,30),(123,14,42),(192,7,26),(253,13,41)):
        p.box(x,y,w,2,light)
        p.box(x+4,y-2,w-9,3,light)
    p.poly([(-5,39),(28,29),(58,27),(90,34),(123,26),(158,28),(194,33),
            (228,25),(258,26),(291,29),(322,37),(322,49),(0,49)],grass[1])
    p.poly([(0,63),(42,56),(99,54),(149,62),(197,54),(232,55),(280,62),(320,56),
            (320,77),(263,81),(211,76),(163,78),(106,76),(49,83),(0,76)],grass[3])
    tree,_,stone,_,_=field_props(region)
    if terrain=="grove":
        p.box(0,30,320,19,grass[1])
        for i,x in enumerate(range(9,330,22)):
            stamp_at_feet(p,tree,x,47+(i*5)%12,i%2==0)
        for x,y in ((9,75),(32,93),(269,88),(299,70)):
            stamp_at_feet(p,tree,x,y)
    elif terrain=="road":
        p.poly([(102,37),(145,37),(170,51),(221,64),(320,72),(320,98),
                (215,89),(151,69),(124,52),(107,40)],dirt)
        p.poly([(110,38),(143,38),(166,54),(219,67),(319,76),(319,94),(216,86),
                (154,66),(127,50)],path)
        for x,y in ((41,64),(72,78),(199,62),(266,76),(296,96)):
            stamp_at_feet(p,stone,x,y)
    elif terrain=="riverside":
        p.poly([(0,41),(58,42),(119,49),(174,44),(238,39),(319,42),(319,64),
                (273,68),(231,65),(181,70),(126,68),(70,62),(0,69)],water[1])
        for x,y,w in ((5,55,45),(66,57,13),(95,53,28),(142,60,46),(188,55,28),(239,50,40),(271,59,33)):
            p.box(x,y,w,2,water[2]); p.box(x+4,y+3,max(6,w//2),1,water[3])
        for x,y in ((5,73),(32,67),(58,68),(103,69),(161,75),(214,72),(282,72),(314,69)):
            p.line(x,y,x-2,y-6,grass[0]); p.line(x+2,y,x+3,y-4,grass[1])
    else:
        for x,y in ((25,48),(88,43),(224,42),(297,48)):
            stamp_at_feet(p,tree,x,y)
        for x,y in ((32,69),(56,88),(144,93),(245,75),(290,89)):
            p.box(x,y,5,1,grass[1])
            p.box(x+1,y-2,1,2,light); p.box(x+4,y-4,1,4,light)
    for x,y in ((24,100),(94,96),(179,85),(277,99)):
        p.box(x,y,6,1,grass[1]); p.box(x+1,y-2,1,2,grass[0]); p.box(x+4,y-4,1,4,grass[3])
    p.save(f"arena{index}_{terrain}")

def touch_controls():
    for name,outer,inner in (("touch_ring",29,27),("touch_thumb",27,0)):
        sprite=Raster(60,60)
        for y in range(sprite.h):
            for x in range(sprite.w):
                d=(x-29.5)**2+(y-29.5)**2
                if inner*inner<=d<=outer*outer:
                    sprite.box(x,y,1,1,"ffffff")
        sprite.save(name)

def gold_coin():
    coin=Raster(16,16)
    coin.shape([(5,2),(10,2),(13,5),(13,10),(10,13),(5,13),(2,10),(2,5)],"b87636")
    coin.shape([(5,3),(10,3),(12,5),(12,9),(10,11),(5,11),(3,9),(3,5)],"e8af56")
    coin.box(5,4,5,1,"fff1b7")
    coin.box(7,5,2,5,"ffda76"); coin.box(6,7,4,1,"8d562f")
    coin.save("gold_coin")


CAST = {
    # Headpiece, hair or metal, clothes, shade, highlight, signature weapon.
    "lancer":   ("tail","a57955","b65362","552e4a","edb97c","lance"),
    "healer":   ("veil","e8d8c0","eee2cf","6d6582","f6cbb1","moon"),
    "archer":   ("hood","527656","4f8967","2a514c","b4c780","bow"),
    "warden":   ("helm","3d7664","48775e","2a4846","deb377","mace"),
    "duelist":  ("plume","9e4b72","a65071","4b334f","df9393","sword"),
    "seer":     ("hat","665980","7566a1","3c314e","e9b979","sun"),
    "hunt":     ("hood","b7ccc7","598f96","2d536a","9bd3d0","bow"),
    "sentinel": ("horns","a17c63","a57f54","514051","f4d5a1","axe"),
}
CREATURES = {
    "pip": ("slime",BRAMBLE_GREEN,"28675e","b9d28a"),
    "shooth": ("stump","a97147","684434","96c365"),
    "wispwing": ("moth","9e78be","554077","ffd383"),
    "rumble": ("stone","939ab9","4f577b","ded5c4"),
    "button": ("shroom","d26781","6e415d","ffe4b8"),
    "tinder": ("lynx","df8854","883e4a","ffc769"),
    "rill": ("fox","699ab2","3a6589","c8f1da"),
    "flint": ("ram","c5bda7","77718b","fff2bf"),
    "sunbird": ("bird","dd8b52","954957","fff1aa"),
}
ITEM_ORDER=("sword","shield","circlet","wand")
MOTIONS=("down","up","side","attack","skill","guard","hit","fallen","idle")
FRAME_COUNT=8
ACTOR_WIDTH, ACTOR_HEIGHT=28,35
SKIN, SKIN_SHADE, BOOT = "f3b680","ce8863","593a3a"

def pose_layout(action, frame):
    step=(0,2,3,1,0,-2,-3,-1)[frame] if action in MOTIONS[:3] else 0
    if action in MOTIONS[:3]:
        return (0, (0,-1,-2,-1,0,-1,-2,-1)[frame], step)
    if action=="idle":
        return (0,-1 if frame in (2,3) else 0,0)
    shift,sink={
        "attack": ((0,2,-4,-1),(1,2,-1,1)),
        "skill": ((0,1,-2,0),(0,1,-3,0)),
        "guard": ((0,0,-1,0),(0,2,3,1)),
        "hit": ((0,3,2,0),(0,-1,1,0)),
        "fallen": ((0,0,0,0),(4,7,11,11)),
    }[action]
    return shift[frame%4],sink[frame%4],0

def weapon(p, kind, hand, tip, accent):
    x,y=hand
    tx,ty=tip
    p.line(x,y,tx,ty,INK)
    p.line(x+1,y,tx+1,ty,"916142")
    if kind=="bow":
        p.line(tx,ty,tx-3,ty+3,accent)
        p.line(tx-3,ty+3,tx-3,ty+7,accent)
        p.line(tx-3,ty+7,tx,ty+10,accent)
        p.line(tx,ty,tx,ty+10,"dfc99f")
    elif kind in ("moon","sun","wand","mace"):
        p.box(tx-2,ty-1,5,4,INK)
        p.box(tx-1,ty,3,2,accent)
        p.box(tx-1,ty-1,1,1,"fff3cb")
        if kind=="moon":
            p.box(tx+1,ty,2,1,INK)
    elif kind=="axe":
        p.shape([(tx,ty-1),(tx+4,ty-2),(tx+4,ty+2),(tx+2,ty+3),(tx,ty+2)],accent)
    else:
        p.line(tx,ty,x,y-1,"9fb0c4")
        p.line(tx+1,ty,x+1,y-2,"f7f5ed")
        if kind=="sword":
            p.box(x-2,y-1,5,1,accent)

def cast_head(p,x,y,kind,hair,cloth,shade,accent,side,back,blink,flap):
    # One clear face plane and a full silhouette at the same logical scale as Ren.
    left=x-8 if side else x-7
    p.shape([(left,11+y),(left,9+y),(x-5,9+y),(x-5,6+y),(x+3,6+y),
             (x+3,7+y),(x+6,7+y),(x+6,10+y),(x+8,10+y),
             (x+8,16+y),(x+6,16+y),(x+6,19+y),(x-5,19+y),
             (x-5,17+y),(left,17+y)],hair)
    p.box(x-5,8+y,7,2,cloth)
    if kind in ("tail","plume"):
        curl=x+6+flap
        p.shape([(x+4,8+y),(curl+3,8+y),(curl+4,13+y),(curl+2,13+y),
                 (curl+2,18+y),(curl-1,18+y),(x+5,14+y)],shade)
        p.box(curl,10+y,2,4,hair)
    if not back and kind not in ("helm","horns"):
        cheek=x+2 if side else x+4
        p.poly([(x-6,12+y),(cheek,12+y),(cheek,16+y),(cheek-2,18+y),
                (x-4,18+y),(x-4,17+y),(x-6,17+y)],SKIN)
        eyes=(x-5,x-1) if side else (x-4,x+2)
        for eye in eyes:
            p.box(eye,14+y,1,1 if blink else 2,INK)
        p.box(x-3 if side else x-1,16+y,2,1,SKIN_SHADE)
        p.box(cheek-1,17+y,1,1,SKIN_SHADE)
    if kind=="veil":
        p.box(x-6,9+y,10,2,cloth); p.box(x+4,12+y,2,7,cloth)
        p.box(x-5,10+y,6,1,"fff7e8")
    elif kind=="hood":
        p.box(x-6,9+y,9,2,accent); p.box(x+5,12+y,1,5,shade)
    elif kind=="hat":
        p.shape([(x-9,12+y),(x-6,11+y),(x-5,10+y),(x-4,7+y),(x-4,5+y),
                 (x,6+y),(x+3,9+y),(x+5,11+y),(x+9,11+y),(x+9,13+y),(x-9,13+y)],shade)
        p.box(x-6,11+y,12,1,accent); p.box(x-2,7+y,3,3,hair)
    elif kind in ("helm","horns"):
        p.box(x-6,10+y,11,2,accent)
        p.box(x-6,13+y,11,4,shade)
        if not back:
            p.box(x-5,14+y,8,2,INK)
            p.box(x-4,14+y,2,1,accent); p.box(x+1,14+y,2,1,accent)
        if kind=="horns":
            p.shape([(x-6,11+y),(x-9,10+y),(x-10,6+y),(x-7,7+y),(x-5,10+y)],accent)
            p.shape([(x+5,10+y),(x+7,6+y),(x+10,5+y),(x+9,9+y),(x+7,11+y)],accent)

def draw_actor(style, action, frame, gear=None, signature=True):
    p=Raster(ACTOR_WIDTH,ACTOR_HEIGHT)
    dx,dy,step=pose_layout(action,frame)
    x,y=14+dx,dy
    side=action not in ("up","down")
    back=action=="up"
    palm=(x-5,min(30,24+y+(1 if step<0 else 0)))
    if action=="attack" and frame%4==2:
        palm=(x-4,21+y)
    if action=="guard" and frame%4 in (1,2):
        palm=(x-5,19+y)
    tip=(max(2,palm[0]-3),max(3,palm[1]-12))
    if action=="attack":
        tip=((17,25),(23,11),(1,19),(3,27))[frame%4]
    elif action=="skill" and frame%4==2:
        tip=(max(2,palm[0]-3),5)
    elif back:
        tip=(x-6,11+y)

    if gear is not None:
        kind,tier=gear
        edge,base,light,_,jewel=GEAR_PALETTES[tier-1]
        if action=="fallen":
            if kind in ("sword","wand"):
                weapon(p,kind,(11,32),(4,32),light)
            elif kind=="shield":
                p.box(6,28,6,4,edge)
                p.box(7,28,3,2,base)
            else:
                p.box(20,27,4,1,light)
            return p
        if kind in ("sword","wand"):
            weapon(p,kind,palm,tip,light)
        elif kind=="shield":
            sx=x+(3 if back else -8)
            sy=min(27,20+y)
            p.shape([(sx,sy),(sx+6,sy),(sx+6,sy+6),(sx+3,sy+8),(sx,sy+6)],base)
            p.box(sx+1,sy+1,4,1,light)
            p.box(sx+2,sy+3,2,2,jewel)
        elif kind=="circlet":
            sx=x-5
            p.line(sx,11+y,sx+8,11+y,edge)
            p.line(sx+1,11+y,sx+7,11+y,light)
            p.box(sx+3,10+y,2,2,jewel)
        return p

    head,hair,cloth,shade,accent,tool=style
    if tool=="sword" and action not in ("attack", "skill", "guard"):
        tip=(max(2,palm[0]-6),min(31,palm[1]+6))
    robe=head in ("veil","hat")
    if action=="fallen":
        # A flat silhouette with the fallen sword and face facing the camera.
        p.shape([(4,27),(10,26),(17,27),(23,28),(25,30),(24,32),(5,32)],shade)
        p.box(6,28,5,3,cloth)
        p.box(18,27,5,4,hair)
        p.box(18,29,3,2,SKIN)
        p.box(18,29,1,1,INK)
        p.box(10,32,9,1,accent)
        return p

    for sign in (-1,1):
        foot=x+sign*(max(2,3+step) if side else 3)
        lift=2 if step*sign<0 else 0
        p.box(foot-2,25-lift,5,6,INK)
        p.box(foot-1,26-lift,3,4,shade)
        p.box(foot-3,29-lift,6,4,INK)
        p.box(foot-2,30-lift,4,2,BOOT)
        p.box(foot-2,30-lift,2,1,"925e4b")

    # The cape reads behind the body when facing across the screen.
    hem=31 if robe else 28
    flap=1 if step<0 else -1 if step>0 else 0
    p.shape([(x-4,18+y),(x+4,17+y),(x+8+flap,hem-3),(x+8,hem),(x+3,hem),(x-4,25+y)],shade)
    p.poly([(x+3,20+y),(x+5,21+y),(x+7+flap,hem-2),(x+5+flap,hem-2)],cloth)
    p.shape([(x-4,18+y),(x+3,18+y),(x+5,21+y),(x+4,27+y),(x-4,27+y),(x-5,24+y)],cloth)
    p.box(x-3,22+y,7,2,shade)
    p.box(x-2,23+y,3,2,accent)
    p.box(x-4,20+y,6,1,accent)
    p.box(x-3,26+y,6,1,shade)
    if not back:
        far=x+3 if side else x+5
        p.shape([(far-1,20+y),(far+1,20+y),(far+2,24+y),(far+1,27+y),(far-1,26+y)],shade)
        p.box(far+1,22+y,1,3,cloth)
        p.box(far,25+y,2,2,accent if head in ("helm","horns") else SKIN)
    if robe:
        p.shape([(x-3,24+y),(x+2,24+y),(x+4,hem-2),(x+3,hem),(x-5,hem)],cloth)
        p.line(x,25+y,x-1,hem-1,shade)
        p.box(x-4,hem-2,7,1,accent)
        if head=="veil": p.box(x-3,hem-4,2,2,"a7505e")

    cast_head(p,x,y,head,hair,cloth,shade,accent,side,back,frame==7,flap)

    if signature:
        weapon(p,tool,palm,tip,accent)
    # Outline the sleeve, wrist and grip separately so the action reads in a 28-pixel frame.
    wrist_x,wrist_y=palm
    shoulder=x-3 if side else x-4
    p.shape([(shoulder-1,19+y),(shoulder+2,19+y),(wrist_x+2,wrist_y-1),
             (wrist_x,wrist_y+1),(wrist_x-2,wrist_y-1)],cloth)
    p.box(wrist_x-1,wrist_y-1,3,3,INK)
    p.box(wrist_x,wrist_y-1,2,2,SKIN if head not in ("helm","horns") else accent)
    return p

def draw_creature(style, action, frame):
    kind,base,shade,light=style
    p=Raster(ACTOR_WIDTH,ACTOR_HEIGHT)
    dx,dy,step=pose_layout(action,frame)
    x=14+dx
    back=action=="up"
    side=action not in ("up","down")
    crest=17+dy if action!="fallen" else 26
    edge=8 if kind=="slime" or action=="fallen" else 7
    if kind in ("fox","ram","lynx"):
        return draw_quadruped(p,kind,base,shade,light,x,crest,step,action)
    if kind=="slime" and action!="fallen":
        crest=min(22,crest)
        p.shape([(x-9,31),(x-9,27),(x-7,24),(x-6,crest+4),(x-4,crest+2),
                 (x+4,crest+2),(x+6,crest+4),(x+7,24),(x+9,27),(x+9,31),
                 (x+7,33),(x-7,33)],base)
        p.poly([(x-8,30),(x-4,31),(x+6,31),(x+8,30),(x+7,32),(x-7,32)],shade)
        for sign in (-1,1):
            leaf=x+sign*3
            p.poly([(leaf,crest+3),(leaf+sign,crest),(leaf+sign*3,crest),
                    (leaf+sign*2,crest+3)],shade)
            p.box(leaf+sign-1,crest,3,1,light)
        if not back:
            face=x-1 if side else x
            p.box(face-4,27,2,3,INK); p.box(face+3,27,2,3,INK)
            p.box(face,30,2,1,INK)
            p.box(face-6,30,1,1,BRAMBLE_PINK); p.box(face+6,30,1,1,BRAMBLE_PINK)
        return p
    if kind=="bird" and action!="fallen":
        lift=1 if frame in (2,3,6,7) else 0
        p.shape([(x-9,crest+11),(x-8,crest+6),(x-4,crest+6),(x-3,crest+11),
                 (x+6,crest+6),(x+10,crest+5),(x+8,crest+11),(x+3,crest+14),
                 (x-6,crest+14)],shade)
        p.shape([(x-5,crest+5-lift),(x-3,crest+1-lift),(x+1,crest-1-lift),
                 (x+4,crest+2-lift),(x+5,crest+7),(x+3,crest+12),(x-3,crest+12),(x-6,crest+9)],base)
        p.box(x+1,crest+3-lift,2,2,light)
        p.box(x-3,crest+13,2,2,shade); p.box(x+2,crest+13,2,2,shade)
        if not back:
            p.box(x-4,crest+5-lift,1,2,INK); p.box(x,crest+5-lift,1,2,INK)
            p.box(x-5,crest+8,4,1,light)
        return p
    for sign in (-1,1):
        offset=sign*(3 + abs(step)//2)
        if kind not in ("slime","moth") and action!="fallen":
            lift=2 if sign*step<0 else 0
            p.box(x+offset-2,29-lift,5,4,INK)
            p.box(x+offset-1,30-lift,3,2,shade)
    if kind=="moth" and action!="fallen":
        wing=4 + abs(step)//2 if action in MOTIONS[:3] else 4 + frame%3
        p.shape([(x-3,crest+2),(x-wing-4,crest-3),(x-wing-6,crest+3),(x-wing-2,crest+9),(x,crest+8)],base)
        p.shape([(x+2,crest+2),(x+wing+3,crest-3),(x+wing+5,crest+3),(x+wing+1,crest+9),(x,crest+8)],base)
        p.box(x-wing-2,crest+1,3,2,light); p.box(x+wing,crest+1,3,2,light)
        p.box(x-wing-2,crest+5,3,2,shade); p.box(x+wing,crest+5,3,2,shade)
        edge=5
    if kind=="stone" and action!="fallen":
        p.shape([(x-6,crest+2),(x-2,crest),(x+4,crest+1),(x+7,crest+5),
                 (x+8,crest+10),(x+5,32),(x-6,32),(x-8,29),(x-8,crest+7)],base)
        p.poly([(x,crest+10),(x+7,crest+8),(x+7,31),(x+4,32),(x,32)],shade)
        p.box(x-5,crest+4,5,2,light)
        if not back:
            p.box(x-4,crest+7,2,2,INK); p.box(x+2,crest+7,2,2,INK)
            p.box(x-1,crest+11,2,1,INK)
        return p
    p.shape([(x-edge,crest+5),(x-edge+2,crest+1),(x-3,crest),(x+4,crest),
             (x+edge,crest+4),(x+edge,30),(x+edge-2,32),(x-edge+2,32),(x-edge,30)],base)
    p.box(x-edge+2,29,edge*2-3,2,shade)
    p.line(x-edge+2,crest+3,x-1,crest+1,light)
    if kind=="stump" and action!="fallen":
        p.shape([(x+3,crest+3),(x+6,crest-1),(x+7,crest-5),(x+9,crest-5),
                 (x+9,crest-1),(x+6,crest+4)],shade)
        p.box(x+8,crest-5,4,2,light)
        p.shape([(x-6,crest+7),(x-9,crest+6),(x-10,crest+8),(x-8,crest+12),(x-6,crest+11)],base)
        p.shape([(x+6,crest+7),(x+8,crest+6),(x+10,crest+7),(x+9,crest+10),(x+6,crest+12)],base)
        p.box(x+4,crest+10,2,4,shade)
    elif kind=="shroom" and action!="fallen":
        p.shape([(x-9,crest+2),(x-7,crest-3),(x-2,crest-6),(x+4,crest-6),
                 (x+8,crest-2),(x+9,crest+2)],base)
        p.box(x-5,crest-3,4,2,light); p.box(x+2,crest-4,3,2,light)
        p.box(x-5,crest+3,10,7,light)
    if not back:
        left=x-4 if side else x-3
        for eye in ((left,left+4) if side else (left,left+6)):
            p.box(eye,crest+6,2,1 if frame==7 else 2,INK)
        p.box(x-1 if side else x,crest+9,2,1,shade)
    return p

def draw_quadruped(p, kind, base, shade, light, x, crest, step, action):
    side=action not in ("up","down")
    if action=="fallen":
        p.shape([(x-10,30),(x-7,27),(x+6,28),(x+10,31),(x+7,33),(x-9,33)],base)
        p.box(x-8,30,3,1,shade)
        return p
    if side:
        tail=9 if kind=="fox" else 8
        p.shape([(x+5,crest+10),(x+tail,crest+9),(x+tail+3,crest+4),(x+tail+4,crest+7),
                 (x+tail+2,crest+11),(x+7,crest+13)],shade)
        if kind=="fox":
            p.box(x+tail+1,crest+5,2,3,light)
        for index,foot in enumerate((-6,-2,3,7)):
            lift=1 if ((index%2==0 and step>0) or (index%2==1 and step<0)) else 0
            p.box(x+foot,28-lift,2,5,INK)
            p.box(x+foot,29-lift,1,3,shade)
    else:
        for sign in (-1,1):
            lift=1 if step*sign>0 else 0
            p.box(x+sign*4-1,28-lift,3,5,INK)
            p.box(x+sign*4,30-lift,1,2,shade)
    p.shape([(x-7,crest+7),(x-2,crest+6),(x+6,crest+7),(x+8,crest+10),
             (x+5,crest+13),(x-5,crest+13),(x-8,crest+11)],base)
    p.poly([(x-5,crest+10),(x+5,crest+10),(x+7,crest+11),
            (x+5,crest+12),(x-5,crest+12)],shade)
    head=x-5 if side else x
    ear=3 if kind=="lynx" else 1
    p.shape([(head-5,crest+1),(head-4,crest-ear),(head-1,crest+2),(head+2,crest+2),
             (head+4,crest-ear),(head+5,crest+1),(head+5,crest+7),(head+2,crest+10),
             (head-3,crest+10),(head-5,crest+7)],base)
    if kind=="ram":
        for sign in (-1,1):
            hx=head+sign*4
            p.box(hx-2,crest-1,4,4,INK)
            p.box(hx-1,crest,3,2,light)
            p.box(hx-1,crest+2,1,1,shade)
    elif kind=="lynx":
        p.box(head-4,crest-3,1,2,shade); p.box(head+4,crest-3,1,2,shade)
    if action!="up":
        p.box(head-3,crest+5,2,2,INK); p.box(head+1,crest+5,2,2,INK)
        p.box(head-2,crest+8,4,1,light); p.box(head-1,crest+8,1,1,INK)
    return p

def source_equipment(kind, tier, frame=0, casting=False):
    p=Raster(ACTOR_WIDTH,ACTOR_HEIGHT)
    edge,base,light,_,jewel=GEAR_PALETTES[tier-1]
    # Option 1's hands sit at approximately (8,24) and (19,27) on the design grid.
    if kind in ("sword","wand"):
        rest={"sword":(3,29),"wand":(4,21)}[kind]
        tips=(rest,(7,18),(2,21),(4,28)) if not casting else (rest,(5,19),(6,15),(4,22))
        weapon(p,kind,(8,24),tips[frame],jewel)
    elif kind=="shield":
        p.shape([(16,22),(22,22),(23,25),(22,29),(19,31),(16,28)],base)
        p.box(17,23,4,1,light); p.box(19,26,2,2,jewel)
    elif kind=="circlet":
        p.box(17,21,3,3,edge); p.box(18,22,1,1,jewel)
    elif kind=="relic":
        p.shape([(14,25),(17,25),(18,28),(16,29),(14,28)],base)
        p.box(15,25,2,1,light); p.box(16,27,1,1,jewel)
    return p

def source_gear_sheets():
    for tier in range(1,len(GEAR_PALETTES)+1):
        for kind in ("sword","wand"):
            sheet=Raster(ACTOR_WIDTH*4,ACTOR_HEIGHT*2)
            for row in range(2):
                for frame in range(4):
                    sheet.stamp(source_equipment(kind,tier,frame,bool(row)),frame*ACTOR_WIDTH,row*ACTOR_HEIGHT)
            sheet.save(f"source_gear_{kind}_{tier}")
        for kind in ("shield","circlet","relic"):
            source_equipment(kind,tier).save(f"source_gear_{kind}_{tier}")
    glint=Raster(64,16)
    for frame,(radius,tone) in enumerate(((2,"f3cd8d"),(5,"fff2bb"),(3,"fff2bb"),(1,"eab774"))):
        x=frame*16+8
        glint.line(x-radius,8,x+radius,8,tone)
        glint.line(x,8-radius,x,8+radius,tone)
        if frame in (1,2):
            glint.box(x-6,4,1,1,"f3cd8d"); glint.box(x+5,12,1,1,"f3cd8d")
    glint.save("equip_glint")

def draw_sheet(draw):
    sheet=Raster(ACTOR_WIDTH*FRAME_COUNT,ACTOR_HEIGHT*len(MOTIONS))
    for row,action in enumerate(MOTIONS):
        for frame in range(FRAME_COUNT):
            sheet.stamp(draw(action,frame),frame*ACTOR_WIDTH,row*ACTOR_HEIGHT)
    return sheet

def animated_foe(name, sprite, airborne=False):
    # Keep every pose anchored to the same ground line. Stretch by whole source pixels.
    frame_w,frame_h=sprite.w+8,sprite.h+9
    sheet=Raster(frame_w*5,frame_h)
    for index,(width,height) in enumerate(((sprite.w,sprite.h),(sprite.w,sprite.h),
                                          (sprite.w+2,sprite.h-2),(sprite.w-1,sprite.h+2),
                                          (sprite.w+2,sprite.h-2))):
        pose=scale_sprite(sprite,width,height)
        lift=(4 if airborne else 1) if index==1 else 0
        sheet.stamp(pose,index*frame_w+(frame_w-width)//2,frame_h-height-2-lift)
    sheet.save("foe_"+name)
    art=Raster(frame_w,frame_h)
    stamp_at_feet(art,sprite,frame_w//2,frame_h-2)
    art.save(name)

def sunthorn_slime(bramble):
    variant=Raster(bramble.w,bramble.h)
    variant.data[:]=bramble.data
    for offset in range(0,len(variant.data),4):
        red,green,blue,alpha=variant.data[offset:offset+4]
        if alpha and green-red>34 and green-blue>12:
            variant.data[offset:offset+4]=bytes((min(255,red+130),(green*7)//10+16,(blue*8)//10+15,alpha))
    return variant

def copperback():
    p=Raster(31,25)
    for x,y,toe in ((8,16,3),(12,17,8),(16,18,15),(20,17,19),(23,16,25),(26,16,28)):
        p.shape([(x-1,y),(x+1,y),(toe+2,y+4),(toe+2,23),(toe-1,23),(toe-1,y+4)],"ad5640")
    p.shape([(3,14),(5,9),(9,6),(17,5),(22,7),(25,11),(25,17),(21,20),(9,20),(5,18)],"c47648")
    p.poly([(5,15),(9,17),(17,18),(23,15),(22,18),(20,19),(9,19),(5,17)],"ad5640")
    p.box(8,8,8,2,"edaa63"); p.box(6,10,5,2,"edaa63"); p.box(13,10,4,2,"edaa63")
    p.line(16,6,18,11,INK); p.line(18,11,21,16,INK)
    p.shape([(21,11),(26,10),(28,12),(29,15),(26,18),(22,18),(20,15)],"ad5640")
    p.box(23,13,2,2,"ffed9e"); p.box(27,13,1,2,"ffed9e")
    p.line(25,11,28,7,INK); p.line(28,7,30,7,"c47648")
    p.line(23,11,24,7,INK); p.box(24,6,2,1,"edaa63")
    return p

def mossling(body,shade,light):
    p=Raster(27,29)
    p.shape([(5,24),(5,15),(8,10),(12,9),(17,10),(21,14),(21,24),(18,27),(15,27),
             (13,24),(10,24),(9,27),(5,27)],body)
    p.shape([(7,15),(4,15),(2,20),(4,23),(7,21)],shade)
    p.shape([(19,15),(22,15),(25,19),(23,22),(20,21)],shade)
    p.box(8,20,11,3,shade); p.box(8,13,4,2,light)
    p.box(9,16,2,2,INK); p.box(16,16,2,2,INK); p.box(12,20,3,1,INK)
    p.shape([(12,10),(12,5),(17,2),(20,3),(19,7),(15,10)],light)
    p.shape([(12,10),(12,6),(8,3),(5,3),(6,7),(10,9)],body)
    return p

def hare(body,shade,light,long_ears=True):
    p=Raster(29,30)
    p.shape([(4,22),(4,18),(8,15),(11,16),(13,12),(18,11),(23,14),(25,18),
             (26,23),(24,26),(16,27),(8,26)],body)
    rise=5 if long_ears else 8
    for x,y in ((16,rise),(21,rise+1)):
        p.shape([(x,15),(x,y),(x+2,y-2),(x+4,y),(x+4,15)],body)
        p.box(x+2,y+1,1,6,shade)
    p.shape([(2,22),(2,18),(5,16),(7,18),(7,22),(5,24)],light)
    p.box(7,24,7,3,shade); p.box(20,24,6,3,shade)
    p.box(18,18,2,2,INK); p.box(23,17,1,2,INK)
    p.box(20,21,4,2,light); p.box(24,21,2,1,shade)
    return p

def bark_guard(body,shade,light,eye):
    p=Raster(34,36)
    for x in (10,21):
        p.shape([(x,24),(x+4,24),(x+5,32),(x+4,34),(x-2,34),(x-2,31)],shade)
        p.box(x,32,3,1,light)
    p.shape([(8,13),(13,8),(22,8),(27,13),(26,26),(21,29),(12,28),(8,25)],body)
    p.shape([(8,15),(4,14),(2,19),(2,25),(5,27),(9,23)],shade)
    p.shape([(25,15),(29,14),(32,18),(31,25),(28,28),(25,23)],shade)
    p.poly([(10,22),(15,24),(23,22),(24,25),(20,27),(12,26)],shade)
    p.box(11,13,4,4,INK); p.box(18,13,4,4,INK)
    p.box(12,14,2,2,eye); p.box(19,14,2,2,eye); p.box(15,20,5,2,shade)
    p.shape([(10,10),(8,6),(5,5),(6,3),(11,5),(14,9)],light)
    p.shape([(22,10),(25,4),(29,3),(29,5),(26,8),(24,11)],light)
    return p

def needle_mantis(shade,body,light):
    p=Raster(31,29)
    for x,toe in ((9,3),(12,8),(15,14),(19,25)):
        p.shape([(x,16),(x+2,17),(toe+2,24),(toe+3,26),(toe,26)],shade)
    p.shape([(4,18),(5,13),(9,11),(18,12),(22,15),(21,21),(15,24),(7,23)],body)
    p.box(7,14,10,2,light)
    p.shape([(18,15),(18,8),(21,4),(25,5),(28,9),(27,14),(22,17)],body)
    p.box(22,8,2,2,INK); p.box(26,8,1,2,INK)
    p.shape([(21,16),(23,12),(27,12),(29,14),(28,18),(25,20),(23,22)],light)
    p.box(24,14,3,2,shade)
    return p

def spindle(body,shade,light):
    p=Raster(32,25)
    for x,y,toe in ((9,13,1),(9,16,4),(12,17,8),(15,18,13),(20,17,20),(23,15,25),(24,12,30)):
        p.shape([(x,y),(toe,14),(toe,19),(toe+2,22),(toe+3,21),(toe+2,17),(x+2,y+1)],shade)
    p.shape([(5,11),(6,6),(12,3),(19,4),(23,8),(24,14),(20,18),(9,18),(5,15)],body)
    p.box(9,6,7,2,light); p.box(13,9,4,2,shade)
    p.shape([(21,10),(27,10),(30,14),(28,18),(22,18),(20,15)],shade)
    p.box(23,13,2,2,light); p.box(27,13,1,2,light)
    return p

def duskwing(shadow, body, light, eye):
    p=Raster(30,20)
    wing=[(15,10),(10,6),(5,7),(1,3),(2,10),(5,14),(8,12),(10,15),(13,13)]
    for sign in (-1,1):
        p.shape([(15+sign*(x-15),y) for x,y in wing],shadow)
        p.poly([(15-sign*2,10),(15-sign*7,8),(15-sign*11,7),(15-sign*9,11),
                (15-sign*6,10),(15-sign*4,13)],body)
        p.box(15-sign*7-1,9,2,1,light)
    p.shape([(10,8),(10,4),(13,6),(17,6),(20,4),(20,9),(21,12),(18,16),
             (12,16),(9,12)],body)
    p.box(12,10,2,3,eye); p.box(17,10,2,3,eye)
    p.box(14,14,3,1,INK); p.box(13,7,5,2,light)
    return p

def wisp(shadow, body, light, eye):
    p=Raster(27,28)
    p.shape([(13,2),(17,5),(18,9),(22,12),(25,17),(23,22),(20,20),(19,25),(15,23),
             (13,26),(10,23),(6,24),(6,20),(2,21),(3,16),(5,12),(8,10),(9,6)],body)
    p.poly([(7,17),(12,19),(17,18),(20,15),(23,17),(21,20),(19,24),(15,22),
            (13,24),(11,22),(7,22)],shadow)
    p.box(10,8,6,2,light); p.box(8,10,4,2,light)
    p.box(9,13,2,3,eye); p.box(16,13,2,3,eye); p.box(13,18,2,1,eye)
    p.box(6,17,2,1,light); p.box(20,17,2,1,light)
    return p

def hollowhart(shadow, body, light, antler):
    p=Raster(39,39)
    for x,y in ((7,24),(13,25),(22,24),(28,23)):
        p.shape([(x,y),(x+4,y),(x+4,31),(x+3,36),(x,36),(x-1,34),(x,30)],shadow)
        p.box(x,34,3,1,light)
    p.shape([(4,23),(7,19),(18,18),(23,20),(26,16),(31,17),(32,26),(28,30),(17,31),
             (9,29),(4,27)],body)
    p.poly([(7,25),(12,27),(23,26),(28,23),(28,28),(21,30),(13,29),(7,27)],shadow)
    p.box(8,20,12,2,light)
    p.box(11,22,5,1,light)
    for x in (25,32):
        p.line(x,16,x-3,8,INK); p.line(x,15,x-3,7,antler)
        p.line(x-3,9,x-7,7,antler); p.line(x-3,8,x-3,3,antler)
        p.line(x-1,11,x+3,5,antler); p.line(x+2,7,x+5,7,antler)
    p.shape([(23,14),(27,12),(30,14),(34,14),(37,18),(36,21),(32,23),(26,22),
             (23,19)],body)
    p.box(30,15,5,2,light); p.box(30,17,2,2,INK); p.box(35,17,1,2,INK)
    p.box(34,20,2,1,shadow)
    return p

def gatekeeper():
    p=Raster(38,40)
    p.shape([(7,19),(14,16),(24,17),(30,27),(32,36),(8,36),(5,32)],"742f4c")
    p.shape([(13,26),(19,26),(19,38),(11,38),(11,34)],"4c4055")
    p.shape([(20,26),(26,26),(28,37),(20,38)],"4c4055")
    p.shape([(11,16),(16,13),(24,14),(28,17),(26,27),(21,31),(15,29),(12,25)],"8d8fa5")
    p.box(15,17,10,3,"c8bbc0"); p.box(14,23,11,2,"595871"); p.box(18,26,4,2,"dce1d5")
    p.shape([(14,13),(14,7),(18,4),(23,4),(27,7),(27,13),(24,16),(17,16)],"77778f")
    p.box(16,9,10,3,INK); p.box(19,10,2,1,"ffc99e"); p.box(23,10,2,1,"ffc99e")
    p.box(18,5,7,2,"c8bbc0"); p.box(17,1,7,3,"ac4963")
    p.box(11,36,7,2,"292639"); p.box(21,36,7,2,"292639")
    p.shape([(24,21),(29,18),(35,19),(35,28),(31,33),(25,28)],"a95562")
    p.line(30,21,30,28,"ffca90"); p.line(28,24,32,24,"ffca90")
    p.line(3,32,11,21,INK); p.line(4,32,11,22,"f5eece")
    p.line(8,22,13,25,"f6c58a"); p.box(10,22,3,3,"aaa1aa")
    return p

def wyvern(shadow, body, light, wing):
    p=Raster(44,37)
    p.shape([(23,17),(27,10),(32,6),(38,3),(36,8),(42,11),(38,13),(39,17),(33,15),
             (33,21),(28,20),(25,25)],wing)
    p.poly([(26,17),(34,8),(37,7),(34,12),(38,12),(34,15),(33,19),(31,16)],shadow)
    p.shape([(22,19),(18,11),(13,8),(7,6),(1,7),(6,11),(4,15),(9,14),(11,19),(14,16),
             (16,22),(20,24)],wing)
    p.poly([(18,19),(11,10),(7,9),(9,13),(6,14),(11,14),(13,16),(14,14)],shadow)
    p.shape([(13,22),(19,19),(25,22),(31,25),(37,22),(41,19),(42,23),(38,27),(30,29),
             (22,30),(14,27),(10,28),(10,25)],body)
    p.poly([(15,25),(22,26),(30,26),(38,24),(33,28),(23,29),(16,27)],shadow)
    for x,y in ((15,25),(24,27)):
        p.shape([(x,y),(x+5,y),(x+3,32),(x+1,33),(x-2,33),(x-2,31),(x,30)],shadow)
        p.box(x-2,32,3,1,light)
    p.shape([(19,19),(22,15),(26,13),(31,12),(31,16),(36,17),(38,20),(35,23),(28,23),
             (23,24)],body)
    p.box(28,16,2,2,INK); p.box(29,16,1,1,light)
    p.box(33,17,1,1,INK); p.box(34,21,3,1,shadow); p.box(25,19,3,1,wing)
    return p

def phoenix():
    p=Raster(44,37)
    for sign in (-1,1):
        wing=[(22,18),(16,11),(11,9),(7,4),(1,2),(3,9),(1,8),(4,14),(6,15),(3,15),
              (7,20),(12,20),(15,25),(19,23)]
        p.shape([(22+sign*(x-22),y) for x,y in wing],"a94f63")
        rays=[(4,6),(7,10),(13,13),(20,20),(17,22),(12,19),(9,18),(8,14)]
        p.poly([(22+sign*(x-22),y) for x,y in rays],"e68060")
    p.shape([(16,22),(24,21),(29,26),(29,29),(26,28),(27,35),(23,33),(21,36),(17,32),
             (14,33),(15,27)],"bb5d66")
    p.shape([(18,20),(19,13),(22,11),(23,7),(28,10),(30,14),(34,16),(30,19),(27,19),
             (25,25),(21,29),(17,27)],"ed9c62")
    p.box(25,13,2,2,INK); p.box(29,16,3,1,"f9db95")
    p.box(21,20,3,4,"fff1ba")
    p.line(22,18,19,24,"fff1ba"); p.line(21,26,21,32,"e68060")
    return p

def recolor(sprite, mapping):
    swapped={color(old):color(new) for old,new in mapping.items()}
    for offset in range(0,len(sprite.data),4):
        original=bytes(sprite.data[offset:offset+4])
        if original in swapped:
            sprite.data[offset:offset+4]=swapped[original]
    return sprite

def combat_effect(kind):
    p=Raster(44,36)
    if kind in ("slash","cleave","claw"):
        edge,shine={
            "slash":(REN_CYAN,"f7f5ed"),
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
        edge,shine=(BRAMBLE_GREEN,BLOSSOM) if kind=="heal" else ("a45795",BRAMBLE_PINK)
        for x,y in [(22,15),(8,10),(35,8),(10,26),(33,26)]:
            half=9 if x==22 else 3
            p.poly([(x,y-half),(x+2,y-2),(x+half,y),(x+2,y+2),
                    (x,y+half),(x-2,y+2),(x-half,y),(x-2,y-2)],edge)
            p.line(x,y-half+2,x,y+half-2,shine)
            p.line(x-half+2,y,x+half-2,y,shine)
    return p

def effect_sheet(kind):
    impact=combat_effect(kind)
    sheet=Raster(impact.w*4,impact.h)
    for frame,(wide,tall) in enumerate(((22,18),(44,36),(39,32),(26,22))):
        pose=scale_sprite(impact,wide,tall)
        sheet.stamp(pose,frame*impact.w+(impact.w-wide)//2,(impact.h-tall)//2)
    sheet.save("burst_"+kind)
    impact.save("fx_"+kind)

def draw_dust():
    trail=Raster(40,8)
    for frame in range(4):
        x=frame*10
        trail.box(x+max(0,3-frame),5-frame,3 if frame==1 else 2,1,"dac6a0")
        trail.box(x+6+min(frame,2),6-frame,2 if frame<2 else 1,1,"a8937b")
        if frame<2: trail.box(x+4,6-frame,3,1,"eee0c3")
    trail.save("walk_dust")

def draw_target_arrow():
    pointer=Raster(12,9)
    pointer.shape([(1,1),(10,1),(10,3),(6,8),(5,8),(1,3)],"f7c667")
    pointer.box(3,2,6,1,"fff1af")
    pointer.save("target_arrow")

ICON_PALETTES = {
    "ironleaf": ("43516c","9fb0c4","f7f5ed"), "oathwood": ("593a3a","be8954",BLOSSOM),
    "sunseed": ("984850","efa64f",BLOSSOM), "amethyst": ("53416c","a480bd","efcbe3"),
    "cinder": ("934552","e67e55","fadb93"), "briar": ("28594f",BRAMBLE_GREEN,"c4db98"),
    "hourglass": ("524467",BOARD_TAN,BLOSSOM), "rime": (REN_BLUE,REN_CYAN,"e4edec"),
    "bloodglass": ("67384d","c16a89","f6bcb3"), "faultline": ("513d66","947db3","e2c7e0"),
    "mirror": ("455d85","a4a0c8","eee1ed"), "bell": ("674768","cf986f",BLOSSOM),
    "solstice": ("884455","f39b62",BLOSSOM),
}

def draw_trail_bottles():
    for mana, name, glass, liquid, light in (
        (True, "supply_mana", "2d5089", "4e9cdf", "b5e8ff"),
        (False, "supply_health", "285b47", "65bd72", "d0ffb4"),
    ):
        bottle = Raster(12, 15)
        bottle.box(2, 13, 8, 1, "324839")
        body = [(4,3),(7,3),(7,5),(9,7),(9,11),(8,12),(3,12),(2,11),(2,7),(4,5)] if mana else [
            (4,3),(7,3),(7,6),(9,7),(10,9),(9,11),(8,12),(3,12),(1,10),(2,8),(4,6)]
        bottle.shape(body, glass)
        bottle.box(3, 8 if mana else 9, 6, 3 if mana else 2, liquid)
        bottle.box(4, 1, 4, 2, INK)
        bottle.box(5, 1, 2, 1, "e1b783")
        bottle.box(5, 4, 1, 2, light)
        if mana:
            bottle.poly([(6,7),(7,9),(6,11),(5,9)], light)
        else:
            bottle.box(5, 7, 1, 5, light)
            bottle.box(3, 9, 5, 1, light)
        bottle.save(name)

def draw_battle_interface():
    lock = Raster(18, 19)
    lock.shape([(4,10),(4,5),(6,2),(11,2),(14,5),(14,10),(11,10),(11,6),(10,5),(7,5),(7,10)], "66738d")
    lock.poly([(4,10),(6,10),(6,5),(7,4),(11,4),(11,3),(6,3),(5,5)], "a4afbd")
    lock.shape([(3,9),(15,9),(16,11),(16,16),(14,18),(4,18),(2,16),(2,11)], "a08c74")
    lock.box(4,10,10,1,"ded0ac")
    lock.box(4,11,1,5,"c1ac8d")
    lock.box(8,12,3,2,INK)
    lock.box(9,14,1,2,INK)
    lock.save("lock_roster")

    sword = Raster(16, 16)
    sword.shape([(2,12),(6,8),(5,7),(7,5),(9,7),(13,2),(15,1),(14,5),(10,10),(11,11),(9,13),(7,11),(4,15)], "efc689")
    sword.line(8,9,13,4,"fff0cc")
    sword.save("order_attack")

    spark = Raster(16, 16)
    spark.shape([(7,1),(9,1),(11,5),(15,7),(15,9),(11,11),(9,15),(7,15),(5,11),(1,9),(1,7),(5,5)], "63b9c5")
    spark.poly([(8,3),(9,7),(13,8),(9,9),(8,13),(7,9),(3,8),(7,7)], "c1f0ec")
    spark.save("order_skill")

    shield = Raster(16, 16)
    shield.shape([(3,3),(8,1),(13,3),(14,8),(12,12),(8,15),(4,12),(2,8)], "749e98")
    shield.poly([(5,4),(8,3),(8,12),(5,10),(4,7)], "b6dfcb")
    shield.save("order_guard")

    veil = Raster(2, 48)
    for y in range(veil.h):
        alpha = round(220 * max(0, (y / (veil.h - 1) - .20) / .80) ** 2)
        for x in range(veil.w):
            veil.pixel(x, y, (15, 17, 33, alpha))
    veil.save("battle_veil")

def draw_item_icon(item):
    p=Raster(24,24)
    shade,base,light=ICON_PALETTES[item["iconStyle"]]
    variant=sum(map(ord,item["id"]))%3
    kind=item["wornArt"]
    if kind=="lesson":
        p.shape([(5,5),(10,4),(12,6),(15,4),(20,5),(20,18),(15,17),(12,19),(9,17),(5,18)],shade)
        p.poly([(6,6),(10,5),(12,7),(12,17),(9,15),(6,16)],base)
        p.poly([(13,7),(16,5),(19,6),(19,16),(16,15),(13,17)],light)
        p.box(8,9,3,1,light); p.box(8,12,3,1,light); p.box(14,10,3,1,shade)
    elif kind=="relic" and any(word in item["id"] for word in ("flag","oath","vow")):
        p.line(6,3,6,21,INK); p.box(7,4,1,17,light)
        p.shape([(8,5),(19,5),(17,9),(19,13),(8,13)],base)
        p.box(10,6,6,1,light); p.box(12,8,2,3,shade)
        p.box(5,2,4,2,light)
    elif kind=="relic" and "coin" in item["id"]:
        p.shape([(8,4),(16,4),(20,8),(20,16),(16,20),(8,20),(4,16),(4,8)],base)
        p.shape([(9,7),(15,7),(17,9),(17,15),(15,17),(9,17),(7,15),(7,9)],light)
        p.box(11,9,2,6,shade); p.box(9,11,6,2,shade)
    elif kind=="relic":
        p.shape([(12,2),(18,5),(21,9),(19,17),(16,21),(8,21),(5,17),(3,9),(6,5)],shade)
        p.shape([(12,5),(17,8),(19,11),(16,18),(8,18),(5,11),(8,8)],base)
        p.shape([(12,6),(16+variant,11),(12,17),(8,11)],light)
        p.box(11,10,2,4,shade)
    elif kind=="sword":
        p.shape([(4,18),(8,14),(8,12),(16+variant,5),(21,3),(20,9),(12,17),(9,17),(6,21)],base)
        p.line(9,15,19,5,light); p.line(7,13,12,18,shade); p.box(4,18,3,2,light)
        p.box(17,6,2,2,light)
    elif kind=="shield":
        p.shape([(5,4),(12,3+variant),(19,4),(19,14),(17,18),(12,21),(7,18),(5,14)],shade)
        p.shape([(7,6),(12,5+variant),(17,6),(17,15),(12,19),(7,15)],base)
        p.line(7,8,12,6,light); p.box(11-variant//2,10,3,4,light)
    elif kind=="wand":
        p.line(5,20,17,7,INK); p.line(6,20,18,7,shade); p.line(7,18,17,8,base)
        p.shape([(16,2),(20,3+variant),(22,7),(20,12),(15,12),(12,8),(13,4)],base)
        p.poly([(16,4),(19,5),(19,8),(16,10),(14,7)],light)
    else:
        p.shape([(6,5),(17,5),(20,8),(19,17),(16,20),(7,20),(4,17),(4,9)],shade)
        p.shape([(7,6),(16,6),(18,9),(17,16),(15,18),(8,18),(6,16),(6,10)],base)
        p.shape([(12,7),(15+variant,11),(13,16),(9,14),(8,10)],light)
    return p

def draw_roster_source(name):
    sheet=Raster.load(SOURCE/"Party"/(name+".png"))
    for column, facing in enumerate(("front","back","side")):
        pose=outlined(reduce_colors(cutout(sheet,cell(sheet,column,0,3,1),35,52),16))
        frame=Raster(56,70)
        stamp_at_feet(frame,pose,28,63)
        frame.save(name+"_"+facing)
        if facing=="front":
            frame.save(name)


def draw_party_and_enemies():
    from DrawRen18 import export
    export()
    catalog=json.loads((OUT.parent/"Catalog.json").read_text(encoding="utf-8-sig"))
    ren=approved_sprite("wayfarer")
    ren.save("wayfarer")
    approved_ren_unarmed(ren).save("wayfarer_unarmed")
    bramble=approved_sprite("slime")
    bramble.save("slime")
    sunthorn_slime(bramble).save("sunthorn_slime")
    recruits=[catalog["starter"],*(entry for entry in catalog["rewards"] if entry["category"]=="Recruit")]
    for name in sorted({entry["art"] for entry in recruits if entry.get("fixedPose")}):
        if name in APPROVED_SPRITES or name in ("ren18","iona18"):
            continue
        style=CAST.get(name)
        draw=draw_actor if style is not None else draw_creature
        style=style or CREATURES.get(name)
        if style is None:
            Raster.load(SOURCE/(name+".png")).save(name)
            continue
        draw(style,"idle",0).save(name)
        draw_sheet(lambda action,frame: draw(style,action,frame)).save("motion_"+name)
        if name in CAST:
            draw_sheet(lambda action,frame: draw_actor(style,action,frame,signature=False)).save("motion_"+name+"_unarmed")
    for name in sorted({entry["art"] for entry in recruits if entry.get("directionalSourcePose")}):
        draw_roster_source(name)
    foes={
        "beetle":(copperback(),False),
        "bat":(duskwing("433b60","775984","b58eca","ffdc99"),True),
        "ghost":(wisp("9e5a61","dd9966","f9d69c","533a51"),True),
        "stag":(hollowhart("405551","738057","b8bd7e","e6cb92"),False),
        "knight":(gatekeeper(),False),
        "wyvern":(wyvern("364b75","5c8cb0","ceeaf0","8db8ca"),True),
        "phoenix":(phoenix(),True),
        "briarback":(recolor(copperback(),{"c47648":"649361","edaa63":"9ac47a","ad5640":"3c6950"}),False),
        "ragged_matron":(duskwing("54364e","ad627e","d7899a","fae2a8"),True),
        "pale_hart":(hollowhart("486479","a2bac0","d3e5d9","e9f3db"),False),
        "cinder_drake":(wyvern("683b52","c07764","f7e09b","e4a274"),True),
        "glacier_bat":(duskwing("475672","74a4aa","b6d8d4","f6f0c5"),True),
        "rimeback":(recolor(copperback(),{"c47648":"53869d","edaa63":"91bcc9","ad5640":"496785"}),False),
        "crown_wisp":(wisp("714f80","a06d9b","e4b6c3","3c2f50"),True),
        "mossling":(mossling("528b62","305f55","adbf7a"),False),
        "thornhare":(hare("ad795b","684a49","f5c697"),False),
        "bark_guard":(bark_guard("996547","583f43","7e9b61","fcda88"),False),
        "needle_mantis":(needle_mantis("294f48","548f65","bdc77c"),False),
        "spindle":(spindle("7e527d","4a3555","f0ab83"),False),
        "cinder_bat":(duskwing("5e3a50","ad5b6a","e9957a","ffe0a2"),True),
        "crucible":(recolor(copperback(),{"c47648":"a14b55","edaa63":"ec8e65","ad5640":"685063"}),False),
        "cinder_hare":(hare("b45e56","633848","ffc181",False),False),
        "elite_hare":(hare("5a8d62","3b6550","f4d18f"),False),
        "elder_bark":(bark_guard("866847","4e3e3e","a3b66d","ffe5a8"),False),
    }
    foe_art={enemy["art"] for wave in catalog["waves"]
             for enemy in [*wave["encounters"],*(encounter["foe"] for encounter in wave["specials"]),wave["boss"]]}
    for name in sorted(foe_art):
        if name in APPROVED_SPRITES or name=="sunthorn_slime":
            continue
        if name in foes:
            sprite,airborne=foes[name]
            animated_foe(name,sprite,airborne)
        else:
            (OUT/(name+".png")).write_bytes((SOURCE/(name+".png")).read_bytes())
    items=atlas("items")
    for index,item in enumerate(ITEM_ORDER):
        reduce_colors(cutout(items,cell(items,index%2,index//2,2,2),22,22)).save(item)
    for item in (entry for entry in catalog["rewards"] if entry.get("iconStyle")):
        draw_item_icon(item).save(item["art"])
    for effect in ("slash","cleave","claw","ward","pierce","volley","heal","omen"):
        effect_sheet(effect)
    for name in ("sword","shield","circlet","wand"):
        for tier in range(1,len(GEAR_PALETTES)+1):
            draw_sheet(lambda action,frame: draw_actor(None,action,frame,gear=(name,tier))).save(f"gear_{name}_{tier}")
    source_gear_sheets()
    gold_coin()
    house_key().save("house_key")
    draw_dust()
    draw_target_arrow()

if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--cast-only",action="store_true",help="Regenerate party animation, monsters, equipment, and combat effects.")
    parser.add_argument("--supplies-only",action="store_true",help="Regenerate the two field recovery bottles.")
    parser.add_argument("--interface-only",action="store_true",help="Regenerate the battle and roster interface sprites.")
    parser.add_argument("--opening-only",action="store_true",help="Regenerate the opening map, courtyard, and title artwork.")
    parser.add_argument("--field-layout-only",action="store_true",help="Regenerate terrain and movable cottage art.")
    options=parser.parse_args()
    if options.field_layout_only:
        waves={wave["mapArt"]:wave for wave in json.loads((OUT.parent/"Catalog.json").read_text(encoding="utf-8-sig"))["waves"]}
        for i,region in enumerate(REGIONS):
            if region[0] in waves:
                make_map(i,region,waves[region[0]])
        raise SystemExit(0)
    if options.opening_only:
        wave=json.loads((OUT.parent/"Catalog.json").read_text(encoding="utf-8-sig"))["waves"][0]
        make_map(0,REGIONS[0],wave)
        arena(0)
        opening_title()
        raise SystemExit(0)
    draw_battle_interface()
    if options.interface_only:
        raise SystemExit(0)
    draw_trail_bottles()
    if options.supplies_only:
        raise SystemExit(0)
    draw_party_and_enemies()
    if options.cast_only:
        raise SystemExit(0)
    for kind in ("butterfly","leaf","snow","ember","ripple"):
        for frame in range(4 if kind=="ripple" else 2):
            ambience(kind,frame).save(f"air_{kind}_{frame}")
    touch_controls()
    house_art()
    waves={wave["mapArt"]:wave for wave in json.loads((OUT.parent/"Catalog.json").read_text(encoding="utf-8-sig"))["waves"]}
    for i,region in enumerate(REGIONS):
        make_map(i,region,waves.get(region[0]))
        arena(i)
        for terrain in ("meadow","road","grove","riverside"):
            local_arena(i,terrain)
    opening_title()
