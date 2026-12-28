"""El Invocador en el juego: hojas de animacion, posturas de la pelea y efectos (todo sale de invocador.py).
  python Tools/CharAnim/invocador_juego.py            escribe Assets/Art/Characters/Invocador y Resources/SummonerFx
  python Tools/CharAnim/invocador_juego.py --hoja     solo la hoja de efectos: Nuevos sprites/Invocador/hoja2_efectos.png
Despues, en Unity: Tools > Game > Build Game."""
import json, os, sys, uuid
from math import sin, cos, pi
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image, ImageDraw, ImageOps
import invocador as v
from invocador import K, R0, R1, R2, R3, B1, B2, B3, B4, G1, G2, M1, M2, M3, M4, layer, p, outline, shade, hand, dissolve, O
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
CELL, FOOT = 144, 23                                   # game cell and rows under the feet
KEY = 'Invocador'

def cell_of(f):
    """from the drawing canvas to the game cell: x 60 of the drawing in the middle, feet on row CELL - FOOT"""
    x, y = O + 58 - CELL // 2, O + v.GY - (CELL - FOOT)
    c = Image.new('RGBA', (CELL, CELL)); c.paste(f, (-x, -y)); return c
def strip(fs, left=False):
    w, h = fs[0].size; im = Image.new('RGBA', (w * len(fs), h))
    for i, f in enumerate(fs): im.paste(ImageOps.mirror(f) if left else f, (i * w, 0))
    return im
E = lambda f, a: dict(frame=f, fn='AnimEvent', arg=a)

def character(fr):
    r = [[cell_of(f) for f in row] for row in fr]; hit = lambda n, k: [E(k - 1, 'Anticipation'), E(k, 'HitOn'), E(k + 1, 'HitOff'), E(n - 1, 'End')]
    C = [('Idle', 'Idle', r[0], 7, True, []), ('Walk', 'Walk', r[1], 8, True, []), ('Run', 'Run', r[1], 11, True, []),
         ('PrepareAttack', 'Attack', r[2][:3], 9, False, [E(0, 'Telegraph')]), ('Attack', 'Attack', r[2][3:6], 13, False, [E(0, 'HitOn'), E(2, 'HitOff')]), ('AttackRecovery', 'Attack', r[2][6:], 6, False, [E(1, 'End')]),
         ('HeavyAttack', 'Attack', r[3], 11, False, hit(8, 4)), ('SpecialAttack', 'Special', r[4], 12, False, [E(2, 'Anticipation'), E(4, 'Projectile'), E(7, 'End')]),
         ('CastSpell', 'Special', r[5], 9, False, [E(7, 'End')]), ('Dodge', 'Combat', r[7][4:], 12, False, []), ('Roll', 'Combat', r[7][4:], 12, False, []),
         ('Block', 'Combat', r[7][5:], 6, False, []), ('BlockHit', 'Combat', [r[7][6], r[7][5]], 12, False, []), ('Hurt', 'Hurt', r[7][:4], 12, False, []), ('Knockback', 'Hurt', r[7][:4], 9, False, []), ('Death', 'Death', r[9], 7, False, [])]
    base = os.path.join(ROOT, 'Assets', 'Art', 'Characters', KEY); man = []
    for name, cat, fs, fps, loop, ev in C:
        for d in ('Left', 'Right'):
            rel = f'{cat}/{KEY}_{name}_{d}.png'; os.makedirs(os.path.join(base, cat), exist_ok=True); strip(fs, d == 'Left').save(os.path.join(base, rel))
            man.append(dict(name=name, dir=d, file=rel, frames=len(fs), seq=list(range(len(fs))), fps=float(fps), loop=loop, size=[CELL * len(fs), CELL], events=ev))
    json.dump(dict(character=KEY, source='side-view, drawn by Tools/CharAnim/invocador.py (Nuevos sprites/Invocador)', cell=CELL, pivot=[0.5, FOOT / CELL], ppu=16, reach_px=34, body_px=60, clips=man), open(os.path.join(base, f'{KEY}_animations.json'), 'w', encoding='utf-8'), indent=1)
    P = [.5, FOOT / CELL]
    import fix_slicing, glob                                # the sheets already known to Unity keep their id, with the new cell
    for q in glob.glob(os.path.join(base, '*', '*.png')): fix_slicing.fix_sheet(q, CELL, [.5, FOOT / CELL], False)
    return {'pose_teleport': (r[6], P), 'pose_guard': (r[7][4:], P), 'pose_helpless': (r[8][:4], P), 'pose_rage': (r[8][4:], P), 'pose_revive': (r[5], P)}

# ------------------------------------------------------------------ effects
def crop(im, n, x=56, y=52): return im.crop((x + O - n // 2, y + O - n // 2, x + O - n // 2 + n, y + O - n // 2 + n))
def ell(d, x, y, a, b, c): d.ellipse(p((x - a, y - b), (x + a, y + b)), fill=c)
FACE = [".mmmm..", "mwwwwm.", "mwkwkwm", "mwkwkwm", "mwwwwwm", ".mwkwm.", "..mmm.."]
def face(im, x, y, c=(M2, M4)): v.stamp(im, FACE, x - 3, y - 3, {'m': c[0], 'w': c[1], 'k': K})
def flames(d, x, y, r, t, dx=0, dy=-1, L=14, n=9):
    for i in range(n):
        g = i * 2.4 + t * .9; q = (i / n); k = r * (1 - q) ** .8; a = x + dx * L * q + sin(g) * r * .35; b = y + dy * L * q + cos(g) * r * .3
        ell(d, a, b, k, k, M1)
    for i in range(n - 2):
        q = i / n; k = r * .62 * (1 - q); ell(d, x + dx * L * .7 * q + sin(t + i) * r * .15, y + dy * L * .7 * q, k, k, M2)

def fx():
    F = {}; C, B, G = [.5, .5], None, lambda n: [.5, 4 / n]
    def seq(name, n, size, piv, fn, y=52):
        out = []
        for t in range(n): im, d = layer(); im = fn(im, d, t) or im; out.append(crop(im, size, 56, y))
        F[name] = (out, piv)
    def skull(im, d, t):
        flames(d, 56, 52, 7, t, -1, 0, 13); im = outline(im); d = ImageDraw.Draw(im); ell(d, 58, 51, 6, 5, B1); ell(d, 57, 53, 5, 3, B2); d.rectangle(p((59, 56), (63, 57)), fill=B2)
        d.rectangle(p((60, 50), (62, 52)), fill=K); d.point(p((61, 51)), fill=M3); d.rectangle(p((56, 50), (57, 52)), fill=K); d.point(p((57, 51)), fill=M2); d.point(p((60, 57), (62, 57), (64, 53)), fill=K); return im
    seq('skull', 6, 40, C, skull)
    def burst(im, d, t):
        r = 4 + t * 3.6
        for i in range(12): g = i * pi / 6 + .2; k = max(.8, 5 - t * .7); ell(d, 56 + cos(g) * r, 52 + sin(g) * r, k, k, (M1, R3)[i % 2])
        if t < 5: ell(d, 56, 52, max(1, 11 - t * 2.2), max(1, 11 - t * 2.2), M2); ell(d, 56, 52, max(1, 7 - t * 1.6), max(1, 7 - t * 1.6), M4)
        for i in range(8): g = i * pi / 4 + .5; q = r + 5; d.line(p((56 + cos(g) * q, 52 + sin(g) * q), (56 + cos(g) * (q + 3), 52 + sin(g) * (q + 3))), fill=(M3, B1)[i % 2])
        if t > 3: return dissolve(im, (t - 3) * .22, False)
    seq('burst', 7, 72, C, burst)
    def circle(im, d, t):
        k = min(1, (t + 1) / 6); c = M4 if 5 <= t < 8 else M2; n = int(96 * k)
        for R, w, col in ((56, 2, M1), (50, 1, c), (34, 1, M1)):
            for i in range(n): g = i * 2 * pi / 96 + t * .03; ell(d, 56 + cos(g) * R, 52 + sin(g) * R * .5, w * .7, w * .5, col)
        for i in range(int(12 * k)):
            g = i * pi / 6 + t * .03; x, y = 56 + cos(g) * 42, 52 + sin(g) * 21; d.line(p((x - 2, y - 2), (x + 1, y - 2), (x - 1, y + 2), (x + 2, y + 1)), fill=c)
        for i in range(5):
            if t > 3: a, b = pi * 2 * i / 5 - pi / 2, pi * 2 * (i + 2) / 5 - pi / 2; d.line(p((56 + cos(a) * 33, 52 + sin(a) * 16), (56 + cos(b) * 33, 52 + sin(b) * 16)), fill=M1)
        if t > 7: return dissolve(im, (t - 7) * .4, False)
    seq('circle', 10, 128, C, circle)
    def hands(im, d, t):
        up = (.15, .5, 1, 1.05, 1, .95, .6, .2)[t]; ell(d, 56, 72, 17, 5, R0); ell(d, 56, 72, 13, 3.4, M1 if t < 6 else R1); ell(d, 56, 72, 8, 2, M2 if t < 6 else R1); im = outline(im)
        for i, (x, h, s) in enumerate(((46, 22, -4), (66, 24, 5), (56, 34, 0))):
            y = 74 - h * up; q, e = layer(); e.line(p((x, 74), (x + s * .4, (74 + y) / 2), (x + s, y)), fill=B3, width=4); e.line(p((x, 74), (x + s * .4 - 1, (74 + y) / 2), (x + s - 1, y)), fill=B1); im.alpha_composite(outline(q))
            hand(im, x + s, y, -pi / 2 + s * .05, 1.0, (.1, .1, .1, .5, .9, .9, .6, .3)[t] * (1 if i % 2 else -1), (B1, B2, B3), .45, 4)
        q, e = layer()
        for i in range(9): x = 40 + i * 4; e.polygon(p((x - 2, 77), (x, 71 - (i * 5 + t) % 4), (x + 3, 77)), fill=(R2, B4, R1)[i % 3])
        im.alpha_composite(outline(q)); return im
    seq('hands', 8, 64, G(64), hands, y=48)
    def shield(im, d, t, br=0):
        R = 60
        for y in range(-R, R + 1):
            for x in range(-R, R + 1):
                q = (x * x + y * y) ** .5
                if q > R: continue
                c = M3 if q > R - 1.5 else M2 if q > R - 4 else M1 if q > R - 8 and (x + y) % 2 == 0 else M1 if (x * 3 + y * 5 + t * 4) % 23 == 0 else M3 if q > 50 and q < 53 and x < -10 and y < -20 else None
                if c: im.putpixel((56 + x + O, 52 + y + O), c)
        for i in range(5): g = i * 2 * pi / 5 + t * 2 * pi / 40; face(im, 56 + cos(g) * 52, 52 + sin(g) * 52)
    seq('shield', 8, 128, C, shield)
    s0 = [layer()[0]]; shield(s0[0], None, 0)
    def broken(im, d, t):
        im = s0[0].copy(); d = ImageDraw.Draw(im)
        for i in range(7): g = i * .9 + .3; a = (56 + cos(g) * 60, 52 + sin(g) * 60); m = (56 + cos(g + .2) * 40, 52 + sin(g + .2) * 40); d.line(p(a, m, (56 + cos(g - .1) * (40 - t * 8), 52 + sin(g - .1) * (40 - t * 8))), fill=M4, width=1 + (t < 3))
        if t < 2: return im
        o = Image.new('RGBA', v.S); k = t - 1
        for i in range(10):                                         # the shards fly apart
            g0 = i * 36; m = Image.new('L', v.S); ImageDraw.Draw(m).pieslice((56 + O - 90, 52 + O - 90, 56 + O + 90, 52 + O + 90), g0 + 3, g0 + 33, fill=255)
            q = Image.new('RGBA', v.S); q.paste(im, (0, 0), m); g = (g0 + 18) * pi / 180; o.alpha_composite(q.transform(v.S, Image.AFFINE, (1, 0, -cos(g) * k * 1.6, 0, 1, -sin(g) * k * 1.6 - k * k * .5)))
        return dissolve(o, k * .15, False)
    seq('shieldbreak', 8, 128, C, broken)
    def fall(im, d, t):
        if t < 4:
            y = (4, 24, 46, 64)[t]; flames(d, 56, y, 6, t, 0, -1, 20); im = outline(im); face(im, 56, y); return im
        k = t - 4; ell(d, 56, 74, 10 + k * 5, 4 + k * 1.6, M1); ell(d, 56, 74, 7 + k * 4, 2.6 + k, M3 if k < 2 else R1)
        for i in range(9): x = 40 + i * 4; h = (20, 26, 16, 7)[k] * (1 - abs(i - 4) / 6); d.polygon(p((x - 2, 75), (x, 75 - h), (x + 2, 75)), fill=(M1, M2)[i % 2]); d.line(p((x, 75), (x, 75 - h * .5)), fill=M4)
        return dissolve(im, k * .16, False) if k > 1 else im
    seq('soulfall', 8, 88, G(88), fall, y=36)
    def pillar(im, d, t):
        h = (18, 55, 84, 88, 86, 80, 60, 30)[t]; w = (5, 9, 13, 14, 13, 12, 9, 5)[t]
        for i in range(int(h / 4)): y = 78 - i * 4; q = i * 4 / h; k = w * (1.1 - q * .75) + 2 * sin(i * 1.3 + t * 2); ell(d, 56 + 3 * sin(i * .8 + t * 1.7), y, k, 5, M1)
        for i in range(int(h / 5)): y = 77 - i * 4; q = i * 5 / h; k = w * .62 * (1.05 - q); ell(d, 56 + 2 * sin(i * .8 + t * 1.7), y, k, 4, M2)
        for i in range(int(h / 9)): y = 77 - i * 4; ell(d, 56 + sin(i + t), y, w * .28 * (1 - i * 9 / h), 3, M4)
        im = outline(im, R1)
        for i in range(3):
            y = 66 - ((i * 28 + t * 9) % 80)
            if 78 - y < h - 8: face(im, 56 + 7 * sin(i * 2 + t), y)
        return im
    seq('pillar', 8, 104, G(104), pillar, y=30)
    def page(im, d, t):
        w = (7, 4, 1.5, 5)[t]; d.polygon(p((56 - w, 45), (56 + w, 47), (56 + w, 59), (56 - w, 57)), fill=B1 if t < 3 else B2); im = outline(im); d = ImageDraw.Draw(im)
        if w > 2:
            for i in (0, 3, 6): d.line(p((56 - w + 2, 49 + i), (56 + w - 2, 49.6 + i)), fill=M1)
        return im
    seq('page', 4, 24, C, page)
    def ghost(im, d, t): flames(d, 54, 52, 5, t, -1, 0, 9, 6); im = outline(im, R1); face(im, 57, 52); return im
    seq('ghost', 4, 32, C, ghost)
    def link(im, d, t): (d.ellipse(p((52, 50), (60, 54)), outline=B2, width=2) if t == 0 else d.line(p((52, 52), (60, 52)), fill=B3, width=2)); return outline(im)
    seq('chain', 2, 12, C, link)
    def lock(im, d, t):
        ell(d, 56, 50, 8, 7, B1); d.rectangle(p((51, 55), (61, 60)), fill=B2); d.ellipse(p((50, 38), (62, 50)), outline=B3, width=2); shade(im, None, B3, 1, 1); im = outline(im); d = ImageDraw.Draw(im)
        for x in (52, 59): d.rectangle(p((x - 1, 49), (x + 1, 52)), fill=K); d.point(p((x, 50 + t % 2)), fill=M3)
        for x in (52, 55, 58, 61): d.line(p((x, 57), (x, 60)), fill=K)
        return im
    seq('lock', 2, 32, C, lock)
    def altar(im, d, t):
        ell(d, 56, 77, 13, 3.6, R1); d.rectangle(p((51, 50), (60, 77)), fill=B1); d.rectangle(p((57, 50), (60, 77)), fill=B2); d.polygon(p((47, 77), (51, 66), (60, 68), (65, 77)), fill=B2); d.line(p((50, 52), (50, 63)), fill=B1, width=2); d.line(p((61, 53), (61, 60)), fill=B3)
        im = outline(im); v.flame(im, 55, 48, 5, t); v.flame(im, 56, 48, 3, t + 1); return im
    seq('altar', 4, 64, G(64), altar, y=48)
    return F

def sheet(F, out):
    """contact sheet with cyan lines, one effect per row"""
    names = list(F); n = max(len(F[k][0]) for k in names); w = 128; L = 4; im = Image.new('RGB', (n * (w + L) + L, len(names) * (w + L) + L), (0, 255, 255))
    for r, k in enumerate(names):
        for c in range(n):
            q = Image.new('RGBA', (w, w), (0, 255, 0, 255))
            if c < len(F[k][0]): f = F[k][0][c]; q.alpha_composite(f, ((w - f.width) // 2, (w - f.height) // 2)) if f.width <= w else None
            im.paste(q.convert('RGB'), (L + c * (w + L), L + r * (w + L)))
    im.save(out); print(out, im.size, names)

def main():
    F = fx(); sheet(F, os.path.join(ROOT, 'Nuevos sprites', 'Invocador', 'hoja2_efectos.png'))
    if '--hoja' in sys.argv: return
    F.update(character(v.frames()))
    import fix_slicing
    RES = os.path.join(ROOT, 'Assets', 'Game', 'Resources'); out = os.path.join(RES, 'SummonerFx'); os.makedirs(out, exist_ok=True)
    tmpl = open(os.path.join(RES, 'Fx2', 'arcane_anim_48x48.png.meta'), encoding='utf-8').read(); first = tmpl.split('guid: ')[1].split('\n')[0]
    for k, (fs, piv) in F.items():
        q = os.path.join(out, k + '.png'); strip(fs).save(q); m = q + '.meta'
        old = open(m, encoding='utf-8').read() if os.path.exists(m) else ''
        open(m, 'w', encoding='utf-8', newline='\n').write(tmpl.replace(first, old.split('guid: ')[1].split('\n')[0] if 'guid: ' in old else uuid.uuid4().hex))
        print(k, len(fs), 'x', fs[0].width, fix_slicing.fix_sheet(q, fs[0].width, piv, False))
if __name__ == '__main__': main()
