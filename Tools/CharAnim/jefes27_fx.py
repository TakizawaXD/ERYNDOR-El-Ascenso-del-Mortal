"""Los efectos de los 27 jefes: cada uno lanza su propio proyectil, levanta su propia erupcion, deja su tajo y suelta sus particulas.
  python Tools/CharAnim/jefes27_fx.py  -> Assets/Game/Resources/JefeFx/<jefe>_{bolt,boom,slash,part}.png (tiras de una fila, un pixel = un pixel)"""
import os, sys, math
from types import SimpleNamespace as NS
from multiprocessing import Pool
import numpy as np
from PIL import Image
import jefes27 as J
globals().update({k: v for k, v in vars(J).items() if not k.startswith('__')})
OUT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Game', 'Resources', 'JefeFx')); NB, NE, NS_ = 6, 8, 5; CB, CE, CS = 64, 128, 112
W5 = R('5A6A80 8AA0B8 B8CCDC DCE8F2 FFFFFF')
def g(t): return (.25, .65, 1.05, 1, .95, .85, .7, .5)[t]
def up(c, x, a, L, w, col, t, b_=0): c.spike((x, 1), -pi / 2 + a, max(3, L * g(t)), w, col, b_)
def rocks(c, t, col, n=9, R0=42):
    for i in range(n): k = t / 7; A = -pi * (i + .5) / n; z = (cos(A) * (10 + R0 * k), sin(A) * (12 + 50 * k * (1 - .75 * k)) + 60 * k * k * abs(sin(A)) - 4); c.ball(low(z, -2), 4 - 2.4 * k + i % 2, 3.4 - 2 * k + i % 2, col)
def trail(c, t, col, n=4): [c.ball((-10 - i * 6, 2 * sin(t * 1.05 * 2 + i)), max(1, 6 - i * 1.4), max(1, 4.4 - i), (col[1], col[1], col[2], col[2], col[3]), line=False) for i in reversed(range(n))]
def P(t): return NS(t=t, gait=t / 6, step=0, breath=0, cast=1, rage=1)
# ---------------------------------------------------------------- proyectil (mira a la derecha, centro en 0,0) y erupcion (sale del suelo en 0,0)
def b_fenrak(c, t): trail(c, t, CRY if len(CRY) > 3 else BLU); c.ball((-2, 0), 10, 8, FENB, 'fur'); c.tube([(2, -2), (15, 1)], [6, 3.6], FEN, 'fur'); c.tube([(0, 5), (12, 9 + t % 3)], [4, 2.4], FEN); [c.spike((6 + i * 4, 3), pi / 2, 5, 1.5, BONE) for i in range(3)]; [c.spike((-5 - i * 4, -5), -2.5, 9, 2.8, FEN) for i in range(2)]; orb(c, (4, -3), 1.8, BLU)
def e_fenrak(c, t):
    k = min(1, t / 3); c.ball((0, -2), 34, 6, FENB)
    for i in range(7): x = -30 + i * 10; c.spike((x, 0), -pi / 2 - x * .008, 20 + 8 * (i % 2), 4.4, BONE); c.spike((x + 4, -78 + 34 * k), pi / 2 + x * .008, 22 + 8 * (i % 2), 4.4, BONE)
    c.tube([(-38, -74 + 34 * k), (0, -92 + 34 * k), (40, -72 + 34 * k)], [7, 10, 6], FEN, 'fur'); [orb(c, (x, -92 + 34 * k), 3.4, BLU) for x in (-14, 14)]
def b_grommash(c, t): v = J.wf((0, 0), t * pi / 3); c.limb(v(-17), v(17), 2.4, 2.4, LEATH); c.spike(v(14), t * pi / 3 + pi / 2, 18, 4.6, STEEL, .5); c.spike(v(14), t * pi / 3 - pi / 2, 15, 4.6, STEEL, -.5); c.ball(v(14), 5, 5, IRON, 'metal')
def e_grommash(c, t): [up(c, x, x * .012, 34 + 18 * (1 - abs(x) / 30), 11, STONE, t) for x in (-26, 24, -10, 8)]; [c.spike((x, -20 * g(t)), a, 14, 4, GOLD) for x, a in ((-18, -2), (4, -1.5), (20, -.9))]; rocks(c, t, STONE)
def b_centinela(c, t): trail(c, t, AGU); c.ball((0, 0), 13, 12, AGU, 'wet'); a = t * pi / 3; [c.tube([at((0, 0), a + s, 7), at((0, 0), a + s + .7, 8), at((0, 0), a + s + 1.3, 6)], [1, 3, .8], W5) for s in (0, pi)]; c.ball((-4, -5), 3, 2, (W5[4],) * 5, line=False)
def e_centinela(c, t):
    H = 92 * g(t); [c.tube([(x, 0), (x * .6 + 3 * sin(t + x), -H * .5), (x * 1.3, -H * k)], [9, 7, 3], AGU, 'wet') for x, k in ((-16, .8), (15, .86), (0, 1))]; [c.ball((x * 1.4, -H * .8 + abs(x) * .4 + 3 * sin(t + x)), 8, 6, W5) for x in (-22, -8, 10, 22)]; c.ball((0, -3), 34, 6, AGU, 'wet'); [c.ball((cos(i * 1.3) * (20 + 5 * t), -20 - 60 * abs(sin(i * 1.3 + t * .4))), 2.6, 3.4, W5) for i in range(7)]
def b_senescal(c, t): trail(c, t, ECT); c.ball((-9, 0), 9, 9, GOLD, 'metal'); c.ball((-9, 0), 4, 4, (ECT[1],) * 5); c.limb((-2, 0), (19, 0), 2.6, 2.6, GOLD, 'metal'); [c.limb((x, 0), (x, 8 - (x - 12) * .4), 2, 2, GOLD, 'metal') for x in (12, 18)]
def e_senescal(c, t):
    for i, x in enumerate((-30, -10, 12, 32)):      # manos de los que sirvieron
        L = (40, 66, 56, 36)[i] * g(t); h = (x + 4 * sin(t + i), -L); c.tube([(x * .8, 2), (x * 1.1, -L * .5), h], [6, 4.6, 4], MUE, 'bone'); c.ball(h, 6, 5, MUE, 'bone'); [c.tube([h, at(h, -pi / 2 - .8 + k * .4, 9), at(h, -pi / 2 - .5 + k * .25, 17)], [2.4, 2, .8], MUE) for k in range(5)]
    c.ball((0, -1), 40, 6, NEG); [fire(c, (x, -2), 5, 20, P(t), ECT, x) for x in (-20, 2, 22)]
def b_minoesc(c, t): c.spike((-14, 0), 0, 38, 8, CRI, 0); [c.spike((-12, s * 3), s * .5 + .06 * sin(t), 19, 4, CRI) for s in (-1, 1)]; [c.dots([(-16 - i * 4, 5 * sin(t + i * 2)), (-17 - i * 4, 5 * sin(t + i * 2))], W5[4], True) for i in range(3)]
def e_minoesc(c, t): [up(c, x, x * .02, L, w, CRI, t) for x, L, w in ((-32, 34, 7), (34, 38, 7), (-18, 62, 9), (20, 56, 9), (0, 92, 12))]; c.ball((0, -1), 42, 5, NIE); rocks(c, t, NIE, 7)
def b_tumbas(c, t):
    f = 6 * abs(sin(t * pi / 3)); [c.ball((-6, s * (7 + f)), 11, 4, W5, '', s * .5) for s in (-1, 1)]; c.ball((0, 0), 12, 8, GOLD, 'metal'); c.line((-11, 0), (6, 0), GOLD[0], on=True); c.ball((11, 0), 5, 5, LAP); [c.spike((14, s * 3), s * .3, 8, 1.8, GOLD, -s * .6) for s in (-1, 1)]; orb(c, (-2, -3), 2, RED)
def e_tumbas(c, t):
    H = 88 * g(t); c.poly([(-20, 2), (20, 2), (24, -H * .7), (12, -H), (-12, -H), (-24, -H * .7)], GOLD); c.poly([(-13, 0), (13, 0), (16, -H * .64), (0, -H * .7), (-16, -H * .64)], LAP); t > 2 and [c.line((-15, -H * k), (15, -H * k), GOLD[3], on=True) for k in (.15, .3, .45)]; c.ball((0, -H * .8), 9, 10, GOLD, 'metal'); [orb(c, (x, -H * .82), 1.8, RED) for x in (-4, 4)]; [c.ball((x, -3 - 5 * (t % 2)), 13, 8, R('5A4020 8C6A34 C09850 E4C880 FFF0C0')) for x in (-30, 30, -14, 16)]
def b_corazon(c, t): k = 1 + .14 * sin(t * pi / 1.5); trail(c, t, ORA); c.ball((-1, -5), 8 * k, 8 * k, MAG, 'wet'); c.ball((-1, 5), 8 * k, 8 * k, MAG, 'wet'); c.spike((0, 0), pi, 17, 9, MAG); c.ball((3, 0), 9 * k, 9 * k, MAG, 'wet'); [c.tube([(8, y), (15, y * 1.8)], [3, 2.4], ROC) for y in (-4, 4)]; c.crack((-6, -4), (8, 4), ORA, 1, 2, t)
def e_corazon(c, t):
    H = 88 * g(t); c.poly([(-36, 3), (36, 3), (18, -20), (-18, -20)], ROC)
    for i in range(7): A = -pi / 2 + (i - 3) * .3; z = at((0, -18), A, H * (.9 - .1 * abs(i - 3))); c.tube([(0, -14), at((0, -18), A, H * .4), (z[0] * 1.25, z[1] + 14)], [6, 4.4, 3], MAG, 'wet'); c.ball((z[0] * 1.3, z[1] + 14 + t * 2), 5, 5, MAG, 'wet')
def b_morgra(c, t): c.ball((0, 0), 11, 11, IRON, 'metal', t); a = t * pi / 3; z = at((0, 0), a, 14); c.limb(at((0, 0), a, 9), z, 2.4, 1.6, LEATH); orb(c, z, 4, ORA); [c.ball((-13 - i * 6, 2 * sin(t + i)), 6 - i, 5 - i, HUM, line=False) for i in range(3)]
def e_morgra(c, t):      # cae el ancla
    y = (-70, -40, 0, 0, 0, 0, 0, 0)[t]; c.tube([(0, y - 6), (0, y - 70)], [5, 5], IRON, 'metal'); [c.tube([(0, y - 2), (s * 20, y - 7), (s * 31, y - 28)], [6, 5.4, 3], IRON, 'metal') for s in (-1, 1)]; [c.spike((s * 31, y - 28), -pi / 2 - s * .3, 13, 6, IRON) for s in (-1, 1)]; c.limb((-20, y - 58), (20, y - 58), 4, 4, IRON, 'metal'); c.ball((0, y - 78), 9, 9, IRON, 'metal'); J.chain(c, (0, y - 86), (8, y - 110), 0, IRON, 4, 4); t > 1 and rocks(c, t - 1, AGU, 9, 50)
def b_eterno(c, t): [c.spike(at((0, 0), i * pi / 4 + t * pi / 12, 9), i * pi / 4 + t * pi / 12, 14 if i % 2 else 10, 4, GOLD) for i in range(8)]; c.ball((0, 0), 11, 11, GOLD, 'metal'); c.ball((0, 0), 6, 6, (ORO[2], ORO[3], ORO[3], ORO[4], (255, 255, 255)), line=False); [c.dots([(x, y) for x in range(-3, 4)], ORO[1]) for y in (-3, 0, 3)]
def e_eterno(c, t):      # muros del laberinto que suben
    for i, (x, H, w) in enumerate(((-34, 44, 9), (34, 52, 9), (-14, 80, 9), (14, 66, 9))):
        h = H * g(t); c.poly([(x - w, 2), (x + w, 2), (x + w, -h), (x - w, -h)], PIE_A); c.poly([(x - w - 3, -h), (x + w + 3, -h), (x + w + 3, -h - 7), (x - w - 3, -h - 7)], GOLD); [c.line((x - 4, -h + 8 + j * 9), (x + 4, -h + 8 + j * 9), PDE[3] if len(PDE) > 3 else GOLD[3], on=True) for j in range(int(h // 9) - 1)]
    [c.ball((x, -2), 10, 6, PIE_A) for x in (-24, 0, 24)]
def b_infernal(c, t): [c.spike((-4, y), pi + .1 * y / 4, 22 + 4 * sin(t * 2 + y), 6, (ORA[0], ORA[1], ORA[2], ORA[3], (255, 255, 255))) for y in (-6, 0, 6)]; c.ball((2, -2), 11, 10, BONE, 'bone'); c.ball((9, 6 + t % 2), 6, 4, BONE, 'bone'); [c.ball((x, -3), 3, 3.4, (K,) * 5, line=False) or orb(c, (x, -3), 1.7, ORA) for x in (2, 9)]; [c.spike((x, -9), -pi / 2 - .5, 13, 3, HORN, -.8) for x in (-4, 3)]
def e_infernal(c, t):
    H = 60 * g(t); [fire(c, (x, 0), 12, H * k, P(t), ORA, x) for x, k in ((-24, .8), (24, .85), (0, 1.35))]; [J.chain(c, (s * 40, -2), (s * 14, -H * 1.1), s * 9, IRON, 0, 3) for s in (-1, 1)]; c.ball((0, 0), 40, 5, ROC)
def b_torre(c, t): a = t * pi / 3; c.ball((0, 0), 15, 15, GOLD, 'metal'); c.ball((0, 0), 12, 12, (VIO[0], VIO[0], VIO[1], VIO[1], VIO[2]), line=False); [c.dots([at((0, 0), i * pi / 4, 10)], GOLD[4]) for i in range(8)]; c.limb((0, 0), at((0, 0), a, 10), 1.4, 1, W5); c.limb((0, 0), at((0, 0), a / 3 + 2, 6), 1.6, 1.2, W5); orb(c, (0, 0), 2, VIO)
def e_torre(c, t):      # un reloj de arena
    H = 90 * g(t); [c.poly([(-26, y), (26, y), (26, y - 7), (-26, y - 7)], GOLD) for y in (2, -H)]; m = -H / 2 - 3; c.poly([(-20, -H), (20, -H), (3, m), (20, -4), (-20, -4), (-3, m)], (K, VIO[0], VIO[1], VIO[1], VIO[2])); k = t / 7; c.poly([(-16 * (1 - k) - 2, m - (H * .4) * (1 - k)), (16 * (1 - k) + 2, m - (H * .4) * (1 - k)), (0, m)], GOLD) if t < 6 else None; c.poly([(-17, -5), (17, -5), (0, -5 - H * .38 * k - 3)], GOLD); c.line((0, m), (0, -6), GOLD[4], True); [c.limb((x, 0), (x, -H), 2.4, 2.4, GOLD, 'metal') for x in (-23, 23)]
def b_reycaido(c, t): c.poly([(-6, -4), (18, -3), (28, 0), (18, 3), (-6, 4)], STEEL); c.line((-4, 0), (22, 0), ESP[3], True); c.limb((-7, -10), (-7, 10), 2.6, 2.6, GOLD, 'metal'); c.limb((-9, 0), (-18, 0), 2.4, 2, LEATH); c.ball((-20, 0), 3.4, 3.4, GOLD, 'metal'); [c.dots([(-24 - i * 2, (-1) ** i * (t % 3))], ESP[3], True) for i in range(3)]
def e_reycaido(c, t):      # espadas del cielo
    for i, x in enumerate((-32, 30, -14, 14, 0)):
        d = max(0, 1 - (t - i * .3) / 2) * 80; y = -d; a = x * .006; v = J.wf((x, y + 4), -pi / 2 + a); c.poly([v(0), v(12, -5), v(52, -5), v(52, 5), v(12, 5)], STEEL); c.line(v(4), v(50), ESP[3], True); c.limb(v(53, -13), v(53, 13), 3, 3, GOLD, 'metal'); c.limb(v(55), v(66), 2.6, 2.4, LEATH); c.ball(v(69), 4, 4, GOLD, 'metal')
    t > 2 and [c.crack((0, 0), (x, -1), ESP, 4, 2, t) for x in (-40, 40)]
def b_reylobo(c, t): [c.poly([(0, 0), at((0, 0), i * pi / 2 + t * pi / 6 - .4, 11), at((0, 0), i * pi / 2 + t * pi / 6, 21), at((0, 0), i * pi / 2 + t * pi / 6 + .5, 9)], HOJ if i % 2 else R('2A1408 6A3410 A85C1C DC942C F8D070')) for i in range(4)]; c.ball((0, 0), 5, 5, RAI); orb(c, (0, 0), 2.6, VER)
def e_reylobo(c, t):
    for i, (x, L, b_) in enumerate(((-30, 50, 1.3), (30, 54, -1.3), (-14, 80, .9), (16, 76, -.9), (0, 96, .4))): L *= g(t); q = c.spike((x, 2), -pi / 2 - b_ * .3, L, 7, RAI, b_); [c.ball(at(mix((x, 2), q, k), i + k * 9, 8), 5, 3.4, HOJ, 'rot') for k in (.4, .65, .9)]
    c.ball((0, 0), 40, 5, BARK2)
def b_itzama(c, t): [c.spike((-8, y), pi + y * .05, 20, 4, PLU[i % 3] if isinstance(PLU, list) else (JAD, ROJ, GOLD)[i % 3]) for i, y in enumerate((-8, -3, 3, 8))]; c.ball((2, 0), 13, 12, JAD, 'metal'); [c.ball((x, -4), 3, 3, (K,) * 5, line=False) or orb(c, (x, -4), 1.6, ORA) for x in (0, 9)]; c.poly([(-2, 4), (13, 4), (11, 9), (0, 9)], (K,) * 5); [c.spike((x, 4), pi / 2, 5, 1.6, BONE) for x in (0, 5, 10)]; c.ball((-6, -11), 4, 4, JAD)
def e_itzama(c, t):      # la serpiente emplumada
    H = 86 * g(t); Q = [(18 * sin(i * .9 + .5) * (1 - i / 14), 2 - H * i / 9) for i in range(10)]; [c.spike(q, s * .4 + (pi if s < 0 else 0) - s * .8, 17, 4, (ROJ, GOLD, JAD)[i % 3]) for i, q in enumerate(Q[2:9]) for s in (-1, 1)]; c.tube(Q, [11 - i * .4 for i in range(10)], JAD, 'scale'); h = Q[-1]; [c.spike(add(h, -4, -4), -pi / 2 - .9 + i * .45, 24, 4.4, (ROJ, GOLD, JAD)[i % 3]) for i in range(5)]; c.ball(h, 12, 9, JAD, 'scale'); c.tube([h, add(h, 18, 3)], [8, 5], JAD, 'scale'); c.tube([add(h, 2, 6), add(h, 15, 13)], [4, 3], JAD); [c.spike(add(h, 11 + i * 5, 6), pi / 2, 8, 2, BONE) for i in range(2)]; orb(c, add(h, 4, -3), 2.6, ORA)
def b_arconte(c, t): a = t * pi / 9; [c.spike(at((-4, 0), a * k, 3), y, 24, 5.4, OBS) for k, y in ((1, 0), (2, .5), (3, -.5))]; c.spike((-6, 0), pi, 13, 5, OBS); c.crack((-8, 0), (14, 0), RED, 3, 2, t); orb(c, (-3, 0), 3.4, RED)
def e_arconte(c, t): [up(c, x, x * .016, L, w, OBS, t, x * -.006) for x, L, w in ((-36, 46, 8), (38, 40, 8), (-20, 70, 10), (22, 78, 10), (0, 104, 13))]; [c.crack((x, -2), (x * 1.1, -L * g(t)), RED, x + 50, 2, t) for x, L in ((-20, 46), (22, 52), (0, 74))]; c.ball((0, 0), 42, 5, (ORA[0], ORA[1], ORA[2], ORA[3], ORA[3]))
def b_dama(c, t):
    f = (1, .7, .3, .15, .4, .8)[t]; [c.poly([(-2, 0), (-10, s * 20 * f), (6, s * 23 * f), (9, s * 9 * f), (3, 0)], BRU) or c.ball((0, s * 13 * f), 3.4, max(1, 3.4 * f), (VIO[1], VIO[2], VIO[2], VIO[3], (255, 255, 255)), line=False) for s in (-1, 1)]; c.limb((-9, 0), (9, 0), 2.4, 2.4, NEG, 'fur'); [c.spike((9, s), s * .5, 9, 1, BONE, s * .5) for s in (-1, 1)]
def e_dama(c, t):      # rosas de bruma
    for i, (x, L, b_) in enumerate(((-28, 44, -.5), (28, 50, .5), (-10, 74, .4), (12, 88, -.4))):
        q = c.spike((x * .5, 2), -pi / 2 + x * .012, L * g(t), 3.4, VID, b_); [c.spike(mix((x * .5, 2), q, k), (.3 if j % 2 else pi - .3), 7, 1.8, VID) for j, k in enumerate((.25, .45, .65))]; r = 11 * g(t); [c.ball(at(q, a * 2 * pi / 5 + i, r * .6), r * .7, r * .55, BRU) for a in range(5)]; c.ball(q, r * .5, r * .5, ROJ); c.dots([q], ROJ[4])
    [c.ball((x, -3), 14, 6, BRU, line=False) for x in (-26, 0, 26)]
def b_micelia(c, t): [c.ball(at((0, 0), i * pi / 4 + t * .3, 11), 4.4, 4.4, ESPO if i % 2 else SET) for i in range(8)]; c.ball((0, 0), 11, 11, SET, 'rot'); [c.ball(q, 2.4, 2, LAM, line=False) for q in ((-4, -4), (4, 2), (-2, 5), (5, -5))]; [c.dots([(-15 - i * 4, 8 * sin(t + i * 2))], ESPO[3], True) for i in range(4)]
def e_micelia(c, t):
    for x, L, r, col in ((-32, 30, 12, ROJ), (32, 38, 13, SET), (-14, 60, 16, SET), (15, 50, 14, ROJ), (0, 80, 21, SET)): L *= g(t); r *= g(t); z = (x + 2 * sin(t), -L); c.tube([(x, 2), (x - 3, -L * .5), z], [r * .32, r * .26, r * .3], LAM); c.ball(z, r, r * .6, col); c.limb(add(z, -r * .8, r * .3), add(z, r * .8, r * .3), 2, 2, LAM); [c.ball(add(z, r * a, -r * b_), 2.6, 2, LAM, line=False) for a, b_ in ((-.5, .1), (.1, .35), (.5, .05))]
    [c.dots([(cos(i * 2.4) * (12 + 6 * t), -20 - (i * 13 + t * 9) % 84), (cos(i * 2.4) * (12 + 6 * t) + 1, -20 - (i * 13 + t * 9) % 84)], ESPO[3], True) for i in range(14)]
def b_kragg(c, t): a = t * pi / 18; [c.poly([at((0, 0), a + i * pi / 4 - .2, 10), at((0, 0), a + i * pi / 4 - .14, 17), at((0, 0), a + i * pi / 4 + .14, 17), at((0, 0), a + i * pi / 4 + .2, 10)], RUST) for i in range(8)]; c.ball((0, 0), 12, 12, RUST, 'metal'); c.ball((0, 0), 5, 5, IRON, 'metal'); c.ball((0, 0), 2, 2, (K,) * 5, line=False)
def e_kragg(c, t):      # la broca sale de la tierra
    H = 98 * g(t); c.spike((0, 4), -pi / 2, H, 22, STEEL); n = 9
    for i in range(n): k = ((i + t * .5) % n) / n; r = 22 * (1 - k); y = 2 - H * k; c.limb((-r, y), (r, y - 7 * (1 - k)), 2, 2, IRON, 'metal')
    rocks(c, t, PIE, 11, 46); [c.dots([(s * (14 + 5 * t), -30 - 6 * t + i * 9), (s * (15 + 5 * t), -30 - 6 * t + i * 9)], ORA[3], True) for s in (-1, 1) for i in range(4)]
def b_reybruma(c, t): [c.ball((-9 - i * 6, 3 * sin(t + i)), 9 - i * 2, 7 - i * 1.4, BRU, line=False) for i in reversed(range(4))]; c.poly([(-9, 7), (11, 7), (14, -10), (7, -2), (1, -13), (-5, -2), (-12, -10)], GOLD); [orb(c, q, 2.4, BLU) for q in ((-6, 3), (1, 3), (8, 3))]; c.ball((1, -13), 2.4, 2.4, GOLD)
def e_reybruma(c, t):      # lapidas con su corona
    for x, L, w, a in ((-32, 42, 9, -.14), (32, 48, 9, .12), (-11, 66, 11, -.05), (13, 80, 12, .05)): v = J.wf((x, 3), -pi / 2 + a); h = L * g(t); c.poly([v(0, -w), v(h * .8, -w), v(h, -w * .4), v(h, w * .4), v(h * .8, w), v(0, w)], STONE); c.limb(v(h * .45), v(h * .85), 1.6, 1.6, NEG); c.limb(v(h * .7, -w * .5), v(h * .7, w * .5), 1.6, 1.6, NEG)
    [c.ball((x + 4 * sin(t + x), -5), 17, 8, BRU, line=False) for x in (-34, -10, 14, 36)]; [fire(c, (x, -4), 5, 26, P(t), BLU, x) for x in (-22, 1, 24)]
def b_escamas(c, t): c.limb((-26, 0), (12, 0), 1.8, 1.8, BONE); [c.spike((8, y), 0 if y == 0 else -.05 * y / 7, 19 if y == 0 else 14, 3, TIB if y == 0 else BONE) for y in (-7, 0, 7)]; c.limb((8, -7), (8, 7), 2.2, 2.2, GOLD, 'metal'); [c.dots([(-16 - i * 3, 5 * sin(t + i * 2)), (-15 - i * 3, 5 * sin(t + i * 2))], AGU[4], True) for i in range(3)]
def e_escamas(c, t):      # el tiburon salta
    k = g(t); H = 84 * k; h = (0, -H); c.tube([(0, 6), (0, -H * .4), h], [19, 20, 13], TIB); c.poly([(-15, -H * .25), (-44, -H * .15), (-18, -H * .55)], TIB); c.poly([(15, -H * .25), (44, -H * .15), (18, -H * .55)], TIB); c.ball((0, -H * .92), 15, 16, SANG_); c.ball((0, -H * .92), 11, 12, (K,) * 5, line=False); [c.spike(add(at((0, -H * .92), i * pi / 5, 14), 0, 0), i * pi / 5 + pi, 8, 2.8, BONE) for i in range(10)]; [orb(c, (s * 17, -H * .7), 2.6, RED) for s in (-1, 1)]; [c.ball((x, -3 - 9 * abs(sin(t * .5 + x))), 11, 9, AGU, 'wet') for x in (-36, -18, 0, 18, 36)]
def b_escarabajo(c, t): f = 1 if t % 2 else .5; [c.ball((-6, s * 12 * f), 15, 5, (VIO[1], VIO[2], VIO[2], VIO[3], (255, 255, 255)), '', s * .4) for s in (-1, 1)]; c.ball((0, 0), 11, 7, QUI, 'chitin'); c.ball((10, 0), 5, 5, QUI); [c.spike((13, s * 2), s * .5, 11, 2.7, GOLD, -s * .9) for s in (-1, 1)]; orb(c, (10, -2), 1.7, ORA)
def e_escarabajo(c, t):      # mandibulas de la arena
    k = g(t); [c.spike((s * 30, 3), -pi / 2 + s * .5, 92 * k, 12, QUI, -s * 1.5) for s in (-1, 1)]; [c.spike((s * (33 - i * 2), -24 * k - i * 17 * k), -pi / 2 - s * 1.1, 14, 4, GOLD) for s in (-1, 1) for i in range(3)]; [c.ball((x, -3), 13, 8 + 2 * sin(t + x), R('5A4020 8C6A34 C09850 E4C880 FFF0C0')) for x in (-36, -18, 0, 18, 36)]; rocks(c, t, GOLD, 7)
def b_ursula(c, t): a = t * pi / 3; [c.spike(at((0, 0), a + i * pi / 3, 8), a + i * pi / 3, 10, 2.8, BARK2) for i in range(6)]; c.ball((0, 0), 11, 10, ROJ, 'wet'); c.ball((-4, -4), 3, 2, (ROJ[4],) * 5, line=False); c.limb((0, -9), (2, -15), 1.6, 1.4, BARK2); c.ball((7, -14), 5, 2.6, HOJ, '', -.4)
def e_ursula(c, t):
    k = g(t); H = 66 * k; [c.spike((0, 0), a, 34, 5, BARK2, b_) for a, b_ in ((-.2, .3), (pi + .2, -.3), (-.6, .6), (pi + .6, -.6))]; c.tube([(0, 2), (4, -H * .5), (0, -H)], [9, 7, 6], BARK2, 'rot'); [c.tube([(2, -H * .6), (s * 20, -H * .95)], [4, 3], BARK2) for s in (-1, 1)]; [c.ball((x * k, -H - y * k), r * k, r * .8 * k, HOJ, 'rot') for x, y, r in ((-22, 0, 14), (22, 2, 14), (-10, 16, 15), (11, 18, 15), (0, 4, 16))]; [c.ball((x * k, -H - y * k), 3, 3, ROJ) for x, y in ((-18, 4), (14, 14), (4, 0), (-6, 20))]
def b_minoab(c, t): a = t * pi / 6; [c.spike(at((0, 0), a + i * pi / 4, 9), a + i * pi / 4, 12, 3.4, STEEL) for i in range(8)]; c.ball((0, 0), 12, 12, ABS, 'metal'); c.crack((-8, -5), (8, 5), RED, 2, 2, t); orb(c, (2, 0), 4, RED)
def e_minoab(c, t):      # el suelo abre la boca
    k = g(t); c.ball((0, -13 * k), 46, 17 * k, SANG_, 'wet'); c.ball((0, -13 * k), 39, 12 * k, (K,) * 5, line=False); [c.spike((x, 2 - (1 - (x / 44) ** 2) * -2), -pi / 2, 24 * k, 5, BONE) for x in range(-36, 40, 12)]; [c.spike((x, -13 * k - 16 * k * math.sqrt(max(0, 1 - (x / 46) ** 2))), pi / 2 if t > 3 else -pi / 2, 17 * k, 4.4, BONE) for x in range(-30, 34, 12)]; c.tube([(0, -10), (6 * sin(t), -42 * k), (16 * sin(t + 1), -76 * k)], [9, 7, 3], SANG_, 'wet'); [orb(c, (x, -34 * k - 5), 2.4, RED) for x in (-34, 34)]
def b_guardiana(c, t): f = 5 * sin(t * pi / 3); c.poly([(-17, -9 + f), (0, -5), (17, -9 - f), (17, 7 - f), (0, 11), (-17, 7 + f)], PAP); [c.line((-13, -4 + i * 4 + f * .6), (-2, -1 + i * 4), TIN[1], on=True) or c.line((3, -1 + i * 4), (13, -4 + i * 4 - f * .6), TIN[1], on=True) for i in range(3)]; orb(c, (0, 2), 4, RED); [c.dots([(-20 - i * 3, 5 * sin(t + i * 2))], TIN[4], True) for i in range(3)]
def e_guardiana(c, t):      # el libro se abre y las letras suben
    k = g(t); [c.poly([(0, 2), (s * 42, -8 - 20 * k), (s * 40, -14 - 26 * k), (0, -8)], CAS) or c.poly([(0, -4), (s * 20, -15 - 12 * k), (s * 38, -12 - 24 * k), (s * 36, -18 - 30 * k), (s * 18, -24 - 16 * k), (0, -13)], PAP) for s in (-1, 1)]
    for i in range(11): y = (i * 17 + t * 10) % 92; x = 26 * sin(i * 2.1 + t * .3) * (1 - y / 130); z = (x, -18 - y); [c.line(z, add(z, 5, -6), TIN[4], True), c.line(z, add(z, -4, -5), TIN[3], True)] if i % 2 else [c.ball(z, 3.4, 4, TIN), c.dots([z], TIN[4])]
    c.poly([(-6, -14), (6, -14), (16 * k, -104 * k), (-16 * k, -104 * k)], (TIN[2], TIN[2], TIN[3], TIN[3], TIN[4])) if t in (2, 3) else None; c.ball((0, -54 * k), 11, 8, (TIN[1], PAP[3], PAP[4], PAP[4], PAP[4])); orb(c, (0, -54 * k), 4.4, RED); c.dots([(0, -54 * k)], K)
def b_carcelero(c, t): J.chain(c, (-30, 2 * sin(t)), (-4, 0), 3 * sin(t * 1.05), IRON, 7, 3); c.tube([(-4, 0), (8, -7), (18, -3), (19, 7), (10, 12), (3, 8)], [4, 4.4, 4.4, 3.6, 2.6, .8], STEEL, 'metal')
def e_carcelero(c, t):      # la jaula se cierra
    k = min(1, t / 3); [c.tube([(x, 2), (x * (1.1 + .5 * (1 - k)), -44), (x * (1.6 - 1.5 * k), -88 + 8 * abs(x) / 30)], [2.6, 2.6, 2.6], IRON, 'metal') for x in (-32, -19, -6, 7, 20, 33)]; t > 1 and [c.tube([(-34, y), (0, y + 7), (34, y)], [2.6] * 3, IRON, 'metal') for y in (-24, -56)]; t > 2 and [c.ball((0, -92), 7, 7, IRON, 'metal'), J.chain(c, (0, -98), (6, -118), 0, IRON, 4, 3)]; c.ball((0, 0), 38, 5, IRON, 'metal'); [fire(c, (x, -14 - 4 * sin(t + x)), 7, 26, P(t), BLU, x) for x in (-14, 12)]
def b_capataz(c, t): trail(c, t, ORA); c.poly([(-13, 7), (13, 7), (9, -7), (-9, -7)], MAG); c.poly([(-9, -7), (9, -7), (15, -11), (-4, -11)], (MAG[2], MAG[3], MAG[4], MAG[4], (255, 255, 255))); c.poly([(13, 7), (9, -7), (15, -11), (18, 2)], ROC); [c.dots([(x, 9 + (t + x) % 4)], MAG[3], True) for x in (-8, 0, 7)]
def e_capataz(c, t):      # un horno que revienta
    k = g(t); H = 60 * k; c.poly([(-25, 3), (25, 3), (17, -H), (-17, -H)], HOR); c.limb((-20, -H), (20, -H), 4.4, 4.4, RUST, 'metal'); c.limb((-24, -H * .4), (24, -H * .4), 2.6, 2.6, RUST, 'metal'); c.ball((0, -13), 12, 11 * k, (K, ORA[1], ORA[2], ORA[3], (255, 255, 255))); [c.limb((x, -3), (x, -22 * k), 1.6, 1.6, IRON) for x in (-6, 0, 6)]; [fire(c, (x, -H), 9, 44 * k * m, P(t), ORA, x) for x, m in ((-9, .8), (9, .9), (0, 1.2))]; [c.ball((s * (20 + 4 * t + i * 5), -H * .9 - 24 + 1.8 * (t - 3) ** 2 + i * 13), 4, 5, MAG, 'wet') for s in (-1, 1) for i in range(3)]
def b_archi(c, t): [c.spike((-7, y), pi + .08 * y + .1 * sin(t + y), 20, 2.7, SANG_) for y in (-5, 0, 5)]; c.ball((0, 0), 13, 13, (SANG_[1], PAP[2], PAP[3], PAP[4], (255, 255, 255)), 'wet'); orb(c, (6, 0), 7, ORA); c.ball((8, 0), 2, 5, (K,) * 5, line=False); [c.crack((-9, y), (0, y * .5), RED, y + 50, 1, t) for y in (-6, 6)]
def e_archi(c, t):      # la mano del pacto
    k = g(t); H = 66 * k; [c.dots([(cos(a / 9 * pi) * 44, sin(a / 9 * pi) * 9 - 3), (cos(a / 9 * pi) * 44 + 1, sin(a / 9 * pi) * 9 - 3)], ORA[3], True) for a in range(18)]; c.ball((0, -2), 30, 6, (K, ORA[0], ORA[0], ORA[1], ORA[2])); c.poly([(-15, 3), (15, 3), (11, -H * .55), (-11, -H * .55)], TOG); c.tube([(0, -H * .4), (0, -H * .8)], [8, 9], MUE, 'bone'); z = (0, -H); c.ball(z, 14, 12, MUE, 'bone'); [c.tube([add(z, (i - 2) * 5, -3), add(z, (i - 2) * 11, -19 * k), add(z, (i - 2) * (13 - 4 * (t > 4)), -36 * k)], [4, 3.4, 1.2], MUE, 'bone') for i in range(5)]; orb(c, z, 6, ORA); c.ball(z, 1.8, 4.4, (K,) * 5, line=False)
ECT = VEN; ESP = BLU; CRI = CRY; VER = GRN; PIE_A = PDE; HUM = BRU
# ---------------------------------------------------------------- el tajo: cuatro formas de golpear en los colores de cada uno, y la forma de sus particulas
def s_garra(c, t, col): [c.tube([(cos(A) * r, sin(A) * r * .9) for A in np.linspace(-1.35 + .1 * i, -1.35 + (.9, 1.8, 2.6, 2.6, 2.6)[t], 9)], [max(.6, (3.4, 3.6, 3, 2, 1)[t] * sin(k / 8 * pi)) for k in range(9)], col) for i, r in enumerate((26, 36, 46))]
def s_filo(c, t, col): c.poly([(cos(A) * 48, sin(A) * 43) for A in np.linspace(-1.5 + .25 * max(0, t - 1), -1.5 + (1, 2.1, 3, 3, 3)[t], 14)] + [(cos(A) * r, sin(A) * r * .86) for A, r in zip(np.linspace(-1.5 + (1, 2.1, 3, 3, 3)[t], -1.5 + .25 * max(0, t - 1), 14), 48 - np.sin(np.linspace(0, pi, 14)) * (17, 21, 17, 10, 4)[t])], col); c.tube([(cos(A) * 45, sin(A) * 40) for A in np.linspace(-1.3 + .25 * max(0, t - 1), -1.6 + (1, 2.1, 3, 3, 3)[t], 9)], [max(.6, 2 * sin(k / 8 * pi)) for k in range(9)], (col[3], col[3], col[4], col[4], col[4]))
def s_maza(c, t, col): R_ = (14, 28, 40, 46, 50)[t]; [c.spike((cos(A) * R_ * .6 + 12, sin(A) * R_ * .45 + 20), A, (12, 17, 15, 9, 4)[t], (5, 5, 4, 3, 2)[t], col) for A in np.linspace(-pi, 0, 9)]; [c.crack((12, 20), (12 + cos(A) * R_, 20 + sin(A) * R_ * .35), [col[2], col[3], col[4], col[4]], int(A * 5), 2, t) for A in (.2, 1.4, 2.9)]
def s_boca(c, t, col): k = (1, .6, .1, .1, .4)[t]; [c.spike((x + 6, s * (12 + 24 * k)), -s * pi / 2, (20, 24, 26, 18, 8)[t] * (1 - abs(x) / 70), 4.4, col) for x in range(-32, 36, 11) for s in (-1, 1)]
SHAPES = dict(nieve='..#..|#.#.#|.###.|#.#.#|..#..', gota='..#..|.###.|#####|#####|.###.', brasa='.#.|###|.#.', hoja='..##|.###|###.|#...', espora='.##.|####|####|.##.', alma='.##.|#..#|####|.##.|..#.', cristal='..#..|.###.|#####|.###.|..#..', moneda='.##.|####|#..#|####|.##.', craneo='.###.|#.#.#|.###.|.#.#.', pagina='####|#..#|#..#|####', tuerca='#.#|###|#.#', petalo='.##|###|##.', escama='###|###|.#.', letra='#..#|.##.|.##.|#..#', runa='#.#|##.|#.#|#.#', humo='.###.|#####|.###.', astilla='...#|..#.|.#..|#...')
#           jefe: (proyectil, erupcion, tajo, paleta del tajo, particula, sus colores)
T = dict(JefeFenrak=(b_fenrak, e_fenrak, s_garra, FEN, 'nieve', FEN), JefeGrommash=(b_grommash, e_grommash, s_maza, STONE, 'cristal', GOLD), JefeCentinela=(b_centinela, e_centinela, s_filo, AGU, 'gota', AGU), JefeSenescal=(b_senescal, e_senescal, s_filo, VEN, 'alma', VEN), JefeMinoEscarcha=(b_minoesc, e_minoesc, s_maza, HIE, 'cristal', CRY), JefeAsterionTumbas=(b_tumbas, e_tumbas, s_filo, GOLD, 'moneda', GOLD), JefeCorazonMagma=(b_corazon, e_corazon, s_maza, MAG, 'gota', MAG), JefeMorgra=(b_morgra, e_morgra, s_filo, STEEL, 'moneda', ORO),
    JefeAsterionEterno=(b_eterno, e_eterno, s_maza, GOLD, 'runa', ORO), JefeInfernal=(b_infernal, e_infernal, s_garra, MAG, 'brasa', MAG), JefeDemonioTorre=(b_torre, e_torre, s_filo, TIN, 'letra', TIN), JefeReyCaido=(b_reycaido, e_reycaido, s_filo, CRY, 'astilla', STEEL), JefeReyLobo=(b_reylobo, e_reylobo, s_garra, HOJ, 'hoja', HOJ),
    JefeItzama=(b_itzama, e_itzama, s_garra, JAD, 'petalo', PLU[0]), JefeArconte=(b_arconte, e_arconte, s_filo, OBS, 'astilla', OBS), JefeDamaBruma=(b_dama, e_dama, s_garra, BRU, 'petalo', ROJ), JefeMicelia=(b_micelia, e_micelia, s_maza, SET, 'espora', ESPO), JefeKragg=(b_kragg, e_kragg, s_maza, PIE, 'tuerca', RUST), JefeReyBruma=(b_reybruma, e_reybruma, s_filo, BRU, 'humo', BRU), JefeEscamas=(b_escamas, e_escamas, s_boca, BONE, 'escama', TIB), JefeReinaEscarabajo=(b_escarabajo, e_escarabajo, s_garra, QUI, 'escama', GOLD), JefeUrsula=(b_ursula, e_ursula, s_boca, RAI, 'hoja', HOJ),
    JefeMinoAbismo=(b_minoab, e_minoab, s_maza, ABS, 'runa', SANG_), JefeGuardiana=(b_guardiana, e_guardiana, s_filo, PAP, 'pagina', PAP), JefeCarcelero=(b_carcelero, e_carcelero, s_filo, IRON, 'alma', CRY), JefeCapatazMagma=(b_capataz, e_capataz, s_maza, ORO, 'brasa', AZU), JefeArchibrujo=(b_archi, e_archi, s_garra, TOG, 'craneo', MUE))
def strip(fs, w, h): im = Image.new('RGBA', (w * len(fs), h)); [im.paste(f, (i * w, 0)) for i, f in enumerate(fs)]; return im
def gone(im, k): a = np.array(im); a[np.random.default_rng(5).random(a.shape[:2]) < k] = 0; return Image.fromarray(a)
def make(id):
    b_, e, s, sc, sh, pc = T[id]; os.makedirs(OUT, exist_ok=True)
    def dr(n, foot, fn, *a): c = J.Lienzo_(n, foot); fn(c, *a); return c.done()
    strip([dr(CB, CB // 2, b_, t) for t in range(NB)], CB, CB).save(f'{OUT}/{id}_bolt.png'); strip([gone(dr(CE, 14, e, t), (0, 0, 0, 0, 0, .12, .4, .7)[t]) for t in range(NE)], CE, CE).save(f'{OUT}/{id}_boom.png'); strip([gone(dr(CS, CS // 2, s, t, sc), (0, 0, 0, .3, .6)[t]) for t in range(NS_)], CS, CS).save(f'{OUT}/{id}_slash.png')
    g_ = SHAPES[sh].split('|'); im = Image.new('RGBA', (28, 7))      # cuatro tonos de la misma forma, con borde de luz
    for i in range(4):
        rows = g_ if i % 2 == 0 else [''.join(r[j] for r in g_) for j in range(len(g_[0]))]
        for y, r in enumerate(rows):
            for x, ch in enumerate(r): ch == '#' and im.putpixel((i * 7 + 1 + x, 1 + y), tuple(pc[min(4, 2 + (i + (y == 0)) % 3)]) + (255,))
    im.save(f'{OUT}/{id}_part.png'); return id
if __name__ == '__main__':
    L = sys.argv[2:] if len(sys.argv) > 2 else list(T)
    with Pool(4) as po: print(len(po.map(make, L)), 'jefes')
    if len(sys.argv) > 1 and sys.argv[1] != '-':      # hoja de revision: vuelo, erupcion a mitad y completa, tajo
        cols = 3; o = Image.new('RGBA', (cols * 500, -(-len(L) // cols) * 132), (74, 88, 70, 255))
        for i, id in enumerate(L):
            x, y = i % cols * 500, i // cols * 132; f = lambda k: Image.open(f'{OUT}/{id}_{k}.png').convert('RGBA')
            for q, k, n, w in ((0, 'bolt', 1, 64), (0, 'bolt', 4, 64), (70, 'boom', 1, 128), (190, 'boom', 3, 128), (310, 'slash', 1, 112), (400, 'slash', 2, 112)): s = f(k).crop((n * w, 0, n * w + w, w)); o.paste(s, (x + q, y + (64 if (k, n) == ('bolt', 4) else 0)), s)
            s = f('part').resize((56, 14), 0); o.paste(s, (x + 4, y + 118), s)
        o.save(sys.argv[1])
