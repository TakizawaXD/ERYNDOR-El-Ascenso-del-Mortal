"""Plano de los seis reinos (2026-12-26): ciudad amurallada, castillo (planta noble, planta alta, mazmorra) y el interior de cada edificio.
Escribe Resources/Reinos/<id>.txt, el suelo pintado por trozos y el arte; comprueba que se llega a TODO. python ciudad.py [carpeta de vistas]"""
import sys, os, random, math, io
from collections import deque
import numpy as np
from PIL import Image
import arte, jardin
from arte import STYLE, IDS, OUT, ramp, hx, C, DARK
W, H, CW, CH, CK = 232, 256, 122, 108, 32
FREE = set('.,:-=okmrdnjbgq'); SOLID = set('#wWTxXc')
# . campo  , plaza  : calle  - avenida  = puente  d tierra  j jardín  b muelle/tablas | interior: o madera k piedra m mármol r alfombra n escalinata q mazmorra g terraza
# w agua  # muralla vista de frente  T alto de muro  W pared interior  x nada  c abismo

NAMES = {
 'valtherion': dict(city='CIUDADELA REAL DE VALTHERION', castle='CASTILLO DEL LEÓN AZUL', dist=dict(noble='BARRIO DE LOS BLASONES', militar='CUARTEL DE LOS CABALLEROS', comercio='MERCADO DEL LEÓN', religioso='PLAZA DE LA CATEDRAL', cultura='CALLE DE LOS ESCRIBAS', vecinos='BARRIO DEL HORNO', puerto='RIBERA DEL REY')),
 'aurelith':   dict(city='CAPITAL DE AURELITH', castle='PALACIO DE LAS MIL VENTANAS', dist=dict(noble='TERRAZAS DE MARFIL', militar='GUARDIA DEL ALBA', comercio='GALERÍAS DE CRISTAL', religioso='JARDÍN DE LOS PRIMORDIALES', cultura='COLINA DE LAS ACADEMIAS', vecinos='PASEO DE LOS CEREZOS')),
 'noxheim':    dict(city='CIUDAD VIEJA DE NOXHEIM', castle='CASTILLO DE LA CENA ETERNA', dist=dict(noble='CALLE DE LOS VELOS', militar='CASA DE LAS LANZAS NEGRAS', comercio='MERCADO DE LAS VELAS', religioso='CATEDRAL SOMBRÍA', cultura='ARCHIVO DE LOS MUERTOS', vecinos='BARRIO DE LOS FAROLES')),
 'valgrimm':   dict(city='FORTALEZA REAL DE VALGRIMM', castle='GRAN SALÓN DE INVIERNO', dist=dict(noble='CASAS DE LOS JARLS', militar='PATIO DE LOS ESCUDOS', comercio='MERCADO DE LAS PIELES', religioso='TEMPLO DEL PRIMER HIELO', cultura='CASA DE LOS SKALDOS', vecinos='BARRIO DE LAS FORJAS')),
 'mirasol':    dict(city='GRAN MIRASOL', castle='PALACIO DEL SOL ALTO', dist=dict(noble='TERRAZAS DE LOS NARANJOS', militar='GUARDIA DE LA SOLANA', comercio='GRAN BAZAR', religioso='TEMPLO DEL MEDIODÍA', cultura='CASA DE LAS CUENTAS', vecinos='BARRIO DE LOS TOLDOS', puerto='MUELLE DE LAS ESPECIAS')),
 'ytzala':     dict(city='YTZALÁ LA ANTIGUA', castle='PIRÁMIDE DEL JAGUAR', dist=dict(noble='CASAS DE JADE', militar='CASA DE LOS JAGUARES', comercio='MERCADO DE LAS PLUMAS', religioso='PLAZA CEREMONIAL', cultura='CASA DE LOS NUDOS', vecinos='BARRIO DE LAS CEIBAS', puerto='EMBARCADERO VERDE')),
}
# plano de cada ciudad: castillo (x, y), plaza (centro, radio, forma), barrios (tipo, x, y, ancho, alto), agua
PLAN = {
 'valtherion': dict(castle=(44, 8), plaza=(61, 70, 11, 'o'), moat='w', d=[('noble', 6, 8, 30, 36), ('militar', 88, 8, 28, 36), ('religioso', 6, 52, 36, 20), ('comercio', 80, 52, 36, 20), ('vecinos', 6, 77, 44, 26), ('cultura', 73, 77, 43, 26)], water=None),
 'aurelith':   dict(castle=(44, 10), plaza=(61, 72, 12, 'o'), moat='w', d=[('cultura', 6, 8, 30, 38), ('noble', 88, 8, 28, 38), ('religioso', 82, 54, 34, 22), ('comercio', 6, 54, 36, 20), ('vecinos', 74, 80, 42, 23), ('militar', 6, 79, 42, 24)], water='canales'),
 'noxheim':    dict(castle=(74, 8), plaza=(40, 60, 9, 'c'), moat='c', d=[('religioso', 6, 8, 40, 22), ('noble', 6, 33, 28, 18), ('comercio', 6, 53, 24, 24), ('militar', 84, 53, 34, 25), ('vecinos', 6, 80, 42, 23), ('cultura', 72, 78, 44, 25)], water='grieta'),
 'valgrimm':   dict(castle=(44, 6), plaza=(61, 66, 10, 'c'), moat=None, d=[('militar', 6, 8, 30, 38), ('noble', 88, 8, 28, 36), ('vecinos', 6, 50, 38, 26), ('comercio', 79, 48, 37, 24), ('religioso', 6, 80, 42, 23), ('cultura', 74, 78, 42, 25)], water=None),
 'mirasol':    dict(castle=(8, 8), plaza=(74, 58, 15, 'c'), moat=None, d=[('noble', 58, 8, 56, 26), ('comercio', 95, 36, 20, 40), ('religioso', 6, 52, 42, 22), ('vecinos', 6, 77, 44, 26), ('militar', 51, 76, 19, 28)], water='puerto'),
 'ytzala':     dict(castle=(42, 22), plaza=(60, 76, 13, 'c'), moat='w', d=[('noble', 6, 8, 28, 34), ('militar', 86, 8, 30, 34), ('religioso', 6, 46, 34, 24), ('cultura', 86, 46, 30, 24), ('vecinos', 6, 74, 36, 28), ('comercio', 80, 74, 36, 28)], water='rio'),
}
SPECIAL = {'noble': ['mansion', 'mansion', 'mansion', 'mansion'], 'militar': ['cuartel', 'herreria', 'almacen', 'prision'], 'comercio': ['tienda', 'taberna', 'boticaria', 'almacen', 'casa2', 'casa1'], 'religioso': ['catedral', 'sanatorio', 'casa2'], 'cultura': ['academia', 'boticaria', 'casa2', 'casa3', 'mansion'], 'vecinos': ['posada', 'casa1', 'casa2', 'herreria', 'casa3', 'casa1', 'casa2', 'casa3', 'casa1', 'taberna']}
TITLES = dict(mansion='CASA NOBLE', cuartel='CUARTEL', herreria='HERRERÍA', almacen='ALMACÉN', prision='PRISIÓN', tienda='CASA DEL GREMIO', taberna='TABERNA', boticaria='BOTICA', catedral='CATEDRAL', sanatorio='CASA DE CURACIÓN', academia='ACADEMIA', posada='POSADA', casa1='CASA', casa2='CASA', casa3='CASA')
HOUSE_NAMES = {'valtherion': ['Montfer', 'Alcor', 'Rocablanca', 'Ferrán'], 'aurelith': ['Lúmine', 'Vael', 'Serafín', 'Orsay'], 'noxheim': ['Morvane', 'Crepús', 'Velmort', 'Sangral'], 'valgrimm': ['Hrafn', 'Stormvik', 'Bjarn', 'Ulfsen'], 'mirasol': ['Naranjal', 'Solano', 'Azafrán', 'Dorado'], 'ytzala': ['Ixtal', 'Kaan', 'Balam', 'Tzunun']}

class Plan:
    def __init__(s, rid):
        s.id = rid; s.g = [['x'] * W for _ in range(H)]; s.block = np.zeros((H, W), bool); s.out = []; s.rooms = []; s.need = []; s.rng = random.Random('plano' + rid); s.st = STYLE[rid]; s.art = arte.build(rid); s.art.update({f'arbol{k}': (c, 1) for k, c in enumerate(jardin.arboles(rid))}); s.art.update({k: (c, 1) for k, c in jardin.piezas(rid).items()}); s.used = np.zeros((H, W), bool); s.areas = []; s.links = []; s.sprites = []
    def fill(s, x, y, w, h, ch, only=None):
        for j in range(max(0, y), min(H, y + h)):
            for i in range(max(0, x), min(W, x + w)):
                if only is None or s.g[j][i] in only: s.g[j][i] = ch
    def solid(s, x, y, w=1, h=1): s.block[max(0, y):y + h, max(0, x):x + w] = True
    def ok(s, x, y): return 0 <= x < W and 0 <= y < H and s.g[y][x] in FREE and not s.block[y][x]
    def add(s, *a): s.out.append(' '.join(str(round(v, 2)) if isinstance(v, float) else str(v) for v in a))
    def art_(s, n, x, y, anim=False, order=0):
        """x, y: punto de apoyo en casillas (centro abajo)"""
        s.sprites.append((n, x, y, order)); s.add('ART', n, float(x), float(y), order)
    def prop(s, n, x, y, w=1, h=1, order=0):
        """mueble con base de w × h casillas cuya esquina sup. izq. es x, y"""
        s.art_(n, x + w / 2, y + h - .1, order=order); s.solid(x, y, w, h)
    def ex(s, n, x, y, w=1, h=1, solid=True): s.sprites.append((n, x + w / 2, y + h - .1, 0)); s.add('ART', n, float(x + w / 2), float(y + h - .1), 0); solid and s.solid(x, y, w, h)
    def light(s, x, y, r, a=.6): s.add('LIGHT', float(x), float(y), float(r), float(a))
    def post(s, kind, x, y, extra=''): s.add('POST', kind, float(x + .5), float(y + .85), extra) if extra else s.add('POST', kind, float(x + .5), float(y + .85)); s.need.append((kind, x, y))
    def use(s, kind, x, y, extra='-'): s.add('USE', kind, float(x), float(y), extra)

    # -------------------------------------------------------- ciudad
    def city(s):
        P = PLAN[s.id]; rng = s.rng; s.fill(0, 0, CW, CH, '.'); s.fill(0, 0, CW, 2, 'T'); s.fill(0, 2, CW, 3, '#'); s.fill(0, 0, 3, CH, 'T'); s.fill(CW - 3, 0, 3, CH, 'T'); s.fill(0, CH - 3, CW, 3, 'T'); px, py, pr, shape = P['plaza']; cx, cy = P['castle']; m = cx + 17
        s.fill(3, 5, CW - 6, CH - 8, '.')
        # agua y grietas antes que las calles: lo que las cruce será puente
        wat = P['water']
        if wat == 'canales':
            for x0, x1 in ((3, CW - 3),): s.fill(x0, 49, x1 - x0, 3, 'w')
            s.fill(51, 50, 3, 55, 'w'); s.fill(68, 50, 3, 55, 'w')
        if wat == 'grieta':
            for y in range(5, CH - 3): x = 54 + int(math.sin(y * .11) * 5); s.fill(x, y, 8, 1, 'c')
        if wat == 'rio':
            for x in range(3, CW - 3): y = 43 + int(math.sin(x * .07) * 2) if x < 40 or x > 80 else 45; s.fill(x, y, 1, 3, 'w')
        if wat == 'puerto': s.fill(96, 80, 23, 25, 'w'); s.fill(94, 78, 25, 3, 'b'); s.fill(100, 81, 3, 16, 'b'); s.fill(110, 81, 3, 16, 'b')
        # plaza
        for y in range(py - pr, py + pr + 1):
            for x in range(px - pr, px + pr + 1):
                if shape == 'c' or (x - px) ** 2 + (y - py) ** 2 <= (pr + .4) ** 2: s.g[y][x] = ','
        # avenida ceremonial: puerta sur -> plaza -> castillo
        gx = px if s.id != 'noxheim' else 40; s.gate = gx
        def road(x0, y0, x1, y1, w, ch):
            for y in range(min(y0, y1), max(y0, y1) + 1):
                for x in range(min(x0, x1), max(x0, x1) + 1):
                    for dy in range(w if y0 == y1 else 1):
                        for dx in range(w if x0 == x1 else 1):
                            xx, yy = x + dx - (w // 2 if x0 == x1 else 0), y + dy - (w // 2 if y0 == y1 else 0); t = s.g[yy][xx]
                            if t in 'T#': continue
                            s.g[yy][xx] = '=' if t in 'wc=' else ',' if t == ',' else '-' if '-' in (t, ch) else ch
        s.road = road; road(gx, py, gx, CH - 4, 7, '-'); s.fill(gx - 2, CH - 3, 5, 3, '-')
        fy = cy + 38                                   # línea de la puerta del castillo
        if m == px: road(m, fy - 2, m, py, 7, '-')
        else: road(m, fy - 2, m, fy + 6, 7, '-'); road(min(m, px), fy + 6, max(m, px), fy + 6, 7, '-'); road(px, min(fy + 6, py), px, py, 7, '-')
        road(5, py, CW - 6, py, 3, '-'); road(5, fy + 5, CW - 6, fy + 5, 3, '-'); [road(xx, fy + 5, xx, py, 3, '-') for xx in (P.get('lat') or (px - pr - 6, px + pr + 6))]; road(5, CH - 6, CW - 6, CH - 6, 2, '-')
        s.castle_outside(cx, cy, m, P['moat']); s.castillo = (cx, cy)
        s.add('ENTRY', float(gx + .5), float(CH - 6)); s.start = (gx, CH - 6); s.add('EXIT', float(gx + .5), float(CH - 2.6))
        s.ex('puerta', gx - 6, CH - 5, 13, 1, False); s.solid(gx - 6, CH - 5, 4, 1); s.solid(gx + 3, CH - 5, 4, 1); s.used[CH - 14:CH, gx - 8:gx + 9] = True
        # barrios
        bn = 0; s.builds = []
        for kind, x, y, w, h in P['d']: s.district(kind, x, y, w, h); s.areas.append((kind, x, y, w, h))
        got = [b[0] for b in s.builds]; miss = [k for q in P['d'] for k in set(SPECIAL[q[0]]) if k not in got]; miss and print(s.id, 'FALTAN', miss)
        s.areas.append(('castle', cx, cy, 34, 40)); s.areas.append(('plaza', px - pr, py - pr, 2 * pr + 1, 2 * pr + 1))
        # calles que unen cada barrio con la red
        s.join()
        s.plaza(px, py, pr); s.dress(P, gx, py)
        if wat == 'puerto':
            s.areas.append(('puerto', 94, 78, 25, 26)); s.add('ARTX', 'South/Structures/boat', 106.5, 93.0); s.add('ARTX', 'South/Structures/boat', 116.0, 89.0); [s.post('marinero', x, y) for x, y in ((101, 90), (111, 86), (104, 79))]
            for x, y in ((95, 78), (97, 78), (117, 79), (100, 96)): s.add('ARTX', 'Homestead/mueble_crate' if x % 2 else 'Homestead/mueble_barrel', x + .5, y + .9); s.solid(x, y)
        elif wat in ('rio', 'canales') or s.id == 'valtherion': s.add('NOTE', wat or '-')
    def castle_outside(s, cx, cy, m, moat):
        """recinto real de 34 × 40: foso, muralla interior, patio con jardines, cuadras y castillo"""
        s.used[cy - 3:cy + 41, cx - 4:cx + 38] = True
        if moat:
            s.fill(cx - 4, max(5, cy - 3), 42, 43 - max(0, 5 - cy + 3), moat, only='.,:-=')
            s.fill(m - 3, cy + 38, 7, 3, '=')
        s.fill(cx, cy, 34, 38, 'T'); s.fill(cx + 1, cy + 1, 32, 34, 'j'); s.fill(cx, cy + 35, 34, 3, '#'); s.fill(m - 2, cy + 34, 5, 5, '-'); s.fill(m - 2, cy + 38, 5, 3, '=' if moat else '-')
        if cy > 6: s.fill(cx, cy, 34, 1, 'T')
        # patio
        s.fill(m - 3, cy + 20, 7, 15, '-'); s.fill(cx + 2, cy + 20, 30, 4, ','); s.fill(m - 6, cy + 25, 13, 7, ',')
        s.ex('castillo', m - 14, cy + 15, 29, 4, False); s.solid(m - 15, cy + 1, 31, 19); s.g[cy + 19][m] = '-'; s.g[cy + 20][m] = '-'
        s.add('CASTLE', float(m + .5), float(cy + 19.9)); s.castledoor = (m, cy + 20)
        s.ex('puerta_real', m - 5, cy + 37, 11, 1, False); s.solid(m - 5, cy + 37, 3, 1); s.solid(m + 3, cy + 37, 3, 1); s.solid(m - 5, cy + 34, 3, 3); s.solid(m + 3, cy + 34, 3, 3)
        for k, dx in enumerate((-7, 7)):
            s.prop(f'estatua{k}', m + dx - (dx > 0) * 0, cy + 26, 1, 1)
            s.prop('fuente', m + (-14 if k == 0 else 10), cy + 26, 5, 3) if s.id in ('aurelith', 'mirasol', 'valtherion') and k == 0 or s.id == 'aurelith' else None
        for i in range(4): x = cx + 3 + i * 9 + (i > 1); s.prop('bandera', x, cy + 21 if False else cy + 24, 1, 1) if abs(x - m) > 3 else None
        # cuadras a la derecha
        sx = cx + 25; s.fill(sx, cy + 27, 7, 6, 'd'); [s.add('HORSE', float(sx + 1.6 + i * 2.6), float(cy + 29.4 + (i % 2) * 1.4)) for i in range(2)]; s.add('ARTX', 'Homestead/mueble_hay', sx + 5.5, cy + 32.6); s.solid(sx + 5, cy + 32); s.post('mozo', sx + 3, cy + 31)
        for i in range(3 if s.id not in ('noxheim', 'valgrimm') else 0): s.prop('parterre', cx + 3 + i * 3, cy + 31, 2, 1); s.prop('parterre', cx + 3 + i * 3, cy + 25 + 0, 2, 1) if s.id != 'valgrimm' and not s.block[cy + 25][cx + 3 + i * 3:cx + 5 + i * 3].any() else None
        for dx in (-4, 4): s.post('guardia', m + dx, cy + 21); s.post('guardia', m + dx, cy + 33)
        for dx in (-3, 3): s.prop('brasero', m + dx, cy + 20, 1, 1); s.light(m + dx + .5, cy + 19.8, 3.4)
        s.post('jardinero', cx + 6, cy + 29); s.post('noble', m - 5, cy + 27); s.post('patrulla', cx + 4, cy + 22, f'{cx + 29},{cy + 22}')
    def district(s, kind, x, y, w, h):
        """filas de edificios mirando al sur, cada una con su calle"""
        rng = s.rng; rows = []; todo = list(SPECIAL[kind]); fillers = ['casa1', 'casa2', 'casa3'] if kind != 'noble' else ['mansion', 'casa2']; j = y
        pave = {'noble': ',', 'religioso': ',', 'militar': 'd' if s.id != 'aurelith' else ',', 'comercio': ':', 'cultura': ':', 'vecinos': ':'}[kind]
        first = True
        while True:
            # altura de la fila según el edificio más alto que toque
            row = []; xx = x + 1; tall = 0; tries = 0
            while tries < 8:
                k = todo[0] if todo else rng.choice(fillers); a = s.art[k][0]; bw = math.ceil(a.w / 16); hh = a.h / 16
                if xx + bw > x + w - 1:
                    if todo and len(todo) > 1: todo.append(todo.pop(0)); tries += 1; continue
                    break
                dep = 3 if hh < 7 else 4; row.append((k, xx, bw, hh, dep)); tall = max(tall, hh); xx += bw + rng.choice((1, 1, 2)); todo and todo.pop(0); tries = 0
            if not row: break
            base = j + max(5, math.ceil(tall * .82)) if first else j + max(5, math.ceil(tall) - 1)
            if base + 3 > y + h: break
            extra = max(0, (x + w - 1 - xx) // max(1, len(row)))
            for q, (k, bx, bw, hh, dep) in enumerate(row):
                bx += extra * q + extra // 2
                if s.used[base - dep:base + 1, bx:bx + bw].any() or any(s.g[yy][xz] in 'wcT#-,=b' for yy in range(base - dep, base) for xz in range(bx, bx + bw)):
                    if k in SPECIAL[kind] and k not in ('casa1', 'casa2', 'casa3'): todo.insert(0, k)
                    continue
                a = s.art[k][0]; s.art_(k, bx + bw / 2, base); s.solid(bx, base - dep, bw, dep); s.used[base - dep:base + 1, bx:bx + bw] = True
                dx = s.door_x(k, a); door = (int(bx + bw / 2 - a.w / 32 + dx / 16), base); s.builds.append((k, bx, base, door, kind, a))
            lane = 3; s.fill(x, base, w, lane, pave, only='.'); s.fill(x, base, w, lane, '=', only='wc') ; s.fill(x + w // 2 - 1, y, 0, 0, pave); rows.append(base); first = False; j = base + lane
        # pasaje vertical a un lado que une las filas
        if rows: s.fill(x - 1 if x > 6 else x, rows[0], 2, rows[-1] - rows[0] + 3, pave, only='.'); s.fill(x + w - 1, rows[0], 2, rows[-1] - rows[0] + 3, pave, only='.')
        s.rows = getattr(s, 'rows', []); s.rows += [(x, r, w, pave) for r in rows]
        if kind == 'militar' and rows:       # patio de entrenamiento
            yy = rows[-1] + 3; hh = y + h - yy
            if hh >= 5: s.fill(x + 2, yy, w - 4, hh, 'd', only='.'); [s.add('ARTX', 'Homestead/mueble_dummy', x + 6 + i * 5 + .5, yy + 2.9) or s.solid(x + 6 + i * 5, yy + 2) for i in range(min(4, (w - 8) // 5))]; [s.post('soldado', x + 6 + i * 5, yy + 3) for i in range(min(4, (w - 8) // 5))]; s.post('instructor', x + w - 5, yy + 3); s.used[yy:yy + hh, x + 2:x + w - 2] = True
            else: [s.post('soldado', x + 4 + i * 4, rows[-1] + 1) for i in range(3)]; s.post('instructor', x + w - 4, rows[-1] + 1)
        P = {'comercio': ['mercader', 'mercader', 'vecino', 'vecino', 'musico'], 'noble': ['noble', 'noble', 'criado'], 'religioso': ['sacerdote', 'sacerdote', 'vecino'], 'cultura': ['sabio', 'sabio', 'alumno'], 'vecinos': ['vecino', 'vecino', 'nino', 'nino', 'campesino'], 'militar': ['guardia']}[kind]
        for p in P:
            if rows: r = rng.choice(rows); s.post(p, rng.randrange(x + 3, x + w - 3), r + 1)
        if rows: s.prop('letrero', x + w // 2, rows[0] + 3 if s.g[min(H - 1, rows[0] + 3)][x + w // 2] in '.d' and not s.block[rows[0] + 3][x + w // 2] else rows[0], 1, 1) if not s.block[rows[0]][x + w // 2] else None; s.add('SIGN', float(x + w // 2 + .5), float(rows[0] + 1), NAMES[s.id]['dist'][kind])
    def door_x(s, k, a):
        """columna (px) de la puerta: la zona de madera oscura de abajo"""
        n = arte.HOUSES[s.id].get(k); return {'house_smithy': 26, 'house_library': 46, 'townhouse': 30, 'townhouse_b': 30, 'adobe_b': 38, 'adobe': 27, 'farmhouse': 38, 'farmhouse_b': 38, 'house_inn': 43}.get(n, a.w // 2)
    def join(s):
        """inunda desde la entrada y abre calle a todo lo que haya quedado suelto"""
        for _ in range(60):
            seen = s.flood(); lost = [(d[0], d[1]) for *_, d, _k, _a in s.builds if not seen[d[1]][d[0]]]
            if not lost: break
            # BFS desde el edificio suelto, por campo abierto, hasta lo alcanzado
            sx, sy = lost[0]; q = deque([(sx, sy)]); prev = {(sx, sy): None}; end = None
            while q:
                x, y = q.popleft()
                if seen[y][x]: end = (x, y); break
                for dx, dy in ((0, 1), (1, 0), (-1, 0), (0, -1)):
                    n = (x + dx, y + dy)
                    if n in prev or not (3 < n[0] < CW - 5 and 5 < n[1] < CH - 4) or s.block[n[1]][n[0]] or s.block[n[1]][n[0] + 1] or s.g[n[1]][n[0]] in 'T#' or s.used[n[1]][n[0]] and s.g[n[1]][n[0]] in 'wc': continue
                    prev[n] = (x, y); q.append(n)
            if end is None: raise SystemExit(f'{s.id}: edificio aislado {lost[0]}')
            while end:
                x, y = end
                for dy in (0, 1):
                    for dx in (0, 1, 2):
                        if not s.block[y + dy][x + dx]:
                            t = s.g[y + dy][x + dx]; s.g[y + dy][x + dx] = '=' if t in 'wc' else ':' if t == '.' else t
                end = prev[end]
        # y cada calle suelta con la red de calles (que no haya que pisar campo): une filas con la avenida
        for x, r, w, pv in s.rows:
            sx = next((i for i in range(x + 1, x + w - 1) if s.ok(i, r + 1)), None)
            if sx is None: continue
            q = deque([(sx, r + 1)]); prev = {(sx, r + 1): None}; end = None
            while q:
                a, b = q.popleft()
                if s.g[b][a] in '-,' and not (x <= a < x + w and s.g[b][a] == pv): end = (a, b); break
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    n = (a + dx, b + dy)
                    if n in prev or not (3 < n[0] < CW - 4 and 5 < n[1] < CH - 4) or not s.ok(*n): continue
                    prev[n] = (a, b); q.append(n)
            while end:
                a, b = end
                for dy in (0, 1):
                    for dx in (0, 1):
                        if s.g[b + dy][a + dx] == '.' and not s.block[b + dy][a + dx]: s.g[b + dy][a + dx] = ':'
                end = prev[end]
    def flood(s, start=None):
        seen = np.zeros((H, W), bool); st = start or s.start; q = deque([st]); seen[st[1]][st[0]] = True
        while q:
            x, y = q.popleft()
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                a, b = x + dx, y + dy
                if s.ok(a, b) and not seen[b][a]: seen[b][a] = True; q.append((a, b))
        return seen
    def clear(s, x, y, w=1, h=1): return not s.block[y:y + h, x:x + w].any() and not s.used[y:y + h, x:x + w].any()
    def plaza(s, px, py, pr):
        r = pr - 2; f = 'fuente' if s.id not in ('valgrimm', 'ytzala', 'noxheim') else None
        if f: s.prop('fuente', px - 2, py - 1, 5, 3)
        else: s.prop('estatua0', px, py, 1, 1); [s.prop('brasero', px + dx, py + dy, 1, 1) or s.light(px + dx + .5, py + dy, 3.6) for dx in (-3, 3) for dy in (-2, 2)]
        s.add('PLAZA', float(px + .5), float(py + 3), pr)
        for i, (dx, dy) in enumerate(((-r + 1, -r + 3), (r - 3, -r + 3), (-r + 1, r - 4), (r - 3, r - 4))): s.prop(f'puesto{i}', px + dx, py + dy, 3, 1); s.use('tienda', px + dx + 1.5, py + dy + 1, ['general', 'exotic', 'general', 'healer'][i]); s.post('vendedor', px + dx + 1, py + dy + 1)
        for dx in (-r, r): s.prop('bandera', px + dx, py - 1, 1, 1); s.prop('farola', px + dx, py + 2, 1, 1); s.light(px + dx + .5, py + .4, 4)
        s.prop('campana', px + 6 if pr > 9 else px + 5, py - pr + 1, 2, 1); s.use('tablon', px - 5, py - pr + 2); s.add('ARTX', 'Homestead/tablon', px - 5.0, py - pr + 1.95); s.solid(px - 6, py - pr + 1, 2, 1)
        for k in ('vecino', 'vecino', 'mercader', 'musico', 'nino', 'nino', 'mensajero', 'viajero', 'noble'): s.post(k, px + s.rng.randrange(-r + 1, r), py + s.rng.choice((-3, 3, 4, 5)))
        for dx in (-2, 2): s.post('guardia', px + dx * 2, py + pr - 1)
        for i, k in enumerate(('banco', 'banco')): s.prop(k, px - 5 + i * 8, py + 5 if pr > 9 else py + 4, 3, 1)
    def dress(s, P, gx, py):
        """árboles, farolas y flores: nunca encima de una calle"""
        rng = s.rng
        # el reparto antiguo sólo gasta los dados: así los interiores salen idénticos a los de siempre (2026-12-26)
        used, block = s.used.copy(), s.block.copy(); keep = len(s.out), len(s.sprites)
        for y in range(8, CH - 5):
            for x in range(4, CW - 5):
                if s.g[y][x] != '.' or not s.clear(x, y): continue
                near = any(s.g[y + dy][x + dx] in ':-,' for dx in (-1, 1) for dy in (0,)); r = rng.random()
                if near and (x * 3 + y) % 9 == 0 and r < .8: s.prop('farola', x, y); s.light(x + .5, y - 1.7, 4.2); s.used[y - 1:y + 3, x - 2:x + 3] = True
                elif r < (.03 if near else .022) and not any(s.g[y + 1][x + dx] in ':-,' for dx in (0,)): s.prop(f'arbol{rng.randrange(2)}', x, y); s.used[y - 1:y + 2, x - 2:x + 3] = True
                elif r < .045 and s.clear(x, y, 2, 1) and s.g[y][x + 1] == '.' and s.id != 'noxheim': s.prop('parterre', x, y, 2, 1); s.used[y:y + 2, x:x + 3] = True
        for i, y in enumerate(range(py + 14, CH - 14, 5)):
            for dx in (-5, 5):
                if s.g[y][gx + dx] == '.' and s.clear(gx + dx, y): s.prop(f'estatua{i % 3}' if i % 2 else 'bandera', gx + dx, y)
        s.used, s.block = used, block; del s.out[keep[0]:]; del s.sprites[keep[1]:]
        for dx in (-4, 4): s.post('guardia', gx + dx, CH - 8)
        for i in range(3): s.post('viajero', gx + rng.randrange(-3, 4), CH - 12 - i * 3)
        s.add('CART', float(gx + 2.5), float(CH - 14)); s.post('patrulla', gx, CH - 16, f'{gx},{py + 13}'); s.verde = jardin.Verde(s, CW, CH, py); s.verde.todo(gx, P['plaza'][:3])

    # -------------------------------------------------------- interiores
    def room(s, x, y, w, h, floor, wall='W'):
        """sala de w × h de suelo, pared de 2 al norte y marco"""
        s.fill(x - 1, y - 3, w + 2, h + 4, 'T'); s.fill(x, y - 2, w, 2, wall); s.fill(x, y, w, h, floor)
    def carpet(s, x, y, w, h): s.fill(x, y, w, h, 'r', only='okmq')
    def ext(s, n, x, y, w=1, h=1, solid=True): s.add('ARTX', n, float(x + w / 2), float(y + h - .1)); solid and s.solid(x, y, w, h); s.sprites.append(('@' + n, x + w / 2, y + h - .1, 0))
    def houses(s):
        x = 2; y = CH + 6; rowh = 0; s.homes = 0; nob = 0
        order = {'catedral': 15, 'academia': 13, 'cuartel': 11, 'posada': 11, 'mansion': 11, 'prision': 10, 'taberna': 10, 'tienda': 9, 'sanatorio': 9}
        for i, (k, bx, base, door, dist, a) in sorted(enumerate(s.builds), key=lambda q: -order.get(q[1][0], 8)):
            big = {'catedral': (18, 15), 'academia': (20, 13), 'cuartel': (18, 11), 'prision': (15, 10), 'posada': (18, 11), 'taberna': (15, 10), 'mansion': (17, 11), 'tienda': (14, 9), 'almacen': (13, 8), 'herreria': (12, 8), 'sanatorio': (14, 9), 'boticaria': (11, 8)}.get(k, (11 + i % 3, 8))
            w, h = big
            if x + w + 3 > (W - 1 if y > 146 else 126): x = 2; y += rowh + 6; rowh = 0
            if y + h + 3 > H: raise SystemExit(f'{s.id}: no caben las casas ({i}/{len(s.builds)})')
            title = TITLES[k]
            if k == 'mansion': title = 'CASA ' + HOUSE_NAMES[s.id][nob % 4].upper(); nob += 1
            s.house(f'h{i}', k, x + 1, y, w, h, title, door, dist); x += w + 3; rowh = max(rowh, h)
    def house(s, rid, k, x, y, w, h, title, door, dist):
        rng = random.Random(s.id + rid); fl = {'catedral': 'm', 'academia': 'm', 'cuartel': 'k', 'prision': 'q', 'herreria': 'k', 'sanatorio': 'm', 'mansion': 'm' if s.id in ('aurelith', 'noxheim') else 'o'}.get(k, 'o'); s.room(x, y, w, h, fl); ex = x + w // 2; M = 'Homestead/mueble_'
        s.fill(ex, y + h, 1, 1, 'n'); s.need.append(('entrada', ex, y + h - 1)); s.add('ROOM', rid, x - 1, y - 3, x + w, y + h, float(ex + .5), float(y + h - .6), k, float(door[0] + .5), float(door[1] + .9), title); s.need.append(('puerta ' + title, *door)); s.links.append((door, (ex, y + h - 1)))
        def wall(n, i, wd=1): s.ext(n, x + i, y, wd, 1)
        def pic(n, i): s.add('ARTX', n, float(x + i + .5), float(y - .35))
        s.light(ex + .5, y + h / 2, max(w, h) * .55, .5)
        def partition(px, dy):  # tabique con hueco
            s.fill(x + px, y - 2, 1, h + 2, 'T'); s.fill(x + px, y + dy, 1, 2, fl)
        if k.startswith('casa') or k == 'mansion':
            v = int(rid[1:]); flip = v % 2 == 1; big = k == 'mansion'; pw = rng.choice((3, 4)) if not big else rng.choice((5, 6)); px = w - pw - 1; X = lambda i, wd=1: x + i if not flip else x + w - i - wd
            put = lambda n, i, j, wd=1, dp=1: s.ext(n if n.startswith('C') else M + n, X(i, wd), y + j, wd, dp); own = lambda n, i, j, wd=1: s.prop(n, X(i, wd), y + j, wd, 1); pdy = 3 + (h > 9); s.fill(X(px), y - 2, 1, h + 2, 'T'); s.fill(X(px), y + pdy, 1, 2, fl)
            if not big and v % 5 == 2: s.fill(X(px + 1, pw), y, pw, h, 'k')
            if v % 3: s.carpet(X(px // 2 - 2, 5), y + h - 5, 5, 3)
            else: s.add('ARTX', 'Homestead/alfombra_' + ('azul' if v % 2 else 'roja'), float(X(px // 2 - 1, 3) + 1.5), float(y + h - 2.4), -55)
            fx = rng.choice((0, 1, px - 4)); put('fireplace_anim_40x46', fx, 0, 3); s.light(X(fx, 3) + 1.5, y + .5, 4.6, .8); used = set(range(fx, fx + 3))
            def free(n, wd):
                for i in range(px - wd + 1):
                    if not used & set(range(i, i + wd)): used.update(range(i, i + wd)); put(n, i, 0, wd); return
            for n, wd in rng.sample([('cupboard', 2), ('bookshelf', 2), ('stove', 2), ('barrel', 1), ('plant', 1), ('sacks', 2), ('crate', 1), ('globe', 1)], 4 if big else 3): free(n, wd)
            put('bed_double' if big else 'bed_single', px + pw - (2 if big else 1) + 1, 0, 2 if big else 1, 2); put('nightstand', px + 1, 0); put('wardrobe', px + pw - 1, h - 1, 2)
            t = rng.choice(('table_long', 'table_round')); ty = 3 if v % 2 else 4; tx = rng.choice((1, 2)); tw = 3 if t == 'table_long' else 2; put(t, tx, ty, tw); put('chair' if tw == 3 else 'stool', tx + tw, ty); put('chair' if tw == 3 else 'stool', tx - 1, ty) if tx else None
            s.add('ARTX', M + 'window_22x20' if False else M + 'painting', float(X(min(px - 2, fx + 4)) + .5), float(y - .4)); put('plant', 0, h - 1); [put(n, 1 + q, h - 1) for q, n in enumerate(rng.sample(['barrel', 'crate', 'hay', 'kegs'], 1))]
            if big: own('escudo', px - 1, 0) if px - 1 not in used else None; put('CastleDecor/castle_armor', px - 1, h - 1); own('escritorio', px + 2, h - 4, 3) if pw > 5 else None; s.post('cabeza', ex, y + 5, title.split(' ')[1]); s.post('criado_casa', X(3), y + 6); s.ext('Living/cofre', X(px + 1), y + h - 1); s.use('cofre', X(px + 1) + .5, y + h - .1)
            else:
                s.post(['madre', 'artesano', 'abuelo', 'vecino_casa'][v % 4], X(4), y + 5)
                if dist == 'vecinos' and s.homes < 2: s.homes += 1; s.add('HOME', rid, float(door[0] + 1.6), float(door[1] + .95), 380 * s.homes + 220); s.use('cama', X(px + pw) + .5, y + 1.9, rid); s.use('baul', X(1) + .5, y + h - .1, rid)
        elif k == 'posada':
            wall(M + 'counter', 1, 4); s.post('posadero', x + 2, y + 1) if False else s.post('posadero', x + 5, y + 1); wall(M + 'kegs', 6, 2); partition(w - 7, 3); 
            for i in range(3): wall(M + 'bed_single', w - 6 + i * 2); s.solid(x + w - 6 + i * 2, y, 1, 2)
            s.use('alquiler', x + w - 5.5, y + 1.9); s.use('alquiler', x + w - 3.5, y + 1.9); [s.ext(M + 'table_round', x + 1 + i * 4, y + 5, 2, 1) or s.ext(M + 'stool', x + 3 + i * 4, y + 5) for i in range(2)]; s.post('viajero_dentro', x + 4, y + 7); s.post('tabernero', x + 7, y + 7); s.ext(M + 'fireplace_anim_40x46', x + w - 5, y + h - 1, 3, 1); s.light(x + w - 3.5, y + h - 1.5, 4, .8)
        elif k == 'taberna':
            wall(M + 'counter', 1, 4); wall(M + 'kegs', 6, 2); wall(M + 'fireplace_anim_40x46', 9, 3); s.light(x + 10.5, y + .5, 5, .8); s.post('tabernero', x + 5, y + 1); [s.ext(M + 'table_round', x + 1 + i * 5, y + 4 + (i % 2) * 2, 2, 1) or s.ext(M + 'stool', x + 3 + i * 5, y + 4 + (i % 2) * 2) for i in range(3)]; s.post('musico', x + w - 2, y + 3); s.post('bebedor', x + 4, y + 7); s.post('soplon', x + w - 2, y + h - 2)
        elif k == 'herreria':
            s.ext('@forja', x + 1, y, 3, 1); s.light(x + 2.5, y + .5, 4.6, .9); s.ext('@yunque', x + 5, y + 3, 1, 1); s.use('yunque', x + 5.5, y + 3.9); wall(M + 'weapon_rack', 6, 2); wall(M + 'armor_stand', 9); s.ext(M + 'barrel', x, y + h - 1); s.ext(M + 'crate', x + w - 1, y + h - 1); s.post('herrero', x + 6, y + 3)
        elif k == 'boticaria':
            wall(M + 'counter', 1, 4); wall(M + 'bookshelf', 6, 2); s.ext(M + 'cauldron_anim_22x22', x + 8, y + 3); s.light(x + 8.5, y + 3, 3, .5); s.ext(M + 'plant', x, y + h - 1); s.ext(M + 'plant', x + w - 1, y + h - 1); s.post('boticario', x + 5, y + 1)
        elif k == 'sanatorio':
            for i in range(4): wall(M + 'bed_single', 1 + i * 3); s.solid(x + 1 + i * 3, y, 1, 2); wall(M + 'nightstand', 2 + i * 3)
            s.post('curandera', x + 4, y + 4); s.post('enfermo', x + 8, y + 5); s.ext(M + 'table_long', x + 1, y + 6, 3, 1); s.ext(M + 'plant', x + w - 1, y + h - 1); s.use('curar', x + 4.5, y + 4.9)
        elif k == 'tienda':
            wall(M + 'counter', 1, 4); wall(M + 'cupboard', 6, 2); wall(M + 'bookshelf', 9, 2); s.post('gremio', x + 5, y + 1); s.ext(M + 'sacks', x, y + h - 1, 2, 1); s.ext(M + 'crate', x + w - 1, y + h - 1); s.ext(M + 'crate', x + w - 2, y + h - 1); s.carpet(ex - 2, y + 3, 5, 4); s.ext(M + 'globe', x + w - 2, y + 3)
        elif k == 'almacen':
            for i in range(0, w - 2, 2): wall(M + ('crate' if i % 4 else 'barrel'), i); s.ext(M + ('sacks' if i % 4 else 'crate'), x + i, y + 3) if abs(x + i - ex) > 1 else None
            s.ext(M + 'hay', x + w - 2, y + h - 1, 2, 1); s.post('mozo', ex + 1, y + 5); s.use('cofre', x + 1.5, y + h - .1); s.solid(x + 1, y + h - 1)
        elif k == 'prision':
            for i in range(4): cx_ = x + i * 4; s.fill(cx_ + 3, y - 2, 1, 5, 'T') if i < 3 else None; [s.prop('reja', cx_ + q, y + 3, 1, 1) for q in (0, 2) if cx_ + q < x + w]; s.ext(M + 'bunk', cx_, y)
            for i in range(3): s.solid(x + i * 4 + 1, y + 3) if i != 1 else None; s.prop('reja', x + i * 4 + 1, y + 3) if i != 1 else None
            s.post('preso', x + 5, y + 1); s.post('carcelero', x + 9, y + 6); s.ext(M + 'table_round', x + 1, y + 7, 2, 1); s.light(x + 7, y + 6, 6, .6)
        elif k == 'cuartel':
            [wall(M + 'bunk', 1 + i * 2) for i in range(4)]; wall(M + 'weapon_rack', 10, 2); wall(M + 'armor_stand', 13); wall(M + 'armor_stand', 15); s.prop('mesa_mapa', x + 6, y + 5, 5, 2); s.post('capitan', x + 12, y + 5); s.post('soldado', x + 3, y + 4); s.post('soldado', x + 4, y + 8); s.use('alistarse', x + 12.5, y + 5.9); s.ext(M + 'dummy', x + w - 1, y + h - 1)
        elif k == 'academia':
            [wall(M + 'bookshelf', i, 2) for i in (0, 3, 6, 12, 15, 18)]; s.prop('orbe', x + 9, y, 2, 1); s.light(x + 10, y + .5, 3.5, .8); [s.prop('escritorio', x + 3 + i * 6, y + 5, 3, 1) for i in range(3)]; s.ext(M + 'globe', x, y + h - 1); s.ext(M + 'lectern', ex, y + 3); s.post('maestro', ex + 1, y + 3); [s.post('alumno', x + 4 + i * 6, y + 7) for i in range(2)]; s.use('estudiar', ex + .5, y + 3.9)
        elif k == 'catedral':
            s.carpet(ex - 1, y + 2, 3, h - 2); s.add('ART', 'vidriera', float(ex - 3.5), float(y - .2), -40); s.add('ART', 'vidriera', float(ex + 4.5), float(y - .2), -40); s.ext(M + 'stained', ex, y - 2, 1, 1, False); s.ext('@altar', ex - 1, y, 3, 1); [s.prop('columna', x + 1 + (w - 3) * a, y + 4 + b * 7) for a in (0, 1) for b in range(2)]
            [s.ext(M + 'pew', ex - 6 if a == 0 else ex + 3, y + 5 + b * 3, 4, 1) for a in (0, 1) for b in range(3)]; [s.ext(M + 'candle_anim_10x24', ex + dx, y + 1) or s.light(ex + dx + .5, y + .6, 3.6, .7) for dx in (-3, 3)]; s.post('sumo', ex, y + 2); s.post('sacerdote', ex - 2, y + 4); s.use('rezar', ex + .5, y + 1.9)
    # -------------------------------------------------------- castillo por dentro
    def inside(s):
        st = s.st; fl = {'valtherion': 'm', 'aurelith': 'm', 'noxheim': 'm', 'valgrimm': 'o', 'mirasol': 'm', 'ytzala': 'k'}[s.id]; M = 'Homestead/mueble_'; X, Y = 130, 4; mir = s.id in ('aurelith', 'valgrimm', 'ytzala')
        # planta noble: 96 × 62. centro: trono arriba (30×26) y vestíbulo abajo (30×12); alas con pasillo de 3
        s.fill(X - 1, Y - 3, 98, 66, 'T'); tx, tw = X + 33, 30; th = 27; ty = Y; s.room(tx, ty, tw, th, fl); cxm = tx + tw // 2
        vy = ty + th + 5; vh = 14; s.room(tx, vy, tw, vh, fl); s.fill(cxm - 2, ty + th, 5, 5, 'r')                              # gran arco trono-vestíbulo
        # pasillos
        for px in (X + 27, X + 66): s.fill(px, Y - 2, 3, 2, 'W'); s.fill(px, Y, 3, vy + vh - Y, 'k' if fl != 'k' else 'o'); 
        for yy in (ty + 14, vy + 5): s.fill(X + 30, yy - 2, 3, 2, 'W'); s.fill(X + 30, yy, 3, 3, fl); s.fill(X + 63, yy - 2, 3, 2, 'W'); s.fill(X + 63, yy, 3, 3, fl)
        s.carpet(cxm - 1, ty + 6, 3, vy + vh - ty - 6); s.carpet(cxm - 2, ty + th, 5, 5)
        # el trono: tarima de tres escalones, columnas, vidrieras, estandartes, guardias y nobles
        for k in range(3): s.fill(cxm - 6 + k, ty + 1 - 0, 13 - 2 * k, 5 - k, 'n')
        s.fill(cxm - 3, ty, 7, 3, 'r'); s.prop('trono', cxm - 1, ty + 1, 3, 1); s.post('monarca', cxm, ty + 2); s.post('consorte', cxm + 4, ty + 3); s.post('heredero', cxm - 4, ty + 3)
        for i, dx in enumerate((-12, -8, 8, 12)): s.add('ART', 'vidriera', float(cxm + dx + .5), float(ty - .15), -40); s.light(cxm + dx + .5, ty + 1, 3.6, .5)
        for dx in (-10, -5, 5, 10): s.add('ART', 'estandarte', float(cxm + dx + .5), float(ty + .3), -39)
        for j in range(3):
            for dx in (-9, 9): s.prop('columna', cxm + dx, ty + 7 + j * 8)
            if j < 2: [s.prop('brasero', cxm + dx, ty + 11 + j * 8) or s.light(cxm + dx + .5, ty + 10.6 + j * 8, 4, .8) for dx in (-9, 9)]
        for j in range(4): [s.post('guardia_real', cxm + dx, ty + 8 + j * 4) for dx in (-3, 3)]
        for i, (dx, dy) in enumerate(((-6, 9), (-7, 13), (6, 10), (7, 14), (-6, 18), (6, 19))): s.post('noble_corte', cxm + dx, ty + dy)
        s.post('consejero', cxm - 6, ty + 6); s.post('chambelan', cxm + 5, ty + 7); s.use('audiencia', cxm + .5, ty + 8.9)
        for i, dx in enumerate((-13, 13)): s.prop(f'estatua{i}', cxm + dx, ty + 20)
        # vestíbulo
        ex, ey = cxm, vy + vh; s.fill(ex - 1, ey, 3, 1, 'n'); s.post('heraldo', ex + 3, vy + vh - 4); [s.post('guardia_real', ex + dx, ey - 2) for dx in (-3, 4)]; [s.prop('columna', ex + dx, vy + dy) for dx in (-9, 9) for dy in (5, 12)]; [s.prop(f'estatua{i % 3}', ex + dx, vy + 1) for i, dx in enumerate((-13, -5, 5, 13))]; s.light(ex + .5, vy + 5, 8, .6); s.post('criado', ex - 7, vy + 6); s.post('embajador', ex + 7, vy + 6); s.post('mensajero', ex - 5, vy + 10)
        s.add('ROOM', 'castillo', X - 1, Y - 3, X + 96, Y + 49, float(ex + .5), float(ey - .6), 'castillo', float(s.castledoor[0] + .5), float(s.castledoor[1] + .9), NAMES[s.id]['castle']); s.need.append(('castillo', *s.castledoor)); s.links.append((s.castledoor, (ex, ey - 1))); s.areas.append(('trono', tx, ty - 2, tw, th + 2)); s.areas.append(('vestibulo', tx, vy - 2, tw, vh + 2))
        # alas: cuatro salas a cada lado
        L = ['comedor', 'cocina', 'biblioteca', 'capilla']; R = ['consejo', 'mapas', 'audiencias', 'armeria']
        if mir: L, R = R, L
        if s.id == 'noxheim': L = ['capilla', 'biblioteca', 'comedor', 'cocina']
        if s.id == 'mirasol': R = ['audiencias', 'consejo', 'mapas', 'armeria']
        hs = [9, 7, 8, 7]
        for side, names in ((0, L), (1, R)):
            yy = Y; rx = X if side == 0 else X + 71
            for n, hh in zip(names, hs):
                s.room(rx, yy, 25, hh, 'k' if n in ('cocina', 'armeria') else 'o' if n in ('biblioteca', 'consejo', 'mapas', 'comedor') and fl != 'o' else fl)
                dy = yy + hh // 2; dx0 = X + 25 if side == 0 else X + 69; s.fill(dx0, dy - 2, 2, 2, 'W'); s.fill(dx0, dy, 2, 2, 'k'); s.areas.append((n, rx, yy - 2, 25, hh + 2)); s.royal_room(n, rx, yy, 25, hh, side); s.need.append((n, rx + 12, yy + hh - 1)); yy += hh + 5
                if n in ('consejo', 'armeria'): s.add('GUARD', n, dx0 if side == 0 else dx0 + 1, dy, 1, 2, 2 if n == 'consejo' else 1)
        # escaleras: a la planta alta (pasillo izq.) y a la mazmorra (pasillo dcho.)
        up = (X + 28, Y + 1); dn = (X + 67, Y + 1); [s.fill(a - 1, Y, 3, 1, 'n') for a, _ in (up, dn)]
        # planta alta: pasillo central, cuatro alcobas, tesoro, torre del mago y balcón
        UX, UY = X, 62; s.fill(UX - 1, UY - 3, 98, 40, 'T'); s.fill(UX, UY + 14, 96, 2, 'W'); s.fill(UX, UY + 16, 96, 4, fl); s.carpet(UX + 1, UY + 17, 94, 2)
        top = [('rey', 21), ('reina', 19), ('heredero1', 16), ('heredero2', 16), ('tesoro', 16)]; xx = UX
        for n, w in top:
            hh = 9; s.room(xx, UY, w, hh, 'k' if n == 'tesoro' else 'o' if fl != 'o' else 'm'); c = xx + w // 2; s.fill(c, UY + hh, 2, 7, 'k'); s.areas.append((n, xx, UY - 2, w, hh + 2)); s.royal_room(n, xx, UY, w, hh, 0); s.need.append((n, c, UY + hh - 1)); s.add('GUARD', n, c, UY + hh + 3, 2, 1, 4 if n == 'tesoro' else 3); xx += w + 2
        s.room(UX, UY + 25, 22, 11, 'm'); s.fill(UX + 10, UY + 20, 2, 5, 'k'); s.areas.append(('mago', UX, UY + 23, 22, 13)); s.royal_room('mago', UX, UY + 25, 22, 11, 0); s.need.append(('mago', UX + 11, UY + 34))
        s.fill(UX + 28, UY + 20, 60, 15, 'g'); s.fill(UX + 27, UY + 35, 62, 1, 'T'); s.areas.append(('balcon', UX + 28, UY + 20, 60, 15)); [s.prop('bandera', UX + 30 + i * 8, UY + 33) for i in range(8)]; [s.prop('parterre', UX + 33 + i * 8, UY + 33, 2, 1) for i in range(7)]; [s.prop('banco', UX + 36 + i * 16, UY + 24, 3, 1) for i in range(3)]; s.use('mirador', UX + 58, UY + 33.9); s.post('princesa', UX + 46, UY + 28); s.post('guardia_real', UX + 30, UY + 22); s.post('guardia_real', UX + 85, UY + 22); s.need.append(('balcón', UX + 58, UY + 31))
        s.add('ROOM', 'alta', UX - 1, UY - 3, UX + 96, UY + 36, float(UX + 46.5), float(UY + 18.9), 'castillo_alto', float(up[0] + .5), float(up[1] + 1.4), 'PLANTA ALTA · ' + NAMES[s.id]['castle']); s.add('STAIR', float(up[0] + .5), float(Y + .95), 'alta', 0); s.links.append(((up[0], Y + 2), (UX + 46, UY + 18))); s.fill(UX + 45, UY + 16, 3, 1, 'n'); s.add('STAIR', float(UX + 46.5), float(UY + 16.95), 'castillo', 1); 
        # mazmorra, cámara secreta y criptas
        DX, DY = X, 110; s.fill(DX - 1, DY - 3, 98, 32, 'T'); s.room(DX, DY, 60, 5, 'q'); s.room(DX + 24, DY + 10, 30, 12, 'q'); s.fill(DX + 38, DY + 5, 2, 5, 'q'); s.areas.append(('mazmorra', DX, DY - 2, 60, 24))
        for i in range(5): cx_ = DX + i * 4; s.room(cx_, DY + 10, 3, 4, 'q'); s.fill(cx_ + 1, DY + 5, 1, 5, 'q'); s.prop('reja', cx_ + 1, DY + 9) if i % 2 else None; s.ext(M + 'bunk', cx_, DY + 10); s.post('preso', cx_ + 2, DY + 12) if i % 2 == 0 else None
        s.ext('CastleDecor/castle_cage', DX + 26, DY + 10); s.ext('CastleDecor/castle_chains', DX + 30, DY + 10, solid=False); [s.ext('CastleDecor/castle_coffin', DX + 34 + i * 4, DY + 13, 1, 2) for i in range(4)]; [s.ext('CastleDecor/castle_candles_anim_18x20', DX + 26 + i * 9, DY + 20) or s.light(DX + 26.5 + i * 9, DY + 19.6, 4, .7) for i in range(4)]; s.post('carcelero', DX + 24, DY + 2); [s.ext('CastleDecor/castle_torch_anim_16x32', DX + 6 + i * 12, DY - 1, solid=False) or s.light(DX + 6.5 + i * 12, DY - .6, 5, .8) for i in range(5)]
        s.room(DX + 72, DY + 4, 20, 12, 'm'); s.areas.append(('secreta', DX + 72, DY + 2, 20, 14)); s.fill(DX + 81, DY + 16, 2, 4, 'q'); s.fill(DX + 54, DY + 18, 29, 2, 'q'); s.fill(DX + 54, DY + 16, 27, 2, 'W'); s.prop('circulo', DX + 80, DY + 8, 3, 2) and None; s.block[DY + 8:DY + 10, DX + 80:DX + 83] = False; s.light(DX + 82, DY + 9, 5, .9); [s.ext(M + 'bookshelf', DX + 72 + i * 3, DY + 4, 2, 1) for i in (0, 1, 5)]; s.prop('arcon', DX + 81, DY + 4, 2, 1); s.use('secreto', DX + 82, DY + 4.9); s.need.append(('cámara secreta', DX + 82, DY + 12)); s.ext('CastleDecor/castle_skeleton', DX + 90, DY + 14)
        s.add('ROOM', 'mazmorra', DX - 1, DY - 3, DX + 96, DY + 28, float(DX + 57.5), float(DY + 3.4), 'castillo_mazmorra', float(dn[0] + .5), float(dn[1] + 1.4), 'MAZMORRAS · ' + NAMES[s.id]['castle']); s.add('STAIR', float(dn[0] + .5), float(Y + .95), 'mazmorra', 0); s.links.append(((dn[0], Y + 2), (DX + 57, DY + 3))); s.fill(DX + 56, DY, 3, 1, 'n'); s.add('STAIR', float(DX + 57.5), float(DY + .95), 'castillo', 1)
        # pasadizo: de la biblioteca a la cámara secreta
        lx, ly = s.lib; s.add('HIDDEN', float(lx + .5), float(ly + .95), float(DX + 73.5), float(DY + 13.9)); s.links.append(((lx, ly + 1), (DX + 73, DY + 13)))
    def royal_room(s, n, x, y, w, h, side):
        M = 'Homestead/mueble_'; c = x + w // 2
        def wall(a, i, wd=1): s.ext(a, x + i, y, wd, 1)
        s.light(c + .5, y + h / 2, w * .42, .5)
        def vid(i): s.add('ART', 'vidriera', float(x + i + .5), float(y - .15), -40)
        def est(i): s.add('ART', 'estandarte', float(x + i + .5), float(y + .3), -39)
        if n == 'comedor': [s.prop('banquete', x + 3 + i * 10, y + 4, 9, 2) for i in range(2)]; [s.ext(M + 'chair', x + 4 + i * 2 + (i > 3) * 2, y + 7) for i in range(8)]; wall(M + 'fireplace_anim_40x46', 11, 3); s.light(x + 12.5, y + .5, 6, .9); est(4); est(8); est(17); est(21); wall(M + 'kegs', 0, 2); s.post('criado', x + 2, y + 3); s.post('noble_corte', x + 14, y + 3); s.use('banquete', x + 12.5, y + 3.2)
        elif n == 'cocina': wall(M + 'stove', 1, 2); wall(M + 'stove', 4, 2); wall(M + 'fireplace_anim_40x46', 8, 3); s.light(x + 9.5, y + .5, 5, .9); wall(M + 'counter', 13, 4); wall(M + 'cupboard', 18, 2); s.ext(M + 'table_long', x + 6, y + 4, 3, 1); s.ext(M + 'table_long', x + 14, y + 4, 3, 1); s.ext(M + 'sacks', x + 23, y + 6, 2, 1); s.ext(M + 'barrel', x, y + 6); s.ext(M + 'cauldron_anim_22x22', x + 11, y + 4); s.post('cocinero', x + 7, y + 3); s.post('cocinero', x + 18, y + 4); s.post('criado', x + 20, y + 2)
        elif n == 'biblioteca': [wall(M + 'bookshelf', i, 2) for i in (0, 2, 5, 7, 10, 14, 17, 19, 22)]; [s.ext(M + 'bookshelf', x + 3 + i * 5, y + 4, 2, 1) for i in range(4)]; s.ext(M + 'globe', x + 23, y + h - 2); s.prop('escritorio', x + 9, y + h - 2, 3, 1); s.post('sabio', x + 13, y + h - 2); s.ext(M + 'lectern', x + 1, y + h - 1); s.lib = (x + 12, y); vid(12); s.use('leer', x + 1.5, y + h - .1)
        elif n == 'capilla': s.ext('@altar', c - 1, y, 3, 1); vid(5); vid(19); s.ext(M + 'stained', c, y - 2, 1, 1, False); s.carpet(c - 1, y + 1, 3, h - 1); [s.ext(M + 'pew', c - 7 if a == 0 else c + 3, y + 3 + b * 2, 4, 1) for a in (0, 1) for b in range(2)]; [s.ext(M + 'candle_anim_10x24', c + dx, y + 1) or s.light(c + dx + .5, y + .5, 3.4, .7) for dx in (-3, 3)]; s.post('sacerdote', c, y + 2); s.use('rezar', c + .5, y + 1.9)
        elif n == 'consejo': s.prop('mesa_mapa', c - 2, y + 4, 5, 2); [s.ext(M + 'chair', c - 4 + i * 8, y + 4) for i in range(2)]; est(4); est(20); wall(M + 'bookshelf', 0, 2); wall(M + 'bookshelf', 8, 2); s.prop('escudo', c, y); [s.post(k, x_, y_) for k, x_, y_ in (('general', c - 5, y + 6), ('tesorero', c + 5, y + 6), ('diplomatico', c - 3, y + 2), ('espia', c + 9, y + 2))]; s.use('consejo', c + .5, y + 6.9)
        elif n == 'mapas': s.prop('mesa_mapa', c - 2, y + 3, 5, 2); wall(M + 'globe', 2); wall(M + 'bookshelf', 5, 2); wall(M + 'bookshelf', 17, 2); wall(M + 'painting', 10); s.prop('escritorio', x + 1, y + 5, 3, 1); s.post('cartografo', c + 4, y + 3); s.use('mapa', c + .5, y + 5.9)
        elif n == 'audiencias': s.carpet(c - 1, y + 1, 3, h - 1); s.prop('escritorio', c - 1, y + 1, 3, 1); est(6); est(18); vid(3); vid(21); [s.prop('banco', x + 2 + i * 18, y + 4, 3, 1) for i in range(2)]; s.post('magistrado', c + 2, y + 1); s.post('peticionario', x + 6, y + 5); s.post('peticionario', x + 17, y + 5); s.use('juicio', c + .5, y + 2.9)
        elif n == 'armeria': [wall(M + 'weapon_rack', i, 2) for i in (1, 4, 14, 17)]; [s.ext('CastleDecor/castle_armor', x + 8 + i * 2, y) for i in range(3)]; s.ext('@yunque', x + 20, y + 3); s.ext(M + 'dummy', x + 23, y + 4); s.ext(M + 'crate', x, y + h - 1); s.post('armero', x + 21, y + 3); s.post('soldado', x + 6, y + 4); s.use('yunque', x + 20.5, y + 3.9)
        elif n in ('rey', 'reina', 'heredero1', 'heredero2'): s.prop('cama_real', c - 1 - 3, y, 4, 2); wall(M + 'nightstand', w // 2 + 1); wall(M + 'wardrobe', 0, 2); s.carpet(c - 3, y + 3, 7, 4); s.add('ART', 'cortina', float(x + w - 3), float(y - .1), -38); wall(M + 'painting', 3); s.prop('escritorio', x + w - 4, y + 4, 3, 1); s.ext(M + 'plant', x + w - 1, y + h - 1); s.ext(M + 'bookshelf', x, y + 5, 2, 1); n in ('rey', 'reina') and (wall(M + 'fireplace_anim_40x46', w - 6 if n == 'rey' else w - 6, 3), s.light(x + w - 4.5, y + .5, 5, .8)); s.post('criado', x + 2, y + 3) if n == 'reina' else None; s.use('nota_' + n, x + w - 2.5, y + 4.9)
        elif n == 'tesoro': [s.prop('tesoro', x + 1 + i * 5, y + 1 + (i % 2), 3, 1) for i in range(3)]; [s.prop('arcon', x + 1 + i * 4, y + 5, 2, 1) for i in range(4) if x + 1 + i * 4 not in (c, c + 1, c - 1)]; s.light(c, y + 3, 6, .9); s.post('guardia_real', x + 1, y + 7); s.use('tesoro', x + 2, y + 5.9)
        elif n == 'mago': s.prop('orbe', x + 1, y, 2, 1); s.sprites.append(('circulo', c + .5, y + 6, -50)); s.add('ART', 'circulo', float(c + .5), float(y + 7), -60); s.light(c + .5, y + 5.5, 6, 1.0); [wall(M + 'bookshelf', i, 2) for i in (4, 7, 13, 16)]; s.ext(M + 'cauldron_anim_22x22', x + 19, y + 3); s.prop('escritorio', x + 1, y + 7, 3, 1); s.post('mago', c + 3, y + 5); s.use('hechizo', c + .5, y + 6.9); s.ext(M + 'globe', x + 20, y + 9)
    # -------------------------------------------------------- comprobación
    def check(s):
        s.ok_after = s.flood(); q = True; seen = s.ok_after
        while q:            # puertas y escaleras
            q = False
            for a, b in s.links:
                if seen[a[1]][a[0]] != seen[b[1]][b[0]]: p = b if seen[a[1]][a[0]] else a; assert s.ok(*p), (s.id, 'pared en', a, b); seen |= s.flood(p); q = True
        bad = []
        for k, x, y in s.need:
            if not seen[y][x]:
                bad.append((k, x, y))
        free = sum(s.ok(x, y) for y in range(CH) for x in range(CW)); return bad, seen, free
    def fix_posts(s, bad, seen):
        """un puesto que cayó en un mueble se mueve a la casilla libre más cercana"""
        rest = []
        for k, x, y in bad:
            tag = f'POST {k} {x + .5} {y + .85}'; i = next((i for i, l in enumerate(s.out) if l == tag or l.startswith(tag + ' ')), None)
            if i is None: rest.append((k, x, y)); continue
            best = min(((a - x) ** 2 + (b - y) ** 2, a, b) for b in range(max(0, y - 9), min(H, y + 10)) for a in range(max(0, x - 9), min(W, x + 10)) if seen[b][a]) if seen[max(0, y - 9):y + 10, max(0, x - 9):x + 10].any() else None
            if best is None: rest.append((k, x, y)); continue
            s.out[i] = f'POST {k} {best[1] + .5} {best[2] + .85}' + s.out[i][len(tag):]
        return rest

# ------------------------------------------------------------ suelo pintado
def paint(p):
    """por bloques de 32 casillas con 2 de margen: rápido y con poca memoria"""
    g = np.vectorize(ord, otypes=[np.uint8])(np.array(p.g)); rng = np.random.default_rng(IDS.index(p.id) + 5); big = np.array(Image.fromarray((rng.random((H // 3 + 1, W // 3 + 1)) * 255).astype(np.uint8)).resize((W * 16, H * 16), Image.BICUBIC)); cell = rng.random((H, W), np.float32); out = np.zeros((H * 16, W * 16, 3), np.uint8)
    for y in range(0, H, 32):
        for x in range(0, W, 32):
            y1, x1 = min(H, y + 32), min(W, x + 32)
            if (g[y:y1, x:x1] == ord('x')).all(): continue
            a, b, c, d = max(0, y - 2), min(H, y1 + 2), max(0, x - 2), min(W, x1 + 2); q = block(p, g[a:b, c:d], a, c, big[a * 16:b * 16, c * 16:d * 16], cell[a:b, c:d], rng); out[y * 16:y1 * 16, x * 16:x1 * 16] = q[(y - a) * 16:(y1 - a) * 16, (x - c) * 16:(x1 - c) * 16]
    return out, np.repeat(np.repeat(g != ord('x'), 16, 0), 16, 1)
def block(p, g, oy, ox, big, cell, rng):
    st = p.st; rid = p.id; G16 = np.repeat(np.repeat(g, 16, 0), 16, 1); HH, WW = G16.shape; im = np.zeros((HH, WW, 3), np.uint8); yy, xx = np.mgrid[oy * 16:oy * 16 + HH, ox * 16:ox * 16 + WW]; noise = rng.random((HH, WW), np.float32); cell = np.repeat(np.repeat(cell, 16, 0), 16, 1); big = big / np.float32(255)
    grass = {'valtherion': '6a9a4c', 'aurelith': '8cb46a', 'noxheim': '4a4e52', 'valgrimm': 'dce6ee', 'mirasol': 'c9b26a', 'ytzala': '4f8a42'}[rid]; street = {'valtherion': '9a948c', 'aurelith': 'cfc6b8', 'noxheim': '5e586c', 'valgrimm': '8d8a8c', 'mirasol': 'd2ac74', 'ytzala': '98946e'}[rid]; ave = {'valtherion': 'a8acb8', 'aurelith': 'e6e0d6', 'noxheim': '6c6680', 'valgrimm': '9aa0aa', 'mirasol': 'e0c090', 'ytzala': 'aaa884'}[rid]
    def ch(R): return np.array(R, np.uint8)
    def put(mask, R, idx):
        if mask.any(): im[mask] = ch(R)[np.clip((np.asarray(idx) + 0)[mask] if np.ndim(idx) else idx, 0, len(R) - 1)]
    ZB = np.zeros((HH, WW), bool); ZF = np.zeros((HH, WW), np.float32); has = lambda t: any((g == ord(q)).any() for q in t); yy = yy.astype(np.int32); xx = xx.astype(np.int32)
    def slabs(bw, bh, seed=0, t=None):
        if t and not has(t): return ZB, ZB, ZF
        row = yy // bh; o = (row % 2) * bw // 2; col = (xx + o) // bw; edge = ((yy % bh) == bh - 1) | (((xx + o) % bw) == bw - 1); hi = ((yy % bh) == 0) | (((xx + o) % bw) == 0); r = ((row * 7919 + col * 104729 + seed).astype(np.uint32) * np.uint32(2654435761)).astype(np.float32) / np.float32(4294967296)
        return edge, hi & ~edge, r
    Rg = ramp(grass, 7, .7, 1.15); m = (G16 == 46) | (G16 == 106); k = 3 + (big > .6).astype(int) - (big < .36).astype(int) + (noise > .95) - (noise < .05); tuft = ((xx * 13 + yy * 7) % 37 == 0) & (noise > .4); put(m, Rg, k + tuft * 2)
    if rid in ('valtherion', 'aurelith', 'ytzala', 'mirasol'): fl = m & (noise > .9985); im[fl] = ch([hx(st['flag2']), (240, 240, 230), (226, 110, 130)])[(xx % 3)][fl]
    e, hi, r = slabs(9, 8, 0, t=':'); R = ramp(street, 7, .62, 1.18); put(G16 == 58, R, np.where(e, 1, 3 + (r > .6).astype(int) - (r < .25).astype(int) + hi))
    e, hi, r = slabs(16, 16, 3, t='-'); R = ramp(ave, 7, .66, 1.16); put(G16 == 45, R, np.where(e, 2, 4 + (r > .7).astype(int) - (r < .2).astype(int)))
    e, hi, r = slabs(12, 12, 5, t=','); R2 = ramp(ave, 7, .6, 1.14); dia = ((xx // 24 + yy // 24) % 2); put(G16 == 44, R2, np.where(e, 2, 3 + dia + (r > .8)))
    px, py, pr, _ = PLAN[rid]['plaza']; d = np.hypot(xx - (px + .5) * 16, yy - (py + .5) * 16) / 16; ring = (G16 == 44) & ((abs(d - pr * .55) < .18) | (abs(d - pr * .86) < .12)); im[ring] = hx(st['trim'])
    Rd = ramp({'valgrimm': '9a8a7a', 'noxheim': '564c50', 'ytzala': '8a7448'}.get(rid, 'a8865a'), 7, .72, 1.14); put(G16 == 100, Rd, 3 + (big > .55) - (noise < .08) + (noise > .94))
    Rw = ramp({'ytzala': '3f8f86', 'aurelith': '5aa8cc', 'mirasol': '3f9ac0'}.get(rid, '3f7ab8'), 7, .75, 1.3); wv = np.sin(xx * .19 + np.sin(yy * .3) * 2) + np.sin(yy * .8 + xx * .07); put(G16 == 119, Rw, 3 + (wv > 1.15).astype(int) * 2 - (big < .4))
    put(G16 == 99, ramp('241c34', 5, .3, 1.2), 1 + (big > .55) + (noise > .985))
    Rb = ramp(st['wood'], 6); put((G16 == 61) | (G16 == 98), Rb, np.where(yy % 6 == 5, 0, 3 + ((yy // 6 * 31 + xx // 40 * 17) % 3 == 0) - (yy % 6 == 4)))
    # interiores
    Ro = ramp({'valgrimm': '8a5a34', 'noxheim': '5a4250', 'aurelith': 'c09a6c', 'mirasol': 'b87a44', 'ytzala': '8a6a3c'}.get(rid, 'a06c3c'), 7, .6, 1.2); o = (yy // 6 % 3) * 13; e = (yy % 6 == 5) | ((xx + o) % 38 == 0); rr = ((yy // 6 * 7919 + (xx + o) // 38 * 104729).astype(np.uint32) * np.uint32(2654435761)).astype(np.float32) / np.float32(4294967296); put(G16 == 111, Ro, np.where(e, 1, 3 + (rr > .6).astype(int) - (rr < .25).astype(int) + (yy % 6 == 0)))
    e, hi, r = slabs(16, 8, 9, t='kq'); Rk = ramp(st['floor'], 7, .6, 1.2); put(G16 == 107, Rk, np.where(e, 1, 3 + (r > .6).astype(int) - (r < .25).astype(int) + hi)); Rq = ramp('4c4858', 7, .6, 1.2); put(G16 == 113, Rq, np.where(e, 1, 3 + (r > .6).astype(int) - (r < .3).astype(int)))
    chk = (xx // 16 + yy // 16) % 2; ed = (xx % 16 == 0) | (yy % 16 == 0); A = ramp(st['floor'], 7, .62, 1.22); B = ramp('5d6d92' if rid == 'valtherion' else {'noxheim': '3c2c48', 'aurelith': '9fc4cc', 'mirasol': 'c9704a'}.get(rid, st['roof']), 7, .55, 1.2); mm = G16 == 109; v = 4 - ed + ((xx % 16 + yy % 16) == 9) + ((xx % 16 - yy % 16) == 3) * (cell > .5); put(mm & (chk == 0), A, v); put(mm & (chk == 1), B, v - 1)
    e, hi, r = slabs(20, 20, 2, t='g'); put(G16 == 103, ramp(ave, 7, .66, 1.16), np.where(e, 2, 4 + (r > .7).astype(int)))
    Rc = ramp(st['carpet'], 7, .6, 1.2); mr = G16 == 114; put(mr, Rc, 3 + (((xx + yy) % 16 == 0) | ((xx - yy) % 16 == 0)) + (noise > .97)); T = ramp(st['trim'], 6)
    step = G16 == 110; put(step, ramp(st['stone'], 6), np.where(yy % 8 < 2, 5, np.where(yy % 8 == 7, 1, 3)))
    # paredes
    def up(mask, n): o = np.zeros_like(mask); o[n:] = mask[:-n]; return o
    S = ramp(st['stone'], 6); e, hi, r = slabs(14, 8, 4, t='#'); f = G16 == 35; put(f, S, np.where(e, 1, 3 + (r > .75).astype(int) - (r < .25).astype(int) + hi)); 
    Wc = ramp({'valtherion': '9aa4bc', 'aurelith': 'efe8da', 'noxheim': '62506c', 'valgrimm': '8a6040', 'mirasol': 'eecf96', 'ytzala': '95a07e'}[rid], 6); w = G16 == 87; e2, hi2, r2 = slabs(18, 9, 6, t='W')
    if rid == 'valgrimm': e2 = xx % 7 == 6; hi2 = xx % 7 == 0
    put(w, Wc, np.where(e2, 2, 3 + (r2 > .7).astype(int) + 0 * hi2)); 
    top = w & ~up(w, 3); im[top] = T[3]; low = w & ~np.roll(w, -5, 0); im[low] = ramp(st['wood'], 6)[2]; l2 = low & np.roll(low, 1, 0) & ~np.roll(low, 1, 0); 
    t = G16 == 84; cityT = t & (yy < CH * 16) & (xx < CW * 16); put(t, ramp('2a2438', 5, .5, 1.2), 1 + ((xx + yy) % 8 == 0)); e, hi, r = slabs(16, 16, 8, t='T'); put(cityT, S, np.where(e, 2, 4 + (r > .7).astype(int))); 
    mer = cityT & (np.roll(G16, 16, 0) != 84) & False
    # bordes: bordillo entre calle y campo, orilla, sombra bajo las paredes, marco de alfombra
    road = np.isin(G16, [58, 45, 44]); soft = np.isin(G16, [46, 106, 100]); 
    for ax, sh in ((0, 1), (0, -1), (1, 1), (1, -1)):
        n = np.roll(road, sh, ax); im[soft & n] = Rd[1] if rid != 'noxheim' else Rg[0]; b = road & np.roll(soft, sh, ax); im[b] = R[5]
        for q in range(1, 4): im[mr & ~np.roll(mr, sh * q, ax)] = T[3 + (q == 2)] if q < 3 or True else T[3]
        wt = G16 == 119; nb = wt & ~np.roll(wt, sh, ax); im[nb] = (210, 236, 246); nb2 = wt & ~np.roll(wt, sh * 2, ax) & ~nb; im[nb2] = Rw[5]
    wt = np.isin(G16, [119, 99]); lip = wt & np.roll(~wt, 7, 0) & ~np.isin(np.roll(G16, 7, 0), [61]); im[lip] = (im[lip] * .45 + np.array(ramp(st['stone'])[1]) * .55).astype(np.uint8)
    fl = np.isin(G16, [111, 107, 109, 114, 113, 110]); wl = np.isin(G16, [87, 35]); 
    for q, kf in ((2, .62), (5, .76), (9, .88)): a = (fl | np.isin(G16, [46, 58, 45, 44, 106, 100])) & up(wl, q); im[a] = (im[a] * kf).astype(np.uint8)
    lft = np.isin(G16, [111, 107, 109, 113, 114]) & (np.roll(np.isin(G16, [84]), 3, 1)); im[lft] = (im[lft] * .72).astype(np.uint8)
    for c in 'T':                    # almenas en el borde sur de los muros altos y perfil claro
        a = cityT & ~np.roll(cityT, -1, 0); im[a] = S[0]; a = cityT & ~np.roll(cityT, 1, 0); im[a] = S[5]; a = cityT & (np.roll(~t, -5, 0)) & (xx % 16 < 9); im[a] = S[5]; ia = t & ~cityT; b = ia & ~np.roll(t, 1, 0); im[b] = T[2]; b = ia & ~np.roll(t, -1, 0); im[b] = T[2]; b = ia & (~np.roll(t, 1, 1) | ~np.roll(t, -1, 1)); im[b] = T[2]
    rail = (G16 == 61) & (~np.roll(G16 == 61, 2, 1) | ~np.roll(G16 == 61, -2, 1)) & np.isin(np.roll(G16, 6, 1), [119, 99]) | (G16 == 61) & np.isin(np.roll(G16, -6, 1), [119, 99]) & ~np.roll(G16 == 61, -2, 1); im[rail] = Rb[5]
    im[G16 == 120] = 0; return im

def png(im, pal=True):
    b = io.BytesIO(); i = Image.fromarray(im)
    if pal: i = i.quantize(160, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    i.save(b, 'PNG'); return b.getvalue()

def make(rid, view=None):
    p = Plan(rid); p.city(); p.houses(); p.inside(); bad, seen, free = p.check(); rest = p.fix_posts(bad, seen)
    # las cosas que se usan: alguna casilla pisable a menos de 1,6
    for l in p.out:
        a = l.split(' ')
        if a[0] in ('USE', 'STAIR', 'HIDDEN'):
            x, y = (float(a[2]), float(a[3])) if a[0] == 'USE' else (float(a[1]), float(a[2])); near = [1 for yy in range(int(y) - 2, int(y) + 3) for xx in range(int(x) - 2, int(x) + 3) if 0 <= yy < H and 0 <= xx < W and seen[yy][xx] and math.hypot(xx + .5 - x, yy + .5 - y) < 1.5]
            if not near: rest.append((l, x, y))
    d = os.path.join(OUT, rid); os.makedirs(d, exist_ok=True); im, on = paint(p); m_ = p.castillo[0] + 17; cy_ = p.castillo[1]; p.puerta_suelo = im[(CH - 3) * 16:CH * 16, (p.gate - 2) * 16:(p.gate + 3) * 16].copy(); p.patio_suelo = im[(cy_ + 34) * 16:(cy_ + 38) * 16, (m_ - 2) * 16:(m_ + 3) * 16].copy(); jardin.acaba(im, p, CW, CH); print(rid, p.verde.cuenta); n = 0; tot = 0
    for f in os.listdir(d):
        if f.startswith('suelo_') and f.endswith('.bytes'): os.remove(os.path.join(d, f))
    for j in range(math.ceil(H / CK)):
        for i in range(math.ceil(W / CK)):
            s = np.s_[j * CK * 16:(j + 1) * CK * 16, i * CK * 16:(i + 1) * CK * 16]
            if not on[s].any(): continue
            tile = np.zeros((CK * 16, CK * 16, 3), np.uint8); q = im[s]; tile[:q.shape[0], :q.shape[1]] = q; b = png(tile); open(os.path.join(d, f'suelo_{i}_{j}.bytes'), 'wb').write(b); n += 1; tot += len(b)
    frames = []
    for k, (c, f) in p.art.items():
        b = io.BytesIO(); c.img().save(b, 'PNG', optimize=True); open(os.path.join(d, k + '.bytes'), 'wb').write(b.getvalue()); tot += len(b.getvalue()); frames.append(f'FRAMES {k} {f}')
    sm = Image.fromarray(im[:CH * 16, :CW * 16]); 
    grid = [''.join('X' if p.block[y][x] and p.g[y][x] in FREE else p.g[y][x] for x in range(W)) for y in range(H)]
    head = [f'SIZE {W} {H} {CW} {CH}', f'CITY {NAMES[rid]["city"]}', f'CASTLENAME {NAMES[rid]["castle"]}'] + frames; ar = {'plaza': 'PLAZA MAYOR', 'castle': 'PATIO REAL', 'trono': 'SALA DEL TRONO', 'vestibulo': 'VESTÍBULO', 'comedor': 'COMEDOR REAL', 'cocina': 'COCINAS', 'biblioteca': 'BIBLIOTECA REAL', 'capilla': 'CAPILLA', 'consejo': 'SALA DEL CONSEJO', 'mapas': 'SALA DE MAPAS', 'audiencias': 'SALÓN DE AUDIENCIAS', 'armeria': 'ARMERÍA REAL', 'rey': 'APOSENTOS REALES', 'reina': 'APOSENTOS DEL CONSORTE', 'heredero1': 'APOSENTOS DEL HEREDERO', 'heredero2': 'APOSENTOS DE LA CASA REAL', 'tesoro': 'TESORERÍA', 'mago': 'TORRE DEL MAGO REAL', 'balcon': 'BALCÓN REAL', 'mazmorra': 'MAZMORRAS', 'secreta': 'CÁMARA SECRETA'}
    if rid == 'valgrimm': ar['comedor'] = 'GRAN SALÓN DE BANQUETES'; ar['capilla'] = 'ALTAR DEL HIELO'
    if rid == 'ytzala': ar['capilla'] = 'CÁMARA CEREMONIAL'; ar['mago'] = 'OBSERVATORIO DE LAS ESTRELLAS'
    if rid == 'noxheim': ar['comedor'] = 'COMEDOR DE LA CENA ETERNA'; ar['mazmorra'] = 'CRIPTAS'
    areas = [f'AREA {k} {x} {y} {w} {h} ' + (NAMES[rid]['dist'].get(k) or ar[k]) for k, x, y, w, h in p.areas]
    open(os.path.join(OUT, rid + '.txt'), 'w', encoding='utf8', newline='\n').write('\n'.join(head + areas + p.out + ['GRID'] + grid) + '\n')
    # mapa pequeño
    full = Image.fromarray(im).convert('RGBA')
    X = {}
    for n_, x, y, o in sorted(p.sprites, key=lambda q: (q[3] >= 0, q[2])):
        if n_.startswith('@'):
            f = n_[1:]
            f = {'@forja': '../../Art/World/Interiors/Furniture/forge_anim_42x44', '@yunque': '../../Art/World/Interiors/Furniture/anvil', '@altar': '../../Art/World/Interiors/Furniture/altar'}.get(f, f); q = os.path.join(OUT, '..', f + '.png')
            if f not in X:
                a = Image.open(q).convert('RGBA')
                if '_anim_' in f: aw, ah = map(int, f.rsplit('_', 1)[1].split('x')); a = a.crop((0, 0, aw, ah))
                X[f] = a
            a = X[f]
        else: c, f = p.art[n_]; a = c.img().crop((0, 0, c.w // f, c.h))
        pos = (int(x * 16 - a.width / 2), int(y * 16 - a.height)); bx = Image.new('RGBA', full.size) if False else None
        full.alpha_composite(a.crop((max(0, -pos[0]), max(0, -pos[1]), a.width, a.height)), (max(0, pos[0]), max(0, pos[1])))
    mp = full.crop((0, 0, CW * 16, CH * 16)).resize((CW * 4, CH * 4), Image.BOX).convert('RGB'); b = io.BytesIO(); mp.save(b, 'PNG', optimize=True); open(os.path.join(d, 'mapa.bytes'), 'wb').write(b.getvalue())
    if view: full.convert('RGB').save(os.path.join(view, f'ciudad_{rid}.png'))
    print(f'{rid}: {len(p.builds)} edificios, {n} trozos, {tot // 1024} KB, puestos {sum(l.startswith("POST") for l in p.out)}, sin llegar: {rest}'); return not rest
if __name__ == '__main__':
    ids = [a for a in sys.argv[2:]] or IDS; ok = [make(r, sys.argv[1] if len(sys.argv) > 1 else None) for r in ids]; sys.exit(0 if all(ok) else 1)
