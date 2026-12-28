"""The Arquera's knife (2026-12-27): with somebody upon her she puts the bow away. Same clips, other drawings.
  python cuchilla.py  ->  Resources/Skins/HeroRangerKnife.bytes + _map.txt and Resources/Combos/HeroRangerKnife.bytes"""
import json, math, os, sys
import numpy as np
from PIL import Image
import combos as cb
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '..', '..')); SRC = os.path.join(ROOT, 'Assets', 'Art', 'Characters', 'HeroRanger'); RES = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'Skins')
C = 112; X0, Y0 = 45, 83; K = (31, 26, 26)
META = json.load(open(os.path.join(SRC, 'HeroRanger_animations.json'), encoding='utf-8')); CLIPS = {(c['name'], c['dir']): c for c in META['clips']}
def sheet(c): a = np.array(Image.open(os.path.join(SRC, c['file'])).convert('RGBA')); a[a[..., 3] == 0] = 0; return a
IDLE = sheet(CLIPS['Idle', 'Right'])
# hand from the shoulder, angle of the blade (0 = ahead, 90 = up)
POSE = {'idle': ((4, 3), 55), 'up': ((4, -5), 75), 'cock': ((-4, -5), 130), 'back': ((-6, 2), 190), 'fwd': ((6, 1), 0), 'low': ((5, 3), -30), 'run': ((-3, 4), 200)}


def bare(f):
    """without the bow; and how far this frame is from the first one"""
    ys, xs = np.nonzero(f[..., 3]); dx = int(xs.min()) - X0; top = int(np.nonzero(f[:, X0 + dx + 8:X0 + dx + 12, 3])[0].min()); dy = top - Y0; f = f.copy(); f[:, X0 + 15 + dx:] = 0
    for y in range(C):
        for x in (13, 14):
            p = f[y, X0 + dx + x]
            if p[3] and tuple(p[:3]) in ((0xfd, 0xf7, 0xf6), (0xd1, 0xda, 0xdb), (0xa7, 0xbf, 0xc3)): f[y, X0 + dx + x] = (*K, 255)
    return f, dx, dy


def armed(f, pose, dx=0, dy=0):
    (hx, hy), ang = POSE[pose]; sx, sy = X0 + 11 + dx, Y0 + 11 + dy; hx += sx; hy += sy; o = f.copy(); a = math.radians(ang); layer = {}
    n = max(abs(hx - sx), abs(hy - sy), 1)
    for i in range(n + 1):
        for j in (0, 1): layer[round(sy + (hy - sy) * i / n) + j, round(sx + (hx - sx) * i / n)] = (0xbe, 0x63, 0x3d) if j == 0 else (0xa6, 0x31, 0x25)
    for i in range(12):                                                   # grip, guard and a short curved blade
        t = i / 2; bend = .9 * (t / 5.5) ** 2; px = hx + .5 + math.cos(a) * t - math.sin(a) * bend; py = hy + .5 - math.sin(a) * t - math.cos(a) * bend
        if t < 1.5: c = [(0x7b, 0x4e, 0x16)] * 2
        elif t < 2.5: c = [(0xd9, 0xbc, 0x78)] * 2
        else: c = [(255, 255, 255), (0xaf, 0xc8, 0xd2)]
        layer[int(py), int(px)] = c[0]
        if 1.5 <= t < 4.5: layer[int(py + math.cos(a) * 1.0), int(px + math.sin(a) * 1.0)] = c[1]
    for i in (0, 1):
        for j in (0, 1): layer[hy + i, hx + j] = (0xf2, 0xda, 0xd2) if i == 0 else (0xc5, 0x9c, 0x8f)
    behind = pose in ('back', 'cock', 'run')
    for (y, x) in layer:
        for i in (-1, 0, 1):
            for j in (-1, 0, 1):
                if (i == 0 or j == 0) and 0 <= y + i < C and 0 <= x + j < C and (y + i, x + j) not in layer and not (behind and f[y + i, x + j, 3]) and not (f[y + i, x + j, 3] and x + j < X0 + dx + 12): o[y + i, x + j] = (*K, 255)
    for (y, x), c in layer.items():
        if 0 <= y < C and 0 <= x < C and not (behind and f[y, x, 3]): o[y, x] = (*c, 255)
    return o


PAL = [(255, 255, 255, 255), (232, 244, 248, 255), (176, 206, 218, 235), (120, 150, 166, 200)]
SLASH = {'Attack': ('cock', 'low', (-50, 140), 0), 'Attack2': ('back', 'up', (170, 0), 0), 'Attack3': ('back', 'fwd', None, 1), 'HeavyAttack': ('cock', 'low', (-80, 160), 2), 'ComboAttack': ('back', 'fwd', (-60, 120), 1), 'CriticalAttack': ('back', 'fwd', None, 2), 'PrepareAttack': ('cock', 'cock', None, 0), 'AttackRecovery': ('low', 'low', None, 0)}
def slash(name, i, n, hit):
    base, dx, dy = bare(IDLE[:, :C]); a, b, arc, big = SLASH[name]; k = i - hit
    if name in ('PrepareAttack', 'AttackRecovery'): return armed(base, 'idle' if name == 'AttackRecovery' and i else a)
    if k < 0: return armed(base, a if i * 2 >= hit or hit < 3 else 'idle')
    if k > 2 and i > n - 3: return armed(base, 'idle')
    o = armed(base, b); cx, cy = X0 + 11, Y0 + 11
    if k <= 1:
        if arc: o = cb.lay(cb.crescent(C, cx, cy, 10 + big * 2, 4 + big if k == 0 else 2, arc[0], arc[1], PAL, 1., k == 1), o)
        else:
            for t in range(8 + big * 3 if k == 0 else 4): 
                for j in (-1, 0, 1):
                    if abs(j) < 2 - t / 6: cb.put(o, cx + 15 + t, cy + 1 + j, PAL[abs(j)])
    return o


def main():
    order, cells, lines = [], {}, []
    for (name, d), c in CLIPS.items():
        if name not in ('Idle', 'Walk', 'Run', 'Block') and name not in SLASH: continue
        n = c['size'][0] // C; hit = next((e['frame'] for e in c['events'] if e['arg'] == 'HitOn'), 0); a = sheet(CLIPS[name, 'Right']) if name not in SLASH else None
        for i in range(n):
            if a is not None: g = armed(*(lambda b: (b[0], 'run' if name == 'Run' else 'idle', b[1], b[2]))(bare(a[:, min(i, a.shape[1] // C - 1) * C:][:, :C])))
            else: g = slash(name, i, n, hit)
            if d == 'Left': g = g[:, ::-1]
            k = g.tobytes()
            if k not in cells: cells[k] = len(order); order.append(g)
            lines.append(f"{os.path.basename(c['file'])[len('HeroRanger_'):-4]}_{i} {cells[k]}")
    W = 20; at = np.zeros((-(-len(order) // W) * C, W * C, 4), np.uint8)
    for i, g in enumerate(order): at[i // W * C:i // W * C + C, i % W * C:i % W * C + C] = g
    b = os.path.join(RES, 'HeroRangerKnife.bytes'); Image.fromarray(at).save(b, format='PNG', optimize=True); open(os.path.join(RES, 'HeroRangerKnife_map.txt'), 'w', newline='\n').write('\n'.join(lines) + '\n'); print(len(order), 'celdas', os.path.getsize(b) // 1024, 'KB')
    base, _, _ = bare(IDLE[:, :C]); keep = cb.Hero.__init__
    def init(self, name):
        keep(self, 'HeroRanger'); self.name = name
        for k in ('idle', 'up', 'cock', 'back', 'fwd', 'low'): self.p[k] = cb.lay(cb.blank(self.cell), armed(base, k), 0, 12 - cb.FOOT)
    cb.Hero.__init__ = init; cb.render_hero('HeroRangerKnife')


if __name__ == '__main__': main()
