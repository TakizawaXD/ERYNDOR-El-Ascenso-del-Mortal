"""Everything that stands, floats or falls in the Void (2026-12-25), with the drawing engine of the bestiary.
  python void_art.py [--hoja out.png] [out folder]   -> Resources/VoidFx/<name>.png (square frames in a row) and Resources/Icons2/<material>.png"""
import os, sys, uuid
import numpy as np
from math import sin, cos, pi
from PIL import Image, ImageDraw
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); sys.path.insert(0, os.path.join(ROOT, 'Tools', 'CharAnim'))
from bestias import *
from vacio import NOC, ESP, ABI, BARK, SANG, LUZ, CEN, halo, stars
VERD = R('08201C 124A40 28907A 70E0BC D8FFF0'); AGUA = R('0A1830 16345E 2E64A0 70B4F0 E0F6FF'); PIED = R('14121C 2A2636 464058 6C6486 9C94B8'); ROJ = R('200610 501020 A02038 F05060 FFC0B8'); BLK = (K,) * 5
F = {}
def prop(name, cell, n, foot=6):
    """the drawing function receives (canvas, frame); the foot of the thing is (0, 0)"""
    def deco(fn):
        def run():
            out = []
            for t in range(n): c = Cv(cell, foot); fn(c, t); out.append(c.done())
            return out, [.5, foot / cell]
        F[name] = run; return fn
    return deco
W = lambda t, n, k=0.: sin(t * 2 * pi / n + k)

# ------------------------------------------------------------ the forest
def tree(c, t, seed, eyes=0, h=34):
    r = np.random.default_rng(seed); q = (0, -1); a = -pi / 2 + r.uniform(-.25, .25); w = 5.6; P = [q]
    for i in range(7): z = at(q, a, h / 7); c.limb(q, z, w, w * .86, BARK, 'rot'); q = z; w *= .84; a += r.uniform(-.38, .38); P.append(q)
    def br(q, a, L, w, d):
        for i in range(4):
            z = at(q, a, L / 4); c.limb(q, z, max(.6, w * (1 - i * .2)), max(.5, w * (.8 - i * .2)), BARK); q = z; a += .16 * (1 if seed % 2 else -1) + .05 * W(t, 6, i)
            if d and i in (1, 2): br(z, a + (.9 if i == 1 else -.9), L * .5, w * .55, d - 1)
    for i, k in enumerate((-2.6, -2.0, -1.45, -.95, -.45)): br(P[4 + i % 4], k + r.uniform(-.2, .2), 17 + r.uniform(-4, 6), 2.4, 1)
    for s in (-1, -.3, .5, 1.1): c.limb((0, -5), (s * 10, -.6), 3, .9, BARK, 'rot')
    for i in range(eyes):
        o = (t + i) % 6; m = P[1 + i % 5]; m = add(m, (-1) ** i * 1.4, 0)
        if o == 5: c.line(add(m, -2, 0), add(m, 2, 0), K)
        else: c.eye(m, VIO if i % 2 else LUZ, 2 if i == 0 else 1.6)
    c.crack((-2, -4), P[4], VERD if not eyes else VIO, seed, 1.4, t)
prop('arbol', 96, 6)(lambda c, t: tree(c, t, 3)); prop('arbol2', 96, 6)(lambda c, t: tree(c, t, 8, 0, 40)); prop('arbol_ojo', 96, 6)(lambda c, t: tree(c, t, 14, 4, 38))
@prop('raiz', 48, 1)
def _(c, t):
    for x, L, h in ((-9, 20, 9), (0, 16, 13), (7, 12, 6)):
        q = (x - L / 2, 0)
        for i in range(1, 9): z = (x - L / 2 + L * i / 8, -h * sin(i / 8 * pi)); c.limb(q, z, 2.4, 2.4, BARK, 'rot'); q = z
@prop('ojos', 32, 8)
def _(c, t):
    o = (0, .6, 1, 1, 1, 1, .6, 0)[t]
    if o == 0: c.dots([(-3, -12), (3, -12)], NOC[2])
    else: [(c.ball((x, -12), 2.2, 2 * o, ROJ, line=False), c.dots([(x + (t in (3, 4)), -12)], (255, 240, 220), True)) for x in (-3.5, 3.5)]
@prop('hongo', 24, 4)
def _(c, t): [(c.limb((x, 0), (x + 1, -h), 1, .8, ESP), c.ball((x + 1, -h - 1), r + .3 * W(t, 4), r * .6, VERD, 'wet')) for x, h, r in ((-4, 6, 3.4), (3, 9, 4.2), (7, 4, 2.2))]
@prop('hierba', 24, 4, 3)
def _(c, t): [c.spike((x, 0), -pi / 2 + (x * .06) + .16 * W(t, 4, x), 5 + (x * 7 % 5), 1, NOC if x % 2 else BARK) for x in range(-6, 7, 2)]
@prop('farol', 48, 6)
def _(c, t):
    c.limb((0, 0), (0, -27), 1.3, 1, IRON, 'metal'); c.limb((0, -27), (7, -30), 1, .8, IRON); m = (7, -23 + .5 * W(t, 6)); c.line((7, -30), add(m, 0, -4), IRON[2]); c.ball(m, 3.4, 4, LUZ, 'wet'); c.poly([add(m, -4, -3), add(m, 0, -7), add(m, 4, -3)], IRON); c.limb(add(m, -3, 4), add(m, 3, 4), .8, .8, IRON); halo(c, m, 5, 6, t, LUZ, .7, 2)
# ------------------------------------------------------------ the echoes
@prop('espejo', 64, 6)
def _(c, t):
    c.limb((-7, 0), (0, -6), 1.6, 1.2, IRON, 'metal'); c.limb((7, 0), (0, -6), 1.6, 1.2, IRON, 'metal'); c.ball((0, -25), 13, 19, ESP, 'metal'); c.ball((0, -25), 10.6, 16.4, ABI, 'wet', line=False)
    k = W(t, 6); q = (2 * k, -19); c.dark = .15; c.limb(add(q, 0, 7), add(q, 0, -4), 3.6, 2.4, ABI[2:] + ESP[3:]); c.ball(add(q, 0, -8), 2.6, 3, ABI[2:] + ESP[3:]); c.dark = 0; c.dots([add(q, -1, -8), add(q, 1, -8)], ROJ[3], True); c.crack((-8, -36), (7, -14), LUZ, 4, 1.6, t); [c.spike((x, -44 + abs(x) * .4), -pi / 2 + x * .06, 6 - abs(x) * .3, 1.4, ESP) for x in (-6, 0, 6)]
@prop('campana', 64, 6)
def _(c, t):
    for x in (-13, 13): c.limb((x, 0), (x * .85, -38), 2, 1.6, PIED, 'rot')
    c.limb((-14, -39), (14, -39), 2.2, 2.2, PIED, 'rot'); a = .16 * W(t, 6); m = add((0, -36), sin(a) * 14, cos(a) * 14); c.limb((0, -37), m, 3, 6, ABI, 'metal'); c.ball(add(m, a * 4, 4), 9, 3.4, ABI, 'metal'); c.ball(add(m, a * 22, 9), 1.8, 1.8, ESP); c.crack(add(m, -3, -7), add(m, 2, 5), AGUA, 6, 1.2, t)
@prop('cristal', 48, 6)
def _(c, t): [c.spike((x, 0), -pi / 2 + a, L, w, AGUA if i % 2 else LUZ) for i, (x, a, L, w) in enumerate(((-6, -.4, 15, 3), (6, .45, 13, 2.8), (0, 0, 25, 4), (-3, -.15, 18, 3)))]; c.dots([(((t * 5) % 9) - 4, -8 - t * 3)], (255, 255, 255), True)
@prop('cristalito', 24, 1, 4)
def _(c, t): [c.spike((x, 0), -pi / 2 + a, L, 1.6, LUZ) for x, a, L in ((-3, -.4, 6), (1, .1, 9), (4, .5, 5))]
@prop('monolito', 80, 6)
def _(c, t):
    c.poly([(-9, 0), (-11, -44), (-3, -52), (8, -48), (10, 0)], PIED, 2, tex='rot'); c.poly([(4, 0), (3, -49), (8, -48), (10, 0)], PIED, 1)
    for i, (y, k) in enumerate(((-40, 3), (-32, 4), (-24, 2), (-16, 4), (-9, 3))): g = (i + t) % 6 < 3; [c.dots([(-7 + j * 2.4, y), (-7 + j * 2.4 + (i + j) % 2, y + 1), (-7 + j * 2.4, y + 2 - j % 2)], LUZ[3 if g else 1], g) for j in range(k)]
    c.rock((-9, -2), 4, 3, 3, PIED); c.rock((9, -1), 3, 2.4, 5, PIED)
# ------------------------------------------------------------ the plains and the broken lands
@prop('puerta_rota', 96, 6)
def _(c, t):
    for x, h in ((-17, 52), (17, 38)): c.limb((x, 0), (x * .94, -h), 5, 4.4, PIED, 'rot'); c.limb((x - 6, -1), (x + 6, -1), 2.6, 2.6, PIED, 'rot'); [c.line((x - 4, -8 - i * 9), (x + 4, -8 - i * 9), PIED[0], on=True) for i in range(5)]
    q = (-16, -52); [(c.limb(at(q, -.6 + i * .28, i * 5), at(q, -.6 + i * .28, i * 5 + 5), 4, 3.6, PIED, 'rot')) for i in range(3)]; k = 1.2 * W(t, 6); [c.rock((7 + i * 5, -58 + i * 6 + k * (1 + i % 2)), 3.4 - i * .5, 3 - i * .4, i, PIED) for i in range(3)]
    c.crack((-17, -6), (-16, -46), LUZ, 3, 2, t); stars(c, [], t); [c.dots([(-9 + (i * 7 + t) % 18, -6 - (i * 11 + t * 3) % 34)], LUZ[2 + i % 3], True) for i in range(9)]
@prop('roca_flotante', 64, 8, 10)
def _(c, t):
    k = 2 * W(t, 8); c.dark = .7; c.ball((0, 1), 10 - k, 2.6, NOC, line=False); c.dark = 0; m = (0, -22 + k); c.rock(m, 12, 8, 7, PIED); c.spike(add(m, -1, 5), pi / 2, 11, 6, PIED); c.crack(add(m, -8, -2), add(m, 6, 3), LUZ, 5, 1.6, t); [c.rock(add(m, x, y - k * .6), r, r, i, PIED) for i, (x, y, r) in enumerate(((-15, 4, 2.4), (14, -5, 2), (9, 12, 1.6)))]
@prop('deriva', 32, 8, 16)
def _(c, t): c.rock((0, 1.6 * W(t, 8)), 6, 4.6, 11, NOC, .1 * W(t, 8)); c.crack((-4, 0), (4, 1), VIO, 2, 1, t)
@prop('deriva_grande', 80, 8, 40)
def _(c, t):
    k = 2 * W(t, 8); m = (0, k); c.rock(m, 23, 12, 13, NOC); c.spike(add(m, 0, 7), pi / 2, 17, 12, NOC); c.poly([add(m, -10, -8), add(m, -10, -20), add(m, -4, -25), add(m, 2, -20), add(m, 2, -8)], PIED); c.poly([add(m, -6, -9), add(m, -6, -16), add(m, -2, -16), add(m, -2, -9)], LUZ, 1); c.crack(add(m, -17, 2), add(m, 14, 5), VIO, 8, 2, t)
@prop('silueta', 48, 8)
def _(c, t):
    k = W(t, 8); q = .55 + .35 * abs(k); B_ = (K, (20, 17, 34), (30, 26, 50), (40, 34, 66), (52, 44, 84)); c.limb((0, -4), (k * .7, -19), 5, 3.4, B_); c.limb((-3, 0), (0, -8), 1.6, 3, B_); c.limb((3, 0), (0, -8), 1.6, 3, B_); c.ball((k, -24), 3.2, 3.8, B_)
    c.a &= (np.random.default_rng(5).random(c.a.shape) < q) | (c.Y < -20); c.dots([(k - 1, -24), (k + 1.4, -24)], ESP[4], True)
@prop('columna', 64, 1)
def _(c, t): c.limb((0, 0), (1, -33), 5, 4.4, PIED, 'rot'); c.limb((-6, -1), (6, -1), 2.6, 2.6, PIED); c.poly([(-5, -31), (-3, -39), (1, -34), (4, -41), (6, -31)], PIED); [c.line((x, -5), (x + .8, -30), PIED[1], on=True) for x in (-2, 2)]; c.rock((10, -2), 4, 3, 2, PIED)
@prop('grieta', 64, 6, 32)
def _(c, t):
    r = np.random.default_rng(4); q = (-25, 4); P = [q]
    for i in range(9): q = (q[0] + 5.6, 5 * sin(i * 1.7) + r.uniform(-2, 2)); P.append(q)
    for a, b_ in zip(P, P[1:]): c.limb(a, b_, 2.8, 2.8, (K, K, NOC[0], NOC[1], NOC[1]))
    for i, (a, b_) in enumerate(zip(P, P[1:])): c.line(a, b_, LUZ[1 + (i + t) % 3], True)
@prop('piedrita', 24, 1, 5)
def _(c, t): c.rock((-3, -2), 4, 3, 3, PIED); c.rock((4, -1), 2.4, 1.8, 6, PIED)
@prop('burbuja', 24, 8, 4)
def _(c, t): y = -t * 2.1; c.ball((sin(t) * 1.5, y - 2), 1.4 + t * .24, 1.4 + t * .24, NOC, 'wet') if t < 7 else [c.dots([(cos(i) * 5, y - 2 + sin(i) * 5)], LUZ[2], True) for i in range(6)]
# ------------------------------------------------------------ the sea
@prop('barco', 128, 4)
def _(c, t):
    k = .6 * W(t, 4); c.poly([(-42, -14 + k), (-34, 0), (26, 0), (40, -19 - k), (22, -11), (-20, -9)], BARK, 2, tex='rot'); [c.line((-38 + i * 3, -10 + i * 3.4), (34 - i * 5, -9 + i * 3), BARK[1], on=True) for i in range(3)]; c.limb((-6, -8), (-10, -54), 2.4, 1.4, BARK); c.limb((-26, -42), (8, -47), 1.4, 1, BARK)
    c.poly([(-25, -41), (6, -46), (3, -30), (-3, -22), (-8, -29), (-14, -18), (-22, -26)], NOC, 2, tex='rot'); [c.spike((x, -9), -pi / 2 + .2, 9, 1.4, BONE) for x in (10, 15, 20)]; c.ball((36, -23 - k), 2.6, 2.8, LUZ, 'wet'); halo(c, (36, -23 - k), 4, 6, t, LUZ, .7, 2)
@prop('mano', 64, 6)
def _(c, t): k = .08 * W(t, 6); c.limb((0, 0), (1, -18), 6, 5, PIED, 'rot'); c.ball((1, -23), 8, 7, PIED, 'rot'); [c.limb(at((1, -23), a, 6), at((1, -23), a + k, 16 - abs(i - 1.5) * 2), 2.4, 1.8, PIED, 'rot') for i, a in enumerate((-2.2, -1.8, -1.4, -1.0))]; c.limb((7, -20), (14, -26), 2.6, 2, PIED, 'rot'); c.eye((1, -23), ROJ, 2.6) if t != 5 else c.line((-2, -23), (4, -23), K)
# ------------------------------------------------------------ the graveyard of worlds
@prop('mundo', 128, 8)
def _(c, t):
    m = (0, -36 + .8 * W(t, 8)); c.poly([(-22, 0), (-14, -9), (14, -9), (22, 0)], PIED); c.ball(m, 27, 27, CEN, 'rot'); [c.ball(add(m, x, y), r, r * .8, CEN[:1] + CEN[:4]) for x, y, r in ((-10, -10, 6), (8, -15, 4), (12, 5, 5), (-14, 8, 3.4), (-1, 13, 3))]; c.poly([add(m, 6, -28), add(m, 28, -12), add(m, 24, 4), add(m, 15, -8)], BLK, 1); c.crack(add(m, 10, -20), add(m, -8, 18), ORA, 5, 3, t); c.crack(add(m, 2, -4), add(m, -20, 2), ORA, 6, 2.4, t)
    [c.rock(add(m, 26 + 5 * cos(i + t * 2 * pi / 8 * .5), -20 + i * 7 + 2 * W(t, 8, i)), 3 - i * .4, 2.6 - i * .3, i, CEN) for i in range(4)]
def grave(c, t, k):
    if k == 0: c.poly([(-6, 0), (-6, -13), (-3, -17), (3, -17), (6, -13), (6, 0)], CEN, 2, tex='rot'); c.line((-3, -11), (3, -11), CEN[1]); c.line((0, -14), (0, -6), CEN[1])
    elif k == 1: c.limb((0, 0), (-1, -19), 2, 1.6, CEN, 'rot'); c.limb((-7, -13), (6, -14), 1.8, 1.6, CEN, 'rot')
    else: c.poly([(-6, 0), (-7, -9), (-2, -12), (1, -7), (6, -9), (6, 0)], CEN, 2, tex='rot'); c.ball((3, -13 + W(t, 6)), 2, 2.4, AGUA, 'wet')
    c.rock((7, -1), 2.4, 1.8, 4, CEN); [c.spike((x, 0), -pi / 2 - x * .03, 4, .9, NOC) for x in (-8, -5)]
prop('lapida', 40, 1)(lambda c, t: grave(c, t, 0)); prop('lapida2', 40, 1)(lambda c, t: grave(c, t, 1)); prop('lapida3', 40, 6)(lambda c, t: grave(c, t, 2))
@prop('reloj', 80, 8)
def _(c, t):
    c.poly([(-10, 0), (-8, -40), (8, -40), (10, 0)], BARK, 2); c.poly([(-5, -5), (-4, -24), (4, -24), (5, -5)], BLK, 1); a = .3 * W(t, 8); q = at((0, -23), pi / 2 + a, 14); c.line((0, -23), q, GOLD[3]); c.ball(q, 2.4, 2.4, GOLD, 'metal'); m = (0, -43); c.ball(m, 13, 13, GOLD, 'metal'); c.ball(m, 10.4, 10.4, ESP, line=False)
    [c.dots([at(m, i * pi / 6, 8.6)], K) for i in range(12)]; c.line(m, at(m, -t * pi / 4, 7), K); c.line(m, at(m, -2.2, 5), ROJ[2]); c.crack(add(m, -8, -6), add(m, 6, 8), (K, K, K, NOC[2]), 5, 1.4); c.poly([(-9, -54), (0, -63), (9, -54)], BARK)
@prop('casa_rota', 112, 6)
def _(c, t):
    k = W(t, 6); c.poly([(-26, 0), (-24, -30), (-10, -36), (-7, -21), (2, -26), (6, -12), (14, -14), (20, 0)], CEN, 2, tex='rot'); c.poly([(-18, -10), (-18, -20), (-11, -20), (-11, -10)], LUZ, 1); [c.line((-24, -6 - i * 6), (12 - i * 5, -6 - i * 6), CEN[1], on=True) for i in range(5)]
    m = (13, -42 + 1.4 * k); c.poly([add(m, -20, 6), add(m, -4, -13), add(m, 16, 4), add(m, 9, 8), add(m, -12, 11)], ROJ[:1] + BARK[1:], 2, tex='rot'); [c.rock((8 + i * 7, -26 + i * 5 + k * (1 - i % 2)), 3.4, 2.8, i, CEN) for i in range(3)]; c.limb((-31, 0), (-31, -9), 1, 1, BARK)
@prop('costillas', 96, 1)
def _(c, t): [(c.spike((x, 0), -pi / 2 - .5, 34 - abs(i - 2) * 5, 3, BONE, 1.5)) for i, x in enumerate((-26, -14, -2, 10, 22))]; c.limb((-34, -2), (32, -2), 2.4, 1.6, BONE, 'bone')
@prop('huesos', 24, 1, 5)
def _(c, t): c.limb((-7, -1), (3, -3), 1.1, 1.1, BONE); c.ball((5, -3), 3, 2.7, BONE, 'bone'); c.dots([(4, -3), (6, -3)], K)
# ------------------------------------------------------------ the fortress
@prop('torre', 128, 6)
def _(c, t):
    c.poly([(-19, 0), (-17, -66), (17, -66), (19, 0)], SANG[:1] + PIED[1:], 2, tex='rot'); c.poly([(6, 0), (6, -66), (17, -66), (19, 0)], PIED, 1); [c.line((-18, -8 - i * 9), (18, -8 - i * 9), PIED[0], on=True) for i in range(7)]; [c.poly([(x, -66), (x, -74), (x + 7, -74), (x + 7, -66)], PIED) for x in (-20, -9, 2, 13)]
    c.spike((0, -72), -pi / 2, 38, 11, NOC); c.poly([(-5, 0), (-5, -13), (0, -18), (5, -13), (5, 0)], BLK, 1)
    for i, y in enumerate((-32, -50)): g = (t + i * 3) % 6; c.ball((0, y), 5, 4 if g != 5 else .8, ROJ, 'wet'); c.ball((sin(t), y), 1.4, 3 if g != 5 else .6, BLK, line=False)
    c.crack((-13, -4), (-9, -58), RED, 4, 1.8, t)
@prop('muralla', 96, 1)
def _(c, t): c.poly([(-36, 0), (-36, -22), (-20, -26), (-12, -17), (-2, -24), (10, -20), (14, -11), (28, -15), (36, 0)], PIED, 2, tex='rot'); [c.line((-35, -5 - i * 6), (30, -5 - i * 6), PIED[0], on=True) for i in range(4)]; [c.line((-30 + i * 11 + (j % 2) * 5, -5 - j * 6), (-30 + i * 11 + (j % 2) * 5, -10 - j * 6), PIED[0], on=True) for i in range(6) for j in range(4)]; [c.spike((x, y), -pi / 2, 7, 1.4, IRON) for x, y in ((-31, -23), (-24, -24), (-2, -23), (26, -14))]
@prop('estatua', 80, 1)
def _(c, t): c.poly([(-10, 0), (-9, -8), (9, -8), (10, 0)], PIED); c.limb((0, -9), (0, -28), 7, 5, PIED, 'rot'); c.limb((-4, -27), (-7, -14), 2.2, 1.8, PIED); c.limb((4, -27), (8, -17), 2.2, 1.8, PIED); c.ball((0, -35), 4.4, 5.4, PIED); c.ball((0, -35), 2.8, 4, BLK, line=False); c.limb((8, -9), (8, -44), 1, .8, IRON); c.spike((8, -43), -pi / 2, 9, 2, STEEL)
@prop('jaula', 64, 6)
def _(c, t):
    k = W(t, 6); c.limb((0, 0), (0, -46), 1.6, 1.4, IRON, 'metal'); c.limb((0, -46), (10, -48), 1.4, 1.2, IRON); m = (10 + k, -28); c.line((10, -47), add(m, 0, -12), IRON[3]); c.ball(add(m, 0, 2), 3, 5, ESP); c.dots([add(m, -1, -1), add(m, 1, -1)], AGUA[3], True); [c.limb(add(m, x, 9), add(m, x * .7, -10), .7, .7, IRON) for x in (-6, -2, 2, 6)]; c.limb(add(m, -7, 9), add(m, 7, 9), 1.2, 1.2, IRON); c.spike(add(m, 0, -9), -pi / 2, 5, 4, IRON)
@prop('estandarte', 64, 6)
def _(c, t):
    c.limb((0, 0), (0, -50), 1.2, 1, IRON, 'metal'); c.limb((-8, -47), (8, -47), 1, 1, IRON); P = [(-7, -46), (7, -46)] + [(7 - i * 3.5, -16 + (4 if i % 2 else 0) + W(t, 6, i)) for i in range(5)]; c.poly(P, SANG, 2); c.ball((0, -33), 4.4, 3, ESP); c.ball((0, -33), 1.6, 2.4, BLK, line=False)
@prop('cadena', 24, 1, 4)
def _(c, t): [c.ball((-8 + i * 3.2, -1.5 + (i % 2)), 1.9, 1.4, IRON, 'metal') for i in range(6)]
# ------------------------------------------------------------ what is gathered (0 ready, 1 taken)
def ore(name, draw):
    @prop('ore_' + name, 48, 2)
    def _(c, t): c.rock((0, -4), 11, 6, 9, PIED); c.rock((8, -2), 5, 3.4, 4, PIED); draw(c) if t == 0 else c.crack((-6, -4), (6, -3), (K, K, NOC[1], NOC[2]), 3)
ore('fragmento_realidad', lambda c: [c.poly([(x, y), (x + 5, y - 11), (x + 9, y - 3), (x + 4, y + 2)], col) for x, y, col in ((-10, -6, AGUA), (-2, -9, LUZ), (4, -5, ROJ))])
ore('esencia_vacio', lambda c: (c.ball((0, -13), 7, 7, NOC, 'wet'), c.ball((0, -13), 3, 3, LUZ, 'wet'), halo(c, (0, -13), 7, 8, 0, VIO, 1, 4)))
ore('cristal_oscuridad', lambda c: [c.spike((x, -5), -pi / 2 + a, L, 3, NOC[1:] + (LUZ[2],)) for x, a, L in ((-6, -.4, 14), (0, 0, 21), (6, .4, 13))])
ore('mineral_abismal', lambda c: [c.rock((x, y), r, r * .8, i, ABI) for i, (x, y, r) in enumerate(((-6, -8, 4), (2, -10, 5), (8, -6, 3.4)))])
ore('residuo_entidad', lambda c: (c.ball((0, -8), 9, 5, SANG, 'wet'), [c.eye((x, y), ROJ, r) for x, y, r in ((-4, -9, 2), (3, -8, 1.6), (0, -12, 1))]))
ore('nucleo_dimensional', lambda c: (c.ball((0, -15), 7.4, 7.4, ESP, 'metal'), c.ball((0, -15), 5, 5, BLK, line=False), c.dots([(0, -15), (1, -15), (0, -14)], ROJ[3], True), halo(c, (0, -15), 8, 6, 0, LUZ, 1.4, 4)))
# ------------------------------------------------------------ doors, stones, memories
@prop('fisura', 64, 8, 8)
def _(c, t):
    k = W(t, 8); c.poly([(0, 0), (-9 - k, -20), (-4, -34), (1, -47), (5, -32), (9 + k, -18)], LUZ, 2); c.poly([(0, -4), (-6 - k, -20), (-2, -32), (1, -41), (3, -30), (6 + k, -18)], BLK, 1); stars(c, [(-2, -14), (2, -20), (-1, -26), (1, -32), (3, -16)], t); [c.dots([at((0, -23), i * 1.05 + t * .4, 13 + 3 * ((i + t) % 3))], LUZ[3], True) for i in range(6)]
@prop('piedra', 48, 6)
def _(c, t): c.poly([(-8, 0), (-9, -20), (0, -29), (9, -20), (8, 0)], PIED, 2, tex='rot'); c.ball((0, -17), 5, 5, BLK, line=False); halo(c, (0, -17), 3, 7, t, LUZ, 1, 3); c.dots([(0, -17)], (255, 255, 255), True); c.rock((-8, -1), 3, 2, 1, PIED); c.rock((8, -1), 3, 2, 2, PIED)
@prop('eco', 32, 8, 6)
def _(c, t): m = (0, -14 + 1.4 * W(t, 8)); c.ball(m, 4.4, 4.4, AGUA, 'wet'); c.ball(m, 2, 2 + .6 * W(t, 8), LUZ, line=False); halo(c, m, 5, 6, t, ESP, .8, 3)
@prop('sello', 80, 8, 20)
def _(c, t): [c.limb((x, 8), (x + 1.4 * sin(t + x), -44), 1.6, .8, LUZ if (i + t) % 3 else VIO) for i, x in enumerate(range(-24, 25, 6))]; [c.line((-26, y + W(t, 8, y)), (26, y - W(t, 8, y)), LUZ[2], True) for y in (-2, -18, -34)]; m = (0, -18); c.ball(m, 11, 11, NOC, 'wet'); [c.eye(at(m, i * pi / 2 + t * .1, 6), ROJ, 1.6) for i in range(4)]
@prop('portal', 192, 8, 14)
def _(c, t):
    m = (0, -80)
    for r, col in ((66, LUZ), (62, VIO), (57, ABI)): c.ball(m, r + 1.4 * W(t, 8, r), r * 1.06 + 1.4 * W(t, 8, r + 1), col, line=False)
    c.ball(m, 51, 54, BLK, line=False); a_ = c.a.copy()
    for i in range(70):
        k = ((i * 37 % 100) / 100 + 1 - t / 8) % 1; q = at(m, i * 2.4 + k * 3.4 + t * .1, 6 + k * 43); c.dots([q, add(q, 1, 0)] if k > .6 else [q], (LUZ, AGUA, ROJ)[i % 3 if i % 7 else 2][2 + (i + t) % 3], True)
    for j in range(3):
        q = None
        for i in range(26): k = i / 25; z = at(m, j * 2 * pi / 3 + k * 4.2 - t * 2 * pi / 24, 50 * (1 - k) + 2); q and c.line(q, z, (LUZ, AGUA, VIO)[j][3 if i < 12 else 2], True); q = z
    for s in (-1, 1):
        for i in range(9): a = pi / 2 + s * (.62 + i * .27); q = at(m, a, 67); c.rock(add(q, 0, .6 * W(t, 8, i)), 10 + (i % 2) * 2, 9, 20 + i, PIED); c.crack(add(q, -5, -3), add(q, 5, 3), LUZ, i, 1.2, t)
        c.poly([(s * 34, 0), (s * 38, -26), (s * 58, -30), (s * 64, 0)], PIED, 2, tex='rot'); c.spike((s * 50, -28), -pi / 2 + s * .35, 40, 6, NOC, -s * .9); c.spike((s * 60, -20), -pi / 2 + s * .7, 26, 5, NOC, -s * 1.1); c.eye((s * 49, -15), ROJ, 4)
    c.poly([(-40, 0), (-30, -8), (30, -8), (40, 0)], PIED); top = (0, -152); [c.spike(add(top, k * 9, abs(k) * 5), -pi / 2 + k * .3, 20 - abs(k) * 4, 4, ESP) for k in (-2, -1, 0, 1, 2)]; c.eye(add(top, 0, 5), ROJ, 5)
# ------------------------------------------------------------ people who stayed
def person(c, t, robe, face, hat):
    k = .5 * W(t, 6); c.poly([(-6, 0), (-4, -13), (4, -13), (7, 0)], robe); c.limb((0, -9), (0, -15 + k), 4.4, 3.4, robe); c.limb((-3, -14 + k), (-5, -7), 1.5, 1.2, robe); c.limb((3, -14 + k), (6, -8), 1.5, 1.2, robe); c.ball((6, -7.4), 1.2, 1.2, face); c.ball((0, -19 + k), 3.2, 3.5, face); hat(c, (0, -19 + k), t); c.dots([(0, -19 + k), (2, -19 + k)], K)
prop('nadie_antes', 40, 6)(lambda c, t: person(c, t, NOC, ESP, lambda c, h, t: (c.poly([add(h, -5, 3), add(h, -4, -5), add(h, 1, -7), add(h, 2, -2), add(h, -2, 4)], NOC), c.ball((10, -13 + W(t, 6)), 2, 2, LUZ, 'wet'))))
prop('relojera', 40, 6)(lambda c, t: person(c, t, BARK, SKIN['palido'], lambda c, h, t: (c.ball(add(h, -1, -3), 4, 2.6, CEN[2:] + CEN[3:]), c.ball(add(h, 2, 0), 1.6, 1.6, GOLD, 'metal'), c.ball((8, -8), 3, 3, GOLD, 'metal'), c.line((8, -8), at((8, -8), t, 2), K))))
prop('ultimo_preso', 40, 6)(lambda c, t: person(c, t, CEN, SKIN['palido'], lambda c, h, t: (c.limb(add(h, 0, 2), add(h, 1, 8), 2.4, .8, ESP), c.limb(add(h, -3, -3), add(h, 3, -3), 1.2, 1, ESP), [c.ball((-7 + i * 2.6, -1.4), 1.4, 1.1, IRON) for i in range(4)])))
# ------------------------------------------------------------ what falls and what breaks
@prop('gota_ceniza', 16, 4, 8)
def _(c, t): c.dots([(0, 0), (1, 0), (0, 1)] if t % 2 else [(0, 0), (1, 1)], NOC[3 + t % 2])
@prop('gota_fragmento', 24, 4, 12)
def _(c, t): a = t * pi / 4; c.poly([at((0, 0), a, 6), at((0, 0), a + 2, 4), at((0, 0), a + 3.6, 5)], (LUZ, AGUA, ESP, LUZ)[t])
@prop('gota_meteoro', 48, 4, 24)
def _(c, t): [c.limb((0, -6), (0, -18 - i * 2 - t % 2), 4 - i, .8, (LUZ, VIO, ESP)[i]) for i in range(3)]; c.rock((0, 0), 7, 7, 3, NOC, t * .5); c.crack((-4, -2), (4, 3), LUZ, 2, 1.4, t)
@prop('estallido', 80, 7, 20)
def _(c, t):
    k = t / 6; r = 5 + 26 * k
    if t < 5: c.ball((0, -4), r, r * .6, LUZ if t < 2 else VIO, line=False); c.ball((0, -4), r * (.5 + .5 * k), r * .6 * (.5 + .5 * k), BLK, line=False)
    [c.spike(at((0, -4), i * pi / 5 + .2, r * .8), i * pi / 5 + .2, 9 * (1 - k) + 2, 2.4 * (1 - k) + .6, NOC if i % 2 else LUZ) for i in range(10)]
@prop('columna_vacio', 96, 7, 10)
def _(c, t):
    w = (2, 6, 10, 10, 8, 4, 1.4)[t]; c.limb((0, 0), (0, -74), w, w * .8, LUZ, line=False); c.limb((0, 0), (0, -74), w * .66, w * .5, BLK, line=False); c.ball((0, 0), w * 1.7, w * .6, VIO, line=False); c.ball((0, 0), w * 1.2, w * .4, BLK, line=False); [c.dots([(sin(i * 2.1 + t) * w * 1.3, -8 * i - t * 3 % 8)], LUZ[3], True) for i in range(9)]
@prop('puas_vacio', 64, 7, 10)
def _(c, t): h = (.25, .8, 1, 1, .9, .5, .15)[t]; [c.spike((x, 0), -pi / 2 + x * .035, L * h, 2.8, ESP if i % 2 else NOC) for i, (x, L) in enumerate(((-13, 18), (13, 20), (-7, 28), (8, 27), (0, 38)))]
@prop('esfera', 32, 6, 16)
def _(c, t): c.ball((0, 0), 6.4 + .5 * W(t, 6), 6.4 + .5 * W(t, 6), LUZ, line=False); c.ball((0, 0), 4.4, 4.4, BLK, line=False); halo(c, (0, 0), 6, 7, t * 2, VIO, 1, 4); c.dots([(-1, -1)], (255, 255, 255), True)
@prop('sombra_cruza', 96, 6, 30)
def _(c, t):
    k = t * 2 * pi / 6; B_ = (K, NOC[0], NOC[0], NOC[1], NOC[1]); c.limb((-30, 2 * sin(k)), (10, 0), 1.5, 9, B_, line=False); c.ball((14, 0), 12, 8, B_, line=False); [c.spike((x, 5), 2.2 + .4 * sin(k + x), 16, 2.4, B_) for x in (-8, 2, 12)]; [c.dots([(19, y)], ROJ[3], True) for y in (-2, 2)]

def abyss(n=8, N=128):
    """the sky without a bottom: three depths of stars that breathe, and slow violet clouds. Tiles."""
    g = np.random.default_rng(9); out = []; yy, xx = np.mgrid[0:N, 0:N] * 2 * pi / N; S = [(int(g.integers(0, N)), int(g.integers(0, N)), int(g.integers(0, 3)), int(g.integers(0, n))) for _ in range(70)]
    for t in range(n):
        q = t * 2 * pi / n; v = np.sin(xx + 1.3 * np.sin(yy + q * 0 + .5) + .4 * np.sin(q)) + np.sin(2 * yy - xx + .8 * np.sin(2 * xx) + .4 * np.cos(q)) + .5 * np.sin(3 * xx + 2 * yy); a = np.zeros((N, N, 4), np.uint8); a[...] = (6, 5, 14, 255)
        for lim, c in ((.55, (10, 8, 24)), (1.15, (16, 11, 38)), (1.75, (26, 15, 56))): a[v > lim, :3] = c
        for x, y, z, ph in S:
            on = (t + ph) % n; c = ((58, 50, 96), (120, 108, 180), (222, 212, 255))[z]
            if on == 0 and z: continue
            a[y, x, :3] = c
            if z == 2 and on in (3, 4): a[y, (x + 1) % N, :3] = a[y, x - 1, :3] = a[(y + 1) % N, x, :3] = a[y - 1, x, :3] = (92, 76, 150)
        out.append(Image.fromarray(a))
    return out, [.5, .5]
F['abismo'] = abyss
def slab(ghost):
    def run():
        N = 64; a = np.zeros((N, N, 4), np.uint8); g = np.random.default_rng(3)
        for y in range(N):
            for x in range(N):
                j = y // 16; i = (x + j % 2 * 8) // 16 % 4; yy, xx = y % 16, (x + j % 2 * 8) % 16; edge = yy in (0, 15) or xx in (0, 15); c = np.array((104, 90, 152) if (i + j * 3) % 3 else (88, 76, 134)) * (1.25 if yy < 2 else .7 if yy > 12 else 1)
                a[y, x] = (*((34, 26, 58) if edge else np.minimum(255, c).astype(int)), 255)
                if ghost: a[y, x] = (*((236, 224, 255) if edge else (150, 110, 230)), 230 if edge else 120 if (x + y) % 2 else 70)
        return [Image.fromarray(a)], [.5, .5]
    return run
F['puente'] = slab(False); F['puente_fantasma'] = slab(True)

def write(out):
    import fix_slicing
    os.makedirs(out, exist_ok=True); tm = open(os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'Fx2', 'arcane_anim_48x48.png.meta'), encoding='utf-8').read(); first = tm.split('guid: ')[1].split('\n')[0]
    def save(im, q, s, piv):
        im.save(q); m = q + '.meta'; g = open(m, encoding='utf-8').read().split('guid: ')[1].split('\n')[0] if os.path.exists(m) else uuid.uuid4().hex; open(m, 'w', encoding='utf-8', newline='\n').write(tm.replace(first, g)); fix_slicing.fix_sheet(q, s, piv, False)
    D = {k: f() for k, f in F.items()}
    for k, (fs, piv) in D.items():
        s = fs[0].width; im = Image.new('RGBA', (s * len(fs), s)); [im.paste(f, (i * s, 0)) for i, f in enumerate(fs)]; save(im, os.path.join(out, k + '.png'), s, piv)
    ico = os.path.join(out, '..', 'Icons2'); os.makedirs(ico, exist_ok=True)
    for k in [k for k in D if k.startswith('ore_')]:
        f = D[k][0][0]; a, b_ = np.array(f), np.array(D[k][0][1]); d = (a != b_).any(-1); a[~d] = 0; q = Image.fromarray(a); q = q.crop(q.getbbox()); o = Image.new('RGBA', (32, 32)); s = min(1, 30 / max(q.size)); q = q.resize((max(1, int(q.width * s)), max(1, int(q.height * s))), 0); z = 2 if max(q.size) <= 15 else 1; q = q.resize((q.width * z, q.height * z), 0); o.paste(q, ((32 - q.width) // 2, (32 - q.height) // 2), q); save(o, os.path.join(ico, k[4:] + '.png'), 32, [.5, .5])
    print(len(D), 'sheets')
def hoja(path):
    x = y = h = 0; o = Image.new('RGBA', (1500, 1100), (58, 50, 78, 255)); d = ImageDraw.Draw(o)
    for k, f in F.items():
        im = f()[0][0 if k != 'ojos' else 3]
        if k in ('estallido', 'columna_vacio', 'puas_vacio'): im = f()[0][2]
        if x + im.width > 1500: x = 0; y += h + 8; h = 0
        o.paste(im, (x, y + 8), im); d.text((x, y), k, fill=(255, 255, 255)); x += max(im.width, 7 * len(k)); h = max(h, im.height)
    o.save(path)
if __name__ == '__main__':
    a = sys.argv[1:]
    if a and a[0] == '--hoja': hoja(a[1])
    else: write(a[0] if a else os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'VoidFx'))
