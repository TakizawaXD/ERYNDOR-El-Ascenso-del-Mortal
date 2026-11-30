"""The Hell dimension as a world, generated like the Earth (2026-11-28).

  python Tools/GameGen/hell_world.py      -> Assets/Game/Resources/Hell.txt  (+ Documentation/CharacterPreviews/hell_map.png)
  then: python Tools/ArtGen2/paint_hell.py  (painted ground, like the Earth's)

180 x 130 cells, north = row 0. Seven regions grown from seeds and warped by noise, each with its own ground, decoration
and creatures:
  A PUERTAS DEL ABISMO  (south, the gate)        B CAMPOS DE CENIZA (south-west, ash dunes)
  C EL OSARIO           (south-east, bone fields) D BOSQUE CALCINADO (west, burnt trees)
  E RÍOS DE FUEGO       (centre, lava lakes)      F CIUDADELA NEGRA  (east, ruined fortress)
  G TRONO DEL DIABLO    (north, the Devil's plateau)
Obsidian mountains from fractal elevation, two great lava rivers that meander from coast to coast plus tributaries from
the northern volcanoes and lava lakes in the low ground. Roads join the gate, every region and the throne (least-cost
search; where a road meets lava a bridge is laid, some of them sink now and then: 'S'). Everything stays reachable.

TERRAIN  . basalt  , ash  ; bone dust  r scorched earth  p black road  c obsidian cliff (solid)
         L lava    = bridge (stable)   S bridge that sinks
"""
import heapq
import os
from collections import deque

import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'Hell.txt')
PREVIEW = os.path.join(ROOT, 'Documentation', 'CharacterPreviews', 'hell_map.png')
W, H = 180, 130
rng = np.random.default_rng(666)

REGIONS = [  # id, name, seed (x, row), ground
    ('A', 'PUERTAS DEL ABISMO', (90, 116), '.'),
    ('B', 'CAMPOS DE CENIZA', (36, 100), ','),
    ('C', 'EL OSARIO', (146, 100), ';'),
    ('D', 'BOSQUE CALCINADO', (30, 52), 'r'),
    ('E', 'RÍOS DE FUEGO', (92, 66), '.'),
    ('F', 'CIUDADELA NEGRA', (148, 50), '.'),
    ('G', 'TRONO DEL DIABLO', (90, 16), '.'),
]
ENTRY = (90, 122)
THRONE = (90, 11)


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
DW, DH, DX0 = 56, 40, 184
DUNGEONS = [  # id, name, region of the stairs, boss type, boss name, creatures
    ('X', 'LA FORJA DEL ABISMO', 'B', 'DemonAsh', 'EL GÓLEM DEL HORNO', ['LavaSlime', 'DemonAsh', 'ImpBlade', 'HellBat', 'Hellhound']),
    ('Y', 'LAS CÁMARAS DEL BRUJO', 'D', 'HellWarlock', 'EL ARCHIBRUJO', ['HellWarlock', 'DemonWraith', 'HellEye', 'Demon', 'ImpCrossbow']),
    ('Z', 'EL LABERINTO DEL MINOTAURO', 'F', 'HellMinotaur', 'EL MINOTAURO DEL ABISMO', ['HellKnightShield', 'HellKnightSpear', 'DemonAxe', 'Hellhound', 'HellMinotaur']),
]


def make_dungeon(k, seed):
    """one cavern (DH x DW): returns terrain, entry, boss spot, chest spots, jets, props, enemies (local coords)."""
    r = np.random.default_rng(seed)
    g = r.random((DH, DW)) < 0.47                                  # True = open
    for _ in range(5):
        n = sum(np.roll(np.roll(g, dy, 0), dx, 1) for dy in (-1, 0, 1) for dx in (-1, 0, 1)) - g
        g = (n >= 5) | (g & (n >= 4))
    g[:2, :] = g[-2:, :] = False
    g[:, :2] = g[:, -2:] = False
    yy, xx = np.mgrid[0:DH, 0:DW]
    entry, boss = (5, DH // 2 + int(r.integers(-6, 7))), (DW - 9, DH // 2 + int(r.integers(-6, 7)))
    g |= np.hypot(xx - entry[0], yy - entry[1]) < 4.5
    g |= np.hypot(xx - boss[0], yy - boss[1]) < 7
    # a guaranteed winding passage from the stairs to the boss
    x, y = entry
    while (x, y) != boss:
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
    lava = g & (v > 0.64) & (np.hypot(xx - entry[0], yy - entry[1]) > 5) & (np.hypot(xx - boss[0], yy - boss[1]) > 4)
    T[lava] = 'L'
    for cx in (DW // 3, 2 * DW // 3):                              # two lava channels across the cave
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
    r.shuffle(chests); chests = chests[:3]
    jets = [p for p in dry if far(p, entry, 6) and any(T[p[1] + dy, p[0] + dx] in 'L=' for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
    r.shuffle(jets); jets = jets[:12]
    used = set(chests) | set(jets)
    props, enemies = [], []
    for (x, y) in dry:
        if (x, y) in used or not far((x, y), entry, 3):
            continue
        u = r.random()
        if u < 0.04 and any(T[y + dy, x + dx] == 'c' for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
            props.append(('spire', x, y)); used.add((x, y))
        elif u < 0.07:
            props.append(('crack', x, y)); used.add((x, y))
        elif u < 0.085:
            props.append(('bones', x, y)); used.add((x, y))
    spots = [p for p in dry if p not in used and far(p, entry, 9) and far(p, boss, 6)]
    r.shuffle(spots)
    for (x, y) in spots:
        if len(enemies) >= 14:
            break
        if any(not far((x, y), (ex, ey), 5) for _, ex, ey, _ in enemies):
            continue
        enemies.append((k[5][int(r.integers(0, 5))], x, y, 'Elite' if r.random() < 0.25 else 'Normal'))
    return T, entry, boss, chests, jets, props, enemies


def main():
    T = np.full((H, W), '.', dtype='<U1')
    ys, xs = np.mgrid[0:H, 0:W]

    # ---------------------------------------------------------- regions (warped Voronoi)
    wx, wy = (fbm(11) - 0.5) * 34, (fbm(12) - 0.5) * 34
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
    mount = (e > 0.70) & clear_of(*ENTRY, 14) & clear_of(*THRONE, 16)
    for (_, _, (sx, sy), _) in REGIONS:
        mount &= clear_of(sx, sy, 9)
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
    river(84, 7, 0.045, 4.5, 3)            # between the gate lands and the centre
    river(36, 6, 0.06, 4.0, 7)             # guarding the throne plateau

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
    tributary(40, 8, 58, 36, 1.6, 1)       # from the north-west volcano to the throne river
    tributary(140, 8, 122, 36, 1.6, 2)
    tributary(92, 40, 86, 84, 1.8, 3)      # through the centre: the Rivers of Fire
    low = fbm(41)
    lakes = (low < 0.2) & ((R == 'E') | (R == 'D') | (R == 'B')) & (T != 'c')
    T[lakes] = 'L'
    # keep the gate, the region hearts and the throne dry
    for (cx, cy, r) in [(*ENTRY, 9), (*THRONE, 12)] + [(sx, sy, 6) for (_, _, (sx, sy), _) in REGIONS]:
        m = ~clear_of(cx, cy, r) & (T == 'L')
        T[m] = '.'

    # ---------------------------------------------------------- roads (least cost, bridges over lava)
    cost = {'.': 1.0, ',': 1.2, ';': 1.2, 'r': 1.1, 'p': 0.6, 'L': 7.0, 'c': None}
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
    routes = [(ENTRY, centers['A'], 1, False), (centers['A'], centers['B'], 1, True), (centers['A'], centers['C'], 1, True),
              (centers['A'], centers['E'], 2, False), (centers['B'], centers['D'], 1, True), (centers['C'], centers['F'], 1, True),
              (centers['E'], centers['D'], 1, True), (centers['E'], centers['F'], 1, True), (centers['E'], centers['G'], 2, False),
              (centers['G'], THRONE, 2, False)]
    bridges = []
    for a, b, width, sinks in routes:
        p = path(a, b)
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
    T[lost] = 'c'                                  # cut-off pockets become rock (never a trapped chest or enemy)

    # ---------------------------------------------------------- what stands on the ground
    E_ = np.full((H, W), ' ', dtype='<U1')
    props, altars, jets, enemies = [], [], [], []
    open_ = lambda x, y: T[y, x] in '.,;r' and E_[y, x] == ' '

    def near_road(x, y, r=1):
        return any(T[y + dy, x + dx] in 'p=S' for dy in range(-r, r + 1) for dx in range(-r, r + 1)
                   if 0 <= x + dx < W and 0 <= y + dy < H)

    def put(kind, x, y):
        props.append((kind, x, y)); E_[y, x] = 'x'

    for y in range(2, H - 2):
        for x in range(2, W - 2):
            if not open_(x, y) or near_road(x, y):
                continue
            r = R[y, x]; u = rng.random()
            next_to_rock = any(T[y + dy, x + dx] == 'c' for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if next_to_rock and u < 0.10:
                put('spire', x, y)
            elif r == 'D' and u < 0.07:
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
            elif r != 'D' and u < 0.03:
                put('deadtree', x, y)
    # the black citadel: ruined walls along a grid of streets, and pillars
    fx, fy = centers['F']
    for gy in range(fy - 14, fy + 15, 7):
        for gx in range(fx - 16, fx + 17, 8):
            for k in range(-2, 3):
                x, y = gx + k, gy
                if 0 < x < W and 0 < y < H and open_(x, y) and rng.random() < 0.8 and abs(x - fx) + abs(y - fy) > 5:
                    put('ruin' if k == 0 else 'pillar' if k in (-2, 2) else 'ruin', x, y)
    # volcanoes on the northern mountains (landmarks)
    for vx in (40, 140, 20, 160):
        for vy in range(4, 30):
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
        for dx, dy in ((0, -3), (3, -2), (-3, -2), (0, 3)):
            X, Y = sx + dx, sy + dy
            if open_(X, Y):
                waystones.append((rid, X, Y)); E_[Y, X] = 'w'; break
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
        'G': ['DemonGreat', 'HellKnightShield', 'DemonQueen', 'HellMinotaur', 'HellKnightSpear'],
    }
    GROUPS = {'A': 4, 'B': 5, 'C': 5, 'D': 5, 'E': 6, 'F': 6, 'G': 4}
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
                    rank = 'Elite' if (k == 0 and rid in 'DEFG' and rng.random() < 0.5) else 'Normal'
                    enemies.append((LEGION[rid][int(rng.integers(0, 5))], X, Y, rank)); E_[Y, X] = 'e'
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
    WT = DX0 + DW + 4
    T2 = np.full((H, WT), 'c', dtype='<U1'); T2[:, :W] = T
    R2 = np.full((H, WT), '#', dtype='<U1'); R2[:, :W] = R
    dlines = []
    for i, k in enumerate(DUNGEONS):
        row0 = 3 + i * (DH + 2)
        dT, dentry, dboss, dchests, djets, dprops, denem = make_dungeon(k, 900 + i)
        T2[row0:row0 + DH, DX0:DX0 + DW] = dT
        R2[row0:row0 + DH, DX0:DX0 + DW] = k[0]
        names[k[0]] = k[1]
        ox = lambda x: x + DX0
        oy = lambda y: y + row0
        ex, ey = entrances[k[0]]
        dlines += [f'DUNGEON {k[0]} {DX0} {row0} {DW} {DH}', f'DENTRANCE {k[0]} {ex} {ey}',
                   f'DEXIT {k[0]} {ox(dentry[0])} {oy(dentry[1])}', f'DBOSS {k[0]} {k[3]} {ox(dboss[0])} {oy(dboss[1])} {k[4]}']
        dlines += [f'CHEST {ox(x)} {oy(y)}' for x, y in dchests]
        jets += [(ox(x), oy(y)) for x, y in djets]
        props += [(kk, ox(x), oy(y)) for kk, x, y in dprops]
        enemies += [(ty, ox(x), oy(y), rk) for ty, x, y, rk in denem]
    T, R = T2, R2
    lines = [f'HELL {WT} {H}', f'OVERWORLD {W} {H}', f'ENTRY {ENTRY[0]} {ENTRY[1]}', f'EXIT {ENTRY[0]} {ENTRY[1] + 2}', f'THRONE {THRONE[0]} {THRONE[1]}',
             f'DEVIL {THRONE[0]} {THRONE[1] + 5}']
    lines += [f'REGIONNAME {rid} {names[rid]}' for rid in names]
    lines += ['TERRAIN'] + [''.join(r) for r in T]
    lines += ['REGIONS'] + [''.join(r) for r in R]
    lines += [f'PROP {k} {x} {y}' for k, x, y in props]
    lines += [f'ALTAR {x} {y}' for x, y in altars]
    lines += [f'JET {x} {y}' for x, y in jets]
    lines += [f'ENEMY {t} {x} {y} {r}' for t, x, y, r in enemies]
    lines += [f'WAYSTONE {rid} {x} {y}' for rid, x, y in waystones]
    lines += dlines
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, 'w', encoding='utf-8', newline='\n') as fh:
        fh.write('\n'.join(lines) + '\n')

    # ---------------------------------------------------------- preview map
    pal = {'.': (52, 32, 34), ',': (92, 84, 86), ';': (150, 138, 116), 'r': (96, 40, 30), 'p': (24, 20, 26), 'c': (16, 10, 20),
           'L': (240, 96, 24), '=': (120, 108, 104), 'S': (180, 120, 70)}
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
    Image.fromarray(img).resize((W2 * 4, H * 4), Image.NEAREST).save(PREVIEW)
    walkable = int(np.vectorize(walk)(T).sum())
    print(f'ok {OUT}: lava {int((T == "L").sum())}, rock {int((T == "c").sum())}, walkable {walkable}, props {len(props)}, '
          f'altars {len(altars)}, jets {len(jets)}, enemies {len(enemies)}, bridges {len(bridges)} (sinking {int((T == "S").sum())})')


if __name__ == '__main__':
    main()
