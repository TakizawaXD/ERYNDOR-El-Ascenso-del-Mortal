"""Capitales para vivir (2026-12-26): árboles de los bosques, césped de verdad, jardines, huertos, estanques y rincones, y la muralla de la ciudad.
Lo alto (árboles, setos, torres, glorietas) son dibujos sueltos; las flores, la hierba, los parterres y la muralla se pintan en el suelo: no cuestan nada.
Lo usa ciudad.py."""
import os, math, random
import numpy as np
from PIL import Image
import arte as A
from arte import STYLE, C, DARK, ramp, hx, bricks, planks, emblem, banner
NAT = os.path.join(A.ROOT, 'Game', 'Resources', 'South')
def nat(n): return Image.open(os.path.join(NAT, n + '.png')).convert('RGBA')
def lienzo(im): o = C(*im.size); o.a = np.array(im); return o

# ------------------------------------------------------------ árboles: los de los bosques, vestidos de cada reino
def tinte(im, col, wood=None, lo=.34, hi=1.3):
    """cambia el color de la copa y deja el tronco; conserva la luz de cada hoja"""
    a = np.array(im).astype(float); r, g, b, al = a[..., 0], a[..., 1], a[..., 2], a[..., 3]; L = (r * .3 + g * .59 + b * .11); on = al > 200; trunk = on & (r > g * 1.12) & (g > b * .9) & (r < 190) & (np.arange(a.shape[0])[:, None] > a.shape[0] * .45); leaf = on & ~trunk
    for m, c in ((leaf, col), (trunk, wood)):
        if c is None or not m.any(): continue
        v = L[m]; t = np.clip((v - np.percentile(v, 2)) / (np.percentile(v, 98) - np.percentile(v, 2) + 1e-6), 0, 1); R = np.array(ramp(c, 9, lo, hi)); a[m, :3] = R[(t * 8.99).astype(int).clip(0, 8)]
    return Image.fromarray(a.astype(np.uint8))
def frutos(im, col, n, seed):
    """fruta madura repartida por la copa"""
    a = np.array(im); rng = random.Random(seed); H, W = a.shape[:2]; k = 0
    for _ in range(4000):
        x, y = rng.randrange(6, W - 6), rng.randrange(6, int(H * .6))
        if k >= n: break
        if (a[y - 3:y + 4, x - 3:x + 4, 3] > 200).all() and a[y, x, 1] > a[y, x, 0] and not (a[y - 4:y + 5, x - 4:x + 5, :3] == col).all(-1).any(): a[y:y + 3, x:x + 3, :3] = col; a[y, x, :3] = [min(255, v + 50) for v in col]; a[y + 2, x + 2, :3] = [int(v * .6) for v in col]; k += 1
    return Image.fromarray(a)
def nieve(im):
    """nieve posada en lo alto de cada rama"""
    a = np.array(im); al = a[..., 3] > 200; L = a[..., :3].mean(-1); up = al & (L > np.percentile(L[al], 72)); a[up, :3] = (232, 240, 248); s = np.roll(up, 1, 0) & al & ~up; a[s, :3] = (176, 196, 218); return Image.fromarray(a)
def arboles(rid):
    if rid == 'valtherion': L = [nat('Nature/tree_oak'), nat('Nature/tree_oak_b'), nat('Nature/tree_oak_small'), nat('Nature/tree_autumn')]
    elif rid == 'aurelith': L = [nat('Art/cherry_tree'), nat('Art/cherry_tree_b'), tinte(nat('Nature/tree_oak_small'), 'f0b8cc'), tinte(nat('Nature/tree_oak'), '8cc06a')]
    elif rid == 'noxheim': L = [tinte(nat('Nature/tree_oak'), '74203e', '4a3a44', .3, 1.08), tinte(nat('Nature/tree_oak_b'), '4a3a78', '4a3a44', .3, 1.08), tinte(nat('Nature/tree_oak_small'), '862440', '4a3a44', .3, 1.08), nat('Nature/tree_dead')]
    elif rid == 'valgrimm': L = [nat('Nature/tree_pine_snow'), nieve(nat('Nature/tree_pine')), nieve(tinte(nat('Nature/tree_oak_small'), '7d9a86')), nieve(tinte(nat('Nature/tree_oak'), 'a8653c'))]
    elif rid == 'mirasol': L = [frutos(nat('Nature/tree_oak'), (244, 150, 40), 17, 3), nat('Art/acacia'), nat('Nature/tree_palm'), frutos(nat('Nature/tree_oak_small'), (250, 222, 80), 9, 5)]
    else: L = [nat('Art/jungle_tree'), nat('Art/jungle_tree_b'), nat('Art/bamboo'), nat('Art/mangrove')]
    return [lienzo(i) for i in L]

# ------------------------------------------------------------ paleta de jardín de cada reino
LEAF = dict(valtherion='4f8f3e', aurelith='6fae58', noxheim='3d5a50', valgrimm='5f8a78', mirasol='6fa044', ytzala='3f8f46')
GRASS = dict(valtherion='5f9a45', aurelith='7fb45c', noxheim='41574f', valgrimm='dbe5ee', mirasol='86a84c', ytzala='4a9042')
BLOOM = dict(valtherion=['f0c84c', '4a78e0', 'f4f0e8', 'd8405a'], aurelith=['f4a8c4', 'fdf6e8', 'b89ae8', 'f0d070'], noxheim=['c8304a', '9a5ad0', 'e0d8ea', 'e88a4a'], valgrimm=['8fb8e8', 'e8505a', 'f4f6fa', 'c8a0e0'], mirasol=['f4b428', 'e85a34', 'fff0c0', 'e04a80'], ytzala=['f05a3c', 'f8c838', 'e05ab8', '58c8d8'])
SOIL = dict(valtherion='6b4a30', aurelith='7a5c40', noxheim='3c3038', valgrimm='5e4c44', mirasol='8a5c34', ytzala='5a4428')
def hojas(c, cx, cy, rx, ry, R, rng, flat=False):
    """mata frondosa: racimos de hojas con luz arriba a la izquierda"""
    for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
        for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
            dx, dy = (x - cx) / rx, (y - cy) / ry; d = max(abs(dx), abs(dy)) ** 5 + min(abs(dx), abs(dy)) ** 5 if flat else dx * dx + dy * dy
            if d > 1 + (rng.random() - .5) * .22: continue
            q = ((x + (y // 3 % 2) * 2) % 4, y % 3); k = 3 - (dx * .5 + dy) * 1.5 + (q[1] == 0) * .9 - (q[1] == 2) * .8 - (q[0] == 3) * .6 + (rng.random() - .5) * .5; c.px(x, y, R[int(max(0, min(5, round(k))))])
def flor(c, x, y, col, big=False):
    c.px(x, y, (255, 236, 150)); [c.px(x + a, y + b, col) for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))]
    if big: [c.px(x + a, y + b, tuple(int(v * .8) for v in col)) for a, b in ((1, 1), (-1, 1), (1, -1), (-1, -1))]
def piezas(rid):
    """los adornos altos de los jardines"""
    st = STYLE[rid]; rng = random.Random('jardin' + rid); G = ramp(LEAF[rid], 6, .45, 1.3); W = ramp(st['wood']); S = ramp(st['stone']); T = ramp(st['trim']); Rf = ramp(st['roof']); F = [hx(v) for v in BLOOM[rid]]; snow = rid == 'valgrimm'; out = {}
    def cap(c, n=.8):
        if snow:
            for x in range(c.w):
                ys = np.nonzero(c.a[:, x, 3] > 200)[0]
                if len(ys): c.rect(x, ys[0], 1, 1 + int(rng.random() < n) + int(rng.random() < .4), (236, 243, 250))
        return c
    # setos: tramo de 2 casillas, y bola recortada en su maceta de piedra
    for k in range(2):
        c = C(34, 24); hojas(c, 16.5, 12, 15.6, 9.5, G, rng, True); c.rect(2, 20, 30, 2, G[0])
        if k: [flor(c, 5 + i * 5 + rng.randrange(2), 6 + (i * 5) % 9, F[i % 2]) for i in range(6)]
        out[f'seto{k}'] = cap(c).outline()
    c = C(22, 40); c.rect(5, 29, 12, 9, S[3]); c.rect(4, 28, 14, 2, S[5]); c.rect(5, 36, 12, 2, S[1]); c.rect(10, 24, 2, 5, W[2]); hojas(c, 10.5, 18, 8.5, 8, G, rng); hojas(c, 10.5, 7, 5.5, 5, G, rng); out['topiario'] = cap(c).outline()
    c = C(26, 26); hojas(c, 12.5, 13, 11, 9.5, G, rng); [flor(c, *p, F[i % 3], True) for i, p in enumerate(((7, 9), (13, 6), (18, 11), (10, 15), (16, 17), (5, 15)))]; out['rosal'] = cap(c).outline()
    c = C(18, 24); P = ramp('c8703c' if rid != 'noxheim' else '5a5068'); c.rect(4, 13, 10, 9, P[3]); c.rect(3, 12, 12, 3, P[4]); c.rect(12, 15, 2, 7, P[1]); hojas(c, 8.5, 8, 7, 5.5, G, rng); [flor(c, *p, F[(i + 1) % 4]) for i, p in enumerate(((5, 6), (9, 4), (12, 8), (8, 9)))]; out['maceta'] = c.outline()
    # valla con flores enredadas
    c = C(34, 22); K = ramp('3a3448') if rid == 'noxheim' else W
    for x in range(2, 32, 5): c.rect(x, 4, 3, 16, K[4]); c.rect(x + 2, 4, 1, 16, K[1]); c.px(x + 1, 3, K[5])
    c.rect(1, 8, 32, 2, K[3]); c.rect(1, 14, 32, 2, K[2]); [hojas(c, x, 15, 3.4, 4, G, rng) or flor(c, x, 13, F[x % 3]) for x in (8, 22, 28)]; out['valla'] = cap(c).outline()
    # glorieta: tejadillo sobre columnas, abierta
    c = C(84, 92); P = ramp('eee8da') if rid in ('aurelith', 'mirasol') else W if snow else S
    [c.rect(8, 82 - j, 68, 1, S[3 if j % 3 else 1]) for j in range(9)]; c.rect(8, 74, 68, 1, S[5])
    for x in (12, 32, 48, 68): c.rect(x, 36, 5, 40, P[3]); c.rect(x, 36, 2, 40, P[5]); c.rect(x + 4, 36, 1, 40, P[1]); c.rect(x - 1, 72, 7, 4, P[2]); c.rect(x - 1, 36, 7, 3, P[4])
    [c.rect(17, y, 15, 2, P[k]) or c.rect(53, y, 15, 2, P[k]) for y, k in ((60, 4), (68, 2))]; [c.rect(x, 61, 2, 8, P[3]) for x in list(range(18, 32, 4)) + list(range(54, 68, 4))]
    for j in range(32):
        hw = 8 + j * 1.06; k = 2 + (j % 6 < 4); x0 = int(42 - hw)
        for x in range(x0, int(42 + hw)): u = (x - x0) / (2 * hw); c.px(x, 6 + j, Rf[max(0, min(5, k + (u < .3) - (u > .72)))] if (x + j // 6 * 4) % 8 else Rf[1])
    c.rect(7, 37, 70, 3, T[3]); c.rect(7, 37, 70, 1, T[5]); c.rect(40, 0, 4, 7, T[4]); [hojas(c, x, 40, 5, 4, G, rng) or flor(c, x, 41, F[i % 4], True) for i, x in enumerate((13, 27, 42, 57, 71))]; out['glorieta'] = cap(c).outline()
    # arco de flores: se pasa por debajo
    c = C(56, 58)
    for x in (4, 45): c.rect(x, 16, 7, 40, W[3]); c.rect(x, 16, 2, 40, W[5]); [c.rect(x, y, 7, 1, W[1]) for y in range(20, 56, 6)]
    for a in np.linspace(math.pi, 2 * math.pi, 26): hojas(c, 27.5 + math.cos(a) * 21, 23 + math.sin(a) * 17, 5, 4.6, G, rng)
    [hojas(c, x, y, 4.6, 5, G, rng) for x in (7, 48) for y in (28, 38)]; [flor(c, int(27.5 + math.cos(a) * 21), int(23 + math.sin(a) * 17), F[i % 4], True) for i, a in enumerate(np.linspace(math.pi, 2 * math.pi, 11))]; [flor(c, x, y, F[y % 3], True) for x in (7, 48) for y in (30, 40)]; out['arco'] = cap(c).outline()
    # vida de barrio
    c = C(54, 38); [c.rect(x, 4, 3, 32, W[3]) or c.rect(x, 4, 1, 32, W[5]) for x in (3, 48)]; [c.px(x, 7 + int(3 * math.sin((x - 5) / 44 * math.pi)), (230, 226, 214)) for x in range(5, 49)]
    for i, (x, w, h) in enumerate(((8, 9, 13), (19, 7, 9), (28, 10, 14), (40, 7, 10))): q = ramp(['f2eee4', BLOOM[rid][0], BLOOM[rid][1], 'e8dcc8'][i]); c.rect(x, 9, w, h, q[4]); c.rect(x + w - 2, 9, 2, h, q[2]); c.rect(x, 9 + h - 1, w, 1, q[1]); c.px(x, 8, W[1]); c.px(x + w - 1, 8, W[1])
    out['tendedero'] = c.outline()
    c = C(34, 24)
    for r, n in enumerate((4, 3, 2)):
        for i in range(n): x = 2 + r * 3.7 + i * 7.6; y = 15 - r * 6; c.rect(x, y, 7, 7, W[1]); c.rect(x + 1, y + 1, 5, 5, ramp('d8a868')[3]); c.rect(x + 2, y + 2, 3, 3, ramp('d8a868')[5]); c.px(x + 3, y + 3, W[1])
    out['lena'] = cap(c).outline()
    c = C(50, 32); planks(c, 6, 9, 38, 8, W, rng, False, 4); c.rect(12, 9, 26, 5, F[0]); [c.rect(x, 9, 3, 5, (250, 246, 236)) for x in range(12, 38, 6)]; [c.rect(x, 17, 3, 9, W[1]) for x in (9, 38)]; planks(c, 3, 21, 44, 4, W, rng, False, 4); [c.rect(x, 25, 3, 5, W[1]) for x in (7, 40)]; c.rect(17, 6, 5, 4, (214, 120, 60)); c.rect(27, 4, 3, 6, (120, 170, 210)); c.rect(32, 7, 4, 3, (232, 200, 130)); out['mesa'] = c.outline()
    c = C(52, 50); [c.rect(x, 5, 4, 42, W[3]) or c.rect(x, 5, 1, 42, W[5]) for x in (4, 44)]; c.rect(2, 4, 48, 4, W[4]); c.rect(2, 7, 48, 1, W[1])
    for x in (13, 30): [c.px(x + a, y, (206, 186, 140)) for a in (0, 8) for y in range(8, 34)]; c.rect(x - 1, 34, 11, 3, F[1]); c.rect(x - 1, 36, 11, 1, W[0])
    out['columpio'] = cap(c).outline()
    c = C(22, 26); Y = ramp('e0b050'); [c.rect(5 - (2 < j < 14), 5 + j, 12 + 2 * (2 < j < 14), 1, Y[4 if j % 4 < 2 else 2]) for j in range(17)]; c.rect(8, 3, 6, 2, Y[3]); c.rect(9, 15, 4, 4, DARK); c.rect(3, 22, 16, 2, W[2]); out['colmena'] = cap(c).outline()
    c = C(18, 48); c.rect(8, 16, 3, 30, W[2]); c.rect(3, 6, 12, 11, F[1] if rid != 'noxheim' else (90, 78, 110)); c.rect(7, 9, 4, 4, DARK); [c.rect(8 - j, 1 + j, 2 + 2 * j, 1, Rf[4 if j < 3 else 3]) for j in range(7)]; c.rect(6, 14, 6, 1, W[5]); out['pajarera'] = cap(c).outline()
    c = C(26, 40); c.rect(12, 12, 2, 26, W[2]); c.rect(3, 16, 20, 2, W[3]); c.rect(7, 16, 12, 12, ramp(st['flag'])[4]); c.rect(9, 6, 8, 8, (232, 206, 150)); c.rect(6, 5, 14, 2, (196, 152, 70)); c.rect(9, 1, 8, 4, (212, 170, 84)); c.px(11, 9, DARK); c.px(14, 9, DARK); out['espantapajaros'] = c.outline()
    # lámpara de jardín: baja, con flores al pie
    c = C(20, 34); c.rect(9, 12, 2, 18, (62, 58, 76)); c.rect(5, 3, 10, 10, (62, 58, 76)); c.rect(6, 4, 8, 8, hx(st['glow'])); c.rect(8, 6, 4, 4, (255, 250, 226)); c.rect(4, 2, 12, 2, T[3]); hojas(c, 9.5, 29, 7, 3.6, G, rng); [flor(c, x, 28, F[x % 3]) for x in (5, 10, 14)]; out['farolito'] = c.outline()
    out['torre_muro'] = torre(rid); return out

# ------------------------------------------------------------ la muralla de la ciudad
def materia(rid):
    st = STYLE[rid]; base = dict(valgrimm='8a8f9a', mirasol='e2bf88', aurelith='e4ddd0').get(rid, st['stone']); return ramp(base, 6, .42, 1.28)
def torre(rid, w=48, alto=68, techo=42):
    """torre de la muralla: matacán, saeteras, estandarte y remate propio de cada reino; ancho y alto a medida"""
    st = STYLE[rid]; S = materia(rid); T = ramp(st['trim']); Rf = ramp(st['roof']); rng = random.Random('torre' + rid); c = C(w + 20, alto + techo + 18); cx = (w + 20) // 2; base = c.h - 2; x, y = 10, base - alto; e = 8 if w > 40 else 5
    bricks(c, x, y, w, base - y, S, rng, 7, 13 if w > 40 else 10)
    for q in (0, w - e): c.rect(x + q, y + 10, e, base - y - 10, S[3]); [c.rect(x + q, yy, e, 1, S[1]) for yy in range(y + 16, base, 9)]; c.rect(x + q, y + 10, 1, base - y - 10, S[5]); c.rect(x + q + e - 1, y + 10, 1, base - y - 10, S[1])          # esquinas de sillar
    for j in range(7): c.rect(x - 3 + j // 3, base - 7 + j, w + 6 - 2 * (j // 3), 1, S[4 if j == 0 else 2])
    c.rect(x - 5, y, w + 10, 9, S[4]); c.rect(x - 5, y, w + 10, 1, S[5]); [c.rect(xx, y + 9, 4, 5, S[2]) or c.rect(xx, y + 13, 4, 1, S[0]) for xx in range(x - 4, x + w + 3, 8)]; c.rect(x - 5, y + 8, w + 10, 1, S[0])          # matacán
    n = max(3, (w + 12) // 12); paso = (w + 10 - 8) / (n - 1)
    for i in range(n): xx = int(x - 5 + i * paso); c.rect(xx, y - 9, 8, 10, S[3]); c.rect(xx, y - 9, 8, 2, S[5]); c.rect(xx + 7, y - 8, 1, 9, S[1]); c.rect(xx, y - 9, 1, 10, S[4])
    if w > 40:
        for sx in (x + 13, x + w - 16): c.rect(sx, y + 24, 3, 12, DARK); c.rect(sx - 2, y + 29, 7, 2, DARK)
    banner(c, cx - 6 if w > 40 else cx - 5, y + 16, 12 if w > 40 else 10, 30 if w > 40 else 20, st); tw = w - 8; top = y - techo - 6
    if rid in ('valtherion', 'noxheim', 'aurelith'): A.cone(c, cx, top, tw, techo, Rf, T, rng, None, .8 if rid == 'noxheim' else 1.); c.rect(cx - 1, top - 8, 2, 9, T[3]); [c.rect(cx + 1, top - 7 + j, 9 - abs(j - 2) * 2, 1, hx(st['flag']) if rid != 'aurelith' else hx(st['flag2'])) for j in range(5)]
    elif rid == 'mirasol': A.dome(c, cx, top + techo // 4, tw - 2, techo * 3 // 4, ramp(st['trim']), ramp('f4d67a'))
    elif rid == 'valgrimm':
        A.cone(c, cx, top + techo // 4, tw + 4, techo * 3 // 4, ramp(st['wood']), T, rng); m = c.a[..., 3] > 0; m[y - 10:] = False; up = m & ~np.roll(m, 3, 0); c.a[up] = (236, 243, 250, 255)
    else:                                                     # Ytzalá: gradas de templo y brasero
        for k in range(3): ww = tw - 4 - k * (tw // 4); yy = y - 16 - k * 9; c.rect(cx - ww // 2, yy, ww, 9, S[3]); c.rect(cx - ww // 2, yy, ww, 2, S[5]); c.rect(cx - ww // 2, yy + 8, ww, 1, S[1])
        [c.rect(cx - 5 + j // 2, y - 35 - j, 10 - j, 1, [(255, 240, 160), (255, 190, 70), (240, 110, 40)][j // 4]) for j in range(10)]
    return c.outline()
def lienzo_muro(rid, n, h, seed):
    """frente de muralla de n px por h: sillares, zócalo, contrafuertes, saeteras, estandartes y faroles, a compás fijo"""
    st = STYLE[rid]; S = materia(rid); rng = random.Random(seed); c = C(n, h); bricks(c, 0, 0, n, h, S, rng, 8, 14, False, None)
    c.rect(0, 0, n, 3, S[4]); c.rect(0, 0, n, 1, S[5]); c.rect(0, 3, n, 1, S[0]); c.rect(0, h - 7, n, 7, S[2]); c.rect(0, h - 7, n, 1, S[4]); c.rect(0, h - 1, n, 1, S[0]); [c.rect(x, h - 6, 1, 5, S[1]) for x in range(6, n, 16)]
    if h > 40: c.rect(0, 17, n, 2, S[4]); c.rect(0, 19, n, 1, S[1])
    P = 128                                                   # el compás: contrafuerte, saetera, estandarte, saetera
    for x0 in range(0, n, P):
        c.rect(x0 + 2, 4, 12, h - 4, S[3]); c.rect(x0 + 2, 4, 2, h - 4, S[5]); c.rect(x0 + 12, 4, 2, h - 4, S[1]); [c.rect(x0 + 2, y, 12, 1, S[1]) for y in range(11, h, 8)]; c.rect(x0, h - 9, 16, 9, S[3]); c.rect(x0, h - 9, 16, 1, S[5]); c.rect(x0 + 14, h - 9, 2, 9, S[1]); [c.rect(x0 + 15 + j, 6, 1, h - 6, S[1]) for j in range(2)]
        for x in (x0 + 38, x0 + 104):
            hh = min(13, h - 16); y = 7 if h < 40 else 24; c.rect(x - 2, y - 2, 7, hh + 3, S[4]); c.rect(x, y, 3, hh, DARK); c.rect(x - 1, y + hh // 2, 5, 2, DARK)
        banner(c, x0 + 65, 6, 12, min(28, h - 14), st)
        for x in (x0 + 54, x0 + 86): c.rect(x, 11, 5, 7, (62, 58, 76)); c.rect(x + 1, 12, 3, 5, hx(st['glow'])); c.rect(x + 1, 9, 3, 2, (62, 58, 76))
        if rid == 'ytzala':                                   # la selva, sólo en la suya
            G = ramp(LEAF[rid], 6, .5, 1.2); vx = x0 + 22 + rng.randrange(80); F = hx(BLOOM[rid][rng.randrange(3)])
            for _ in range(26): a, b = vx + rng.gauss(0, 6), h - 3 - abs(rng.gauss(0, h * .32)); [c.px(a + i, b + j, G[rng.randrange(1, 5)]) for i in range(4) for j in range(3) if rng.random() < .85]; rng.random() < .22 and c.rect(a + 1, b + 1, 2, 2, F)
        elif rid == 'valgrimm': [c.rect(x0 + rng.randrange(P), h - 7 + rng.randrange(2), 9, 1, (236, 243, 250)) for _ in range(6)]
    if rid == 'valgrimm': c.rect(0, 0, n, 2, (236, 243, 250))
    return c.a[..., :3]
def adarve(rid, w, h, seed):
    """el paseo de ronda visto desde arriba: losas"""
    S = materia(rid); rng = random.Random(seed); c = C(w, h); c.rect(0, 0, w, h, S[1])
    for y in range(0, h, 10):
        for x in range(-(y // 10 % 2) * 7, w, 14):
            k = 3 + (rng.random() < .25) - (rng.random() < .25); xa = max(0, x); c.rect(xa, y, min(w, x + 13) - xa, 9, S[k]); c.rect(xa, y, min(w, x + 13) - xa, 1, S[k + 1])
    if rid == 'valgrimm': [c.rect(rng.randrange(w), rng.randrange(h), 3 + rng.randrange(8), 2, (232, 240, 248)) for _ in range(w * h // 260)]
    return c.a[..., :3]
def almenas(im, x, y, n, vertical, S, out):
    """hilera de almenas; out: hacia dónde cae la sombra"""
    for i in range(0, n - 8, 16):
        if vertical: im[y + i + 2:y + i + 13, x:x + 9] = S[4]; im[y + i + 2, x:x + 9] = S[5]; im[y + i + 2:y + i + 13, x] = S[5]; im[y + i + 13:y + i + 16, x:x + 9] = S[1]; im[y + i + 2:y + i + 13, x + 8] = S[2]
        else: im[y:y + 8, x + i + 2:x + i + 12] = S[4]; im[y, x + i + 2:x + i + 12] = S[5]; im[y + 8:y + 11, x + i + 2:x + i + 12] = S[1]; im[y:y + 10, x + i + 11] = S[2]
def muralla(im, rid, X, Y, w, h, lado, norte, frente, seed, arriba=True):
    """recinto rectangular en casillas: 'lado' de grueso a los lados, 'norte' de paseo y 'frente' de cara mirando al sur, arriba y abajo"""
    S = [np.array(v, np.uint8) for v in materia(rid)]; x0, y0, x1, y1 = X * 16, Y * 16, (X + w) * 16, (Y + h) * 16; L = lado * 16; N = norte * 16; Fh = frente * 16
    for xa in (x0, x1 - L): im[y0:y1, xa:xa + L] = adarve(rid, L, y1 - y0, seed); im[y0:y1, xa] = S[0]; im[y0:y1, xa + L - 1] = S[0]; almenas(im, xa + 1, y0, y1 - y0, True, S, 1); L > 24 and almenas(im, xa + L - 10, y0, y1 - y0, True, S, -1)
    if arriba:
        im[y0:y0 + N, x0:x1] = adarve(rid, x1 - x0, N, seed + 1); almenas(im, x0, y0 + 1, x1 - x0, False, S, 1); im[y0, x0:x1] = S[0]
        if Fh: im[y0 + N:y0 + N + Fh, x0 + L:x1 - L] = lienzo_muro(rid, x1 - x0 - 2 * L, Fh, seed + 2); almenas(im, x0 + L, y0 + N - 9, x1 - x0 - 2 * L, False, S, 1)
    # abajo: el paseo y, por debajo, la cara que se ve al llegar
    B = 48; C_ = 26; im[y1 - B:y1 - C_, x0:x1] = adarve(rid, x1 - x0, B - C_, seed + 3); im[y1 - B, x0 + L:x1 - L] = S[0]; im[y1 - C_:y1, x0:x1] = lienzo_muro(rid, x1 - x0, C_, seed + 4); almenas(im, x0, y1 - B + 1, x1 - x0, False, S, 1); almenas(im, x0, y1 - C_ - 8, x1 - x0, False, S, 1)

# ------------------------------------------------------------ el suelo: césped, calles, flores
BAYER = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16.
def ruido(rng, h, w, cell):
    n = (rng.random((h // cell + 3, w // cell + 3)) * 255).astype(np.uint8); return np.asarray(Image.fromarray(n).resize((n.shape[1] * cell, n.shape[0] * cell), Image.BICUBIC))[:h, :w].astype(np.float32) / 255
def cerca_de(m, n):
    """a menos de n píxeles de la máscara (en cruz, rápido)"""
    o = m.copy()
    for _ in range(n): p = o.copy(); p[1:] |= o[:-1]; p[:-1] |= o[1:]; p[:, 1:] |= o[:, :-1]; p[:, :-1] |= o[:, 1:]; o = p
    return o
def sella(im, ok, ys, xs, dots, cols):
    """estampa un dibujito de pocos píxeles en muchos sitios; cols: (n,3) o uno por punto"""
    H, W = ok.shape
    for k, (dy, dx, c) in enumerate(dots):
        y, x = ys + dy, xs + dx; g = (y >= 0) & (y < H) & (x >= 0) & (x < W); g[g] &= ok[y[g], x[g]]; q = cols[c]; im[y[g], x[g]] = q[g] if q.ndim == 2 else q
def suelo(im, rid, g):
    """repinta campo y calles de la ciudad: hierba con briznas, tréboles y praderas de flores; las calles conservan su empedrado"""
    G = np.repeat(np.repeat(g, 16, 0), 16, 1); H, W = G.shape; rng = np.random.default_rng(abs(hash_(rid))); yy, xx = np.mgrid[0:H, 0:W]; lawn = (G == ord('.')) | (G == ord('j')) | (G == ord('v')); road = np.isin(G, [ord(c) for c in ':-,']); dirt = G == ord('d')
    n1, n2, n3, n4 = ruido(rng, H, W, 90), ruido(rng, H, W, 26), ruido(rng, H, W, 7), ruido(rng, H, W, 60); snow = rid == 'valgrimm'
    grass = lawn; pav = road | dirt
    R = np.array(ramp(GRASS[rid], 9, .62, 1.2) if not snow else ramp(GRASS[rid], 9, .78, 1.1), np.uint8)
    f = (n1 * .5 + n2 * .35 + n3 * .15 - .5) * (3.4 if not snow else 2.8) + 4 + (BAYER[yy % 4, xx % 4] - .5) * .9; idx = np.clip(f, 1, 7).astype(int); im[grass] = R[idx][grass]
    def sitios(n, m=None): i = rng.integers(0, H * W, int(n)); y, x = i // W, i % W; k = (grass if m is None else m)[y, x]; return y[k], x[k]
    # briznas: tres dibujos, más espesas donde la pradera es fresca
    for dots, den in (([(0, 0, 'l'), (-1, 0, 'l'), (-2, 0, 'h'), (0, 2, 'l'), (-1, 2, 'h'), (0, -2, 'l'), (-1, -3, 'h')], 150), ([(0, 0, 'l'), (-1, 1, 'h'), (-2, 1, 'h')], 70), ([(0, 0, 'l'), (0, 1, 'l')], 46)):
        y, x = sitios(H * W / den / (1 if not snow else 3)); k = rng.random(len(y)) < .35 + n2[y, x]; y, x = y[k], x[k]; c = im[y, x].astype(int); sella(im, grass, y, x, dots, dict(l=(c * (.80 if not snow else .9)).astype(np.uint8), h=np.clip(c * (1.17 if not snow else 1.05) + 6, 0, 255).astype(np.uint8)))
    if not snow:                                              # tréboles y matas
        y, x = sitios(H * W / 900); k = n4[y, x] > .5; y, x = y[k], x[k]; c = im[y, x].astype(int); sella(im, grass, y, x, [(0, 0, 'a'), (0, 2, 'a'), (2, 1, 'a'), (-1, 1, 'b'), (1, 1, 'b'), (1, 3, 'a'), (3, 2, 'b')], dict(a=np.clip(c * [.8, 1.08, .78], 0, 255).astype(np.uint8), b=(c * .72).astype(np.uint8)))
    else: y, x = sitios(H * W / 700); im[y, x] = (255, 255, 255); y, x = sitios(H * W / 2600); c = np.array(ramp('7f8a5c', 5)[2], np.uint8); sella(im, grass, y, x, [(0, 0, 'a'), (-1, 0, 'a'), (-2, -1, 'a'), (-1, 2, 'a'), (0, 1, 'a'), (-2, 2, 'a')], dict(a=c))
    # praderas de flores: manchas de un color cada una
    F = np.array([hx(v) for v in BLOOM[rid]], np.uint8); z = (n4 * 7).astype(int) % 4; y, x = sitios(H * W / (420 if not snow else 900), lawn); k = (n2[y, x] > .6) & (rng.random(len(y)) < .75); y, x = y[k], x[k]; c = F[z[y, x]]; shade = (im[y, x] * .7).astype(np.uint8)
    sella(im, lawn, y, x, [(1, 0, 's'), (2, 0, 's'), (0, 1, 'c'), (0, -1, 'c'), (-1, 0, 'c'), (1, 0, 'c'), (0, 0, 'm')], dict(c=c, s=shade, m=np.array((255, 238, 160), np.uint8)))
    if rid in ('aurelith',): y, x = sitios(H * W / 420, grass); im[y, x] = (250, 200, 216); sella(im, grass, y, x, [(0, 1, 'a')], dict(a=np.array((236, 164, 190), np.uint8)))          # pétalos de cerezo en la hierba
    if rid == 'noxheim': y, x = sitios(H * W / 5200); sella(im, grass, y, x, [(0, 0, 'm'), (0, 1, 'a'), (0, -1, 'a'), (1, 0, 'a'), (-1, 0, 'a')], dict(m=np.array((236, 220, 255), np.uint8), a=np.array((138, 104, 190), np.uint8)))
    S = np.array(materia(rid), np.uint8); joint = (xx % 16 == 0) | (yy % 16 == 0)
    m = grass & cerca_de(pav, 1); im[m] = (im[m] * .78).astype(np.uint8)
    # el agua: clara, de olas menudas y a compás, con su muelle de piedra
    w = G == ord('w')
    if w.any():
        B = np.array(ramp({'ytzala': '3f8f86', 'aurelith': '5aa8cc', 'mirasol': '3f9ac0'}.get(rid, '3f7ab8'), 9, .72, 1.28), np.uint8); far = np.zeros((H, W), np.int8); q = ~w & (G != ord('=')) & (G != ord('b'))
        for k in range(1, 15): q2 = cerca_de(q, 1); far[q2 & ~q & w] = k; q = q2
        k = np.where(far == 0, 3, 5 - far // 5); o = (yy % 10 == 0) & ((xx + (yy // 10 % 2) * 20 + (yy // 10 * 7) % 13) % 40 < 11); k = k + o * 2; im[w] = B[np.clip(k, 0, 8)][w]
        for a, c in ((1, 5), (2, 4), (3, 3), (4, 1)): m = w & (far == a); im[m] = S[c]; j = m & joint & (a < 4); im[j] = S[2]
        m = w & (far == 5); im[m] = B[7]
    w = G == ord('c')
    if w.any():
        B = np.array(ramp('241c34', 9, .35, 1.25), np.uint8); far = np.full((H, W), 40, np.int8); q = ~w & (G != ord('=')) & (G != ord('b'))
        for k in range(1, 31): q2 = cerca_de(q, 1); far[q2 & ~q & w] = k; q = q2
        im[w] = B[np.clip(5 - far // 6, 0, 8)][w]
        for a, c in ((1, 5), (2, 4), (3, 3), (4, 1)): m = w & (far == a); im[m] = S[c]; j = m & joint & (a < 4); im[j] = S[2]
    return grass
AVENIDA = dict(valtherion='b4b8c4', aurelith='eae5dc', noxheim='746e8a', valgrimm='a5abb5', mirasol='e6ca9e', ytzala='b6b492')
def hash_(s): return sum(ord(c) * 31 ** i for i, c in enumerate(s)) % 1000003
def sombra(im, x, y, w, h, k=.72):
    """media luna de sombra bajo un árbol o un muro"""
    y0, x0 = max(0, int(y - h)), max(0, int(x - w)); s = im[y0:int(y + h), x0:int(x + w)]; b, a = np.mgrid[0:s.shape[0], 0:s.shape[1]]; d = ((a + x0 - x) / w) ** 2 + ((b + y0 - y) / h) ** 2; m = d < .8 + BAYER[b % 4, a % 4] * .25; s[m] = (s[m] * k).astype(np.uint8)
def pega(im, c, x, y):
    """pega un dibujo en el suelo, esquina en píxeles"""
    x, y = int(x), int(y); a = c.a if isinstance(c, C) else np.asarray(c); s = im[y:y + a.shape[0], x:x + a.shape[1]]; a = a[:s.shape[0], :s.shape[1]]; m = a[..., 3] > 128; s[m] = a[..., :3][m]

def arriate(rid, w, h, seed, cols=None):
    """parterre de w × h píxeles: bordillo, tierra y filas de flores"""
    rng = random.Random(seed); S = materia(rid); D = ramp(SOIL[rid]); G = ramp(LEAF[rid], 6, .5, 1.3); F = [hx(v) for v in (cols or BLOOM[rid])]; c = C(w, h); c.rect(0, 0, w, h, S[4]); c.rect(0, h - 2, w, 2, S[1]); [c.rect(x, 0, 1, h, S[2]) for x in range(0, w, 8)]; c.rect(2, 2, w - 4, h - 5, D[2])
    for j, y in enumerate(range(5, h - 3, 5)):
        for i, x in enumerate(range(4 + j % 2 * 2, w - 3, 5)): [c.px(x + a, y + b, G[rng.randrange(2, 5)]) for a in (-2, -1, 0, 1, 2) for b in (0, 1, 2) if y + b < h - 3 and x + a < w - 2]; flor(c, x, y - 1, F[(j + (i // 3)) % len(F)])
    return c
def huerto(rid, w, h, seed):
    """bancales de verdura con surcos"""
    rng = random.Random(seed); D = ramp(SOIL[rid]); W = ramp(STYLE[rid]['wood']); G = ramp(LEAF[rid], 6, .55, 1.35); c = C(w, h); c.rect(0, 0, w, h, D[3]); [c.rect(rng.randrange(w), rng.randrange(h), 2, 1, D[2 + 2 * rng.randrange(2)]) for _ in range(w * h // 30)]
    for k, y in enumerate(range(4, h - 10, 14)):
        c.rect(3, y, w - 6, 10, W[2]); c.rect(3, y, w - 6, 1, W[4]); c.rect(4, y + 1, w - 8, 8, D[1]); fr = [(226, 74, 56), (238, 146, 46), (236, 226, 190), (150, 96, 190)][(k + seed) % 4]
        for x in range(8, w - 7, 7): [c.px(x + a, y + b, G[rng.randrange(2, 6)]) for a in range(-2, 3) for b in range(2, 8) if abs(a) + abs(b - 4) < 4]; c.rect(x - 1 + rng.randrange(2), y + 5, 2, 2, fr)
    return c
def estanque(rid, w, h, seed):
    """estanque de orilla de piedra, nenúfares y peces"""
    rng = random.Random(seed); S = materia(rid); B = ramp({'ytzala': '3f8f86', 'aurelith': '5aa8cc', 'mirasol': '3f9ac0', 'noxheim': '3a4a78', 'valgrimm': '9cc6e0'}.get(rid, '3f7ab8'), 7, .7, 1.3); c = C(w, h); F = [hx(v) for v in BLOOM[rid]]; G = ramp(LEAF[rid], 6, .6, 1.4)
    for y in range(h):
        for x in range(w):
            dx, dy = (x + .5 - w / 2) / (w / 2), (y + .5 - h / 2) / (h / 2); d = abs(dx) ** 2.7 + abs(dy) ** 2.7 + .05 * math.sin(math.atan2(dy, dx) * 5 + seed)
            if d > .97: continue
            if d > .74: k = 3 + (dy < 0) - (dy > .6) - ((x * 3 + y * 5) % 11 == 0) * 2; c.px(x, y, S[max(0, min(5, k + 1 if (x // 5 + y // 4) % 2 else k))])
            elif d > .69: c.px(x, y, S[0] if dy < 0 else B[6])
            else: v = math.sin(x * .24 + math.sin(y * .4) * 2) + math.sin(y * .9 + x * .06); c.px(x, y, B[2 if dy < -.45 else 5 if v > 1.3 else 3 + (d < .3) * -1 + (v > .4)])
    if rid == 'valgrimm':
        for _ in range(7): a, b = w * (.3 + rng.random() * .4), h * (.35 + rng.random() * .3); [c.px(a + i, b + i * rng.choice((-.4, .4)), (236, 246, 252)) for i in range(9)]
        return c
    for k in range(max(3, w * h // 1100)):
        a = rng.random() * 6.28; r = .5 + rng.random() * .16; x, y = w / 2 * (1 + math.cos(a) * r), h / 2 * (1 + math.sin(a) * r); [c.px(x + i, y + j, G[4 if j < 0 else 3]) for i in range(-3, 4) for j in range(-2, 2) if abs(i) + abs(j) * 1.6 < 4.2 and not (i > 0 and j == 0)]; k % 2 and flor(c, int(x), int(y) - 1, F[k % 4])
    for k in range(2): x, y = w * (.38 + .22 * k), h * (.45 + .14 * k); c.rect(x, y, 5, 2, (240, 130, 50)); c.px(x - 1, y - 1, (240, 130, 50)); c.px(x - 1, y + 2, (240, 130, 50)); c.px(x + 4, y, (255, 230, 200))
    return c
def losas(rid, w, h, seed):
    """caminito de losa cuadrada con bordillo"""
    R = ramp(AVENIDA[rid], 9, .7, 1.16); S = materia(rid); c = C(w, h); c.rect(0, 0, w, h, S[1]); c.rect(1, 1, w - 2, h - 2, S[5]); c.rect(3, 3, w - 6, h - 6, S[1])
    for y in range(4, h - 4, 10):
        for x in range(4, w - 4, 10): a, b = min(9, w - 4 - x), min(9, h - 4 - y); k = 5 - (x // 10 + y // 10) % 2; c.rect(x, y, a, b, R[k]); c.rect(x, y, a, 1, R[k + 1])
    return c

# ------------------------------------------------------------ el plan verde: dónde va cada cosa
class Verde:
    def __init__(v, s, W, H, py):
        v.s = s; v.W, v.H, v.py = W, H, py; v.rng = random.Random('verde' + s.id); v.pinta = []; v.g = np.array([[ord(c) for c in r[:W]] for r in s.g[:H]], np.uint8); v.libre = ((v.g == 46) | (v.g == 106)) & ~s.block[:H, :W]; v.casa = np.zeros((H, W), bool); v.cuenta = {}; v.copas = []; v.alto = np.zeros((H, W), bool)
        v.libre[:6] = False; v.libre[H - 4:] = False; v.libre[:, :4] = False; v.libre[:, W - 4:] = False
        for k, bx, base, door, kind, a in s.builds:
            bw = math.ceil(a.w / 16); hh = math.ceil(a.h / 16); v.casa[max(0, base - hh):base + 1, bx:bx + bw] = True; v.libre[max(0, base - hh + 1):base, bx:bx + bw] = False
        for n, x, y, o in s.sprites:                          # lo que ya hay de pie también tapa
            if y < H and x < W and not n.startswith('@'): c = s.art[n][0]; w2 = max(1, c.w / s.art[n][1] / 32); v.alto[max(0, int(y - c.h / 16) + 1):int(y) + 1, max(0, int(x - w2)):int(x + w2) + 1] = True; v.libre[max(0, int(y - c.h / 16) + 1):int(y) + 1, max(0, int(x - w2)):int(x + w2) + 1] = False
        for k, x, y in s.need:
            if y < H and x < W: v.libre[max(0, y - 1):y + 2, max(0, x - 1):x + 2] = False
    def toma(v, x, y, w=1, h=1): v.libre[max(0, y):y + h, max(0, x):x + w] = False
    def cabe(v, x, y, w=1, h=1): return x >= 0 and y >= 0 and y + h <= v.H and x + w <= v.W and bool(v.libre[y:y + h, x:x + w].all())
    def pon(v, n, x, y, w=1, h=1): v.s.prop(n, x, y, w, h); v.toma(x, y, w, h); v.cuenta[n] = v.cuenta.get(n, 0) + 1
    def luz(v, x, y, r): v.s.light(x, y, r)
    def bajo(v, f, x, y): v.pinta.append((f, int(round(x * 16)), int(round(y * 16))))
    def arbol(v, x, y, k=None, holgado=True):
        """un árbol si su copa no tapa una fachada"""
        if not v.cabe(x, y) or v.casa[max(0, y - 4):y + 1, max(0, x - 1):x + 2].any(): return False
        if v.alto[max(0, y - 4):y + 1, max(0, x - 1):x + 2].any() or holgado is not None and any(abs(x - a) < 4 and abs(y - b) < 4 for a, b in v.copas): return False
        if holgado and not v.cabe(x - 1, y, 3, 1): return False
        v.copas.append((x, y)); k = v.rng.choice((0, 0, 0, 1, 1, 1, 2, 2, 3)) if k is None else k; v.pinta.append(('sombra', int((x + .5) * 16), int((y + .8) * 16))); v.pon(f'arbol{k}', x, y); v.toma(x - 1, y - 3, 3, 5); return True
    def parque(v, kind, x, y, w, h):
        r = v.rng; R = v.s.id; sd = x * 131 + y
        if kind == 'estanque':
            v.bajo(lambda: estanque(R, (w - 4) * 16, (h - 3) * 16, sd), x + 2, y + 1.5); v.s.solid(x + 2, y + 2, w - 4, h - 4); v.toma(x + 1, y + 1, w - 2, h - 2)
            for q, xx in ((0, x), (1, x + w - 1)): v.s.block[y + h - 2, xx] or v.pon('farolito', xx, y + h - 2); v.luz(xx + .5, y + h - 3, 3)
            v.pon('banco', x + w // 2 - 1, y + h - 1, 3, 1); v.pon('arbol2' if R not in ('ytzala', 'mirasol') else 'arbol0', x, y + 1); v.pon('rosal', x + w - 1, y + 1)
        elif kind == 'glorieta':
            cx = x + w // 2; v.bajo(lambda: losas(R, 48, (h - 6) * 16 + 16, sd), cx - 1, y + 6); v.pon('glorieta', cx - 2, y + 5, 5, 1); v.luz(cx + .5, y + 4, 4)
            for xx in (x, x + w - 2): v.pon('seto1', xx, y + h - 1, 2, 1); v.pon('rosal', xx + (xx > x), y + 5); v.bajo(lambda xx=xx: arriate(R, 32, 28, sd + xx), xx, y + h - 3.2)
            v.pon('topiario', cx - 2, y + h - 1); v.pon('topiario', cx + 2, y + h - 1)
        elif kind == 'rosaleda':
            cx = x + w // 2; v.bajo(lambda: losas(R, w * 16 - 32, 32, sd), x + 1, y + h - 4); v.bajo(lambda: losas(R, 32, h * 16 - 24, sd + 1), cx - .5, y + 1.5); v.pon('arco', cx - 1, y + h - 1, 1, 1); v.s.solid(cx + 1, y + h - 1); v.toma(cx - 1, y + h - 1, 3, 1)
            for sx in (x, cx + 2):
                n = (w - 4) // 2
                for k in range(n // 2): v.pon('seto0', sx + k * 2, y + h - 1, 2, 1); v.pon('seto1', sx + k * 2, y, 2, 1)
                v.bajo(lambda sx=sx, n=n: arriate(R, n * 16, 40, sd + sx), sx, y + 1.6); v.pon('rosal', sx + n - 1, y + h - 3) if h > 6 else None
            v.pon('estatua' + str(r.randrange(3)), cx, y + 1)
        elif kind == 'huerto':
            v.bajo(lambda: huerto(R, (w - 2) * 16, (h - 2) * 16, sd), x + 1, y + .8); v.pon('espantapajaros', x + w // 2, y + 1); [v.pon('valla', x + k, y + h - 1, 2, 1) for k in range(0, w - 3, 2)]; v.pon('colmena', x + w - 1, y)
            v.toma(x, y, w, h)
        elif kind == 'frutal':
            for j in range(1, h, 3):
                for i in range(1, w, 3): v.arbol(x + i, y + j, {'mirasol': 0, 'valtherion': 2, 'aurelith': j // 3 % 2, 'ytzala': 0}.get(R, 2), None)
            v.toma(x, y, w, h)
        elif kind == 'juegos': v.pon('columpio', x + 1, y + 2, 3, 1); v.pon('mesa', x + w - 3, y + h - 1, 3, 1); v.pon('pajarera', x + w - 1, y + 1); v.bajo(lambda: arriate(R, 32, 24, sd), x, y + h - 1.6)
        elif kind == 'patio': v.pon('tendedero', x, y + 1, 3, 1); v.pon('lena', x + w - 2, y + 1, 2, 1); v.pon('maceta', x, y + h - 1); v.pon('maceta', x + 2, y + h - 1)
        elif kind == 'rincon': v.pon('banco', x + 1, y + h - 1, 3, 1); v.pon('farolito', x + w - 1, y + h - 1); v.luz(x + w - .5, y + h - 2, 3); v.bajo(lambda: arriate(R, 48, 24, sd), x + 1, y + h - 3); v.arbol(x, y + h - 1, None, False)
        v.toma(x, y, w, h); v.cuenta[kind] = v.cuenta.get(kind, 0) + 1
    def coloca(v, kind, w, h, most, aparte):
        """el sitio más holgado para cada jardín, lejos de sus iguales"""
        hechos = []
        for _ in range(most):
            L = np.pad((~v.libre).astype(int).cumsum(0).cumsum(1), ((1, 0), (1, 0))); T = L[h:, w:] - L[:-h, w:] - L[h:, :-w] + L[:-h, :-w]; ys, xs = np.nonzero(T == 0)
            if not len(ys): break
            tapa = 4 if kind in ('frutal', 'glorieta') else 2; best = None
            for i in v.rng.sample(range(len(ys)), min(400, len(ys))):
                y, x = int(ys[i]), int(xs[i]); far = min([math.hypot(x - a, y - b) for a, b in hechos] + [99])
                if kind in ('patio', 'huerto') and ((v.g[y:y + h, x:x + w] == 106).any() or not v.casa[max(0, y - 6):y + h + 7, max(0, x - 4):x + w + 4].any()): continue
                if far < aparte or v.casa[max(0, y - (tapa if kind == 'frutal' else 1)):y, x:x + w].any(): continue
                q = far * .2 + v.rng.random() * 6
                if best is None or q > best[0]: best = (q, x, y)
            if best is None: break
            _, x, y = best; hechos.append((x, y)); v.parque(kind, x, y, w, h)
    def todo(v, gx, plaza):
        s = v.s; r = v.rng; g = v.g; W, H = v.W, v.H; R = s.id; px, py, pr = plaza
        # torres de la muralla: esquinas y a compás, con las de la puerta como remate
        for x in (0, W - 3):
            for y in [5] + [24, 42, 60, 78] + [H]: s.art_('torre_muro', x + 1.5, y - .1)
        for i in range(1, 6): x = 3 + (W - 6) * i // 6; s.art_('torre_muro', x + .5, 4.9)
        for x in range(20, W - 12, 20):
            if abs(x - gx) > 12: s.art_('torre_muro', x + .5, H - .1)
        # la avenida: árbol, farola, árbol, estatua; siempre a la misma distancia
        for i, y in enumerate(range(py + pr + 3, H - 14, 3)):
            for dx in (-5, 5):
                x = gx + dx
                if not v.cabe(x, y): continue
                if i % 2 == 0: v.arbol(x, y, 0, False)
                elif i % 4 == 1: v.pon('farola', x, y); v.luz(x + .5, y - 1.7, 4.2)
                else: v.pon(f'estatua{i // 4 % 3}', x, y)
        # bulevares: al norte de cada avenida, árboles en fila; al sur, setos bajos y flores
        for y in range(7, H - 6):
            for x in range(5, W - 6):
                if g[y][x] not in (46, 106): continue
                if g[y + 1][x] in (45, 58, 44) and x % 6 == 2: v.arbol(x, y, x // 6 % 2, False)
                elif g[y + 1][x] in (45, 58, 44) and x % 12 == 5 and v.cabe(x, y): v.pon('farola', x, y); v.luz(x + .5, y - 1.7, 4.2)
                elif g[y - 1][x] in (45,) and x % 8 in (0, 2, 4) and v.cabe(x, y, 2, 1) and g[y - 1][x + 1] == 45: v.pon('seto1' if x % 16 < 8 else 'seto0', x, y, 2, 1)
        # huecos entre casas: valla, rosal o leña; nunca se cierra el paso de la calle
        for k, bx, base, door, kind, a in s.builds:
            bw = math.ceil(a.w / 16); x = bx + bw; v.fachada(k, bx, base, door, bw)
            if v.cabe(x, base - 1, 2, 1) and kind != 'militar': v.pon(r.choice(('valla', 'valla', 'seto1', 'lena')), x, base - 1, 2, 1)
            elif v.cabe(x, base - 1): v.pon(r.choice(('rosal', 'maceta', 'topiario')), x, base - 1)
        for kind, w, h, most, ap in (('estanque', 12, 8, 2, 40), ('glorieta', 11, 9, 2, 40), ('rosaleda', 14, 7, 2, 34), ('frutal', 9, 7, 2, 34), ('huerto', 9, 6, 3, 24), ('estanque', 8, 6, 2, 28), ('rosaleda', 10, 6, 3, 24), ('juegos', 8, 5, 3, 22), ('patio', 6, 3, 5, 20), ('rincon', 6, 4, 10, 12)): v.coloca(kind, w, h, most, ap)
        # y el resto respira: árboles sueltos, rosales y macizos en la hierba
        cells = [(x, y) for y in range(8, H - 5) for x in range(5, W - 5) if v.libre[y][x]]; r.shuffle(cells)
        for x, y in cells:
            q = r.random()
            if q < .10: v.arbol(x, y)
            elif q < .13 and v.cabe(x, y): v.pon('rosal', x, y); v.toma(x - 1, y - 1, 3, 3)
            elif q < .19 and v.cabe(x - 1, y - 1, 5, 3): v.bajo(lambda x=x, y=y: arriate(R, 48, 26, x * 7 + y), x, y); v.toma(x - 1, y - 1, 5, 3)
    def fachada(v, k, bx, base, door, bw):
        """una franja de flores al pie de cada casa y losa ante la puerta"""
        R = v.s.id; dx = door[0]
        if k in ('herreria', 'almacen', 'cuartel', 'prision'): return
        for a, b in ((bx, dx - .4), (dx + 1.4, bx + bw)):
            if b - a >= .9: v.bajo(lambda a=a, b=b: arriate(R, int((b - a) * 16) - 3, 13, int(a * 9) + base, [BLOOM[R][(bx + base) % 4], BLOOM[R][(bx + base + 1) % 4]]), a + .1, base)
def acaba(im, p, W, H):
    """todo lo que se pinta en el suelo de la ciudad una vez puesto el plano"""
    rid = p.id; v = p.verde; c = im[:H * 16, :W * 16]; g = np.array([[ord(q) for q in r[:W]] for r in p.g[:H]], np.uint8); suelo(c, rid, g); cx, cy = p.castillo
    # sombra de casas y muros sobre la hierba y la calle
    walk = np.repeat(np.repeat(np.isin(g, [ord(q) for q in '.:-,dj']), 16, 0), 16, 1)
    for q, k in ((4, .72), (9, .86)): wall = np.repeat(np.repeat(g == 35, 16, 0), 16, 1); o = np.zeros_like(wall); o[q:] = wall[:-q]; m = o & walk; c[m] = (c[m] * k).astype(np.uint8)
    west = np.repeat(np.repeat(g == 84, 16, 0), 16, 1); o = np.zeros_like(west); o[:, 6:] = west[:, :-6]; m = o & walk; c[m] = (c[m] * .78).astype(np.uint8)
    muralla(c, rid, 0, 0, W, H, 3, 2, 3, 11); gx = p.gate; ys, xs = np.nonzero(g[H - 3:] == 45); door = p.puerta_suelo
    c[(H - 3) * 16:, (gx - 2) * 16:(gx + 3) * 16] = door
    muralla(c, rid, cx, cy, 34, 38, 1, 1, 0, 23, True)
    m = cx + 17; c[(cy + 34) * 16:(cy + 38) * 16, (m - 2) * 16:(m + 3) * 16] = p.patio_suelo
    for f, x, y in v.pinta:
        if f == 'sombra': sombra(c, x, y, 17, 6); continue
        pega(c, f(), x, y)
