"""Native pixel effects for Glasswake's three gate specials."""
import math
from DrawGlasswake import Raster

PATTERNS = ("roots", "oath", "eclipse")
INK = "21172f"

def roots(p, frame):
    for i, (x, reach) in enumerate(((10, 13), (26, 28), (43, 34), (57, 20), (69, 12))):
        height = round(reach * (0.23, .55, .9, 1, .97, .77, .48, .16)[frame])
        y = 55 - height
        lean = (-1 if i % 2 else 1) * (4 + height // 5)
        p.shape([(x-5, 59), (x-3, 43-height//5), (x+lean, y), (x+lean+4, y+8),
                 (x+5, 57)], "526449")
        p.line(x-2, 55, x+lean, y+4, "abd482")
        p.line(x, 52, x-7, 46-height//3, "89ad5e")
        if frame in (2, 3, 4):
            p.box(x+5, 48-height, 3, 2, "e5d874")
            p.line(x+4, 59, x+11, 56, "78604e")

def oath(p, frame):
    if frame < 2:
        p.shape([(39, 7), (45, 15), (43, 43), (39, 56), (35, 43), (33, 15)], "bd4c45")
        p.line(39, 11, 39, 50, "ffdd99")
        p.box(29, 43, 20, 3, "e88c58")
        return
    x = (frame - 2) * 6
    p.shape([(8+x, 55-x//4), (31+x, 29-x//3), (71, 8), (57, 30),
             (38+x//2, 49), (13+x, 61-x//4)], "8e344b")
    p.line(13+x, 56-x//4, 63, 15, "ed754e")
    p.line(23+x, 51-x//4, 61, 19, "ffe3ae")
    p.line(19+x, 62-x//2, 68, 30, "f39558")

def eclipse(p, frame):
    ring = (11, 16, 21, 27, 31, 34, 36, 37)[frame]
    center = (39, 34)
    rim = [(round(center[0]+math.cos(i*math.tau/20)*ring),
            round(center[1]+math.sin(i*math.tau/20)*ring*.83)) for i in range(20)]
    if frame < 6:
        p.shape(rim, INK)
    for i, a in enumerate(rim):
        b = rim[(i+1) % len(rim)]
        hue = ("c95745","ed8244","ffd482")[i % 3]
        p.line(*a, *b, hue)
        if i % 4 == (frame % 3):
            p.line(*a, a[0]+(a[0]-39)//4, a[1]+(a[1]-34)//4, "ffa257")

def export():
    for name, draw in zip(PATTERNS, (roots, oath, eclipse)):
        strip = Raster(80*8, 68)
        for frame in range(8):
            pose = Raster(80, 68)
            draw(pose, frame)
            strip.stamp(pose, frame*80, 0)
        strip.save("boss_" + name)

if __name__ == "__main__":
    export()
