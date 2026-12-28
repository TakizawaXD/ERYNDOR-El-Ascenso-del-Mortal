"""Puertos de las seis capitales y del pueblo del comienzo, y las travesias largas entre ellos (2026-12-28), por mar abierto y lejos de la costa.
Salida: Resources/Reinos/mares.txt   PUERTO id x fila dx dr NOMBRE  /  MAR a b x,r;x,r;...      python mares.py [mapa.png]"""
import os, sys, math, itertools
from multiprocessing import Pool
import numpy as np, scipy.ndimage as nd
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); RES = os.path.join(HERE, '..', '..', 'Assets', 'Game', 'Resources'); X0, R0, FW, FH = -240, -230, 960, 1350
NAME = dict(puerto='PUERTO_DE_LAS_RUINAS', valtherion='VALTHERION', aurelith='AURELITH', noxheim='NOXHEIM', valgrimm='VALGRIMM', mirasol='MIRASOL', ytzala='YTZALÁ')
def load():
    w = open(os.path.join(RES, '..', 'Levels', 'World2.txt'), encoding='utf8').read().split('\n'); s = [i for i, l in enumerate(w) if l.startswith('TERRAIN')][0]; so = open(os.path.join(RES, 'South', 'south.txt'), encoding='utf8').read().split('\n'); k = so.index('TERRAIN') + 1
    T = np.full((FH, FW), 'O'); T[-R0:, -X0:] = np.array([list(l[:720].ljust(720, 'O')) for l in w[s + 1:s + 481]] + [list(l[:720].ljust(720, 'O')) for l in so[k:k + 640]])
    L = open(os.path.join(RES, 'Reinos', 'tierra.txt'), encoding='utf8').read().replace('\r', '').split('\n'); gi = L.index('GRID') + 1; soil = {'_': '_', 'w': 'w'}; art = np.zeros((FH, FW), bool); gates = {}
    for l in L[:gi - 1]:
        p = l.split(' ')
        if p[0] == 'CITY': gates[p[1]] = (int(float(p[5])) - R0, int(float(p[4])) - X0); soil[str(len(gates))] = 'p'
        elif p[0] == 'KIND': soil[p[1]] = p[3]; soil[p[1].upper()] = '_'
        elif p[0] == 'ART': y, x = int(float(p[3])) - R0, int(float(p[2])) - X0; art[max(0, y - 1):y + 2, max(0, x - 1):x + 2] = True
        elif p[0] == 'RUTA': [art.__setitem__((slice(int(float(p[b])) - R0 - 8, int(float(p[b])) - R0 + 9), slice(int(float(p[a])) - X0 - 8, int(float(p[a])) - X0 + 9)), True) for a, b in ((2, 3), (6, 7))]
    for i in range(6): soil[chr(ord('M') + i)] = 'g'; soil[chr(ord('S') + i)] = '#'
    for r in range(FH):
        l = L[gi + r] if gi + r < len(L) else ''
        for x, c in enumerate(l[:FW]):
            if c != ' ': T[r, x] = soil.get(c, 'g')
    return T, art, gates
def reach(ok, start, limit):
    """distancia a pie / por agua desde un punto (Dijkstra en 8 direcciones por barridos)"""
    import heapq
    d = {start: 0.}; hq = [(0., start)]
    while hq:
        q, c = heapq.heappop(hq)
        if q > d[c] or q > limit: continue
        for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            v = (c[0] + a, c[1] + b)
            if 0 <= v[0] < FH and 0 <= v[1] < FW and ok[v] and q + 1 < d.get(v, 1e9): d[v] = q + 1; heapq.heappush(hq, (q + 1, v))
    return d
G = {}
def init(c, k): G['cost'] = c; G['pts'] = k
def way(ab):
    """en una rejilla de 4x4, con el coste mas bajo lejos de la costa"""
    import heapq
    a, b = ab; cost = G['cost']; s, g = [(y // 4, x // 4) for y, x in (G['pts'][a], G['pts'][b])]; d = {s: 0.}; pv = {}; hq = [(0., s)]
    while hq:
        q, c = heapq.heappop(hq)
        if c == g: break
        if q > d[c]: continue
        for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)):
            v = (c[0] + i, c[1] + j)
            if not (0 <= v[0] < cost.shape[0] and 0 <= v[1] < cost.shape[1]) or cost[v] > 1e6: continue
            e = q + math.hypot(i, j) * cost[v]
            if e < d.get(v, 1e18): d[v] = e; pv[v] = c; heapq.heappush(hq, (e, v))
    else: return a, b, None
    w = [g]
    while w[-1] in pv: w.append(pv[w[-1]])
    w = np.array(w[::-1], float) * 4 + 2; w = np.vstack([[G['pts'][a]], w[1:-1], [G['pts'][b]]]); return a, b, nd.uniform_filter1d(w, 5, axis=0, mode='nearest')
if __name__ == '__main__':
    T, art, gates = load(); sea = T == 'O'; lab, _ = nd.label(sea); big = lab == np.bincount(lab[sea]).argmax(); clear = nd.distance_transform_edt(big); firm = ~sea & ~np.isin(T, list('wWcC#~L')) ; ok3 = nd.binary_erosion(firm & ~art, np.ones((3, 3), bool)); print({c: int((T == c).sum()) for c in np.unique(T)})
    gates['puerto'] = (449 - R0, 460 - X0); out = []; dock = {}
    for id_, (gy, gx) in gates.items():
        st = min(((abs(y - gy) + abs(x - gx), (y, x)) for y in range(gy - 6, gy + 9) for x in range(gx - 6, gx + 7) if firm[y, x]), default=None); near = reach(firm, st[1], 420); best = None
        for (y, x), q in near.items():
            if not ok3[y, x] or best and q >= best[0]: continue
            for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if y + a * 14 < FH and all(T[y + a * k, x + b * k] != '#' for k in (1, 2)) and all(big[y + a * k, x + b * k] for k in range(3, 13)) and clear[y + a * 11, x + b * 11] > 6: best = (q, y, x, a, b); break
        if not best: print('SIN COSTA', id_, len(near)); continue
        q, y, x, a, b = best; dock[id_] = (y + a * 11, x + b * 11); out.append(f'PUERTO {id_} {x + X0 + .5} {y + R0 + .5} {b} {a} {NAME[id_]}'); print(id_, 'a', q, 'pasos de la puerta', x + X0, y + R0, (b, a))
    m = nd.minimum_filter(clear, 5)[2::4, 2::4]; h, w = m.shape; yy, xx = np.mgrid[0:h, 0:w]; edge = np.minimum(np.minimum(yy, h - 1 - yy), np.minimum(xx, w - 1 - xx)); cost = np.where((m < 1.6) | (edge < 4), 1e9, 1 + 14 / (1 + m * .35))
    for y, x in dock.values(): cost[max(0, y // 4 - 2):y // 4 + 3, max(0, x // 4 - 2):x // 4 + 3] = np.minimum(cost[max(0, y // 4 - 2):y // 4 + 3, max(0, x // 4 - 2):x // 4 + 3], 40)
    im = np.zeros((FH, FW, 3), np.uint8); im[...] = (90, 130, 80); im[sea] = (40, 80, 130); im[T == 'p'] = (200, 190, 150)
    with Pool(5, init, (cost, dock)) as pool:
        for a, b, p in pool.imap(way, list(itertools.combinations(dock, 2))):
            if p is None: print('SIN RUMBO', a, b); continue
            L = np.hypot(*np.diff(p, axis=0).T).sum(); dry = sum(not big[int(y), int(x)] for y, x in p); print(a, b, int(L), 'secos', dry); out.append(f'MAR {a} {b} ' + ';'.join(f'{x + X0:.1f},{y + R0:.1f}' for y, x in p[::2].tolist() + [p[-1].tolist()]))
            for y, x in p: im[int(y) - 1:int(y) + 2, int(x) - 1:int(x) + 2] = (255, 220, 120)
    for y, x in dock.values(): im[y - 6:y + 7, x - 6:x + 7] = (240, 60, 60)
    open(os.path.join(RES, 'Reinos', 'mares.txt'), 'w', encoding='utf8', newline='\n').write('\n'.join(out) + '\n')
    if len(sys.argv) > 1: Image.fromarray(im).save(sys.argv[1])
