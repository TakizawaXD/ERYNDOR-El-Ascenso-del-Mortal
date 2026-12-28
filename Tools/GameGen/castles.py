"""THE TEN CASTLES (2026-12-05): one castle-dungeon per biome of the surface, each with three floors joined by stairs.

  python Tools/GameGen/castles.py            (after world3 / merge_world / snow_kingdom; safe to run again)
  python Tools/ArtGen2/castle_art.py         (their art, from the castle pack in Casttle/)

The ONE map grows to the right (World2.txt 1200 -> 1620 columns; rows and every y stay the same, so saves and gates keep
working) and each castle gets its own strip of three floors there, 64 x 54 cells each, built from rooms and corridors:
  * a big castle: 3 floors x 12 rooms = some 36 rooms per castle, corridors, stairs up and down, a secret room per floor
    behind a cracked wall (hit it or blow it up)
  * many small enemies in packs, and enemies that come out of the walls, the doors and the dark rooms (COBJ lurker)
  * traps: rising spikes, fire jets, saw blades running along corridors, pits you cross on a moving platform
  * locked doors and their keys (each key lies somewhere you can reach before its door)
  * ambush rooms: the doors close behind you and waves of enemies come in; they open when the last one falls
  * only two bonfires per castle (the entrance hall and the antechamber of the boss) - tension
  * few supplies: some hearts, a potion, bombs and arrows per floor
  * a final boss far stronger than the cave bosses (CaveBoss.Bosses, flag boss_K*), in a hall that shuts until he falls
On the surface every castle has its own gatehouse (castle_entrance_<biome>.png), placed on open ground of its biome
(the frozen one next to the snow kingdom: there lives EL ESPECTRO FATUO).

World2.txt gains (read by GameBuilder.Castles.cs):
  CASTLES 1                                   marker (the script starts again from the copy it made on the first run)
  CFLOOR id x0 row0 w h r g b title           one floor: its cells are tiled with the castle tileset in that tint
  COBJ kind x row key=value ... [| text]      castle objects (cell coordinates, .5 = centre of a cell)
  ENEMY Type x row [name]                     the residents (as for the caves); the boss is "GUARDIÁN DE <castle>"
Maps.txt gains the CAVE line of every floor (interior light and camera) and the gates (entrance <-> hall, stairs).
"""
import json
import os
import random
import shutil
import sys
from collections import deque

ROOT = sys.argv[1] if len(sys.argv) > 1 else os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
LV = os.path.join(ROOT, 'Assets', 'Game', 'Levels')
BAK = os.path.join(ROOT, 'Backups', 'antes_castillos_2026-12-05')
W_OLD, W_NEW = 1200, 2020
X0, Y0 = 1210, 4                 # first floor slot
SLOT_W, SLOT_H = 100, 84
SLOTS_PER_ROW = 8
FW, FH = 96, 80                  # one floor (2026-12-05: bigger)
GW, GH = 5, 4                    # rooms per floor: 5 x 4 grid
NF = 4                           # floors per castle
CW, CH = FW // GW, FH // GH      # grid cell 16 x 18
ROCK_REGION = '-'
CLEARABLE = set(" TUtVkiuygzrIqGM<?eAnZlRYW%&;ah>.,'`")
FLOOR_NAMES = ['PLANTA BAJA', 'PISO DE LAS GUARDIAS', 'LAS GALERÍAS', 'TORRE DEL SEÑOR']
BOSS_CELLS = (1, 2, 3)            # the top-row cells the boss hall takes

# biome -> castle: (id, title, region letter, tint, small enemies, strong enemies, boss prefab, boss title, key names)
CASTLES = [
    ('a', 'CASTILLO DE ROCAGRÍS', 'C', (1.0, 0.96, 0.9), ['GoblinAxe', 'Skeleton', 'Bat', 'SlimeGreen'], ['Orc', 'GoblinShaman', 'SkeletonSpear'],
     'OrcChieftain', 'GORMAK, SEÑOR DE ROCAGRÍS'),
    ('b', 'FORTALEZA DE LAS RAÍCES', 'D', (0.86, 1.04, 0.84), ['WolfWarrior', 'GoblinAxe', 'Bat', 'SlimeGreen'], ['Werewolf', 'GoblinShaman', 'GoblinViking'],
     'JefeReyLobo', 'EL REY LOBO DE ELDORIA'),
    ('c', 'BASTIÓN DE LOS PRIMORDIALES', 'E', (1.18, 1.12, 0.98), ['Skeleton', 'SkeletonSpear', 'EyeWatcher', 'Skeleton'], ['ShieldBrute', 'KnightFallen', 'SkeletonWarrior'],
     'LichSoul', 'EL GUARDIÁN PRIMORDIAL'),
    ('d', 'CASTILLO DE LA NOCHE ETERNA', 'F', (0.95, 0.82, 1.08), ['Bat', 'BloodMonster', 'Maw', 'Tentacle'], ['ScytheCultist', 'BloodToxic', 'Reaper'],
     'LichBlood', 'EL SEÑOR DE LA SANGRE ETERNA'),
    ('e', 'LA CRIPTA DEL ESPECTRO FATUO', 'G', (0.86, 0.98, 1.22), ['WolfWarrior', 'Skeleton', 'Bat', 'OrcFrost'], ['OrcFrost', 'SkeletonWarrior', 'Werewolf'],
     'EspectroFatuo', 'EL ESPECTRO FATUO, AZOTE DE VALGRIMM'),
    ('f', 'ALCÁZAR DE LAS ARENAS', 'H', (1.25, 1.06, 0.8), ['Skeleton', 'ImpTrident', 'FireSlug', 'SkeletonAxe'], ['OrcDesert', 'Minotaur', 'DarkSpearman'],
     'JefeAsterionEterno', 'ASTERIÓN EL ETERNO'),
    ('g', 'FORTALEZA DE CENIZA', 'I', (0.9, 0.72, 0.66), ['ImpBlade', 'FlameSkull', 'FireSlug', 'HellBat'], ['Hellhound', 'DemonAsh', 'LavaSlime'],
     'JefeInfernal', 'EL INFERNAL DE DRAKMOR'),
    ('h', 'TORRE NEGRA DEL BRUJO', 'J', (0.84, 0.78, 1.0), ['ImpChain', 'EyeWatcher', 'Bat', 'ImpCrossbow'], ['DarkSpearman', 'DemonAxe', 'HellWarlock'],
     'JefeDemonioTorre', 'EL SEÑOR DEMONIO DE LA TORRE'),
    ('i', 'CASTILLO REAL MALDITO', 'K', (1.05, 1.0, 0.96), ['Skeleton', 'SkeletonSpear', 'SkeletonAxe', 'Skeleton'], ['KnightFallen', 'HellKnightSpear', 'ShieldBrute'],
     'JefeReyCaido', 'EL REY CAÍDO DE VALTHERION'),
    ('j', 'FORTALEZA DE LOS AHOGADOS', 'L', (0.84, 1.02, 1.04), ['OrcCorsair', 'ImpCrossbow', 'SkeletonAxe', 'GoblinViking'], ['OrcCorsair', 'Tentacle', 'Minotaur'],
     'LichFrost', 'EL ALMIRANTE AHOGADO'),
]
KEYS = ['LLAVE DE HIERRO', 'LLAVE DE PLATA', 'LLAVE DE BRONCE', 'LLAVE DEL TRONO']


# ====================================================================== io
def load():
    w2, mp = os.path.join(LV, 'World2.txt'), os.path.join(LV, 'Maps.txt')
    cur = open(w2, encoding='utf-8').read()
    if 'CASTLES 1' not in cur.split('TERRAIN', 1)[0]:
        os.makedirs(BAK, exist_ok=True)                       # the world without castles: every run starts from it
        shutil.copy(w2, os.path.join(BAK, 'World2.txt')); shutil.copy(mp, os.path.join(BAK, 'Maps.txt'))
    L = open(os.path.join(BAK, 'World2.txt'), encoding='utf-8').read().split('\n')
    maps = open(os.path.join(BAK, 'Maps.txt'), encoding='utf-8').read().rstrip('\n').split('\n')
    t0, e0, r0 = L.index('TERRAIN'), L.index('ENTITIES'), L.index('REGIONS')
    head = L[:t0]
    H = e0 - t0 - 1
    T = [list(r) for r in L[t0 + 1:t0 + 1 + H]]
    E = [list(r) for r in L[e0 + 1:e0 + 1 + H]]
    R = [list(r) for r in L[r0 + 1:r0 + 1 + H]]
    tail = [l for l in L[r0 + 1 + H:] if l.strip()]
    assert len(T[0]) == W_OLD, 'World2 is not 1200 wide'
    for rows, fill in ((T, 'k'), (E, ' '), (R, ROCK_REGION)):
        for r in rows: r.extend(fill * (W_NEW - W_OLD))
    return head, T, E, R, tail, maps, H


# ====================================================================== one floor
class Room:
    def __init__(s, i, j, x0, y0, x1, y1):
        s.i, s.j, s.x0, s.y0, s.x1, s.y1 = i, j, x0, y0, x1, y1
        s.tags = set(); s.doors = []          # (side, cells) of every corridor mouth

    @property
    def cx(s): return (s.x0 + s.x1) // 2

    @property
    def cy(s): return (s.y0 + s.y1) // 2

    def inside(s, x, y, m=0): return s.x0 + m <= x <= s.x1 - m and s.y0 + m <= y <= s.y1 - m

    def area(s): return (s.x1 - s.x0 + 1) * (s.y1 - s.y0 + 1)


class Floor:
    def __init__(self, ci, f, rnd, boss):
        self.rnd = rnd; self.f = f; self.boss = boss
        self.T = [['#'] * FW for _ in range(FH)]
        self.rooms = {}; self.edges = []; self.corr = {}
        self.objs = []; self.enemies = []; self.ent = {}
        self.pit = set(); self.busy = set()
        self.carve_rooms(); self.connect()

    # ------------------------------------------------------------- carving
    def fill(self, x0, y0, x1, y1, c='.'):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if 1 <= x < FW - 1 and 1 <= y < FH - 1: self.T[y][x] = c

    def carve_rooms(self):
        r = self.rnd
        for j in range(GH):
            for i in range(GW):
                if self.boss and j == 0 and i in BOSS_CELLS:
                    continue
                rw, rh = r.randint(8, CW - 4), r.randint(8, CH - 4)
                x0 = i * CW + r.randint(2, CW - rw - 2); y0 = j * CH + r.randint(2, CH - rh - 2)
                self.rooms[(i, j)] = Room(i, j, x0, y0, x0 + rw - 1, y0 + rh - 1)
        if self.boss:                                     # the boss hall takes two cells of the top row
            self.rooms[(1, 0)] = Room(1, 0, CW + 2, 3, (BOSS_CELLS[-1] + 1) * CW - 3, CH - 3)
            self.rooms[(1, 0)].tags.add('boss')
        for rm in self.rooms.values(): self.fill(rm.x0, rm.y0, rm.x1, rm.y1)

    def neighbours(self, k):
        i, j = k
        out = []
        for di, dj in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            n = (i + di, j + dj)
            if self.boss and n[1] == 0 and n[0] in BOSS_CELLS: n = (1, 0)
            if n in self.rooms and n != k: out.append(n)
        if self.boss and k == (1, 0):
            out += [n for n in [(BOSS_CELLS[-1] + 1, 0)] + [(i, 1) for i in BOSS_CELLS[1:]] if n in self.rooms]
        return list(dict.fromkeys(out))

    def connect(self):
        r = self.rnd
        keys = list(self.rooms)
        start = keys[r.randrange(len(keys))]
        seen, tree = {start}, []
        frontier = [(start, n) for n in self.neighbours(start)]
        while frontier:
            a, b = frontier.pop(r.randrange(len(frontier)))
            if b in seen: continue
            seen.add(b); tree.append((a, b))
            frontier += [(b, n) for n in self.neighbours(b) if n not in seen]
        extra = [(a, b) for a in keys for b in self.neighbours(a) if a < b and (a, b) not in tree and (b, a) not in tree]
        r.shuffle(extra)
        loops = [e for e in extra if 'boss' not in self.rooms[e[0]].tags and 'boss' not in self.rooms[e[1]].tags][:3]
        for a, b in tree + loops:
            self.corridor(a, b)
        self.tree = tree + loops

    def corridor(self, a, b):
        A, B = self.rooms[a], self.rooms[b]
        cells = set()
        if A.x1 < B.x0 or B.x1 < A.x0:                   # side by side: a horizontal corridor
            L, Rr = (A, B) if A.x1 < B.x0 else (B, A)
            lo, hi = max(L.y0, Rr.y0) + 1, min(L.y1, Rr.y1) - 3
            if lo <= hi:
                y = self.rnd.randint(lo, hi)
                for x in range(L.x1 + 1, Rr.x0):
                    for yy in range(y, y + 3): cells.add((x, yy))
                dl, dr = ('E', [(L.x1 + 1, yy) for yy in range(y, y + 3)]), ('W', [(Rr.x0 - 1, yy) for yy in range(y, y + 3)])
            else:                                         # an elbow
                y1, y2 = L.cy - 1, Rr.cy - 1; xm = (L.x1 + Rr.x0) // 2 - 1
                for x in range(L.x1 + 1, xm + 3):
                    for yy in range(y1, y1 + 3): cells.add((x, yy))
                for yy in range(min(y1, y2), max(y1, y2) + 3):
                    for x in range(xm, xm + 3): cells.add((x, yy))
                for x in range(xm, Rr.x0):
                    for yy in range(y2, y2 + 3): cells.add((x, yy))
                dl, dr = ('E', [(L.x1 + 1, yy) for yy in range(y1, y1 + 3)]), ('W', [(Rr.x0 - 1, yy) for yy in range(y2, y2 + 3)])
            L.doors.append(dl); Rr.doors.append(dr)
        else:                                             # one above the other: a vertical corridor
            U, D = (A, B) if A.y1 < B.y0 else (B, A)
            lo, hi = max(U.x0, D.x0) + 1, min(U.x1, D.x1) - 3
            if lo <= hi:
                x = self.rnd.randint(lo, hi)
                for y in range(U.y1 + 1, D.y0):
                    for xx in range(x, x + 3): cells.add((xx, y))
                du, dd = ('S', [(xx, U.y1 + 1) for xx in range(x, x + 3)]), ('N', [(xx, D.y0 - 1) for xx in range(x, x + 3)])
            else:
                x1, x2 = U.cx - 1, D.cx - 1; ym = (U.y1 + D.y0) // 2 - 1
                for y in range(U.y1 + 1, ym + 3):
                    for xx in range(x1, x1 + 3): cells.add((xx, y))
                for xx in range(min(x1, x2), max(x1, x2) + 3):
                    for y in range(ym, ym + 3): cells.add((xx, y))
                for y in range(ym, D.y0):
                    for xx in range(x2, x2 + 3): cells.add((xx, y))
                du, dd = ('S', [(xx, U.y1 + 1) for xx in range(x1, x1 + 3)]), ('N', [(xx, D.y0 - 1) for xx in range(x2, x2 + 3)])
            U.doors.append(du); D.doors.append(dd)
        for (x, y) in cells:
            if 1 <= x < FW - 1 and 1 <= y < FH - 1 and not any(rm.inside(x, y) for rm in self.rooms.values()):
                self.T[y][x] = '.'
        self.corr[(a, b)] = self.corr[(b, a)] = sorted(c for c in cells if not any(rm.inside(*c) for rm in self.rooms.values()))

    # ------------------------------------------------------------- graph helpers
    def adj(self, banned=()):
        g = {k: [] for k in self.rooms}
        for a, b in self.tree:
            if (a, b) in banned or (b, a) in banned: continue
            g[a].append(b); g[b].append(a)
        return g

    def path(self, s, t, banned=()):
        g = self.adj(banned); prev = {s: None}; q = deque([s])
        while q:
            u = q.popleft()
            for v in g[u]:
                if v not in prev: prev[v] = u; q.append(v)
        if t not in prev: return None
        out = [t]
        while out[-1] != s: out.append(prev[out[-1]])
        return out[::-1]

    def reach(self, s, banned=()):
        g = self.adj(banned); seen = {s}; q = deque([s])
        while q:
            u = q.popleft()
            for v in g[u]:
                if v not in seen: seen.add(v); q.append(v)
        return seen

    # ------------------------------------------------------------- placing things
    def obj(self, _kind, x, y, text=None, **kw):
        self.objs.append((_kind, x, y, kw, text))

    def free(self, rm, m=1, avoid_doors=True):
        """a random free floor cell inside the room"""
        cells = [(x, y) for y in range(rm.y0 + m, rm.y1 - m + 1) for x in range(rm.x0 + m, rm.x1 - m + 1)
                 if (x, y) not in self.busy and (x, y) not in self.pit and self.T[y][x] == '.']
        if avoid_doors:
            near = {(dx + ox, dy + oy) for _, cs in rm.doors for (dx, dy) in cs for ox in (-2, -1, 0, 1, 2) for oy in (-2, -1, 0, 1, 2)}
            cells = [c for c in cells if c not in near] or cells
        if not cells: return None
        c = self.rnd.choice(cells); self.busy.add(c)
        return c


def plan_floor(ci, f, theme, rnd):
    small, strong = theme[4], theme[5]
    boss = f == NF - 1
    for _ in range(60):
        F = Floor(ci, f, rnd, boss)
        if len(F.reach(next(iter(F.rooms)))) == len(F.rooms): break
    rooms = F.rooms
    # start: the bottom row (the stairs come down / the gate opens there); goal: the farthest room (or the boss hall)
    bottom = [k for k in rooms if k[1] == GH - 1]
    start = rnd.choice(bottom)
    dist = {k: len(F.path(start, k)) for k in rooms}
    goal = (1, 0) if boss else max(rooms, key=lambda k: (dist[k], rnd.random()))
    F.start, F.goal = start, goal
    rooms[start].tags.add('start'); rooms[goal].tags.add('goal')
    main = F.path(start, goal)
    main_set = set(main)
    # ---- locks and keys: each lock sits on the main path; its key in a room reachable before it, off the path if possible
    nlocks = 1 if f == 0 else 3 if boss else 2
    edges = list(zip(main, main[1:]))
    lock_at = sorted(rnd.sample(range(1, len(edges)), min(nlocks, max(0, len(edges) - 1)))) if len(edges) > 1 else []
    if boss and edges: lock_at = sorted(set(lock_at[:1] + [len(edges) - 1]))   # the last door before the hall is locked
    banned = set()
    keyrooms = []
    for n, li in enumerate(lock_at):
        e = edges[li]
        before = F.reach(start, banned | {e})
        cand = [k for k in before if k not in main_set and 'key' not in rooms[k].tags and k != start] or \
               [k for k in before if k != start and 'key' not in rooms[k].tags] or [start]
        kr = max(cand, key=lambda k: (dist[k], rnd.random()))
        rooms[kr].tags.add('key'); keyrooms.append((kr, e, n))
        banned.add(e)
    F.keyrooms = keyrooms
    # ---- secret room: a leaf off the main path that is not a key room
    deg = {k: len(v) for k, v in F.adj().items()}
    leaves = [k for k in rooms if deg[k] == 1 and k not in main_set and not rooms[k].tags]
    secret = rnd.choice(leaves) if leaves else None
    if secret: rooms[secret].tags.add('secret')
    # ---- room roles
    mids = [k for k in main[1:-1] if not rooms[k].tags]
    rnd.shuffle(mids)
    for k in mids[:3]: rooms[k].tags.add('ambush')
    def can_pit(rm):                                       # two doors face to face: a pit between them, a platform across
        sides = [s for s, _ in rm.doors]
        return len(sides) == 2 and set(sides) in ({'W', 'E'}, {'N', 'S'}) and rm.x1 - rm.x0 >= 8 and rm.y1 - rm.y0 >= 7
    pits = [k for k in mids[2:] + [k for k in rooms if k not in main_set] if not rooms[k].tags and can_pit(rooms[k])]
    for k in pits[:3]: rooms[k].tags.add('pit')
    others = [k for k in rooms if not rooms[k].tags]
    rnd.shuffle(others)
    for k in others[:4]: rooms[k].tags.add('dark')
    for k in others[4:7]: rooms[k].tags.add('spikes')
    if boss:
        ante = main[-2] if len(main) >= 2 else start
        rooms[ante].tags.add('ante')
    return F, main


def gore(F, rm, t, rnd):
    """the dark dressing of a room (2026-12-05): blood, cobwebs, chains, bones, coffins, candles"""
    if 'boss' in t: return
    for _ in range(rnd.randint(1, 3)):                      # blood on the flagstones (decals: they block nothing)
        x, y = rnd.randint(rm.x0, rm.x1), rnd.randint(rm.y0 + 1, rm.y1)
        if (x, y) not in F.pit: F.obj('deco', x + .5, y + .5, sprite=f'castle_blood_{rnd.randint(0, 2)}', flat=1)
    if rnd.random() < 0.5: F.obj('deco', rm.x0 + .7, rm.y0 + 1.2, sprite='castle_cobweb_l', flat=1)
    if rnd.random() < 0.5: F.obj('deco', rm.x1 + .3, rm.y0 + 1.2, sprite='castle_cobweb_r', flat=1)
    if rnd.random() < 0.45:                                 # chains and shackles on the north wall
        x = rnd.randrange(rm.x0 + 1, rm.x1)
        if F.T[rm.y0 - 1][x] == '#': F.obj('deco', x + .5, rm.y0 + 0.9, sprite='castle_chains', wall=1)
    if rnd.random() < 0.6:
        c = F.free(rm, 1)
        if c: F.obj('deco', c[0] + .5, c[1] + .5, sprite='castle_bones', flat=1)
    if rnd.random() < 0.3:
        c = F.free(rm, 1)
        if c: F.obj('deco', c[0] + .5, c[1] + .5, sprite='castle_skullpile', solid=1)
    if 'dark' in t or rnd.random() < 0.15:                  # the crypt rooms: coffins, and one guttering candle
        for _ in range(rnd.randint(1, 3)):
            c = F.free(rm, 1)
            if c: F.obj('deco', c[0] + .5, c[1] + .5, sprite='castle_coffin', solid=1)
        c = F.free(rm, 1)
        if c: F.obj('deco', c[0] + .5, c[1] + .5, sprite='castle_candles_anim_18x20', fps=7, glow='0.9,0.25,0.12')
    if rnd.random() < 0.2:
        c = F.free(rm, 2)
        if c: F.obj('deco', c[0] + .5, c[1] + .5, sprite='castle_pike', solid=1)


def furnish(F, main, ci, theme, rnd, key_ids):
    """everything inside one floor: in local floor cells; the caller shifts them into the world"""
    small, strong = theme[4], theme[5]
    rooms = F.rooms

    def pack(rm, n, types, strong_n=0):
        for _ in range(n):
            c = F.free(rm, 1)
            if c: F.enemies.append((rnd.choice(types), c[0], c[1], ''))
        for _ in range(strong_n):
            c = F.free(rm, 2)
            if c: F.enemies.append((rnd.choice(strong), c[0], c[1], ''))

    for k, rm in rooms.items():
        t = rm.tags
        # light: torches along the north wall (the dark rooms have none: things wait in them)
        if 'dark' not in t:
            for x in range(rm.x0 + 2, rm.x1 - 1, 8):
                if F.T[rm.y0 - 1][x] == '#': F.obj('torch', x + .5, rm.y0 - 0.4)
        if 'boss' not in t and rnd.random() < 0.6:
            x = rnd.randrange(rm.x0 + 1, rm.x1)
            if F.T[rm.y0 - 1][x] == '#': F.obj('deco', x + .5, rm.y0 - 0.2, sprite='castle_banner_anim_36x51', fps=6)
        for _ in range(rnd.randint(1, 3)):                # barrels and crates to break (a coin, sometimes a bomb)
            c = F.free(rm, 0)
            if c and (c[0] in (rm.x0, rm.x1) or c[1] in (rm.y0, rm.y1)):
                F.obj('breakable', c[0] + .5, c[1] + .5, sprite=rnd.choice(['castle_barrel', 'castle_crate']))
        if rnd.random() < 0.35:
            c = F.free(rm, 0)
            if c: F.obj('deco', c[0] + .5, c[1] + .5, sprite=rnd.choice(['castle_skeleton', 'castle_armor', 'castle_cage']))
        gore(F, rm, t, rnd)
        if 'start' in t:
            if F.f == 0:
                c = (rm.cx, rm.cy); F.ent[c] = 'F'; F.busy.add(c)              # the first bonfire
                F.obj('sign', rm.x0 + 1.5, rm.y1 - 0.5, text=f'{theme[1]}. LAS HOGUERAS DE ESTE CASTILLO SON POCAS: DESCANSA AQUÍ. '
                      'LAS LLAVES ABREN SUS PUERTAS, LOS MUROS AGRIETADOS ESCONDEN PASOS Y LAS SALAS SELLADAS NO TE DEJAN SALIR HASTA QUE CAE EL ÚLTIMO.')
            continue
        if 'ante' in t:
            c = (rm.cx, rm.cy); F.ent[c] = 'F'; F.busy.add(c)                  # the last bonfire before the boss
            F.obj('sign', rm.cx + .5, rm.y0 + 1.5, text='MÁS ALLÁ DE ESA PUERTA ESPERA EL SEÑOR DE ESTE CASTILLO. ES LA ÚLTIMA HOGUERA.')
            continue
        if 'boss' in t:
            F.obj('backwall', (rm.x0 + rm.x1 + 1) / 2, rm.y0 - 0.1)
            for x in (rm.x0 + 1, rm.x1 - 1):
                for y in (rm.y0 + 2, rm.y1 - 1): F.obj('torch', x + .5, y + .5, standing=1)
            F.obj('deco', rm.cx - 5.5, rm.y0 + 1.2, sprite='castle_altar', solid=1)
            for x in range(rm.x0 + 3, rm.x1 - 2, 4):                 # a row of heads on pikes along the south wall
                F.obj('deco', x + .5, rm.y1 + 0.3, sprite='castle_pike', solid=1)
            for x in (rm.cx - 8, rm.cx + 7, rm.x0 + 2, rm.x1 - 2):
                F.obj('deco', x + .5, rm.y0 + 1.6, sprite='castle_candles_anim_18x20', fps=7, glow='1,0.3,0.15')
            for _ in range(7):
                c = (rnd.randint(rm.x0 + 1, rm.x1 - 1), rnd.randint(rm.y0 + 2, rm.y1 - 1))
                F.obj('deco', c[0] + .5, c[1] + .5, sprite=f'castle_blood_{rnd.randint(0, 2)}', flat=1)
            F.enemies.append((theme[6], rm.cx, rm.cy - 1, 'GUARDIÁN DE ' + theme[1]))
            F.obj('ambush', rm.x0, rm.y0, x1=rm.x1, y1=rm.y1, id=f'k{ci}_boss', waves='', boss=1)
            for side, cs in rm.doors:
                bx, by, wh = bar_args(side, cs); F.obj('bars', bx, by, ambush=f'k{ci}_boss', **wh)
            F.obj('chest', rm.cx + .5, rm.y0 + 1.5, tier='legendary', coins=120)
            continue
        if 'key' in t:
            c = F.free(rm, 2)
            kid, kname = key_ids[k]
            F.obj('key', c[0] + .5, c[1] + .5, id=kid, name=kname.replace(' ', '_'))
            pack(rm, rnd.randint(2, 4), small, 1)
        if 'secret' in t:
            for _ in range(2):
                c = F.free(rm, 1)
                if c: F.obj('chest', c[0] + .5, c[1] + .5, tier='hidden', coins=40)
            c = F.free(rm, 1)
            if c: F.obj('pickup', c[0] + .5, c[1] + .5, kind='heart', n=2)
            continue
        if 'ambush' in t:
            aid = f'k{ci}_{F.f}_{k[0]}{k[1]}'
            waves = ';'.join(','.join(rnd.choice(small) for _ in range(rnd.randint(3, 5))) + (',' + rnd.choice(strong) if w > 0 else '')
                             for w in range(rnd.randint(2, 3)))
            F.obj('ambush', rm.x0, rm.y0, x1=rm.x1, y1=rm.y1, id=aid, waves=waves)
            for side, cs in rm.doors:
                bx, by, wh = bar_args(side, cs); F.obj('bars', bx, by, ambush=aid, **wh)
            F.obj('chest', rm.cx + .5, rm.cy + .5, tier='normal', coins=25, ambush=aid)
            continue
        if 'pit' in t:
            sides = {s for s, _ in rm.doors}
            if sides == {'W', 'E'}:
                a0, a1 = rm.x0 + 3, rm.x1 - 3
                for y in range(rm.y0, rm.y1 + 1):
                    for x in range(a0, a1 + 1): F.pit.add((x, y))
                F.obj('pit', a0, rm.y0, x1=a1, y1=rm.y1)
                F.obj('platform', rm.x0 + 1.5, rm.cy + .5, bx=rm.x1 - 0.5, by=rm.cy + .5, speed=1.6)
            else:
                a0, a1 = rm.y0 + 3, rm.y1 - 3
                for y in range(a0, a1 + 1):
                    for x in range(rm.x0, rm.x1 + 1): F.pit.add((x, y))
                F.obj('pit', rm.x0, a0, x1=rm.x1, y1=a1)
                F.obj('platform', rm.cx + .5, rm.y0 + 1.5, bx=rm.cx + .5, by=rm.y1 - 0.5, speed=1.6)
            continue
        if 'spikes' in t:                                  # a field of spikes that rise in waves
            for y in range(rm.y0 + 2, rm.y1 - 1, 2):
                for x in range(rm.x0 + 2, rm.x1 - 1, 2):
                    if (x, y) not in F.busy: F.obj('spikes', x + .5, y + .5, period=2.4, offset=round(((x + y) % 6) * 0.4, 2)); F.busy.add((x, y))
            pack(rm, rnd.randint(1, 2), small)
            continue
        if 'dark' in t:                                    # nothing in sight... until you walk in
            F.obj('lurker', rm.cx + .5, rm.cy + .5, types=','.join(rnd.choice(small) for _ in range(rnd.randint(3, 5))), radius=4.5,
                  spots=';'.join(f'{x + .5},{y + .5}' for (x, y) in wall_spots(F, rm, rnd, 4)))
            continue
        pack(rm, rnd.randint(4, 7), small, 1 if rnd.random() < 0.5 else 0)
    # ---- corridors: traps, and enemies that come out of the doors
    for (a, b), cells in list(F.corr.items()):
        if a > b or not cells: continue
        if rnd.random() < 0.3:
            c = cells[rnd.randrange(len(cells))]
            F.obj('deco', c[0] + .5, c[1] + .5, sprite='castle_bloodtrail' if rnd.random() < 0.5 else f'castle_blood_{rnd.randint(0, 2)}', flat=1)
        r = rnd.random()
        xs = sorted({x for x, _ in cells}); ys = sorted({y for _, y in cells})
        horizontal = len(xs) > len(ys)
        mid = cells[len(cells) // 2]
        if r < 0.3:
            line = [(x, y) for (x, y) in cells if (x if horizontal else y) == (mid[0] if horizontal else mid[1])]
            for (x, y) in line:
                F.obj('spikes', x + .5, y + .5, period=2.6, offset=0)
            for (x, y) in line:
                xx, yy = (x + 2, y) if horizontal else (x, y + 2)
                if (xx, yy) in cells: F.obj('spikes', xx + .5, yy + .5, period=2.6, offset=1.3)
        elif r < 0.5:
            line = [(x, y) for (x, y) in cells if (x if horizontal else y) == (mid[0] if horizontal else mid[1])]
            for n, (x, y) in enumerate(line):
                if n % 2 == 0: F.obj('firejet', x + .5, y + .5, period=3.0, offset=0)
        elif r < 0.7 and len(cells) >= 18:
            if horizontal:
                y = sorted({y for _, y in cells})[1]
                row = sorted(x for (x, yy) in cells if yy == y)
                F.obj('saw', row[0] + 1.0, y + .5, bx=row[-1], by=y + .5, speed=2.6)
            else:
                x = sorted({x for x, _ in cells})[1]
                col = sorted(y for (xx, y) in cells if xx == x)
                F.obj('saw', x + .5, col[0] + 1.0, bx=x + .5, by=col[-1], speed=2.6)
        elif r < 0.85:
            c = cells[len(cells) // 3]
            F.obj('lurker', c[0] + .5, c[1] + .5, types=','.join(rnd.choice(small) for _ in range(rnd.randint(2, 3))), radius=3.5,
                  spots=';'.join(f'{x + .5},{y + .5}' for (x, y) in corridor_walls(F, cells, rnd, 3)))
    # ---- a few supplies per floor (hearts, a potion, bombs, arrows)
    plain = [k for k in rooms if not rooms[k].tags & {'start', 'boss', 'pit', 'secret'}]
    rnd.shuffle(plain)
    for kind, n in (('heart', 1), ('heart', 1), ('potion', 1), ('bomb', 2), ('arrows', 8)):
        if not plain: break
        rm = rooms[plain.pop()]
        c = F.free(rm, 1)
        if c: F.obj('pickup', c[0] + .5, c[1] + .5, kind=kind, n=n)


def bar_args(side, cs):
    xs = [x for x, _ in cs]; ys = [y for _, y in cs]
    x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
    return (x0 + x1 + 1) / 2, (y0 + y1 + 1) / 2, dict(w=x1 - x0 + 1, h=y1 - y0 + 1)


def wall_spots(F, rm, rnd, n):
    """cells of the room touching a wall: the enemies of a dark room come out of there"""
    edge = [(x, y) for y in range(rm.y0, rm.y1 + 1) for x in range(rm.x0, rm.x1 + 1)
            if (x in (rm.x0, rm.x1) or y in (rm.y0, rm.y1)) and (x, y) not in F.pit]
    rnd.shuffle(edge)
    return edge[:n]


def corridor_walls(F, cells, rnd, n):
    s = [c for c in cells]; rnd.shuffle(s)
    return s[:n]


# ====================================================================== surface entrance
def find_entrance(T, E, R, b, towns, taken, prefer=None):
    best = None
    for row in range(20, 470):
        for x in range(8, 712):
            if R[row][x] != b: continue
            if any(x0 - 8 <= x <= x1 + 8 and y0 - 10 <= row <= y1 + 8 for (x0, y0, x1, y1) in towns): continue
            if any(abs(x - tx) + abs(row - ty) < 28 for (tx, ty) in taken): continue
            ok = True
            for yy in range(row - 16, row + 4):
                for xx in range(x - 9, x + 10):
                    if R[yy][xx] != b or T[yy][xx] not in '.fndavsp_' or E[yy][xx] not in CLEARABLE:
                        ok = False; break
                if not ok: break
            if not ok: continue
            score = (abs(x - prefer[0]) + abs(row - prefer[1])) if prefer else random.Random(x * 7919 + row).random()
            if best is None or score < best[0]: best = (score, x, row)
    return best


# ====================================================================== main
def main():
    head, T, E, R, tail, maps, HT = load()
    meta = json.load(open(os.path.join(LV, 'World3.json'), encoding='utf-8'))
    towns = []
    for l in maps:
        if l.startswith('TOWN ') or l.startswith('ZONE '):
            p = l.split(); towns.append(tuple(map(int, p[2:6])))
    taken = [(e['x'], e['row']) for e in meta['entrances']]
    soil = set(''.join(''.join(r[:720]) for r in T))
    print('surface terrain chars', ''.join(sorted(soil)))
    head = [l for l in head if not l.startswith('SIZE ')]
    head.insert(2, f'SIZE {W_NEW} {HT}')
    head.append('CASTLES 1')
    cat = []
    names = []
    for ci, theme in enumerate(CASTLES):
        b, title, reg = theme[0], theme[1], theme[2]
        rnd = random.Random(5150 + ci * 97)
        # ---- the gatehouse on the surface (the frozen one by the snow kingdom)
        prefer = (132, 40) if b == 'e' else None
        spot = find_entrance(T, E, R, b, towns, taken, prefer)
        if spot is None:
            print('  NO SPOT for', title); continue
        _, ex, er = spot
        taken.append((ex, er))
        for yy in range(er - 15, er + 3):
            for xx in range(ex - 8, ex + 9): E[yy][xx] = ' '
        head.append(f'COBJ entrance {ex:g} {er + 1:g} biome={b} castle={ci} | {title}')
        head.append(f'SIGN {ex - 4} {er + 2} {title}. QUIEN ENTRA SOLO SALE CON LA CABEZA DE SU SEÑOR... O NO SALE.')
        E[er + 2][ex - 4] = 'S'
        # ---- the three floors
        floor_meta = []
        for f in range(NF):
            slot = ci * NF + f
            ox, oy = X0 + (slot % SLOTS_PER_ROW) * SLOT_W, Y0 + (slot // SLOTS_PER_ROW) * SLOT_H
            F, main = plan_floor(ci, f, theme, rnd)
            key_ids = {}
            for (kr, e, n) in F.keyrooms:                     # one key per lock, named in the order you find them
                key_ids[kr] = (f'ckey_{ci}_{f}_{n}', KEYS[3] if (f == NF - 1 and n == len(F.keyrooms) - 1) else KEYS[min(2, f + n)])
            furnish(F, main, ci, theme, rnd, key_ids)
            for (kr, e, n) in F.keyrooms:                     # its door: where the corridor of that main-path step enters the next room
                kid, kname = key_ids[kr]
                nxt = F.rooms[e[1]]
                cells = set(F.corr[e])
                for side, cs in nxt.doors:
                    if any(abs(cx - x) + abs(cy - y) <= 1 for (cx, cy) in cs for (x, y) in cells):
                        bx, by, wh = bar_args(side, cs); F.obj('door', bx, by, key=kid, name=kname.replace(' ', '_'), flag=f'cdoor_{ci}_{f}_{n}', **wh)
                        break
            # the secret wall: where the corridor of the secret room meets it
            for k, rm in F.rooms.items():
                if 'secret' in rm.tags:
                    for side, cs in rm.doors:
                        bx, by, wh = bar_args(side, cs); F.obj('secretwall', bx, by, id=f'csec_{ci}_{f}', **wh)
            # stairs: down in the start room (to the surface on floor 0), up in the goal room
            st = F.rooms[F.start]
            sx = st.cx
            F.obj('stairs', sx + .5, st.y0 - 0.1, dir='down')
            gid_down = f'Castle_{b}:D{f}'
            stairs = [(gid_down, sx, st.y0)]
            if f < NF - 1:
                gr = F.rooms[F.goal]
                ux = gr.cx
                F.obj('stairs', ux + .5, gr.y0 - 0.1, dir='up')
                stairs.append((f'Castle_{b}:U{f}', ux, gr.y0))
            floor_meta.append((ox, oy, stairs))
            # ---- stamp into the world
            for y in range(FH):
                for x in range(FW):
                    c = F.T[y][x]
                    T[oy + y][ox + x] = 'k' if c == '#' else 'p'
                    E[oy + y][ox + x] = F.ent.get((x, y), ' ')
                    R[oy + y][ox + x] = reg
            dk = [round(c * 0.66, 3) for c in theme[3]]                # 2026-12-05: dark castles - soot-black stone
            head.append(f'CFLOOR Castle_{b}_F{f} {ox} {oy} {FW} {FH} {dk[0]:g} {dk[1]:g} {dk[2]:g} {title} - {FLOOR_NAMES[f]}')
            for (kind, x, y, kw, text) in F.objs:
                kw = dict(kw)
                if kind in ('ambush', 'pit'):
                    kw['x1'] = kw['x1'] + ox; kw['y1'] = kw['y1'] + oy
                if kind in ('platform', 'saw'):
                    kw['bx'] = kw['bx'] + ox; kw['by'] = kw['by'] + oy
                if kind == 'lurker':
                    kw['spots'] = ';'.join(f'{float(a) + ox:g},{float(c) + oy:g}' for a, c in (s.split(',') for s in kw['spots'].split(';') if s))
                line = f'COBJ {kind} {x + ox:g} {y + oy:g} ' + ' '.join(f'{k}={v:g}' if isinstance(v, (int, float)) else f'{k}={v}' for k, v in kw.items())
                if text: line += ' | ' + text
                head.append(line.rstrip())
            for (typ, x, y, name) in F.enemies:
                head.append(f'ENEMY {typ} {x + ox} {y + oy} {name}'.rstrip())
            cat.append(f'CAVE Castle_{b}_F{f} {ox} {oy} {ox + FW - 1} {oy + FH - 1} {reg} {title} - {FLOOR_NAMES[f]}')
            print(f'  {title} / {FLOOR_NAMES[f]}: rooms {len(F.rooms)}, objects {len(F.objs)}, enemies {len(F.enemies)}, '
                  f'tags ' + ' '.join(sorted(t for rm in F.rooms.values() for t in rm.tags)))
        # ---- gates (unity units, y up): the gatehouse <-> the stairs of the entrance hall, and floor <-> floor
        def gate_at(ox, oy, sx, sy):
            cx, cy = ox + sx + 0.5, HT - (oy + sy) - 0.5 + 0.2
            return cx, cy, cy - 3.0
        gx, gy = ex + 0.5, HT - (er + 1) - 0.5 + 0.4
        ox, oy, st = floor_meta[0]
        _, sx, sy = st[0]
        cx, cy, ay = gate_at(ox, oy, sx, sy)
        cat.append(f'GATE World Castle_{b}:IN {gx:g} {gy:g} 1.6 1.0 {gx:g} {gy - 1.6:g} 0 -1 World Castle_{b}:D0')
        cat.append(f'GATE World Castle_{b}:D0 {cx:g} {cy:g} 2.4 1.2 {cx:g} {ay:g} 0 -1 World Castle_{b}:IN')
        for f in range(NF - 1):
            o1x, o1y, s1 = floor_meta[f]; o2x, o2y, s2 = floor_meta[f + 1]
            _, ux, uy = s1[1]; _, dx, dy = s2[0]
            ucx, ucy, uay = gate_at(o1x, o1y, ux, uy)
            dcx, dcy, day = gate_at(o2x, o2y, dx, dy)
            cat.append(f'GATE World Castle_{b}:U{f} {ucx:g} {ucy:g} 2.4 1.2 {ucx:g} {uay:g} 0 -1 World Castle_{b}:D{f + 1}')
            cat.append(f'GATE World Castle_{b}:D{f + 1} {dcx:g} {dcy:g} 2.4 1.2 {dcx:g} {day:g} 0 -1 World Castle_{b}:U{f}')
        names.append(f'REGIONNAME {reg} {title}')
        print(f'{title}: entrance at {ex},{er} (biome {b})')
    # ---- write
    out = head + ['TERRAIN'] + [''.join(r) for r in T] + ['ENTITIES'] + [''.join(r) for r in E] + ['REGIONS'] + [''.join(r) for r in R]
    out += [l for l in tail if not any(l.startswith(f'REGIONNAME {c[2]} ') for c in CASTLES)] + names
    open(os.path.join(LV, 'World2.txt'), 'w', encoding='utf-8', newline='\n').write('\n'.join(out) + '\n')
    maps = [l.replace(f'MAP World world {W_OLD} ', f'MAP World world {W_NEW} ') for l in maps]
    maps.append('# the ten castles (Tools/GameGen/castles.py)')
    open(os.path.join(LV, 'Maps.txt'), 'w', encoding='utf-8', newline='\n').write('\n'.join(maps + cat) + '\n')
    print('World2.txt', W_NEW, 'x', HT, '| Maps.txt +', len(cat), 'lines')


if __name__ == '__main__':
    main()
