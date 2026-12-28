"""What the creatures do when they are not fighting (2026-12-26): lie down, eat, dig into the ground. The 46 beasts are posed by their own skeleton (bestias.B, bestias_motor.Pose); the rest are
worked from their own drawings (their legs fold, their back bends over the food, the earth swallows them). Writes Resources/Natural/<type>_descansa|come|excava.png and Resources/Natural.txt
(type, width of a frame, pixels under its feet). python -X utf8 naturales.py [Resources folder]"""
import sys, os, re, json
from multiprocessing import Pool
import numpy as np
from PIL import Image
import cuerpos
from cuerpos import CH, A, sheet, measure
OUT = sys.argv[1] if len(sys.argv) > 1 else A + 'Game/Resources'
CODE = open(A + 'Game/Scripts/Actors/EnemySkill.Nature.cs', encoding='utf8').read(); DIG = {m[0] for m in re.findall(r'K\("(\w+)", ([^;]*)\);', CODE) if 'Burrow' in m[1]} | set('GusanoArena CienpiesVolcanico RataGigante SierpeEscarcha'.split())
FLY = ('Bat', 'Avispa', 'FlameSkull', 'Flyer', 'Eye', 'Wraith', 'Wisp', 'Celeste', 'Vigia', 'Nucleo', 'MilBocas')
def beast(id):
    import bestias
    from bestias_motor import Cv, Pose, sin, pi
    b = bestias.B[id]
    def one(p): c = Cv(b['cell'], b['foot']); c.id = id; b['fn'](c, p); return np.array(c.done())
    rest = [one(Pose(t=i // 2, fall=.5, breath=sin(i / 4 * 2 * pi), head=.12, jaw=.03)) for i in range(4)]
    eat = [one(Pose(t=i, lean=.2, head=.75 + .12 * sin(i / 6 * 4 * pi), jaw=(.1, .5, .8, .3, .1, .4)[i], dy=2.4, dx=2 + (i % 2), breath=0)) for i in range(6)]
    return rest, eat, one(Pose(t=0)), b['cell'], b['foot']
def shift(a, dx, dy):
    o = np.zeros_like(a); h, w = a.shape[:2]; o[max(0, dy):h + min(0, dy), max(0, dx):w + min(0, dx)] = a[max(0, -dy):h - max(0, dy), max(0, -dx):w - max(0, dx)]; return o
def fold(a, gy, H, k):
    """its legs fold under it: part of the rows of the legs go, the rest of the body comes down whole"""
    n = int(H * k); top = gy - int(H * .4); rows = [y for y in range(gy) if y < top or (y - top) * 1.0 % (int(H * .4) / max(1, int(H * .4) - n)) < 1]; b = a[rows]; o = np.zeros_like(a); o[gy - len(b):gy] = b[:gy]; o[gy:] = a[gy:]; return o
def bend(a, gy, H, k, down):
    """bows over the food: each row slides forward, more the higher it is, and the top comes down"""
    o = np.zeros_like(a); h, w = a.shape[:2]
    for y in range(h):
        u = max(0., min(1.4, (gy - y) / max(1, H))); s = int(round(k * H * u ** 1.5)); y2 = y + int(round(down * H * max(0, u - .3)))
        if y2 < h: r = shift(a[y:y + 1], s, 0)[0]; m = r[:, 3] > 0; o[y2][m] = r[m]
    return o
def sink(a, gy, x, half, H):
    out = []; r = np.random.default_rng(4); D = ((44, 28, 20), (80, 54, 34), (118, 82, 50), (160, 118, 74))
    for i in range(8):
        k = (i / 6.) ** 1.3; b = shift(a, (i % 2) * 2 - 1 if 0 < i < 7 else 0, int(H * min(1.15, k))) if i < 7 else np.zeros_like(a); b[gy + 1:] = 0; m = min(1, .35 + i * .16) if i < 7 else .8; W = max(5, half * 1.1) * m; T = max(2.5, H * .13) * m; h, w = b.shape[:2]
        for yy in range(max(0, int(gy - T - 1)), min(h, int(gy + T * .6 + 2))):
            for xx in range(max(0, int(x - W - 1)), min(w, int(x + W + 2))):
                d = ((xx - x) / W) ** 2 + ((yy - gy) / (T if yy < gy else T * .6)) ** 2
                if d < 1: q = 0 if d > .82 else 1 if yy > gy else 2 if (xx + yy) % 5 or r.random() < .5 else 3; b[yy, xx] = D[q] + (255,)
        for _ in range(int(5 + H * .12) if 0 < i else 0):
            xx, yy = int(x + r.uniform(-W, W) * 1.25), int(gy - r.uniform(0, H * .45) * (1 if i < 7 else .4))
            if 0 <= xx < w - 1 and 0 < yy < h: b[yy, xx:xx + 2] = D[int(r.integers(1, 4))] + (255,)
        out.append(b)
    return out
def work(a):
    type, art, isbeast = a
    try:
        m = json.load(open(f'{CH}{art}/{art}_animations.json', encoding='utf8')); c = m['cell']; foot = round(m['pivot'][1] * c); id, M = measure(art)
        if M is None: return type, None
        x, half, base, H = c / 2 + M[0], M[1], M[2], max(8, M[3]); gy = c - foot
        if isbeast and type != 'AvispaDorada': rest, eat, idle, c2, f2 = beast(type); assert c2 == c and f2 == foot, (c2, c, f2, foot)
        else:
            F = [np.array(f) for f in sheet(art, m, 'Idle')[1]]; idle = F[0]; fly = any(k in type for k in FLY); n = len(F); low = max(0, int(base)) if fly else 0; G = [F[i * n // 4] for i in range(4)]
            rest = [shift(f, 0, low) if fly else fold(f, gy, H, .24) for f in G]; rest = [r if i % 2 == 0 else r for i, r in enumerate(rest)]
            eat = [bend(shift(F[(i // 2) % n], 0, low) if fly else fold(F[(i // 2) % n], gy, H, .14), gy, H, .34 + .05 * (i % 3), .2 + .06 * (i % 3)) for i in range(6)]
        dig = sink(idle, gy, x, half, H) if type in DIG else None; S = [('descansa', rest), ('come', eat)] + ([('excava', dig)] if dig else [])
        al = np.max([np.max([f[..., 3] for f in s], 0) for _, s in S], 0) > 0; xs = np.where(al.any(0))[0]; ys = np.where(al.any(1))[0]; hw = int(min(c / 2, max(c / 2 - xs[0], xs[-1] + 1 - c / 2) + 1)); y0, y1 = max(0, ys[0] - 1), min(c, max(ys[-1] + 2, gy + 1)); w = hw * 2
        for n, s in S:
            im = Image.new('RGBA', (w * len(s), y1 - y0)); [im.paste(Image.fromarray(f[y0:y1, c // 2 - hw:c // 2 + hw]), (i * w, 0)) for i, f in enumerate(s)]; im.save(f'{OUT}/Natural/{type}_{n}.png')
        return type, (w, foot - (c - y1))
    except Exception as e: return type, f'{type} {art}: {e!r}'
if __name__ == '__main__':
    import bestias; os.makedirs(OUT + '/Natural', exist_ok=True); P = {}
    for e in cuerpos.prefabs():
        if not e['boss'] and not e['type'].startswith(('Hero', 'Jefe', 'Npc')): P.setdefault(e['type'], e['art'])
    with Pool(4) as p: R = p.map(work, [(t, a, t in bestias.B) for t, a in P.items()], chunksize=4)
    bad = [r for _, r in R if isinstance(r, str)]; print(len(R), 'especies', 'fallos:', bad); open(OUT + '/Natural.txt', 'w', encoding='utf8', newline='\n').write(''.join(f'{t} {r[0]} {r[1]}\n' for t, r in R if isinstance(r, tuple)))
