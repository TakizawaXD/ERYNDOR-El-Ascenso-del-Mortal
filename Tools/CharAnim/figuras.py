"""The figures only the player wears (2026-12-27): Guerrero del Hacha, Mago and Maga. The drawing of the game stays, pixel by
pixel; only its colours are livened and a few details are laid on it (horns and beard, gold band and hem, long hair).
  python figuras.py [names]        -> Tools/CharAnim/figuras/<name>/ + Resources/Skins/<name>.bytes + _map.txt
  python figuras.py --ver [names]  -> a sheet to look at, in the scratchpad"""
import json, os, sys
from collections import Counter
from multiprocessing import Pool
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
CH = os.path.join(ROOT, 'Assets', 'Art', 'Characters'); RES = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'Skins')
rgb = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)); LUM = np.array([.3, .59, .11]); K = '1f1a1a'

# '.' leaves what was there. The grid hangs from the head, wherever it is in each frame.
AXE = """
. . . . . . . . . . . . . . .
. . . . . . . . . . . . . . .
. K . . . . . . . . K . . . .
K O K . . . . . . K O K . . .
K O K . . . . . . K O K . . .
K O O K . . . . . O O K . . .
K o O O . . . . . O o . . . .
. K o o . . . . . . . . . . .
. . . . . . . . . . . . . . .
. . . . . . . . . . . . . . .
. . . . . . e f . . . . . . .
. . . G . . G . . G . . . . .
. . . . K r R R R r K . . . .
. w W W K r R L R r K . . . .
. K w w K r R R L r K . . . .
. . . . . K r R r K . . . . .
. . . . . . K q K . . . . . ."""
MAGO = """
. . . . . . . . . . . . . . .
. . . . . . . . . . . . . . .
. . . . . . . . . . . . . . .
. . . . . . . . . . . . . . .
. . . . . . . . . . . . . . .
. . . . . . . . . . . . . . .
. . . G . . . . . . . . . . .
. . . . . . . . . . . . . . .
. . . . g G G T C T G g . . .
. . . . . . . . . . . . . . .
. . . . . . . . . . . . . . .
. . . . . . . . . . . . . . .
. . . . . . . . . . . . . . .
. . . . . . . . . . . . . . ."""
MAGA = """
. . . . . . . . . . . . . . .
. . . . . . . . . . . . . . .
. . . . . . . . . . . . . . .
. . . . . . . . . . . . . . .
. . . . . . . . . . . . . . .
. . . . . . . . . . . . . . .
. . . . . . . . . P . . . . .
. . . . . . . . P W P . . . .
. . . . g G G G G P G g . . .
. . . . . . . . . . . . . . .
. . . . . . . . . . . . . . .
. . . . . . . . . . . . . . .
. . . . . . . . . . . . . . .
. . . K o O o . . c . m c . .
. . . K O O o . . . . . . . .
. . . K o O q . . . . . . . .
. . . K q o K . . . . . . . ."""
grid = lambda s: [r.split() for r in s.strip('\n').split('\n')]
STAFF = ['ce894f', 'ddb75f', 'edcf8b', '49678d', '6988ae', 'a5d5d3', '90c0ce', '5c7a9f']
WIZ = ('473c9a', '414ea1', '5562b7', '5e79be')
SPEC = {
    'HeroBerserker': dict(src='HeroAxeKnight', draw=AXE, top=62, left=40, shell=(66, 74, 41, 52), weapon=['4c3029', '5e433d', 'eaf1f4'], hem=None,
        ink={'K': K, 'O': 'd8cba8', 'o': '9c8560', 'G': 'ba974b', 'g': '7b5a24', 'y': 'e3c47c', 'W': 'd8d0c6', 'w': '958a80', 'R': 'a8482c', 'r': '7c2f20', 'q': '5a2018', 'L': 'c8683c', 'f': 'e8762c', 'e': 'ffd06a'},
        body={'283833': '4a2420', '466058': '7c342c', '1c2b2d': '33191a'}),
    'HeroArchmage': dict(src='HeroWizard', draw=MAGO, top=29, left=22, shell=(33, 42, 24, 34), weapon=STAFF, hem=('ddb75f', 'a8742a'),
        ink={'K': K, 'G': 'ddb75f', 'g': 'a8742a', 'T': 'f6e3a4', 'C': '6fd0dc'},
        body={'473c9a': '34368c', '414ea1': '3f52ac', '5562b7': '5570cc', '5e79be': '7598e0', 'bcafae': 'a8742a', 'efe8e7': 'edcf8b', 'c9c2c1': 'ddb75f', 'd7594c': '6fd0dc',
              'b7a88e': 'b89a62', 'beb49f': 'd8bf84', 'b7a18e': 'a88650', 'd0c7b5': 'ecd9a4'}),
    'HeroSorceress': dict(src='HeroWizard', draw=MAGA, top=29, left=22, shell=(33, 42, 24, 34), weapon=STAFF, hem=('ddb75f', 'a8742a'), wide=True,
        ink={'K': K, 'G': 'ddb75f', 'g': 'a8742a', 'P': 'e08ab0', 'W': 'fff0c8', 'O': 'ca7759', 'o': 'a24736', 'q': '6e2a26', 'c': 'e8a59a', 'm': 'b04a54'},
        body={'473c9a': '55307e', '414ea1': '74429c', '5562b7': '9158b8', '5e79be': 'b57ad2', 'bcafae': 'c59c8f', 'efe8e7': 'f2dad2', 'c9c2c1': 'e0b3a5', 'd7594c': 'ddb75f',
              'b7a88e': 'a24736', 'beb49f': 'ca7759', 'b7a18e': '8a3a30', 'd0c7b5': 'da957c', '5e791c': '3a1c20'}),
}


class Fig:
    def __init__(s, name):
        s.name = name; d = SPEC[name]; s.d = d; s.src = d['src']; s.dir = os.path.join(CH, s.src)
        s.meta = json.load(open(os.path.join(s.dir, s.src + '_animations.json'), encoding='utf-8')); s.C = s.meta['cell']
        idle = np.array(Image.open(os.path.join(s.dir, 'Idle', s.src + '_Idle_Right.png')).convert('RGBA'))[:, :s.C]; idle[idle[..., 3] == 0] = 0
        g = grid(d['draw']); s.h, s.w = len(g), len(g[0]); assert all(len(r) == s.w for r in g), [len(r) for r in g]
        s.new = np.zeros((s.h, s.w, 4), np.uint8)
        for y, r in enumerate(g):
            for x, k in enumerate(r):
                if k != '.': s.new[y, x] = (*rgb(d['ink'][k]), 255)
        y0, x0 = d['top'], d['left']; s.ref = idle[y0:y0 + s.h, x0:x0 + s.w].copy(); wp = {rgb(c) for c in d['weapon']}
        a, b, c, e = d['shell']; m = np.zeros((s.h, s.w), bool); m[a - y0:b - y0 + 1, c - x0:e - x0 + 1] = True
        s.shell = m & (s.ref[..., 3] > 0) & ~np.array([[tuple(p[:3]) in wp for p in r] for r in s.ref])
        ys, xs = np.nonzero(idle[..., 3]); s.idle_y = y0; s.idle_feet = s.feet = int(np.nonzero(idle[y0 + 10:, x0 + 3:x0 + 11, 3])[0].max()) + y0 + 10; s.y0 = a - y0; s.x0 = d.get('box', (0, 14))[0]; s.x1 = d.get('box', (0, 14))[1]
        s.cy = (a + b) / 2 - y0; s.cx = (c + e) / 2 - x0
        s.known = {tuple(p[:3]) for p in s.ref[s.shell]} | {rgb(c) for c in d['body']}; s.known |= {tuple(int(v) for v in p[:3]) for p in idle[idle[..., 3] == 255]} - wp - {rgb(K)}; s.known = {tuple(int(v) for v in c) for c in s.known}; s.wp = wp

    def warp(s, t):
        o, q = t; ys = np.arange(s.h); n = round(s.h * q); ys = np.minimum(s.h - 1, ((np.arange(n) + .5) / q).astype(int)) if q != 1 else ys
        f = lambda a: np.rot90(a[ys][:, ::-1] if o & 4 else a[ys], o & 3)
        return f(s.new), f(s.ref), f(s.shell)


F = {}
def fig(n):
    if n not in F: F[n] = Fig(n)
    return F[n]


def fit(s, f, tries, lum=False):
    """best place of the head: exact colours, or (lum) its light and shade when the frame is tinted"""
    P = 24; best = (-1, None, 0, 0); C = s.C
    code = (f[..., 0].astype(np.int32) << 16) | (f[..., 1].astype(np.int32) << 8) | f[..., 2]; code[f[..., 3] == 0] = -1; code = np.pad(code, P, constant_values=-1)
    L = np.pad(f[..., :3] @ LUM, P); A = np.pad(f[..., 3] > 0, P)
    ys, xs = np.nonzero(f[..., 3])
    if len(ys) == 0: return best
    for t in tries:
        new, ref, sh = s.warp(t); sy, sx = np.nonzero(sh); n = len(sy); h, w = sh.shape
        r = (ref[sy, sx, 0].astype(np.int32) << 16) | (ref[sy, sx, 1].astype(np.int32) << 8) | ref[sy, sx, 2]; rl = ref[sy, sx, :3] @ LUM
        Y = np.arange(max(0, ys.min() + P - sy.min() - 2), min(C + 2 * P - h, ys.max() + P - sy.min() - 3)); X = np.arange(max(0, xs.min() + P - sx.min() - 2), min(C + 2 * P - w, xs.max() + P - sx.max() + 3))
        if len(Y) == 0 or len(X) == 0: continue
        gy, gx = np.meshgrid(Y, X, indexing='ij'); iy = gy[..., None] + sy; ix = gx[..., None] + sx
        if not lum: sc = (code[iy, ix] == r).mean(-1)
        else:
            v = L[iy, ix]; a = A[iy, ix].mean(-1); v = v - v.mean(-1, keepdims=True); q = rl - rl.mean(); sc = (v * q).sum(-1) / (np.sqrt((v * v).sum(-1) * (q * q).sum()) + 1e-6) * a * .9
        i = np.unravel_index(np.argmax(sc), sc.shape)
        if sc[i] > best[0] + 1e-6: best = (float(sc[i]), t, int(gy[i]) - P, int(gx[i]) - P)
    return best


def place(s, f, tag):
    UP = [(0, 1), (4, 1)]; best = fit(s, f, UP); tinted = False
    if best[0] < .8: b = fit(s, f, [(o, q) for o in (0, 4) for q in (.8, .85, .9, .95, 1.05)]); best = b if b[0] > best[0] + .06 else best
    if best[0] < .45:
        b = fit(s, f, UP, True)
        if b[0] > max(best[0], .55): best = b; tinted = True
    if best[0] < .45: b = fit(s, f, [(o, 1) for o in (1, 2, 3, 5, 6, 7)]); best = b if b[0] > best[0] + .05 else best
    if s.src == 'HeroAxeKnight' and tag[0] in ('Hurt', 'Knockback'):         # he doubles up with another drawing: the helmet hangs from its top row
        fy, fx = np.nonzero(f[..., 3]); row = fx[fy == fy.min()]; mir = tag[1] == 'Left' and tag[0] == 'Hurt' or tag[1] == 'Left'
        lift = (f[..., 3] > 0); L0 = lift[fy.min() + 4:fy.min() + 14]; left = np.nonzero(L0.any(0))[0].min(); right = np.nonzero(L0.any(0))[0].max(); mir = row.mean() < (left + right) / 2 if tag[0] == '-' else mir
        best = (.9, (4 if mir else 0, 1), int(fy.min()) - 4, int(row.max()) - 9 if mir else int(row.min()) - 5); tinted = not {tuple(p[:3]) for p in f[f[..., 3] > 0]} & {rgb('425c6b')}
    return (*best, tinted)


def paint(job):
    """the frame as it is, its colours changed and the details laid on it, under the weapon"""
    name, f, tag = job[:3]; s = fig(name); d = s.d; f = f.copy(); f[f[..., 3] == 0] = 0; C = s.C
    if not f[..., 3].any(): return f, 1., False
    sc, t, y, x, tinted = place(s, f, tag); new, ref, sh = s.warp(t); fa = f[..., 3] > 0; T = None
    if tinted:                                                            # how light became light in this frame
        a = [(ref[p, q, :3] @ LUM, *f[y + p, x + q, :3]) for p, q in zip(*np.nonzero(sh)) if 0 <= y + p < C and 0 <= x + q < C and fa[y + p, x + q]]
        a = np.array(sorted(a), float); T = np.array([(k, *np.median(a[a[:, 0] == k][:, 1:], 0)) for k in np.unique(a[:, 0])])
    def to(c):
        c = rgb(c) if isinstance(c, str) else tuple(int(v) for v in c)
        if T is None: return c
        l = LUM @ np.array(c); return tuple(int(np.interp(l, T[:, 0], T[:, k])) for k in (1, 2, 3))
    out = f.copy(); body = {to(a): to(b) for a, b in d['body'].items()}; wpn = {to(c) for c in s.wp}; ink = to(K); px = [[tuple(int(v) for v in p[:3]) for p in r] for r in f]
    if T is None:
        for yy, xx in np.argwhere(fa):
            n = body.get(px[yy][xx])
            if n: out[yy, xx, :3] = n
    wide = np.zeros((C, C), bool)
    for yy, xx in np.argwhere(fa): wide[yy, xx] = px[yy][xx] in wpn
    front = wide.copy()                                                   # the weapon and its outline go over the details
    for a, b in ((0, 1), (1, 0), (0, -1), (-1, 0)): front |= np.roll(np.roll(wide, a, 0), b, 1) & np.array([[p == ink for p in r] for r in px]) & fa
    floor = np.nonzero(f[..., 3] == 255)[0].max() if (f[..., 3] == 255).any() else C; veil = 255 if T is None else int(np.median(f[..., 3][fa]))
    if d['hem'] and t[0] & 3 == 0 and T is None and tag[0] not in ('Roll', 'Swim'):   # the hem of the robe, and the skirt of the Maga a little wider
        robe = {rgb(c) for c in WIZ}; rows = [yy for yy in range(C) if sum(p in robe for p in px[yy]) >= 3]; lit, sha = (rgb(v) for v in d['hem'])
        if rows and rows[-1] > y + s.d['shell'][1] - s.d['top'] + 4:
            yy = rows[-1]; run = [xx for xx in range(C) if px[yy][xx] in robe]
            if d.get('wide'):
                for e, k in ((run[0] - 1, -1), (run[-1] + 1, 1)):
                    if px[yy][e] == ink and fa[yy, e] and not fa[yy, e + k] and not front[yy, e]: out[yy, e + k] = (*rgb(K), 255); run.append(e)
            for xx in run: out[yy, xx] = (*(lit if (xx - x) % 3 else sha), 255)
    for p, q in np.argwhere(new[..., 3] > 0):
        yy, xx = y + p, x + q
        if 0 <= yy < C and 0 <= xx < C and yy <= floor and not front[yy, xx]: out[yy, xx] = (*to(new[p, q, :3]), veil)
    return out, sc, tinted


def frames(name):
    s = fig(name); C = s.C; uniq, jobs, where = {}, [], []
    for c in s.meta['clips']:
        a = np.array(Image.open(os.path.join(s.dir, c['file'])).convert('RGBA')); a[a[..., 3] == 0] = 0
        for i in range(a.shape[1] // C):
            f = a[:, i * C:i * C + C]; k = f.tobytes(); flip = False
            if k not in uniq and f[:, ::-1].tobytes() in uniq: k = f[:, ::-1].tobytes(); flip = True
            if k not in uniq: uniq[k] = len(jobs); jobs.append((name, f, (c['name'], c['dir'], i)))
            where.append((c, i, uniq[k], flip))
    return s, jobs, where


def main(name, look):
    s, jobs, where = frames(name); C = s.C
    with Pool(4) as p: res = p.map(paint, jobs, 4)
    bad = [(j[2], round(r[1], 2)) for j, r in zip(jobs, res) if r[1] < .6 and j[2][0] != 'Roll']; print(name, len(jobs), 'fotogramas, dudosos', len(bad), ' '.join(f"{a}-{b[0]}{i}:{v}" for (a, b, i), v in bad))
    if look:
        W = 18; m = 14 if C == 96 else 8; n = C - 2 * m; o = Image.new('RGBA', (W * n * 1, -(-len(jobs) // W) * (C // 2 + 8) * 1), (92, 116, 84, 255))
        print({j[2][0]: i for i, j in reversed(list(enumerate(jobs)))})
        for i, r in enumerate(res): o.alpha_composite(Image.fromarray(r[0][C // 3 - 6:C // 3 + C // 2 + 2, m:C - m]), (i % W * n, i // W * (C // 2 + 8)))
        o.resize((o.width * 2, o.height * 2), 0).save(look); return
    out = os.path.join(HERE, 'figuras', name); sheets = {}
    for c, i, u, flip in where: sheets.setdefault(c['file'], np.zeros((C, c['size'][0], 4), np.uint8))[:, i * C:i * C + C] = res[u][0][:, ::-1] if flip else res[u][0]
    import real_roll as rr                                                # the tumble is made anew from his crouch
    for c in s.meta['clips']:
        if c['name'] != 'Roll': continue
        p = os.path.join(out, c['file'].replace(s.src, name)); os.makedirs(os.path.dirname(p), exist_ok=True); a = rr.original(os.path.join(s.dir, c['file'])).copy(); a[a[..., 3] == 0] = 0; a[:, :C] = paint((name, a[:, :C], ('Idle', c['dir'], 0)))[0]
        keep = rr.original; rr.original = lambda _: a
        try: assert rr.reroll(p, s.meta['pivot'][1], c.get('seq'))
        finally: rr.original = keep
        sheets[c['file']] = np.array(Image.open(p).convert('RGBA'))
    cells, order, lines = {}, [], []
    for c in s.meta['clips']:
        a = sheets[c['file']]; p = os.path.join(out, c['file'].replace(s.src, name)); os.makedirs(os.path.dirname(p), exist_ok=True); Image.fromarray(a).save(p)
        for i in range(a.shape[1] // C):
            g = a[:, i * C:i * C + C]; k = g.tobytes()
            if k not in cells: cells[k] = len(order); order.append(g)
            lines.append(f"{os.path.basename(c['file'])[len(s.src) + 1:-4]}_{i} {cells[k]}")
    open(os.path.join(out, name + '_animations.json'), 'w', encoding='utf-8').write(json.dumps(s.meta).replace(s.src, name))
    W = 20; at = np.zeros((-(-len(order) // W) * C, W * C, 4), np.uint8)
    for i, g in enumerate(order): at[i // W * C:i // W * C + C, i % W * C:i % W * C + C] = g
    b = os.path.join(RES, name + '.bytes'); Image.fromarray(at).save(b, format='PNG', optimize=True); open(os.path.join(RES, name + '_map.txt'), 'w', newline='\n').write('\n'.join(lines) + '\n'); print(len(order), 'celdas', at.shape, os.path.getsize(b) // 1024, 'KB')


if __name__ == '__main__':
    a = sys.argv[1:]; look = a and a[0] == '--ver'
    for n in (a[1:] if look else a) or SPEC: main(n, 'G:/Temp/claude/s/321058835608/scratchpad/' + n + '.png' if look else None)
