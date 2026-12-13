"""Native-pixel banner and fountain loops."""
import math
from DrawGlasswake import Raster

def export():
    sheet = Raster(32*8,32*2)
    for f in range(8):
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
        sheet.stamp(banner,f*32,0)
        water=Raster(32,32)
        for k in range(4):
            t=((f+2*k)%8)/8
            x=round(16+(1 if k%2 else -1)*(1+t*(4+k)))
            y=round(14+4*t*t-6*math.sin(math.pi*t))
            water.box(x,y,1,2,"92d9d8");water.box(x,y,1,1,"ecf1d3")
        water.box(12+f%3,20,3,1,"82c6c7");water.box(18-f%2,19,2,1,"cfebde")
        sheet.stamp(water,f*32,32)
    sheet.save("scenery_motion")

if __name__=="__main__":export()
