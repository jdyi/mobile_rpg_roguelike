"""Bake opaque bottom margins for Unity sprites without enabling CPU-readable textures."""
import json
from PIL import Image
from DrawGlasswake import OUT

def bake():
    catalog=json.loads((OUT.parent/"Catalog.json").read_text())
    stills={catalog["starter"]["art"]} | {r["art"] for r in catalog["rewards"] if r["category"]=="Recruit"}
    atlases={p.stem:(8,9) for p in OUT.glob("motion_*.png")}
    atlases.update({p.stem:(5,1) for p in OUT.glob("foe_*.png")})
    atlases.update({p.stem:(2,1) for p in OUT.glob("reach_*.png")})
    for wave in catalog["waves"]:
        stills.update(f["art"] for f in [wave["boss"],*wave["encounters"],*[s["foe"] for s in wave["specials"]]])
    atlases.update({name:(1,1) for name in stills})
    lines=[]
    for name,(columns,rows) in sorted(atlases.items()):
        alpha=Image.open(OUT/(name+".png")).convert("RGBA").getchannel("A")
        w,h=alpha.width//columns,alpha.height//rows
        pads=[]
        for y in range(rows):
            for x in range(columns):
                box=alpha.crop((x*w,y*h,(x+1)*w,(y+1)*h)).getbbox()
                pads.append(str(h-box[3]) if box else "0")
        lines.append(name+","+str(columns)+","+ ",".join(pads))
    (OUT/"sole_offsets.csv").write_text("\n".join(lines)+"\n")

if __name__=="__main__":
    bake()
