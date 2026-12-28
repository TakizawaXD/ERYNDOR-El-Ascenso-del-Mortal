"""Fronts that tell what is inside (2026-12-07): the smithy, the chapel, the royal house, the library and the inn of the
towns had the same log cabin as any home. Each now has its own front, drawn in the same style as the cabins
(structures_hd.py): the same palette, the same door (20 px, centred, at the foot) and the foot at the bottom middle, so the
door of the room still lands on the door of the picture.

  python Tools/ArtGen2/house_kinds.py
Output: Assets/Art/World/Structures/house_<kind>.png (pivot: bottom centre, 16 px per unit, like house_red.png)
"""
import os, shutil, uuid
from kit import C, SHADOW, save, h2, OUT
from structures import finish, tri
from structures_hd import door_hd, window_hd, roof_hd

S = 'Structures/'


def stone_wall(c, x0, x1, y0, y1, seed=0, light='st_lt', mid='st', dark='st_md', mortar='st_dk'):
    for y in range(y0, y1 + 1):
        row = (y - y0) // 4
        off = 0 if row % 2 else 3
        for x in range(x0, x1 + 1):
            rel = (x - x0) / max(1, x1 - x0)
            v = h2(x // 6 + off, row, seed)
            colr = light if rel < .18 else mid if rel < .75 else dark
            if v > .82 and rel < .75: colr = light
            if (y - y0) % 4 == 3 or (x + off) % 6 == 0: colr = mortar
            c.px(x, y, colr)


def foundation(c, x0, x1, top, ground):
    for y in range(top, ground + 1):
        for x in range(x0, x1 + 1):
            colr = 'st' if ((x // 5 + y // 2) % 2) else 'st_lt'
            if (x + (y // 2) * 2) % 5 == 0 or y == ground: colr = 'st_dk'
            c.px(x, y, colr)


def log_wall(c, x0, x1, y0, y1):
    for y in range(y0, y1):
        k = (y - y0) % 5
        colr = 'w_lt' if k == 1 else 'w' if k in (2, 3) else 'w_dk' if k == 4 else 'w_ol'
        c.rect(x0, y, x1, y, colr)
        if k == 2:
            for x in range(x0 + 5 + (y % 7), x1 - 2, 11): c.px(x, y, 'w_dk')


def hanging_sign(c, x, y, icon):
    """a wooden sign on an iron arm, with a little picture"""
    c.rect(x - 1, y - 2, x + 12, y - 2, 'st_ol'); c.px(x + 12, y - 1, 'st_ol')
    c.px(x + 2, y - 1, 'st_dk'); c.px(x + 9, y - 1, 'st_dk')
    c.rect(x, y, x + 11, y + 9, 'w_ol'); c.rect(x + 1, y + 1, x + 10, y + 8, 'w_lt'); c.rect(x + 1, y + 7, x + 10, y + 8, 'w')
    icon(c, x + 2, y + 2)


def icon_anvil(c, x, y):
    c.rect(x, y + 1, x + 7, y + 2, 'st_ol'); c.rect(x + 2, y + 3, x + 5, y + 3, 'st_ol'); c.rect(x + 1, y + 4, x + 6, y + 4, 'st_ol')
    c.px(x - 0, y + 1, 'st_dk'); c.px(x + 1, y + 1, 'st_dk')


def icon_boar(c, x, y):
    c.rect(x + 1, y + 1, x + 6, y + 4, 'w_dk'); c.rect(x + 2, y, x + 5, y, 'w_dk'); c.px(x + 2, y + 2, 'yl'); c.px(x + 5, y + 2, 'yl')
    c.px(x + 1, y + 4, 'sn'); c.px(x + 6, y + 4, 'sn'); c.rect(x + 3, y + 3, x + 4, y + 4, 's_md')


def icon_book(c, x, y):
    c.rect(x, y, x + 7, y + 5, 'wa_dp'); c.rect(x + 1, y + 1, x + 3, y + 4, 'sn'); c.rect(x + 4, y + 1, x + 6, y + 4, 'sn_md')
    c.rect(x + 3, y, x + 4, y + 5, 'st_ol')


def lantern(c, x, y):
    c.px(x + 1, y - 1, 'st_ol'); c.rect(x, y, x + 2, y + 3, 'st_ol'); c.px(x + 1, y + 1, 'yl'); c.px(x + 1, y + 2, 'yl_dk')


def banner(c, x, y, h, col, dark, emblem='yl'):
    c.rect(x, y, x + 5, y + h, col); c.rect(x, y, x, y + h, dark); c.rect(x, y - 1, x + 5, y - 1, 'st_ol')
    for i in range(3): c.px(x + i * 2 + 1, y + h + 1, col)
    m = y + h // 2
    c.px(x + 2, m - 1, emblem); c.px(x + 3, m - 1, emblem); c.rect(x + 1, m, x + 4, m, emblem); c.px(x + 2, m + 1, emblem); c.px(x + 3, m + 1, emblem)


def smoke(c, x, y):
    for i, (dx, dy, r) in enumerate([(0, 0, 2.2), (2, -4, 2.6), (-1, -9, 3.0)]):
        c.ellipse(x + dx, y + dy, r, r * 0.8, (190, 196, 210, 150 - i * 35), only_empty=True)


# ------------------------------------------------------------------ the smithy
def smithy(w=88, h=80):
    c = C(w, h)
    c.ellipse(w / 2, h - 3, w / 2 - 1, 4, SHADOW)
    ground = h - 5
    wall_top = ground - 32
    mx0, mx1 = 8, 60                         # the house; the forge shed leans on its right
    foundation(c, mx0, mx1, ground - 4, ground)
    stone_wall(c, mx0 + 2, mx1 - 2, wall_top, ground - 5, seed=3)
    # the forge shed: an open front with the fire, a slanted plank roof on two posts
    sx0, sx1 = mx1 - 1, w - 5
    c.rect(sx0, wall_top + 8, sx1, ground, 'st_bk')
    c.rect(sx0 + 2, ground - 12, sx1 - 4, ground - 3, 'st_dk')                         # the hearth
    c.rect(sx0 + 3, ground - 11, sx1 - 5, ground - 6, 'lava_dk'); c.rect(sx0 + 5, ground - 10, sx1 - 7, ground - 7, 'lava')
    c.rect(sx0 + 7, ground - 9, sx1 - 9, ground - 8, 'lava_hi'); c.px(sx0 + 9, ground - 12, 'lava_hi'); c.px(sx0 + 12, ground - 13, 'lava')
    for py in (sx0, sx1):
        c.rect(py, wall_top + 6, py + 1, ground, 'w'); c.rect(py, wall_top + 6, py, ground, 'w_lt')
    for y in range(wall_top + 2, wall_top + 8):                                       # plank roof, low to the right
        k = y - (wall_top + 2)
        c.rect(sx0 - 2, y + 0, sx1 + 2, y, 'w_dk' if k % 2 else 'w')
    c.rect(sx0 - 2, wall_top + 8, sx1 + 2, wall_top + 8, 'w_ol')
    # the anvil and a quench barrel in front of the shed
    ax = sx0 + 4
    c.rect(ax, ground - 4, ax + 9, ground - 3, 'st_ol'); c.rect(ax + 1, ground - 5, ax + 8, ground - 5, 'st_md')
    c.rect(ax + 3, ground - 2, ax + 6, ground, 'st_ol'); c.px(ax + 1, ground - 5, 'st_hi'); c.px(ax + 2, ground - 5, 'st_hi')
    bx = w - 13
    c.rect(bx, ground - 6, bx + 5, ground, 'w'); c.rect(bx, ground - 6, bx + 5, ground - 6, 'wa_dk')
    c.rect(bx, ground - 4, bx + 5, ground - 4, 'st_dk'); c.rect(bx, ground - 1, bx + 5, ground - 1, 'st_dk')
    # door, a window, the sign
    cx = (mx0 + mx1) // 2
    door_hd(c, cx, ground - 1, ('w_mid', 'w', 'w_dk'), 'st_ol')
    window_hd(c, mx0 + 5, wall_top + 8, box=False)
    hanging_sign(c, cx + 8, wall_top + 2, icon_anvil)
    # slate roof and the great stone chimney with embers and smoke
    rw = mx1 - mx0 + 4
    rc = C(rw, 36); roof_hd(rc, rw, 2, 32, ('st_md', 'st_dk', 'st'))
    c.paste(rc, mx0 - 2, wall_top - 31)
    ch0 = mx1 - 16
    stone_wall(c, ch0, ch0 + 9, wall_top - 34, wall_top - 6, seed=8)
    c.rect(ch0 - 1, wall_top - 36, ch0 + 10, wall_top - 34, 'st_lt'); c.rect(ch0 + 2, wall_top - 37, ch0 + 7, wall_top - 37, 'lava_dk')
    c.px(ch0 + 4, wall_top - 38, 'lava_hi'); c.px(ch0 + 6, wall_top - 39, 'lava')
    c = finish(c, 'w_ol')
    smoke(c, ch0 + 5, wall_top - 41)
    # the door of the house must sit at the foot (the middle of the picture): room on the left, the shed on the right
    pad = 2 * (w - (mx0 + mx1) // 2) - w
    out = C(w + pad, h); out.paste(c, pad, 0)
    return out


# ------------------------------------------------------------------ the chapel
def chapel(w=72, h=112):
    c = C(w, h)
    c.ellipse(w / 2, h - 3, w / 2 - 1, 4, SHADOW)
    ground = h - 5
    wall_top = ground - 36
    foundation(c, 7, w - 8, ground - 4, ground)
    stone_wall(c, 9, w - 10, wall_top, ground - 5, seed=11, light='st_hi', mid='st_lt', dark='st', mortar='st_md')
    # buttresses
    for bx in (9, w - 13):
        c.rect(bx, wall_top + 4, bx + 3, ground - 5, 'st_md'); c.rect(bx, wall_top + 4, bx, ground - 5, 'st_lt')
    # pointed door with an arch, and two lancet windows of coloured glass
    cx = w // 2
    door_hd(c, cx, ground - 1, ('w_mid', 'w', 'w_dk'), 'st_ol')
    for k in range(4): c.rect(cx - 5 + k, ground - 21 - k, cx + 4 - k, ground - 21 - k, 'st_ol')
    for lx in (16, w - 22):
        c.rect(lx, wall_top + 10, lx + 5, wall_top + 24, 'st_ol')
        c.rect(lx + 1, wall_top + 9, lx + 4, wall_top + 9, 'st_ol'); c.rect(lx + 2, wall_top + 8, lx + 3, wall_top + 8, 'st_ol')
        for y in range(wall_top + 10, wall_top + 24):
            for x in range(lx + 1, lx + 5):
                c.px(x, y, ['wa', 'red', 'yl_dk', 'pu_lt'][((x - lx) + (y - wall_top) // 3) % 4])
        c.rect(lx + 1, wall_top + 17, lx + 4, wall_top + 17, 'st_ol')
    # steep roof
    tri(c, 3, w - 4, wall_top - 26, wall_top + 1, 'red', 'red_dk')
    for y in range(wall_top - 20, wall_top, 4):
        c.rect(int(cx - (y - wall_top + 26) * 0.6), y, cx - 1, y, 'lava_dk')
    # rose window on the gable
    c.ellipse(cx, wall_top - 7, 4.5, 4.5, 'st_ol'); c.ellipse(cx, wall_top - 7, 3.5, 3.5, 'yl_dk')
    c.ellipse(cx, wall_top - 7, 1.6, 1.6, 'red'); c.px(cx, wall_top - 11, 'wa'); c.px(cx, wall_top - 3, 'wa')
    # the bell tower over the gable
    tw0, tw1 = cx - 7, cx + 6
    ttop = wall_top - 52
    stone_wall(c, tw0, tw1, ttop, wall_top - 22, seed=12, light='st_hi', mid='st_lt', dark='st', mortar='st_md')
    c.rect(cx - 3, ttop + 6, cx + 2, ttop + 15, 'st_ol'); c.rect(cx - 2, ttop + 7, cx + 1, ttop + 14, 'st_bk')
    c.rect(cx - 2, ttop + 9, cx + 1, ttop + 13, 'yl_dk'); c.rect(cx - 1, ttop + 8, cx, ttop + 8, 'yl_dk'); c.px(cx - 1, ttop + 14, 'yl')
    tri(c, tw0 - 2, tw1 + 2, ttop - 18, ttop, 'red', 'red_dk')
    # the cross
    c.rect(cx - 1, ttop - 27, cx, ttop - 18, 'yl_dk'); c.rect(cx - 4, ttop - 24, cx + 3, ttop - 23, 'yl_dk'); c.px(cx - 1, ttop - 27, 'yl')
    return finish(c, 'st_ol')


# ------------------------------------------------------------------ the royal house (the King's barracks)
def royal(w=92, h=96):
    c = C(w, h)
    c.ellipse(w / 2, h - 3, w / 2 - 1, 4, SHADOW)
    ground = h - 5
    wall_top = ground - 44
    foundation(c, 6, w - 7, ground - 4, ground)
    stone_wall(c, 8, w - 9, wall_top, ground - 5, seed=21)
    # crenellations along the top
    for x in range(8, w - 9, 7):
        stone_wall(c, x, x + 3, wall_top - 6, wall_top - 1, seed=22)
        c.rect(x, wall_top - 6, x + 3, wall_top - 6, 'st_hi')
    c.rect(7, wall_top - 1, w - 8, wall_top + 1, 'st_md'); c.rect(7, wall_top - 1, w - 8, wall_top - 1, 'st_lt')
    # two corner towers with blue roofs and gold pennants
    for tx in (2, w - 18):
        stone_wall(c, tx, tx + 15, wall_top - 14, ground - 5, seed=23 + tx)
        tri(c, tx - 2, tx + 17, wall_top - 34, wall_top - 14, 'wa_dp', 'st_ol')
        for y in range(wall_top - 28, wall_top - 14, 4):
            c.rect(int(tx + 7.5 - (y - wall_top + 34) * 0.45), y, tx + 7, y, 'wa')
        c.rect(tx + 7, wall_top - 41, tx + 7, wall_top - 34, 'st_ol'); c.rect(tx + 8, wall_top - 41, tx + 13, wall_top - 38, 'yl_dk')
        c.px(tx + 13, wall_top - 37, 'yl_dk')
        c.rect(tx + 6, wall_top - 2, tx + 9, wall_top + 7, 'st_ol'); c.rect(tx + 7, wall_top - 1, tx + 8, wall_top + 6, 'yl_dk')
    # the great double door under an arch, with gold studs
    cx = w // 2
    door_hd(c, cx - 5, ground - 1, ('w_mid', 'w', 'w_dk'), 'st_ol')
    door_hd(c, cx + 5, ground - 1, ('w_mid', 'w', 'w_dk'), 'st_ol')
    for k in range(6): c.rect(cx - 11 + k, ground - 22 - k, cx + 10 - k, ground - 22 - k, 'st_ol')
    c.rect(cx - 1, ground - 20, cx, ground - 1, 'st_ol')
    for sy in (ground - 15, ground - 7):
        for sx in (cx - 7, cx - 3, cx + 2, cx + 6): c.px(sx, sy, 'yl_dk')
    # royal banners either side and the crown over the door
    banner(c, cx - 20, wall_top + 6, 18, 'red', 'red_dk')
    banner(c, cx + 15, wall_top + 6, 18, 'red', 'red_dk')
    ky = ground - 35
    c.rect(cx - 4, ky + 2, cx + 3, ky + 4, 'yl_dk'); c.px(cx - 4, ky + 1, 'yl_dk'); c.px(cx - 1, ky, 'yl_dk'); c.px(cx, ky, 'yl_dk')
    c.px(cx + 3, ky + 1, 'yl_dk'); c.px(cx - 1, ky + 3, 'red'); c.px(cx, ky + 3, 'wa'); c.rect(cx - 4, ky + 2, cx + 3, ky + 2, 'yl')
    # high windows
    for wx in (cx - 30, cx + 22):
        c.rect(wx, wall_top + 26, wx + 7, wall_top + 35, 'st_ol'); c.rect(wx + 1, wall_top + 27, wx + 6, wall_top + 34, 'yl')
        c.rect(wx + 1, wall_top + 32, wx + 6, wall_top + 34, 'yl_dk'); c.rect(wx + 3, wall_top + 27, wx + 4, wall_top + 34, 'st_ol')
    lantern(c, cx - 14, ground - 22); lantern(c, cx + 12, ground - 22)
    return finish(c, 'st_ol')


# ------------------------------------------------------------------ the library (the sage's tower house)
def library(w=78, h=94):
    c = C(w, h)
    c.ellipse(w / 2, h - 3, w / 2 - 1, 4, SHADOW)
    ground = h - 5
    wall_top = ground - 34
    foundation(c, 6, w - 7, ground - 4, ground)
    # plaster and timber front
    for y in range(wall_top, ground - 4):
        for x in range(8, w - 9):
            c.px(x, y, 's_hi' if h2(x // 3, y // 3, 31) > .25 else 's')
    for x in (8, 22, w - 24, w - 10): c.rect(x, wall_top, x + 1, ground - 5, 'w_dk')
    c.rect(8, wall_top, w - 9, wall_top + 1, 'w_dk'); c.rect(8, wall_top + 17, w - 9, wall_top + 18, 'w_dk')
    for k in range(13): c.px(9 + k, wall_top + 2 + k, 'w_dk'); c.px(w - 10 - k, wall_top + 2 + k, 'w_dk')
    cx = w // 2
    door_hd(c, cx, ground - 1)
    window_hd(c, 11, wall_top + 20, w=8, h=8, box=False); window_hd(c, w - 20, wall_top + 20, w=8, h=8, box=False)
    hanging_sign(c, cx + 8, wall_top + 4, icon_book)
    # deep blue roof
    rw = w - 8
    rc = C(rw, 32); roof_hd(rc, rw, 2, 28, ('wa_dp', 'st_ol', 'wa'))
    c.paste(rc, 4, wall_top - 27)
    # the round study tower with a telescope window and a pointed cap
    tx0, tx1 = 6, 24
    ttop = wall_top - 34
    stone_wall(c, tx0, tx1, ttop, wall_top + 10, seed=33)
    c.ellipse((tx0 + tx1) / 2, ttop + 12, 4, 4, 'st_ol'); c.ellipse((tx0 + tx1) / 2, ttop + 12, 3, 3, 'yl'); c.px((tx0 + tx1) // 2, ttop + 12, 'yl_dk')
    tri(c, tx0 - 2, tx1 + 2, ttop - 22, ttop, 'pu', 'pu_dk')
    for y in range(ttop - 16, ttop, 4): c.rect(int((tx0 + tx1) / 2 - (y - ttop + 22) * 0.4), y, (tx0 + tx1) // 2 - 1, y, 'pu_lt')
    c.rect((tx0 + tx1) // 2, ttop - 27, (tx0 + tx1) // 2, ttop - 22, 'st_ol'); c.px((tx0 + tx1) // 2, ttop - 28, 'yl')
    c.px((tx0 + tx1) // 2 - 1, ttop - 27, 'yl_dk'); c.px((tx0 + tx1) // 2 + 1, ttop - 27, 'yl_dk')
    # a stack of books and a lantern by the door
    for i, col in enumerate(('red', 'wa_dp', 'g_md')):
        c.rect(cx - 14, ground - 3 - i * 2, cx - 9, ground - 2 - i * 2, col)
    lantern(c, cx - 9, ground - 19)
    return finish(c, 'w_ol')


# ------------------------------------------------------------------ the inn
def inn(w=88, h=86):
    c = C(w, h)
    c.ellipse(w / 2, h - 3, w / 2 - 1, 4, SHADOW)
    ground = h - 5
    found = ground - 4
    wall_top = ground - 44                                # two floors
    foundation(c, 7, w - 8, found, ground)
    log_wall(c, 9, w - 10, wall_top + 20, found)
    # upper floor: plaster and timbers, a little wider
    for y in range(wall_top, wall_top + 20):
        for x in range(7, w - 8):
            c.px(x, y, 's_hi' if h2(x // 3, y // 3, 41) > .3 else 's')
    for x in range(7, w - 8, 13): c.rect(x, wall_top, x + 1, wall_top + 19, 'w_dk')
    c.rect(6, wall_top + 19, w - 7, wall_top + 21, 'w_dk')
    for wx in (12, 30, w - 40, w - 22): window_hd(c, wx, wall_top + 5, w=9, h=8, box=True)
    cx = w // 2
    door_hd(c, cx, ground - 1)
    window_hd(c, 14, wall_top + 25); window_hd(c, w - 25, wall_top + 25)
    # the boar sign on its arm and lanterns
    hanging_sign(c, cx + 9, wall_top + 22, icon_boar)
    lantern(c, cx - 11, wall_top + 25)
    # barrels by the wall
    for bx in (w - 15, w - 21):
        c.rect(bx, ground - 7, bx + 5, ground, 'w'); c.rect(bx, ground - 5, bx + 5, ground - 5, 'st_dk'); c.rect(bx, ground - 2, bx + 5, ground - 2, 'st_dk')
        c.rect(bx, ground - 7, bx + 5, ground - 7, 'w_lt')
    # red roof with two chimneys
    rw = w - 4
    rc = C(rw, 34); roof_hd(rc, rw, 2, 30, ('red', 'red_dk', 'lava_dk'))
    c.paste(rc, 2, wall_top - 29)
    for chx in (16, w - 24):
        c.rect(chx, wall_top - 24, chx + 6, wall_top - 10, 'mesa_dk'); c.rect(chx - 1, wall_top - 25, chx + 7, wall_top - 24, 'st_lt')
    c = finish(c, 'w_ol')
    smoke(c, 19, wall_top - 29)
    return c


# ------------------------------------------------------------------ the bigger homes of the towns: two floors
def home_tall(roof=('red', 'red_dk', 'lava_dk'), w=84, h=90, seed=1, plaster=True):
    c = C(w, h)
    c.ellipse(w / 2, h - 3, w / 2 - 1, 4, SHADOW)
    ground = h - 5
    found = ground - 4
    wall_top = ground - 46
    foundation(c, 7, w - 8, found, ground)
    log_wall(c, 9, w - 10, wall_top + 22, found)
    for y in range(wall_top, wall_top + 22):                        # the upper floor
        for x in range(7, w - 8):
            if plaster: c.px(x, y, 's_hi' if h2(x // 3, y // 3, 50 + seed) > .3 else 's')
            else:
                k = (y - wall_top) % 5
                c.px(x, y, 'w_lt' if k == 1 else 'w' if k in (2, 3) else 'w_dk' if k == 4 else 'w_ol')
    if plaster:
        for x in range(7, w - 8, 12): c.rect(x, wall_top, x + 1, wall_top + 21, 'w_dk')
        for k in range(9): c.px(9 + k, wall_top + 12 - k, 'w_dk'); c.px(w - 10 - k, wall_top + 12 - k, 'w_dk')
    c.rect(6, wall_top + 21, w - 7, wall_top + 23, 'w_dk')
    window_hd(c, 14, wall_top + 6, w=9, h=8); window_hd(c, w - 25, wall_top + 6, w=9, h=8)
    if seed % 2: window_hd(c, w // 2 - 5, wall_top + 6, w=9, h=8)
    cx = w // 2
    door_hd(c, cx, ground - 1)
    window_hd(c, 14, wall_top + 27); window_hd(c, w - 25, wall_top + 27)
    lantern(c, cx + 8, wall_top + 27)
    if seed % 3 == 0:                                                 # a bench, a flower pot or a woodpile by the door
        c.rect(cx - 16, ground - 3, cx - 9, ground - 3, 'w'); c.px(cx - 15, ground - 2, 'w_dk'); c.px(cx - 10, ground - 2, 'w_dk')
    elif seed % 3 == 1:
        c.rect(cx - 14, ground - 4, cx - 10, ground, 'mesa_dk'); c.px(cx - 13, ground - 5, 'pk'); c.px(cx - 11, ground - 6, 'yl'); c.px(cx - 12, ground - 5, 'g_lt')
    else:
        for i in range(3): c.rect(cx - 17 + i, ground - 2 - i * 2, cx - 9 - i, ground - 1 - i * 2, 'w' if i % 2 else 'w_lt')
    rw = w - 4
    rc = C(rw, 34); roof_hd(rc, rw, 2, 30, roof)
    c.paste(rc, 2, wall_top - 29)
    chx = w - 24 if seed % 2 else 16
    c.rect(chx, wall_top - 24, chx + 6, wall_top - 10, 'mesa_dk'); c.rect(chx - 1, wall_top - 25, chx + 7, wall_top - 24, 'st_lt')
    c = finish(c, 'w_ol')
    smoke(c, chx + 3, wall_top - 29)
    return c


KINDS = {'smithy': smithy, 'chapel': chapel, 'royal': royal, 'library': library, 'inn': inn,
         'tall_red': lambda: home_tall(('red', 'red_dk', 'lava_dk'), seed=1),
         'tall_blue': lambda: home_tall(('wa_dp', 'st_ol', 'wa'), seed=2, plaster=False),
         'tall_thatch': lambda: home_tall(('s_md', 's_sh', 's_hi'), seed=3),
         'tall_slate': lambda: home_tall(('st_md', 'st_dk', 'st'), seed=4, plaster=False)}


def write_meta(path):
    if os.path.exists(path + '.meta'): return
    src = open(os.path.join(OUT, 'Structures', 'house_red.png.meta'), encoding='utf-8').read().splitlines()
    src[1] = 'guid: ' + uuid.uuid4().hex
    open(path + '.meta', 'w', encoding='utf-8', newline='\n').write('\n'.join(src) + '\n')


def build():
    made = []
    for k, f in KINDS.items():
        p = save(f(), S + f'house_{k}.png'); write_meta(p); made.append(p)
    # the detail pass: ivy, flowers, moss, the glow of the windows (house_dress.py)
    from house_dress import dress, NAMES
    from PIL import Image
    for i, n in enumerate(NAMES):
        q = os.path.join(OUT, 'Structures', f'house_{n}.png')
        if os.path.exists(q): dress(Image.open(q).convert('RGBA'), 1000 + i * 37).save(q)
    return made


if __name__ == '__main__':
    for p in build(): print(p)
