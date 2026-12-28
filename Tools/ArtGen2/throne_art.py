"""The throne room of King Aldric (2026-12-07): a gilded throne of red velvet on a stone dais, and a royal carpet.

  python Tools/ArtGen2/throne_art.py  -> Assets/Game/Resources/South/Art/royal_throne.png, royal_carpet.png, royal_dais.png
"""
import os
import numpy as np
from PIL import Image
from south_art import OUT, meta_for

G, GD, GL = (232, 192, 80), (168, 128, 40), (255, 228, 140)       # gold
R, RD, RL = (164, 28, 40), (104, 14, 26), (210, 60, 64)          # velvet
S, SD, SL = (118, 112, 128), (78, 72, 90), (158, 152, 170)       # stone
OL = (30, 20, 26)


def canvas(w, h): return np.zeros((h, w, 4), np.uint8)


def px(a, x, y, c):
    if 0 <= x < a.shape[1] and 0 <= y < a.shape[0]: a[y, x] = (*c, 255)


def rect(a, x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1): px(a, x, y, c)


def outline(a):
    m = a[:, :, 3] > 0
    o = np.zeros_like(m)
    o[1:] |= m[:-1]; o[:-1] |= m[1:]; o[:, 1:] |= m[:, :-1]; o[:, :-1] |= m[:, 1:]
    o &= ~m
    a[o] = (*OL, 255)
    return a


def save(a, name, pivot=(0.5, 0.0)):
    path = os.path.join(OUT, name + '.png')
    Image.fromarray(a, 'RGBA').save(path)
    if not os.path.exists(path + '.meta'): meta_for(path, pivot=pivot)
    print('saved', path)


def throne():
    W, H = 26, 40
    a = canvas(W, H)
    cx = W // 2
    # tall back: gold frame, velvet panel, a crown crest on top
    rect(a, cx - 8, 6, cx + 7, 27, G)
    rect(a, cx - 6, 9, cx + 5, 26, R)
    for y in range(9, 27):
        px(a, cx - 6, y, RL); px(a, cx + 5, y, RD)
    for y in range(11, 25, 4):                                    # buttons of the tufted velvet
        for x in (cx - 3, cx + 2): px(a, x, y, RD)
    for y in range(6, 28): px(a, cx - 8, y, GL); px(a, cx + 7, y, GD)
    # crest: three points and a jewel
    for i, x in enumerate((cx - 6, cx - 1, cx + 4)):
        rect(a, x, 2 if i == 1 else 3, x + 1, 6, G); px(a, x, 1 if i == 1 else 2, GL)
    rect(a, cx - 2, 4, cx + 1, 6, G); px(a, cx - 1, 5, (90, 200, 255)); px(a, cx, 5, (60, 150, 230))
    # arms and seat
    rect(a, cx - 10, 24, cx - 7, 31, G); rect(a, cx + 6, 24, cx + 9, 31, GD)
    px(a, cx - 10, 24, GL); px(a, cx + 9, 24, GL)
    rect(a, cx - 7, 27, cx + 6, 31, R); rect(a, cx - 7, 27, cx + 6, 27, RL)
    rect(a, cx - 8, 32, cx + 7, 33, G)
    # legs
    rect(a, cx - 8, 34, cx - 6, 38, GD); rect(a, cx + 5, 34, cx + 7, 38, GD)
    px(a, cx - 8, 34, GL); px(a, cx + 5, 34, GL)
    return outline(a)


def dais():
    W, H = 64, 22
    a = canvas(W, H)
    rect(a, 1, 2, W - 2, H - 2, S)
    rect(a, 1, 2, W - 2, 3, SL)
    rect(a, 1, H - 4, W - 2, H - 2, SD)
    for x in range(1, W - 1, 8): rect(a, x, 4, x, H - 5, SD)    # slab joints
    rect(a, 6, 7, W - 7, 13, S); rect(a, 6, 7, W - 7, 7, SL)     # upper step
    # red carpet down the middle of the dais
    rect(a, W // 2 - 9, 2, W // 2 + 8, H - 2, R)
    rect(a, W // 2 - 9, 2, W // 2 - 8, H - 2, G); rect(a, W // 2 + 7, 2, W // 2 + 8, H - 2, G)
    return outline(a)


def carpet():
    W, H = 18, 96
    a = canvas(W, H)
    rect(a, 0, 0, W - 1, H - 1, R)
    rect(a, 0, 0, 1, H - 1, G); rect(a, W - 2, 0, W - 1, H - 1, G)
    rect(a, 2, 0, 2, H - 1, RD); rect(a, W - 3, 0, W - 3, H - 1, RD)
    for y in range(6, H - 4, 12):                                 # a small gold lozenge every few steps
        cx = W // 2
        for d in range(3):
            px(a, cx - d, y + d, GD); px(a, cx + d - 1, y + d, GD)
            px(a, cx - d, y + 5 - d, GD); px(a, cx + d - 1, y + 5 - d, GD)
    rect(a, 0, H - 2, W - 1, H - 1, GD)
    for x in range(1, W, 3): px(a, x, H - 1, GL)                  # fringe
    return a


if __name__ == '__main__':
    save(throne(), 'royal_throne')
    save(dais(), 'royal_dais')
    save(carpet(), 'royal_carpet')
    big = Image.new('RGBA', (140, 140), (40, 34, 50, 255))
    for name, xy in (('royal_carpet', (10, 20)), ('royal_dais', (40, 80)), ('royal_throne', (58, 40))):
        im = Image.open(os.path.join(OUT, name + '.png')); big.alpha_composite(im, xy)
    big.resize((420, 420), Image.NEAREST).save(os.path.join(os.path.dirname(__file__), 'previews', 'throne_preview.png'))
