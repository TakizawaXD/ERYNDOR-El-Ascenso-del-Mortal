"""El galeon (2026-12-28): 212x168, cuatro dibujos (las velas respiran), y la borda de delante aparte, que tapa los pies de quien va en cubierta.
Salida: Resources/Reinos/galeon.bytes (4 celdas en fila) y galeon_borda.bytes.   python galeon.py [muestra.png]"""
import os, sys, math
import numpy as np
from PIL import Image
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Game', 'Resources', 'Reinos'); W, H = 212, 168
hx = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)); INK = hx('1c1420')
WOOD = [hx(c) for c in ('3a2018', '54301e', '6e4226', '8a5630', 'a86e3e', 'c88c52')]; DECK = [hx(c) for c in ('7a5434', '94683e', 'ac7e4c', 'c4965c')]; SAIL = [hx(c) for c in ('a08c7a', 'c4b49c', 'dfd2b8', 'f2e9d4', 'fffaf0')]
GOLD = [hx(c) for c in ('8a5a20', 'c88c2c', 'f0c84c', 'fff0a0')]; RED = [hx(c) for c in ('6a1828', '9c2834', 'c83c40', 'e86050')]; BLUE = [hx(c) for c in ('1c2c54', '2a4684', '3c66b0')]; IRON = [hx(c) for c in ('26222e', '3e3a4a', '6a6878', 'a4a4b4')]
class Cv:
    def __init__(s): s.a = np.zeros((H, W, 4), np.uint8)
    def p(s, x, y, c):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < W and 0 <= y < H: s.a[y, x] = (*c, 255)
    def r(s, x, y, w, h, c): s.a[max(0, int(y)):max(0, int(y + h)), max(0, int(x)):max(0, int(x + w))] = (*c, 255)
    def line(s, x0, y0, x1, y1, c, t=1):
        n = int(max(abs(x1 - x0), abs(y1 - y0))) + 1
        for i in range(n + 1): [s.p(x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n + k, c) for k in range(t)]
    def ink(s):
        m = s.a[..., 3] > 0; e = np.zeros_like(m); e[1:] |= m[:-1]; e[:-1] |= m[1:]; e[:, 1:] |= m[:, :-1]; e[:, :-1] |= m[:, 1:]; s.a[e & ~m] = (*INK, 255)
def hull(c):
    top = lambda x: 104 + 5 * math.sin((x - 30) / 150 * math.pi) - (max(0, x - 150) / 40) ** 2 * 11 - (x < 46) * 0
    for x in range(16, 196):
        t = top(x); bot = 154 - max(0, 40 - x) ** 1.35 * .32 - max(0, x - 148) ** 1.5 * .135
        for y in range(int(t), int(bot) + 1):
            k = (y - t); row = int(k) % 5; sh = 4 - (y - t) / max(1, bot - t) * 2.7; seam = (x + int(k // 5) * 17) % 34 == 0
            i = int(np.clip(round(sh - (row == 4) * 1.4 - seam + (row == 0) * .5 + .35 * math.sin(x * .7 + k // 5 * 3)), 0, 5)); c.p(x, y, WOOD[i])
            if y > 146 and (x * 7 + y * 3) % 11 < 3: c.p(x, y, hx('4a6a54'))
        for j, col in ((0, GOLD[2]), (1, GOLD[1])): c.p(x, t + 9 + j, col)                     # moldura dorada
        for j in range(3): c.p(x, t + 21 + j, (BLUE[2 - j]))
        if x % 6 == 0: c.p(x, t + 22, GOLD[2])
    for x in range(52, 160, 18):                                                              # portas con canon
        y = int(top(x)) + 12; c.r(x - 1, y - 1, 10, 9, WOOD[0]); c.r(x, y, 8, 7, INK); c.r(x - 1, y - 4, 10, 3, RED[2]); c.r(x - 1, y - 4, 10, 1, RED[3]); c.r(x + 2, y + 2, 5, 4, IRON[1]); c.r(x + 2, y + 2, 5, 1, IRON[3]); c.p(x + 4, y + 4, INK); c.p(x + 5, y + 4, INK)
def castle(c):
    for y in range(70, 126):                                                                  # castillo de popa
        a = 10 + (y - 70) * .12; b = 47
        for x in range(int(a), b): i = 4 - (y - 70) // 16 - ((y - 70) % 6 == 5) - (x < a + 3) + (x > b - 3); c.p(x, y, WOOD[int(np.clip(i, 0, 5))])
    for y in (70, 88, 106): c.r(9, y, 39, 2, GOLD[2]); c.r(9, y + 2, 39, 1, GOLD[0])
    for y in (76, 94):
        for x in (15, 25, 35): c.r(x, y, 7, 9, GOLD[1]); c.r(x + 1, y + 1, 5, 7, hx('ffcf5c')); c.r(x + 1, y + 1, 5, 2, hx('fff2b0')); c.r(x + 3, y + 1, 1, 7, WOOD[1]); c.r(x + 1, y + 4, 5, 1, WOOD[1])
    c.r(8, 60, 40, 2, WOOD[5]); [c.r(x, 62, 2, 8, WOOD[3]) or c.p(x, 62, WOOD[5]) for x in range(9, 47, 5)]
    for x in (6, 45): c.r(x, 55, 4, 15, WOOD[3]); c.r(x, 55, 1, 15, WOOD[5]); c.r(x, 53, 4, 2, GOLD[2])
    c.r(2, 44, 6, 9, GOLD[1]); c.r(3, 45, 4, 7, hx('ffd860')); c.r(4, 46, 2, 4, (255, 250, 214)); c.r(3, 42, 4, 2, GOLD[2]); c.line(5, 52, 9, 58, IRON[1], 2)
    for i in range(12): c.p(12 + i * 3, 113 + 2 * math.sin(i), GOLD[2]); c.p(12 + i * 3, 114 + 2 * math.sin(i), GOLD[1])
def deck(c):
    for y in range(82, 108):
        for x in range(46, 176 - max(0, 92 - y)):
            i = 2 - ((y - 82) % 5 == 4) * 2 + (y > 100) * 1 - (((x + (y - 82) // 5 * 23) % 46) == 0) - (y < 86); c.p(x, y, DECK[int(np.clip(i, 0, 3))])
    c.r(46, 74, 126, 2, WOOD[5]); c.r(46, 76, 126, 1, WOOD[2]); [c.r(x, 77, 2, 6, WOOD[3]) for x in range(48, 172, 6)]          # borda del fondo
    c.r(82, 90, 15, 9, WOOD[1]); [c.r(83 + i * 4, 91, 1, 7, WOOD[3]) for i in range(4)]; [c.r(83, 91 + j * 3, 13, 1, WOOD[4]) for j in range(3)]      # enjaretado
    for x, y in ((124, 82), (131, 84)): c.r(x, y, 7, 9, WOOD[3]); c.r(x, y, 2, 9, WOOD[5]); c.r(x, y + 2, 7, 1, IRON[2]); c.r(x, y + 6, 7, 1, IRON[2])      # barriles
    c.r(152, 82, 11, 9, WOOD[4]); c.r(152, 82, 11, 1, WOOD[5]); c.line(152, 83, 162, 90, WOOD[2]); c.line(162, 83, 152, 90, WOOD[2])
    c.r(53, 80, 2, 12, WOOD[4]); [c.p(54 + 5 * math.cos(a / 8 * math.tau), 81 + 5 * math.sin(a / 8 * math.tau), GOLD[2] if a % 2 else WOOD[5]) for a in range(8)]; c.line(49, 81, 59, 81, WOOD[4]); c.line(54, 76, 54, 86, WOOD[4])    # timon
def prow(c):
    c.line(178, 92, 209, 72, WOOD[4], 2); c.line(178, 94, 209, 74, WOOD[2]); c.r(168, 84, 14, 12, WOOD[3]); c.r(168, 84, 14, 1, WOOD[5]); c.r(168, 88, 14, 2, GOLD[2])
    for i, (x, y) in enumerate(((190, 98), (193, 95), (196, 92), (199, 91), (201, 93), (200, 96), (197, 97), (195, 100), (192, 103))): c.r(x, y, 3, 3, GOLD[2 if i % 2 else 1]); c.p(x, y, GOLD[3])
    c.p(201, 93, RED[2]); c.line(176, 108, 176, 122, IRON[1]); [c.p(176 + dx, 122 + abs(dx) * -.6 + 2, IRON[2]) for dx in range(-5, 6)]; c.r(174, 109, 5, 1, IRON[3])
def sail(c, cx, y0, w0, w1, h, f, k, emblem=None):
    for j in range(h):
        t = j / (h - 1); w = w0 + (w1 - w0) * t; bow = math.sin(t * math.pi) * (4.2 + .9 * math.sin(f * math.pi / 2 + k)); lift = 0
        for x in range(int(-w / 2), int(w / 2) + 1):
            u = x / (w / 2); px = cx + x + bow; hem = 2.2 * (1 - u * u) if j > h - 4 else 0
            if j > h - 1 - hem and abs(u) < .86: continue
            s = 3.3 - t * 1.5 + .7 * math.sin(u * 5 + 1) * (1 - t * .4) - abs(u - .15) * .8 + .35 * math.sin(f * math.pi / 2 + u * 3 + t * 4); i = int(np.clip(round(s), 0, 4)); col = SAIL[i]
            if (x + 100) % 11 == 0: col = SAIL[max(0, i - 1)]
            if j in (int(h * .68),) and (x + 100) % 5 == 0: col = WOOD[4]
            c.p(px, y0 + j, col)
            if emblem:
                r = math.hypot(x * 1.0, (j - h * .48) * 1.05); a = math.atan2(j - h * .48, x)
                if r < 4.2 or (r < 8.6 and abs(math.sin(a * 4)) > .72 - (r > 7) * -.2) : c.p(px, y0 + j, RED[2 if i > 2 else 1])
                elif 9.2 < r < 10.6: c.p(px, y0 + j, RED[1])
    c.r(cx - w0 / 2 - 3, y0 - 2, w0 + 6, 2, WOOD[4]); c.r(cx - w0 / 2 - 3, y0, w0 + 6, 1, WOOD[1])
def masts(c, f):
    M = ((66, 14, 30, 34, 20, 26), (108, 13, 34, 42, 20, 25), (150, 16, 28, 33, 19, 25))
    for i, (x, top, a, b, h1, h2) in enumerate(M):
        c.line(x, top, x - 34 if i else 44, 74, WOOD[1]); c.line(x, top, x + 32, 76, WOOD[1])
        c.r(x - 1, top - 4, 3, 92 - top, WOOD[3]); c.r(x - 1, top - 4, 1, 92 - top, WOOD[5]); c.r(x + 1, top - 4, 1, 92 - top, WOOD[1]); c.r(x - 3, 88, 7, 4, WOOD[2]); c.r(x - 3, 88, 7, 1, GOLD[1])
    for i, (x, top, a, b, h1, h2) in enumerate(M):
        sail(c, x, top + 3, a - 6, a, h1, f, i); sail(c, x, top + h1 + 5, a + 1, b, h2, f, i + 1, emblem=i == 1)
        for q in range(15):
            y = top - 9 + math.sin(q * .55 - f * math.pi / 2) * 1.4; h = 5 - q // 4
            for j in range(h): c.p(x - 2 - q, y + j + q * .12, RED[2 if j < h - 1 else 1] if (q // 4) % 2 == 0 else GOLD[2])
        c.r(x - 1, top - 10, 2, 8, WOOD[4]); c.p(x, top - 11, GOLD[3])
    c.r(102, 33, 13, 1, WOOD[5]); c.r(103, 34, 11, 3, WOOD[3])                             # cofa
    for j in range(38):                                                                       # foques
        t = j / 37; x0 = 158 + t * 12; w = t * 27 + 1
        for x in np.arange(0, w, .5): c.p(x0 + x * (1.05 + .05 * math.sin(f * math.pi / 2 + t * 3)), 30 + j + x * .32, SAIL[int(np.clip(4 - x / w * 2.3 - (int(x) % 9 == 8), 0, 4))]); c.p(x0 + x * (1.05 + .05 * math.sin(f * math.pi / 2 + t * 3)), 31 + j + x * .32, SAIL[int(np.clip(4 - x / w * 2.3 - (x % 9 == 8), 0, 4))])
def front(c):
    """la borda de delante: pasamanos y balaustres que tapan los pies"""
    top = lambda x: 104 + 5 * math.sin((x - 30) / 150 * math.pi) - (max(0, x - 150) / 40) ** 2 * 11
    for x in range(47, 180):
        t = top(x) - 5; c.p(x, t, WOOD[5]); c.p(x, t + 1, WOOD[4]); c.p(x, t + 2, WOOD[1])
        if x % 7 < 3: [c.p(x, t + 3 + k, WOOD[4 if x % 7 == 0 else 2]) for k in range(4)]
        if x % 28 == 0: [c.r(x - 1, t - 3, 4, 3, WOOD[4]), c.p(x, t - 4, GOLD[2]), c.p(x + 1, t - 4, GOLD[3])]
def build(f):
    b = Cv(); masts(b, f); prow(b); hull(b); deck(b); castle(b); m = Cv(); masts(m, f); a = b.a.copy()
    # los palos nacen en la cubierta: delante de la borda del fondo
    y = slice(60, 92); w = m.a[y][..., 3] > 0; a[y][w] = m.a[y][w]; b.a = a; b.ink(); r = Cv(); front(r); r.ink(); return b.a, r.a
if __name__ == '__main__':
    fr = [build(f) for f in range(4)]
    for f, (a, _) in enumerate(fr):                                                           # bajo la linea de flotacion: se adivina, y la espuma encima
        for x in range(W):
            w = 150 + math.sin(x * .35 + f * math.pi / 2) * 1.1; col = np.nonzero(a[140:, x, 3])[0]
            if not len(col): continue
            y = int(round(w)); low = a[y:, x]; m = low[..., 3] > 0; low[m, :3] = (low[m, :3] * .35 + np.array((22, 60, 104)) * .65).astype(np.uint8); low[m, 3] = 120
            if a[y, x, 3] or a[y - 1, x, 3]: a[y, x] = (232, 248, 252, 255); a[y + 1, x] = (142, 196, 216, 255 if (x + f * 2) % 5 < 3 else 150); (x + f * 3) % 7 < 2 and a.__setitem__((y - 1, x), (255, 255, 255, 255))
    sheet = np.concatenate([a for a, _ in fr], 1); Image.fromarray(sheet).save(os.path.join(OUT, 'g.png')); os.replace(os.path.join(OUT, 'g.png'), os.path.join(OUT, 'galeon.bytes')); Image.fromarray(fr[0][1]).save(os.path.join(OUT, 'g.png')); os.replace(os.path.join(OUT, 'g.png'), os.path.join(OUT, 'galeon_borda.bytes'))
    if len(sys.argv) > 1:
        S = Image.new('RGBA', (W * 2, H), (20, 52, 96, 255))
        for i in (0, 1): S.alpha_composite(Image.fromarray(fr[i * 2][0]), (i * W, 0)); S.alpha_composite(Image.fromarray(fr[i * 2][1]), (i * W, 0))
        S.resize((W * 8, H * 4), 0).convert('RGB').save(sys.argv[1])
