"""THE SOUTHERN LANDS (2026-12-07): a second continent south of the old world, across the Southern Sea.

  python Tools/GameGen/south.py            -> Assets/Game/Resources/South/south.txt (+ a preview in Tools/GameGen/previews)

The old world is not touched. The new lands live below it in the same world coordinates: south row r is world row
480 + r, so world y = -1 - r (negative). The game adds these rows at runtime (SouthLands.cs) and streams the ground,
the scenery and the towns around the hero. Six biomes, six living towns (each with its own kind of buildings), four
castles and six dungeons; ferries join it to the old world.

Terrain letters are the ones of World2.txt ('.' grass, 'f' forest floor, 'v' mushroom moss, 'd' sand, 'n' snow,
'c'/'C' cliffs, 'w' water, '=' bridge, '_' road, 'p' plaza, 'F' field, 's' marsh, 'O' ocean, 'k' rock).
"""
import math, os, random, heapq
import numpy as np
from PIL import Image
import scipy.ndimage as nd

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'South', 'south.txt')
PREV = os.path.join(ROOT, 'Tools', 'GameGen', 'previews', 'south_preview.png')
W, H = 720, 640
SEED = 20261207
rng = random.Random(SEED)
nrng = np.random.default_rng(SEED)

# ------------------------------------------------------------------ biomes
# Laid out by climate (2026-12-07): cold in the north (by the strait), hot in the south; wet in the west, dry in the
# east. Neighbours are always kin (glacier by the fjords and the misty highlands, the volcano by the canyons and the
# dunes...), and the borders are feathered over several cells, so one land fades into the next.
# region letter, name, seeds (x, y as fractions)
BIOMES = {
    '5': ('FIORDOS DE ESCARCHA', [(.12, .22)]),
    '6': ('GLACIAR DE HIELO ETERNO', [(.29, .12)]),
    'T': ('TIERRAS ALTAS DE BRUMAGRIS', [(.47, .14)]),
    '7': ('BOSQUE PETRIFICADO', [(.64, .13)]),
    '8': ('SALINAS BLANCAS', [(.82, .21)]),
    '9': ('VALLE DE LOS CEREZOS', [(.09, .34)]),
    '0': ('BOSQUE OTOÑAL', [(.27, .28)]),
    'P': ('LLANURAS DORADAS', [(.46, .32)]),
    '!': ('PÁRAMO EMBRUJADO', [(.66, .29)]),
    '$': ('TIERRA CORRUPTA', [(.86, .40)]),
    '%': ('CLARO FEÉRICO', [(.19, .48)]),
    'M': ('BOSQUE DE LOS HONGOS GIGANTES', [(.36, .50)]),
    '&': ('LLANURAS DE CRISTAL', [(.55, .47)]),
    '@': ('RUINAS CELESTES', [(.73, .50)]),
    'Y': ('SELVA DE YTZAL', [(.08, .62)]),
    '+': ('MANGLAR HUNDIDO', [(.21, .74)]),
    '^': ('DELTA DE LAS CRECIDAS', [(.37, .68)]),
    '*': ('SABANA DEL SOL', [(.53, .64)]),
    'R': ('CAÑONES ROJOS', [(.70, .65)]),
    '>': ('TIERRAS VOLCÁNICAS', [(.88, .58)]),
    '<': ('ARCHIPIÉLAGO DE LAS GAVIOTAS', [(.33, .90)]),
    ')': ('DUNAS DEL OASIS', [(.58, .84)]),
    'S': ('COSTA DE CORAL', [(.82, .82)]),
}
# interiors (dungeons and castles): their own region letters
PLACES = [
    # kind, id, name, region, (x, row) wanted, theme
    ('castle', 'Castle_Ytzal', 'TEMPLO-FORTALEZA DE YTZAL', 'N', (60, 400), 'jungle'),
    ('castle', 'Castle_Obsidiana', 'CIUDADELA DE OBSIDIANA', 'O', (640, 360), 'obsidian'),
    ('castle', 'Castle_Brumagris', 'CASTILLO DE BRUMAGRIS', 'Q', (340, 80), 'frost'),
    ('castle', 'Castle_Coral', 'FORTALEZA DEL CORAL HUNDIDO', 'U', (600, 540), 'coral'),
    ('dungeon', 'Cave_Raices', 'RAÍCES DEL ÁRBOL MADRE', 'X', (90, 430), 'roots'),
    ('dungeon', 'Cave_Micelial', 'GRUTA MICELIAL', 'Z', (250, 330), 'fungus'),
    ('dungeon', 'Cave_Rocaroja', 'MINAS PROFUNDAS DE ROCAROJA', '1', (520, 440), 'mine'),
    ('dungeon', 'Crypt_Bruma', 'CRIPTA DE LOS REYES DE BRUMA', '2', (470, 180), 'crypt'),
    ('dungeon', 'Cave_Mareas', 'CUEVA DE LAS MAREAS', '3', (150, 490), 'tide'),
    ('dungeon', 'Cave_Escarabajo', 'NIDO DE LA REINA ESCARABAJO', '4', (380, 420), 'hive'),
]
# towns: id, name, centre, half size, building style
TOWNS = [
    ('aurora', 'CIUDAD DE AURORA', (330, 205), (30, 22), 'stone'),
    ('mirasol', 'MIRASOL', (420, 268), (22, 15), 'farm'),
    ('ytzala', 'YTZALÁ', (80, 360), (19, 15), 'tree'),
    ('brotaluz', 'BROTALUZ', (262, 318), (18, 14), 'mushroom'),
    ('rocaroja', 'ROCAROJA', (505, 400), (20, 14), 'adobe'),
    ('coral', 'PUERTO CORAL', (610, 500), (20, 15), 'stilt'),
]
# ferries: dock on the old world (world cells, searched near) <-> dock here
FERRIES = [
    ('ferry_coral', 'PUERTO CORAL', (503, 468), (640, 520)),
    ('ferry_norte', 'MUELLE DEL NORTE', (150, 470), (200, 44)),
]


def vnoise(scale, seed, shape=(H, W)):
    r = np.random.default_rng(seed)
    acc = np.zeros(shape, np.float32); amp = 1.0; tot = 0; s = scale
    for _ in range(4):
        g = r.random((int(shape[0] / s) + 3, int(shape[1] / s) + 3)).astype(np.float32)
        up = nd.zoom(g, s, order=3)[:shape[0], :shape[1]]
        acc += up * amp; tot += amp; amp *= 0.5; s = max(2, s / 2)
    a = acc / tot
    return (a - a.min()) / (a.max() - a.min() + 1e-6)


def main():
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    # ---------------------------------------------------------------- land
    ex = (xx - W * 0.5) / (W * 0.47); ey = (yy - H * 0.52) / (H * 0.45)
    land = 1 - (ex * ex + ey * ey) ** 1.1 + (vnoise(48, 1) - 0.5) * 1.0 + (vnoise(14, 2) - 0.5) * 0.22
    land[yy < 30] = -1                                          # the strait under the old world
    land -= np.clip((40 - yy) / 10, 0, 1) * 0.6
    land -= np.clip((yy - (H - 70)) / 40, 0, 1) * 0.9 + np.clip((40 - np.minimum(xx, W - 1 - xx)) / 30, 0, 1) * 0.7
    # the archipelago: south-west the land breaks into islands
    arch = np.clip(1 - np.hypot(xx - 0.33 * W, (yy - 0.9 * H) * 1.4) / 90, 0, 1)
    land -= arch * (vnoise(9, 3) > 0.52) * 1.2
    land += arch * 0.25
    edge = np.minimum.reduce([xx, W - 1 - xx, H - 1 - yy]) < 10
    land[edge] = -1
    is_land = land > 0.04
    lab, n = nd.label(is_land)                                  # keep the main land and the big islands
    sizes = nd.sum(is_land, lab, range(1, n + 1))
    keep = [i + 1 for i, s in enumerate(sizes) if s > 600]
    is_land = np.isin(lab, keep)
    # ---------------------------------------------------------------- biomes (warped Voronoi, feathered borders)
    wx = (vnoise(40, 11) - 0.5) * 60; wy = (vnoise(40, 12) - 0.5) * 60
    d1 = np.full((H, W), 1e9, np.float32); d2 = np.full((H, W), 1e9, np.float32)
    r1 = np.full((H, W), ord('P'), np.int32); r2 = np.full((H, W), ord('P'), np.int32)
    for k, (name, seeds) in BIOMES.items():
        for sx, sy in seeds:
            d = np.hypot(xx + wx - sx * W, (yy + wy - sy * H) * 1.05)
            m1 = d < d1; m2 = ~m1 & (d < d2)
            d2 = np.where(m1, d1, np.where(m2, d, d2)); r2 = np.where(m1, r1, np.where(m2, ord(k), r2))
            d1 = np.where(m1, d, d1); r1 = np.where(m1, ord(k), r1)
    # the ecotone: within BAND cells of a border a cell takes the neighbour's land, more often the closer it is
    BAND = 9.0
    jitter = nrng.random((H, W)).astype(np.float32) * 0.6 + vnoise(6, 13) * 0.4
    swap = (d2 - d1) < BAND * (1 - jitter) * 0.9
    reg = r1.copy()                                             # the region (names, music, creatures) never feathers
    look = np.where(swap & (jitter < 0.5), r2, r1)              # what the land looks like does
    R = np.where(is_land, reg, ord('O')).astype(np.int32)
    Lk = np.where(is_land, look, ord('O')).astype(np.int32)
    ter = np.full((H, W), ord('O'), np.int32)
    lnd = is_land
    def setm(mask, c): ter[mask & lnd] = ord(c)
    hgt = vnoise(36, 21)
    rough = vnoise(10, 22)
    n1, n2, n3 = vnoise(30, 23), vnoise(22, 24), vnoise(26, 25)
    def B(c): return Lk == ord(c)
    dist_sea = nd.distance_transform_edt(lnd)
    # cold north
    setm(B('5'), '.'); setm(B('5') & (hgt > 0.6), 'n'); setm(B('5') & (np.abs(vnoise(24, 31) - 0.5) < 0.025), 'C')
    setm(B('6'), 'n'); setm(B('6') & (hgt > 0.72), 'C'); setm(B('6') & (n1 > 0.78), 'w')          # frozen lakes (tinted ice)
    setm(B('T'), '.'); setm(B('T') & (hgt > 0.62), 'n'); setm(B('T') & (hgt > 0.8), 'C')
    setm(B('T') & (np.abs(vnoise(28, 27) - 0.5) < 0.02) & (hgt > 0.4), 'C')
    setm(B('7'), '.'); setm(B('7') & (n2 > 0.7), 'k')                                           # stone outcrops
    setm(B('8'), 'd'); setm(B('8') & (n3 > 0.82), 's')                                          # brine pools
    # temperate
    setm(B('9'), '.'); setm(B('9') & (n1 > 0.7), 'f')
    setm(B('0'), 'f'); setm(B('0') & (n2 > 0.66), '.')
    setm(B('P'), '.'); setm(B('P') & (vnoise(30, 28) > 0.73), 'f')
    setm(B('!'), '.'); setm(B('!') & (n2 > 0.7), 's')
    setm(B('$'), 'v'); setm(B('$') & (n3 > 0.74), 'a'); setm(B('$') & (n1 > 0.86), 'k')
    setm(B('%'), '.'); setm(B('%') & (n3 > 0.62), 'v'); setm(B('%') & (n1 > 0.76), 'f')
    setm(B('M'), 'v'); setm(B('M') & (n3 > 0.72), 'f')
    setm(B('&'), '.'); setm(B('&') & (n2 > 0.72), 'v')
    setm(B('@'), '.'); setm(B('@') & (np.abs(vnoise(20, 32) - 0.5) < 0.03), 'c'); setm(B('@') & (hgt > 0.82), 'c')
    # warm south
    setm(B('Y'), 'f'); setm(B('Y') & (n1 > 0.68), '.'); setm(B('Y') & (n2 > 0.76), 's')
    setm(B('+'), 's'); setm(B('+') & (n1 > 0.5), '.'); setm(B('+') & (vnoise(12, 33) > 0.7), 'w')
    setm(B('^'), 'h')                                                                           # the floodplain (dry until a flood)
    setm(B('*'), '.'); setm(B('*') & (n2 > 0.62), 'd')
    setm(B('R'), 'd'); setm(B('R') & (np.abs(vnoise(30, 26) - 0.5) < 0.022), 'c'); setm(B('R') & (hgt > 0.8), 'c')
    setm(B('>'), 'a'); setm(B('>') & (np.abs(vnoise(18, 34) - 0.5) < 0.03), 'L'); setm(B('>') & (n1 > 0.8), 'L')
    setm(B('>') & (hgt > 0.78), 'k')
    setm(B('<'), '.'); setm(B('<') & (dist_sea < 6 + rough * 4), 'd')
    setm(B(')'), 'd'); setm(B(')') & (vnoise(26, 35) > 0.86), 'w')                              # the oases
    setm(B('S'), '.'); setm(B('S') & (dist_sea < 9 + rough * 6), 'd'); setm(B('S') & (vnoise(20, 29) > 0.7) & (dist_sea > 12), 'f')
    # lakes in the green lands
    lakes = (vnoise(34, 30) > 0.84) & lnd & (dist_sea > 16) & np.isin(Lk, [ord(c) for c in 'P9%MY0'])
    setm(lakes, 'w')
    T = ter
    # ---------------------------------------------------------------- rivers (down the height field to the sea)
    def river(x, y, seed):
        r = random.Random(seed); pts = []
        for _ in range(900):
            pts.append((x, y))
            if not lnd[int(y), int(x)]: break
            # flow away from the highlands: toward the nearest sea, wobbling
            dx = dist_sea[int(y), int(x)]
            best = None
            for ang in range(0, 360, 30):
                a = math.radians(ang + r.uniform(-12, 12))
                nx, ny = x + math.cos(a) * 2.2, y + math.sin(a) * 2.2
                if not (2 < nx < W - 3 and 2 < ny < H - 3): continue
                v = dist_sea[int(ny), int(nx)] + r.uniform(-1.2, 1.2) + (hgt[int(ny), int(nx)] * 3)
                if best is None or v < best[0]: best = (v, nx, ny)
            if best is None: break
            x, y = best[1], best[2]
        for (px, py) in pts:
            for oy in range(-1, 2):
                for ox in range(-1, 2):
                    X, Y = int(px) + ox, int(py) + oy
                    if 0 <= X < W and 0 <= Y < H and lnd[Y, X] and abs(ox) + abs(oy) <= 1 + (seed % 2):
                        T[Y, X] = ord('w')
    for i, (x, y) in enumerate([(470, 120), (300, 250), (150, 180), (560, 300), (420, 150), (300, 420), (250, 470), (340, 440)]):
        river(x, y, 100 + i)
    # ---------------------------------------------------------------- towns
    towns_out, builds = [], []
    clear = np.zeros((H, W), bool)                              # no trees here
    town_mask = np.zeros((H, W), bool)
    for tid, name, (cx, cy), (hw, hh), style in TOWNS:
        x0, x1, y0, y1 = cx - hw, cx + hw, cy - hh, cy + hh
        town_mask[y0:y1 + 1, x0:x1 + 1] = True
        base = {'stone': '.', 'farm': '.', 'tree': 'f', 'mushroom': 'v', 'adobe': 'd', 'stilt': 'd'}[style]
        sub = T[y0:y1 + 1, x0:x1 + 1]
        sub[(sub != ord('O'))] = ord(base)
        sub[:] = np.where(sub == ord('O'), ord('O'), sub)
        # the plaza and the streets
        T[cy - 3:cy + 4, cx - 5:cx + 6] = ord('p')
        T[cy, x0 + 2:x1 - 1] = ord('_'); T[cy + 1, x0 + 2:x1 - 1] = ord('_')
        T[y0 + 2:y1 - 1, cx] = ord('_'); T[y0 + 2:y1 - 1, cx + 1] = ord('_')
        clear[y0 - 3:y1 + 4, x0 - 3:x1 + 4] = True
        towns_out.append((tid, name, x0, y0, x1, y1, style, cx, cy))
        # buildings: around the plaza, along the streets, never on the streets
        kinds = {
            'stone': ['manor', 'townhouse', 'townhouse_b', 'tower', 'chapel', 'townhouse', 'guild', 'townhouse_b', 'market', 'market', 'fountain'],
            'farm': ['farmhouse', 'barn', 'farmhouse_b', 'silo', 'windmill', 'farmhouse', 'haystack', 'haystack', 'barn'],
            'tree': ['treehouse', 'treehouse_b', 'hut', 'treehouse', 'hut', 'totem', 'hut', 'treehouse_b'],
            'mushroom': ['mushhouse', 'mushhouse_b', 'mushhouse', 'mushtower', 'mushhouse_b', 'glowshroom', 'glowshroom'],
            'adobe': ['adobe', 'adobe_b', 'adobe', 'minehead', 'adobe_b', 'adobe', 'cart'],
            'stilt': ['stilt', 'stilt_b', 'shellhouse', 'stilt', 'lighthouse', 'stilt_b', 'netrack', 'shellhouse'],
        }[style]
        spots = []
        for (ox, oy) in [(-12, -7), (12, -7), (-12, 9), (12, 9), (-22, -7), (22, -7), (-22, 9), (22, 9), (0, -14), (0, 16), (-6, 6), (6, -9),
                         (-28, 0), (28, 0)]:
            spots.append((cx + ox, cy + oy))
        k = 0
        for (bx, by) in spots:
            if k >= len(kinds): break
            if not (x0 + 2 <= bx <= x1 - 2 and y0 + 3 <= by <= y1): continue
            if T[by, bx] in (ord('O'), ord('w')): continue
            builds.append((tid, kinds[k], bx, by)); k += 1
        builds.append((tid, 'campfire', cx + 3, cy + 2))
        builds.append((tid, 'sign', cx - 3, cy + 3))
        builds.append((tid, 'well' if style in ('stone', 'farm', 'adobe') else 'lamp', cx - 4, cy - 2))
        # farm fields around Mirasol
        if style == 'farm':
            for (fx, fy, fw, fh) in [(x0 - 14, y0 + 2, 11, 7), (x1 + 4, y0 + 3, 12, 6), (x0 - 12, y1 - 6, 10, 6), (x1 + 3, y1 - 5, 11, 7)]:
                sub = T[fy:fy + fh, fx:fx + fw]
                sub[(sub != ord('O')) & (sub != ord('w'))] = ord('F')
    # ---------------------------------------------------------------- places (entrances)
    def snap(x, y, r=40):
        bestp = None
        for dy in range(-r, r + 1):
            for dx in range(-r, r + 1):
                X, Y = x + dx, y + dy
                if not (6 < X < W - 6 and 6 < Y < H - 6): continue
                ok = all(T[Y + j, X + i] not in (ord('O'), ord('w'), ord('c'), ord('C'), ord('s'), ord('L'), ord('k'))
                         for j in range(-4, 3) for i in range(-4, 5))
                if ok and not town_mask[Y, X]:
                    d = dx * dx + dy * dy
                    if bestp is None or d < bestp[0]: bestp = (d, X, Y)
        return (bestp[1], bestp[2]) if bestp else (x, y)
    places = []
    for kind, pid, name, rg, (x, y), theme in PLACES:
        if kind != 'castle': continue                           # the dungeons hide in the wild, after the roads
        X, Y = snap(x, y)
        T[Y - 2:Y + 3, X - 3:X + 4] = np.where(np.isin(T[Y - 2:Y + 3, X - 3:X + 4], [ord('n'), ord('f'), ord('v')]),
                                              T[Y - 2:Y + 3, X - 3:X + 4], T[Y - 2:Y + 3, X - 3:X + 4])
        clear[Y - 5:Y + 4, X - 5:X + 6] = True
        places.append((kind, pid, name, rg, X, Y, theme))
    docks = []
    for fid, name, old, (x, y) in FERRIES:
        # the dock: on the shore, the sea right next to it
        bestp = None
        for dy in range(-20, 21):
            for dx in range(-20, 21):
                X, Y = x + dx, y + dy
                if not (4 < X < W - 4 and 4 < Y < H - 4) or T[Y, X] == ord('O'): continue
                if not any(T[Y + j, X + i] == ord('O') for j in range(-3, 4) for i in range(-3, 4)): continue
                if any(T[Y + j, X + i] in (ord('c'), ord('C'), ord('w'), ord('L'), ord('k')) for j in range(-2, 3) for i in range(-2, 3)): continue
                d = dx * dx + dy * dy
                if bestp is None or d < bestp[0]: bestp = (d, X, Y)
        X, Y = (bestp[1], bestp[2]) if bestp else (x, y)
        clear[Y - 4:Y + 4, X - 4:X + 5] = True
        docks.append((fid, name, old, X, Y))
    # ---------------------------------------------------------------- roads (A*) between the towns, places and docks
    cost = np.ones((H, W), np.float32)
    cost[T == ord('O')] = 1e6
    cost[T == ord('w')] = 40; cost[T == ord('s')] = 6
    cost[np.isin(T, [ord('c'), ord('C')])] = 60
    cost[T == ord('n')] = 2.5; cost[T == ord('f')] = 1.6; cost[T == ord('v')] = 1.4
    cost[T == ord('L')] = 1e6; cost[T == ord('k')] = 80; cost[T == ord('a')] = 1.8; cost[T == ord('h')] = 2.0
    cost[T == ord('_')] = 0.5; cost[T == ord('p')] = 0.5
    def astar(a, b):
        sx, sy = a; gx, gy = b
        openq = [(0, sx, sy)]; came = {(sx, sy): None}; g = {(sx, sy): 0}
        while openq:
            _, x, y = heapq.heappop(openq)
            if (x, y) == (gx, gy): break
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                X, Y = x + dx, y + dy
                if not (1 <= X < W - 1 and 1 <= Y < H - 1): continue
                c = cost[Y, X]
                if c >= 1e6: continue
                ng = g[(x, y)] + c
                if ng < g.get((X, Y), 1e18):
                    g[(X, Y)] = ng; came[(X, Y)] = (x, y)
                    heapq.heappush(openq, (ng + (abs(X - gx) + abs(Y - gy)) * 0.5, X, Y))
        path, cur = [], (gx, gy)
        while cur in came and cur is not None:
            path.append(cur); cur = came[cur]
        return path[::-1]
    town_c = {t[0]: (t[7], t[8]) for t in towns_out}
    links = [('aurora', 'mirasol'), ('mirasol', 'rocaroja'), ('aurora', 'ytzala'), ('ytzala', 'brotaluz'), ('mirasol', 'brotaluz'),
             ('brotaluz', 'coral'), ('rocaroja', 'coral')]
    targets = [(town_c[a], town_c[b]) for a, b in links]
    for kind, pid, name, rg, X, Y, theme in places:                  # only the castles have a road
        near = min(town_c.values(), key=lambda c: (c[0] - X) ** 2 + (c[1] - Y) ** 2)
        targets.append(((X, Y + 3), near))
    for fid, name, old, X, Y in docks:
        near = min(town_c.values(), key=lambda c: (c[0] - X) ** 2 + (c[1] - Y) ** 2)
        targets.append(((X, Y), near))
    for a, b in targets:
        for (x, y) in astar(a, b):
            for (X, Y) in ((x, y), (x + 1, y), (x, y + 1)):
                c = T[Y, X]
                if c == ord('O'): continue
                if c in (ord('w'), ord('s')): T[Y, X] = ord('=')
                elif c in (ord('c'), ord('C'), ord('k')): T[Y, X] = ord('_')
                elif c not in (ord('p'), ord('=')): T[Y, X] = ord('_')
                clear[Y, X] = True
            cost[y, x] = min(cost[y, x], 0.5)
    # ---------------------------------------------------------------- the hidden dungeons
    # No road leads to them. Each one is far from the roads, in the thick of its biome, ringed by a wall of rock with a
    # single narrow gap on the side away from the roads, and guarded: a pack at the gap, more inside, and a champion.
    road = np.isin(T, [ord('_'), ord('='), ord('p')])
    road_d = nd.distance_transform_edt(~road)
    town_d = nd.distance_transform_edt(~town_mask)
    guards = []
    GUARDS = {
        'roots': ['Werewolf', 'WolfWarrior', 'GoblinShaman'], 'fungus': ['SlimeGreen', 'Tentacle', 'Maw'],
        'mine': ['GoblinAxe', 'Orc', 'OrcBerserker'], 'crypt': ['SkeletonWarrior', 'Reaper', 'KnightFallen'],
        'tide': ['OrcCorsair', 'GoblinViking', 'SlimeGreen'], 'hive': ['Bat', 'BloodToxic', 'EyeWatcher'],
        'jungle': ['WolfWarrior', 'GoblinShaman'], 'obsidian': ['DemonAxe', 'FlameSkull'], 'frost': ['OrcFrost', 'SkeletonWarrior'],
        'coral': ['OrcCorsair', 'GoblinViking'],
    }
    rx, ry = 8.5, 6.5
    for kind, pid, name, rg, (x, y), theme in PLACES:
        if kind == 'castle': continue
        bestp = None
        for dy in range(-55, 56):
            for dx in range(-55, 56):
                X, Y = x + dx, y + dy
                if not (14 < X < W - 14 and 12 < Y < H - 12): continue
                if road_d[Y, X] < 20 or town_d[Y, X] < 30 or clear[Y, X]: continue
                ok = all(lnd[Y + j, X + i] and T[Y + j, X + i] not in (ord('O'), ord('w'), ord('s'), ord('='), ord('L'))
                         for j in range(-8, 9, 2) for i in range(-10, 11, 2))
                if not ok: continue
                d = dx * dx + dy * dy
                if bestp is None or d < bestp[0]: bestp = (d, X, Y)
        X, Y = (bestp[1], bestp[2]) if bestp else (x, y)
        # the side of the gap: away from the nearest road
        ry_, rx_ = np.unravel_index(np.argmin(np.where(road, (yy - Y) ** 2 + (xx - X) ** 2, 1e9)), road.shape)
        ang = math.atan2(Y - ry_, X - rx_)
        gx, gy = math.cos(ang), math.sin(ang)
        rock = ord('C') if R[Y, X] == ord('T') else ord('c')
        floor = {ord('Y'): ord('f'), ord('M'): ord('v'), ord('R'): ord('d'), ord('T'): ord('.'), ord('S'): ord('d'), ord('>'): ord('a'),
                 ord('$'): ord('v'), ord(')'): ord('d'), ord('8'): ord('d'), ord('6'): ord('n')}.get(R[Y, X], ord('.'))
        rock = ord('k') if R[Y, X] in (ord('>'), ord('$'), ord('7')) else rock
        for j in range(-10, 11):
            for i in range(-12, 13):
                e = ((i / rx) ** 2 + (j / ry) ** 2) ** 0.5
                if e > 1.45: continue
                cx_, cy_ = X + i, Y + j
                into_gap = (i * gx + j * gy) / max(0.01, (i * i + j * j) ** 0.5) > 0.88
                if e < 0.78 or (into_gap and e < 1.45): T[cy_, cx_] = floor          # the hollow and the gap
                else: T[cy_, cx_] = rock                                       # the wall of rock
                clear[cy_, cx_] = True
        places.append((kind, pid, name, rg, X, Y, theme))
        types = GUARDS.get(theme, ['Skeleton'])
        gap = (X + gx * 11, Y + gy * 9)
        for k in range(3): guards.append((pid, types[k % len(types)], round(gap[0] + (k - 1) * 1.6, 1), round(gap[1] + 1.5 * gy, 1), 0))
        for k in range(3): guards.append((pid, types[(k + 1) % len(types)], round(X - 4 + k * 4, 1), round(Y + 3, 1), 0))
        guards.append((pid, types[-1], round(X + gx * 5, 1), round(Y + gy * 4, 1), 1))     # the champion of the place
    for kind, pid, name, rg, X, Y, theme in places:
        if kind != 'castle': continue
        types = GUARDS.get(theme, ['Skeleton'])
        for k in range(3): guards.append((pid, types[k % len(types)], X - 3 + k * 3, Y + 4, 1 if k == 1 else 0))
    # ---------------------------------------------------------------- scenery
    ent = np.full((H, W), ord(' '), np.int32)
    dens = vnoise(18, 40)
    white = nrng.random((H, W))
    pick = nrng.random((H, W))
    def scatter(mask, chars, p):
        m = mask & (white < p) & ~clear & np.isin(T, [ord(c) for c in '.fvdnFah'])
        m &= ~np.isin(T, [ord('_'), ord('p'), ord('F')])
        idx = np.argwhere(m)
        for (y, x) in idx:
            if ent[max(0, y - 1):y + 2, max(0, x - 1):x + 2].max() != ord(' '): continue
            ent[y, x] = ord(chars[int(pick[y, x] * len(chars))])
    def L_(c): return Lk == ord(c)
    def tr(c): return T == ord(c)
    scatter(L_('5') & tr('.'), 'iiItr', 0.07 * (0.4 + dens)); scatter(L_('5') & tr('n'), 'IIW', 0.05)
    scatter(L_('6'), 'NNWI', 0.035)
    scatter(L_('T') & tr('.'), 'iiItWr', 0.06 * (0.4 + dens)); scatter(L_('T') & tr('n'), 'IIW', 0.05)
    scatter(L_('7'), 'pppPRr', 0.06 * (0.5 + dens))
    scatter(L_('8'), 'xxXr', 0.025)
    scatter(L_('9') & tr('.'), 'CCcBByz', 0.05 * (0.5 + dens)); scatter(L_('9') & tr('f'), 'CCcBB', 0.16)
    scatter(L_('0') & tr('f'), 'AAAtT', 0.17 * (0.5 + dens)); scatter(L_('0') & tr('.'), 'Agyz', 0.04)
    scatter(L_('P') & tr('f'), 'TUtTA', 0.16); scatter(L_('P') & tr('.'), 'tyzgTAr', 0.018 + 0.03 * (dens > 0.6))
    scatter(L_('!'), 'ggGDDuuz', 0.045)
    scatter(L_('$'), 'uuVVk', 0.05)
    scatter(L_('%'), 'FFfhHtT', 0.06 * (0.5 + dens))
    scatter(L_('M'), 'HHhhuHhb', 0.07 + 0.08 * (dens > 0.55))
    scatter(L_('&'), 'QQqrz', 0.04 * (0.5 + dens))
    scatter(L_('@'), 'LLlrz', 0.03)
    scatter(L_('Y') & tr('f'), 'JJJjYgGqJj', 0.18 * (0.5 + dens)); scatter(L_('Y') & tr('.'), 'jgyzY', 0.05)
    scatter(L_('+'), 'mmmje', 0.07)
    scatter(L_('^'), 'ldyzt', 0.03)
    scatter(L_('*'), 'aallllK', 0.035 * (0.5 + dens))
    scatter(L_('R'), 'KKbbrR4', 0.03)
    scatter(L_('>'), 'OOOvRr', 0.04)
    scatter(L_('<'), 'YYYgr', 0.05)
    scatter(L_(')'), 'ssKKY', 0.02)
    scatter(L_('S') & tr('d'), 'YYoorR', 0.03); scatter(L_('S') & tr('.'), 'YtgyY', 0.04); scatter(L_('S') & tr('f'), 'YYTj', 0.14)
    # palms around the oases
    oas = nd.binary_dilation((T == ord('w')) & L_(')'), iterations=3) & ~(T == ord('w')) & lnd & ~clear
    for (y, x) in np.argwhere(oas & (white < 0.25)):
        if ent[y, x] == ord(' '): ent[y, x] = ord('Y')
    # cattails and lilies by the water
    wat = np.isin(T, [ord('w'), ord('s')])
    shore = nd.binary_dilation(wat, iterations=1) & ~wat & lnd & ~clear
    m = shore & (white < 0.12)
    for (y, x) in np.argwhere(m):
        if ent[y, x] == ord(' '): ent[y, x] = ord('e')
    # ---------------------------------------------------------------- write
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    L = [f'SIZE {W} {H}', 'TERRAIN']
    L += [''.join(chr(c) for c in row) for row in T]
    L += ['REGIONS']
    L += [''.join(chr(c) for c in row) for row in R]
    L += ['ENTITIES']
    L += [''.join(chr(c) for c in row) for row in ent]
    for k, (name, _) in BIOMES.items(): L.append(f'REGIONNAME {k} {name}')
    for kind, pid, name, rg, X, Y, theme in places: L.append(f'REGIONNAME {rg} {name}')
    for tid, name, x0, y0, x1, y1, style, cx, cy in towns_out: L.append(f'TOWN {tid} {x0} {y0} {x1} {y1} {cx} {cy} {style} {name}')
    for tid, kind, bx, by in builds: L.append(f'BUILD {tid} {kind} {bx} {by}')
    for kind, pid, name, rg, X, Y, theme in places: L.append(f'PLACE {kind} {pid} {rg} {X} {Y} {theme} {name}')
    for pid, typ, gx, gy, elite in guards: L.append(f'GUARD {pid} {typ} {gx} {gy} {elite}')
    for fid, name, (ox, orow), X, Y in docks: L.append(f'DOCK {fid} {ox} {orow} {X} {Y} {name}')
    open(OUT, 'w', encoding='utf-8', newline='\n').write('\n'.join(L) + '\n')
    # ---------------------------------------------------------------- preview
    pal = {'.': (70, 140, 60), 'f': (40, 100, 45), 'v': (110, 70, 130), 'd': (220, 190, 120), 'n': (235, 240, 245), 'c': (150, 70, 50),
           'C': (200, 205, 215), 'w': (50, 120, 210), '=': (150, 110, 70), '_': (190, 170, 130), 'p': (170, 160, 150), 'F': (200, 170, 80),
           's': (70, 100, 70), 'O': (25, 70, 140), 'k': (40, 40, 40), 'a': (70, 60, 60), 'L': (240, 90, 20), 'h': (120, 160, 90)}
    tint = {'P': (1.25, 1.1, 0.6), 'Y': (0.8, 1.05, 0.85), 'M': (1, 1, 1), 'R': (1.2, 0.7, 0.55), 'T': (0.95, 0.97, 1.05), 'S': (1.05, 1.05, 1.0),
            '9': (1.5, 1.0, 1.2), '0': (1.6, 0.9, 0.4), '!': (0.7, 0.7, 0.75), '$': (0.9, 0.6, 1.1), '%': (0.8, 1.3, 1.2), '&': (1.0, 1.1, 1.5),
            '@': (1.2, 1.2, 1.1), '+': (0.7, 0.9, 0.7), '^': (1.0, 1.2, 0.9), '*': (1.5, 1.3, 0.6), '>': (1.0, 0.6, 0.5), '<': (1.0, 1.1, 1.0),
            ')': (1.1, 1.0, 0.8), '5': (0.85, 0.95, 1.1), '6': (1, 1, 1), '7': (0.8, 0.8, 0.85), '8': (1, 1, 1)}
    img = np.zeros((H, W, 3), np.uint8)
    for y in range(H):
        for x in range(W):
            c = pal.get(chr(T[y, x]), (255, 0, 255)); t = tint.get(chr(Lk[y, x]), (1, 1, 1))
            if chr(T[y, x]) in '.fdvh': c = tuple(min(255, int(a * b)) for a, b in zip(c, t))
            if ent[y, x] != ord(' '): c = tuple(int(v * 0.6) for v in c)
            img[y, x] = c
    im = Image.fromarray(img).resize((W * 2, H * 2), Image.NEAREST)
    from PIL import ImageDraw
    d = ImageDraw.Draw(im)
    for tid, name, x0, y0, x1, y1, style, cx, cy in towns_out: d.rectangle([x0 * 2, y0 * 2, x1 * 2, y1 * 2], outline=(255, 220, 80)); d.text((x0 * 2, y0 * 2 - 12), name, fill=(255, 255, 255))
    for kind, pid, name, rg, X, Y, theme in places: d.ellipse([X * 2 - 5, Y * 2 - 5, X * 2 + 5, Y * 2 + 5], fill=(255, 40, 40) if kind == 'castle' else (60, 200, 255)); d.text((X * 2 + 7, Y * 2 - 5), name, fill=(255, 255, 255))
    for fid, name, old, X, Y in docks: d.rectangle([X * 2 - 4, Y * 2 - 4, X * 2 + 4, Y * 2 + 4], fill=(255, 255, 255))
    os.makedirs(os.path.dirname(PREV), exist_ok=True)
    im.save(PREV)
    print('ok', OUT, 'towns', len(towns_out), 'builds', len(builds), 'places', len(places), 'docks', docks)


if __name__ == '__main__':
    main()
