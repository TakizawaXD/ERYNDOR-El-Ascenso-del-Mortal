"""The lords of the Void (2026-12-25), drawn with the engine of the bestiary.
  python vacio.py [--hoja out.png] [ids]"""
import sys
from bestias import *
import bestias as b
from bestias_motor import Pose
NOC = R('07060E 14101F 261E3C 3E3260 6450A0'); ESP = R('2A2840 5C5880 9C98C0 D0CCE8 F6F4FF'); ABI = R('060A18 0E1A38 1C3260 345898 6C9CE0'); BARK = R('08080C 15161E 262834 3C4050 5C6478'); SANG = R('16040A 3A0A16 6E1424 B02A3A F06060'); LUZ = R('4A2C80 8C5CE0 C49CFF F0E0FF FFFFFF'); CEN = R('121016 28242E 443E4C 6A6272 9A92A0')
ids = ['VacioArbol', 'VacioEco', 'VacioSepulturero', 'VacioCarcelero', 'VacioLeviatan', 'VacioNadie']
def stars(c, P, t, col=ESP):
    for i, (x, y) in enumerate(P):
        if c.has((x, y)): c.dots([(x, y)], col[2 + (i + t) % 3], True)
def halo(c, q, r, n, t, col=LUZ, w=1.6, L=6, a0=0):
    for i in range(n): a = a0 + i * 2 * pi / n + t * .06; c.spike(at(q, a, r), a, L, w, col)

# ---- the tree that remembers: a trunk with a face, roots that walk, arms of branch, an eye in every knot
def arbol(c, p):
    f = p.fall; m = (p.dx, -30 * (1 - .55 * f) + p.dy * .5); foot = lambda k: (p.dx * .3 + k * 21 + 2.4 * p.step * sin(p.gait * 2 * pi + k * 3), -1)
    def branch(q, a, L, w, n, seed, bend):
        r = np.random.default_rng(seed)
        for i in range(n):
            z = at(q, a, L / n); z = (z[0], min(z[1], -2)); c.limb(q, z, w * (1 - i / n * .8), w * (1 - (i + 1) / n * .8), BARK, 'rot')
            if i: s = 1 if i % 2 else -1; c.spike(z, a + s * (.7 + .3 * r.random()), 7 + 6 * r.random(), 1.4, BARK, s * .5)
            q = z; a += bend / n + .04 * sin(p.t + i)
        return q
    c.dark = .35
    for k in (-.55, .15, .7): c.limb(add(m, k * 7, 14), foot(k * .9), 4, 1.6, BARK, 'rot')
    branch(add(m, 5, -14), lerp(-.7, -1.9, max(0, -p.arm2)) + .9 * max(0, p.arm2), 40, 4, 6, 4, .5); c.dark = 0
    for i, a in enumerate((-2.5, -2.0, -1.5, -1.05)): branch(add(m, -3 + i * 2, -24), a + .5 * f, 25, 3, 4, 10 + i, .3 - i * .2)
    c.limb(add(m, 0, 18), add(m, -1, -10), 10, 11.5, BARK, 'rot', 1); c.limb(add(m, -1, -10), add(m, 0, -25), 11.5, 7, BARK, 'rot')
    for k in (-1, -.35, .4, 1): c.limb(add(m, k * 6, 14), foot(k), 4.6, 1.4, BARK, 'rot', .6); c.spike(foot(k), (0 if k > 0 else pi), 6, 1.5, BARK, -.3)
    o = 2 + 5 * p.jaw; h = add(m, 2, -4); c.ball(add(h, 1, 5), 5.6, o, (K, (40, 6, 20), (90, 14, 40), SANG[3], SANG[4]), line=False); [c.spike(add(h, -3.4 + i * 2.2, 5 - o * .8), pi / 2, 2.6, .9, ESP) for i in range(5)]
    for x, y, r in ((-3, -4, 2.6), (6, -4, 2.2), (1, -11, 1.6), (-7, 6, 1.2), (8, 9, 1.4), (-4, -18, 1.2), (4, -20, .9)): c.eye(add(m, x + 1, y), LUZ if r > 2 else VIO, r)
    c.crack(add(m, -6, 12), add(m, -2, -16), VIO, 5, 1.8, p.t); c.crack(add(m, 5, 14), add(m, 6, 2), VIO, 6, 1.6, p.t)
    q = p.strike; a = lerp(-.1, -2.2, min(1, -q)) if q < 0 else lerp(-.1, .75, min(1, q)); z = branch(add(m, 8, -12), a + 1.1 * f, 36, 4.8, 6, 7, .5 + .5 * max(0, q)); [c.spike(z, a + .8 + (i - 1) * .5, 11, 1.8, BARK, .5) for i in range(3)]
    [flame(c, add(m, -14 + i * 9, -46 - (i % 2) * 5), 5, p, LUZ, i) for i in range(4)] if p.cast else None
beast('VacioArbol', 176, .9, arbol, 24)

# ---- she who repeats: a tall veiled woman; the mirror behind her keeps her last gesture
def eco_back(c, p, J):
    m = add(J['ch'], -7, -6); c.ball(m, 17, 23, ESP); c.ball(m, 14.6, 20.6, ABI, 'wet', line=False); g = add(m, 1 - 4 * p.strike, 3)
    c.dark = 0; c.limb(add(g, 0, 14), add(g, 0, -4), 5.4, 3, ABI[1:] + ((150, 180, 240),)); c.ball(add(g, 0, -9), 3.2, 4, ABI[1:] + ((150, 180, 240),)); c.limb(add(g, 1, -3), at(add(g, 1, -3), .3 + 1.6 * p.strike, 11), 1.4, 1, ABI[1:] + ((150, 180, 240),))
    halo(c, m, 23, 9, p.t, ESP, 1.7, 5); c.crack(add(m, -9, -14), add(m, 10, 13), LUZ, 3, 2, p.t); c.dark = .32
def eco_skirt(c, p, J):
    h = J['hip']; f = p.fall; w = 12 + 2 * sin(p.t * .8) + 5 * f; c.poly([add(h, -5, -4), add(h, 5, -4), (h[0] + w, -2), (h[0] + w * .5, -4.5), (h[0] + 2, -1), (h[0] - w * .5, -4), (h[0] - w, -1)], NOC, 2); [c.line(add(h, k * 3, 0), (h[0] + k * w * .72, -4), NOC[3], on=True) for k in (-1, -.4, .3, .9)]
    c.limb(add(J['ch'], -3, 1), add(J['ch'], 4, 5), 2, 1.4, ESP); c.dots([add(J['ch'], 2, 5)], LUZ[3], True)
def eco_head(c, p, h, a, J):
    c.limb(add(h, -3, -2), add(h, -11, 15 + 2 * sin(p.t)), 4.2, 1, NOC); c.ball(h, 4.4, 5.6, ESP, 'wet'); c.poly([add(h, -5, -6), add(h, 1, -8), add(h, 1.4, 1), add(h, -1, 7), add(h, -6, 6)], NOC); c.line(add(h, 1.6, -5), add(h, 1.6 + p.jaw, 5), K); c.line(add(h, 2.4, 2.4), add(h, 4, 1.6), SANG[3]); c.dots([add(h, 3, -1)], SANG[4], True); [c.spike(add(h, -3 + i * 2, -6), -pi / 2 - .3 + i * .22, 7 - abs(i - 1) * 1.5, 1.2, ESP) for i in range(4)]
H('VacioEco', 144, .3, hgt=19, tor=17, sh=5.4, chest=4, waist=3, hunch=4, arm=(29, 1.7), leg=1.8, col=NOC, armcol=ESP, legcol=NOC, neck=6, hx=1, head=1.8, claws=4, claw=5, clawcol=ESP, back=eco_back, chestover=eco_skirt, headf=eco_head)
B['VacioEco']['foot'] = 24

# ---- the gravedigger of worlds: he carries a dead one on his back and a spade as big as a door
def sep_back(c, p, J):
    m = add(J['ch'], -15, -12 + 5 * p.fall); c.dark = 0; c.ball(m, 19, 18, CEN, 'rot'); [c.ball(add(m, x, y), r, r * .8, CEN[:1] + CEN[:4]) for x, y, r in ((-7, -6, 4), (4, -10, 2.6), (-11, 5, 2.4), (3, 5, 3.4))]; c.crack(add(m, -13, -9), add(m, 6, 13), LUZ, 8, 2.4, p.t); c.crack(add(m, 4, -16), add(m, -3, 0), LUZ, 9, 2, p.t)
    [c.rock(add(m, cos(i * 1.3 + p.t * .1) * 24, sin(i * 1.3 + p.t * .1) * 20 - 3), 2.6, 2.2, i, CEN) for i in range(5) if sin(i * 1.3 + p.t * .1) < .5]; c.limb(add(m, 12, -14), add(J['ch'], 6, 3), 1.1, 1.1, IRON); c.limb(add(m, 6, 15), add(J['hip'], 5, -4), 1.1, 1.1, IRON); c.dark = .32
def sep_head(c, p, h, a, J): c.poly([add(h, -8, -4), add(h, -2, -10), add(h, 7, -7), add(h, 9, 0), add(h, 5, 2), add(h, -5, 8)], NOC); c.ball(add(h, 3, 1), 4, 4.4, (K, K, K, NOC[1], NOC[2]), line=False); c.eye(add(h, 5, 0), AMB, 1); c.eye(add(h, 1.6, .4), AMB, .5); [c.spike(add(h, 1 + i * 1.8, 5), pi / 2 + .1 * sin(p.t + i), 9 - i * 1.4, 1.2, ESP) for i in range(4)]
def spade(c, p, h, a, J, w):
    if w != 'n0': return None
    u = a - .5; q = haft(c, h, u, 13, 17, LEATH, 1.5); v = lambda s, k: (q[0] + cos(u) * s - sin(u) * k, q[1] + sin(u) * s + cos(u) * k); c.poly([v(0, -6), v(11, -7), v(18, 0), v(11, 7), v(0, 6)], STEEL, tex='rot'); c.line(v(2, 0), v(15, 0), STEEL[1]); c.crack(v(4, -4), v(14, 3), VIO, 2, 1, p.t); return None
H('VacioSepulturero', 208, 1, guard=.9, hgt=17, tor=24, sh=13, chest=11, waist=9, gut=1, hunch=30, arm=(34, 5), leg=5.4, col=CEN, tex='rot', legcol=NOC, neck=4, hx=6, head=4, hand=spade, back=sep_back, headf=sep_head, chestover=lambda c, p, J: (c.poly([add(J['hip'], -11, -7), add(J['hip'], 11, -6), add(J['hip'], 13, 12), add(J['hip'], 4, 9), add(J['hip'], -3, 14), add(J['hip'], -12, 11)], NOC, tex='rot'), [bonehead(c, Pose(jaw=.1), add(J['hip'], -6 + i * 7, -2 + i % 2 * 2), 0, 2.6, AMB) for i in range(3)]))
B['VacioSepulturero']['foot'] = 34

# ---- the jailer of oblivion: an iron giant with a cage for a head, somebody still inside
def cage(c, p, h, a, J):
    c.ball(add(h, 0, -1), 6, 7.6, (K, NOC[0], NOC[1], NOC[1], NOC[2]), line=False); c.ball(add(h, 1, 1), 2.6, 3, ESP, line=False); c.dots([add(h, 0, .4), add(h, 2.4, .4)], SANG[4], True); c.dots([add(h, 1.2, 2 + p.jaw)], K)
    for k in (-1, -.5, .05, .6, 1): c.limb(add(h, k * 6.6, 6), add(h, k * 6.6 * .8, -7), .8, .8, IRON); 
    c.limb(add(h, -7.4, 7), add(h, 7.4, 7), 1.4, 1.4, IRON, 'metal'); c.limb(add(h, -6, -7.4), add(h, 6, -7.4), 1.4, 1.4, IRON, 'metal'); c.limb(add(h, 0, -8), add(h, 0, -13), 1, .8, IRON); [c.spike(add(h, k * 5, -8), -pi / 2 + k * .4, 8, 1.6, IRON) for k in (-1, 1)]
def llave(c, p, h, a, J, w):
    if w == 'n0':
        u = a - .7; q = haft(c, h, u, 16, 22, IRON, 1.5); v = lambda s, k: (q[0] + cos(u) * s - sin(u) * k, q[1] + sin(u) * s + cos(u) * k); [c.poly([v(-8 + i * 6, 0), v(-8 + i * 6, 9 - i), v(-4 + i * 6, 9 - i), v(-4 + i * 6, 0)], STEEL) for i in range(2)]; c.spike(v(0, 0), u, 11, 2.4, STEEL); z = at(h, u + pi, 17); c.ball(z, 5, 5, STEEL, 'metal'); c.ball(z, 2.4, 2.4, (K,) * 5, line=False)
    else:
        q = h
        for i in range(8): z = add(q, 1.6 + 1.4 * sin(p.t * .7 + i) + 2.6 * p.arm2, 3.4); z = (z[0], min(z[1], -1.5)); c.ball(mix(q, z, .5), 1.7, 1.2 if i % 2 else 2, IRON, 'metal'); q = z
    return None
H('VacioCarcelero', 176, .85, guard=1.3, hgt=18, tor=22, sh=12, chest=9.6, waist=6.6, hunch=8, arm=(28, 4), leg=4.4, col=IRON, tex='metal', legcol=NOC, footcol=IRON, neck=7, hx=1.5, head=3, hand=llave, back=cape(SANG, 34), headf=cage, chestover=lambda c, p, J: ([c.spike(add(J['ch'], -13 + i * 4, -6), -pi / 2 - .5 + .16 * i, 8, 2, IRON) for i in range(4)], [c.limb(mix(add(J['ch'], -9, -6), add(J['hip'], 7, 0), k), mix(add(J['ch'], -9, -6), add(J['hip'], 7, 0), k + .08), 1.6, 1.6, STEEL, 'metal') for k in np.linspace(0, .92, 7)], c.crack(add(J['ch'], 4, -4), add(J['hip'], 0, 0), RED, 9, 1.6, p.t), [c.poly([add(J['hip'], -7 + i * 5, -2), add(J['hip'], -3 + i * 5, -2), add(J['hip'], -4 + i * 5, 11 - i % 2 * 2)], SANG) for i in range(3)]))
B['VacioCarcelero']['foot'] = 26

# ---- the leviathan without a shore: a neck out of the black water, ribs of light, a lamp to call you
def lev_path(p):
    f = p.fall; q = p.strike; P = []
    for i in range(20):
        k = i / 19; x = -40 + 56 * k + p.dx * k * 1.6; y = -5 - 3 * abs(sin(k * 9 + p.gait * 2 * pi * (1 if p.step else 0) + p.t * .3)) * (1 - k)
        if k > .42: u = (k - .42) / .58; y -= (u * (2 - u)) * 40 * (1 - f) - (22 * u * u * max(0, q)); x += -14 * sin(u * pi) - 8 * u * max(0, -q) + 13 * u * max(0, q)
        P.append((x, y))
    return P
def lev_head(c, p, h, a, J):
    a = .12 + p.head + .3 * p.fall + .3 * max(0, p.strike); g = at(h, a, 2); [c.spike(at(h, a + pi, 2 + i * 3), a - pi / 2 - .7, 14 - i * 3, 2, ABI) for i in range(3)]
    head_beast(c, g, a, p, 7.6, 15, ABI, ESP, [(3, 3, 1.6), (6.4, 2.6, .8)], WHT, dict(teeth=8, tooth=5, gape=1.0, tex='wet')); q = at(h, a - 1.3, 8); z = add(q, 10, -8 + 1.5 * sin(p.t)); w = add(z, 8, 7 + 2 * sin(p.t + 1)); c.limb(q, z, 1.1, .8, ABI); c.limb(z, w, .8, .6, ABI); c.ball(w, 3, 3, LUZ, 'wet'); halo(c, w, 3, 6, p.t, LUZ, .8, 3)
S('VacioLeviatan', 208, .9, path=lev_path, rad=lambda k: 3 + 7.4 * sin(min(1, k * 1.05) * pi * .66), col=ABI, tex='scale', headf=lev_head, ring=lambda c, p, a, b_, r, i, k: ((c.line(add(b_, 0, -r + 1.6), add(b_, 1.4, r - 1.4), ESP[2 + (i + p.t) % 3], True, True) if i % 2 else c.spike(add(a, 0, -r + .8), -pi / 2 - .6, 6 + 6 * k, 2, ABI))))
B['VacioLeviatan']['foot'] = 22

# ---- nobody: a cloak with the night inside, a white mask without a face, four hands, a crown of what is left
def nad_cloak(c, p, J):
    h, ch = J['hip'], J['ch']; c.dark = 0; s = [2 * sin(p.t * .7 + i) for i in range(5)]; f = p.fall; w = 25 + 5 * f
    c.poly([add(ch, -13, -5), add(ch, 0, -10), add(ch, 13, -5), (h[0] + w * .8, -9 + s[0]), (h[0] + w + s[1], -1), (h[0] + w * .5, -5 + s[2]), (h[0] + 3, 0), (h[0] - w * .45, -5 + s[3]), (h[0] - w + s[4], -1), (h[0] - w * .8, -10)], NOC); r = np.random.default_rng(3)
    P = [(h[0] + r.uniform(-19, 19), r.uniform(-40, -4)) for _ in range(46)]; stars(c, P, p.t); c.crack(add(ch, -8, 2), (h[0] - 12, -8), VIO, 21, 2, p.t); c.crack(add(ch, 8, 2), (h[0] + 14, -7), VIO, 22, 2, p.t); c.dark = .25
def nad_over(c, p, J):
    ch, h = J['ch'], J['hip']; c.poly([add(ch, -14, -6), add(ch, 0, -9), add(ch, 14, -6), add(h, 9, 6), add(h, 1, 13), add(h, -9, 6)], NOC); m = add(mix(ch, h, .45), 1, 0); r = 5 + p.breath * .6 + 2.6 * p.cast; c.ball(m, r + 1.6, r + 1.6, ESP, line=False); c.ball(m, r, r, (K,) * 5, line=False); c.dots([m, add(m, 1, 0), add(m, 0, 1)], SANG[4], True); halo(c, m, r + 2, 8, p.t * 2, LUZ, 1, 3 + 3 * p.cast)
    [c.spike(add(ch, sx * (9 + i * 3), -5 - i), -pi / 2 + sx * (.5 + i * .3), 12 - i * 2, 2.4, NOC, -sx * .5) for sx in (-1, 1) for i in range(3)]
def nad_head(c, p, h, a, J):
    c.poly([add(h, -8, 7), add(h, -7, -6), add(h, 0, -11), add(h, 7, -6), add(h, 8, 7)], NOC); c.ball(add(h, 1, 0), 4.8, 6.4, ESP, 'wet'); c.crack(add(h, 0, -6), add(h, 2, 6), (K, K, SANG[2], SANG[3]), 4, .9, p.t)
    if p.rage or p.jaw > .4: c.ball(add(h, 2, 2.4), 2.4, 1 + 2.6 * p.jaw, (K,) * 5, line=False)
    q = add(h, 0, -9)
    for i in range(7): a_ = -pi / 2 + (i - 3) * .42; c.spike(at(q, a_, 7 + 1.2 * sin(p.t * .8 + i)), a_, 11 - abs(i - 3) * 1.8, 1.9, LUZ if i % 2 else ESP)
def nad_hand(c, p, h, a, J, w):
    c.ball(h, 3, 2.6, ESP); [c.spike(at(h, a, 2), a - .6 + j * .4, 8, 1.1, ESP, .5) for j in range(4)]
    if w == 'n0': u = a - .9; c.limb(at(h, u + pi, 9), at(h, u, 13), 1.2, 1.2, NOC); v = at(h, u, 12); [c.spike(at(v, u, i * 5), u + (.5 if i % 2 else -.5), 9, 1.5, LUZ) for i in range(3)]; c.spike(v, u, 27, 3, ESP)
    if p.cast and w == 'f0': c.ball(at(h, a, 7), 3.6 * p.cast + .6, 3.6 * p.cast + .6, (K, K, NOC[1], NOC[1], VIO[2]), line=False); halo(c, at(h, a, 7), 4 * p.cast + 1, 7, p.t * 3, LUZ, .9, 3)
    return True
H('VacioNadie', 208, .8, guard=.8, hgt=21, tor=26, sh=12, chest=8, waist=6, hunch=4, arm=(35, 3), arms=4, armk=(1, .92), leg=2, col=NOC, armcol=NOC, legcol=NOC, neck=9, hx=1, head=3, back=nad_cloak, chestover=nad_over, headf=nad_head, hand=nad_hand)
B['VacioNadie']['foot'] = 34
if __name__ == '__main__':
    import bestias_juego
    b.frame.__globals__.setdefault('B', B); a = sys.argv[1:]; bestias_juego.main(a[:2] + (a[2:] or ids) if a and a[0] == '--hoja' else a or ids)
