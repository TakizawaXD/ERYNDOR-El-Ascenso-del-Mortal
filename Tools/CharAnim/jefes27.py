"""Los 27 jefes con cuerpo propio (2026-12-26): cada uno dibujado desde cero segun su nombre, sin compartir silueta con nadie.
  python -X utf8 jefes27.py --hoja out.png [ids]     hoja para mirar
  python -X utf8 jefes27.py [ids]                    escribe Assets/Art/Characters/<id>"""
import sys
from bestias import *
import bestias as b
from bestias_motor import Cv
ids = []
class Lienzo(b.Cv):
    """el lienzo de siempre, pero cada pieza solo calcula su recuadro, el pelo va en mechones y las piezas largas no ensenan las juntas"""
    def __init__(s, cell, foot):
        super().__init__(cell, foot); n = s.noise; m = sum(np.roll(np.roll(n, i, 0), -(i // 2), 1) for i in range(6)); s.noise = m.ravel().argsort().argsort().reshape(m.shape) / m.size
    def _en(s, x0, y0, x1, y1, fn):
        ox, oy = s.n / 2 - .5, s.n - s.foot - .5; a, b_, e, d = (int(max(0, y0 + oy - 2)), int(min(s.n, y1 + oy + 3)), int(max(0, x0 + ox - 2)), int(min(s.n, x1 + ox + 3)))
        if a >= b_ or e >= d: return s
        old = {k: getattr(s, k) for k in ('X', 'Y', 'rgb', 'a', 'glow', 'noise')}
        for k, v in old.items(): setattr(s, k, v[a:b_, e:d])
        fn(); [setattr(s, k, v) for k, v in old.items()]; return s
    def limb(s, a, b_, ra, rb, c, tex='', bulge=0, line=True): r = max(ra, rb) + abs(bulge) + 1; return s._en(min(a[0], b_[0]) - r, min(a[1], b_[1]) - r, max(a[0], b_[0]) + r, max(a[1], b_[1]) + r, lambda: Cv.limb(s, a, b_, ra, rb, c, tex, bulge, line))
    def ball(s, p, a, b_, c, tex='', rot=0, line=True): r = max(a, b_) + 1; return s._en(p[0] - r, p[1] - r, p[0] + r, p[1] + r, lambda: Cv.ball(s, p, a, b_, c, tex, rot, line))
    def tube(s, P, R_, c, tex='', bulge=0):
        """una extremidad de varios tramos con un solo borde"""
        n = len(P) - 1; [s.limb(P[i], P[i + 1], R_[i], R_[i + 1], (c[0],) * 5, '', bulge, False) for i in range(n)]
        [s.limb(P[i], P[i + 1], max(.5, R_[i] - 1), max(.5, R_[i + 1] - 1), c, tex, bulge, False) for i in range(n)]; return s
    def spike(s, p, ang, L, w, c, bend=0):
        if w < 2.6: return Cv.spike(s, p, ang, L, w, c, bend)
        n = max(5, int(L / 2.5)); q = p; a = ang; P = [p]
        for i in range(n): q = at(q, a, L / n); P.append(q); a += bend / n
        s.tube(P, [max(1.1, w * (1 - i / n)) for i in range(n + 1)], c); s.dots([P[-1]], c[4]); return q
class Lienzo_(Lienzo):      # las piezas no devuelven nada: asi se pueden encadenar con 'or'
    pass
for _n in ('limb', 'ball', 'tube', 'poly', 'line', 'dots', 'crack'):
    if hasattr(Lienzo, _n): setattr(Lienzo_, _n, (lambda f: lambda s, *a, **k: f(s, *a, **k) and None)(getattr(Lienzo, _n)))
import jefes27_piel
Lienzo_ = jefes27_piel.piel(Lienzo_)
b.Cv = Lienzo_
def boss(id, w=.8):
    def d(fn): beast(id, *((360, w, fn, 56) if id in ('JefeMinoAbismo', 'JefeCarcelero', 'JefeCapatazMagma', 'JefeFenrak', 'JefeUrsula') else (300, w, fn, 34))); ids.append(id); return fn
    return d
# ---------------------------------------------------------------- ayudas: el cuerpo es un marco que se inclina, las manos van a tres sitios (reposo, alzada, golpe)
def fr(o, a): ca, sa = cos(a), sin(a); return lambda x, y: (o[0] + x * ca + y * sa, o[1] + x * sa - y * ca)
def base(p, H, lean=0, sink=.6): f = p.fall; o = (p.dx * 1.6, -H * (1 - sink * f) + p.dy * 1.3 - p.breath * .5); a = rad(lean) + p.lean * .8 + f * .75; return o, fr(o, a), f, a
def wv(p, k=0): return sin((p.gait if p.step else p.t / 6) * 2 * pi + k)
def tri(q, a, u, h): return lerp(a, u, min(1.15, -q)) if q < 0 else lerp(a, h, min(1.1, q))
def tri2(q, a, u, h): return (tri(q, a[0], u[0], h[0]), tri(q, a[1], u[1], h[1]))
def wf(h, a): return lambda s, k=0: (h[0] + cos(a) * s - sin(a) * k, h[1] + sin(a) * s + cos(a) * k)
def low(q, y=-2): return (q[0], min(q[1], y))
def arm(c, s, h, L, r, col, tex='', bend=1, r2=None, bulge=1.5):
    r2 = r2 or r * .72; h = low(h); D = math.hypot(h[0] - s[0], h[1] - s[1])
    if D > L: h = low(mix(s, h, L / D))
    e = ik(s, h, L * .52, L * .52, bend); c.tube([s, e, h], [r, r * .86, r2], col, tex, bulge); return e, h
def leg(c, p, hip, x, far, L, r, col, tex='', st=15, bend=-1, foot='boot', fcol=None, lift=7, r2=None):
    fx, fy = foot_of(p, .5 if far else 0, st * p.step, lift * min(1, p.step * 1.4)); g = (p.dx * .5 + x + fx + (x * .25) * p.fall, -3 + fy); k = ik(hip, g, L * .53, L * .53, bend); r2 = r2 or r * .62; fcol = fcol or col
    c.tube([hip, k, g], [r * 1.15, r * .88, r2], col, tex, .8)
    if foot == 'boot': c.ball(add(g, r * .45, -r * .05), r * 1.15, r * .62, fcol, tex)
    elif foot == 'hoof': c.poly([add(g, -r * .62, -r * .5), add(g, r * .5, -r * .5), add(g, r * .95, 3), add(g, -r * .7, 3)], fcol)
    elif foot == 'claw': c.ball(add(g, r * .3, 0), r * .95, r * .55, fcol, tex); [c.spike(add(g, r * (1.05 - .55 * i), -.5), .5, 6.5, 2.2, BONE, .5) for i in range(3)]
    return k, g
def cloth(c, P, col, n=0, a=None, b_=None, tex=''):
    """una tela: poligono con pliegues entre el borde a (de arriba) y b (de abajo)"""
    c.poly(P, col, 2, True, tex)
    for i in range(n):
        k = (i + 1) / (n + 1); c.line(mix(a[0], a[1], k), mix(b_[0], b_[1], k), col[1 if i % 2 else 3], on=True); c.line(add(mix(a[0], a[1], k), 1, 0), add(mix(b_[0], b_[1], k), 1, 0), col[1], on=True)
def orb(c, q, r, col): c.ball(q, r, r, (col[1], col[1], col[2], col[3], (255, 255, 255)), line=False)
def glows(c, q, r, n, t, col, s=0):
    for i in range(n): a = s + i * 2 * pi / n + t * .35; c.dots([at(q, a, r + 1.5 * sin(t + i * 2))], col[2 + (i + t) % 2], True)
def fire(c, q, r, L, p, col, s=0, lean=0):
    """una llama de verdad: tres lenguas que se afinan"""
    for i, (dx, k) in enumerate(((-.5, .7), (.5, .8), (0, 1))):
        a = -pi / 2 + lean + .22 * sin(p.t * 1.6 + s + i * 2); h = L * k * (.85 + .2 * sin(p.t * 2.1 + s * 1.7 + i)); c.spike(add(q, dx * r, 0), a, h, r * .8, (col[1], col[1], col[2], col[2], col[3]), .4 * sin(p.t + i + s))
    c.spike(q, -pi / 2 + lean, L * .55, r * .5, (col[2], col[2], col[3], col[3], (255, 255, 255)))
def chain(c, a, q, sag, col=IRON, n=0, r=2.2):
    n = n or max(3, int(math.hypot(q[0] - a[0], q[1] - a[1]) / (r * 1.7))); P = [add(mix(a, q, i / n), 0, sag * sin(i / n * pi)) for i in range(n + 1)]
    for i in range(n): m = low(mix(P[i], P[i + 1], .5), -1.5); c.ball(m, r if i % 2 else r * .75, r * .6 if i % 2 else r, col, 'metal')
    return P[-1]
def rivets(c, P, col=STEEL): [c.dots([q], col[4]) or c.dots([add(q, 1, 1)], col[0]) for q in P]
def jaws(c, q, a, w, n, L, col=BONE, s=1): [c.spike(at(q, a, (i - (n - 1) / 2) * w / n), a + s * pi / 2, L * (1 if i % 2 else .7), 1.2, col) for i in range(n)]

# ---------------------------------------------------------------- lo que da miedo: trofeos, babas, sombras y ojos que dejan estela
NIE2_ = R('74888E 74888E 8EA4A8 AEC2C2 DCEAE8')
SOM = R('05030A 0E0A18 1A1428 2A2140 41345E')
def calavera(c, q, s=1, a=0, col=BONE, eye=None):
    v = lambda x, y: (q[0] + (x * cos(a) - y * sin(a)) * s, q[1] + (x * sin(a) + y * cos(a)) * s); c.ball(v(1, 6), 4.4 * s, 3.4 * s, col, 'bone'); c.ball(v(0, 0), 7 * s, 6.4 * s, col, 'bone'); [c.ball(v(x, 1), 2.1 * s, 2.3 * s, (K,) * 5, line=False) for x in (-2, 3.4)]; c.dots([v(1, 4), v(1, 5)], K); [c.line(v(x, 7), v(x, 9), K, on=True) for x in (-1.4, 1, 3.4)]; eye and [c.dots([v(x, 1)], eye[3], True) for x in (-2, 3.4)]
def trofeo(c, p, q, L, s=.7, col=IRON, k=0, eye=None): e = (q[0] + 2.4 * wv(p, k), q[1] + L); chain(c, q, e, 0, col, 0, 1.7); calavera(c, add(e, 0, 5 * s), s, .15 * wv(p, k), eye=eye)
def baba(c, p, q, L, col=BONE, k=0): e = add(q, .6 * wv(p, k), L * (.8 + .3 * wv(p, k))); c.line(q, e, col[3]); c.dots([e, add(e, 0, 1), add(e, 1, 1)], col[-1])
def estela(c, p, e, L, col, s=1):
    """la mirada: un filo de luz que se queda atras, y la pupila blanca encima"""
    M = 1 + .5 * p.rage; m = add(e, -s * L * .5 * M, -L * .16 + .6 * wv(p, 1)); c.line(add(e, -s * 2, 0), m, col[2], True); c.line(m, add(e, -s * L * M, -L * .5 + 1.5 * wv(p, 1)), col[1], True); c.dots([e, add(e, 1, 0), add(e, 0, -1), add(e, 1, -1)], (255, 255, 250), True); c.dots([add(e, -1, 0), add(e, 2, 0), add(e, 0, 1), add(e, 1, 1)], col[3], True); c.dots([add(e, 0, -3), add(e, -1, -4), add(e, 1, -2), add(e, 2, -2), add(e, 3, -1)], K)
def sombras(c, p, m, W, Hh, col, n=9, ramp=SOM):
    """humo negro que sube en volutas por detras, con brasas de su color"""
    z = c.z; n = n + 4
    for i in range(n):
        k = i / (n - 1); x = (k - .5) * 2 * W; H = Hh * (.55 + .5 * sin(k * pi) + .12 * sin(i * 2.7)); P = []; R_ = []
        for j in range(9): h = j / 8; P.append((m[0] + x * (1 + .12 * h) + (3 + 9 * h) * sin(h * 5.2 - p.t * pi / 3 + i * 1.9), m[1] + 10 * abs(k - .5) - H * h)); R_.append(max(.7, (6.4 - (i % 3)) * (1 - h) ** .8 * (1 + .25 * sin(j * 1.7 + i))))
        c.tube(P, R_, (ramp[0], ramp[1], ramp[1], ramp[2], ramp[2 + i % 2]))
    for i in range(n * 2): k = (i * .37 + p.t / 6) % 1; q = (m[0] + W * sin(i * 2.4) * (1.1 - .3 * k), m[1] - Hh * 1.05 * k); c.dots([q, add(q, 0, 1)] if i % 3 == 0 else [q], col[2 + i % 2], True)
def cara(c, p, q, s, col, k=0, eye=(12, 14, 28)):
    """un rostro que grita hecho de niebla"""
    q = add(q, 1.5 * wv(p, k), 0); c.ball(q, 6.4 * s, 8.4 * s, col, line=False); [c.ball(add(q, x * s, -1.6 * s), 1.6 * s, 2.2 * s, (eye,) * 5, line=False) for x in (-2.4, 2.4)]; c.ball(add(q, 0, 4 * s), 1.8 * s, (2 + 1.2 * abs(wv(p, k))) * s, (eye,) * 5, line=False)
def ojo(c, p, q, r, col, k=0):
    ab = 1 if (p.t + k) % 6 else .25; c.ball(q, r, r * .72 * ab + .5, (K, (90, 20, 30), (236, 220, 200), (250, 240, 226), (255, 255, 255))); ab == 1 and (orb(c, add(q, r * .2, 0), r * .5, col), c.dots([add(q, r * .2, 0), add(q, r * .2, 1), add(q, r * .2, -1)], K))
def manchas(c, L): [c.dots([add(q, x, y) for x, y in ((0, 0), (1, 0), (0, 1), (-1, 1), (0, 2), (0, 3 + i % 3))], SANG_[2 + i % 2]) for i, q in enumerate(L) if c.has(c._z(q) if c.z else q)]
SANG_ = R('16040A 3A0A16 6E1424 A82A38 E8687A')
# ================================================================= CUEVAS
FEN = R('10121C 2A3044 4A546E 7C8AA4 C2CEDC'); FENB = R('0A0A14 1A1C2C 2E3248 4A5270 7A86A2')
@boss('JefeFenrak', .6)
def fenrak(c, p):
    """el lobo que rompio la cadena: enorme, a cuatro patas, con espadas viejas clavadas en el lomo"""
    f = p.fall; q = p.strike; y = -50 * (1 - .62 * f) + p.dy * 1.2; F = (26 + p.dx * 1.5 + 6 * max(0, q), y - 6 + 7 * abs(p.lean) + 8 * max(0, q)); Bk = (-34 + p.dx, y + 4)
    def lg(b0, x, far, front):
        ph = (0 if front else .25) + (.5 if far else 0); fx, fy = foot_of(p, ph, 17 * p.step, 9 * min(1, p.step * 1.4)); g = (b0[0] + x + fx, -4 + fy)
        if front and not far and q and not f: g = (F[0] + tri(q, x, 6, 34), tri(q, -4, y + 2, -14 if p.arm2 else y + 20))
        if f: g = (b0[0] + x + (16 if front else -12) * f, -4)
        k = ik(b0, g, 26, 26, -1 if front else 1); 
        if front: c.tube([b0, k, g], [14, 8.4, 6], FEN, 'fur')
        else: h = add(mix(k, g, .4), -5, 0); c.tube([b0, k, h, g], [17, 9, 5.4, 5], FEN, 'fur')
        c.ball(add(g, 4, 0), 9, 5, FENB, 'fur'); [c.spike(add(g, 11 - i * 4, 1), .35, 7, 2, BONE, .6) for i in range(3)]
        return g
    c.dark = .35; a = pi + .55 - .5 * f + .2 * wv(p); z = add(Bk, -10, -4)
    lg(add(F, 4, 4), 8, True, True); lg(add(Bk, 5, 2), 4, True, False); c.dark = 0
    T = [z]
    for i in range(7): z = low(at(z, a, 7.5), -5); T.append(z); a -= .2 + .1 * wv(p, i)
    [c.spike(T[i], math.atan2(T[i + 1][1] - T[i][1], T[i + 1][0] - T[i][0]) + s2 * .55, 14, 4, FENB) for i in range(2, 7) for s2 in (-1, 1)]; c.tube(T, [6, 8, 9, 9.4, 9, 7, 4.4, 1.2], FEN, 'fur')
    [c.spike(add(mix(Bk, F, i / 7), -4, -8), -2.25 - .06 * i + .06 * wv(p, i), 34 + 12 * sin(i / 7 * pi), 7, FENB, .6) for i in range(8)]
    c.limb(Bk, F, 16, 24, FEN, 'fur', 1); c.limb(add(Bk, 6, 8), add(F, -4, 12), 8, 13, FUR['gris'], 'fur', 0, False)
    for i in range(9): k = i / 8; m = mix(add(Bk, -4, -12), add(F, 10, -23), k); c.spike(m, -pi * .72 - .1 * sin(i), 15 + 9 * k, 5.5, FENB if i % 2 else FEN, .5)      # la crin
    [c.tube([add(mix(Bk, F, .3 + i * .1), 0, -10 - i), add(mix(Bk, F, .33 + i * .1), 3, 3), add(mix(Bk, F, .3 + i * .1), -2, 14 + i)], [2, 2.2, 1.2], BONE) for i in range(4)]; [c.crack(add(mix(Bk, F, .28 + i * .16), 0, -14), add(mix(Bk, F, .4 + i * .14), 0, 12), BLU, i + 3, 2.4, p.t) for i in range(3)]
    chain(c, add(Bk, -6, 26), (Bk[0] - 30 + 3 * wv(p), -4), 9, IRON, 0, 3)
    for x, an, L in ((.22, -1.9, 26), (.48, -1.35, 30), (.7, -2.1, 24)):      # espadas de cazadores
        m = add(mix(Bk, F, x), 0, -15 - 5 * x); v = wf(m, an); c.poly([v(-2, -2.4), v(L * .6, -2.4), v(L * .6, 2.4), v(-2, 2.4)], RUST if x < .4 else STEEL); c.limb(v(L * .6, -5.5), v(L * .6, 5.5), 1.5, 1.5, IRON); c.limb(v(L * .6), v(L), 1.6, 1.4, LEATH); c.ball(v(L), 2.2, 2.2, GOLD); c.line(m, add(m, -2, 11), BLOOD[2], on=True)
    lg(add(Bk, -2, 4), -4, False, False); hd = add(F, 26 - 4 * max(0, -q) - 6 * f, -14 + 26 * f + 10 * p.head + 4 * max(0, q)); ang = .2 + p.head * .8 + .25 * f
    c.limb(add(F, 4, -4), hd, 22, 15, FEN, 'fur'); [c.spike(mix(add(F, 2, -20), add(hd, -8, -10), i / 4), -pi * .75, 18, 5, FENB if i % 2 else FEN, .5) for i in range(5)]
    c.limb(add(F, -6, -16), add(F, 18, 16), 4, 4, IRON, 'metal'); [c.spike(mix(add(F, -6, -16), add(F, 18, 16), k), -.5, 8, 2.6, STEEL) for k in (.15, .5, .85)]; chain(c, add(F, 14, 14), add(F, 16 + 4 * wv(p), 34), 0, IRON, 6, 3)
    [c.spike(at(hd, ang - pi / 2 - .5 - i * .55, 11), ang - 1.9 - i * .25, 19 - i * 2, 5.5, FENB if i else FEN) for i in (1, 0)]
    c.z = (hd, 1.24); head_beast(c, hd, ang, p, 15.5, 12, FEN, BONE, [(5, 5, 1)], BLU, dict(teeth=6, tooth=7, tex='fur', gape=.75, flat=.6, jawr=.42, snout=.62, tall=1)); [c.spike(at(hd, ang + 2.2 + i * .35, 11), ang + 1.9 + i * .5, 17, 5, FUR['gris'], .3) for i in range(3)]; nz = at(hd, ang - .25, 27); c.ball(nz, 3.6, 3, OBS); c.limb(at(hd, ang - .95, 13), at(hd, ang - .4, 20), 3, 2.4, FENB, 'fur'); e = at(at(hd, ang, 6), ang - pi / 2, 5); orb(c, e, 2.4, BLU); c.line(at(hd, ang - 1.4, 12), at(hd, ang + .3, 9), SKIN['carne'][3], on=True); c.line(e, add(e, -9 - 3 * p.rage, -4 - 2 * wv(p)), BLU[2], True); estela(c, p, e, 17, BLU); [baba(c, p, at(at(hd, ang, 12 + i * 5), ang + pi / 2, 9 + 7 * p.jaw), 6 + i * 2, FUR['nieve'], i) for i in range(3)]; manchas(c, [at(at(hd, ang, 14 + i * 4), ang + pi / 2, 5) for i in range(3)]); c.z = None; [trofeo(c, p, add(F, 2 + i * 6, 8 + i * 5), 9 + i * 3, .62, k=i, eye=BLU) for i in range(3)]; lg(add(F, -2, 6), 2, False, True)

GRO = R('141A12 2C3A24 4C6034 748A48 A6B86E')
@boss('JefeGrommash', .9)
def grommash(c, p):
    """el capataz: una mole de barriga con una vagoneta de mineral atada a la espalda y un pico del tamano de un hombre"""
    o, u, f, a = base(p, 34, 6); q = p.strike; c.dark = .35; sf = u(16, 50); hf = add(sf, 16 + 6 * wv(p), 26 - 34 * p.cast)
    if p.arm2 < 0: hf = add(sf, 12, -18)
    leg(c, p, u(9, -2), 15, True, 32, 11, LEATH, 'rot', fcol=IRON); arm(c, sf, hf, 48, 10, GRO, 'muscle'); c.dark = 0; z = chain(c, hf, add(hf, 1 + 3 * wv(p, 1), 15), 0, IRON, 4); c.limb(add(z, -5, 0), add(z, 5, 0), 2, 2, IRON); c.poly([add(z, -5, 1), add(z, 5, 1), add(z, 6, 13), add(z, -6, 13)], IRON); orb(c, add(z, 0, 7), 4, ORA); glows(c, add(z, 0, 7), 9, 6, p.t, ORA)
    # la vagoneta
    [c.spike(u(-48 + i * 8, 78), -2.2 + i * .28, 26 + 8 * (i % 2), 5, (STEEL, RUST)[i % 2]) for i in range(5)]
    K0 = [u(-52, 72), u(-14, 78), u(-18, 40), u(-44, 34)]; [c.rock(u(x, y), r, r * .85, i, STONE) for i, (x, y, r) in enumerate(((-44, 76, 8), (-32, 80, 10), (-20, 79, 8), (-38, 70, 7)))]; [c.spike(u(x, y), an, 15, 4, CRY if i % 2 else GOLD) for i, (x, y, an) in enumerate(((-46, 80, -2.0), (-36, 86, -1.7), (-25, 85, -1.2)))]
    c.poly(K0, RUST, 2, True, 'rot'); [c.limb(mix(K0[0], K0[3], k), mix(K0[1], K0[2], k), 1.6, 1.6, IRON, 'metal') for k in (.04, .5, .96)]; [c.ball(u(x, y), 6, 6, IRON, 'metal') or c.ball(u(x, y), 2, 2, RUST) for x, y in ((-42, 33), (-24, 36))]
    leg(c, p, u(-8, -2), -11, False, 32, 12.5, LEATH, 'rot', fcol=IRON); c.limb(u(0, 6), u(0, 42), 25, 23, GRO, 'muscle', 5); c.ball(u(6, 20), 24, 21, GRO, '', 0, False); c.dots([u(20, 14), u(20, 13)], K); c.line(u(-4, 24), u(14, 30), SKIN['carne'][3], on=True); c.line(u(8, 34), u(20, 22), SKIN['carne'][2], on=True)
    c.limb(u(-20, 60), u(16, 8), 3.4, 3.4, LEATH); c.limb(u(-25, 3), u(27, 0), 5, 5, LEATH); c.ball(u(12, 1), 7, 6.4, GOLD, 'metal'); c.ball(u(12, 1), 3, 3, IRON); cloth(c, [u(0, -2), u(24, -4), (u(20, 0)[0] + 2 * wv(p), -10), (u(4, 0)[0], -8)], CLOTH, 3, (u(0, -3), u(24, -4)), (u(4, -22), u(20, -20)))
    [c.line(u(-12 + i * 7, 32 - i), u(-9 + i * 7, 14 - i), SANG_[3], on=True) for i in range(4)]; chain(c, u(-14, 52), u(22, 48), 15, IRON, 0, 2.2); [calavera(c, add(mix(u(-14, 52), u(22, 48), k), 0, 15 * sin(k * pi) + 5), .72, eye=RED) for k in (.2, .5, .8)]
    h = add(u(17, 62), 0, 5 * p.head); c.z = (h, 1.2); c.limb(u(4, 52), h, 16, 12, GRO, 'muscle'); [c.spike(add(h, 3 - i * 5, 9), pi / 2 + .25 - i * .1 + .1 * wv(p, i), 24 - i * 3, 4.6, R('1A0C08 4A2012 7A3A1C A85C2C D08A50')) for i in range(3)]; c.ball(add(h, 7, 7 + 5 * p.jaw), 10, 6, GRO); c.ball(add(h, 10, 5 + 3 * p.jaw), 6, 1.5 + 4 * p.jaw, (K, SANG_[1], SANG_[2], SANG_[2], SANG_[3]), line=False); c.ball(h, 13, 12, GRO, 'muscle'); c.ball(add(h, 13, 2), 4.4, 3.6, GRO); [c.spike(add(h, 5 + 9 * i, 9), -pi / 2 - .25 + .5 * i, 13, 3.2, BONE) for i in (0, 1)]; [orb(c, add(h, 5 + i * 7, -2), 1.8, RED) for i in (0, 1)]; c.limb(add(h, 1, -5.5), add(h, 15, -4), 1.8, 1.8, GRO)
    c.poly([add(h, -15, -5), add(h, 17, -6), add(h, 11, -10), add(h, 6, -18), add(h, -7, -18), add(h, -12, -10)], IRON); c.limb(add(h, -15, -5), add(h, 17, -6), 2, 2, RUST, 'metal'); [c.spike(add(h, sx * 11, -12), -pi / 2 + sx * 1.1, 24, 5, HORN, -sx * 1.4) for sx in (-1, 1)]; c.limb(add(h, 5, -18), add(h, 5, -25), 2.6, 2.4, BONE); fire(c, add(h, 5, -26), 2.6, 11, p, ORA)
    baba(c, p, add(h, 12, 14 + 6 * p.jaw), 7); [c.line(add(h, 2 + i * 5, 2), add(h, 1 + i * 5, 8), RED[2], on=True) for i in (0, 1, 2)]; estela(c, p, add(h, 5, -2), 9, RED)
    c.z = None
    s = u(-15, 52); h = tri2(q, add(s, 22, 34), add(s, -20, -34), add(s, 44, 26)); _, h = arm(c, s, h, 54, 13, GRO, 'muscle', 1 if q >= 0 else -1, 10); v = wf(h, tri(q, -.25, -2.4, .75)); c.limb(v(-20), v(44), 3, 3, LEATH); [c.ball(v(k), 3.8, 3.4, IRON, 'metal') for k in (-18, 28)]; c.poly([v(36, -7), v(50, -7), v(50, 7), v(36, 7)], IRON); [c.spike(v(43, s2 * 6), tri(q, -.25, -2.4, .75) + s2 * 1.35, 36, 6.5, STEEL, s2 * .75) for s2 in (-1, 1)]; c.ball(h, 9, 8, GRO)
    c.limb(mix(s, h, .58), mix(s, h, .84), 13, 11.4, IRON, 'metal'); [c.spike(mix(s, h, .6 + i * .11), math.atan2(h[1] - s[1], h[0] - s[0]) - pi / 2, 12, 3.4, STEEL) for i in range(3)]; manchas(c, [v(43, 30), v(38, 20), v(44, -24)])
    c.ball(u(-17, 57), 15, 12, IRON, 'metal'); [c.spike(u(-24 + i * 7, 66), -pi / 2 - .5 + i * .35, 12, 3.6, STEEL) for i in range(3)]; rivets(c, [u(-27, 54), u(-18, 52), u(-9, 54)])
SANG_ = R('16040A 3A0A16 6E1424 A82A38 E8687A')

LAG = R('0A2230 164658 24788A 4CB4B8 B4F4E4'); AGU = R('0C2C54 1A5490 2E8CC8 6CCCF0 E0FCFF'); BRZ = R('10201C 24443A 3E6E58 6EA07C BCD8A4')
@boss('JefeCentinela', .7)
def centinela(c, p):
    """la armadura hueca que el lago llena: sin piernas, sobre una tromba de agua, con un escudo de caracola y un tridente"""
    f = p.fall; H = 46 * (1 - .8 * f) + 2.5 * wv(p); o = (p.dx * 1.7, -H + p.dy); a = p.lean * .9 + .5 * f; u = fr(o, a); q = p.strike; t = p.t
    n = 9
    for i in range(n):      # la tromba
        k = i / (n - 1); y = lerp(-3, o[1] + 6, k); r = lerp(30, 13, k ** .7) + 2 * sin(t * 1.05 + i); c.ball((lerp(p.dx * .4, o[0], k) + 3 * sin(t * 1.05 + i * .9), y), r, 5.4, AGU, 'wet', 0, i in (0, n - 1))
    for i in range(12): k = (i * .37 + t / 6) % 1; w = i * 2.4 + t; c.dots([(o[0] + cos(w) * lerp(33, 16, k), lerp(-2, o[1], k))], AGU[4], True)
    [c.spike((p.dx * .4 + s * (24 + i * 7), -2), -pi / 2 + s * (.5 + i * .3), 14 - i * 3 + 3 * sin(t + i), 3.4, AGU, -s * .9) for s in (-1, 1) for i in range(2)]
    for s2, L, k in ((-1, 9, 0), (1, 8, 2)):      # dos sierpes de agua salen de la tromba
        P = [(p.dx * .4 + s2 * 18, -10)]; A = -pi / 2 + s2 * .95
        for i in range(L): P.append(at(P[-1], A, 11)); A += -s2 * (.05 if i < 3 else .34 if i < 6 else -.62) + .09 * wv(p, i + k)
        c.dark = .15; [c.spike(P[i], math.atan2(P[i][1] - P[i - 1][1], P[i][0] - P[i - 1][0]) - s2 * 2.0, 13, 3.6, LAG) for i in range(2, L)]; c.tube(P, [9 - i * .55 for i in range(L + 1)], AGU, 'wet'); c.dark = 0; z = P[-1]; c.ball(z, 9, 7, AGU, 'wet', A); [c.spike(at(z, A, 4), A + s3 * (.3 + .35 * p.jaw), 17, 4.4, AGU, -s3 * .5) for s3 in (-1, 1)]; [c.spike(at(z, A, 9 + j * 4), A + pi / 2, 5, 1.3, BONE) for j in range(2)]; orb(c, add(at(z, A, 2), 0, -3), 2, RED); [c.spike(at(z, A + pi, 4), A + pi + s3 * .5, 13, 3, LAG) for s3 in (-1, 1)]
    c.dark = .3; s = u(17, 50); h = tri2(p.arm2, add(s, 22, 12), add(s, 6, -26), add(s, 30, 4)); c.limb(s, h, 7, 6, AGU, 'wet'); c.dark = 0
    q0 = add(h, 4, 2); [c.spike(q0, i * pi / 6 - pi / 2 - .5 * 0, 27 - abs(i - 3) * 1.5, 5.4, R('3A1C2C 7A4050 B87070 E8AC94 FFE4C8'), 0) for i in range(-1, 8)]; c.ball(q0, 19, 21, R('3A1C2C 7A4050 B87070 E8AC94 FFE4C8')); [c.line(add(q0, -12, 9), at(add(q0, -4, 2), -1.9 + i * .5, 19), (122, 64, 80), on=True) for i in range(7)]; c.ball(add(q0, -8, 7), 7, 7, BRZ, 'metal'); orb(c, add(q0, -8, 7), 3.6, BLU)
    c.poly([u(-13, 0), u(13, 0), u(26, 48), u(12, 60), u(-14, 60), u(-27, 48)], BRZ); c.ball(u(-1, 38), 21, 16, BRZ, 'metal'); c.poly([u(-6, 46), u(8, 46), u(5, 30), u(1, 22), u(-3, 30)], AGU); orb(c, u(1, 37), 4.4 + p.cast * 2, BLU); glows(c, u(1, 37), 9, 7, t, BLU); [c.limb(u(-14 + i * .6, 20 - i * 7), u(15 - i * .6, 20 - i * 7), 2.6, 2.6, BRZ, 'metal') for i in range(3)]
    [c.limb(u(x, 2), add(u(x, -16 - 3 * (i % 2)), 2 * wv(p, i), 0), 4.6, 2, MOSS) for i, x in enumerate((-13, -5, 4, 12))]; [c.limb(u(x, y), add(u(x, y - L), 2.5 * wv(p, x), 0), 1.6, .8, MOSS) for x, y, L in ((-22, 44, 26), (-15, 50, 20), (19, 44, 22), (8, 30, 16))]
    calavera(c, u(1, 34), .95, 0, eye=BLU); [c.ball(u(x, y), 2.4, 2, STONE) for x, y in ((-19, 30), (-16, 26), (16, 28), (12, 10), (-9, 12))]; [c.dots([u(x, y)], K) for x, y in ((-19, 30), (-16, 26), (16, 28))]
    h = add(u(3, 74), 0, 6 * p.head + 5 * f); c.z = (h, 1.2); c.limb(u(0, 56), h, 8, 7, AGU, 'wet'); c.ball(h, 12, 14, BRZ, 'metal'); c.poly([add(h, -1, -9), add(h, 13, -7), add(h, 12, 11), add(h, 6, 17), add(h, 0, 9)], BRZ); c.poly([add(h, 2, -3), add(h, 13, -2), add(h, 12, 1), add(h, 2, 1)], (K,) * 5); [orb(c, add(h, 5 + i * 5, -1), 1.7, BLU) for i in (0, 1)]; [c.line(add(h, 5 + i * 3, 4), add(h, 5 + i * 2.6, 10), K) for i in range(3)]
    for i in range(7): a2 = -2.75 + i * .33; c.spike(at(add(h, -2, -5), a2, 9), a2, 20 - abs(i - 3) * 2, 3.8, R('4A0E1E 8A2430 C84A48 F08C70 FFD0B0'), .15 * wv(p, i))     # cresta de coral
    [c.spike(add(h, -9, 2 + i * 5), pi - .5 + i * .4, 17, 3.6, R('4A0E1E 8A2430 C84A48 F08C70 FFD0B0')) for i in range(3)]; [c.spike(add(h, 3 + i * 3, 11 + i), pi / 2 + .1, 7, 1.7, BRZ) for i in range(4)]; estela(c, p, add(h, 6, -1), 13, BLU); manchas(c, [])
    c.z = None
    s = u(-22, 50); h = tri2(q, add(s, -7, 32), add(s, -18, -22), add(s, 44, 12)); c.limb(s, mix(s, h, .5), 8, 7, AGU, 'wet', 1); c.limb(mix(s, h, .5), h, 8, 6, BRZ, 'metal', 1); w = tri(q, -1.62, -.35, .12); v = wf(h, w); c.limb(v(-34), v(50), 2.4, 2.4, GOLD, 'metal'); c.ball(v(50), 4.4, 4.4, BRZ, 'metal'); c.limb(v(52, -12), v(52, 12), 2.4, 2.4, GOLD, 'metal'); [c.spike(v(52, k * 12), w, 24 if k == 0 else 18, 3.6, R('16305A 2C6AA8 5CB0E0 A8E4FA F4FFFF')) for k in (-1, 0, 1)]; c.ball(h, 7, 6.4, BRZ, 'metal')
    c.ball(u(-24, 54), 14, 11, BRZ, 'metal', a); [c.ball(u(-30 + i * 6, 62 + (i % 2) * 2), 3, 3, R('4A3C34 8A765E BDA988 E4D6B4 FFFAE6')) for i in range(4)]; c.ball(u(22, 53), 11, 9, BRZ, 'metal', a)

NOB = R('0C0A16 201C34 3A3256 5C5080 9084B0'); MUE = R('16181A 3A4238 646E58 98A07E D4D8B4')
@boss('JefeSenescal', .7)
def senescal(c, p):
    """el que guardaba las llaves del reino: altisimo, en los huesos, con velas en los hombros y un espadon de verdugo"""
    o, u, f, a = base(p, 50, 7, .7); q = p.strike; t = p.t; s = [3 * wv(p, i) for i in range(6)]; ST = R('0E1018 262A38 485064 7C8698 C4CCD4')
    [cara(c, p, u(x, y), s2, (GRN[1], GRN[1], GRN[1], GRN[2], GRN[2]), x) for x, y, s2 in ((-40, 72, 1), (34, 86, .85), (-26, 98, .7))]
    cloth(c, [u(-16, 58), u(6, 60), u(8, 10), (o[0] - 12, -4), (o[0] - 24 + s[1], -9), (o[0] - 32, -2), (o[0] - 42 + s[2], -8), (o[0] - 46 + s[3], -2), u(-24, 20)], NOB, 5, (u(-14, 54), u(4, 54)), ((o[0] - 42 + s[2], -6), (o[0] - 14, -5)))
    c.dark = .35; leg(c, p, u(6, 0), 11, True, 50, 7, ST, 'metal'); z = u(16, 54); h = tri2(p.arm2, add(z, 16, 30), add(z, 14, -14), add(z, 26, 6)); arm(c, z, h, 52, 6, MUE, 'bone', 1, 4); c.dark = 0; c.ball(h, 5, 4.4, MUE, 'bone'); [c.spike(h, .4 + i * .5, 9, 1.5, MUE, .7) for i in range(4)]
    r0 = add(h, 1, 10); [c.ball(add(r0, 0, 0), 8, 8, GOLD, 'metal'), c.ball(r0, 5.4, 5.4, NOB, line=False)]; [(c.limb(at(r0, pi / 2 + (i - 1.5) * .5 + .12 * wv(p), 7), at(r0, pi / 2 + (i - 1.5) * .5 + .12 * wv(p), 22), 1.6, 1.4, RUST if i % 2 else GOLD, 'metal'), c.limb(at(r0, pi / 2 + (i - 1.5) * .5 + .12 * wv(p), 21), add(at(r0, pi / 2 + (i - 1.5) * .5 + .12 * wv(p), 21), 5, 0), 1.6, 1.6, RUST if i % 2 else GOLD)) for i in range(4)]
    leg(c, p, u(-5, 0), -8, False, 50, 8, ST, 'metal'); c.limb(u(0, 2), u(0, 20), 9, 8, MUE, 'bone'); c.poly([u(-20, 58), u(20, 58), u(17, 36), u(9, 20), u(-9, 20), u(-17, 36)], ST); c.ball(u(1, 44), 17, 13, ST, 'metal'); c.poly([u(-3, 38), u(9, 40), u(4, 24), u(-1, 28)], (K, NOB[0], NOB[1], NOB[1], NOB[2])); [c.limb(u(0, 36 - i * 4), u(8 - i, 37 - i * 4), 1.1, .9, MUE) for i in range(3)]
    cloth(c, [u(-9, 20), u(11, 20), (o[0] + 13 + s[0], -12), (o[0] + 6, -4), (o[0] + 1 + s[4], -11), (o[0] - 6, -5), (o[0] - 10 + s[5], -13)], SANG_, 3, (u(-8, 18), u(10, 18)), ((o[0] - 8, -14), (o[0] + 11, -14))); c.limb(u(-12, 19), u(14, 19), 3, 3, GOLD, 'metal'); em = mix(u(1, 14), (o[0] + 1, -14), .4); c.limb(add(em, 0, -7), add(em, 0, 7), 1.4, 1.4, GOLD); c.limb(add(em, -4, -3), add(em, 4, -3), 1.3, 1.3, GOLD)
    fire(c, u(3, 28), 5, 16, p, GRN, 3); chain(c, u(-14, 18), u(15, 18), 9, IRON, 0, 2); trofeo(c, p, u(1, 11), 5, .8, eye=GRN); [c.line(u(-12 + i * 3, 54 - i * 4), u(12 - i * 2, 55 - i * 4), GOLD[2 + i % 2], on=True) for i in range(3)]
    h = add(u(5, 74), 2 * f, 6 * p.head + 4 * f); c.z = (h, 1.32); c.limb(u(1, 58), h, 5, 4.6, MUE, 'bone'); [c.limb(add(h, -9 + i * 2, 2), add(h, -15 + i * 2.6 + s[i], 24 + i), 2.4, .8, R('24262A 4C5052 7C827C ACB0A0 DCDCC8')) for i in range(4)]; c.ball(add(h, 5, 11 + 4 * p.jaw), 6.4, 4.4, MUE, 'bone'); c.ball(h, 10.4, 12, MUE, 'bone'); c.ball(add(h, 7, 5), 5.4, 5, MUE, 'bone'); [c.ball(add(h, 1.6 + i * 7, 0), 2.8, 3.4, (K,) * 5, line=False) for i in (0, 1)]; [orb(c, add(h, 2 + i * 7, 0), 1.5, GRN) for i in (0, 1)]; c.line(add(h, 7, 4), add(h, 7, 6), K); [c.line(add(h, 2 + i * 2, 8), add(h, 2 + i * 2, 10), K) for i in range(5)]
    c.poly([add(h, -11, -5), add(h, 12, -7), add(h, 13, -11), add(h, -11, -10)], GOLD); [c.spike(add(h, -9 + i * 5.2, -10), -pi / 2 - .15 + i * .07, 11 if i % 2 else 7, 2.4, GOLD) for i in range(5)]
    [c.line(add(h, 1 + i * 7, 3), add(h, 1 + i * 6, 10), GRN[2], True) for i in (0, 1)]; estela(c, p, add(h, 2, 0), 12, GRN); [c.spike(add(h, 0 + i * 2.4, 8), pi / 2, 5, 1.2, BONE) for i in range(4)]
    c.z = None
    def velas(x, y, n, w):
        for i in range(n): q1 = u(x + (i - (n - 1) / 2) * w, y - abs(i - (n - 1) / 2) * 2.4); L = 7 + (i * 5) % 7; c.limb(q1, add(q1, 0, -L), 2.4, 2.2, BONE); c.line(add(q1, 1, -L + 2), add(q1, 1, 3), BONE[4]); fire(c, add(q1, 0, -L - 2), 2, 9, p, GRN, i + x)
    velas(27, 54, 2, 5); c.ball(u(22, 52), 10, 8, ST, 'metal'); velas(-21, 64, 3, 7)
    z = u(-18, 54); h = tri2(q, add(z, 16, 40), add(z, -4, -28), add(z, 40, 22)); _, h = arm(c, z, h, 54, 7.4, ST, 'metal', 1 if q >= 0 else -1, 5.4); w = tri(q, .12, -2.3, .55); v = wf(h, w); c.limb(v(-20), v(6), 2.2, 2.2, LEATH); c.ball(v(-21), 3.6, 3.6, GOLD, 'metal'); c.limb(v(6, -11), v(6, 11), 2.6, 2.6, GOLD, 'metal'); c.poly([v(8, -6), v(58, -8), v(70, -4), v(70, 8), v(8, 6)], STEEL, tex='rot'); c.line(v(12, 0), v(62, 0), STEEL[1]); [c.dots([v(18 + i * 7, -1), v(19 + i * 7, 1), v(20 + i * 7, -1)], GRN[2 + (i + t) % 2], True) for i in range(6)]; [c.poly([v(26 + i * 16, 5), v(30 + i * 16, 1.6), v(33 + i * 16, 6)], (K,) * 5) for i in range(2)]; c.ball(h, 6, 5.4, ST, 'metal')
    manchas(c, [v(66, 5), v(58, 6), v(48, 5), v(36, 5)]); [c.spike(v(20 + i * 12, -7), w - pi / 2 + .5, 9, 3, STEEL) for i in range(4)]
    c.ball(u(-20, 57), 13, 10, ST, 'metal', a); c.limb(u(-31, 52), u(-9, 54), 1.6, 1.6, GOLD, 'metal')
    calavera(c, u(-20, 60), 1.35, -.2, STEEL, GRN)

HIE = R('10244A 24508C 4C94CC 9CDCF4 F4FFFF'); NIE = FUR['nieve']
@boss('JefeMinoEscarcha', .95)
def mino_escarcha(c, p):
    """la avalancha: anda sobre los nudillos, lomo de carambanos, un ariete de hielo por cabeza"""
    f = p.fall; q = p.strike; t = p.t; y = -44 * (1 - .6 * f) + p.dy * 1.2; hip = (-30 + p.dx, y + 8); ch = (12 + p.dx * 1.6 + 8 * max(0, q), y - 20 + 14 * max(0, q) - 14 * max(0, -q) + 16 * f)
    c.dark = .35; leg(c, p, add(hip, 6, 2), -14, True, 38, 13, NIE, 'fur', foot='hoof', fcol=HIE); s = add(ch, 18, 2); fx, fy = foot_of(p, .1, 14 * p.step, 8 * min(1, p.step)); h = tri2(p.arm2, (ch[0] + 34 + fx, -7 + fy), add(s, 6, -40), (ch[0] + 48, -8)); arm(c, s, h, 66, 14, NIE, 'fur', -1, 12); c.ball(h, 13, 10, HIE, 'wet'); c.dark = 0
    for i in range(5): z = add(hip, -13 - i * 4, -4 + i * 5 + 2 * wv(p, i)); c.ball(z, 4 - i * .4, 4, NIE, 'fur')
    leg(c, p, add(hip, -4, 2), -30 + 0, False, 38, 15, NIE, 'fur', foot='hoof', fcol=HIE); c.limb(hip, ch, 20, 30, NIE, 'fur', 2); c.limb(add(hip, 8, 10), add(ch, 6, 12), 10, 17, SKIN['ceniza'], 'muscle', 0, False); c.crack(add(ch, 16, 6), add(hip, 8, 8), BLU, 3, 3, t)
    [c.spike(add(mix(hip, ch, i / 6), -5, -8), -2.35 + i * .1, 40 + 12 * sin(i / 6 * pi), 8, HIE[:1] + HIE[:4]) for i in range(7)]
    for i in range(10):      # el lomo helado
        k = i / 9; m = add(mix(hip, ch, k), -6 * (1 - k), -14 - 13 * k); L = 14 + 26 * sin((k * .85 + .12) * pi); c.spike(m, -pi * .72 + k * .35 + (i % 2) * .22, L, 6 + 2 * (i % 2), HIE, .15)
    z = add(mix(hip, ch, .5), -4, -22); c.poly([add(z, -15, 8), add(z, -17, -16), add(z, -4, -29), add(z, 12, -24), add(z, 17, -4), add(z, 10, 10)], HIE); c.dark = .25; calavera(c, add(z, -1, -11), 1, .3); c.limb(add(z, 9, -18), add(z, -7, 5), 1.6, 1.6, STEEL); c.dark = 0; [c.line(add(z, x, y), add(z, x + 6, y + 9), HIE[4], on=True) for x, y in ((-13, -12), (2, -22), (7, -3))]      # un guerrero preso en el hielo
    [c.spike(add(mix(hip, ch, i / 5), 2, 18 + 8 * i / 5), pi / 2, 12 + (i % 2) * 5, 3, HIE) for i in range(1, 6)]
    hd = add(ch, 34 + 4 * max(0, q), -4 + 9 * max(0, q) + 8 * f + 8 * p.head); c.z = (hd, 1.2); c.limb(ch, hd, 24, 17, NIE, 'fur')
    def cuerno(far):
        c.dark = .3 if far else 0; s0 = add(hd, -4 if far else 0, -11); a0 = -2.5 if not far else -.95; c.spike(s0, a0, 60, 9, HIE, 2.0 if not far else .9); c.dark = 0
    cuerno(True); c.ball(hd, 17, 15, NIE, 'fur'); c.limb(add(hd, 7, 4), add(hd, 21, 12), 12, 9, SKIN['ceniza']); c.limb(add(hd, 7, 15), add(hd, 18, 20 + 7 * p.jaw), 5.4, 4.4, SKIN['ceniza']); c.ball(add(hd, 25, 14), 5.6, 6, R('0E1420 22304A 3C5272 5C7898 90B0C8')); c.dots([add(hd, 26, 13), add(hd, 27, 13), add(hd, 22, 13)], K); c.ball(add(hd, 27, 19), 4, 4.4, STEEL, 'metal'); c.ball(add(hd, 27, 18), 2, 2.4, NIE, line=False)
    [c.spike(add(hd, 6 + i * 5, 22 + 3 * p.jaw), pi / 2 + .1, 13 - i * 2, 3, HIE) for i in range(3)]; c.poly([add(hd, -8, -15), add(hd, 12, -12), add(hd, 21, 2), add(hd, 11, 3), add(hd, 0, -4)], HIE); e = add(hd, 8, 1); orb(c, e, 2.8, BLU); c.line(e, add(e, -10, -5 + wv(p)), BLU[3], True); cuerno(False)
    if p.jaw > .4 or p.cast: [c.dots([add(hd, 30 + i * 3 + (t * 2) % 4, 17 + (i % 3 - 1) * (2 + i * .7))], BLU[3 - i % 2], True) for i in range(9)]
    estela(c, p, e, 16, BLU); [c.spike(add(hd, 12 + i * 5, 17), pi / 2 + .1, 11, 2.4, BONE) for i in range(3)]; [c.dots([add(hd, 31 + (i * 5 + t * 3) % 22, 18 + ((i * 7) % 11 - 5) * (.4 + ((i * 5 + t * 3) % 22) / 22))], BLU[3 - i % 2], True) for i in range(12)]; manchas(c, [add(hd, -9, -56), add(hd, 10, -10)])
    c.z = None
    s = add(ch, -8, 4); fx, fy = foot_of(p, .6, 14 * p.step, 8 * min(1, p.step)); h = tri2(q, (ch[0] - 6 + fx, -8 + fy), add(s, -6, -52), (ch[0] + 52, -9)); _, h = arm(c, s, h, 74, 18, NIE, 'fur', -1 if q > -.2 else 1, 15, 3); c.ball(h, 17, 13, HIE, 'wet'); [c.spike(add(h, -9 + i * 7, -8), -pi / 2 - .5 + i * .35, 15, 4.4, HIE) for i in range(4)]; c.ball(add(s, -3, -3), 19, 16, NIE, 'fur')

VEN = R('241A10 5A4630 94784E C8AC78 F0E0B4'); LAP = R('0A1238 182C74 2C54B8 5C8CE8 C0DCFF')
@boss('JefeAsterionTumbas', .85)
def asterion_tumbas(c, p):
    """un minotauro momificado: craneo de toro desnudo, tocado de faraon, vendas que cuelgan y su propio sarcofago a la espalda"""
    o, u, f, a = base(p, 42, 8, .65); q = p.strike; t = p.t
    S0 = lambda x, y: u(-26 + x * .97 + y * .16, 46 + y)      # el sarcofago
    c.poly([S0(-15, -44), S0(15, -44), S0(21, 22), S0(13, 48), S0(0, 54), S0(-13, 48), S0(-21, 22)], GOLD); c.poly([S0(-10, -39), S0(10, -39), S0(15, 21), S0(9, 42), S0(0, 47), S0(-9, 42), S0(-15, 21)], LAP); [c.limb(S0(-15 + i, 14 - i * 11), S0(15 - i, 14 - i * 11), 1.8, 1.8, GOLD, 'metal') for i in range(5)]; c.ball(S0(-2, 32), 8, 9, GOLD, 'metal'); [c.dots([S0(-4 + i * 5, 33), S0(-3 + i * 5, 33)], K) for i in (0, 1)]
    [(c.tube([S0(x, 20), S0(x + s2 * 14, 34 + 3 * wv(p, x)), S0(x + s2 * 22, 24 + k)], [3, 2.6, 2.2], BONE, 'bone'), [c.spike(S0(x + s2 * 22, 24 + k), (0 if s2 > 0 else pi) - .7 + j * .45, 11, 1.7, BONE, .5) for j in range(4)]) for x, s2, k in ((-16, -1, 6), (-14, -1, -16))]; [c.dots([S0(-20 + (i * 13) % 40, 40 - (i * 17 + t * 9) % 90)], AMB[2 + i % 2], True) for i in range(14)]
    c.dark = .35; leg(c, p, u(8, 0), 14, True, 42, 11, VEN, 'rot', foot='hoof', fcol=OBS); z = u(20, 48); h = tri2(p.arm2, add(z, 22, 20), add(z, 14, -26), add(z, 32, 6)); arm(c, z, h, 52, 9, VEN, 'rot', 1, 7); c.dark = 0; c.ball(h, 7, 6, VEN, 'rot')
    if p.cast: orb(c, add(h, 4, -13), 3 + 5 * p.cast, AMB); glows(c, add(h, 4, -13), 13, 10, t, AMB); [c.line(add(h, 4, -13), at(add(h, 4, -13), i * pi / 4 + t * .2, 14), AMB[2], True) for i in range(8)]
    else: c.limb(add(h, 2, 6), add(h, 2, -14), 2, 2, GOLD, 'metal'); c.ball(add(h, 2, -20), 5, 7, GOLD, 'metal'); c.ball(add(h, 2, -20), 2.4, 4, LAP, line=False); c.limb(add(h, -6, -11), add(h, 10, -11), 2, 2, GOLD, 'metal')
    leg(c, p, u(-8, 0), -9, False, 42, 13, VEN, 'rot', foot='hoof', fcol=OBS); c.limb(u(0, 2), u(1, 40), 16, 23, VEN, 'rot', 2); c.ball(u(-1, 46), 27, 18, VEN, 'rot', a * .5)
    [c.line(u(-22 + i * .5, 56 - i * 7), u(23 - i, 50 - i * 7 + (i % 3) * 4), VEN[1 if i % 2 else 4], on=True) for i in range(9)]; c.poly([u(4, 40), u(14, 36), u(12, 24), u(5, 22), u(1, 31)], (K, (20, 10, 20), (30, 16, 30), (30, 16, 30), (40, 20, 40))); [c.limb(u(3, 36 - i * 5), u(13, 34 - i * 5), 1.3, 1.1, BONE) for i in range(3)]; orb(c, u(8, 30), 2.4, AMB)
    for i, (x, y, L) in enumerate(((-24, 40, 30), (-16, 20, 26), (15, 18, 20), (22, 40, 24))): z = u(x, y); w = low(add(z, -4 + 5 * wv(p, i), L * .5)); c.limb(z, w, 2.4, 2, VEN, 'rot'); c.limb(w, low(add(w, -5 + 5 * wv(p, i + 1), L * .5)), 2, 1.1, VEN, 'rot')
    c.poly([u(-27, 62), u(-12, 66), u(14, 66), u(27, 58), u(16, 44), u(0, 39), u(-16, 46)], GOLD); [c.line(u(-24 + i * 4, 59 - i * 3.6), u(24 - i * 4, 56 - i * 3.4), LAP[2 + i % 2], on=True) for i in range(5)]; cloth(c, [u(-10, 4), u(12, 4), (o[0] + 12 + 2 * wv(p), -10), (o[0] - 8 + 2 * wv(p), -10)], LAP, 3, (u(-9, 2), u(11, 2)), ((o[0] - 7, -11), (o[0] + 11, -11))); c.limb(u(-17, 4), u(18, 4), 3.4, 3.4, GOLD, 'metal')
    [calavera(c, u(-14 + i * 9.4, 0), .72, eye=AMB) for i in range(4)]; [c.crack(u(x, y), u(x2, y2), AMB, i + 3, 2, t) for i, (x, y, x2, y2) in enumerate(((-18, 34, -8, 10), (14, 20, 4, 6)))]; [(c.ball(u(x, y), 3, 2.4, LAP, 'wet'), c.dots([add(u(x, y), 2, -1)], GOLD[4])) for x, y in ((-12, 24), (10, 14), (-17, 14))]
    h = add(u(16, 68), 0, 6 * p.head); c.z = (h, 1.18); 
    for i, (x, y) in enumerate(((-17, 18), (6, 24))): c.poly([add(h, x * .6, -12), add(h, x + 9, -8), add(h, x + 7, y + 8), add(h, x - 5, y + 8)], LAP); [c.line(add(h, x - 4 + j * .4, y + 4 - j * 5), add(h, x + 8, y + 4 - j * 5), GOLD[3], on=True) for j in range(7)]
    [c.spike(add(h, sx * 9 - 1, -10), -pi / 2 + sx * 1.25, 46, 6.4, BONE, -sx * 1.9) for sx in (1, -1)]; [c.ball(at(add(h, sx * 9 - 1, -10), -pi / 2 + sx * (1.15), 12), 4.6, 4.6, GOLD, 'metal') for sx in (1, -1)]
    c.ball(h, 12.5, 12, BONE, 'bone'); c.limb(add(h, 7, 4), add(h, 21, 12), 8.4, 5.4, BONE, 'bone'); c.limb(add(h, 4, 12), add(h, 18, 18 + 6 * p.jaw), 3.6, 2.6, BONE, 'bone'); [c.line(add(h, 9 + i * 3, 13 + i), add(h, 9 + i * 3, 16 + i), K) for i in range(4)]; c.ball(add(h, 21, 10), 2.6, 2, (K,) * 5, line=False); c.ball(add(h, 6, 0), 4.6, 4.4, (K,) * 5, line=False); orb(c, add(h, 7, 0), 2.6, AMB); c.crack(add(h, -4, -9), add(h, 3, -3), (K, K, BONE[1], BONE[1]), 2, 1, 0); c.poly([add(h, -12, -7), add(h, 12, -9), add(h, 9, -15), add(h, -9, -15)], GOLD); c.spike(add(h, 9, -12), -.9, 12, 3, GOLD, -1.4); c.dots([add(h, 14, -20)], RED[2], True)
    fire(c, add(h, 5, -4), 3.4, 14, p, AMB, 2, -.6); estela(c, p, add(h, 7, 0), 15, AMB); [c.spike(add(h, 9 + i * 4, 12 + i), pi / 2, 7, 1.7, BONE) for i in range(4)]; c.tube([add(h, 2, -14), add(h, 9, -22), add(h, 5, -30), add(h, 13, -34)], [2.4, 2.4, 3.4, 2.4], GOLD, 'metal'); c.dots([add(h, 13, -35)], RED[2], True)
    c.z = None
    z = u(-21, 50); h = tri2(q, add(z, 24, 28), add(z, -6, -30), add(z, 44, 20)); _, h = arm(c, z, h, 56, 12, VEN, 'rot', 1 if q >= 0 else -1, 9); w = tri(q, .25, -2.2, .5); v = wf(h, w); c.limb(v(-12), v(20), 2.6, 2.6, LAP); c.ball(v(-13), 3.6, 3.6, GOLD, 'metal')
    P = [v(18, 0)]; ang = w; pt = v(18, 0); E1, E2 = [], []
    for i in range(9): ang += (-.5 if i < 2 else .3); pt = at(pt, ang, 7.5); wd = 3 + 3.4 * sin(min(1, i / 8 + .15) * pi * .8); E1.append(at(pt, ang - pi / 2, wd)); E2.append(at(pt, ang + pi / 2, wd * .7))
    c.poly([v(18, -3)] + E1 + [at(pt, ang, 8)] + E2[::-1] + [v(18, 3)], STEEL); [c.dots([mix(E1[i], E2[i], .5)], GOLD[3]) for i in range(1, 9)]; c.ball(h, 9, 8, VEN, 'rot'); c.ball(u(-24, 53), 13, 11, GOLD, 'metal', a); c.ball(u(-24, 53), 6, 5, LAP, 'metal', a)

ROC = R('0A080C 1C161E 352B34 57474C 8A7270')
@boss('JefeCorazonMagma', 1)
def corazon(c, p):
    """no es un golem con corazon: ES el corazon, latiendo dentro de una jaula de roca que flota"""
    f = p.fall; q = p.strike; t = p.t; bob = 3 * wv(p); m = (p.dx * 1.6, lerp(-62, -26, f) + bob + p.dy); beat = 1 + .07 * abs(wv(p, .6)) + .1 * p.cast; u = fr(m, p.lean * .7 + .35 * f)
    for i in range(5): k = (i / 5 + t / 6) % 1; c.limb((m[0] + (i * 7) % 11 - 5, lerp(m[1] + 30, -8, k)), (m[0] + (i * 7) % 11 - 5, lerp(m[1] + 34, -4, k)), 1.6, 3, MAG)
    c.ball((m[0], -2), 26, 4.4, MAG, 'wet'); [c.ball((m[0] + x, -2 - (t + i) % 2), 3, 2.4, MAG) for i, x in enumerate((-22, -9, 12, 23))]
    c.dark = .3; [c.rock(add(m, cos(i * 1.26 + t * .1) * 58, sin(i * 1.26 + t * .1) * 22 - 14), 5 + i % 3 * 2, 5 + i % 2 * 2, i + 20, ROC, t * .1) for i in range(5) if sin(i * 1.26 + t * .1) < 0]
    def garra(sx, z, k):
        g = tri2(z, u(sx * 48, -6), u(sx * 44 + (0 if sx > 0 else -6), 52), add(m, 58 if sx > 0 else 40, 38)); g = low(g, -14); s = u(sx * 26, 16)
        for i in range(4): w = add(mix(s, g, (i + .4) / 4), 0, -7 * sin((i + .5) / 4 * pi)); c.ball(w, 4, 4, MAG, 'wet'); c.rock(w, 7 + i * .8, 6 + i * .8, i + 3 * k, ROC, i)
        c.rock(g, 17, 15, 9 + k, ROC); c.crack(add(g, -9, -6), add(g, 9, 8), MAG, 4 + k, 3, t); A = math.atan2(g[1] - s[1], g[0] - s[0]); [c.spike(at(g, A + (i - 1.5) * .55, 12), A + (i - 1.5) * .35, 17, 5.4, ROC, .3) for i in range(4)]; [c.dots([at(g, A + (i - 1.5) * .5, 27)], MAG[3], True) for i in range(4)]
    [c.spike((p.dx * .4 + x, -2), -pi / 2 + x * .012, 15 + 9 * (i % 2) + 3 * wv(p, i), 5, ROC if i % 2 else MAG, 0) for i, x in enumerate((-38, -27, -15, 16, 28, 40))]; None
    garra(1, p.arm2 if p.arm2 else q * .5, 1); c.dark = 0
    for i in range(6): a = -2.6 + i * .42; c.spike(u(cos(a) * 24, 14 - sin(a) * 16), a, 28 + 9 * (i % 2), 9, ROC, .1)      # corona de basalto
    c.ball(m, 30 * beat, 33 * beat, MAG, 'wet')
    c.ball(u(-9, 13), 17 * beat, 17 * beat, R('4A0608 9A1A10 DC4418 FF8C2C FFE08A'), 'wet'); c.ball(u(12, 12), 15 * beat, 16 * beat, R('4A0608 9A1A10 DC4418 FF8C2C FFE08A'), 'wet'); c.limb(u(0, 6), u(3, -26), 23 * beat, 7, R('4A0608 9A1A10 DC4418 FF8C2C FFE08A'), 'wet')
    for x, y, a, L in ((-12, 27, -2.0, 18), (4, 28, -1.5, 22), (17, 25, -1.0, 16)): z = at(u(x, y), a, L); c.limb(u(x, y), z, 7, 5.4, R('4A0608 9A1A10 DC4418 FF8C2C FFE08A'), 'wet'); c.ball(z, 5.4, 3, (K, (60, 8, 8), (90, 14, 10), (90, 14, 10), MAG[2])); fire(c, z, 4.4, 15 + 6 * p.rage, p, ORA, x)      # las arterias arden
    [c.crack(u(x, y), u(x2, y2), MAG, i + 8, 2.6, t) for i, (x, y, x2, y2) in enumerate(((-18, 18, -2, -16), (16, 18, 4, -20), (-4, 24, 4, 0)))]
    for sx in (-1, 1):      # las costillas de roca
        for i in range(4):
            y = 24 - i * 14; P = [u(sx * (31 - i * 3), y + 6), u(sx * (33 - i * 4), y - 4), u(sx * (22 - i * 3), y - 12), u(sx * (9 - i), y - 13)]; [c.limb(P[j], P[j + 1], 6 - j * 1.2, 4.8 - j * 1.2, ROC, 'rot') for j in range(3)]; c.dots([add(P[1], 0, -3)], ROC[4])
    m2 = u(3, -13); o2 = 5 + 6 * p.jaw + 3 * p.rage; c.ball(m2, 14, o2 + 3, ROC); c.ball(m2, 12, o2, (K, (60, 6, 6), (110, 16, 8), ORA[2], ORA[3]), line=False); [(c.spike(add(m2, -10 + i * 5, -o2 * (1 - ((i - 2) / 3) ** 2 * .7)), pi / 2, 8, 2.8, ROC), c.spike(add(m2, -8 + i * 5, o2 * (1 - ((i - 1.6) / 3) ** 2 * .7)), -pi / 2, 7, 2.6, ROC)) for i in range(5)]; [baba(c, p, add(m2, x, o2), 12, MAG, x) for x in (-5, 5)]
    e = u(5, 4); c.ball(e, 11, 7 + 3 * p.rage, (K,) * 5); c.ball(e, 8.6, 5 + 3 * p.rage, (ORA[1], ORA[1], ORA[2], ORA[3], (255, 255, 230)), line=False); c.limb(add(e, 2, -4 - 2 * p.rage), add(e, 2, 4 + 2 * p.rage), 1.5, 1.5, (K,) * 5, line=False); c.limb(u(-7, 14), u(17, 10), 4, 3.6, ROC, 'rot')      # y te mira
    [ojo(c, p, u(x, y), r, ORA, i) for i, (x, y, r) in enumerate(((-17, 16, 4.4), (21, 17, 3.6), (-13, 3, 3)))]
    garra(-1, q, 5); [c.rock(add(m, cos(i * 1.26 + t * .1) * 58, sin(i * 1.26 + t * .1) * 22 - 14), 5 + i % 3 * 2, 5 + i % 2 * 2, i + 20, ROC, t * .1) for i in range(5) if sin(i * 1.26 + t * .1) >= 0]

MOR = R('0E1E20 1C4440 2E7264 56A88A A8E0B8'); CAS = R('120A18 34142C 641E3C 9C3448 D86C64')
@boss('JefeMorgra', .75)
def morgra(c, p):
    """la reina de los corsarios: casaca, sombrero con calavera, tentaculos por piernas y un ancla por arma"""
    f = p.fall; o = (p.dx * 1.6, -44 * (1 - .65 * f) + p.dy - p.breath); a = p.lean * .8 + .1 + .6 * f; u = fr(o, a); q = p.strike; t = p.t
    def tent(i, far):
        x = (-34, -17, 2, 20, 36)[i] if not far else (-26, -8, 12, 29)[i]; s = u(x * .35, 2); g = (p.dx * .4 + x + 5 * wv(p, i * 1.3 + far * 2) * (1 + p.step), -4 - 4 * max(0, wv(p, i * 1.7)) * (p.step > 0)); e = add(mix(s, g, .5), x * .25, 3); c.limb(s, e, 9, 7, MOR, 'wet'); c.limb(e, g, 7, 4.6, MOR, 'wet'); k = 1 if x >= 0 else -1; c.limb(g, add(g, k * 9, 1), 4.6, 3, MOR, 'wet'); c.spike(add(g, k * 9, 1), 0 if k > 0 else pi, 13, 3, MOR, -k * 2.4); [c.ball(add(mix(e, g, j / 3), 2 * k, 3), 1.6, 1.4, R('4A3040 8A6070 C89898 E8C8B8 FFF0E0'), line=False) for j in range(1, 4)]
    c.dark = .35; [tent(i, True) for i in range(4)]; w = [3 * wv(p, i) for i in range(5)]
    for s2, L, k in ((-1, 10, 0), (1, 9, 2)):      # los brazos del kraken
        P = [(o[0] + s2 * 16, -8)]; A = -pi / 2 + s2 * 1.0
        for i in range(L): P.append(at(P[-1], A, 12)); A += -s2 * (.06 if i < 4 else -.5 if i > 6 else .3) + .1 * wv(p, i * .8 + k)
        c.tube(P, [9.4 - i * .85 for i in range(L + 1)], MOR, 'wet'); [(c.ball(add(P[i], -s2 * (6 - i * .45), 1), 2.6 - i * .12, 2.4 - i * .1, R('4A3040 8A6070 C89898 E8C8B8 FFF0E0')), c.dots([add(P[i], -s2 * (6 - i * .45), 1)], K)) for i in range(1, L - 1)]
    cloth(c, [u(-18, 48), u(10, 48), u(12, 0), (o[0] - 8, -14), (o[0] - 26 + w[0], -10), (o[0] - 38 + w[1], -18), u(-24, 10)], CAS, 4, (u(-15, 40), u(4, 40)), ((o[0] - 36 + w[1], -18), (o[0] - 12, -14)))
    s = u(15, 42); h = tri2(p.arm2, add(s, 26, 14), add(s, 16, -20), add(s, 32, 2)); arm(c, s, h, 44, 8, CAS, '', 1, 7); c.dark = 0
    A = tri(p.arm2, .1, -.9, 0); v = wf(h, A); c.limb(v(-6), v(26), 8, 7, IRON, 'metal'); [c.limb(v(k, -8), v(k, 8), 1.8, 1.8, GOLD, 'metal') for k in (0, 12)]; c.limb(v(25, -8.5), v(25, 8.5), 2.8, 2.8, GOLD, 'metal'); c.ball(v(27), 3, 6, (K,) * 5, '', A, False)      # el canon en el puno
    if p.cast: fire(c, v(30), 5, 20 * p.cast, p, ORA, 0, A + pi / 2)
    [tent(i, False) for i in range(5)]; c.limb(u(0, 0), u(0, 34), 13, 15, MOR, 'wet', -1.5); c.ball(u(0, 36), 19, 13, CAS); c.ball(u(8, 33), 9, 7.4, MOR, 'wet'); c.ball(u(1, 32), 8, 7.4, CAS); c.poly([u(-19, 48), u(-3, 48), u(-4, 2), u(-10, -12), u(-20, 0)], CAS); c.poly([u(13, 47), u(20, 44), u(18, 4), u(13, -8), u(12, 10)], CAS); [c.ball(u(-6, 40 - i * 7), 1.7, 1.7, GOLD) for i in range(5)]; c.limb(u(-4, 47), u(-4, 2), 1.2, 1.2, GOLD, 'metal'); c.limb(u(-18, 10), u(18, 9), 4, 4, LEATH); c.poly([u(1, 14), u(12, 14), u(12, 4), u(1, 4)], GOLD); c.poly([u(4, 11), u(9, 11), u(9, 7), u(4, 7)], LEATH)
    [c.limb(u(-18, 44 - i * 2), u(12 + i, 20 - i * 3), 1.4, 1.4, GOLD, 'metal') for i in (0, 2)]; c.limb(u(16, 47), u(-12, 12), 2.6, 2.6, LEATH)
    [c.ball(u(x, y), 2.4, 2, STONE) for x, y in ((-14, 30), (-11, 24), (16, 34), (15, 16))]; [trofeo(c, p, u(x, 8), 8, .72, k=x, eye=GRN) for x in (-13, 15)]; [c.line(u(-15, y), u(-19, y - 7), CAS[4], on=True) for y in (44, 32, 20)]
    h = add(u(7, 60), 0, 5 * p.head + 3 * f); c.z = (h, 1.24); [(c.limb(add(h, -7 - i * 2, -3), add(h, -17 - i * 2 + w[i], 14 + i * 5), 4.6, 3.4, MOR, 'wet'), c.spike(add(h, -17 - i * 2 + w[i], 14 + i * 5), 1.9, 13, 3.2, MOR, 1.7)) for i in range(4)]
    c.limb(u(2, 48), h, 7, 7, MOR, 'wet'); c.ball(add(h, 6, 9 + 3 * p.jaw), 6.4, 4.4, MOR, 'wet'); c.ball(h, 11, 12, MOR, 'wet'); c.ball(add(h, 8, 6), 4.6, 1.6 + 3 * p.jaw, SANG_, line=False); [c.spike(add(h, 5 + i * 3, 5 - p.jaw), pi / 2, 4.4, 1.1, BONE) for i in range(3)]; c.dots([add(h, 11, 2), add(h, 12, 2)], K); orb(c, add(h, 9, -2), 2.2, AMB); c.ball(add(h, 1, -2), 3.6, 3.4, OBS); c.line(add(h, -9, -6), add(h, 11, -4), OBS[0]); c.limb(add(h, 4, -6), add(h, 13, -4), 1.2, 1, MOR)
    c.poly([add(h, -26, -13), add(h, -16, -8), add(h, 14, -7), add(h, 24, -13), add(h, 17, -25), add(h, 2, -34), add(h, -14, -27)], OBS); c.limb(add(h, -26, -13), add(h, -14, -8), 1.8, 1.8, GOLD, 'metal'); c.limb(add(h, -14, -8), add(h, 14, -7), 1.8, 1.8, GOLD, 'metal'); c.limb(add(h, 14, -7), add(h, 24, -13), 1.8, 1.8, GOLD, 'metal')
    k = add(h, 3, -20); [c.limb(add(k, -8 * s2, 6), add(k, 8 * s2, -3), 1.3, 1.3, BONE) for s2 in (1, -1)]; c.ball(k, 5.4, 5, BONE, 'bone'); c.ball(add(k, 1, 5), 3, 2.4, BONE, 'bone'); c.dots([add(k, -1, 0), add(k, -2, 0), add(k, 3, 0), add(k, 2, 0), add(k, -1, 1), add(k, 3, 1)], K); [c.spike(add(h, -16 + i * 2, -23), -2.6 - i * .25 + .08 * wv(p, i), 28 - i * 3, 4, (CAS, MOR, CAS)[i], -.8) for i in range(3)]
    estela(c, p, add(h, 9, -2), 13, AMB); [c.spike(add(h, 4 + i * 2.6, 4), pi / 2, 7 if i % 3 == 0 else 5, 1.4, BONE) for i in range(4)]; [c.spike(add(h, 3 + i * 3.4, 10 + 3 * p.jaw), pi / 2 + .5 - i * .25 + .15 * wv(p, i), 15 - i, 2.7, MOR, .8 - i * .4) for i in range(4)]
    c.z = None
    s = u(-17, 43); h = tri2(q, add(s, 6, 30), add(s, -14, -26), add(s, 40, 16)); _, h = arm(c, s, h, 48, 9.4, CAS, '', 1 if q >= 0 else -1, 8); c.limb(add(h, -3, -4), add(h, 3, 3), 8, 8, CAS); c.limb(add(h, -6, 0), add(h, 4, 5), 1.6, 1.6, GOLD, 'metal')
    w0 = tri(q, 1.9, -2.5, .25); v = wf(h, w0); L = 40; c.limb(v(-12), v(L), 3.4, 3.4, IRON, 'metal'); c.ball(v(-16), 6, 6, IRON, 'metal'); c.ball(v(-16), 3, 3, (K,) * 5, line=False); c.limb(v(-4, -13), v(-4, 13), 2.8, 2.8, RUST, 'metal')
    for s2 in (-1, 1): P = [v(L, 0), v(L + 1, s2 * 11), v(L - 7, s2 * 20), v(L - 17, s2 * 23)]; [c.limb(P[i], P[i + 1], 5 - i, 4 - i * .6, IRON, 'metal') for i in range(3)]; c.poly([v(L - 27, s2 * 25), v(L - 13, s2 * 17), v(L - 12, s2 * 29)], STEEL)
    manchas(c, [v(L - 20, 24), v(L - 14, -22), v(L, 4), v(L - 8, 18)]); [c.ball(v(k, 2), 2.4, 2, STONE) for k in (8, 20, 26)]
    chain(c, v(-20), add(v(-20), -8, 16), 4, IRON, 7); c.ball(h, 7, 6.4, MOR, 'wet'); c.ball(u(-18, 46), 11, 8, CAS); c.limb(u(-28, 44), u(-8, 47), 1.8, 1.8, GOLD, 'metal'); [c.limb(u(-28 + i * 4, 43), add(u(-28 + i * 4, 37), 0, 0), 1.2, .9, GOLD) for i in range(5)]
for _x in 'bcd':
    _f = __import__('os').path.join(__import__('os').path.dirname(__import__('os').path.abspath(__file__)), f'jefes27_{_x}.py')
    if __import__('os').path.exists(_f): exec(compile(open(_f, encoding='utf8').read(), _f, 'exec'))
if __name__ == '__main__':
    import jefes27_juego; jefes27_juego.main(sys.argv[1:])
