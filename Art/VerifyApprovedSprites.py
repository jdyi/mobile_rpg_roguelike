"""Check that the shipped Option 1 portraits retain their approved pixels."""

from hashlib import sha256

from DrawGlasswake import APPROVED_SPRITES, OUT, SOURCE, Raster, approved_board, approved_sprite


def main():
    approved = SOURCE / "ApprovedOption01.png"
    expected_hash = "11d0e414fb7e9d3cbb607b180f19c3d07d2ab7ee0530807158f92c1c2759bd97"
    assert sha256(approved.read_bytes()).hexdigest() == expected_hash, "The approved board changed."
    board = approved_board()

    for name, (left, top, width, height) in APPROVED_SPRITES.items():
        exported = Raster.load(OUT / (name + ".png"))
        assert (exported.w, exported.h) == (width, height), f"{name} was resized."
        assert exported.data == approved_sprite(name).data, f"{name} differs from the approved cutout."
        opaque = 0
        for y in range(height):
            for x in range(width):
                pixel = exported.sample(x, y)
                if pixel[3]:
                    opaque += 1
                    assert pixel == board.sample(left + x, top + y), f"{name} changed at {(x, y)}."
        assert opaque > 70_000, f"{name} is missing part of the original artwork."
        print(f"{name}: {opaque:,} foreground pixels match Option 1.")


if __name__ == "__main__":
    main()
