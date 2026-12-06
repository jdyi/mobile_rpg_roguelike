"""Check approved foreground bytes against both the board and a Unity native-size exposure."""
import argparse
import hashlib
from DrawGlasswake import OUT, Raster
from DrawRen18 import BOARD, DIGEST, LEFT, TOP, WIDTH, HEIGHT
from pathlib import Path

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--unity",type=Path,help="PNG from the approved-ren18 acceptance plan")
    parser.add_argument("--bound",type=Path,help="Imported texture exported from the live field Image")
    args=parser.parse_args()
    assert hashlib.sha256(BOARD.read_bytes()).hexdigest()==DIGEST
    board=Raster.load(BOARD)
    sprite=Raster.load(OUT/"ren18.png")
    assert (sprite.w,sprite.h)==(WIDTH,HEIGHT)
    assert hashlib.sha256(sprite.data).hexdigest()=="1a1ebcd2c4f2d19c2393248871d9d3bcb0d250da29f745207a6296025ecb00d6"
    screen=Raster.load(args.unity) if args.unity else None
    bound=Raster.load(args.bound) if args.bound else None
    if bound:
        assert (bound.w,bound.h)==(WIDTH,HEIGHT)
    matches=misaligned=maximum_error=0
    for y in range(HEIGHT):
        for x in range(WIDTH):
            px=sprite.sample(x,y)
            if bound:
                live=bound.sample(x,y)
                assert px[3]==live[3] and (not px[3] or px==live), (x,y,px,live)
            if not px[3]:continue
            assert px==board.sample(LEFT+x,TOP+y)
            matches+=1
            if screen:
                rendered=screen.sample(x+32,y+32)
                error=max(abs(a-b) for a,b in zip(px[:3],rendered[:3]))
                maximum_error=max(maximum_error,error)
                misaligned+=int(error!=0)
    assert matches==27388
    print(f"{matches:,} foreground pixels match the approved board.")
    if bound:
        print(f"{matches:,} foreground pixels and the complete alpha mask match the live Unity sprite.")
    if screen:
        print(f"{matches-misaligned:,} foreground pixels match the Unity screen exposure.")
        assert misaligned==0, f"{misaligned} rendered RGB differences, maximum channel difference {maximum_error}/255"

if __name__=="__main__":
    main()
