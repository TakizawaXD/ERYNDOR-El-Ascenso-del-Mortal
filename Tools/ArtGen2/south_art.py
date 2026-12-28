"""Art of the Southern Lands (2026-12-07): every town has its own kind of buildings, none of them the log cabins of the
old world, so you can tell at a glance where you are.

  python Tools/ArtGen2/south_art.py   -> Assets/Game/Resources/South/Art/*.png (+ .meta, pivot at the foot, 16 px/unit)

Aurora (stone city): manor, townhouses, round tower, chapel, guild hall, market stall, fountain.
Mirasol (farmers): plastered farmhouses with tiled roofs, red barn, silo, hay bales.
Ytzalá (jungle): huts on platforms around great trunks, stilt huts with leaf roofs, a totem.
Brotaluz (mushrooms): houses carved in giant mushrooms, a mushroom tower, glowing mushrooms.
Rocaroja (miners): flat-roofed adobe houses with beams, the mine head, an ore cart.
Puerto Coral (fishers): houses on stilts, shell houses, nets drying.
Scenery: jungle trees, ferns, giant mushrooms, cactus, red boulders, coral, castle gates, docks, lamps.
"""
import math, os, shutil, uuid, random
import numpy as np
from PIL import Image
from kit import C, P, SHADOW, hx

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'South', 'Art')
META_SRC = os.path.join(ROOT, 'Assets', 'Art', 'World', 'Nature', 'tree_oak.png.meta')

# extra colours
X = {k: hx(v) for k, v in dict(
    pl='#efe2c6', pl_md='#d8c6a2', pl_dk='#b39c78',          # plaster
    tl='#c8553d', tl_dk='#93372d', tl_lt='#e07b52',          # clay roof tiles
    sl='#4a5a7a', sl_dk='#323d56', sl_lt='#6d7fa3',          # slate
    ad='#c98a5a', ad_lt='#e0a777', ad_dk='#9a6040', ad_sh='#7a4a33',   # adobe
    lf='#4f9a3a', lf_lt='#78c450', lf_dk='#2f6a2a', lf_bk='#1d4520',   # leaves
    th='#d8b45a', th_dk='#a8843a', th_lt='#f0d27a',          # straw
    mc='#d6403a', mc_dk='#9c2a2a', mc_lt='#f07060',          # mushroom cap red
    mb='#3f8fd6', mb_dk='#2a5c9c', mb_lt='#7ccfff',          # mushroom cap blue (glow)
    ms='#ead9c0', ms_dk='#c2ab8a',                            # mushroom stem
    cr='#f08a9a', cr_dk='#c05a70', cr_lt='#ffc0c8',          # coral
    tq='#3aa8a0', tq_dk='#26706c', tq_lt='#6ad8c8',          # teal roofs
    rr='#a8503a', rr_dk='#7a3626', rr_lt='#cc7050',          # red rock
    ob='#2a2238', ob_dk='#17121f', ob_lt='#4a3d60',          # obsidian
    gd='#e8c050', gd_dk='#b08a2a',
).items()}
P.update(X)


def finish(c, ol='w_ol'):
    c.outline(ol)
    return c


def meta_for(png, ppu=16, pivot=(0.5, 0.0), cols=0, cw=0, ch=0):
    src = open(META_SRC, encoding='utf-8').read()
    lines = src.splitlines()
    lines[1] = 'guid: ' + uuid.uuid4().hex
    s = '\n'.join(lines) + '\n'
    s = s.replace('spritePivot: {x: 0.5, y: 0}', f'spritePivot: {{x: {pivot[0]}, y: {pivot[1]}}}')
    open(png + '.meta', 'w', encoding='utf-8', newline='\n').write(s)


def save(c, name):
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, name + '.png')
    im = c.img() if isinstance(c, C) else c
    a = np.array(im); a[a[:, :, 3] == 0] = 0
    Image.fromarray(a, 'RGBA').save(path)
    if not os.path.exists(path + '.meta'): meta_for(path)
    return path


def shadow(c, w, h, rx=None):
    c.ellipse(w / 2, h - 3, (rx or w / 2 - 2), 3.5, SHADOW)


# ---------------------------------------------------------------------- pieces
def door(c, cx, bottom, w=8, h=14, wood=('w_mid', 'w_lt', 'w_dk'), arch=False, frame='st_md'):
    x0, x1 = cx - w // 2, cx + w // 2 - 1
    c.rect(x0 - 1, bottom - h - 1, x1 + 1, bottom, frame)
    c.rect(x0, bottom - h, x1, bottom, wood[0])
    for x in range(x0 + 2, x1, 3): c.rect(x, bottom - h, x, bottom, wood[2])
    c.rect(x0, bottom - h, x1, bottom - h, wood[1])
    if arch:
        c.px(x0, bottom - h, frame); c.px(x1, bottom - h, frame)
        c.rect(x0 + 1, bottom - h - 1, x1 - 1, bottom - h - 1, frame)
    c.px(x1 - 1, bottom - h // 2, 'yl')


def win(c, x, y, w=6, h=6, frame='w_ol', glass='yl', arch=False, cross=True):
    c.rect(x - 1, y - 1, x + w, y + h, frame)
    c.rect(x, y, x + w - 1, y + h - 1, glass)
    c.rect(x, y + h - 2, x + w - 1, y + h - 1, 'yl_dk')
    if cross:
        c.rect(x + w // 2, y, x + w // 2, y + h - 1, frame); c.rect(x, y + h // 2, x + w - 1, y + h // 2, frame)
    if arch:
        c.px(x - 1, y - 1, (0, 0, 0, 0)); c.px(x + w, y - 1, (0, 0, 0, 0)); c.rect(x, y - 2, x + w - 1, y - 2, frame)
    c.px(x, y, 'sn')


def stone_wall(c, x0, y0, x1, y1, cols=('st', 'st_lt', 'st_dk'), bw=6, bh=3):
    for y in range(y0, y1 + 1):
        row = (y - y0) // bh
        for x in range(x0, x1 + 1):
            off = (row % 2) * (bw // 2)
            joint = (y - y0) % bh == bh - 1 or (x - x0 + off) % bw == 0
            k = ((x - x0 + off) // bw * 7 + row * 3) % 5
            col = cols[2] if joint else (cols[1] if k == 0 else cols[0])
            c.px(x, y, col)


def plaster(c, x0, y0, x1, y1, cols=('pl', 'pl_md', 'pl_dk'), seed=1):
    r = random.Random(seed)
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            v = r.random()
            c.px(x, y, cols[1] if v < 0.1 else cols[0])
    c.rect(x0, y1, x1, y1, cols[2])


def timber(c, x0, y0, x1, y1, beam='w_dk'):
    c.rect(x0, y0, x0 + 1, y1, beam); c.rect(x1 - 1, y0, x1, y1, beam)
    c.rect(x0, y0, x1, y0 + 1, beam); c.rect(x0, (y0 + y1) // 2, x1, (y0 + y1) // 2, beam)
    mid = (x0 + x1) // 2
    for i in range(0, (y1 - y0) // 2):
        c.px(x0 + 2 + i, y0 + 2 + i, beam); c.px(x1 - 2 - i, y0 + 2 + i, beam)


def planks(c, x0, y0, x1, y1, cols=('w', 'w_lt', 'w_dk'), vertical=False):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            k = (x - x0) % 4 if vertical else (y - y0) % 4
            c.px(x, y, cols[2] if k == 3 else cols[1] if k == 0 else cols[0])


def gable(c, x0, x1, top, bottom, cols, rows=3, joint=5, overhang=3):
    """a gabled roof seen from the front-top: shingle rows, light left half, dark right half"""
    lt, dk, ol = cols
    w = x1 - x0
    for y in range(top, bottom + 1):
        p = (y - top) / max(1, bottom - top)
        half = 3 + (w / 2 + overhang) * p
        cx = (x0 + x1) / 2
        r = (y - top) // rows
        for x in range(int(cx - half), int(cx + half) + 1):
            left = x < cx
            col = lt if left else dk
            if (y - top) % rows == rows - 1: col = dk if left else ol
            elif (x + (r % 2) * (joint // 2)) % joint == 0: col = dk if left else ol
            c.px(x, y, col)
    c.rect(int((x0 + x1) / 2) - 1, top - 1, int((x0 + x1) / 2) + 1, top + 1, lt)


def hip_roof(c, x0, x1, top, bottom, cols, rows=3):
    """a wide roof with a flat ridge"""
    lt, dk, ol = cols
    for y in range(top, bottom + 1):
        p = (y - top) / max(1, bottom - top)
        ins = int((1 - p) * (x1 - x0) * 0.22)
        for x in range(x0 + ins - 3, x1 - ins + 4):
            col = lt if (y - top) < (bottom - top) * 0.55 else dk
            if (y - top) % rows == rows - 1: col = ol if col == dk else dk
            elif (x + ((y - top) // rows) % 2 * 2) % 5 == 0: col = dk
            c.px(x, y, col)


def cone(c, cx, top, bottom, half, cols, rows=3):
    lt, dk, ol = cols
    for y in range(top, bottom + 1):
        p = (y - top) / max(1, bottom - top)
        hw = 1 + half * p
        for x in range(int(cx - hw), int(cx + hw) + 1):
            col = lt if x < cx - hw * 0.2 else dk
            if (y - top) % rows == rows - 1: col = dk if col == lt else ol
            c.px(x, y, col)


def thatch(c, cx, top, bottom, half, cols=('th', 'th_dk', 'th_lt')):
    base, dk, lt = cols
    r = random.Random(cx * 7 + top)
    for y in range(top, bottom + 1):
        p = (y - top) / max(1, bottom - top)
        hw = 2 + half * p
        for x in range(int(cx - hw), int(cx + hw) + 1):
            v = r.random()
            col = lt if v < 0.15 else dk if v < 0.35 or (x + y) % 4 == 0 else base
            c.px(x, y, col)
    for x in range(int(cx - half - 2), int(cx + half + 3)):
        if r.random() < 0.7: c.px(x, bottom + 1, dk)


def leaves(c, cx, cy, rx, ry, cols=('lf', 'lf_lt', 'lf_dk'), seed=0):
    r = random.Random(seed)
    c.ellipse(cx, cy, rx, ry, cols[2])
    for _ in range(int(rx * ry * 0.5)):
        a = r.random() * math.tau; d = r.random() ** 0.6
        x, y = cx + math.cos(a) * rx * d * 0.9, cy + math.sin(a) * ry * d * 0.85 - 1
        c.ellipse(x, y, 2.4, 2.0, cols[0])
        if r.random() < 0.4: c.px(x - 1, y - 1, cols[1])


# ---------------------------------------------------------------------- Aurora (stone city)
def manor():
    w, h = 96, 92; c = C(w, h); shadow(c, w, h)
    g = h - 5
    stone_wall(c, 8, g - 44, w - 9, g)
    for fl in (g - 40, g - 22):
        for x in (14, 28, w - 34, w - 20): win(c, x, fl, 7, 9, glass='yl')
    door(c, w // 2, g - 1, 10, 16, arch=True)
    c.rect(w // 2 - 12, g - 23, w // 2 + 11, g - 21, 'st_dk')               # balcony
    for x in range(w // 2 - 12, w // 2 + 12, 3): c.rect(x, g - 27, x, g - 22, 'st_dk')
    hip_roof(c, 6, w - 7, g - 72, g - 44, ('sl_lt', 'sl', 'sl_dk'))
    for x in (20, w - 24):                                                    # dormers
        c.rect(x, g - 60, x + 8, g - 50, 'pl'); win(c, x + 2, g - 58, 5, 6)
        gable(c, x - 1, x + 9, g - 66, g - 59, ('sl_lt', 'sl', 'sl_dk'), overhang=1)
    c.rect(w - 30, g - 82, w - 24, g - 68, 'st_dk'); c.rect(w - 31, g - 83, w - 23, g - 82, 'st_lt')
    return finish(c, 'st_ol')


def townhouse(roof=('sl_lt', 'sl', 'sl_dk'), seed=1):
    w, h = 56, 86; c = C(w, h); shadow(c, w, h)
    g = h - 5
    stone_wall(c, 7, g - 14, w - 8, g)                                        # stone ground floor
    plaster(c, 6, g - 44, w - 7, g - 15, seed=seed)                           # half-timbered upper floors
    timber(c, 6, g - 44, w - 7, g - 15)
    win(c, 13, g - 38, 6, 8); win(c, w - 20, g - 38, 6, 8)
    win(c, 11, g - 12, 7, 7); door(c, w - 18, g - 1, 8, 13)
    gable(c, 5, w - 6, g - 72, g - 44, roof)
    c.rect(14, g - 70, 19, g - 58, 'mesa_dk')
    # a hanging shop sign
    c.rect(w - 6, g - 20, w - 2, g - 20, 'w_dk'); c.rect(w - 5, g - 19, w - 2, g - 15, 'gd')
    return finish(c, 'st_ol')


def round_tower():
    w, h = 40, 104; c = C(w, h); shadow(c, w, h, 15)
    g = h - 5
    for y in range(g - 60, g + 1):
        for x in range(6, w - 6):
            dx = (x - w / 2) / (w / 2 - 6)
            shade = 'st_lt' if dx < -0.35 else 'st' if dx < 0.4 else 'st_md'
            if (y - g) % 4 == 0 or (x + ((y - g) // 4) % 2 * 3) % 7 == 0: shade = 'st_dk'
            c.px(x, y, shade)
    win(c, w // 2 - 3, g - 50, 5, 9, arch=True); win(c, w // 2 - 3, g - 30, 5, 9, arch=True)
    door(c, w // 2, g - 1, 8, 13, arch=True)
    cone(c, w // 2, g - 98, g - 58, w / 2 - 2, ('red', 'red_dk', 'w_ol'))
    c.rect(w // 2, g - 103, w // 2, g - 97, 'w_dk'); c.rect(w // 2 + 1, g - 103, w // 2 + 6, g - 100, 'gd')
    return finish(c, 'st_ol')


def chapel():
    w, h = 80, 110; c = C(w, h); shadow(c, w, h)
    g = h - 5
    stone_wall(c, 8, g - 36, w - 9, g, cols=('st_lt', 'st_hi', 'st_md'))
    for x in (14, w - 22): win(c, x, g - 30, 7, 14, glass=(120, 170, 255, 255), arch=True)
    c.ellipse(w / 2, g - 30, 6, 6, 'st_dk'); c.ellipse(w / 2, g - 30, 5, 5, (220, 80, 120, 255))
    c.ellipse(w / 2, g - 30, 2.5, 2.5, 'yl')
    door(c, w // 2, g - 1, 10, 16, arch=True)
    gable(c, 6, w - 7, g - 60, g - 36, ('sl_lt', 'sl', 'sl_dk'))
    # bell tower
    stone_wall(c, w // 2 - 8, g - 84, w // 2 + 7, g - 58, cols=('st_lt', 'st_hi', 'st_md'))
    c.rect(w // 2 - 4, g - 80, w // 2 + 3, g - 70, 'st_ol'); c.ellipse(w // 2, g - 74, 2.5, 3, 'gd')
    cone(c, w // 2, g - 104, g - 84, 10, ('sl_lt', 'sl', 'sl_dk'))
    c.rect(w // 2, g - 109, w // 2, g - 103, 'gd'); c.rect(w // 2 - 2, g - 107, w // 2 + 2, g - 107, 'gd')
    return finish(c, 'st_ol')


def guild():
    w, h = 88, 80; c = C(w, h); shadow(c, w, h)
    g = h - 5
    stone_wall(c, 8, g - 30, w - 9, g, cols=('mesa_lt', 's_dk', 'mesa_dk'), bw=8)
    for x in (14, 30, w - 37, w - 21): win(c, x, g - 24, 7, 9, arch=True)
    door(c, w // 2, g - 1, 12, 17, arch=True, wood=('red_dk', 'red', 'w_ol'))
    for x in (w // 2 - 16, w // 2 + 12):                                       # banners
        c.rect(x, g - 30, x + 4, g - 14, 'red'); c.rect(x + 1, g - 26, x + 3, g - 22, 'gd'); c.px(x + 2, g - 13, 'red')
    hip_roof(c, 6, w - 7, g - 58, g - 30, ('tl_lt', 'tl', 'tl_dk'))
    return finish(c, 'st_ol')


def market(seed=0):
    w, h = 48, 44; c = C(w, h); shadow(c, w, h)
    g = h - 5
    planks(c, 6, g - 9, w - 7, g, cols=('w_mid', 'w_lt', 'w_dk'), vertical=True)
    for x in (6, w - 8): c.rect(x, g - 30, x + 1, g, 'w_dk')
    cols = [('red', 'sn'), ('wa_dk', 'sn'), ('g_md', 'yl')][seed % 3]
    for y in range(g - 32, g - 22):
        for x in range(3, w - 3):
            c.px(x, y, cols[0] if (x // 5) % 2 == 0 else cols[1])
    for x in range(3, w - 3, 5): c.rect(x, g - 22, x + 2, g - 21, cols[0])
    for i, col in enumerate(['red', 'yl_dk', 'g_lt', 'pk', 'lava', 'yl']):   # goods on the counter
        c.ellipse(10 + i * 5, g - 11, 2, 2, col)
    return finish(c)


def fountain():
    w, h = 44, 40; c = C(w, h); shadow(c, w, h)
    g = h - 6
    c.ellipse(w / 2, g - 4, 19, 8, 'st_dk'); c.ellipse(w / 2, g - 5, 17, 6.5, 'st_lt')
    c.ellipse(w / 2, g - 5, 14, 5, 'wa'); c.ellipse(w / 2 - 3, g - 6, 6, 2, 'wa_lt')
    c.rect(w // 2 - 2, g - 22, w // 2 + 1, g - 6, 'st_lt'); c.rect(w // 2 + 1, g - 22, w // 2 + 1, g - 6, 'st_md')
    c.ellipse(w / 2, g - 22, 7, 2.5, 'st_lt'); c.ellipse(w / 2, g - 22, 5, 1.5, 'wa')
    for dx in (-5, 5):
        for i in range(6): c.px(w / 2 + dx * (1 + i * 0.25), g - 24 + i * i * 0.5, 'wa_lt')
    c.rect(w // 2 - 1, g - 28, w // 2, g - 24, 'wa_lt')
    return finish(c, 'st_ol')


# ---------------------------------------------------------------------- Mirasol (farmers)
def farmhouse(roof=('tl_lt', 'tl', 'tl_dk'), seed=2):
    w, h = 76, 66; c = C(w, h); shadow(c, w, h)
    g = h - 5
    plaster(c, 8, g - 26, w - 9, g, seed=seed)
    c.rect(8, g - 4, w - 9, g, 'st_md')
    for x in (8, w - 10): c.rect(x, g - 26, x + 1, g, 'w_dk')
    win(c, 14, g - 20, 7, 7, frame='w_dk'); win(c, w - 22, g - 20, 7, 7, frame='w_dk')
    for x in (12, w - 25): c.rect(x, g - 21, x + 1, g - 13, 'g_md'); c.rect(x + 10, g - 21, x + 11, g - 13, 'g_md')
    door(c, w // 2, g - 1, 9, 15, wood=('g_md', 'g_lt', 'g_dk'))
    hip_roof(c, 5, w - 6, g - 50, g - 26, roof)
    c.rect(18, g - 56, 23, g - 46, 'pl_dk'); c.rect(17, g - 57, 24, g - 56, 'st_md')
    # flower boxes and a bench
    for x in (14, w - 22):
        for i in range(7): c.px(x + i, g - 13, ['pk', 'yl', 'red', 'pk_hi'][i % 4])
    return finish(c)


def barn():
    w, h = 84, 74; c = C(w, h); shadow(c, w, h)
    g = h - 5
    planks(c, 8, g - 32, w - 9, g, cols=('red', 'tl_lt', 'red_dk'), vertical=True)
    c.rect(8, g - 32, w - 9, g - 31, 'sn')
    dx0, dx1 = w // 2 - 13, w // 2 + 12
    c.rect(dx0, g - 24, dx1, g, 'sn'); c.rect(dx0 + 2, g - 22, dx1 - 2, g, 'red_dk')
    for i in range(dx1 - dx0 - 4):
        c.px(dx0 + 2 + i, g - 22 + int(i * 22 / (dx1 - dx0 - 4)), 'sn')
        c.px(dx1 - 2 - i, g - 22 + int(i * 22 / (dx1 - dx0 - 4)), 'sn')
    c.rect(w // 2, g - 24, w // 2, g, 'sn')
    gable(c, 5, w - 6, g - 62, g - 32, ('st_lt', 'st', 'st_dk'), rows=4)
    c.rect(w // 2 - 4, g - 50, w // 2 + 3, g - 42, 'sn'); c.rect(w // 2 - 3, g - 49, w // 2 + 2, g - 43, 'w_dk')
    return finish(c)


def silo():
    w, h = 30, 84; c = C(w, h); shadow(c, w, h, 12)
    g = h - 5
    for y in range(g - 60, g + 1):
        for x in range(4, w - 4):
            dx = (x - w / 2) / (w / 2 - 4)
            col = 'st_hi' if dx < -0.3 else 'st_lt' if dx < 0.4 else 'st'
            if (y - g) % 8 == 0: col = 'st_md'
            c.px(x, y, col)
    c.ellipse(w / 2, g - 61, w / 2 - 4, 8, 'red'); c.ellipse(w / 2 - 3, g - 64, 4, 3, 'tl_lt')
    c.rect(w // 2 - 3, g - 14, w // 2 + 2, g, 'w_dk')
    return finish(c, 'st_ol')


def haystack():
    w, h = 30, 26; c = C(w, h); shadow(c, w, h)
    c.ellipse(w / 2, h - 11, 12, 10, 'th_dk'); c.ellipse(w / 2 - 1, h - 12, 10.5, 8.5, 'th')
    r = random.Random(3)
    for _ in range(50): c.px(w / 2 + r.uniform(-9, 9), h - 12 + r.uniform(-7, 7), 'th_lt' if r.random() < 0.5 else 'th_dk')
    c.ellipse(w / 2 + 3, h - 11, 4, 4, 'th_dk'); c.ellipse(w / 2 + 3, h - 11, 2, 2, 'th_lt')
    return finish(c)


# ---------------------------------------------------------------------- Ytzalá (jungle)
def treehouse(seed=4, roof=('lf', 'lf_lt', 'lf_dk')):
    w, h = 84, 118; c = C(w, h); shadow(c, w, h, 22)
    g = h - 5
    # roots and trunk
    for y in range(g - 70, g + 1):
        hw = 7 + max(0, (y - (g - 12))) * 1.2
        for x in range(int(w / 2 - hw), int(w / 2 + hw) + 1):
            dx = (x - w / 2) / hw
            col = 'w_lt' if dx < -0.4 else 'w' if dx < 0.3 else 'w_dk'
            if (x * 3 + y) % 9 == 0: col = 'w_dk'
            c.px(x, y, col)
    c.rect(w // 2 + 9, g - 34, w // 2 + 11, g, 'w_mid')                        # ladder
    for y in range(g - 32, g, 4): c.rect(w // 2 + 8, y, w // 2 + 12, y, 'w_lt')
    # the platform and the hut
    planks(c, 10, g - 44, w - 11, g - 38, cols=('w_mid', 'w_lt', 'w_dk'), vertical=True)
    for x in (12, w - 14): c.rect(x, g - 38, x + 1, g - 22, 'w_dk')
    planks(c, 18, g - 66, w - 19, g - 45, cols=('th', 'th_lt', 'th_dk'), vertical=True)
    win(c, 24, g - 60, 6, 6, frame='w_dk'); door(c, w // 2 + 6, g - 45, 8, 13, wood=('w_dk', 'w', 'w_ol'))
    thatch(c, w // 2, g - 92, g - 64, w / 2 - 6, cols=('lf', 'lf_dk', 'lf_lt'))
    leaves(c, w / 2 - 22, g - 92, 18, 12, seed=seed); leaves(c, w / 2 + 24, g - 96, 16, 11, seed=seed + 1)
    leaves(c, w / 2, g - 104, 20, 10, seed=seed + 2)
    for i in range(4):                                                         # hanging vines
        x = 16 + i * 17
        for y in range(g - 40, g - 30 + (i % 2) * 8): c.px(x, y, 'lf_dk')
    return finish(c, 'lf_bk')


def hut():
    w, h = 50, 60; c = C(w, h); shadow(c, w, h)
    g = h - 5
    for x in (10, w - 12, 18, w - 20): c.rect(x, g - 12, x + 1, g, 'w_dk')       # stilts
    planks(c, 7, g - 14, w - 8, g - 11, cols=('w_mid', 'w_lt', 'w_dk'), vertical=True)
    planks(c, 11, g - 30, w - 12, g - 15, cols=('th', 'th_lt', 'th_dk'), vertical=True)
    door(c, w // 2, g - 15, 7, 11, wood=('w_dk', 'w', 'w_ol'))
    c.rect(w // 2 - 3, g - 10, w // 2 + 2, g - 9, 'w_lt'); c.rect(w // 2 - 3, g - 6, w // 2 + 2, g - 5, 'w_lt')
    thatch(c, w // 2, g - 52, g - 28, w / 2 - 3, cols=('lf', 'lf_dk', 'lf_lt'))
    c.rect(w // 2, g - 56, w // 2, g - 51, 'w_dk'); c.rect(w // 2 - 2, g - 55, w // 2 + 2, g - 55, 'red')
    return finish(c, 'lf_bk')


def totem():
    w, h = 18, 50; c = C(w, h); shadow(c, w, h, 6)
    g = h - 4
    for i, col in enumerate(['red', 'tq', 'gd', 'red', 'tq']):
        y0 = g - (i + 1) * 9
        c.rect(4, y0, w - 5, y0 + 8, col)
        c.rect(6, y0 + 2, 7, y0 + 3, 'sn'); c.rect(w - 8, y0 + 2, w - 7, y0 + 3, 'sn')
        c.rect(7, y0 + 6, w - 8, y0 + 6, 'w_ol')
    c.rect(0, g - 40, 3, g - 37, 'gd'); c.rect(w - 4, g - 40, w - 1, g - 37, 'gd')
    return finish(c)


# ---------------------------------------------------------------------- Brotaluz (mushrooms)
def mushhouse(cap=('mc', 'mc_lt', 'mc_dk'), spots=True, w=70, h=86):
    c = C(w, h); shadow(c, w, h, w / 2 - 8)
    g = h - 5
    for y in range(g - 36, g + 1):
        hw = 14 + max(0, y - (g - 6)) * 1.5
        for x in range(int(w / 2 - hw), int(w / 2 + hw) + 1):
            dx = (x - w / 2) / hw
            c.px(x, y, 'ms' if dx < 0.35 else 'ms_dk')
    door(c, w // 2, g - 1, 9, 15, wood=('w_mid', 'w_lt', 'w_dk'), arch=True, frame='ms_dk')
    c.ellipse(w / 2 - 9, g - 22, 3, 3, 'w_ol'); c.ellipse(w / 2 - 9, g - 22, 2, 2, 'yl')
    c.ellipse(w / 2 + 10, g - 26, 3, 3, 'w_ol'); c.ellipse(w / 2 + 10, g - 26, 2, 2, 'yl')
    base, lt, dk = cap
    c.ellipse(w / 2, g - 44, w / 2 - 2, 18, dk)
    c.ellipse(w / 2 - 2, g - 47, w / 2 - 5, 15, base)
    c.ellipse(w / 2 - 10, g - 54, 10, 5, lt)
    for y in range(g - 32, g - 28):                                             # underside gills
        for x in range(int(w / 2 - 26), int(w / 2 + 27)):
            if c.get(x, y)[3] and (x % 3 == 0): c.px(x, y, 'ms_dk')
    if spots:
        r = random.Random(w)
        for _ in range(7):
            x, y = w / 2 + r.uniform(-22, 22), g - 46 + r.uniform(-12, 6)
            if c.get(int(x), int(y))[3]: c.ellipse(x, y, r.uniform(2, 3.5), r.uniform(1.6, 2.6), 'sn')
    c.rect(w // 2 + 14, g - 66, w // 2 + 18, g - 56, 'ms_dk')                   # little chimney
    return finish(c, 'pu_dk')


def mushtower():
    w, h = 50, 118; c = C(w, h); shadow(c, w, h, 14)
    g = h - 5
    for y in range(g - 78, g + 1):
        hw = 9 + max(0, y - (g - 6)) * 1.3
        for x in range(int(w / 2 - hw), int(w / 2 + hw) + 1):
            c.px(x, y, 'ms' if x < w / 2 + hw * 0.35 else 'ms_dk')
    door(c, w // 2, g - 1, 8, 13, arch=True, frame='ms_dk')
    for y in (g - 36, g - 58): c.ellipse(w / 2, y, 3, 3.5, 'w_ol'); c.ellipse(w / 2, y, 2, 2.5, 'mb_lt')
    c.ellipse(w / 2, g - 84, w / 2 - 2, 14, 'mb_dk'); c.ellipse(w / 2 - 1, g - 86, w / 2 - 5, 11, 'mb')
    c.ellipse(w / 2 - 8, g - 91, 7, 4, 'mb_lt')
    c.ellipse(w / 2 + 8, g - 46, 10, 5, 'mb_dk'); c.ellipse(w / 2 + 7, g - 47, 8, 3.5, 'mb')     # a shelf mushroom
    for (x, y) in ((w / 2 - 12, g - 84), (w / 2 + 10, g - 82), (w / 2, g - 92)): c.ellipse(x, y, 1.6, 1.4, 'sn')
    return finish(c, 'pu_dk')


def glowshroom(cap=('mb', 'mb_lt', 'mb_dk'), w=26, h=34, seed=1):
    c = C(w, h); shadow(c, w, h, 8)
    g = h - 4
    r = random.Random(seed)
    for (ox, sh, rx) in ((0, 1.0, 1.0), (-7, 0.55, 0.6), (7, 0.7, 0.65)):
        x = w / 2 + ox
        top = g - int(20 * sh)
        c.rect(int(x) - 1, top, int(x) + 1, g, 'ms'); c.px(int(x) + 1, top + 2, 'ms_dk')
        c.ellipse(x, top, 8 * rx, 5 * rx, cap[2]); c.ellipse(x - 0.5, top - 0.8, 7 * rx, 3.8 * rx, cap[0])
        c.ellipse(x - 2 * rx, top - 2 * rx, 2.5 * rx, 1.4 * rx, cap[1])
    return finish(c, 'pu_dk')


# ---------------------------------------------------------------------- Rocaroja (miners)
def adobe(two=False, seed=5):
    w, h = (72, 76) if two else (64, 50); c = C(w, h); shadow(c, w, h)
    g = h - 5
    def block(x0, y0, x1, y1):
        r = random.Random(x0 * 31 + y0)
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                v = r.random()
                c.px(x, y, 'ad_lt' if v < 0.06 else 'ad_dk' if v < 0.1 else 'ad')
        c.rect(x0, y0, x1, y0 + 1, 'ad_lt'); c.rect(x0, y1 - 1, x1, y1, 'ad_sh')
        for x in range(x0 + 4, x1 - 2, 8): c.rect(x, y0 + 3, x + 2, y0 + 4, 'w_dk')       # roof beams sticking out
    block(6, g - 26, w - 7, g)
    if two:
        block(10, g - 52, w - 24, g - 27)
        win(c, 18, g - 46, 6, 6, frame='ad_sh', cross=False); win(c, 32, g - 46, 6, 6, frame='ad_sh', cross=False)
        c.rect(w - 22, g - 30, w - 8, g - 27, 'w_dk')                           # terrace rail
    win(c, 12, g - 18, 6, 6, frame='ad_sh', cross=False); win(c, w - 18, g - 18, 6, 6, frame='ad_sh', cross=False)
    door(c, w // 2, g - 1, 9, 14, wood=('w_dk', 'w', 'w_ol'), frame='ad_sh', arch=True)
    c.rect(w // 2 - 10, g - 17, w // 2 + 9, g - 16, 'tq')                       # an awning cloth
    for x in range(w // 2 - 10, w // 2 + 10, 2): c.px(x, g - 15, 'tq_dk')
    for i, col in enumerate(['red', 'gd', 'red']): c.ellipse(9 + i * 4, g - 2, 1.6, 2, col)    # pots
    return finish(c, 'ad_sh')


def minehead():
    w, h = 64, 58; c = C(w, h); shadow(c, w, h)
    g = h - 5
    c.ellipse(w / 2, g - 8, 30, 22, 'rr_dk'); c.ellipse(w / 2, g - 10, 27, 19, 'rr')
    c.ellipse(w / 2 - 8, g - 20, 10, 6, 'rr_lt')
    c.rect(w // 2 - 11, g - 24, w // 2 + 10, g, (14, 10, 12, 255))
    for x in (w // 2 - 13, w // 2 + 10): c.rect(x, g - 26, x + 2, g, 'w')
    c.rect(w // 2 - 14, g - 28, w // 2 + 13, g - 25, 'w_lt')
    for x in range(w // 2 - 8, w // 2 + 8, 4): c.rect(x, g - 2, x + 1, g, 'st_md')   # rails
    c.rect(w // 2 - 9, g - 1, w // 2 + 8, g - 1, 'st_dk')
    c.rect(w // 2 + 16, g - 14, w // 2 + 17, g, 'w_dk'); c.rect(w // 2 + 14, g - 16, w // 2 + 19, g - 14, 'yl')   # lantern
    return finish(c, 'rr_dk')


def cart():
    w, h = 26, 20; c = C(w, h); shadow(c, w, h)
    g = h - 4
    c.rect(4, g - 9, w - 5, g - 3, 'st_md'); c.rect(4, g - 9, w - 5, g - 9, 'st_lt')
    for i in range(6): c.ellipse(7 + i * 2.5, g - 10, 2, 1.5, ['rr', 'gd', 'st', 'rr_lt', 'gd', 'st'][i])
    c.ellipse(8, g - 1, 2.5, 2.5, 'st_ol'); c.ellipse(w - 9, g - 1, 2.5, 2.5, 'st_ol')
    return finish(c, 'st_ol')


# ---------------------------------------------------------------------- Puerto Coral (fishers)
def stilt(roof=('tq_lt', 'tq', 'tq_dk'), seed=6):
    w, h = 66, 72; c = C(w, h); shadow(c, w, h)
    g = h - 5
    for x in (10, 24, w - 26, w - 12): c.rect(x, g - 14, x + 2, g, 'w_dk')
    planks(c, 6, g - 17, w - 7, g - 13, cols=('w_mid', 'w_lt', 'w_dk'), vertical=True)
    planks(c, 10, g - 40, w - 11, g - 18, cols=('sn', 'st_hi', 'st_lt'))
    win(c, 15, g - 34, 7, 7, frame='tq_dk'); win(c, w - 22, g - 34, 7, 7, frame='tq_dk')
    door(c, w // 2, g - 18, 8, 14, wood=('tq', 'tq_lt', 'tq_dk'))
    gable(c, 8, w - 9, g - 62, g - 40, roof)
    c.rect(w - 9, g - 20, w - 5, g - 17, 'w_lt')                                # a rope and a float
    c.ellipse(w - 4, g - 10, 2.5, 2.5, 'red'); c.px(w - 4, g - 12, 'sn')
    return finish(c, 'tq_dk')


def shellhouse():
    w, h = 62, 62; c = C(w, h); shadow(c, w, h)
    g = h - 5
    for y in range(g - 44, g + 1):
        p = (y - (g - 44)) / 44
        hw = 8 + 22 * math.sin(min(1, p * 1.25) * math.pi / 2)
        for x in range(int(w / 2 - hw), int(w / 2 + hw) + 1):
            dx = (x - w / 2) / hw
            k = int((math.atan2(y - g, x - w / 2) + math.pi) * 5) % 2
            col = ('cr_lt' if dx < -0.3 else 'cr') if k else ('cr' if dx < -0.3 else 'cr_dk')
            c.px(x, y, col)
    door(c, w // 2, g - 1, 9, 14, wood=('w_mid', 'w_lt', 'w_dk'), arch=True, frame='cr_dk')
    c.ellipse(w / 2 - 12, g - 18, 3, 3, 'cr_dk'); c.ellipse(w / 2 - 12, g - 18, 2, 2, 'yl')
    c.ellipse(w / 2 + 12, g - 22, 3, 3, 'cr_dk'); c.ellipse(w / 2 + 12, g - 22, 2, 2, 'yl')
    c.ellipse(w / 2, g - 46, 5, 4, 'cr_lt'); c.ellipse(w / 2, g - 50, 3, 3, 'cr')
    for (x, y) in ((8, g - 2), (w - 10, g - 3)):
        c.ellipse(x, y, 3, 2, 'sn'); c.px(x, y - 1, 'cr')
    return finish(c, 'cr_dk')


def netrack():
    w, h = 44, 34; c = C(w, h); shadow(c, w, h)
    g = h - 4
    for x in (5, w - 7): c.rect(x, g - 24, x + 1, g, 'w_dk')
    c.rect(5, g - 25, w - 6, g - 24, 'w')
    for y in range(g - 23, g - 6):
        for x in range(7, w - 7):
            if (x + y) % 4 == 0 or (x - y) % 4 == 0: c.px(x, y, 'st_lt')
    for i in range(4): c.ellipse(10 + i * 8, g - 5, 2, 1.5, 'tq' if i % 2 else 'red')
    return finish(c)


# ---------------------------------------------------------------------- scenery
def jungle_tree(seed=0, w=56, h=78):
    c = C(w, h); shadow(c, w, h, 14)
    g = h - 4
    r = random.Random(seed)
    for y in range(g - 40, g + 1):
        hw = 3 + max(0, y - (g - 6)) * 1.1
        bend = math.sin((g - y) / 14) * 2
        for x in range(int(w / 2 - hw + bend), int(w / 2 + hw + bend) + 1):
            c.px(x, y, 'w_lt' if x < w / 2 + bend else 'w_dk')
    for (ox, oy, rx, ry) in ((-12, -50, 15, 11), (12, -52, 15, 11), (0, -62, 18, 12), (-4, -44, 12, 7), (10, -42, 10, 6)):
        leaves(c, w / 2 + ox, g + oy, rx, ry, cols=('lf', 'lf_lt', 'lf_bk'), seed=seed + ox)
    for i in range(5):                                                         # vines
        x = r.randint(10, w - 10)
        for y in range(g - 46, g - 46 + r.randint(6, 18)): c.px(x, y, 'lf_dk')
    if seed % 2:                                                               # flowers in the canopy
        for _ in range(5): c.ellipse(w / 2 + r.uniform(-18, 18), g - 56 + r.uniform(-8, 8), 1.4, 1.4, 'pk')
    return finish(c, 'lf_bk')


def fern(seed=0):
    w, h = 24, 18; c = C(w, h)
    g = h - 2
    r = random.Random(seed)
    for k in range(7):
        a = math.pi * (0.1 + 0.8 * k / 6)
        L = r.uniform(7, 10)
        for t in range(int(L * 2)):
            x = w / 2 + math.cos(a) * t * 0.5 * (1.4 if k in (0, 6) else 1)
            y = g - math.sin(a) * t * 0.5 + (t * 0.5 / L) ** 2 * 3
            c.px(x, y, 'lf' if t % 3 else 'lf_lt'); c.px(x, y + 1, 'lf_dk')
    return finish(c, 'lf_bk')


def giant_mushroom(cap, seed=0, w=40, h=56):
    c = C(w, h); shadow(c, w, h, 10)
    g = h - 4
    lean = (seed % 3 - 1) * 0.12
    for y in range(g - 34, g + 1):
        x0 = w / 2 + (g - y) * lean
        hw = 3 + max(0, y - (g - 4)) * 1.2
        for x in range(int(x0 - hw), int(x0 + hw) + 1): c.px(x, y, 'ms' if x < x0 + 1 else 'ms_dk')
    tx = w / 2 + 34 * lean
    c.ellipse(tx, g - 36, w / 2 - 2, 11, cap[2]); c.ellipse(tx - 1, g - 38, w / 2 - 5, 8.5, cap[0])
    c.ellipse(tx - 6, g - 42, 6, 3, cap[1])
    r = random.Random(seed)
    for _ in range(4): c.ellipse(tx + r.uniform(-12, 12), g - 38 + r.uniform(-5, 3), 1.8, 1.3, 'sn')
    return finish(c, 'pu_dk')


def cactus(seed=0):
    w, h = 22, 34; c = C(w, h); shadow(c, w, h, 6)
    g = h - 3
    def arm(x0, y0, y1):
        for y in range(y0, y1 + 1):
            c.rect(x0, y, x0 + 3, y, 'g_md'); c.px(x0, y, 'g_lt'); c.px(x0 + 3, y, 'g_dk')
            if y % 3 == 0: c.px(x0 + 1, y, 'g_dp')
    arm(w // 2 - 2, g - 26, g)
    c.rect(w // 2 - 7, g - 12, w // 2 - 2, g - 9, 'g_md'); arm(w // 2 - 8, g - 19, g - 10)
    if seed % 2: c.rect(w // 2 + 2, g - 17, w // 2 + 6, g - 14, 'g_md'); arm(w // 2 + 4, g - 23, g - 15)
    c.ellipse(w / 2, g - 27, 2, 1.5, 'pk')
    return finish(c, 'g_ol2')


def red_boulder(seed=0):
    w, h = 30, 24; c = C(w, h); shadow(c, w, h)
    g = h - 3
    r = random.Random(seed)
    c.ellipse(w / 2, g - 8, 12, 8, 'rr_dk'); c.ellipse(w / 2 - 1, g - 9, 10.5, 6.5, 'rr'); c.ellipse(w / 2 - 4, g - 11, 5, 3, 'rr_lt')
    for _ in range(4): c.px(w / 2 + r.uniform(-8, 8), g - 8 + r.uniform(-4, 3), 'rr_dk')
    return finish(c, 'w_ol')


def coral(seed=0):
    w, h = 22, 20; c = C(w, h)
    g = h - 2
    r = random.Random(seed)
    col = [('cr', 'cr_lt', 'cr_dk'), ('tq', 'tq_lt', 'tq_dk'), ('gd', 'yl', 'gd_dk')][seed % 3]
    for k in range(4):
        x = 5 + k * 4; top = g - r.randint(8, 15)
        c.rect(x, top, x + 1, g, col[0]); c.px(x, top, col[1])
        c.rect(x - 2, top + 3, x, top + 3, col[0]); c.px(x - 2, top + 2, col[1])
    c.ellipse(w / 2, g, 8, 2, 'sn')
    return finish(c, col[2])


def castle_gate(cols=('st', 'st_lt', 'st_dk')):
    w, h = 110, 96; c = C(w, h); shadow(c, w, h)
    g = h - 5
    stone_wall(c, 14, g - 46, w - 15, g, cols=cols, bw=8, bh=4)
    for tx in (4, w - 30):                                                     # towers
        stone_wall(c, tx, g - 70, tx + 25, g, cols=cols, bw=8, bh=4)
        for x in range(tx, tx + 26, 6): c.rect(x, g - 76, x + 3, g - 70, cols[0]); c.rect(x, g - 76, x + 3, g - 76, cols[1])
        win(c, tx + 10, g - 56, 5, 9, glass=(255, 150, 60, 255), arch=True, cross=False)
    for x in range(30, w - 30, 6): c.rect(x, g - 52, x + 3, g - 46, cols[0])
    gw = 26
    c.rect(w // 2 - gw // 2, g - 34, w // 2 + gw // 2, g, (10, 8, 12, 255))
    c.ellipse(w / 2, g - 34, gw / 2, 8, (10, 8, 12, 255))
    for x in range(w // 2 - gw // 2 + 2, w // 2 + gw // 2, 4): c.rect(x, g - 36, x, g - 6, 'st_md')   # portcullis
    for y in range(g - 32, g - 6, 5): c.rect(w // 2 - gw // 2 + 1, y, w // 2 + gw // 2 - 1, y, 'st_md')
    c.ellipse(w / 2, g - 46, 6, 6, 'red'); c.ellipse(w / 2, g - 46, 3.5, 3.5, 'gd')
    return finish(c, 'st_ol')


def lamp():
    w, h = 12, 40; c = C(w, h); shadow(c, w, h, 4)
    g = h - 3
    c.rect(w // 2 - 1, g - 28, w // 2, g, 'st_dk'); c.rect(w // 2 - 3, g - 1, w // 2 + 2, g, 'st_md')
    c.rect(w // 2 - 3, g - 34, w // 2 + 2, g - 28, 'st_ol'); c.rect(w // 2 - 2, g - 33, w // 2 + 1, g - 29, 'yl')
    c.rect(w // 2 - 4, g - 35, w // 2 + 3, g - 35, 'st_dk')
    return finish(c, 'st_ol')


def dock():
    w, h = 48, 64; c = C(w, h)
    for y in range(0, h - 2):
        for x in range(6, w - 6):
            k = y % 5
            c.px(x, y, 'w_lt' if k == 0 else 'w_dk' if k == 4 else 'w_mid')
    for x in (6, w - 8):
        for y in range(0, h, 16): c.rect(x, y, x + 2, y + 5, 'w_dk')
    return finish(c)


def build():
    random.seed(1)
    jobs = {
        'manor': manor(), 'townhouse': townhouse(), 'townhouse_b': townhouse(('tl_lt', 'tl', 'tl_dk'), 3), 'tower': round_tower(),
        'chapel': chapel(), 'guild': guild(), 'market': market(0), 'market_b': market(1), 'fountain': fountain(),
        'farmhouse': farmhouse(), 'farmhouse_b': farmhouse(('th_lt', 'th', 'th_dk'), 7), 'barn': barn(), 'silo': silo(), 'haystack': haystack(),
        'treehouse': treehouse(4), 'treehouse_b': treehouse(9), 'hut': hut(), 'totem': totem(),
        'mushhouse': mushhouse(), 'mushhouse_b': mushhouse(('mb', 'mb_lt', 'mb_dk'), False, 64, 80), 'mushtower': mushtower(),
        'glowshroom': glowshroom(), 'glowshroom_b': glowshroom(('mc', 'mc_lt', 'mc_dk'), seed=2),
        'adobe': adobe(False), 'adobe_b': adobe(True), 'minehead': minehead(), 'cart': cart(),
        'stilt': stilt(), 'stilt_b': stilt(('cr_lt', 'cr', 'cr_dk'), 8), 'shellhouse': shellhouse(), 'netrack': netrack(),
        'jungle_tree': jungle_tree(0), 'jungle_tree_b': jungle_tree(1, 50, 70), 'fern': fern(0), 'fern_b': fern(3),
        'giant_mushroom': giant_mushroom(('mc', 'mc_lt', 'mc_dk'), 0), 'giant_mushroom_b': giant_mushroom(('mb', 'mb_lt', 'mb_dk'), 1, 36, 50),
        'giant_mushroom_c': giant_mushroom(('pu_lt', 'pk_hi', 'pu'), 2, 32, 46), 'mushrooms': glowshroom(('pu_lt', 'pk_hi', 'pu'), 20, 22, 3),
        'cactus': cactus(0), 'cactus_b': cactus(1), 'red_boulder': red_boulder(0), 'red_boulder_b': red_boulder(5),
        'coral': coral(0), 'coral_b': coral(1), 'coral_c': coral(2),
        'castle_gate': castle_gate(), 'lamp': lamp(), 'dock': dock(),
    }
    for k, cv in jobs.items(): save(cv, k)
    # a contact sheet to look at
    ims = [Image.open(os.path.join(OUT, k + '.png')) for k in jobs]
    W = 1100; x = y = 0; rowh = 0; pos = []
    for im in ims:
        if x + im.width * 2 > W: x = 0; y += rowh + 6; rowh = 0
        pos.append((x, y)); x += im.width * 2 + 6; rowh = max(rowh, im.height * 2)
    sheet = Image.new('RGBA', (W, y + rowh + 6), (60, 110, 60, 255))
    for im, (x, y) in zip(ims, pos): sheet.alpha_composite(im.resize((im.width * 2, im.height * 2), Image.NEAREST), (x, y))
    sheet.save(os.path.join(ROOT, 'Tools', 'ArtGen2', 'previews', 'south_art_sheet.png'))
    print('saved', len(jobs))


if __name__ == '__main__':
    build()
