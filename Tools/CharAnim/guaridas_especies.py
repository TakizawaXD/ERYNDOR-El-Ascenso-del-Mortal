"""What the species leave on the ground, throw and lay, and their fourteen kinds of den (2026-12-26). Everything is drawn here at native resolution with the bestiary's engine
(bestias_motor.Cv): volumes lit from the upper left, five tones, dark edge. python -X utf8 guaridas_especies.py <Resources folder>"""
import sys, os, math
import numpy as np
from PIL import Image
from bestias_motor import Cv, hx, at, add, mix, sin, cos, pi, K
OUT = sys.argv[1] if len(sys.argv) > 1 else '../../Assets/Game/Resources'
ROCK = hx('1c1a26 3a3846 5a5a68 80828e aeb2ba'); DIRT = hx('241710 47301f 6b4a2e 8f6a43 b8935f'); BONEC = hx('3a3028 7a6a54 b0a080 d8ccaa f6f0dc'); WOOD = hx('23150e 47291a 6e4427 94633a bd8a55'); ICE = hx('1c3a5c 3c74a4 6cb0d8 a8dcf2 f0fcff'); MAGMA = hx('4a0d08 a8240c e85a14 ffa62a fff0a0')
BASALT = hx('17121c 332934 4c4048 6a5a60 928080'); WEB = hx('5a6078 8c94ac bcc4d8 e0e6f2 ffffff'); FLESH = hx('2c0610 5e0f1e 962234 c84a50 ee8a80'); MOSS = hx('12200f 27421a 41682a 62913c 94bf5c'); CAPT = hx('0c2c34 14606a 1fa39a 56e0c0 d0fff0'); CAPR = hx('3a0a18 7e1a2c c03a3e ea7a5c ffd0a0'); STEM = hx('3a3440 7a7480 aaa6a8 d6d2c8 f8f6ea')
IRON = hx('15161e 343844 5a606e 8c949e ccd4da'); HIDE = hx('2a1a12 553620 80552f a97a48 d2a870'); GOLD = hx('3c2408 80541a c08a2c ecc050 fff0a4'); CRYS = hx('2a1650 5a34a0 8c62d8 bf9cf4 f0e4ff'); EGG = hx('4a4238 8c806a c0b494 e4dcc0 fffaea'); HONEY = hx('4a2404 945010 d48a1c f6bc3c ffec9a'); STONE = hx('20242c 444c58 6c7684 98a4ae ccd6da'); REED = hx('1c2a12 3c5420 5e7c2c 88a83e bcd468'); RED = hx('2c0508 6e0e14 b01c20 e04a34 ffa070'); GREENF = hx('083018 0e6a34 22b050 7af08a e0ffd8')
R = lambda s: np.random.default_rng(s)
def save(name, frames):
    p = os.path.join(OUT, name + '.png'); os.makedirs(os.path.dirname(p), exist_ok=True); w, h = frames[0].size; im = Image.new('RGBA', (w * len(frames), h))
    for i, f in enumerate(frames): im.paste(f, (i * w, 0))
    im.save(p)
def crop(im, h, foot, base):
    """from a square cell whose ground is `foot` above its bottom, to a strip h high with its ground `base` above the bottom"""
    n = im.size[0]; y = n - foot + base - h; return im.crop((0, y, n, y + h))

# ---------------------------------------------------------------- stains of the ground: 48 x 32, centre in the middle
def field(w, h, seed, rx, ry, rough=.16, waves=5):
    """distance (0 centre, 1 edge) of an irregular ellipse"""
    r = R(seed); ph = r.uniform(0, 6.28, waves); am = r.uniform(.3, 1, waves) * rough; yy, xx = np.mgrid[0:h, 0:w]; x, y = (xx - w / 2 + .5) / rx, (yy - h / 2 + .5) / ry; a = np.arctan2(y, x); k = 1 + sum(am[i] * np.sin(a * (i + 2) + ph[i]) for i in range(waves)) / waves * 2
    return np.sqrt(x * x + y * y) / k, xx, yy
def img(rgb, a): return Image.fromarray(np.dstack([rgb.astype(np.uint8), a.astype(np.uint8)])).copy()
def bayer(xx, yy): return np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]])[yy % 4, xx % 4] / 16.
def ice(v):
    d, x, y = field(48, 32, 40 + v, 20, 12.5, .22); p = np.array(ICE, float); i = np.where(d > .9, 3, np.where(d > .76, 1, 2)); s = (x + y * 2 + v * 5) % 17; i = np.where((d < .74) & (s < 2), 4, np.where((d < .74) & (s < 4), 3, i)); rgb = p[i]; a = np.where(d < 1, 215, 0)
    im = img(rgb, a); px = im.load(); r = R(v + 9)
    for _ in range(3):
        q = np.array([24 + r.uniform(-8, 8), 16 + r.uniform(-5, 5)]); g = r.uniform(0, 6.28)
        for _ in range(11):
            X, Y = int(q[0]), int(q[1])
            if 0 <= X < 48 and 0 <= Y < 32 and px[X, Y][3]: px[X, Y] = tuple(int(c) for c in ICE[1]) + (235,)
            g += r.uniform(-.6, .6); q = q + (cos(g), sin(g) * .7)
    for _ in range(5):
        X, Y = int(24 + r.uniform(-13, 13)), int(16 + r.uniform(-7, 7))
        for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
            if px[X + dx, Y + dy][3]: px[X + dx, Y + dy] = (255, 255, 255, 240)
    return im
def web(v, w=48, h=32, rx=21, ry=13, arms=9, rings=5):
    im = Image.new('RGBA', (w, h)); px = im.load(); r = R(70 + v); an = [i * 2 * pi / arms + r.uniform(-.16, .16) for i in range(arms)]; ln = [r.uniform(.82, 1.05) for _ in an]; c = (w / 2, h / 2)
    def dot(x, y, k, a):
        X, Y = int(round(x - .5)), int(round(y - .5))
        if 0 <= X < w and 0 <= Y < h: px[X, Y] = WEB[k] + (a,)
    P = lambda i, k: (c[0] + cos(an[i % arms]) * rx * ln[i % arms] * k, c[1] + sin(an[i % arms]) * ry * ln[i % arms] * k)
    for q in range(1, rings + 1):
        k = q / (rings + .3)
        for i in range(arms):
            if r.random() < .1: continue
            a, b = P(i, k), P(i + 1, k); m = (lerp2(a, b)[0] * .9 + c[0] * .1, lerp2(a, b)[1] * .9 + c[1] * .1)
            for t in np.linspace(0, 1, 26): dot(*(((1 - t) ** 2 * a[0] + 2 * t * (1 - t) * m[0] + t * t * b[0], (1 - t) ** 2 * a[1] + 2 * t * (1 - t) * m[1] + t * t * b[1])), 2 if q % 2 else 1, 190)
    for i in range(arms):
        a = P(i, 1)
        for t in np.linspace(0, 1, 60): dot(c[0] + (a[0] - c[0]) * t, c[1] + (a[1] - c[1]) * t, 3, 235)
    for _ in range(10): i, k = int(r.integers(arms)), r.uniform(.2, 1); dot(*P(i, k), 4, 255)
    return im
def lerp2(a, b): return ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
def fire(f):
    d, x, y = field(48, 40, 3, 17, 8, .2); y0 = 24; rgb = np.zeros((40, 48, 3)); a = np.zeros((40, 48)); r = R(8)
    e = ((x - 24) / 17.) ** 2 + ((y - y0) / 7.5) ** 2; m = e < 1; rgb[m] = BASALT[0]; a[m] = 200; m2 = (e < .8) & (bayer(x, y) + .2 * np.sin(x * 1.3 + f * 1.05) > .55); rgb[m2] = MAGMA[1]
    for j in range(9):
        cx = 24 + (j - 4) * 3.7 + r.uniform(-1, 1); by = y0 + r.uniform(-3.5, 5.5); H = r.uniform(8, 15); ph = r.uniform(0, 6.28); k = f / 6 * 2 * pi; hh = H * (1 + .28 * sin(k + ph)); W = 3.1
        t = (by - y) / hh; w = W * np.clip(1 - t, 0, 1) ** .7 * (t > -.12); ox = cx + np.sin(t * 3 + k + ph) * 1.6 * t; dd = np.abs(x - ox) / np.maximum(w, .01); s = (dd < 1) & (t < 1) & (t > -.12)
        for lim, c in ((1, MAGMA[1]), (.8, MAGMA[2]), (.5, MAGMA[3]), (.28, MAGMA[4])): q = s & (dd < lim) & (t < .3 + lim * .7); rgb[q] = c; a[q] = 255
    return img(rgb, a)
def venom(f):
    d, x, y = field(48, 32, 21, 20, 12, .26); p = np.array(hx('14300c 2c6414 4f9c1c 8cd834 dcff8a'), float); w = np.sin(x * .35 + f / 6 * 2 * pi) + np.sin(y * .7 - f / 6 * 2 * pi + x * .1); i = np.where(d > .88, 0, np.where(d > .74, 1, np.where(w > 1.25, 3, 2))); im = img(p[i], np.where(d < 1, 205, 0)); px = im.load(); r = R(4)
    for j in range(7):
        X, Y, ph = 24 + r.uniform(-13, 13), 16 + r.uniform(-7, 7), int(r.integers(6)); t = (f + ph) % 6
        if t > 4: continue
        rr = (.8, 1.4, 2, 2.6, 3)[t]
        for g in np.linspace(0, 6.28, 20): px[int(X + cos(g) * rr), int(Y + sin(g) * rr * .8)] = tuple(int(c) for c in p[3 if t < 4 else 4]) + (235,)
        px[int(X - rr * .4), int(Y - rr * .4)] = (240, 255, 200, 255)
    return im
def spores(f):
    yy, xx = np.mgrid[0:40, 0:48]; k = f / 6 * 2 * pi; r = R(15); v = np.zeros((40, 48))
    for j in range(9): a = j * .7; cx, cy, rr = 24 + cos(a * 1.9 + .25 * sin(k + j)) * 13 * (j % 3) / 2, 20 + sin(a * 1.9) * 8 * (j % 3) / 2 + sin(k + j) * 1.2, r.uniform(8, 12); v += np.clip(1 - np.sqrt((xx - cx) ** 2 + ((yy - cy) * 1.25) ** 2) / rr, 0, 1)
    b = bayer(xx, yy); q = v + (b - .5) * .45; p = np.array(hx('3c5214 6a8c22 9cc23a cfe86a f4ffb8'), float); i = np.clip((q * 1.5).astype(int), 0, 4); im = img(p[i], np.where(q > .34, np.where(q > .8, 185, 130), 0)); px = im.load()
    for j in range(16):
        X, Y = 24 + r.uniform(-17, 17), (30 - (r.uniform(0, 26) + f * 26 / 6 * (1 if j % 2 else 0)) % 26) + 2; px[int(X) % 48, int(Y) % 40] = (250, 255, 190, 255)
    return im
def hole(v):
    d, x, y = field(48, 32, 60 + v, 19, 11.5, .3); e, _, _ = field(48, 32, 90 + v, 11, 6.6, .2); r = R(v); n = r.random((32, 48)); p = np.array(DIRT, float); l = (-(x - 24) / 19 - (y - 16) / 9) * .8; i = np.clip(2 + l * 1.4 + (n - .5) * 1.6, 1, 4).astype(int); rgb = p[i]; rgb[d > .92] = DIRT[1]
    m = e < 1; dep = np.where(y - 16 < -2 - 2 * n, 1, 0); rgb[m] = np.where(dep[m][:, None] == 1, DIRT[0], (12, 8, 12)); return img(rgb, np.where((d < 1) & ((d < .8) | (n > .35)), 255, 0))

# ---------------------------------------------------------------- what flies: 24 x 24, centre
def small(draw, n=1, cell=24, foot=12):
    out = []
    for f in range(n): c = Cv(cell + 8, foot + 4); draw(c, f / n * 2 * pi, f); out.append(c.done().crop((4, 4, cell + 4, cell + 4)))
    return out
def axe(c, a, f): c.limb(at((0, 0), a, -8), at((0, 0), a, 7), 1.2, 1.2, WOOD); h = at((0, 0), a, 5); s = a + pi / 2; c.poly([at(h, s, .5), at(at(h, s, 7), a, 4.5), at(at(h, s, 8), a, 0), at(at(h, s, 7), a, -4.5), at(at(h, s, .5), a, -2)], IRON, 3)
def bone(c, a, f): u, v = at((0, 0), a, -6), at((0, 0), a, 6); c.limb(u, v, 1.6, 1.6, BONEC); [c.ball(add(q, cos(a + pi / 2) * z, sin(a + pi / 2) * z), 2.1, 2.1, BONEC) for q in (u, v) for z in (-1.7, 1.7)]
def spear(c, a, f): c.limb((-10, 0), (6, 0), 1, 1, WOOD); c.poly([(5, -2.6), (11, 0), (5, 2.6), (6.5, 0)], IRON, 3)
def trident(c, a, f): c.limb((-10, 0), (4, 0), 1, 1, IRON); [c.limb((4, y), (10, y), .9, .5, RED) for y in (-3.5, 0, 3.5)]; c.limb((4, -3.5), (4, 3.5), 1, 1, RED)
def sable(c, a, f):
    P = [at((0, 0), a + i * .12 - .4, 9 - i * .1) for i in range(1)]; h = at((0, 0), a, -7); q = h
    for i in range(8): z = at(q, a + (i - 3) * .13, 2); c.limb(q, z, 1.6 - .1 * i, 1.5 - .1 * i, IRON); q = z
    c.limb(at(h, a, -2), h, 1.4, 1.4, HIDE)
def disc(c, a, f): c.ball((0, 0), 9 * abs(cos(a / 2)) + 1.8, 8.5, GOLD, 'metal'); c.ball((0, 0), 4.5 * abs(cos(a / 2)) + .8, 4.2, CRYS); c.dots([(-1, -1)], (255, 255, 255), True)
def rockb(c, a, f): c.rock((0, 0), 7.5, 7, 5, ROCK, a); c.crack(at((0, 0), a, -5), at((0, 0), a, 5), (ROCK[0],) * 5, 3)
def snow(c, a, f): c.ball((0, 0), 7.4, 7.2, hx('5a80a8 90b8d8 c0dcf0 e4f4fc ffffff'), 'rot', a)
def ember(c, a, f): c.rock((0, 0), 7, 6.6, 8, BASALT, a); c.crack(at((0, 0), a, -6), at((0, 0), a, 6), MAGMA, 2); c.crack(at((0, 0), a + 1.7, -5), at((0, 0), a + 1.7, 5), MAGMA, 6)
def barrel(c, a, f):
    u, v = at((0, 0), a, -6), at((0, 0), a, 6); c.limb(u, v, 4.4, 4.4, WOOD, '', 1.4)
    for k in (-4, 4): p = at((0, 0), a, k); c.limb(at(p, a + pi / 2, -5), at(p, a + pi / 2, 5), .9, .9, IRON)
    c.dots([at(v, a, 5), at(v, a, 6)], MAGMA[3], True)
def arrow(c, a, f): c.limb((-7, -7), (5, 5), .8, .8, WOOD); c.poly([(3, 8), (9, 9), (8, 3)], IRON, 3); c.limb((-9, -7), (-6, -4), 1, .6, RED); c.limb((-7, -9), (-4, -6), 1, .6, RED)
def webball(c, a, f): c.ball((0, 0), 5.5, 5, WEB, 'rot', a); [c.line(at((0, 0), a + i * 1.05, 4), at((0, 0), a + i * 1.05 + .3, 10), WEB[3]) for i in range(6)]
def icicle(c, a, f): c.poly([(-4, -11), (4, -11), (.5, 11)], ICE, 2); c.poly([(-3, -10), (0, -10), (0, 8)], ICE, 4, False)
def shadow():
    yy, xx = np.mgrid[0:16, 0:32]; d = np.sqrt(((xx - 15.5) / 14) ** 2 + ((yy - 7.5) / 6.5) ** 2); return [img(np.zeros((16, 32, 3)) + (10, 6, 16), np.where(d < .72, 190, np.where(d < 1, 110, 0)))]
# laid on the ground: 24 x 24 seen, foot 5
def egg(c, a, f): c.ball((0, 1), 7, 2.2, DIRT, line=False); [c.ball((x, y), 3.6, 4.8, EGG if f < 2 else WEB, 'rot') for x, y in (((-3.8, -4), (3.8, -4), (0, -6)), ((0, -5),), ((-3, -4), (3.5, -5)))[f]]; f != 1 and c.dots([(1, -6), (2, -5), (-3, -3)], EGG[1])
def sprout(c, a, f): c.limb((0, 1), (0, -6), 2, 1.6, STEM); c.ball((0, -8), 5 + f, 3.6, CAPT); c.dots([(-2, -9), (1, -10), (3, -8)], CAPT[4], True)
def cell_(c, a, f): [c.ball((x, y), 3.6, 3.4, HONEY) for x, y in ((-3.6, -2), (3.6, -2), (0, -7), (-6, -7), (6, -7), (0, -12))[:4 + f]]; c.dots([(0, -7), (-3, -2)], HONEY[4], True)
def grave(c, a, f): c.ball((0, 0), 9, 3.4, DIRT, 'rot'); c.limb((1, -1), (2, -8), 1.4, 1.2, BONEC); [c.limb((2, -8), (2 + x, -11 + abs(x) * .4), .8, .6, BONEC, line=False) for x in (-3, -1, 1, 3)]
def circle(c, a, f):
    for i in range(70): g = i / 70 * 2 * pi; c.dots([(cos(g) * 10, sin(g) * 4.6), (cos(g) * 7, sin(g) * 3.1)], MAGMA[3 if i % 5 else 4], True)
    P = [(cos(i * 4 * pi / 5 - pi / 2) * 8.6, sin(i * 4 * pi / 5 - pi / 2) * 3.9) for i in range(6)]; [c.line(P[i], P[i + 1], MAGMA[2], True) for i in range(5)]

# ---------------------------------------------------------------- the ground of a den: 128 x 128 (centre in the middle)
def floor(seed, ramp, rx=54, ry=36, spots=None, holes=0, extra=None, base=2, fade=.55):
    """soil of its own that melts into the land by dots, never a hard edge"""
    r = R(seed); d, x, y = field(128, 128, seed, rx, ry, .3, 6); n = r.random((128, 128)); c = np.kron(r.random((32, 32)), np.ones((4, 4))); p = np.array(ramp, float)
    i = np.clip(base + (c - .5) * 1.4 + (n - .5) * 1.0, 1, 3.4).astype(int); keep = (d < 1) & ((d < fade) | (bayer(x, y) > (d - fade) / (1 - fade))); rgb = p[i]; a = np.where(keep, 235, 0)
    if spots is not None:
        q = np.array(spots, float)
        for _ in range(16):
            g, k = r.uniform(0, 6.28), r.uniform(.15, .85); X, Y = 64 + cos(g) * rx * k, 64 + sin(g) * ry * k; s = r.uniform(2, 6); e = ((x - X) / s) ** 2 + ((y - Y) / (s * .6)) ** 2; m = (e < 1) & keep; rgb[m] = q[np.clip(3 - e[m] * 2.2 + (n[m] - .5), 1, 4).astype(int)]
    im = img(rgb, a); 
    if extra: extra(im, r)
    return im
def put(im, sp, X, Y): im.alpha_composite(sp, (int(X - sp.size[0] / 2), int(Y - sp.size[1] / 2)))
def cracks(ramp, n=9, L=26):
    def f(im, r):
        px = im.load()
        for _ in range(n):
            q = [64 + r.uniform(-36, 36), 64 + r.uniform(-22, 22)]; g = r.uniform(0, 6.28)
            for s in range(L):
                X, Y = int(q[0]), int(q[1])
                if 0 < X < 127 and 0 < Y < 127 and px[X, Y][3]: px[X, Y] = ramp[4 if s % 6 == 0 else 3] + (255,); px[X, Y + 1] = ramp[1] + (255,) if px[X, Y + 1][3] else px[X, Y + 1]
                g += r.uniform(-.5, .5); q[0] += cos(g); q[1] += sin(g) * .65
    return f
def scatter(*things):
    def f(im, r):
        for draw, n in things:
            for _ in range(n): g, k = r.uniform(0, 6.28), r.uniform(.45, .9); put(im, draw(r), 64 + cos(g) * 50 * k, 64 + sin(g) * 32 * k)
    return f
def tiny(draw): return lambda r: _tiny(draw, r)
def _tiny(draw, r): c = Cv(24, 12); draw(c, r); return c.done()
bones = tiny(lambda c, r: bone_small(c, r.uniform(0, 3.1))); skull = tiny(lambda c, r: skull_at(c, (0, 0), 3.4))
def bone_small(c, a): u, v = at((0, 0), a, -3.6), at((0, 0), a, 3.6); c.limb(u, v, 1, 1, BONEC, line=False); [c.dots([add(q, 0, z)], BONEC[3]) for q in (u, v) for z in (-1, 1)]
def skull_at(c, p, r, col=BONEC, g=None): c.ball(p, r, r * .9, col, 'bone'); c.limb(add(p, 0, r * .6), add(p, 0, r * 1.05), r * .55, r * .5, col); e = [add(p, -r * .4, 0), add(p, r * .4, 0)]; c.dots(e + ([add(q, 0, 1) for q in e] if r > 3 else []), g or K, bool(g))
def rings(im, r, ramp=DIRT):
    d = im.load()
    for X, Y, s in ((40, 58, 11), (88, 74, 12), (66, 90, 8)):
        for g in np.linspace(0, 6.28, 90):
            for k in (1, .8): q = (int(X + cos(g) * s * k), int(Y + sin(g) * s * .55 * k)); d[q] = ramp[4 if k == 1 and sin(g) < 0 else 1] + (255,)
def webs(im, r): [put(im, web(20 + i, w, int(w * .66), w * .47, w * .3, 11, 6), X, Y) for i, (X, Y, w) in enumerate(((62, 62, 92), (34, 76, 44), (98, 52, 46)))]
def pools(ramp):
    def f(im, r):
        p = np.array(ramp, float); A = np.array(im)
        for X, Y, s in ((36, 74, 13), (92, 58, 15), (70, 92, 8)):
            yy, xx = np.mgrid[0:128, 0:128]; e = np.sqrt(((xx - X) / s) ** 2 + ((yy - Y) / (s * .55)) ** 2) + .1 * np.sin(np.arctan2(yy - Y, xx - X) * 5); m = e < 1; k = np.where(e > .85, 0, np.where(e > .7, 1, np.where((xx + yy * 3) % 13 < 2, 4, 2 + (np.sin(xx * .5) > .6)))); A[m, :3] = p[k[m]]; A[m, 3] = 255
        im.paste(Image.fromarray(A))
    return f
def flags(im, r):
    A = np.array(im); yy, xx = np.mgrid[0:128, 0:128]; row = yy // 9; j = ((xx + (row % 2) * 8) % 16 == 0) | (yy % 9 == 0); m = A[..., 3] > 0; A[j & m, :3] = STONE[0]; h = ((xx + (row % 2) * 8) % 16 == 1) | (yy % 9 == 1); A[h & m & ~j, :3] = STONE[3]; im.paste(Image.fromarray(A))
def sigil(im, r):
    d = im.load()
    def l(a, b, c):
        for t in np.linspace(0, 1, 160): q = (int(64 + a[0] + (b[0] - a[0]) * t), int(64 + a[1] + (b[1] - a[1]) * t)); d[q] = c + (255,); d[q[0], q[1] + 1] = MAGMA[1] + (255,)
    for k in (40, 33):
        P = [(cos(i / 60 * 2 * pi) * k, sin(i / 60 * 2 * pi) * k * .6) for i in range(61)]; [l(P[i], P[i + 1], MAGMA[3]) for i in range(60)]
    P = [(cos(i * 4 * pi / 5 - pi / 2) * 39, sin(i * 4 * pi / 5 - pi / 2) * 23) for i in range(6)]; [l(P[i], P[i + 1], MAGMA[3 if i % 2 else 2]) for i in range(5)]
FLOORS = {
    'aranas': lambda: floor(1, hx('16131c 2a2632 3c3846 524e5e 6c6878'), extra=lambda im, r: (webs(im, r), scatter((bones, 5), (skull, 2))(im, r))), 'cristal': lambda: floor(2, hx('181226 2c2244 443664 60508a 8674b4'), spots=CRYS, extra=lambda im, r: webs(im, r)),
    'hongos': lambda: floor(3, hx('0e1a14 1c3424 2c4c32 426a42 62905a'), spots=CAPT, extra=pools(hx('0a3a30 107058 1cae80 58eaac d8ffe8'))), 'tuneles': lambda: floor(4, DIRT, spots=hx('2c1c12 543a24 7a5636 a07a4c c8a26c'), extra=lambda im, r: (rings(im, r), [put(im, hole(i), X, Y) for i, (X, Y) in enumerate(((40, 58), (88, 74)))])),
    'hielo': lambda: floor(5, hx('4c7ca8 7cb0d4 a8d4ec d0ecf8 ffffff'), extra=cracks(ICE, 12)), 'igneo': lambda: floor(6, BASALT, extra=lambda im, r: (cracks(MAGMA, 12, 34)(im, r), pools(MAGMA)(im, r))),
    'manada': lambda: floor(7, hx('241a14 40301f 5c4930 7a6544 a08a62'), extra=scatter((bones, 12), (skull, 3))), 'nido': lambda: floor(8, hx('38280e 6a4e1c 97752e c4a04c ecd084'), spots=hx('48340f 7a5a22 b08a3a dcb45a fbe09a')),
    'osario': lambda: floor(9, hx('17181c 2c3034 444a4a 606a64 88968a'), extra=scatter((bones, 20), (skull, 8))), 'campamento': lambda: floor(10, hx('2c2014 4c3822 6a5232 8a7048 b0946a'), spots=hx('2a2016 463624 5e4a30 786042 98805a'), extra=scatter((bones, 4))),
    'sangre': lambda: floor(11, FLESH, spots=hx('20040c 4a0a18 7c1626 b03040 e06a66'), extra=pools(hx('24020a 560814 940e1c d42a30 ff8a7a')), base=1.8), 'ruinas': lambda: floor(12, STONE, extra=lambda im, r: (flags(im, r), scatter((tiny(lambda c, q: c.rock((0, 0), 4, 3, int(q.integers(99)), STONE)), 7))(im, r))),
    'pantano': lambda: floor(13, hx('141a10 28341a 3e4e26 586c36 80964e'), extra=pools(hx('142408 2a4a12 4a7a1e 82b83a d0f08a'))), 'infernal': lambda: floor(14, hx('14080c 2a1016 421a20 5c282a 80403a'), extra=sigil),
}

# ---------------------------------------------------------------- the heart of a den: 80 x 80, foot 8
def H(draw):
    c = Cv(112, 20); draw(c); return crop(c.done(), 80, 20, 8).crop((16, 0, 96, 80))
def cocoon(c, p, h, w, lean=0, seed=1, face=False):
    q = add(p, lean, -h); c.limb(add(p, 0, -w * .6), q, w, w * .72, WEB, 'rot', w * .25); r = R(seed)
    for i in range(7): y = -h * (i + .5) / 7; c.line(add(p, -w * 1.1, y + 2), add(p, w * 1.1 + lean * .3, y - 2), WEB[1 if i % 2 else 4], on=True)
    if face: skull_at(c, add(q, 1, 3), w * .5)
def c_aranas(c):
    for x, h in ((-30, 60), (30, 66), (-12, 70), (16, 71)): c.line((x * .4, -30), (x, -h), WEB[2]); c.line((x * .9, -4), (x, -h), WEB[1])
    c.limb((-26, 0), (-22, -52), 5, 2.6, hx('120f18 262232 3a3648 545066 787490'), 'rot'); c.limb((27, 0), (20, -58), 5.5, 2.4, hx('120f18 262232 3a3648 545066 787490'), 'rot')
    for i in range(9): y = -12 - i * 5.2; w = 20 - abs(i - 4) * 1.6; m = (0, y + 4 + i * .2); c.line((-w, y), m, WEB[3 if i % 2 else 2]); c.line(m, (w, y - 2), WEB[3 if i % 2 else 2])
    [c.line((0, -30), at((0, -30), i * pi / 5, 30 if i % 5 else 22), WEB[4]) for i in range(10)]
    cocoon(c, (-10, 0), 25, 6.5, 2, 2, True); cocoon(c, (11, 1), 17, 6, -1, 3); [c.ball((x, y), 3.8, 4.8, EGG, 'rot') for x, y in ((-1, -3), (3, -1), (-3, 0), (20, 0), (24, -1))]
def c_cristal(c):
    for x, a, L, w in ((-20, -2.0, 34, 5), (18, -1.12, 38, 5.5), (-9, -1.78, 50, 6), (10, -1.38, 56, 7), (0, -1.55, 66, 7), (-27, -2.35, 20, 4), (28, -.8, 22, 4)):
        b = (x, 0); t = at(b, a, L); s = a + pi / 2; m = at(b, a, L * .82); c.poly([at(b, s, -w), at(m, s, -w), t, at(m, s, w), at(b, s, w)], CRYS, 2); c.poly([at(b, s, -w), at(m, s, -w), t, at(b, s, -w * .1)], CRYS, 3, False); c.line(at(b, s, -w * .1), t, CRYS[4]); c.dots([add(t, -1, 3), add(t, 0, 5)], (255, 255, 255), True)
    for i in range(5): c.line((-22, -30 - i * 4), (0, -22 - i * 5), WEB[2]); c.line((0, -22 - i * 5), (24, -32 - i * 3), WEB[2])
    [c.rock((x, 0), 6, 4, x + 50, ROCK) for x in (-24, -8, 9, 24)]
def shroom(c, p, h, w, cap, lean=0, glow=True, seed=1):
    q = add(p, lean, -h); c.limb(p, q, w * .28, w * .2, STEM, '', 0); 
    if w > 5: c.poly([add(q, -w * .62, 1), add(q, w * .62, 1), add(q, w * .25, w * .3), add(q, -w * .25, w * .3)], STEM, 1)
    c.ball(add(q, 0, -w * .12), w, w * .56, cap, 'wet'); r = R(seed); P = [add(q, r.uniform(-w * .7, w * .7), -w * r.uniform(.05, .45)) for _ in range(int(w * .8))]; c.dots([z for z in P if c.has(z)], cap[4], glow)
def c_hongos(c):
    shroom(c, (-3, 0), 48, 25, CAPT, 2, seed=3); shroom(c, (-24, 1), 24, 11, CAPR, -3, seed=5); shroom(c, (22, 1), 30, 13, CAPT, 4, seed=8); shroom(c, (12, 2), 13, 7, CAPR, 1, seed=6); shroom(c, (-12, 2), 11, 6, CAPT, -1, seed=9)
    for x, l in ((-18, 14), (-9, 20), (4, 24), (14, 17)): c.line((x, -47), (x + 1, -47 + l), CAPT[2]); c.dots([(x + 1, -46 + l)], CAPT[4], True)
    [c.limb((x, 0), (x * 1.5, 3), 2.2, .8, WOOD, 'rot') for x in (-14, -5, 9, 20)]
def c_tuneles(c):
    c.ball((0, -12), 35, 26, DIRT, 'rot'); [c.rock((x, y), a, a * .75, i + 3, DIRT) for i, (x, y, a) in enumerate(((-26, -6, 9), (26, -5, 10), (-17, -26, 8), (15, -28, 9), (0, -34, 8), (-31, 0, 6), (32, 1, 6)))]
    c.ball((0, -9), 16, 15, (K, K, (20, 13, 14), (28, 18, 16), (36, 24, 20)), line=False); c.ball((0, -5), 12, 10, (K,) * 5, line=False); [c.spike((x, -23 + abs(x) * .45), 1.4 + x * .02, 7, 1.2, WOOD, .5) for x in (-11, -5, 2, 9)]; c.ball((0, 3), 19, 4, DIRT, 'rot'); skull_at(c, (-15, 0), 3.5); c.dots([(-3, -9), (3, -9)], (255, 200, 60), True)
def c_hielo(c):
    c.limb((0, -2), (0, -38), 15, 11, ICE, '', 3); c.dark = .25; m = hx('283a54 3a5a7a 527a9c 76a0c0 a0c4dc'); c.limb((0, -8), (0, -24), 5, 6, m); c.ball((0, -31), 4.4, 4.6, m); c.limb((-5, -22), (-9, -12), 2, 1.6, m); c.limb((5, -22), (9, -31), 2, 1.6, m); c.dark = 0
    for x, a, L, w in ((-19, -1.9, 34, 6), (20, -1.25, 40, 6.5), (-28, -2.2, 20, 4.5), (29, -.95, 22, 4.5), (-11, -1.7, 20, 4), (12, -1.4, 18, 4)): b = (x, 1); s = a + pi / 2; t = at(b, a, L); c.poly([at(b, s, -w), t, at(b, s, w)], ICE, 2); c.poly([at(b, s, -w), t, at(b, s, -w * .1)], ICE, 4, False)
    [c.line((-9 + i * 3, -44 + i), (-6 + i * 3, -12 + i), ICE[4], on=True) for i in (0, 1)]; c.ball((0, 3), 28, 3.5, hx('6c9cc4 a0cce4 c8e8f6 e8f8fe ffffff'), 'rot')
def c_igneo(c):
    for i, (x, y, a) in enumerate(((-20, -8, 14), (20, -8, 15), (0, -14, 17), (-9, -28, 13), (10, -30, 13), (0, -42, 11), (0, -52, 8))): c.rock((x, y), a, a * .85, i + 30, BASALT)
    c.ball((0, -55), 7, 3, MAGMA, line=False); 
    for i, (a, b) in enumerate((((0, -54), (-6, -28)), ((-6, -28), (-15, 0)), ((2, -54), (9, -26)), ((9, -26), (7, 0)), ((9, -26), (22, -2)))): c.crack(a, b, MAGMA, i, 1.6); c.crack(add(a, 1, 0), add(b, 1, 0), MAGMA, i, 1.6)
    c.dots([(-3, -62), (4, -66), (0, -70), (7, -60)], MAGMA[3], True); [c.ball((x, 2), 7, 2.4, MAGMA, line=False) for x in (-16, 7, 23)]
def c_manada(c):
    for i, (x, y, a) in enumerate(((-24, -10, 15), (24, -10, 15), (0, -30, 16), (-14, -28, 13), (15, -28, 13), (0, -42, 11))): c.rock((x, y), a, a * .8, i + 12, ROCK)
    c.ball((0, -9), 14, 14, (K,) * 5, line=False); c.dots([(-5, -12), (-3, -12), (4, -9), (6, -9)], (255, 214, 70), True); c.ball((0, 1), 17, 4.5, HIDE, 'fur'); 
    c.limb((27, 0), (30, -46), 1.4, 1.2, WOOD); skull_at(c, (30, -47), 5); c.spike((26, -50), -2.4, 7, 1.4, BONEC, .8); c.spike((34, -50), -.7, 7, 1.4, BONEC, -.8); [c.limb((-20 + i * 4, 2), (-22 + i * 5, -9 + i), 1.1, .8, BONEC, 'bone') for i in range(4)]; [c.ball((x, y), 4, 2, MOSS, line=False) for x, y in ((-20, -22), (12, -39), (22, -21))]
def c_nido(c):
    r = R(3); T = hx('2c1c0a 5a3e18 8a6428 b88e42 e2be6e')
    c.ball((0, -9), 31, 14, T, 'fur'); c.ball((0, -15), 24, 8, hx('140c06 2c1c0c 4a3014 6a4a22 8c6836'), line=False)
    for x, y, a in ((-11, -18, 7), (2, -21, 8), (13, -17, 7), (-2, -14, 6.4)): c.ball((x, y), a * .8, a * 1.05, EGG, 'rot'); c.dots([(x + 1, y - 2), (x + 2, y), (x - 2, y + 2), (x, y + 3)], EGG[1])
    for i in range(46): g = r.uniform(-.1, pi + .1); p = (cos(g) * r.uniform(22, 32), -6 + sin(g) * r.uniform(-2, 8)); c.limb(p, at(p, r.uniform(-.7, .7) + (pi if r.random() < .5 else 0), r.uniform(6, 14)), .9, .6, T, line=False)
    [c.spike((x, -10), a, 14, 1.4, WOOD, b) for x, a, b in ((-29, -2, .5), (29, -1.1, -.5), (-24, -1.8, .3), (25, -1.4, -.3))]
def c_osario(c):
    r = R(6); c.ball((0, -6), 32, 11, hx('1c1812 40382c 6a5e48 948668 bcae8c'), 'bone')
    for i in range(34): p = (r.uniform(-30, 30), r.uniform(-12, 2)); g = r.uniform(-.8, .8); c.limb(p, at(p, g, r.uniform(6, 11)), 1.2, 1, BONEC, 'bone')
    n = 0
    for y, w in ((-8, 26), (-17, 19), (-26, 12), (-35, 5)):
        for x in np.arange(-w, w + 1, 8.6): n += 1; skull_at(c, (x + r.uniform(-1, 1), y + r.uniform(-1, 1)), 4.6, g=GREENF[3] if n % 4 == 0 else None)
    skull_at(c, (0, -47), 7.5, g=GREENF[4]); c.spike((-6, -51), -2.3, 11, 2, BONEC, .9); c.spike((6, -51), -.85, 11, 2, BONEC, -.9); [c.limb((x, 2), (x * 1.05, -34), 1.4, 1.1, BONEC, 'bone') or c.ball((x * 1.05, -36), 3, 4, GREENF, line=False) for x in (-31, 31)]
def c_campamento(c):
    c.poly([(-34, 2), (-13, -50), (-8, -50), (10, 2)], HIDE, 2, tex='rot'); c.poly([(-34, 2), (-13, -50), (-16, 2)], HIDE, 3, False); c.poly([(-17, 2), (-11, -28), (-5, 2)], (K,) * 5, 2, False); [c.limb((-11, -46), (-11 + x, -60), 1.1, .9, WOOD) for x in (-6, 0, 6)]; [c.line((-28 + i * 7, -10 - i * 7), (-24 + i * 7, -4 - i * 7), RED[3], on=True) for i in range(4)]
    c.limb((26, 1), (26, -56), 1.6, 1.3, WOOD); c.poly([(27, -54), (39, -50), (36, -40), (39, -30), (27, -32)], RED, 2); skull_at(c, (32, -44), 3.2); skull_at(c, (26, -58), 4)
    [c.limb((16 + x, 2), (16 - x * .4, -3), 1.8, 1.4, WOOD) for x in (-8, -3, 4, 9)]; [c.spike((16 + x, -2), -pi / 2 + x * .03, 9 - abs(x), 2.4, MAGMA) for x in (-5, 0, 5, -2, 3)]; c.limb((8, 1), (9, -18), 1, 1, WOOD); c.limb((24, 1), (23, -18), 1, 1, WOOD); c.limb((8, -18), (24, -18), 1, 1, WOOD); c.ball((16, -11), 6.5, 5, IRON, 'metal'); c.ball((16, -14.5), 5, 1.6, MOSS, line=False)
def c_sangre(c):
    c.ball((0, -22), 22, 25, FLESH, 'wet'); c.ball((-13, -8), 15, 12, FLESH, 'wet'); c.ball((15, -8), 14, 12, FLESH, 'wet'); c.ball((0, -46), 9, 8, FLESH, 'wet')
    c.poly([(0, -42), (7, -24), (4, -6), (0, -2), (-4, -6), (-7, -24)], (K, (40, 2, 8), (70, 6, 14), (100, 10, 20), (130, 20, 28)), 2); [c.spike((-6 + abs(i - 3) * 1.1, -34 + i * 5), .2, 6, 1.2, BONEC) or c.spike((6 - abs(i - 3) * 1.1, -34 + i * 5), pi - .2, 6, 1.2, BONEC) for i in range(6)]
    for i, (x, y) in enumerate(((-13, -30), (14, -32), (-20, -12), (20, -10), (0, -48))): c.eye((x, y), ((90, 20, 10), (200, 120, 30), (250, 200, 60), (255, 240, 150)), 3.4)
    for x, a in ((-22, -2.2), (22, -.95), (-12, -1.9), (12, -1.2)): c.spike((x, -18), a, 26, 3, FLESH, .9 if x < 0 else -.9)
    [c.limb((x, -4), (x * 1.35, 3), 3, 1.2, FLESH, 'wet') for x in (-22, -9, 8, 23)]
def c_ruinas(c):
    c.poly([(-32, 2), (32, 2), (28, -5), (-28, -5)], STONE, 2); c.poly([(-27, -5), (27, -5), (24, -10), (-24, -10)], STONE, 3); [c.limb((x, -10), (x, -h), 4.4, 4, STONE) or [c.line((x + k, -11), (x + k, -h), STONE[1], on=True) for k in (-1.5, 1.5)] for x, h in ((-21, 54), (21, 30))]; c.poly([(-28, -54), (-13, -54), (-15, -59), (-26, -59)], STONE, 3)
    c.limb((0, -10), (0, -30), 8, 9, STONE); c.ball((0, -41), 7.5, 8, STONE); c.poly([(-9, -46), (9, -46), (6, -53), (0, -57), (-6, -53)], STONE, 2); c.dots([(-3, -41), (3, -41), (-3, -40), (3, -40)], (150, 235, 255), True); c.limb((-9, -26), (-3, -16), 3, 2.6, STONE); c.limb((9, -26), (3, -16), 3, 2.6, STONE); c.limb((0, -34), (0, -11), 1.6, 1.1, IRON, 'metal'); c.crack((5, -44), (-3, -20), (STONE[0],) * 5, 4)
    c.rock((29, -1), 7, 5, 4, STONE); [c.ball((x, y), 5, 2.2, MOSS, line=False) for x, y in ((-20, -58), (-6, -29), (22, -29), (13, -8))]; [c.line((x, -28), (x + 1, -20), MOSS[2]) for x in (-9, -5)]
def c_pantano(c):
    T = hx('14100a 2c2416 463a24 645438 8a7650'); c.limb((-4, 0), (0, -40), 12, 7, T, 'rot'); [c.limb((0, -38), at((0, -38), a, L), 4, 1.2, T, 'rot') for a, L in ((-2.5, 26), (-.7, 28), (-1.7, 24), (-1.2, 30))]; [c.limb((x * .4, -5), (x, 3), 4, 1.2, T, 'rot') for x in (-28, -14, 12, 27)]; c.ball((-1, -16), 5, 7, (K,) * 5, line=False); c.dots([(-3, -17), (1, -17)], (200, 255, 90), True)
    for x, y, l in ((-20, -50, 18), (-12, -56, 14), (12, -58, 20), (20, -52, 22), (6, -62, 12)): c.line((x, y), (x, y + l), MOSS[2]); c.line((x + 1, y), (x + 1, y + l - 4), MOSS[3])
    for x in (-31, -27, 26, 30, 34): c.line((x, 2), (x + 1, -22), REED[2]); c.limb((x + 1, -22), (x + 1, -16), 1.5, 1.5, WOOD)
    c.ball((18, 1), 8, 3, REED); c.ball((-20, 2), 7, 2.6, REED)
def c_infernal(c):
    c.poly([(-26, 2), (26, 2), (21, -9), (-21, -9)], BASALT, 2); c.poly([(-17, -9), (17, -9), (20, -20), (-20, -20)], BASALT, 3); c.crack((-15, -14), (15, -14), MAGMA, 3, 1); [c.spike((x, -3), a, 40, 4, BASALT, b) for x, a, b in ((-27, -1.95, 1), (27, -1.2, -1))]; skull_at(c, (0, -30), 9, g=MAGMA[4]); c.spike((-8, -35), -2.5, 17, 3, BONEC, 1.4); c.spike((8, -35), -.65, 17, 3, BONEC, -1.4)
    [c.spike((x, -39), -pi / 2 + x * .02, 17 - abs(x) * .8, 3, MAGMA) for x in (-6, 6, -3, 3, 0)]; [c.limb((x, -20), (x, -25), 1.6, 1.6, BONEC) or c.ball((x, -28), 1.5, 2.6, MAGMA, line=False) for x in (-16, 16)]; [c.dots([(x, -8), (x, -6), (x, -4)], RED[3]) for x in (-10, 3, 9)]
HEARTS = dict(aranas=c_aranas, cristal=c_cristal, hongos=c_hongos, tuneles=c_tuneles, hielo=c_hielo, igneo=c_igneo, manada=c_manada, nido=c_nido, osario=c_osario, campamento=c_campamento, sangre=c_sangre, ruinas=c_ruinas, pantano=c_pantano, infernal=c_infernal)

# ---------------------------------------------------------------- the things around it: 32 x 40, foot 4; the first one can be searched
def crystal(c, p, a, L, w, col): s = a + pi / 2; t = at(p, a, L); c.poly([at(p, s, -w), at(at(p, a, L * .75), s, -w), t, at(at(p, a, L * .75), s, w), at(p, s, w)], col, 2); c.line(p, t, col[4])
def bones_heap(c, k): r = R(k); c.ball((0, -1), 10, 4, BONEC, 'bone'); [c.limb((x, -2), at((x, -2), r.uniform(-2.6, -.5), 8), 1.2, 1, BONEC, 'bone') for x in (-7, -3, 2, 6)]; skull_at(c, (1, -6), 4.2)
def jar(c, col=DIRT): c.ball((0, -7), 7.5, 7.5, col); c.limb((0, -13), (0, -16), 4, 4.6, col); c.ball((0, -17), 3.6, 1.2, (K,) * 5, line=False)
def pack(c): c.limb((-6, -4), (6, -4), 5, 5, HIDE); c.limb((-6, -10), (6, -10), 3, 3, RED); c.line((-3, -14), (-3, 0), GOLD[3], on=True); c.line((3, -14), (3, 0), GOLD[3], on=True)
def eggs(c, k, col=EGG): c.ball((0, 0), 10, 3, DIRT, 'fur'); [c.ball((x, y), 3.8, 5, col, 'rot') or c.dots([(x + 1, y - 1), (x - 1, y + 1)], col[1]) for x, y in ((-5, -4), (5, -4), (0, -6))[:k]]
def chest(c, col=WOOD): c.poly([(-9, 1), (9, 1), (9, -7), (-9, -7)], col, 2); c.poly([(-9, -7), (9, -7), (7, -13), (-7, -13)], col, 3); c.line((-9, -7), (9, -7), GOLD[3]); c.dots([(0, -6), (0, -5), (-1, -6)], GOLD[4]); [c.line((x, 0), (x, -12), IRON[2], on=True) for x in (-6, 6)]
def fire_pot(c, col): c.limb((0, 1), (0, -10), 2.4, 1.6, IRON); c.poly([(-7, -16), (7, -16), (4, -10), (-4, -10)], IRON, 2); [c.spike((x, -15), -pi / 2, 12 - abs(x) * 1.4, 2.6, col) for x in (-4, 4, 0)]
THINGS = dict(
    aranas=[lambda c: cocoon(c, (0, 0), 24, 6.4, 1, 1, True), lambda c: cocoon(c, (0, 0), 16, 6, -1, 4), lambda c: eggs(c, 3), lambda c: (cocoon(c, (-5, 0), 13, 4.4, 0, 5), cocoon(c, (5, 1), 18, 4.8, 1, 6)), lambda c: eggs(c, 2, WEB), lambda c: ([c.line((0, -30), (x, 1), WEB[2]) for x in (-11, -5, 5, 11)], cocoon(c, (0, -8), 13, 4, 0, 7)), lambda c: bones_heap(c, 2)],
    cristal=[lambda c: (c.rock((0, -7), 11, 9, 3, ROCK), c.ball((1, -7), 6, 5.4, CRYS, line=False), c.dots([(0, -9), (3, -6), (-2, -5)], CRYS[4], True)), lambda c: [crystal(c, (x, 1), a, L, 3, CRYS) for x, a, L in ((-6, -1.9, 17), (6, -1.2, 19), (0, -1.55, 28))], lambda c: eggs(c, 3, CRYS), lambda c: [crystal(c, (x, 1), a, L, 2.6, ICE) for x, a, L in ((-4, -1.8, 20), (4, -1.3, 15))], lambda c: cocoon(c, (0, 0), 18, 6, 0, 9), lambda c: [crystal(c, (x, 1), a, L, 3.4, CRYS) for x, a, L in ((-3, -1.7, 24), (6, -1, 14))], lambda c: (c.rock((0, -4), 10, 6, 8, ROCK), crystal(c, (2, -7), -1.4, 14, 2.4, CRYS))],
    hongos=[lambda c: (c.limb((-9, -4), (8, -5), 5.5, 5, WOOD, 'rot'), c.ball((9, -5), 3.4, 4, (K,) * 5, line=False), shroom(c, (-4, -8), 7, 5, CAPT), shroom(c, (3, -8), 4, 3.6, CAPR)), lambda c: (shroom(c, (0, 1), 18, 9, CAPR, 1, seed=2), shroom(c, (8, 2), 8, 5, CAPR, 1, seed=3)), lambda c: (shroom(c, (-3, 1), 24, 9, CAPT, -2, seed=4), shroom(c, (7, 1), 12, 6, CAPT, 2, seed=5)), lambda c: (c.ball((0, -6), 9, 7.5, STEM, 'rot'), c.dots([(x, y) for x, y in ((-3, -9), (2, -10), (4, -6), (-5, -5), (0, -5))], CAPT[3], True)), lambda c: [shroom(c, (x, 1), h, w, CAPT, 0, seed=x + 20) for x, h, w in ((-8, 7, 4), (0, 13, 5), (8, 9, 4.4))], lambda c: (shroom(c, (0, 1), 27, 7, CAPR, 3, seed=7)), lambda c: ([c.limb((x, 1), (x * .3, -12), 2, 1, WOOD, 'rot') for x in (-9, -3, 4, 10)], shroom(c, (0, -10), 9, 7, CAPT, seed=8))],
    tuneles=[pack, lambda c: (c.ball((0, -3), 12, 7, DIRT, 'rot'), c.ball((0, -4), 5.5, 4, (K,) * 5, line=False)), lambda c: (c.ball((0, -3), 11, 6.5, DIRT, 'rot'), c.rock((-3, -7), 5, 4, 2, ROCK)), lambda c: bones_heap(c, 5), lambda c: (c.limb((-8, 1), (-8, -24), 2, 2, WOOD), c.limb((8, 1), (8, -24), 2, 2, WOOD), c.limb((-11, -25), (11, -26), 2.2, 2.2, WOOD)), lambda c: (c.rock((0, -6), 9, 7, 6, ROCK), c.dots([(-3, -7), (2, -9), (4, -5), (-1, -4)], GOLD[3], True)), lambda c: [c.spike((x, 1), -pi / 2 + x * .04, 16, 2, WOOD, .8) for x in (-7, 0, 6)]],
    hielo=[lambda c: (c.limb((0, -3), (0, -22), 8.4, 7, ICE), c.limb((0, -5), (0, -15), 3.4, 3.6, HIDE, line=False), c.ball((0, -20), 3, 3, BONEC, line=False), c.line((-5, -26), (-5, -6), ICE[4], on=True)), lambda c: [crystal(c, (x, 1), a, L, 3.4, ICE) for x, a, L in ((-6, -1.9, 16), (7, -1.2, 18), (0, -1.55, 30))], lambda c: (c.ball((0, -3), 12, 6.5, hx('6c9cc4 a0cce4 c8e8f6 e8f8fe ffffff'), 'rot'), bone_small(c, .4)), lambda c: [c.poly([(x - 3, 1), (x, -h), (x + 3, 1)], ICE, 3) for x, h in ((-8, 13), (0, 25), (8, 16))], lambda c: (c.rock((0, -6), 9, 8, 7, ICE)), lambda c: [crystal(c, (x, 1), a, L, 3, ICE) for x, a, L in ((-4, -1.75, 24), (5, -1.1, 14))], lambda c: (bones_heap(c, 7), c.poly([(4, 1), (8, -16), (11, 1)], ICE, 3))],
    igneo=[lambda c: (c.limb((-8, -4), (8, -4), 4.6, 4.6, BASALT), skull_at(c, (0, -9), 4.6, BASALT, MAGMA[4]), c.crack((-9, -4), (9, -4), MAGMA, 4, 1)), lambda c: (c.rock((0, -7), 10, 9, 2, BASALT), c.crack((-7, -11), (7, -2), MAGMA, 1), c.crack((2, -14), (-3, 0), MAGMA, 7)), lambda c: (c.poly([(-9, 1), (-3, -20), (3, -20), (9, 1)], BASALT, 2), c.ball((0, -20), 3.4, 1.8, MAGMA, line=False), c.crack((0, -19), (4, 0), MAGMA, 3), c.dots([(-1, -26), (2, -29)], MAGMA[3], True)), lambda c: (c.limb((0, 1), (1, -22), 3, 1.4, BASALT, 'rot'), [c.limb((1, -14 - i * 4), (9 if i % 2 else -8, -20 - i * 4), 1.2, .6, BASALT) for i in range(3)], c.dots([(8, -24), (-8, -20), (1, -23)], MAGMA[3], True)), lambda c: [c.spike((x, 1), a, L, 3.4, BASALT) for x, a, L in ((-5, -1.8, 18), (4, -1.4, 26))], lambda c: fire_pot(c, MAGMA), lambda c: (c.ball((0, -1), 11, 4, BASALT, 'rot'), c.ball((0, -2), 7, 2.2, MAGMA, line=False))],
    manada=[lambda c: (c.limb((-9, -4), (8, -3), 4.6, 3.6, HIDE, 'fur'), c.limb((-7, -2), (-11, 2), 1.4, 1, HIDE), c.limb((4, -2), (8, 2), 1.4, 1, HIDE), [c.limb((x, -8), (x + 1, -2), .8, .8, BONEC, line=False) for x in (-4, -1, 2)]), lambda c: bones_heap(c, 9), lambda c: (c.ball((0, -2), 11, 4.5, HIDE, 'fur')), lambda c: (c.limb((0, 1), (0, -20), 1.4, 1.2, WOOD), skull_at(c, (0, -21), 4.4), c.spike((-4, -24), -2.4, 6, 1.2, BONEC, .7), c.spike((4, -24), -.7, 6, 1.2, BONEC, -.7)), lambda c: (c.rock((0, -7), 10, 8, 12, ROCK), [c.line((-5 + i * 3, -11), (-3 + i * 3, -3), ROCK[4]) for i in range(3)]), lambda c: [c.spike((x, 1), -pi / 2 + x * .06, 16, 1.6, WOOD, 1) for x in (-8, -3, 3, 8)], lambda c: (c.ball((0, -5), 9, 6, MOSS, 'fur'), c.dots([(-3, -7), (3, -5)], RED[3]))],
    nido=[lambda c: (c.limb((0, 1), (0, -12), 7, 6, WOOD, 'rot'), c.ball((0, -13), 5, 2, (K,) * 5, line=False), c.dots([(-1, -13), (2, -12)], GOLD[4], True)), lambda c: eggs(c, 3), lambda c: [c.ball((x, y), 4.3, 4, HONEY) or c.ball((x, y), 2, 1.8, (HONEY[0],) * 5, line=False) for x, y in ((-7, -4), (0, -4), (7, -4), (-3.5, -10), (3.5, -10), (0, -16))], lambda c: eggs(c, 1), lambda c: (c.ball((0, -2), 11, 4, hx('2c1c0a 5a3e18 8a6428 b88e42 e2be6e'), 'fur'), [c.limb((x, -2), at((x, -2), -.8 - x * .05, 10), .9, .6, WOOD) for x in (-6, 0, 5)]), lambda c: (c.ball((0, 0), 9, 3, DIRT, 'fur'), c.poly([(-5, -1), (-6, -7), (-3, -5), (-1, -9), (1, -5), (4, -8), (5, -1), (0, 1)], EGG, 2), c.ball((0, -3), 2.6, 1.6, HONEY, line=False), c.poly([(7, 1), (6, -3), (10, -2)], EGG, 3)), lambda c: (c.limb((0, 1), (0, -14), 1.4, 1, REED), [c.ball((x, y), 4.6, 2.4, REED) for x, y in ((-5, -10), (5, -14), (0, -19))])],
    osario=[lambda c: (c.poly([(-10, 2), (10, 2), (8, -6), (-8, -6)], STONE, 2), c.poly([(-11, -6), (6, -9), (7, -12), (-10, -9)], STONE, 3), c.dots([(4, -5), (5, -5)], GREENF[3], True)), lambda c: bones_heap(c, 3), lambda c: (c.poly([(-6, 1), (6, 1), (6, -14), (3, -18), (-3, -18), (-6, -14)], STONE, 2), c.line((-2, -12), (3, -12), STONE[0]), c.line((0, -15), (0, -6), STONE[0])), lambda c: (c.limb((-1, 1), (1, -19), 1.6, 1.4, WOOD), c.limb((-6, -13), (7, -12), 1.4, 1.2, WOOD)), lambda c: [skull_at(c, (x, y), 4.4, g=GREENF[3] if y < -9 else None) for x, y in ((-5, -4), (5, -4), (0, -11))], lambda c: (c.limb((0, 1), (0, -16), 1.8, 1.4, BONEC, 'bone'), [c.spike((0, -17), -pi / 2 + a, 9 - abs(a) * 4, 2.4, GREENF) for a in (-.5, .5, 0)]), lambda c: (c.ball((0, 0), 9, 3.4, DIRT, 'rot'), c.limb((0, -1), (1, -11), 1.5, 1.3, BONEC), [c.limb((1, -11), (1 + x, -16 + abs(x) * .5), .8, .6, BONEC, line=False) for x in (-4, -1.4, 1.4, 4)])],
    campamento=[chest, lambda c: (jar(c, WOOD), c.line((-7, -9), (7, -9), IRON[3], on=True), c.line((-7, -4), (7, -4), IRON[3], on=True)), lambda c: (c.poly([(-8, 1), (8, 1), (8, -14), (-8, -14)], WOOD, 2), c.line((-8, -14), (8, 1), WOOD[4]), c.line((8, -14), (-8, 1), WOOD[1])), lambda c: (c.limb((-10, 1), (10, 1), 1.4, 1.4, WOOD), [c.limb((x, 1), (x + 3, -20), 1.1, .9, WOOD) or c.poly([(x + 1.4, -19), (x + 3.4, -26), (x + 5, -19)], IRON, 3) for x in (-8, -1, 5)]), lambda c: (c.limb((0, 1), (0, -28), 1.4, 1.2, WOOD), c.poly([(1, -28), (12, -25), (8, -20), (12, -14), (1, -16)], RED, 2)), lambda c: ([c.limb((-9, -2 - y), (9, -2 - y), 3, 3, WOOD) for y in (0, 6)], c.ball((9, -2), 2, 2, WOOD), c.ball((9, -8), 2, 2, WOOD)), lambda c: fire_pot(c, MAGMA)],
    sangre=[lambda c: (c.ball((0, -9), 9, 10, FLESH, 'wet'), c.line((0, -18), (0, -2), BONEC[3]), [c.dots([(x, y) for x in (-2, 2)], BONEC[4]) for y in (-14, -10, -6)]), lambda c: (c.limb((0, 1), (0, -12), 3.4, 2, FLESH, 'wet'), c.eye((0, -17), ((90, 20, 10), (200, 120, 30), (250, 200, 60), (255, 240, 150)), 5)), lambda c: [c.ball((x, y), 5, 5, FLESH, 'wet') for x, y in ((-6, -4), (6, -4), (0, -10))], lambda c: [c.spike((x, 1), a, 22, 3, FLESH, b) for x, a, b in ((-6, -1.9, 1), (5, -1.2, -1.2), (0, -1.6, .5))], lambda c: (c.limb((-8, 1), (-5, -18), 1.6, 1.2, BONEC), c.limb((8, 1), (5, -18), 1.6, 1.2, BONEC), c.ball((0, -9), 5, 7, RED, 'wet')), lambda c: bones_heap(c, 11), lambda c: (c.ball((0, -2), 11, 5, FLESH, 'wet'), c.poly([(-6, -4), (0, -7), (6, -4), (0, -1)], (K,) * 5, 2), [c.spike((x, -5), pi / 2, 3, .9, BONEC) for x in (-3, 0, 3)])],
    ruinas=[lambda c: (jar(c, STONE), c.dots([(-1, -17), (1, -17)], GOLD[4], True)), lambda c: (c.poly([(-7, 1), (7, 1), (7, -3), (-7, -3)], STONE, 3), c.limb((0, -4), (0, -20), 4.4, 4, STONE), c.line((-2, -20), (-2, -4), STONE[1])), lambda c: (c.limb((-8, -4), (9, -3), 4.6, 4.4, STONE), c.line((-8, -5), (9, -5), STONE[1], on=True)), lambda c: (c.ball((0, -6), 7.5, 7, STONE), c.poly([(-8, -9), (8, -9), (5, -15), (-5, -15)], STONE, 2), c.dots([(-3, -6), (3, -6)], (150, 235, 255), True)), lambda c: (c.poly([(-6, 1), (6, 1), (5, -22), (-3, -25)], STONE, 2), [c.line((-3, -20 + i * 4), (3, -20 + i * 4), (150, 235, 255) if i % 2 else STONE[0], i % 2 == 1) for i in range(5)]), lambda c: jar(c), lambda c: (c.rock((-4, -4), 7, 5, 3, STONE), c.rock((6, -2), 5, 4, 5, STONE), c.ball((-4, -8), 4, 1.6, MOSS, line=False))],
    pantano=[lambda c: (c.poly([(-10, 1), (10, 1), (12, -6), (-12, -6)], WOOD, 2), c.line((-11, -5), (11, -5), WOOD[4]), c.ball((2, -7), 5, 2.6, HIDE)), lambda c: [c.line((x, 1), (x + 1, -20 - x % 3 * 3), REED[2]) or c.limb((x + 1, -20 - x % 3 * 3), (x + 1, -14 - x % 3 * 3), 1.5, 1.5, WOOD) for x in (-7, -3, 2, 6)], lambda c: [c.ball((x, y), 3.4, 3.4, REED, 'wet') or c.dots([(x, y)], K) for x, y in ((-6, -2), (0, -3), (6, -2), (-3, -7), (3, -7))], lambda c: (c.limb((0, 1), (0, -11), 7, 6, hx('14100a 2c2416 463a24 645438 8a7650'), 'rot'), c.ball((0, -12), 5.4, 2, WOOD), c.ball((-3, -8), 3, 1.5, MOSS, line=False)), lambda c: (c.ball((0, -1), 10, 3.6, REED), c.ball((2, -5), 3, 3, CAPR), c.dots([(2, -6)], GOLD[4], True)), lambda c: (c.limb((-10, -3), (10, -2), 3, 2.4, hx('14100a 2c2416 463a24 645438 8a7650'), 'rot'), shroom(c, (-3, -5), 5, 3.4, CAPR), shroom(c, (3, -5), 7, 4, CAPT)), lambda c: bones_heap(c, 13)],
    infernal=[lambda c: chest(c, BASALT), lambda c: fire_pot(c, MAGMA), lambda c: (c.poly([(-5, 1), (5, 1), (3, -24), (0, -29), (-3, -24)], BASALT, 2), c.crack((0, -26), (0, 0), MAGMA, 5, 1)), lambda c: (c.limb((0, 1), (0, -20), 1.4, 1.2, IRON), skull_at(c, (0, -23), 4.6, g=MAGMA[4]), c.spike((-4, -26), -2.3, 6, 1.3, RED, .8), c.spike((4, -26), -.8, 6, 1.3, RED, -.8)), lambda c: ([c.limb((x, 1), (x, -h), 1.8, 1.8, BONEC) or c.ball((x, -h - 3), 1.6, 3, MAGMA, line=False) for x, h in ((-6, 6), (0, 11), (6, 8))]), lambda c: [c.spike((x, 1), a, L, 3, BASALT, b) for x, a, L, b in ((-6, -1.9, 20, .8), (6, -1.2, 24, -.8))], lambda c: ([c.limb((x, 0), (x, -18), .9, .9, IRON) for x in (-8, -4, 0, 4, 8)], c.limb((-9, -18), (9, -18), 1.3, 1.3, IRON), c.limb((-9, 0), (9, 0), 1.3, 1.3, IRON), skull_at(c, (0, -4), 3.4))],
)
def thing(draw):
    c = Cv(56, 14); draw(c); return crop(c.done(), 40, 14, 4).crop((12, 0, 44, 40))

if __name__ == '__main__':
    save('Suelo/hielo', [ice(i) for i in range(3)]); save('Suelo/tela', [web(i) for i in range(3)]); save('Suelo/fuego', [fire(i) for i in range(6)]); save('Suelo/veneno', [venom(i) for i in range(6)]); save('Suelo/esporas', [spores(i) for i in range(6)]); save('Suelo/agujero', [hole(i) for i in range(2)])
    for n, d, k in (('hacha', axe, 8), ('hueso', bone, 6), ('lanza', spear, 1), ('tridente', trident, 1), ('sable', sable, 8), ('disco', disc, 6), ('roca', rockb, 4), ('nieve', snow, 2), ('brasa', ember, 4), ('barril', barrel, 6), ('flecha', arrow, 1), ('telabola', webball, 4), ('carambano', icicle, 1)): save('Suelo/' + n, small(d, k))
    for n, d, k in (('huevo', egg, 3), ('brote', sprout, 2), ('celda', cell_, 2), ('tumba', grave, 1), ('circulo', circle, 1)): save('Suelo/' + n, small(d, k, 24, 5))
    save('Suelo/sombra', shadow())
    for t in HEARTS: save(f'Guaridas/{t}_suelo', [FLOORS[t]()]); save(f'Guaridas/{t}_centro', [H(HEARTS[t])]); save(f'Guaridas/{t}_cosa', [thing(d) for d in THINGS[t]])
    print('ok', len(HEARTS))
