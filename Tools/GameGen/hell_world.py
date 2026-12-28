"""The Hell dimension as a world, generated like the Earth (2026-11-28).

  python Tools/GameGen/hell_world.py      -> Assets/Game/Resources/Hell.txt  (+ Documentation/CharacterPreviews/hell_map.png)
  then: python Tools/ArtGen2/paint_hell.py  (painted ground, like the Earth's)

300 x 220 cells, north = row 0 (enlarged 2026-12-25: a second world, four circles deep). Thirteen regions grown from seeds
and warped by noise, each with its own ground, structures, resources and creatures; the farther north, the deeper:
  I    A PUERTAS DEL ABISMO (the gate)   B CAMPOS DE CENIZA        C EL OSARIO
  II   D BOSQUE CALCINADO                I LAGO DEL AZUFRE         J CEMENTERIO DE LOS CONDENADOS
  III  H DITE, LA CIUDAD CAIDA           E RIOS DE FUEGO           F CIUDADELA NEGRA
  IV   K MONTE IGNARATH                  N TEMPLO DE LAS BRASAS    M CAMPO DE LA ULTIMA GUERRA     G TRONO DEL DIABLO
East of the map, a strip with seven dungeons (caverns, a maze, a library of rooms, a mine and the arena of a secret boss).
Everything stays reachable; islands are reached by levers that rebuild a bridge ('B') or by moving platforms.

TERRAIN  . basalt  , ash  ; bone dust  r scorched earth  p black road  c obsidian cliff (solid)
         L lava    = bridge (stable)   S bridge that sinks   i island cut off by the lava
         B broken bridge (a lever rebuilds it)
"""
import heapq
import os
import sys
from collections import deque

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'Hell.txt')
PREVIEW = os.path.join(ROOT, 'Documentation', 'CharacterPreviews', 'hell_map.png')
W, H = 300, 220
rng = np.random.default_rng(666)

REGIONS = [  # id, name, seed (x, row), ground
    ('A', 'PUERTAS DEL ABISMO', (150, 200), '.'),
    ('B', 'CAMPOS DE CENIZA', (58, 184), ','),
    ('C', 'EL OSARIO', (244, 186), ';'),
    ('D', 'BOSQUE CALCINADO', (46, 138), 'r'),
    ('I', 'LAGO DEL AZUFRE', (150, 152), '.'),
    ('J', 'CEMENTERIO DE LOS CONDENADOS', (252, 142), ','),
    ('H', 'DITE, LA CIUDAD CAÍDA', (58, 90), '.'),
    ('E', 'RÍOS DE FUEGO', (150, 106), '.'),
    ('F', 'CIUDADELA NEGRA', (246, 96), '.'),
    ('K', 'MONTE IGNARATH', (56, 40), 'r'),
    ('N', 'TEMPLO DE LAS BRASAS', (150, 62), '.'),
    ('M', 'CAMPO DE LA ÚLTIMA GUERRA', (244, 48), ','),
    ('G', 'TRONO DEL DIABLO', (150, 22), '.'),
]
ENTRY = (150, 210)
THRONE = (150, 14)
ARENAS = [('K', 'HellDragon', (84, 50), 'IGNARATH, EL DRAGÓN DEL VOLCÁN'), ('E', 'HellTitan', (184, 108), 'EL TITÁN DE MAGMA'), ('M', 'HellGeneral', (262, 34), 'EL GENERAL CAÍDO')]
VOLCANO = (56, 30)                               # the foot of the great volcano


def noise(scale, seed):
    r = np.random.default_rng(seed)
    gw, gh = W // scale + 3, H // scale + 3
    g = r.random((gh, gw))
    ys, xs = np.mgrid[0:H, 0:W] / scale
    x0, y0 = xs.astype(int), ys.astype(int)
    fx, fy = xs - x0, ys - y0
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    a = g[y0, x0] * (1 - fx) + g[y0, x0 + 1] * fx
    b = g[y0 + 1, x0] * (1 - fx) + g[y0 + 1, x0 + 1] * fx
    return a * (1 - fy) + b * fy


def fbm(seed, scales=((24, 1.0), (12, 0.5), (6, 0.25), (3, 0.12))):
    v = sum(noise(s, seed + i) * w for i, (s, w) in enumerate(scales))
    return (v - v.min()) / (v.max() - v.min())


# ======================================================================== the dungeons of Hell
# Three hot dungeons in a strip east of the Hell map (like the Earth's underground east of its surface): caverns grown by
# cellular automata, crossed by lava channels and full of fire jets, no fire altars, chests at their dead ends and a boss
# in the last chamber. Their stairs stand in the Campos de Ceniza, the Bosque Calcinado and the Ciudadela Negra.
DW, DH, DX0 = 56, 40, 306
DUNGEONS = [  # id, name, region of the stairs, boss type, boss name, creatures
    ('X', 'LA FORJA DEL ABISMO', 'B', 'DemonAsh', 'EL GÓLEM DEL HORNO', ['LavaSlime', 'DemonAsh', 'ImpBlade', 'HellBat', 'Hellhound'], 'cave'),
    ('Y', 'LAS CÁMARAS DEL BRUJO', 'D', 'JefeArchibrujo', 'EL ARCHIBRUJO', ['HellWarlock', 'DemonWraith', 'HellEye', 'Demon', 'ImpCrossbow'], 'cave'),
    ('Z', 'EL LABERINTO DEL MINOTAURO', 'F', 'JefeMinoAbismo', 'EL MINOTAURO DEL ABISMO', ['HellKnightShield', 'HellKnightSpear', 'DemonAxe', 'Hellhound', 'HellMinotaur'], 'maze'),
    ('U', 'LA BIBLIOTECA PROHIBIDA', 'H', 'JefeGuardiana', 'LA GUARDIANA DE LOS LIBROS', ['HellEye', 'HellWarlock', 'DemonWraith', 'ImpCrossbow', 'FlameSkull'], 'rooms'),
    ('V', 'LAS CATACUMBAS DEL SILENCIO', 'J', 'JefeCarcelero', 'EL CARCELERO DE ALMAS', ['DemonWraith', 'SkeletonWarrior', 'HellKnightSpear', 'WispWraith', 'HellBlood'], 'maze'),
    ('W', 'LA MINA DEL AZUFRE', 'I', 'JefeCapatazMagma', 'EL CAPATAZ DE MAGMA', ['LavaSlime', 'FireSlug', 'ImpBlade', 'LavaGolem', 'HellBat'], 'mine'),
    ('Q', 'LA CÁMARA DEL PRIMER PACTO', 'M', 'none', '-', [], 'arena'),
]


def make_dungeon(k, seed):
    """one cavern (DH x DW): returns terrain, entry, boss spot, chest spots, jets, props, enemies (local coords)."""
    r = np.random.default_rng(seed)
    style = k[6]; caverns = style in ('cave', 'mine')
    g = r.random((DH, DW)) < 0.47                                  # True = open
    for _ in range(5):
        n = sum(np.roll(np.roll(g, dy, 0), dx, 1) for dy in (-1, 0, 1) for dx in (-1, 0, 1)) - g
        g = (n >= 5) | (g & (n >= 4))
    if not caverns: g[:] = False
    if style == 'maze':                                            # corridors three wide between walls three thick
        nx_, ny_ = (DW - 4) // 6, (DH - 4) // 6; cell = lambda a, b: (4 + a * 6, 4 + b * 6)
        seen_, st = {(0, ny_ // 2)}, [(0, ny_ // 2)]
        for a in range(nx_):
            for b in range(ny_): cx_, cy_ = cell(a, b); g[cy_ - 1:cy_ + 2, cx_ - 1:cx_ + 2] = True
        def dig(p, q_): (x0_, y0_), (x1_, y1_) = cell(*p), cell(*q_); g[min(y0_, y1_) - 1:max(y0_, y1_) + 2, min(x0_, x1_) - 1:max(x0_, x1_) + 2] = True
        while st:
            a, b = st[-1]; nb = [(a + p, b + q_) for p, q_ in ((1, 0), (-1, 0), (0, 1), (0, -1)) if 0 <= a + p < nx_ and 0 <= b + q_ < ny_ and (a + p, b + q_) not in seen_]
            if not nb: st.pop(); continue
            c_ = nb[int(r.integers(0, len(nb)))]; dig((a, b), c_); seen_.add(c_); st.append(c_)
        for _ in range(7): a, b = int(r.integers(0, nx_ - 1)), int(r.integers(0, ny_)); dig((a, b), (a + 1, b))          # a few loops
    if style == 'rooms':                                           # halls joined by doorways
        xs_, ys_ = [3, 16, 29, 42, 53], [3, 14, 26, 37]
        for a in range(4):
            for b in range(3): g[ys_[b]:ys_[b + 1] - 3, xs_[a]:xs_[a + 1] - 3] = True
        for a in range(3):
            for b in range(3):
                if b == 1 or r.random() < .55: y_ = (ys_[b] + ys_[b + 1] - 3) // 2; g[y_ - 1:y_ + 2, xs_[a + 1] - 4:xs_[a + 1] + 1] = True
        for a in range(4):
            for b in range(2): x_ = (xs_[a] + xs_[a + 1] - 3) // 2; g[ys_[b + 1] - 4:ys_[b + 1] + 1, x_ - 1:x_ + 2] = True
    g[:2, :] = g[-2:, :] = False
    g[:, :2] = g[:, -2:] = False
    yy, xx = np.mgrid[0:DH, 0:DW]
    entry, boss = (5, DH // 2 + int(r.integers(-6, 7))), (DW - 9, DH // 2 + int(r.integers(-6, 7)))
    if style == 'arena': entry, boss = (DW // 2, DH - 6), (DW // 2, 14); g |= ((xx - DW / 2) / 21) ** 2 + ((yy - 18) / 13.) ** 2 < 1; g[16:DH - 4, DW // 2 - 2:DW // 2 + 3] = True
    g |= np.hypot(xx - entry[0], yy - entry[1]) < 4.5
    g |= np.hypot(xx - boss[0], yy - boss[1]) < 7
    # a guaranteed winding passage from the stairs to the boss
    x, y = entry
    while caverns and (x, y) != boss:
        if r.random() < 0.65:
            x += int(np.sign(boss[0] - x))
        else:
            y += int(np.sign(boss[1] - y) if r.random() < 0.7 else r.choice([-1, 1]))
        y = int(np.clip(y, 3, DH - 4))
        g[y - 1:y + 2, x - 1:x + 2] = True
    T = np.where(g, '.', 'c').astype('<U1')
    T[g & (r.random((DH, DW)) < 0.45)] = 'r'
    # hot: lava channels and pools over a good part of the floor
    v = noise(6, seed + 1)[:DH, :DW]
    lava = g & (v > (0.64 if caverns else 0.8 if style != 'arena' else 0.9)) & (np.hypot(xx - entry[0], yy - entry[1]) > 5) & (np.hypot(xx - boss[0], yy - boss[1]) > 4)
    T[lava] = 'L'
    for cx in (DW // 3, 2 * DW // 3) if caverns else ():                              # two lava channels across the cave
        for yy_ in range(2, DH - 2):
            for w in range(-1, 2):
                if g[yy_, cx + w] and T[yy_, cx + w] != 'c':
                    T[yy_, cx + w] = 'L'
    # the passage crosses the lava on stone
    x, y = entry
    seen = set()
    q = deque([entry]); prev = {entry: None}
    while q:
        c = q.popleft()
        if c == boss:
            break
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            n = (c[0] + dx, c[1] + dy)
            if 0 <= n[0] < DW and 0 <= n[1] < DH and n not in prev and T[n[1], n[0]] != 'c':
                prev[n] = c; q.append(n)
    c = boss
    while c is not None:
        if T[c[1], c[0]] == 'L':
            T[c[1], c[0]] = '='
        c = prev.get(c)
    # lava cut the cave into islands: every dry island of a fair size gets a stone bridge to the main one
    from scipy import ndimage
    for _ in range(12):
        dry_m = np.isin(T, ['.', 'r', '='])
        lab, n = ndimage.label(dry_m)
        main = lab[entry[1], entry[0]]
        others = [i for i in range(1, n + 1) if i != main and (lab == i).sum() >= 12]
        if not others:
            break
        comp = others[0]
        start = tuple(np.argwhere(lab == comp)[0][::-1])
        prev2 = {start: None}; q2 = deque([start]); hit = None
        while q2:
            c = q2.popleft()
            if lab[c[1], c[0]] == main:
                hit = c; break
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nb = (c[0] + dx, c[1] + dy)
                if 0 <= nb[0] < DW and 0 <= nb[1] < DH and nb not in prev2 and T[nb[1], nb[0]] != 'c':
                    prev2[nb] = c; q2.append(nb)
        if hit is None:
            T[lab == comp] = 'c'; continue
        c = hit
        while c is not None:
            if T[c[1], c[0]] == 'L':
                T[c[1], c[0]] = '='
            c = prev2[c]
    # what is still cut off (tiny islands) becomes rock
    walk = lambda ch: ch in '.r='
    reach = np.zeros((DH, DW), bool); q = deque([entry]); reach[entry[1], entry[0]] = True
    while q:
        x, y = q.popleft()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x + dx, y + dy
            if 0 <= nx < DW and 0 <= ny < DH and not reach[ny, nx] and walk(T[ny, nx]):
                reach[ny, nx] = True; q.append((nx, ny))
    T[np.isin(T, ['.', 'r']) & ~reach] = 'c'
    # lava sealed inside the rock (no floor next to it) is rock too; the cave never touches its frame
    near_floor = ndimage.binary_dilation(reach, iterations=2)
    T[(T == 'L') & ~near_floor] = 'c'
    T[:2, :] = 'c'; T[-2:, :] = 'c'; T[:, :2] = 'c'; T[:, -2:] = 'c'
    dry = [(x, y) for y in range(DH) for x in range(DW) if T[y, x] in '.r' and reach[y, x]]
    far = lambda p, q_, d: (p[0] - q_[0]) ** 2 + (p[1] - q_[1]) ** 2 > d * d
    # chests at dead ends (dry cells with three rock neighbours), far from the stairs
    chests = [(x, y) for (x, y) in dry if far((x, y), entry, 10) and far((x, y), boss, 5)
              and sum(T[y + dy, x + dx] == 'c' for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))) >= 3]
    r.shuffle(chests); chests = chests[:4]
    jets = [p for p in dry if far(p, entry, 6) and any(T[p[1] + dy, p[0] + dx] in 'L=' for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
    r.shuffle(jets); jets = jets[:12]
    used = set(chests) | set(jets)
    props, enemies = [], []
    for (x, y) in dry:
        if (x, y) in used or not far((x, y), entry, 3):
            continue
        u = r.random()
        wall = any(T[y + dy, x + dx] == 'c' for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
        if style == 'mine' and wall and u < 0.10: props.append((('ore_azufre', 'ore_azufre', 'ore_hierro_abismo', 'ore_cristal_demonio')[int(u * 40)], x, y)); used.add((x, y))
        elif style == 'rooms' and T[y - 1, x] == 'c' and x % 3 == 0: props.append(('estante', x, y)); used.add((x, y))
        elif style == 'maze' and k[0] == 'V' and wall and u < 0.14: props.append(('tumba', x, y)); used.add((x, y))
        elif u < 0.04 and any(T[y + dy, x + dx] == 'c' for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
            props.append(('spire', x, y)); used.add((x, y))
        elif u < 0.07:
            props.append(('crack', x, y)); used.add((x, y))
        elif u < 0.085:
            props.append(('bones', x, y)); used.add((x, y))
    if style == 'arena': return T, entry, boss, chests[:0], jets, props, []
    spots = [p for p in dry if p not in used and far(p, entry, 9) and far(p, boss, 6)]
    r.shuffle(spots)
    for (x, y) in spots:
        if len(enemies) >= 16:
            break
        if any(not far((x, y), (ex, ey), 5) for _, ex, ey, _ in enemies):
            continue
        enemies.append((k[5][int(r.integers(0, 5))], x, y, 'Elite' if r.random() < 0.25 else 'Normal'))
    return T, entry, boss, chests, jets, props, enemies


def main():
    T = np.full((H, W), '.', dtype='<U1')
    ys, xs = np.mgrid[0:H, 0:W]

    # ---------------------------------------------------------- regions (warped Voronoi)
    wx, wy = (fbm(11) - 0.5) * 38, (fbm(12) - 0.5) * 38
    d = np.stack([np.hypot(xs + wx - sx, ys + wy - sy) for _, _, (sx, sy), _ in REGIONS])
    reg_idx = d.argmin(0)
    R = np.array([r[0] for r in REGIONS])[reg_idx]
    for i, (rid, _, _, g) in enumerate(REGIONS):
        T[reg_idx == i] = g
    # ground variety: scorched patches and ash drifts everywhere
    v = fbm(21)
    T[(v > 0.78) & (T == '.')] = 'r'
    T[(v < 0.16) & (T == '.')] = ','

    # ---------------------------------------------------------- obsidian mountains
    e = fbm(31)
    edge = np.minimum.reduce([xs, W - 1 - xs, ys, H - 1 - ys]).astype(float)
    border = edge < 3 + fbm(32) * 5
    def clear_of(px, py, r):
        return np.hypot(xs - px, ys - py) > r
    mount = (e > 0.685) & clear_of(*ENTRY, 14) & clear_of(*THRONE, 16)
    for (_, _, (sx, sy), _) in REGIONS:
        mount &= clear_of(sx, sy, 11)
    for q in ARENAS: mount &= clear_of(*q[2], 9)
    T[mount | border] = 'c'

    # ---------------------------------------------------------- lava: two great rivers, tributaries, lakes
    def river(y0, amp, freq, width, seed, x_from=0, x_to=W):
        nv = fbm(seed, ((40, 1.0), (16, 0.4)))
        for x in range(x_from, x_to):
            yc = y0 + amp * np.sin(x * freq + seed) + (nv[min(H - 1, max(0, int(y0))), x] - 0.5) * 16
            wv = width + (nv[int(min(H - 1, max(0, yc))), x] - 0.5) * 2.5
            for y in range(int(yc - wv / 2), int(yc + wv / 2) + 1):
                if 0 < y < H - 1 and 0 < x < W - 1:
                    T[y, x] = 'L'
    river(172, 7, 0.045, 4.5, 3)           # Aqueronte: the end of the first circle
    river(124, 7, 0.05, 4.5, 5)            # Flegetonte: the second
    river(76, 6, 0.055, 5.0, 11)           # Estigia: the third
    river(38, 5, 0.06, 4.0, 7, 90, 210)    # guarding the throne plateau

    def tributary(x0, y0, x1, y1, width, seed):
        n = int(np.hypot(x1 - x0, y1 - y0) * 1.5)
        nv = rng.normal(0, 1, n).cumsum() * 0.6
        for i in range(n):
            t = i / max(1, n - 1)
            x = x0 + (x1 - x0) * t + nv[i] * (1 - abs(2 * t - 1))
            y = y0 + (y1 - y0) * t
            for dy in range(-int(width), int(width) + 1):
                for dx in range(-int(width), int(width) + 1):
                    X, Y = int(x + dx), int(y + dy)
                    if 0 < X < W - 1 and 0 < Y < H - 1 and dx * dx + dy * dy <= width * width:
                        T[Y, X] = 'L'
    tributary(66, 34, 84, 76, 2.2, 1)      # the tongue of the great volcano runs down to the third river
    tributary(232, 8, 200, 40, 1.6, 2)
    tributary(152, 80, 144, 124, 1.8, 3)   # through the centre: the Rivers of Fire
    tributary(30, 124, 36, 172, 1.6, 4)
    tributary(214, 128, 206, 172, 1.6, 5)
    T[((xs - 150) / 24.0) ** 2 + ((ys - 146) / 11.0) ** 2 < 1 + (fbm(43) - .5) * .7] = 'L'      # the great sulphur lake
    low = fbm(41)
    lakes = (low < 0.2) & (np.isin(R, ['E', 'D', 'B', 'I', 'K'])) & (T != 'c')
    T[lakes] = 'L'
    # ---------------------------------------------------------- the sea (2026-12-25): Hell is an archipelago of rock over lava
    sea = fbm(71, ((20, 1.0), (10, 0.6), (5, 0.25)))
    drown = (sea < np.quantile(sea, 0.42)) & (T != 'c') & (T != 'L') & clear_of(*ENTRY, 10) & clear_of(*THRONE, 14)
    for (_, _, (sx, sy), _) in REGIONS:
        drown &= clear_of(sx, sy, 8)
    for q in ARENAS: drown &= clear_of(*q[2], 9)
    T[drown] = 'l'                                 # shallow sea: the roads raise a neck of land across it, not a bridge
    # keep the gate, the region hearts and the throne dry
    T[~clear_of(VOLCANO[0], VOLCANO[1] - 5, 13) & (ys < VOLCANO[1] - 1)] = 'c'                    # the body of the volcano
    for (cx, cy, r) in [(*ENTRY, 9), (*THRONE, 12)] + [(sx, sy, 6) for (_, _, (sx, sy), _) in REGIONS] + [(*q[2], 8) for q in ARENAS]:
        m = ~clear_of(cx, cy, r) & (T == 'L')
        T[m] = '.'

    # ---------------------------------------------------------- roads (least cost, bridges over lava)
    cost = {'.': 1.0, ',': 1.2, ';': 1.2, 'r': 1.1, 'p': 0.6, 'L': 7.0, 'l': 2.4, 'c': None}
    wobble = fbm(51, ((14, 1.0), (6, 0.5))) * 2.2            # roads wind like the Earth's instead of running straight
    STEPS = [(1, 0, 1.0), (-1, 0, 1.0), (0, 1, 1.0), (0, -1, 1.0), (1, 1, 1.42), (1, -1, 1.42), (-1, 1, 1.42), (-1, -1, 1.42)]

    def path(a, b):
        dist = {a: 0.0}
        prev = {}
        pq = [(0.0, a)]
        while pq:
            dcur, (x, y) = heapq.heappop(pq)
            if (x, y) == b:
                break
            if dcur > dist[(x, y)]:
                continue
            for dx, dy, step in STEPS:
                nx, ny = x + dx, y + dy
                if not (0 <= nx < W and 0 <= ny < H):
                    continue
                c = cost.get(T[ny, nx])
                if c is None or (dx and dy and (cost.get(T[y, nx]) is None or cost.get(T[ny, x]) is None)):
                    continue
                nd = dcur + (c + wobble[ny, nx]) * step
                if nd < dist.get((nx, ny), 1e9):
                    dist[(nx, ny)] = nd; prev[(nx, ny)] = (x, y)
                    heapq.heappush(pq, (nd, (nx, ny)))
        out = [b]
        while out[-1] != a:
            out.append(prev[out[-1]])
        return out[::-1]

    centers = {rid: s for rid, _, s, _ in REGIONS}
    C_ = centers
    routes = [(ENTRY, C_['A'], 1, False), (C_['A'], C_['B'], 1, False), (C_['A'], C_['C'], 1, False), (C_['A'], C_['I'], 2, False),
              (C_['B'], C_['D'], 1, True), (C_['C'], C_['J'], 1, True), (C_['I'], C_['D'], 1, True), (C_['I'], C_['J'], 1, True), (C_['I'], C_['E'], 2, False),
              (C_['D'], C_['H'], 1, True), (C_['J'], C_['F'], 1, True), (C_['E'], C_['H'], 1, True), (C_['E'], C_['F'], 1, True), (C_['E'], C_['N'], 2, False),
              (C_['H'], C_['K'], 1, True), (C_['F'], C_['M'], 1, True), (C_['N'], C_['K'], 1, True), (C_['N'], C_['M'], 1, True), (C_['N'], C_['G'], 2, False),
              (C_['G'], THRONE, 2, False)]
    routes += [(C_[q[0]], q[2], 1, False) for q in ARENAS]
    bridges = []
    ground = {rid: g for rid, _, _, g in REGIONS}
    for a, b, width, sinks in routes:
        p = path(a, b)
        for (x, y) in p:                                     # the neck of land: three to six cells wide
            rad = 2.0 + 1.6 * sea[y, x] + 0.6 * np.sin(x * 0.7 + y * 0.5)
            for yy in range(max(1, y - 4), min(H - 1, y + 5)):
                for xx in range(max(1, x - 4), min(W - 1, x + 5)):
                    if T[yy, xx] == 'l' and (xx - x) ** 2 + (yy - y) ** 2 <= rad * rad:
                        T[yy, xx] = ground[R[yy, xx]]
        full = []
        for i, (x, y) in enumerate(p):                       # a diagonal step also takes one side cell: no lava corners
            if i and p[i - 1][0] != x and p[i - 1][1] != y:
                full.append((x, p[i - 1][1]))
            full.append((x, y))
        for i, (x, y) in enumerate(full):
            for k in range(-width + 1 if width > 1 else 0, width):
                for (X, Y) in ((x + k, y), (x, y + k)):
                    if not (0 < X < W - 1 and 0 < Y < H - 1):
                        continue
                    if T[Y, X] == 'L':
                        T[Y, X] = 'S' if sinks else '='
                        bridges.append((X, Y))
                    elif T[Y, X] in '.,;r':
                        T[Y, X] = 'p'
    # a stable crossing must never be cut: a sinking bridge cell next to a stable one becomes stable
    for _ in range(3):
        for y in range(1, H - 1):
            for x in range(1, W - 1):
                if T[y, x] == 'S' and any(T[y + dy, x + dx] == '=' for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    T[y, x] = '='

    T[T == 'l'] = 'L'
    solid = ndimage.binary_opening(T == 'c', np.ones((3, 3)))         # no walls thinner than three cells
    T[(T == 'c') & ~solid] = 'L'
    T[:, :3] = 'c'; T[:, W - 3:] = 'c'; T[:2] = 'c'; T[H - 3:] = 'c'                             # the edge of the world is a wall
    T[H - 4:, ENTRY[0] - 3:ENTRY[0] + 4] = np.where(T[H - 4:, ENTRY[0] - 3:ENTRY[0] + 4] == 'L', 'c', T[H - 4:, ENTRY[0] - 3:ENTRY[0] + 4])
    # ---------------------------------------------------------- reachability: everything walkable joins the gate
    walk = lambda c: c in '.,;rp=S'
    seen = np.zeros((H, W), bool)
    q = deque([ENTRY]); seen[ENTRY[1], ENTRY[0]] = True
    while q:
        x, y = q.popleft()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x + dx, y + dy
            if 0 <= nx < W and 0 <= ny < H and not seen[ny, nx] and walk(T[ny, nx]):
                seen[ny, nx] = True; q.append((nx, ny))
    lost = np.vectorize(walk)(T) & ~seen
    lab, n = ndimage.label(lost)                   # islands in the lava: 'i' (nothing is placed there); crumbs sink
    for i in range(1, n + 1):
        T[lab == i] = 'i' if (lab == i).sum() >= 7 else 'L'

    # ---------------------------------------------------------- the way to the islands: a lever's bridge or a moving slab
    extra, isles = [], []
    lab, n = ndimage.label(T == 'i'); size = ndimage.sum(T == 'i', lab, range(1, n + 1)) if n else []
    for i in sorted(range(1, n + 1), key=lambda q: -size[q - 1]):
        if size[i - 1] < 12 or len(isles) >= 14: break
        best = None
        for y, x in np.argwhere(lab == i):
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                k = 1
                while k < 13 and 1 < x + dx * k < W - 2 and 1 < y + dy * k < H - 2 and T[y + dy * k, x + dx * k] == 'L': k += 1
                X, Y = x + dx * k, y + dy * k
                if 3 <= k - 1 <= 11 and seen[Y, X] and T[Y, X] in '.,;rp' and (best is None or k < best[0]): best = (k, int(x), int(y), dx, dy, X, Y)
        if best is None: continue
        k, x, y, dx, dy, X, Y = best; j = len(isles); isles.append((x, y, i))
        if j % 2 == 0:
            for q in range(1, k):
                for w in (0, 1):
                    a, b = x + dx * q + abs(dy) * w, y + dy * q + abs(dx) * w
                    if T[b, a] == 'L': T[b, a] = 'B'
            extra.append(f'LEVER {j} {X} {Y}')
        else: extra.append(f'PLATFORM {x + dx} {y + dy} {x + dx * (k - 1)} {y + dy * (k - 1)}')
        T[Y, X] = 'p'
    # ---------------------------------------------------------- what stands on the ground
    E_ = np.full((H, W), ' ', dtype='<U1')
    props, altars, jets, enemies = [], [], [], []
    open_ = lambda x, y: T[y, x] in '.,;r' and E_[y, x] == ' '

    def near_road(x, y, r=1):
        return any(T[y + dy, x + dx] in 'p=S' for dy in range(-r, r + 1) for dx in range(-r, r + 1)
                   if 0 <= x + dx < W and 0 <= y + dy < H)

    def put(kind, x, y):
        props.append((kind, x, y)); E_[y, x] = 'x'

    # ---- structures: every region has its own
    def room(cx, cy, hw, h, rmax, rmin=5, wide=None):
        """a free footprint of 2hw+1 x h cells near a point (its foot in the middle of the lowest row)"""
        for rad in (range(rmin, rmax) if wide is None else rng.permutation(range(rmin, rmax))):
            for ang in rng.permutation(np.linspace(0, 2 * np.pi, max(8, rad * 3), endpoint=False)):
                X, Y = int(cx + np.cos(ang) * rad), int(cy + np.sin(ang) * rad)
                if hw + 1 < X < W - hw - 2 and (wide is None or 0 < Y < H and R[Y, X] == wide) and h + 1 < Y < H - 4 and all(open_(X + a, Y - b) and T[Y - b, X + a] != 'p' for a in range(-hw, hw + 1) for b in range(-1, h)): return X, Y
    pois = []
    def build(rid, kind, count, hw, h, rmax, name=None, rmin=5, at=None):
        done = []
        for _ in range(count):
            q = room(*(at or centers[rid]), hw, h, rmax, rmin, rid if count > 3 else None)
            if q is None: break
            props.append((kind, *q)); done.append(q)
            for a in range(-hw, hw + 1):
                for b in range(h): E_[q[1] - b, q[0] + a] = 'x'
            if name: pois.append((q[0], q[1], kind, name))
        if not done: print('!! no room for', kind, 'in', rid)
        return done
    for (_, _, q, _) in ARENAS:
        E_[q[1] - 6:q[1] + 7, q[0] - 7:q[0] + 8] = 'q'
    for q in centers.values(): E_[q[1] - 3:q[1] + 4, q[0] - 3:q[0] + 4] = 'q'
    build('F', 'castillo', 1, 5, 4, 30, 'EL ALCÁZAR SIN SOL'); build('F', 'torre', 5, 1, 2, 26)
    build('N', 'templo', 1, 5, 4, 30, 'EL TEMPLO DE LAS BRASAS'); build('N', 'columna', 18, 0, 1, 24); build('N', 'estatua', 3, 1, 1, 26)
    build('H', 'arco', 1, 3, 2, 26, 'LA PUERTA DE DITE'); build('H', 'casa', 16, 2, 3, 34); build('H', 'torre', 2, 1, 2, 30); build('H', 'estatua', 3, 1, 1, 26)
    build('J', 'mausoleo', 3, 2, 3, 30, 'MAUSOLEO SIN NOMBRE'); build('J', 'tumba', 44, 0, 1, 34)
    build('M', 'costillas', 4, 3, 2, 32); build('M', 'catapulta', 4, 1, 2, 30); build('M', 'estandarte', 14, 0, 1, 32); build('M', 'arma', 26, 0, 1, 34)
    build('C', 'craneo', 2, 3, 3, 34, 'EL CRÁNEO DEL COLOSO'); build('C', 'costillas', 3, 3, 2, 34)
    build('B', 'torre', 2, 1, 2, 34); build('A', 'arco', 1, 3, 2, 26, 'EL ARCO DE LOS QUE ENTRAN'); build('G', 'columna', 10, 0, 1, 22); build('G', 'estatua', 2, 1, 1, 22)
    build('I', 'charca', 12, 1, 1, 34); build('K', 'charca', 5, 1, 1, 34)
    pois.append((VOLCANO[0], VOLCANO[1] + 3, 'volcan', 'MONTE IGNARATH'))
    # ---- the people, the forges, the altars, the ways back to the Earth
    def one(rid, line, hw=1, h=2, rmax=26, rmin=5):
        wide = line.split()[0] in ('ORE', 'CHEST', 'CAGE', 'KEY', 'RIFT', 'SACRIFICE') or None
        q = room(*centers[rid], hw, h, rmax, rmin, wide and rid) or room(*centers[rid], hw, h, rmax, rmin)
        if q is None: print('!! no room for', line, 'in', rid); return
        for a in range(-hw, hw + 1):
            for b in range(h): E_[q[1] - b, q[0] + a] = 'x'
        extra.append(line.replace('@', f'{q[0]} {q[1]}')); return q
    one('A', 'NPC mercader @'); one('H', 'NPC mercader @'); one('E', 'NPC herrero @'); one('N', 'NPC herrero @')
    for rid, who in (('A', 'virgilia'), ('C', 'soldado'), ('D', 'jardinera'), ('J', 'sepulturero'), ('H', 'nino'), ('M', 'capitan')): one(rid, f'NPC {who} @')
    for rid in 'BNJ': one(rid, 'SACRIFICE @')
    for rid in 'DFKM': one(rid, f'RIFT {rid} @', 1, 2, 30)
    for i in range(6): one('J', f'CAGE {i} @', 0, 1, 34)
    for i, rid in enumerate('BCDHFM'): one(rid, f'CAGE {6 + i} @', 0, 1, 34, 9)
    for i, rid in enumerate('AIEN'): one(rid, f'SIGN {rid} @', 0, 1, 16, 4)
    for rid in 'BCDHEFKMNI': one(rid, 'CHEST @', 0, 1, 40, 14)
    ORES = {'A': 'azufre', 'B': 'azufre obsidiana', 'C': 'cristal_demonio hierro_abismo', 'D': 'flor_ceniza flor_ceniza', 'I': 'azufre azufre', 'J': 'cristal_demonio flor_ceniza',
            'H': 'hierro_abismo flor_ceniza', 'E': 'obsidiana azufre', 'F': 'hierro_abismo hierro_abismo', 'K': 'obsidiana cristal_demonio', 'N': 'cristal_demonio flor_ceniza', 'M': 'hierro_abismo hierro_abismo', 'G': 'cristal_demonio'}
    for rid, ks in ORES.items():
        for i in range(8): one(rid, f"ORE {ks.split()[i % len(ks.split())]} @", 0, 1, 42, 7)
    # ---- what the islands keep
    for j, (x, y, i) in enumerate(isles):
        cells = [(int(b), int(a)) for a, b in np.argwhere(lab == i) if abs(b - x) + abs(a - y) > 2]; rng.shuffle(cells)
        for q, what in zip(cells, ('CHEST', 'ORE cristal_demonio', 'ORE obsidiana')): extra.append(f'{what} {q[0]} {q[1]}'); E_[q[1], q[0]] = 'x'
    # ---- rooms hidden in the rock: some behind a cracked wall, two behind a door that wants a key
    hidden = []
    spots = [(int(x), int(y)) for y, x in np.argwhere((T == 'c')) if 6 < x < W - 7 and 10 < y < H - 6 and T[y + 1, x] in '.,;r' and E_[y + 1, x] == ' ' and seen[y + 1, x]]
    rng.shuffle(spots)
    for (x, y) in spots:
        if len(hidden) >= 9: break
        if any(abs(x - a) + abs(y - b) < 20 for a, b in hidden) or not (T[y - 6:y + 1, x - 3:x + 4] == 'c').all(): continue
        T[y - 5:y - 1, x - 2:x + 3] = '.'; T[y - 1:y + 1, x] = '.'; E_[y - 5:y + 2, x - 2:x + 3] = 'x'; j = len(hidden); hidden.append((x, y))
        extra.append(f'VAULT {j} {x} {y}' if j < 2 else f'SECRET {j} {x} {y}'); extra += [f'CHEST {x} {y - 4}', f'ORE cristal_demonio {x - 2} {y - 3}', f'ORE hierro_abismo {x + 2} {y - 3}']
        if j < 2: extra.append(f'CHEST {x - 1} {y - 4}'); extra.append(f'CHEST {x + 1} {y - 4}')
    one('M', 'KEY 0 @', 0, 1, 40, 12); one('H', 'KEY 1 @', 0, 1, 40, 12)
    for (x, y) in hidden: E_[y + 1, x] = 'x'

    for y in range(2, H - 2):
        for x in range(2, W - 2):
            if not open_(x, y) or near_road(x, y):
                continue
            r = R[y, x]; u = rng.random()
            next_to_rock = any(T[y + dy, x + dx] == 'c' for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if next_to_rock and u < 0.10:
                put('spire', x, y)
            elif r == 'D' and 0.05 < u < 0.11:
                put('deadtree', x, y)
            elif r == 'C' and u < 0.05:
                put('bones', x, y)
            elif r == 'C' and u < 0.065:
                put('skullpost', x, y)
            elif r == 'B' and u < 0.012:
                put('rock', x, y)
            elif u < 0.012:
                put('bones', x, y)
            elif u < 0.02 and T[y, x] == '.':
                put('crack', x, y)
            elif u < 0.026:
                put('spire', x, y)
            elif (u < 0.05 if r == 'D' else r in 'IJN' and u < 0.036):
                put('planta', x, y)
            elif r in 'KNJC' and u < 0.042:
                put('cristal', x, y)
            elif r != 'D' and u < 0.03:
                put('deadtree', x, y)
    # life of the lava: steam, embers that float, falls down the walls, small vents and craters
    for y in range(2, H - 2):
        for x in range(2, W - 2):
            u = rng.random()
            if T[y, x] == 'L' and all(T[y + b, x + a] == 'L' for a in (-1, 0, 1) for b in (-1, 0, 1)):
                if u < 0.035: props.append(('steam', x, y))
                elif u < 0.07: props.append(('ember', x, y))
                elif u < 0.078: props.append(('flotante', x, y))
            elif T[y, x] == 'c' and y > 6 and T[y + 1, x] != 'c' and all(T[y - b, x + a] == 'c' for a in (-1, 0, 1) for b in range(4)) and u < 0.10:
                props.append(('lavafall', x, y))
            elif T[y, x] in '.r,;' and E_[y, x] == ' ' and not near_road(x, y, 2) and all(open_(x + a, y + b) for a in (-1, 0, 1) for b in (-1, 0, 1)) and u < 0.012:
                put('vent' if u < 0.006 else 'crater', x, y)
                for a in (-1, 0, 1):
                    for b in (-1, 0, 1): E_[y + b, x + a] = 'x'
    # the black citadel: ruined walls along a grid of streets, and pillars
    fx, fy = centers['F']
    for gy in range(fy - 14, fy + 15, 7):
        for gx in range(fx - 16, fx + 17, 8):
            for k in range(-2, 3):
                x, y = gx + k, gy
                if 0 < x < W and 0 < y < H and open_(x, y) and rng.random() < 0.8 and abs(x - fx) + abs(y - fy) > 5:
                    put('ruin' if k == 0 else 'pillar' if k in (-2, 2) else 'ruin', x, y)
    props.append(('volcan', VOLCANO[0], VOLCANO[1]))              # the great volcano, and small ones on the northern walls
    for vx in (120, 186, 214, 280, 20):
        for vy in range(4, 60):
            if T[vy, vx] == 'c' and T[min(H - 1, vy + 2), vx] != 'c':
                props.append(('volcano', vx, vy)); break
    # skull posts along the roads, fire altars at the hearts of the regions and every 26 road cells
    road = [(x, y) for y in range(H) for x in range(W) if T[y, x] == 'p']
    rng.shuffle(road)
    for (x, y) in road[: len(road) // 14]:
        for dx, dy in ((2, 0), (-2, 0), (0, 2), (0, -2)):
            X, Y = x + dx, y + dy
            if 0 < X < W - 1 and 0 < Y < H - 1 and open_(X, Y) and not near_road(X, Y, 0):
                put('skullpost', X, Y); break
    for rid, _, (sx, sy), _ in REGIONS:
        for dx, dy in ((4, 3), (-4, 3)):
            X, Y = sx + dx, sy + dy
            if open_(X, Y):
                altars.append((X, Y)); E_[Y, X] = 'a'
    # fire jets at both ends of every crossing
    for (x, y) in bridges:
        for dx, dy in ((2, 0), (-2, 0), (0, 2), (0, -2)):
            X, Y = x + dx, y + dy
            if 0 < X < W - 1 and 0 < Y < H - 1 and T[Y, X] in '.,;r' and E_[Y, X] == ' ' and rng.random() < 0.06:
                jets.append((X, Y)); E_[Y, X] = 'j'
    # the throne road: two rows of jets
    for k in range(1, 6):
        for side in (-3, 3):
            X, Y = THRONE[0] + side, THRONE[1] + 3 + k * 2
            if T[Y, X] in '.,;rp':
                jets.append((X, Y))

    # ---------------------------------------------------------- stones of return: one at the heart of every region
    waystones = []
    for rid, _, (sx, sy), _ in REGIONS:
        for dx, dy in sorted(((dx, dy) for dx in range(-9, 10) for dy in range(-9, 10) if abs(dx) + abs(dy) > 2), key=lambda q: abs(abs(q[0]) + abs(q[1]) - 3)):
            X, Y = sx + dx, sy + dy
            if T[Y, X] in '.,;r' and T[Y + 1, X] in '.,;rp' and E_[Y, X] in ' q' and seen[Y, X]:
                waystones.append((rid, X, Y)); E_[Y, X] = 'w'; break
        else: print('!! no stone of return in', rid)
    # stairs down to the three dungeons, near the heart of their region
    entrances = {}
    for k in DUNGEONS:
        sx, sy = centers[k[2]]
        best = None
        for rad in range(7, 20):
            for ang in np.linspace(0, 2 * np.pi, 24, endpoint=False):
                X, Y = int(sx + np.cos(ang) * rad), int(sy + np.sin(ang) * rad)
                if 2 < X < W - 3 and 2 < Y < H - 3 and all(open_(X + a, Y + b) for a in (-1, 0, 1) for b in (-1, 0, 1)):
                    best = (X, Y); break
            if best:
                break
        entrances[k[0]] = best
        for a in (-1, 0, 1):
            for b in (-1, 0, 1):
                E_[best[1] + b, best[0] + a] = 'd'

    # ---------------------------------------------------------- the creatures (region by region)
    LEGION = {
        'A': ['ImpBlade', 'ImpBlade', 'Hellhound', 'HellBat', 'ImpCrossbow'],
        'B': ['HellBlood', 'HellBloodFlyer', 'ImpTrident', 'LavaSlime', 'Hellhound'],
        'C': ['DemonWraith', 'HellKnightSpear', 'HellEye', 'Demon', 'HellBat'],
        'D': ['Hellhound', 'DemonAxe', 'HellWarlock', 'ImpBlade', 'HellMinotaur'],
        'E': ['LavaSlime', 'DemonAsh', 'DemonWraith', 'HellEye', 'ImpCrossbow'],
        'F': ['HellKnightShield', 'HellKnightSpear', 'DemonQueen', 'HellWarlock', 'DemonAxe'],
        'I': ['FireSlug', 'LavaSlime', 'HellBloodFlyer', 'ImpTrident', 'HellEye'],
        'J': ['DemonWraith', 'WispWraith', 'SkeletonWarrior', 'HellKnightSpear', 'HellBlood'],
        'H': ['ImpBlade', 'ImpCrossbow', 'DemonAxe', 'HellWarlock', 'HellKnightShield'],
        'K': ['LavaGolem', 'DemonAsh', 'FlameSkull', 'HellBat', 'LavaSlime'],
        'N': ['HellKnightShield', 'HellWarlock', 'DemonQueen', 'FlameSkull', 'DemonAsh'],
        'M': ['HellKnightSpear', 'HellKnightShield', 'KnightFallen', 'DemonGreat', 'Hellhound'],
        'G': ['DemonGreat', 'HellKnightShield', 'DemonQueen', 'HellMinotaur', 'HellKnightSpear'],
    }
    GROUPS = {'A': 5, 'B': 7, 'C': 7, 'D': 7, 'E': 7, 'F': 8, 'G': 5, 'I': 7, 'J': 8, 'H': 8, 'K': 7, 'N': 7, 'M': 9}
    for rid, n in GROUPS.items():
        cells = [(x, y) for y in range(H) for x in range(W) if R[y, x] == rid and open_(x, y) and not near_road(x, y, 0)
                 and np.hypot(x - ENTRY[0], y - ENTRY[1]) > 14 and np.hypot(x - THRONE[0], y - THRONE[1]) > 6]
        rng.shuffle(cells)
        placed = 0
        for (x, y) in cells:
            if placed >= n:
                break
            if any(np.hypot(x - ex, y - ey) < 9 for _, ex, ey, _ in enemies):
                continue
            size = 2 + int(rng.integers(0, 3))
            for k in range(size):
                X, Y = x + int(rng.integers(-2, 3)), y + int(rng.integers(-2, 3))
                if 0 < X < W - 1 and 0 < Y < H - 1 and open_(X, Y):
                    rank = 'Elite' if (k == 0 and rid in 'DEFGHKNMJ' and rng.random() < 0.5) else 'Normal'
                    enemies.append((LEGION[rid][int(rng.integers(0, 5))], X, Y, rank)); E_[Y, X] = 'e'
            placed += 1
    # the warbands (2026-12-25): demons in their warrior form lead the deep regions, two or three together
    WARBAND = {'B': ['ImpTridentWar'], 'C': ['DemonWar', 'ImpBladeWar'], 'D': ['DemonAxeWar', 'ImpBladeWar'], 'E': ['ImpCrossbowWar', 'ImpTridentWar'], 'F': ['DemonQueenWar', 'DemonAxeWar', 'HellWarlockWar'],
               'H': ['ImpCrossbowWar', 'ImpBladeWar', 'HellWarlockWar'], 'I': ['ImpTridentWar', 'ImpCrossbowWar'], 'J': ['DemonWar', 'HellWarlockWar'], 'K': ['DemonAxeWar', 'ImpTridentWar'],
               'M': ['DemonGreatWar', 'DemonAxeWar', 'ImpCrossbowWar'], 'N': ['DemonQueenWar', 'HellWarlockWar', 'DemonWar'], 'G': ['DemonGreatWar', 'DemonQueenWar', 'DemonWar']}
    wr = np.random.default_rng(1225)
    for rid, band in WARBAND.items():
        cells = [(x, y) for y in range(3, H - 3) for x in range(3, W - 3) if R[y, x] == rid and open_(x, y) and not near_road(x, y, 0) and np.hypot(x - ENTRY[0], y - ENTRY[1]) > 20 and np.hypot(x - THRONE[0], y - THRONE[1]) > 9]
        wr.shuffle(cells); placed = 0
        for (x, y) in cells:
            if placed >= (1 if rid == 'B' else 2): break
            if any(np.hypot(x - ex, y - ey) < 8 for _, ex, ey, _ in enemies): continue
            spots = [(x + a, y + b) for a, b in ((0, 0), (2, 1), (-2, 1)) if open_(x + a, y + b)]
            for i, (X, Y) in enumerate(spots): enemies.append((band[(i + placed) % len(band)], X, Y, 'Elite' if i == 0 and rid in 'FGMN' else 'Normal')); E_[Y, X] = 'e'
            placed += 1
    enemies.append(('HellMinotaur', THRONE[0], THRONE[1] + 12, 'Champion'))
    # the infernal liches: relentless fire casters at the Rivers of Fire, the Black Citadel and the road to the throne
    for rid, (dx, dy) in (('E', (10, -6)), ('F', (-8, 8)), ('G', (12, 10))):
        sx, sy = centers[rid]
        for rad in range(0, 12):
            X, Y = sx + dx + rad % 4, sy + dy + rad // 4
            if 0 < X < W - 1 and 0 < Y < H - 1 and open_(X, Y):
                enemies.append(('LichInferno', X, Y, 'Normal')); E_[Y, X] = 'e'; break

    # ---------------------------------------------------------- write
    names = {rid: n for rid, n, _, _ in REGIONS}
    # the dungeon strip east of the map
    WT = DX0 + 2 * DW + 8
    T2 = np.full((H, WT), 'c', dtype='<U1'); T2[:, :W] = T
    R2 = np.full((H, WT), '#', dtype='<U1'); R2[:, :W] = R
    dlines = []
    for i, k in enumerate(DUNGEONS):
        row0 = 3 + (i % 5) * (DH + 2); DX = DX0 + (i // 5) * (DW + 4)
        dT, dentry, dboss, dchests, djets, dprops, denem = make_dungeon(k, 900 + i)
        T2[row0:row0 + DH, DX:DX + DW] = dT
        R2[row0:row0 + DH, DX:DX + DW] = k[0]
        names[k[0]] = k[1]
        ox = lambda x: x + DX
        oy = lambda y: y + row0
        ex, ey = entrances[k[0]]
        if entrances[k[0]] is None: print('!! no stairs', k[0])
        dlines += [f'DUNGEON {k[0]} {DX} {row0} {DW} {DH}', f'DENTRANCE {k[0]} {ex} {ey}',
                   f'DEXIT {k[0]} {ox(dentry[0])} {oy(dentry[1])}', f'DBOSS {k[0]} {k[3]} {ox(dboss[0])} {oy(dboss[1])} {k[4]}']
        dlines += [f'CHEST {ox(x)} {oy(y)}' for x, y in dchests]
        dlines += [f'ORE {kk[4:]} {ox(x)} {oy(y)}' for kk, x, y in dprops if kk.startswith('ore_')]; dprops = [q for q in dprops if not q[0].startswith('ore_')]
        jets += [(ox(x), oy(y)) for x, y in djets]
        props += [(kk, ox(x), oy(y)) for kk, x, y in dprops]
        enemies += [(ty, ox(x), oy(y), rk) for ty, x, y, rk in denem]
    T, R = T2, R2
    lines = [f'HELL {WT} {H}', f'OVERWORLD {W} {H}', f'ENTRY {ENTRY[0]} {ENTRY[1]}', f'EXIT {ENTRY[0]} {ENTRY[1] + 2}', f'THRONE {THRONE[0]} {THRONE[1]}',
             f'DEVIL {THRONE[0]} {THRONE[1] + 5}']
    lines += [f'REGIONNAME {rid} {names[rid]}' for rid in names]
    lines += ['TERRAIN'] + [''.join(r) for r in T]
    lines += ['REGIONS'] + [''.join(r) for r in R]
    # ---------------------------------------------------------- roofs against the weather: nobody is more than ~22 steps from one
    SMALL = {'bones', 'rock', 'crack', 'deadtree', 'tumba', 'planta', 'cristal', 'pillar', 'skullpost', 'columna', 'arma', 'estandarte', 'flotante', 'vent', 'spire', 'charca'}
    TT = T[:, :W]
    busy = np.zeros((H, W), bool)
    def hold(x, y, r=1):
        if 0 <= x < W and 0 <= y < H: busy[max(0, y - r):y + r + 1, max(0, x - r):x + r + 1] = True
    BIG = {'castillo': 8, 'templo': 7, 'volcan': 9, 'volcano': 6, 'arco': 4}
    for k, x, y in props:
        if k not in SMALL and x < W: hold(x, y, BIG.get(k, 3))
    for x, y in altars + jets: hold(x, y)
    for _, x, y, _ in enemies:
        if x < W: hold(x, y, 0)
    for _, x, y in waystones: hold(x, y, 3)
    for x, y in entrances.values(): hold(x, y, 3)
    for q in ARENAS: hold(q[2][0], q[2][1], 9)
    hold(*ENTRY, 5); hold(*THRONE, 8)
    for l in extra + dlines:
        q = [int(v) for v in l.split()[1:] if v.lstrip('-').isdigit()]
        if len(q) >= 2 and q[-2] < W: hold(q[-2], q[-1], 2)
    ground = np.isin(TT, list('.,;r')) & ~busy
    fit = np.zeros((H, W), bool)
    for y in range(5, H - 4):
        for x in range(5, W - 5): fit[y, x] = ground[y - 4:y + 3, x - 4:x + 5].all() and seen[y, x]
    yy, xx = np.mgrid[0:H, 0:W]; walkable_ = np.isin(TT, list('.,;rp=')) & seen; dist = np.full((H, W), 1e9)
    def covers(x, y): np.minimum(dist, np.hypot(xx - x, yy - y), out=dist)
    for _, x, y in waystones: covers(x, y)
    for k, x, y in props:
        if k == 'casa' and x < W: covers(x, y)
    shelters = []; cand = np.argwhere(fit); KIND = {'K': 'cueva', 'E': 'cueva', 'N': 'cueva', 'D': 'cueva', 'I': 'cupula', 'H': 'cupula', 'F': 'cupula', 'M': 'cupula'}
    while len(shelters) < 70:
        far = np.where(walkable_, dist, 0); fy, fx = np.unravel_index(far.argmax(), far.shape)
        if far[fy, fx] < 20 or not len(cand): break
        d2 = np.hypot(cand[:, 1] - fx, cand[:, 0] - fy); i = d2.argmin(); y, x = map(int, cand[i])
        if d2[i] > 18: walkable_[max(0, fy - 5):fy + 6, max(0, fx - 5):fx + 6] = False; continue
        kind = KIND.get(R[y, x], 'refugio') if len(shelters) % 3 else ('refugio' if len(shelters) % 2 else 'cueva')
        shelters.append((kind, x, y)); covers(x, y); cand = cand[np.maximum(abs(cand[:, 1] - x), abs(cand[:, 0] - y)) > 9]
        props = [q for q in props if not (abs(q[1] - x) <= 3 and -4 <= q[2] - y <= 2)]
    print('shelters', len(shelters), {k: sum(q[0] == k for q in shelters) for k in ('refugio', 'cueva', 'cupula')}, 'farthest', round(float(np.where(np.isin(TT, list('.,;rp=')) & seen, dist, 0).max()), 1))
    extra += [f'SHELTER {k} {x} {y}' for k, x, y in shelters]
    # the bells that toll when a storm comes: one by each stone; chains on the walls of the dungeons
    for rid, x, y in waystones:
        for dx, dy in ((4, 0), (-4, 0), (4, -2), (-4, -2), (5, 2), (-5, 2), (0, -4), (6, 0), (-6, 0)):
            X, Y = x + dx, y + dy
            if ground[Y, X] if not (abs(dx) <= 3 and abs(dy) <= 3) else False:
                props = [q for q in props if not (abs(q[1] - X) <= 1 and abs(q[2] - Y) <= 1)]; props.append(('campana', X, Y)); break
        else:
            for dx, dy in ((4, 0), (-4, 0), (4, 1), (-4, 1), (3, -3), (-3, -3)):
                if T[y + dy, x + dx] in '.,;r': props.append(('campana', x + dx, y + dy)); break
            else: print('!! no bell in', rid)
    taken = {(q[1], q[2]) for q in props}
    for y in range(3, H - 1):
        for x in range(W + 1, T2.shape[1] - 1):
            if T2[y, x] in '.,;rp' and T2[y - 1, x] == 'c' and T2[y - 2, x] == 'c' and (x * 7 + y * 13) % 17 == 0 and (x, y) not in taken: props.append(('cadena', x, y))
    lines += [f'PROP {k} {x} {y}' for k, x, y in props]
    lines += [f'ALTAR {x} {y}' for x, y in altars]
    lines += [f'JET {x} {y}' for x, y in jets]
    lines += [f'ENEMY {t} {x} {y} {r}' for t, x, y, r in enemies]
    lines += [f'WAYSTONE {rid} {x} {y}' for rid, x, y in waystones]
    lines += dlines + extra + [f'BOSS {q[0]} {q[1]} {q[2][0]} {q[2][1]} {q[3]}' for q in ARENAS] + [f'POI {k} {x} {y} {n}' for x, y, k, n in pois]
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    dest = sys.argv[1] if len(sys.argv) > 1 else OUT
    with open(dest, 'w', encoding='utf-8', newline='\n') as fh:
        fh.write('\n'.join(lines) + '\n')

    # ---------------------------------------------------------- preview map
    pal = {'.': (52, 32, 34), ',': (92, 84, 86), ';': (150, 138, 116), 'r': (96, 40, 30), 'i': (70, 40, 44), 'p': (24, 20, 26), 'c': (16, 10, 20),
           'L': (240, 96, 24), '=': (120, 108, 104), 'S': (180, 120, 70), 'B': (255, 235, 60)}
    W2 = T.shape[1]
    img = np.zeros((H, W2, 3), np.uint8)
    for k, c in pal.items():
        img[T == k] = c
    for k, x, y in props:
        img[y, x] = {'spire': (60, 40, 80), 'deadtree': (30, 16, 12), 'bones': (220, 210, 190), 'skullpost': (200, 190, 170),
                     'ruin': (70, 60, 70), 'pillar': (90, 80, 90), 'rock': (40, 36, 40), 'crack': (255, 120, 40), 'volcano': (255, 60, 20)}.get(k, (255, 0, 255))
    for x, y in altars:
        img[y, x] = (255, 200, 60)
    for x, y in jets:
        img[y, x] = (255, 230, 120)
    for _, x, y, r in enemies:
        img[y, x] = (255, 40, 60) if r == 'Normal' else (255, 0, 255)
    img[THRONE[1] - 1:THRONE[1] + 2, THRONE[0] - 1:THRONE[0] + 2] = (255, 255, 255)
    img[ENTRY[1] - 1:ENTRY[1] + 2, ENTRY[0] - 1:ENTRY[0] + 2] = (90, 170, 255)
    for rid, x, y in waystones:
        img[y, x] = (120, 220, 255)
    for k_, (x, y) in entrances.items():
        img[y - 1:y + 2, x - 1:x + 2] = (255, 255, 0)
    for l in extra:
        q = l.split()
        if q[0] in ('NPC', 'ORE', 'SIGN', 'RIFT', 'CAGE', 'KEY', 'VAULT', 'SECRET', 'LEVER'): img[int(q[-1]), int(q[-2])] = (90, 255, 120)
    Image.fromarray(img).resize((W2 * 4, H * 4), Image.NEAREST).save(PREVIEW if dest == OUT else dest.replace('.txt', '.png'))
    walkable = int(np.vectorize(walk)(T).sum())
    print(f'ok {OUT}: lava {int((T == "L").sum())}, rock {int((T == "c").sum())}, walkable {walkable}, props {len(props)}, '
          f'altars {len(altars)}, jets {len(jets)}, enemies {len(enemies)}, bridges {len(bridges)} (sinking {int((T == "S").sum())})')


if __name__ == '__main__':
    main()
