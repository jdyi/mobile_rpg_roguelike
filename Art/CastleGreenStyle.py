"""Hand-pixelled faces and Castle Green scenery. Coordinates are native pixels."""

FRONT = """
.....iiiiiii....
...iihhhhhhhi...
..ihhHHHHhhhhii.
.ihHHHHHhhhhhhi.
.ihhhHhhhhhshhhi
.ihhhhsFhssFhshi
..ishFFFFFfFFshi
..isFiiFFFiiFfsi
..ifFiiFFFiiFfi.
...iFfffFFfffi..
....ifFFFFFfi...
.....iifffii....
.......iii......
"""
SIDE = """
.....iiiiiii....
...iihhhhhhhi...
..ihHHHHhhhhhi..
.ihHHHhhhhhhhhi.
.ihhhhFhhhshhshi
..ihFFFhssshhshi
..iFFFfFFhshhshi
.iFFiiFFiFFFhshi
.iFFiiFFiFFfhsi.
..iffFFFFfffsi..
...iFFFFfffsi...
....iifffiii....
......iii.......
"""
BACK = """
.....iiiiiii....
...iihhhhhhhi...
..ihhHHHHhhhhi..
.ihHHHHHhhhhhhi.
.ihhHHhhhhhhhshi
.ihhhhhhhhhhsshi
..ihhhhhhshhsshi
..ishhhsshssshsi
..issshhssshssi.
...issshssshsi..
....iissssssi...
......iifiii....
.......iii......
"""

def hero(api, name, action, frame, signature=True):
    iona = name == "lancer"
    style = ("tail", "b25a46", "b84950", "653349", "ffcd76", "lance") if iona else (
        "tail", "34305a", "477ca0", "333454", "a6d9c7", "sword")
    p = api.draw_actor(style, action, frame, signature=False)
    if action == "fallen":
        return p
    dx, dy, step = api.pose_layout(action, frame)
    # Replace the underlying long-proportioned head, keeping the torso and gear sockets.
    p.data[:19*p.w*4] = bytes(19*p.w*4)
    x, y = 6+dx, 6+dy
    face = BACK if action == "up" else FRONT if action == "down" else SIDE
    palette = dict(i="261f39", h=style[1], H="e68c59" if iona else "59587c",
                   s="713d48" if iona else "33314e", F="ffd097", f="d88c70")
    if iona:
        p.shape([(x+12,y+3),(x+16,y+1),(x+18,y+4),(x+17,y+8),
                 (x+18,y+11+(step>0)),(x+14,y+10),(x+12,y+6)], style[1])
        p.box(x+13,y+3,3,2,"ffd176")
    for row, line in enumerate(face.strip().splitlines()):
        for col, key in enumerate(line):
            if key != ".":
                tone = palette[key]
                if action == "idle" and frame == 7 and row == 8 and key == "i" and col in (4,5):
                    tone = palette["F"]
                p.box(x+col,y+row,1,1,tone)
    if action != "up" and not (action=="idle" and frame==7):
        for eye in ((5,10) if action=="down" else (5,)):
            p.box(x+eye,y+7,1,1,"fff2ce")
    if action in ("skill","hit") and frame%4 in (1,2):
        p.box(x+4,y+10,2,1,"874954")
    if signature and (iona or action in ("attack","skill","guard")):
        hand = (9+dx,24+dy)
        tip = (max(1,hand[0]-5),max(2,hand[1]-15))
        if action == "attack":
            tip = ((9,10),(24,7),(0,19),(2,26))[frame%4]
        api.weapon(p, style[-1], hand, tip, "f7cf86" if iona else "c3e8dc")
        p.box(*hand,2,2,"ffca90")
    return p

def bramble(api, phase):
    p = api.Raster(31,29)
    # Thin crown, compressed launch, long leading lip, and a folded hurt face.
    x = (0,0,-1,2,-2)[phase]
    y = (0,-1,3,-3,2)[phase]
    def points(coords):
        return [(a+x,b+y) for a,b in coords]
    p.shape(points([(2,21),(4,17),(5,12),(9,9),(16,8),(21,10),(24,14),
                    (25,18),(28,21),(26,24),(19,25),(13,24),(7,25),(2,24)]),"336e68")
    p.poly(points([(4,20),(6,14),(10,11),(17,10),(21,12),(23,17),(21,21),
                   (16,22),(12,21),(7,23),(4,22)]),"55ad87")
    p.poly(points([(6,17),(8,13),(12,11),(16,11),(12,13),(9,17)]),"9cd596")
    for a in (15,21):
        p.box(a+x,15+y,2,1 if phase==4 else 3,"282a3e")
    p.box(18+x,19+y,2,1,"356460")
    p.poly(points([(11,10),(6,8),(5,5),(9,6),(13,9),(14,3),(17,2),(16,7)]),"386657")
    for a,b in ((11,4),(15,4),(13,2),(13,6)):
        p.box(a+x,b+y,3,3,"f6ae92")
    p.box(13+x,5+y,3,2,"ffdc83")
    return p

def lantern(p,x,y):
    p.box(x-3,y-2,7,2,"39293f")
    p.line(x,y,x,y+2,"46314a")
    p.shape([(x-3,y+3),(x+3,y+3),(x+2,y+10),(x-2,y+10)],"c27a59")
    p.box(x-1,y+4,3,4,"ffe99b")
    p.box(x-2,y+9,5,1,"614255")

def ivy(p,x,y,length):
    for k in range(length):
        dx=(0,1,2,2,1,0)[k%6]
        p.box(x+dx,y+k,1,2,"39485a")
        if k%3==0:
            d=1 if k%2 else -2
            p.box(x+dx+d,y+k,3,2,"42776c")
            p.box(x+dx+d,y+k,2,1,"80a776")

def courtyard(api):
    p=api.Raster(320,104)
    p.box(0,0,320,104,"dba781")
    p.box(0,0,320,32,"9591ae")
    p.poly([(0,24),(25,12),(49,18),(73,8),(105,21),(138,11),(171,19),
            (202,7),(244,18),(279,10),(319,17),(319,36),(0,36)],"777891")
    api.masonry(p,0,22,320,27,api.KEEP_STONE_SHADE)
    for x in range(-8,330,18):
        p.box(x,18,10,6,"51465e")
        p.box(x,18,10,2,"b99a93")
    for x in (32,92,227,287):
        api.masonry(p,x-7,14,14,36,api.KEEP_STONE)
        api.keep_roof(p,x,4,22,13)
        lantern(p,x,27)
        ivy(p,x-6,19,12)
    api.keep_gate(p,138,19,44,30)
    for x in (65,253):
        api.keep_banner(p,x,17)
    for row,(y,step) in enumerate(((52,15),(60,21),(71,27),(85,34),(103,40))):
        p.box(0,y,320,1,"b98973")
        for i,x in enumerate(range(-step//2 if row%2 else 0,320,step)):
            p.line(x,y+1,x-2,y+6+row*2,"c19379")
            if (i+row)%3==0:
                p.box(x+2,y+2,step//2,1,"efc59a")
    for x in (7,121,194,305):
        p.box(x,49,9,2,"677b67")
        p.line(x+3,49,x+1,45,"516e62")
        p.box(x+2,46,3,1,"9fa478")
    for x in (11,115,201,308):
        api.keep_lancet(p,x,26,4,12,"ffd695")
        ivy(p,x+5,22,18)
    # The courtyard aqueduct casts a sloping shadow across its worn flagstones.
    for x in (0,184,254):
        p.poly([(x,49),(x+26,49),(x+16,55),(x-7,55)],"b58979")
        p.line(x+4,51,x+21,51,"c79983")
    for x in (22,84,234,294):
        p.shape([(x-6,46),(x+6,46),(x+4,51),(x-4,51)],"aa635e")
        p.box(x-6,46,13,2,"df9770")
        for k in range(5):
            xx=x-5+2*k
            yy=44-(k*3)%4
            p.line(xx,47,xx+1,yy,"486b63")
            p.box(xx,yy,2,2,("eeae8a","f8dc9b","c98284")[k%3])
    # Frame the skyline within the camera's full aspect ratio. A clear top row
    # also keeps clamp sampling from extruding tower finials into the HUD.
    scene=api.Raster(320,128)
    scene.box(0,0,320,128,"9591ae")
    for x,y,w in ((-6,16,47),(64,11,32),(171,17,45),(266,7,38)):
        scene.poly([(x,y+4),(x+7,y+2),(x+15,y+2),(x+19,y-1),
                    (x+w-6,y-1),(x+w,y+3),(x+w+7,y+4)],"bbb0b8")
    scene.stamp(p,0,24)
    return scene

def orchard_tree(api):
    p=api.Raster(30,32)
    p.shape([(10,28),(13,23),(12,17),(17,15),(19,20),(17,27),(20,29),(16,29),(14,28)],"634858")
    p.line(15,22,14,27,"ae7868")
    p.shape([(1,19),(2,13),(5,11),(5,7),(11,5),(14,2),(20,3),(22,6),
             (26,7),(27,12),(29,16),(27,21),(21,23),(16,22),(10,24),(4,22)],"34575b")
    for x,y,w in ((3,13,11),(7,8,12),(13,5,9),(17,11,10),(10,15,13)):
        p.poly([(x,y+2),(x+3,y),(x+w-3,y),(x+w,y+3),(x+w-2,y+6),(x+3,y+7),(x,y+5)],"49856d")
        p.line(x+2,y+2,x+5,y,"75ad78")
        p.box(x+5,y,3,1,"9ac488")
    for x,y in ((5,14),(19,8),(15,18)):
        p.box(x,y,2,2,"e9a47d")
    return p

def export():
    import DrawGlasswake as api
    import json
    catalog=json.loads((api.OUT.parent/"Catalog.json").read_text(encoding="utf-8-sig"))
    for name in ("wayfarer","lancer"):
        hero(api,name,"idle",0).save("review_"+name)
        for suffix, signature in (("",True),("_unarmed",False)):
            api.draw_sheet(lambda action,frame: hero(api,name,action,frame,signature)).save(
                "motion_review_"+name+suffix)
    slime=api.Raster(31*5,29)
    for phase in range(5):
        slime.stamp(bramble(api,phase),phase*31,0)
    slime.save("foe_review_slime")
    bramble(api,0).save("review_slime")
    courtyard(api).save("review_courtyard")
    castle=api.opening_keep()
    for x in (66,138):
        lantern(castle,x,153)
    for x,y,length in ((16,107,31),(46,108,18),(158,111,26),(181,109,34),(71,118,14)):
        ivy(castle,x,y,length)
    api.make_map(0,api.REGIONS[0],catalog["waves"][0],review_art=(orchard_tree(api),castle))

if __name__=="__main__":
    export()
