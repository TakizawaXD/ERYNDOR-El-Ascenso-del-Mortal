"""El mundo ampliado (2026-12-26): costas nuevas al oeste, al norte y al sureste para que las seis capitales estén EN el mundo, rodeadas de tierra de su
tipo. Una sola tierra continua, con cabos, bahías, lagos y un estrecho; el suelo se teje con trozos del suelo pintado del propio juego, así que no se nota
dónde acaba lo viejo. Un camino une cada puerta con los caminos del mundo (se comprueba).
Escribe Resources/Reinos/tierra.txt, tierra/t_i_j.bytes y tierra_mapa.bytes.
  python tierra.py plan [vista.png]        formas, caminos, árboles y mapa (rápido)
  python tierra.py pinta k n               pinta la parte k de n de los trozos (después del plan)"""
import sys, os, io, re, math, heapq, json, pickle, glob
import numpy as np
from PIL import Image
from scipy import ndimage as nd
from arte import IDS, OUT, STYLE, ramp, hx
import comarca as K
K_ = K
CW, CH, Q = 122, 108, 2
ROOT = os.path.join(OUT, '..', '..'); TMP = os.path.join(os.environ.get('TIERRA_TMP', os.environ.get('TEMP', '.')), 'tierra_plan.pkl')
X0, R0, X1, R1 = -240, -230, 720, 1120; FW, FH = X1 - X0, R1 - R0
SITE = dict(valtherion=(-122, 92), aurelith=(300, -132), noxheim=(-112, 324), valgrimm=(64, -138), mirasol=(480, 654), ytzala=(-116, 742))
# manchas de tierra: x, fila, radio x, radio y
BLOBS = [(-62, 140, 128, 112), (-150, 110, 62, 80), (0, 60, 66, 62), (-15, 200, 66, 46), (-52, 378, 128, 92), (-160, 400, 50, 62), (20, 420, 66, 40),
         (125, -84, 122, 118), (40, -20, 74, 52), (240, -60, 96, 88), (361, -84, 128, 112), (470, -50, 110, 78), (590, -30, 100, 58), (660, 5, 46, 40), (300, 0, 200, 40),
         (-55, 796, 126, 116), (-150, 830, 58, 84), (-10, 680, 92, 76), (60, 610, 74, 52), (0, 905, 84, 80), (30, 960, 62, 48),
         (604, 578, 78, 52), (652, 612, 52, 58), (566, 548, 50, 34), (676, 560, 30, 26), (500, 548, 56, 30)]
# nadie construye sobre el agua de aquí: estrechos y rías (puntos x, fila, medio ancho)
WATER = [((-240, 276), 15, (-120, 262), 9, (-30, 268), 7, (62, 256), 10), ((-240, 492), 26, (560, 492), 22), ((-60, 2), 9, (-14, 26), 5, (6, 52), 3), ((560, 482), 22, (720, 488), 20)]
#       letra: (región, terreno, de dónde sale la textura (región, letras), tinte, reino que presta los árboles)
KIND = {'a': ('i', '.', ('i', '.'), None), 'b': ('c', '.', ('9', '.'), None), 'c': ('d', '.', ('g', 'a'), (.8, .68, .72)), 'd': ('e', 'n', ('e', 'n'), None), 'e': ('P', '.', ('P', '.'), (2.25, 1.32, 1.05)), 'f': ('Y', '.', ('Y', 'f'), None),
        'h': ('h', '.', ('h', 'v'), None), 'i': ('8', 'd', ('8', 'd'), None), 'j': ('7', '.', ('7', '.'), None), 'k': ('9', '.', ('9', '.'), None), 'l': ('j', '.', ('j', '.'), None)}
# todos los suelos que se pueden fundir: los nuevos y los del mundo viejo (región, letra)
SOFT = 'fnvadsh.'
LOOKS = [(v[2][0], v[2][1], v[3]) for v in KIND.values()]; LKIND = {c: i for i, c in enumerate(KIND)}
SEEDS = [('a', -61, 146, 1), ('a', 0, 60, 1), ('b', 361, -78, 1), ('b', 300, 10, .8), ('c', -51, 378, 1), ('d', 125, -84, 1), ('d', 40, -10, 1), ('d', 170, 0, 1), ('f', -55, 796, 1), ('f', 10, 920, 1), ('h', 580, -30, 1), ('h', 480, 0, .8), ('i', 640, 580, 1), ('j', 520, 540, 1), ('k', 30, 640, 1), ('k', -30, 660, 1)]
PATHC = {'l': 'b8a888', 'a': 'a8acb8', 'b': 'd9d2c6', 'c': '6a6478', 'd': '9a989a', 'e': 'd9b98a', 'f': 'a6a27c'}
EDGE = {'a': '6f7f4a', 'b': '7f8a58', 'c': '3a3440', 'd': 'b4c4d4', 'e': 'b8a060', 'f': '5f6f3c', 'h': '4a3654', 'i': 'c98a74', 'j': '5f6a4c', 'k': '7f8a58'}
SAND = {'c': '5a5460', 'd': 'cfdbe8', 'e': 'e2cf98', 'f': 'cdbb84', 'h': '6a5670', 'i': 'e6b49c'}
SEA = [(0.16, (196, 214, 200)), (0.72, (62, 140, 168)), (2.3, (34, 96, 128)), (4.2, (25, 75, 103))]
# lo que crece: (dibujo, fotogramas, peso, hueco)   'arbolN' es del reino; el resto, de Resources/South
GROW = {'a': ([('valtherion/arbol0', 1, 5), ('valtherion/arbol1', 1, 5), ('Nature/tree_oak', 1, 2), ('Nature/tree_oak_small', 1, 2)], [('Nature/bushes_26x22', 3, 4), ('Nature/rock_small', 1, 2), ('Nature/log', 1, 1), ('Nature/stump', 1, 1), ('Nature/grass_tufts_16x16', 3, 5), ('Nature/plants_16x16', 3, 5)]),
        'b': ([('aurelith/arbol0', 1, 5), ('aurelith/arbol1', 1, 5), ('Nature/tree_oak_small', 1, 2)], [('Nature/bushes_26x22', 3, 3), ('Nature/plants_16x16', 3, 6), ('Nature/grass_tufts_16x16', 3, 4), ('Nature/rock_small', 1, 1)]),
        'c': ([('noxheim/arbol0', 1, 5), ('noxheim/arbol1', 1, 4), ('Nature/tree_dead', 1, 3), ('Nature/tree_corrupt_small', 1, 1)], [('Nature/gravestones_16x16', 3, 2), ('Nature/rock_small', 1, 4), ('Nature/rock_big', 1, 1), ('Nature/stump', 1, 2)]),
        'd': ([('valgrimm/arbol0', 1, 4), ('valgrimm/arbol1', 1, 4), ('Nature/tree_pine_snow', 1, 5)], [('Nature/rock_snow', 1, 3), ('Nature/frost_shrub', 1, 3), ('Nature/snow_drift', 1, 4), ('Nature/ice_crystals', 1, 1)]),
        'e': ([('mirasol/arbol0', 1, 5), ('mirasol/arbol1', 1, 5)], [('Nature/bushes_26x22', 3, 2), ('Nature/plants_16x16', 3, 5), ('Nature/rock_small', 1, 1), ('Nature/grass_tufts_16x16', 3, 4)]),
        'f': ([('ytzala/arbol0', 1, 6), ('ytzala/arbol1', 1, 6), ('Nature/tree_palm', 1, 1)], [('Nature/bushes_26x22', 3, 5), ('Nature/plants_16x16', 3, 6), ('Nature/log', 1, 1), ('Nature/rock_small', 1, 1)]),
        'h': ([('Nature/tree_corrupt', 1, 4), ('Nature/tree_corrupt_small', 1, 4), ('Nature/tree_dead', 1, 3)], [('Nature/rock_small', 1, 3), ('Nature/rock_big', 1, 1), ('Nature/gravestones_16x16', 3, 1)]),
        'l': ([('Nature/tree_palm', 1, 6), ('mirasol/arbol0', 1, 3)], [('Nature/bushes_26x22', 3, 4), ('Nature/plants_16x16', 3, 5), ('Art/fern', 1, 3), ('Nature/rock_small', 1, 2), ('Nature/grass_tufts_16x16', 3, 4)]),
        'k': ([('aurelith/arbol0', 1, 5), ('aurelith/arbol1', 1, 5)], [('Nature/bushes_26x22', 3, 3), ('Nature/plants_16x16', 3, 6), ('Nature/grass_tufts_16x16', 3, 4)])}
GAP = {'a': 3.2, 'b': 3.6, 'c': 3.3, 'd': 3.1, 'e': 3.8, 'f': 2.7, 'h': 3.4, 'k': 3.4, 'l': 2.6}

def world():
    w = open(os.path.join(ROOT, 'Levels', 'World2.txt'), encoding='utf8').read().split('\n'); s = [i for i, l in enumerate(w) if l.startswith('TERRAIN')][0]; g = [i for i, l in enumerate(w) if l.startswith('REGIONS')][0]
    so = open(os.path.join(OUT, '..', 'South', 'south.txt'), encoding='utf8').read().split('\n'); k = so.index('TERRAIN') + 1; kr = so.index('REGIONS') + 1; cells = lambda a, b, c: np.array([list(l[:720].ljust(720, c)) for l in w[a:a + 480]] + [list(l[:720].ljust(720, c)) for l in so[b:b + 640]])
    G = cells(s + 1, k, 'O'); REG = cells(g + 1, kr, ' '); keep = []
    for l in open(os.path.join(OUT, '..', 'MapsCatalog.txt'), encoding='utf8'):
        p = l.split(' ')
        if p[0] == 'GATE' and p[1] == 'World' and float(p[3]) < 720 and 'Castle' not in p[2]: x, r = int(float(p[3])), 479 - int(float(p[4])); keep.append((x - 5, r - 6, x + 5, r + 6, p[2]))
        if p[0] in ('TOWN', 'ZONE'): keep.append((int(p[2]) - 2, int(p[3]) - 2, int(p[4]) + 2, int(p[5]) + 2, 'pueblo ' + p[1]))
    for l in so:
        p = l.split(' ')
        if p[0] == 'TOWN': keep.append((int(p[2]) - 2, 478 + int(p[3]), int(p[4]) + 2, 482 + int(p[5]), 'pueblo ' + p[1]))
        if p[0] == 'PLACE': x, r = int(p[4]), 480 + int(p[5]); keep.append((x - 18, r - 34, x + 18, r + 8, p[2]))
    for p in json.load(open(os.path.join(ROOT, 'Levels', 'World3.json'), encoding='utf8'))['pois']: keep.append((p['x'] - 5, p['row'] - 5, p['x'] + 5, p['row'] + 5, p['name']))
    # las fortalezas del norte están donde dice CastleKeeps.cs, no donde el catálogo
    for m in re.finditer(r"S\('(\w)', \"([^\"]+)\", (\d+), (\d+),", open(os.path.join(ROOT, 'Scripts', 'World', 'Castle', 'CastleKeeps.cs'), encoding='utf8').read()): x, r = int(m[3]), int(m[4]); keep.append((x - 21, r - 44, x + 21, r + 8, m[2]))
    return G, REG, keep
def smooth(rng, h, w, cell):
    n = rng.random((max(2, math.ceil(h / cell) + 3), max(2, math.ceil(w / cell) + 3))).astype(np.float32); return np.asarray(Image.fromarray(n).resize((n.shape[1] * cell, n.shape[0] * cell), Image.BICUBIC))[:h, :w]
def fbm(rng, h, w, cell, octaves=4):
    out = np.zeros((h, w), np.float32); a = 1.; tot = 0
    for k in range(octaves): out += (smooth(rng, h, w, max(2, cell >> k)) - .5) * a; tot += a; a *= .55
    return out / tot * 2

def plan(view):
    rng = np.random.default_rng(2612); G, REG, keep = world(); T = np.full((FH, FW), 'O'); RG = np.full((FH, FW), ' '); T[-R0:, -X0:] = G; RG[-R0:, -X0:] = REG; oldsea = T == 'O'; oldsea[:-R0] = True; oldsea[:, :-X0] = True
    NO = np.zeros((FH, FW), bool); TOWN = NO.copy()
    for a, b, c, d, nm in keep: (TOWN if nm.startswith('pueblo') else NO)[max(0, b - R0):max(0, d + 1 - R0), max(0, a - X0):max(0, c + 1 - X0)] = True
    yy, xx = np.mgrid[0:FH, 0:FW].astype(np.float32); wx = xx + X0 + fbm(rng, FH, FW, 60) * 26; wy = yy + R0 + fbm(rng, FH, FW, 60) * 26; h = np.full((FH, FW), -9., np.float32)
    for x, r, rx, ry in BLOBS: h = np.maximum(h, 1 - np.hypot((wx - x) / rx, (wy - r) / ry))
    h += fbm(rng, FH, FW, 56, 5) * .42 + fbm(rng, FH, FW, 14, 3) * .10
    wn = fbm(rng, FH, FW, 40, 4) * 1.1
    for ln in WATER:
        pts = [ln[0]] + list(ln[2::2]); wd = [ln[1]] + list(ln[3::2])
        for (ax, ay), wa, (bx, by), wb in zip(pts, wd, pts[1:], wd[1:]):
            t = np.clip(((wx - ax) * (bx - ax) + (wy - ay) * (by - ay)) / ((bx - ax) ** 2 + (by - ay) ** 2), 0, 1); d = np.hypot(wx - ax - t * (bx - ax), wy - ay - t * (by - ay)); h = np.minimum(h, (d - (wa + (wb - wa) * t) * (1 + wn)) / 26)
    ax, ar = xx + X0, yy + R0; hi = np.full((FH, FW), -9., np.float32); ik = np.full((FH, FW), 'l'); n0 = fbm(rng, FH, FW, 12, 3)
    for x, r, rx, ry, c in K.ISLES: q = 1 - np.hypot((ax - x) / rx, (ar - r) / ry) + n0 * .55; m = q > hi; hi[m] = q[m]; ik[m] = c
    hi[(np.abs(ax - 280) < 16) & (ar > 450) & (ar < 530)] = -9; isle = (hi > 0) & (ar > 474) & (ar < 512); h[(ar > 466) & (ar < 516) & ~isle] = np.minimum(h, -.05)[(ar > 466) & (ar < 516) & ~isle]; h = np.where(isle, np.maximum(h, hi), h); h = np.minimum(h, (np.minimum(np.minimum(ax + 226, 709 - ax), np.minimum(ar + 216, 1090 - ar)) + fbm(rng, FH, FW, 44, 4) * 40 - 8) / 34)
    city = np.zeros((FH, FW), bool); ring = np.full((FH, FW), 1e9, np.float32); rk = np.zeros((FH, FW), np.int8)
    for i, k in enumerate(IDS):
        x, r = SITE[k]; city[r - R0:r - R0 + CH, x - X0:x - X0 + CW] = True; d = np.hypot(np.maximum(np.maximum(x - ax, ax - x - CW + 1), 0), np.maximum(np.maximum(r - ar, ar - r - CH + 1), 0)); m = d < ring; ring[m] = d[m]; rk[m] = i
        if k == 'mirasol': mir = d
    n1 = fbm(rng, FH, FW, 30, 4); h = np.maximum(h, (13 + n1 * 9 - ring) / 24 * (ring < 60) - (ring >= 60) * 9)
    new = (h > 0) & oldsea; lakes = (fbm(rng, FH, FW, 26, 3) > .55) & (ring > 16) & (h > .16); new &= ~lakes; lab, k = nd.label(new); sz = nd.sum(new, lab, range(1, k + 1)); new &= ~np.isin(lab, 1 + np.flatnonzero(sz < 30))
    hole, k = nd.label(~new & oldsea); sz = nd.sum(hole > 0, hole, range(1, k + 1)); tiny = np.isin(hole, 1 + np.flatnonzero(sz < 14)); new |= tiny; body = hole == hole[0, 0]
    seafar = nd.distance_transform_edt(~(oldsea & ~new)); inl = nd.distance_transform_edt(~new); land = new | (~oldsea & (inl < 3.5 + 7 * (n1 * .5 + .5)) & ~NO & ~TOWN & ~(np.isin(T, list('_=p')) & (nd.distance_transform_edt(~oldsea) > 7)))
    gold = (mir < 17 + n1 * 26 + fbm(rng, FH, FW, 12, 2) * 5) & (mir < 46) & ~NO & ~TOWN & ~np.isin(T, list('_=pw')) | (mir < 5); gold &= ~oldsea | new | (mir < 12); land |= gold; land |= city; land = nd.binary_opening(land, iterations=1) | city | (ring < 8); water = (oldsea | (T == 'w')) & ~land
    lab, k = nd.label(water); lake = water & oldsea & ~(lab == lab[0, 0]); sz = nd.sum(water, lab, range(1, k + 1)); lake &= np.isin(lab, 1 + np.flatnonzero(sz < 1500))
    # de qué es cada tierra: la semilla más cercana, con la frontera deshilachada
    best = np.full((FH, FW), 1e9, np.float32); kind = np.full((FH, FW), 'a'); jx = xx + X0 + fbm(rng, FH, FW, 34, 4) * 46; jy = yy + R0 + fbm(rng, FH, FW, 34, 4) * 46
    for c, x, r, f in SEEDS: d = np.hypot(jx - x, (jy - r) * 1.1) * f; m = d < best; best[m] = d[m]; kind[m] = c
    nearc = ring < 20 + n1 * 12; kind[nearc] = np.array(list('abcdef'))[rk[nearc]]; kind[gold] = 'e'; isle &= land & oldsea; kind[isle] = ik[isle]
    # ---- caminos
    town = TOWN; cell = land.copy(); solid = np.isin(T, list('wOcCLk')) & ~cell; ok = ~solid & ~city & ~(NO & ~cell) & ~TOWN; lab, k = nd.label(~water); away = nd.distance_transform_edt(~water); wall = nd.distance_transform_edt(~city); wob = smooth(rng, FH, FW, 7)
    isroad = np.isin(T, list('_=Pp')) & (nd.distance_transform_edt(~oldsea) > 7) & ~cell & (nd.uniform_filter(np.isin(T, list('_=Pp')).astype(np.float32), 5) > .3); lab, k = nd.label(isroad); road = np.isin(lab, 1 + np.flatnonzero(nd.sum(isroad, lab, range(1, k + 1)) > 60)) & ~NO & ~TOWN
    way = {}; P = np.zeros((FH * Q, FW * Q), bool); pc = np.zeros((FH, FW), bool); gates = {}
    for i, rid in enumerate(IDS):
        x, r = SITE[rid]; l = open(os.path.join(OUT, rid + '.txt'), encoding='utf8').read().split('\n'); ex = int(float([a for a in l if a.startswith('EXIT ')][0].split(' ')[1])); gates[rid] = (x + ex + .5, r + CH + .5); st = (r + CH - R0, x + ex - X0)
        dist = {st: 0.}; prev = {}; hq = [(0., st)]; end = None; ok[st[0]:st[0] + 6, st[1] - 2:st[1] + 3] = True
        while hq:
            d, c = heapq.heappop(hq)
            if d > dist[c]: continue
            if road[c] or (d > 40 and pc[c]): end = c; break
            for ay, ax_ in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)):
                v = (c[0] + ay, c[1] + ax_)
                if not (3 <= v[0] < FH - 3 and 3 <= v[1] < FW - 3) or not (ok[v] or road[v]) or away[v] < 2.4: continue
                e = d + math.hypot(ay, ax_) * (1 + 2.6 * wob[v] + (2.5 if wall[v] < 5 and v[0] - st[0] > 6 else 0) + (6 if T[v] == 's' and not cell[v] else 0) + (4 if town[v] else 0) + (3 if away[v] < 5 else 0))
                if e < dist.get(v, 1e9): dist[v] = e; prev[v] = c; heapq.heappush(hq, (e, v))
        w_ = []; c = end
        while c is not None: w_.append(c); c = prev.get(c)
        w_ = w_[::-1]; way[rid] = w_; sm = nd.uniform_filter1d(np.array(w_ or [st], float), 9, axis=0, mode='nearest')
        for (ay, ax_), (by, bx) in zip(sm[:-1], sm[1:]):
            for t in (0, .5): P[int((ay + (by - ay) * t + .5) * Q), int((ax_ + (bx - ax_) * t + .5) * Q)] = True
        for a, b in w_: pc[a, b] = True
    pd = (nd.distance_transform_edt(~P) / Q).astype(np.float32); pc = pd.reshape(FH, Q, FW, Q).min((1, 3)) < 1.7; pc &= ~city & ~water; land |= pc & oldsea
    # ---- arrabales y rutas de barco
    out = []; hardold = ~oldsea & ~np.isin(T, list(SOFT)); guard = nd.binary_dilation(NO | TOWN, iterations=3) & ~oldsea | hardold & ~pc & ~land; solidS, sub, crop, lanes, roofs, info = K.arrabales(rng, X0, R0, land, city, pd.reshape(FH, Q, FW, Q).min((1, 3)), pc, SITE, CW, CH, guard, water, fbm, out); print('arrabales', info)
    bridge = (np.abs(ax - 280) < 14) & (ar > 450) & (ar < 530); firm = (land | ~oldsea & np.isin(T, list(SOFT + '_=p'))) & ~city & ~NO & (solidS == 0); routes = K.rutas(rng, X0, R0, firm, (lab == lab[0, 0]) & ~bridge if False else oldsea & ~land & ~lake & ~bridge); print('rutas', {q['id']: len(q['way']) for q in routes})
    L_ = np.zeros((FH * Q, FW * Q), bool)
    for t in lanes:
        sm = nd.uniform_filter1d(np.array(t, float), 5, axis=0, mode='nearest')
        for (ay, ax_), (by, bx) in zip(sm[:-1], sm[1:]):
            for u in (0, .5): L_[int((ay + (by - ay) * u + .5) * Q), int((ax_ + (bx - ax_) * u + .5) * Q)] = True
    pl = (nd.distance_transform_edt(~L_) / Q).astype(np.float32); lanec = pl.reshape(FH, Q, FW, Q).min((1, 3)) < .8
    # ---- fundir los biomas: qué suelo tiene cada casilla y cuánto difiere de lo que lo rodea
    look = np.full((FH, FW), -1, np.int16)
    for c, i in LKIND.items(): look[land & (kind == c)] = i
    oldsoft = ~oldsea & ~land & np.isin(T, list(SOFT)) & ~TOWN
    looks = list(LOOKS)
    for a, b in sorted(set(zip(RG[oldsoft].tolist(), T[oldsoft].tolist()))):
        m = oldsoft & (RG == a) & (T == b)
        if m.sum() > 260: look[m] = len(looks); looks.append((a, b, None))
    src_ = sources(dict(G=G, REG=REG, looks=looks)); mean = np.zeros((len(looks) + 1, 3), np.float32)
    for i, (P_, L) in src_.items(): v = np.mean([patch(a, b, P_).mean((0, 1)) for a, b in L[:6]], 0); mean[i] = v * looks[i][2] if looks[i][2] else v
    have = look >= 0; w_ = nd.gaussian_filter(have.astype(np.float32), 4.5) + 1e-4; avg = np.stack([nd.gaussian_filter(np.where(have, mean[look][..., c], 0), 4.5) / w_ for c in range(3)], -1); dif = np.where(have, np.abs(avg - mean[look]).sum(-1), 0)
    joint = nd.distance_transform_edt(~land) < 16; band = have & (dif > 7) & (land | (ar < 480) | joint); print('casillas fundidas', int(band.sum()), 'suelos', len(looks))
    jit = np.stack([fbm(rng, FH, FW, 9, 2) * 7, fbm(rng, FH, FW, 9, 2) * 7]); jy2 = np.clip(yy + jit[0], 0, FH - 1).astype(int); jx2 = np.clip(xx + jit[1], 0, FW - 1).astype(int); near = kind[jy2, jx2]; grow = np.where(land[jy2, jx2] & np.isin(near, list(GROW)), near, kind)
    # ---- letras
    g = np.where(land, kind, ' '); own = pc & land; onold = pc & ~land; paths = np.array([c.upper() for c in kind.ravel()]).reshape(kind.shape); g[own] = paths[own]; g[onold] = '_'; g[lake] = 'w'; m = (sub > 0) & land & ~own; g[m] = np.array(list(' MNOPQR'))[sub[m]]; m = solidS > 0; g[m] = np.array(list(' STUVWX'))[solidS[m]]
    for i, k in enumerate(IDS): x, r = SITE[k]; g[r - R0:r - R0 + CH, x - X0:x - X0 + CW] = str(i + 1)
    # ---- lo que crece
    dens = fbm(rng, FH, FW, 18, 3); edge = nd.distance_transform_edt(land); fp = nd.distance_transform_edt(~pc); free = land & ~city & (fp > 2.4) & (wall > 2.6) & (edge > 2.0) & (nd.distance_transform_edt(~lake) > 1.6) & (nd.distance_transform_edt(solidS == 0) > 2.4) & (crop == 0) & (pl.reshape(FH, Q, FW, Q).min((1, 3)) > 1.4) & (dens > np.where(sub > 0, .12, -9))
    for k in IDS: x, r = gates[k]; free[int(r) - R0 - 1:int(r) - R0 + 9, int(x) - X0 - 7:int(x) - X0 + 8] = False
    # el sur, de x 0 en adelante, ya planta sus propias regiones (SouthLands.Fill)
    native = (ax >= 0) & (ar >= 480) & np.isin(kind, list('ijk')); free &= ~native & np.isin(kind, list(GROW)); occ = np.zeros((FH, FW), bool); ys, xs = np.nonzero(free); order = rng.permutation(len(ys)); cnt = 0; gapmap = {}
    for i in order:
        y, x = int(ys[i]), int(xs[i]); c = grow[y, x]; gp = GAP[c]; big, small = GROW[c]; dn = dens[y, x]; forest = dn > .05
        s = rng.random(); isbig = s < (.62 if forest else .07)
        if not forest and s > .30: continue
        rr = int(math.ceil(gp if isbig else 1.6)); hit = False
        for by in range((y - rr) // 4, (y + rr) // 4 + 1):
            for bx in range((x - rr) // 4, (x + rr) // 4 + 1):
                for a, b, z in gapmap.get((by, bx), ()):
                    if (a - y) ** 2 + (b - x) ** 2 < (gp ** 2 if isbig and z else 2.4): hit = True
        if hit: continue
        gapmap.setdefault((y // 4, x // 4), []).append((y, x, isbig)); L = big if isbig else small; ws = np.array([q[2] for q in L], float); n_, fr, _ = L[int(rng.choice(len(L), p=ws / ws.sum()))]; out.append((n_, x + X0 + .5 + (rng.random() - .5) * .6, y + R0 + .9, int(rng.integers(fr)))); cnt += isbig
    for rid in IDS:
        w_ = way[rid]; sm = np.array(w_, float) if w_ else np.zeros((0, 2)); gx, gr = gates[rid]
        for i in range(12, len(w_) - 4, 16):
            y, x = w_[i]; v = sm[min(len(sm) - 1, i + 4)] - sm[max(0, i - 4)]; v = v / (np.hypot(*v) + 1e-6); s = 1 if i % 2 else -1; s = 1 if (i // 16) % 2 else -1; y, x = y + v[1] * 2.6 * s, x - v[0] * 2.6 * s
            if land[int(y), int(x)] and pd[int(y * Q), int(x * Q)] > 2.1 and not np.isin(T[int(y) - 1:int(y) + 2, int(x) - 1:int(x) + 2], list('_=p')).any(): out.append((rid + '/farola', x + X0 + .5, y + R0 + .9, 0))
        for s in (-1, 1): out += [(rid + '/estandarte', gx + s * 4.2, gr + 1.7, 0), (rid + '/brasero', gx + s * 6.2, gr + 2.7, 0)]
        for y, x in [t[-1] for t in lanes if sub[t[0]] == IDS.index(rid) + 1][::3]:
            if land[y, x - 3 if x > 3 else x] and pd[y * Q, (x - 3) * Q] > 2: out.append((rid + '/farola', x + X0 - 2.5, y + R0 + .9, 0))
        if w_: out.append((rid + '/letrero', w_[-1][1] + X0 + 3., w_[-1][0] + R0 + 1., 0))
    # las islas grandes tienen algo que ver
    for n_, x, r in (('Structures/lighthouse', 466, 488), ('Art/hut', 475, 490), ('Art/netrack', 471, 493), ('Cosa/tesoro_faro', 460, 490), ('Art/driftwood', 598, 501), ('Cosa/naufragio', 607, 497), ('Cosa/tesoro_naufragio', 611, 500), ('Art/ruin_column', -34, 496), ('Art/ruin_column_b', -24, 497), ('Art/ruin_arch', -29, 495), ('Cosa/tesoro_calavera', -29, 498), ('Structures/watchtower', 376, 485), ('Art/ruin_column', 97, 499), ('Art/driftwood', 330, 489), ('Art/ruin_arch', 232, 490), ('Art/shellhouse', 531, 487), ('Art/coral', 577, 485), ('Art/gravestone', -92, 505), ('Art/dead_tree', -150, 500)):
        near_ = np.hypot(yy + R0 - r, xx + X0 - x) + (~(land & (edge > 1.9))) * 99; y, z = np.unravel_index(near_.argmin(), near_.shape); out[:] = [q for q in out if abs(q[1] - z - X0 - .5) > 3 or not -3 < q[2] - y - R0 - 1 < 4]; out.append((n_, z + X0 + .5, y + R0 + 1., 0))
    for q in routes:
        for y, z, *_ in (q['a'], q['b']): out[:] = [p for p in out if math.hypot(p[1] - z - X0 - .5, p[2] - y - R0 - 1) > 4 or p[0].split('/')[0] in ('Cosa',)]
    def estorba(q):                                           # una farola a menos de una casilla del camino, o delante de una puerta
        if not q[0].endswith('/farola'): return False
        fy, fx = q[2] - R0 - .1, q[1] - X0; y, x = int(fy), int(fx); c = g[max(0, y - 1):y + 2, max(0, x - 1):x + 2]; return bool(((c >= 'A') & (c <= 'L') | (c == '_')).any()) or any(abs(q[1] - gates[k][0]) < 3 and -2 < q[2] - gates[k][1] < 14 for k in IDS)
    out[:] = [q for q in out if not estorba(q)]
    head = [f'FRAME {X0} {R0} {FW} {FH}'] + [f'CITY {k} {SITE[k][0]} {SITE[k][1]} {gates[k][0]} {gates[k][1]}' for k in IDS] + [f'KIND {c} {v[0]} {v[1]}' for c, v in KIND.items()] + [f"RUTA {q['id']} {q['a'][1] + X0 + .5} {q['a'][0] + R0 + .5} {q['a'][3]} {q['a'][2]} {q['b'][1] + X0 + .5} {q['b'][0] + R0 + .5} {q['b'][3]} {q['b'][2]} {q['ta'].replace(' ', '_')} {q['tb'].replace(' ', '_')} " + ';'.join(f'{b + X0 + .5:.1f},{a + R0 + .5:.1f}' for a, b in q['pts']) for q in routes] + [f'ART {a} {b:.2f} {c:.2f} {d}' for a, b, c, d in out]
    open(os.path.join(OUT, 'tierra.txt'), 'w', encoding='utf8', newline='\n').write('\n'.join(head + ['GRID'] + [''.join(r).rstrip() for r in g]) + '\n')
    pickle.dump(dict(land=land, kind=kind, pd=pd, city=city, water=water, lake=lake, oldsea=oldsea, G=G, REG=REG, pc=pc, g=g, out=out, NO=NO | TOWN, look=look, fill=look[tuple(nd.distance_transform_edt(look < 0, return_distances=False, return_indices=True))], looks=looks, mean=mean, avg=avg.astype(np.float32), band=band, crop=crop, pl=pl, solidS=solidS, roofs=roofs, routes=routes, lanec=lanec), open(TMP, 'wb'))
    hit = sorted({k_[4] for k_ in keep if (land & ~oldsea & ~pc)[max(0, k_[1] - R0):max(0, k_[3] + 1 - R0), max(0, k_[0] - X0):max(0, k_[2] + 1 - X0)].any()}); incity = sorted({k_[4] for k_ in keep if city[max(0, k_[1] - R0):max(0, k_[3] + 1 - R0), max(0, k_[0] - X0):max(0, k_[2] + 1 - X0)].any()})
    print(f'tierra nueva {int((land & oldsea & ~city).sum())} casillas (mundo viejo {int((~oldsea).sum())}), lagos {int(lake.sum())}, árboles {cnt}, plantas y piedras {len(out) - cnt}'); print('caminos', {k: (len(v) or 'SIN UNIR') for k, v in way.items()}, '| bajo ciudades:', incity, '| roza:', hit); mapa(view); return all(way.values())

SRC = {}
def sources(D):
    """para cada suelo, esquinas de cuadros puros del suelo del juego"""
    G, REG = D['G'], D['REG']; S = {}; road = nd.binary_dilation(np.isin(G, list('_=pP')), iterations=2)
    for c, (rg, ts, _) in enumerate(D['looks']):
        pure = (REG == rg) & np.isin(G, list(ts)) & ~road
        for P_ in (13, 11, 9, 7, 5, 4):
            ok = nd.minimum_filter(pure.astype(np.uint8), size=P_, origin=(-(P_ // 2), -(P_ // 2)), mode='constant') > 0; y, x = np.nonzero(ok)
            if len(y) > 40 or P_ == 4: break
        if not len(y): y, x = np.nonzero(pure)
        rng = np.random.default_rng(97 + c); i = rng.permutation(len(y))[:48]; S[c] = (P_, [(min(int(x[j]), 720 - P_), min(int(y[j]), 1120 - P_)) for j in i])
    return S
def warp(noi, px, py, pix):
    """cuánto se corre la frontera en cada punto: lenguas grandes, manchas y motas"""
    return ((noi(1, px, py, 110) - .5) * 190 + (noi(2, px, py, 37) - .5) * 90 + (noi(3, px, py, 6) - .5) * 58 + (pix - .5) * 14, (noi(3, px, py, 104) - .5) * 190 + (noi(0, px, py, 35) - .5) * 90 + (noi(1, px + 999, py, 6) - .5) * 58)
def noise():
    N = [np.random.default_rng(90 + i).random((1 << 9, 1 << 9)).astype(np.float32) for i in range(4)]
    def noi(k, px, py, cell):                                 # ruido suave sin costuras entre trozos
        fx, fy = px / cell, py / cell; x = np.floor(fx).astype(int); y = np.floor(fy).astype(int); fx = fx - x; fy = fy - y; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); a = N[k]; return (a[y & 511, x & 511] * (1 - fx) + a[y & 511, (x + 1) & 511] * fx) * (1 - fy) + (a[(y + 1) & 511, x & 511] * (1 - fx) + a[(y + 1) & 511, (x + 1) & 511] * fx) * fy
    return N, noi
def blend(D, noi, px, py, pix):
    """el suelo que toca en cada punto (corrido por la frontera) y el tinte del vecindario"""
    look, mean, avg = D['look'], D['mean'], D['avg']; cy, cx = np.clip(py // 16, 0, FH - 1), np.clip(px // 16, 0, FW - 1); own = look[cy, cx]; dx, dy = warp(noi, px, py, pix); jy = np.clip((py + dy) // 16, 0, FH - 1).astype(int); jx = np.clip((px + dx) // 16, 0, FW - 1).astype(int); LK = look[jy, jx]; own = D['fill'][cy, cx]; LK = np.where(LK < 0, own, LK)
    return own, LK, D['band'][cy, cx], (avg[cy, cx] - mean[LK]) * .34
_ck = {}
def ground(cx, cy):
    f = (os.path.join(ROOT, '..', 'Art', 'World', 'Ground', f'ground_{cx}_{cy}.png') if cy < 15 else os.path.join(OUT, '..', 'South', 'Ground', f's_{cx}_{cy - 15}.png'))
    if f not in _ck: _ck[f] = np.array(Image.open(f).convert('RGB')) if os.path.exists(f) else np.zeros((512, 512, 3), np.uint8)
    return _ck[f]
def patch(x, y, n):
    o = np.zeros((n * 16, n * 16, 3), np.uint8)
    for cy in range(y // 32, (y + n - 1) // 32 + 1):
        for cx in range(x // 32, (x + n - 1) // 32 + 1):
            a = ground(cx, cy); x0, x1, y0, y1 = max(x, cx * 32), min(x + n, cx * 32 + 32), max(y, cy * 32), min(y + n, cy * 32 + 32); o[(y0 - y) * 16:(y1 - y) * 16, (x0 - x) * 16:(x1 - x) * 16] = a[(y0 - cy * 32) * 16:(y1 - cy * 32) * 16, (x0 - cx * 32) * 16:(x1 - cx * 32) * 16]
    return o
def pick(c, i, j, n):
    """un número revuelto por casilla: sin filas repetidas"""
    h = ((np.asarray(i, np.int64) * 374761393 + np.asarray(j, np.int64) * 668265263 + (ord(c) if isinstance(c, str) else c + 65) * 2246822519) & 0xffffffff).astype(np.uint64); h = ((h ^ (h >> np.uint64(13))) * np.uint64(1274126177)) & np.uint64(0xffffffff); return ((h ^ (h >> np.uint64(16))) % np.uint64(n)).astype(np.int64)

def mapa(view):
    """el mapa pequeño: un punto por casilla, con los colores del mapa que ya había"""
    D = pickle.load(open(TMP, 'rb')); S = sources(D); src = np.array(Image.open(os.path.join(OUT, '..', 'South', 'world_full_map.png')).convert('RGB').resize((720, 1120), Image.BOX)); im = np.zeros((FH, FW, 4), np.uint8); im[..., :3] = src[2, 2]; im[..., 3] = 255; im[-R0:, -X0:, 3] = 0
    rng = np.random.default_rng(7); land, kind, water = D['land'], D['kind'], D['water']; ys_ = np.mgrid[0:FH, 0:FW][0]
    _, noi = noise(); py, px = np.mgrid[0:FH, 0:FW] * 16 + 8; own, LKm, bnd, tint = blend(D, noi, px, py, .5); far_ = np.abs(D['mean'][LKm] - D['mean'][own]).sum(-1) > 16; LKm = np.where(land | bnd & far_, LKm, -1)
    for c, (P_, L) in S.items():
        m = LKm == c; y, x = np.nonzero(m); st = P_ - 2; pal = np.array([src[b:b + P_, a:a + P_] for a, b in L]); q = pick(c, x // st, y // st, len(L)); v = pal[q, y % st + 1, x % st + 1].astype(float); tn = D['looks'][c][2]
        if tn: v *= tn
        im[y, x, :3] = v.clip(0, 255); im[y, x, 3] = 255
    g = D['g']; p = D['pc']; im[p] = (*src[tuple(np.argwhere(D['G'] == '_')[5000])], 255); lk = D['lake']; im[lk] = (54, 122, 160, 255); d = nd.distance_transform_edt(~land); sh = water & ~lk & (d < 3) & ((d < nd.distance_transform_edt(D['oldsea'])) | (im[..., 3] > 0)); im[sh & (d >= 1.5)] = (30, 84, 116, 255); im[sh & (d < 1.5)] = (40, 112, 146, 255)
    cr = D['crop'] > 0; im[cr & (ys_ % 2 == 0)] = (196, 170, 84, 255); im[cr & (ys_ % 2 == 1)] = (120, 92, 58, 255); im[D['lanec'] & land & ~p] = (150, 122, 84, 255); w_ = D['solidS']; 
    for k, rid in enumerate(IDS): im[w_ == k + 1] = (*[int(v * .92) for v in hx(STYLE[rid]['wood' if rid == 'valgrimm' else 'stone'])], 255)
    for y0, x0, y1, x1, k, _ in D['roofs']: im[y0:y1, x0:x1] = (*hx(STYLE[IDS[k]]['roof']), 255); im[y1 - 1, x0:x1] = (*hx(STYLE[IDS[k]]['plaster']), 255)
    for q in D['routes']:
        for k, (y, x) in enumerate(q['way']):
            if k % 6 < 3 and water[y, x]: im[y, x] = (206, 226, 232, 255)
    for n, x, r, _ in D['out']:
        if 'arbol' in n or 'tree' in n:
            y, x = int(r) - R0 - 1, int(x) - X0
            if 0 <= y < FH: im[y, x, :3] = (im[y, x, :3] * .62).astype(np.uint8)
    Image.fromarray(im).save(os.path.join(OUT, 'm.png'), optimize=True); os.replace(os.path.join(OUT, 'm.png'), os.path.join(OUT, 'tierra_mapa.bytes'))
    if view:
        b = Image.new('RGBA', (FW, FH)); b.paste(Image.open(os.path.join(OUT, '..', 'South', 'world_full_map.png')).convert('RGBA').resize((720, 1120), Image.BOX), (-X0, -R0)); b.alpha_composite(Image.fromarray(im)); b = b.resize((FW * 2, FH * 2), 0)
        for k in IDS: b.paste(Image.open(os.path.join(OUT, k, 'mapa.bytes')).convert('RGB').resize((CW * 2, CH * 2), Image.BOX), ((SITE[k][0] - X0) * 2, (SITE[k][1] - R0) * 2))
        b.convert('RGB').save(view)

def pinta(part, of):
    D = pickle.load(open(TMP, 'rb')); land, kind, pd, city, water, lake, oldsea = (D[k] for k in 'land kind pd city water lake oldsea'.split()); S = sources(D); looks = D['looks']; band = D['band']; crop = D['crop']; pl = D['pl']; hardd = np.minimum(nd.distance_transform_edt((D['look'] >= 0) | oldsea), 9).astype(np.float32); pics = {c: [patch(a, b, P_) for a, b in L] for c, (P_, L) in S.items()}; os.makedirs(os.path.join(OUT, 'tierra'), exist_ok=True)
    up = lambda c, n: np.repeat(np.repeat(c, n, 0), n, 1); L2 = up(land, Q); sm = nd.gaussian_filter(L2.astype(np.float32), .9 * Q); L2 = np.where(up(city, Q), True, sm > .5); sd = np.where(L2, nd.distance_transform_edt(L2), -nd.distance_transform_edt(~L2)).astype(np.float32) / Q
    wd = nd.distance_transform_edt(oldsea).astype(np.float32); seaD = nd.distance_transform_edt(~water).astype(np.float32); N, noi = noise(); kinds = sorted(KIND); ki = np.searchsorted(kinds, kind)
    old = np.zeros((FH, FW), bool); old[-R0:, -X0:] = True; touch = nd.binary_dilation(land | D['pc'], iterations=5) | band; n = tot = 0; M = 32; jobs = [(i, j) for j in range(math.ceil(FH / 32)) for i in range(math.ceil(FW / 32)) if touch[j * 32:j * 32 + 32, i * 32:i * 32 + 32].any() and not city[j * 32:j * 32 + 32, i * 32:i * 32 + 32].all()]
    for f in glob.glob(os.path.join(OUT, 'tierra', 't_*.bytes')) if part == 0 else []:
        a = os.path.basename(f)[2:-6].split('_')
        if (int(a[0]), int(a[1])) not in set(jobs): os.remove(f)
    def lerp(F, px, py, sc):                                  # muestreo suave de un campo por casillas (sc puntos por casilla)
        fx = np.clip(px / 16 * sc - .5, 0, F.shape[1] - 1.001); fy = np.clip(py / 16 * sc - .5, 0, F.shape[0] - 1.001); x = fx.astype(int); y = fy.astype(int); fx = fx - x; fy = fy - y; return (F[y, x] * (1 - fx) + F[y, x + 1] * fx) * (1 - fy) + (F[y + 1, x] * (1 - fx) + F[y + 1, x + 1] * fx) * fy
    for i, j in jobs[part::of]:
        py, px = np.mgrid[j * 512:j * 512 + 512, i * 512:i * 512 + 512]; pix = N[0][(py * 7 + (px >> 9) * 131) & 511, (px + (py >> 9) * 57) & 511]; cy, cx = py // 16, px // 16; cy = np.minimum(cy, FH - 1); cx = np.minimum(cx, FW - 1)
        wob = (noi(1, px, py, 7) - .5) * .55; s = lerp(sd, px, py, Q) + wob; p = lerp(pd, px, py, Q) + (noi(2, px, py, 8) - .5) * .7; isold = old[cy, cx] & ~oldsea[cy, cx]; im = np.zeros((512, 512, 4), np.uint8); ln = s > 0
        # el tejido del suelo
        jx = np.clip((px + (noi(1, px, py, 48) - .5) * 60 + (noi(2, px, py, 9) - .5) * 18) // 16, 0, FW - 1).astype(int); jy = np.clip((py + (noi(3, px, py, 48) - .5) * 60 + (noi(0, px, py, 9) - .5) * 18) // 16, 0, FH - 1).astype(int); K = ki[jy, jx]; own, LK, bnd, tint = blend(D, noi, px, py, pix); far_ = np.abs(D['mean'][LK] - D['mean'][own]).sum(-1) > 16; soil = np.zeros((512, 512, 3), np.uint8)
        mix = isold & ~ln & bnd & (lerp(hardd, px, py, 1) > .9 + noi(2, px, py, 9) * .8); want = ln | mix & far_
        for t in np.unique(LK[want]) if want.any() else []:
            P_ = S[t][0]; bl = 3 if P_ > 5 else 1; st = (P_ - bl) * 16; am = 34 if P_ > 5 else 10; qx = px + (noi(2, px, py, 21) - .5) * am; qy = py + (noi(3, px, py, 21) - .5) * am; tx = np.floor(qx / st).astype(int); ty = np.floor(qy / st).astype(int); q = pick(chr(65 + t), tx, ty, len(pics[t])); m = (LK == t) & want; ux = np.clip(px - tx * st + bl * 8, 0, P_ * 16 - 1); uy = np.clip(py - ty * st + bl * 8, 0, P_ * 16 - 1); A_ = np.stack(pics[t]) if not isinstance(pics[t], np.ndarray) else pics[t]; pics[t] = A_
            v = A_[q[m], uy[m], ux[m]].astype(np.float32); tn = looks[t][2]; soil[m] = (v * tn).clip(0, 255) if tn else v
        keep_ = mix & ~far_
        if keep_.any(): op = np.zeros((512, 512, 3), np.uint8); a0, b0 = i * 32 + X0, j * 32 + R0; xa, ya = max(a0, 0), max(b0, 0); q_ = patch(xa, ya, 32); op[(ya - b0) * 16:, (xa - a0) * 16:] = q_[:512 - (ya - b0) * 16, :512 - (xa - a0) * 16]; soil[keep_] = op[keep_]
        z = bnd & (ln | mix); soil[z] = np.clip(soil[z] + np.floor(tint[z] / 7 + pix[z][:, None]) * 7, 0, 255); im[mix, :3] = soil[mix]; im[mix, 3] = 255
        # huertas y sendas
        cj = np.clip((py + (noi(1, px, py, 7) - .5) * 9) // 16, 0, FH - 1).astype(int); ci_ = np.clip((px + (noi(2, px, py, 7) - .5) * 9) // 16, 0, FW - 1).astype(int); cp = np.where(ln, crop[cj, ci_], 0)
        for t in np.unique(cp[cp > 0]):
            m = cp == t; SO, DK, PL, TP = [np.array(hx(q), np.uint8) for q in K_.CROP[t - 1]]; ry = py % 12; rx = px // 6; on = N[1][(py // 12) & 511, rx & 511]; soil[m] = SO; soil[m & (ry > 9)] = DK; g1 = m & (ry < 9) & (on < .93) & ((px % 6) != 5) & ((ry > 1) | (on < .5)); soil[g1] = PL; soil[g1 & (ry < 4) & (px % 6 < 4)] = TP; soil[g1 & (ry > 6)] = (PL * .72).astype(np.uint8)
        lp = lerp(pl, px, py, Q) + (noi(3, px, py, 6) - .5) * .6; m = ln & (lp < .8) & (cp == 0); dc = np.array([hx(K_.DIRT.get(c, '8b6f4c')) for c in kinds], np.float32)[K]; soil[m] = (dc * (1 + (pix[..., None] > .9) * .1 - (pix[..., None] < .16) * .14))[m].clip(0, 255).astype(np.uint8); m = ln & (lp >= .8) & (lp < 1.05) & (pix < .5) & (cp == 0); soil[m] = (soil[m] * .5 + dc[m] * .45).astype(np.uint8)
        im[ln, :3] = soil[ln]; im[ln, 3] = 255; col = lambda T_, df: np.array([hx(T_.get(c, df)) for c in kinds], np.uint8)[K]
        # la orilla: una franja estrecha de arena y su borde
        so = lerp(seaD, px, py, 1); beach = 1.0 + noi(3, px, py, 90) * 1.3; near = ln & (s < beach) & (so < 4); sand = col(SAND, 'd2c08c').astype(np.float32); sand *= (1 + (pix[..., None] > .85) * .06 - (pix[..., None] < .1) * .08 - (s[..., None] < .35) * .12); im[near, :3] = sand[near].clip(0, 255); e = near & (s > beach - .14); im[e, :3] = col(EDGE, '6f7f4a')[e]
        # el camino
        okp = (ln | isold); pk = np.array([hx(PATHC.get(c, 'a49a88')) for c in kinds], np.float32)[K]; row = py // 10; o = (row % 2) * 7; cc = (px + o) // 14; e = (py % 10 == 9) | ((px + o) % 14 == 13); rr = ((row * 7919 + cc * 104729).astype(np.uint32) * np.uint32(2654435761)).astype(np.float32) / 4294967296.; w1 = (p < 1.5 - (rr > .8) * .5) & okp; w0 = (p < 2.0) & okp & ~w1
        im[w0 & (pix > .25), :3] = col(EDGE, '6f7f4a')[w0 & (pix > .25)]; im[w0 & (pix > .25), 3] = 255; v = pk * np.where(e, .72, .94 + (rr > .65) * .08 - (rr < .25) * .08)[..., None]; im[w1, :3] = v[w1].clip(0, 255); im[w1, 3] = 255; inn = city[cy, cx]; im[inn, :3] = (pk[inn] * .7).astype(np.uint8); im[inn, 3] = 255
        # hacia el suelo viejo se deshace en motas
        fd = ln & isold & ~(bnd & (LK >= 0)) & (s < 3.2) & (so > 1.6) & ~w1 & ~inn; im[fd & (noi(1, px, py, 5) * 1.6 + pix * 1.4 > s)] = 0
        # el agua
        ow = lerp(wd, px, py, 1); sw = ~ln & ~isold & ~w1 & oldsea[cy, cx]; mine = (-s < ow + .3) | ~old[cy, cx]; d = -s + (pix - .5) * .12; lk = lake[cy, cx]; 
        for lim, c in SEA[::-1]: im[sw & mine & (d < lim)] = (*c, 255)
        dl = sw & lk & (d >= 2.3); im[dl] = (30, 88, 120, 255); im[dl & (pix > .985)] = (58, 128, 156, 255); foam = sw & mine & ~lk & (abs(d - .95) < .09) & (((px + py * 3) // 9 % 4) != 0); im[foam] = (206, 232, 236, 255)
        if not im[..., 3].any(): continue
        b = io.BytesIO(); Image.fromarray(im).quantize(220, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.NONE).save(b, 'PNG'); open(os.path.join(OUT, 'tierra', f't_{i}_{j}.bytes'), 'wb').write(b.getvalue()); tot += b.tell(); n += 1
    print(f'parte {part}: {n} trozos, {tot // 1024} KB')
if __name__ == '__main__':
    a = sys.argv[1:]
    if a[0] == 'plan':
        sea = Image.open(os.path.join(ROOT, '..', 'Art', 'World', 'Ground', 'ground_0_0.png')).convert('RGB').crop((0, 0, 256, 256)); sea.save(os.path.join(OUT, 'mar.png')); os.replace(os.path.join(OUT, 'mar.png'), os.path.join(OUT, 'mar.bytes')); sys.exit(0 if plan(a[1] if len(a) > 1 else None) else 1)
    pinta(int(a[1]), int(a[2]))
