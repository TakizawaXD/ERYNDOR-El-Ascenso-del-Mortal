"""Everything that stands in Hell (2026-12-25): structures, resources, mechanisms, people and effects, drawn by code with the
palette of paint_hell.py (maroon stone, ochre corners, ink outline).
  python Tools/ArtGen2/hell_art.py            -> Assets/Game/Resources/HellFx/<name>.png + .meta, icons in Resources/Icons2
  python Tools/ArtGen2/hell_art.py --hoja f   -> only a contact sheet"""
import math, os, random, sys, uuid
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')); FXD = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'HellFx'); ICO = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'Icons2')
sin, cos, pi = math.sin, math.cos, math.pi
h = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
INK = h('1C0E18'); R0, R1, R2, R3, R4 = map(h, ('3A0E22', '5E1A2E', '80384A', '9C5160', 'BE7A80')); O0, O1, O2, O3 = map(h, ('5A3420', '8C542A', 'BE7440', 'E0A062'))
S0, S1, S2, S3 = map(h, ('241A28', '3B2C3E', '57435A', '7C6680')); B0, B1, B2, B3 = map(h, ('5C4A40', '94806A', 'C8B696', 'EDE2C6')); L0, L1, L2, L3 = map(h, ('B8221C', 'FF6A1E', 'FFC24A', 'FFF4C0'))
V0, V1, V2, V3 = map(h, ('4A1468', '8A34C8', 'C878FF', 'F4DCFF')); T0, T1, T2, T3 = map(h, ('14505E', '2AA0A8', '7AF0E0', 'E4FFFA')); I0, I1, I2, I3 = map(h, ('22242E', '454A5A', '727A8E', 'B4BCCB'))
A0, A1, A2, A3 = map(h, ('4E464C', '7C7276', 'A89EA0', 'D2C8C8')); G0, G1, G2, G3 = map(h, ('1E4A14', '4C8C1E', '9CD838', 'E8FFA0')); C0, C1, C2, C3 = map(h, ('6A0A1C', 'A41428', 'D83A48', 'FF9CA0')); Z0, Z1, Z2, Z3 = map(h, ('3A6C9C', '78B4DC', 'BCE4F8', 'F4FFFF')); K0, K1, K2, K3 = map(h, ('7A1E5A', 'D048A0', 'FF90D0', 'FFE6F6'))
F = {}
def new(w, hh=None): im = Image.new('RGBA', (w, hh or w)); return im, ImageDraw.Draw(im)
def line(im, c=INK):
    a = im.getchannel('A').point(lambda v: 255 if v > 90 else 0); g = ImageChops.offset(a, 1, 0)
    for o in ((-1, 0), (0, 1), (0, -1)): g = ImageChops.lighter(g, ImageChops.offset(a, *o))
    o = Image.new('RGBA', im.size, c); o.putalpha(g); o.alpha_composite(im); return o
def ell(d, x, y, a, b, c): d.ellipse((round(x - a), round(y - b), round(x + a), round(y + b)), fill=c)
def add(name, frames, piv=(.5, .06)): F[name] = (frames, list(piv))
def stone(im, box, seed=0, pal=(R1, R2, R3, R4), corner=(O0, O1, O2), row=7, course=12):
    """a wall of blocks: courses with a light upper edge, ochre quoins at both sides"""
    x0, y0, x1, y1 = map(int, box); d = ImageDraw.Draw(im); r = random.Random(seed); d.rectangle((x0, y0, x1, y1), fill=pal[1])
    for j, y in enumerate(range(y0, y1 + 1, row)):
        yy = min(y + row - 1, y1); d.line((x0, yy, x1, yy), fill=pal[0]); d.line((x0, y, x1, y), fill=pal[2])
        for x in range(x0 + (course // 2 if j % 2 else 0), x1, course):
            d.line((x, y, x, yy), fill=pal[0])
            if yy < y + 3 or x + 3 > x1: continue
            if r.random() < .16: d.rectangle((x + 2, y + 1, min(x1, x + course - 2), yy - 1), fill=pal[2])
            elif r.random() < .1: d.point((x + 5, y + 3), fill=pal[0])
        if corner:
            w = 5 if j % 2 else 8
            for a, b in ((x0, min(x1, x0 + w)), (max(x0, x1 - w), x1)): d.rectangle((a, y, b, yy), fill=corner[1]); d.line((a, y, b, y), fill=corner[2]); d.line((a, yy, b, yy), fill=corner[0])
    for k in range(3): d.line((x1 - k, y0, x1 - k, y1), fill=tuple(int(c * (.62 + k * .12)) for c in im.getpixel((x1 - k, y0 + 1))[:3]) + (255,)) if x1 - x0 > 14 else None
def merlons(d, x0, x1, y, w=6, hh=6, c=R2, t=R4):
    for x in range(int(x0), int(x1) - w + 2, w * 2 - 2): d.rectangle((x, y - hh, x + w - 1, y), fill=c); d.line((x, y - hh, x + w - 1, y - hh), fill=t)
def window(d, x, y, w=5, hh=12, lit=True):
    a, b = (L1, L2) if lit else (S0, S1); d.rectangle((x - w // 2 - 1, y - hh, x + w // 2 + 1, y + 1), fill=INK); d.polygon([(x - w // 2 - 1, y - hh), (x, y - hh - 5), (x + w // 2 + 1, y - hh)], fill=INK); d.rectangle((x - w // 2, y - hh, x + w // 2, y), fill=a); d.polygon([(x - w // 2, y - hh), (x, y - hh - 3), (x + w // 2, y - hh)], fill=a); d.rectangle((x - w // 2 + 1, y - hh // 2, x + w // 2 - 1, y), fill=b); d.line((x, y - hh - 3, x, y), fill=INK)
def door(d, x, y, w, hh, lit=True):
    d.pieslice((x - w - 3, y - hh - w - 3, x + w + 3, y - hh + w + 3), 180, 360, fill=O1); d.rectangle((x - w - 3, y - hh, x + w + 3, y), fill=O1); d.arc((x - w - 3, y - hh - w - 3, x + w + 3, y - hh + w + 3), 180, 360, fill=O3); d.pieslice((x - w, y - hh - w, x + w, y - hh + w), 180, 360, fill=INK); d.rectangle((x - w, y - hh, x + w, y), fill=INK)
    if lit:
        for k, c in ((.8, L0), (.55, L1), (.3, L2)): d.pieslice((round(x - w * k), round(y - hh * k * .9), round(x + w * k), round(y + hh * k * .9)), 180, 360, fill=c)
    for q in range(x - w + 2, x + w, 5): d.line((q, y - hh - 2, q, y - hh // 3), fill=I1)
def horn(d, x, y, s, L, c=(B1, B2, B3)):
    c = tuple(c)[:3]; P = [(x + s * L * .55 * sin(t * 1.5), y - L * t) for t in np.linspace(0, 1, 9)]
    for i in range(8): w = 5 * (1 - i / 9) * L / 26; d.line([P[i], P[i + 1]], fill=c[0], width=max(1, round(w * 1.6))); d.line([(P[i][0] - 1, P[i][1]), (P[i + 1][0] - 1, P[i + 1][1])], fill=c[2 if i > 4 else 1], width=max(1, round(w * .8)))
def spire(d, x, y, w, hh, c=(S0, S1, S2, S3)):
    d.polygon([(x - w, y), (x, y - hh), (x + w, y)], fill=c[1]); d.polygon([(x - w, y), (x, y - hh), (x - w * .1, y)], fill=c[2]); d.line((x - w * .8, y - 1, x, y - hh), fill=c[3]); d.polygon([(x + w * .45, y), (x, y - hh), (x + w, y)], fill=c[0])
    for k in (.3, .55): d.line((x - w * (1 - k), y - hh * k, x + w * (1 - k), y - hh * k), fill=c[0])
def live(im, spots, n=6):
    """a still piece comes alive: its lit windows and eyes breathe and it carries fire at spots (x, y, radius)"""
    out = []
    for t in range(n):
        f = im.copy(); q = f.load(); k = (0, 1, 2, 1, 0, 1)[t % 6]
        for y in range(f.height):
            for x in range(f.width):
                if q[x, y] == L1: q[x, y] = (L1, L1, L2)[(k + (x // 9 + y // 11) % 3) % 3]
                elif q[x, y] == L2: q[x, y] = (L2, L3, L2)[(k + (x // 9) % 3) % 3]
        d = ImageDraw.Draw(f); [flame(d, x, y, r, t + i * 2) for i, (x, y, r) in enumerate(spots)]; out.append(f)
    return out
def flame(d, x, y, r, t, up=2.2, pal=(L0, L1, L2, L3)):
    for c, k in zip(pal, (1, .7, .42, .2)):
        for i in range(7): q = i / 7; ell(d, x + sin(i * 1.5 + t * 1.7) * r * .5 * q, y - q * r * up, r * k * (1 - q * .8), r * k * (1 - q * .65), c)
def skull(d, x, y, r, eye=L1):
    ell(d, x, y, r, r * .9, B2); ell(d, x - r * .25, y - r * .3, r * .55, r * .4, B3); d.rectangle((x - r * .55, y + r * .5, x + r * .55, y + r * 1.15), fill=B2)
    for s in (-1, 1): ell(d, x + s * r * .42, y + r * .12, r * .27, r * .3, INK); ell(d, x + s * r * .42, y + r * .16, max(.6, r * .1), max(.6, r * .1), eye)
    d.line((x, y + r * .42, x, y + r * .6), fill=INK)
    for k in (-.3, 0, .3): d.line((x + r * k, y + r * .75, x + r * k, y + r * 1.15), fill=B0)
def rubble(d, x0, x1, y, seed, pal=(R1, R2, R3)):
    r = random.Random(seed)
    for _ in range(int((x1 - x0) / 9)): x, k = r.uniform(x0, x1), r.uniform(2, 4.4); ell(d, x, y - k * .5, k, k * .7, pal[0]); ell(d, x - .6, y - k * .5 - .8, k * .7, k * .4, pal[2])

# ================================================================ structures
def castillo():
    im, d = new(224); g = 210
    for x, w, t in ((58, 17, 74), (166, 17, 74)): stone(im, (x - w, t, x + w, g - 26), x); merlons(d, x - w - 1, x + w + 1, t); spire(d, x, t - 6, w - 1, 44); window(d, x, t + 34); window(d, x, t + 66)
    stone(im, (86, 58, 138, g - 20), 3); merlons(d, 85, 139, 58, 7); spire(d, 112, 52, 21, 46); window(d, 98, 92); window(d, 126, 92); window(d, 112, 86, 7, 16)
    stone(im, (34, 118, 190, g - 6), 5, course=14); merlons(d, 33, 191, 118, 8, 7)
    for x in (18, 206): stone(im, (x - 15, 96, x + 15, g), x); merlons(d, x - 16, x + 16, 96); window(d, x, 130); window(d, x, 164); [horn(d, x + s * 13, 92, s, 22) for s in (-1, 1)]
    stone(im, (80, 104, 144, g), 9, (S0, S1, S2, S3), (O0, O1, O2)); merlons(d, 79, 145, 104, 8, 8, S2, S3); door(d, 112, g, 17, 34); skull(d, 112, 126, 12); [horn(d, 112 + s * 11, 122, s, 24) for s in (-1, 1)]
    for x in (58, 166):
        d.rectangle((x - 9, 136, x + 9, 172), fill=L0); d.polygon([(x - 9, 172), (x, 182), (x + 9, 172)], fill=L0); d.line((x - 9, 136, x + 9, 136), fill=O3, width=2); d.line((x + 8, 138, x + 8, 172), fill=R0, width=2); ell(d, x, 152, 5, 6, O2); ell(d, x, 152, 3, 4, L0)
    rubble(d, 10, 214, g + 1, 4); return [line(im)]
add('castillo', live(castillo()[0], [(18, 92, 5), (206, 92, 5), (80, 101, 4), (144, 101, 4)]))
def templo():
    out = []
    im, d = new(208); g = 196
    for k in range(5): d.rectangle((22 + k * 5, g - k * 5 - 5, 186 - k * 5, g - k * 5), fill=(S1, S2)[k % 2]); d.line((22 + k * 5, g - k * 5 - 5, 186 - k * 5, g - k * 5 - 5), fill=S3)
    stone(im, (48, 86, 160, g - 26), 2, (S0, S1, S2, S3), (O0, O1, O2)); door(d, 104, g - 25, 15, 38)
    for x in (54, 74, 134, 154):
        d.rectangle((x - 6, 82, x + 6, g - 26), fill=R2); d.line((x - 5, 82, x - 5, g - 26), fill=R4, width=2); d.line((x + 5, 82, x + 5, g - 26), fill=R1, width=3); [d.line((x - 6, y, x + 6, y), fill=R1) for y in range(98, g - 30, 15)]
        for y in (80, g - 30): d.rectangle((x - 9, y - 4, x + 9, y + 3), fill=O1); d.line((x - 9, y - 4, x + 9, y - 4), fill=O3)
    d.rectangle((38, 66, 170, 78), fill=O1); d.line((38, 66, 170, 66), fill=O3, width=2); d.line((38, 78, 170, 78), fill=O0); [d.line((x, 69, x + 4, 75), fill=O0, width=2) for x in range(42, 168, 9)]
    d.polygon([(34, 66), (104, 22), (174, 66)], fill=R1); d.polygon([(48, 63), (104, 29), (160, 63)], fill=R2); d.line([(34, 66), (104, 22), (174, 66)], fill=O2, width=3)
    ell(d, 104, 50, 12, 9, INK); ell(d, 104, 50, 10, 7, L1); ell(d, 104, 50, 4, 6, L3); ell(d, 104, 50, 1.6, 5, INK)
    for s in (-1, 1): horn(d, 104 + s * 7, 24, s, 22); horn(d, 104 + s * 66, 62, s, 20)
    for x in (26, 182): d.rectangle((x - 5, g - 28, x + 5, g), fill=S1); d.line((x - 5, g - 28, x - 5, g), fill=S3); d.polygon([(x - 11, g - 36), (x + 11, g - 36), (x + 6, g - 27), (x - 6, g - 27)], fill=O1); d.line((x - 11, g - 36, x + 11, g - 36), fill=O3)
    for t in range(6): q = im.copy(); e = ImageDraw.Draw(q); flame(e, 26, g - 39, 8, t); flame(e, 182, g - 39, 8, t + 2); out.append(line(q))
    return out
add('templo', templo())
def torre(k):
    im, d = new(96, 96); im, d = new(128); g = 120; top = 44 if k == 0 else 62; stone(im, (42, top, 86, g), k); rubble(d, 34, 94, g + 1, k)
    if k == 0: stone(im, (38, top - 8, 90, top + 4), 7); merlons(d, 37, 91, top - 8); spire(d, 64, top - 14, 20, 28); window(d, 64, 76); window(d, 64, 100, 5, 9)
    else: d.polygon([(40, 60), (40, 84), (52, 70), (58, 78), (66, 62), (74, 74), (88, 60), (88, 40), (40, 40)], fill=(0, 0, 0, 0)); window(d, 64, 104, 7, 12, False); d.line([(70, 80), (66, 92), (74, 104)], fill=R0, width=2)
    return line(im)
add('torre', [torre(0), torre(1)])
def casa(k):
    im, d = new(96); g = 88; w = (30, 34, 27, 32)[k]; t = (48, 54, 40, 50)[k]; stone(im, (48 - w, t, 48 + w, g), k + 20, ((R1, R2, R3, R4), (S0, S1, S2, S3))[k % 2]); rubble(d, 48 - w - 4, 48 + w + 4, g + 1, k + 3)
    if k == 3: d.polygon([(14, 48), (14, 70), (26, 58), (34, 66), (46, 52), (52, 60), (60, 49), (60, 46)], fill=(0, 0, 0, 0)); door(d, 58, g, 7, 14, False); window(d, 34, 82, 5, 8, False); [d.line((a, b, a + 7, b - 26), fill=S0, width=3) for a, b in ((28, 62), (48, 58))]
    else:
        P = [(48 - w - 6, t + 2), (48 - w * .5, t - 26), (48 + w * .5, t - 26), (48 + w + 6, t + 2)]; d.polygon(P, fill=S1)
        for j in range(5): y = t - 24 + j * 6; q = (y - t + 26) / 28; x0 = 48 - w * .5 - (w * .5 + 6) * q; x1 = 96 - x0; d.line((x0, y, x1, y), fill=S0); [d.line((x, y, x, y + 4), fill=S2) for x in range(int(x0) + (j % 2) * 3, int(x1), 7)]
        d.line((P[1], P[2]), fill=S3, width=2); door(d, 48, g, 8, 15, k != 2); window(d, 48 - w + 11, g - 14, 5, 9, k == 0); window(d, 48 + w - 11, g - 14, 5, 9, k != 1)
        if k == 1: d.polygon([(56, 34), (70, 30), (76, 48), (62, 46)], fill=INK); d.line((58, 36, 72, 46), fill=O0, width=2)
        for s in (-1, 1): horn(d, 48 + s * w * .5, t - 26, s, 13)
    return line(im)
add('casa', [casa(k) for k in range(4)])
def arco():
    im, d = new(128); g = 120
    for x in (26, 102): stone(im, (x - 14, 44, x + 14, g), x); merlons(d, x - 15, x + 15, 44); horn(d, x, 38, -1 if x < 64 else 1, 28)
    for a in range(0, 181, 9): x, y = 64 + cos(a * pi / 180) * 30, 66 - sin(a * pi / 180) * 28; d.rectangle((x - 5, y - 5, x + 5, y + 5), fill=(O1, R3)[a // 9 % 2]); d.line((x - 5, y - 5, x + 5, y - 5), fill=O3)
    skull(d, 64, 38, 13); [horn(d, 64 + s * 12, 34, s, 22) for s in (-1, 1)]; [d.line((x, 46, x, 58), fill=I2) for x in (48, 80)]; rubble(d, 8, 120, g + 1, 8); return [line(im)]
add('arco', live(arco()[0], [(26, 41, 5), (102, 41, 5)]))
def estatua(k):
    im, d = new(64); d.rectangle((18, 48, 46, 58), fill=S1); d.line((18, 48, 46, 48), fill=S3, width=2); d.rectangle((22, 42, 42, 48), fill=S2)
    d.polygon([(24, 42), (22, 24), (28, 18), (36, 18), (42, 24), (40, 42)], fill=S2); d.polygon([(24, 42), (23, 25), (28, 19), (30, 42)], fill=S3); d.line((32, 24, 32, 40), fill=S1)
    if k == 0: ell(d, 32, 13, 5, 6, S3); [horn(d, 32 + s * 4, 10, s, 9, (S1, S2, S3, S3)) for s in (-1, 1)]; d.line((44, 8, 44, 42), fill=I2, width=2); d.polygon([(41, 9), (44, 1), (47, 9)], fill=I3)
    else: d.line((24, 14, 40, 12), fill=S1, width=2); [d.polygon([(32 + s * 8, 22), (32 + s * 24, 8), (32 + s * 20, 26), (32 + s * 10, 34)], fill=S1) for s in (-1, 1)]
    return line(im)
add('estatua', [estatua(0), estatua(1)])
def mausoleo(k):
    im, d = new(96); g = 88; stone(im, (20, 44, 76, g), k + 40, (S0, S1, S2, S3), (B0, B1, B2)); d.polygon([(14, 45), (48, 20), (82, 45)], fill=S2); d.line([(14, 45), (48, 20), (82, 45)], fill=B2, width=3); d.rectangle((14, 43, 82, 48), fill=B1); d.line((14, 43, 82, 43), fill=B3); door(d, 48, g, 10, 18, k == 0); skull(d, 48, 34, 6, T2); d.rectangle((46, 6, 50, 20), fill=B2); d.rectangle((42, 10, 54, 13), fill=B2); rubble(d, 14, 82, g + 1, k); return line(im)
add('mausoleo', [mausoleo(0), mausoleo(1)])
def tumba(k):
    im, d = new(32); ell(d, 16, 28, 11, 3, R0)
    if k == 0: d.pieslice((7, 6, 25, 24), 180, 360, fill=S2); d.rectangle((7, 15, 25, 28), fill=S2); d.line((8, 14, 8, 27), fill=S3); d.line((12, 16, 20, 16), fill=S0); d.line((12, 19, 18, 19), fill=S0)
    elif k == 1: d.rectangle((14, 5, 18, 28), fill=S2); d.rectangle((8, 10, 24, 14), fill=S2); d.line((14, 5, 14, 28), fill=S3); d.line((8, 10, 24, 10), fill=S3)
    elif k == 2: d.polygon([(8, 28), (6, 12), (14, 7), (20, 14), (24, 12), (25, 28)], fill=S2); d.line([(8, 27), (7, 13), (14, 8)], fill=S3); d.line([(15, 9), (17, 18), (13, 25)], fill=S0)
    else: d.rectangle((7, 21, 25, 28), fill=S1); d.line((7, 21, 25, 21), fill=S3); skull(d, 16, 14, 6, T2)
    return line(im)
add('tumba', [tumba(k) for k in range(4)])
def columna(k):
    im, d = new(48); top = (6, 22, 6)[k]; d.rectangle((17, top, 31, 42), fill=R2); d.line((18, top, 18, 42), fill=R4, width=2); d.line((29, top, 29, 42), fill=R1, width=3); [d.line((17, y, 31, y), fill=R1) for y in range(top + 9, 42, 10)]; d.rectangle((13, 38, 35, 44), fill=O1); d.line((13, 38, 35, 38), fill=O3)
    if k == 1: d.polygon([(15, 20), (20, 28), (25, 22), (33, 30), (33, 14), (15, 14)], fill=(0, 0, 0, 0)); rubble(d, 8, 42, 45, 2)
    else: d.rectangle((13, top - 1, 35, top + 5), fill=O1); d.line((13, top - 1, 35, top - 1), fill=O3)
    if k == 2: skull(d, 24, 22, 5)
    return line(im)
add('columna', [columna(k) for k in range(3)])
def costillas(k):
    im, d = new(112); g = 104
    for i in range(6):
        x, H = 22 + i * 13, 58 - abs(i - 2.2) * 9
        for s, c in ((1, B1), (-1, B2)):
            P = [(x + s * 9 * sin(t * pi * .8) + t * 5, g - 4 - H * t) for t in np.linspace(0, 1, 9)]; d.line(P, fill=c, width=4); d.line([(a - 1, b) for a, b in P], fill=B3 if s < 0 else B2)
    d.line((16, g - 6, 96, g - 10), fill=B1, width=6); d.line((16, g - 8, 96, g - 12), fill=B3, width=2)
    if k == 0: skull(d, 99, g - 18, 10, S1)
    return line(im)
add('costillas', [costillas(0), costillas(1)])
def craneo():
    im, d = new(128); ell(d, 64, 62, 46, 42, B1); ell(d, 60, 56, 42, 36, B2); ell(d, 50, 42, 24, 17, B3); d.rectangle((34, 84, 94, 112), fill=B1); d.rectangle((34, 84, 88, 108), fill=B2)
    for s in (-1, 1): ell(d, 64 + s * 19, 68, 13, 13, INK); ell(d, 64 + s * 19, 72, 7, 6, R0); horn(d, 64 + s * 38, 44, s, 38)
    d.polygon([(64, 78), (57, 90), (71, 90)], fill=INK); [d.rectangle((x, 100, x + 6, 114), fill=B3 if x % 4 else B2) for x in range(36, 92, 9)]; d.line([(70, 24), (76, 38), (70, 48), (80, 56)], fill=B0, width=2); d.rectangle((52, 100, 76, 118), fill=INK); rubble(d, 20, 108, 119, 6, (B0, B1, B2)); return [line(im)]
add('craneo', live(craneo()[0], [(45, 74, 6), (83, 74, 6)]))
def catapulta():
    im, d = new(64); [d.line(q, fill=O0, width=5) for q in ((10, 50, 54, 50), (18, 50, 32, 28), (46, 50, 32, 28))]; d.line((14, 46, 50, 12), fill=O1, width=4); d.line((14, 45, 50, 11), fill=O2); ell(d, 51, 11, 6, 4, O0); d.line((10, 48, 54, 48), fill=O2)
    for x in (16, 48): ell(d, x, 52, 8, 8, O0); ell(d, x, 52, 6, 6, O1); ell(d, x, 52, 2, 2, I2); d.line((x - 6, 52, x + 6, 52), fill=O0); d.line((x, 46, x, 58), fill=O0)
    return [line(im)]
add('catapulta', live(catapulta()[0], [(51, 10, 4)]))
def estandarte(t):
    im, d = new(40); d.line((10, 2, 10, 37), fill=O0, width=2); d.line((10, 2, 10, 37), fill=O2); P = [(11 + i, 5 + 1.6 * sin(i * .45 - t * pi / 2) * i / 16) for i in range(17)]
    for i, (x, y) in enumerate(P): L = 18 - (3 if i % 5 == 0 else 0) - (i > 12) * 3; d.line((x, y, x, y + L), fill=(L0, R1, h('8E1420'))[0 if sin(i * .45 - t * pi / 2) > .2 else 2 if sin(i * .45 - t * pi / 2) > -.6 else 1])
    skull(d, 18, 12 + sin(3.2 - t * pi / 2), 3.4, INK); d.polygon([(7, 4), (10, -1), (13, 4)], fill=I3); return line(im)
add('estandarte', [estandarte(t) for t in range(4)])
def arma(k):
    im, d = new(32); ell(d, 16, 29, 7, 2, R0)
    if k == 0: d.line((16, 8, 15, 28), fill=I2, width=3); d.line((15, 8, 14, 28), fill=I3); d.line((10, 8, 22, 9), fill=O1, width=2); d.line((16, 2, 16, 7), fill=O0, width=2)
    elif k == 1: d.line((12, 3, 18, 28), fill=O1, width=2); d.polygon([(9, 7), (11, -1), (15, 6)], fill=I3)
    elif k == 2: ell(d, 16, 20, 9, 10, O0); ell(d, 15, 19, 8, 9, R3); ell(d, 15, 19, 3, 3, I3); d.line((8, 14, 23, 26), fill=INK)
    else: ell(d, 16, 20, 7, 7, I1); ell(d, 14, 18, 5, 4, I2); d.rectangle((10, 20, 22, 23), fill=INK); [horn(d, 16 + s * 6, 18, s, 8) for s in (-1, 1)]
    return line(im)
add('arma', [arma(k) for k in range(4)])
def estante(k):
    im, d = new(48); d.rectangle((6, 4, 42, 44), fill=O0); d.rectangle((9, 7, 39, 42), fill=INK); r = random.Random(k)
    for y in (18, 30, 42):
        x = 10
        while x < 36: w = r.choice((2, 3, 3, 4)); H = r.randint(7, 10); d.rectangle((x, y - H, x + w - 1, y - 1), fill=r.choice((R2, L0, S3, T0, V0, B1, O1))); d.point((x, y - H + 2), fill=O3); x += w + (r.random() < .12) * 4
        d.line((7, y, 41, y), fill=O2)
    d.line((6, 4, 42, 4), fill=O2, width=2); return line(im)
add('estante', [estante(k) for k in range(3)])
def volcan(t):
    im = Image.new('RGBA', (256, 256)); d = ImageDraw.Draw(im); r = random.Random(5); g = 244
    L = [(6, g), (24, 214), (44, 200), (58, 168), (76, 146), (88, 108), (98, 82), (104, 66)]; Rr = [(152, 66), (158, 84), (170, 112), (180, 142), (198, 160), (212, 196), (232, 212), (250, g)]
    d.polygon(L + Rr, fill=R1); d.polygon(L + [(118, 66), (112, 110), (104, 150), (92, 196), (80, g)], fill=R2); d.polygon([(6, g), (24, 214), (44, 200), (58, 168), (76, 146), (72, 176), (56, 214), (44, g)], fill=R3); d.polygon([(152, 66), (142, 110), (150, 150), (176, 200), (186, g), (250, g), (232, 212), (212, 196), (198, 160), (180, 142), (170, 112), (158, 84)], fill=R0)
    for _ in range(70):
        y = r.uniform(92, 236); w = 24 + (y - 66) * .55; x = 128 + r.uniform(-w, w); k = r.uniform(4, 11); s = x < 128; d.polygon([(x - k, y), (x - k * .3, y - k * 1.1), (x + k, y + 1)], fill=(R3 if s else R1)); d.line((x - k * .3, y - k * 1.1, x + k, y + 1), fill=INK if r.random() < .5 else R0)
    for y0, y1, c in ((60, 72, O1),): ell(d, 128, 66, 28, 10, INK); ell(d, 128, 66, 25, 8, O1); ell(d, 128, 67, 22, 6.4, L0); ell(d, 128, 67, 17, 4.6, L1); ell(d, 126 + t % 3, 67, 9, 2.6, L2)
    for x0, sw, ph, wd in ((124, 10, 0, 7), (140, 14, 2, 5), (108, 12, 4, 4)):
        for y in range(70, g):
            q = (y - 70) / (g - 70); x = x0 + (x0 - 124) * q * 3.2 + sin(y * .05 + ph) * sw * (.3 + q); w = wd * (.6 + q * .9); d.line((x - w - 1, y, x + w + 1, y), fill=INK); d.line((x - w, y, x + w, y), fill=L0); d.line((x - w * .6, y, x + w * .6, y), fill=L1)
            if (y - t * 6) % 36 < 15: d.line((x - w * .25, y, x + w * .3, y), fill=L2)
    ell(d, 128, g, 60, 7, L0); ell(d, 128, g, 48, 5, L1); ell(d, 126, g, 30, 2.6, L2)
    for i in range(5): q = ((t + i * 1.2) % 6) / 6; ell(d, 128 + sin(i * 2.1) * 16 * (1 + q), 62 - q * 58, 9 + q * 9, 8 + q * 7, (S1, S0, S2)[i % 3])
    for i in range(6): q = ((t * 1.0 + i) % 6) / 6; x = 128 + (i - 2.5) * 15 * q; y = 62 - sin(q * pi) * 44; ell(d, x, y, 2.4, 2.4, L1); d.point((x, y), fill=L3)
    return line(im)
add('volcan', [volcan(t) for t in range(6)], (.5, .05))

# ================================================================ nature and resources
def charca(t):
    im, d = new(56); ell(d, 28, 36, 24, 13, O0); ell(d, 28, 35, 22, 11, h('9A8420')); ell(d, 28, 36, 20, 9.4, h('D8C030')); ell(d, 24, 34, 12, 4, h('F4EC78'))
    for i in range(4): q = ((t + i * 1.6) % 6) / 6; x, y = 28 + (-12, 10, -2, 14)[i], 36 + (2, -3, 5, 3)[i]; r = 1 + q * 3.4; (ell(d, x, y - r, r, r, h('F8F4A0')), d.point((x - 1, y - r - 1), fill=L3)) if q < .8 else d.arc((x - 5, y - 4, x + 5, y + 2), 0, 360, fill=h('F8F4A0'))
    return line(im)
add('charca', [charca(t) for t in range(6)], (.5, .3))
def planta(t):
    im, d = new(40); q = sin(t * pi / 2) * 1.6
    for a, L, w in ((-.9, 17, 3), (-.35, 24, 3.4), (.3, 22, 3.2), (.95, 16, 3)):
        P = [(20 + sin(a) * L * k + q * k * k, 36 - cos(a) * L * k + (k ** 3) * abs(a) * 7) for k in np.linspace(0, 1, 8)]
        for i in range(7): d.line([P[i], P[i + 1]], fill=(R1, h('A01830'))[i > 2], width=max(1, round(w * (1 - i / 8)))); d.point(P[i], fill=h('E0405A'))
    ell(d, 20 + q * .5, 15, 5, 6, L0); ell(d, 20 + q * .5, 14, 3.4, 4, L1); ell(d, 20 + q * .5, 13, 1.6, 2, L2); [d.polygon([(20 + s * 2, 18), (20 + s * 8, 9), (20 + s * 5, 19)], fill=h('A01830')) for s in (-1, 1)]; return line(im)
add('planta', [planta(t) for t in range(4)])
def crys(im, x, y, L, w, a, c):
    d = ImageDraw.Draw(im); u, n = (sin(a), -cos(a)), (cos(a), sin(a)); q = lambda s, k: (x + u[0] * s + n[0] * k, y + u[1] * s + n[1] * k); d.polygon([q(0, -w), q(L * .72, -w), q(L, 0), q(L * .72, w), q(0, w)], fill=c[0]); d.polygon([q(0, -w), q(L * .72, -w), q(L, 0), q(0, 0)], fill=c[1]); d.line([q(1, -w * .4), q(L * .7, -w * .5)], fill=c[2]); d.point(q(L * .5, -w * .5), fill=c[3])
def cristal(t):
    im, d = new(40)
    for x, L, w, a in ((13, 14, 3, -.5), (27, 16, 3, .45), (20, 27, 4.4, -.04), (15, 9, 2, -.9)): crys(im, x, 36, L, w, a, (V0, V1, V2, V3))
    im = line(im); d = ImageDraw.Draw(im); x, y = ((18, 14), (26, 24), (12, 26), (21, 20))[t]; d.line((x - 2, y, x + 2, y), fill=V3); d.line((x, y - 2, x, y + 2), fill=V3); return im
add('cristal', [cristal(t) for t in range(4)])
def flotante(t):
    im, d = new(48); y = 20 + (0, 1, 2, 1)[t]; ell(d, 24, 43, 12 - t % 2, 3, h('8A1018')); d.polygon([(6, y), (9, y - 6), (18, y - 9), (31, y - 8), (40, y - 5), (43, y + 1), (39, y + 9), (33, y + 10), (29, y + 17), (22, y + 14), (15, y + 13), (9, y + 7)], fill=R1); d.polygon([(6, y), (9, y - 6), (18, y - 9), (31, y - 8), (40, y - 5), (43, y + 1), (30, y + 4), (17, y + 3)], fill=R3); d.polygon([(9, y - 5), (18, y - 8), (30, y - 7), (20, y - 3)], fill=R4)
    d.line([(6, y + 1), (17, y + 4), (30, y + 5), (43, y + 2)], fill=R0); d.line([(18, y + 5), (21, y + 10), (19, y + 13)], fill=L1); d.line([(31, y + 6), (29, y + 12)], fill=L0); d.line((12, y - 2, 20, y - 1), fill=R2); return line(im)
add('flotante', [flotante(t) for t in range(4)], (.5, .15))
def ore(kind, picked):
    im, d = new(32); P = [(4, 28), (6, 17), (13, 10), (21, 11), (27, 18), (29, 28)]
    if kind != 'flor_ceniza':
        if picked: rubble(d, 5, 27, 28, 3, (S0, S1, S2)); return line(im)
        c = (S0, S1, S2, S3); d.polygon(P, fill=c[1]); d.polygon([P[0], P[1], P[2], P[3], (15, 20)], fill=c[2]); d.line([P[1], P[2], P[3]], fill=c[3])
    if kind == 'azufre': Q = [h('A89018'), h('E8D038'), h('FFF890')]; [(ell(d, x, y, r, r * .8, Q[0]), ell(d, x - .5, y - .7, r * .7, r * .5, Q[1]), d.point((x - 1, y - 1), fill=Q[2])) for x, y, r in ((10, 19, 4), (18, 15, 4), (22, 23, 4), (14, 25, 3))]
    elif kind == 'obsidiana': [crys(im, x, y, L, w, a, (h('120A1C'), h('342448'), h('7A5CA8'), h('E8DCFF'))) for x, y, L, w, a in ((11, 24, 15, 3, -.4), (20, 25, 19, 3.4, .2), (15, 27, 11, 2.6, .0))]
    elif kind == 'hierro_abismo': [(ell(d, x, y, 3.4, 2.6, I1), ell(d, x - .6, y - .7, 2.2, 1.4, I3), d.point((x + 1, y + 1), fill=L1)) for x, y in ((11, 17), (19, 14), (23, 22), (14, 24))]; d.line([(8, 26), (14, 20), (20, 21), (25, 26)], fill=L0)
    elif kind == 'cristal_demonio': [crys(im, x, y, L, w, a, (V0, V1, V2, V3)) for x, y, L, w, a in ((10, 24, 14, 2.8, -.5), (17, 24, 21, 3.6, .02), (24, 25, 13, 2.6, .5))]
    elif kind == 'flor_ceniza':
        d.line((16, 30, 15, 16), fill=S2, width=2); d.polygon([(15, 24), (7, 19), (11, 27)], fill=S2); d.polygon([(16, 26), (24, 22), (21, 29)], fill=S3)
        if not picked: [ell(d, 15 + cos(i * 1.256 - 1.57) * 5, 12 + sin(i * 1.256 - 1.57) * 5, 3.4, 3, (B1, B2)[i % 2]) for i in range(5)]; ell(d, 15, 12, 3, 3, L1); ell(d, 15, 11, 1.4, 1.4, L3)
    return line(im)
for k in ('azufre', 'obsidiana', 'hierro_abismo', 'cristal_demonio', 'flor_ceniza'): add('ore_' + k, [ore(k, False), ore(k, True)], (.5, .1))

# ================================================================ mechanisms, forges, altars, portals
def ghost(d, x, y, s, t, c=(T0, T1, T2, T3), eye=INK):
    for i in range(9): q = i / 8; w = s * (1 - q * .55); ell(d, x + sin(t * pi / 3 + q * 4) * q * 2.4, y + q * s * 2.3, w, s * .55, c[1] if q > .6 else c[2])
    ell(d, x, y, s, s, c[2]); ell(d, x - s * .3, y - s * .35, s * .5, s * .4, c[3]); [ell(d, x + k * s * .38, y + s * .1, s * .17, s * .25, eye) for k in (-1, 1)]
def jaula(k, t=0):
    im, d = new(48)
    if not k: ghost(d, 24, 20 + (t % 2), 6, t)
    d.rectangle((9, 38, 39, 43), fill=I1); d.line((9, 38, 39, 38), fill=I3); d.rectangle((9, 8, 39, 12), fill=I1); d.line((9, 8, 39, 8), fill=I3); d.arc((19, 0, 29, 10), 180, 360, fill=I2, width=2)
    for i, x in enumerate((10, 16, 23, 30, 37)):
        if k and i in (2, 3): d.line((x, 12, x + 9, 24), fill=I2, width=2); continue
        d.line((x, 12, x, 38), fill=I2, width=2); d.line((x, 12, x, 38), fill=I3)
    if not k: d.rectangle((21, 23, 28, 29), fill=O2); d.point((24, 26), fill=INK)
    return line(im)
add('jaula', [jaula(0, t) for t in range(6)]); add('jaula_abierta', [jaula(1), jaula(1)])
def palanca(k):
    im, d = new(32); d.rectangle((7, 20, 25, 28), fill=S1); d.line((7, 20, 25, 20), fill=S3); e = (6, 6) if k == 0 else (26, 6); d.line((16, 21, *e), fill=I1, width=3); d.line((15, 21, e[0] - 1, e[1]), fill=I3); ell(d, *e, 3.4, 3.4, L0 if k == 0 else T1); ell(d, e[0] - 1, e[1] - 1, 1.4, 1.4, L2 if k == 0 else T3); return line(im)
add('palanca', [palanca(0), palanca(1)])
def forja(t):
    im, d = new(96); g = 88; stone(im, (8, 34, 58, g), 6, (S0, S1, S2, S3)); d.polygon([(6, 36), (20, 8), (46, 8), (60, 36)], fill=S1); d.polygon([(6, 36), (20, 8), (28, 8), (22, 36)], fill=S2); d.rectangle((20, 2, 46, 9), fill=O1); d.line((20, 2, 46, 2), fill=O3); door(d, 33, g - 6, 14, 18); flame(d, 33, g - 12, 9, t); [horn(d, 33 + s * 22, 38, s, 17) for s in (-1, 1)]
    d.rectangle((70, g - 12, 80, g), fill=O0); d.polygon([(60, g - 24), (90, g - 24), (84, g - 16), (80, g - 12), (70, g - 12), (66, g - 17)], fill=I1); d.line((60, g - 24, 90, g - 24), fill=I3, width=2)
    if t < 3: d.rectangle((70, g - 27, 82, g - 25), fill=L1); d.line((71, g - 27, 80, g - 27), fill=L3)
    return line(im)
add('forja', [forja(t) for t in range(6)])
def sacrificio(t):
    im, d = new(72); g = 62; [d.rectangle((8 + k * 5, g - k * 5 - 5, 64 - k * 5, g - k * 5), fill=(S1, S2, S1)[k]) or d.line((8 + k * 5, g - k * 5 - 5, 64 - k * 5, g - k * 5 - 5), fill=S3) for k in range(3)]
    d.rectangle((24, 32, 48, 47), fill=R1); d.line((25, 33, 25, 46), fill=R3, width=2); d.polygon([(16, 24), (56, 24), (50, 33), (22, 33)], fill=O1); d.line((16, 24, 56, 24), fill=O3, width=2); ell(d, 36, 24, 17, 3, L0); skull(d, 36, 39, 4); flame(d, 36, 21, 8, t, 2.3, (V0, V1, V2, V3)); [horn(d, 36 + s * 20, 26, s, 15) for s in (-1, 1)]; return line(im)
add('sacrificio', [sacrificio(t) for t in range(6)])
def grieta(t):
    im, d = new(80); g = 72
    for x in (14, 66): stone(im, (x - 8, 26, x + 8, g), x, (S0, S1, S2, S3)); horn(d, x, 26, -1 if x < 40 else 1, 20)
    for k, c in ((1, V0), (.82, V1), (.6, L0), (.4, L1), (.2, L3)): ell(d, 40 + sin(t * pi / 4) * (1 - k) * 4, 44, 17 * k, 27 * k, c)
    for i in range(10): a = i * .63 + t * pi / 4; q = .55 + .4 * ((i * 3) % 5) / 5; d.arc((40 - 17 * q, 44 - 27 * q, 40 + 17 * q, 44 + 27 * q), math.degrees(a), math.degrees(a) + 40, fill=(V2, L2)[i % 2])
    rubble(d, 4, 76, g + 1, 5); return line(im)
add('portal', [grieta(t) for t in range(8)])
def portal_off(): im = grieta(0).copy(); a = np.array(im); m = np.zeros((80, 80), bool); y, x = np.mgrid[:80, :80]; m = ((x - 40) / 18.) ** 2 + ((y - 44) / 28.) ** 2 < 1; a[m] = S0; a[m & ((x + y) % 9 == 0)] = S1; return Image.fromarray(a)
add('portal_dormido', [portal_off(), portal_off()])
def cartel():
    im, d = new(40); d.rectangle((18, 18, 22, 37), fill=O0); d.polygon([(4, 6), (32, 5), (38, 12), (32, 19), (4, 20)], fill=O1); d.line([(4, 6), (32, 5), (38, 12)], fill=O3); [d.line((8, y, 28, y), fill=O0) for y in (10, 13, 16)]; skull(d, 20, 4, 3); return [line(im)] * 2
add('cartel', cartel())
def llave(t):
    im, d = new(24); w = abs(cos(t * pi / 6)) * 5 + 1; ell(d, 12, 7, w, 5, O2); ell(d, 12, 7, w * .45, 2.4, INK); d.line((12, 12, 12, 21), fill=O2, width=2); d.line((12, 12, 12, 21), fill=O3); d.line((12, 17, 12 + w * .8, 17), fill=O2, width=2); d.line((12, 20, 12 + w * .7, 20), fill=O2); return line(im)
add('llave', [llave(t) for t in range(6)])
def puerta(k):
    im, d = new(48); stone(im, (4, 6, 44, 44), 1, (S0, S1, S2, S3)); d.rectangle((11, 12, 37, 44), fill=INK)
    if not k: d.rectangle((12, 13, 36, 44), fill=O0); [d.line((x, 13, x, 44), fill=O1, width=3) for x in (15, 21, 27, 33)]; [d.rectangle((12, y, 36, y + 2), fill=I2) for y in (18, 34)]; skull(d, 24, 26, 5); ell(d, 24, 40, 2, 2, O3)
    return line(im)
add('puerta', [puerta(0), puerta(1)], (.5, .08))
def muro():
    im, d = new(32); stone(im, (0, 2, 31, 31), 1, corner=None); d.line([(15, 2), (12, 11), (18, 17), (13, 24), (17, 31)], fill=INK, width=2); d.line([(18, 17), (26, 21)], fill=INK); d.line([(12, 11), (5, 14)], fill=INK); d.line((16, 18, 14, 23), fill=L1); return [line(im)] * 2
add('muro', muro(), (.5, 0))
def losa():
    im, d = new(64); d.polygon([(4, 26), (12, 18), (52, 18), (60, 26), (52, 40), (12, 40)], fill=R1); d.polygon([(4, 26), (12, 18), (52, 18), (60, 26), (52, 32), (12, 32)], fill=R3); d.rectangle((16, 21, 48, 29), fill=S2); d.rectangle((18, 22, 46, 28), fill=S1); skull(d, 32, 24, 3); [ell(d, x, 40, 4, 2, L1) for x in (16, 32, 48)]; return [line(im)] * 2
add('losa', losa(), (.5, .58))

# ================================================================ effects of the volcano and of the sea
def geiser(t):
    im, d = new(96); g = 88; H = (6, 34, 66, 78, 74, 54, 26, 6)[t]; w = (12, 9, 8, 8, 8, 7, 6, 4)[t]; ell(d, 48, g, 17, 5, L0); ell(d, 48, g, 12, 3, L1)
    for y in range(g, g - H, -1): q = (g - y) / max(1, H); x = 48 + sin(y * .2 + t) * 2; k = w * (1 - q * .3) + (4 * q if q > .8 else 0); d.line((x - k, y, x + k, y), fill=L0); d.line((x - k * .65, y, x + k * .65, y), fill=L1); d.line((x - k * .3, y, x + k * .3, y), fill=L2 if (y + t * 5) % 9 < 6 else L3)
    for i in range(12): a = -pi * (i + .5) / 12; r = 8 + t * 4; ell(d, 48 + cos(a) * r * 1.2, g - H * .9 + sin(a) * r + t * t * .5, max(1, 4 - t * .4), max(1, 4 - t * .4), (L1, L2)[i % 2])
    return line(im, R0)
add('geiser', [geiser(t) for t in range(8)], (.5, .08))
def bomba(t): im, d = new(32); [ell(d, 16 + (i % 2) * 2 - 1, 12 - i * 2.4, 7 - i * 1.2, 7 - i, (L0, L1, L2)[min(2, i)]) for i in range(5)]; d.polygon([(9, 20), (12, 13), (20, 12), (24, 19), (20, 27), (12, 26)], fill=R1); d.line([(12, 20 + t % 2), (17, 18), (21, 22)], fill=L2, width=2); return line(im)
add('bomba', [bomba(t) for t in range(4)], (.5, .4))
def fisura(t):
    im, d = new(96); q = min(1, (t + 1) / 3); a = [(8, 50), (20, 44), (31, 52), (44, 45), (56, 53), (68, 46), (88, 51)]; n = max(2, int(len(a) * q)); P = a[:n]; d.line(P, fill=INK, width=9 - (t > 4) * 3); d.line(P, fill=L0, width=6 - (t > 4) * 3); 
    if t < 6: d.line(P, fill=L1, width=3); d.line(P, fill=L2)
    if 2 <= t < 6: [flame(d, x, y - 2, 5 + (i + t) % 3, t + i) for i, (x, y) in enumerate(P)]
    return im
add('fisura', [fisura(t) for t in range(8)], (.5, .47))
def humo(t): im, d = new(64); q = t / 6; [ell(d, 32 + sin(i * 2 + t * .4) * 9 * (1 + q * .6), 34 - q * 8 + cos(i * 1.7) * 7, 12 * (1 + q * .3) - i, 11 * (1 + q * .3) - i, c[:3] + (round(230 * (1 - q * .55)),)) for i, c in enumerate((S0, S1, S1, S2, S2))]; return im
add('humo', [humo(t) for t in range(6)], (.5, .5))
def remolino(t):
    im = np.zeros((96, 96, 4), np.uint8); y, x = np.mgrid[:96, :96]; dx, dy = x - 47.5, (y - 47.5) * 1.75; r = np.hypot(dx, dy); a = np.arctan2(dy, dx); s = np.sin(a * 3 + r * .34 - t * 2 * pi / 6 * 1.0 * 1); m = r < 44; k = np.clip(1 - r / 46, 0, 1)
    c = np.array([[24, 62, 120], [40, 96, 160], [90, 160, 206], [214, 240, 250]]); i = np.where(s > .86, 3, np.where(s > .3, 2, 1)); i = np.where(r < 7, 0, i); im[..., :3] = (c[i] * (1 - .55 * k[..., None])).astype(np.uint8); im[..., 3] = np.where(m & ((s > -.2) | (r < 26)), np.where(r > 36, 150, 235), 0); return Image.fromarray(im)
add('remolino', [remolino(t) for t in range(6)], (.5, .5))
def ola(t):
    """a long low roller seen from above: a bright broken lip, the green wall behind it and lace of foam"""
    im, d = new(96); q = t / 7; W = 16 + q * 26; up = sin((q * .8 + .1) * pi); r = random.Random(3)
    for i in range(int(-W), int(W) + 1):
        k = 1 - (i / W) ** 2; x = 48 + i; y = 62 + (i / W) ** 2 * 6 + sin(i * .35 + t * .8) * 1.2; H = 2 + 9 * k * up
        d.line((x, y - H, x, y), fill=(36, 98, 160, 215)); d.line((x, y - H, x, y - H * .55), fill=(74, 152, 200, 235))
        if (i * 7 + t * 5) % 11 > 1: d.line((x, y - H - 1, x, y - H + (i * 3 + t) % 3), fill=(236, 248, 252, 255))
        if q > .35 and (i * 5 + t * 3) % 7 < 3: d.point((x, y + 1 + (i * 3) % 3), fill=(214, 238, 248, 220))
    for i in range(9): x = 48 + r.uniform(-1, 1) * W * .9; d.point((x, 50 - up * 5 + r.uniform(-3, 3) + q * q * 8), fill=(222, 242, 250, 255))
    return im
add('ola', [ola(t) for t in range(8)], (.5, .32))
def tesoro(t):
    im, d = new(40); [d.arc((20 - r, 26 - r * .5, 20 + r, 26 + r * .5), 0, 360, fill=(190, 230, 245, 200)) for r in (6 + t * 2, 14 - t)]; d.rectangle((13, 20, 27, 27), fill=O0 + ()); d.rectangle((13, 17, 27, 21), fill=O1); d.line((13, 17, 27, 17), fill=O3); d.rectangle((19, 19, 21, 23), fill=L2)
    x, y = ((15, 14), (25, 16), (20, 11), (28, 22))[t]; d.line((x - 2, y, x + 2, y), fill=L3); d.line((x, y - 2, x, y + 2), fill=L3); return im
add('tesoro', [tesoro(t) for t in range(4)], (.5, .35))

# ================================================================ the people
# The inhabitants are the demons of the game themselves (user, 2026-12-25): the idle sheets of the enemies with other colours and one
# thing of their trade each, so that nobody breaks the look of the cast.
import colorsys
def person(kind, ramps, extra=None, drop=None):
    """ramps: (hue from, hue to, new hue, saturation x, value x) over the coloured pixels; extra(d, im, x, y, t): x, y = top of the head"""
    src = Image.open(os.path.join(ROOT, 'Assets', 'Art', 'Characters', kind, 'Idle', kind + '_Idle_Right.png')).convert('RGBA'); c = src.height; out = []; top0 = None
    for t in range(src.width // c):
        im = src.crop((t * c + c // 2 - 24, c - 48, t * c + c // 2 + 24, c)); q = im.load()
        for y in range(48):
            for x in range(48):
                r, g, b, a = q[x, y]
                if a < 8 or max(r, g, b) < 18: continue
                hh, ss, vv = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255); deg = hh * 360
                if drop and drop(deg, ss, vv, x, y): q[x, y] = (0, 0, 0, 0); continue
                for lo, hi, to, sm, vm in ramps:
                    if ss > .18 and (lo <= deg <= hi if lo < hi else deg >= lo or deg <= hi): q[x, y] = tuple(round(v * 255) for v in colorsys.hsv_to_rgb((to % 360) / 360, min(1, ss * sm), min(1, vv * vm))) + (a,); break
        if drop:       # the ink that was left without a body
            keep = [(x, y) for y in range(1, 47) for x in range(1, 47) if q[x, y][3] > 8 and max(q[x, y][:3]) < 18 and not any(q[x + a, y + b][3] > 8 and max(q[x + a, y + b][:3]) >= 18 for a in (-1, 0, 1) for b in (-1, 0, 1))]
            for x, y in keep: q[x, y] = (0, 0, 0, 0)
        box = im.getbbox(); top0 = box[1] if top0 is None else top0
        if extra: extra(ImageDraw.Draw(im), im, 24, box[1], t)
        out.append(im)
    return out
SK, CL = (350, 18), (320, 349.9)         # the red of their skin, the wine of their clothes
def px(d, pts, c): [d.point(p, fill=c) for p in pts]
def x_sack(d, im, x, y, t):
    b = Image.new('RGBA', im.size); e = ImageDraw.Draw(b); ell(e, x - 8, y + 14, 5, 6, INK); ell(e, x - 8, y + 14, 4, 5, O1); ell(e, x - 9, y + 13, 2.4, 3, O2); px(e, ((x - 8, y + 8), (x - 7, y + 8)), O3); px(e, ((x - 10, y + 12), (x - 6, y + 16)), T2); b.alpha_composite(im); im.paste(b)
def x_apron(d, im, x, y, t): d.rectangle((x - 3, y + 14, x + 2, y + 19), fill=O1); d.line((x - 3, y + 14, x + 2, y + 14), fill=O3); px(d, ((x - 2, y + 17), (x + 1, y + 16)), L2)
def x_veil(d, im, x, y, t): px(d, [(x + a, y + 1 + abs(a) // 3) for a in range(-3, 4)], T3); px(d, ((x, y), (x, y + 2)), L3)
def x_flowers(d, im, x, y, t): [(px(d, ((x + a, y + b - 1), (x + a, y + b + 1), (x + a - 1, y + b), (x + a + 1, y + b)), c), d.point((x + a, y + b), fill=L3)) for a, b, c in ((-4, 4, L2), (0, 2, K2), (4, 4, V2))]
def x_hat(d, im, x, y, t): x -= 4; y += 11; d.rectangle((x - 5, y - 1, x + 4, y), fill=INK); d.rectangle((x - 3, y - 6, x + 2, y - 1), fill=INK); d.rectangle((x - 2, y - 5, x + 1, y - 2), fill=S2); d.line((x - 2, y - 2, x + 1, y - 2), fill=Z1)
def x_helm(d, im, x, y, t): d.line((x - 1, y + 3, x + 3, y + 3), fill=I3); d.line((x - 2, y + 4, x + 4, y + 4), fill=I2); d.point((x + 1, y + 2), fill=I3)
def x_crest(d, im, x, y, t): d.line((x - 1, y + 4, x + 4, y + 4), fill=O3); d.rectangle((x, y + 1, x + 2, y + 3), fill=L0); px(d, ((x - 1, y + 2), (x + 1, y), (x - 2, y + 3)), L1)
def x_bell(d, im, x, y, t): k = (0, 1, 0, -1, 0, 0)[t % 6]; d.line((x + 3, y + 13, x + 4 + k, y + 14), fill=INK); d.rectangle((x + 3 + k, y + 14, x + 6 + k, y + 17), fill=INK); d.rectangle((x + 4 + k, y + 14, x + 5 + k, y + 16), fill=L2); d.point((x + 4 + k, y + 17), fill=O3)
PIV = (.5, .25)
add('mercader', person('HellWarlock', [(*CL, 276, .85, 1.25), (0, 1, 276, .6, 1.2)], x_sack), PIV)
add('herrero', person('DemonAxe', [(*SK, 22, .8, 1.15), (*CL, 18, 1, .9)], x_apron), PIV)
add('virgilia', person('DemonQueen', [(*SK, 182, .72, 1.35), (*CL, 200, .7, 1.2), (205, 245, 190, .12, 1.6)], x_veil), PIV)
add('jardinera', person('DemonQueen', [(*SK, 330, .5, 1.55), (*CL, 285, .6, 1.3), (205, 245, 105, .75, .95)], x_flowers), PIV)
add('sepulturero', person('Demon', [(250, 285, 215, .55, .95), (286, 325, 222, 1, 1), (28, 60, 210, .18, 1.2)], x_hat), PIV)
add('soldado', person('ImpCrossbow', [(*SK, 95, .5, 1.15), (*CL, 105, .5, 1.1)], x_helm), PIV)
add('capitan', person('ImpTrident', [(*SK, 38, .75, 1.35), (*CL, 352, 1, 1.2)], x_crest), PIV)
add('nino', person('ImpBlade', [(*SK, 262, .5, 1.6), (*CL, 250, .5, 1.6)], x_bell, lambda deg, ss, vv, x, y: 100 < deg < 215 and x > 24), PIV)
add('alma', [(lambda im, d, t: (ghost(d, 16, 9 + sin(t * pi / 3), 4, t), line(im, T0))[1])(*new(32), t) for t in range(6)], (.5, .2))

# ================================================================ weather (HellDimension.Weather): drops, splashes, puddles, mist, storms
fade = lambda c, a: tuple(c[:3]) + (int(a),)
def soft(im, k): im.putalpha(im.getchannel('A').point(lambda v: int(v * k))); return im
def gota(kind, t):
    im, d = new(16); x = 8
    if kind == 'fuego': d.line((x, 1 + t % 2, x, 8), fill=L0, width=3); d.line((x, 4 - t % 2, x, 10), fill=L1, width=3); ell(d, x, 11, 2.4, 2.8, L2); d.point((x, 12), fill=L3); d.point((x + (-1) ** t * 2, 3 + t), fill=L1)
    elif kind == 'magma': d.line((x, 2 + t % 2, x, 8), fill=L0, width=2); ell(d, x, 10, 4, 4, S0); ell(d, x, 10, 3, 3, L0); ell(d, x - 1, 11, 2, 2, L2 if t % 2 else L1); d.point((x + 2, 8), fill=S1)
    elif kind == 'ceniza': w = (3, 2, 1, 2)[t % 4]; d.line((x - w, 8 + t % 2, x + w, 8 - t % 2), fill=A2, width=2); d.point((x, 7), fill=A3)
    elif kind == 'acido': d.line((x, 1, x, 9), fill=G1); d.line((x, 5, x, 12), fill=G2); ell(d, x, 12, 1.2, 1.8, G2); d.point((x, 13), fill=G3)
    elif kind == 'sangre': d.line((x, 2, x, 10), fill=C0); d.line((x, 6, x, 12), fill=C1); ell(d, x, 12, 1.2, 1.8, C1); d.point((x, 11), fill=C2)
    elif kind == 'hielo': [d.line((x - a * 3, 8 - b * 3, x + a * 3, 8 + b * 3), fill=(Z2, Z3)[t % 2]) for a, b in (((1, 0), (0, 1)) if t % 2 else ((1, 1), (1, -1)))]; d.point((x, 8), fill=Z3)
    elif kind == 'cristalito': d.polygon([(x, 15), (x - 3, 8), (x, 1), (x + 3, 8)], fill=K1); d.polygon([(x, 15), (x - 3, 8), (x, 1)], fill=K2); d.point((x - 1, 4 + t * 2), fill=K3)
    elif kind == 'piedra': [ell(d, x + sin(t * 2 + i) * 1.4, 8 - i * 2.4, 3.4 - i * .8, 2.6 - i * .5, (L1, L0, R1)[i]) for i in (2, 1, 0)]; ell(d, x, 11, 4, 3.6, S1); ell(d, x - 1, 10, 2, 1.6, S2); d.point((x + 1, 13), fill=L2)
    elif kind == 'brasa': d.rectangle((x - 1, 7, x + t % 2, 8), fill=(L1, L2, L3, L2)[t % 4]); d.point((x + 1, 5 + t % 3), fill=L0)
    elif kind == 'alma': ell(d, x, 6, 3, 3.4, T2); d.polygon([(x - 3, 7), (x + 3, 7), (x + (-1) ** t, 15)], fill=T1); ell(d, x - 1, 5, 1, 1.4, INK); d.point((x + 1, 5), fill=INK)
    return im
PAL = dict(fuego=(L0, L1, L2, L3), magma=(S1, L0, L1, L3), ceniza=(A0, A1, A2, A3), acido=(G0, G1, G2, G3), sangre=(C0, C1, C2, C3), hielo=(Z0, Z1, Z2, Z3), cristalito=(K0, K1, K2, K3), piedra=(S1, L0, L1, L2), brasa=(L0, L1, L2, L3), alma=(T0, T1, T2, T3), chispa=(V0, V1, V2, V3))
def salpica(kind, t):
    im, d = new(32); q = (t + 1) / 5; c = PAL[kind]; big = kind in ('magma', 'fuego', 'piedra', 'cristalito')
    if kind == 'ceniza': [ell(d, 16 + sin(i * 2.1) * 5 * q, 22 - i % 3 - 2 * q, 2.6 * (1 - q * .7), 1.4 * (1 - q * .7), c[1 + i % 3]) for i in range(5)]; return soft(im, 1 - q * .6)
    n = 9 if big else 5; r = random.Random(7)
    for i in range(n):
        a = pi * (i + .5) / n; v = r.uniform(.7, 1.1) * (11 if big else 7); x, y = 16 + cos(a) * v * q, 23 - sin(a) * v * q * 1.5 + 11 * q * q; s = (2 if big else 1) * (1 - q * .6); ell(d, x, y, s, s, c[3 - min(2, int(q * 3)) if i % 2 else 2 - min(1, int(q * 2))])
    d.ellipse((16 - 9 * q, 23 - 4 * q, 16 + 9 * q, 23 + 4 * q), outline=c[1]) if q < .9 else None
    if big and t < 2: ell(d, 16, 21, 4 - t, 5 - t * 2, c[3 - t])
    return im
def blob(d, x, y, a, b, c, seed, k=.16): d.polygon([(round(x + cos(i * pi / 9) * a * (1 + k * sin(i * 1.9 + seed))), round(y + sin(i * pi / 9) * b * (1 + k * cos(i * 2.3 + seed)))) for i in range(18)], fill=c)
def charco(kind, t):
    """0 forming, 1-5 alive, 6 and 7 going out"""
    im, d = new(48); x, y = 24, 26; g = .5 if t == 0 else 1; c = PAL[kind]
    if kind == 'fuego':
        blob(d, x, y + 6, 14 * g, 6 * g, S0, 1)
        if t < 6: [flame(d, x + dx * g, y + 5 + dy, r * g, t * 1.3 + dx, 2.6) for dx, dy, r in ((-7, -1, 4), (7, 0, 4), (0, 2, 5.4))]
        else: [d.point((x + sin(i * 4) * 10, y + 6 + cos(i * 3) * 3), fill=L1) for i in range(9 if t == 6 else 3)]; [ell(d, x + sin(i + t) * 3, y - i * 4 - 2, 3 - i * .5, 2.4 - i * .4, fade(A1, 150 - i * 40)) for i in range(3)]
        return im
    a, b = 17 * g, 9 * g
    if kind == 'magma':
        hot = t < 6; blob(d, x, y, a + 1, b + 1, INK, 2); blob(d, x, y, a, b, S1, 2); blob(d, x, y, a * .84, b * .8, (L0 if hot else (R0 if t == 6 else S0)), 2)
        if hot: blob(d, x, y - .5, a * .62, b * .56, L1, 2 + t * .5); blob(d, x - 2, y - 1, a * .3, b * .28, L2, t); bx = x + sin(t * 2.4) * 7; ell(d, bx, y + cos(t * 1.7) * 3, 2, 1.8, L3) if t % 2 else d.arc((bx - 3, y - 3, bx + 3, y + 3), 0, 360, fill=L2)
        [d.line((x + sin(i * 2) * 12, y + cos(i * 2) * 5, x + sin(i * 2 + .8) * 6, y + cos(i * 2 + .8) * 3), fill=(S0 if hot else (L0 if t == 6 else S2))) for i in range(4)]
    elif kind in ('acido', 'sangre'):
        k = 1 if t < 6 else (.8 if t == 6 else .55); blob(d, x, y, a * k, b * k, c[0], 3); blob(d, x, y - .5, a * k * .86, b * k * .8, c[1], 3); blob(d, x - 3, y - 2, a * k * .4, b * k * .3, c[2], 3); d.line((x - 6 * k, y - 4 * k, x - 1, y - 4 * k), fill=c[3])
        if kind == 'acido' and t < 6: [(ell(d, x + dx, y + dy, 1 + (t + i) % 3, 1 + (t + i) % 3, G2), d.point((x + dx - 1, y + dy - 1), fill=G3)) for i, (dx, dy) in enumerate(((-8, 2), (5, -1), (9, 3)))]; ell(d, x + 4 + sin(t) * 2, y - 8 - t * 1.6, 3, 2, fade(G2, 110))
    elif kind == 'ceniza': blob(d, x, y, a, b * .8, A0, 4); blob(d, x, y - 2, a * .86, b * .66, A1, 4); blob(d, x - 2, y - 4, a * .55, b * .4, A2, 4); d.line((x - 6, y - 6, x + 1, y - 7), fill=A3); [d.point((x + i * 5 - 6, y - 8 - (t + i) % 3), fill=A2) for i in range(3)]; soft(im, 1 if t < 6 else .75 if t == 6 else .45)
    elif kind == 'hielo':
        k = 1 if t < 6 else .8 if t == 6 else .5; blob(d, x, y, a * k, b * k, Z0, 5, .22); blob(d, x, y - 1, a * k * .9, b * k * .82, Z1, 5, .22); d.line((x - 9 * k, y - 3 * k, x - 2, y + 3 * k), fill=Z2); d.line((x + 1, y - 5 * k, x + 8 * k, y), fill=Z2); q = (t % 5) * 5; d.line((x - 10 + q, y - 3, x - 8 + q, y - 5), fill=Z3, width=2) if t < 6 else None
    elif kind == 'chispa':
        blob(d, x, y, a, b, fade(V0, 110), 6); r = random.Random(t * 7)
        for i in range(4 if t < 6 else 1):
            px, py = x + r.uniform(-12, 0), y + r.uniform(-5, 5)
            for _ in range(5): nx, ny = px + r.uniform(1, 6), py + r.uniform(-4, 4); d.line((px, py, nx, ny), fill=V3 if i % 2 else V2); px, py = nx, ny
    return im
for k in ('fuego', 'magma', 'ceniza', 'acido', 'sangre', 'hielo', 'cristalito', 'piedra', 'brasa', 'alma'): add('gota_' + k, [gota(k, t) for t in range(4)], (.5, .3)); add('salpica_' + k, [salpica(k, t) for t in range(5)], (.5, .28))
for k in ('fuego', 'magma', 'ceniza', 'acido', 'sangre', 'hielo', 'chispa'): add('charco_' + k, [charco(k, t) for t in range(8)], (.5, .42))
def niebla(k):
    """a bank of mist in four hard steps of alpha: pixel art, not a blur"""
    n = 96; r = np.random.default_rng(k); q = sum(np.asarray(Image.fromarray((r.random((s, s)) * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC), float) / 255 * w for s, w in ((5, .6), (10, .28), (22, .12)))
    yy, xx = np.mgrid[0:n, 0:n]; e = np.clip(1 - np.hypot((xx - n / 2) / (n * .5), (yy - n / 2) / (n * .34)), 0, 1); v = np.clip(q * 1.3 * e ** .6, 0, 1); a = np.select([v > .62, v > .48, v > .34, v > .2], [150, 112, 74, 36], 0).astype(np.uint8)
    im = Image.new('RGBA', (n, n), (255, 255, 255, 255)); im.putalpha(Image.fromarray(a)); return im
add('niebla', [niebla(k) for k in range(4)], (.5, .5))
def rayo(t):
    im, d = new(160); r = random.Random(3 + t // 2); P = [(80 + r.uniform(-24, 24), 0)]
    while P[-1][1] < 146: y = P[-1][1] + r.uniform(9, 17); P.append((P[-1][0] + r.uniform(-10, 10) + (80 - P[-1][0]) * (y / 150) ** 2 * .6, min(150, y)))
    P[-1] = (80, 150); w = (2, 7, 5, 3, 2, 1)[t]
    for i in (2, 4, 6):
        if i < len(P) and t < 4: x, y = P[i]; [d.line((x + j * 5 * (-1) ** i, y + j * 6, x + (j + 1) * 5 * (-1) ** i, y + (j + 1) * 6 + r.uniform(-3, 5)), fill=fade((255, 255, 255), 200), width=max(1, w // 2)) for j in range(3)]
    d.line(P, fill=fade((210, 200, 215), 150 if t < 4 else 90), width=w + 4); d.line(P, fill=(255, 255, 255, 255 if t < 5 else 160), width=w)
    if t: d.ellipse((80 - t * 6, 150 - t * 2.4, 80 + t * 6, 150 + t * 2.4), outline=(255, 255, 255, 230 - t * 30), width=2)
    return im
add('rayo', [rayo(t) for t in range(6)], (.5, .0625))
def desgarro(t):
    im, d = new(96); a = [(48 + sin(i * 1.7 + t * .4) * 3 + (5 + 9 * sin(pi * i / 10)) * s, 8 + i * 8) for s in (1, -1) for i in (range(11) if s == 1 else range(10, -1, -1))]; a[0] = a[-1] = (48, 4); a[10] = a[11] = (48, 92)
    d.polygon([(48 + (x - 48) * 1.5, y) for x, y in a], fill=V0); d.polygon([(48 + (x - 48) * 1.2, y) for x, y in a], fill=V1); d.polygon(a, fill=h('12041E')); r = random.Random(5)
    for i in range(12): y = 18 + (r.random() * 60 + t * 4) % 62; d.point((48 + sin(y * .3 + i) * 7, y), fill=(V2, V3, T2)[i % 3])
    ell(d, 48, 48 + sin(t * .8) * 2, 6, 8, V2); ell(d, 48 + sin(t * .8) * 2, 48, 2, 6, INK); d.line(a[:11], fill=V3)
    for i in range(6): q = i * pi / 3 + t * .26; ell(d, 48 + cos(q) * 30, 48 + sin(q) * 34, 1.6, 1.6, V2)
    return line(im)
add('desgarro', [desgarro(t) for t in range(8)], (.5, .5))
def torbellino(t):
    im, d = new(96)
    for i in range(15):
        y = 90 - i * 5.6; w = 5 + i * 2.3; x = 48 + sin(i * .5 + t * pi / 4) * (2 + i * .35); d.ellipse((x - w, y - 5, x + w, y + 5), fill=fade((A0, A1)[i % 2], 205)); q = (i * 1.3 + t * pi / 4) % (2 * pi); d.arc((x - w, y - 5, x + w, y + 5), int(q * 57), int(q * 57) + 110, fill=A3 if i % 3 else A2, width=2)
    for i in range(9): q = i * .7 + t * pi / 4; ell(d, 48 + cos(q) * (12 + i * 3), 88 - i * 9, 1.6, 1.4, (S1, L1, A3)[i % 3])
    return im
add('torbellino', [torbellino(t) for t in range(8)], (.5, .06))
def ola_lava(t):
    im, d = new(96)
    for k, (c, hh) in enumerate(((R0, 25), (L0, 22), (L1, 14), (L2, 7))): d.polygon([(4 + k * 3, 74)] + [(x, 66 - (hh - k * 2) * sin(pi * (x - 4) / 88) ** .6 - 3 * sin(x * .23 + t * pi / 4 + k)) for x in range(4 + k * 3, 93 - k * 3, 4)] + [(92 - k * 3, 74)], fill=c) if k < 2 else d.line([(x, 66 - (25 - k * 4) * sin(pi * (x - 4) / 88) ** .6 - 3 * sin(x * .23 + t * pi / 4) + k * 4) for x in range(12 + k * 4, 86 - k * 4, 4)], fill=c, width=3)
    r = random.Random(4)
    for i in range(12): x = r.uniform(12, 84); p = (t / 8 + r.random()) % 1; ell(d, x, 46 - 16 * sin(pi * p) * r.random() - 4, 1.8 - p, 1.8 - p, (L2, L3, L1)[i % 3])
    [ell(d, 14 + i * 11, 73 + sin(i + t * pi / 4), 5, 2.4, S1 if i % 2 else L1) for i in range(7)]; return im
add('ola_lava', [ola_lava(t) for t in range(8)], (.5, .24))
def serpiente(t):
    """a lava serpent that arches out of the sea and dives again"""
    im, d = new(96); n = 10; q = t / (n - 1); g = 78; W = [(48 + (i / 22 - .5) * 66, g - 40 * sin(pi * i / 22)) for i in range(23)]; a, b = int(q * 30) - 8, int(q * 30)
    for i in range(max(0, a), min(23, b)):
        x, y = W[i]; r = 6.4 if i < b - 2 else 7.6; ell(d, x, y, r, r, S1); ell(d, x, y - 1, r - 1.6, r - 2, R1); ell(d, x, y + 2, r - 3, 2.4, L1); d.polygon([(x - 3, y - r + 1), (x, y - r - 5), (x + 3, y - r + 1)], fill=L0)
    if 0 < b <= 23: x, y = W[b - 1]; ell(d, x + 4, y, 8, 6.4, R1); ell(d, x + 5, y - 2, 6, 3.6, R2); ell(d, x + 7, y - 2, 1.8, 1.8, L3); d.line((x + 6, y + 4, x + 13, y + 3), fill=L1, width=2); [horn(d, x - 1, y - 4, -s, 10) for s in (.4, 1)]
    d.rectangle((0, g + 1, 96, 96), fill=(0, 0, 0, 0)); im = line(im); d = ImageDraw.Draw(im)
    for x, k in ((W[0][0], q < .75), (W[-1][0], q > .45)):
        if k: d.arc((x - 13, g - 5, x + 13, g + 5), 0, 360, fill=L2, width=2); [ell(d, x + sin(i * 2 + t) * 11, g - 3 - (i * 5 + t * 3) % 13, 1.7, 1.7, (L2, L1, L3)[i % 3]) for i in range(6)]
    return im
add('serpiente', [serpiente(t) for t in range(10)], (.5, .19))
def pedrusco(k): im, d = new(32); blob(d, 16, 17, 9 + k, 8, S1, k * 2, .14); blob(d, 14, 14, 6 + k, 5, S2, k * 2, .14); d.line((10, 12, 15, 10), fill=S3); d.line([(15, 14), (19, 19), (17, 24)], fill=R1 if k else L0); return line(im)
add('pedrusco', [pedrusco(k) for k in range(3)], (.5, .45))
def esquirla(t):
    im, d = new(48); q = min(1, (t + 1) / 3); k = 1 if t < 5 else 1 - (t - 4) * .28
    for dx, hh, lean in ((-9, 15, -5), (9, 17, 5), (0, 28, 1)): H = hh * q * k; d.polygon([(24 + dx - 5, 40), (24 + dx + lean, 40 - H), (24 + dx + 5, 40)], fill=K1); d.polygon([(24 + dx - 5, 40), (24 + dx + lean, 40 - H), (24 + dx, 40)], fill=K2); d.line((24 + dx - 3, 38, 24 + dx + lean, 40 - H), fill=K3)
    [d.point((24 + sin(i * 2.2) * 5 * t, 36 - cos(i) * 3 * t), fill=K3) for i in range(8)]; return line(im, K0)
add('esquirla', [esquirla(t) for t in range(8)], (.5, .18))
# ---------------------------------------------------------------- shelters: frame 0 the floor and the back, frame 1 the roof
def shelter(kind, part):
    im, d = new(112); g = 90; x = 56
    if kind == 'refugio':
        if part == 0:
            ell(d, x, g - 6, 33, 13, fade(INK, 120)); d.polygon([(x - 29, g - 8), (x - 23, g - 15), (x + 24, g - 15), (x + 30, g - 7), (x + 24, g + 3), (x - 25, g + 3)], fill=O0); d.polygon([(x - 25, g - 8), (x - 20, g - 13), (x + 21, g - 13), (x + 26, g - 7), (x + 21, g + 1), (x - 21, g + 1)], fill=O1); [d.line((x - 18 + i * 9, g - 12, x - 20 + i * 10, g), fill=O2) for i in range(5)]
            for s in (-1, 1): d.line((x + s * 34, g - 14, x + s * 31, g - 56), fill=B1, width=4); d.line((x + s * 34 - 1, g - 14, x + s * 31 - 1, g - 56), fill=B3); ell(d, x + s * 34, g - 13, 4, 2.4, S1)
            ell(d, x + 20, g - 17, 3, 3.4, O1); d.rectangle((x + 18, g - 18, x + 22, g - 15), fill=L2)
        else:
            d.polygon([(x - 45, g - 38), (x - 34, g - 64), (x, g - 72), (x + 34, g - 64), (x + 45, g - 38), (x + 30, g - 44), (x + 15, g - 37), (x, g - 43), (x - 15, g - 37), (x - 30, g - 44)], fill=O0); d.polygon([(x - 41, g - 42), (x - 32, g - 62), (x, g - 70), (x + 32, g - 62), (x + 41, g - 42), (x + 29, g - 48), (x + 15, g - 42), (x, g - 48), (x - 15, g - 42), (x - 29, g - 48)], fill=O1); d.polygon([(x - 32, g - 61), (x, g - 69), (x + 32, g - 61), (x + 12, g - 58), (x - 14, g - 57)], fill=O2)
            for a, b in ((-20, -54), (14, -52), (30, -50)): d.rectangle((x + a - 4, g + b - 3, x + a + 5, g + b + 3), fill=R1); [d.point((x + a + i, g + b - 4), fill=B2) for i in (-3, 0, 3)]
            for s in (-1, 1): [d.line((x + s * (12 + i * 2), g - 68 + i * 8, x + s * (22 + i * 5), g - 47), fill=O0) for i in range(1)]; ell(d, x + s * 33, g - 62, 3, 3, B2)
            horn(d, x - 5, g - 69, -1, 14); horn(d, x + 5, g - 69, 1, 14); skull(d, x, g - 70, 6)
    elif kind == 'cueva':
        if part == 0:
            ell(d, x, g - 6, 42, 16, S0); ell(d, x, g - 8, 36, 12, S1); d.pieslice((x - 38, g - 62, x + 38, g + 14), 180, 360, fill=h('120A14')); d.rectangle((x - 38, g - 25, x + 38, g - 16), fill=h('120A14')); ell(d, x, g - 6, 34, 10, S1); [ell(d, x + a, g - 6 + b, 3, 1.6, S2) for a, b in ((-20, 2), (12, -3), (24, 3), (-6, 4))]; [d.line((x + a, g - 18, x + a + 1, g - 14), fill=S2) for a in range(-30, 32, 8)]
            flame(d, x - 22, g - 12, 4, 1); [d.line((x - 28, g - 8 - i, x - 17, g - 10 + i), fill=O0, width=2) for i in (0, 2)]
        else:
            blob(d, x, g - 56, 48, 27, R0, 2, .09); blob(d, x - 1, g - 59, 45, 24, R1, 2, .09); blob(d, x - 5, g - 65, 36, 16, R2, 4, .12); blob(d, x - 10, g - 70, 22, 8, R3, 5, .16)
            for a, l in ((-34, 13), (-22, 17), (-9, 11), (5, 15), (18, 12), (31, 16)): d.polygon([(x + a - 5, g - 40), (x + a + 5, g - 40), (x + a, g - 40 + l)], fill=R1); d.line((x + a - 3, g - 40, x + a, g - 40 + l - 2), fill=R3)
            [d.line([(x + a, g - 74), (x + a + 5, g - 64), (x + a + 2, g - 55)], fill=R0) for a in (-26, 6, 27)]; [ell(d, x + a, g - 62 + b, 3, 2, L0 if i % 2 else R3) for i, (a, b) in enumerate(((20, 4), (30, 2), (-32, 3)))]
            d.polygon([(x - 46, g - 46), (x - 36, g - 44), (x - 38, g - 14), (x - 47, g - 11)], fill=R1); d.polygon([(x + 46, g - 46), (x + 36, g - 44), (x + 38, g - 14), (x + 47, g - 11)], fill=R0); d.line((x - 45, g - 44, x - 46, g - 14), fill=R3, width=2)
    else:
        if part == 0:
            ell(d, x, g - 7, 40, 16, INK); ell(d, x, g - 8, 38, 14, S1); ell(d, x, g - 8, 30, 10.6, S0); d.ellipse((x - 26, g - 17, x + 26, g + 1), outline=T1); [ell(d, x + cos(i * pi / 4) * 34, g - 8 + sin(i * pi / 4) * 12.4, 1.8, 1.4, T2) for i in range(8)]; d.polygon([(x, g - 15), (x + 11, g - 7), (x - 11, g - 7)], outline=T1); d.polygon([(x, g - 1), (x + 11, g - 9), (x - 11, g - 9)], outline=T1)
        else:
            d.pieslice((x - 43, g - 82, x + 43, g + 6), 180, 360, fill=S0); d.pieslice((x - 40, g - 79, x + 38, g + 2), 180, 360, fill=S1); d.pieslice((x - 36, g - 76, x + 10, g - 6), 190, 320, fill=S2)
            for a in (-26, 0, 26): d.arc((x + a - 40, g - 80, x + a * .1 + 40, g + 4), 270 if a else 180, 360 if a else 181, fill=T0)
            d.arc((x - 43, g - 82, x + 43, g + 6), 180, 360, fill=T1, width=2); d.line([(x - 30, g - 52), (x - 20, g - 66), (x - 6, g - 73)], fill=T3, width=2); [d.line([(x + a, g - 40), (x + a * .7, g - 60), (x, g - 79)], fill=T0) for a in (-24, 24)]
            d.pieslice((x - 20, g - 62, x + 20, g - 18), 180, 360, fill=(0, 0, 0, 0)); d.rectangle((x - 20, g - 41, x + 20, g - 38), fill=(0, 0, 0, 0)); d.arc((x - 21, g - 63, x + 21, g - 17), 180, 360, fill=O2, width=3); d.rectangle((x - 43, g - 40, x - 21, g - 36), fill=O1); d.rectangle((x + 21, g - 40, x + 43, g - 36), fill=O1); d.polygon([(x - 5, g - 80), (x, g - 90), (x + 5, g - 80)], fill=T2)
            for s in (-1, 1): d.rectangle((x + s * 36 - 4, g - 38, x + s * 36 + 4, g - 12), fill=S1); d.line((x + s * 36 - 4, g - 38, x + s * 36 - 4, g - 12), fill=S3); d.rectangle((x + s * 36 - 6, g - 14, x + s * 36 + 6, g - 10), fill=O1)
    return line(im)
for k in ('refugio', 'cueva', 'cupula'): add(k, [shelter(k, 0), shelter(k, 1)], (.5, .2))
def campana(k):
    im, d = new(64); g = 60
    for s in (-1, 1): d.rectangle((32 + s * 21 - 3, 10, 32 + s * 21 + 3, g), fill=S1); d.line((32 + s * 21 - 3, 10, 32 + s * 21 - 3, g), fill=S3); d.rectangle((32 + s * 21 - 5, g - 4, 32 + s * 21 + 5, g), fill=O1)
    d.rectangle((7, 7, 57, 12), fill=O1); d.line((7, 7, 57, 7), fill=O3); [horn(d, 32 + s * 25, 8, s * .6, 9) for s in (-1, 1)]; a = (0, .3, 0, -.3)[k]; b = Image.new('RGBA', (64, 64)); e = ImageDraw.Draw(b)
    e.line((32, 11, 32, 18), fill=I2, width=2); e.polygon([(26, 19), (38, 19), (41, 34), (46, 42), (18, 42), (23, 34)], fill=O1); e.polygon([(26, 19), (31, 19), (29, 34), (25, 42), (18, 42), (23, 34)], fill=O2); e.line((18, 42, 46, 42), fill=O3, width=2); ell(e, 32, 46, 3, 3, I1); e.line((25, 32, 39, 32), fill=O0); ell(e, 32, 27, 2, 2, L1)
    im.alpha_composite(b.rotate(math.degrees(a), Image.NEAREST, center=(32, 11))); return line(im)
add('campana', [campana(k) for k in range(4)])
def cadena(k):
    im, d = new(64)
    for i in range(9 if k else 11): y = i * 5; d.ellipse((29, y, 35, y + 6), outline=I2) if i % 2 else d.line((32, y, 32, y + 6), fill=I1, width=2)
    if k == 0: d.arc((25, 50, 39, 63), 300, 200, fill=I2, width=3); d.line((32, 52, 32, 56), fill=I3)
    elif k == 1: skull(d, 32, 51, 8)
    else: d.rectangle((22, 44, 42, 61), outline=I1); [d.line((x, 44, x, 61), fill=I2) for x in (26, 32, 38)]; d.line((20, 44, 44, 44), fill=O2, width=2); ell(d, 32, 55, 3, 3, B2)
    return line(im)
add('cadena', [cadena(k) for k in range(3)], (.5, .97))
# ================================================================ icons 32 x 32
def icon(name, fn):
    im, d = new(32); q = fn(im, d); F['icon:' + name] = ([line(q or im)], [.5, .5])
def crop_ore(k):
    def f(im, d): im.alpha_composite(ore(k, False), (0, 0)); return im
    return f
for k in ('azufre', 'hierro_abismo', 'cristal_demonio', 'flor_ceniza'): icon(k, crop_ore(k))
icon('alma_perdida', lambda im, d: ghost(d, 16, 9, 6, 1)); icon('lingote_infernal', lambda im, d: (d.polygon([(3, 20), (9, 12), (28, 12), (24, 20)], fill=I2), d.polygon([(3, 20), (24, 20), (24, 26), (3, 26)], fill=I1), d.polygon([(24, 20), (28, 12), (28, 19), (24, 26)], fill=I0), d.line((9, 12, 28, 12), fill=I3), d.line([(6, 23), (11, 21), (15, 25), (21, 22)], fill=L1, width=2), d.line([(11, 16), (18, 14), (24, 16)], fill=L2)) and None)
icon('escama_dragon', lambda im, d: (d.polygon([(16, 2), (27, 11), (25, 22), (16, 30), (7, 22), (5, 11)], fill=R1), d.polygon([(16, 2), (16, 30), (7, 22), (5, 11)], fill=L0), d.line([(16, 4), (16, 28)], fill=L2), [d.arc((8, y, 24, y + 9), 200, 340, fill=R0) for y in (9, 15, 21)]) and None)
icon('corazon_magma', lambda im, d: (ell(d, 11, 12, 8, 8, S1), ell(d, 21, 12, 8, 8, S1), d.polygon([(3, 15), (29, 15), (16, 30)], fill=S1), ell(d, 11, 11, 5, 4, S2), d.line([(9, 8), (14, 15), (11, 20), (17, 26)], fill=L1, width=3), d.line([(14, 15), (23, 12)], fill=L1, width=2), d.line([(9, 8), (14, 15), (11, 20)], fill=L3)) and None)
icon('pocion_ascua', lambda im, d: (d.rectangle((13, 3, 19, 10), fill=O1), d.rectangle((12, 8, 20, 11), fill=B2), ell(d, 16, 20, 9, 9, I3), ell(d, 16, 21, 7.4, 7, L0), ell(d, 15, 22, 5, 4.4, L1), ell(d, 13, 19, 2, 2.4, L3)) and None)
icon('perla_abisal', lambda im, d: (d.pieslice((3, 12, 29, 34), 0, 180, fill=T0), d.pieslice((3, 4, 29, 26), 180, 360, fill=T1), [d.line((16, 6, 16 + k * 5, 14), fill=T0) for k in (-2, -1, 0, 1, 2)], ell(d, 16, 17, 6, 6, B3), ell(d, 14, 15, 2.4, 2.4, (255, 255, 255, 255))) and None)
def weapon(kind):
    def f(im, d):
        if kind == 'espada': d.line((6, 26, 11, 21), fill=O0, width=4); d.line((7, 16, 16, 25), fill=O2, width=3); [d.polygon([(11, 18), (25, 3), (29, 3), (29, 7), (14, 21)], fill=S1), d.line((12, 19, 27, 4), fill=L1, width=2), d.line((14, 18, 26, 6), fill=L3)]
        elif kind == 'hacha': d.line((6, 28, 22, 8), fill=O0, width=3); d.polygon([(14, 4), (24, 2), (30, 10), (28, 20), (20, 14)], fill=I1); d.line([(24, 2), (30, 10), (28, 20)], fill=L1, width=2); d.polygon([(14, 4), (8, 8), (12, 13), (18, 10)], fill=I2)
        elif kind == 'lanza': d.line((3, 29, 22, 10), fill=O1, width=3); d.polygon([(20, 12), (21, 4), (30, 2), (28, 11)], fill=V1); d.line((21, 11, 29, 3), fill=V3); [d.polygon([(18, 14), (18 + a, 14 + b), (21, 11)], fill=V0) for a, b in ((-5, -3), (3, 5))]
        elif kind == 'baston': d.line((6, 30, 18, 12), fill=S2, width=3); [horn(d, 20 + s * 4, 14, s, 12) for s in (-1, 1)]; ell(d, 20, 7, 4.4, 4.4, V1); ell(d, 19, 6, 2, 2, V3)
        elif kind == 'daga': d.line((7, 26, 11, 22), fill=O1, width=4); d.line((8, 18, 15, 25), fill=I2, width=3); d.polygon([(12, 20), (24, 5), (28, 4), (26, 10), (15, 23)], fill=V0); d.line((14, 21, 26, 6), fill=V2)
        elif kind == 'arco': [d.arc((2 + k, 2 + k, 34 - k, 34 - k), 120, 330, fill=(R1, L0, L1)[k]) for k in range(3)]; d.line((9, 30, 31, 11), fill=B2); d.line((8, 8, 27, 26), fill=O2, width=2); d.polygon([(4, 4), (11, 6), (6, 11)], fill=L2)
        elif kind == 'armadura': d.polygon([(5, 7), (12, 4), (16, 8), (20, 4), (27, 7), (25, 17), (23, 28), (9, 28), (7, 17)], fill=S1); d.polygon([(5, 7), (12, 4), (16, 8), (16, 28), (9, 28), (7, 17)], fill=S2); d.line([(12, 12), (16, 16), (20, 12)], fill=L1, width=2); d.line((16, 16, 16, 27), fill=L1); [horn(d, 16 + s * 10, 8, s, 7) for s in (-1, 1)]; [d.line((9, y, 23, y), fill=S0) for y in (20, 24)]
    return f
for k in ('espada', 'hacha', 'lanza', 'baston', 'daga', 'arco', 'armadura'): icon('inf_' + k, weapon(k))
def gear(k):
    def f(im, d):
        if k == 'casco': d.pieslice((6, 5, 26, 31), 180, 360, fill=S1); d.rectangle((6, 17, 26, 26), fill=S1); d.pieslice((8, 7, 18, 27), 180, 300, fill=S2); d.rectangle((9, 17, 23, 20), fill=L1); d.line((16, 6, 16, 26), fill=O2, width=2); [horn(d, 16 + s * 9, 13, s, 12) for s in (-1, 1)]; d.line((6, 26, 26, 26), fill=O1, width=2)
        elif k == 'mascara': ell(d, 13, 12, 9, 8, O1); ell(d, 12, 10, 6, 4, O2); d.polygon([(15, 12), (30, 23), (28, 27), (12, 20)], fill=O1); d.line((17, 14, 29, 24), fill=O3); ell(d, 10, 12, 3.6, 3.6, I2); ell(d, 10, 12, 2.2, 2.2, G2); d.line((3, 9, 8, 26), fill=O0, width=2)
        elif k == 'capa': d.polygon([(11, 4), (21, 4), (27, 27), (21, 25), (16, 29), (11, 25), (5, 27)], fill=A0); d.polygon([(11, 4), (16, 4), (14, 26), (11, 25), (5, 27)], fill=A1); d.line((12, 6, 8, 24), fill=A2); d.line((11, 5, 21, 5), fill=O2, width=3); ell(d, 16, 6, 2, 2, L1)
        elif k == 'botas': [(d.polygon([(x, 5), (x + 8, 5), (x + 8, 19), (x + 13, 23), (x + 13, 27), (x, 27)], fill=S1), d.line((x + 1, 6, x + 1, 25), fill=S3), d.rectangle((x, 25, x + 13, 28), fill=L0), d.line((x, 25, x + 13, 25), fill=L2), d.line((x, 10, x + 8, 10), fill=O2, width=2)) for x in (3, 16)]
        elif k == 'amuleto': d.arc((6, -4, 26, 18), 10, 170, fill=O2, width=2); d.polygon([(16, 12), (25, 20), (16, 30), (7, 20)], fill=O1); [d.polygon([(16, 20), p, q], fill=c) for p, q, c in (((16, 13), (23, 20), L1), ((23, 20), (16, 28), G2), ((16, 28), (9, 20), Z1), ((9, 20), (16, 13), V2))]; ell(d, 16, 20, 2, 2, B3)
        elif k == 'escudo': d.polygon([(5, 5), (27, 5), (26, 19), (16, 30), (6, 19)], fill=I1); d.polygon([(5, 5), (16, 5), (16, 30), (6, 19)], fill=I2); d.line([(5, 5), (27, 5), (26, 19), (16, 30), (6, 19), (5, 5)], fill=O2, width=2); ell(d, 16, 15, 5, 5, T0); ell(d, 15, 14, 3.4, 3.4, T2); d.point((14, 13), fill=T3)
        elif k == 'orbe': ell(d, 16, 14, 10, 10, Z0); ell(d, 15, 13, 8, 8, Z1); ell(d, 13, 10, 4, 3.4, Z3); [d.line((16 - a * 6, 15 - b * 6, 16 + a * 6, 15 + b * 6), fill=Z2) for a, b in ((1, 0), (.5, .87), (-.5, .87))]; d.polygon([(8, 24), (24, 24), (22, 30), (10, 30)], fill=O1); d.line((8, 24, 24, 24), fill=O3)
        else: d.polygon([(2, 24), (16, 6), (30, 24), (23, 21), (16, 25), (9, 21)], fill=O1); d.polygon([(2, 24), (16, 6), (16, 25), (9, 21)], fill=O2); [d.line((x, 21, x, 30), fill=B2, width=2) for x in (6, 26)]; d.rectangle((18, 14, 22, 18), fill=R2)
    return f
for k, n in (('casco', 'casco_magma'), ('mascara', 'mascara_gas'), ('capa', 'capa_ceniza'), ('botas', 'botas_volcan'), ('amuleto', 'amuleto'), ('escudo', 'escudo_termico'), ('orbe', 'orbe_frio')): icon('eq_' + n, gear(k))
icon('toldo', gear('toldo'))

def sheet(out):
    W = 1500; x = y = rowh = 0; items = [(n, f[0] if len(f) < 3 or n in ('volcan', 'templo') else None, f) for n, (f, _) in F.items()]; big = Image.new('RGBA', (W, 4200), (94, 48, 57, 255)); d = ImageDraw.Draw(big)
    for n, one, fs in items:
        im = fs[0] if one is not None and len(fs) > 2 else None; row = [im] if im else fs[:4]; w = sum(q.width for q in row); hh = row[0].height
        if x + w > W: x = 0; y += rowh + 12; rowh = 0
        d.text((x + 2, y), n, fill=(255, 220, 160, 255)); [big.alpha_composite(q, (x + sum(z.width for z in row[:i]), y + 10)) for i, q in enumerate(row)]; x += w + 6; rowh = max(rowh, hh)
    big.crop((0, 0, W, y + rowh + 14)).convert('RGB').save(out)
def write():
    sys.path.insert(0, os.path.join(ROOT, 'Tools', 'CharAnim')); import fix_slicing
    os.makedirs(FXD, exist_ok=True); tm = open(os.path.join(FXD, '..', 'Fx2', 'arcane_anim_48x48.png.meta'), encoding='utf-8').read(); im0 = open(os.path.join(ICO, 'pan.png.meta'), encoding='utf-8').read(); g0 = lambda s: s.split('guid: ')[1].split('\n')[0]
    for n, (fs, piv) in F.items():
        ic = n.startswith('icon:'); s = fs[0].width; im = Image.new('RGBA', (s * len(fs), s)); [im.paste(f, (i * s, 0)) for i, f in enumerate(fs)]; q = os.path.join(ICO, n[5:] + '.png') if ic else os.path.join(FXD, n + '.png'); im.save(q); m = q + '.meta'; old = g0(open(m, encoding='utf-8').read()) if os.path.exists(m) else uuid.uuid4().hex; t = im0 if ic else tm
        open(m, 'w', encoding='utf-8', newline='\n').write(t.replace(g0(t), old))
        if not ic: fix_slicing.fix_sheet(q, s, piv, False)
    print('ok', len(F))
if __name__ == '__main__': sheet(sys.argv[2]) if '--hoja' in sys.argv else write()
