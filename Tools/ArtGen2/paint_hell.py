"""Painted ground of the Hell dimension (redrawn 2026-12-25): plates of dark red rock over a sea of lava.

  python Tools/ArtGen2/paint_hell.py [Hell.txt [out folder]]     (after Tools/GameGen/hell_world.py)
  -> Resources/HellGround/hell_ground_<cx>_<cy>.png  (512 x 512 chunks, 16 px per cell, cy = 0 at the north; the game loads
     only those near the hero) + Resources/HellGround/map.png (3 px per cell, the map screen)
     + the lava, the bridge stone and the HellFx sprites (steam, embers, lava falls, vents, craters, spikes)

The map's cells are melted into rounded shapes. A plate ends in a banded cliff over the lava (dark red to the front, ochre
at the corners); the solid cells are the void: black, with tall banded walls under its southern edge. Lava and bridges are
left TRANSPARENT: the game draws the moving lava and the bridges underneath."""
import os, sys, uuid
from math import sin, cos, pi
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
SRC = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'Hell.txt')
HELL = os.path.join(ROOT, 'Assets', 'Art', 'World', 'Hell')
FXD = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'HellFx')
GROUND = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'HellGround')
PREVIEW = os.path.join(ROOT, 'Documentation', 'CharacterPreviews', 'hell_ground.png')
CELL, CHUNK = 16, 512
VOID, INK = (30, 28, 32), (44, 22, 32)
RED = [(142, 70, 80), (128, 58, 70), (98, 18, 48), (84, 14, 42)]           # front faces: light band, dark band
OCH = [(190, 116, 64), (170, 98, 54), (140, 84, 42), (116, 66, 36)]        # corners
FLOOR = {'A': (94, 48, 57), 'B': (102, 66, 74), 'C': (108, 66, 64), 'D': (102, 47, 48), 'E': (96, 46, 54), 'F': (84, 46, 66), 'G': (86, 36, 46), 'X': (100, 48, 46), 'Y': (84, 44, 66), 'Z': (94, 44, 50), '#': (94, 48, 57),
         'H': (88, 50, 66), 'I': (112, 72, 52), 'J': (76, 56, 78), 'K': (92, 38, 38), 'M': (106, 58, 54), 'N': (110, 54, 44), 'U': (82, 52, 58), 'V': (74, 54, 74), 'W': (104, 68, 50), 'Q': (72, 38, 66)}
ORG = [0, 0]                                                                # first pixel row and column of the piece being painted

def load(src):
    L = open(src, encoding='utf-8').read().split('\n'); W, H = map(int, L[0].split()[1:3]); i, j = L.index('TERRAIN') + 1, L.index('REGIONS') + 1
    return W, H, np.array([list(r) for r in L[i:i + H]]), np.array([list(r) for r in L[j:j + H]])

def noise(h, w, scale, seed):
    """smooth noise tied to the world, so that the pieces match"""
    g = np.random.default_rng(seed).random((4200 // scale + 4, 7400 // scale + 4)).astype(np.float32); y, x = (ORG[0] + np.arange(h, dtype=np.float32)) / scale, (ORG[1] + np.arange(w, dtype=np.float32)) / scale
    j, i = y.astype(int), x.astype(int); v, u = (y - j)[:, None], (x - i)[None, :]; A = g[j] * (1 - v) + g[j + 1] * v; return A[:, i] * (1 - u) + A[:, i + 1] * u
def since(mask, axis_down=True):
    """rows to the nearest True above (axis_down) or below, and that row"""
    h = mask.shape[0]; idx = np.arange(h, dtype=np.int32)[:, None]
    if axis_down: r = np.maximum.accumulate(np.where(mask, idx, np.int32(-9999)), 0); return idx - r, r
    r = np.minimum.accumulate(np.where(mask, idx, np.int32(99999))[::-1], 0)[::-1]; return r - idx, r
def lateral(mask):
    """columns to the nearest True at either side"""
    w = mask.shape[1]; i = np.arange(w, dtype=np.int32)[None, :]; a = np.maximum.accumulate(np.where(mask, i, np.int32(-9999)), 1); b = np.minimum.accumulate(np.where(mask, i, np.int32(99999))[:, ::-1], 1)[:, ::-1]; return np.minimum(i - a, b - i)

def paint(T, R, W, H):
    h, w = H * CELL, W * CELL; up = lambda m: np.kron(m.astype(np.float32), np.ones((CELL, CELL), np.float32)); blur = lambda m: ndimage.gaussian_filter(up(m), 5.5)
    hole = np.isin(T, ['L', '=', 'S', 'B']); void = T == 'c'; land = ~hole & ~void
    wob = (noise(h, w, 9, 1) - .5) * .34 + (noise(h, w, 5, 2) - .5) * .16
    fl, fh, fv = blur(land) + wob, blur(hole), blur(void) + (noise(h, w, 11, 3) - .5) * .2
    k = np.argmax(np.stack([fl, fh, fv]), 0); L_, V_ = k == 0, k == 2
    L_ = ndimage.binary_opening(L_, iterations=2); V_ = V_ & ~L_; Y, X = np.arange(h, dtype=np.int32)[:, None] + np.zeros((1, w), np.int32), np.arange(w, dtype=np.int32)[None, :] + np.zeros((h, 1), np.int32); del fl, fh, fv, k, wob
    LY, LX = Y, X; Y, X = Y + ORG[0], X + ORG[1]; img = np.zeros((h, w, 4), np.uint8); img[..., 3] = 255
    # floor: flat, with the colour of its region and few marks
    wx, wy = ((noise(h, w, 26, 4) - .5) * 40).astype(int), ((noise(h, w, 26, 5) - .5) * 40).astype(int); reg = R[np.clip((LY + wy) // CELL, 0, H - 1), np.clip((LX + wx) // CELL, 0, W - 1)]
    patch = noise(h, w, 40, 6) + .4 * noise(h, w, 14, 7)
    for q, c in FLOOR.items():
        m = reg == q
        if m.any(): img[m, :3] = c
    dark = patch < .5; img[dark, :3] = (img[dark, :3] * .94).astype(np.uint8)
    road = ndimage.gaussian_filter(up(T == 'p'), 5) + (noise(h, w, 7, 8) - .5) * .5 > .5; img[road, :3] = (img[road, :3] * .86).astype(np.uint8)
    slab = road & (((X + (Y // 10 % 2) * 9) % 18 == 0) | (Y % 10 == 0)) & (noise(h, w, 12, 9) > .52); img[slab, :3] = (img[slab, :3] * .82).astype(np.uint8)
    rng = np.random.default_rng(12 + ORG[0] + ORG[1]); n = h * w // 2600
    for x, y, s in zip(rng.integers(8, w - 8, n), rng.integers(8, h - 8, n), rng.random(n)):
        if not L_[y - 4:y + 5, x - 4:x + 5].all(): continue
        b = img[y, x, :3].astype(int)
        if s < .16: img[y - 1:y + 2, x - 2:x + 3, :3] = INK; img[y - 1:y + 1, x - 1:x + 2, :3] = (150, 40, 62); img[y - 1, x, :3] = (196, 84, 96)
        elif s < .7: img[y, x:x + 2, :3] = b * .62; img[y - 1, x, :3] = np.clip(b * 1.25, 0, 255)
        else: img[y, x - 2:x + 3, :3] = b * .8; img[y + 1, x:x + 5, :3] = b * .8
    # the rim of a plate
    lava = ~L_ & ~V_
    side = lateral(~L_); rim = L_ & (lateral(lava) <= 4) & (side <= 4); s = (Y // 7) % 2
    for a in (0, 1): m = rim & (s == a); img[m, :3] = OCH[a * 2]
    m = rim & (lateral(lava) > 3); img[m, :3] = OCH[3]
    edge = L_ & ~ndimage.binary_erosion(L_, iterations=1, border_value=1); img[edge, :3] = INK
    top = L_ & (np.roll(~L_, 2, 0)); img[top, :3] = INK
    # its cliff over the lava
    d, r0 = since(L_); sl = np.abs(np.roll(r0, 4, 1) - np.roll(r0, -4, 1)); deep = 12 + (2 * np.abs(np.sin(X * pi / 16))).astype(int); face = lava & (d >= 1) & (d <= deep)
    f_side = sl > 4; band = np.where(d <= 6, 0, 2) + (X // 4 % 5 == 0)
    for i in range(4): img[face & ~f_side & (band == i), :3] = RED[i]; img[face & f_side & (band == i), :3] = OCH[i]
    img[face & (d == 1), :3] = INK; img[face & (d == deep), :3] = (60, 14, 28); img[face & ~f_side & (X % 16 == 0) & (d > 6), :3] = (60, 10, 30)
    # the void and its walls
    img[V_, :3] = VOID; dd, rb = since(~V_, False); du, _ = since(~V_); sl = np.abs(np.roll(rb, 5, 1) - np.roll(rb, -5, 1)); lat = lateral(~V_); wall = V_ & (dd <= 46 - (4 * np.abs(np.sin(X * pi / 32))).astype(int)) & (du > 7)
    b = (dd - 1) % 15; band = np.where(b >= 8, 0, 2) + (X // 5 % 5 == 0); och = (sl > 5) | (lat <= 13) | ((X // 16) % 5 == 0)
    for i in range(4): img[wall & ~och & (band == i), :3] = RED[i]; img[wall & och & (band == i), :3] = OCH[i]
    img[wall & (b == 0), :3] = (60, 14, 30); img[wall & (X % 16 == 0) & (b < 8), :3] = (64, 12, 32)
    ridge = V_ & ~wall & (lat <= 9) & (du > 3); q = ((Y + lat) // 7) % 2
    for a in (0, 1): img[ridge & (q == a), :3] = OCH[a * 2 + 1]
    img[ridge & (lat >= 8), :3] = INK; img[V_ & ~ndimage.binary_erosion(V_, border_value=1), :3] = INK; crest = wall & ~np.roll(wall, 1, 0); img[crest, :3] = OCH[1]
    foot = L_ & (since(V_)[0] <= 6); img[foot, :3] = (img[foot, :3] * .74).astype(np.uint8)
    img[lava & ~face, 3] = 0; return img

# ------------------------------------------------------------------ lava, stone of the bridges and small life
def lava(i, n=8, N=32):
    a = np.zeros((N, N, 4), np.uint8); a[...] = (226, 28, 34, 255); t = i * 2 * pi / n
    for y in range(N):
        for x in range(N):
            row = y // 8; X = (x + (8 if row % 2 else 0)) % 16 - 7.5; arc = 5.5 - (X / 8) ** 2 * 5 + .7 * sin(t + row * 1.6 + x // 16)
            if abs(y % 8 - arc) < .55: a[y, x, :3] = (242, 62, 44) if (x // 16 + row + i // 4) % 3 else (250, 96, 52)
            elif (x * 7 + y * 13) % 61 == 0: a[y, x, :3] = (204, 18, 32)
    return a
def bridge(N=64):
    a = np.zeros((N, N, 4), np.uint8); a[..., 3] = 255
    for y in range(N):
        for x in range(N):
            j, i = y // 16, (x + (y // 16 % 2) * 8) // 16; c = OCH[1] if (i * 3 + j * 5) % 7 == 0 else (124, 78, 82) if (i + j) % 2 else (112, 68, 74); yy, xx = y % 16, (x + (j % 2) * 8) % 16
            a[y, x, :3] = INK if yy == 15 or xx == 15 else tuple(min(255, int(q * 1.2)) for q in c) if yy == 0 or xx == 0 else tuple(int(q * .8) for q in c) if yy > 12 else c
    return a
def fx():
    F = {}; A4 = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
    P1, P2, OR, YE, DK, MR, ML = map(A4, ('F08A80', 'E0606A', 'FF7A1E', 'FFC24A', '2C1620', '5E1A2E', '8E4650'))
    def seq(name, n, s, piv, fn):
        out = []
        for t in range(n): im = Image.new('RGBA', (s, s)); fn(im, ImageDraw.Draw(im), t); out.append(im)
        F[name] = (out, piv)
    E = lambda d, x, y, a, b, c: d.ellipse((round(x - a), round(y - b), round(x + a), round(y + b)), fill=c)
    def steam(im, d, t):
        q = t / 8; y = 36 - q * 24; k = 4.5 * (1 - q * .35)
        if t < 7: E(d, 20, y, k, k * 1.1, P1); E(d, 20 + 3 * sin(t), y - 5, k * .7, k * .8, P1); E(d, 21, y + 2, k * .5, k * .4, P2); d.point((20, y + 11), fill=P1)
        if t < 2 or t == 7: E(d, 20, 37, 5 - t % 6, 1.6, YE)
    seq('steam', 8, 40, [.5, .1], steam)
    def ember(im, d, t): y = 12 + (0, 0, 1, 1, 1, 0)[t]; E(d, 12, y, 7, 5, (190, 20, 30, 255)); E(d, 12, y, 6, 4, OR); E(d, 12, y, 4, 2.4, YE); d.line((9, y, 15, y), fill=(140, 50, 20, 255), width=2)
    seq('ember', 6, 24, [.5, .5], ember)
    def fall(im, d, t):
        for y in range(8, 58):
            x = 32 + round(1.6 * sin(y * .35 - t * pi / 3)); w = 3 if (y + t * 3) % 9 < 5 else 4; d.line((x - w, y, x + w, y), fill=(210, 40, 24, 255)); d.line((x - w + 1, y, x + w - 1, y), fill=OR)
            if (y - t * 2) % 12 < 6: d.line((x - 1, y, x, y), fill=YE)
        E(d, 32, 58, 12 + t % 3, 4, OR); E(d, 32, 58, 9, 2.4, YE); d.arc((18 - t % 3, 53, 46 + t % 3, 63), 0, 360, fill=(255, 150, 60, 255)); E(d, 32, 8, 5, 2, YE)
    seq('lavafall', 6, 64, [.5, .09], fall)
    def vent(im, d, t):
        for s in (-1, 1):
            for X, h, w in ((22, 18, 8), (31, 11, 6), (13, 24, 8)): x = 46 + s * X; d.polygon([(x - w, 58), (x - s * 5, 58 - h), (x + w, 58)], fill=DK); d.polygon([(x - w + 2, 57), (x - s * 5, 60 - h), (x + 1, 57)], fill=MR); d.line([(x - w + 3, 56), (x - s * 5, 61 - h)], fill=ML)
        d.polygon([(27, 62), (34, 34), (58, 34), (66, 62)], fill=DK); d.polygon([(30, 61), (36, 36), (56, 36), (62, 61)], fill=MR); E(d, 46, 35, 13, 5, DK); E(d, 46, 35, 11, 3.6, OR); E(d, 45 + t % 2, 35, 7, 2, YE)
        for y in range(36, 74): x = 47 + round(3 * sin(y * .22)) - (y - 36) // 9; d.line((x - 2, y, x + 3, y), fill=OR); d.point((x + (y + t) % 3, y), fill=YE)
        E(d, 34, 78, 23, 9, DK); E(d, 34, 78, 21, 7.6, (226, 60, 30, 255)); E(d, 33, 77, 17, 5.6, OR)
        for i in range(5): x = 20 + i * 7; d.arc((x - 4, 74 + (i + t) % 3 * 2, x + 4, 80 + (i + t) % 3 * 2), 200, 340, fill=YE)
        q = (t % 6) / 6; E(d, 46, 26 - q * 16, 4.4 * (1 - q * .4), 4.4 * (1 - q * .4), P1); E(d, 48, 21 - q * 16, 3 * (1 - q * .4), 3 * (1 - q * .4), P1)
    seq('vent', 6, 96, [.48, .34], vent)
    def crater(im, d, t):
        d.polygon([(4, 34), (18, 24), (34, 22), (48, 24), (60, 34), (46, 42), (20, 42)], fill=DK); d.polygon([(8, 34), (20, 26), (34, 24), (46, 26), (56, 34), (44, 38), (22, 38)], fill=ML); d.polygon([(14, 36), (24, 31), (40, 31), (50, 36), (40, 39), (24, 39)], fill=MR)
        d.line([(16, 30), (26, 27), (38, 27), (47, 30)], fill=OCH[0] + (255,), width=2); d.line([(24, 35), (31, 33), (40, 36)], fill=(180, 40, 30, 255) if t else (240, 90, 40, 255))
    seq('crater', 2, 64, [.5, .5], crater)
    def spike(im, d, t):
        f = lambda x: x if t == 0 else 39 - x; g = lambda ps: [(f(x), y) for x, y in ps]
        d.polygon(g([(4, 36), (7, 24), (13, 16), (18, 4), (23, 15), (31, 21), (36, 36)]), fill=DK); d.polygon(g([(6, 35), (9, 25), (14, 18), (18, 8), (19, 35)]), fill=ML); d.polygon(g([(19, 35), (18, 8), (22, 17), (29, 23), (33, 35)]), fill=MR); d.polygon(g([(9, 35), (12, 24), (15, 35)]), fill=(150, 78, 84, 255)); d.line(g([(24, 22), (26, 34)]), fill=DK)
    seq('spike', 2, 40, [.5, .1], spike)
    return F
def write_fx():
    sys.path.insert(0, os.path.join(ROOT, 'Tools', 'CharAnim')); import fix_slicing
    Image.fromarray(np.concatenate([lava(i) for i in range(8)], 1), 'RGBA').save(os.path.join(HELL, 'hell_lava_seamless_anim_32x32.png')); Image.fromarray(bridge(), 'RGBA').save(os.path.join(HELL, 'hell_ground_seamless.png'))
    os.makedirs(FXD, exist_ok=True); tm = open(os.path.join(FXD, '..', 'Fx2', 'arcane_anim_48x48.png.meta'), encoding='utf-8').read(); first = tm.split('guid: ')[1].split('\n')[0]
    for k, (fs, piv) in fx().items():
        s = fs[0].width; im = Image.new('RGBA', (s * len(fs), s)); [im.paste(f, (i * s, 0)) for i, f in enumerate(fs)]; q = os.path.join(FXD, k + '.png'); im.save(q); m = q + '.meta'; old = open(m, encoding='utf-8').read() if os.path.exists(m) else ''
        open(m, 'w', encoding='utf-8', newline='\n').write(tm.replace(first, old.split('guid: ')[1].split('\n')[0] if 'guid: ' in old else uuid.uuid4().hex)); print(k, fix_slicing.fix_sheet(q, s, piv, False))

def preview(img, src, out, box):
    """a piece of the painted world with its lava and life, as the game shows it"""
    import hell_art; F = {**{k: v[0:2] for k, v in hell_art.F.items()}, **fx()}; x0, y0, x1, y1 = box; q = img[y0:y1, x0:x1]; h, w = q.shape[:2]; lv = np.tile(lava(0), (h // 32 + 1, w // 32 + 1, 1))[:h, :w].copy(); bg = Image.fromarray(lv, 'RGBA'); st = Image.fromarray(bridge(), 'RGBA').crop((0, 0, 16, 16)); W, H, T, _ = load(src)
    for y, x in np.argwhere(np.isin(T, ['=', 'S'])): bg.paste(st, (int(x) * 16 - x0, int(y) * 16 - y0))
    bg.alpha_composite(Image.fromarray(np.ascontiguousarray(q), 'RGBA')); L = []
    for l in open(src, encoding='utf-8'):
        q = l.split(); k = None
        if not q: continue
        if q[0] == 'PROP': k = {'spire': 'spike', 'volcano': 'vent'}.get(q[1], q[1]); x, y = q[2:4]
        elif q[0] == 'ORE': k = 'ore_' + q[1]; x, y = q[2:4]
        elif q[0] == 'NPC': k = q[1]; x, y = q[2:4]
        elif q[0] == 'CAGE': k = 'jaula'; x, y = q[2:4]
        elif q[0] == 'SACRIFICE': k = 'sacrificio'; x, y = q[1:3]
        elif q[0] == 'RIFT': k = 'portal'; x, y = q[2:4]
        elif q[0] == 'LEVER': k = 'palanca'; x, y = q[2:4]
        if k in F: L.append((int(y), int(x), k))
    for y, x, k in sorted(L):
        fs, piv = F[k]; px, py = x * 16 + 8 - x0, y * 16 + 15 - y0
        f = fs[0] if k in ('castillo',) or k.startswith('ore_') else fs[(x + y) % len(fs)]
        if -200 < px < w + 200 and -40 < py < h + 260:
            c = Image.new('RGBA', bg.size); c.paste(f, (int(px - f.width * piv[0]), int(py - f.height * (1 - piv[1])))); bg.alpha_composite(c)
    bg.convert('RGB').save(out)
def world(T, R, W, H, cut, band=56, pad=10):
    """painted in bands of rows, and the dungeons (past a wall of void) apart: the whole at once needs too much memory"""
    img = np.zeros((H * CELL, W * CELL, 4), np.uint8)
    for x0, x1 in ((0, cut), (cut, W)):
        for y0 in range(0, H, band):
            a, b, y1 = max(0, y0 - pad), min(H, y0 + band + pad), min(H, y0 + band); ORG[:] = [a * CELL, x0 * CELL]; q = paint(T[a:b, x0:x1], R[a:b, x0:x1], x1 - x0, b - a); img[y0 * CELL:y1 * CELL, x0 * CELL:x1 * CELL] = q[(y0 - a) * CELL:(y1 - a) * CELL]; print('pintado', x0, y0, flush=True)
    return img
def small_map(img, T, W, H):
    a = np.zeros((H * 3, W * 3, 3), np.uint8)
    for y in range(H * 3):
        r = img[(y * 16) // 3 + 2, (np.arange(W * 3) * 16) // 3 + 2]; m = r[:, 3:] > 0; a[y] = np.where(m, r[:, :3], (214, 44, 34))
    up = np.kron(np.isin(T, ['=', 'S']), np.ones((3, 3), bool)); a[up] = (150, 98, 66); return Image.fromarray(a)

def main():
    src = sys.argv[1] if len(sys.argv) > 1 else SRC; out = sys.argv[2] if len(sys.argv) > 2 else GROUND; real = out == GROUND; W, H, T, R = load(src); img = world(T, R, W, H, 304); os.makedirs(out, exist_ok=True)
    cols, rows = -(-W * CELL // CHUNK), -(-H * CELL // CHUNK); tm = open(os.path.join(FXD, '..', 'Fx2', 'arcane_anim_48x48.png.meta'), encoding='utf-8').read(); first = tm.split('guid: ')[1].split('\n')[0]
    for j in range(rows):
        for i in range(cols):
            c = np.zeros((CHUNK, CHUNK, 4), np.uint8); c[..., :3] = VOID; c[..., 3] = 255; q = img[j * CHUNK:(j + 1) * CHUNK, i * CHUNK:(i + 1) * CHUNK]; c[:q.shape[0], :q.shape[1]] = q; Image.fromarray(c, 'RGBA').save(os.path.join(out, f'hell_ground_{i}_{j}.png'))
    small_map(img, T, W, H).save(os.path.join(out, 'map.png'))
    if real:
        import shutil; sys.path.insert(0, os.path.join(ROOT, 'Tools', 'CharAnim')); import fix_slicing
        for n in sorted(os.listdir(out)):
            if not n.endswith('.png') or n == 'map.png': continue
            m = os.path.join(out, n + '.meta'); old = open(m, encoding='utf-8').read().split('guid: ')[1].split('\n')[0] if os.path.exists(m) else uuid.uuid4().hex; open(m, 'w', encoding='utf-8', newline='\n').write(tm.replace(first, old)); fix_slicing.fix_sheet(os.path.join(out, n), CHUNK, [0, 0], False)
        write_fx()
    p = PREVIEW if real else os.path.join(out, 'prev.png'); box = (2100, 400, 3300, 1200) if W > 190 else None; preview(img, src, p.replace('.png', '_detalle.png'), box); print('ok', cols, 'x', rows)
if __name__ == '__main__': main()
