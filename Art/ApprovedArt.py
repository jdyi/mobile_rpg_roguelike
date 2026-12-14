"""Extract approved sheet art with original foreground RGB and register poses on the gameplay grid."""
from collections import deque
from functools import lru_cache
import numpy as np
import DrawGlasswake as a
import DrawRen18 as ren

ROOT=a.SOURCE/"ApprovedCast"
PARTY="lio healer archer warden duelist seer hunt sentinel pip shooth wispwing button tinder rill flint sunbird".split()
FOES="beetle bat ghost stag knight wyvern phoenix mossling thornhare bark_guard needle_mantis spindle elder_bark ragged_matron briarback pale_hart cinder_drake crown_wisp elite_hare cinder_hare".split()
CHOSEN={"iona18":(0,195,274,401),"mira":(274,401,540,600),"rumble":(274,974,540,1159)}

@lru_cache(None)
def source(name):
    raw=a.Raster.load(ROOT/(name+".png"))
    return np.frombuffer(raw.data,np.uint8).reshape(raw.h,raw.w,4)

def sprite(array):
    h,w=array.shape[:2]
    out=a.Raster(w,h)
    out.data[:]=array.tobytes()
    return out

def clear_neighbor_fragments(image):
    """Remove small components cut off by the cell border, such as the previous row's roof."""
    filled=image[:,:,3]!=0
    h,w=filled.shape
    labels=np.zeros((h,w),np.int32)
    groups=[]
    for i,j in zip(*np.where(filled)):
        if labels[i,j]:continue
        label=len(groups)+1
        stack=[(i,j)]
        labels[i,j]=label
        count=0
        boundary=False
        while stack:
            y,x=stack.pop()
            count+=1
            boundary|=x==0 or y==0 or x==w-1 or y==h-1
            for yy,xx in ((y-1,x),(y,x-1),(y+1,x),(y,x+1)):
                if 0<=yy<h and 0<=xx<w and filled[yy,xx] and not labels[yy,xx]:
                    labels[yy,xx]=label
                    stack.append((yy,xx))
        groups.append((label,count,boundary))
    largest=max(count for _,count,_ in groups)
    for label,count,boundary in groups:
        if boundary and count<largest*.25:image[labels==label]=0

@lru_cache(None)
def cut(name,rect):
    x,y,right,bottom=rect
    img=source(name)[y:bottom,x:right].copy()
    rgb=img[:,:,:3].astype(int)
    rim=np.concatenate([rgb[0],rgb[-1],rgb[:,0],rgb[:,-1]])
    neutral=rim[(rim.max(1)-rim.min(1)<16)&(rim.mean(1)>80)&(rim.mean(1)<195)]
    gray=np.median(neutral,axis=0) if len(neutral) else [130,130,130]
    matte=np.max(abs(rgb-gray),axis=2)<29
    # Remove exterior matte only; preserve enclosed grey rock plates.
    h,w=matte.shape
    queue=deque([(r,c) for c in range(w) for r in (0,h-1)]+[(r,c) for r in range(h) for c in (0,w-1)])
    while queue:
        r,c=queue.popleft()
        if not (0<=r<h and 0<=c<w and matte[r,c]):continue
        matte[r,c]=False
        img[r,c]=0
        queue.extend(((r-1,c),(r+1,c),(r,c-1),(r,c+1)))
    if name in ("Landmarks","Items"):clear_neighbor_fragments(img)
    ys,xs=np.where(img[:,:,3]>0)
    return sprite(img[ys.min():ys.max()+1,xs.min():xs.max()+1])

def cell(name,index,cols,rows):
    h,w=source(name).shape[:2]
    r,c=divmod(index,cols)
    return cut(name,(c*w//cols,r*h//rows,(c+1)*w//cols,(r+1)*h//rows))

def fit(pic,w,h):
    scale=min(w/pic.w,h/pic.h)
    return a.scale_sprite(pic,max(1,round(pic.w*scale)),max(1,round(pic.h*scale)))

def registered(pic):
    scale=max(1,(pic.w+28)//29,(pic.h+25)//26)
    out=a.Raster(32*scale,28*scale)
    out.stamp(pic,(out.w-pic.w)//2,out.h-pic.h-scale)
    return out

@lru_cache(None)
def portrait(name):
    pic=cut("Selection",CHOSEN[name]) if name in CHOSEN else cell("Party",PARTY.index(name),4,4)
    return registered(pic)

def landmark(index,w,h):
    pic=cell("Landmarks",index,4,4)
    scale=min(w/pic.w,h/pic.h)
    return a.resample(pic,(0,0,pic.w,pic.h),max(1,round(pic.w*scale)),max(1,round(pic.h*scale)))

def pose_source(name,index):
    h,w=source(name).shape[:2]
    row,col=divmod(index,4)
    boundaries=(0,.25,.50,.75,1)
    if row>0 and name=="iona18":boundaries=(0,.216,.5,.75,1)
    elif row>0 and name=="mira":boundaries=(0,.225,.5,.75,1)
    return cut(name,(round(w*boundaries[col]),row*h//3,round(w*boundaries[col+1]),(row+1)*h//3))

def canvas(pic,w,h):
    out=a.Raster(w,h)
    out.stamp(pic,(w-pic.w)//2,h-pic.h-2)
    return out

@lru_cache(None)
def key(name,index):
    pic=pose_source(name,index)
    # All poses occupy the same ground plane, including extended weapons and defeat.
    tall=50 if index!=10 else 25
    return canvas(fit(pic,62,tall),64,56)

@lru_cache(None)
def extended(name,index):
    pic=pose_source(name,index)
    scaled=a.scale_sprite(pic,round(pic.w*50/pic.h),50)
    out=a.Raster(128,56)
    out.stamp(scaled,117-scaled.w,4)
    return out

def motion(name,pose,f,armed):
    chosen=name in CHOSEN
    walking=pose in ("down","up","side")
    if chosen:
        cycle={"down":0,"up":1,"side":2,"idle":3,"guard":6,"hit":7,"fallen":10}
        index=(3,4,5,3)[f%4] if pose=="attack" else (3,8,9,3)[f%4] if pose=="skill" else cycle[pose]
        if not armed and name!="rumble" and index in (3,4,5,8,9):index=11
        if armed and name in ("iona18","mira") and index in (5,9):
            wide=extended(name,index)
            original=sprite(np.frombuffer(wide.data,np.uint8).reshape(56,128,4)[:,64:].copy())
        else:original=key(name,index)
    else:
        original=canvas(fit(cell("Party",PARTY.index(name),4,4),58,50),64,56)
    arr=np.frombuffer(original.data,np.uint8).reshape(56,64,4).copy()
    if not chosen and not armed and name in PARTY[:8]:
        # The signature implements are carried on the right of each forward-facing source.
        grip_edge={"lio":48,"healer":48,"archer":48,"warden":48,"duelist":48,
                   "seer":47,"hunt":51,"sentinel":46}[name]
        arr[:43,grip_edge:,3]=0
    # The approved pose board mixes left- and right-facing drawings. Register
    # horizontal actions facing left before any body or equipment motion.
    if chosen and pose not in ("down","up","fallen"):
        if (name=="mira" and index in (2,3,4,6,7,8,11)) or (name=="iona18" and index in (6,7)):
            arr=arr[:,::-1].copy()
    if not chosen and pose=="up":
        # Preserve the contour of the hood, helm or fur. Lay its rear fabric over the face plane.
        for y in range(5,34):
            line=arr[y]
            xs=np.flatnonzero(line[:,3])
            if len(xs)<10:continue
            left,right=xs[0],xs[-1]
            for x in range((left+right)//2,right-1):
                if line[x,3] and line[x-1,3] and line[x+1,3]:
                    other=max(left+2,right-x+left)
                    if line[other,3]:line[x]=line[other]
    if not chosen and pose in ("side","attack","skill","guard","hit"):arr=arr[:,::-1,:]
    if not chosen and pose=="fallen":
        return canvas(fit(sprite(np.rot90(arr)),56,25),64,56)
    if not armed and name in ("iona18","mira") and walking:
        # Keep the directional body and erase only the far edge above the grip.
        side=slice(0,12) if pose in ("side","up") else slice(53,64)
        arr[:37,side,3]=0
    step=(0,1,2,1,0,-1,-2,-1)[f]
    if walking:
        grounded = ren.walk_sprite(sprite(arr),step,53)
        if name not in ("wispwing","sunbird"):
            # Close narrow transparent seams between the lower garment and the boots.
            for y in range(43,52):
                for x in range(1,63):
                    above=grounded.sample(x,y-1)
                    below=grounded.sample(x,y+1)
                    if (not grounded.sample(x,y)[3] and above[3] and below[3] and
                            (grounded.sample(x-1,y)[3] or grounded.sample(x+1,y)[3])):
                        grounded.pixel(x,y,below)
        return grounded
    sx,sy,_=ren.offsets(pose,f)
    # Sample backwards: stretching a sleeve must fill each output pixel.
    yy,xx=np.indices((56,64),dtype=float)
    x,y=xx.copy(),yy.copy()
    if pose!="fallen":
        for _ in range(4):
            weight=np.clip((53-y)/16,0,1)
            dx=sx*weight*(.65 if chosen else 1.5)
            dy=sy*weight
            if not chosen and pose in ("attack","skill","guard"):
                reach=np.clip((29-x)/20,0,1)*np.clip((46-y)/5,0,1)
                dx+=(0,3,-6,-1)[f%4]*reach
                if pose!="attack":dy-=(0,3,6,1)[f%4]*reach
            if not chosen and pose=="hit":dx+=np.maximum(0,(32-y)/10)
            x,y=xx-dx,yy-dy
    ix,iy=np.rint(x).astype(int),np.rint(y).astype(int)
    inside=(ix>=0)&(ix<64)&(iy>=0)&(iy<56)
    output=np.zeros_like(arr)
    output[inside]=arr[iy[inside],ix[inside]]
    return sprite(output)

def export_actor(name):
    if name in ("red_slime", "blue_slime", "rainbow_slime"):
        from colorsys import rgb_to_hsv, hsv_to_rgb
        for prefix,suffix in (("",""),("motion_",""),("motion_","_unarmed")):
            pic=a.Raster.load(a.OUT/(prefix+"pip"+suffix+".png"))
            width=pic.w//8 if prefix else pic.w
            for y in range(pic.h):
                for x in range(pic.w):
                    pos=(y*pic.w+x)*4
                    r,g,b,alpha=pic.data[pos:pos+4]
                    if not alpha or g<28 or g<r*.86 or g<b*1.1: continue
                    _,sat,value=rgb_to_hsv(r/255,g/255,b/255)
                    hue={"red_slime":.018,"blue_slime":.56}.get(name,((x%width)/width*1.5)%1)
                    pic.data[pos:pos+3]=bytes(round(v*255) for v in hsv_to_rgb(hue,sat,value))
            pic.save(prefix+name+suffix)
        return
    portrait(name).save(name)
    if name in ("iona18","mira"):
        strike=a.Raster(256,56)
        for i,keyframe in enumerate((5,9)):strike.stamp(extended(name,keyframe),i*128,0)
        strike.save("reach_"+name)
    for suffix,armed in (("",True),("_unarmed",False)):
        atlas=a.Raster(64*8,56*9)
        for row,pose in enumerate(a.MOTIONS):
            for f in range(8):
                atlas.stamp(motion(name,pose,f,armed),64*f,56*row)
        atlas.save("motion_"+name+suffix)

def enemy(name):
    aliases={"cinder_bat":"bat","glacier_bat":"bat","rimeback":"beetle","crucible":"beetle"}
    pic=fit(cell("Enemies",FOES.index(aliases.get(name,name)),5,4),59,58)
    if name in aliases:
        arr=np.frombuffer(pic.data,np.uint8).reshape(pic.h,pic.w,4).copy()
        factor=(1.30,.70,.70) if name in ("cinder_bat","crucible") else (.62,1.05,1.24)
        arr[:,:,:3]=np.clip(arr[:,:,:3]*factor,0,255).astype(np.uint8)
        pic=sprite(arr)
    return pic

ITEMS="shoes vest mantle sash brace buckle lantern clock whistle flask bottle bell lens ring cord coil drop badge pin coin crystal pact feather flag knife axe spear twin shield rod".split()

@lru_cache(None)
def icon(form,style,variant):
    base={"sword":"knife","rapier":"spear"}.get(form,form)
    pic=fit(cell("Items",ITEMS.index(base),6,5),22,22)
    result=a.Raster(24,24)
    result.stamp(pic,(24-pic.w)//2,(24-pic.h)//2)
    arr=np.frombuffer(result.data,np.uint8).reshape(24,24,4).copy()
    shade,accent,shine=[np.array(tuple(bytes.fromhex(t))) for t in a.ICON_PALETTES[style]]
    mask=(arr[:,:,3]>0)&(arr[:,:,:3].max(2)>72)
    rgb=arr[:,:,:3][mask].astype(float)
    arr[:,:,:3][mask]=(rgb*.65+np.where((rgb.mean(1)>135)[:,None],shine,accent)*.35).astype(np.uint8)
    result=sprite(arr)
    if variant:
        y,x=np.where(mask)
        i=len(x)*variant//(variant+2)
        result.box(int(x[i]),int(y[i]),2,1,bytes(shine.astype(np.uint8)).hex())
    return result

def scene(index):
    src=source("Scenes")
    h,w=src.shape[:2]
    y,x=divmod(index,2)
    return sprite(src[y*h//2:(y+1)*h//2,x*w//2:(x+1)*w//2])

def stage(index,terrain=None):
    panel=scene((0,1,0,2)[index])
    # A full-width panorama crops sky and foreground evenly around the horizon.
    top=round(panel.h*(.31 if index==3 else .39))
    tall=round(panel.w*128/320)
    out=a.resample(panel,(0,top,panel.w,top+tall),320,128,solid=True)
    if terrain=="grove":
        tree=landmark(4+index,44,51)
        for x,y in ((4,85),(297,81)):a.stamp_at_feet(out,tree,x,y)
    elif terrain=="riverside":
        for x in range(0,320,24):
            y=113+((x//24)%3)*2
            out.box(x,y,24,128-y,"486d83");out.box(x+4,y+2,12,1,"94bab9")
    elif terrain=="road":
        for x in range(0,320,19):
            y=108+(x//19)%3
            out.box(x,y,17,2,"a78970");out.box(x+1,y,10,1,"c5ad87")
    # Cool occluded planes and a warm key light, quantized at native resolution.
    pixels=np.frombuffer(out.data,np.uint8).reshape(-1,4)
    rgb=pixels[:,:3].astype(float)
    luminance=(rgb@np.array([.26,.56,.18]))/255
    shadow=np.clip((.50-luminance)*2,0,1)[:,None]
    sun=np.clip((luminance-.39)*2,0,1)[:,None]
    rgb+=shadow*np.array([1,-7,11])+sun*np.array([8,3,-4])
    pixels[:,:3]=np.clip(np.round(rgb/3)*3,0,255).astype(np.uint8)
    # Low ruins at the field edges frame the action. The far face is in
    # shadow, the mortar is recessed, and the cap catches the upper-left light.
    palettes=(("41394c","6a5969","9b857a","d4b898"),
              ("392d44","614558","927068","c59a7c"),
              ("303c53","50647b","8197a8","c3d3d1"),
              ("382c44","654556","96635e","d49c79"))
    dark,shade,face,rim=palettes[index]
    if terrain is None:
        # Foreshorten the flags of a laid-stone courtyard towards the treeline.
        # Individual chipped joints stop short of forming a uniform black grid.
        base=tuple(bytes.fromhex(face))
        def tile_color(shift):
            return bytes(max(0,min(255,v+shift)) for v in base).hex()
        depth=40
        for band,height in enumerate((3,4,5,7,9,12,16,21,27)):
            width=height*3+11
            for col,left in enumerate(range(-width+(band%2)*width//2,320,width)):
                k=(col*7+band*11)%17
                out.box(left,depth,width,height,tile_color(-4+k//3))
                out.box(left,depth+height-1,width,1,tile_color(-26))
                if height>=7:
                    out.box(left+2,depth+1,width-4,1,tile_color(9+k//4))
                    out.box(left+width-2,depth+2,1,height-4,tile_color(-9))
                    if k in (2,5,8):
                        out.box(left+width//3,depth+height-3,5,1,tile_color(-9))
                        out.box(left+width//3+1,depth+height-4,2,1,tile_color(6))
                    if k%5==0:
                        out.line(left+2,depth+height-1,left+5,depth+height-3,"656353")
                        out.box(left+4,depth+height-4,1,2,"899071")
                out.box(left,depth+1,1,height-1,tile_color(-15))
                out.box(left+1,depth,min(width-2,5+k),1,tile_color(15))
                if height>6 and k%3==0:
                    out.line(left+width-7,depth+1,left+width-10,depth+4,tile_color(-17))
                    out.box(left+width-11,depth+4,2,1,tile_color(7))
            depth+=height
    else:
        # Sparse floor accents retain the large, quiet masses behind the figures.
        import random
        rng=random.Random(933+index)
        for _ in range(83):
            x=rng.randrange(3,317);y=rng.randrange(49,126)
            if terrain=="riverside" and y>=111:continue
            rgb=tuple(out.sample(x,y)[:3])
            def tint(delta):
                return bytes(max(0,min(255,v+d)) for v,d in zip(rgb,delta)).hex()
            lo=tint((-17,-18,-7));hi=tint((18,14,2))
            if terrain=="road" or rng.randrange(4)==0:
                w=rng.randrange(3,9)
                out.box(x,y,w,1,lo);out.box(x+1,y-1,w-2,1,hi)
            else:
                out.line(x,y,x-2,y-2,lo);out.line(x,y,x+1,y-3,lo)
                out.box(x,y-2,1,1,hi)

    for x,y,w,h in ((-5,115,17,5),(7,120,13,4),(301,111,24,7),(312,106,13,5)):
        out.box(x+3,y+h,w,2,shade)
        out.box(x,y,w,h,dark)
        out.box(x+1,y+1,w-4,h-2,face)
        out.box(x+1,y,w-2,1,rim)
        out.box(x+w-4,y+1,3,h-2,shade)
        out.box(x+5,y+2,2,1,shade)
    return out
