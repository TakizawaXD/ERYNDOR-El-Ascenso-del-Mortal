"""The Samurai redrawn (2026-12-27): he was the soldier dyed red, pointed helmet and quiver included. Now a kabuto with golden horns and a laced
neck guard, square shoulder plates and a lamellar chest, in the same red and black. Painted over every sheet of KnightSamurai (same size and
frames, so clips and slices stay valid): the head is found in each frame and the new one is laid with the same transform.
  python samurai.py [Katana ...]     originals: Backups/antes_samurai_2026-12-27 (every run starts from them)"""
import glob, os, shutil, sys
from collections import Counter
from multiprocessing import Pool
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '..', '..')); CH = os.path.join(ROOT, 'Assets', 'Art', 'Characters')
BAK = os.path.join(ROOT, 'Backups', 'antes_samurai_2026-12-27')
rgb = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
INK = {'K': '000000', 'k': '24242e', 'm': '3a3a48', 'R': 'c83a2a', 'r': '9a2020', 'd': '6a1418', 'D': '3a0e12', 'G': 'f0c060', 'g': 'b07c28', 'w': 'e9e2d8', 's': 'd2493a', 'Q': '7b4e16', 'q': '8d6534'}
Y0, X0, H, W = 31, 23, 18, 16                                     # the template: rows 31..48, columns 23..38 of the standing frame
# '.' nothing, '=' as it was
ART = {'Down': """
. . K K . . . . . . . . . K K .
. K G K . . . . . . . . . K G K
. K G K . . . . . . . . . K G K
. K G G K . . K K K . . K G G K
. . K G G K K k m k K K G G K .
. . . K G G k k m k k G G K . .
. . . K k G G g G g G G k K . .
. . K k k m G G D G G m k k K .
. . K r R r K g G g K r R r K .
. K R r R r R r R r R r R r R K
. K r R K = = = = = = = K R r K
. K R r K = = = = = = = K r R K
. K k k K = = = = = = = K k k K
. . K K K = = = = = = = K K K .
. . = R R K k k m k k K R R = =
. . = k d K R r R r R K d k = =
. . = R R K k k m k k K R R = =
. . = k d K G G g G G K d k = =""",
'Up': """
. . K K . . . . . . . . . K K .
. K G K . . . . . . . . . K G K
. K G K . . . . . . . . . K G K
. K G G K . . K K K . . K G G K
. . K G G K K k m k K K G G K .
. . . K G K k k m k k K G K . .
. K K K K k k k m k k k K K . .
K w s K k k k k m k k k k k K .
K s w w K r R r g R r R r R K .
. K w s w K R r R r R r R r R K
. K K w K Q K k k k k k k k k K
. K R K Q q Q K R r R r R r R K
. K k k K Q q Q K k k k k k k K
. . K K K K Q q Q K K K K K K .
. . = R R K k Q q Q K R R = = =
. . = k d K R r Q q Q K d k = =
. . = R R K k k m Q K K R R = =
. . = k d K G G g G G K d k = =""",
'Right': """
. . . . . . . . . . . . . . K K
. . . . . . . . . . . . . K G K
. . . . . . K K K K K . . K G K
. . . . . K k k m m k K K G G K
. . . . K k k k k m m k G G K .
. . . K k k k k k k k k G g K .
. . . K k k k k k k k G g G K .
. . . K g G g G g G g G g K . .
. . . K r R r R r R r R r K . .
. . . K r R r R r R r R R r K .
. . = = K R r D = = = K K K . .
. = = = K r K = = = = = K . . .
= = = = K k K = = = = = = = . .
= = = = = K D = = = = = = = . .
= = = = = = k = = = = = = = . .
. . . = K R R K k m k = = = = .
. . K = k R K K R r R = = = = .
. K k K R d K g g G G = = = = ."""}
ART = {v: [r.split() for r in a.strip('\n').split('\n')] for v, a in ART.items()}
for v, a in ART.items(): assert len(a) == H and all(len(r) == W for r in a), (v, [len(r) for r in a])
LUM = np.array([.3, .59, .11])


def kept(p):
    b = os.path.join(BAK, os.path.relpath(p, ROOT))
    if not os.path.exists(b): os.makedirs(os.path.dirname(b), exist_ok=True); shutil.copy2(p, b)
    return b


RECTA = os.path.join(ROOT, 'Backups', 'samurai_katana_recta')
def source(p):
    b = kept(p); k = os.path.join(RECTA, os.path.basename(p)); return k if os.path.exists(k) else b      # his straight katana (katana_recta.py)


class View:
    def __init__(self, v):
        im = np.array(Image.open(source(os.path.join(CH, 'WeaponSets', 'KnightSamurai', 'Katana', 'Idle', f'KnightSamurai_Katana_Idle_{v}.png'))).convert('RGBA'))
        p = im[Y0:Y0 + H, X0:X0 + W]; on = p[..., 3] > 0; self.col = sorted({tuple(c[:3]) for c in p[on].tolist()}); self.idx = np.full((H, W), -1)
        for i, c in enumerate(self.col): self.idx[np.all(p[..., :3] == c, -1) & on] = i
        self.art = ART[v]; self.head = np.zeros((H, W), bool); self.head[3:13, 4 if v == 'Right' else 2:15] = True; self.head &= self.idx >= 0


V = {v: View(v) for v in ART}


def warp(o, h, w, py=0., px=0.):
    ys = np.minimum(H - 1, ((np.arange(h) + py) * H / h).astype(int)); xs = np.minimum(W - 1, ((np.arange(w) + px) * W / w).astype(int)); gy, gx = np.meshgrid(ys, xs, indexing='ij')
    if o & 4: gy, gx = gy[:, ::-1], gx[:, ::-1]
    return np.rot90(gy, o & 3), np.rot90(gx, o & 3)


def fit(f, vw, tries):
    n = f.shape[0]; key = np.where(f[..., 3] > 0, (f[..., 0].astype(int) << 16) | (f[..., 1].astype(int) << 8) | f[..., 2], -1); P = 20; pad = np.pad(key, P, constant_values=-1)
    ys, xs = np.nonzero(key >= 0)
    if len(ys) < 20: return (-1, tries[0], Y0, X0)
    u = np.unique(pad); lab = np.searchsorted(u, pad); empty = int(np.searchsorted(u, -1)); nu = len(u); C = len(vw.col)
    home = np.array([int(np.searchsorted(u, k)) if k in u else -9 for k in ((c[0] << 16) | (c[1] << 8) | c[2] for c in vw.col)]); best = (-1,)
    for t in tries:
        gy, gx = warp(*t); sh = vw.head[gy, gx]; idx = vw.idx[gy, gx]; sy, sx = np.nonzero(sh); si = idx[sy, sx]; hh, ww = gy.shape; hs = home[si]
        y0, y1 = max(0, ys.min() + P - 6), min(ys.max() + P, n + 2 * P - hh); x0, x1 = max(0, xs.min() + P - 6), min(xs.max() + P, n + 2 * P - ww)
        for y in range(y0, y1):
            for x in range(x0, x1):
                v = lab[y + sy, x + sx]; e = (v == hs).mean()
                if e > .5: s = e + .15
                elif nu < 60 or len(f) and best[0] < .5:
                    same = np.bincount(si * nu + v, minlength=C * nu).reshape(C, nu); same[:, empty] = 0; s = same.max(1).sum() / len(si) * .97
                else: continue
                if s > best[0] + 1e-9: best = (s, t, y - P, x - P)
    return best


BASE = [(0, H, W)]
ODD = [(o, h, w, py) for o in (0, 4) for h in (13, 14, 15, 16, 17, 18, 19) for w in (15, 16, 17, 18) for py in (0, .5)]
LAID = [(o, h, w, .5, .5) for o in (1, 2, 3, 5, 6, 7) for h in (16, 18) for w in (14, 16)]


def paint(f, view, name=''):
    vw = V[view]; n = f.shape[0]; best = fit(f, vw, BASE)
    if best[0] < .85: b = fit(f, vw, [(4, H, W)]); best = b if b[0] > best[0] + .08 else best
    if best[0] < .85: b = fit(f, vw, ODD); best = b if b[0] > best[0] + .03 else best
    if best[0] < .75 and name in ('Death', 'Defeat', 'Knockback', 'Sleep', 'Fall', 'combo'): b = fit(f, vw, LAID); best = b if b[0] > best[0] + .03 else best
    s, t, y, x = best
    if s < .42: return f.copy(), s
    gy, gx = warp(*t); mp = {}; h, w = gy.shape
    for i in range(len(vw.col)):
        yy, xx = np.nonzero(vw.head[gy, gx] & (vw.idx[gy, gx] == i)); vals = [tuple(int(k) for k in f[y + p, x + q]) for p, q in zip(yy, xx) if 0 <= y + p < n and 0 <= x + q < n and f[y + p, x + q, 3]]
        if vals: mp[i] = Counter(vals).most_common(1)[0][0]
    T = None
    if sum(mp[i][:3] != vw.col[i] for i in mp) > len(mp) // 2: T = np.array(sorted((LUM @ np.array(vw.col[i]), *mp[i][:3]) for i in mp), float)
    alpha = Counter(c[3] for c in mp.values()).most_common(1)[0][0] if mp else 255
    def to(c):
        c = rgb(c) if isinstance(c, str) else c
        if T is None: return c
        l = LUM @ np.array(c); return tuple(int(np.interp(l, T[:, 0], T[:, k])) for k in (1, 2, 3))
    want = {i: (mp[i] if T is not None and i in mp else (*to(c), alpha)) for i, c in enumerate(vw.col)}
    semi = np.argwhere((f[..., 3] > 0) & (f[..., 3] < 255)); glow = semi if len(semi) > 150 and alpha == 255 else None
    steel = (f[..., 3] > 0) & np.isin((f[..., 0].astype(int) << 16) | (f[..., 1].astype(int) << 8) | f[..., 2], [int(c, 16) for c in ('e8f1f4', 'c9d5d9', 'a9c1c9', 'f6cf5a')])
    out = f.copy(); near = np.zeros((n, n), bool); straps = {to(a): to('24242e') for a in ('7b4e16', '8d6534')}
    for p in range(h):
        for q in range(w):
            yy, xx = y + p, x + q
            if not (0 <= yy < n and 0 <= xx < n): continue
            a, b = gy[p, q], gx[p, q]; i, k = vw.idx[a, b], vw.art[a][b]; c = f[yy, xx]; near[max(0, yy - 1):yy + 2, max(0, xx - 1):xx + 2] |= a < 15
            if k == '=':
                if a > 13 and tuple(int(v) for v in c[:3]) in straps and c[3] and b > 5: out[yy, xx, :3] = straps[tuple(int(v) for v in c[:3])]
                continue
            clear = c[3] == 0 or (glow is not None and c[3] < 255); own = i >= 0 and all(abs(int(c[j]) - want[i][j]) < 9 for j in range(4))
            if k == '.' and steel[max(0, yy - 1):yy + 2, max(0, xx - 1):xx + 2].any(): continue           # the blade in front of him stays whole
            if k == '.':
                if own and i >= 0: g = glow[np.argmin(((glow - (yy, xx)) ** 2).sum(1))] if glow is not None else None; out[yy, xx] = 0 if g is None else f[g[0], g[1]]
            elif own or (i < 0 and clear): out[yy, xx] = (*to(INK[k]), alpha)
            elif a > 13 and b > 5 and tuple(int(v) for v in c[:3]) in straps: out[yy, xx, :3] = straps[tuple(int(v) for v in c[:3])]
    lone(out, near, f); return out, s


FEATHERS = (rgb('c9c0be'), rgb('b19e9a'))
def lone(out, near, f):
    for c, d in zip(FEATHERS, ('e9e2d8', 'd2493a')): out[np.all(out[..., :3] == c, -1) & near, :3] = rgb(d)          # his arrows: white and red feathers
    for _ in range(2):
        m = np.pad(out[..., 3] > 0, 1); k = sum(np.roll(np.roll(m, i, 0), j, 1) for i in (-1, 0, 1) for j in (-1, 0, 1) if i or j); bad = (m & (k <= 1))[1:-1, 1:-1] & near & (out[..., 3] > 0); out[bad] = 0


def sheet(p):
    base = os.path.basename(p)[:-4]; view = base.rsplit('_', 1)[1]; name = base.split('_')[-2]; left = view == 'Left'; v = 'Right' if left else view
    if name == 'Roll': return roll(p, v, left)
    a = np.array(Image.open(source(p)).convert('RGBA')); a[a[..., 3] == 0] = 0; o = a.copy(); low = []
    for i in range(a.shape[1] // 64):
        f = a[:, i * 64:i * 64 + 64]; k = (v, f.tobytes(), left)
        if k not in CACHE:
            g, s = paint(f[:, ::-1] if left else f, v, name)
            if s < .7:                                             # some frames (falls, charges) are drawn from another side
                for v2 in V:
                    if v2 != v:
                        g2, s2 = paint(f[:, ::-1] if left else f, v2, name)
                        if s2 > s + .05: g, s = g2, s2
            CACHE[k] = g[:, ::-1] if left else g
            if s < .7: low.append(f'{base}#{i}:{s:.2f}')
        o[:, i * 64:i * 64 + 64] = CACHE[k]
    Image.fromarray(o).save(p, optimize=True); return low
CACHE = {}


def roll(p, v, left):
    import real_roll as rr
    b = os.path.join(rr.BAK, os.path.relpath(p, ROOT)); src = np.array(Image.open(source(p) if '_Katana_' in p or not os.path.exists(b) else b).convert('RGBA')); source(p); src[src[..., 3] == 0] = 0
    f = src[:, :64]; g, s = paint(f[:, ::-1] if left else f, v); src[:, :64] = g[:, ::-1] if left else g; keep = rr.original; rr.original = lambda _: src
    try: rr.reroll(p, .1875, None)
    finally: rr.original = keep
    return [f'{os.path.basename(p)}:{s:.2f}'] if s < .7 else []


def files(which): return sorted(q for k in which for q in glob.glob(os.path.join(CH, *(('KnightSamurai',) if k == 'base' else ('WeaponSets', 'KnightSamurai', k)), '*', '*.png')))


if __name__ == '__main__':
    which = sys.argv[1:] or ['base'] + sorted(d for d in os.listdir(os.path.join(CH, 'WeaponSets', 'KnightSamurai')) if '.' not in d); fs = files(which)
    with Pool(4) as pool: low = [x for r in pool.imap_unordered(sheet, fs, 4) for x in r]
    print(len(fs), 'hojas; dudosas', len(low)); print(' '.join(sorted(low)[:60]))
