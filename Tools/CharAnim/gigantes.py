"""Los otros tres jefes gigantes, dibujados por codigo con el mismo oficio que El Invocador (invocador.py):
  golem  Coloso de Escarcha    orco  Gorgrak el Caudillo    diablo  El Diablo
python Tools/CharAnim/gigantes.py [golem|orco|diablo] -> Nuevos sprites/<jefe>/hoja1.png  (8 x 10 poses)"""
import math, os, random, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from PIL import Image, ImageDraw, ImageChops
import invocador as v
O = v.O = 80; S = v.S = (112 + 2 * O, 104 + 2 * O); GY = 96
from invocador import H, layer, p, shift, tint
sin, cos, pi, rad = math.sin, math.cos, math.pi, math.radians
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
CELL, FOOT, CX = 208, 34, 52
K = H('0B0812')
PAL = {'golem': dict(a=('232C40', '3C4A66', '62769A', '93ABC8', 'D3E6F4'), m=('2A6FC0', '4FB8F0', 'B4F0FF', 'F6FFFF'), d=('1A2032', '2B3650', '46587A')),
       'orco': dict(a=('22361C', '3A5A28', '587F36', '7FA648', 'ABCB66'), m=('8E1F1A', 'D8452A', 'FFB347', 'FFF0C0'), d=('24150F', '452A1C', '6E472C'), i=('2A2D38', '505665', '868F9F', 'CBD3DC'), b=('6B5F4C', 'A89A78', 'E0D6B8'), g=('6E5324', 'B08A3E', 'E8C468')),
       'diablo': dict(a=('38090F', '64121A', '981F22', 'C93A2C', 'F06A44'), m=('C22A12', 'FF7A1E', 'FFCE54', 'FFF8D8'), d=('120A12', '261722', '43293A'), i=('1C1420', '35263A', '594260', '8A6C8E'), b=('3B2A2C', '6E5550', 'B49C88'), g=('6E5324', 'B08A3E', 'E8C468'))}
# the four of the second Hell (2026-12-25): the dragon has a body of his own; the titan and the general wear those of the golem and the orc
PAL['titan'] = dict(a=('24141C', '42242C', '643640', '8C5050', 'BC7A68'), m=('C22A12', 'FF7A1E', 'FFCE54', 'FFF8D8'), d=('1A0E14', '341C24', '56303A'))
PAL['general'] = dict(a=('2A2430', '463C4E', '685A70', '8E8094', 'B8ACB8'), m=('5A14A0', 'A03CF0', 'DC9CFF', 'F8E8FF'), d=('140E1C', '2A2036', '463656'), i=('1E1420', '3E2632', '6E4450', 'B08088'), b=('5C4A40', '94806A', 'C8B696'), g=PAL['orco']['g'])
PAL['dragon'] = dict(a=('2A0A12', '56121A', '8C1E20', 'C4382A', 'F07048'), m=('C22A12', 'FF7A1E', 'FFCE54', 'FFF8D8'), d=('1A0A14', '3C1422', '641E2C'), i=('1C1420', '35263A', '594260', '8A6C8E'), b=('5C3A2A', 'A87850', 'E8C890'), g=PAL['diablo']['g'])
PAL['madre'] = dict(a=('24050E', '4E0A18', '8A1022', 'C01E2E', 'EC5048'), m=('8A0A1E', 'F0283A', 'FF8A74', 'FFF0E4'), d=('100610', '241024', '40203C'), b=('5A4438', 'A88C76', 'EEDFC6'), g=('4E2E1C', '9C6C30', 'E2B45C'))      # her body is in madre.py
BODY = {'titan': 'golem', 'general': 'orco'}
PAL = {k: {q: tuple(map(H, c)) for q, c in d.items()} for k, d in PAL.items()}

def outline(im, c=K): return v.outline(im, c)
def joint(a, b, la, lb, bend):
    dx, dy = b[0] - a[0], b[1] - a[1]; D = max(.1, math.hypot(dx, dy))
    if D > la + lb - .3: q = D / (la + lb - .3); la *= q; lb *= q
    m = (la * la - lb * lb + D * D) / (2 * D); q = math.sqrt(max(0, la * la - m * m)) * bend
    return a[0] + dx * m / D - dy * q / D, a[1] + dy * m / D + dx * q / D
def ell(d, x, y, a, b, c): d.ellipse(p((x - a, y - b), (x + a, y + b)), fill=c)
def cap(cv, a, b, ra, rb, c, bulge=0, line=True):
    """a limb: three tones, lit from the upper left"""
    im, d = layer(); n = max(3, int(math.hypot(b[0] - a[0], b[1] - a[1])))
    for col, off, k in ((c[0], .0, 1), (c[1], -.16, .82), (c[2], -.34, .5)):
        for i in range(n + 1):
            q = i / n; r = ra + (rb - ra) * q + bulge * sin(q * pi); ell(d, a[0] + (b[0] - a[0]) * q + off * r, a[1] + (b[1] - a[1]) * q + off * r, r * k, r * k, col)
    cv.alpha_composite(outline(im) if line else im)
def poly(cv, pts, c, hi=None, lo=None, m=2, line=True):
    im, d = layer(); d.polygon(p(*pts), fill=c); v.shade(im, hi, lo, 1, m); cv.alpha_composite(outline(im) if line else im)
def lines(cv, segs, c, w=1):
    im, d = layer()
    for s in segs: d.line(p(*s), fill=c, width=w)
    cv.alpha_composite(im)
def rock(cv, x, y, rx, ry, seed, c, g=None, rot=0):
    """a boulder with flat faces; g: glowing crack"""
    r = random.Random(seed); n = 9; P = []
    for i in range(n): h = i * 2 * pi / n + r.uniform(-.2, .2); k = r.uniform(.84, 1.08); a, b = cos(h) * rx * k, sin(h) * ry * k; P.append((x + a * cos(rot) - b * sin(rot), y + a * sin(rot) + b * cos(rot)))
    im, d = layer(); d.polygon(p(*P), fill=c[1]); mx, my = x - rx * .18, y - ry * .22; mask = im.getchannel('A')
    for i in range(n):
        a, b = P[i], P[(i + 1) % n]; ux, uy = (a[0] + b[0]) / 2 - x, (a[1] + b[1]) / 2 - y; l = (-ux / rx * .6 - uy / ry * .8)
        d.polygon(p(a, b, (mx, my)), fill=c[4] if l > .82 else c[3] if l > .45 else c[2] if l > -.15 else c[1] if l > -.7 else c[0])
    d.polygon(p(*[(mx + (q[0] - x) * .42, my + (q[1] - y) * .4) for q in P]), fill=c[2]); d.line(p(*[(mx + (q[0] - x) * .42, my + (q[1] - y) * .4) for q in P[4:8]]), fill=c[4])
    if g: a = r.uniform(0, 6.2); d.line(p((mx, my), (x + cos(a) * rx * .4, y + sin(a) * ry * .5), (x + cos(a + .5) * rx * .85, y + sin(a + .5) * ry * .85)), fill=g)
    o = Image.new('RGBA', S); o.paste(im, (0, 0), mask); cv.alpha_composite(outline(o))
def crystal(cv, x, y, L, w, ang, c):
    a = rad(ang); u = (sin(a), -cos(a)); n = (-u[1], u[0]); q = lambda s, k: (x + u[0] * s + n[0] * k, y + u[1] * s + n[1] * k); im, d = layer()
    d.polygon(p(q(0, -w), q(L * .7, -w * .8), q(L, 0), q(L * .7, w * .8), q(0, w)), fill=c[0]); d.polygon(p(q(0, -w), q(L * .7, -w * .8), q(L, 0), q(0, 0)), fill=c[1]); d.line(p(q(2, -w * .5), q(L * .65, -w * .45)), fill=c[2]); d.point(p(q(L * .75, -w * .3)), fill=c[3]); cv.alpha_composite(outline(im))
def blaze(cv, x, y, r, t, c, up=1.0, n=7):
    im, d = layer()
    for col, k in ((c[0], 1), (c[1], .68), (c[2], .4), (c[3], .2)):
        for i in range(n): q = i / n; ell(d, x + sin(i * 1.4 + t * 1.6) * r * .35 * q * 2, y - q * r * 2.2 * up, r * k * (1 - q * .85), r * k * (1 - q * .7), col)
    cv.alpha_composite(im)
def fist(cv, x, y, r, c, f=0, open_=0):
    if open_:
        v.hand(cv, x, y, f, r / 3.3, .25, (c[3], c[2], c[1]), .42, 4); return
    cap(cv, (x - r * .2, y), (x + r * .2, y), r, r, c[1:4]); lines(cv, [((x + (i - 1) * r * .5, y + r * .1), (x + (i - 1) * r * .5 + 1, y + r * .75)) for i in range(3)], c[0])
def orb(cv, x, y, r, t, c):
    im, d = layer()
    for k, q in ((1, 0), (.72, 1), (.4, 3)): ell(d, x, y, r * k, r * k, c[q])
    for i in range(7): g = i * .9 + t; d.line(p((x + cos(g) * (r + 1), y + sin(g) * (r + 1)), (x + cos(g) * (r + 4), y + sin(g) * (r + 4))), fill=c[1 + i % 2])
    cv.alpha_composite(im)

# ---------------------------------------------------------------- weapons: hand, angle (0 up, + forward), glow
def axe(cv, x, y, ang, glow, t, c):
    a = rad(ang); u = (sin(a), -cos(a)); n = (-u[1], u[0]); q = lambda s, k=0: (x + u[0] * s + n[0] * k, y + u[1] * s + n[1] * k); im, d = layer(); i = c['i']
    d.line(p(q(-26), q(40)), fill=c['d'][1], width=4); d.line(p(q(-26, -1), q(40, -1)), fill=c['d'][2])
    for s in range(-22, 14, 6): d.line(p(q(s, -2), q(s + 3, 2)), fill=c['b'][1])
    for sg, w in ((1, 23), (-1, 15)):
        d.polygon(p(q(39, sg * 2), q(47, sg * w * .72), q(43, sg * w), q(31, sg * w * 1.06), q(19, sg * w), q(16, sg * w * .72), q(24, sg * 2)), fill=i[1])
        d.polygon(p(q(38, sg * 3), q(44, sg * w * .66), q(31, sg * w * .72), q(20, sg * w * .66), q(26, sg * 3)), fill=i[2] if sg > 0 else i[0])
        d.line(p(q(44, sg * w * .98), q(31, sg * w * 1.02), q(19, sg * w * .96)), fill=i[3] if not glow else c['m'][2], width=2)
        d.point(p(q(28, sg * w * .92), q(35, sg * w * .94)), fill=i[0])
    d.polygon(p(q(40, -3), q(52), q(40, 3)), fill=i[2]); ell(d, *q(31), 3.4, 3.4, c['b'][2]); d.point(p(q(32, -1), q(32, 1)), fill=K); im = outline(im)
    if glow > 1: d = ImageDraw.Draw(im); d.line(p(q(45, 25), q(31, 27), q(17, 25)), fill=c['m'][1], width=2)
    cv.alpha_composite(im)
def trident(cv, x, y, ang, glow, t, c):
    a = rad(ang); u = (sin(a), -cos(a)); n = (-u[1], u[0]); q = lambda s, k=0: (x + u[0] * s + n[0] * k, y + u[1] * s + n[1] * k); im, d = layer(); i = c['i']
    d.line(p(q(-34), q(36)), fill=i[1], width=4); d.line(p(q(-34, -1), q(36, -1)), fill=i[3])
    for s in (-20, -2, 16): d.line(p(q(s, -3), q(s, 3)), fill=c['g'][1], width=2)
    d.line(p(q(50, -11), q(40, -12), q(33, -7), q(31), q(33, 7), q(40, 12), q(50, 11)), fill=i[2], width=4)
    for k, L in ((-11, 60), (0, 68), (11, 60)): d.polygon(p(q(L - 22, k - 3.4), q(L, k), q(L - 22, k + 3.4)), fill=c['m'][1] if glow else i[3]); d.line(p(q(L - 20, k), q(L - 4, k)), fill=c['m'][3] if glow else c['b'][2])
    ell(d, *q(33), 4, 4, c['g'][1]); ell(d, *q(33), 2, 2, c['m'][2]); im = outline(im)
    if glow > 1:
        for k in (-11, 0, 11): blaze(im, *q(60, k), 4, t + k, c['m'], 1.1, 5)
    cv.alpha_composite(im)

# ---------------------------------------------------------------- heads
def head_golem(cv, x, y, P, c):
    a, m = c['a'], c['m']; mo = P['mouth']
    crystal(cv, x - 7, y - 5, 15, 3, -28, m); crystal(cv, x + 6, y - 7, 13, 2.6, 16, m); crystal(cv, x - 1, y - 7, 21, 3.6, -6, m)
    rock(cv, x + 1, y + 9 + mo, 10, 6, 11, (a[0], a[0], a[1], a[2], a[2]))
    if mo > 1: poly(cv, ((x - 5, y + 4), (x + 11, y + 4), (x + 9, y + 6 + mo), (x - 3, y + 6 + mo)), m[0] if mo < 4 else m[2], line=False)
    rock(cv, x, y, 13, 9, 5, a); poly(cv, ((x - 10, y - 2), (x + 3, y), (x + 14, y - 3), (x + 13, y - 6), (x + 1, y - 5), (x - 11, y - 6)), a[3], a[4], a[1], 1)
    if P['eyes']: q = m[1 + (P['eyes'] > 1)]; lines(cv, [((x - 5, y + 1), (x - 1, y + 2)), ((x + 6, y + 2), (x + 11, y + 1))], q, 2); lines(cv, [((x - 3, y + 1), (x - 2, y + 1)), ((x + 8, y + 1), (x + 9, y + 1))], m[3])
    else: lines(cv, [((x - 5, y + 2), (x - 1, y + 2)), ((x + 6, y + 2), (x + 11, y + 2))], a[0], 2)
    if P['eyes'] > 1: lines(cv, [((x - 6, y), (x - 11, y - 4)), ((x + 12, y), (x + 15, y - 5))], m[1])
def head_orco(cv, x, y, P, c):
    a, b, m = c['a'], c['b'], c['m']; mo = P['mouth']; w = sin(P['t'] * pi / 4) * 2
    poly(cv, ((x - 4, y - 11), (x - 8, y - 20), (x - 19, y - 22 + w), (x - 27, y - 13 + w), (x - 19, y - 16 + w), (x - 14, y - 11), (x - 9, y - 7)), c['d'][0], c['d'][2]); lines(cv, [((x - 8, y - 14), (x - 3, y - 13))], c['g'][2], 2)
    poly(cv, ((x - 8, y - 2), (x - 21, y - 9), (x - 17, y + 2), (x - 9, y + 5)), a[2], a[3], a[1]); lines(cv, [((x - 18, y - 1), (x - 17, y + 4), (x - 15, y + 1))], c['g'][2])
    poly(cv, ((x - 9, y + 5), (x - 8, y + 13 + mo), (x - 1, y + 17 + mo), (x + 11, y + 16 + mo), (x + 15, y + 9 + mo), (x + 14, y + 5)), a[2], a[3], a[1], 3)
    if mo: poly(cv, ((x - 4, y + 7), (x + 14, y + 7), (x + 12, y + 9 + mo), (x - 2, y + 10 + mo)), H('3A0C12'), line=False); lines(cv, [((i, y + 8), (i, y + 9)) for i in range(int(x) - 2, int(x) + 13, 3)], b[2])
    poly(cv, ((x - 10, y - 4), (x - 7, y - 11), (x + 1, y - 14), (x + 9, y - 12), (x + 14, y - 5), (x + 17, y + 4), (x + 13, y + 8), (x - 4, y + 8), (x - 10, y + 4)), a[2], a[4], a[1], 3)
    poly(cv, ((x - 6, y - 5), (x + 4, y - 3), (x + 16, y - 6), (x + 15, y - 9), (x + 4, y - 7), (x - 6, y - 9)), a[3], a[4], a[1], 1, False)
    lines(cv, [((x - 7, y + 3), (x + 15, y + 3)), ((x - 8, y + 2), (x + 3, y + 2))], m[0], 2)
    e = m[2] if P['eyes'] else a[0]; lines(cv, [((x, y - 2), (x + 4, y - 1)), ((x + 10, y - 1), (x + 13, y - 2))], K, 3); lines(cv, [((x + 1, y - 1), (x + 3, y - 1)), ((x + 11, y - 1), (x + 12, y - 1))], e, 2)
    if P['eyes'] > 1: lines(cv, [((x - 1, y - 2), (x - 6, y - 6)), ((x + 14, y - 2), (x + 18, y - 6))], m[1])
    lines(cv, [((x + 5, y - 10), (x + 1, y - 4), (x - 2, y + 7))], a[4]); lines(cv, [((x + 7, y + 3), (x + 8, y + 4)), ((x + 11, y + 4), (x + 12, y + 3))], K, 2); lines(cv, [((x + 9, y + 5), (x + 10, y + 7), (x + 11, y + 5))], c['g'][2])
    for X, L in ((-2, 11), (13, 10)): poly(cv, ((x + X - 2, y + 11 + mo), (x + X - 2, y + 5), (x + X + (1 if X < 5 else 2), y + 11 + mo - L - 1), (x + X + 2, y + 11 + mo)), b[2], None, b[1], 1)
def head_diablo(cv, x, y, P, c):
    a, b, m = c['a'], c['b'], c['m']; mo = P['mouth']; t = P['t']; f = 5 + 2 * P['core']
    blaze(cv, x + 2, y - 8, f, t, m, 1.25, 8)
    for s in (-1, 1):                                              # the great horns
        pts = [(x + 2 + s * 7, y - 7), (x + 2 + s * 17, y - 9), (x + 2 + s * 25, y - 17), (x + 2 + s * 25, y - 28), (x + 2 + s * 18, y - 36)]; im, d = layer()
        for i in range(24):
            q = i / 23 * 4; j = min(3, int(q)); u = q - j; h = lambda n: pts[max(0, min(4, n))]
            C = [.5 * (2 * h(j)[k] + (h(j + 1)[k] - h(j - 1)[k]) * u + (2 * h(j - 1)[k] - 5 * h(j)[k] + 4 * h(j + 1)[k] - h(j + 2)[k]) * u * u + (3 * h(j)[k] - h(j - 1)[k] - 3 * h(j + 1)[k] + h(j + 2)[k]) * u ** 3) for k in (0, 1)]
            r = 4.6 * (1 - i / 23) + .7; ell(d, *C, r, r, b[0]); ell(d, C[0] - r * .3, C[1] - r * .3, r * .6, r * .6, b[1] if i % 4 else b[2])
        cv.alpha_composite(outline(im))
    poly(cv, ((x - 7, y + 2), (x - 21, y - 3), (x - 16, y + 5), (x - 8, y + 8)), a[2], a[3], a[1])
    poly(cv, ((x - 5, y + 9), (x - 3, y + 18 + mo), (x + 5, y + 25 + mo), (x + 11, y + 18 + mo), (x + 13, y + 9)), a[1], a[2], a[0], 2)
    if mo: poly(cv, ((x - 3, y + 9), (x + 12, y + 9), (x + 10, y + 12 + mo), (x - 1, y + 12 + mo)), m[0] if mo < 4 else m[2], line=False)
    poly(cv, ((x - 9, y - 3), (x - 4, y - 10), (x + 3, y - 12), (x + 11, y - 9), (x + 15, y - 2), (x + 14, y + 6), (x + 10, y + 13), (x + 1, y + 13), (x - 5, y + 9)), a[3], a[4], a[1], 3)
    poly(cv, ((x - 7, y - 3), (x + 3, y + 2), (x + 13, y - 4), (x + 12, y - 7), (x + 3, y - 3), (x - 6, y - 7)), a[1], None, None, 1, False)
    e = (a[0], m[2], m[3])[P['eyes']]; lines(cv, [((x - 4, y), (x, y + 2)), ((x + 7, y + 2), (x + 11, y))], K, 3); lines(cv, [((x - 3, y), (x, y + 2)), ((x + 7, y + 2), (x + 10, y))], e, 2)
    if P['eyes'] > 1: lines(cv, [((x - 5, y - 1), (x - 11, y - 6)), ((x + 12, y - 1), (x + 17, y - 6))], m[1])
    lines(cv, [((x + 2, y + 6), (x + 2, y + 7)), ((x + 6, y + 6), (x + 6, y + 7))], K); lines(cv, [((x - 5, y + 4), (x - 1, y + 9)), ((x + 13, y + 3), (x + 10, y + 9))], a[1])
    for i in range(6): X = x - 2 + i * 2.4; lines(cv, [((X, y + 10), (X, y + 12 + (i in (0, 5)) * 3))], b[2])
    poly(cv, ((x + 1, y + 21 + mo), (x + 4, y + 33 + mo + sin(t) * 2), (x + 8, y + 21 + mo)), m[0], m[1]); ell_g = c['g']; lines(cv, [((x - 5, y - 9), (x + 3, y - 7), (x + 11, y - 9))], ell_g[2], 2); lines(cv, [((x + 3, y - 9), (x + 3, y - 6))], m[3], 2)

# ---------------------------------------------------------------- bodies
def wing(cv, x, y, side, k, t, c, far):
    """side -1 back / +1 front; k 0 folded .. 1 spread"""
    a, d3 = c['a'], c['d']; fl = sin(t * pi / 4) * (2 + 3 * k); X = lambda q: x + side * q
    top = (X(14 + 18 * k), y - 26 - 8 * k + fl); tip = (X(24 + 36 * k), y - 12 - 16 * k + fl * 1.5); f = [(X(26 + 30 * k), y + 16 - 6 * k + fl), (X(19 + 20 * k), y + 30 - 4 * k), (X(9 + 10 * k), y + 34 - 2 * k)]
    def dent(q, r): return ((q[0] + r[0]) / 2 + (x - (q[0] + r[0]) / 2) * .26, (q[1] + r[1]) / 2 - 3)
    pts = [(x, y - 2), top, tip, dent(tip, f[0]), f[0], dent(f[0], f[1]), f[1], dent(f[1], f[2]), f[2], (x, y + 14)]
    poly(cv, pts, d3[1] if far else a[0], a[1] if not far else d3[2], d3[0], 3)
    lines(cv, [(top, q) for q in f], d3[2] if far else a[1], 2); lines(cv, [((x, y), top, tip)], a[1] if far else a[2], 4); lines(cv, [((x, y - 1), (top[0], top[1] - 1), (tip[0], tip[1] - 1))], a[2] if far else a[3])
    poly(cv, ((top[0] - 2, top[1]), (top[0] + side * 3, top[1] - 11), (top[0] + 2, top[1] + 1)), c['b'][2])

BASE = dict(t=0, bob=0, lean=0, crouch=0, x0=0, nh=(19, 68), fh=(88, 66), nf=(34, 0), ff=(70, 0), wa=-14, glow=0, mouth=0, eyes=1, core=1, headd=(0, 0), wing=.35, open=0, orb=0, two=False, weapon=True, dis=0, ash=False, aura=0, front=False, head=True)
def spline(P, n):
    out = []; m = len(P) - 1; h = lambda k: P[max(0, min(m, k))]
    for i in range(n):
        q = i / (n - 1) * m; j = min(m - 1, int(q)); u = q - j
        out.append(tuple(.5 * (2 * h(j)[k] + (h(j + 1)[k] - h(j - 1)[k]) * u + (2 * h(j - 1)[k] - 5 * h(j)[k] + 4 * h(j + 1)[k] - h(j + 2)[k]) * u * u + (3 * h(j)[k] - h(j - 1)[k] - 3 * h(j + 1)[k] + h(j + 2)[k]) * u ** 3) for k in (0, 1)))
    return out
def tube(cv, P, r0, r1, c, n=40, belly=None, spikes=None, bulge=0):
    """a long body part (neck, tail) along a curve, with its spikes behind and its plates in front"""
    Q = spline(P, n); R = [r0 + (r1 - r0) * i / (n - 1) + bulge * sin(i / (n - 1) * pi) for i in range(n)]
    if spikes:
        for i in range(2, n - 1, 5): x, y = Q[i]; a, b = Q[max(0, i - 1)], Q[min(n - 1, i + 1)]; L = max(.1, math.hypot(b[0] - a[0], b[1] - a[1])); u = ((b[0] - a[0]) / L, (b[1] - a[1]) / L); w = (u[1], -u[0]) if spikes > 0 else (-u[1], u[0]); r = R[i]; poly(cv, ((x + w[0] * r * .7 - u[0] * 3, y + w[1] * r * .7 - u[1] * 3), (x + w[0] * (r + 7) - u[0] * 3, y + w[1] * (r + 7) - u[1] * 3), (x + w[0] * r * .7 + u[0] * 3, y + w[1] * r * .7 + u[1] * 3)), c['b'][1], c['b'][2], c['b'][0])
    im, d = layer(); a = c['a']
    for col, off, k in ((a[1], 0, 1), (a[2], -.16, .8), (a[3], -.36, .46)):
        for (x, y), r in zip(Q, R): ell(d, x + off * r, y + off * r, r * k, r * k, col)
    if belly:
        for i in range(1, n - 1): (x, y), r = Q[i], R[i]; a_, b_ = Q[i - 1], Q[i + 1]; L = max(.1, math.hypot(b_[0] - a_[0], b_[1] - a_[1])); w = (-(b_[1] - a_[1]) / L * belly, (b_[0] - a_[0]) / L * belly); ell(d, x + w[0] * r * .62, y + w[1] * r * .62, r * .42, r * .42, c['b'][1] if i % 4 else c['m'][0])
    cv.alpha_composite(outline(im)); return Q

def draw_dragon(P):
    """Ignarath: four legs, a long neck, a tail with a mace and wings as wide as the arena. Same poses as the other giants."""
    c = PAL['dragon']; a, m, D, b = c['a'], c['m'], c['d'], c['b']; t, x0, lean, cr = P['t'], P['x0'], P['lean'], P['crouch']; air = min(0, P.get('air', 0)) * 2.2; y0 = P['bob'] + air + cr * .55; cv = Image.new('RGBA', S)
    X = lambda x, y: (x + x0 + lean * (60 - y) / 60 * .5, y + y0)
    hip, chest = X(18, 58), X(54, 50); hx = 92 + x0 + lean * 1.25 + P['headd'][0]; hy = 4 + P['bob'] + air + max(0, lean) * 1.7 + min(0, lean) * .5 + cr * 1.75 + P['headd'][1] * 2
    if P['core'] == 0: hy = min(hy, 86)
    hy = min(hy, 84 + air); k = P['wing']; w8 = sin(t * pi / 4)
    def wing(side, far):
        s0 = X(40 if not far else 52, 38); fl = w8 * (4 + 8 * k); q = lambda x, y: (s0[0] - x, s0[1] + y); e = q(8 + 14 * k, -26 - 20 * k + fl * .4); tip = q(30 + 42 * k, -34 - 28 * k + fl) if not far else q(-6 + 2 * k, -48 - 26 * k + fl)
        if far: e = q(-4, -28 - 12 * k + fl * .4); F_ = [q(-34 - 20 * k, -26 - 22 * k + fl), q(-36 - 16 * k, -4 - 8 * k)]; tip = q(-16 - 22 * k, -46 - 28 * k + fl)
        else: F_ = [q(46 + 40 * k, -8 - 14 * k + fl), q(44 + 26 * k, 12 - 4 * k + fl * .6), q(28 + 14 * k, 24)]
        dent = lambda u, v: ((u[0] + v[0]) / 2 * .78 + s0[0] * .22, (u[1] + v[1]) / 2 * .78 + s0[1] * .22 + 1); pts = [s0, e, tip]; z = tip
        for f in F_: pts += [dent(z, f), f]; z = f
        poly(cv, pts + [(s0[0] + (6 if far else -2), s0[1] + 12)], D[1] if far else a[1], D[2] if far else a[2], D[0], 4); lines(cv, [(e, f) for f in F_], D[2] if far else a[2], 2)
        cap(cv, s0, e, 5, 3.6, a[0:3] if far else a[1:4]); cap(cv, e, tip, 3.6, 1.6, a[0:3] if far else a[1:4]); poly(cv, ((e[0] - 2, e[1]), (e[0] + 1, e[1] - 11), (e[0] + 4, e[1] + 1)), b[2])
    def leg(x, y, f, far, front):
        h = X(x, y); f = (f[0] + x0, GY - 5 - f[1] + min(0, air)); s = a[0:3] if far else a[1:4]; kn = joint(h, (f[0] - 3, f[1] - 5), 17, 15, -1 if front else 1); cap(cv, h, kn, 9 if front else 13, 6.4, s, 1.5); cap(cv, kn, (f[0] - 2, f[1] - 2), 6.2, 5, s); cap(cv, (f[0] - 3, f[1]), (f[0] + 6, f[1] + 1), 5, 4, s)
        for i in range(3): poly(cv, ((f[0] + 2 + i * 4, f[1] + 1), (f[0] + 8 + i * 4, f[1] + 5), (f[0] + 1 + i * 4, f[1] + 5)), b[2] if not far else b[1])
    n, f = P['nf'], P['ff']; dn, df = (n[0] - 34) * .8, (f[0] - 70) * .8
    wing(1, True); T = [X(12, 58), (-14 + x0, 72 + y0 * .4), (-34 + x0, 86 + air), (-44 + x0 + 3 * w8, 70 + air), (-34 + x0 + 5 * w8, 54 + air)]
    leg(28, 62, (34 + df, f[1]), True, False); leg(64, 56, (76 + dn, n[1]), True, True); Q = tube(cv, T, 11, 2.6, c, 44, None, -1); e = Q[-1]
    for g in range(0, 360, 60): u = rad(g + 20); poly(cv, ((e[0] + cos(u + 1.2) * 4, e[1] + sin(u + 1.2) * 4), (e[0] + cos(u) * 13, e[1] + sin(u) * 13), (e[0] + cos(u - 1.2) * 4, e[1] + sin(u - 1.2) * 4)), b[1], b[2], b[0])
    blaze(cv, e[0], e[1] + 1, 5, t, m, 1.1, 6)
    # the body
    for i in range(5): x, y = X(14 + i * 10, 40 - (0, 2, 3, 2, 0)[i]); poly(cv, ((x - 5, y + 4), (x - 4, y - 11), (x + 4, y + 4)), b[1], b[2], b[0])
    im, d = layer(); ell(d, *hip, 21, 18, a[1]); ell(d, *chest, 24, 21, a[1]); ell(d, *X(36, 54), 24, 18, a[1]); ell(d, hip[0] - 3, hip[1] - 4, 16, 12, a[2]); ell(d, chest[0] - 3, chest[1] - 5, 18, 14, a[2]); ell(d, *X(34, 48), 20, 11, a[2]); ell(d, hip[0] - 5, hip[1] - 9, 9, 5, a[3]); ell(d, chest[0] - 6, chest[1] - 11, 11, 6, a[3])
    for i in range(7): x, y = X(18 + i * 8, 69 - abs(i - 3) * .8); ell(d, x, y, 5, 4.6, b[1]); ell(d, x - 1, y - 1.5, 3.4, 2, b[2])
    g = P['core']
    if g:
        for i in range(4 + g): x, y = X(22 + i * 7, 58 + sin(i * 2.1) * 5); d.line(p((x, y - 5), (x + 2, y), (x - 1, y + 5)), fill=m[min(3, g)] if i % 2 else m[1], width=1 + (g > 1))
        x, y = X(66, 52); r = (0, 5, 7, 10)[g]; ell(d, x, y, r + 2, r + 3, m[0]); ell(d, x, y, r, r + 1, m[1]); ell(d, x, y, r * .5, r * .6, m[3])
    for r_ in range(3):
        for i in range(7): x, y = X(10 + i * 8 + r_ * 3, 46 + r_ * 5); d.arc((round(x + O - 3), round(y + O - 2), round(x + O + 3), round(y + O + 3)), 20, 160, fill=a[1] if r_ else a[4])
    cv.alpha_composite(outline(im))
    leg(14, 62, (20 + dn, n[1]), False, False); wing(-1, False); leg(58, 58, (62 + df, f[1]), False, True)
    # neck and head
    N = [X(62, 46), (chest[0] + 26, (chest[1] + hy) / 2 + 12), ((chest[0] + 18) * .5 + hx * .5 - 4 - lean * .3, hy * .72 + chest[1] * .28 - 5), (hx - 6, hy)]; tube(cv, N, 15, 8.4, c, 44, 1, 1)
    mo = P['mouth'] * 1.5; tilt = rad(max(-14, min(38, lean * 1.6 + (cr > 20) * 14))); R = lambda x, y: (hx + x * cos(tilt) - y * sin(tilt), hy + x * sin(tilt) + y * cos(tilt))
    for s_, L in ((-3, 34), (4, 28)):
        H_ = [R(-6 + s_, -7), R(-20 + s_, -14), R(-30 + s_, -26 - (L - 28)), R(-26 + s_, -38 - (L - 28))]; im, d = layer()
        for i, (x, y) in enumerate(spline(H_, 26)): r = 4.6 * (1 - i / 26) + .6; ell(d, x, y, r, r, b[0]); ell(d, x - r * .3, y - r * .3, r * .6, r * .6, b[1] if i % 5 else b[2])
        cv.alpha_composite(outline(im))
    for i, (x, y) in enumerate(((-13, -4), (-16, 3), (-13, 9))): poly(cv, (R(x + 6, y - 3), R(x - 9, y + (i - 1) * 4), R(x + 6, y + 4)), b[1], b[2], b[0])
    J = R; jaw = [J(-8, 6), J(6, 8 + mo * .7), J(24, 6 + mo * 1.3), J(27, 9 + mo * 1.3), J(20, 13 + mo * 1.1), J(4, 14 + mo * .6), J(-8, 11)]; poly(cv, jaw, a[1], a[2], a[0], 2)
    if mo:
        poly(cv, (J(-2, 4), J(24, 4), J(22, 6 + mo * 1.2), J(4, 8 + mo * .6)), m[0] if mo < 5 else m[1], line=False); poly(cv, (J(2, 5), J(18, 5), J(14, 5 + mo * .8)), m[2] if mo > 4 else m[1], line=False)
        for i in range(4): poly(cv, (J(8 + i * 5, 7 + mo * (.75 + i * .16)), J(10 + i * 5, 1 + mo * (.75 + i * .16)), J(12 + i * 5, 7 + mo * (.8 + i * .16))), b[2], line=False)
    poly(cv, (R(-12, -5), R(-4, -11), R(6, -9), R(14, -4), R(26, -4), R(32, 0), R(31, 5), R(22, 6), R(4, 7), R(-8, 8)), a[3], a[4], a[1], 3); poly(cv, (R(24, -4), R(28, -10), R(31, -2)), b[1], b[2])
    for i in range(5): poly(cv, (R(9 + i * 5, 5), R(11 + i * 5, 11 - (i % 2) * 2), R(13 + i * 5, 5)), b[2], line=False)
    poly(cv, (R(-4, -7), R(12, -3), R(10, 0), R(-3, -2)), a[1], line=False); e = (a[0], m[2], m[3])[P['eyes']]; lines(cv, [(R(2, -1), R(8, 1))], K, 4); lines(cv, [(R(3, -1), R(8, 1))], e, 2); lines(cv, [(R(27, -1), R(29, 0))], K, 2)
    if P['eyes'] > 1: lines(cv, [(R(1, -2), R(-7, -7))], m[1])
    if P['orb']: q = J(28, 6 + mo * .5); blaze(cv, q[0] - 4, q[1] + 2, P['orb'] * .9, t, m, .3); orb(cv, *q, P['orb'], t, m)
    A = cv.getchannel('A'); edge = ImageChops.subtract(A, ImageChops.lighter(shift(A, 1, 0), shift(A, 0, 1))); mk = Image.new('L', S); ImageDraw.Draw(mk).rectangle((0, 0, O + 30 + x0, O + 88), fill=255); tint(cv, ImageChops.multiply(edge, mk), m[0]); ImageDraw.Draw(cv).rectangle((0, O + GY + 5, S[0], S[1]), fill=(0, 0, 0, 0))
    if P['aura']:
        im, d = layer()
        for i in range(P['aura'] * 18): x = -40 + (i * 37 + t * 5) % 180; y = GY - 2 - (i * 23 + t * 9) % 120; d.line(p((x, y), (x, y - 1 - i % 3)), fill=m[i % 3])
        im.alpha_composite(cv); cv = im
    return dissolve(cv, P['dis'], c, P['ash']) if P['dis'] else cv

def draw(kind, **kw):
    P = {**BASE, **kw}; c = PAL[kind]
    if kind == 'dragon': return draw_dragon(P)
    if kind == 'madre': import madre; return madre.draw(P)
    kind = BODY.get(kind, kind); a, m, D = c['a'], c['m'], c['d']; t, x0, bob = P['t'], P['x0'], P['bob']; cv = Image.new('RGBA', S)
    air = min(0, P.get('air', 0)); bob -= round({'golem': 3, 'orco': 10, 'diablo': 14}[kind] * max(0, 1 - P['crouch'] / 26))      # long legs
    def T(x, y): k = (GY - y) / 60.0; return x + x0 + P['lean'] * k, y + bob + air + P['crouch'] * k
    hip, chest, hd = T(51, 66), T(52, 40), T(57 + P['headd'][0], 17 + P['headd'][1]); ns, fs = T(27, 38), T(78, 39)
    nh = (P['nh'][0] + x0, P['nh'][1] + bob + air); fh = (P['fh'][0] + x0, P['fh'][1] + bob + air); nf = (P['nf'][0] + x0, GY - 3 - P['nf'][1] + air); ff = (P['ff'][0] + x0, GY - 5 - P['ff'][1] + air)
    if P['two']: q = rad(P['wa']); fh = (nh[0] + sin(q) * 15 + 3, nh[1] - cos(q) * 15) if kind != 'golem' else (nh[0] + 21, nh[1] + 1)
    bk = lambda s: tuple((D[0], D[0], D[1])) if s else D
    # --- behind the body
    if kind == 'golem':
        for X, Y, L, w, g in ((20, 30, 26, 5, -52), (30, 22, 34, 6, -30), (43, 17, 38, 6.5, -12), (60, 18, 30, 5.5, 10), (74, 25, 25, 5, 32)): crystal(cv, *T(X, Y), L * (.6 + .4 * min(1, P['core'])), w, g + P['lean'] * .5, m if P['core'] else (a[1], a[2], a[3], a[4]))
    if kind == 'diablo':
        wing(cv, *T(70, 34), 1, P['wing'], t, c, True); wing(cv, *T(32, 34), -1, P['wing'], t, c, False)
        q = [T(44, 70), T(26, 82), (8 + x0 + 3 * sin(t * pi / 4), 88 + air), (-4 + x0 + 4 * sin(t * pi / 4 + 1), 74 + air), (2 + x0 + 4 * sin(t * pi / 4 + 1), 64 + air)]
        for i in range(4): cap(cv, q[i], q[i + 1], 3.4 - i * .6, 2.8 - i * .6, a[1:4])
        e = q[4]; poly(cv, ((e[0] - 6, e[1] + 1), (e[0] + 1, e[1] - 10), (e[0] + 7, e[1] + 2), (e[0] + 1, e[1] - 1)), a[2], a[3])
    if kind == 'orco':
        for X, L, g in ((30, 44, -17), (70, 38, 12)):
            b = T(X, 40); u = rad(g + P['lean'] * .4); e = (b[0] + sin(u) * L, b[1] - cos(u) * L); lines(cv, [(b, e)], K, 5); lines(cv, [(b, e)], D[2], 3); w = sin(t * pi / 4 + X) * 2; s = -1 if g < 0 else 1
            poly(cv, ((e[0], e[1] + 4), (e[0] + s * 17, e[1] + 6 + w), (e[0] + s * 15, e[1] + 14 + w), (e[0] + s * 19, e[1] + 24 + w), (e[0] + s * 8, e[1] + 20), (e[0] + s * 1, e[1] + 26)), m[0], m[1], H('4A0F12'))
            ell_ = layer(); ell(ell_[1], e[0], e[1] - 1, 4.6, 4.4, c['b'][2]); ell_[1].rectangle(p((e[0] - 2, e[1] + 2), (e[0] + 2, e[1] + 5)), fill=c['b'][1]); ell_[1].point(p((e[0] - 2, e[1] - 1), (e[0] - 1, e[1] - 1), (e[0] + 2, e[1] - 1), (e[0] + 1, e[1] - 1), (e[0], e[1] + 4)), fill=K); cv.alpha_composite(outline(ell_[0]))
    # --- limbs
    def leg(h, f, far):
        if kind == 'golem':
            k = joint(h, (f[0], f[1] - 6), 15, 14, -1); col = (a[0], a[0], a[1], a[2], a[3]) if far else a; rock(cv, (h[0] + k[0]) / 2, (h[1] + k[1]) / 2, 11, 11, 21 + far, col); rock(cv, (k[0] + f[0]) / 2, (k[1] + f[1]) / 2 - 1, 10, 10, 31 + far, col, m[1] if P['core'] else None); rock(cv, f[0] + 2, f[1] - 2, 14, 7, 41 + far, col)
        elif kind == 'orco':
            k = joint(h, (f[0], f[1] - 5), 16, 16, -1); s = a[0:3] if far else a[1:4]; cap(cv, h, k, 10.5, 8, D if not far else bk(1), 1); cap(cv, k, (f[0], f[1] - 5), 7.5, 6.5, s, 1.5); i = c['i']
            poly(cv, ((f[0] - 8, f[1] - 14), (f[0] + 8, f[1] - 14), (f[0] + 9, f[1] - 5), (f[0] + 17, f[1] - 1), (f[0] + 17, f[1] + 3), (f[0] - 9, f[1] + 3)), i[1] if not far else i[0], i[3] if not far else i[1], i[0]); lines(cv, [((f[0] - 7, f[1] - 9), (f[0] + 8, f[1] - 9))], c['g'][1], 2); rock(cv, k[0] + 1, k[1], 6, 6, 3, (i[0], i[0], i[1], i[2], i[3]))
        else:
            kx, ky = (h[0] + f[0]) / 2 + 9, h[1] + (f[1] - h[1]) * .42; an = (f[0] - 7, f[1] - 13); s = a[0:3] if far else a[1:4]; cap(cv, h, (kx, ky), 10.5, 7, s, 1); cap(cv, (kx, ky), an, 6.5, 4, (D[0], D[1], D[2]), 1); cap(cv, an, (f[0], f[1] - 3), 4, 4.4, (D[0], D[1], D[2]))
            for i in range(5): lines(cv, [((an[0] + 2 + i, an[1] - 4 + i * 2), (an[0] - 3 + i, an[1] + 3 + i * 2))], D[2]); 
            poly(cv, ((f[0] - 5, f[1] - 4), (f[0] + 5, f[1] - 4), (f[0] + 11, f[1] + 3), (f[0] + 3, f[1] + 3), (f[0] + 2, f[1]), (f[0], f[1] + 3), (f[0] - 7, f[1] + 3)), c['b'][0], c['b'][2])
            poly(cv, ((kx - 6, ky - 6), (kx + 6, ky - 7), (kx + 8, ky + 1), (kx + 1, ky + 8), (kx - 5, ky + 3)), c['i'][1], c['g'][1], c['i'][0])
    def arm(s, h, far):
        s2 = (s[0], s[1] + 2); bend = 1 if not far else -1
        if h[1] < s[1] - 8: bend = -bend
        if kind == 'golem':
            e = joint(s2, h, 21, 19, bend); col = (a[0], a[0], a[1], a[2], a[3]) if far else a; q = lambda u, w, k: (u[0] + (w[0] - u[0]) * k, u[1] + (w[1] - u[1]) * k)
            lines(cv, [(s2, e, h)], m[0] if P['core'] else a[0], 6); lines(cv, [(s2, e, h)], m[2] if P['core'] else a[1], 2); rock(cv, *q(s2, e, .55), 9.5, 9, 51 + far, col); rock(cv, *q(e, h, .3), 11, 10, 61 + far, col, m[1] if P['core'] else None); rock(cv, *q(e, h, 1), 14.5, 13, 71 + far, col, m[1] if P['core'] else None)
            for i in range(3): rock(cv, h[0] + (i - 1) * 8 + 1, h[1] + 8, 4.8, 5.5, 80 + i, col)
            rock(cv, s[0], s[1] - 3, 16, 14, 91 + far, col); 
            if P['core']: crystal(cv, s[0] - 4 + far * 6, s[1] - 13, 14, 3.4, -24 + far * 44, m); crystal(cv, s[0] + 4 + far * 3, s[1] - 13, 10, 3, 2 + far * 24, m)
        else:
            e = joint(s2, h, 19, 18, bend); sk = a[0:3] if far else a[1:4]; cap(cv, s2, e, 10 if kind == 'orco' else 9, 7.5, sk, 1.5); cap(cv, e, h, 8, 6, sk, 1.8); i = c['i']; q = lambda k, w: (e[0] + (h[0] - e[0]) * k - (h[1] - e[1]) * w, e[1] + (h[1] - e[1]) * k + (h[0] - e[0]) * w)
            poly(cv, (q(.25, .42), q(.88, .4), q(.88, -.4), q(.25, -.42)), i[1] if not far else i[0], i[3] if not far else i[1], i[0]); lines(cv, [(q(.35, .38), q(.35, -.38)), (q(.78, .36), q(.78, -.36))], c['g'][1 + (not far)], 2)
            for k in (.45, .7): u = q(k, -.45); w = q(k, -.85); poly(cv, (q(k - .1, -.42), w, q(k + .1, -.42)), c['b'][2])
    def pauldron(s, far):
        i = c['i']; x, y = s
        if kind == 'orco':
            for X, Y in ((-14, -9), (-5, -17), (6, -17)): poly(cv, ((x + X * .55 - 3, y + Y * .4), (x + X * 1.3, y + Y * 1.25), (x + X * .55 + 4, y + Y * .4)), c['b'][2], None, c['b'][1])
            poly(cv, ((x - 15, y + 5), (x - 14, y - 6), (x - 5, y - 12), (x + 6, y - 11), (x + 13, y - 3), (x + 13, y + 7), (x, y + 10)), i[1] if not far else i[0], i[3], i[0], 3); lines(cv, [((x - 13, y + 3), (x, y + 7), (x + 12, y + 4))], c['g'][2], 2)
            for X in (-8, 1, 9): lines(cv, [((x + X, y - 4), (x + X + 1, y - 4))], i[3], 2)
        else:
            for X, Y in ((-15, -12), (-3, -20)): poly(cv, ((x + X * .5 - 3, y - 4), (x + X * 1.2, y + Y), (x + X * .5 + 5, y - 5)), i[2], i[3], i[0])
            poly(cv, ((x - 14, y + 8), (x - 13, y - 5), (x - 4, y - 11), (x + 7, y - 9), (x + 12, y - 1), (x + 10, y + 9), (x - 2, y + 5)), i[1], i[3], i[0], 3); lines(cv, [((x - 13, y + 7), (x - 2, y + 4), (x + 10, y + 8))], c['g'][2]); lines(cv, [((x - 6, y - 3), (x - 1, y + 1), (x + 5, y - 3))], m[1])
    if not P['front']: 
        arm(fs, fh, True)
        if kind != 'golem': fist(cv, *fh, 6.6, a[0:4] + (a[3],), 0 if fh[1] > fs[1] else -.6, P['open']); pauldron(fs, True)
        if P['orb']: orb(cv, fh[0] + 11, fh[1] - 3, P['orb'], t, m)
    leg((hip[0] + 13, hip[1] + 2), ff, True); leg((hip[0] - 12, hip[1] + 3), nf, False)
    # --- torso
    if kind == 'golem':
        rock(cv, hip[0], hip[1] - 3, 22, 13, 101, a, m[1] if P['core'] else None); rock(cv, *T(30, 42), 17, 18, 102, a); rock(cv, *T(75, 42), 17, 17, 103, (a[0], a[1], a[1], a[2], a[3])); rock(cv, *T(52, 40), 26, 23, 104, a)
        x, y = T(53, 44); g = (0, 9, 11, 14)[P['core']]
        poly(cv, ((x - g, y), (x - g * .4, y - g * 1.1), (x + g * .7, y - g * .9), (x + g, y + g * .2), (x + g * .3, y + g * 1.1), (x - g * .7, y + g * .8)) if g else ((x - 8, y), (x, y - 9), (x + 8, y), (x, y + 9)), m[0] if g else a[0], m[1] if g else None)
        if g: crystal(cv, x, y + g * .75, g * 1.5, g * .42, 4, (m[1], m[2], m[3], m[3])); lines(cv, [((x - g, y), (x - 20, y - 6), (x - 25, y - 2)), ((x + g, y), (x + 19, y + 5)), ((x, y + g), (x - 5, y + 19), (x - 2, y + 24)), ((x - g * .5, y - g), (x - 12, y - 18))], m[1])
        for i in range(6): X, Y = T(32 + i * 8, 59 + (i % 2) * 2); poly(cv, ((X - 2, Y), (X + 2, Y), (X, Y + 7 + i % 3 * 2)), m[2], m[3], m[1], 1)
    elif kind == 'orco':
        poly(cv, (T(20, 37), T(33, 28), T(70, 28), T(86, 38), T(80, 54), T(71, 66), T(34, 67), T(25, 54)), a[2], a[3], a[1], 4)
        im, d = layer(); x, y = T(43, 43); ell(d, x, y, 13, 9, a[3]); x, y = T(66, 43); ell(d, x, y, 12, 9, a[3]); x, y = T(41, 41); ell(d, x, y, 8, 4, a[4]); x, y = T(64, 41); ell(d, x, y, 7, 4, a[4]); x, y = T(54, 58); ell(d, x, y, 17, 9, a[3]); x, y = T(51, 56); ell(d, x, y, 10, 5, a[4]); cv.alpha_composite(im)
        lines(cv, [(T(33, 49), T(43, 53), T(53, 49), T(65, 53), T(77, 48)), (T(54, 36), T(54, 49)), (T(39, 63), T(54, 68), T(69, 62))], a[1]); lines(cv, [(T(36, 36), T(50, 46)), (T(40, 34), T(54, 44))], a[4]); lines(cv, [(T(60, 37), T(74, 41)), (T(59, 41), T(73, 45))], m[0], 2); lines(cv, [(T(54, 62), T(55, 62))], a[0], 2)
        poly(cv, (T(26, 32), T(38, 27), T(80, 60), T(76, 66)), D[1], D[2], D[0]); 
        for i in range(4): X, Y = T(37 + i * 11, 35 + i * 8); im, d = layer(); ell(d, X, Y, 4, 3.6, c['b'][2]); d.rectangle(p((X - 1, Y + 3), (X + 2, Y + 4)), fill=c['b'][1]); d.point(p((X - 1, Y), (X + 2, Y)), fill=K); cv.alpha_composite(outline(im))
        poly(cv, (T(31, 62), T(74, 61), T(76, 69), T(30, 70)), D[1], D[2], D[0]); w = sin(t * pi / 4) * 2
        for X, L in ((33, 15), (42, 20), (60, 20), (69, 15)): x, y = T(X, 69); poly(cv, ((x - 5, y), (x + 5, y), (x + 4 + w, y + L), (x + w, y + L - 4), (x - 5 + w, y + L)), D[2] if X in (33, 60) else D[1], None, D[0])
        x, y = T(53, 66); poly(cv, ((x - 8, y), (x + 9, y), (x + 6 + w, y + 24), (x + w, y + 19), (x - 6 + w, y + 25)), m[0], m[1], H('4A0F12')); im, d = layer(); ell(d, x, y, 8, 7, c['b'][2]); d.rectangle(p((x - 4, y + 5), (x + 4, y + 9)), fill=c['b'][1]); d.rectangle(p((x - 5, y), (x - 2, y + 2)), fill=K); d.rectangle(p((x + 2, y), (x + 5, y + 2)), fill=K); d.line(p((x - 2, y + 7), (x - 2, y + 9)), fill=K); d.line(p((x + 1, y + 7), (x + 1, y + 9)), fill=K); cv.alpha_composite(outline(im))
        fur = [T(22, 40)]; 
        for i in range(12): fur += [T(24 + i * 5.2, 40 - 9 * sin(i / 11 * pi) + 5), T(26.5 + i * 5.2, 35 - 9 * sin(i / 11 * pi))]
        poly(cv, fur + [T(84, 36), T(70, 23), T(36, 23)], D[1], D[2], D[0], 2)
    else:
        poly(cv, (T(22, 36), T(36, 28), T(68, 28), T(84, 37), T(76, 52), T(66, 66), T(38, 66), T(29, 52)), a[2], a[3], a[1], 4)
        im, d = layer(); x, y = T(42, 42); ell(d, x, y, 12, 8, a[3]); x, y = T(65, 42); ell(d, x, y, 11, 8, a[3]); x, y = T(40, 40); ell(d, x, y, 7, 3.6, a[4]); x, y = T(63, 40); ell(d, x, y, 6, 3.4, a[4])
        for Y in (54, 60):
            for X in (47, 58): x, y = T(X, Y); ell(d, x, y, 5, 2.8, a[3])
        cv.alpha_composite(im); g = P['core']; x, y = T(53, 44); r = (0, 4, 6, 9)[g]; lines(cv, [(T(53, 32), (x, y), T(53, 64)), ((x, y), T(40, 50), T(35, 47)), ((x, y), T(66, 50), T(72, 46)), (T(53, 56), T(45, 60)), (T(53, 56), T(62, 61))], m[0] if g else a[0], 2 + (g > 1)); 
        if g: lines(cv, [(T(53, 34), (x, y), T(53, 62)), ((x, y), T(41, 50)), ((x, y), T(65, 50))], m[2]); im, d = layer(); ell(d, x, y, r + 2, r + 3, m[0]); ell(d, x, y, r, r + 1, m[1]); ell(d, x, y, r * .5, r * .6, m[3]); cv.alpha_composite(im)
        i = c['i']; w = sin(t * pi / 4) * 2; poly(cv, (T(34, 61), T(71, 61), T(73, 69), T(33, 70)), i[1], i[3], i[0])
        for X, L in ((35, 17), (68, 16)): x, y = T(X, 67); poly(cv, ((x - 7, y), (x + 7, y), (x + 6, y + L), (x, y + L + 5), (x - 7, y + L)), i[1], i[3], i[0]); lines(cv, [((x - 6, y + L - 3), (x, y + L + 2), (x + 5, y + L - 3))], c['g'][1])
        x, y = T(52, 66); poly(cv, ((x - 7, y), (x + 8, y), (x + 7 + w, y + 22), (x + 2 + w, y + 18), (x - 1 + w, y + 27), (x - 5 + w, y + 19), (x - 9 + w, y + 23)), D[1], a[1], D[0]); im, d = layer(); d.polygon(p((x - 8, y - 2), (x + 1, y - 7), (x + 9, y - 2), (x + 1, y + 7)), fill=c['g'][1]); ell(d, x + 1, y, 3, 3, m[1]); d.point(p((x, y - 1)), fill=m[3]); cv.alpha_composite(outline(im))
    # --- head, near arm and weapon
    hands = lambda: None
    if P['head']: globals()['head_' + kind](cv, hd[0], hd[1], P, c)
    if P['front']:
        arm(fs, fh, True)
        if kind != 'golem': pauldron(fs, True)
    def near():
        arm(ns, nh, False)
        if kind != 'golem':
            if P['weapon']: (axe if kind == 'orco' else trident)(cv, nh[0], nh[1], P['wa'], P['glow'], t, c)
            fist(cv, *nh, 7, a, 0, 0); pauldron(ns, False)
            if P['two']: fist(cv, *fh, 6.4, a, 0, 0)
    near()
    # light on the back, like the Invocador
    A = cv.getchannel('A'); edge = ImageChops.subtract(A, ImageChops.lighter(shift(A, 1, 0), shift(A, 0, 1))); mk = Image.new('L', S); ImageDraw.Draw(mk).rectangle((0, 0, O + 46 + x0, O + 88), fill=255); tint(cv, ImageChops.multiply(edge, mk), m[0])
    ImageDraw.Draw(cv).rectangle((0, O + GY + 5, S[0], S[1]), fill=(0, 0, 0, 0))      # nothing sinks into the floor
    if P['aura']:
        im, d = layer()
        for i in range(P['aura'] * 14): x = 2 + (i * 17 + t * 5) % 104; y = GY - 2 - (i * 23 + t * 9) % 92; d.line(p((x, y), (x, y - 1 - i % 3)), fill=m[i % 3])
        im.alpha_composite(cv); cv = im
    if P['dis']: cv = dissolve(cv, P['dis'], c, P['ash'])
    return cv

NOISE = None
def dissolve(im, k, c, ash=False):
    global NOISE
    if NOISE is None:
        y, x = np.mgrid[0:S[1], 0:S[0]]; NOISE = (np.sin(x * .31 + y * .13) + np.sin(y * .27 - x * .19) + 2) / 4 * .75 + np.random.default_rng(3).random((S[1], S[0])) * .25
    a = np.array(im); y = np.mgrid[0:S[1], 0:S[0]][0]; n = NOISE * .5 + .5 * (y - O) / GY if ash else NOISE; o = a.copy(); s = a[..., 3] > 0; o[s & (n < k)] = 0; e = s & (n >= k) & (n < k + .05); o[e] = c['m'][1]; e = s & (n >= k + .05) & (n < k + .1); o[e] = c['m'][0]; return Image.fromarray(o)

def rows(kind):
    kind = BODY.get(kind, kind); s = lambda k, a=1: a * sin(k * pi / 4); D = dict; R = []; W = kind != 'golem'; R1 = []
    R.append([D(t=k, bob=round(s(k, 1.4)), nh=(19 + s(k), 68 + s(k + 1, 2)), fh=(88 + s(k + 3), 66 + s(k + 2, 2)), wa=-14 + s(k, 2), wing=.35 + s(k, .08), core=(1, 1, 2, 2, 2, 1, 1, 1)[k], mouth=(0, 0, 1, 1, 1, 0, 0, 0)[k]) for k in range(8)])
    R.append([D(t=k, bob=round(abs(s(k, 2))) - 1, lean=5, nf=(36 + s(k + 2, 13), max(0, s(k, 7))), ff=(68 - s(k + 2, 13), max(0, -s(k, 7))), nh=(20 - s(k + 2, 8), 66), fh=(87 + s(k + 2, 8), 64), wa=-18 - s(k + 2, 5), wing=.45) for k in range(8)])
    st = D(nf=(28, 0), ff=(78, 0))
    R.append([D(t=1, lean=-4, nh=(10, 56), wa=-34, fh=(86, 58)), D(t=2, x0=9, lean=-9, nh=(6, 34), wa=-64, fh=(84, 54), mouth=2, glow=1, **st), D(t=2, x0=14, lean=-12, nh=(4, 22), wa=-84, fh=(82, 50), mouth=3, eyes=2, glow=2, core=2, wing=.7, **st),
              D(t=3, lean=10, nh=(66, 40), wa=48, fh=(70, 72), mouth=4, eyes=2, glow=2, x0=2, wing=.8, core=2, nf=(24, 0), ff=(84, 0)), D(t=3, lean=16, nh=(80, 66), wa=98, fh=(66, 76), mouth=4, eyes=2, glow=2, x0=3, crouch=5, wing=.7, core=2, nf=(22, 0), ff=(86, 0)), D(t=4, lean=14, nh=(76, 74), wa=112, fh=(66, 76), mouth=2, glow=1, x0=3, crouch=6, nf=(22, 0), ff=(86, 0)),
              D(t=5, lean=6, nh=(52, 74), wa=60, fh=(80, 70), x0=2, crouch=2, nf=(28, 0), ff=(78, 0)), D(t=6, lean=1, nh=(28, 70), wa=6)])
    R.append([D(t=0, nh=(30, 52), wa=-10, lean=-2, crouch=3), D(t=1, nh=(30, 24), two=True, wa=-24, lean=-6, mouth=2, wing=.6, **st), D(t=2, nh=(32, 4), two=True, wa=-40, lean=-9, mouth=3, eyes=2, glow=2, core=2, wing=.9, **st), D(t=2, nh=(30, -2), two=True, wa=-62, lean=-11, mouth=4, eyes=2, glow=2, core=3, wing=1, bob=-2, **st),
              D(t=3, nh=(66, 82), two=True, wa=108, lean=20, crouch=14, mouth=5, eyes=2, glow=2, core=2, wing=.9, x0=-2, nf=(20, 0), ff=(82, 0)), D(t=4, nh=(66, 83), two=True, wa=110, lean=18, crouch=13, mouth=3, glow=1, wing=.6, x0=-2, nf=(20, 0), ff=(82, 0)), D(t=5, nh=(50, 74), wa=50, lean=9, crouch=7, nf=(26, 0), ff=(78, 0)), D(t=6, nh=(26, 69), wa=0, lean=2, crouch=2)])
    R.append([D(t=k, fh=((84, 56), (78, 48), (74, 44), (72, 42))[k], open=1, orb=(2, 4, 6, 8)[k], lean=-2 * k, eyes=1 + (k > 1), core=1 + (k > 1), mouth=k // 2, wing=.4 + k * .1) for k in range(4)] +
             [D(t=4, fh=(100, 44), open=1, orb=9, lean=9, mouth=4, eyes=2, core=3, wing=.9, **st), D(t=5, fh=(101, 45), open=1, orb=4, lean=8, mouth=3, eyes=2, core=2, wing=.8, **st), D(t=6, fh=(94, 56), open=1, lean=4), D(t=7)])
    up = ((18, 60), (10, 44), (2, 24), (0, 14), (-1, 11), (0, 14), (6, 34), (16, 60))
    R.append([D(t=k, nh=up[k], fh=(105 - up[k][0], up[k][1] - 2), open=1, wa=-16 - (8 if 1 < k < 6 else 0), lean=(0, -2, -4, -5, -6, -5, -3, 0)[k], bob=(0, 0, -1, -2, -2, -2, 0, 0)[k], mouth=(0, 1, 3, 5, 6, 5, 2, 0)[k], eyes=1 + (1 < k < 6), core=(1, 2, 2, 3, 3, 3, 2, 1)[k], glow=2 * (1 < k < 6), wing=(.4, .6, .85, 1, 1, 1, .7, .4)[k], aura=(0, 0, 1, 2, 2, 1, 0, 0)[k], headd=(0, -1 if 1 < k < 6 else 0), **st) for k in range(8)])
    R.append([D(t=0, crouch=16, lean=6, nh=(14, 76), wa=-40, fh=(84, 78), **st), D(t=1, crouch=22, lean=9, nh=(8, 80), wa=-56, fh=(86, 82), mouth=2, wing=.9, **st), D(t=2, air=-6, lean=6, nh=(22, 30), wa=-20, fh=(84, 40), mouth=4, eyes=2, glow=1, wing=1, nf=(30, 0), ff=(66, 4), core=2), D(t=3, air=-8, nh=(28, 14), wa=-36, fh=(80, 26), two=W, mouth=4, eyes=2, glow=2, wing=1, nf=(34, 6), ff=(64, 10), core=2),
              D(t=4, air=-8, lean=4, nh=(32, 4), wa=-52, two=True, mouth=4, eyes=2, glow=2, wing=1, nf=(36, 8), ff=(62, 12), core=3), D(t=5, air=-4, lean=14, nh=(58, 38), wa=50, two=True, mouth=5, eyes=2, glow=2, wing=.9, core=3, **st), D(t=6, crouch=20, lean=18, nh=(64, 84), wa=108, two=True, mouth=5, eyes=2, glow=2, wing=.7, x0=-2, core=2, nf=(20, 0), ff=(84, 0)), D(t=7, crouch=10, lean=8, nh=(44, 78), wa=60, **st)])
    R.append([D(t=0, lean=-9, mouth=3, headd=(-2, -1), nh=(14, 62), fh=(90, 54)), D(t=1, lean=-16, crouch=5, mouth=4, eyes=0, headd=(-4, 0), nh=(8, 60), fh=(88, 46), wa=-30, x0=3), D(t=2, lean=-9, crouch=3, mouth=2, x0=2), D(t=3, lean=-3)] +
             [D(t=4, nh=(40, 60), wa=20, fh=(78, 56), crouch=4), D(t=0, nh=(56, 58), two=W, wa=-28, fh=(72, 40), crouch=9, lean=-3, wing=.15, front=not W), D(t=0, nh=(58, 56), two=W, wa=-30, fh=(74, 38), crouch=11, lean=-4, wing=.1, glow=1, core=2, front=not W), D(t=0, nh=(56, 58), two=W, wa=-28, fh=(72, 40), crouch=9, lean=-3, wing=.15, front=not W)])
    kn = D(nf=(20, 0), ff=(82, 0), lean=12, x0=-3)
    R.append([D(t=k, crouch=26 + (k in (1, 2)), eyes=0, core=3, nh=(38, 84), wa=2, fh=(84, 88), headd=(4, 3), mouth=(2, 3, 3, 2)[k], wing=.1, **kn) for k in range(4)] +
             [D(t=k, nh=((8, 40), (-1, 20), (-2, 15), (-1, 19))[k - 4], fh=((97, 40), (106, 18), (107, 13), (106, 17))[k - 4], wa=-26, lean=-4, bob=(0, -1, -2, -1)[k - 4], mouth=(3, 5, 6, 5)[k - 4], eyes=2, core=3, glow=2, wing=1, aura=(1, 3, 3, 3)[k - 4], headd=(0, -2), **st) for k in range(4, 8)])
    R.append([D(t=0, lean=-14, mouth=5, eyes=2, core=3, nh=(6, 44), fh=(98, 40), headd=(-3, -2)), D(t=1, crouch=16, core=2, mouth=4, eyes=0, nh=(26, 80), wa=-10, fh=(86, 80), **kn), D(t=2, crouch=27, core=1, mouth=3, eyes=0, nh=(36, 88), wa=4, fh=(84, 90), headd=(4, 6), wing=.1, **kn)] +
             [D(t=3 + i, crouch=(30, 33, 36)[i], core=0, mouth=2, eyes=0, nh=(36, 90), wa=8, fh=(84, 91), headd=(6, (9, 12, 14)[i]), wing=0, dis=(.45, .62, .8)[i], ash=True, **kn) for i in range(3)] + [None, None])
    return R

def remains(kind, t):
    c = PAL[kind]; a, m = c['a'], c['m']; cv = Image.new('RGBA', S); kind = BODY.get(kind, kind)
    if kind == 'madre': import madre; return madre.remains(t)
    if kind == 'dragon':
        poly(cv, ((-20, GY), (0, 88), (40, 84), (86, 88), (112, GY)), c['d'][1], c['d'][2], c['d'][0]); [lines(cv, [((x, 92), (x - 6, 74), (x + 2, 60))], c['b'][0], 5) or lines(cv, [((x, 92), (x - 6, 74), (x + 2, 60))], c['b'][2], 3) for x in (12, 26, 40, 54)]
        poly(cv, ((66, 80), (76, 72), (92, 78), (112, 84), (110, 91), (80, 92), (66, 90)), c['b'][1], c['b'][2], c['b'][0], 3); lines(cv, [((70, 76), (56, 66), (52, 54))], c['b'][1], 4); im, d = layer(); ell(d, 84, 82, 3, 3, K); ell(d, 84, 82, 1.4, 1.4, m[1 + t]); cv.alpha_composite(im)
        for x, r in ((0, 5), (32, 4), (60, 5), (98, 4)): blaze(cv, x, 92, r, t + x, m, 1.1, 6)
        return cv
    if kind == 'golem':
        for i, (x, y, r) in enumerate(((26, 90, 10), (78, 90, 11), (40, 84, 13), (64, 83, 13), (52, 78, 13), (12, 93, 6), (92, 93, 6))): rock(cv, x, y, r, r * .8, 200 + i, a)
        crystal(cv, 46, 72, 20, 4, -14, m); crystal(cv, 57, 71, 14, 3, 16, m); orb(cv, 53, 84, 4 - t % 2, t, m)
    elif kind == 'orco':
        poly(cv, ((14, GY), (24, 87), (40, 82), (60, 83), (80, 88), (92, GY)), c['d'][1], c['d'][2], c['d'][0]); axe(cv, 62, 70, 172, 0, t, c); im, d = layer(); ell(d, 36, 80, 9, 8, c['b'][2]); d.rectangle(p((31, 86), (42, 91)), fill=c['b'][1]); d.rectangle(p((31, 79), (34, 82)), fill=K); d.rectangle(p((38, 79), (41, 82)), fill=K); cv.alpha_composite(outline(im))
        for x in (31, 42): poly(cv, ((x - 2, 90), (x, 79), (x + 2, 90)), c['b'][2])
        poly(cv, ((74, 92), (72, 82), (80, 77), (88, 82), (88, 92)), c['i'][1], c['i'][3], c['i'][0])
    else:
        poly(cv, ((10, GY), (22, 89), (50, 85), (82, 89), (96, GY)), c['d'][1], a[1], c['d'][0]); trident(cv, 74, 66, 12, 0, t, c); head_diablo(cv, 44, 74, {**BASE, 't': t, 'core': 0, 'eyes': 0}, {**c, 'a': (c['b'][0], c['b'][0], c['b'][1], c['b'][2], c['b'][2])})
        for x, r in ((20, 4), (34, 3), (60, 4), (86, 3)): blaze(cv, x, 90, r, t + x, m, 1.1, 6)
    return cv

def frames(kind):
    out = []
    for r in rows(kind): out.append([draw(kind, **k) if k else None for k in r])
    out[9][6], out[9][7] = remains(kind, 0), remains(kind, 1); o = remains(kind, 0); q = out[9][5]; o.alpha_composite(q); out[9][5] = o; return out
def cell_of(f):
    x, y = O + CX - CELL // 2, O + GY - (CELL - FOOT); c = Image.new('RGBA', (CELL, CELL)); c.paste(f, (-x, -y)); return c
NAMES = {'madre': 'Madre de Sangre', 'dragon': 'Ignarath', 'titan': 'Titan', 'general': 'General', 'golem': 'Golem', 'orco': 'Orco', 'diablo': 'Diablo'}
def sheet(kind, fr=None):
    fr = fr or frames(kind); L = 4; im = Image.new('RGB', (8 * (CELL + L) + L, 10 * (CELL + L) + L), (0, 255, 255)); cut = []
    for r, row in enumerate(fr):
        for c, f in enumerate(row):
            b = f.getbbox(); x, y = O + CX - CELL // 2, O + GY - (CELL - FOOT)
            if b[0] < x or b[1] < y or b[2] > x + CELL or b[3] > y + CELL: cut.append((r + 1, c + 1, b[0] - x, b[1] - y, x + CELL - b[2], y + CELL - b[3]))
            q = Image.new('RGBA', (CELL, CELL), (0, 255, 0, 255)); q.alpha_composite(cell_of(f)); im.paste(q.convert('RGB'), (L + c * (CELL + L), L + r * (CELL + L)))
    d = os.path.join(ROOT, 'Nuevos sprites', NAMES[kind]); os.makedirs(d, exist_ok=True); im.save(os.path.join(d, 'hoja1.png')); print(kind, im.size, 'cortados', cut, 'alto', fr[0][0].getbbox()); return fr
if __name__ == '__main__':
    import gigantes; sheet = gigantes.sheet
    for k in sys.argv[1:] or PAL: sheet(k)
