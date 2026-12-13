"""Native-pixel battle pottery, spell flight and fired-clay debris."""
import math
from DrawGlasswake import Raster

def export():
    sheet = Raster(32*8,32*5)
    for f in range(8):
        p = Raster(32,32)
        if f < 2:
            p.shape([(9,6),(22,6),(22,9),(19,11),(24,15),(25,21),(22,26),(19,28),(10,28),(7,24),(6,18),(8,14),(12,11),(10,9)],"81516f")
            p.poly([(11,11),(16,12),(12,16),(11,21),(14,26),(10,25),(8,21),(8,17)],"ce8072")
            p.poly([(19,12),(23,16),(24,21),(21,25),(18,27),(14,27),(18,23),(20,19)],"51394f")
            p.box(10,6,12,3,"ad626c");p.box(10,6,11,1,"ffd29a");p.box(12,7,8,1,"3c3046")
            p.line(8,16,23,16,"482f47");p.line(9,17,22,17,"e7a46f")
            p.line(11,18,14,21,"e7a46f");p.line(14,21,17,18,"e7a46f")
            p.box(9,13,2,2,"ffd29a");p.box(11,26,8,1,"ac716a")
            if f==1:
                for x,y,tx,ty in [(18,9,16,13),(16,13,18,15),(18,15,14,19),(14,19,16,23),(16,23,14,27)]:
                    p.line(x+1,y,tx+1,ty,"eeaf82");p.line(x,y,tx,ty,"30243a")
        elif f==2:
            p.shape([(5,25),(11,23),(13,27),(18,25),(22,23),(25,26),(22,28),(9,28)],"81516f")
            p.line(6,25,10,24,"f2b87f");p.line(19,26,22,24,"ce8072")
        elif f in (3,4,5):
            pts=[(11,11),(21,13),(18,20),(13,22),(10,18)] if f==3 else [(13,8),(19,10),(18,19),(13,24),(14,16)] if f==4 else [(9,15),(18,12),(22,16),(13,20)]
            p.shape(pts,"a96973");p.line(*pts[0],*pts[1],"ffcc8e");p.line(*pts[2],*pts[3],"54384e")
        else:
            p.shape([(13,13),(16,11),(19,14),(18,18),(14,19),(12,16)],"9b8692");p.box(14,13,3,2,"e6c8a8")
        sheet.stamp(p,f*32,0)
        q=Raster(32,32)
        # A blue glass core, a trailing copper ribbon and alternating hot sparks.
        q.poly([(3,19),(9,14),(16,13),(19,10),(23,12),(26,16),(23,20),(17,21),(13,19)],"302b49")
        q.poly([(5,18),(13,14),(18,14),(20,12),(23,14),(24,16),(22,19),(18,19),(15,17)],"33889e")
        q.box(18,14,4,3,"a1f2ef");q.box(19,13,2,2,"ffefc9")
        q.line(4,19+(f%2),13,18,"f6b66c")
        for j in range(3):
            x=2+(f*3+j*7)%18;y=8+(j*11+f)%17
            q.box(x,y,2 if j==0 else 1,1,"ffe8ae")
        sheet.stamp(q,f*32,32)
        flare=Raster(32,32)
        radius=(3,7,11,14,15,15,15,15)[f]
        for dx,dy in ((0,-1),(1,0),(0,1),(-1,0)):
            x,y=16+dx*radius,16+dy*radius
            flare.line(x,y,16+dx*max(0,radius-5+f//2),16+dy*max(0,radius-5+f//2),"fff4ca" if f<4 else "da9869")
        if f<4:
            flare.poly([(16,9-f),(20,16),(16,22),(12,16)],"ffdfa1")
            flare.box(15,14,3,4,"fff9da")
        else:
            for x,y in ((5,8),(23,7),(8,23),(24,21)):flare.box(x+f%2,y,2,1,"ffcb91")
        if f in (1,2,3):
            for dx,dy in ((-1,-1),(1,-1),(-1,1),(1,1)):
                r=(5,8,10)[f-1]
                flare.line(16+dx*r,16+dy*r,16+dx*(r-2),16+dy*(r-2),"ffe5a1")
        if f>=2:
            for j in range(5):
                ang=j*math.tau/5
                x=16+round(math.cos(ang)*(6+f))
                y=16+round(math.sin(ang)*(4+f))-f//2
                w=3 if f<6 else 2
                flare.box(x,y,w,2,"a37782")
                flare.box(x,y-1,w-1,2,"ffdbad" if f<4 else "d9b8a6")
        sheet.stamp(flare,f*32,64)
        banner=Raster(32,32)
        banner.box(6,4,2,24,"3c2e45");banner.box(6,5,1,21,"b79569")
        banner.shape([(4,28),(9,27),(11,29),(10,30),(3,30)],"897078")
        banner.box(5,3,3,2,"d4a663")
        for x in range(8,27):
            u=(x-8)/18
            wave=math.sin(u*5-f*math.pi/4)
            top=5+round(u*(2+wave*2))
            height=10-round(u*4)-(3 if x>23 else 0)
            banner.box(x,top,1,height,"332d4e")
            banner.box(x,top+1,1,height-2,"58638d" if wave>0 else "444567")
            banner.box(x,top+1,1,1,"a8a2a4" if wave>0 else "76718b")
            if 11<=x<=17:banner.box(x,top+4-abs(14-x)//2,1,2,"dfb76d")
        sheet.stamp(banner,f*32,96)
        water=Raster(32,32)
        for k in range(4):
            t=((f+2*k)%8)/8
            x=round(16+(1 if k%2 else -1)*(1+t*(4+k)))
            y=round(14+4*t*t-6*math.sin(math.pi*t))
            water.box(x,y,1,2,"92d9d8");water.box(x,y,1,1,"ecf1d3")
        water.box(12+f%3,20,3,1,"82c6c7");water.box(18-f%2,19,2,1,"cfebde")
        sheet.stamp(water,f*32,128)
    sheet.save("kiln_motion")

if __name__=="__main__":export()
