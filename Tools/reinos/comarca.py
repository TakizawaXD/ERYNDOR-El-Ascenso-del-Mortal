"""Lo que rodea a las capitales y une los continentes (2026-12-26): murallas que siguen el terreno, arrabales, granjas, islas, muelles y rutas de barco.
Lo usa tierra.py.   python comarca.py arte   dibuja muralla, torreón y barco"""
import os, io, sys, math, heapq, random
import numpy as np
from PIL import Image
from scipy import ndimage as nd
import arte as A, jardin as J
from arte import IDS, OUT, STYLE, C, DARK, ramp, hx, bricks, planks
# ------------------------------------------------------------ dibujos
def muralla(rid):
    """32 tramos de 16 × 34: 16 según los vecinos (1 norte, 2 este, 4 sur, 8 oeste) y otros 16 con contrafuerte, saetera y farol. Arriba el adarve de losas
    entre dos hileras de almenas, abajo el frente de sillares con cornisa y zócalo (2026-12-26)"""
    st = STYLE[rid]; wood = rid == 'valgrimm'; S = ramp(st['wood']) if wood else J.materia(rid); N = (236, 243, 250); out = []
    for v in range(32):
        m = v & 15; c = C(16, 34)
        if wood:                                              # empalizada de troncos iguales, con nieve en las puntas
            for x in range(0, 16, 4): c.rect(x, 12, 4, 22, S[3]); c.rect(x, 12, 1, 22, S[5]); c.rect(x + 3, 12, 1, 22, S[1])
            c.rect(0, 19, 16, 2, S[1]); c.rect(0, 18, 16, 1, S[4]); c.rect(0, 28, 16, 2, S[1]); c.rect(0, 0, 16, 12, S[2]); [c.rect(0, y, 16, 1, S[1]) for y in (3, 7, 11)]; [c.rect(0, y, 16, 1, S[4]) for y in (0, 4, 8)]
        else:
            c.rect(0, 0, 16, 16, S[2]); [c.rect(x + (y // 8 % 2) * 4 - 4, y, 7, 7, S[3]) or c.rect(x + (y // 8 % 2) * 4 - 4, y, 7, 1, S[4]) for y in (0, 8) for x in (0, 8, 16)]
            for q, y in enumerate(range(18, 32, 5)): [c.rect(x - (q % 2) * 4, y, 7, 4, S[3 + (q % 2 == 0 and x == 8)]) or c.rect(x - (q % 2) * 4, y, 7, 1, S[4]) for x in (0, 8, 16)]; c.rect(0, y + 4, 16, 1, S[1])
            [c.rect(x + 7 - (q % 2) * 4, y, 1, 4, S[1]) for q, y in enumerate(range(18, 32, 5)) for x in (0, 8, 16)]
        c.rect(0, 15, 16, 1, S[5]); c.rect(0, 16, 16, 1, S[4]); c.rect(0, 17, 16, 1, S[0]); c.rect(0, 31, 16, 1, S[4]); c.rect(0, 32, 16, 2, S[1])
        if v > 15 and not m & 4: c.rect(5, 16, 6, 16, S[3]); c.rect(5, 16, 1, 16, S[5]); c.rect(10, 16, 1, 16, S[1]); c.rect(4, 29, 8, 5, S[4]); c.rect(4, 33, 8, 1, S[1]); c.rect(7, 20, 2, 7, DARK) if v % 3 else (c.rect(6, 20, 4, 6, (62, 58, 76)), c.rect(7, 21, 2, 4, hx(st['glow'])))
        if not m & 1: c.rect(0, 0, 16, 1, A.DARK); [c.rect(i, 1, 5, 4, S[4]) or c.rect(i, 1, 5, 1, N if wood else S[5]) or c.rect(i, 5, 5, 1, S[1]) for i in (1, 9)]
        if not m & 4: [c.rect(i, 9, 5, 6, S[4]) or c.rect(i, 9, 5, 1, N if wood else S[5]) or c.rect(i, 14, 5, 1, S[2]) for i in (1, 9)]
        if not m & 2: [c.rect(11, j, 4, 5, S[4]) or c.rect(11, j, 4, 1, N if wood else S[5]) for j in (1, 9)]; c.rect(15, 0, 1, 34, A.DARK)
        if not m & 8: [c.rect(1, j, 4, 5, S[4]) or c.rect(1, j, 4, 1, N if wood else S[5]) for j in (1, 9)]; c.rect(0, 0, 1, 34, A.DARK)
        out.append(c)
    return A.strip(out)
def torreon(rid): return J.torre(rid, 28, 48, 32)
def barco():
    c = C(84, 78); W = ramp('8a5630'); V = ramp('efe6d2'); 
    for j in range(16): a = 8 + j * .7; b = 76 - j * .5; c.rect(a, 54 + j, b - a, 1, W[4 if j < 2 else 3 if j % 4 else 1])
    c.rect(4, 49, 12, 6, W[3]); c.rect(4, 49, 12, 1, W[5]); c.rect(66, 47, 14, 8, W[3]); c.rect(66, 47, 14, 1, W[5]); [c.rect(22 + i * 9, 60, 3, 3, (240, 200, 110)) for i in range(5)]
    for mx, top, w in ((28, 10, 26), (54, 6, 30)):
        c.rect(mx, top, 2, 48 - top + 6, W[1])
        for y0, h, ww in ((top + 4, 16, w * .8), (top + 22, 20, w)):
            for j in range(h): k = math.sin(j / h * math.pi) * 3; c.rect(mx + 1 - ww / 2 + k, y0 + j, ww, 1, V[5 if j < 2 else 4 if j < h * .6 else 3])
        c.rect(mx + 2, top - 5, 9, 5, (190, 50, 56))
    c.outline(); [c.rect(2 + i, 70, 6, 1, (214, 236, 240)) for i in range(0, 78, 8)]; return c
def dibuja():
    def save(c, *p): b = io.BytesIO(); c.img().save(b, 'PNG', optimize=True); open(os.path.join(OUT, *p) + '.bytes', 'wb').write(b.getvalue())
    save(barco(), 'barco'); S = Image.new('RGBA', (900, 420), (84, 120, 84, 255))
    for i, r in enumerate(IDS):
        m, t = muralla(r), torreon(r); save(m, r, 'muralla'); save(t, r, 'torreon'); g = m.img(); x0 = 10 + i % 3 * 300; y0 = 20 + i // 3 * 130; cells = [(x, y) for x in range(8) for y in range(5) if x in (0, 7) or y in (0, 4) and x != 4]
        for x, y in sorted(cells, key=lambda q: q[1]): k = sum(b for b, d in ((1, (0, -1)), (2, (1, 0)), (4, (0, 1)), (8, (-1, 0))) if (x + d[0], y + d[1]) in cells); S.alpha_composite(g.crop((k * 16, 0, k * 16 + 16, 34)), (x0 + x * 16, y0 + y * 16 + 10))
        S.alpha_composite(t.img(), (x0 + 150, y0 + 10))
    S.alpha_composite(barco().img(), (60, 300)); return S
# ------------------------------------------------------------ cultivos: tierra, surco, mata, fruto
CROP = [('6e5236', '5a422c', 'b08f38', 'ecd06c'), ('6b5a48', '57493a', '6f8f58', 'b79ae6'), ('3c3338', '2e272e', '4f5f3e', 'dd7a30'), ('5c4a40', '4a3b33', '5c9468', 'b4dca4'), ('8a6236', '724f2a', '5f8f3a', 'f4c430'), ('5e4a30', '4b3a26', '3f8a3c', 'e8d768')]
DIRT = {'a': '8b6f4c', 'b': 'a08a68', 'c': '574c58', 'd': 'a39a96', 'e': 'b58a56', 'f': '7f6844', 'l': 'b89c68'}

def cerca(ok, start, goal, limit=60, cost=None):
    """camino corto de una casilla a la meta más cercana"""
    dist = {start: 0.}; prev = {}; hq = [(0., start)]
    while hq:
        d, c = heapq.heappop(hq)
        if d > dist[c]: continue
        if goal[c]:
            w = [c]
            while c in prev: c = prev[c]; w.append(c)
            return w[::-1]
        if d > limit: return None
        for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)):
            v = (c[0] + a, c[1] + b)
            if not (0 <= v[0] < ok.shape[0] and 0 <= v[1] < ok.shape[1]) or not (ok[v] or goal[v]): continue
            e = d + math.hypot(a, b) * (1 if cost is None else cost[v])
            if e < dist.get(v, 1e9): dist[v] = e; prev[v] = c; heapq.heappush(hq, (e, v))
    return None
def size(n):
    r, k = n.split('/'); f = os.path.join(OUT, r, k + '.bytes'); f = f if os.path.exists(f) else os.path.join(OUT, '..', 'South', r, k + '.png'); w, h = Image.open(f).size; return (w // 8 if k == 'windmill' else w) / 16., h / 16.
def arrabales(rng, X0, R0, land, city, pd, pc, SITE, CW, CH, guard, water, fbm, out):
    """devuelve: murallas+casas (sólido, 1..6), suelo del arrabal (1..6), cultivo (1..6), sendas (lista de caminos), y colores para el mapa"""
    FH, FW = land.shape; yy, xx = np.mgrid[0:FH, 0:FW]; solid = np.zeros((FH, FW), np.int8); sub = solid.copy(); crop = solid.copy(); lane = np.zeros((FH, FW), bool); lanes = []; roofs = []; info = {}; coast = nd.distance_transform_edt(~water)
    for i, rid in enumerate(IDS):
        x, r = SITE[rid]; d = np.hypot(np.maximum(np.maximum(x - X0 - xx, xx - (x - X0) - CW + 1), 0), np.maximum(np.maximum(r - R0 - yy, yy - (r - R0) - CH + 1), 0)); mine = city & (d == 0)
        gy = r - R0 + CH; row = np.nonzero(pc[gy + 1, x - X0:x - X0 + CW])[0]; gx = x - X0 + (row.mean() if len(row) else CW / 2)
        # trazado a escuadra (2026-12-26): bloques de seis casillas desde la muralla de la ciudad; tramos rectos largos, esquinas limpias, sin dientes
        base = land & ~guard & ~city; Bk = 6; n_ = 4; oy, ox = r - R0 - n_ * Bk, x - X0 - n_ * Bk; bh, bw = CH // Bk + 2 * n_, -(-CW // Bk) + 2 * n_; blk = np.zeros((bh, bw), bool); fit = base | mine
        for b in range(bh):
            for q in range(bw): ya, xa = oy + b * Bk, ox + q * Bk; blk[b, q] = ya >= 0 and xa >= 0 and fit[ya:ya + Bk, xa:xa + Bk].all()
        core = np.zeros((bh, bw), bool); core[n_:bh - n_, n_:bw - n_] = True; blk |= core; blk = nd.binary_opening(blk, np.ones((3, 3), bool)) | core
        for _ in range(3): lado = sum(np.roll(blk, *s_) for s_ in ((1, 0), (-1, 0), (1, 1), (-1, 1))); blk &= (lado > 1) | core                            # fuera los salientes de un bloque
        a = np.zeros((FH, FW), bool); a[oy:oy + bh * Bk, ox:ox + bw * Bk] = np.kron(blk, np.ones((Bk, Bk), bool)); a &= fit; lab, _ = nd.label(a); a = (lab == lab[r - R0 + 3, x - X0 + 3]) & ~mine; w = np.full((FH, FW), 24.)
        wl = a & nd.binary_dilation(~a & ~city, np.ones((3, 3), bool)); gate = pd < 3.0; wl &= ~gate & ~pc
        # portillos: uno en mitad de cada costado sin puerta, donde al otro lado se pueda andar
        ys, xs = np.nonzero(wl & (np.hypot(xx - gx, yy - gy) > 40) & (coast > 5)); picks = []
        for ty, tx in ((r - R0 + CH / 2, x - X0 - 24), (r - R0 + CH / 2, x - X0 + CW + 24), (r - R0 - 24, x - X0 + CW / 2)):
            for j in np.argsort(np.hypot(ys - ty, xs - tx)):
                if all(math.hypot(ys[j] - p[0], xs[j] - p[1]) > 45 for p in picks): picks.append((ys[j], xs[j])); break
        for p in picks: wl &= np.hypot(yy - p[0], xx - p[1]) > 2.2
        lab, k = nd.label(wl, np.ones((3, 3))); sz = nd.sum(wl, lab, range(1, k + 1)); wl = np.isin(lab, 1 + np.flatnonzero(sz >= 7)); solid[wl] = i + 1; sub[a & ~wl] = i + 1
        P = np.pad(wl, 1); mask = P[:-2, 1:-1] * 1 + P[1:-1, 2:] * 2 + P[2:, 1:-1] * 4 + P[1:-1, :-2] * 8; tw = []; ys, xs = np.nonzero(wl); mk = mask[ys, xs]; near = np.minimum(pd[ys, xs], np.min([np.hypot(ys - p[0], xs - p[1]) for p in picks] + [np.full(len(ys), 99.)], axis=0) + .6)
        # torres: en los cabos de cada puerta, en las esquinas y luego a compás de doce casillas
        esq = np.isin(mk, (3, 6, 9, 12))
        for turno, hueco in ((near < 4.2, 3.5), (esq, 4.5), (np.ones(len(ys), bool), 12)):
            for j in np.flatnonzero(turno):
                if all(math.hypot(ys[j] - p[0], xs[j] - p[1]) >= hueco for p in tw): tw.append((ys[j], xs[j]))
        tw = set(tw)
        for y, z in zip(ys, xs): out.append((f'{rid}/torreon' if (y, z) in tw else f'{rid}/muralla', z + X0 + .5, y + R0 + (1.15 if (y, z) in tw else 1.), 0 if (y, z) in tw else int(mask[y, z]) + 16 * ((y + z) % 4 == 0)))
        # ---- casas, graneros y campos
        dw = nd.distance_transform_edt(~wl); free = a & (dw > 1.8) & (pd > 2.6) & (d > 2.5) & (coast > 3); far = base & ~a & (d > w + 3) & (d < w + 17) & (coast > 3.5) & (pd > 2.8) & (nd.distance_transform_edt(~a) > 2.5); far &= sub == 0; occ = np.zeros((FH, FW), bool); n = [0, 0, 0]
        def put(name, ok, score, up=3, door=True):
            sw, sh = size(name); hw = max(1, int(math.ceil(sw / 2 - .35))); ys, xs = np.nonzero(ok & ~occ)
            for j in np.argsort(score[ys, xs] + rng.random(len(ys)) * 7)[:900]:
                y, z = int(ys[j]), int(xs[j]); q = (slice(y - up, y + 3), slice(z - hw - 1, z + hw + 2))
                if y - up < 0 or z - hw < 1 or not ok[q].all() or occ[q].any(): continue
                occ[y - up:y + 2, z - hw - 1:z + hw + 2] = True; solid[y - 1:y + 1, z - hw + (sw % 2 < 1):z + hw + 1] = i + 1; out.append((name, z + X0 + .5, y + R0 + 1., int(rng.integers(8)) if 'windmill' in name else 0)); roofs.append((y - max(1, int(sh * .55)), z - hw, y + 1, z + hw + 1, i, 'casa'))
                if door: todo.append((y + 1, z))
                return y, z
        todo = []; put(f'{rid}/taberna', free, pd + np.hypot(xx - gx, yy - gy) * .3)
        for k in range(17): n[0] += put(f'{rid}/casa{1 + k % 3}', free, pd * (1 if k < 11 else .15)) is not None
        put(f'{rid}/almacen', free, -d, 5) or put(f'{rid}/almacen', far, d, 5)
        if rid in ('valtherion', 'aurelith', 'mirasol'): put('Structures/windmill', far, d) or put('Structures/windmill', free, -d)
        for k in range(3): put(f'{rid}/casa3', far, d)
        for k, (ok, most) in enumerate(((free, 7), (far, 6))):
            got = 0; ys, xs = np.nonzero(ok & ~occ)
            for j in rng.permutation(len(ys))[:1500]:
                if got >= most: break
                y, z = int(ys[j]), int(xs[j]); hh, ww = int(rng.integers(5, 9)), int(rng.integers(7, 14)); q = (slice(y, y + hh), slice(z, z + ww))
                if y + hh >= FH or z + ww >= FW or not ok[q].all() or occ[q].any(): continue
                yq, xq = np.mgrid[0:hh, 0:ww]; e = ((xq - ww / 2 + .5) / (ww / 2)) ** 4 + ((yq - hh / 2 + .5) / (hh / 2)) ** 4 < 1.25; crop[q][e] = i + 1; occ[max(0, y - 1):y + hh + 1, max(0, z - 1):z + ww + 1] = True; got += 1; todo.append((y + hh, z + ww // 2)); 
                if got % 2: out.append((('Art/haystack', 'Art/cart')[got // 2 % 2], z + X0 - .4, y + R0 + hh * .5, 0))
            n[1 + k] = got
        put('Props/well', free, pd, 1, False); walk = base & (solid == 0) & (crop == 0); goal = pc | lane; cost = 1 + (~walk) * 50 + nd.gaussian_filter(rng.random((FH, FW)), 2) * 2
        for q in sorted(todo, key=lambda q: pd[q]):
            t = cerca(walk, q, goal, 80, cost)
            if t:
                lanes.append(t)
                for c in t: lane[c] = goal[c] = True
        info[rid] = dict(muralla=int(wl.sum()), torres=len(tw), casas=n[0], campos=n[1] + n[2], portillos=len(picks))
    return solid, sub, crop, lanes, roofs, info
# ------------------------------------------------------------ el mar entre los continentes
ISLES = [(470, 490, 14, 9, 'l'), (330, 488, 9, 5, 'l'), (352, 499, 5, 4, 'l'), (374, 486, 15, 9, 'l'), (398, 501, 6, 4, 'l'), (420, 480, 5, 3.4, 'l'), (438, 504, 7, 4, 'l'), (502, 506, 6, 4, 'l'), (532, 487, 13, 8, 'l'), (553, 502, 5, 3.4, 'l'), (577, 484, 7, 4.4, 'l'), (606, 498, 12, 7, 'l'), (642, 486, 7, 4, 'l'), (668, 499, 5, 3.4, 'l'),
         (-150, 500, 9, 6, 'c'), (-120, 489, 6, 4, 'c'), (-96, 500, 14, 8, 'c'), (-62, 492, 5, 3.4, 'c'), (-28, 498, 13, 8, 'f'), (8, 488, 9, 5, 'f'), (36, 502, 6, 4, 'f'), (64, 488, 5, 3.4, 'l'), (97, 498, 16, 9, 'l'), (130, 487, 5, 3.4, 'l'), (232, 490, 8, 5, 'l'), (250, 503, 5, 3.4, 'l')]
PORTS = [('faro_norte', (480, 462), (470, 482), 'ISLA DEL FARO', 'PUERTO DE LAS RUINAS'), ('faro_sur', (470, 499), (520, 524), 'LA COSTA DEL SUR', 'ISLA DEL FARO'), ('naufragio', (483, 490), (596, 498), 'ISLA DEL NAUFRAGIO', 'ISLA DEL FARO'),
         ('calavera_norte', (-40, 466), (-28, 491), 'ISLA CALAVERA', 'LA COSTA DE NOXHEIM'), ('calavera_sur', (-28, 505), (-50, 568), 'LA COSTA DE YTZALÁ', 'ISLA CALAVERA'), ('norte', (150, 466), (212, 535), 'MUELLE DEL NORTE', 'LA COSTA DE VALTHERION')]
def rutas(rng, X0, R0, firm, sea):
    """muelles en la orilla y el rumbo de cada barco por agua abierta"""
    FH, FW = firm.shape; F3 = nd.binary_erosion(firm, np.ones((3, 3), bool)); clear = nd.distance_transform_edt(sea); wob = nd.gaussian_filter(rng.random((FH, FW)), 5); wob = (wob - wob.min()) / np.ptp(wob); used = []; out = []
    def shore(x, r):
        best = None
        for y in range(max(4, r - R0 - 34), min(FH - 9, r - R0 + 35)):
            for z in range(max(8, x - X0 - 34), min(FW - 9, x - X0 + 35)):
                if not F3[y, z]: continue
                q = math.hypot(y + R0 - r, z + X0 - x)
                if best and q >= best[0] or any(math.hypot(y - a, z - b) < 7 for a, b in used): continue
                for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    if all(sea[y + a * k, z + b * k] for k in (3, 4, 5, 6)) and clear[y + a * 6, z + b * 6] > 2: best = (q, y, z, a, b); break
        if best: used.append(best[1:3])
        return best
    for id_, a, b, ta, tb in PORTS:
        A_, B_ = shore(*a), shore(*b)
        if not A_ or not B_: print('SIN ORILLA', id_, A_, B_); continue
        s = (A_[1] + A_[3] * 6, A_[2] + A_[4] * 6); g = np.zeros((FH, FW), bool); g[B_[1] + B_[3] * 6, B_[2] + B_[4] * 6] = True; w = cerca(sea & (clear > 1.6), s, g, 4000, 1 + wob * 2 + (clear < 4) * 2)
        if not w: print('SIN RUMBO', id_); continue
        sm = nd.uniform_filter1d(np.array(w, float), 9, axis=0, mode='nearest')[::4]; out.append(dict(id=id_, a=A_[1:], b=B_[1:], ta=ta, tb=tb, pts=sm, way=w))
    return out
if __name__ == '__main__': dibuja().convert('RGB').save(sys.argv[2])
