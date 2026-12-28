"""La segunda mano de los 27 jefes (2026-12-26): nueve tonos con trama, sombra de cada pieza sobre la de debajo, texturas con direccion, luz de contorno del color de su poder,
pies en penumbra y ojos y brasas que iluminan lo que tienen cerca. Se usa como lienzo en lugar del de antes."""
import os, re
import numpy as np
from PIL import Image
from bestias_motor import K
BAY = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16. - .47
_db = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Game', 'Scripts', 'Actors', 'JefeDB.cs'), encoding='utf8').read()
ACC = {i: tuple(int(float(x.strip('f ')) * 255) for x in c.split(',')) for i, c in re.findall(r'id = "(Jefe\w+)".*?c = C\(([^)]*)\)', _db)}
_R = {}
def ramp9(c):
    if c in _R: return _R[c]
    a = np.array(c, float)[:5]; o = np.array([a[int(i / 2)] if i % 2 == 0 else (a[i // 2] + a[i // 2 + 1]) / 2 for i in range(2 * len(a) - 1)]); n = len(o)
    if len(a) == 5 and np.abs(a[4] - a[0]).sum() > 60:
        k = np.linspace(0, 1, n)[:, None]; g = o.mean(1, keepdims=True); o = g + (o - g) * (1.1 - .12 * k); o = o * (.8 + .24 * k) + (1 - k) ** 2 * np.array((7, 1, 13)) + k ** 3 * np.array((10, 6, -4))      # sombras violetas y hondas, luces calidas
    _R[c] = np.clip(o, 0, 255); return _R[c]
def shift(m, dy, dx):
    o = np.zeros_like(m); H, W = m.shape; o[max(0, dy):H + min(0, dy), max(0, dx):W + min(0, dx)] = m[max(0, -dy):H - max(0, dy), max(0, -dx):W - max(0, dx)]; return o
def piel(Base):
    class Piel(Base):
        id = None; z = None; pl = False
        def __init__(s, cell, foot): super().__init__(cell, foot); s.mat = np.zeros((cell, cell), np.int32)
        def _en(s, x0, y0, x1, y1, fn):
            full = s.mat; ox, oy = s.n / 2 - .5, s.n - s.foot - .5; a, b_, e, d = (int(max(0, y0 + oy - 2)), int(min(s.n, y1 + oy + 3)), int(max(0, x0 + ox - 2)), int(min(s.n, x1 + ox + 3)))
            if a >= b_ or e >= d: return
            s.mat = full[a:b_, e:d]; Base._en(s, x0, y0, x1, y1, fn); s.mat = full
        def _z(s, q): (cx, cy), k = s.z; return (cx + (q[0] - cx) * k, cy + (q[1] - cy) * k)
        def _lupa(s, f, pts, r=()):
            if not s.z: return f(pts, r)
            old = s.z; P = [s._z(q) for q in pts]; R = [x * old[1] for x in r]; s.z = None
            try: return f(P, R)
            finally: s.z = old
        def limb(s, a, b, ra, rb, c, tex='', bulge=0, line=True): s._lupa(lambda P, R: Base.limb(s, P[0], P[1], R[0], R[1], c, tex, R[2], line), (a, b), (ra, rb, bulge))
        def ball(s, p, a, b_, c, tex='', rot=0, line=True): s._lupa(lambda P, R: Base.ball(s, P[0], R[0], R[1], c, tex, rot, line), (p,), (a, b_))
        def tube(s, P, R_, c, tex='', bulge=0): s._lupa(lambda Q, R: Base.tube(s, Q, R[:-1], c, tex, R[-1]), P, list(R_) + [bulge])
        def poly(s, P, *a, **k): s.pl = True; s._lupa(lambda Q, R: Base.poly(s, Q, *a, **k), P); s.pl = False
        def line(s, a, b, *x, **k): s._lupa(lambda Q, R: Base.line(s, Q[0], Q[1], *x, **k), (a, b))
        def dots(s, P, *a, **k): s._lupa(lambda Q, R: Base.dots(s, Q, *a, **k), P)
        def crack(s, a, b, *x, **k): s._lupa(lambda Q, R: Base.crack(s, Q[0], Q[1], *x, **k), (a, b))
        def spike(s, p, ang, L, w, c, bend=0):
            if not s.z: return Base.spike(s, p, ang, L, w, c, bend)
            (cx, cy), k = s.z; e = s._lupa(lambda Q, R: Base.spike(s, Q[0], ang, R[0], R[1], c, bend), (p,), (L, w)); return (cx + (e[0] - cx) / k, cy + (e[1] - cy) / k)
        def _put(s, inside, edge, idx, c, line=True):
            c = tuple(map(tuple, c)); solo = len(set(c)) == 1; X, Y = s.X.astype(int), s.Y.astype(int)
            if (line or solo) and inside.sum() > 36 and min(np.ptp(np.where(inside)[0]), np.ptp(np.where(inside)[1])) > 4:      # la pieza de encima hace sombra
                h = (shift(inside, 1, 1) | shift(inside, 2, 1) | shift(inside, 3, 2)) & s.a & ~inside & ~s.glow; s.rgb[h] = (s.rgb[h] * .6 + np.array((6, 2, 12))).astype(np.uint8)
            idx = np.asarray(idx, float); me = hash(c) % 2000000011 + 1
            if s.pl and inside.sum() > 60:      # las placas planas tambien reciben la luz de arriba a la izquierda
                yy, xx = np.where(inside); y0, y1, x0, x1 = yy.min(), yy.max(), xx.min(), xx.max(); gy, gx = np.mgrid[0:inside.shape[0], 0:inside.shape[1]]; idx = idx + .55 - 1.15 * (gy - y0) / max(1, y1 - y0) - .45 * ((gx - x0) / max(1, x1 - x0) - .5)
            r = ramp9(c); n = len(r); q = idx + BAY[Y % 4, X % 4] * .5 + (0 if solo else (s.noise - .5) * .18)
            i = np.clip(np.round(np.clip(q, .55, (n - 1) / 2) * 2), 1, n - 1).astype(int); col = r[i]
            if s.dark: col = col * (1 - s.dark) + np.array((20, 16, 34)) * s.dark
            if line:
                same = s.a & (s.mat == me) & ~s.glow; lit = edge & same & (shift(inside, -1, 0) | shift(inside, 0, -1)) & ~(shift(~inside, -1, 0) | shift(~inside, 0, -1)); soft = edge & same & ~lit
                col = np.where((edge & ~same)[..., None], r[0] * (1 - s.dark * .5), np.where(soft[..., None], r[min(2, n - 1)] * (1 - s.dark * .6) + np.array((6, 4, 10)) * s.dark, col))
            s.mat[inside] = me
            s.rgb[inside] = col[inside].astype(np.uint8); s.a |= inside; s.glow &= ~inside
        def _tone(s, nx, ny, r, tex, u=None, v=None):
            nz = np.sqrt(np.clip(1 - nx * nx - ny * ny, 0, 1)); l = -nx * .46 - ny * .72 + nz * .42; q = 1.78 + l * 1.95; big = np.asarray(r) > 5
            q = q - np.where((ny > .55) & (nx > .1), .45, 0)      # el lado que no ve la luz
            if tex == 'fur':
                w = np.floor(s.X + 2.2 * np.sin(s.Y * .35)); k = (w * .37 + np.floor((s.Y + w * 1.7) / 5) * .61) % 1; f = (s.Y + w * 1.7) % 5; q = q + np.where(k > .5, .5, -.35) + np.where(f < 1, -.95, np.where(f > 3.5, .4, 0)) * big
            elif tex == 'scale':
                y = s.Y + 1000 + .16 * s.X; o = np.floor(y / 5) % 2 * 3.5; x = (s.X + 1000 + o) % 7 - 3.5; z = y % 5; d = (x / 3.6) ** 2 + (z / 5.2) ** 2; q = q + np.where(d > 1.02, -1.15, np.where((d > .5) & (x > 0), -.3, np.where((z > .8) & (z < 2.8) & (x < .5) & (x > -2), .6, .1)))
            elif tex == 'rot': q = q + np.where(s.noise > .8, -1.2, 0) + np.where(s.noise < .07, .9, 0) - .55 * (np.sin(s.X * .31 + s.Y * .17) * np.sin(s.Y * .23 - s.X * .11) > .45)
            elif tex == 'wet': q = q + np.where((l > .8) & (l < .95), 2, 0) - .3 * (np.sin(s.Y * .9 + s.X * .2) > .7)
            elif tex == 'metal':
                q = 1.75 + np.where(l > .78, 2.4, np.where(l > .4, 1, np.where(l > -.05, .1, -.95))); sc = (np.floor(s.X * .9 + s.Y * .35) * 7919 % 23 == 0) & (s.noise > .35); q = q + np.where(sc, 1.1, 0) + np.where(s.noise > .94, -1.1, 0)
            elif tex == 'muscle': f = (s.X * .55 - s.Y * .95 + 1.6 * np.sin(s.X * .22)) % 5; q = q + np.where(f < 1, -1.05, np.where(f < 2, .45, 0)) * np.where(big, 1, .5)
            elif tex == 'bone': q = q + .25 + np.where(s.noise > .92, -1.1, 0) - .7 * ((np.sin(s.X * .8 + 3 * np.sin(s.Y * .16)) > .93) & big)
            else: q = q - np.where(big & (s.noise > .9), .8, 0) - .45 * (big & (np.sin(s.X * .27 + s.Y * .4) * np.sin(s.Y * .19 - s.X * .33) > .62))
            return q
        def done(s):
            a = s.a.copy(); rgb = s.rgb.astype(float); acc = np.array(ACC.get(s.id, (190, 200, 255)), float); g = s.glow & a; body = a & ~g; Y, X = np.mgrid[0:s.n, 0:s.n]
            if a.any():
                y0, y1 = np.where(a.any(1))[0][[0, -1]]; k = np.clip((Y - y0) / max(1, y1 - y0), 0, 1); f = 1.06 - .4 * k ** 1.7; rgb[body] = (rgb * f[..., None] + (k ** 2 * 1.0)[..., None] * np.array((4, 1, 9)))[body]
            i1 = a & shift(a, 0, -1) & shift(a, -1, 0) & shift(a, 0, 1) & shift(a, 1, 0); far = ~shift(a, 0, -3) | ~shift(a, -2, -2); near = ~shift(a, 0, 3) & ~shift(a, 3, 1)      # contorno: poder por detras, luz fria por delante
            rim = i1 & far & body & (Y < s.n - s.foot - 6); lum = rgb.mean(-1, keepdims=True); rgb = np.where(rim[..., None], rgb * .62 + acc * (.2 + lum / 420), rgb); up = i1 & ~shift(a, 3, 0) & body & ~rim; rgb = np.where(up[..., None], rgb * 1.14 + 8, rgb)
            if g.any():      # lo que arde alumbra alrededor
                h = g.astype(float); src = rgb * h[..., None]
                for _ in range(5): h = (h * 2 + shift(h, 1, 0) + shift(h, -1, 0) + shift(h, 0, 1) + shift(h, 0, -1)) / 6; src = np.stack([(src[..., j] * 2 + shift(src[..., j], 1, 0) + shift(src[..., j], -1, 0) + shift(src[..., j], 0, 1) + shift(src[..., j], 0, -1)) / 6 for j in range(3)], -1)
                tone = src / np.maximum(h, 1e-3)[..., None]; q = np.clip(np.round((h * 2.4 + BAY[Y % 4, X % 4] * .12) * 5) / 5, 0, .62)[..., None]; rgb = np.where(body[..., None], rgb * (1 - q * .55) + tone * q * .8, rgb)
            o = np.zeros_like(a)
            for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)): o |= shift(a & ~s.glow, dy, dx)
            o &= ~a; out = np.zeros((s.n, s.n, 4), np.uint8); out[..., :3] = np.clip(rgb, 0, 255); out[..., 3] = np.where(a, 255, 0); out[o] = K + (255,); return Image.fromarray(out)
    return Piel
