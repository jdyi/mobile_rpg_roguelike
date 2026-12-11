"""Audit the live catalog's atlases at their displayed pixel scale."""
import json
import hashlib
from DrawGlasswake import OUT, MOTIONS, Raster, classic_boss_sprite, stamp_at_feet
from DrawRen18 import PW, PH

def masks(name, columns, rows):
    png=OUT/(name+".png")
    meta=png.with_suffix(".png.meta").read_text()
    assert "filterMode: 0" in meta and "enableMipMap: 0" in meta,name
    img=Raster.load(png)
    assert img.w%columns==0 and img.h%rows==0,name
    width,height=img.w//columns,img.h//rows
    frames=[]
    for row in range(rows):
        for col in range(columns):
            mask=set()
            for y in range(height):
                pos=((row*height+y)*img.w+col*width)*4+3
                mask.update(y*width+x for x,alpha in enumerate(img.data[pos:pos+width*4:4]) if alpha)
            assert mask,(name,row,col)
            frames.append(mask)
    return width,height,frames

def core(mask):
    assert all(0 < v%48 < 47 and 0 < v//48 < 43 for v in mask)
    return {(v//48-8)*PW+v%48-8 for v in mask if 8<=v%48<40 and 8<=v//48<36}

def bits(mask):
    return sum(1 << pixel for pixel in mask)

def adjacent(mask):
    """Allow the single outline pixel between a hand or head and its equipment."""
    expanded=set()
    for pixel in mask:
        y,x=divmod(pixel,PW)
        for yy in range(max(0,y-1),min(PH,y+2)):
            for xx in range(max(0,x-1),min(PW,x+2)):
                expanded.add(yy*PW+xx)
    return bits(expanded)

def main():
    approved={
        "iona18":"98e96bd4d7dbccc27b984da4f333eb0fbb1398077758fa526b3e6ed703e4cf3b",
        "mira":"ece88e49fa0366c22ec8da6cfd40f04b04d06a744e13e493526001e9ba53ced6",
        "rumble":"4b7597691770bd6022f9d670d13174d6cc3453337133fe30b10bd088352c20e1",
    }
    from ApprovedArt import ROOT,portrait
    assert hashlib.sha256((ROOT/"Selection.png").read_bytes()).hexdigest()=="cf3560c9463dff4fc56426ae0b21039afe6815e008955ab427b7b705e00457d1"
    for name,digest in approved.items():
        live=Raster.load(OUT/(name+".png"))
        assert live.data==portrait(name).data and hashlib.sha256(live.data).hexdigest()==digest,name
    data=json.loads((OUT.parent/"Catalog.json").read_text())
    party=[data["starter"]]+[r for r in data["rewards"] if r["category"]=="Recruit"]
    items=[r for r in data["rewards"] if r["category"]=="Equipment"]
    assert len(set(r["art"] for r in items))==len(items)
    bodies={}
    for person in party:
        w,h,frames=masks("motion_"+person["art"],8,len(MOTIONS))
        padded=(w,h)==(48,44)
        if padded:
            frames=[core(mask) for mask in frames]
            w,h=PW,PH
        assert w%PW==0 and h%PH==0 and w//PW==h//PH,person["id"]
        factor=w//PW
        if factor>1:
            frames=[{(v//w//factor)*PW+(v%w//factor) for v in frame} for frame in frames]
        assert all(len(set.union(*frames[i*8:i*8+8]))>=22 for i in range(len(MOTIONS))),person["id"]
        for variant in ("","_unarmed"):
            ww,hh,walk=masks("motion_"+person["art"]+variant,8,len(MOTIONS))
            floor=34 if padded else hh-1-hh//PH
            assert all(max(mask)//ww==floor for mask in walk[:24]),("walk sole height",person["id"],variant)
        bodies[person["id"]]=[adjacent(mask) for mask in frames]
    for item in items:
        masks(item["art"],1,1)
        w,h,frames=masks("gear_"+item["art"]+"_"+str(item["tier"]),8,len(MOTIONS))
        if (w,h)==(48,44):
            frames=[core(mask) for mask in frames]
            w,h=PW,PH
        assert (w,h)==(PW,PH),item["id"]
        for index,mask in enumerate(frames):
            on_head=item["wornArt"]=="circlet" and MOTIONS[index//8]!="fallen"
            occupied=bits(mask)
            for person in party:
                drop=person.get("headgearDrop",0) if on_head else 0
                assert (occupied << (PW*drop)) & bodies[person["id"]][index], (
                    "Detached equipment",person["id"],item["id"],MOTIONS[index//8],index%8)
    for icon in {reward["art"] for reward in data["rewards"] if reward["category"]=="Skill"}:
        masks(icon,1,1)
    for wave in data["waves"]:
        boss=wave["boss"]["art"]
        _,_,effects=masks("boss_"+wave["boss"]["specialPattern"],8,1)
        assert len({frozenset(frame) for frame in effects})>=6,boss
        source=classic_boss_sprite(boss)
        expected=Raster(source.w+8,source.h+9)
        stamp_at_feet(expected,source,expected.w//2,expected.h-2)
        assert Raster.load(OUT/(boss+".png")).data==expected.data,boss
    foes={e["art"] for wave in data["waves"] for e in [*wave["encounters"],wave["boss"],*[s["foe"] for s in wave["specials"]]]}
    for foe in foes:
        _,_,poses=masks("foe_"+foe,5,1)
        assert poses[2]!=poses[3],foe
    print(f"Checked all 72 pose cells on {len(party)} playable actors and {len(items)} worn items, and five poses on {len(foes)} enemy designs.")

if __name__=="__main__":
    main()
