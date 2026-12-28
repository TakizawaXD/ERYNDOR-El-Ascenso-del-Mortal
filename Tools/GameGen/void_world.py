"""EL VACIO: the third dimension as a world (2026-12-25).

  python Tools/GameGen/void_world.py   -> Assets/Game/Resources/Void.txt   (then: python Tools/ArtGen2/paint_void.py)

240 x 190 cells, north = row 0. Eight regions of broken land over the abyss; the farther north, the less there is:
  P LLANURAS DEL NO SER (the gate)   B BOSQUE DE LAS SOMBRAS ETERNAS   A ABISMO DE LOS ECOS   C CEMENTERIO DE MUNDOS
  M MAR DE OSCURIDAD                 F FORTALEZA DEL OLVIDO            T TIERRAS FRAGMENTADAS N NUCLEO DEL VACIO

TERRAIN  . ground   p road   w black water (shallow)   c solid dark   L abyss (nobody walks there)   = bridge
         H bridge that only exists while a phenomenon lasts            G seal of the Core (opens when its four guardians fall)
"""
import os, sys, heapq
from collections import deque
import numpy as np
from PIL import Image
from scipy import ndimage
import hell_world as hw

ROOT = hw.ROOT
OUT = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'Void.txt')
W, H = 240, 190
hw.W, hw.H = W, H
fbm = hw.fbm
rng = np.random.default_rng(1313)

REGIONS = [
    ('P', 'LLANURAS DEL NO SER', (120, 160)), ('B', 'BOSQUE DE LAS SOMBRAS ETERNAS', (48, 138)), ('A', 'ABISMO DE LOS ECOS', (194, 138)),
    ('M', 'MAR DE OSCURIDAD', (120, 108)), ('C', 'CEMENTERIO DE MUNDOS', (44, 82)), ('F', 'FORTALEZA DEL OLVIDO', (198, 78)),
    ('T', 'TIERRAS FRAGMENTADAS', (120, 62)), ('N', 'NÚCLEO DEL VACÍO', (120, 22)),
]
C = {r: s for r, _, s in REGIONS}
ENTRY = (120, 178)
# region, creature, place, name
BOSSES = [('B', 'VacioArbol', (24, 122), 'EL ÁRBOL QUE RECUERDA'), ('A', 'VacioEco', (216, 122), 'LA QUE REPITE'), ('C', 'VacioSepulturero', (24, 62), 'EL SEPULTURERO DE MUNDOS'),
          ('F', 'VacioCarcelero', (218, 58), 'EL CARCELERO DEL OLVIDO'), ('M', 'VacioLeviatan', (120, 122), 'EL LEVIATÁN SIN ORILLA'), ('N', 'VacioNadie', (120, 13), 'NADIE')]
LEGION = {
    'P': ['NinjaCalaveraRojo', 'CapaEmboscada', 'NinjaCalaveraRojo'], 'B': ['AcechadorCalavera', 'CapaEmboscada', 'NinjaDeLaBufanda'],
    'A': ['GarrasDelSombrero', 'VigiaDelOjo', 'NinjaCalaveraRojo'], 'M': ['ReptadorDeSombra', 'VigiaDelOjo', 'NinjaDeLaBufanda'],
    'C': ['HuespedDelCiempies', 'ReptadorDeSombra', 'GarrasDelSombrero'], 'F': ['CentinelaIaido', 'SegadorDeCatana', 'AcechadorCalavera'],
    'T': ['NucleoOscuro', 'HuespedDelCiempies', 'CentinelaIaido'], 'N': ['RoninDeSangre', 'NucleoOscuro', 'SegadorDeCatana'],
}
GROUPS = {'P': 6, 'B': 8, 'A': 7, 'M': 6, 'C': 8, 'F': 8, 'T': 7, 'N': 5}
ORES = {'P': 'residuo_entidad mineral_abismal', 'B': 'residuo_entidad esencia_vacio', 'A': 'esencia_vacio cristal_oscuridad', 'M': 'esencia_vacio mineral_abismal', 'C': 'mineral_abismal fragmento_realidad',
        'F': 'cristal_oscuridad mineral_abismal', 'T': 'fragmento_realidad cristal_oscuridad', 'N': 'fragmento_realidad esencia_vacio'}
# what makes each region itself: (kind, how many, half width, rows)
BUILD = {
    'P': [('puerta_rota', 3, 1, 2), ('roca_flotante', 14, 1, 1), ('silueta', 7, 0, 1), ('columna', 12, 0, 1), ('grieta', 16, 1, 1)],
    'B': [('arbol', 95, 1, 1), ('arbol_ojo', 16, 1, 1), ('ojos', 22, 0, 1), ('raiz', 26, 1, 1), ('farol', 8, 0, 1)],
    'A': [('espejo', 14, 1, 1), ('campana', 6, 1, 1), ('cristal', 26, 0, 1), ('monolito', 9, 1, 1), ('grieta', 14, 1, 1)],
    'M': [('barco', 5, 3, 2), ('columna', 16, 0, 1), ('mano', 9, 1, 1), ('farol', 10, 0, 1), ('ojos', 12, 0, 1)],
    'C': [('mundo', 6, 3, 2), ('lapida', 60, 0, 1), ('reloj', 5, 1, 1), ('casa_rota', 6, 2, 2), ('costillas', 5, 2, 1), ('farol', 7, 0, 1)],
    'F': [('torre', 6, 2, 2), ('muralla', 14, 2, 1), ('estatua', 12, 0, 1), ('jaula', 9, 0, 1), ('estandarte', 14, 0, 1), ('farol', 10, 0, 1)],
    'T': [('roca_flotante', 30, 1, 1), ('grieta', 22, 1, 1), ('monolito', 10, 1, 1), ('cristal', 22, 0, 1), ('casa_rota', 3, 2, 2), ('reloj', 2, 1, 1)],
    'N': [('monolito', 12, 1, 1), ('ojos', 20, 0, 1), ('cristal', 14, 0, 1), ('silueta', 8, 0, 1), ('grieta', 10, 1, 1)],
}
SMALL = {'P': ('piedrita', 'hierba'), 'B': ('hierba', 'hongo'), 'A': ('piedrita', 'cristalito'), 'M': ('piedrita', 'burbuja'), 'C': ('huesos', 'piedrita'), 'F': ('huesos', 'cadena'), 'T': ('cristalito', 'piedrita'), 'N': ('burbuja', 'cristalito')}


def main():
    ys, xs = np.mgrid[0:H, 0:W]
    far = lambda x, y, r: np.hypot(xs - x, ys - y) > r
    wx, wy = (fbm(911) - .5) * 34, (fbm(912) - .5) * 34
    R = np.array([r for r, _, _ in REGIONS])[np.stack([np.hypot(xs + wx - s[0], ys + wy - s[1]) for _, _, s in REGIONS]).argmin(0)]
    T = np.full((H, W), '.', dtype='<U1')
    # ---- how much land is left in each region (share of abyss) and how broken it is
    sea = fbm(921, ((22, 1.), (10, .6), (5, .3))); shard = fbm(922, ((9, 1.), (5, .7), (3, .3)))
    LOSS = {'P': .22, 'B': .20, 'A': .46, 'M': .10, 'C': .27, 'F': .22, 'T': .52, 'N': .40}
    for r, q in LOSS.items():
        m = R == r; f = shard if r in 'TA' else sea; T[m & (f < np.quantile(f[m], q))] = 'l'
    rock = fbm(923); T[(rock > .74) & np.isin(R, list('BCFPA'))] = 'c'
    safe = [(*ENTRY, 9)] + [(*s, 7) for s in C.values()] + [(*b[2], 10) for b in BOSSES]
    for x, y, k in safe: T[~far(x, y, k)] = '.'
    # the sea: a black mirror with islands
    m = (R == 'M') & (T == '.') & (fbm(924, ((12, 1.), (6, .6))) < .62) & far(*C['M'], 5); T[m] = 'w'
    # the last region is an island on its own: a ring of nothing with one bridge
    ring = np.hypot((xs - 120) / 1.35, ys - 20); T[(ring > 24) & (ring < 32) & (ys < 62)] = 'l'; T[(ring <= 24) & (T == 'c')] = '.'
    T[(ring >= 32) & (R == 'N')] = np.where(T[(ring >= 32) & (R == 'N')] == '.', 'l', T[(ring >= 32) & (R == 'N')])
    # ---- roads
    wob = fbm(931, ((14, 1.), (6, .5))) * 2.2; price = {'.': 1., 'p': .6, '=': .7, 'w': 1.3, 'l': 3.4, 'c': 9.}
    def path(a, b):
        D, P, q = {a: 0.}, {}, [(0., a)]
        while q:
            d, (x, y) = heapq.heappop(q)
            if (x, y) == b: break
            if d > D[(x, y)]: continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                X, Y = x + dx, y + dy
                if not (4 <= X < W - 4 and 4 <= Y < H - 4): continue
                n = d + price[T[Y, X]] + wob[Y, X]
                if n < D.get((X, Y), 1e9): D[(X, Y)] = n; P[(X, Y)] = (x, y); heapq.heappush(q, (n, (X, Y)))
        o = [b]
        while o[-1] != a: o.append(P[o[-1]])
        return o[::-1]
    routes = [(ENTRY, C['P']), (C['P'], C['B']), (C['P'], C['A']), (C['P'], C['M']), (C['B'], C['C']), (C['A'], C['F']), (C['B'], C['M']), (C['A'], C['M']), (C['M'], C['T']), (C['C'], C['T']), (C['F'], C['T'])]
    routes += [(C[b[0]], b[2]) for b in BOSSES if b[0] != 'N']
    keep = np.zeros((H, W), bool)
    for a, b in routes:
        run = 0; pts = path(a, b)
        for x, y in pts:
            gap = T[y, x] in 'l='
            for dx in range(-1, 2):
                for dy in range(-1, 2):
                    X, Y = x + dx, y + dy; c = T[Y, X]; keep[Y, X] = True
                    if gap and c == 'l': T[Y, X] = '='
                    elif c in '.c': T[Y, X] = 'p'
        for x, y in pts:                                     # solid shores at both ends of the bridges
            if T[y, x] != '=': continue
    # the bridge of the Core, with its seal
    for y in range(20, 60):
        for x in range(119, 122):
            if T[y, x] == 'l': T[y, x] = '='
    s = next(y for y in range(58, 20, -1) if T[y, 120] == '=')
    for y in range(s, 62):
        for x in range(119, 122): T[y, x] = 'p' if T[y, x] in 'lc.' else T[y, x]
    seal = s - 1
    for x in range(119, 122): T[seal, x] = 'G'
    T[T == 'l'] = 'L'
    # ---- crumbs: walls and land thinner than three cells go
    for ch, to in (('c', 'L'),):
        T[(T == ch) & ~ndimage.binary_opening(T == ch, np.ones((3, 3)))] = to
    T[:, :3] = 'c'; T[:, W - 3:] = 'c'; T[:3] = 'c'; T[H - 3:] = 'c'
    # ---- what joins the gate, what is an island
    walk = np.isin(T, list('.pw=G')); lab, n = ndimage.label(walk); home = lab[ENTRY[1], ENTRY[0]]; seen = lab == home
    isles = []
    for i in range(1, n + 1):
        if i == home: continue
        m = lab == i; size = int(m.sum())
        if size < 16: T[m] = 'L'
        else: isles.append((size, i))
    isles.sort(reverse=True); extra = []
    # ---- an island: half get a pair of rifts, half a bridge that comes with the phenomena
    lost = []; warp = 0
    for j, (size, i) in enumerate(isles):
        cells = np.argwhere(lab == i); best = None
        for y, x in cells:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                k = 1
                while k < 16 and 4 < x + dx * k < W - 5 and 4 < y + dy * k < H - 5 and T[y + dy * k, x + dx * k] == 'L': k += 1
                X, Y = x + dx * k, y + dy * k
                if 2 <= k - 1 and k < 16 and seen[Y, X] and T[Y, X] in '.pw' and (best is None or k < best[0]): best = (k, int(x), int(y), dx, dy, X, Y)
        cy, cx = cells[len(cells) // 2]
        if best and j % 2 == 0:
            k, x, y, dx, dy, X, Y = best
            for q in range(1, k):
                for w in (0, 1):
                    a, b = x + dx * q + abs(dy) * w, y + dy * q + abs(dx) * w
                    if T[b, a] == 'L': T[b, a] = 'H'
            lost.append((i, 'H'))
        else:
            near = np.argwhere(seen & np.isin(T, ['.']) & ndimage.binary_erosion(seen, iterations=2)); d = np.hypot(near[:, 1] - cx, near[:, 0] - cy); y, x = near[d.argmin()]
            inner = np.argwhere(ndimage.binary_erosion(lab == i, np.ones((3, 3))));
            if len(inner) == 0: T[lab == i] = 'L'; continue
            iy, ix = inner[len(inner) // 2]
            extra.append(f'WARP {warp} {ix} {iy} {x} {y}'); warp += 1; lost.append((i, 'W'))
    # ---- what stands on the ground
    E = np.zeros((H, W), bool); E[keep] = True; props, enemies = [], []
    for x, y, k in [(*ENTRY, 4)] + [(*s, 3) for s in C.values()]: E[~far(x, y, k)] = True
    for b in BOSSES: E[~far(*b[2], 9)] = True
    for l in extra: a = list(map(int, l.split()[1:])); E[~far(a[1], a[2], 1.6)] = True; E[~far(a[3], a[4], 1.6)] = True
    solid = np.isin(T, list('Lc=HG'))
    def room(rid, hw_, rows, tries=260, mask=None):
        m = (R == rid) & np.isin(T, ['.', 'w']) & ~E & seen if mask is None else mask & ~E
        cells = np.argwhere(m)
        if len(cells) == 0: return None
        for y, x in cells[rng.integers(0, len(cells), tries)]:
            a = slice(max(0, y - rows), y + 2), slice(max(0, x - hw_ - 1), x + hw_ + 2)
            if not solid[a].any() and not E[a].any(): return int(x), int(y)
        return None
    def take(q, hw_, rows): x, y = q; E[y - rows + 1:y + 1, x - hw_:x + hw_ + 1] = True
    def one(rid, line, hw_=0, rows=1, mask=None):
        q = room(rid, hw_ + 1, rows + 1, mask=mask)
        if q is None: print('!! no room for', line, rid); return None
        take(q, hw_, rows); extra.append(line.replace('@', f'{q[0]} {q[1]}')); return q
    # stones of return beside the heart of every region
    for r, s in C.items():
        for dx, dy in ((3, 2), (-3, 2), (3, -2), (-3, -2), (4, 0), (-4, 0), (0, 3)):
            X, Y = s[0] + dx, s[1] + dy
            if T[Y, X] in '.w' and not keep[Y, X]: extra.append(f'WAYSTONE {r} {X} {Y}'); E[~far(X, Y, 1.6)] = True; break
        else: extra.append(f'WAYSTONE {r} {s[0] + 1} {s[1] + 1}'); print('stone on the road', r)
    for r in 'PBAMCFTN':
        for i in range(2): one(r, 'CHEST @')
        for i in range(9): one(r, f'ORE {ORES[r].split()[i % 2]} @')
        for i in range(3): one(r, f'ECHO {r} {i} @')
    for r, who in (('P', 'nadie_antes'), ('C', 'relojera'), ('F', 'ultimo_preso')): one(r, f'NPC {who} @', 0, 2)
    for i, kind in lost:                                    # the islands keep the best
        m = (lab == i) & np.isin(T, ['.', 'w', 'p'])
        r = R[tuple(np.argwhere(m)[0])] if m.any() else 'T'
        for what in ('CHEST @', f'ORE nucleo_dimensional @', f'ORE {ORES[r].split()[0]} @'):
            q = np.argwhere(m & ~E & ndimage.binary_erosion(m, border_value=0));
            if len(q) == 0: q = np.argwhere(m & ~E)
            if len(q) == 0: break
            y, x = q[rng.integers(0, len(q))]; E[y, x] = True; extra.append(what.replace('@', f'{x} {y}'))
    for r, l in BUILD.items():
        for kind, n_, hw_, rows in l:
            got = 0
            for _ in range(n_):
                q = room(r, hw_, rows)
                if q is None: break
                if T[q[1], q[0]] == 'w' and kind in ('lapida', 'grieta'): continue
                take(q, hw_, rows); props.append((kind, *q)); got += 1
            if got < n_ * .6: print('few', kind, r, got, '/', n_)
    for r, l in SMALL.items():
        for y, x in np.argwhere((R == r) & (T == '.') & ~E):
            if rng.random() < .05: props.append((l[rng.random() < .5], int(x), int(y)))
    for y, x in np.argwhere(ndimage.binary_erosion(T == 'L', np.ones((5, 5)))):       # what drifts in the abyss
        u = rng.random()
        if u < .012: props.append(('deriva', int(x), int(y)))
        elif u < .015: props.append(('deriva_grande', int(x), int(y)))
    # ---- the clan
    for r, n_ in GROUPS.items():
        m = (R == r) & np.isin(T, ['.', 'w']) & seen & ~E & far(*ENTRY, 16) & ~np.isin(T, ['c'])
        for b in BOSSES: m &= far(*b[2], 13)
        cells = [tuple(q) for q in np.argwhere(m)]; rng.shuffle(cells); spots = []
        for y, x in cells:
            if len(spots) >= n_: break
            if all(np.hypot(x - a, y - b) > 11 for a, b in spots): spots.append((int(x), int(y)))
        for j, (x, y) in enumerate(spots):
            k = 2 + (rng.random() < .6) + (r in 'FTN')
            free = [(x + dx, y + dy) for dx in range(-3, 4) for dy in range(-3, 4) if m[min(H - 1, y + dy), min(W - 1, x + dx)]]; rng.shuffle(free)
            for i, (a, b) in enumerate(free[:k]):
                rank = 'Champion' if i == 0 and j % 6 == 5 else 'Elite' if i == 0 and j % 3 == 1 else 'Normal'
                enemies.append((LEGION[r][int(rng.integers(0, 3))], int(a), int(b), rank))
    # ---- everything can be reached
    ok = np.isin(T, list('.pw=GH')); lab2, _ = ndimage.label(ok); base = lab2[ENTRY[1], ENTRY[0]]
    warped = {lab2[int(l.split()[3]), int(l.split()[2])] for l in extra if l.startswith('WARP')}
    for l in extra:
        p = l.split(); x, y = (int(p[2]), int(p[3])) if p[0] == 'WARP' else (int(p[-2]), int(p[-1]))
        assert lab2[y, x] == base or lab2[y, x] in warped, l
    for b in BOSSES: assert lab2[b[2][1], b[2][0]] == base, b
    for e in enemies: assert lab2[e[2], e[1]] == base, e
    L = [f'VOID {W} {H}', 'TERRAIN'] + [''.join(r) for r in T] + ['REGIONS'] + [''.join(r) for r in R]
    L += [f'REGIONNAME {r} {n}' for r, n, _ in REGIONS] + [f'ENTRY {ENTRY[0]} {ENTRY[1]}', f'EXIT {ENTRY[0]} {ENTRY[1] + 3}', f'SEAL 120 {seal}']
    L += extra + [f'PROP {k} {x} {y}' for k, x, y in props] + [f'BOSS {r} {t} {p[0]} {p[1]} {n}' for r, t, p, n in BOSSES] + [f'ENEMY {t} {x} {y} {k}' for t, x, y, k in enemies]
    open(OUT, 'w', encoding='utf-8', newline='\n').write('\n'.join(L) + '\n')
    col = {'.': (70, 62, 96), 'p': (110, 100, 140), 'w': (24, 34, 66), 'c': (22, 20, 28), 'L': (4, 3, 10), '=': (160, 140, 210), 'H': (220, 60, 80), 'G': (255, 255, 255)}
    im = np.array([[col[c] for c in r] for r in T], np.uint8)
    for k, x, y in props: im[y, x] = (130, 90, 170)
    for t, x, y, k in enemies: im[y, x] = (240, 70, 70)
    for l in extra:
        p = l.split(); im[int(p[-1]), int(p[-2])] = (255, 220, 90)
    Image.fromarray(im).resize((W * 4, H * 4), 0).save(sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, 'Documentation', 'CharacterPreviews', 'void_map.png'))
    print('land', int(np.isin(T, list('.pw=')).sum()), 'props', len(props), 'enemies', len(enemies), 'isles', len(lost), 'warps', warp)


if __name__ == '__main__': main()
