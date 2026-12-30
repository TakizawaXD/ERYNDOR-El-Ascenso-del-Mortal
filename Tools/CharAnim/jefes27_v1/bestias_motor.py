"""Pixel engine and body plans of the Earth's bestiary (2026-12-25). Every part is a small volume lit from the upper left and quantised to a
five-tone ramp at native resolution (no scaling, no blur), with its own dark edge; seven body plans take a pose and return the joints, so each
creature can wear what is only its own. Used by bestias.py."""
import math, colorsys
import numpy as np
from PIL import Image, ImageDraw
sin, cos, pi, rad = math.sin, math.cos, math.pi, math.radians
K = (11, 8, 18)
hx = lambda s: tuple(tuple(int(x[i:i + 2], 16) for i in (0, 2, 4)) for x in s.split())
def lerp(a, b, k): return a + (b - a) * k
def mix(a, b, k): return (lerp(a[0], b[0], k), lerp(a[1], b[1], k))
def add(a, x, y): return (a[0] + x, a[1] + y)
def at(a, ang, L): return (a[0] + cos(ang) * L, a[1] + sin(ang) * L)
def ik(a, b, la, lb, bend):
    dx, dy = b[0] - a[0], b[1] - a[1]; D = max(.1, math.hypot(dx, dy))
    if D > la + lb - .3: q = D / (la + lb - .3); la *= q; lb *= q
    m = (la * la - lb * lb + D * D) / (2 * D); q = math.sqrt(max(0, la * la - m * m)) * bend
    return (a[0] + dx * m / D - dy * q / D, a[1] + dy * m / D + dx * q / D)

class Cv:
    """x grows to the right (the way they look), y grows downwards; (0, 0) is the ground under the body"""
    def __init__(s, cell, foot):
        s.n = cell; s.foot = foot; s.rgb = np.zeros((cell, cell, 3), np.uint8); s.a = np.zeros((cell, cell), bool); s.glow = np.zeros((cell, cell), bool)
        yy, xx = np.mgrid[0:cell, 0:cell]; s.X = xx - cell / 2 + .5; s.Y = yy - (cell - foot) + .5; s.dark = 0; r = np.random.default_rng(5); s.noise = r.random((cell, cell))
    def _put(s, inside, edge, idx, c, line=True):
        ramp = np.array(c, float)
        if s.dark: ramp = ramp * (1 - s.dark) + np.array((20, 16, 34)) * s.dark
        i = np.clip(idx, 1, len(c) - 1).astype(int); col = ramp[i]
        if line: col = np.where(edge[..., None], ramp[0], col)
        s.rgb[inside] = col[inside].astype(np.uint8); s.a |= inside; s.glow &= ~inside
    def _tone(s, nx, ny, r, tex, u=None, v=None):
        nz = np.sqrt(np.clip(1 - nx * nx - ny * ny, 0, 1)); l = -nx * .42 - ny * .68 + nz * .5; q = 2.05 + l * 1.75
        if tex == 'fur': q = q + (s.noise - .5) * 1.1 + np.where((np.floor(s.X * .8 + s.Y * 1.3) % 3) == 0, -.45, 0)
        elif tex == 'scale': q = q + np.where(((np.floor(s.X / 2) + np.floor(s.Y / 2)) % 2) == 0, .35, -.3) - np.where((np.floor(s.Y) % 3) == 0, .35, 0)
        elif tex == 'rot': q = q + np.where(s.noise > .82, -1.5, 0) + np.where(s.noise < .06, 1, 0)
        elif tex == 'wet': q = q + np.where((l > .82) & (l < .93), 1.6, 0)
        elif tex == 'metal': q = 2 + np.where(l > .75, 2, np.where(l > .35, .9, np.where(l > -.1, 0, -.9)))
        elif tex == 'muscle': q = q + np.where((np.floor(s.X * .5 - s.Y * .9) % 4) == 0, -.8, 0)
        elif tex == 'bone': q = q + .3 + np.where(s.noise > .93, -1.2, 0)
        return q
    def limb(s, a, b, ra, rb, c, tex='', bulge=0, line=True):
        dx, dy = b[0] - a[0], b[1] - a[1]; L = max(.01, dx * dx + dy * dy); t = np.clip(((s.X - a[0]) * dx + (s.Y - a[1]) * dy) / L, 0, 1)
        r = ra + (rb - ra) * t + bulge * np.sin(t * pi); ex, ey = s.X - a[0] - dx * t, s.Y - a[1] - dy * t; d = np.sqrt(ex * ex + ey * ey)
        m = d < r; rr = np.maximum(r, .6); s._put(m, m & (d > r - .95), s._tone(ex / rr, ey / rr, rr, tex), c, line and max(ra, rb) > 1.1); return s
    def ball(s, p, a, b, c, tex='', rot=0, line=True):
        x, y = s.X - p[0], s.Y - p[1]; u, v = x * cos(rot) + y * sin(rot), -x * sin(rot) + y * cos(rot); d = np.sqrt((u / a) ** 2 + (v / b) ** 2); m = d < 1; e = m & (d > 1 - .95 / min(a, b))
        nx, ny = u / a, v / b; s._put(m, e, s._tone(nx * cos(rot) - ny * sin(rot), nx * sin(rot) + ny * cos(rot), 1, tex), c, line and min(a, b) > 1.4); return s
    def poly(s, P, c, flat=2, line=True, tex=''):
        """a flat plate or blade: lit on the edges that look up and left"""
        im = Image.new('L', (s.n * 1, s.n)); q = [(x + s.n / 2 - .5, y + s.n - s.foot - .5) for x, y in P]; d = ImageDraw.Draw(im); d.polygon(q, fill=255); m = np.array(im) > 0
        g = lambda dy, dx: np.roll(np.roll(m, dy, 0), dx, 1); hi = m & (~g(1, 0) | ~g(0, 1)); lo = m & (~g(-1, 0) | ~g(0, -1)); idx = np.full(m.shape, float(flat)); idx[g(2, 0) & m & ~g(2, 0)] = 3; idx = np.where(~(g(2, 1)) & m, flat + 1, idx); idx = np.where(~g(-2, -1) & m, flat - 1, idx)
        if tex == 'rot': idx = idx + np.where(s.noise > .85, -1, 0)
        s._put(m, (lo | (hi & (len(P) > 4) & False)) if line else m & False, idx, c, line); return s
    def dots(s, P, c, glow=False):
        for x, y in P:
            i, j = int(round(y + s.n - s.foot - .5)), int(round(x + s.n / 2 - .5))
            if 0 <= i < s.n and 0 <= j < s.n: s.rgb[i, j] = c; s.a[i, j] = True; s.glow[i, j] = glow
        return s
    def line(s, a, b, c, glow=False, on=False):
        n = max(1, int(math.hypot(b[0] - a[0], b[1] - a[1]) * 1.5)); P = [mix(a, b, i / n) for i in range(n + 1)]
        if on: P = [q for q in P if s.has(q)]
        return s.dots(P, c, glow)
    def has(s, q):
        i, j = int(round(q[1] + s.n - s.foot - .5)), int(round(q[0] + s.n / 2 - .5)); return 0 <= i < s.n and 0 <= j < s.n and s.a[i, j]
    def crack(s, a, b, c, seed=1, w=1.6, t=0):
        """a broken glowing line, only over the body"""
        r = np.random.default_rng(seed); q = a; n = max(3, int(math.hypot(b[0] - a[0], b[1] - a[1]) / 2.5))
        for i in range(1, n + 1): z = add(mix(a, b, i / n), r.uniform(-w, w), r.uniform(-w, w)); s.line(q, z, c[2 if (i + t) % 3 else 3], True, True); q = z
        return s
    def spike(s, p, ang, L, w, c, bend=0):
        """horn, thorn, claw or tooth: a cone that may curve"""
        n = max(3, int(L * 1.2)); q = p; a = ang; 
        for i in range(n):
            k = 1 - i / n; z = at(q, a, L / n); s.limb(q, z, max(.55, w * k), max(.5, w * (k - 1 / n)), c, '', 0, w * k > 1.4); q = z; a += bend / n
        return q
    def eye(s, p, c, r=1, t=0):
        if r > 1.5: s.ball(p, r, r, ((60, 20, 30), (170, 150, 140), (220, 210, 195), (245, 240, 230), (255, 255, 255))); s.ball(add(p, r * .3, 0), r * .62, r * .62, (c[0], c[0], c[1], c[2], c[2]), line=False); s.dots([add(p, r * .3, 0), add(p, r * .3, 1)], K); s.dots([add(p, r * .3 - 1, -1)], (255, 255, 255))
        else: s.dots([p], c[3], True); s.dots([add(p, 0, 1)], c[2], True); s.dots([add(p, -1, 0)], c[1] if r >= 1 else c[2], True)
        return s
    def rock(s, p, a, b, seed, c, rot=0):
        r = np.random.default_rng(seed); n = 8; P = []
        for i in range(n): h = i * 2 * pi / n + r.uniform(-.22, .22) + rot; k = r.uniform(.86, 1.1); P.append((p[0] + cos(h) * a * k, p[1] + sin(h) * b * k))
        s.poly(P, c, 2, False); m = (p[0] - a * .2, p[1] - b * .25)
        for i in range(n):
            u, v = P[i], P[(i + 1) % n]; l = -((u[0] + v[0]) / 2 - p[0]) / a * .55 - ((u[1] + v[1]) / 2 - p[1]) / b * .8; s.poly([u, v, m], (c[0], c[1], c[1], c[2], c[3]) if l < -.45 else (c[0], c[1], c[2], c[2], c[3]) if l < .3 else (c[0], c[2], c[3], c[4], c[4]), 2, False)
        for i in range(n): u, v = P[i], P[(i + 1) % n]; s.line(u, v, c[0])
        return s
    def done(s):
        """outer outline: the darkest tone around the silhouette"""
        a = s.a; o = np.zeros_like(a)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)): o |= np.roll(np.roll(a & ~s.glow, dy, 0), dx, 1)
        o &= ~a; out = np.zeros((s.n, s.n, 4), np.uint8); out[..., :3] = s.rgb; out[..., 3] = np.where(a, 255, 0); out[o] = K + (255,); return Image.fromarray(out)

# ---------------------------------------------------------------- poses
class Pose:
    """what the body is doing; every plan reads the same words: gait (0..1), step (how wide), dy, dx, lean, head, jaw, strike (-1 wound up .. 1 landed), arm2, rage, fall (0..1), t"""
    def __init__(s, **k): s.gait = 0; s.step = 0; s.dx = s.dy = s.lean = s.head = s.strike = s.arm2 = s.rage = s.fall = s.breath = 0.; s.jaw = .08; s.t = 0; s.cast = 0.; s.__dict__.update(k)
CLIPS = [('Idle', 6, 7, True), ('Walk', 8, 9, True), ('Run', 8, 13, True), ('PrepareAttack', 3, 9, False), ('Attack', 3, 12, False), ('AttackRecovery', 2, 6, False), ('HeavyAttack', 8, 11, False), ('SpecialAttack', 8, 11, False),
         ('CastSpell', 8, 9, False), ('Dodge', 5, 14, False), ('Hurt', 4, 12, False), ('Block', 2, 6, False), ('Death', 7, 8, False)]
def pose(clip, i, n, w):
    """w: weight 0 light .. 1 colossal: the heavy ones move less, later and shake the ground"""
    k = i / n; s2 = sin(k * 2 * pi); amp = 1 - .35 * w; e = lambda x: x * x * (3 - 2 * x)
    if clip == 'Idle': return Pose(t=i, breath=s2, dy=-.5 * s2 * (1 + w), head=.05 * s2, jaw=.08 + .06 * max(0, s2), arm2=.08 * s2)
    if clip == 'Walk': return Pose(t=i, gait=k, step=.75 * amp, dy=-abs(sin(k * 2 * pi)) * (1.2 + w), lean=.03 * s2, head=.04 * sin(k * 4 * pi), jaw=.1, arm2=.15 * s2, breath=s2)
    if clip == 'Run': return Pose(t=i, gait=k, step=1.15 * amp, dy=-abs(sin(k * 2 * pi)) * 2.6, lean=.14 - .06 * w, head=-.05 + .08 * s2, jaw=.35, arm2=.35 * s2, breath=s2)
    if clip == 'PrepareAttack': q = e((i + 1) / 3); return Pose(t=i, strike=-q, dx=-3 * q, dy=1.5 * q, lean=-.14 * q, head=-.12 * q, jaw=.25 + .4 * q)
    if clip == 'Attack': q = (.75, 1, .85)[i]; return Pose(t=i, strike=q, dx=5 * q, lean=.2 * q, head=.1, jaw=(1, .5, .15)[i], step=.4, gait=.1)
    if clip == 'AttackRecovery': q = (.5, .15)[i]; return Pose(t=i, strike=q, dx=3 * q, lean=.1 * q, jaw=.1)
    if clip == 'HeavyAttack':
        q = (-.5, -.9, -1.1, -1.2, 1.15, 1.1, .7, .2)[i]; return Pose(t=i, strike=q, arm2=q, dx=(-1, -2, -3, -3, 6, 6, 4, 1)[i], dy=(-1, -3, -5, -6, 3, 3, 1, 0)[i], lean=q * .24, head=-q * .1, jaw=(.2, .4, .7, 1, 1, .5, .2, .1)[i])
    if clip == 'SpecialAttack': q = (0, .3, .7, 1, 1, 1, .6, .2)[i]; return Pose(t=i, strike=-q * .8 if i < 4 else 1 - (i - 4) * .25, arm2=(-q if i < 4 else .9), cast=q, dx=(0, -2, -3, -4, 4, 5, 3, 1)[i], dy=(0, 1, 2, 2, -4, -2, 0, 0)[i], lean=(-.05, -.12, -.2, -.22, .2, .22, .1, 0)[i], jaw=q, rage=q)
    if clip == 'CastSpell': q = (.2, .5, .8, 1, 1, 1, .7, .3)[i]; return Pose(t=i, rage=q, cast=q, strike=-.5 * q, arm2=-.6 * q, dy=(1, 2, -1, -2, -3, -2, -1, 0)[i], lean=-.18 * q, head=-.4 * q, jaw=q, dx=(i % 2) * q)
    if clip == 'Dodge': q = sin((i + .5) / 5 * pi); return Pose(t=i, dx=-4 * q, dy=-5 * q * amp, lean=-.2 * q, gait=.3, step=.8, jaw=.2)
    if clip == 'Hurt': q = (1, .8, .45, .15)[i]; return Pose(t=i, dx=-4 * q, lean=-.24 * q, head=-.3 * q, jaw=.7 * q, strike=-.3 * q, arm2=.4 * q, dy=q)
    if clip == 'Block': return Pose(t=i, strike=-.35, arm2=-.5, dy=2 + i * .5, lean=-.08, head=.2, jaw=0)
    if clip == 'Death': q = e(min(1, i / 5)); return Pose(t=i, fall=q, dy=0, lean=-.1 * q, head=.5 * q, jaw=.6 * (1 - q) + .15, dx=-2 * q)
    raise KeyError(clip)

# ---------------------------------------------------------------- body plans: each returns the joints J
def foot_of(p, ph, st, lift):
    """where a paw goes on the ground: half the cycle planted, half in the air"""
    g = (p.gait + ph) % 1
    return (lerp(st, -st, g / .5), 0) if g < .5 else (lerp(-st, st, (g - .5) / .5), -sin((g - .5) / .5 * pi) * lift)

def head_beast(c, h, ang, p, r, jaw_len, col, teeth, eyes, eyecol, o):
    """a head with a snout and a jaw that opens; o: lower (extra lower jaw), brow, ears, tusk, flat"""
    f = o.get('flat', .62); u = lambda a, L: at(h, ang + a, L); op = p.jaw * o.get('gape', .55); n = o.get('teeth', 4); tl = o.get('tooth', 2.2) * (.5 + .5 * min(1, p.jaw * 1.6)); tex = o.get('tex', '')
    snout = u(-.05 - op * .25, r + jaw_len); chin0 = u(.75, r * .55); chin = at(chin0, ang + .12 + op, jaw_len + r * .55); jr = r * o.get('jawr', .42)
    if p.jaw > .2: c.limb(u(.2, r * .5), at(h, ang + .15 + op * .4, r + jaw_len * .6), r * .45, r * .28, ((40, 4, 12), (70, 8, 18), (110, 16, 28), (150, 30, 40), (180, 50, 60)), line=False)
    c.limb(chin0, chin, jr * 1.25, jr * .7, col, tex)
    for i in range(n): q = mix(chin0, chin, (i + 1.2) / (n + .6)); c.spike(add(q, 0, -jr * .5), ang - pi / 2 + .15, tl * (1.5 if i == n - 1 else .8), .75, teeth)
    if o.get('split'): c.limb(chin0, at(chin0, ang + .5 + op * 1.6, jaw_len + r * .3), jr, jr * .5, col, tex); [c.spike(at(chin0, ang + .5 + op * 1.6, (jaw_len + r * .3) * (.35 + .22 * i)), ang - .9, tl, .8, teeth) for i in range(3)]
    c.ball(h, r, r * o.get('tall', .92), col, tex, ang); c.limb(u(0, r * .3), snout, r * f, r * f * o.get('snout', .66), col, tex)
    for i in range(n): q = mix(u(.35, r * .8), add(snout, 0, r * .3), (i + .6) / n); c.spike(q, ang + pi / 2 - .1, tl * (1.7 if i == n - 1 else (.7, 1)[i % 2]), .75, teeth)
    c.dots([add(snout, 0, -r * .15), add(snout, -1, -r * .15)], K)
    for ex, ey, er in eyes: c.eye(add(at(at(h, ang, ex), ang - pi / 2, ey), 0, 0), eyecol, er)
    return dict(snout=snout, chin=chin, h=h, ang=ang)

def quad(c, p, o):
    """four legs (or six): o has len, hgt, chest, hip, neck, neckang, head, snout, leg, foot, col, belly, tex, and drawing hooks back/over"""
    L, H = o['len'], o['hgt']; col = o['col']; leg = o.get('legcol', col); tex = o.get('tex', ''); f = p.fall; y0 = -H * (1 - .72 * f) + p.dy + abs(p.lean) * 2 * (1 - f); sq = p.breath * .5
    F = (L / 2 + p.dx, y0 - p.lean * L * -.35 * (1 - f)); B = (-L / 2 + p.dx * .6, y0 + p.lean * L * -.35 * (1 - f) + o.get('slope', 0) * (1 - f)); J = dict(F=F, B=B, M=mix(F, B, .5)); th, ft = o['leg'], o.get('foot', 2.4); st = o.get('stride', L * .24) * p.step; n = o.get('legs', 4) // 2
    def legs(far):
        for i in range(n):
            k = i / max(1, n - 1); base = mix(F, B, k); ph = (0, .5, .25)[i % 3] + (.5 if far else 0); fx, fy = foot_of(p, ph, st, 4.5 * min(1, p.step * 1.3)); hip = add(base, (2.5 if far else -.5) * (1 - 2 * k) , (o['chest'] if k < .5 else o['hip']) * .35)
            g = add((base[0] + (3 if far else 0) + (o.get('reach', 1.5) if k < .5 else -1), -1), fx, fy)
            if i == 0 and not far and p.strike and not f: q = p.strike; g = (F[0] + (4 + 9 * q if q > 0 else -1 + 5 * q), lerp(-1, y0 * (.35 if q > 0 else .8), min(1, abs(q))))
            if f: g = add(g, (6 if k < .5 else -4) * f, 0); hip = add(hip, 0, 2 * f)
            up = max(3, (H - 1) * .56); lo = max(3, (H - 1) * .56); bend = o.get('bend', (-1, 1))[0 if k < .5 else 1]; kn = ik(hip, g, up, lo, bend); c.limb(hip, kn, th * (1.25 if k > .5 else 1.1), th * .72, leg, tex, .3); c.limb(kn, add(g, 0, -ft * .4), th * .74, th * .55, leg, tex); c.ball(add(g, ft * .35, -ft * .35), ft * 1.15, ft * .72, leg, tex)
            for j in range(o.get('claws', 0)): c.spike(add(g, ft * (.9 - .5 * j), -.3), .25, o.get('claw', 2.5), .9, o.get('clawcol', BONE))
            J['leg%d%s' % (i, 'f' if far else '')] = (hip, kn, g)
    c.dark = .34; 
    if o.get('back'): o['back'](c, p, J)
    legs(True); c.dark = 0
    tail(c, p, B, o); c.limb(B, F, o['hip'], o['chest'] + sq * .5, col, tex, o.get('belly', 0))
    if o.get('under'): c.limb(add(B, 2, o['hip'] * .45), add(F, -2, o['chest'] * .5), o['hip'] * .5, o['chest'] * .5, o['under'], tex, 0, False)
    if o.get('over'): o['over'](c, p, J)
    na = rad(o.get('neckang', -35)) + p.head * (1 - f) + f * .5 - p.lean * .5; hp = at(F, na, o.get('neck', 6) + o['chest'] * .5); hp = (hp[0], min(hp[1], -o['head'] * .9)); c.limb(F, hp, o['chest'] * o.get('neckw', .75), o['head'] * .8, col, tex); legs(False)
    ha = rad(o.get('headang', 12)) * (1 - f) + p.head * 1.3 * (1 - f) + f * .05 + (p.strike * .15 if p.strike > 0 else 0); J['H'] = hp
    if o.get('prehead'): o['prehead'](c, p, J, ha)
    J.update(head_beast(c, hp, ha, p, o['head'], o['snout'], o.get('headcol', col), o.get('teeth', BONE), o['eyes'], o['eye'], dict(tex=tex, **o.get('jawo', {}))))
    if o.get('top'): o['top'](c, p, J)
    return J
BONE = hx('4A3C34 8A765E BDA988 E4D6B4 FFFAE6')

def tail(c, p, B, o):
    T = o.get('tail');
    if not T: return
    L, w, up = T[:3]; a = pi - rad(up) + .12 * sin(p.gait * 2 * pi + p.t) + p.lean; q = add(B, -o['hip'] * .6, -o['hip'] * .2); n = 6
    for i in range(n): z = at(q, a, L / n); z = (z[0], min(z[1], -1.5)); c.limb(q, z, w * (1 - i / n * .75), w * (1 - (i + 1) / n * .75), o['col'], o.get('tex', '')); q = z; a += rad(T[3]) / n + .06 * sin(p.t * 1.1 + i)
    if len(T) > 4: T[4](c, q, a, p)

def biped(c, p, o):
    """o: hgt (hip height), tor (torso length), sh (shoulder half-width), hunch, chest, waist, arm (len, r), leg r, head r, col, tex; hooks back, chestover, headf(c,p,h,ang,J), hand(c,p,h,ang,J,which)"""
    H, T = o['hgt'], o['tor']; col = o['col']; tex = o.get('tex', ''); f = p.fall; hip = (p.dx * .7, -H * (1 - .8 * f) + p.dy * .6); lean = rad(o.get('hunch', 8)) + p.lean + f * 1.15; ch = add(hip, sin(lean) * T, -cos(lean) * T * (1 - .25 * f) - p.breath * .4); J = dict(hip=hip, ch=ch, lean=lean)
    st = o.get('stride', H * .55) * p.step; th = o['leg']; bend = o.get('knee', -1); w = o.get('stance', max(3.2, o['sh'] * .5))
    def leg(far):
        s = 1 if far else -1; fx, fy = foot_of(p, .5 if far else 0, st, 4 * min(1, p.step * 1.4)); g = add((hip[0] + s * w + (s * 3 * f), -1), fx, fy); a = add(hip, s * o['waist'] * .45, 1); 
        if p.strike and not p.step and not f: g = add(g, (3 if far else -2) * abs(p.strike), 0)
        kn = ik(a, g, H * .56, H * .56, bend); lc = o.get('legcol', col); c.limb(a, kn, th * 1.2, th * .85, lc, tex, .3); c.limb(kn, add(g, -.3, -1), th * .85, th * .62, lc, tex); J['foot' + ('f' if far else '')] = g; J['knee' + ('f' if far else '')] = kn
        if o.get('hoof'): c.poly([add(g, -2.2, -2.4), add(g, 1.8, -2.4), add(g, 3, .9), add(g, -2.4, .9)], o['hoof'])
        else: c.ball(add(g, 1.2, -.7), th * 1.25, th * .7, o.get('footcol', lc), tex)
        for j in range(o.get('toes', 0)): c.spike(add(g, th * 1.1 - j * 1.6, -.2), .2, 2.2, .8, BONE)
    def arm(far, k=0, main=True):
        L, r = o['arm']; s = 1 if far else -1; kk = o.get('armk', (1, 1))[1 if far else 0]; L *= kk; r *= kk * .35 + .65; sh = add(ch, -s * o['sh'] * -.55 + (0 if far else -1) - k * 1.5, 1.2 + k * 4.2)
        q = p.arm2 if far else p.strike; g = o.get('guard', 0) * (1 if not far else .5) * (1 - min(1, abs(q) * 1.4)) * (1 - f); rest = rad(o.get('hang', 78)) + k * .15 + (-.42 if far else .3); sw = .55 * sin(p.gait * 2 * pi + (pi if not far else 0) + k) * p.step
        a = rest - sw + (q * 1.9 if q < 0 else -q * o.get('swing', 1.05)) * (1 if k == 0 else .75) ; a = rest + (rest * .0) - sw if q == 0 else (lerp(rest, rad(-115), min(1, -q)) if q < 0 else lerp(rest, rad(o.get('hit', 22)), min(1, q))) + k * .3
        if f: a = lerp(a, rad(70), f)
        el = at(sh, a + o.get('elbow', .35) * (1 if q >= 0 else -.2), L * .5); hd = at(el, a - o.get('elbow', .35) * (1 if q >= 0 else 1.6) - g, L * .55); hd = (hd[0], min(hd[1], -1.5)); ac = o.get('armcol', col); c.limb(sh, el, r * 1.15, r * .85, ac, tex, .5); c.limb(el, hd, r * .9, r * o.get('wrist', .75), ac, tex, .35); aa = math.atan2(hd[1] - el[1], hd[0] - el[0]); key = 'hand' + ('f' if far else '') + (str(k) if k else ''); J[key] = hd; J['elb' + key[4:]] = el; J['ang' + key[4:]] = aa
        if o.get('hand') and o['hand'](c, p, hd, aa, J, ('f' if far else 'n') + str(k)): return
        c.ball(hd, r * 1.05, r * .95, ac, tex)
        for j in range(o.get('claws', 0)): c.spike(at(hd, aa, r * .7), aa - .45 + j * .42, o.get('claw', 3), 1, o.get('clawcol', BONE), .5)
    c.dark = .32
    if o.get('back'): o['back'](c, p, J)
    for k in range(o.get('arms', 2) // 2): arm(True, k)
    leg(True); c.dark = 0; leg(False)
    c.limb(hip, ch, o['waist'], o['chest'], col, tex, o.get('gut', 0)); c.ball(add(ch, 0, .5), o['sh'], o['chest'] * .82, col, tex, lean * .4)
    if o.get('chestover'): o['chestover'](c, p, J)
    ha = lean * .5 + p.head + f * .6; hd = add(ch, sin(lean) * o.get('neck', 4) + o.get('hx', 1.5), -cos(lean) * o.get('neck', 4)); J['H'] = hd
    if not o.get('headless'): c.limb(ch, hd, o['head'] * .8, o['head'] * .6, col, tex)
    if o.get('headf'): o['headf'](c, p, hd, ha, J)
    for k in reversed(range(o.get('arms', 2) // 2)): arm(False, k)
    if o.get('top'): o['top'](c, p, J)
    return J

def arach(c, p, o):
    """a body low between n pairs of arched legs; hooks back, body(c,p,m,J), front"""
    f = p.fall; H = o['hgt'] * (1 - .6 * f); m = (p.dx, -H + p.dy * .7 + p.breath * .4); J = dict(M=m, a=p.lean); n = o['pairs']; R = o['span']; r = o['leg']; col = o.get('legcol', o['col'])
    def legs(far):
        for i in range(n):
            k = i / max(1, n - 1) * 2 - 1 if n > 1 else 0; ph = i * .5 + (.5 if far else 0); fx, fy = foot_of(p, ph % 1, R * .16 * p.step, 3); s = add(m, -k * o['body'] * .7, -1 if far else 1.2); g = (p.dx * .4 - k * R * (.92 if far else 1.06) + fx + (0 if abs(k) > .1 else (3 if far else -3)), -1 + fy - (3 if far else 0))
            if f: g = lerp(g[0], s[0] - k * 6, f), g[1] - 6 * f * (1 if far else .3)
            up = o.get('arch', H * 1.15); kn = add(mix(s, g, .45), -k * 3, -up * (.8 if far else 1) * (1 - f * .4)); kn = (kn[0], max(kn[1], -H - up)); c.limb(s, kn, r, r * .8, col, o.get('tex', '')); c.limb(kn, g, r * .85, .6, col, o.get('tex', ''))
            if o.get('hair') and i % 1 == 0: c.dots([add(mix(s, kn, .6), 0, -r - .6), add(mix(kn, g, .4), -k * 1.6, -.6)], col[1])
    c.dark = .34; legs(True)
    if o.get('back'): o['back'](c, p, J)
    c.dark = 0; o['bodyf'](c, p, m, J); legs(False)
    if o.get('front'): o['front'](c, p, m, J)
    return J

def snake(c, p, o):
    """a long body that rears; path given by o['path'](p) -> points from tail to head; segments drawn back to front"""
    P = o['path'](p); n = len(P); col = o['col']; J = dict(P=P); a0 = 0
    for i in range(n - 1):
        k = i / (n - 1); r = o['rad'](k) * (1 + .05 * sin(p.t + i)); c.dark = max(0, .25 - k * .5)
        if o.get('leg'): o['leg'](c, p, P[i], i, k, True)
        c.limb(P[i], P[i + 1], r, o['rad']((i + 1) / (n - 1)), col, o.get('tex', '')); 
        if o.get('ring'): o['ring'](c, p, P[i], P[i + 1], r, i, k)
        if o.get('leg'): o['leg'](c, p, P[i], i, k, False)
    c.dark = 0; q, h = P[-2], P[-1]; J['H'] = h; J['ang'] = math.atan2(h[1] - q[1], h[0] - q[0]); o['headf'](c, p, h, J['ang'], J); return J
