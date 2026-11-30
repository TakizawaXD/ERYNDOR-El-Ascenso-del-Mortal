"""Mana potion icon (2026-11-30): grows Assets/Art/UI/Icons/ui_materials_16x16.png by one row of 8 cells (40..47) and draws
the blue mana potion in cell 40. The importer slices row by row from the top, so cells 0..39 keep their numbers.
Run once: python Tools/ArtGen2/mat_icons_mana.py (running it again only redraws cell 40)."""
import os
import numpy as np
from PIL import Image

from mat_icons_extra import SHEET, cell, outline, put


def mana_potion():
    c = cell()
    glass, liq, liq2, cork, shine = (200, 220, 235, 255), (60, 110, 240, 255), (130, 200, 255, 255), (150, 100, 60, 255), (255, 255, 255, 255)
    for y in range(6, 15):
        for x in range(3, 13):
            dx, dy = (x - 7.5) / 4.6, (y - 10.5) / 4.0
            if dx * dx + dy * dy <= 1:
                c[y, x] = liq if y > 8 else glass
    put(c, [(x, y) for x in (6, 7, 8, 9) for y in (3, 4, 5)], glass)
    put(c, [(x, 2) for x in (6, 7, 8, 9)], cork)
    put(c, [(6, 11), (7, 12), (9, 10), (8, 13), (10, 12)], liq2)       # sparkles in the liquid
    put(c, [(5, 8), (5, 9)], shine)
    return outline(c)


def main():
    im = np.array(Image.open(SHEET).convert('RGBA'))
    if im.shape[0] < 96:
        grown = np.zeros((96, im.shape[1], 4), np.uint8)
        grown[:im.shape[0]] = im
        im = grown
    y, x = divmod(40, 8)
    im[y * 16:(y + 1) * 16, x * 16:(x + 1) * 16] = mana_potion()
    Image.fromarray(im, 'RGBA').save(SHEET)
    print('ok', im.shape)


if __name__ == '__main__':
    main()
