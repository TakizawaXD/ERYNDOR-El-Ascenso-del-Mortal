"""Five more material icons in the free cells (35..39) of Assets/Art/UI/Icons/ui_materials_16x16.png:
35 leña (firewood)  36 piedra (stone)  37 alma de jefe (boss soul)  38 poción ignífuga  39 brasa infernal.
Pixel art drawn from code, dark outline like the rest of the sheet."""
import os
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
SHEET = os.path.join(ROOT, 'Assets', 'Art', 'UI', 'Icons', 'ui_materials_16x16.png')
OUT_C = (34, 22, 30, 255)


def cell():
    return np.zeros((16, 16, 4), np.uint8)


def outline(c):
    a = c[..., 3] > 0
    o = np.zeros_like(a)
    for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        o |= np.roll(np.roll(a, dy, 0), dx, 1)
    o &= ~a
    c[o] = OUT_C
    return c


def put(c, pts, col):
    for x, y in pts:
        if 0 <= x < 16 and 0 <= y < 16:
            c[y, x] = col


def firewood():
    c = cell()
    bark, dark, ring, core = (140, 88, 48, 255), (96, 58, 34, 255), (222, 184, 122, 255), (186, 140, 84, 255)
    for (y0, x0) in ((9, 2), (9, 8), (5, 5)):           # three logs, ends facing us
        for y in range(y0, y0 + 5):
            for x in range(x0, x0 + 6):
                dx, dy = x - (x0 + 2.5), y - (y0 + 2)
                if dx * dx / 7.5 + dy * dy / 5.5 <= 1:
                    c[y, x] = ring if dx * dx + dy * dy > 1.5 else core
        put(c, [(x0 + 5, y) for y in range(y0 + 1, y0 + 4)], bark)
        put(c, [(x0 + 2, y0 + 2)], dark)
    put(c, [(3, 14), (4, 14), (9, 14), (10, 14)], dark)
    return outline(c)


def stone():
    c = cell()
    hi, mid, lo = (190, 186, 196, 255), (138, 134, 150, 255), (96, 92, 110, 255)
    for y in range(4, 14):
        for x in range(2, 15):
            dx, dy = (x - 8) / 6.2, (y - 9.2) / 4.8
            if dx * dx + dy * dy <= 1:
                c[y, x] = hi if dy < -0.35 and dx < 0.3 else lo if dy > 0.45 else mid
    put(c, [(6, 9), (7, 10), (10, 8), (11, 8)], lo)
    return outline(c)


def soul():
    c = cell()
    core, mid, edge = (240, 240, 255, 255), (150, 170, 255, 255), (110, 70, 220, 255)
    for y in range(2, 15):
        for x in range(3, 13):
            w = (y - 2) / 12.0
            half = 1.2 + 3.6 * np.sin(min(1.0, w * 1.25) * np.pi / 2) * (1 if y < 13 else 0.7)
            sway = 1.2 * np.sin(y * 0.7)
            d = abs(x - 8 - sway * (1 - w))
            if d <= half:
                c[y, x] = core if d < half * 0.35 and y > 7 else mid if d < half * 0.7 else edge
    put(c, [(6, 10), (9, 10)], (40, 20, 80, 255))          # two eyes: a trapped soul
    return outline(c)


def fire_potion():
    c = cell()
    glass, liq, liq2, cork = (200, 220, 230, 255), (240, 96, 40, 255), (255, 190, 70, 255), (150, 100, 60, 255)
    for y in range(6, 15):
        for x in range(3, 13):
            dx, dy = (x - 7.5) / 4.6, (y - 10.5) / 4.0
            if dx * dx + dy * dy <= 1:
                c[y, x] = liq if y > 8 else glass
    put(c, [(x, y) for x in (6, 7, 8, 9) for y in (3, 4, 5)], glass)
    put(c, [(x, 2) for x in (6, 7, 8, 9)], cork)
    put(c, [(6, 11), (7, 12), (9, 10), (8, 13)], liq2)
    put(c, [(5, 8), (5, 9)], (255, 255, 255, 255))
    return outline(c)


def ember():
    c = cell()
    rock, hot, glow, white = (70, 30, 30, 255), (200, 50, 30, 255), (255, 140, 40, 255), (255, 230, 150, 255)
    for y in range(5, 14):
        for x in range(3, 14):
            dx, dy = (x - 8.5) / 5.2, (y - 9.5) / 4.2
            if dx * dx + dy * dy <= 1:
                c[y, x] = rock
    for (x, y, col) in ((6, 8, hot), (7, 9, glow), (8, 9, white), (9, 10, glow), (10, 9, hot), (8, 11, hot), (5, 10, hot),
                        (11, 11, glow), (9, 7, hot)):
        c[y, x] = col
    put(c, [(7, 3), (9, 2), (8, 4)], glow)                  # sparks
    return outline(c)


def main():
    im = np.array(Image.open(SHEET).convert('RGBA'))
    for idx, fn in ((35, firewood), (36, stone), (37, soul), (38, fire_potion), (39, ember)):
        y, x = divmod(idx, 8)
        im[y * 16:(y + 1) * 16, x * 16:(x + 1) * 16] = fn()
    Image.fromarray(im, 'RGBA').save(SHEET)
    big = Image.fromarray(im[64:80], 'RGBA').resize((128 * 4, 16 * 4), Image.NEAREST)
    prev = os.path.join(ROOT, 'Documentation', 'CharacterPreviews', 'mat_icons_extra.png')
    big.save(prev)
    print('ok', prev)


if __name__ == '__main__':
    main()
