"""The Mercenario's own figure (2026-12-27): no knight's helmet nor plates. Tousled hair with a red bandana, stubble, red scarf, leather
jerkin and linen sleeves. It is painted over every frame of HeroSoldier (the city guards keep that one): the head is found in each
frame -moved, squashed, rolled or tinted- and the new one goes through the same transform.
  python mercenario.py   ->  Tools/CharAnim/mercenario/ (sheets, for combos.py) and Resources/Skins/HeroMercenary.bytes + _map.txt (game)"""
import json, os, sys
from collections import Counter
from multiprocessing import Pool
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
SRC = os.path.join(ROOT, 'Assets', 'Art', 'Characters', 'HeroSoldier'); OUT = os.path.join(HERE, 'mercenario'); RES = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'Skins')
rgb = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
K = '1f1a1a'
INK = {'#': K, 'H': '4a2c1c', 'h': '7a4c2a', 'R': 'b3262e', 'r': '7c1822', 'q': 'e0574f', 'B': '5b3a28', 'S': 'f2dad2', 's': 'c99a86', 'b': '2d0704'}
# rows 34..46, columns 25..39 of the first idle frame; '.' = nothing, '=' = as it was
HEAD = """
. . . . . . . . . . . . . . .
. . . . . . . # # . # . . . .
. . . . . . # h h # h # . . .
. . . . . # H h H h H H # . .
. . . . # H H H H H H h H # .
. . . . # R q q R R R R R # .
. . = = # r R R R R R R r # .
. = = = R r H S b b S S # . .
= = = = # R H = = = = = # . .
= = = = # r # = = = = = # . .
. = = = = = # B B S S B # . .
. . = = = = # # B B B # = # .
. . . = = = R R q R R r # . .""".strip('\n').split('\n')
Y0, X0 = 34, 25
HEAD = [r.split() for r in HEAD]
BODY = {'672020': '5c3d26', '8f3838': '85603a', '425c6b': '8d7557', '607581': 'b89f78', '9badb7': 'd8c49c', 'c5d0d5': 'eadbb8', '6f828d': 'b89f78', '7f909a': 'c9b28a',
        '7b4e16': '6b4420', '8d6534': '8d6534', '946835': 'c08a34', 'b78c61': 'e8c060', '431a0b': '33201a'}
HAIR = {'425c6b': '4a2c1c', '607581': '4a2c1c', '9badb7': '7a4c2a', 'c5d0d5': '7a4c2a', '6f828d': '4a2c1c', '7f909a': '7a4c2a'}
IDLE = np.array(Image.open(os.path.join(SRC, 'Idle', 'HeroSoldier_Idle_Right.png')).convert('RGBA'))[:, :64]
PATCH = IDLE[Y0:Y0 + 13, X0:X0 + 15].copy(); FULL = IDLE[34:52, 25:40].copy()
COL = sorted({tuple(p[:3]) for p in PATCH[PATCH[..., 3] > 0].tolist()}); IDX = np.full(PATCH.shape[:2], -1)
for i, c in enumerate(COL): IDX[np.all(PATCH[..., :3] == c, -1) & (PATCH[..., 3] > 0)] = i
SHELL = np.zeros_like(IDX, bool)                                  # what is head (not quiver, not chest): found by it
for y in range(11):
    for x in range(4, 15): SHELL[y, x] = IDX[y, x] >= 0 and not (y >= 10 and x < 6)


def warp(o, h, w, py, px):
    """indices into the 13x15 patch after flip / quarter turns / squash"""
    ys = np.minimum(12, ((np.arange(h) + py) * 13 / h).astype(int)); xs = np.minimum(14, ((np.arange(w) + px) * 15 / w).astype(int))
    gy, gx = np.meshgrid(ys, xs, indexing='ij')
    if o & 4: gy, gx = gy[:, ::-1], gx[:, ::-1]
    return np.rot90(gy, o & 3), np.rot90(gx, o & 3)


def fit(f, tries):
    key = np.where(f[..., 3] > 0, (f[..., 0].astype(int) << 16) | (f[..., 1].astype(int) << 8) | f[..., 2], -1); pad = np.pad(key, 16, constant_values=-1)
    ys, xs = np.nonzero(key >= 0); best = (-1,)
    u = np.unique(pad); lab = np.searchsorted(u, pad); empty = int(np.searchsorted(u, -1)); nu = len(u)
    home = np.array([int(np.searchsorted(u, v)) if v in u else -9 for v in ((c[0] << 16) | (c[1] << 8) | c[2] for c in COL)])
    for t in tries:
        gy, gx = warp(*t); sh = SHELL[gy, gx]; idx = IDX[gy, gx]; n = sh.sum(); sy, sx = np.nonzero(sh); si = idx[sy, sx]; h, w = gy.shape
        for y in range(max(0, ys.min() + 16 - 4), min(ys.max() + 17, 96 - h)):
            for x in range(max(0, xs.min() + 16 - 4), min(xs.max() + 17, 96 - w)):
                v = lab[y + sy, x + sx]; same = np.bincount(si * nu + v, minlength=len(COL) * nu).reshape(len(COL), nu)
                same[:, empty] = 0; s = same.max(1).sum() / n * .97; e = (v == home[si]).mean(); s = max(s, e + .15 if e > .55 else 0)      # his own colours beat any other reading
                if s > best[0] + 1e-9: best = (s, t, y - 16, x - 16)
    return best


def tint(f, gy, gx, y, x, sh):
    """how the idle colours were changed in this frame: None = not at all, else an affine map"""
    a, b = [], []; mp = {}
    for i in range(len(COL)):
        m = sh & (IDX[gy, gx] == i); yy, xx = np.nonzero(m); vals = [tuple(f[y + p, x + q]) for p, q in zip(yy, xx) if 0 <= y + p < 64 and 0 <= x + q < 64 and f[y + p, x + q, 3]]
        if vals: v, n = Counter(vals).most_common(1)[0]; mp[i] = v
    diff = [i for i in mp if mp[i][:3] != COL[i]]
    if len(diff) <= len(mp) // 2: return {i: (*COL[i], 255) for i in range(len(COL))}, None
    pts = sorted((LUM @ np.array(COL[i]), *mp[i][:3]) for i in mp); return mp, np.array(pts, float)       # by its light: dark stays dark


LUM = np.array([.3, .59, .11])


def paint(job):
    f, tag = job; f = f.copy(); base = [(0, 13, 15, 0, 0), (4, 13, 15, 0, 0)]; best = fit(f, base)
    if best[0] < .93:
        more = [(o, h, w, py, px) for o in (0, 4) for h in (10, 11, 12, 13) for w in (15, 16, 17) for py in (0, .5) for px in (0,)]
        b2 = fit(f, more); best = b2 if b2[0] > best[0] + .03 else best
    if best[0] < .8 and tag[0] in ('Roll', 'Death', 'Defeat', 'Knockback', 'Sleep', 'Fall'):
        more = [(o, h, w, .5, .5) for o in (1, 2, 3, 5, 6, 7) for h in (11, 12, 13) for w in (13, 14, 15)]
        b2 = fit(f, more); best = b2 if b2[0] > best[0] + .03 else best
    if (tag[0] == 'CriticalAttack' and best[0] < .8) or (tag[0] == 'ChargeEnergy' and tag[2] == 1): best = (.8, base[0], 34, 25)                                # the bowstring hides his face: he stands as in the shot
    s, t, y, x = best; gy, gx = warp(*t); sh = SHELL[gy, gx]; mp, T = tint(f, gy, gx, y, x, sh)
    def to(c):
        c = rgb(c) if isinstance(c, str) else c
        if T is None: return tuple(c)
        l = LUM @ np.array(c); return tuple(int(np.interp(l, T[:, 0], T[:, k])) for k in (1, 2, 3))
    out = f.copy(); near = np.zeros((64, 64), bool); glow = [(yy, xx) for yy, xx in zip(*np.nonzero((f[..., 3] > 0) & (f[..., 3] < 255)))]; glow = np.array(glow) if len(glow) > 150 and T is None else None; done = np.zeros((64, 64), bool); h, w = gy.shape
    for p in range(h):
        for q in range(w):
            yy, xx = y + p, x + q
            if not (0 <= yy < 64 and 0 <= xx < 64): continue
            a, b = gy[p, q], gx[p, q]; i = IDX[a, b]; k = HEAD[a][b]
            if SHELL[a, b]: near[max(0, yy - 1):yy + 2, max(0, xx - 1):xx + 2] = True
            if i < 0 or k == '=' or f[yy, xx, 3] == 0 or i not in mp: continue
            if tuple(f[yy, xx]) != mp[i]: continue                        # something in front of him: a blade, a bow
            done[yy, xx] = True
            if k != '.': out[yy, xx] = (*to(INK[k]), f[yy, xx, 3])
            elif glow is None: out[yy, xx] = 0
            else: g = glow[np.argmin(((glow - (yy, xx)) ** 2).sum(1))]; out[yy, xx] = f[g[0], g[1]]                # the glow closes over the gap
    hair = {to(c): to(v) for c, v in HAIR.items()}; body = {to(c): to(v) for c, v in BODY.items()}
    for yy, xx in zip(*np.nonzero((f[..., 3] > 0) & ~done)):
        p = tuple(int(v) for v in f[yy, xx, :3]); d = hair if near[yy, xx] and yy < y + h * .8 else body
        if p in d: out[yy, xx, :3] = d[p]
        elif T is not None:
            c = min(body, key=lambda c: sum(abs(a - b) for a, b in zip(c, p)))
            if sum(abs(a - b) for a, b in zip(c, p)) < 24: out[yy, xx, :3] = d.get(c, body[c])
    # pixels left hanging where the helmet was
    m = np.pad(out[..., 3] > 0, 1); n = sum(np.roll(np.roll(m, i, 0), j, 1) for i in (-1, 0, 1) for j in (-1, 0, 1) if i or j); lone = (m & (n <= 1))[1:-1, 1:-1] & near; out[lone] = 0
    return out, float(s), T is not None


def main():
    meta = json.load(open(os.path.join(SRC, 'HeroSoldier_animations.json'), encoding='utf-8')); uniq, jobs, where = {}, [], []
    for c in meta['clips']:
        a = np.array(Image.open(os.path.join(SRC, c['file'])).convert('RGBA')); a[a[..., 3] == 0] = 0
        for i in range(a.shape[1] // 64):
            f = a[:, i * 64:i * 64 + 64]; flip = False; k = f.tobytes()
            if k not in uniq and f[:, ::-1].tobytes() in uniq: k = f[:, ::-1].tobytes(); flip = True
            if k not in uniq: uniq[k] = len(jobs); jobs.append((f, (c['name'], c['dir'], i)))
            where.append((c, i, uniq[k], flip))
    with Pool(4) as p: res = p.map(paint, jobs, 4)
    for (f, tag), (o, s, t) in zip(jobs, res):
        if s < .75 and tag[0] != 'Roll': print('dudoso', tag, round(s, 2), 'tinte' if t else '')
    cells, order, sheets, lines = {}, [], {}, []
    for c, i, u, flip in where:
        g = res[u][0][:, ::-1] if flip else res[u][0]; sh = sheets.setdefault(c['file'], np.zeros((64, c['size'][0], 4), np.uint8)); sh[:, i * 64:i * 64 + 64] = g
    import real_roll as rr                                                # the tumble is made anew from his crouch
    for c in meta['clips']:
        if c['name'] != 'Roll': continue
        p = os.path.join(OUT, c['file'].replace('HeroSoldier', 'HeroMercenary')); os.makedirs(os.path.dirname(p), exist_ok=True)
        a = rr.original(os.path.join(SRC, c['file'])).copy(); a[a[..., 3] == 0] = 0; a[:, :64] = paint((a[:, :64], ('Idle', c['dir'], 0)))[0]
        keep = rr.original; rr.original = lambda _: a
        try: assert rr.reroll(p, meta['pivot'][1], c.get('seq'))
        finally: rr.original = keep
        b = np.array(Image.open(p).convert('RGBA')); sheets[c['file']] = b
    for c in meta['clips']:
        for i in range(sheets[c['file']].shape[1] // 64):
            g = sheets[c['file']][:, i * 64:i * 64 + 64]; k = g.tobytes()
            if k not in cells: cells[k] = len(order); order.append(g)
            lines.append(f"{os.path.basename(c['file'])[len('HeroSoldier_'):-4]}_{i} {cells[k]}")
    for fn, a in sheets.items():
        p = os.path.join(OUT, fn.replace('HeroSoldier', 'HeroMercenary')); os.makedirs(os.path.dirname(p), exist_ok=True); Image.fromarray(a).save(p)
    js = json.dumps(meta).replace('HeroSoldier', 'HeroMercenary'); open(os.path.join(OUT, 'HeroMercenary_animations.json'), 'w', encoding='utf-8').write(js)
    n = len(order); W = 20; at = np.zeros((-(-n // W) * 64, W * 64, 4), np.uint8)
    for i, g in enumerate(order): at[i // W * 64:i // W * 64 + 64, i % W * 64:i % W * 64 + 64] = g
    os.makedirs(RES, exist_ok=True); tmp = os.path.join(RES, 'HeroMercenary.bytes'); Image.fromarray(at).save(tmp, format='PNG', optimize=True)
    open(os.path.join(RES, 'HeroMercenary_map.txt'), 'w', newline='\n').write('\n'.join(lines) + '\n'); print(len(jobs), 'fotogramas,', n, 'celdas', at.shape, os.path.getsize(tmp) // 1024, 'KB')


if __name__ == '__main__': main()
