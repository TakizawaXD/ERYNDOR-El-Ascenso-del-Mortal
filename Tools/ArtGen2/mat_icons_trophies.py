"""Trophy icons (2026-12-04): every kind of enemy drops something of its own. Grows
Assets/Art/UI/Icons/ui_materials_16x16.png to 7 rows (cells 0..55) and draws cells 41..50:
41 hueso  42 oreja de goblin  43 ala de murcielago  44 piel de lobo  45 cuerno de diablillo  46 cuerno de demonio
47 ectoplasma  48 fragmento de filacteria  49 pagina prohibida  50 corazon de escarcha  51 colmillo de jabali.
The importer slices row by row from the top, so the old cells keep their numbers. Safe to run again (it only redraws these)."""
import numpy as np
from PIL import Image

from mat_icons_extra import SHEET, cell, outline, put


def rgba(*c):
    return tuple(c) + (255,) if len(c) == 3 else tuple(c)


def disc(c, cx, cy, rx, ry, col):
    for y in range(16):
        for x in range(16):
            dx, dy = (x + 0.5 - cx) / rx, (y + 0.5 - cy) / ry
            if dx * dx + dy * dy <= 1:
                c[y, x] = col


def bone():
    c = cell()
    lt, md, dk = rgba(240, 232, 210), rgba(206, 194, 166), rgba(160, 146, 118)
    for i in range(4, 12):                       # the shaft, corner to corner
        put(c, [(i, 15 - i), (i + 1, 15 - i), (i, 14 - i)], md)
        put(c, [(i, 14 - i)], lt)
    for (x, y) in ((2, 11), (4, 13), (11, 2), (13, 4)):   # the knobs at both ends
        disc(c, x + 0.5, y + 0.5, 1.8, 1.8, lt)
    put(c, [(3, 13), (12, 3), (5, 12)], dk)
    return outline(c)


def goblin_ear():
    c = cell()
    sk, hi, dk, inner = rgba(120, 170, 70), rgba(170, 214, 110), rgba(76, 116, 44), rgba(200, 110, 110)
    for y in range(3, 14):                       # long pointy ear, tip to the upper right
        w = max(1, (y - 2) // 2)
        x0 = 12 - (y - 3)
        for x in range(x0, min(15, x0 + w + 2)):
            c[y, x] = sk
    for y in range(6, 13):
        x0 = 12 - (y - 3) + 1
        put(c, [(x0 + 1, y)], inner)
    put(c, [(12, 3), (11, 4), (10, 5)], hi)
    put(c, [(4, 13), (5, 13), (3, 12)], dk)
    put(c, [(6, 12)], rgba(230, 200, 90))        # a little earring
    return outline(c)


def bat_wing():
    c = cell()
    mem, hi, bone_c = rgba(92, 64, 98), rgba(130, 96, 136), rgba(52, 36, 58)
    for y in range(4, 13):
        for x in range(2, 15):
            if y - 4 <= (x - 2) * 0.9 and not (y >= 10 and x in (5, 6, 9, 10, 13)):
                c[y, x] = mem
    for x in range(2, 15):                       # the arm along the top edge
        put(c, [(x, 4 if x < 12 else 4 + (x - 11))], bone_c)
    for fx in (7, 11):                           # finger bones
        for y in range(5, 12):
            put(c, [(fx - (y - 5) // 3, y)], bone_c)
    put(c, [(4, 6), (8, 6), (9, 7), (12, 8)], hi)
    return outline(c)


def wolf_pelt():
    c = cell()
    fur, hi, dk = rgba(132, 132, 142), rgba(186, 186, 196), rgba(86, 86, 98)
    disc(c, 8, 8.5, 5.6, 4.6, fur)
    for (x, y) in ((2, 4), (13, 4), (2, 13), (13, 13)):          # the four legs of the hide
        disc(c, x + 0.5, y + 0.5, 1.6, 1.6, fur)
    put(c, [(8, 1), (7, 2), (8, 2), (9, 2)], fur)                # head end
    put(c, [(15, 9), (15, 10), (14, 10)], dk)                    # tail
    for y in range(4, 14):
        put(c, [(8, y)], dk if y % 3 else fur)                   # darker stripe down the back
    put(c, [(5, 6), (6, 5), (10, 6), (11, 7), (5, 11)], hi)
    return outline(c)


def horn(base, hi, dk, big):
    c = cell()
    pts = [(3, 14), (4, 13), (5, 12), (6, 11), (7, 9), (8, 8), (9, 6), (10, 5), (11, 4), (12, 3), (12, 2), (13, 1)] if big else \
          [(5, 13), (6, 12), (7, 11), (8, 9), (9, 8), (10, 6), (10, 5), (11, 4)]
    n = len(pts)
    for i, (x, y) in enumerate(pts):
        w = int(round((1 - i / n) * (4 if big else 3)))
        for k in range(-w, w + 1):
            put(c, [(x + k, y)], base)
        put(c, [(x - w, y)], hi)
        if i % 3 == 1:
            put(c, [(x + w, y)], dk)                             # ridges
    return outline(c)


def ectoplasm():
    c = cell()
    g, hi, dk = rgba(120, 230, 200, 230), rgba(220, 255, 245), rgba(60, 160, 150, 230)
    disc(c, 8, 9, 5.5, 4.5, g)
    disc(c, 6, 5.5, 2.6, 2.6, g)
    put(c, [(4, 13), (4, 14), (8, 14), (8, 15), (11, 13), (11, 14)], g)     # drips
    put(c, [(5, 5), (6, 4), (5, 8), (7, 8)], hi)
    put(c, [(10, 11), (11, 10), (12, 9)], dk)
    return outline(c)


def phylactery():
    c = cell()
    glass, soul, soul2, gold = rgba(160, 120, 210), rgba(200, 90, 255), rgba(255, 200, 255), rgba(220, 180, 70)
    pts = [(5, 4), (11, 5), (12, 11), (7, 13), (3, 9)]           # a jagged shard
    for y in range(16):
        for x in range(16):
            inside = True
            for i in range(len(pts)):
                (x0, y0), (x1, y1) = pts[i], pts[(i + 1) % len(pts)]
                if (x1 - x0) * (y + 0.5 - y0) - (y1 - y0) * (x + 0.5 - x0) < 0:
                    inside = False
                    break
            if inside:
                c[y, x] = glass
    disc(c, 8, 8.5, 2.2, 2.2, soul)
    put(c, [(8, 8), (7, 9)], soul2)
    put(c, [(5, 5), (6, 5), (7, 5), (8, 5)], gold)               # the gold rim of the flask
    return outline(c)


def forbidden_page():
    c = cell()
    paper, dk, ink, red = rgba(214, 196, 150), rgba(160, 136, 92), rgba(60, 40, 50), rgba(190, 40, 50)
    for y in range(2, 15):
        for x in range(3, 13):
            if not ((x == 12 and y > 11) or (x == 3 and y < 4)):
                c[y, x] = paper
    for y in (4, 6, 8, 10):
        put(c, [(x, y) for x in range(5, 11) if (x + y) % 4]  , ink)
    disc(c, 8.5, 12, 1.6, 1.6, red)                              # a blood seal
    put(c, [(12, 3), (12, 4), (3, 13), (3, 14), (11, 14)], dk)
    return outline(c)


def frost_heart():
    c = cell()
    ice, hi, dk, core = rgba(140, 210, 245), rgba(235, 250, 255), rgba(70, 130, 200), rgba(200, 240, 255)
    disc(c, 5.5, 6, 3.2, 3.2, ice)
    disc(c, 10.5, 6, 3.2, 3.2, ice)
    for y in range(6, 15):
        half = max(0, int(round(6.5 - (y - 6) * 0.8)))
        for x in range(8 - half, 8 + half):
            c[y, x] = ice
    put(c, [(4, 4), (5, 4), (4, 5), (10, 4)], hi)
    put(c, [(7, 8), (8, 8), (8, 9), (7, 10)], core)
    put(c, [(11, 9), (10, 11), (9, 12), (12, 7)], dk)
    return outline(c)


def boar_tusk():
    c = cell()
    ivory, hi, dk, root = rgba(244, 236, 214), rgba(255, 255, 250), rgba(190, 176, 146), rgba(150, 110, 80)
    # centre line of the curve, from the root (bottom left) to the tip (top right), and its thickness
    spine = [(3, 12), (4, 13), (5, 13), (6, 13), (7, 12), (8, 12), (9, 11), (10, 10), (11, 9), (12, 7), (12, 6), (13, 5), (13, 4), (13, 3)]
    for i, (x, y) in enumerate(spine):
        r = 2 if i < 6 else 1 if i < 11 else 0
        for dy in range(-r, r + 1):
            put(c, [(x, y + dy)], ivory)
            if i > 4:
                put(c, [(x - 1, y + dy)], ivory)
    put(c, [(2, 11), (2, 12), (2, 13), (3, 11), (3, 13), (3, 14), (4, 14)], root)
    put(c, [(5, 14), (6, 14), (7, 14), (8, 14), (9, 13), (10, 12), (11, 11), (12, 9)], dk)
    put(c, [(5, 11), (7, 10), (9, 9), (11, 6), (12, 4)], hi)
    return outline(c)


ICONS = {
    41: bone,
    42: goblin_ear,
    43: bat_wing,
    44: wolf_pelt,
    45: lambda: horn(rgba(196, 70, 50), rgba(240, 130, 90), rgba(120, 36, 30), False),
    46: lambda: horn(rgba(60, 40, 52), rgba(130, 96, 110), rgba(30, 18, 26), True),
    47: ectoplasm,
    48: phylactery,
    49: forbidden_page,
    50: frost_heart,
    51: boar_tusk,
}


def main():
    im = np.array(Image.open(SHEET).convert('RGBA'))
    if im.shape[0] < 112:
        grown = np.zeros((112, im.shape[1], 4), np.uint8)
        grown[:im.shape[0]] = im
        im = grown
    for idx, draw in ICONS.items():
        y, x = divmod(idx, 8)
        im[y * 16:(y + 1) * 16, x * 16:(x + 1) * 16] = draw()
    Image.fromarray(im, 'RGBA').save(SHEET)
    big = Image.fromarray(im[80:112], 'RGBA').resize((128 * 6, 32 * 6), Image.NEAREST)
    bg = Image.new('RGBA', big.size, (40, 32, 52, 255)); bg.alpha_composite(big)
    bg.save(__file__.replace('mat_icons_trophies.py', 'previews/mat_icons_trophies.png'))
    print('ok', im.shape)


if __name__ == '__main__':
    main()
