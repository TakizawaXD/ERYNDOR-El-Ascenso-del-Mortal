"""Icon 52 (2026-12-05): "Volver a la hoguera" - a rolled parchment with a campfire's flame on it. Draws cell 52 of
Assets/Art/UI/Icons/ui_materials_16x16.png (row 6, column 4). Safe to run again."""
import numpy as np
from PIL import Image

from mat_icons_extra import SHEET, cell, outline, put


def rgba(*c):
    return tuple(c) + (255,)


def return_scroll():
    c = cell()
    paper, shade, dark = rgba(236, 222, 180), rgba(204, 184, 136), rgba(150, 126, 86)
    for y in range(3, 13):                        # the sheet
        for x in range(3, 13):
            c[y, x] = paper if x < 11 else shade
    for x in range(2, 14):                        # the rolls at top and bottom
        c[2, x] = shade; c[13, x] = shade
    put(c, [(2, 2), (13, 2), (2, 13), (13, 13)], dark)
    # the flame: red outside, orange, a yellow heart
    red, org, yel = rgba(200, 50, 30), rgba(250, 140, 40), rgba(255, 230, 110)
    flame = {6: (7, 8), 7: (6, 9), 8: (6, 9), 9: (5, 10), 10: (5, 10)}
    for y, (a, b) in flame.items():
        for x in range(a, b + 1):
            c[y, x] = red
    for y in (5, 6): c[y, 7] = red
    for y, (a, b) in {8: (7, 8), 9: (6, 9), 10: (6, 9)}.items():
        for x in range(a, b + 1):
            c[y, x] = org
    put(c, [(7, 10), (8, 10), (7, 9), (8, 9)], yel)
    put(c, [(5, 11), (6, 11), (9, 11), (10, 11)], dark)   # two logs under it
    return outline(c)


def main():
    im = np.array(Image.open(SHEET).convert('RGBA'))
    y, x = divmod(52, 8)
    im[y * 16:(y + 1) * 16, x * 16:(x + 1) * 16] = return_scroll()
    Image.fromarray(im, 'RGBA').save(SHEET)
    print('ok', im.shape)


if __name__ == '__main__':
    main()
