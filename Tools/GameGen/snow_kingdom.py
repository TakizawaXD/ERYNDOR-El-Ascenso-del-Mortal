"""THE SNOW KINGDOM (2026-12-05): post-process of the merged World2.txt (run after merge_world.py).

  python Tools/GameGen/snow_kingdom.py G:/Juegos
  python Tools/ArtGen2/paint_world_tiles.py 0 0 1 0 2 0 3 0 0 1 1 1   (repaints the ground of the tiles it touched)

* The snow mountains of the Tierras Heladas de Valgrimm (entity marks 1 2 m ^ in region 'e') were solid lumps the
  player kept walking into. Each one becomes something wintry that never blocks: a frozen pond, a snowdrift or a
  cluster of ice crystals, with a few frosted shrubs, crystals and the odd snowman around it (new marks, see SNOW).
* FORTALEZA DE VALGRIMM: a walled town in the north-west of the snow, where the old road ends - outer walls with a
  south and an east gate, the queen's keep inside its own walls, a plaza with a bonfire, well and market, houses
  with interiors (inn, smithy, chapel, library, homes), guards and townsfolk. Its gates are joined to the roads.
  Maps.txt gets its TOWN line. Running it twice does nothing (it checks Maps.txt).
"""
import heapq, os, random, sys

ROOT = sys.argv[1] if len(sys.argv) > 1 else os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
LV = os.path.join(ROOT, 'Assets', 'Game', 'Levels')
TOWN_ID = 'City_Invernalia'
TITLE = 'FORTALEZA DE VALGRIMM'
SUB = 'EL REINO DEL NORTE'
X0, Y0, W, H = 104, 40, 56, 40          # world cells (x, row), top-left of the town
SURFACE_W = 720
BLOCK_T = set('wOcCLsk')
MOUNTAINS = set('12m^')
# new snow marks (GameBuilder.World Specs): flat or small, no collider
POND, DRIFT, CRYSTAL, SNOWMAN, SHRUB = '&', '%', '<', '>', '?'


def load():
    L = open(os.path.join(LV, 'World2.txt'), encoding='utf-8').read().splitlines()
    t0, e0, r0 = L.index('TERRAIN'), L.index('ENTITIES'), L.index('REGIONS')
    h = e0 - t0 - 1
    return L, t0, e0, r0, h


# ---------------------------------------------------------------------------------------------- the town layout
def town():
    T = [['n'] * W for _ in range(H)]
    E = [[' '] * W for _ in range(H)]
    signs, houses, npcs = [], [], []

    def pave(x0, y0, x1, y1, c='p'):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): T[y][x] = c

    def put(x, y, c):
        E[y][x] = c

    # outer walls (marks every second cell) with the south and east gates
    top, bot, lft, rgt = 2, 36, 2, 52
    for x in range(lft, rgt + 1, 2):
        put(x, top, '#')
        if x not in (26, 28): put(x, bot, '#')
    for y in range(top, bot + 1, 2):
        put(lft, y, '#')
        if y not in (20, 22): put(rgt, y, '#')
    put(24, bot, '0'); put(30, bot, '0'); put(rgt, 18, '0'); put(rgt, 24, '0')      # gate bastions
    # roads: the avenue from the south gate to the keep, the street to the east gate, the plaza
    pave(26, 14, 29, H - 1)
    pave(3, 20, W - 1, 22)
    pave(19, 16, 36, 26)
    # the queen's keep: its own walls, a paved yard, the hall, two towers
    for x in range(16, 41, 2):
        if x not in (26, 28): put(x, 14, '#')
    for y in range(4, 15, 2): put(16, y, '#'); put(40, y, '#')
    pave(17, 3, 39, 13)
    put(28, 9, '7'); houses.append((28, 9, 'cuartel'))                 # the royal hall
    put(20, 7, '9'); put(36, 7, '9')
    for x in (24, 32): put(x, 12, '|')
    put(37, 4, 'C')
    put(22, 11, SNOWMAN)
    # houses: inn, smithy, homes to the west; chapel, library, a home to the east
    for (x, y, c, tpl) in [(9, 8, '8', 'casa'), (9, 17, '6', 'herreria'), (9, 30, '7', 'posada'),
                           (46, 8, '7', 'capilla'), (46, 17, '7', 'biblioteca'), (46, 30, '8', 'casa')]:
        put(x, y, c); houses.append((x, y, tpl))
        pave(x - 1, y + 1, x + 1, y + 2)                                # the doorstep
        lane = 14 if x < 28 else 42                                     # a path to the lane of its side
        pave(min(x, lane), y + 2, max(x, lane), y + 2)
    pave(14, 5, 15, 34); pave(42, 5, 43, 34)                            # the west and east lanes
    # the plaza: bonfire, well, market stalls, a sign, lamps
    put(27, 19, 'F'); put(22, 17, '@'); put(21, 25, '$'); put(34, 25, '$')
    put(33, 17, 'S'); signs.append((33, 17, f'{TITLE}. LA REINA INGRID GUARDA EL NORTE DESDE SU TORREÓN. '
                                            'LA HOGUERA DE LA PLAZA ESTÁ SIEMPRE ENCENDIDA PARA LOS VIAJEROS.'))
    put(31, 34, 'S'); signs.append((31, 34, 'PUERTA DEL SUR DE VALGRIMM. CUIDADO CON LOS LOBOS BLANCOS: '
                                            'CAZAN EN MANADA CUANDO NIEVA.'))
    for y in (18, 27, 32): put(25, y, '|'); put(30, y, '|')
    for x in (12, 18, 38, 44): put(x, 23, '|')
    # winter gardens: snowy pines, frosted shrubs, crystals, snowmen (never on a road or next to a door)
    rnd = random.Random(31)
    def free(x, y, r=1):
        if not (3 <= x < rgt - 1 and 3 <= y < bot - 1): return False
        for j in range(-r, r + 1):
            for i in range(-r, r + 1):
                X, Y = x + i, y + j
                if E[Y][X] != ' ' or T[Y][X] == 'p': return False
        return True
    def near_house(x, y): return any(abs(x - hx) < 4 and -4 < y - hy < 4 for (hx, hy, _) in houses)
    for k in range(400):
        x, y = rnd.randrange(3, rgt - 1), rnd.randrange(3, bot - 1)
        if not free(x, y, 2) or near_house(x, y) or 16 <= x <= 40 and y <= 14: continue
        put(x, y, rnd.choice('II' + SHRUB + SHRUB + CRYSTAL))
    for (x, y) in [(23, 27), (33, 27), (14, 26), (42, 14)]:
        if free(x, y, 0): put(x, y, SNOWMAN)
    # pines outside the walls, so the fortress stands in a snowy wood
    for k in range(160):
        x, y = rnd.randrange(0, W), rnd.randrange(0, H)
        if (lft - 1 <= x <= rgt + 1 and top - 1 <= y <= bot + 1) or T[y][x] == 'p': continue
        if E[y][x] == ' ' and rnd.random() < 0.5: put(x, y, 'I')
    # townsfolk without a name (the named ones come from NpcDB, town City_Invernalia)
    npcs += [(25, 35, 'HeroCrusader', 'GUARDIA: ¡ALTO! ...UN CABALLERO DEL SUR. ADELANTE, LA PLAZA Y SU HOGUERA ESTÁN AL NORTE.'),
             (30, 35, 'HeroCrusader', 'GUARDIA: AQUÍ EL INVIERNO NO TERMINA NUNCA. SI VES UN MUÑECO DE NIEVE EN EL CAMINO... NO TE ACERQUES.'),
             (51, 19, 'HeroCrusader', 'GUARDIA: LA PUERTA DEL ESTE DA A LOS PICOS. EL COLOSO DE ESCARCHA DUERME MÁS ALLÁ.'),
             (26, 15, 'HeroSoldier', 'HERALDO: LA REINA INGRID RECIBE A LOS HÉROES EN SU SALÓN. NO HAGAS ESPERAR A SU MAJESTAD.'),
             (31, 24, 'HeroSwordswoman', 'NIÑA: ¿HAS VISTO A LOS PINGÜINOS DEL LAGO HELADO? ¡SE DESLIZAN SOBRE LA TRIPA!'),
             (36, 19, 'HeroSoldier', 'MERCADER: PIELES, CRISTAL DE ESCARCHA Y CARNE AHUMADA. EN EL NORTE SE PAGA BIEN UNA BUENA CAPA.')]
    return T, E, signs, houses, npcs


# ---------------------------------------------------------------------------------------------- the road to a gate
def connect(Tg, Eg, start, forbid, mat='_', max_cost=4000):
    """cheapest path from the cell outside a gate to a road of the overworld, carved 2 cells wide"""
    Hh, Ww = len(Tg), len(Tg[0])
    cost_of = {'w': 7, 'c': 5, 'C': 5, 'k': 6, 's': 6, 'L': 12, 'O': 60}
    dist, prev, pq, goal = {start: 0}, {}, [(0, start)], None
    while pq:
        d, (x, y) = heapq.heappop(pq)
        if d > dist.get((x, y), 1e9): continue
        if d > max_cost: break
        if (x, y) != start and Tg[y][x] in '_p=H' and not forbid(x, y) and d > 3: goal = (x, y); break
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x + dx, y + dy
            if not (2 <= nx < SURFACE_W - 2 and 2 <= ny < Hh - 2) or forbid(nx, ny): continue
            t = Tg[ny][nx]
            c = 0.4 if t in '_p=H' else cost_of.get(t, 1.0)
            if Eg[ny][nx] != ' ': c += 1.5
            nd = d + c
            if nd < dist.get((nx, ny), 1e9): dist[(nx, ny)] = nd; prev[(nx, ny)] = (x, y); heapq.heappush(pq, (nd, (nx, ny)))
    if goal is None: return 0
    path = [goal]
    while path[-1] != start: path.append(prev[path[-1]])
    path.reverse()
    for i, (x, y) in enumerate(path):
        nxt, prv = path[min(i + 1, len(path) - 1)], path[max(i - 1, 0)]
        horiz = abs(nxt[0] - prv[0]) >= abs(nxt[1] - prv[1])
        for (cx, cy) in ([(x, y), (x, y + 1)] if horiz else [(x, y), (x + 1, y)]):
            if forbid(cx, cy): continue
            t = Tg[cy][cx]
            if t in '_p=H': pass
            elif t in 'wO': Tg[cy][cx] = '=' if horiz else 'H'
            else: Tg[cy][cx] = mat
            for yy in range(cy - 1, cy + 2):
                for xx in range(cx - 1, cx + 2):
                    if Eg[yy][xx] not in ' X' and Eg[yy][xx] not in 'FCE$S@P': Eg[yy][xx] = ' '
    return len(path)


# ---------------------------------------------------------------------------------------------- the mountains
def melt_mountains(T, E, R, rows):
    rnd = random.Random(1205)
    n = 0
    def open_cell(x, y): return E[y][x] == ' ' and T[y][x] in 'n._' and T[y][x] not in BLOCK_T and T[y][x] != '_'
    for y in range(rows):
        for x in range(SURFACE_W):
            if E[y][x] not in MOUNTAINS or R[y][x] != 'e': continue
            r = rnd.random()
            E[y][x] = POND if r < 0.34 else DRIFT if r < 0.72 else CRYSTAL
            if T[y][x] in BLOCK_T: T[y][x] = 'n'
            for k in range(rnd.randint(1, 3)):                   # a few small wintry things around it
                X, Y = x + rnd.randint(-3, 3), y + rnd.randint(-2, 2)
                if not (0 <= Y < rows and 0 <= X < SURFACE_W) or R[Y][X] != 'e' or not open_cell(X, Y): continue
                q = rnd.random()
                E[Y][X] = SNOWMAN if q < 0.07 else CRYSTAL if q < 0.45 else SHRUB
            n += 1
    return n


def main():
    L, t0, e0, r0, h = load()
    maps_path = os.path.join(LV, 'Maps.txt')
    maps = open(maps_path, encoding='utf-8').read().splitlines()
    if any(l.startswith(f'TOWN {TOWN_ID} ') for l in maps):
        raise SystemExit(f'{TOWN_ID} is already in Maps.txt: nothing to do')
    T = [list(r) for r in L[t0 + 1:t0 + 1 + h]]
    E = [list(r) for r in L[e0 + 1:e0 + 1 + h]]
    R = [list(r) for r in L[r0 + 1:r0 + 1 + h]]
    for r in E:
        while len(r) < len(T[0]): r.append(' ')

    melted = melt_mountains(T, E, R, h)

    tT, tE, signs, houses, npcs = town()
    x1, y1 = X0 + W - 1, Y0 + H - 1
    for y in range(H):
        for x in range(W):
            T[Y0 + y][X0 + x] = tT[y][x]
            E[Y0 + y][X0 + x] = tE[y][x]
            R[Y0 + y][X0 + x] = 'e'
    inside = lambda x, y, m=0: X0 - m <= x <= x1 + m and Y0 - m <= y <= y1 + m
    # header lines: drop whatever stood where the town is now, add the town's own
    head = []
    for l in L[:t0]:
        p = l.split(' ')
        if p[0] in ('SIGN', 'HOUSE', 'NPC') and inside(int(p[1]), int(p[2])): continue
        if p[0] == 'ENEMY' and len(p) >= 4 and inside(int(p[2]), int(p[3]), 4): continue
        head.append(l)
    add = [f'SIGN {X0 + x} {Y0 + y} {t}' for (x, y, t) in signs]
    add += [f'HOUSE {X0 + x} {Y0 + y} {t}' for (x, y, t) in houses]
    add += [f'NPC {X0 + x} {Y0 + y} {c} {t}' for (x, y, c, t) in npcs]
    k = max((i for i, l in enumerate(head) if l.startswith(('SIGN ', 'HOUSE ', 'NPC '))), default=len(head) - 1) + 1
    head[k:k] = add

    # gates -> roads (south gate and east gate)
    forbid = lambda x, y: inside(x, y)
    roads = 0
    for start, cells in [((X0 + 27, y1 + 1), [(X0 + x, y1 + 1) for x in range(26, 30)]),
                         ((x1 + 1, Y0 + 21), [(x1 + 1, Y0 + y) for y in range(20, 23)])]:
        for (cx, cy) in cells:
            if T[cy][cx] not in 'wO=H': T[cy][cx] = '_'
            if E[cy][cx] != ' ': E[cy][cx] = ' '
        roads += connect(T, E, start, forbid)

    out = head + ['TERRAIN'] + [''.join(r) for r in T] + ['ENTITIES'] + [''.join(r) for r in E] + ['REGIONS'] + [''.join(r) for r in R]
    out += L[r0 + 1 + h:]
    with open(os.path.join(LV, 'World2.txt'), 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(out) + '\n')

    i = max(i for i, l in enumerate(maps) if l.startswith(('TOWN ', 'MERGED ')) and not l.startswith('MERGED Zone')) + 1
    maps.insert(i, f'TOWN {TOWN_ID} {X0} {Y0} {x1} {y1} {TITLE}|{SUB}')
    with open(maps_path, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(maps) + '\n')
    print(f'{TITLE} at {X0},{Y0} ({W}x{H}): {len(houses)} houses, {len(npcs)} townsfolk, roads {roads} cells; '
          f'{melted} snow mountains melted into ponds, drifts and crystals')


if __name__ == '__main__':
    main()
