"""Scenery of the new biomes of the Southern Lands (2026-12-07): cherry trees and bamboo, acacias of the savanna,
petrified trees, salt and crystal, graves and dead trees of the haunted moor, mangroves, sky ruins, dunes, ice
spikes, fairy flowers, obsidian and vents, corrupted crystal, driftwood left by the floods.

  python Tools/ArtGen2/biome_art.py  -> Assets/Game/Resources/South/Art/*.png (+ .meta, pivot at the foot, 16 px/unit)
"""
import math, os, random
from PIL import Image
from kit import C, P, hx
import south_art as SA
from south_art import finish, shadow, leaves, save, OUT, ROOT

P.update({k: hx(v) for k, v in dict(
    ch='#f4a6c8', ch_lt='#ffd0e4', ch_dk='#c86f9a', ch_bk='#7a3a5e',          # cherry blossom
    bb='#7fb84a', bb_lt='#b4e070', bb_dk='#4d7f2a',                          # bamboo
    ac='#7a9a3a', ac_lt='#a8c458', ac_dk='#4e6a24',                          # acacia
    pt='#8a8590', pt_lt='#b4afba', pt_dk='#5c5764', pt_bk='#3a3640',          # petrified stone
    sa='#f4f2ec', sa_md='#d8d4ca', sa_dk='#aaa498',                          # salt
    cy='#7cc8ff', cy_lt='#d0f0ff', cy_dk='#3a78c8', cy_bk='#1e3c78',          # crystal blue
    cv='#c08cff', cv_lt='#ecd4ff', cv_dk='#7a46c8', cv_bk='#3c1e6a',          # crystal violet / corruption
    gs='#7c7f86', gs_lt='#a6a9b0', gs_dk='#4e5158',                          # grave stone
    dw='#5a4636', dw_lt='#7c6450', dw_dk='#3a2c22',                          # dead wood
    ic='#d8f4ff', ic_md='#9ed8f0', ic_dk='#5aa0c8',                          # ice
    ob='#2a2238', ob_lt='#4a3d60', ob_dk='#17121f', lv='#ff7a2a',            # obsidian, lava glow
    ru='#d6cdb8', ru_lt='#f0e8d6', ru_dk='#a49a84',                          # sky ruins
    dg='#c8b46a', dg_lt='#e6d48a', dg_dk='#9a8640',                          # dry grass
    ff='#ffe36a', fp='#ff8ad0', fb='#8ae0ff',                                # fairy flowers
).items()})


def trunk(c, cx, g, top, w0=3, cols=('w_lt', 'w_dk'), bend=0.0):
    for y in range(top, g + 1):
        hw = w0 + max(0, y - (g - 5)) * 1.0
        b = math.sin((g - y) / 12) * bend
        for x in range(int(cx - hw + b), int(cx + hw + b) + 1): c.px(x, y, cols[0] if x < cx + b else cols[1])


def cherry_tree(seed=0, w=56, h=70):
    c = C(w, h); shadow(c, w, h, 14); g = h - 4; r = random.Random(seed)
    trunk(c, w / 2, g, g - 34, 3, ('dw_lt', 'dw_dk'), 3)
    for (ox, oy, rx, ry) in ((-13, -38, 13, 10), (13, -40, 13, 10), (0, -50, 17, 12), (-5, -32, 10, 6), (8, -30, 9, 6)):
        leaves(c, w / 2 + ox, g + oy, rx, ry, cols=('ch', 'ch_lt', 'ch_dk'), seed=seed + ox)
    for _ in range(8): c.px(r.uniform(8, w - 8), g + r.uniform(-2, 2), 'ch_lt')            # fallen petals
    return finish(c, 'ch_bk')


def bamboo(seed=0):
    w, h = 30, 64; c = C(w, h); g = h - 2; r = random.Random(seed)
    for k in range(5):
        x = 4 + k * 5 + r.randint(-1, 1); top = r.randint(2, 18)
        for y in range(top, g + 1):
            c.px(x, y, 'bb_lt'); c.px(x + 1, y, 'bb'); c.px(x + 2, y, 'bb_dk')
            if (y - top) % 9 == 0: c.rect(x, y, x + 2, y, 'bb_dk')
        for j in range(3):
            ly = top + 6 + j * 12
            for t in range(6): c.px(x + 3 + t, ly - t // 2, 'g_md'); c.px(x - 1 - t, ly + 2 - t // 2, 'g_md')
    return finish(c, 'g_ol2')


def acacia(seed=0):
    w, h = 70, 56; c = C(w, h); shadow(c, w, h, 12); g = h - 4
    trunk(c, w / 2, g, g - 30, 2, ('dw_lt', 'dw_dk'), 4)
    for sx in (-1, 1):
        for t in range(14): c.px(w / 2 + sx * t, g - 26 - t * 0.6, 'dw_dk'); c.px(w / 2 + sx * t, g - 25 - t * 0.6, 'dw')
    c.ellipse(w / 2, g - 38, 30, 6, 'ac_dk'); c.ellipse(w / 2, g - 40, 28, 5, 'ac'); c.ellipse(w / 2 - 6, g - 42, 16, 3, 'ac_lt')
    return finish(c, 'g_ol2')


def petrified_tree(seed=0):
    w, h = 44, 64; c = C(w, h); shadow(c, w, h, 10); g = h - 3; r = random.Random(seed)
    trunk(c, w / 2, g, g - 44, 3, ('pt_lt', 'pt_dk'), 2)
    for k in range(4):                                                                   # broken branches of stone
        y0 = g - 20 - k * 7; sx = 1 if k % 2 else -1; L = r.randint(8, 14)
        for t in range(L): c.px(w / 2 + sx * (3 + t), y0 - t * 0.7, 'pt'); c.px(w / 2 + sx * (3 + t), y0 - t * 0.7 + 1, 'pt_dk')
    for _ in range(6): c.px(w / 2 + r.uniform(-3, 3), g - r.uniform(4, 40), 'pt_bk')        # cracks
    return finish(c, 'pt_bk')


def salt_crystal(seed=0):
    w, h = 26, 22; c = C(w, h); shadow(c, w, h, 8); g = h - 3; r = random.Random(seed)
    for k in range(4):
        x = 5 + k * 5 + r.randint(-1, 1); top = g - r.randint(5, 13)
        c.rect(x, top, x + 3, g, 'sa_md'); c.rect(x, top, x + 1, g, 'sa'); c.rect(x, top, x + 3, top, 'sa')
    return finish(c, 'sa_dk')


def crystal(cols=('cy', 'cy_lt', 'cy_dk', 'cy_bk'), seed=0, w=26, h=34):
    c = C(w, h); shadow(c, w, h, 8); g = h - 3; r = random.Random(seed)
    for k, (dx, hh, lean) in enumerate(((0, 26, 0), (-6, 16, -0.3), (6, 19, 0.3), (-2, 10, -0.15), (3, 12, 0.2))):
        for y in range(g - hh, g + 1):
            t = (g - y) / hh
            half = max(0.6, 2.8 * (1 - t ** 3))
            x0 = w / 2 + dx + (g - y) * lean
            for x in range(int(x0 - half), int(x0 + half) + 1): c.px(x, y, cols[1] if x < x0 - 0.5 else cols[0] if x < x0 + 1 else cols[2])
    return finish(c, cols[3])


def gravestone(seed=0):
    w, h = 18, 22; c = C(w, h); shadow(c, w, h, 6); g = h - 3
    if seed % 2 == 0:
        c.rect(4, g - 13, 13, g, 'gs'); c.ellipse(8.5, g - 13, 4.5, 3.5, 'gs'); c.rect(4, g - 13, 5, g, 'gs_lt'); c.rect(12, g - 13, 13, g, 'gs_dk')
        c.rect(7, g - 11, 10, g - 11, 'gs_dk'); c.rect(8, g - 13, 9, g - 7, 'gs_dk')
    else:
        c.rect(7, g - 16, 10, g, 'gs'); c.rect(3, g - 12, 14, g - 9, 'gs'); c.rect(7, g - 16, 7, g, 'gs_lt'); c.rect(10, g - 16, 10, g, 'gs_dk')
    c.rect(2, g, 15, g, 'g_dk2')
    return finish(c, 'st_ol')


def dead_tree(seed=0):
    w, h = 40, 56; c = C(w, h); shadow(c, w, h, 9); g = h - 3; r = random.Random(seed)
    trunk(c, w / 2, g, g - 36, 2, ('dw_lt', 'dw_dk'), 3)
    for k in range(5):
        y0 = g - 18 - k * 5; sx = 1 if (k + seed) % 2 else -1; L = r.randint(7, 13)
        for t in range(L): c.px(w / 2 + sx * (2 + t), y0 - t * (0.4 + 0.1 * k) - (t / 4) ** 2, 'dw_dk')
    return finish(c, 'ash_bk')


def mangrove(seed=0):
    w, h = 56, 64; c = C(w, h); g = h - 3; r = random.Random(seed)
    for k in range(6):                                                                   # arching roots over the water
        x0 = 6 + k * 9; top = g - 14
        for t in range(16):
            x = x0 + (w / 2 - x0) * t / 15; y = g - math.sin(t / 15 * math.pi / 2) * 14
            c.px(x, y, 'dw'); c.px(x, y + 1, 'dw_dk')
    trunk(c, w / 2, g - 12, g - 38, 2, ('dw_lt', 'dw_dk'))
    for (ox, oy, rx, ry) in ((-12, -40, 13, 8), (12, -42, 13, 8), (0, -50, 15, 9)):
        leaves(c, w / 2 + ox, g + oy, rx, ry, cols=('lf_dk', 'lf', 'lf_bk'), seed=seed + ox)
    return finish(c, 'lf_bk')


def ruin_column(seed=0):
    w, h = 18, 52; c = C(w, h); shadow(c, w, h, 6); g = h - 3; top = g - (40 if seed % 2 == 0 else 26)
    c.rect(3, g - 4, 14, g, 'ru_dk'); c.rect(5, top, 12, g - 4, 'ru'); c.rect(5, top, 6, g - 4, 'ru_lt'); c.rect(11, top, 12, g - 4, 'ru_dk')
    for x in (7, 9): c.rect(x, top + 2, x, g - 6, 'ru_dk')
    if seed % 2 == 0: c.rect(3, top - 3, 14, top, 'ru'); c.rect(3, top - 3, 14, top - 3, 'ru_lt')
    else:
        for x in range(5, 13): c.px(x, top - (x * 7 % 3), 'ru_dk')                         # broken top
    c.px(6, top + 10, 'lf'); c.px(7, top + 11, 'lf'); c.px(11, g - 10, 'lf_dk')
    return finish(c, 'st_ol')


def ruin_arch():
    w, h = 50, 54; c = C(w, h); shadow(c, w, h); g = h - 3
    for x0 in (4, w - 14):
        c.rect(x0, g - 38, x0 + 9, g, 'ru'); c.rect(x0, g - 38, x0 + 1, g, 'ru_lt'); c.rect(x0 + 8, g - 38, x0 + 9, g, 'ru_dk')
    for x in range(4, w - 4):
        t = (x - w / 2) / (w / 2 - 4)
        y = g - 38 - (1 - t * t) * 10
        c.rect(x, y - 5, x, y, 'ru'); c.px(x, y - 5, 'ru_lt')
    for x in range(14, w - 14): c.px(x, g - 38 + (x % 3), (0, 0, 0, 0))
    return finish(c, 'st_ol')


def dune_grass(seed=0):
    w, h = 20, 14; c = C(w, h); g = h - 2; r = random.Random(seed)
    for k in range(7):
        x = 3 + k * 2.2; L = r.randint(5, 10); lean = r.uniform(-0.5, 0.5)
        for t in range(L): c.px(x + t * lean, g - t, 'dg_lt' if t > L - 3 else 'dg')
    return finish(c, 'dg_dk')


def savanna_grass(seed=0):
    w, h = 22, 20; c = C(w, h); g = h - 2; r = random.Random(seed)
    for k in range(9):
        x = 2 + k * 2.1; L = r.randint(8, 15); lean = r.uniform(-0.35, 0.35)
        for t in range(L): c.px(x + t * lean, g - t, 'dg_lt' if t > L - 4 else 'dg' if t > 3 else 'dg_dk')
    return finish(c, 'w_ol')


def ice_spike(seed=0):
    w, h = 22, 36; c = C(w, h); shadow(c, w, h, 7); g = h - 3
    for (dx, hh) in ((0, 30), (-5, 18), (5, 22)):
        for y in range(g - hh, g + 1):
            half = 3.2 * (y - (g - hh)) / hh + 0.4
            for x in range(int(w / 2 + dx - half), int(w / 2 + dx + half) + 1): c.px(x, y, 'ic' if x < w / 2 + dx else 'ic_md')
    return finish(c, 'ic_dk')


def fairy_flowers(seed=0):
    w, h = 22, 14; c = C(w, h); g = h - 2; r = random.Random(seed)
    for k in range(6):
        x = r.uniform(3, w - 3); y = g - r.randint(3, 8)
        c.rect(x, y, x, g, 'g_md')
        c.ellipse(x, y, 1.6, 1.6, ['ff', 'fp', 'fb'][k % 3]); c.px(x, y, 'sn')
    return finish(c, 'g_ol2')


def fairy_ring():
    w, h = 40, 22; c = C(w, h)
    for k in range(11):
        a = k / 11 * math.tau
        x = w / 2 + math.cos(a) * 16; y = h / 2 + math.sin(a) * 7
        c.rect(x, y, x, y + 2, 'ms'); c.ellipse(x, y, 2, 1.4, 'mc' if k % 3 else 'mb')
    return finish(c, 'pu_dk')


def obsidian_spike(seed=0):
    w, h = 26, 40; c = C(w, h); shadow(c, w, h, 8); g = h - 3
    for (dx, hh, lean) in ((0, 34, 0.05), (-6, 20, -0.25), (7, 24, 0.2)):
        for y in range(g - hh, g + 1):
            half = 3.6 * (y - (g - hh)) / hh + 0.4; x0 = w / 2 + dx + (g - y) * lean
            for x in range(int(x0 - half), int(x0 + half) + 1): c.px(x, y, 'ob_lt' if x < x0 else 'ob')
    for y in range(g - 10, g): c.px(w / 2 + 1, y, 'lv')                                    # a glowing seam
    return finish(c, 'ob_dk')


def vent():
    w, h = 26, 14; c = C(w, h); g = h - 3
    c.ellipse(w / 2, g - 3, 11, 4, 'ash_dk'); c.ellipse(w / 2, g - 3, 6, 2, 'lava_dk'); c.ellipse(w / 2, g - 3, 3, 1, 'lv')
    return finish(c, 'ash_bk')


def driftwood(seed=0):
    w, h = 30, 12; c = C(w, h); g = h - 3
    c.rect(3, g - 3, w - 5, g, 'dw'); c.rect(3, g - 3, w - 5, g - 3, 'dw_lt'); c.rect(3, g, w - 5, g, 'dw_dk')
    c.rect(w - 10, g - 7, w - 8, g - 3, 'dw_dk'); c.px(8, g - 1, 'lf_dk'); c.px(15, g - 4, 'lf')
    return finish(c, 'w_ol')


JOBS = {
    'cherry_tree': lambda: cherry_tree(0), 'cherry_tree_b': lambda: cherry_tree(3, 50, 62), 'bamboo': lambda: bamboo(0), 'bamboo_b': lambda: bamboo(5),
    'acacia': lambda: acacia(0), 'petrified_tree': lambda: petrified_tree(0), 'petrified_tree_b': lambda: petrified_tree(7),
    'salt_crystal': lambda: salt_crystal(0), 'salt_crystal_b': lambda: salt_crystal(4),
    'crystal': lambda: crystal(), 'crystal_b': lambda: crystal(('cv', 'cv_lt', 'cv_dk', 'cv_bk'), 2, 22, 28),
    'corrupt_crystal': lambda: crystal(('cv_dk', 'cv', 'cv_bk', (12, 4, 24, 255)), 5, 24, 30),
    'gravestone': lambda: gravestone(0), 'gravestone_b': lambda: gravestone(1), 'dead_tree': lambda: dead_tree(0), 'dead_tree_b': lambda: dead_tree(3),
    'mangrove': lambda: mangrove(0), 'ruin_column': lambda: ruin_column(0), 'ruin_column_b': lambda: ruin_column(1), 'ruin_arch': ruin_arch,
    'dune_grass': lambda: dune_grass(0), 'savanna_grass': lambda: savanna_grass(0), 'ice_spike': lambda: ice_spike(0),
    'fairy_flowers': lambda: fairy_flowers(0), 'fairy_ring': fairy_ring, 'obsidian_spike': lambda: obsidian_spike(0), 'vent': vent,
    'driftwood': lambda: driftwood(0),
}


if __name__ == '__main__':
    for k, f in JOBS.items(): save(f(), k)
    ims = [Image.open(os.path.join(OUT, k + '.png')) for k in JOBS]
    W = 1000; x = y = 0; rowh = 0; pos = []
    for im in ims:
        if x + im.width * 3 > W: x = 0; y += rowh + 6; rowh = 0
        pos.append((x, y)); x += im.width * 3 + 6; rowh = max(rowh, im.height * 3)
    sheet = Image.new('RGBA', (W, y + rowh + 6), (70, 100, 70, 255))
    for im, (x, y) in zip(ims, pos): sheet.alpha_composite(im.resize((im.width * 3, im.height * 3), Image.NEAREST), (x, y))
    sheet.save(os.path.join(ROOT, 'Tools', 'ArtGen2', 'previews', 'biome_art_sheet.png'))
    print('saved', len(JOBS))
