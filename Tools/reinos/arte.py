"""Arte de los reinos (2026-12-26): castillos, puertas, templos, tronos, banderas y casas teñidas con los colores de cada nación.
Todo a 16 px por casilla. Lo usa ciudad.py; salida en Assets/Game/Resources/Reinos/<reino>/*.bytes (PNG)."""
import os, math, random, colorsys
import numpy as np
from PIL import Image
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets')
OUT = os.path.join(ROOT, 'Game', 'Resources', 'Reinos')

def hx(s): return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
def ramp(base, n=6, lo=.38, hi=1.32, cool=(40, 30, 80), warm=(255, 240, 205)):
    """n tonos del oscuro al claro; las sombras tiran a frío y las luces a cálido"""
    b = np.array(hx(base), float); out = []
    for i in range(n):
        k = lo + (hi - lo) * i / (n - 1)
        c = b * k if k <= 1 else b + (np.array(warm) - b) * (k - 1) * 1.35
        if k < 1: c = c * .86 + np.array(cool) * .14 * (1 - k) * 2
        out.append(tuple(int(max(0, min(255, v))) for v in c))
    return out
DARK = (24, 18, 34)

STYLE = {
 'valtherion': dict(stone='8f98ad', roof='2f5fb8', trim='e8bf4a', wood='8a5a36', plaster='e8dcc0', flag='2c56b0', flag2='f0c84c', floor='8b93a6', carpet='27489a', glow='ffd479', emblem='leon', tree='roble'),
 'aurelith':   dict(stone='dcd6cc', roof='58a9b4', trim='e6c46a', wood='b0906a', plaster='f4efe4', flag='e9e4f4', flag2='c79a3e', floor='d6d0c6', carpet='5a7fae', glow='fff0b8', emblem='sol', tree='cerezo'),
 'noxheim':    dict(stone='5b546c', roof='3a2f52', trim='a33a4e', wood='4a3642', plaster='7a7086', flag='45173a', flag2='d8d2e4', floor='565064', carpet='6a1c34', glow='ff8a5c', emblem='luna', tree='seco'),
 'valgrimm':   dict(stone='7f8a98', roof='7a4a30', trim='d9b25a', wood='7d4c2c', plaster='b9a78c', flag='7e2430', flag2='dfe8f0', floor='7a6a5c', carpet='6d2a2a', glow='ffb14e', emblem='lobo', tree='pino'),
 'mirasol':    dict(stone='d9b27c', roof='c9603a', trim='2fa39a', wood='a8683a', plaster='f3e2bc', flag='e58a2a', flag2='fff1c4', floor='d8b888', carpet='b8452e', glow='ffd98a', emblem='girasol', tree='palma'),
 'ytzala':     dict(stone='8f9a7a', roof='5f8f3e', trim='d8a838', wood='7a5a34', plaster='c9bf94', flag='1f7a5c', flag2='f0b93a', floor='8c9276', carpet='1f6e5a', glow='ffc65a', emblem='jaguar', tree='selva'),
}
IDS = list(STYLE)

class C:
    def __init__(s, w, h): s.a = np.zeros((h, w, 4), np.uint8); s.w, s.h = w, h
    def rect(s, x, y, w, h, c):
        x0, y0 = max(0, int(x)), max(0, int(y)); x1, y1 = min(s.w, int(x + w)), min(s.h, int(y + h))
        if x1 > x0 and y1 > y0: s.a[y0:y1, x0:x1] = (*c[:3], 255 if len(c) < 4 else c[3])
    def px(s, x, y, c):
        x, y = int(x), int(y)
        if 0 <= x < s.w and 0 <= y < s.h: s.a[y, x] = (*c[:3], 255 if len(c) < 4 else c[3])
    def clear(s, x, y, w, h): s.a[max(0, int(y)):int(y + h), max(0, int(x)):int(x + w)] = 0
    def put(s, o, x, y):
        im = Image.fromarray(s.a); im.alpha_composite(Image.fromarray(o.a if isinstance(o, C) else np.asarray(o.convert('RGBA'))), (int(x), int(y))) if x >= 0 and y >= 0 else None; s.a = np.array(im)
    def outline(s, c=DARK):
        m = s.a[..., 3] > 0; p = np.pad(m, 1); n = p[:-2, 1:-1] | p[2:, 1:-1] | p[1:-1, :-2] | p[1:-1, 2:]; e = n & ~m; s.a[e] = (*c, 255); return s
    def img(s): return Image.fromarray(s.a)
    def flip(s): s.a = s.a[:, ::-1].copy(); return s

def bricks(c, x, y, w, h, R, rng, bh=6, bw=12, shade=True, moss=None):
    """sillares con luz a la izquierda y sombra a la derecha"""
    for j in range(0, h, bh):
        off = (j // bh % 2) * bw // 2
        for i in range(-off, w, bw):
            k = 3 + (rng.random() < .22) - (rng.random() < .3); col = R[k]
            x0 = max(0, i); x1 = min(w, i + bw)
            if x1 <= x0: continue
            hh = min(bh, h - j); c.rect(x + x0, y + j, x1 - x0, hh, col)
            c.rect(x + x0, y + j, x1 - x0, 1, R[min(5, k + 1)]); c.rect(x + x0, y + j + hh - 1, x1 - x0, 1, R[max(0, k - 2)]); c.rect(x + x1 - 1, y + j, 1, hh, R[max(0, k - 2)])
            if moss and rng.random() < .16: c.rect(x + x0 + 1, y + j, max(1, (x1 - x0) // 2), 2, moss)
    if shade and w > 10:
        a = c.a[y:y + h, x:x + w, :3].astype(float); g = np.linspace(1.07, .74, w)[None, :, None]; c.a[y:y + h, x:x + w, :3] = np.clip(a * g, 0, 255)
def planks(c, x, y, w, h, R, rng, vertical=True, s=5):
    for i in range(0, w if vertical else h, s):
        k = 2 + rng.randrange(3)
        if vertical: ww = min(s, w - i); c.rect(x + i, y, ww, h, R[k]); c.rect(x + i + ww - 1, y, 1, h, R[0]); c.rect(x + i, y, 1, h, R[min(5, k + 1)])
        else: hh = min(s, h - i); c.rect(x, y + i, w, hh, R[k]); c.rect(x, y + i + hh - 1, w, 1, R[0]); c.rect(x, y + i, w, 1, R[min(5, k + 1)])
def crenel(c, x, y, w, R, mw=7, gap=5, mh=7):
    n = max(1, (w + gap) // (mw + gap)); tot = n * mw + (n - 1) * gap; o = (w - tot) // 2; c.rect(x, y + mh, w, 3, R[4]); c.rect(x, y + mh + 2, w, 1, R[1])
    for i in range(n):
        xx = x + o + i * (mw + gap); c.rect(xx, y, mw, mh, R[3]); c.rect(xx, y, mw, 1, R[5]); c.rect(xx + mw - 1, y, 1, mh, R[1]); c.rect(xx, y, 1, mh, R[4])
def cone(c, cx, y, w, h, R, trim, rng, snow=None, power=1.0):
    """chapitel; power<1 curvo (gótico), >1 bulboso"""
    for j in range(h):
        t = (j + 1) / h; hw = max(.5, w / 2 * t ** power); x0 = int(round(cx - hw)); x1 = int(round(cx + hw))
        for x in range(x0, x1):
            u = (x - x0) / max(1, x1 - x0); k = 4 if u < .28 else 3 if u < .55 else 2 if u < .8 else 1
            if j % 5 == 4: k = max(0, k - 1)
            elif (x + j // 5 * 3) % 6 == 0 and j % 5 > 1: k = max(0, k - 1)
            c.px(x, y + j, snow[4 if u < .5 else 3] if snow and (t < .5 or j % 9 < 2 and u < .6) else R[k])
    c.rect(cx - w / 2 - 1, y + h - 2, w + 2, 2, trim[2]); c.rect(cx - w / 2 - 1, y + h - 3, w + 2, 1, trim[4]); c.rect(cx, y - 7, 1, 8, trim[3]); c.rect(cx - 1, y - 4, 3, 2, trim[4])
def dome(c, cx, y, w, h, R, trim):
    for j in range(h):
        t = (j + .5) / h; hw = w / 2 * math.sin(math.pi * (.12 + .5 * t) ) ** .75 * (1.06 if t > .55 else 1)
        if t < .16: hw = w / 2 * t * 1.6
        x0 = int(cx - hw); x1 = int(cx + hw + 1)
        for x in range(x0, x1):
            u = (x - x0) / max(1, x1 - x0); c.px(x, y + j, R[5 if .16 < u < .27 else 4 if u < .4 else 3 if u < .62 else 2 if u < .84 else 1])
    c.rect(cx - w / 2 - 1, y + h - 2, w + 2, 3, trim[3]); c.rect(cx - w / 2 - 1, y + h, w + 2, 1, trim[1]); c.rect(cx, y - 6, 1, 8, trim[4]); c.rect(cx - 1, y - 3, 3, 2, trim[4])
def gable(c, x, y, w, h, R, rng, snow=None, over=4):
    """tejado a dos aguas visto de frente (faldón)"""
    for j in range(h):
        t = j / max(1, h - 1); ins = int((1 - t) * h * .55); x0 = x - over + ins; x1 = x + w + over - ins
        for xx in range(x0, x1):
            row = j // 4; edge = j % 4 == 3; k = 3 + ((xx * 7 + row * 13) % 11 == 0) - ((xx + row * 3) % 7 == 0) - edge * 2
            if xx > x0 + (x1 - x0) * .75: k -= 1
            c.px(xx, y + j, snow[4 - (j > h * .35)] if snow and (j < h * .45 or (xx * 5 + 3) % 9 > j - h * .45) else R[max(0, min(5, k))])
    c.rect(x - over, y + h - 1, w + 2 * over, 2, R[0]); c.rect(x - over + int(h * .55), y, w + 2 * over - 2 * int(h * .55), 2, R[5])
def win(c, x, y, w, h, st, lit=True, arch=True, frame=None):
    g = hx(st['glow']); fr = frame or ramp(st['stone']); 
    c.rect(x - 1, y - 1, w + 2, h + 2, fr[1]); c.rect(x - 2, y + h + 1, w + 4, 2, fr[5])
    for j in range(h):
        ins = 0
        if arch and j < w // 2: ins = int(w / 2 - math.sqrt(max(0, (w / 2) ** 2 - (w / 2 - j - .5) ** 2)))
        t = j / h; col = tuple(int(v * (1.0 - .35 * t)) for v in g) if lit else (52, 74, 110)
        c.rect(x + ins, y + j, w - 2 * ins, 1, col)
    c.rect(x + w // 2, y, 1, h, fr[0]); 
    if h > 8: c.rect(x, y + h // 2, w, 1, fr[0])
def door(c, cx, base, w, h, wood, trim, stone, open_=0.0):
    x = cx - w // 2; y = base - h; r = w / 2
    for j in range(-3, h):
        jj = j + 3; rr = r + 3; ins = int(rr - math.sqrt(max(0, rr * rr - (rr - jj - .5) ** 2))) if jj < rr else 0
        c.rect(x - 3 + ins, y + j, w + 6 - 2 * ins, 1, stone[5 if jj % 6 else 2])
    for j in range(h):
        ins = int(r - math.sqrt(max(0, r * r - (r - j - .5) ** 2))) if j < r else 0
        c.rect(x + ins, y + j, w - 2 * ins, 1, (18, 13, 24)); half = int((w / 2) * (1 - open_))
        for i in range(ins, max(ins, half)):
            for xx in (x + i, x + w - 1 - i): c.px(xx, y + j, wood[0] if i % 5 == 4 else wood[1] if j in (h // 3, h // 3 + 1, h - 8, h - 7) else wood[3 if i % 5 else 4])
    if open_ < .5: c.rect(cx - 4, base - h // 2, 2, 3, trim[4]); c.rect(cx + 3, base - h // 2, 2, 3, trim[4])
def emblem(c, cx, cy, kind, col, s=1):
    P = {'leon': [".#.#.", "#####", "#.#.#", "#####", ".###."], 'sol': ["#.#.#", ".###.", "#####", ".###.", "#.#.#"], 'luna': [".###.", "##...", "##...", "##...", ".###."],
         'lobo': ["#...#", "##.##", "#####", ".###.", "..#.."], 'girasol': [".#.#.", "##.##", ".#.#.", "##.##", ".#.#."], 'jaguar': ["##.##", "#####", "#.#.#", "#####", ".#.#."]}[kind]
    for j, r in enumerate(P):
        for i, ch in enumerate(r):
            if ch == '#': c.rect(cx - 2 * s + i * s - (s > 1) * (s // 2), cy - 2 * s + j * s, s, s, col)
def banner(c, x, y, w, h, st):
    F = ramp(st['flag']); T = hx(st['flag2']); c.rect(x - 1, y - 1, w + 2, 2, ramp(st['trim'])[4])
    for j in range(h):
        cut = max(0, j - (h - w // 2)); 
        for i in range(w):
            if abs(i - (w - 1) / 2) < cut - .5: continue
            c.px(x + i, y + 1 + j, T if i in (0, w - 1) else F[3 if (i + j // 9) % 5 else 2])
    emblem(c, x + w // 2, y + h // 2 - 1, st['emblem'], T, 1 if w < 13 else 2)
def pole(c, x, y, h, st): c.rect(x, y, 2, h, ramp(st['wood'])[2]); c.rect(x, y - 2, 2, 2, ramp(st['trim'])[4])

def tower(c, cx, base, w, h, st, rng, top='cone', rh=34, snow=None, bann=True, power=1.0):
    S = ramp(st['stone']); T = ramp(st['trim']); Rf = ramp(st['roof']); x = cx - w // 2; y = base - h; bricks(c, x, y, w, h, S, rng, moss=(86, 128, 66) if st['emblem'] == 'jaguar' else None)
    c.rect(x - 2, base - 5, w + 4, 5, S[2]); c.rect(x - 2, base - 5, w + 4, 1, S[4]); c.rect(x - 2, y, w + 4, 6, S[4]); c.rect(x - 2, y + 5, w + 4, 1, S[1])
    if top == 'cone': cone(c, cx, y - rh + 2, w + 6, rh, Rf, T, rng, snow, power)
    elif top == 'dome': dome(c, cx, y - rh + 2, w + 2, rh, Rf, T)
    else: crenel(c, x - 2, y - 8, w + 4, S)
    ww = max(4, w // 5); win(c, cx - ww // 2, y + 12, ww, ww * 2 + 2, st)
    if h > 80: win(c, cx - ww // 2, y + h // 2 + 8, ww, ww * 2 + 1, st)
    if bann and w >= 20 and h > 60: banner(c, cx - 5, y + 26, 10, 24, st)

def castle(rid):
    """fachada monumental del castillo: ~30 casillas de ancho"""
    st = STYLE[rid]; rng = random.Random(rid + 'c'); S = ramp(st['stone']); T = ramp(st['trim']); Rf = ramp(st['roof']); W = ramp(st['wood']); w, h = 480, 300; c = C(w, h); b = h - 2; m = w // 2
    SN = ramp('dfe9f4', lo=.7, hi=1.1)
    if rid == 'valtherion':
        for s in (-1, 1):
            tower(c, m + s * 150, b - 16, 34, 176, st, rng, rh=48)
        bricks(c, m - 100, b - 190, 200, 170, S, rng); crenel(c, m - 102, b - 198, 204, S)
        tower(c, m, b - 150, 56, 84, st, rng, rh=56)
        for s in (-1, 1): tower(c, m + s * 84, b - 30, 38, 190, st, rng, rh=52)
        bricks(c, m - 206, b - 112, 412, 112, S, rng); crenel(c, m - 208, b - 120, 416, S)
        for i in range(6):
            for s in (-1, 1): win(c, m + s * (66 + i * 22) - 4, b - 82, 8, 18, st) if i % 3 != 1 else banner(c, m + s * (66 + i * 22) - 7, b - 100, 14, 52, st)
        for s in (-1, 1): tower(c, m + s * 212, b, 44, 150, st, rng, rh=54)
        bricks(c, m - 48, b - 136, 96, 136, S, rng); crenel(c, m - 50, b - 144, 100, S); banner(c, m - 36, b - 118, 14, 60, st); banner(c, m + 22, b - 118, 14, 60, st); win(c, m - 9, b - 126, 18, 30, st)
    elif rid == 'aurelith':
        for i, (dx, hh, ww) in enumerate(((-128, 200, 24), (128, 200, 24), (-64, 226, 26), (64, 226, 26))): tower(c, m + dx, b - 20, ww, hh, st, rng, rh=46, power=.8, bann=False)
        bricks(c, m - 52, b - 196, 104, 160, S, rng, 8, 18); dome(c, m, b - 252, 96, 60, Rf, T)
        for i in range(4): win(c, m - 40 + i * 23, b - 186, 11, 34, st)
        bricks(c, m - 196, b - 122, 392, 122, S, rng, 8, 18); c.rect(m - 200, b - 126, 400, 5, T[4]); c.rect(m - 200, b - 122, 400, 2, T[1])
        for i in range(7):
            for s in (-1, 1):
                x = m + s * (58 + i * 22); c.rect(x - 11, b - 112, 3, 112, S[5]); c.rect(x - 8, b - 112, 1, 112, S[2]); win(c, x - 4, b - 104, 9, 44, st); win(c, x - 4, b - 44, 9, 26, st)
        for s in (-1, 1): tower(c, m + s * 212, b, 40, 168, st, rng, top='dome', rh=40)
        bricks(c, m - 46, b - 140, 92, 140, S, rng, 8, 18)
        for j in range(26): c.rect(m - 50 + j * 2, b - 141 - j, 100 - 4 * j, 1, S[5 if j % 5 else 3])
        emblem(c, m, b - 150, 'sol', T[4], 2); win(c, m - 24, b - 120, 10, 40, st); win(c, m + 14, b - 120, 10, 40, st); win(c, m - 8, b - 128, 16, 44, st)
    elif rid == 'noxheim':
        for dx, hh, ww in ((-104, 196, 24), (104, 196, 24), (-52, 222, 26), (52, 222, 26)): tower(c, m + dx, b - 10, ww, hh - 20, st, rng, rh=66, power=1.5, bann=False)
        bricks(c, m - 40, b - 210, 80, 200, S, rng); cone(c, m, b - 288, 84, 80, Rf, T, rng, power=1.7)
        bricks(c, m - 196, b - 116, 392, 116, S, rng)
        for i in range(17): x = m - 192 + i * 24; cone(c, x, b - 144, 14, 28, Rf, T, rng, power=1.4)
        for i in range(7):
            for s in (-1, 1): win(c, m + s * (60 + i * 21) - 3, b - 96, 7, 46, st) if i % 3 != 2 else banner(c, m + s * (60 + i * 21) - 6, b - 100, 12, 64, st)
        for s in (-1, 1): tower(c, m + s * 210, b, 40, 160, st, rng, rh=84, power=1.6)
        bricks(c, m - 44, b - 150, 88, 150, S, rng); cone(c, m, b - 190, 96, 44, Rf, T, rng, power=1.1)
        for a in range(0, 360, 8):      # rosetón
            for r in range(17): c.px(m + math.cos(math.radians(a)) * r, b - 112 + math.sin(math.radians(a)) * r, [(200, 48, 70), (255, 150, 90), (120, 40, 110)][(r // 4 + a // 40) % 3] if r < 15 and a % 40 else S[0])
    elif rid == 'valgrimm':
        for s in (-1, 1): tower(c, m + s * 172, b - 10, 50, 170, st, rng, rh=50, snow=SN)
        bricks(c, m - 150, b - 96, 300, 96, S, rng, 9, 17); planks(c, m - 150, b - 132, 300, 40, W, rng)
        gable(c, m - 160, b - 214, 320, 84, Rf, rng, SN, 8)
        for s in (-1, 1):   # cabezas de dragón
            for k in range(34): c.rect(m + s * (116 + k // 2) - 2, b - 214 - k + (k > 24) * (k - 24) * 2, 6, 4, W[4 if k % 4 else 2])
            c.rect(m + s * 133 - (8 if s < 0 else 0), b - 242, 12, 5, T[3])
        planks(c, m - 60, b - 176, 120, 100, W, rng)
        for j in range(62):
            hw = int(8 + j * 1.18); c.rect(m - hw, b - 236 + j, 2 * hw, 1, W[3 if j % 6 else 1]); 
            for q in range(6): c.px(m - hw + q, b - 236 + j, SN[4]); c.px(m + hw - 1 - q, b - 236 + j, SN[3])
        for s in (-1, 1):
            for i in range(4): win(c, m + s * (78 + i * 20) - 5, b - 74, 10, 18, st, arch=False)
            banner(c, m + s * 46 - 7, b - 160, 14, 62, st)
            tower(c, m + s * 214, b, 46, 110, st, rng, top='flat')
        emblem(c, m, b - 196, 'lobo', T[4], 4); win(c, m - 10, b - 160, 20, 26, st)
    elif rid == 'mirasol':
        bricks(c, m - 110, b - 184, 220, 90, S, rng, 7, 16); dome(c, m, b - 268, 118, 90, ramp(st['trim']), ramp('e8b84a'))
        for s in (-1, 1): tower(c, m + s * 104, b - 60, 36, 150, st, rng, top='dome', rh=42)
        for i in range(8): win(c, m - 78 + i * 21, b - 168, 10, 26, st)
        bricks(c, m - 200, b - 112, 400, 112, S, rng, 7, 16); c.rect(m - 204, b - 118, 408, 7, ramp(st['roof'])[3]); c.rect(m - 204, b - 118, 408, 2, ramp(st['roof'])[5]); c.rect(m - 204, b - 112, 408, 1, S[0])
        for i in range(8):
            for s in (-1, 1):
                x = m + s * (56 + i * 20)
                for j in range(56): hw = 7 if j > 8 else int(math.sqrt(max(0, 49 - (8 - j) ** 2 * .77))); c.rect(x - hw, b - 58 + j, 2 * hw, 1, S[0] if j % 9 else S[1])
                c.rect(x - 10, b - 58, 3, 58, S[5]); win(c, x - 4, b - 98, 8, 18, st)
        A = [hx('c8402e'), hx('f4e4bc'), hx('2f9a94')]
        for i in range(-9, 9):       # toldos
            if abs(i + .5) > 2.6: c.rect(m + i * 20, b - 70, 20, 9, A[i % 3]); c.rect(m + i * 20, b - 61, 20, 2, tuple(int(v * .7) for v in A[i % 3]))
        for s in (-1, 1): tower(c, m + s * 214, b, 40, 172, st, rng, top='dome', rh=50)
        bricks(c, m - 44, b - 130, 88, 130, S, rng, 7, 16); crenel(c, m - 46, b - 138, 92, S); banner(c, m - 34, b - 112, 12, 52, st); banner(c, m + 22, b - 112, 12, 52, st); emblem(c, m, b - 104, 'girasol', T[3], 4)
    else:   # ytzala: pirámide escalonada
        G = [(52, 104, 50), (74, 136, 58), (108, 168, 70)]
        for i in range(6):
            hw = 226 - i * 32; y = b - 38 * (i + 1); bricks(c, m - hw, y, 2 * hw, 38, S, rng, 9, 20, moss=G[1]); c.rect(m - hw - 3, y - 2, 2 * hw + 6, 6, S[5]); c.rect(m - hw - 3, y + 3, 2 * hw + 6, 2, S[1])
            for k in range(hw // 9):   # hiedra
                x = rng.randrange(m - hw, m + hw)
                if abs(x - m) < 52: continue
                for q in range(rng.randrange(4, 26)): c.px(x + (q // 3 % 2), y + 2 + q, G[rng.randrange(3)]); c.px(x + 1 + (q // 4 % 2), y + 2 + q, G[rng.randrange(2)])
            for s in (-1, 1):
                if i < 5: win(c, m + s * (hw - 26) - 5, y + 12, 10, 14, st, arch=False); c.rect(m + s * (hw - 48) - 6, y + 10, 12, 16, T[2]); c.rect(m + s * (hw - 48) - 4, y + 13, 3, 3, DARK); c.rect(m + s * (hw - 48) + 1, y + 13, 3, 3, DARK); c.rect(m + s * (hw - 48) - 4, y + 20, 8, 2, DARK)
        for j in range(228): c.rect(m - 40, b - j, 80, 1, S[5 if j % 5 == 0 else 3 if j % 5 < 3 else 1]); c.rect(m - 48, b - j, 8, 1, T[3 if j % 12 < 9 else 1]); c.rect(m + 40, b - j, 8, 1, T[2 if j % 12 < 9 else 0])
        bricks(c, m - 50, b - 268, 100, 42, S, rng, 9, 20); c.rect(m - 58, b - 280, 116, 13, T[3]); c.rect(m - 58, b - 280, 116, 2, T[5]); emblem(c, m, b - 274, 'jaguar', DARK, 2)
        for i in range(3): c.rect(m - 34 + i * 26, b - 256, 15, 30, (20, 16, 24))
        bricks(c, m - 46, b - 84, 92, 84, S, rng, 9, 20, moss=G[1]); c.rect(m - 52, b - 92, 104, 10, T[3]); c.rect(m - 52, b - 92, 104, 2, T[5]); banner(c, m - 38, b - 78, 12, 48, st); banner(c, m + 26, b - 78, 12, 48, st)
    door(c, m, b, 40, 58, W, T, S); c.rect(m - 34, b - 3, 68, 3, S[4]); return c.outline()

def castle_door(rid):
    st = STYLE[rid]; out = []
    for i in range(6): c = C(48, 64); door(c, 24, 62, 40, 58, ramp(st['wood']), ramp(st['trim']), ramp(st['stone']), i / 5 * .86); out.append(c)
    return out

def gate(rid, big=True):
    """puerta de la muralla: se pasa por debajo (hueco de 5 casillas)"""
    st = STYLE[rid]; rng = random.Random(rid + 'g'); S = ramp(st['stone']); w, h = (208, 170) if big else (176, 130); c = C(w, h); b = h - 1; m = w // 2; hole = 80; top = {'valtherion': 'cone', 'aurelith': 'dome', 'noxheim': 'cone', 'valgrimm': 'cone', 'mirasol': 'dome', 'ytzala': 'flat'}[rid]
    tw = (w - hole) // 2 - 6; hh = b - 46 if big else b - 36
    y = b - hh + 26; bricks(c, m - hole // 2 - 6, y, hole + 12, 42, S, rng, moss=(86, 128, 66) if rid == 'ytzala' else None); crenel(c, m - hole // 2 - 6, y - 8, hole + 12, S)
    for i in range(8): c.rect(m - hole // 2, y + 42 + i, max(0, 10 - i * 2), 1, S[2]); c.rect(m + hole // 2 - max(0, 10 - i * 2), y + 42 + i, max(0, 10 - i * 2), 1, S[1])
    for i in range(9): c.rect(m - 36 + i * 9, y + 42, 2, 9, (70, 66, 78)); c.rect(m - 36 + i * 9, y + 51, 2, 2, (120, 116, 130))
    for s in (-1, 1): tower(c, m + s * (hole // 2 + tw // 2 + 1), b, tw, hh - (30 if top != 'flat' else 0), st, rng, top=top, rh=44 if top == 'cone' else 32, snow=ramp('dfe9f4', lo=.7, hi=1.1) if rid == 'valgrimm' else None, power=1.5 if rid == 'noxheim' else 1)
    banner(c, m - 9, y + 4, 18, 34, st); return c.outline()

def hall(rid, kind):
    """edificios grandes: catedral, academia, cuartel, prision, almacen"""
    st = dict(STYLE[rid]); rng = random.Random(rid + kind); S = ramp(st['stone']); T = ramp(st['trim']); Rf = ramp(st['roof']); W = ramp(st['wood']); SN = ramp('dfe9f4', lo=.7, hi=1.1) if rid == 'valgrimm' else None; pw = 1.5 if rid == 'noxheim' else .9 if rid == 'aurelith' else 1
    moss = (86, 128, 66) if rid == 'ytzala' else None
    if kind == 'catedral':
        c = C(232, 236); b = 234; m = 116; 
        if rid == 'mirasol': dome(c, m, 40, 84, 64, T, ramp('e8b84a'))
        elif rid == 'ytzala': bricks(c, m - 34, b - 176, 68, 60, S, rng, moss=moss); c.rect(m - 42, b - 184, 84, 9, T[3])
        bricks(c, m - 92, b - 92, 184, 92, S, rng, moss=moss)
        if rid == 'ytzala': c.rect(m - 98, b - 98, 196, 8, T[3])
        else: gable(c, m - 92, b - 138, 184, 48, Rf, rng, SN)
        for s in (-1, 1):
            tower(c, m + s * 66, b, 34, 140, st, rng, 'dome' if rid in ('mirasol',) else 'flat' if rid == 'ytzala' else 'cone', 58 if rid != 'mirasol' else 36, SN, True, pw)
        bricks(c, m - 46, b - 128, 92, 128, S, rng, moss=moss)
        for j in range(34): c.rect(m - 48 + int(j * 1.4), b - 128 - j, 96 - 2 * int(j * 1.4), 1, S[4 if j % 5 else 2])
        cols = [(230, 80, 80), (80, 140, 230), (250, 210, 100), (110, 200, 130)]
        for a in range(0, 360, 4):
            for r in range(22): c.px(m + math.cos(math.radians(a)) * r, b - 94 + math.sin(math.radians(a)) * r, T[4] if r > 19 else S[0] if a % 45 == 0 or r == 10 else cols[(a // 45 + (r > 10)) % 4])
        door(c, m, b, 26, 44, W, T, S)
        return c.outline()
    if kind == 'academia':
        c = C(224, 176); b = 174; m = 112
        if rid in ('aurelith', 'mirasol', 'valtherion'): dome(c, m, 22, 70, 54, Rf if rid != 'mirasol' else T, T)
        else: tower(c, m, b - 80, 34, 40, st, rng, 'flat' if rid == 'ytzala' else 'cone', 44, SN, False, pw)
        bricks(c, m - 100, b - 78, 200, 78, S, rng, 8, 16, moss=moss); gable(c, m - 100, b - 104, 200, 28, Rf, rng, SN)
        for i in range(5):
            for s in (-1, 1):
                x = m + s * (34 + i * 15); c.rect(x - 2, b - 72, 5, 70, S[5]); c.rect(x + 2, b - 72, 1, 70, S[1])
                if i < 4: win(c, x + s * 7 - 2, b - 56, 6, 32, st)
        for j in range(24): c.rect(m - 34 + j, b - 80 - j, 68 - 2 * j, 1, S[5 if j % 6 else 2])
        c.rect(m - 34, b - 80, 68, 80, S[4]); 
        for i in range(4): c.rect(m - 32 + i * 19 + (i > 1) * 1, b - 78, 6, 78, S[5]); c.rect(m - 27 + i * 19 + (i > 1) * 1, b - 78, 1, 78, S[1])
        door(c, m, b, 20, 40, W, T, S); return c.outline()
    if kind == 'cuartel':
        c = C(200, 134); b = 132; m = 100; bricks(c, m - 84, b - 70, 168, 70, S, rng, moss=moss)
        if rid == 'valgrimm': gable(c, m - 84, b - 106, 168, 38, Rf, rng, SN)
        else: crenel(c, m - 86, b - 78, 172, S)
        for s in (-1, 1): tower(c, m + s * 82, b, 30, 92, st, rng, 'flat', 0, None, True); win(c, m + s * 30 - 4, b - 50, 8, 14, st, arch=False); banner(c, m + s * 52 - 6, b - 60, 12, 36, st)
        c.rect(m - 14, b - 66, 28, 14, T[1]); emblem(c, m, b - 59, st['emblem'], T[5], 2); door(c, m, b, 24, 36, W, T, S); return c.outline()
    if kind == 'prision':
        c = C(140, 134); b = 132; m = 70; D = ramp('6a6678') if rid != 'ytzala' else S; bricks(c, m - 56, b - 84, 112, 84, D, rng, moss=moss); crenel(c, m - 58, b - 92, 116, D)
        for i in range(4):
            x = m - 48 + i * 27; c.rect(x, b - 66, 13, 13, DARK); [c.rect(x + 2 + q * 4, b - 66, 1, 13, (130, 126, 140)) for q in range(3)]
        door(c, m, b, 20, 34, ramp('55505e'), ramp('8a8694'), D); return c.outline()
    c = C(168, 124); b = 122; m = 84; planks(c, m - 72, b - 62, 144, 62, W, rng); gable(c, m - 72, b - 100, 144, 40, Rf, rng, SN)     # almacen / cuadra
    for s in (-1, 1): win(c, m + s * 46 - 6, b - 44, 12, 12, st, arch=False)
    c.rect(m - 18, b - 44, 36, 44, W[1]); door(c, m, b, 28, 38, W, T, ramp(st['wood'])); return c.outline()

# ------------------------------------------------------------ casas teñidas
def grp(r, g, b):
    h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255); h *= 360
    if v < .2: return None
    if 195 <= h <= 250: return 'blue' if s > .42 and v > .3 else 'stone'
    if (h >= 338 or h < 13) and s > .45: return 'red'
    if 13 <= h < 34 and s > .3: return 'thatch' if v > .82 else 'wood'
    if 28 <= h < 56 and s <= .36 and v > .6: return 'cream'
    if s < .16: return 'stone'
    return None
def tint(path, m):
    """m: grupo -> color base"""
    im = np.array(Image.open(path).convert('RGBA')); R = {k: ramp(v, 8, .3, 1.34) for k, v in m.items()}
    for y in range(im.shape[0]):
        for x in range(im.shape[1]):
            r, g, b, a = (int(v) for v in im[y, x])
            if a < 8: continue
            k = grp(r, g, b)
            if k in R: l = (r * .3 + g * .59 + b * .11) / 255; l = {'cream': (l - .55) * 1.8 + .3, 'thatch': l * 1.05, 'blue': l * 1.7, 'red': l * 1.7, 'wood': l * 1.55, 'stone': l * 1.25}[k]; im[y, x, :3] = R[k][int(max(0, min(7, l * 7.2)))]
    o = C(im.shape[1], im.shape[0]); o.a = im; return o
SRC = os.path.join(ROOT, 'Game', 'Resources', 'South', 'Structures'); SRA = os.path.join(ROOT, 'Game', 'Resources', 'South', 'Art')
def src(n):
    for d in (SRC, SRA, os.path.join(ROOT, 'Art', 'World', 'Structures')):
        if os.path.exists(os.path.join(d, n + '.png')): return os.path.join(d, n + '.png')
    raise FileNotFoundError(n)
HOUSES = {  # tipo -> sprite de base por reino
 'valtherion': dict(casa1='house_tall_blue', casa2='townhouse', casa3='house_blue', mansion='manor', posada='house_inn', taberna='house_tall_red', herreria='house_smithy', tienda='guild', sanatorio='chapel', boticaria='house_library'),
 'aurelith':   dict(casa1='townhouse', casa2='house_library', casa3='townhouse_b', mansion='manor', posada='house_inn', taberna='house_tall_red', herreria='house_smithy', tienda='guild', sanatorio='chapel', boticaria='house_library'),
 'noxheim':    dict(casa1='house_tall_slate', casa2='townhouse', casa3='house_blue', mansion='manor', posada='house_inn', taberna='house_tall_red', herreria='house_smithy', tienda='guild', sanatorio='chapel', boticaria='house_library'),
 'valgrimm':   dict(casa1='house_red', casa2='house_tall_blue', casa3='house_thatch', mansion='house_tall_slate', posada='house_inn', taberna='house_tall_thatch', herreria='house_smithy', tienda='house_tall_red', sanatorio='chapel', boticaria='house_blue'),
 'mirasol':    dict(casa1='adobe', casa2='adobe_b', casa3='farmhouse', mansion='manor', posada='adobe_b', taberna='farmhouse_b', herreria='house_smithy', tienda='guild', sanatorio='chapel', boticaria='adobe'),
 'ytzala':     dict(casa1='house_thatch', casa2='house_tall_thatch', casa3='farmhouse_b', mansion='manor', posada='house_inn', taberna='house_tall_thatch', herreria='house_smithy', tienda='guild', sanatorio='chapel', boticaria='house_thatch'),
}
def houses(rid):
    st = STYLE[rid]; out = {}
    for k, n in HOUSES[rid].items():
        roof = st['roof']; 
        if k == 'taberna': roof = {'valtherion': '9a3b3b', 'aurelith': 'b58a9c', 'noxheim': '5c2438', 'valgrimm': '5d3a2a', 'mirasol': '2f8f88', 'ytzala': '9a7a34'}[rid]
        if k == 'casa3': roof = {'valtherion': '6b7488', 'aurelith': '8f86b8', 'noxheim': '4b4a66', 'valgrimm': '8a6a48', 'mirasol': 'd98a4a', 'ytzala': '7d9a48'}[rid]
        m = dict(blue=roof, red=roof, thatch=roof, wood=st['wood'], cream=st['plaster'], stone=st['stone'])
        if n in ('manor', 'house_tall_slate', 'house_smithy', 'chapel'): m['stone'] = st['stone']
        if n.startswith('adobe'): m = dict(thatch=st['plaster'], wood='b9824e', stone=st['stone'], cream=st['plaster'], red=roof)
        c = tint(src(n), m)
        if rid == 'valgrimm':        # nieve en lo alto de cada tejado
            a = c.a; SN = ramp('e2ecf6', lo=.75, hi=1.08)
            for x in range(c.w):
                ys = np.nonzero(a[:, x, 3] > 60)[0]
                if len(ys) and ys[0] < c.h * .5:
                    d = 5 + (x * 7 % 5); a[ys[0] + 1:ys[0] + 1 + d, x, :3] = SN[4]; a[ys[0] + d, x, :3] = SN[2]
        out[k] = c
    return out

# ------------------------------------------------------------ cosas sueltas
def flag(rid, n=6):
    st = STYLE[rid]; F = ramp(st['flag']); T = hx(st['flag2']); out = []
    for f in range(n):
        c = C(36, 58); pole(c, 3, 4, 53, st)
        for i in range(26):
            o = math.sin(i * .38 - f / n * math.tau) * (i / 26) * 3.2; sh = math.cos(i * .38 - f / n * math.tau)
            for j in range(17): c.px(6 + i, 6 + j + round(o), T if j in (0, 16) else F[3 + (sh > .35) - (sh < -.4)])
        for j, r in enumerate({'leon': [".#.#.", "#####", "#.#.#", "#####", ".###."], 'sol': ["#.#.#", ".###.", "#####", ".###.", "#.#.#"], 'luna': [".###.", "##...", "##...", "##...", ".###."], 'lobo': ["#...#", "##.##", "#####", ".###.", "..#.."], 'girasol': [".#.#.", "##.##", ".#.#.", "##.##", ".#.#."], 'jaguar': ["##.##", "#####", "#.#.#", "#####", ".#.#."]}[st['emblem']]):
            for i, ch in enumerate(r):
                if ch == '#':
                    x = 13 + i * 2; o = round(math.sin((x - 6) * .38 - f / n * math.tau) * ((x - 6) / 26) * 3.2); c.rect(x, 9 + j * 2 + o, 2, 2, T)
        out.append(c.outline())
    return out
def hang(rid):
    c = C(26, 58); banner(c, 4, 4, 18, 48, STYLE[rid]); return c.outline()
def shield(rid):
    st = STYLE[rid]; c = C(24, 28); F = ramp(st['flag']); T = ramp(st['trim'])
    for j in range(24):
        hw = 10 if j < 13 else int(10 * math.sqrt(max(0, 1 - ((j - 12) / 12) ** 2)))
        c.rect(12 - hw, 2 + j, 2 * hw, 1, T[4]); c.rect(12 - hw + 2, 2 + j, max(0, 2 * hw - 4), 1, F[3] if 1 < j < 21 else T[3])
    emblem(c, 12, 12, st['emblem'], hx(st['flag2']), 2); return c.outline()
def throne(rid):
    st = STYLE[rid]; c = C(56, 72); T = ramp(st['trim']); S = ramp(st['stone']); W = ramp(st['wood']); F = ramp(st['carpet']); m = 28; b = 70
    if rid == 'valtherion':
        c.rect(m - 15, 16, 30, 54, T[3]); c.rect(m - 12, 20, 24, 34, F[3]); [c.rect(m - 9 + i * 7, 26 + j * 9, 2, 2, T[4]) for i in range(3) for j in range(3)]
        for s in (-1, 1): c.rect(m + s * 15 - 3, 10, 6, 60, T[2]); c.rect(m + s * 15 - 3, 10, 2, 60, T[5]); c.rect(m + s * 15 - 4, 5, 8, 7, T[4])
        for i, hh in enumerate((6, 10, 14, 10, 6)): c.rect(m - 12 + i * 5, 16 - hh, 4, hh, T[4]); c.px(m - 11 + i * 5, 15 - hh, (210, 60, 70))
    elif rid == 'aurelith':
        for a in range(-80, 81, 10): 
            for r in range(10, 27): c.rect(m + math.sin(math.radians(a)) * r, 28 - math.cos(math.radians(a)) * r, 2, 2, T[5 if r % 5 else 3])
        c.rect(m - 14, 20, 28, 50, S[4]); c.rect(m - 14, 20, 3, 50, S[5]); c.rect(m - 10, 24, 20, 30, F[4]); emblem(c, m, 34, 'sol', T[5], 2)
        for s in (-1, 1): c.rect(m + s * 16 - 3, 44, 6, 26, S[3]); c.rect(m + s * 16 - 4, 42, 8, 3, T[4])
    elif rid == 'noxheim':
        for i, hh in enumerate((26, 40, 54, 62, 54, 40, 26)): x = m - 21 + i * 6; c.rect(x, 70 - hh, 6, hh, S[2 - (i > 3)]); [c.rect(x + 1 + q // 2, 70 - hh - 6 + q, 5 - q // 2 - 0, 1, S[3]) for q in range(0, 6)]; c.rect(x, 70 - hh, 1, hh, S[4])
        c.rect(m - 10, 26, 20, 30, F[2]); c.rect(m - 1, 14, 3, 6, (220, 50, 70)); [c.rect(m + s * 17 - 2, 48, 5, 5, (214, 206, 190)) for s in (-1, 1)]
    elif rid == 'valgrimm':
        bricks(c, m - 20, 40, 40, 30, S, random.Random(4)); planks(c, m - 15, 10, 30, 46, W, random.Random(3)); c.rect(m - 15, 8, 30, 4, T[3])
        for s in (-1, 1):
            for k in range(16): c.rect(m + s * (15 + k // 3) - 1, 14 - k // 2, 3, 3, (226, 216, 196))
            c.rect(m + s * 19 - 3, 40, 6, 6, W[4])
        c.rect(m - 14, 36, 28, 18, (150, 140, 134)); [c.px(m - 13 + (i * 7) % 26, 37 + (i * 5) % 15, (206, 200, 192)) for i in range(60)]; emblem(c, m, 24, 'lobo', T[4], 2)
    elif rid == 'mirasol':
        for a in range(0, 360, 12):
            for r in range(14, 25): c.rect(m + math.cos(math.radians(a)) * r, 25 + math.sin(math.radians(a)) * r, 2, 2, ramp('f0b030')[4 if a % 24 else 2])
        for a in range(0, 360, 3):
            for r in range(15): c.px(m + math.cos(math.radians(a)) * r, 25 + math.sin(math.radians(a)) * r, F[3 + (r < 8)])
        c.rect(m - 17, 40, 34, 30, S[4]); c.rect(m - 13, 36, 26, 20, F[4]); [c.rect(m + s * 17 - 3, 46, 6, 24, T[3]) for s in (-1, 1)]
    else:
        bricks(c, m - 19, 14, 38, 56, S, random.Random(5), 9, 13, moss=(86, 128, 66)); c.rect(m - 11, 30, 22, 26, F[3]); c.rect(m - 14, 12, 28, 16, T[3]); c.rect(m - 10, 16, 6, 5, (40, 190, 130)); c.rect(m + 4, 16, 6, 5, (40, 190, 130)); c.rect(m - 8, 23, 16, 3, DARK); [c.rect(m - 7 + i * 4, 23, 2, 2, (240, 236, 220)) for i in range(4)]
        for i in range(9): hh = 12 - abs(i - 4); c.rect(m - 18 + i * 4, 12 - hh, 3, hh, [(40, 160, 110), (220, 70, 50), (60, 120, 210)][i % 3])
    c.rect(m - 14, 52, 28, 7, F[4]); c.rect(m - 14, 58, 28, 1, F[1]); return c.outline()
def column(rid):
    st = STYLE[rid]; S = ramp(st['stone']); T = ramp(st['trim']); c = C(26, 76); 
    if rid == 'valgrimm': planks(c, 7, 8, 12, 62, ramp(st['wood']), random.Random(1)); [c.rect(6, y, 14, 3, T[3]) for y in (16, 40, 62)]
    else:
        g = [5, 5, 4, 4, 3, 3, 3, 2, 2, 2, 1, 1]
        for i in range(12): c.rect(7 + i, 8, 1, 62, S[g[i]])
        if rid in ('aurelith', 'valtherion', 'mirasol'): [c.rect(9 + i * 3, 12, 1, 54, S[2]) for i in range(3)]
        if rid == 'ytzala': [c.rect(7, y, 12, 6, T[2 + (y // 13) % 2]) or c.rect(10, y + 2, 2, 2, DARK) or c.rect(14, y + 2, 2, 2, DARK) for y in (18, 34, 50)]
        if rid == 'noxheim': [c.rect(6, y, 14, 2, S[0]) for y in (24, 46)]
    c.rect(4, 3, 18, 6, T[3] if rid in ('aurelith', 'valtherion', 'ytzala') else S[4]); c.rect(4, 3, 18, 1, T[5]); c.rect(4, 68, 18, 6, S[2]); c.rect(4, 68, 18, 1, S[5]); return c.outline()
def statue(rid, k):
    st = STYLE[rid]; S = ramp(st['stone']); T = ramp(st['trim']); c = C(36, 66); m = 18; c.rect(6, 48, 24, 16, S[3]); c.rect(6, 48, 24, 2, S[5]); c.rect(4, 60, 28, 5, S[2]); c.rect(11, 53, 14, 5, T[3]); B = ramp('9aa0a8') if rid != 'aurelith' else ramp('efe9dc')
    c.rect(m - 6, 24, 12, 24, B[3]); c.rect(m - 6, 24, 3, 24, B[5]); c.rect(m + 4, 24, 2, 24, B[1]); c.rect(m - 8, 30, 16, 3, B[4]); c.rect(m - 4, 14, 8, 9, B[4]); c.rect(m + 2, 15, 2, 8, B[2]); c.rect(m - 5, 11, 10, 3, T[4]); [c.rect(m - 5 + i * 4, 8, 2, 3, T[5]) for i in range(3)]
    if k % 3 == 0: c.rect(m + 9, 10, 2, 38, B[4]); c.rect(m + 6, 34, 8, 2, T[4])
    elif k % 3 == 1: c.rect(m - 12, 26, 7, 12, B[2]); c.rect(m - 11, 27, 5, 9, T[2]); c.rect(m + 9, 20, 2, 28, B[3])
    else: c.rect(m - 11, 8, 2, 40, B[3]); c.rect(m - 13, 5, 6, 6, T[4])
    return c.outline()
def fountain(rid, n=4):
    st = STYLE[rid]; S = ramp(st['stone']); T = ramp(st['trim']); out = []
    for f in range(n):
        c = C(84, 78); m = 42; cy = 56
        for j in range(-17, 18):
            hw = int(38 * math.sqrt(max(0, 1 - (j / 17.5) ** 2))); c.rect(m - hw, cy + j, 2 * hw, 1, S[4 if j < 0 else 2]); 
            if abs(j) < 13: h2 = int(33 * math.sqrt(max(0, 1 - (j / 13.5) ** 2))); c.rect(m - h2, cy + j - 2, 2 * h2, 1, (64, 142, 206) if (j + f) % 5 else (120, 190, 236))
        c.rect(m - 38, cy, 76, 1, S[5]); c.rect(m - 4, 26, 8, 30, S[3]); c.rect(m - 4, 26, 2, 30, S[5]); c.rect(m - 15, 30, 30, 5, S[4]); c.rect(m - 15, 34, 30, 1, S[1]); c.rect(m - 3, 16, 6, 10, T[4])
        rng = random.Random(f)
        for s in (-1, 1):
            for q in range(26):
                x = m + s * (4 + q * .85); y = 18 + (q - 7) ** 2 * .085 - (f * 2 + q) % 4
                c.rect(x, min(y, 54), 2, 3, (190, 228, 250) if (q + f) % 3 else (120, 188, 236))
            for q in range(5): c.rect(m + s * 14, 35 + (q * 5 + f * 3) % 20, 1, 4, (190, 228, 250))
        out.append(c.outline())
    return out
def stall(rid, k):
    A = [('c8402e', 'f4e4bc'), ('2f7ac0', 'f4f0e4'), ('3b9a5a', 'f6e8b8'), ('9a4ab0', 'f0e0f4')][k]; st = STYLE[rid]; W = ramp(st['wood']); c = C(52, 48); A = [ramp(a) for a in A]
    for s in (3, 46): c.rect(s, 14, 3, 32, W[2])
    planks(c, 3, 30, 46, 15, W, random.Random(k), False); g = [(230, 90, 60), (250, 200, 80), (120, 190, 80), (200, 120, 220), (240, 230, 210)]
    for i in range(9): c.rect(5 + i * 5, 26, 4, 5, g[(i + k) % 5]); c.rect(5 + i * 5, 26, 4, 1, (255, 250, 230))
    for i in range(8):
        R = A[i % 2]; c.rect(2 + i * 6, 4, 6, 14, R[3]); c.rect(2 + i * 6, 4, 6, 2, R[5]); c.rect(3 + i * 6, 18, 4, 2, R[2])
    return c.outline()
def brazier(n=5):
    out = []
    for f in range(n):
        c = C(20, 36); c.rect(8, 20, 4, 13, (74, 68, 84)); c.rect(5, 32, 10, 3, (58, 52, 68)); c.rect(3, 16, 14, 5, (96, 88, 106)); c.rect(3, 16, 14, 1, (150, 140, 158)); rng = random.Random(f * 7)
        for x in range(4, 16):
            hh = int((1 - abs(x - 9.5) / 7) * 13 + rng.random() * 4); [c.px(x, 15 - q, (255, 236, 150) if q < hh * .4 else (255, 168, 60) if q < hh * .75 else (226, 84, 40)) for q in range(hh)]
        out.append(c.outline((40, 20, 30)))
    return out
def simple(rid):
    """muebles y piezas del castillo"""
    st = STYLE[rid]; T = ramp(st['trim']); S = ramp(st['stone']); W = ramp(st['wood']); F = ramp(st['carpet']); out = {}; rng = random.Random(9)
    c = C(148, 46); planks(c, 4, 10, 140, 24, W, rng, False, 6); c.rect(4, 33, 140, 4, W[1]); [c.rect(x, 36, 5, 8, W[0]) for x in (8, 70, 135)]; c.rect(4, 17, 140, 8, F[3]); c.rect(4, 17, 140, 1, T[4]); c.rect(4, 24, 140, 1, T[4])
    for i in range(10): x = 11 + i * 14; c.rect(x, 12, 7, 3, (236, 232, 220)); c.rect(x + 1, 27, 6, 3, (236, 232, 220)); c.rect(x + 2, 11, 3, 2, [(196, 90, 50), (226, 170, 70), (150, 60, 60)][i % 3])
    for x in (30, 74, 116): c.rect(x, 14, 2, 8, T[4]); c.rect(x - 3, 13, 8, 2, T[3]); [c.rect(x - 3 + q * 3, 9, 2, 4, (250, 240, 210)) or c.px(x - 3 + q * 3, 8, (255, 190, 70)) for q in range(3)]
    out['banquete'] = c.outline()
    c = C(84, 56); planks(c, 4, 12, 76, 32, W, rng, False, 6); c.rect(4, 43, 76, 4, W[1]); [c.rect(x, 46, 5, 8, W[0]) for x in (8, 71)]; c.rect(9, 15, 66, 26, (222, 200, 150)); c.rect(9, 15, 66, 1, (246, 230, 190))
    for i in range(70): x = 12 + rng.randrange(58); y = 17 + rng.randrange(21); c.rect(x, y, 3, 2, [(110, 150, 90), (120, 160, 190), (170, 130, 80)][(x // 20) % 3])
    for i in range(5): c.rect(16 + i * 12, 20 + (i * 7) % 14, 2, 5, hx(st['flag'])); c.rect(18 + i * 12, 20 + (i * 7) % 14, 3, 2, (230, 60, 60))
    out['mesa_mapa'] = c.outline()
    c = C(64, 40); 
    for i in range(520): x = int(rng.gauss(32, 11)); y = 36 - int(abs(rng.gauss(0, 1)) * max(0, 15 - abs(x - 32) * .5)); c.rect(x, y, 2, 2, [(255, 214, 90), (238, 176, 50), (255, 240, 160), (200, 130, 40)][rng.randrange(4)]) if 4 < x < 60 else 0
    c.rect(24, 16, 5, 7, (210, 60, 80)); c.rect(38, 20, 5, 5, (70, 150, 230)); c.rect(12, 24, 8, 10, T[4]); out['tesoro'] = c.outline()
    c = C(36, 52); c.rect(3, 3, 30, 46, S[1]); 
    for j in range(42):
        ins = int(12 - math.sqrt(max(0, 144 - (12 - j) ** 2))) if j < 12 else 0
        for i in range(24 - 2 * ins): x = 6 + ins + i; k = ((x // 6) + (j // 7)) % 4; c.px(x, 5 + j, [hx(st['glow']), hx(st['flag']), tuple(min(255, v + 60) for v in hx(st['trim'])), (240, 244, 250)][k] if x % 6 and j % 7 else S[0])
    out['vidriera'] = c.outline()
    c = C(52, 60); 
    for s in (0, 1):
        for i in range(15): x = 4 + i if s == 0 else 47 - i; sh = F[3 + (i % 5 < 2) - (i % 5 == 4)]; c.rect(x, 5, 1, 50 - (i if i < 4 else 4) , sh)
    c.rect(2, 2, 48, 4, T[4]); c.rect(4, 32, 13, 2, T[4]); c.rect(35, 32, 13, 2, T[4]); out['cortina'] = c.outline()
    c = C(60, 54); c.rect(8, 6, 44, 18, W[3]); c.rect(8, 6, 44, 3, T[4]); c.rect(6, 20, 48, 30, (236, 230, 218)); c.rect(6, 28, 48, 22, F[3]); c.rect(6, 28, 48, 2, T[4]); c.rect(10, 20, 17, 7, (252, 250, 242)); c.rect(33, 20, 17, 7, (252, 250, 242))
    [c.rect(x, 2, 4, 50, W[2]) or c.rect(x, 1, 4, 3, T[4]) for x in (4, 52)]; [c.rect(12 + i * 10, 36, 2, 2, T[4]) for i in range(5)]; out['cama_real'] = c.outline()
    c = C(36, 44); 
    for i in range(6): c.rect(4 + i * 5, 4, 2, 38, (120, 116, 132)); c.px(4 + i * 5, 4, (190, 186, 200))
    c.rect(3, 6, 30, 2, (96, 92, 108)); c.rect(3, 34, 30, 2, (96, 92, 108)); out['reja'] = c.outline()
    c = C(40, 42); c.rect(4, 18, 32, 16, W[3]); c.rect(4, 18, 32, 2, W[5]); c.rect(4, 32, 32, 3, W[1]); [c.rect(x, 34, 4, 6, W[0]) for x in (5, 31)]; c.rect(8, 14, 10, 5, (240, 232, 206)); c.rect(24, 10, 2, 9, (240, 240, 250)); c.rect(22, 16, 6, 3, T[4]); out['escritorio'] = c.outline()
    c = C(52, 48); 
    for a in range(0, 360, 4):
        for r in (19, 20, 21): c.rect(26 + math.cos(math.radians(a)) * r, 24 + math.sin(math.radians(a)) * r * .8, 2, 2, (150, 110, 240) if a % 20 else (230, 220, 255))
    for a in range(0, 720, 144): 
        for q in range(30): x0, y0 = 26 + math.cos(math.radians(a)) * 19, 24 + math.sin(math.radians(a)) * 15; x1, y1 = 26 + math.cos(math.radians(a + 144)) * 19, 24 + math.sin(math.radians(a + 144)) * 15; c.px(x0 + (x1 - x0) * q / 30, y0 + (y1 - y0) * q / 30, (190, 160, 255))
    out['circulo'] = c
    c = C(30, 42); c.rect(4, 26, 22, 13, S[3]); c.rect(4, 26, 22, 1, S[5]); [c.rect(15 + int(math.cos(a) * r), 16 + int(math.sin(a) * r), 2, 2, [(80, 160, 240), (150, 200, 255), (220, 240, 255)][r // 4]) for r in range(11) for a in np.linspace(0, 6.28, 40)]; out['orbe'] = c.outline()
    c = C(36, 30); c.rect(3, 6, 30, 20, W[3]); c.rect(3, 6, 30, 7, W[4]); [c.rect(x, 6, 3, 20, T[3]) for x in (6, 27)]; c.rect(15, 11, 6, 6, T[5]); out['arcon'] = c.outline()
    c = C(40, 26); planks(c, 3, 8, 34, 6, W, rng, False, 3); planks(c, 3, 3, 34, 5, W, rng, False, 3); [c.rect(x, 14, 3, 8, S[1]) for x in (6, 31)]; out['banco'] = c.outline()
    c = C(24, 42); c.rect(11, 14, 2, 26, W[2]); c.rect(3, 4, 18, 12, W[4]); c.rect(3, 4, 18, 1, W[5]); [c.rect(5, 7 + i * 3, 14 - i * 3, 1, W[0]) for i in range(3)]; out['letrero'] = c.outline()
    c = C(16, 48); c.rect(7, 12, 2, 34, (62, 58, 76)); c.rect(5, 44, 6, 3, (52, 48, 66)); c.rect(4, 4, 8, 9, hx(st['glow'])); c.rect(4, 4, 8, 1, (62, 58, 76)); c.rect(4, 12, 8, 1, (62, 58, 76)); c.rect(3, 3, 10, 1, T[3]); c.rect(7, 1, 2, 2, T[4]); out['farola'] = c.outline()
    c = C(32, 22); [c.rect(2, y, 28, 1, (74, 124, 58)) for y in range(10, 20)]; c.rect(2, 19, 28, 2, S[2]); fl = [hx(st['flag2']), (232, 96, 120), hx(st['trim']), (250, 250, 240)]
    for i in range(16): x = 3 + (i * 7) % 26; y = 6 + (i * 5) % 9; c.rect(x, y, 3, 3, fl[i % 4]); c.px(x + 1, y + 1, (255, 230, 120))
    out['parterre'] = c.outline()
    return out
def bell(rid, n=6):
    st = STYLE[rid]; W = ramp(st['wood']); T = ramp('c89a3a'); out = []
    for f in range(n):
        c = C(46, 76); [c.rect(x, 12, 4, 62, W[2]) or c.rect(x, 12, 1, 62, W[4]) for x in (5, 37)]; c.rect(3, 8, 40, 5, W[3]); c.rect(3, 8, 40, 1, W[5]); a = math.sin(f / n * math.tau) * .5
        for j in range(22):
            hw = 4 + j * .32 + (j > 17) * 3; cx = 23 + math.sin(a) * (j + 4); [c.px(cx + i, 14 + j, T[5 if i < -hw * .4 else 3 if i < hw * .4 else 2]) for i in np.arange(-hw, hw, 1)]
        c.rect(22 + math.sin(a) * 30, 36, 3, 4, (70, 60, 60)); out.append(c.outline())
    return out
def crown():
    c = C(15, 11); T = ramp('f2c43c'); c.rect(2, 6, 11, 4, T[3]); c.rect(2, 9, 11, 1, T[1]); [c.rect(2 + i * 4, 2 + (i % 2 == 0) * 1 - (i == 1), 3, 5, T[4]) for i in range(3)]; c.px(4, 7, (220, 60, 80)); c.px(7, 7, (80, 160, 240)); c.px(10, 7, (220, 60, 80)); return c.outline()
def tree(rid, k):
    n = {'roble': None, 'cerezo': ('cherry_tree', 'cherry_tree_b'), 'seco': ('dead_tree', 'petrified_tree'), 'pino': None, 'palma': None, 'selva': ('jungle_tree', 'jungle_tree_b')}[STYLE[rid]['tree']]
    if n:
        for p in (os.path.join(ROOT, 'Game', 'Resources', 'South', d, n[k % 2] + '.png') for d in ('Nature', 'Art', 'Props')):
            if os.path.exists(p): im = Image.open(p).convert('RGBA'); o = C(*im.size); o.a = np.array(im); return o
    t = STYLE[rid]['tree']; rng = random.Random(rid + str(k)); c = C(56, 74); m = 28; W = ramp('7a5230'); L = ramp('4f8f46' if t == 'roble' else '3f6f58' if t == 'pino' else '5aa04a')
    if t == 'pino':
        c.rect(m - 3, 60, 6, 12, W[2])
        for q, (y, hw) in enumerate(((6, 11), (18, 16), (32, 21), (44, 24))):
            for j in range(20): w = hw * (j + 2) / 21; [c.px(m + i, y + j, ramp('e2ecf6', lo=.75, hi=1.08)[4] if j < 6 or (i * 5 + j) % 9 == 0 else L[4 if i < -w * .3 else 3 if i < w * .4 else 1]) for i in range(int(-w), int(w) + 1)]
    elif t == 'palma':
        for y in range(24, 72): c.rect(m - 2 + math.sin(y / 22 + k) * 4, y, 5, 1, W[3 if y % 5 else 1])
        for a in range(0, 360, 40):
            for r in range(24): x = m + math.cos(math.radians(a)) * r; y = 22 + math.sin(math.radians(a)) * r * .45 + r * r * .02 - 4; c.rect(x, y, 3, 3, L[4 if math.sin(math.radians(a)) < 0 else 2]); 
        [c.rect(m - 4 + i * 3, 24, 3, 3, (150, 90, 40)) for i in range(3)]
    else:
        c.rect(m - 4, 46, 8, 26, W[2]); c.rect(m - 4, 46, 2, 26, W[4])
        for bx, by, r in ((0, 18, 15), (-13, 28, 13), (13, 28, 13), (0, 34, 15)):
            for j in range(-r, r + 1):
                w = int(math.sqrt(r * r - j * j)); [c.px(m + bx + i, by + j, L[max(0, min(5, 3 + (i + j < -r * .5) - (i + j > r * .6) + (rng.random() < .1) - (rng.random() < .1)))]) for i in range(-w, w + 1)]
    return c.outline()

def strip(fr):
    c = C(sum(f.w for f in fr), fr[0].h); x = 0
    for f in fr: c.a[:, x:x + f.w] = f.a; x += f.w
    return c
def build(rid):
    """nombre -> (imagen, cuadros)"""
    o = {'castillo': (castle(rid), 1), 'castillo_puerta': (strip(castle_door(rid)), 6), 'puerta': (gate(rid), 1), 'puerta_real': (gate(rid, False), 1), 'bandera': (strip(flag(rid)), 6), 'estandarte': (hang(rid), 1), 'escudo': (shield(rid), 1),
         'trono': (throne(rid), 1), 'columna': (column(rid), 1), 'fuente': (strip(fountain(rid)), 4), 'brasero': (strip(brazier()), 5), 'campana': (strip(bell(rid)), 6), 'corona': (crown(), 1)}
    for k in ('catedral', 'academia', 'cuartel', 'prision', 'almacen'): o[k] = (hall(rid, k), 1)
    for k, c in houses(rid).items(): o[k] = (c, 1)
    for k in range(3): o[f'estatua{k}'] = (statue(rid, k), 1)
    for k in range(4): o[f'puesto{k}'] = (stall(rid, k), 1)
    for k in range(2): o[f'arbol{k}'] = (tree(rid, k), 1)
    for k, c in simple(rid).items(): o[k] = (c, 1)
    return o
if __name__ == '__main__':
    import sys; T = sys.argv[1]
    for rid in IDS:
        o = build(rid); W = 1500; S = Image.new('RGBA', (W, 1100), (84, 108, 84, 255)); x = y = 4; rh = 0
        for n, (c, f) in o.items():
            w = c.w
            if x + w > W: x = 4; y += rh + 4; rh = 0
            S.alpha_composite(c.img(), (x, y)); x += w + 4; rh = max(rh, c.h)
        S.crop((0, 0, W, min(1100, y + rh + 4))).convert('RGB').save(os.path.join(T, f'arte_{rid}.png'))
