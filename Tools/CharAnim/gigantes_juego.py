"""Los tres gigantes en el juego: hojas de animacion, posturas y efectos de sus peleas (dibujo: gigantes.py).
  python Tools/CharAnim/gigantes_juego.py          escribe Assets/Art/Characters/<id> y Resources/GiantFx
  python Tools/CharAnim/gigantes_juego.py --hoja   solo las hojas de efectos en Nuevos sprites/<jefe>/hoja2_efectos.png
Despues, en Unity: Tools > Game > Build Game."""
import glob, json, os, sys, uuid
from math import sin, cos, pi
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image, ImageDraw, ImageOps
import gigantes as g
from gigantes import O, GY, K, CELL, FOOT, ROOT, PAL, layer, p, ell, poly, lines, rock, crystal, blaze, outline, axe, trident, dissolve
ID = {'madre': 'BossBloodMother', 'golem': 'BossFrostColossus', 'orco': 'BossOrcWarlord', 'diablo': 'HellDevil', 'dragon': 'HellDragon', 'titan': 'HellTitan', 'general': 'HellGeneral'}
CEN, X0 = [.5, .5], 52
GR = lambda n: [.5, 4 / n]
def strip(fs, left=False):
    w, h = fs[0].size; im = Image.new('RGBA', (w * len(fs), h))
    for i, f in enumerate(fs): im.paste(ImageOps.mirror(f) if left else f, (i * w, 0))
    return im
E = lambda f, a: dict(frame=f, fn='AnimEvent', arg=a)

def character(kind, fr):
    key = ID[kind]; r = [[g.cell_of(f) for f in row] for row in fr]; hit = lambda n, k: [E(k - 1, 'Anticipation'), E(k, 'HitOn'), E(k + 1, 'HitOff'), E(n - 1, 'End')]
    C = [('Idle', 'Idle', r[0], 7, True, []), ('Walk', 'Walk', r[1], 9, True, []), ('Run', 'Run', r[1], 13, True, []),
         ('PrepareAttack', 'Attack', r[2][:3], 9, False, [E(0, 'Telegraph')]), ('Attack', 'Attack', r[2][3:6], 13, False, [E(0, 'HitOn'), E(2, 'HitOff')]), ('AttackRecovery', 'Attack', r[2][6:], 6, False, [E(1, 'End')]),
         ('HeavyAttack', 'Attack', r[3], 11, False, hit(8, 4)), ('SpecialAttack', 'Special', r[4], 12, False, [E(2, 'Anticipation'), E(4, 'Projectile'), E(7, 'End')]),
         ('CastSpell', 'Special', r[5], 9, False, [E(7, 'End')]), ('Dodge', 'Combat', r[6], 14, False, []), ('Roll', 'Combat', r[6], 14, False, []),
         ('Block', 'Combat', r[7][5:], 6, False, []), ('BlockHit', 'Combat', [r[7][6], r[7][5]], 12, False, []), ('Hurt', 'Hurt', r[7][:4], 12, False, []), ('Knockback', 'Hurt', r[7][:4], 9, False, []), ('Death', 'Death', r[9], 7, False, [])]
    base = os.path.join(ROOT, 'Assets', 'Art', 'Characters', key); man = []; want = set()
    for name, cat, fs, fps, loop, ev in C:
        for d in ('Left', 'Right'):
            rel = f'{cat}/{key}_{name}_{d}.png'; want.add(rel); os.makedirs(os.path.join(base, cat), exist_ok=True); strip(fs, d == 'Left').save(os.path.join(base, rel))
            man.append(dict(name=name, dir=d, file=rel, frames=len(fs), seq=list(range(len(fs))), fps=float(fps), loop=loop, size=[CELL * len(fs), CELL], events=ev))
    json.dump(dict(character=key, source='side-view, drawn by Tools/CharAnim/gigantes.py (Nuevos sprites/%s)' % g.NAMES[kind], cell=CELL, pivot=[0.5, FOOT / CELL], ppu=16, reach_px=40, body_px=64, clips=man), open(os.path.join(base, f'{key}_animations.json'), 'w', encoding='utf-8'), indent=1)
    import fix_slicing
    for q in glob.glob(os.path.join(base, '*', '*.png')):
        if os.path.relpath(q, base).replace('\\', '/') not in want: print('sobra', q); continue
        fix_slicing.fix_sheet(q, CELL, [.5, FOOT / CELL], False)
    P = [.5, FOOT / CELL]
    return {'pose_leap': (r[6], P), 'pose_guard': (r[7][4:], P), 'pose_helpless': (r[8][:4], P), 'pose_rage': (r[8][4:], P), 'pose_roar': (r[5], P), 'pose_strike': (r[2], P)}

def fx(kind):
    F = {}; c = PAL[kind]; a, m = c['a'], c['m']; kind = g.BODY.get(kind, kind)
    def seq(name, n, size, piv, fn, y=52):
        out = []
        for t in range(n):
            im, d = layer(); im = fn(im, d, t) or im; x, Y = X0 + O - size // 2, y + O - size // 2; out.append(im.crop((x, Y, x + size, Y + size)))
        F[name] = (out, piv)
    base = lambda n: 52 + n // 2 - 4                          # ground row of a cell of n px centred on y 52
    def ring(d, R, w, col, k=1.0, off=0):
        n = int(R * 4)
        for i in range(int(n * k)): h = i * 2 * pi / n + off; ell(d, X0 + cos(h) * R, 52 + sin(h) * R * .5, w * .7, w * .5, col)
    if kind == 'madre': import madre; madre.fx(seq, GR, CEN, X0, base)
    if kind == 'golem':
        def spike(im, d, t):
            b = base(80); u = (.25, .7, 1.05, 1, 1, 1, .9, .7)[t]; ell(d, X0, b, 15, 4, m[0])
            for x, L, w, h in ((-9, 34, 5, -20), (9, 38, 5, 17), (-15, 18, 3.4, -42), (15, 20, 3.4, 38), (0, 60, 7, -2)): crystal(im, X0 + x, b + 1, L * u, w, h, m)
            return dissolve(im, (t - 4) * .2, c) if t > 4 else im
        seq('spike', 8, 80, GR(80), spike)
        def block(im, d, t):
            b = base(80); rock(im, X0, b - 6, 24, 10, 7, a)
            for x, L, w, h in ((-13, 40, 7, -12), (13, 38, 7, 11), (-4, 58, 9, -4), (6, 50, 8, 5), (-20, 20, 4, -30), (20, 18, 4, 30)): crystal(im, X0 + x, b - 4, L, w, h, m)
            d = ImageDraw.Draw(im); x, y = ((-6, 40), (6, 30), (-12, 24), (12, 18))[t]; d.line(p((X0 + x - 2, b - y), (X0 + x + 2, b - y)), fill=m[3]); d.line(p((X0 + x, b - y - 2), (X0 + x, b - y + 2)), fill=m[3]); return im
        seq('block', 4, 80, GR(80), block)
        def fall(im, d, t):
            b = base(112)
            if t < 4:
                y = b - (92, 66, 38, 12)[t]; lines(im, [((X0 - 8, y - 26), (X0 - 8, y - 14)), ((X0 + 8, y - 28), (X0 + 8, y - 14)), ((X0, y - 36), (X0, y - 18))], m[1]); crystal(im, X0 - 5, y - 10, 24, 5, 172, m); crystal(im, X0 + 5, y - 10, 28, 6, 184, m); rock(im, X0, y - 12, 14, 9, 9, a); return im
            k = t - 4; ell(d, X0, b, 12 + k * 7, 3 + k * 1.4, m[1] if k < 2 else m[0])
            for i in range(9): h = -pi * (i + .5) / 9; r = 10 + k * 9; crystal(im, X0 + cos(h) * r, b + sin(h) * r * .9 + k * k * 1.5, 9 - k, 2.4, i * 50 + k * 30, m)
            return dissolve(im, k * .2, c) if k > 1 else im
        seq('fall', 8, 112, GR(112), fall)
        def shard(im, d, t): crystal(im, X0 - 13, 52, 27, 5, 90, m); d = ImageDraw.Draw(im); d.line(p((X0 - 17 - t, 50), (X0 - 13, 51)), fill=m[2]); d.line(p((X0 - 16, 54), (X0 - 13 - t % 2, 53)), fill=m[1]); return im
        seq('shard', 4, 40, CEN, shard)
        def gust(im, d, t):
            for i in range(7):
                y = 34 + i * 6; x = X0 - 40 + (i * 23 + t * 15) % 70; d.line(p((x, y), (x + 16, y - 1), (x + 24, y + 1)), fill=m[2 + i % 2], width=1 + i % 2); d.point(p((x + 29, y), (x - 5, y + 2)), fill=m[3])
        seq('gust', 5, 96, CEN, gust)
        def shell(im, d, t):
            R = 48
            for i in range(10): h = i * pi / 5 + .15; r = R + (0 if t < 2 else (t - 1) * 7); crystal(im, X0 + cos(h) * r, 52 + sin(h) * r * .95 + (t > 1) * t * t * .6, 17, 5, h * 180 / pi + 90 + 60 + t * 20 * (t > 1), m)
            return dissolve(im, (t - 3) * .22, c) if t > 3 else im
        seq('shatter', 7, 160, CEN, shell)
    if kind == 'orco':
        def spin(im, d, t):
            axe(im, X0 - 8 * sin(t * pi / 4), 52 + 8 * cos(t * pi / 4), t * 45, 1, t, c)
            for i in range(6): h = t * pi / 4 - 1.2 - i * .22; q, e = layer(); ell(e, X0 + cos(h) * 36, 52 + sin(h) * 36, 2.6 - i * .4, 2.6 - i * .4, m[2 if i < 2 else 1]); im.alpha_composite(q)
            return im
        seq('axe', 8, 96, CEN, spin)
        def banner(im, d, t):
            b = base(96); w = sin(t * pi / 2) * 3; rock(im, X0 - 9, b - 4, 9, 6, 5, (K, *c['i'])); rock(im, X0 + 9, b - 4, 10, 6, 6, (K, *c['i'])); lines(im, [((X0, b), (X0, b - 80))], K, 6); lines(im, [((X0, b), (X0, b - 80))], c['d'][2], 4); lines(im, [((X0 - 20, b - 68), (X0 + 20, b - 68))], K, 5); lines(im, [((X0 - 20, b - 68), (X0 + 20, b - 68))], c['d'][2], 3)
            poly(im, ((X0 - 17, b - 66), (X0 + 17, b - 66), (X0 + 15 + w, b - 30), (X0 + 8 + w, b - 36), (X0 + w, b - 24), (X0 - 8 + w, b - 36), (X0 - 15 + w, b - 28)), m[0], m[1], g.H('4A0F12'), 3)
            for x, y, k in ((X0 + w * .5, b - 50, 1), (X0, b - 82, .8)):
                q, e = layer(); ell(e, x, y, 8 * k, 7 * k, c['b'][2]); e.rectangle(p((x - 4 * k, y + 5 * k), (x + 4 * k, y + 9 * k)), fill=c['b'][1]); e.rectangle(p((x - 5 * k, y), (x - 2 * k, y + 2 * k)), fill=K); e.rectangle(p((x + 2 * k, y), (x + 5 * k, y + 2 * k)), fill=K); im.alpha_composite(outline(q))
            return im
        seq('banner', 4, 96, GR(96), banner)
        E_ = tuple(map(g.H, ('2B1C16', '4A3226', '6E4C38', '96704F', 'C79A6A')))
        def crack(im, d, t):
            b = base(80); u = (.3, .8, 1.1, 1, .95, .8, .55, .3)[t]; ell(d, X0, b, 18, 4.5, E_[0])
            for i, (x, h, r) in enumerate(((-12, 18, 8), (12, 20, 8), (0, 34, 10), (-5, 12, 7), (7, 10, 7))): rock(im, X0 + x, b - h * u, r, r * 1.5, 300 + i, E_, None, x * .02)
            for i in range(6): h = -pi * (i + .5) / 6; r = 12 + t * 5; rock(im, X0 + cos(h) * r, b + sin(h) * r + t * t * .6, 3, 2.6, 320 + i, E_)
            return dissolve(im, (t - 4) * .24, {'m': (E_[2], E_[3])}) if t > 4 else im
        seq('crack', 8, 80, GR(80), crack)
        def dust(im, d, t):
            b = 52
            for i in range(16): h = i * pi / 8 + .1; r = 16 + t * 9; k = max(1, 11 - t * 1.4); ell(d, X0 + cos(h) * r, b + sin(h) * r * .5 - t, k, k * .8, E_[2 + i % 2])
            for i in range(16): h = i * pi / 8 + .1; r = 15 + t * 9; k = max(.6, 7 - t); ell(d, X0 + cos(h) * r - 1, b + sin(h) * r * .5 - t - 2, k, k * .7, E_[4])
            return dissolve(im, max(0, t - 2) * .2, {'m': (E_[2], E_[3])}) if t > 2 else im
        seq('dust', 7, 176, CEN, dust)
        def roar(im, d, t):
            for i in range(3):
                R = 14 + ((t * 9 + i * 18) % 54); w = 3 if R < 45 else 2
                for h in range(-55, 56, 3):
                    if (h // 11 + t) % 3: q = h * pi / 180; ell(d, X0 - 30 + cos(q) * R, 52 + sin(q) * R, w * .6, w * .6, m[1 + i % 2])
        seq('roar', 6, 96, CEN, roar)
    if kind == 'dragon':
        def ball(im, d, t):
            blaze(im, X0 - 5, 54, 11, t, m, .1); q, e = layer()
            for i in range(8): k = 9 * (1 - i / 8); ell(e, X0 - 2 - i * 3.4, 52 + sin(t * 1.4 + i) * 1.8, k, k, m[0] if i > 3 else m[1] if i > 1 else m[2])
            im.alpha_composite(q); im = outline(im, a[0]); d = ImageDraw.Draw(im); ell(d, X0 + 1, 52, 4, 4, m[3]); return im
        seq('ball', 6, 64, CEN, ball)
        def breath(im, d, t):
            for i in range(26):
                q = ((i / 26) + t * .125) % 1; w = 4 + q * 19; y = 52 + sin(i * 2.4 + t * .6) * w * .7; x = X0 - 60 + q * 118; r = 3 + q * 9
                for col, k in ((m[0], 1), (m[1], .72), (m[2], .44), (m[3], .2 * (1 - q))): ell(d, x - (1 - k) * 4, y, r * k, r * k * .85, col)
            return outline(im, a[0])
        seq('breath', 8, 160, CEN, breath)
        def rockfall(im, d, t):
            b = base(112); E_ = (K, *c['i'])
            if t < 4:
                y = b - (92, 66, 38, 14)[t]; blaze(im, X0, y - 8, 12, t, m, 1.6); rock(im, X0, y, 13, 12, 500, E_, m[2], t * .5); return im
            k = t - 4; ell(d, X0, b, 14 + k * 7, 4 + k * 1.4, m[1] if k < 2 else m[0]); blaze(im, X0, b - 2, 15 - k * 3, t, m, 1.7)
            for i in range(9): h = -pi * (i + .5) / 9; r = 10 + k * 9; rock(im, X0 + cos(h) * r, b + sin(h) * r * .9 + k * k * 1.6, 5 - k * .7, 4.4 - k * .7, 510 + i, E_, m[1])
            return im
        seq('meteor', 8, 112, GR(112), rockfall)
    if kind in ('diablo', 'dragon'):
        def skull(im, d, t):
            blaze(im, X0 - 4, 54, 9, t, m, .1); im2 = Image.new('RGBA', im.size); q, e = layer()
            for i in range(7): k = 7 * (1 - i / 7); ell(e, X0 - 4 - i * 3, 52 + sin(t * 1.4 + i) * 1.5, k, k, m[0] if i > 2 else m[1])
            im2.alpha_composite(q); im2 = outline(im2); d = ImageDraw.Draw(im2); ell(d, X0 + 2, 51, 6, 5, c['b'][2]); d.rectangle(p((X0 + 1, 56), (X0 + 6, 57)), fill=c['b'][1])
            for x in (X0 + 1, X0 + 5): d.rectangle(p((x - 1, 50), (x, 52)), fill=K); d.point(p((x, 51)), fill=m[2])
            d.line(p((X0 - 1, 46), (X0 - 4, 42), (X0 - 3, 39)), fill=c['b'][0], width=2); d.line(p((X0 + 5, 46), (X0 + 9, 43), (X0 + 9, 39)), fill=c['b'][0], width=2); return im2
        seq('skull', 6, 48, CEN, skull)
        def tri(im, d, t):
            b = base(128); y = (b - 100, b - 62, b - 34, b - 30, b - 30, b - 30, b - 30, b - 30)[t]
            if t < 3: lines(im, [((X0 + x, y - 30), (X0 + x, y - 60)) for x in (-9, 0, 9)], m[1], 2)
            if t >= 2: k = t - 2; q, e = layer(); ell(e, X0, b - 1, 12 + k * 4, 4 + k, m[0]); ell(e, X0, b - 1, 8 + k * 3, 2.6 + k * .7, m[2] if k < 2 else m[0]); im.alpha_composite(q)
            trident(im, X0, y, 180, 1, t, c); 
            if t >= 2:
                for x in (-10, 0, 10): blaze(im, X0 + x, b - 2, (9, 11, 9, 7, 5, 3)[t - 2], t + x, m, 1.2)
            return dissolve(im, (t - 5) * .3, c) if t > 5 else im
        seq('trident', 8, 128, GR(128), tri)
        def pillar(im, d, t):
            b = base(128); h = (20, 62, 100, 112, 110, 100, 74, 36)[t]; w = (6, 11, 16, 17, 16, 14, 10, 6)[t]
            for col, k, H_ in ((m[0], 1, 1), (m[1], .7, .86), (m[2], .42, .7), (m[3], .2, .5)):
                for i in range(int(h * H_ / 4)): y = b - 2 - i * 4; q = i * 4 / (h * H_); r = w * k * (1.1 - q * .7) + 1.5 * sin(i * 1.3 + t * 2) * k; ell(d, X0 + 3 * sin(i * .8 + t * 1.7) * q, y, max(.7, r), 4.5 * k + 1, col)
            return outline(im, a[0])
        seq('pillar', 8, 128, GR(128), pillar)
        def fissure(im, d, t):
            b = base(80); u = (.2, .7, 1.1, 1, .9, .7, .4, .2)[t]; ell(d, X0, b - 1, 19, 4.6, K); ell(d, X0, b - 1, 16, 3.4, m[0]); ell(d, X0, b - 1, 11, 2, m[2])
            for x, r in ((-11, 7), (11, 7), (0, 11)): blaze(im, X0 + x, b - 3, r * u, t + x, m, 1.5)
            for i in range(5): h = -pi * (i + .5) / 5; r = 10 + t * 6; rock(im, X0 + cos(h) * r, b + sin(h) * r + t * t * .6, 3, 2.6, 400 + i, (c['d'][0], *c['i']))
            return dissolve(im, (t - 5) * .3, c) if t > 5 else im
        seq('fissure', 8, 80, GR(80), fissure)
        def sigil(col, star):
            def f(im, d, t):
                ring(d, 50, 2, col[1], 1, 0); ring(d, 44, 1, col[2]); ring(d, 28, 1, col[0])
                for i in range(12): h = i * pi / 6 + t * pi / 48; x, y = X0 + cos(h) * 36, 52 + sin(h) * 18; d.line(p((x - 2, y - 2), (x + 2, y - 1), (x - 1, y + 2)), fill=col[1 + i % 2])
                for i in range(star): u, w = 2 * pi * i / star - pi / 2, 2 * pi * (i + star // 2) / star - pi / 2; d.line(p((X0 + cos(u) * 27, 52 + sin(u) * 13), (X0 + cos(w) * 27, 52 + sin(w) * 13)), fill=col[1])
                for i in range(8): x = X0 - 42 + (i * 31) % 84; y = 52 - (i * 13 + t * 4) % 30; d.line(p((x, y), (x, y - 2)), fill=col[2])
            return f
        seq('sigil_gold', 8, 128, CEN, sigil(c['g'], 6)); seq('sigil_red', 8, 128, CEN, sigil(m, 5))
        def bat(im, d, t):
            ell(d, X0, 55, 17, 7, K); 
            for s in (-1, 1): w = (0, 5, 8, 5)[t]; d.polygon(p((X0 + s * 6, 53), (X0 + s * 24, 47 - w + 4), (X0 + s * 42, 52 - w + 4), (X0 + s * 34, 59), (X0 + s * 24, 57), (X0 + s * 15, 62)), fill=K)
        seq('shadow', 4, 96, CEN, bat)
    return F

def sheet(kind, F):
    n = max(len(f) for f, _ in F.values()); w = 176; L = 4; im = Image.new('RGB', (n * (w + L) + L, len(F) * (w + L) + L), (0, 255, 255))
    for r, k in enumerate(F):
        for i in range(n):
            q = Image.new('RGBA', (w, w), (0, 255, 0, 255))
            if i < len(F[k][0]): f = F[k][0][i]; q.alpha_composite(f, ((w - f.width) // 2, (w - f.height) // 2))
            im.paste(q.convert('RGB'), (L + i * (w + L), L + r * (w + L)))
    out = os.path.join(ROOT, 'Nuevos sprites', g.NAMES[kind], 'hoja2_efectos.png'); im.save(out); print(kind, list(F), im.size)

def main():
    kinds = [k for k in PAL if k in sys.argv] or list(PAL)
    for kind in kinds:
        F = fx(kind); sheet(kind, F)
        if '--hoja' in sys.argv: continue
        F.update(character(kind, g.sheet(kind))); import fix_slicing
        RES = os.path.join(ROOT, 'Assets', 'Game', 'Resources'); out = os.path.join(RES, 'GiantFx'); os.makedirs(out, exist_ok=True)
        tmpl = open(os.path.join(RES, 'Fx2', 'arcane_anim_48x48.png.meta'), encoding='utf-8').read(); first = tmpl.split('guid: ')[1].split('\n')[0]
        for k, (fs, piv) in F.items():
            q = os.path.join(out, f'{kind}_{k}.png'); strip(fs).save(q); mt = q + '.meta'; old = open(mt, encoding='utf-8').read() if os.path.exists(mt) else ''
            open(mt, 'w', encoding='utf-8', newline='\n').write(tmpl.replace(first, old.split('guid: ')[1].split('\n')[0] if 'guid: ' in old else uuid.uuid4().hex)); fix_slicing.fix_sheet(q, fs[0].width, piv, False)
        print(kind, len(F), 'hojas')
if __name__ == '__main__': main()
