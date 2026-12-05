"""Wild boar (2026-12-04), our own pixel art drawn from code: Assets/Art/World/Nature/animal_boar_32x32.png.
Same layout as the farm animals: 2x2 cells of 32x32, row 0 idle (2 frames), row 1 walk (2 frames), facing left,
feet on row 22 so it stands where the other animals stand. Dark bristly coat, a mane along the back, tusks."""
import os
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Art', 'World', 'Nature', 'animal_boar_32x32.png')
PREV = os.path.join(os.path.dirname(__file__), 'previews', 'boar.png')

OUTL = (34, 22, 30, 255)
FUR, FUR_HI, FUR_DK = (104, 70, 48, 255), (138, 98, 66, 255), (72, 46, 34, 255)
MANE, MANE_HI = (46, 30, 24, 255), (82, 58, 44, 255)
SNOUT, SNOUT_DK = (168, 116, 96, 255), (120, 78, 66, 255)
TUSK = (244, 236, 214, 255)
EYE, SHADOW = (20, 12, 16, 255), (0, 0, 0, 70)


def ell(c, cx, cy, rx, ry, col):
    for y in range(32):
        for x in range(32):
            dx, dy = (x + 0.5 - cx) / rx, (y + 0.5 - cy) / ry
            if dx * dx + dy * dy <= 1:
                c[y, x] = col


def px(c, pts, col):
    for x, y in pts:
        if 0 <= x < 32 and 0 <= y < 32:
            c[y, x] = col


def outline(c):
    a = c[..., 3] > 100
    o = np.zeros_like(a)
    for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        o |= np.roll(np.roll(a, dy, 0), dx, 1)
    o &= ~a
    c[o] = OUTL
    return c


def boar(bob=0, legs=0, head=0):
    """bob: body up/down 1px (breathing); legs: 0 standing, 1/2 the two walking poses; head: 1 = snout down (grazing)."""
    c = np.zeros((32, 32, 4), np.uint8)
    by = 13 - bob
    # legs (drawn first, the body covers their tops): front pair near x 9-12, back pair near x 20-23
    sets = {0: ((9, 0), (12, 0), (20, 0), (23, 0)), 1: ((8, 0), (13, -2), (19, -2), (24, 0)), 2: ((10, -2), (11, 0), (21, 0), (22, -2))}[legs]
    for i, (lx, lift) in enumerate(sets):
        col = FUR_DK if i % 2 else MANE
        for y in range(by + 3, 22 + lift):
            px(c, [(lx, y), (lx + 1, y)], col)
        px(c, [(lx, 21 + lift), (lx + 1, 21 + lift)], EYE)                      # little hooves
    # body: a heavy barrel, higher at the shoulders
    ell(c, 17, by + 1, 9.5, 5.6, FUR)
    ell(c, 12, by - 0.5, 5.5, 5.4, FUR)                                         # the hump of the shoulders
    ell(c, 18, by + 3.2, 7, 2.4, FUR_HI)                                        # lighter belly
    ell(c, 17, by + 1, 9.5, 5.6, FUR) if False else None
    for x in range(8, 27):                                                      # shading on the lower flank
        y = by + 5 - (1 if 10 < x < 24 else 0)
        px(c, [(x, y)], FUR_DK)
    # mane: bristles along the spine, from the head to the middle of the back
    for x in range(7, 22):
        top = int(round(by - 5.5 + (x - 7) * 0.22 - (1.2 if x < 13 else 0)))
        px(c, [(x, top), (x, top + 1)], MANE)
        if x % 2 == 0:
            px(c, [(x, top - 1)], MANE)
        if x % 3 == 1:
            px(c, [(x, top + 2)], MANE_HI)
    # tail: a thin flick with a tuft
    px(c, [(26, by - 1), (27, by - 2), (27, by - 3)], FUR_DK)
    px(c, [(28, by - 3), (28, by - 4)], MANE)
    # head: long wedge pointing left and slightly down
    hy = by + head
    ell(c, 7, hy + 0.5, 4.2, 3.6, FUR)
    ell(c, 3.5, hy + 2, 2.6, 2.2, FUR)
    px(c, [(1, hy + 2), (1, hy + 3), (2, hy + 3), (1, hy + 1)], SNOUT)          # the flat snout disc
    px(c, [(0, hy + 2), (0, hy + 3)], SNOUT_DK)
    px(c, [(1, hy + 2)], SNOUT_DK)                                               # nostril
    px(c, [(3, hy + 4), (4, hy + 4), (5, hy + 4)], FUR_DK)                       # jaw line
    # tusk curling up out of the lower jaw
    px(c, [(3, hy + 3), (3, hy + 2), (4, hy + 1)], TUSK)
    # eye and ear
    px(c, [(6, hy - 1)], EYE)
    px(c, [(7, hy - 1)], FUR_DK)
    px(c, [(9, hy - 4), (9, hy - 3), (10, hy - 3), (8, hy - 3)], FUR_DK)        # pointed ear
    px(c, [(9, hy - 5)], MANE)
    px(c, [(10, by - 2), (11, by - 3), (14, by - 3), (16, by - 1), (20, by - 1)], FUR_HI)   # light on the coat
    c = np.roll(c, 2, 1)                                                         # keep the snout off the cell edge
    outline(c)
    # ground shadow under the feet (after the outline so it stays soft)
    for x in range(9, 29):
        for y in (22, 23):
            if c[y, x, 3] == 0 and not (y == 23 and (x < 11 or x > 26)):
                c[y, x] = SHADOW
    return c


def main():
    frames = [boar(0, 0, 0), boar(1, 0, 1), boar(0, 1, 0), boar(0, 2, 0)]
    sheet = np.zeros((64, 64, 4), np.uint8)
    for i, f in enumerate(frames):
        r, k = divmod(i, 2)
        sheet[r * 32:(r + 1) * 32, k * 32:(k + 1) * 32] = f
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    Image.fromarray(sheet, 'RGBA').save(OUT)
    big = Image.fromarray(sheet, 'RGBA').resize((384, 384), Image.NEAREST)
    bg = Image.new('RGBA', big.size, (96, 140, 70, 255)); bg.alpha_composite(big)
    bg.save(PREV)
    print('ok', OUT)


if __name__ == '__main__':
    main()
