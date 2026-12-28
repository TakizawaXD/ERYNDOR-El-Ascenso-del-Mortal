"""Los enemigos del mar (2026-12-28), a pixel y con el contorno del juego. Salida: Resources/Mar/<bicho>.bytes, dibujos en fila.
tiburon 84x56 x6 (0-1 aleta, 2 asoma, 3-4 salto, 5 mordisco) · medusa 52x60 x4 · serpiente 96x104 x6 (0-3 vaiven, 4 carga, 5 escupe) ·
tentaculo 72x112 x6 (0-3 vaiven, 4 alzado, 5 golpe) · kraken 176x128 x4 · ahogado_a/b 48x48 (hoja de vecinos.py).   python bichos_mar.py [muestra.png]"""
import os, sys, math, glob
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '..', '..', 'Assets', 'Game', 'Resources', 'Mar'); sys.path.insert(0, os.path.join(HERE, '..', 'CharAnim'))
hx = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)); INK = hx('16121e'); R = lambda *c: [hx(x) for x in c]
FOAM = R('8ec4d8', 'd4eef4', 'ffffff')
class Cv:
    def __init__(s, w, h): s.w, s.h = w, h; s.a = np.zeros((h, w, 4), np.uint8)
    def p(s, x, y, c, al=255):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < s.w and 0 <= y < s.h: s.a[y, x] = (*c, al)
    def ball(s, cx, cy, rx, ry, ramp, lx=-.5, ly=-.7, spots=0, seed=1):
        n = len(ramp)
        for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
            for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
                u, v = (x - cx) / max(rx, .1), (y - cy) / max(ry, .1); q = u * u + v * v
                if q > 1: continue
                l = (u * lx + v * ly) * .75 + math.sqrt(1 - q) * .75; i = int(np.clip(l * n * .95, 0, n - 1))
                if spots and (x * 13 + y * 7 + seed) % spots == 0: i = max(0, i - 1)
                s.p(x, y, ramp[i])
    def tube(s, pts, rad, ramp, belly=None, side=1):
        """cuerpo redondo a lo largo de una curva; belly: colores del vientre al lado 'side'"""
        P = np.array(pts, float); t = np.linspace(0, len(P) - 1, 160); xs = np.interp(t, range(len(P)), P[:, 0]); ys = np.interp(t, range(len(P)), P[:, 1]); k = np.ones(13) / 13; pad = lambda q: np.convolve(np.pad(q, 6, 'edge'), k, 'valid'); xs, ys = pad(xs), pad(ys); rs = np.interp(t / t[-1], np.linspace(0, 1, len(rad)), rad); n = len(ramp); best = {}
        for y in range(s.h):
            for x in range(s.w):
                d = np.hypot(xs - x, ys - y) - rs; i = int(np.argmin(np.hypot(xs - x, ys - y) / np.maximum(rs, .3)))
                if d[i] > 0: continue
                a, b = max(0, i - 2), min(159, i + 2); tx, ty = xs[b] - xs[a], ys[b] - ys[a]; q = math.hypot(tx, ty) or 1; nx, ny = -ty / q, tx / q; u = ((x - xs[i]) * nx + (y - ys[i]) * ny) / max(rs[i], .3); vx, vy = nx * u, ny * u; l = -vx * .55 - vy * .65 + math.sqrt(max(0, 1 - u * u)) * .7
                if belly and u * side > .35: s.p(x, y, belly[min(len(belly) - 1, int(i / 159 * 60) % 3 and 1 if len(belly) > 1 else 0)]); continue
                j = int(np.clip(l * n, 0, n - 1)); s.p(x, y, ramp[j]); 
                if (int(xs[i]) * 3 + i // 7 + int(u * 3)) % 9 == 99: s.p(x, y, ramp[j - 1])
        return xs, ys, rs
    def line(s, x0, y0, x1, y1, c, t=1):
        n = int(max(abs(x1 - x0), abs(y1 - y0))) + 1
        for i in range(n + 1): [s.p(x0 + (x1 - x0) * i / n + k, y0 + (y1 - y0) * i / n, c) for k in range(t)]
    def ink(s):
        m = s.a[..., 3] > 0; e = np.zeros_like(m); e[1:] |= m[:-1]; e[:-1] |= m[1:]; e[:, 1:] |= m[:, :-1]; e[:, :-1] |= m[:, 1:]; s.a[e & ~m] = (*INK, 255)
    def foam(s, cx, y, r, f, cut=True):
        """el agua que lo rodea: corta por debajo y pone espuma"""
        if cut: s.a[int(y) + 2:] = 0
        for i in range(int(-r), int(r) + 1):
            h = math.sin(i * .9 + f * 1.6) * 1.2; k = math.sqrt(max(0, 1 - (i / r) ** 2)); s.p(cx + i, y + 1 + k * 2 + h * .4, FOAM[1]); s.p(cx + i, y + k * 2 + h, FOAM[2 if (i + f) % 3 else 1])
            if (i + f * 2) % 5 == 0: s.p(cx + i * 1.12, y - 2 + h, FOAM[2]); s.p(cx + i, y + 3 + k * 2, FOAM[0])
BONE = R('5c4a44', 'a08a74', 'dcccac', 'fff6dc'); BLOOD = R('3a0814', '78101e', 'c01c2c', 'ff4a40'); DEEP = R('10141f', '1b2536', '2c3d54', '46607c'); SICK = R('120c1e', '2a1640', '4c2470', '8040a8')
ABY = R('0a1a20', '12323a', '1c5458', '2e8278'); KRA = R('1a0814', '40101f', '74182a', 'ac2a34')
def spike(c, x, y, ang, l, w, ramp=BONE):
    """pua en dos planos: uno a la luz y otro en sombra"""
    ca, sa = math.cos(ang), math.sin(ang)
    for i in np.arange(0, l, .5):
        r = w * (1 - i / l)
        for j in np.arange(-r, r + .4, .5): c.p(x + ca * i - sa * j, y + sa * i + ca * j, ramp[(3 if i > l * .55 else 2) if (j * ca - (0) < 0) != (ca < 0) or r < .8 else 1])
def glow(c, x, y, col, r=1, slit=False):
    """ojo encendido en su cuenca negra"""
    for j in range(-r - 1, r + 2):
        for i in range(-r - 2, r + 3): c.p(x + i, y + j, INK)
    for j in range(-r, r + 1):
        for i in range(-r - 1, r + 2):
            if abs(i) + abs(j) <= r + 1: c.p(x + i, y + j, hx(col) if abs(i) + abs(j) > 0 or slit else (255, 250, 210))
    if slit: [c.p(x, y + j, INK) for j in range(-r, r + 1)]
def tiburon(f):
    """carronero de hueso: lomo de puas, costillas al aire, arpon clavado"""
    c = Cv(84, 56)
    if f < 2:
        for j in range(24):
            w = j * .62
            for i in np.arange(-w * .5, w + .5, .5): c.p(44 - j * .5 + i + f, 20 + j, DEEP[3 if i > w - 2 else 2 if i > w * .3 else 1])
        for k in range(3): c.p(37 + k + f, 32 + k * 3, INK); c.p(38 + k + f, 32 + k * 3, INK)
        for k in range(4): spike(c, 22 - k * 5, 41 + k * .5, -1.9, 7 - k, 1.8)
        spike(c, 58, 42, -.9, 5, 1.6); c.ink(); c.foam(38, 45, 27, f); return c
    ang, cy = {2: (-.9, 38), 3: (-.45, 28), 4: (.05, 26), 5: (.5, 28)}[f]; ca, sa = math.cos(ang), math.sin(ang); T = lambda x, y: (42 + x * ca - y * sa, cy + x * sa + y * ca); op = {2: .5, 3: .8, 4: 1, 5: .55}[f]
    for k, x in enumerate((-20, -13, -6, 1, 7)): spike(c, *T(x, -7 + abs(k - 2) * .8), ang - 1.95, (7, 10, 15, 10, 6)[k], 2.6)
    for j in range(15):
        for i in range(5): c.p(*T(-31 - j * .7 + i, -j), DEEP[1 if i < 3 else 2]); j < 10 and c.p(*T(-31 - j * .5 + i, j), DEEP[1 if i else 2])
        for i in range(max(1, 7 - j // 2)): c.p(*T(-1 - j * .8 + i, 8 + j * .8), DEEP[2 if i > 3 else 1])
    c.tube([T(-33, 1), T(-20, 0), T(-2, -1), T(14, -2), T(22, -2)], [2, 6, 10.5, 10.5, 8], DEEP)
    for k in range(5):                                                                      # costillas a la vista
        x = -15 + k * 4
        for j in np.arange(0, 8, .5): c.p(*T(x + (j / 8) ** 2 * 3, 1 + j), BONE[2 if j < 4 else 1]); c.p(*T(x + 1 + (j / 8) ** 2 * 3, 1 + j), BLOOD[1]); c.p(*T(x + 2 + (j / 8) ** 2 * 3, 1 + j), BLOOD[0])
    J = lambda x, y, k: T(12 + x * math.cos(k) - y * math.sin(k), 1 + x * math.sin(k) + y * math.cos(k))
    for x in np.arange(0, 22, .5):                                                           # boca, calavera y mandibula
        for y in np.arange(-2, 11 * op, .5): c.p(*J(x * .92, y, 0), BLOOD[0] if y < 7 * op else BLOOD[1])
        h = 9.5 - (x / 22) ** 2 * 6
        for y in np.arange(-h, 0, .5): c.p(*J(x, y - 1, -.16 * op), BONE[3 if y < -h + 1.6 else 2 if y < -h * .42 else 1])
        for y in np.arange(0, 5 - x * .13, .5): c.p(*J(x * .92, y + 2, .5 * op), BONE[2 if y < 1.6 else 1 if y < 3 else 0])
    for k in range(6): x = 3 + k * 3.3; spike(c, *J(x, -1, -.16 * op), ang + 1.45 - .16 * op, 4.6 if k % 2 else 6, 1.5); spike(c, *J(x * .92, 3, .5 * op), ang - 1.6 + .5 * op, 3.6 if k % 2 else 5, 1.3)
    c.line(*T(-8, -6), *T(-20, -22), hx('6e4226'), 2); c.line(*T(-14, -13), *T(-24, -8), hx('8a7a60'))
    for x, y in ((2, -2), (6, -5), (20, -5)): c.p(*J(x, y, -.16 * op), INK); c.p(*J(x + 1, y - 1, -.16 * op), INK)
    c.ink(); x, y = J(7, -5.5, -.16 * op); glow(c, x, y, 'ff3020'); f == 2 and c.foam(40, 47, 24, f); return c
def medusa(f):
    """campana de luto con un craneo dentro y anzuelos en los tentaculos"""
    c = Cv(52, 60); q = math.sin(f * math.pi / 2); rx, ry = 17 + q * 2, 15 - q * 2; cy = 18 + q
    for k in range(7):
        n = 32 - abs(k - 3) * 4; px = 0
        for j in range(n):
            x = 26 + (k - 3) * 4.6 + math.sin(j * .3 + f * math.pi / 2 + k * 1.3) * (1 + j * .1); col = SICK[2 if j % 7 < 5 else 3] if k % 2 else SICK[1 if j % 7 < 5 else 2]
            for w in range(3 if j < n * .5 else 2 if j < n * .8 else 1): c.p(x + w, cy + 8 + j, col if w == 0 else SICK[1])
            if j % 8 == 6: spike(c, x + (2 if k % 2 else 0), cy + 8 + j, .5 if k % 2 else math.pi - .5, 4, 1)
    c.ball(26, cy, rx, ry, SICK)
    for y in range(int(cy + 6), int(cy + ry) + 2): c.a[y, :, 3] = np.where((c.a[y, :, 3] > 0) & (np.abs(np.arange(52) - 26) > 15), 0, c.a[y, :, 3])
    for k in range(7): spike(c, 26 + (k - 3) * (rx / 3.4), cy + 6 - abs(k - 3) * .7, 1.57, 5, 2.2, SICK)
    for k in (-2, -1, 0, 1, 2): spike(c, 26 + k * 6, cy - ry + abs(k) ** 1.6 * 1.3 + 2, -1.57 + k * .3, 9 - abs(k) * 1.6, 2, R('4c2470', '8040a8', 'c06ce0', 'f8c8ff'))
    c.ball(26, cy - 1, 9, 8.5, BONE); c.ball(26, cy + 6, 5.5, 4, BONE[:3])
    for x in (-4, 4):
        for j in range(-3, 3):
            for i in range(-2, 3): c.p(26 + x + i, cy + j, INK)
    c.p(26, cy + 3, INK); c.p(25, cy + 4, INK); c.p(27, cy + 4, INK); [c.p(26 + i, cy + 7 + j, INK if i % 2 else BONE[2]) for i in range(-4, 5) for j in range(3)]
    c.ink()
    for x in (-4, 4): [c.p(26 + x + i, cy - 1 + j, hx('7cffe8') if (i, j) != (0, 0) else (255, 255, 255)) for i, j in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1))]
    return c
def serpiente(f):
    """leviatan: cabeza de hueso con cuernos, aletas de sangre, escamas negras"""
    c = Cv(96, 104); q = math.sin(f * math.pi / 2) if f < 4 else 0; lx, ly = (0, 0) if f < 4 else (-12, -6) if f == 4 else (13, 12); X, Y = 50 + q * 3 + lx, 32 + abs(q) * 1.5 + ly; op = .25 if f < 4 else .5 if f == 4 else 1
    P = [(40, 106), (30, 88), (22 - q, 70), (24 + q * 2, 50), (34 + q * 2 + lx * .4, 38 + ly * .5), (X, Y)]
    for k in range(10):                                                                     # aletas de la espalda
        t = k / 9; x = np.interp(t, [0, .3, .55, .8, 1], [30, 14 - q, 13 + q, 20 + q * 2 + lx * .3, X - 8]); y = np.interp(t, [0, .3, .55, .8, 1], [92, 70, 52, 36 + ly * .4, Y - 7]); spike(c, x + 5, y + 2, -2.75 + t * 1.2, 15 - abs(k - 5) * 1.3, 3, BLOOD)
    c.tube([(4, 100), (9, 82), (18, 90), (24, 104)], [1.5, 5, 6, 5], ABY); xs, ys, rs = c.tube(P, [15, 13, 11, 9.5, 8.5, 9], ABY)
    for i in range(6, 150, 7):                                                                # placas del vientre y escamas
        a, b = max(0, i - 3), min(159, i + 3); tx, ty = xs[b] - xs[a], ys[b] - ys[a]; d = math.hypot(tx, ty) or 1; nx, ny = -ty / d, tx / d
        for u in np.arange(.38, .95, .04): [c.p(xs[i] + nx * u * rs[i] + tx / d * w, ys[i] + ny * u * rs[i] + ty / d * w, BONE[2 if w < 2 and u < .75 else 1 if w < 4 else 0]) for w in range(5)]
        for u in (-.55, -.15): c.p(xs[i] + nx * u * rs[i], ys[i] + ny * u * rs[i], ABY[0]); c.p(xs[i] + nx * u * rs[i] + 1, ys[i] + ny * u * rs[i], ABY[0]); c.p(xs[i] + nx * u * rs[i] + 1, ys[i] + ny * u * rs[i] - 1, ABY[3])
    for k, (dx, dy, an, l) in enumerate(((-7, -5, -2.6, 22), (-3, -7, -2.2, 17), (-9, 2, 2.9, 14), (-8, 6, 2.5, 10))): spike(c, X + dx, Y + dy, an, l, 3.4 if k < 2 else 2.6)
    J = lambda x, y, k: (X + x * math.cos(k) - y * math.sin(k), Y + x * math.sin(k) + y * math.cos(k)); u, d = -.22 * op, .1 + .62 * op
    for x in np.arange(-3, 30, .5):
        for y in np.arange(0, 15 * op, .5): c.p(*J(x * .9, y + 2, 0), BLOOD[0 if y < 9 * op else 1])
        h = 11 - max(0, x) * .2 - (x > 24) * 1.5
        for y in np.arange(-h, 3, .5): c.p(*J(x, y, u), BONE[3 if y < -h + 2 else 2 if y < -h * .3 else 1 if y < 1 else 0])
        for y in np.arange(0, 6.5 - max(0, x) * .13, .5): c.p(*J(x * .92, y + 5, d), BONE[2 if y < 1.6 else 1 if y < 4 else 0])
    for k in range(7): x = 5 + k * 3.6; spike(c, *J(x, 2, u), 1.5 + u, (8, 4, 6, 4, 6, 4, 9)[k], 1.7); spike(c, *J(x * .92, 6, d), -1.6 + d, (4, 6, 4, 6, 4, 7, 5)[k], 1.5)
    for x, y in ((25, -4), (26, -4), (12, -7), (15, -8), (18, -7), (-1, 0), (0, 1)): c.p(*J(x, y, u), INK)
    c.ink(); glow(c, *J(7, -3, u), 'ff3828', 2, True); f == 5 and [c.p(*J(30 + i * .8, 4 + (i * 7) % 5, .2), hx('9cf0ff') if i % 2 else (255, 255, 255)) for i in range(8)]; c.foam(30, 97, 29, f); return c
def tentaculo(f):
    """garfios de hueso en vez de ventosas, y un ojo que mira"""
    c = Cv(72, 112); q = math.sin(f * math.pi / 2)
    if f < 4: P = [(32, 114), (31, 90), (24 - q * 3, 68), (32 + q * 4, 48), (45 + q * 5, 32), (42 + q * 7, 16), (31 + q * 6, 12)]
    elif f == 4: P = [(32, 114), (29, 90), (21, 68), (19, 46), (24, 26), (34, 12), (46, 9)]
    else: P = [(32, 114), (32, 96), (36, 78), (47, 68), (58, 72), (64, 86), (62, 98)]
    xs, ys, rs = c.tube(P, [13, 11.5, 10, 8.4, 6.6, 4.4, 1.6], KRA)
    for i in range(8, 154, 9):
        a, b = max(0, i - 3), min(159, i + 3); tx, ty = xs[b] - xs[a], ys[b] - ys[a]; d = math.hypot(tx, ty) or 1; nx, ny = -ty / d, tx / d; an = math.atan2(ny, nx)
        spike(c, xs[i] + nx * rs[i] * .7, ys[i] + ny * rs[i] * .7, an - .35, 3.5 + rs[i] * .62, 1 + rs[i] * .2)
        for u in np.arange(-.9, .5, .08): c.p(xs[i] + nx * u * rs[i], ys[i] + ny * u * rs[i], KRA[0])                 # anillos de la piel
        i % 2 and spike(c, xs[i] - nx * rs[i] * .8, ys[i] - ny * rs[i] * .8, an + math.pi, 3.5, 1.4, KRA)
    c.ink(); i = 52; glow(c, xs[i] - 1, ys[i], 'ffb020', 2, True); c.foam(32, 104, 24, f); return c
def kraken(f):
    """corona de cuernos, seis ojos y una boca redonda llena de dientes; lleva encima los barcos que hundio"""
    c = Cv(176, 128); q = math.sin(f * math.pi / 2); M = 88
    for s_ in (-1, 1):
        for dx, top, r in ((78, 48, 11), (56, 74, 9)):
            P = [(M + s_ * 26, 126), (M + s_ * (dx - 10), 112), (M + s_ * (dx + q * 2), top + 14), (M + s_ * (dx - 8 - q * 3), top - 4 + q * 2), (M + s_ * (dx - 20), top + 5)]; xs, ys, rs = c.tube(P, [r, r * .9, r * .7, r * .45, 1.5], KRA[:3])
            for i in range(40, 156, 10):
                a, b = max(0, i - 3), min(159, i + 3); tx, ty = xs[b] - xs[a], ys[b] - ys[a]; d = math.hypot(tx, ty) or 1; nx, ny = ty / d * s_, -tx / d * s_; spike(c, xs[i] - nx * rs[i] * .7, ys[i] - ny * rs[i] * .7, math.atan2(-ny, -nx), 3 + rs[i] * .6, 1 + rs[i] * .2)
        for k, (dx, y, an, l) in enumerate(((10, 14, -1.35, 24), (23, 22, -.95, 26), (33, 40, -.5, 22), (36, 60, -.1, 16))): spike(c, M + s_ * dx, y + 8 + q, an if s_ > 0 else math.pi - an, l, 4.5)
    c.ball(M, 48 + q, 37, 41 - q, KRA); c.ball(M, 92, 45, 27, KRA)
    for k in range(5):                                                                       # placas del craneo
        y = 14 + k * 9 + q; w = 9 + k * 3.4
        for x in np.arange(-w, w + 1, .5):
            h = 7 - abs(x) / w * 4
            for j in np.arange(0, h, .5): c.p(M + x, y + j + abs(x) * .18, BONE[3 if j < 1.5 else 2 if j < h * .6 else 1])
            c.p(M + x, y + h + abs(x) * .18, INK)
    c.line(M - 22, 34, M - 44, 4, hx('54301e'), 4); c.line(M - 40, 14, M - 26, 6, hx('54301e'), 2)                           # palo roto y vela
    for j in range(14): [c.p(M - 41 + i + j * .3, 13 + j, R('6a5c54', 'a0927e')[(i + j // 3) % 5 > 1]) for i in range(13 - j // 2) if (i * 5 + j * 3) % 13]
    for x in range(-34, 35): j = 92 + abs(x) * .12; c.p(M + x, 66 + q + abs(x) * .16, KRA[0]); c.p(M + x, 67 + q + abs(x) * .16, KRA[0])
    r = 15 + (f % 2) * 2                                                                      # boca: tres coronas de dientes
    for y in np.arange(-r, r + 1, .5):
        for x in np.arange(-r * 1.45, r * 1.45 + 1, .5):
            if (x / 1.45) ** 2 + y * y <= r * r: c.p(M + x, 100 + y, BLOOD[0] if (x / 1.45) ** 2 + y * y < (r * .55) ** 2 else BLOOD[1])
    for k in range(16): an = k / 16 * math.tau; spike(c, M + math.cos(an) * r * 1.45, 100 + math.sin(an) * r, an + math.pi, 8.5 if k % 2 else 6, 2.3)
    for k in range(9): an = k / 9 * math.tau + f * .25; spike(c, M + math.cos(an) * r * .72, 100 + math.sin(an) * r * .5, an + math.pi, 4.5, 1.6, BONE[:3] + [BONE[2]])
    c.ink()
    for s_ in (-1, 1):
        for dx, y, r in ((17, 74, 4), (31, 82, 2), (30, 68, 2)):
            for j in range(-r - 2, r + 3): [c.p(M + s_ * dx + i, y + j, INK) for i in range(-r - 3, r + 4) if (i / (r + 3.4)) ** 2 + (j / (r + 2.4)) ** 2 <= 1]
            for j in range(-r, r + 1): [c.p(M + s_ * dx + i, y + j, hx('ffd040') if abs(i) + abs(j) < r else hx('f06a20')) for i in range(-r - 1, r + 2) if (i / (r + 1.4)) ** 2 + (j / (r + .4)) ** 2 <= 1 and not (j < -r + 1 + (i * s_ < 0) * 0 + max(0, -i * s_) * .8)]
            [c.p(M + s_ * dx, y + j, INK) for j in range(-r + 1, r + 1)]
    c.foam(M, 118, 74, f); return c
def ahogados():
    import vecinos as V
    V.SKIN['ahogado'] = ('a8c4b0', '4c7468'); P = V.P; V.WHO['ahogado_a'] = P('long', '2a4a3c', 'tricorn', '2a2430', '8ab04c', 'full', 'ahogado', 'd8ff70', '6a8a84', '34545c', '2a3038', belt='8ab04c'); V.WHO['ahogado_a'].update(boots='1f2430', cuff='8ab04c', buttons='c8d060')
    V.WHO['ahogado_b'] = P('messy', '3a5a48', 'bandana', '8a2c34', 'c8d060', None, 'ahogado', 'd8ff70', 'a0b8a8', '9ab0a4', '3a3a44', stripes='7a3038'); V.WHO['ahogado_b'].update(boots='1f2430', kid=0)
    poses = np.load(os.path.join(HERE, '..', 'CharAnim', '__pycache__', 'vecinos_poses.npy'), allow_pickle=True).item(); out = {}
    for n in ('ahogado_a', 'ahogado_b'):
        fr = []; mp = []
        for act, m in (('Walk', 6), ('Attack', 6), ('Hurt', 2)):
            t = f'{act}_Right'; cl = V.cells(glob.glob(os.path.join(V.BAK, 'NpcTomas', '*', f'NpcTomas_{t}.png'))[0]); last = None; k0 = len(fr)
            for i, c in enumerate(cl[:m]):
                r = V.paint(n, c, 'Right', poses[(t + '.png', i)], act); r = last if r is None else r
                if r is not None: last = r; fr.append(r[14:62, 8:56])
            mp.append((act, k0, len(fr) - k0))
        out[n] = fr; print(n, mp)
    return out
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); S = {n: [g(i).a for i in range(k)] for n, g, k in (('tiburon', tiburon, 6), ('medusa', medusa, 4), ('serpiente', serpiente, 6), ('tentaculo', tentaculo, 6), ('kraken', kraken, 4))}; S.update(ahogados())
    for n, fr in S.items(): Image.fromarray(np.concatenate(fr, 1)).save(os.path.join(OUT, n + '.png')); os.replace(os.path.join(OUT, n + '.png'), os.path.join(OUT, n + '.bytes'))
    if len(sys.argv) > 1:
        M = Image.new('RGBA', (1060, 560), (24, 60, 104, 255)); y = 4
        for n, fr in S.items(): M.alpha_composite(Image.fromarray(np.concatenate(fr, 1)[:,   :1050]), (4, y)); y += fr[0].shape[0] + 4
        M.resize((2120, 1120), 0).convert('RGB').save(sys.argv[1])
