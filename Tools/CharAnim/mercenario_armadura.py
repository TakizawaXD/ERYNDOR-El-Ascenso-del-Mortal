"""Figures of the player alone (2026-12-27): the berserker of the axe, the archmage and the sorceress. Guards, villagers and lords keep
HeroAxeKnight and HeroWizard. The head is found in every frame and the new one is painted there with the same flip, turn or squash.
  python figuras.py [HeroBerserker HeroArchmage HeroSorceress]  ->  figuras/<name>/ (sheets, for combos.py) and Resources/Skins/<name>.bytes + _map.txt
  python figuras.py --ver HeroBerserker   ->  only a picture to look at"""
import json, os, sys
from collections import Counter
from multiprocessing import Pool
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
CH = os.path.join(ROOT, 'Assets', 'Art', 'Characters'); RES = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'Skins')
rgb = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)); LUM = np.array([.3, .59, .11]); K = '1f1a1a'

AXE = """
. . K K . . . . . . . . . . .
. K O o K . . . . . K K . . .
. K O O K . . . . K O K . . .
. K o O K K K K K K O K . . .
. . K o O K I I i K o K . . .
. . . K K I I i i j K K . . .
. . . K I I i i i j j K . . .
. . K g G G G y G G G g K . .
. . K q r s K K S S K K . . .
. . K q r s W B S S B K . . .
. . K q R P s S S S P K . . .
. . K q R r r s S r r K . . .
. . K q R R R r r r R K . . .
. . . K q R R R R R q K . . .
. . . K q R r R R r K . . . .
. . . . K q R R q K . . . . .
. . . . . K y y K . . . . . .
. . . . . K R q K . . . . . .
. . . . . . K K . . . . . . ."""
AXE_T = """
. K K v w w w w w w w v K K .
K v w W w W w w W w W w w v K
K v w W W v i I I i v W w v K
K K v w v K i I I i K v v K K
. K s S K j j i I i j K K . .
. K s S K g G G G G g K . . .
. K g G K j i i I i j K . . .
. K s S K g G y y G g K . . .
. . K K K 3 4 3 4 3 4 K . . ."""
MAGO = """
. . . K K K . . . . . . . . .
. . K N M M K K . . . . . . .
. . K N K K M M K . . . . . .
. K T K . . K M L K . . . . .
. . K . . . K N M L K . . . .
. . . . . K N N M L L K . . .
. . . . . K N M M L L K . . .
. . . . K g G G T G G g K . .
. K K K N N M M M L L L K K .
K N N M M M M L L L L L L L K
. K K N N N N M M M M M K K .
. . K v w s K K S S K K . . .
. . K v w s W E S S E K . . .
. . K v W w w S S w w K . . .
. . K w W W W W W W W K . . .
. . . K w W W W W W K . . . .
. . . K v W W W W w K . . . .
. . . . K v W W w K . . . . .
. . . . . K v w K . . . . . .
. . . . . . K K . . . . . . ."""
MAGO_T = """
. . . K G g g g g g G K . . .
. . K G N M M M M M N G K . .
. K N M M M M L L M M M N K .
. K N M K N M M L L M K N K .
. K N M K N M M L L M K K . .
. K N M K g G G C G g K . . .
. K G G K N M G G L M K . . .
. K S s K N M G G L M K . . .
. . K K K N M G G L M K . . .
. . . K N N M G G L L K . . .
. . . K N M M G G L L K . . .
. . . K N M M G G L L K . . ."""
MAGA = """
. . . . . . . . . . . . . . .
. . K K K . . . . . . . . . .
. K G M M K K . . . . . . . .
. . K K N M M K K . . . . . .
. . . . K N M M L K . . . . .
. . . . K N M M L L K . . . .
. . . K N N M M L L K . . . .
. . . K g G G G T G G K . . .
. K K N N M M M L L L L K K .
K N N M M M M L L L L L L L K
. K K N N N M M M M M N K K .
. K q o O O O s S O O K . . .
. K q o O s K K S S K K . . .
. K q o O s W E S S E K . . .
. K q o O O c S S S c K . . .
. K q o O O K S m S K . . . .
. K q o O K . . . . . . . . .
. K q o O K . . . . . . . . .
. K q o K . . . . . . . . . .
. . K K . . . . . . . . . . ."""
MAGA_T = """
. . . K G N M S S M G K . . .
. . K G N M M M M M M G K . .
. . K N M M M M M L M M K . .
. K N M K N M M L L K M K . .
. K N M K N M M L K K K . . .
. K G G K g G T G K . . . . .
. K S s K G g K G K . . . . .
. . K K K N M M L L K . . . .
. . . K N N M M L L K . . . .
. . . K N M M M L L L K . . .
. . . K N M M M L L L K . . .
. . K N N M M M L L L L K . ."""
MERC = """
. . . . . K K . K K . K . . .
. . . K K h H K h H K H K . .
. . K H h H H h H H h H K . .
. K H h H H h H H h H H h K .
. . K H H h H H h H H H H K .
. . K R q q R R R R R R R K .
. K K r R R R R R R R R r K .
K R r K H H s K K S S K K . .
K r K K H s s W E S S E K . .
. K . . K s S S S S p S K . .
. . . . K b s S S S p b K . .
. . . . . K b s m m b K . . ."""
MERC_T = """
. . K K K r R R R R R r K . .
. K I I i K R q R R r K K K .
K I I I i j K r r r K i I i K
K i I i j K i I I I i K i j K
. K K K K j i I I I i j K K .
. K l M K j i I I i i j K . .
. K l M K j j i i i j K . . .
. K i I K g G G y G g K . . .
. K j i K 3 4 4 3 P P K . . .
. . K K K 3 4 4 3 g P K . . ."""
LEGS = {   # two firm legs, the stride, the passing step
'S': """
. . . . K t T K t T K . . . .
. . . . K t T K t T K . . . .
. . . . K b B K b B K . . . .
. . . . K b B K b B B K . . .
. . . . K K K K K K K K . . .""",
'A': """
. . . . K t T T t T K . . . .
. . . K t T K K t T T K . . .
. . K b B K . . K b B K . . .
. . K b B B K . K b B B K . .
. . K K K K K . K K K K K . .""",
'P': """
. . . . K t T T T K . . . . .
. . . . . K t T T K . . . . .
. . . . K b b B K . . . . . .
. . . . K b K b B B K . . . .
. . . . K K K K K K K . . . ."""}
HEM = {
'S': """
. . K g G G G G G G G G K . .
. . . K K b B K K b B K . . .""",
'A': """
. . K g G G G G G G G G g K .
. . K b B K K K K K b B K . .""",
'P': """
. . K g G G G G G G G G K . .
. . . . K K b B B K K . . . ."""}
grid = lambda s: [r.split() for r in s.strip('\n').split('\n')]

SPEC = {
    'HeroBerserker': dict(src='HeroAxeKnight', torso=AXE_T, legs=LEGS, neck=11, lift=2, sleeve='sS', draw=AXE, top=62, left=40, shell=(66, 74, 41, 52), weapon=['4c3029', '5e433d', 'eaf1f4'],
        ink={'K': K, 'O': 'efe3c4', 'o': 'b79b6c', 'I': 'c2ccd2', 'i': '7d8c96', 'j': '4a5863', 'G': 'e0ab45', 'g': '9a6a26', 'y': 'ffe08a', 'S': 'edc0a4', 's': 'bd8268', 'W': 'f6f1ea', 'B': '2f8fd0',
             'P': 'c22f35', 'R': 'e0662c', 'r': 'b5441f', 'q': '7a2a1a', 'w': '9a8f86', 'v': '5a504c', '3': '5a3626', '4': '8a5638', 't': '3a2430', 'T': '5e3a44', 'b': '4a2e20', 'B': '7d5234'},
        body={'425c6b': '5a3626', '607581': 'bd8268', '6f828d': 'cf9a7c', '9badb7': 'edc0a4', 'c5d0d5': 'f6d4bc', '7f909a': 'cf9a7c', '5b6d77': '8a5638', '274353': '9a6a26', '3c5c6e': 'e0ab45', '283833': '3a2430', '466058': '6e2f36', '1c2b2d': '2a1a24'},
        rest={'425c6b': '3a434e', '607581': '596674', '6f828d': '7a8896', '7f909a': '8c9aa8'}, handle={'4c3029': '5a2a20', '5e433d': '8a4028'}, hem=None),
    'HeroArchmage': dict(src='HeroWizard', torso=MAGO_T, legs=HEM, neck=14, lift=1, sleeve='NM', draw=MAGO, top=29, left=22, shell=(33, 42, 24, 34), weapon=['ce894f', 'ddb75f', 'edcf8b', '49678d', '6988ae', 'a5d5d3', '90c0ce', '5c7a9f'],
        ink={'K': K, 'N': '262a66', 'M': '3a48a0', 'L': '5a78d8', 'G': 'f0c24a', 'g': 'a8742a', 'T': 'fff4b8', 'W': 'f6f3ee', 'w': 'c6c4d2', 'v': '8c8aa2', 'S': 'f2d2c0', 's': 'c9947e', 'E': '2fd0e8', 'C': '2fd0e8', 'b': '3a2a24', 'B': '6b4a34'},
        body={'473c9a': '262a66', '414ea1': '3a48a0', '5562b7': '4a62c0', '5e79be': '5a78d8', 'bcafae': 'a8742a', 'efe8e7': 'f0c24a', 'c9c2c1': 'f0c24a', 'd7594c': '2fd0e8', 'b7a88e': '8c8aa2', 'beb49f': 'c6c4d2', 'b7a18e': '8c8aa2', 'd0c7b5': 'f6f3ee', 'ffffff': 'f6f3ee',
              '5e791c': '1a7f9a', '8eaa48': '2fd0e8', 'f2dad2': 'f2d2c0', 'e0b3a5': 'c9947e', 'edbeb6': 'e0b09c'}, rest={}, handle={}, hem=('f0c24a', 'a8742a')),
    'HeroSorceress': dict(src='HeroWizard', torso=MAGA_T, legs=HEM, neck=15, lift=1, sleeve='NM', draw=MAGA, top=28, left=22, shell=(33, 42, 24, 34), weapon=['ce894f', 'ddb75f', 'edcf8b', '49678d', '6988ae', 'a5d5d3', '90c0ce', '5c7a9f'],
        ink={'K': K, 'N': '4a1c66', 'M': '7a30a0', 'L': 'b45cd8', 'G': 'f4cc5c', 'g': 'b07c28', 'T': 'fff4b8', 'O': 'f49a52', 'o': 'd0602e', 'q': '8c3420', 'S': 'fbe0d4', 's': 'dca592', 'W': 'ffffff', 'E': '2fae62', 'c': 'f4a8a0', 'm': 'c2485a', 'b': '4a2030', 'B': '8a3a5a'},
        body={'473c9a': '4a1c66', '414ea1': '7a30a0', '5562b7': '9444bc', '5e79be': 'b45cd8', 'bcafae': 'dca592', 'efe8e7': 'fbe0d4', 'c9c2c1': 'fbe0d4', 'd7594c': 'f4cc5c', 'b7a88e': '8c3420', 'beb49f': 'd0602e', 'b7a18e': '8c3420', 'd0c7b5': 'f49a52',
              '5e791c': '1d7a44', '8eaa48': '2fae62', 'f2dad2': 'fbe0d4', 'e0b3a5': 'dca592', 'edbeb6': 'f4b8a8'}, rest={'49678d': '8a2f8f', '6988ae': 'c04cc0', '5c7a9f': 'a83aa8', 'a5d5d3': 'ffd0ff', '90c0ce': 'f08af0'}, handle={}, hem=('f4cc5c', 'b07c28')),
    'HeroMercenary': dict(src='HeroSoldier', torso=MERC_T, legs=LEGS, neck=12, lift=2, sleeve='ij', draw=MERC, top=32, left=24, shell=(34, 44, 29, 39), weapon=[],
        ink={'K': K, 'H': '4a2c1c', 'h': '7a4c2a', 'R': 'b3262e', 'r': '7c1822', 'q': 'e0574f', 'S': 'f2dad2', 's': 'c99a86', 'b': '8a6456', 'W': 'ffffff', 'E': '4a2f10', 'p': 'c0605a', 'm': '8a4a40', 'I': 'c8d2d8', 'i': '8a99a3', 'j': '4e5c68',
             'l': '5c3d26', 'M': '85603a', '3': '4a3020', '4': '7a5232', 'G': 'c08a34', 'g': '7d5520', 'y': 'ffe08a', 'P': 'e8c060', 't': '2e2a34', 'T': '4a4452', 'B': '7d5234'},
        body={'672020': '7c1822', '8f3838': 'b3262e', '425c6b': '4e5c68', '607581': '8a99a3', '9badb7': 'c8d2d8', 'c5d0d5': 'e2e8ec', '6f828d': '8a99a3', '7f909a': 'a9b6be'}, rest={}, handle={}, hem=None),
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


def bent(job):
    name, f, tag = job[:3]; s = fig(name); d = s.d; f = f.copy(); f[f[..., 3] == 0] = 0; C = s.C
    if not f[..., 3].any(): return f, 1., False
    sc, t, y, x, tinted = place(s, f, tag)
    best = (sc, t, y, x); new, ref, sh = s.warp(t); h, w = sh.shape; T = None
    pal = Counter(tuple(p[:3]) for p in f[f[..., 3] > 0]); own = sum(n for c, n in pal.items() if c in s.known) / sum(pal.values())
    if tinted:                                                            # how light became light in this frame
        a = []
        for p, q in zip(*np.nonzero(sh)):
            yy, xx = y + p, x + q
            if 0 <= yy < C and 0 <= xx < C and f[yy, xx, 3]: a.append((ref[p, q, :3] @ LUM, *f[yy, xx, :3]))
        a = np.array(sorted(a), float); keys = np.unique(a[:, 0]); T = np.array([(k, *np.median(a[a[:, 0] == k][:, 1:], 0)) for k in keys])
    def to(c):
        c = rgb(c) if isinstance(c, str) else tuple(int(v) for v in c)
        if T is None: return c
        l = LUM @ np.array(c); return tuple(int(np.interp(l, T[:, 0], T[:, k])) for k in (1, 2, 3))
    near = lambda c, S, e=26: any(sum(abs(a - b) for a, b in zip(c, q)) < e for q in S)
    wpn = {to(c) for c in s.wp}; body = {to(c): to(v) for c, v in d['body'].items()}; rest = {to(c): to(v) for c, v in d['rest'].items()}; hand = {to(c): to(v) for c, v in d['handle'].items()}; ink = to(K)
    out = f.copy(); floor = np.nonzero(f[..., 3])[0].max(); front = np.zeros((C, C), bool); fa = f[..., 3] > 0
    for yy, xx in zip(*np.nonzero(fa)):
        c = tuple(int(v) for v in f[yy, xx, :3])
        if f[yy, xx, 3] < 255 and T is None: continue
        if c in wpn or (c not in body and c != ink and c not in s.known and T is None): front[yy, xx] = True
    # the outline of the weapon goes with it
    grown = front.copy()
    for a, b in ((0, 1), (1, 0), (0, -1), (-1, 0)): grown |= np.roll(np.roll(front, a, 0), b, 1)
    dark = fa & (np.abs(f[..., :3].astype(int) - ink).sum(-1) < 12); front |= grown & dark
    done = np.zeros((C, C), bool); shell = np.zeros((C, C), bool)
    for p, q in zip(*np.nonzero(sh)):
        yy, xx = y + p, x + q
        if 0 <= yy < C and 0 <= xx < C: shell[yy, xx] = True
    big = shell.copy()
    for a in (-1, 0, 1):
        for b in (-1, 0, 1): big |= np.roll(np.roll(shell, a, 0), b, 1)
    glow = np.argwhere(fa & (f[..., 3] < 255)); glow = glow if len(glow) > 150 else None
    neck = np.zeros((C, C), bool)                                        # what is under the head is not head
    cy, cx = np.argwhere(shell).mean(0) if shell.any() else (0, 0); legs = np.argwhere(fa & ~shell)
    for yy, xx in np.argwhere(big & fa):
        if front[yy, xx] and not shell[yy, xx]: continue
        if front[yy, xx] and tuple(int(v) for v in f[yy, xx, :3]) not in s.known and tuple(int(v) for v in f[yy, xx, :3]) != ink: continue
        if front[yy, xx]: continue
        if not shell[yy, xx] and (t[0] & 3 == 0 and yy > np.argwhere(shell)[:, 0].max()): continue
        done[yy, xx] = True
        if glow is None: out[yy, xx] = 0
        else: g = glow[np.argmin(((glow - (yy, xx)) ** 2).sum(1))]; out[yy, xx] = f[g[0], g[1]]
    # body and weapon in their colours
    by, bx = (y + h, x)
    for yy, xx in np.argwhere(fa & ~done):
        c = tuple(int(v) for v in f[yy, xx, :3]); inside = y - 1 <= yy < y + h + 6 and x - 1 <= xx < x + w - (2 if d['src'] == 'HeroAxeKnight' and not t[0] & 4 else 0) + 0 and (not (d['src'] == 'HeroAxeKnight' and t[0] & 4) or xx >= x + 2)
        table = body if (inside or not rest or d['src'] == 'HeroWizard') else rest
        n = hand.get(c) or table.get(c) or rest.get(c)
        if n: out[yy, xx, :3] = n
    if d['hem'] and t[0] & 3 == 0 and T is None:                          # gold hem at the foot of the robe
        lit, sha = (rgb(v) for v in d['hem']); robe = {rgb(d['body'][c]) for c in ('473c9a', '414ea1', '5562b7', '5e79be')}
        for xx in range(max(0, x), min(C, x + w)):
            col = np.nonzero(out[:, xx, 3])[0]; col = [v for v in col if tuple(out[v, xx, :3]) in robe]
            if col and col[-1] > y + s.d['shell'][1] - s.d['top'] + 4: out[col[-1], xx, :3] = lit if (xx - x) % 3 else sha
    veil = 255 if T is None or not (shell & fa).any() else int(np.median(f[..., 3][shell & fa]))
    for p, q in np.argwhere(new[..., 3] > 0):
        yy, xx = y + p, x + q
        if not (0 <= yy < C and 0 <= xx < C) or yy > floor or front[yy, xx]: continue
        out[yy, xx] = (*to(new[p, q, :3]), veil)
    m = np.pad(out[..., 3] > 0, 1); n = sum(np.roll(np.roll(m, i, 0), j, 1) for i in (-1, 0, 1) for j in (-1, 0, 1) if i or j); lone = (m & (n <= 1))[1:-1, 1:-1] & big; out[lone] = 0
    return out, sc, tinted


def tile(g, ink):
    a = np.zeros((len(g), 15, 4), np.uint8)
    for y, r in enumerate(g):
        assert len(r) == 15, r
        for x, k in enumerate(r):
            if k != '.': a[y, x] = (*rgb(ink[k]), 255)
    return a


ATTACK = ('Attack', 'HeavyAttack', 'SpecialAttack', 'ChargedAttack', 'ComboAttack', 'CriticalAttack')
def step(clip, i):
    """the leg he walks with in this frame"""
    return 'AAPPAAPP'[i % 8] if clip in ('Walk', 'Run', 'Push', 'Pull') else 'S'


def paint(job):
    """standing: head, a straight body on two firm legs, the arm that reaches the weapon; lying or tumbling: bent()"""
    name, f, tag = job[:3]; ph = step(tag[0], tag[2]); s = fig(name); d = s.d; f = f.copy(); f[f[..., 3] == 0] = 0; C = s.C
    if not f[..., 3].any(): return f, 1., False
    sc, t, y, x, tinted = place(s, f, tag)
    if t[0] & 4 and t[0] & 3 == 0:
        o, a, b = paint((name, f[:, ::-1].copy(), (tag[0], 'Right' if tag[1] == 'Left' else tag[1], tag[2]))); return o[:, ::-1], a, b
    fa = f[..., 3] > 0; h, w = s.h, s.w
    ref_feet = s.feet; low = np.zeros((C, C), bool); low[max(0, y + 10):, max(0, x + 3):x + 11] = True; low &= f[..., 3] == 255
    if not tinted: low &= np.array([[tuple(p) in s.known for p in q] for q in f[..., :3].tolist()])
    feet = np.nonzero(low)[0].max() + (0 if tinted else 1) if low.any() else 0; feet = min(feet, s.feet)
    # what is his body in the old drawing (all of it goes) and what is weapon or flash (it stays)
    new, ref, sh = s.warp((0, t[1])); box = np.zeros((C, C), bool); box[max(0, y + s.y0):feet + 1, max(0, x + s.x0):x + s.x1 + 1] = True
    down = s.feet - feet; crouch = (s.idle_feet - s.idle_y) - (feet - y)
    if t[0] & 3 or crouch > 5 or tag[0] in ('Roll', 'Sleep') and t[1] != 1 or sc < .3: return bent((name, f, tag))
    T = None
    if tinted:
        a = [(ref[p, q, :3] @ LUM, *f[y + p, x + q, :3]) for p, q in zip(*np.nonzero(sh)) if 0 <= y + p < C and 0 <= x + q < C and fa[y + p, x + q]]
        a = np.array(sorted(a), float); T = np.array([(k, *np.median(a[a[:, 0] == k][:, 1:], 0)) for k in np.unique(a[:, 0])])
    def to(c):
        c = rgb(c) if isinstance(c, str) else tuple(int(v) for v in c)
        if T is None: return c
        l = LUM @ np.array(c); return tuple(int(np.interp(l, T[:, 0], T[:, k])) for k in (1, 2, 3))
    wpn = {to(c) for c in s.wp}; ink = np.array(to(K)); col = f[..., :3].astype(int)
    isw = np.zeros((C, C), bool)
    for c in wpn: isw |= np.abs(col - c).sum(-1) < (1 if T is None else 10)
    isw &= fa; solid = fa & (f[..., 3] == 255); dark = solid & (np.abs(col - ink).sum(-1) < 14)
    keep = isw | (fa & ~box); mine = {to(c) for c in s.known}
    strange = np.array([[tuple(p) not in mine for p in r] for r in col.tolist()]) & solid & ~dark & (T is None); keep |= strange
    if d['src'] == 'HeroWizard' and T is None: keep &= isw | strange | (fa & (f[..., 3] < 255))
    if d['src'] == 'HeroAxeKnight' and tag[0] in ('Hurt', 'Knockback'): keep = np.zeros((C, C), bool); keep |= isw
    g = keep & ~dark
    for a, b in ((0, 1), (1, 0), (0, -1), (-1, 0)): keep |= np.roll(np.roll(g, a, 0), b, 1) & dark
    soft = fa & (f[..., 3] < 255); glow = np.argwhere(soft) if soft.sum() > 150 and T is None else None; keep &= ~soft | (T is not None)
    # crumbs of the old body outside its box
    from_scipy = keep.copy(); seen = np.zeros((C, C), bool)
    for p in np.argwhere(from_scipy):
        if seen[tuple(p)]: continue
        st, grp = [tuple(p)], []; seen[tuple(p)] = True
        while st:
            a, b = st.pop(); grp.append((a, b))
            for i in range(-1, 2):
                for j in range(-1, 2):
                    if 0 <= a + i < C and 0 <= b + j < C and from_scipy[a + i, b + j] and not seen[a + i, b + j]: seen[a + i, b + j] = True; st.append((a + i, b + j))
        if not any(isw[q] or strange[q] for q in grp) and (len(grp) < 12): 
            for q in grp: keep[q] = False
    out = np.zeros_like(f)
    if glow is not None:                                                 # the light around him, closed over the hole he leaves
        out[soft] = f[soft]
        for yy, xx in np.argwhere(fa & ~soft): q = glow[np.argmin(((glow - (yy, xx)) ** 2).sum(1))]; out[yy, xx] = f[q[0], q[1]]
    wl = np.zeros_like(f); wl[keep] = f[keep]
    for a, b in {**d['handle'], **d['rest']}.items():
        m = keep & (np.abs(col - to(a)).sum(-1) < 3); wl[m, :3] = to(b)
    wl = np.roll(wl, -d['lift'], 0); wl[C - d['lift']:] = 0
    far = np.argwhere(wl[..., 3] > 0); wide = len(far) and (np.abs(far[:, 1] - (x + 7)).max() > 17)
    if ph == 'S' and wide and tag[0].split('_')[0].rstrip('23') in ATTACK: ph = 'A'
    legs = tile(grid(d['legs'][ph]), d['ink']); torso = tile(grid(d['torso']), d['ink']); veil = 255 if T is None else int(np.median(f[..., 3][fa & box]))
    if crouch > 0: cut = min(crouch, 3 if len(legs) == 5 else 0); legs = np.concatenate([legs[cut // 2 + cut % 2:2], legs[2 + cut // 2:]]) if cut else legs; torso = torso[:len(torso) - (crouch - cut)] if crouch > cut else torso
    if crouch < 0: torso = np.concatenate([torso[:-1], np.repeat(torso[-1:], 1 - crouch, 0)])
    def lay(a, top, left):
        for p, q in np.argwhere(a[..., 3] > 0):
            yy, xx = top + p, left + q
            if 0 <= yy < C and 0 <= xx < C: out[yy, xx] = (*to(a[p, q, :3]), veil)
    ly = feet - len(legs) + 1; ty = ly - len(torso); hy = ty - d['neck']; lay(legs, ly, x); lay(torso, ty, x)
    # the hand on the weapon
    sx, sy = x + 11, ty + 3; hand = None; hc = {to(c) for c in (d['weapon'][:2] if d['weapon'] else [])}; grip = [tuple(p) for p in np.argwhere(wl[..., 3] == 255) if (not hc or tuple(int(v) for v in wl[p[0], p[1], :3]) in {to(d['handle'].get(c, c)) for c in d['weapon'][:3]})] if (wl[..., 3] == 255).any() else []
    if grip:
        gy, gx = min(grip, key=lambda p: (p[0] - (ty + 6)) ** 2 + (p[1] - (x + 13)) ** 2)
        if (gy - sy) ** 2 + (gx - sx) ** 2 < 15 ** 2: hand = (gy, gx)
    if hand is None: hand = (ty + 7, x + 12)
    gy, gx = hand; n = max(abs(gy - sy), abs(gx - sx), 1); arm = [(round(sy + (gy - sy) * i / n), round(sx + (gx - sx) * i / n)) for i in range(n + 1)]
    dot = lambda yy, xx, c: out.__setitem__((yy, xx), (*to(c), veil)) if 0 <= yy < C and 0 <= xx < C else None
    a, b = (d['ink'][k] for k in d['sleeve'])
    for yy, xx in arm:
        for i in range(-1, 3):
            for j in range(-1, 3): 
                if (i in (-1, 2)) + (j in (-1, 2)) < 2 and not (xx + j < x + 11 and yy + i > ty): dot(yy + i, xx + j, K)
    for yy, xx in arm:
        for i in (0, 1):
            for j in (0, 1): dot(yy + i, xx + j, b if i == 0 else a)
    lay(new, hy, x)
    if s.src == 'HeroSoldier' and not g.any(): lay(tile(grid(HILT), d['ink']), ty - 7, x - 3)
    m = wl[..., 3] > 0; out[m] = wl[m]
    for i in (0, 1):
        for j in (0, 1): dot(gy + i, gx + j, d['ink']['S'] if i == 0 else d['ink']['s'])
    return out, sc, tinted


HILT = """
K K . . . . . . . . . . . . .
K y K . . . . . . . . . . . .
. K l K K . . . . . . . . . .
. K K M G K . . . . . . . . .
. . K G K . . . . . . . . . .
. . . K I K . . . . . . . . .
. . . . K i K . . . . . . . ."""


def frames(name):
    s = fig(name); C = s.C; uniq, jobs, where = {}, [], []
    for c in s.meta['clips']:
        a = np.array(Image.open(os.path.join(s.dir, c['file'])).convert('RGBA')); a[a[..., 3] == 0] = 0
        for i in range(a.shape[1] // C):
            f = a[:, i * C:i * C + C]; u = step(c['name'], i); k = (u, f.tobytes()); flip = False
            if k not in uniq and (u, f[:, ::-1].tobytes()) in uniq: k = (u, f[:, ::-1].tobytes()); flip = True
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
