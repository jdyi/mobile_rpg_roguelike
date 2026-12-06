"""Original miniature costume and face designs for the Castle Green casting rehearsal."""
from DrawGlasswake import Raster, scale_sprite

# Each row specifies the name, build, complexion, hair, haircut, costume, and cloth palette.
# Builds affect skull width, eye spacing, shoulders, waist, and standing height.
REN = [
 ("Miller's son","round",0,"umber","tuft","smock","blue"),
 ("Harbor hand","broad",2,"black","crop","sailor","teal"),
 ("Bell runner","lean",1,"plum","sweep","sash","indigo"),
 ("Hearth baker","stocky",0,"brown","curls","apron","wheat"),
 ("Marsh guide","long",3,"black","locks","poncho","moss"),
 ("Rook scout","small",1,"navy","hawk","split","red"),
 ("Hill shepherd","broad",1,"umber","wave","fleece","moss"),
 ("Ink apprentice","lean",2,"black","part","coat","plum"),
 ("Dock boxer","stocky",3,"brown","fade","wrap","blue"),
 ("Ash pilgrim","long",2,"silver","bob","cowl","slate"),
 ("Reed fisher","small",1,"umber","knot","vest","teal"),
 ("Copper smith","broad",3,"black","coil","apron","brick"),
 ("Orchard lad","round",2,"brown","fringe","overalls","ochre"),
 ("Gate courier","lean",0,"navy","quiff","scarf","red"),
 ("Chapel scribe","long",1,"plum","curtain","tabard","ivory"),
 ("River monk","stocky",2,"black","tonsure","wrap","ochre"),
 ("Frost walker","round",0,"navy","shag","fleece","indigo"),
 ("Dune rover","lean",3,"umber","braids","poncho","wheat"),
 ("Quarry hand","broad",1,"silver","spikes","vest","slate"),
 ("Road fiddler","small",2,"plum","flop","sash","plum")]
IONA = [
 ("Lantern keeper","lean",1,"copper","tail","tabard","brick"),
 ("Jetty guard","broad",3,"umber","puff","sailor","blue"),
 ("Festival lancer","small",1,"red","twintails","sash","teal"),
 ("Tavern guard","stocky",0,"brown","bun","apron","moss"),
 ("Fen warden","long",2,"copper","rope","poncho","slate"),
 ("Kite scout","lean",3,"black","hawk","scarf","ochre"),
 ("Meadow knight","round",0,"red","braid","fleece","brick"),
 ("Observatory guard","long",1,"plum","bob","coat","indigo"),
 ("Pit champion","broad",2,"copper","fade","wrap","red"),
 ("Dusk sentinel","small",3,"silver","fan","cowl","plum"),
 ("Reed dancer","lean",1,"umber","loops","split","moss"),
 ("Kiln keeper","stocky",2,"red","coil","overalls","ochre"),
 ("Rose gardener","round",1,"copper","curls","apron","teal"),
 ("Express rider","lean",0,"red","banner","vest","blue"),
 ("Abbey watch","long",3,"black","crown","tabard","ivory"),
 ("Sun sentinel","broad",1,"brown","knot","wrap","wheat"),
 ("Snow sentry","stocky",0,"silver","twists","fleece","slate"),
 ("Oasis guard","long",2,"umber","cascade","sash","teal"),
 ("Iron forewoman","broad",3,"black","ridge","split","brick"),
 ("Waypost guide","small",1,"copper","flop","scarf","plum")]

INK="231d30"
HAIR={"umber":("533744","865540"),"black":("2b293c","4c5263"),"plum":("493249","80516d"),
      "brown":("67413b","9e6645"),"navy":("30324d","525878"),"silver":("7e8899","c0c5bb"),
      "copper":("984b3b","de8353"),"red":("803c4b","bd5e53")}
SKINS=[("ffd4a6","de997b"),("f4bb88","c78069"),("db996c","ad6657"),("b97c58","85504b")]
CLOTH={"blue":("416894","8db8c3","333e61"),"teal":("377a79","87bca0","354d59"),
       "indigo":("534d84","9993bd","34304e"),"wheat":("c89c69","f2cd8a","86675c"),
       "moss":("5f7a55","b4bb79","3b5452"),"red":("ae4f55","e29570","6c384a"),
       "plum":("795372","b68ca0","453550"),"slate":("576c7e","a5b2b2","3a4355"),
       "ochre":("bb7947","e4b870","774e4c"),"brick":("984d43","cd8465","633849"),
       "ivory":("d9c7a2","ffdfad","978383")}
DIMS={"small":(15,15,4,-1),"round":(19,16,5,0),"lean":(15,16,4,1),
      "stocky":(18,14,6,0),"broad":(18,16,6,1),"long":(16,17,4,2)}

# Each matrix is a hand-pixelled hairline laid across the brow and temples.
FRINGES={
 "chop":["...xxxxxxx.....",".xxHHHHhhhxx...","xHHHHhhhhhhhxx.","xhhhhhhhHhhhhsx","xhhxxxhhhhhsssx",".xs...xhhxsssx.",".......xx.xsx.."],
 "part":[".....xxxxxx....","...xxHHHHhhxx..",".xxHHHhhhHhhhx.","xHHHhhxxhhhhhsx","xhhxx...xhhhssx","xx......xxhhssx","..........xssx."],
 "curly":["...xxx..xxx....",".xxHHHxxHHhx...",".xHHhhhHHhhhxx.","xhhHHhhhhHHhhsx","xhhhhhxxhhhsssx",".xhhxx..xxhssx.","..xx.....xsxx.."],
 "short":["....xxxxxxx....","..xxHHHHhhhxx..",".xHHHHhhhhhhxx.","xhhhhhhhhhhhsxx","xhhhxxxxxxhsssx",".xx.......xxssx","............xx."],
 "point":["......xxx..xx..","...xxxHHHxxhx..","..xHHHHhhhhhxx.",".xHHhhhhhhHHhhx","xhhxxxhhhhhsssx","xx...xhhxxhssx.",".....xx...xsx.."]}
def hairform(style):
    if style in ("part","curtain","sweep","bob","cascade","flop","rope","braid","banner"):return "part"
    if style in ("tuft","spikes","hawk","quiff","ridge","fan","tail"):return "point"
    if style in ("crop","fade","tonsure","knot","bun","crown","loops"):return "short"
    if style in ("curls","wave","coil","puff","twists","twintails","locks","braids"):return "curly"
    return "chop"

def head(spec, direction, blink, flick):
    _,build,skin,hair,cut,_,_=spec
    w,h,_,_=DIMS[build]; mid,hi=HAIR[hair]; light,dark=SKINS[skin]
    p=Raster(29,23)
    def tuft(points):
        p.shape(points,mid)
    if cut in ("tail","banner","cascade","rope","braid","twists","locks","braids","bob","shag","curtain","flop"):
        tail= cut in ("tail","banner","cascade","rope","braid","twists","locks","braids")
        tx=18 if tail else 16
        bottom={"tail":12,"banner":16,"cascade":20,"rope":21,"braid":20,"twists":17,"locks":17,"braids":18,"bob":14,"shag":15,"curtain":16,"flop":15}[cut]
        tuft([(tx,5),(tx+3,3),(tx+6,5),(tx+6,9),(tx+5+flick,bottom-2),(tx+2+flick,bottom),(tx+1,11),(tx-1,9)])
        if cut in ("braid","rope","twists","braids"):
            for yy in range(9,bottom,3):p.line(tx+2,yy,tx+4,yy-1,hi)
        if tail:p.box(tx,6,3,2,"f6c370")
    if cut in ("bun","puff","knot","coil","loops","twintails","crown"):
        cx=20 if cut in ("puff","loops","twintails") else 16
        r=5 if cut=="puff" else 3
        tuft([(cx-r,4),(cx-r+1,1),(cx+1,0),(cx+r,2),(cx+r+1,5),(cx+2,8),(cx-r+1,7)])
        p.box(cx-1,2,3,1,hi)
        if cut in ("loops","twintails","crown"):tuft([(4,5),(7,2),(10,4),(9,8),(6,10),(3,8)])
    face=[(5,8),(8,5),(16,5),(20,8),(20,13),(17,17),(10,18),(6,16),(4,13)]
    p.shape(face,mid if direction==1 else dark)
    if direction!=1:
        p.poly([(6,9),(10,7),(15,7),(17,10),(16,14),(13,16),(9,16),(6,14)],light)
        p.box(17,11,3,3,dark);p.box(18,11,1,1,light)
    cols={'x':INK,'H':hi,'h':mid,'s':"473443" if hair not in ("navy","black") else "343040"}
    for yy,line in enumerate(FRINGES[hairform(cut)]):
        for xx,ch in enumerate(line):
            if ch!='.':p.box(4+xx,4+yy,1,1,cols[ch])
    if direction==1:
        p.poly([(6,9),(18,9),(18,14),(16,17),(12,16),(10,17),(7,15)],mid)
        p.line(8,13,11,15,cols['s'])
    else:
        eyes=(7,13) if direction==0 else (6,11)
        for xx in eyes:
            p.box(xx,10,3,1,mid);p.box(xx,12,2,1 if blink else 3,INK)
            if not blink:p.box(xx+1,12,1,1,"fff1cf")
        p.box(8,16,2,1,dark)
    if cut in ("hawk","ridge","spikes","quiff","sweep","fan","wave","tuft"):
        crest={"hawk":(11,0,16),"ridge":(13,1,19),"spikes":(8,1,15),"quiff":(4,1,13),"sweep":(2,4,13),"fan":(17,0,22),"wave":(7,2,15),"tuft":(9,2,14)}[cut]
        a,b,c=crest;tuft([(a,6),(a-1,b),(a+3,b+1),(c,b),(c-1,6)])
        p.box(a+1,b+2,3,1,hi)
    if cut=="tonsure":p.box(10,4,6,2,dark);p.box(11,4,4,1,light)
    if cut=="fade":p.box(16,8,3,3,dark);p.box(16,8,2,1,mid)
    if cut=="crown":p.line(7,6,16,4,hi)
    return scale_sprite(p,round(29*w/17),round(23*h/16))

def costume(p,x,y,spec,step):
    _,build,skin,_,_,cut,palette=spec
    _,_,w,t=DIMS[build];c,hi,sh=CLOTH[palette]; h=7+t
    coat=cut in ("coat","tabard","split","apron")
    hem=h+(3 if coat else 0)
    p.shape([(x-w,y-3),(x+w-1,y-3),(x+w+1,y),(x+w,y+4),(x+w+(1 if coat else 0),y+hem),(x-w-1,y+hem),(x-w,y+2)],c)
    p.box(x-w+1,y,w,1,hi)
    if cut in ("smock","split","coat","tabard"):
        p.box(x-w,y+3,w*2,2,sh);p.box(x-2,y+3,2,1,"efbc72")
        if coat:p.line(x,y+5,x+(1 if step>0 else -1),y+hem,sh)
        if cut=="tabard":p.box(x-2,y-1,4,hem+1,hi);p.box(x-1,y+1,2,3,c)
    elif cut in ("fleece","cowl","sailor","poncho","scarf"):
        depth={"poncho":6,"cowl":4,"sailor":2,"fleece":3,"scarf":2}[cut]
        trim="edce9c" if cut in ("sailor","fleece") else hi
        p.shape([(x-w-1,y-3),(x+w,y-3),(x+w+2,y+1),(x+1,y+depth),(x-w-2,y+1)],trim)
        if cut=="scarf":p.shape([(x+w,y-2),(x+w+5,y+1),(x+w+6,y+3+int(step>0)),(x+w,y+2)],hi)
    elif cut in ("apron","overalls","vest"):
        p.box(x-w,y-2,2,5,hi);p.box(x+w-2,y-2,2,5,hi)
        p.box(x-w+2,y+2,2*w-4,hem-2,sh);p.box(x-2,y+3,4,2,hi)
        if cut=="vest":p.box(x-2,y-2,3,8,"e4c69b")
    else:
        p.line(x-w+1,y-2,x+w-1,y+4,hi);p.box(x-w,y+4,w*2,2,sh)
        if cut=="sash":p.box(x+w-1,y+5,2,5,hi)
