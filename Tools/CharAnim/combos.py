"""The nine button combos of the player (2026-12-27): new drawings for every hero and every weapon.

  python Tools/CharAnim/combos.py          -> Assets/Game/Resources/Combos/<Hero>.bytes            (PNG, 1 view: side)
                                              Assets/Game/Resources/Combos/<Class>_<Weapon>.bytes  (PNG, 3 views: Right, Down, Up)
                                              Assets/Game/Resources/Combos/Fx.bytes                (one big effect per combo)
                                              Documentation/Combos/hojas/*.png                     (sheets to look at)

A sheet has one row per combo and view (row = combo * views + view) and COLS columns; ComboArt.cs reads the same table.
Heroes: their own drawn poses (weapon up, behind, in front...) staged again with leaps, spins, turns and new slashes.
Caballero and Samurai: weaponsets.py's rig, so each weapon is drawn in the hand in every frame and in the three views.
"""
import json, math, os, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
CHARS = os.path.join(ROOT, 'Assets', 'Art', 'Characters')
OUT = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'Combos')
DOC = os.path.join(ROOT, 'Documentation', 'Combos', 'hojas')
COLS = 9
FOOT = 26         # rows under the feet in the heroes' 112 px cells (the slashes sweep below them); 12 of 64 in the weapon sets
#        id            frames hit   colours of its slashes: core, body, edge, fading
COMBOS = [
    ('cadena',         8, 3, ('ffffff', 'cfe6ff', '7fb2f0', '4b6fae')),
    ('rompeguardias',  8, 3, ('fffbe0', 'ffd85a', 'e0962a', '8a5320')),
    ('torbellino',     9, 2, ('ffffff', 'b8f5e6', '55c9b8', '2b7f86')),
    ('ejecucion',      9, 5, ('ffe9e4', 'ff5a4a', 'c01f2e', '6d1024')),
    ('terremoto',      9, 5, ('fff2d0', 'e8b26a', 'a8703c', '5f3d28')),
    ('embestida',      8, 2, ('ffffff', '9deaff', '38b4ee', '1f62a8')),
    ('verdugo',        9, 5, ('fff6c8', 'ffad3a', 'ee5a1e', '8c2413')),
    ('danza',          9, 1, ('ffffff', 'f0b8ff', 'b765ec', '64379e')),
    ('castigo',        8, 3, ('ffffff', 'fff0a0', 'f2c23a', '9c6a1c')),
]
IDS = [c[0] for c in COMBOS]


def hx(s): return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), 255)


PAL = {c[0]: [hx(x) for x in c[3]] for c in COMBOS}


# ------------------------------------------------------------------ small painter (any cell size)
def blank(n, m=None): return np.zeros((m or n, n, 4), np.uint8)


def put(a, x, y, c, over=True):
    x, y = int(round(x)), int(round(y))
    if 0 <= x < a.shape[1] and 0 <= y < a.shape[0] and (over or a[y, x, 3] == 0): a[y, x] = c


def lay(dst, src, dx=0, dy=0, k=1.0):
    """src over dst, shifted; k = opacity"""
    h, w = dst.shape[:2]; o = dst.copy()
    x0, y0, x1, y1 = max(0, dx), max(0, dy), min(w, src.shape[1] + dx), min(h, src.shape[0] + dy)
    if x1 <= x0 or y1 <= y0: return o
    s = src[y0 - dy:y1 - dy, x0 - dx:x1 - dx].astype(float); d = o[y0:y1, x0:x1].astype(float)
    sa = s[..., 3:] / 255 * k; da = d[..., 3:] / 255; a = sa + da * (1 - sa)
    rgb = (s[..., :3] * sa + d[..., :3] * da * (1 - sa)) / np.maximum(a, 1e-6)
    o[y0:y1, x0:x1] = np.round(np.concatenate([rgb, a * 255], 2)).astype(np.uint8); return o


def crescent(n, cx, cy, r, thick, a0, a1, pal, ry=1.0, fade=False, m=None):
    """a slash: from a0 to a1 degrees (0 = up, 90 = forward, clockwise), thin tail and fat head, four tones, torn tail"""
    o = blank(n, m); h, w = o.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w]; dx = xx + .5 - cx; dy = (yy + .5 - cy) / ry
    rad = np.hypot(dx, dy); ang = np.degrees(np.arctan2(dx, -dy))
    s = 1 if a1 >= a0 else -1; span = abs(a1 - a0) or 1
    t = ((ang - a0) * s) % 360 / span                    # 0 tail .. 1 head
    inside = t <= 1
    prof = np.sin(np.clip(t, 0, 1) ** 1.7 * math.pi * .93) ** .7 if not fade else np.sin(np.clip(t, 0, 1) * math.pi) * .45
    th = np.maximum(thick * prof, .55)
    depth = (r - rad) / th                               # 0 outer edge .. 1 inner edge
    band = inside & (depth >= 0) & (depth <= 1)
    torn = (t < .35) & (((np.floor(ang / 7) + np.floor(rad)) % 3) == 0)
    band &= ~torn
    tone = np.where(depth < .22, 1, np.where(depth < .62, 0, np.where(depth < .85, 1, 2)))
    tone = np.where(t < .3, np.maximum(tone, 2), tone)
    if fade: tone = np.where(depth < .5, 2, 3)
    for i in range(4): o[band & (tone == i)] = pal[i]
    return o


def streaks(n, x0, x1, ys, pal, seed=0, m=None):
    """speed lines"""
    o = blank(n, m); rnd = np.random.RandomState(seed)
    for i, y in enumerate(ys):
        a = x0 + rnd.randint(0, 6); b = x1 - rnd.randint(0, 6)
        for x in range(int(min(a, b)), int(max(a, b))): put(o, x, y, pal[1 if i % 2 else 2] if x > (a + b) / 2 else pal[3])
    return o


def star(o, x, y, r, pal):
    for i in range(-r, r + 1):
        c = pal[0] if abs(i) <= r // 2 else pal[1]
        put(o, x + i, y, c); put(o, x, y + i, c)
    if r > 2:
        for i in (-1, 1):
            for j in (-1, 1): put(o, x + i, y + j, pal[1])
    return o


def ellipse(o, cx, cy, r, ry, c, dash=0, phase=0):
    for i in range(int(r * 9) + 12):
        a = i / (int(r * 9) + 12) * math.tau
        if dash and int((a + phase) * dash / math.tau * 2) % 2: continue
        put(o, cx + math.cos(a) * r, cy + math.sin(a) * r * ry, c)
    return o


def puffs(o, cx, y, t, pal, n=3, spread=5):
    for k in range(n):
        for s in (-1, 1):
            r = max(0, 2 - abs(t - 1) - (k == n - 1)); x = cx + s * (spread + k * 4 + t * 2); yy = y - k % 2 - t
            for j in range(-r, r + 1):
                for i in range(-r, r + 1):
                    if i * i + j * j <= r * r: put(o, x + i, yy + j, pal[2 if j > 0 else 1])
    return o


# ------------------------------------------------------------------ heroes: their own poses, staged again
SRC = {'P': 'PrepareAttack', 'A': 'Attack', 'B': 'Attack2', 'C': 'Attack3', 'H': 'HeavyAttack', 'R': 'AttackRecovery', 'K': 'Block'}
POSES = {   # idle, weapon up, weapon cocked, weapon behind, in front, low in front
    'HeroKnight':      dict(idle='P0', up='P1', cock='B4', back='B1', fwd='P0', low='B9'),
    'HeroCrusader':    dict(idle='P0', up='B3', cock='B2', back='C1', fwd='P0', low='B7'),
    'HeroAxeKnight':   dict(idle='P0', up='P1', cock='P1', back='C1', fwd='C11', low='C11'),
    'HeroMercenary':   dict(idle='P0', up='P1', cock='P2', back='R0', fwd='B5', low='B5'),
    'HeroWizard':      dict(idle='P0', up='B2', cock='B3', back='B3', fwd='B5', low='B5'),
    'HeroSwordswoman': dict(idle='P0', up='P1', cock='B5', back='B2', fwd='B14', low='P0'),
    'HeroPriestess':   dict(idle='P0', up='P2', cock='B3', back='B3', fwd='B5', low='B5'),
    'HeroRanger':      dict(idle='P0', up='P1', cock='P2', back='P2', fwd='P3', low='P3'),
}


for _n, _f in (('HeroBerserker', 'HeroAxeKnight'), ('HeroArchmage', 'HeroWizard'), ('HeroSorceress', 'HeroWizard')): POSES[_n] = POSES[_f]
OWN = ('HeroMercenary', 'HeroBerserker', 'HeroArchmage', 'HeroSorceress')                 # the figures of the player alone: figuras.py
def art(name): return os.path.join(HERE, 'mercenario') if name == 'HeroMercenaryLeather' else os.path.join(HERE, 'figuras', name) if name in OWN else os.path.join(CHARS, name)


class Hero:
    def __init__(self, name):
        self.name = name; meta = json.load(open(os.path.join(art(name), f'{name}_animations.json'), encoding='utf-8'))
        self.src = meta['cell']; self.cell = 112; self.foot = self.cell - FOOT; self.cx = self.cell // 2
        clips = {(c['name'], c['dir']): c for c in meta['clips']}; self.p = {}
        for k, ref in POSES[name].items():
            c = clips[(SRC[ref[0]], 'Right')]; im = np.array(Image.open(os.path.join(art(name), c['file'])).convert('RGBA')); i = int(ref[1:]) * self.src
            f = im[:, i:i + self.src]; d = self.cell - self.src
            self.p[k] = lay(blank(self.cell), f, d // 2, d + 12 - FOOT)
        ys, xs = np.nonzero(self.p['idle'][:, self.cx - 9:self.cx + 9, 3]); self.top = ys.min(); self.mid = (self.top + self.foot) // 2

    def body(self, pose, squash=0, turn=False, spin=0, lean=0, stretch=0):
        f = self.p[pose]
        if turn: f = f[:, ::-1]
        if spin:                                                 # tumbling in the air, by quarter turns
            r = np.rot90(f[self.mid - 20:self.mid + 20, self.cx - 20:self.cx + 20], -spin); g = blank(self.cell); g[self.mid - 20:self.mid + 20, self.cx - 20:self.cx + 20] = r; f = g
        if squash or stretch:                                    # bend the knees / stretch: rows taken from or added to the waist
            cut = self.top + (self.foot - self.top) * 2 // 3; g = blank(self.cell)
            g[cut:] = f[cut:]; k = squash or -stretch
            if k > 0: g[k:cut] = f[:cut - k]
            else: g[:cut + k] = f[-k:cut]; g[cut + k:cut] = f[cut - 1]
            f = g
        if lean:
            g = blank(self.cell); half = self.top + (self.foot - self.top) // 2
            g = lay(g, np.concatenate([np.zeros_like(f[:half]), f[half:]])); g = lay(g, np.concatenate([f[:half], np.zeros_like(f[half:])]), lean); f = g
        return f

    def frame(self, k, pal):
        n, cx, foot = self.cell, self.cx, self.foot
        f = self.body(k['p'], k.get('squash', 0), k.get('turn', False), k.get('spin', 0), k.get('lean', 0), k.get('stretch', 0))
        dx, up = k.get('dx', 0), k.get('up', 0); hand = self.mid + 2
        o = blank(n)
        if up:                                                   # its shadow stays on the ground
            for x in range(-6 + up // 5, 7 - up // 5): put(o, cx + x, foot - 1, (20, 16, 24, 90))
        for g in range(k.get('ghost', 0), 0, -1):                # after-images in the colour of the combo
            t = f.copy(); m = t[..., 3] > 0; t[m] = pal[min(3, g)]
            o = lay(o, t, dx - 6 * g * k.get('gx', 1), -up + 4 * g * k.get('gy', 0), .5 - .12 * g)
        for s in k.get('arc', []):
            a0, a1, r, th = s[:4]; o = lay(o, crescent(n, cx + dx + 1, hand - up, r, th, a0, a1, pal, s[4] if len(s) > 4 else 1., len(s) > 5 and s[5]))
        if k.get('lines'): o = lay(o, streaks(n, cx + dx - 34, cx + dx - 7, range(hand - 9, hand + 9, 4), pal, k['lines']))
        o = lay(o, f, dx, -up)
        for s in k.get('front', []):
            a0, a1, r, th, ry = s; o = lay(o, crescent(n, cx + dx, hand - up + 1, r, th, a0, a1, pal, ry))
        if k.get('thrust'):
            L = k['thrust']; x0 = cx + dx + 9
            for i in range(L):
                w = 2.2 * (1 - i / L)
                for j in range(-3, 4):
                    if abs(j) <= w: put(o, x0 + i, hand + j - up, pal[0] if abs(j) < w * .5 else pal[1])
        if k.get('loose'):                                       # the string lets go: a gust that opens before the bow
            q = k['loose']; bx = cx + dx + 11
            for i, (a, L) in enumerate(((0, 9), (-28, 7), (28, 7), (-55, 5), (55, 5))[:3 + 2 * (q > 1)]):
                for t in range(2, L + 3 * q): put(o, int(round(bx + t * math.cos(math.radians(a)))), int(round(hand - up + t * math.sin(math.radians(a)))), pal[0] if t < L // 2 else pal[1] if t < L else pal[2])
        if k.get('star'): star(o, cx + dx + k['star'][0], hand - up + k['star'][1], k['star'][2], pal)
        if k.get('dust') is not None: puffs(o, cx + dx, foot - 1, k['dust'], [hx('f4edea'), hx('d9d0c8'), hx('a89c94'), hx('6e645e')])
        if k.get('ring'): ellipse(o, cx + dx, foot - 1, k['ring'], .36, pal[1]); ellipse(o, cx + dx, foot - 1, k['ring'] - 2, .36, pal[2], 7)
        if k.get('flash'):
            m = o[..., 3] == 255; o[m, :3] = (o[m, :3] * .35 + 255 * .65).astype(np.uint8)
        return o


def hero_moves(name):
    if name == 'HeroRanger': return ranger_moves()
    big = name in ('HeroAxeKnight', 'HeroBerserker', 'HeroCrusader'); R = 25 if big else 22; T = 9 if big else 7
    F = lambda p, **k: dict(p=p, **k)
    return {
        'cadena': [F('back', squash=2), F('back', squash=1, dx=-2), F('up', stretch=1), F('low', dx=3, arc=[(-60, 150, R + 2, T + 2)], ghost=1),
                   F('low', dx=4, arc=[(-60, 150, R + 2, T), (170, 20, R - 3, T)], star=(16, -6, 4)), F('low', dx=4, squash=1, arc=[(-30, 150, R + 2, T, 1., True)], dust=1), F('low', dx=3), F('idle')],
        'rompeguardias': [F('back', squash=1), F('back', squash=3, dx=-3), F('back', squash=3, dx=-3, star=(-14, 8, 2)), F('cock', dx=4, up=2, arc=[(190, 20, R, T + 2)], ghost=1),
                          F('up', dx=4, up=4, arc=[(170, -10, R, T)], star=(14, -12, 5)), F('up', dx=4, up=2, arc=[(150, -10, R, T, 1., True)]), F('up', dx=3, squash=1, dust=1), F('idle')],
        'torbellino': [F('back', squash=2), F('back', squash=2, dx=-1, star=(-15, 6, 2)), F('fwd', squash=1, arc=[(-90, 90, R + 3, T, .5)]), F('cock', turn=True, squash=1, front=[(90, 270, R + 3, T, .5)]),
                       F('fwd', turn=True, squash=1, arc=[(180, 360, R + 3, T, .5)], dust=0), F('back', squash=1, front=[(60, 250, R + 4, T, .5)]), F('fwd', squash=1, arc=[(-110, 90, R + 4, T, .5)], front=[(110, 230, R, 4, .5)], dust=1),
                       F('low', squash=2, arc=[(-60, 120, R + 4, T, .5, True)], dust=2), F('idle')],
        'ejecucion': [F('cock', squash=1), F('up', stretch=1, star=(8, -18, 2)), F('up', stretch=1, dx=-2, star=(8, -18, 4)), F('up', stretch=1, dx=-2, up=1, star=(8, -18, 6)), F('up', dx=0, up=7, stretch=1, ghost=1, gx=0, gy=1),
                      F('low', dx=5, squash=2, arc=[(-35, 160, R + 5, T + 4)], ghost=2), F('low', dx=5, squash=3, arc=[(0, 165, R + 5, T + 1)], star=(17, 8, 5), dust=1), F('low', dx=5, squash=2, arc=[(20, 165, R + 5, T, 1., True)]), F('low', dx=3)],
        'terremoto': [F('cock', squash=2), F('up', up=5, stretch=1), F('up', up=11, stretch=1, star=(4, -20, 3)), F('cock', up=12, ghost=1, gx=0, gy=1), F('cock', up=6, ghost=2, gx=0, gy=-1, arc=[(-70, 60, R, T)]),
                      F('low', squash=4, dx=2, arc=[(-20, 170, R + 1, T + 2)], ring=15, dust=0), F('low', squash=4, dx=2, ring=22, dust=1), F('low', squash=3, dx=2, ring=29, dust=2), F('low', squash=1)],
        'embestida': [F('back', squash=3, dx=-3), F('fwd', squash=2, dx=-2, star=(12, 0, 2)), F('fwd', lean=3, dx=2, ghost=3, lines=1, thrust=20), F('fwd', lean=3, dx=4, ghost=3, lines=2, thrust=26),
                      F('fwd', lean=2, dx=5, ghost=3, lines=3, thrust=22), F('fwd', lean=1, dx=5, ghost=2, lines=4, thrust=10, dust=0), F('fwd', squash=2, dx=4, dust=1), F('idle')],
        'verdugo': [F('idle', squash=4, dust=0), F('up', up=9, stretch=2, ghost=1, gx=0, gy=1), F('up', up=19, spin=1), F('up', up=23, spin=2), F('cock', up=16, spin=3, arc=[(-120, 60, R, T)]),
                    F('low', up=2, squash=1, dx=3, arc=[(-80, 165, R + 3, T + 3)], ghost=2, gx=0, gy=-2), F('low', dx=3, squash=4, ring=18, dust=0, arc=[(30, 165, R + 3, T, 1., True)]), F('low', dx=3, squash=3, ring=26, dust=2), F('low', dx=2, squash=1)],
        'danza': [F('back', squash=1, dx=-2), F('fwd', dx=2, arc=[(160, 30, R, T)], ghost=1), F('back', turn=True, dx=4, arc=[(200, 340, R, T)], ghost=1), F('cock', dx=5, up=3, arc=[(-90, 60, R + 1, T)], ghost=2),
                  F('low', dx=6, arc=[(-20, 160, R + 1, T)], star=(15, 4, 3)), F('fwd', turn=True, dx=3, up=2, front=[(110, 260, R + 2, T, .6)]), F('fwd', dx=6, lean=1, ghost=3, thrust=22, arc=[(-60, 120, R + 3, T, .7)]),
                  F('fwd', dx=6, arc=[(-60, 120, R + 3, T, .7, True)], star=(20, -8, 3)), F('idle', dx=3)],
        'castigo': [F('back', squash=2, dx=-4, star=(-12, 0, 3)), F('back', squash=2, dx=-5, star=(-12, 0, 5)), F('fwd', dx=0, lean=1, ghost=2, lines=5), F('fwd', dx=5, lean=3, thrust=30, ghost=3, flash=True),
                    F('fwd', dx=6, lean=2, thrust=28, star=(24, 0, 8), ghost=2), F('fwd', dx=6, lean=1, star=(24, 0, 5), arc=[(20, 160, R + 6, 4, 1., True)]), F('low', dx=4), F('idle')],
    }


def ranger_moves():
    """the Arquera keeps her distance: every finisher is a shot. No sweeps of a blade: the bow is drawn, glows and lets go; the arrows
    themselves are the game's (and the page's), so they fly wherever she looks"""
    R = 20
    def F(p, **k):
        shot = k.pop('thrust', 0)
        for x in ('arc', 'front'): k.pop(x, None)
        if shot: k['loose'] = 2 if shot >= 28 else 1; k.pop('star', None)
        return dict(p='up' if shot and not k.get('lines') else p, **k)
    return {
        'cadena': [F('up'), F('cock', squash=1), F('fwd', squash=1, star=(15, 0, 3)), F('fwd', dx=-2, thrust=28, arc=[(20, 160, R, 4)]), F('fwd', dx=-3, thrust=20, arc=[(30, 150, R + 5, 3)]), F('cock', dx=-2), F('up'), F('idle')],
        'rompeguardias': [F('up', squash=1), F('cock', squash=2, dx=-1), F('fwd', squash=3, dx=-2, star=(16, 0, 5)), F('fwd', squash=2, dx=-5, thrust=32, arc=[(10, 170, R + 2, 7)], flash=True), F('fwd', dx=-5, thrust=22, star=(22, 0, 6), dust=0), F('cock', dx=-4, squash=1, dust=1), F('up', dx=-2), F('idle')],
        'torbellino': [F('up', squash=2), F('cock', squash=2), F('fwd', up=3, arc=[(-90, 90, R + 4, 6, .5)], thrust=14), F('cock', up=6, turn=True, front=[(90, 270, R + 4, 6, .5)]), F('fwd', up=7, turn=True, arc=[(180, 360, R + 4, 6, .5)]),
                       F('cock', up=6, front=[(60, 250, R + 5, 6, .5)]), F('fwd', up=3, arc=[(-110, 90, R + 5, 6, .5)], thrust=14), F('fwd', squash=2, arc=[(-60, 120, R + 5, 5, .5, True)], dust=1), F('idle')],
        'ejecucion': [F('up'), F('cock', squash=1), F('fwd', squash=2, star=(15, 0, 2)), F('fwd', squash=2, star=(15, 0, 5)), F('fwd', squash=3, dx=-1, star=(15, 0, 8)), F('fwd', dx=-6, thrust=36, arc=[(0, 180, R + 6, 7)], ghost=2, gx=-1, flash=True),
                      F('fwd', dx=-7, thrust=30, arc=[(10, 170, R + 10, 5)], dust=1), F('cock', dx=-5, arc=[(20, 160, R + 13, 4, 1., True)]), F('up', dx=-2)],
        'terremoto': [F('up', squash=2), F('cock', up=6, stretch=1), F('fwd', up=12, stretch=1), F('fwd', up=15, star=(12, 6, 4)), F('fwd', up=15, star=(12, 6, 6)), F('fwd', up=13, lean=-2, thrust=18, arc=[(60, 200, R + 2, 7)], ring=15),
                      F('cock', up=8, ring=22, dust=1), F('up', up=2, ring=29, dust=2), F('idle', squash=2)],
        'embestida': [F('cock', squash=3, dx=-3), F('fwd', squash=2, star=(14, 0, 3)), F('fwd', lean=2, dx=2, ghost=3, lines=1, thrust=24), F('fwd', lean=2, dx=3, ghost=3, lines=2, thrust=30), F('fwd', lean=1, dx=4, ghost=2, lines=3, thrust=18), F('cock', dx=4, ghost=1, dust=0), F('up', squash=2, dx=3, dust=1), F('idle')],
        'verdugo': [F('idle', squash=4, dust=0), F('up', up=9, stretch=2, ghost=1, gx=0, gy=1), F('cock', up=19, spin=1), F('cock', up=23, spin=2), F('fwd', up=20, star=(12, 6, 5)), F('fwd', up=17, lean=-2, thrust=20, arc=[(50, 190, R + 4, 8)], flash=True),
                    F('cock', up=10, ghost=1, gx=0, gy=-1), F('up', squash=4, ring=18, dust=0), F('idle', squash=1, dust=2)],
        'danza': [F('cock', squash=1), F('fwd', dx=2, thrust=20, arc=[(30, 150, R, 4)]), F('fwd', turn=True, dx=-3, ghost=1), F('cock', dx=0, up=4, ghost=2), F('fwd', dx=3, thrust=24, arc=[(20, 160, R + 2, 5)]), F('cock', turn=True, dx=0, up=3, ghost=1),
                  F('fwd', dx=-3, thrust=32, ghost=2, gx=-1, arc=[(0, 180, R + 5, 6)]), F('fwd', dx=-4, star=(20, 0, 5), arc=[(20, 160, R + 9, 4, 1., True)]), F('idle', dx=-2)],
        'castigo': [F('up', squash=2, dx=-3), F('cock', squash=2, dx=-4, star=(12, 0, 3)), F('fwd', squash=2, dx=-4, star=(15, 0, 7)), F('fwd', dx=-7, thrust=38, ghost=3, gx=-1, flash=True), F('fwd', dx=-7, thrust=30, star=(24, 0, 8)), F('cock', dx=-6, star=(24, 0, 4)), F('up', dx=-3), F('idle')],
    }


# ------------------------------------------------------------------ Caballero / Samurai: every weapon, three views
def set_moves(k, K, WA):
    """side terms of weaponsets.py: 0 = up, 90 = forward"""
    r1 = WA.reach_px(k.weapon) * k.scale + 3; r0 = max(3, r1 - 8); Rr = k.rest
    T = lambda a0, a1, f=None, extra=0: (a0, a1, r0, r1 + extra) + (('fade',) if f else ())
    aim, aim0 = ('aim', 'aim0') if k.key == 'Spear' else ('raise', 'raise')
    return {
        'cadena': [K('low', 190, squash=1, behind=True), K('hraise', -30, squash=1), K('hraise2', -65, stretch=1, lift=2), K('mid', 100, lunge=2, trail=T(-65, 100)), K('hlow', 160, lunge=3, squash=1, trail=T(0, 160), fx=['spark']),
                   K('raise', 40, lunge=3, trail=T(165, 40)), K('raise2', 10, lunge=2, trail=T(120, 10, 1)), K('idle', Rr)],
        'rompeguardias': [K('low', 200, squash=1, behind=True), K('low', 215, squash=3, lunge=-2, behind=True), K('low', 215, squash=3, lunge=-2, behind=True, fx=['glint']), K('mid', 100, lunge=2, trail=T(210, 100, extra=1), ghost=1),
                          K('raise', 40, lunge=3, lift=2, trail=T(190, 40, extra=1), fx=['crit']), K('hraise2', 5, lunge=2, lift=3, trail=T(120, 5, 1)), K('raise2', 5, lunge=1, fx=['dust']), K('idle', Rr)],
        'torbellino': [K('low', 200, squash=2, behind=True), K('low', 230, squash=2, behind=True, fx=['glint']), K('mid', 80, trail=T(-60, 90)), K('mid', 150, trail=T(60, 200)), K('low', 215, behind=True, trail=T(120, 290), fx=['dust']),
                       K('raise', 300, behind=True, trail=T(200, 370)), K('mid', 90, lunge=1, trail=T(-60, 100, extra=1)), K('low', 150, lunge=1, squash=1, trail=T(0, 150, 1), fx=['ring']), K('idle', Rr)],
        'ejecucion': [K('hraise', -10, squash=1), K('hraise2', -15, stretch=1), K('hraise2', -15, stretch=1, fx=['glint'], flashw=1), K('hraise2', -25, stretch=1, fx=['spark'], flashw=1), K('hraise2', -50, lift=5, stretch=1, ghost=1),
                      K('mid', 115, lunge=3, trail=T(-60, 115, extra=2), ghost=2), K('hlow', 172, lunge=3, squash=3, trail=T(-10, 172, extra=2), fx=['spark', 'dust']), K('hlow', 172, lunge=3, squash=2, trail=T(40, 172, 1), fx=['crack']), K('hlow', 165, lunge=2)],
        'terremoto': [K('hraise', -30, squash=2), K('hraise2', -50, lift=4, stretch=1), K('hraise2', -65, lift=8, stretch=1), K('hraise2', -75, lift=9), K('mid', 60, lift=5, trail=T(-75, 60)),
                      K('hlow', 175, squash=3, lunge=1, trail=T(0, 175, extra=1), fx=['ring', 'crack', 'dust']), K('hlow', 178, squash=3, lunge=1, fx=['ring', 'ring2', 'crack']), K('hlow', 178, squash=2, lunge=1, fx=['ring2', 'crack']), K('hlow', 170, squash=1)],
        'embestida': [K(aim0, 90, squash=3, lunge=-3), K(aim0, 90, squash=2, lunge=-2, fx=['glint']), K(aim, 90, lunge=4, lean=1, reach=3, thrust=12, ghost=1), K(aim, 90, lunge=6, lean=2, reach=4, thrust=16, ghost=2),
                      K(aim, 90, lunge=7, lean=2, reach=4, thrust=14, ghost=2), K(aim, 90, lunge=6, lean=1, reach=3, thrust=8, fx=['spark'], ghost=1), K(aim, 95, lunge=4, squash=1, fx=['dust']), K('idle', Rr, lunge=2)],
        'verdugo': [K('idle', Rr, squash=3, fx=['dust']), K('hraise', -30, lift=7, stretch=1), K('roll', None, roll=1, lift=13), K('roll', None, roll=2, lift=15), K('hraise2', -70, lift=11, trail=T(-160, -70)),
                    K('mid', 110, lift=3, lunge=2, trail=T(-70, 110, extra=2), ghost=2), K('hlow', 175, lunge=2, squash=3, trail=T(20, 175, 1, 2), fx=['ring', 'crack', 'dust']), K('hlow', 175, lunge=2, squash=2, fx=['ring', 'ring2']), K('hlow', 165, lunge=1)],
        'danza': [K('low', 190, squash=1, behind=True), K('mid', 70, lunge=2, trail=T(180, 70), ghost=1), K('raise2', -10, lunge=2, trail=T(110, -10)), K('mid', 110, lunge=3, trail=T(-30, 110), ghost=1), K('low', 220, behind=True, lunge=3, trail=T(100, 225)),
                  K('raise', 310, behind=True, lunge=3, lift=2, trail=T(225, 370)), K(aim, 90, lunge=5, reach=4, thrust=12, lean=1, trail=T(-40, 90), ghost=2), K(aim, 90, lunge=5, reach=3, fx=['spark'], trail=T(0, 120, 1)), K('idle', Rr, lunge=2)],
        'castigo': [K(aim0, 90, squash=2, lunge=-2, fx=['glint']), K(aim0, 90, squash=3, lunge=-3, flashw=1, fx=['spark']), K(aim, 90, lunge=2, lean=1, reach=1, ghost=1), K(aim, 90, lunge=6, lean=2, reach=5, thrust=18, ghost=2, flashw=1),
                    K(aim, 90, lunge=6, lean=1, reach=5, thrust=14, flashw=1, fx=['crit', 'spark']), K(aim, 95, lunge=5, reach=3, fx=['crit']), K('mid', 130, lunge=3), K('idle', Rr)],
    }


VIEWS = ('Right', 'Down', 'Up')


def tidy(f):
    """a lone pixel far over the figure is a slip of the cut-out, not a drawing"""
    m = np.pad(f[..., 3] > 0, 1); n = sum(np.roll(np.roll(m, i, 0), j, 1) for i in (-1, 0, 1) for j in (-1, 0, 1) if i or j)
    f = f.copy(); f[(m & (n == 0))[1:-1, 1:-1]] = 0; return f


def render_kind(kind):
    import copy, weaponsets as WS, engine as E, weaponart as WA, espada
    if kind == 'Sword': espada.usar()
    R = WS.Renderer('Soldier'); out = blank(64 * COLS, 64 * len(COMBOS) * 3); k0 = WS.KINDS[kind]; mv = set_moves(k0, WS.K, WA)
    for ci, (cid, n, hit, _) in enumerate(COMBOS):
        assert len(mv[cid]) == n, (cid, len(mv[cid]), n)
        k = copy.copy(k0); k.trail = tuple(PAL[cid][:3])
        for vi, v in enumerate(VIEWS):
            for i, kf in enumerate(mv[cid]):
                f = R.frame(k, v, kf)
                if kf['pose'] == 'roll': f = E.shift(f, 0, -kf['lift'])
                f = tidy(f); y = (ci * 3 + vi) * 64; out[y:y + 64, i * 64:i * 64 + 64] = f
    save(f'Soldier_{kind}', out)
    return kind


def render_samurai(kind):
    """the Samurai's own: straight katana, kabuto and arrows (samurai.py)"""
    import copy, weaponsets as WS, engine as E, weaponart as WA, samurai as SM, katana_recta as KR
    if kind == 'Katana': WA.WEAPONS['katana'] = KR.RECTA
    R = WS.Renderer('Soldier'); cm = WS.class_maps()['KnightSamurai']; out = blank(64 * COLS, 64 * len(COMBOS) * 3); k0 = WS.KINDS[kind]; mv = set_moves(k0, WS.K, WA); low = []
    for ci, (cid, n, hit, _) in enumerate(COMBOS):
        k = copy.copy(k0); k.trail = tuple(PAL[cid][:3])
        for vi, v in enumerate(VIEWS):
            for i, kf in enumerate(mv[cid]):
                f = R.frame(k, v, kf)
                if kf['pose'] == 'roll': f = E.shift(f, 0, -kf['lift'])
                f = WS.recolor_np(tidy(f), cm); f[f[..., 3] == 0] = 0; best = SM.paint(f, v, 'combo')
                for v2 in VIEWS:
                    if best[1] < .7 and v2 != v: b = SM.paint(f, v2, 'combo'); best = b if b[1] > best[1] + .05 else best
                if best[1] < .6: low.append(f'{cid}/{v}/{i}:{best[1]:.2f}')
                y = (ci * 3 + vi) * 64; out[y:y + 64, i * 64:i * 64 + 64] = best[0]
    save(f'KnightSamurai_{kind}', out); return kind + ' dudosos: ' + ' '.join(low)


def render_hero(name):
    h = Hero(name); c = h.cell; out = blank(c * COLS, c * len(COMBOS)); mv = hero_moves(name)
    for ci, (cid, n, hit, _) in enumerate(COMBOS):
        assert len(mv[cid]) == n, (name, cid, len(mv[cid]), n)
        for i, k in enumerate(mv[cid]): out[ci * c:ci * c + c, i * c:i * c + c] = h.frame(k, PAL[cid])
    save(name, out); return name


def save(name, a):
    im = Image.fromarray(a, 'RGBA'); os.makedirs(OUT, exist_ok=True); os.makedirs(DOC, exist_ok=True)
    im.save(os.path.join(DOC, name + '.png'), optimize=True)
    with open(os.path.join(DOC, name + '.png'), 'rb') as f, open(os.path.join(OUT, name + '.bytes'), 'wb') as g: g.write(f.read())


# ------------------------------------------------------------------ the big effects (96 x 96, 9 frames each)
def fx_sheet():
    N = 96; out = blank(N * COLS, N * len(COMBOS)); C = N // 2; rnd = np.random.RandomState(7)
    bits = [(rnd.uniform(0, math.tau), rnd.uniform(.5, 1), rnd.randint(0, 3)) for _ in range(26)]

    def shards(o, t, pal, r0, r1, n, grav=0., cx=C, cy=C, ry=1., size=1):
        for a, v, c in bits[:n]:
            r = r0 + (r1 - r0) * v * (1 - (1 - t) ** 2); x, y = cx + math.cos(a) * r, cy + math.sin(a) * r * ry + grav * t * t
            for i in range(size + (c == 0)):
                for j in range(size): put(o, x + i, y + j, pal[c if t < .6 else min(3, c + 1)])

    for ci, (cid, *_r) in enumerate(COMBOS):
        pal = PAL[cid]
        for i in range(COLS):
            t = i / (COLS - 1); o = blank(N)
            if cid == 'cadena':                                  # two crossed cuts
                if i < 7: o = lay(o, crescent(N, C - 10, C, 34, 11 - i, -80 + i * 6, min(150, -10 + i * 45), pal, .8, i > 4))
                if 1 <= i < 8: o = lay(o, crescent(N, C - 10, C, 30, 11 - i, 170, max(20, 130 - (i - 1) * 45), pal, .8, i > 5))
                if i > 1: shards(o, t, pal, 8, 40, 14, cx=C + 8)
            elif cid == 'rompeguardias':                         # a shield that breaks in pieces
                w = [(0, 0), (0, 0), (0, 0), (2, 0), (5, 1), (9, 3), (13, 7), (17, 12), (20, 18)][i]
                for y in range(-13, 16):
                    hw = 11 if y < 2 else int(11 * math.sqrt(max(0, 1 - ((y - 2) / 14) ** 2)))
                    for x in range(-hw, hw + 1):
                        edge = abs(x) >= hw - 1 or y == -13; crack = abs(x - (y % 5 - 2)) < 1 or abs(y + 1 - x // 3) < 1
                        if i >= 2 and crack: continue
                        if i > 5 and (x * x + y * 5) % 7 < i - 5: continue
                        sx = 1 if x > (y % 5 - 2) else -1; sy = 1 if y > x // 3 - 1 else -1
                        c = pal[2] if edge else pal[0] if x in (-hw + 2, -hw + 3) and y < 6 else pal[1] if x < 3 else pal[2]
                        if i < 2: c = pal[0] if edge or i == 1 else c
                        if i > 6: c = pal[3]
                        put(o, C + x + sx * w[0], C + y + sy * w[0] * .6 + w[1], c)
                if i > 1: shards(o, t, pal, 10, 42, 18, 10)
                if i in (2, 3): star(o, C, C, 16 if i == 2 else 10, pal)
            elif cid == 'torbellino':                            # wind closing in two rings
                for ring, (r, ry, th) in enumerate(((40, .42, 9), (28, .42, 6))):
                    a = i * 75 + ring * 150
                    if i < 8:
                        o = lay(o, crescent(N, C, C + 4 - ring * 7, r, th, a, a + 170, pal, ry, i > 6)); o = lay(o, crescent(N, C, C + 4 - ring * 7, r, th * .6, a + 185, a + 320, pal, ry, i > 5))
                shards(o, t, pal, 20, 46, 12, -8, ry=.45)
            elif cid == 'ejecucion':                             # the sentence: one long cut from above
                top = 6; bot = [30, 60, 84, 84, 84, 84, 84, 84, 84][i]; k = [4, 7, 8, 7, 5, 3.4, 2.2, 1.2, .6][i]
                for y in range(top + max(0, i - 3) * 7, bot):
                    u = (y - top) / (84 - top); hw = k * math.sin(max(0.05, min(1, u)) * math.pi) ** .6 + .3; bx = C + 9 * math.sin(u * math.pi) - 4
                    for x in range(int(-hw - 1), int(hw + 2)):
                        if abs(x) <= hw: put(o, bx + x, y, pal[0] if abs(x) < hw * .35 else pal[1] if x > 0 else pal[2])
                if i > 1:
                    L = min(38, i * 9)
                    for x in range(-L, L + 1):
                        if (abs(x) + i) % 5: put(o, C + x, 84 + (abs(x) % 7 == 0), pal[min(3, 1 + i // 3)])
                    shards(o, t, pal, 6, 44, 20, 26, cy=70, ry=.7, size=2 if i < 6 else 1)
            elif cid == 'terremoto':                             # the ground opens and spits stone
                g = 64
                ellipse(o, C, g, 8 + i * 4.6, .4, pal[1 if i < 5 else 2]); ellipse(o, C, g, 6 + i * 4.6, .4, pal[2 if i < 5 else 3], 9)
                for b in range(8):                               # cracks
                    a = b * math.tau / 8 + .25; x, y = C, g
                    for s in range(min(34, 10 + i * 6)):
                        a2 = a + .5 * math.sin(s * .7 + b); x += math.cos(a2); y += math.sin(a2) * .42
                        put(o, x, y, hx('2a1a14')); 
                        if i < 6 and s % 4: put(o, x, y + 1, pal[2])
                for b in range(9):                               # stone teeth
                    a = b * math.tau / 9; r = 15 + (b % 3) * 7; x, y = C + math.cos(a) * r, g + math.sin(a) * r * .42
                    hgt = int((9 + (b * 5) % 9) * math.sin(min(1, max(0, (i - (b % 3) * .6) / 6.5)) * math.pi))
                    for s in range(hgt):
                        hw = max(0, (hgt - s) // 4)
                        for q in range(-hw, hw + 1): put(o, x + q, y - s, pal[1] if q < 0 else pal[3] if q > 0 else pal[2])
                shards(o, t, pal, 8, 40, 16, 18, cy=g - 14, ry=.8, size=2)
            elif cid == 'embestida':                             # a lance of light and the air it pushes
                L = [18, 40, 62, 70, 70, 66, 56, 40, 22][i]; k = [3, 6, 8, 8, 6.5, 5, 3.5, 2, 1][i]; x0 = 8 + max(0, i - 2) * 6
                for x in range(x0, min(N - 4, 8 + L + max(0, i - 3) * 3)):
                    u = (x - x0) / max(1, L); hw = k * (u ** .8) * (1 if u < .82 else max(0, (1.05 - u) * 4.4))
                    for y in range(int(-hw - 1), int(hw + 2)):
                        if abs(y) <= hw: put(o, x, C + y, pal[0] if abs(y) < hw * .4 else pal[1] if abs(y) < hw * .75 else pal[2])
                for r in range(3):
                    rr = (i - r) * 3.2
                    if 0 < rr < 22: ellipse(o, 30 + r * 18, C, rr * .45, 2.3, pal[1 + (i > 5) + (r == 2)], 6, r)
                o = lay(o, streaks(N, 6 + i * 4, 50 + i * 5, (C - 16, C - 11, C + 11, C + 17), pal, i)) if i < 8 else o
            elif cid == 'verdugo':                               # a fall of fire and its crater
                g = 72
                if i < 4: o = lay(o, crescent(N, C - 14, g - 26, 38, 13 - i * 2, -70 + i * 20, 60 + i * 35, pal, 1., i == 3))
                for b in range(22):                              # flames
                    a, v, c = bits[b]; x = C + (b - 10.5) * (1.2 + i * .42); hgt = (6 + 20 * v) * math.sin(min(1, (i + .6) / 8) * math.pi) * (1 - abs(b - 10.5) / 13)
                    if hgt < 3: continue
                    for s in range(int(hgt)):
                        u = s / hgt; hw = int(2.4 * (1 - u)); xx = x + math.sin(s * .45 + b + i) * 1.6
                        for q in range(-hw, hw + 1): put(o, xx + q, g - s, pal[0] if u < .25 and i < 5 else pal[1] if u < .55 else pal[2])
                ellipse(o, C, g + 2, 7 + i * 4.4, .33, pal[1 + (i > 4)]); ellipse(o, C, g + 2, 5 + i * 4.4, .33, pal[2 + (i > 5)], 8)
                shards(o, t, pal, 6, 44, 20, -14, cy=g - 8, ry=.7)
            elif cid == 'danza':                                 # five cuts one after another, and petals
                for b, (a, off) in enumerate(((25, -8), (-35, 6), (70, 0), (-75, -4), (5, 8))):
                    q = i - b
                    if not 0 <= q < 5: continue
                    ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a)); L = [16, 36, 40, 34, 22][q]; k = [2.2, 2.6, 1.8, 1.1, .5][q]
                    for s in np.arange(-L, L, .5):
                        hw = k * math.cos(s / L * math.pi / 2)
                        for w in np.arange(-hw, hw + .1, .5): put(o, C + ca * s - sa * (w + off), C + (sa * s + ca * (w + off)) * .85, pal[0] if abs(w) < hw * .5 and q < 3 else pal[1] if q < 3 else pal[2 if q == 3 else 3])
                for a, v, c in bits[:14]:
                    r = 12 + 30 * v * t; x, y = C + math.cos(a + t * 2) * r, C + math.sin(a + t * 2) * r * .8 + t * 6
                    if i > 1: put(o, x, y, pal[1]); put(o, x + 1, y, pal[2]); put(o, x, y + 1, pal[2])
            elif cid == 'castigo':                               # a cross of gold
                L = [6, 20, 38, 44, 42, 36, 28, 18, 8][i]; k = [2, 4, 5, 4, 3, 2.2, 1.6, 1, .5][i]
                for s in range(-L, L + 1):
                    hw = k * (1 - abs(s) / (L + 1))
                    for w in range(int(-hw - 1), int(hw + 2)):
                        if abs(w) <= hw:
                            c = pal[0] if abs(w) < hw * .5 and i < 6 else pal[1] if i < 7 else pal[2]
                            put(o, C + s, C + w, c); put(o, C + w, C + s * .9, c)
                for d in (1, -1):
                    for s in range(4 + i * 2, min(30, 8 + i * 5)):
                        for e in (1, -1): put(o, C + s * d * .8, C + s * e * .8, pal[1 if i < 4 else 2])
                if i > 0: ellipse(o, C, C, 6 + i * 4.4, 1., pal[1 if i < 4 else 2 if i < 7 else 3], 0 if i < 5 else 12); 
                if 0 < i < 6: ellipse(o, C, C, 4 + i * 4.4, 1., pal[2], 10)
                shards(o, t, pal, 12, 46, 16)
            out[ci * N:ci * N + N, i * N:i * N + N] = o
    save('Fx', out)


KINDS = ['Sword', 'Greatsword', 'Katana', 'Rapier', 'Dagger', 'Spear', 'Axe', 'HeavyAxe', 'Hammer', 'Legendary']

if __name__ == '__main__':
    from multiprocessing import Pool
    want = sys.argv[1:]
    if not want or 'fx' in want: fx_sheet()
    for h in POSES:
        if not want or h in want or 'heroes' in want: render_hero(h)
    ks = [k for k in KINDS if not want or k in want]
    if not want or 'samurai' in want:
        one = [k for k in KINDS if k in want]; ks = [] if want else ks
        with Pool(min(4, len(one or KINDS))) as p:
            for k in p.imap_unordered(render_samurai, one or KINDS): print('samurai', k, flush=True)
    if ks:
        with Pool(min(4, len(ks))) as p:
            for k in p.imap_unordered(render_kind, ks): print('arma', k, flush=True)
    print('ok', len(os.listdir(OUT)), 'hojas')
