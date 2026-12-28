"""La Madre de Sangre (2026-12-25): la reina de la Cripta Carmesi, con cuerpo propio y las mismas 8 x 10 posturas de los demas gigantes.
Mascara palida de seis ojos, corona de astas, halo de sangre, cuatro patas-guadana a la espalda, costillar abierto con el corazon latiendo,
vestido de sangre con los rostros de los que se ha bebido y una guadana de hueso.   gigantes.py la llama para 'madre'."""
import random
from gigantes import *
import gigantes as g
SK = tuple(map(H, ('3E2A38', '76586A', 'B090A0', 'E2CCD0', 'FBF0EC')))          # her dead skin

def scythe(cv, x, y, ang, glow, t, c, flip=False):
    a = rad(ang); u = (sin(a), -cos(a)); z = -1 if flip else 1; n = (-u[1] * z, u[0] * z); q = lambda s, k=0: (x + u[0] * s + n[0] * k, y + u[1] * s + n[1] * k); im, d = layer(); b, m, r = c['b'], c['m'], c['a']
    d.line(p(q(-36), q(-10, -1), q(20, 1), q(46)), fill=b[0], width=5); d.line(p(q(-36, -1), q(-10, -2), q(20), q(46, -1)), fill=b[1], width=2)
    for s in range(-30, 44, 9): d.line(p(q(s, -3), q(s + 1, 3)), fill=b[2], width=2)
    for s in (-14, -8, -2): d.line(p(q(s, -3), q(s + 4, 3)), fill=r[2], width=2)
    d.polygon(p(q(38, -10), q(48, -12), q(57, 6), q(56, 26), q(47, 44), q(30, 58), q(36, 42), q(38, 26), q(36, 10)), fill=r[1])
    d.polygon(p(q(42, -6), q(50, -8), q(55, 8), q(53, 25), q(45, 41), q(42, 26), q(41, 8)), fill=r[2]); d.line(p(q(49, -8), q(55, 8), q(53, 25), q(44, 43)), fill=r[4], width=1)
    d.line(p(q(36, 10), q(38, 26), q(36, 42), q(30, 57)), fill=m[2] if glow else b[2], width=2)
    for s, k in ((55, 4), (56, 18), (51, 34)): d.polygon(p(q(s - 3, k - 3), q(s + 8, k - 2), q(s - 3, k + 4)), fill=b[2])
    d.polygon(p(q(38, -8), q(44, -22), q(48, -9)), fill=b[2]); ell(d, *q(43), 6, 6, b[1]); ell(d, *q(43), 4, 4, m[1]); ell(d, *q(43), 1.6, 1.6, m[3] if glow else K); im = outline(im); d = ImageDraw.Draw(im)
    for i, s in enumerate((14, 26, 38, 50)):                              # it drips
        X, Y = q(46 - i * 4, s); L = 2 + (t * 2 + i * 5) % 7; d.line(p((X, Y), (X, Y + L)), fill=m[1])
    if glow > 1: d.line(p(q(33, 10), q(34, 26), q(32, 42), q(24, 60)), fill=m[1], width=2)
    cv.alpha_composite(im)

def bladearm(cv, x, y, side, hi, k, t, c, far):
    """one of the four: a spider's leg of bone that ends in a blade; k 0 folded, 1 spread"""
    b = c['b']; f = sin(t * pi / 4 + hi * 1.3) * (1.5 + 2 * k); col = (b[0], b[0], b[1]) if far else b; X = lambda q: x + side * q
    if hi: e = (X(25 + 9 * k), y - 32 - 20 * k + f); j = (X(42 + 24 * k), y - 34 - 14 * k + f); T = (X(47 + 42 * k), y + 8 - 34 * k + f * 1.6)
    else: e = (X(32 + 8 * k), y - 6 - 12 * k + f); j = (X(45 + 20 * k), y + 6 - 12 * k + f); T = (X(42 + 36 * k), y + 48 - 22 * k + f * 1.4)
    cap(cv, (x, y), e, 4.6, 3.4, col); cap(cv, e, j, 3.6, 3, col); L = max(1, math.hypot(T[0] - j[0], T[1] - j[1])); u = ((T[0] - j[0]) / L, (T[1] - j[1]) / L); w = (-u[1] * side, u[0] * side); q = lambda s, h: (j[0] + u[0] * s * L + w[0] * h, j[1] + u[1] * s * L + w[1] * h)
    poly(cv, (q(-.12, -3), q(.2, -6.5), q(.6, -5.5), q(1, 0), q(.55, 2), q(.1, 4)), c['a'][1] if far else c['a'][2], c['a'][3 if far else 4], c['a'][0]); lines(cv, [(q(.15, 2.6), q(.55, 1), q(.96, 0))], b[1 if far else 2], 2)
    for z in (e, j): im, d = layer(); ell(d, *z, 3.8, 3.8, col[1]); ell(d, z[0] - 1, z[1] - 1, 1.6, 1.6, col[2]); cv.alpha_composite(outline(im))
    poly(cv, ((e[0] - 2.5, e[1]), (e[0] - side * 4, e[1] - 10), (e[0] + 2.5, e[1] - 1)), col[2], col[2], col[0])

def face(cv, x, y, s, c, seed, t):
    """a drowned face that pushes the cloth from inside"""
    im, d = layer(); a = c['a']; ell(d, x, y, 5.4 * s, 7 * s, a[3]); ell(d, x - 1, y - 1.6, 3.8 * s, 4.6 * s, a[4]); 
    for k in (-1, 1): ell(d, x + k * 2.2 * s, y - 1.5 * s, 1.5 * s, 1.7 * s, a[0])
    ell(d, x, y + 3.2 * s, 1.5 * s, (1.8 + (t + seed) % 8 / 5) * s, a[0]); cv.alpha_composite(im)

def head(cv, x, y, P, c):
    a, b, m, G = c['a'], c['b'], c['m'], c['g']; mo = P['mouth']; t = P['t']; w = sin(t * pi / 4)
    # antlers of bone, wet at the tips
    for s in (-1, 1):
        o = 2 if s > 0 else 0; main = [(x + 1 + s * 6, y - 11), (x + 1 + s * 15, y - 21), (x + 1 + s * 15, y - 33), (x + 1 + s * 24, y - 45)]; im, d = layer(); Q = spline(main, 30)
        tw = [(Q[9], (s * 13, -4)), (Q[15], (-s * 7, -13)), (Q[20], (s * 12, -6))]
        for i, (X, Y) in enumerate(Q): r = 3.7 * (1 - i / 30) + .9; ell(d, X, Y, r, r, b[0] if i % 6 == 0 else b[1])
        for i, (X, Y) in enumerate(Q): r = 3.7 * (1 - i / 30) + .9; ell(d, X - r * .3, Y - r * .3, r * .5, r * .5, b[2])
        for (X, Y), (dx, dy) in tw:
            for i in range(9): q = i / 8; r = 2.2 * (1 - q) + .5; ell(d, X + dx * q, Y + dy * q - 2 * q * q * 2, r, r, b[2] if i % 3 else b[1])
        for X, Y in (Q[-1], (tw[0][0][0] + tw[0][1][0], tw[0][0][1] + tw[0][1][1] - 4), (tw[2][0][0] + tw[2][1][0], tw[2][0][1] + tw[2][1][1] - 4)): ell(d, X, Y, 1.6, 2, m[1]); d.line(p((X, Y), (X, Y + 2 + (t + round(X)) % 5)), fill=m[1])
        cv.alpha_composite(outline(im))
    for X, L, h in ((-6, 15, -16), (7, 14, 14), (1, 22, 0)): crystal(cv, x + 1 + X, y - 9, L, 3.2, h, (a[2], m[1], m[2], m[3]))
    # the cowl
    poly(cv, ((x - 13, y + 14), (x - 14, y - 2), (x - 8, y - 12), (x + 2, y - 15), (x + 12, y - 11), (x + 16, y - 1), (x + 14, y + 13), (x + 8, y + 20), (x - 6, y + 20)), a[1], a[2], a[0], 3)
    # jaw, then the mask
    if mo:
        poly(cv, ((x - 5, y + 8), (x + 10, y + 8), (x + 9, y + 15 + mo * 1.5), (x + 4, y + 19 + mo * 1.6), (x - 1, y + 16 + mo * 1.5)), SK[1], SK[2], SK[0], 2); poly(cv, ((x - 4, y + 8), (x + 9, y + 8), (x + 7, y + 13 + mo * 1.3), (x + 3, y + 15 + mo * 1.3), (x - 1, y + 13 + mo * 1.2)), a[0], line=False)
        poly(cv, ((x, y + 11 + mo), (x + 3, y + 15 + mo * 1.5), (x + 6, y + 11 + mo)), m[0], line=False)
        for i in range(4): X = x - 1 + i * 2.8; lines(cv, [((X, y + 13 + mo * 1.2), (X, y + 11 + mo * 1.2))], SK[4])
    poly(cv, ((x - 9, y - 2), (x - 6, y - 9), (x + 2, y - 12), (x + 10, y - 9), (x + 13, y - 2), (x + 11, y + 6), (x + 7, y + 11), (x + 3, y + 14 - min(mo, 3)), (x - 2, y + 11), (x - 7, y + 6)), SK[3], SK[4], SK[2], 3)
    lines(cv, [((x + 3, y - 11), (x + 1, y - 5), (x + 4, y - 1)), ((x + 9, y + 5), (x + 7, y + 9))], SK[1])
    e = (SK[1], m[1], m[2])[P['eyes']]
    for s, X in ((-1, x - 2), (1, x + 8)): poly(cv, ((X - s * 4.4 if s > 0 else X + 4, y + 1), (X + s * 1, y - 3), (X + s * 5, y - 5), (X + s * 4, y + 1), (X, y + 3)), K, line=False); lines(cv, [((X - 1, y), (X + 1, y))], e, 2); lines(cv, [((X, y), (X, y))], m[3] if P['eyes'] else e)
    for X, Y in ((-5, -5.5), (11, -5.5), (-.5, -8), (6.5, -8)): im, d = layer(); ell(d, x + X, y + Y, 1.4, 1.2, K); d.point(p((x + X, y + Y)), fill=e); cv.alpha_composite(im)
    for X, L in ((-3, 8), (-1, 5), (8, 9), (10, 5)): L += (t + X) % 3; lines(cv, [((x + X, y + 3), (x + X, y + 3 + L))], a[2] if X in (-1, 10) else a[3])
    if not mo: lines(cv, [((x, y + 8), (x + 3, y + 9), (x + 7, y + 7))], a[0], 1); lines(cv, [((x + 1, y + 9), (x + 1, y + 11)), ((x + 6, y + 8), (x + 6, y + 10))], SK[4])
    else:
        for X, L in ((-3, 3), (0, 6), (6, 6), (9, 3)): poly(cv, ((x + X - 1.2, y + 8), (x + X, y + 9 + L), (x + X + 1.2, y + 8)), SK[4], line=False)
    if P['eyes'] > 1: lines(cv, [((x - 6, y - 4), (x - 15, y - 10 + w)), ((x + 12, y - 4), (x + 20, y - 10 - w))], m[1])
    lines(cv, [((x - 8, y - 7), (x + 2, y - 10), (x + 11, y - 7))], G[1], 2); im, d = layer(); ell(d, x + 2, y - 10, 2.4, 2.6, m[1]); d.point(p((x + 1, y - 11)), fill=m[3]); cv.alpha_composite(outline(im, G[0]))

def draw(P):
    c = PAL['madre']; a, m, D, b, G = c['a'], c['m'], c['d'], c['b'], c['g']; t, x0, lean, cr, k = P['t'], P['x0'], P['lean'], min(34, P['crouch']), P['wing']; air = min(0, P.get('air', 0)) * 2; cv = Image.new('RGBA', S); w8 = lambda o=0: sin(t * pi / 4 + o)
    def T(x, y): q = (GY - y) / 60.0; return x + x0 + lean * q, y + P['bob'] + air + cr * min(1.25, max(0, q))
    hip, chest = T(52, 50), T(53, 28); ns, fs = T(33, 21), T(74, 22); hd = T(56 + P['headd'][0], -6 + P['headd'][1]); core = P['core']
    nh = (P['nh'][0] + x0, P['nh'][1] - 8 + P['bob'] + air); fh = (P['fh'][0] + x0, P['fh'][1] - 8 + P['bob'] + air)
    if cr > 20: nh = (nh[0], min(nh[1] + 6, GY - 8)); fh = (fh[0], min(fh[1] + 6, GY - 8))
    if P['two']: q = rad(P['wa']); fh = (nh[0] + sin(q) * 17 + 2, nh[1] - cos(q) * 17)
    # --- the pool she stands on
    im, d = layer(); r = 45 + 2 * w8() - (6 if air else 0); ell(d, 51 + x0 * .6, GY, r + 2, 6.6, a[0]); ell(d, 51 + x0 * .6, GY, r, 5.2, a[1]); ell(d, 47 + x0 * .6, GY - 1, r * .8, 3.2, a[2])
    for i in range(6): X = 51 + x0 * .6 + (i - 2.5) * 14 + 3 * w8(i); ell(d, X, GY - 1 + (i % 2), 5, 1, a[3])
    cv.alpha_composite(im)
    # --- the halo: a broken ring of blood and thorns
    if core:
        hx, hy = hd[0] + 1, hd[1] - 12; R = 34 + core * 1.5; im, d = layer()
        for i in range(160): h = i * pi / 80; ell(d, hx + cos(h) * R, hy + sin(h) * R, 1.6, 1.6, a[2]); ell(d, hx + cos(h) * (R - .6), hy + sin(h) * (R - .6), .7, .7, m[1] if (i // 4 + t) % 5 else m[2])
        cv.alpha_composite(outline(im, a[0]))
        for i in range(16): h = i * 22.5 + t * 2.8; u = rad(h); crystal(cv, hx + sin(u) * (R + 1), hy - cos(u) * (R + 1), (11 if i % 2 == 0 else 5) + core, 2.4, h, (a[1], a[3], m[2], m[3]))
    # --- four arms of bone
    bx, by = T(53, 28)
    for hi in (0, 1): bladearm(cv, bx + 5, by, 1, hi, k, t, c, True)
    for hi in (0, 1): bladearm(cv, bx - 5, by, -1, hi, k, t, c, False)
    # --- hair: blood that never falls
    for i in range(7):
        s = T(47 + i * 2, -8 + abs(i - 3)); L = 58 + (i % 3) * 9; sw = w8(i * .7) * (3 + 3 * k); P0 = [s, (s[0] - 18 - i * .3, s[1] + 16), (s[0] - 23 - (i % 3) * 5 + sw * .5 - lean * .4, s[1] + L * .55), (s[0] - 21 - (i % 4) * 6 + sw - lean * .9, min(GY - 2, s[1] + L))]
        im, d = layer()
        for j, (X, Y) in enumerate(spline(P0, 44)): r = 4.8 * (1 - j / 44) + .8; ell(d, X, Y, r, r, a[0] if i % 2 else a[1]); ell(d, X - r * .4, Y - r * .3, r * .45, r * .45, a[1] if i % 2 else a[2])
        cv.alpha_composite(outline(im))
    # --- limbs
    def arm(s, h, far):
        sk = SK[0:3] if far else SK[1:4]; e = joint((s[0], s[1] + 3), h, 24, 23, 1 if not far else -1) if h[1] >= s[1] - 8 else joint((s[0], s[1] + 3), h, 24, 23, -1 if not far else 1)
        cap(cv, (s[0], s[1] + 3), e, 7, 5, sk, 1); q = lambda z, w: (e[0] + (h[0] - e[0]) * z - (h[1] - e[1]) * w, e[1] + (h[1] - e[1]) * z + (h[0] - e[0]) * w)
        poly(cv, (q(-.12, .3), q(.3, .34), (q(.75, .1)[0] - 4, q(.75, .1)[1] + 26 + 2 * w8(1)), (q(.35, .1)[0] - 8, q(.35, .1)[1] + 17), (q(0, 0)[0] - 9, q(0, 0)[1] + 25 + 2 * w8()), q(-.15, -.1)), a[1] if far else a[2], a[2] if far else a[3], a[0], 2)   # torn sleeve
        cap(cv, e, h, 5.4, 4.2, sk, .8); poly(cv, (q(.4, .24), q(.92, .22), q(.92, -.22), q(.4, -.24)), G[0] if far else G[1], G[2 if not far else 1], G[0]); [poly(cv, (q(z - .09, -.2), q(z, -.52), q(z + .09, -.2)), b[2]) for z in (.5, .74)]
    def claw(h, s, far, open_):
        sk = SK[0:3] if far else SK[1:4]; im, d = layer(); ell(d, *h, 5.4, 5.2, sk[1]); ell(d, h[0] - 1.4, h[1] - 1.4, 3.2, 3, sk[2]); cv.alpha_composite(outline(im)); base = math.atan2(h[1] - s[1], h[0] - s[0])
        for i in range(4):
            f = base + (i - 1.5) * (.42 if open_ else .24) + (0 if open_ else .35); L = 9 if open_ else 7; m1 = (h[0] + cos(f) * L, h[1] + sin(f) * L); f2 = f + (.25 if open_ else .7); m2 = (m1[0] + cos(f2) * 11, m1[1] + sin(f2) * 11); cap(cv, h, m1, 2.6, 2, sk, 0); n = (-sin(f2) * 2.2, cos(f2) * 2.2); poly(cv, ((m1[0] + n[0], m1[1] + n[1]), m2, (m1[0] - n[0], m1[1] - n[1])), a[3], a[4], a[1], 1)
    def shoulder(s, far):
        x, y = s
        for X, Y in ((-17, -10), (-9, -20), (2, -23)) if not far else ((16, -10), (9, -20), (-1, -22)): poly(cv, ((x + X * .4 - 3, y - 2), (x + X * 1.15, y + Y), (x + X * .4 + 4, y - 3)), b[1] if far else b[2], b[2], b[0])
        poly(cv, ((x - 13, y + 7), (x - 12, y - 4), (x - 4, y - 9), (x + 6, y - 9), (x + 12, y - 3), (x + 12, y + 7), (x + 5, y + 12), (x - 1, y + 6), (x - 7, y + 13)), a[1] if far else a[2], a[3], a[0], 3); lines(cv, [((x - 11, y + 4), (x, y + 2), (x + 11, y + 4))], G[1 if far else 2], 2)
    def far_arm(): arm(fs, fh, True); (None if P['two'] else claw(fh, fs, True, P['open'])); shoulder(fs, True)
    if not P['front']:
        far_arm()
        if P['orb']: orb(cv, fh[0] + 12, fh[1] - 3, P['orb'], t, m)
    # --- the dress: three layers of blood that drags on the floor
    dn, df = (P['nf'][0] - 34) * .5, (P['ff'][0] - 70) * .5; B = GY + min(0, air) * .55; lo = lambda x: B + 1 - (3 if air else 0)
    def hem(l, r, y, n, amp, ph): return [(l + (r - l) * i / n, y - (amp if i % 2 else 0) + 1.5 * sin(t * pi / 4 + i * 1.7 + ph)) for i in range(n, -1, -1)]
    LL, RR = 10 + x0 + dn, 96 + x0 + df
    poly(cv, [T(38, 48), T(68, 48), T(80, 64), (RR, B - 5)] + hem(LL, RR, B + (8 if air else 2), 12, 7 if air else 4, 0) + [(LL, B - 5), T(26, 64)], a[1], a[2], a[0], 4)
    for X, i in ((23, 0), (40, 1), (62, 2), (80, 3)): lines(cv, [(T(48 + (X - 50) * .2, 52), T(X, 74), (X + (X - 50) * .35 + x0 + (dn + df) / 2, B - 3))], a[0], 2)
    for X, Y, z, i in ((25, 80, 1.05, 1), (79, 81, .95, 5), (68, 69, .75, 3)): q = T(X, Y); face(cv, q[0], min(q[1], B - 8), z, c, i, t)
    poly(cv, [T(39, 47), T(67, 47), T(76, 62), T(83, 77)] + [(x_, y_) for x_, y_ in [T(80 - i * 7.2, (82 if i % 2 == 0 else 72) + 1.5 * w8(i)) for i in range(9)]] + [T(29, 62)], D[1], D[2], D[0], 3)
    lines(cv, [(T(29, 63), T(24, 78)), (T(42, 56), T(38, 74)), (T(62, 56), T(66, 74))], D[0], 2); lines(cv, [(T(34, 60), T(30, 74)), (T(52, 58), T(52, 72)), (T(72, 62), T(76, 74))], D[2])
    sash = [T(46, 50), T(61, 50), T(64, 70), T(60 + 1.5 * w8(), 88), T(55, 82), T(51 + 1.5 * w8(1), 92), T(47, 82), T(43, 87)]; poly(cv, [(X, min(Y, B)) for X, Y in sash], a[3], a[4], a[1], 3); q = T(54, 68); face(cv, *q, 1.0, c, 2, t); 
    im, d = layer()
    for i in range(9):                                                   # drops that fall from the hem
        X = LL + 6 + i * 9.6; Y = B - 14 + (i * 7 + t * 2) % 14; d.line(p((X, Y), (X, Y + 2)), fill=m[1])
    cv.alpha_composite(im)
    # --- the bodice: ribs outside, the heart inside
    poly(cv, (T(30, 20), T(40, 13), T(67, 13), T(78, 21), T(73, 34), T(66, 45), T(68, 51), T(38, 51), T(40, 45), T(34, 34)), D[1], D[2], D[0], 3)
    x, y = T(54, 31); r = (3.5, 7, 8.5, 10.5)[core] + (.9 * w8() if core else 0); im, d = layer(); ell(d, x, y, 13, 14, a[0]); cv.alpha_composite(im)
    im, d = layer(); ell(d, x - r * .32, y - r * .2, r * .74, r * .72, a[3] if core else a[1]); ell(d, x + r * .36, y - r * .26, r * .64, r * .62, a[3] if core else a[1]); d.polygon(p((x - r * .98, y - r * .05), (x + r * .96, y - r * .1), (x + r * .1, y + r * 1.25)), fill=a[3] if core else a[1])
    if core: ell(d, x - r * .3, y - r * .3, r * .42, r * .4, m[1]); ell(d, x - r * .34, y - r * .36, r * .2, r * .2, m[3] if core > 1 else m[2]); d.line(p((x + 1, y - r), (x + 3, y - r * 1.6)), fill=a[4], width=2)
    cv.alpha_composite(im); lines(cv, [((x - r, y - 2), T(38, 24)), ((x + r, y - 2), T(71, 24)), ((x, y + r), T(50, 47)), ((x + r * .6, y + r * .6), T(66, 42))], m[1] if core else a[1], 1 + (core > 1))
    for i in range(4):                                                   # ribs like fingers closing on it
        Y = 21 + i * 6.4; o = 4.5 - abs(i - 1.2) * 1.6
        for s in (-1, 1): Q = spline([T(54 + s * 20 - s * i * 1.6, Y - 3), T(54 + s * 17 - s * i, Y + 3), T(54 + s * (4.5 + o), Y + 4.6)], 14); im, d = layer(); [ell(d, X, Z, 2.3 - j * .11, 2.3 - j * .11, b[1]) or ell(d, X - .5, Z - .8, 1.2 - j * .05, .9, b[2]) for j, (X, Z) in enumerate(Q)]; cv.alpha_composite(outline(im))
    q = T(53, 50); poly(cv, (T(37, 47), T(69, 47), T(70, 53), T(36, 53)), G[1], G[2], G[0]); im, d = layer(); ell(d, *q, 5.6, 5.2, b[2]); d.rectangle(p((q[0] - 3, q[1] + 3), (q[0] + 3, q[1] + 6)), fill=b[1]); [ell(d, q[0] + s * 2.4, q[1], 1.5, 1.6, m[1] if core > 1 else K) for s in (-1, 1)]; cv.alpha_composite(outline(im))
    # --- the collar of thorns behind the head
    for X, L, h in ((36, 24, -48), (42, 29, -28), (66, 27, 28), (72, 22, 48)): q = T(X, 15); u = rad(h + lean * .4); n = (cos(u) * 4.4, sin(u) * 4.4); tip = (q[0] + sin(u) * L, q[1] - cos(u) * L); poly(cv, ((q[0] - n[0], q[1] - n[1]), tip, (q[0] + n[0], q[1] + n[1])), a[2], a[4], a[1], 2)
    cap(cv, T(54, 15), (hd[0] + 1, hd[1] + 14), 5.4, 5, SK[1:4])
    if P['head']: head(cv, hd[0], hd[1], P, c)
    if P['front']: far_arm()
    arm(ns, nh, False)
    if P['weapon']: scythe(cv, nh[0], nh[1], P['wa'], P['glow'], t, c, not P['two'] and not P['glow'] and -29 < P['wa'] < 10)
    im, d = layer(); ell(d, *nh, 5.6, 5.4, SK[2]); ell(d, nh[0] - 1.5, nh[1] - 1.6, 3.4, 3, SK[3]); [d.line(p((nh[0] - 3 + i * 2.4, nh[1] + 1), (nh[0] - 2.4 + i * 2.4, nh[1] + 4)), fill=SK[0]) for i in range(3)]; cv.alpha_composite(outline(im)); shoulder(ns, False)
    if P['two']: im, d = layer(); ell(d, *fh, 5, 5, SK[2]); ell(d, fh[0] - 1.4, fh[1] - 1.4, 3, 2.7, SK[3]); cv.alpha_composite(outline(im))
    A = cv.getchannel('A'); edge = ImageChops.subtract(A, ImageChops.lighter(shift(A, 1, 0), shift(A, 0, 1))); mk = Image.new('L', S); ImageDraw.Draw(mk).rectangle((0, 0, O + 46 + x0, O + 88), fill=255); tint(cv, ImageChops.multiply(edge, mk), m[0]); ImageDraw.Draw(cv).rectangle((0, O + GY + 7, S[0], S[1]), fill=(0, 0, 0, 0))
    if P['aura']:
        im, d = layer()
        for i in range(P['aura'] * 16): X = -8 + (i * 17 + t * 5) % 124; Y = GY - 2 - (i * 23 + t * 9) % 124; d.line(p((X, Y), (X, Y - 2 - i % 3)), fill=m[i % 3]); ell(d, X, Y, 1, 1, m[1])
        im.alpha_composite(cv); cv = im
    return dissolve(cv, P['dis'], c, P['ash']) if P['dis'] else cv

def remains(t):
    c = PAL['madre']; a, m = c['a'], c['m']; cv = Image.new('RGBA', S); im, d = layer(); ell(d, 52, GY - 1, 50, 7, a[0]); ell(d, 52, GY - 1, 47, 5.6, a[1]); ell(d, 47, GY - 2, 36, 3.2, a[2]); cv.alpha_composite(im)
    poly(cv, ((12, GY), (22, 88), (36, 80), (54, 77), (70, 82), (84, 88), (94, GY)), a[1], a[2], a[0], 3); face(cv, 72, 88, .8, c, 1, 0); scythe(cv, 84, 66, 14, 0, t, c); head(cv, 40, 72, {**g.BASE, 't': t, 'eyes': 0, 'mouth': 0}, c)
    im, d = layer(); r = 5 + (t % 2) * 1.2; ell(d, 60 - 2, 84, r * .75, r * .7, a[3]); ell(d, 60 + 2, 84, r * .7, r * .65, a[3]); d.polygon(p((60 - r, 85), (60 + r, 85), (60, 85 + r * 1.2)), fill=a[3]); ell(d, 58, 82, 1.6, 1.4, m[2]); cv.alpha_composite(outline(im)); return cv

def fx(seq, GR, CEN, X0, base):
    """what her blood does in the fight"""
    c = PAL['madre']; a, m, b = c['a'], c['m'], c['b']; bl = (a[1], a[3], m[2], m[3])
    def splash(im, b_, k, R=10):
        for i in range(9): h = -pi * (i + .5) / 9; r = R + k * 8; d = ImageDraw.Draw(im); ell(d, X0 + cos(h) * r, b_ + sin(h) * r * .9 + k * k * 1.8, max(.8, 3.6 - k * .6), max(.8, 3.6 - k * .6), a[3 if i % 2 else 2])
    def spike(im, d, t):
        q = base(80); u = (.25, .75, 1.1, 1, 1, .95, .8, .5)[t]; ell(d, X0, q, 18, 5, a[0]); ell(d, X0, q, 15, 3.6, a[2])
        for x, L, w, h in ((-10, 36, 4.6, -24), (10, 40, 4.6, 20), (-16, 20, 3.2, -46), (16, 22, 3.2, 42), (0, 62, 6.4, -3)): crystal(im, X0 + x, q + 1, L * u, w, h, bl)
        if t < 5: splash(im, q, t)
        return dissolve(im, (t - 5) * .28, c) if t > 5 else im
    seq('spike', 8, 80, GR(80), spike)
    def fall(im, d, t):
        q = base(112)
        if t < 4:
            y = q - (92, 66, 38, 12)[t]; d.polygon(p((X0, y - 26), (X0 - 8, y - 4), (X0 + 8, y - 4)), fill=a[2]); ell(d, X0, y, 9, 9, a[2]); ell(d, X0 - 1, y - 1, 7, 7, a[3]); im = outline(im); d = ImageDraw.Draw(im); ell(d, X0 - 3, y - 3, 2.6, 2.6, m[3]); return im
        k = t - 4; ell(d, X0, q, 14 + k * 6, 4 + k * 1.3, a[1]); ell(d, X0, q, 11 + k * 6, 2.8 + k, a[3])
        for i in range(7): h = (i - 3) * 6.5; crystal(im, X0 + h, q, (20, 16, 9, 4)[k] - abs(i - 3) * 2, 2.6, h * 1.6, bl)
        splash(im, q, k + .5, 12); return im
    seq('fall', 8, 112, GR(112), fall)
    def bolt(im, d, t):
        for i in range(9): r = 8 * (1 - i / 9); ell(d, X0 + 5 - i * 3.6, 52 + sin(t * 1.5 + i * .9) * i * .5, r, r * .9, a[2])
        im = outline(im, a[0]); d = ImageDraw.Draw(im); ell(d, X0 + 5, 52, 5.6, 5.2, a[3]); ell(d, X0 + 6, 51, 3, 2.8, m[2]); d.point(p((X0 + 6, 50), (X0 + 7, 50)), fill=m[3]); [ell(d, X0 - 18 - (t * 5 + i * 9) % 16, 52 + (i - 1) * 5, 1.3, 1.3, m[1]) for i in range(3)]; return im
    seq('bolt', 6, 56, CEN, bolt)
    def cres(im, d, t):
        for R, col in ((40, a[1]), (37, a[2]), (34, m[1]), (31, m[2])):
            for i in range(61): h = (i - 30) / 30 * 1.12; w = 6.5 * cos(h * 1.38) * (1 if R > 35 else .7) + .4; ell(d, X0 - 26 + cos(h) * R, 52 + sin(h) * R, w, w * .8, col)
        im = outline(im, a[0]); d = ImageDraw.Draw(im); [ell(d, X0 - 4 - (i * 11 + t * 7) % 30, 30 + (i * 17) % 46, 1.4, 1.2, m[1]) for i in range(6)]; return im
    seq('crescent', 4, 96, CEN, cres)
    def egg(im, d, t):
        q = base(80); s = (0, 1.4, 2.4, 1.2)[t]; ell(d, X0, q, 21, 5.4, a[0]); ell(d, X0, q, 18, 4, a[2])
        for x, y, h in ((-17, 6, -50), (17, 7, 52), (-12, 2, -20), (12, 2, 22)): poly(im, ((X0 + x * .5, q - 2), (X0 + x * 1.15, q - 18 - y), (X0 + x * .9, q)), a[1], a[3], a[0])
        e, d = layer(); ell(d, X0, q - 22, 14 + s * .5, 21 + s, a[2]); ell(d, X0 - 2, q - 25, 11 + s * .4, 16 + s, a[3]); ell(d, X0 - 4, q - 31, 5, 7, a[4]); im.alpha_composite(outline(e)); d = ImageDraw.Draw(im); ell(d, X0 + 2, q - 19, 6, 8 + s, a[0]); ell(d, X0 + 1, q - 21, 1.4, 1.2, m[2]); ell(d, X0 + 5, q - 21, 1.4, 1.2, m[2])
        lines(im, [((X0 - 12, q - 14), (X0 - 6, q - 20), (X0 - 9, q - 32)), ((X0 + 12, q - 28), (X0 + 7, q - 34)), ((X0 - 3, q - 42), (X0 + 1, q - 36))], m[1]); return im
    seq('egg', 4, 80, GR(80), egg)
    def pool(im, d, t):
        r = (14, 26, 35, 38, 39, 38, 39, 38)[t]
        for R, k, col in ((r + 3, .5, a[0]), (r, .48, a[1]), (r * .8, .42, a[2])):
            for i in range(24): h = i * pi / 12; q = 1 + .09 * sin(i * 2.6 + t * .8); d.polygon(p((X0, 52), (X0 + cos(h) * R * q, 52 + sin(h) * R * q * k), (X0 + cos(h + pi / 12) * R * (1 + .09 * sin((i + 1) * 2.6 + t * .8)), 52 + sin(h + pi / 12) * R * k * (1 + .09 * sin((i + 1) * 2.6 + t * .8)))), fill=col)
        for i in range(5): h = i * 1.3 + t * .3; ell(d, X0 + cos(h) * r * .5, 52 + sin(h) * r * .22, 2 + (t + i) % 3, 1 + (t + i) % 3 * .5, a[3]); d.point(p((X0 + cos(h) * r * .5 - 1, 51 + sin(h) * r * .22)), fill=m[2])
    seq('pool', 8, 96, CEN, pool)
    def geyser(im, d, t):
        q = base(128); h = (18, 58, 98, 112, 106, 84, 50, 20)[t]; w = (8, 13, 17, 17, 15, 12, 9, 6)[t]; ell(d, X0, q, 26, 7, a[0]); ell(d, X0, q, 23, 5.4, a[2])
        for col, k, z in ((a[1], 1, 1), (a[2], .78, .95), (a[3], .5, .86), (m[2], .16, .6)):
            for i in range(int(h * z / 3)): y = q - i * 3; u = i * 3 / (h * z); r = w * k * (1.05 - u * .35 + (.35 if u > .85 else 0)) + 1.4 * sin(i * 1.2 + t * 2) * k; ell(d, X0 + 2.6 * sin(i * .6 + t * 1.6) * u, y, max(.7, r), 3.6 * k + 1, col)
        for i in range(10): u = i * 2.4 + t; ell(d, X0 + sin(u) * (w + 6 + i), q - h * (.5 + .5 * ((i * 7) % 10) / 10) + t * 2, 2.2 - i * .1, 2.6 - i * .1, a[3])
        return outline(im, a[0])
    seq('geyser', 8, 128, GR(128), geyser)
    def slash(im, d, t):
        n = (26, 60, 60, 60, 44)[t]
        for z in (-12, 0, 12):
            for i in range(n):
                h = -1.25 + i / 60 * 2.5; R = 42 + z; w = (3.6 * sin((i + 1) / 61 * pi) + .4) * (1, 1, .9, .6, .35)[t]; ell(d, X0 - 24 + cos(h) * R, 52 + sin(h) * R * 1.02, w, w, a[2]); ell(d, X0 - 24 + cos(h) * R, 52 + sin(h) * R * 1.02, w * .5, w * .5, m[2] if t < 3 else a[3])
        return outline(im, a[0])
    seq('slash', 5, 112, CEN, slash)
    def nova(im, d, t):
        R = 18 + t * 11
        for i in range(28): h = i * pi / 14 + t * .05; r = max(1.6, 8 - t * .8); ell(d, X0 + cos(h) * R, 52 + sin(h) * R * .62, r, r * .8, a[1 + i % 2]); ell(d, X0 + cos(h) * (R + 1), 51 + sin(h) * R * .62, r * .55, r * .4, a[3]); 
        for i in range(14): h = i * pi / 7 + .2; ell(d, X0 + cos(h) * (R + 8), 50 + sin(h) * (R + 8) * .62, 1.6, 1.4, m[1])
        return dissolve(im, (t - 4) * .24, c) if t > 4 else im
    seq('nova', 7, 208, CEN, nova)
    def link(im, d, t): 
        for i in range(9): x = X0 - 8 + i * 2; ell(d, x, 52 + sin(i * .8 + t * 1.57) * 1.6, 3, 2.6, a[2])
        im = outline(im, a[0]); d = ImageDraw.Draw(im); ell(d, X0 - 6 + t * 4, 51, 2.4, 1.6, m[2]); return im
    seq('vein', 4, 24, CEN, link)
