"""EL ESPECTRO FATUO, AZOTE DE VALGRIMM (user, 2026-12-26: "dibuja y haz algo con esto"): la lamina que hizo el usuario
(SourceArt/WispWraith/espectro_fatuo_v2.webp) redibujada con la paleta del juego -> Assets/Art/Characters/EspectroFatuo
y sus efectos -> Assets/Game/Resources/EspectroFx.

  python Tools/CharAnim/espectro.py [carpeta de salida para mirar]

La lamina tiene fondo negro y rejilla morada, y el negro de la tunica se confunde con el fondo. Aqui se separa la figura, se rellena
su tela negra, cada pixel toma uno de los colores del juego, se le pone contorno de un pixel y ojos de fuego. Un pixel del
dibujo es un pixel del juego. El fuego fatuo pequeño que anda por el mundo (WispWraith) es otra criatura y no cambia.
"""
import json, os, shutil, sys
import numpy as np
from PIL import Image
from scipy import ndimage as nd

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
SRC = os.path.join(ROOT, 'SourceArt', 'WispWraith', 'espectro_fatuo_v2.webp')
KEY, CELL, BELOW, COLS = 'EspectroFatuo', 208, 30, 8
LOOK = sys.argv[1] if len(sys.argv) > 1 else None
OUT = os.path.join(LOOK or os.path.join(ROOT, 'Assets', 'Art', 'Characters'), KEY)
FX = os.path.join(LOOK, 'EspectroFx') if LOOK else os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'EspectroFx')
hexes = lambda s: np.array([[int(c[i:i + 2], 16) for i in (0, 2, 4)] for c in s.split()], float)
INK = np.array([7, 9, 16])
CLOTH = hexes('070910 0d1826 112a42 173f5e 1f5778 2f7690 4fa0a8')
BONE = hexes('070910 3a2f30 6b5a50 9a8772 c4b293 e6d9b8 faf3dc')
FIRE = hexes('0b3d1a 14701f 24a524 55d62a 9cf23c dcff86 fbffe0')
B8 = np.ones((3, 3))
# banda -> (y0, y1, x0, x1) de su recuadro en la lamina
BANDS = dict(Idle=(54, 183, 8, 645), Walk=(53, 184, 665, 1193), Run=(252, 388, 8, 647), Jump=(254, 390, 665, 1193), Attack=(454, 629, 8, 682),
             Special=(455, 629, 698, 1193), Hurt=(691, 835, 8, 396), Die=(691, 835, 423, 827), Recover=(691, 835, 847, 1193))


def sheet():
    return np.array(Image.open(SRC).convert('RGB')).astype(int)


def is_grid(a):
    return (a[..., 2] > a[..., 1] + 32) & (a[..., 0] > a[..., 1] + 14) & (a[..., 2] > a[..., 0] + 18)


def cells(im, y0, y1, x0, x1, extra=None):
    """los cuadros de una banda, cortados por las lineas moradas; la linea se borra copiando el pixel de al lado"""
    b = im[y0:y1, x0:x1]
    col = is_grid(b).mean(0) > .45
    lb, n = nd.label(nd.binary_dilation(col, iterations=1))
    mids = [int(round(s[0].start + s[0].stop) / 2) for s in nd.find_objects(lb)]
    cuts = [m for m in mids]
    g = is_grid(b)
    for x in range(1, b.shape[1]): b[g[:, x], x] = b[g[:, x], x - 1] if 12 < x < b.shape[1] - 12 else 0
    out = [(p, q) for p, q in zip(cuts, cuts[1:]) if q - p > 30]
    return [b[:, p + 3:q - 2 + (extra or {}).get(i, 0)].copy() for i, (p, q) in enumerate(out)]


def ramp(pal, v, lo, hi):
    t = np.clip((v - lo) / (hi - lo), 0, .9999)
    return pal[(t * len(pal)).astype(int)]


def plug(mask, most=12):
    """tapa los agujeritos de una llama"""
    lb, n = nd.label(nd.binary_fill_holes(mask) & ~mask); s = nd.sum(lb > 0, lb, range(1, n + 1)) if n else []
    return np.isin(lb, [i + 1 for i in range(n) if s[i] <= most])


def soft(v, mask, hole):
    """el tono de un agujero tapado: el de la llama que lo rodea"""
    ok = (mask & ~hole).astype(float); return np.where(hole, nd.gaussian_filter(v * ok, 1.5) / np.maximum(nd.gaussian_filter(ok, 1.5), .02), v)


def drop(mask, least):
    lb, n = nd.label(mask, B8)
    if not n: return mask
    s = nd.sum(mask, lb, range(1, n + 1))
    return mask & ~np.isin(lb, [i + 1 for i in range(n) if s[i] < least])


def calm(idx, mask, n):
    """un pixel suelto toma el tono que mas se repite a su alrededor"""
    K = np.array([[1, 1, 1], [1, 0, 1], [1, 1, 1]])
    v = np.stack([nd.convolve(((idx == c) & mask).astype(int), K) for c in range(n)], -1)
    own = np.take_along_axis(v, idx[..., None], -1)[..., 0]
    return np.where((own <= 1) & mask & (v.max(-1) >= 3), v.argmax(-1), idx)


def tones(pal, v, lo, hi, mask):
    i = (np.clip((v - lo) / (hi - lo), 0, .9999) * len(pal)).astype(int)
    return pal[calm(calm(i, mask, len(pal)), mask, len(pal))]


def draw(f, tail=False):
    """un cuadro de la lamina -> RGBA limpio"""
    f = np.pad(f, ((8, 8), (8, 8), (0, 0))); f[is_grid(f)] = 0
    r, g, b = f[..., 0], f[..., 1], f[..., 2]; mx = f.max(-1)
    green = (g > r + 22) & (g > b + 22) | ((g > 165) & (b < 150) & (g >= r))
    fire = green & (g > 78)
    core = (mx > 200) & (r > 185) & (g > 205) & nd.binary_dilation((g > 180) & (b < 150) & (g > b + 60), B8, iterations=9) & (g >= r - 2)       # el corazon blanco de la llama
    bone = (r > 70) & (r >= g - 6) & (r >= b - 6) & ~fire
    bone = drop(bone, 5)
    lb, n = nd.label(nd.binary_dilation(bone, B8), B8)                                # blanco rodeado de verde: corazon de llama, no hueso
    for q in range(1, n + 1):
        m = lb == q; ring = nd.binary_dilation(m, B8, iterations=2) & ~m
        if (green & ring).sum() > .55 * ring.sum(): bone &= ~m; green |= m & (mx > 120)
    fire = green & (g > 78)
    skullish = nd.binary_dilation(drop(nd.binary_closing(bone, B8), 150), B8, iterations=1)
    fire = drop((fire | core) & ~(bone & skullish), 5)
    bone &= ~fire
    cloth = (b > 34) & (b >= r + 8) & ~fire & ~bone & ((b > g - 4) | (b > 50))
    cloth = drop(cloth, 4)
    colour = cloth | bone
    # la tela negra: lo que queda entre los trozos de color es cuerpo
    pad = nd.binary_dilation(colour, B8, iterations=1)
    body = nd.binary_fill_holes(nd.binary_closing(pad, nd.iterate_structure(nd.generate_binary_structure(2, 1), 5)))
    # por encima de la frente solo hay cuernos: nada de tela entre ellos; el bajo queda en jirones
    by = np.nonzero(bone & skullish)[0]
    if len(by):
        lb, n = nd.label(nd.binary_closing(bone, B8), B8); sk = lb == 1 + int(np.argmax(nd.sum(bone, lb, range(1, n + 1))))
        ys, xs = np.nonzero(sk); brow = ys.min() + int((ys.max() - ys.min()) * .5); zone = np.zeros_like(body); zone[:brow, xs.min() - 3:xs.max() + 4] = True
        body &= ~zone | nd.binary_dilation(bone, nd.generate_binary_structure(2, 1)); cloth &= ~zone; fire &= ~(nd.binary_dilation(zone, B8, iterations=3) & (g < 150))
    ys = np.nonzero(body)[0]
    if len(ys) and ys.max() - ys.min() > 70:
        low = np.zeros_like(body); low[ys.max() - 13:] = True; body &= ~low | nd.binary_closing(pad, nd.iterate_structure(nd.generate_binary_structure(2, 1), 3))
        body = nd.binary_fill_holes(body)
    if tail:                                                                          # la punta negra sobre el fuego del hechizo
        ys, xs = np.nonzero(body); cx = int(np.median(np.nonzero(bone)[1])); t = nd.binary_fill_holes(nd.binary_closing(fire | body, B8, iterations=2)) & ~fire & (mx < 60)
        t[:ys.max() - 14] = False; t[:, :cx - 11] = False; t[:, cx + 12:] = False
        t |= nd.binary_fill_holes(fire | body) & ~fire & (mx < 70) & nd.binary_dilation(body, B8, iterations=9) & (np.arange(len(mx))[:, None] > ys.min() + 34); body |= t; body = nd.binary_closing(body, B8, iterations=2) & ~(fire & ~body)
    lb, n = nd.label(body, B8)
    if n:
        s = nd.sum(cloth | bone, lb, range(1, n + 1)); body &= np.isin(lb, [i + 1 for i in range(n) if s[i] > 60])
    hole = plug(fire) & ~(bone | cloth); fire |= hole
    fire &= ~(body & nd.binary_erosion(body, B8, iterations=3) & (g < 120))
    out = np.zeros((*mx.shape, 4), np.uint8); out[body, :3] = INK; out[body, 3] = 255
    v = .35 * g + .65 * b
    out[..., :3][cloth & body] = tones(CLOTH, v, 14, 165, cloth)[cloth & body]
    silver = cloth & (mx > 150) & (r > 90) & (b >= g - 4); out[..., :3][silver & body] = np.where((mx > 200)[..., None], hexes('e4f1fa')[0], hexes('8cb4d8')[0])[silver & body]
    lum = .4 * r + .4 * g + .2 * b
    out[..., :3][bone & body] = tones(BONE, lum, 30, 240, bone)[bone & body]
    fv = soft(np.where(core, 255, .25 * r + .6 * g + .15 * b), fire, hole)
    out[..., :3][fire] = tones(FIRE, fv, 40, 235, fire)[fire]; out[fire, 3] = 255
    lb, n = nd.label(fire, B8)                                                        # rayas verdes apagadas, restos del borde del dibujo
    if n:
        s, m = nd.sum(fire, lb, range(1, n + 1)), nd.maximum(fv, lb, range(1, n + 1)); dull = np.isin(lb, [i + 1 for i in range(n) if m[i] < 110 or (s[i] < 26 and m[i] < 135)]); out[dull & ~body] = 0; fire &= ~dull
    # contorno entero de un pixel alrededor del cuerpo, nunca por encima del fuego
    ring = body & ~nd.binary_erosion(body, nd.generate_binary_structure(2, 1)); out[ring & ~fire, :3] = INK
    eyes(out, bone & body)
    return out, bone & body, body


def eyes(out, bone):
    """dos brasas verdes en las cuencas de la calavera"""
    lb, n = nd.label(nd.binary_closing(bone, B8), B8)
    if not n: return
    s = nd.sum(bone, lb, range(1, n + 1)); k = 1 + int(np.argmax(s))
    if s[k - 1] < 200: return
    sk = lb == k; ys, xs = np.nonzero(sk); y0, y1 = ys.min(), ys.max(); H = y1 - y0
    hull = nd.binary_fill_holes(nd.binary_closing(np.pad(sk, 9), B8, iterations=6))[9:-9, 9:-9]
    hole = hull & ~bone; hole[:y0 + int(H * .5)] = False; hole[y0 + int(H * .84):] = False
    lb, n = nd.label(nd.binary_erosion(hole, nd.generate_binary_structure(2, 1)))
    if not n: return
    s = nd.sum(hole, lb, range(1, n + 1)); c = nd.center_of_mass(hole, lb, range(1, n + 1))
    good = sorted([(s[i], c[i]) for i in range(n) if s[i] >= 3], reverse=True, key=lambda t: t[0])[:2]
    for _, (y, x) in good:
        y, x = int(round(y)), int(round(x)); out[y, x:x + 2] = [*FIRE[5].astype(int), 255]; out[y + 1, x:x + 2] = [*FIRE[3].astype(int), 255]


def frames(im, band):
    raw = [draw(c, band == 'Special') for c in cells(im, *BANDS[band], extra={5: 14} if band == 'Attack' else None)]
    if band == 'Attack': raw = raw[:-1] + slashes(*raw[-1])
    info = []
    for f, bone, body in raw:
        ys, xs = np.nonzero(body); by, bx = np.nonzero(bone)
        top = by < by.min() + 34
        info.append((xs.mean(), bx[top].mean(), ys.max()))
    lean = np.median([s - c for c, s, _ in info]); floor = max(i[2] for i in info)
    return [put_cell(f, int(round(s - lean)), floor) for (f, _, _), (c, s, _) in zip(raw, info)]


def slashes(f, bone, body):
    """el ultimo recuadro trae los dos tajos juntos: un cuadro para cada uno"""
    c = f[..., :3].astype(int); fire = (f[..., 3] > 0) & ~body; lb, n = nd.label(fire, B8); idx = range(1, n + 1)
    s = nd.sum(fire, lb, idx); cx = [p[1] for p in nd.center_of_mass(fire, lb, idx)]; right = [q.stop for q in (o[1] for o in nd.find_objects(lb))]
    big = sorted(sorted(range(n), key=lambda i: -s[i])[:2], key=lambda i: cx[i]); res = []
    for k in (0, 1):
        keep = [i + 1 for i in range(n) if right[i] > 34 and (i == big[k] or (i not in big and abs(cx[i] - cx[big[k]]) < abs(cx[i] - cx[big[1 - k]])))]
        g = f.copy(); g[fire] = 0; my = np.isin(lb, keep) & fire; y, x = np.nonzero(my); to = x - 40 * k; free = ~body[y, to]; g[y[free], to[free]] = f[y[free], x[free]]; res.append((g, bone, body))
    return res


def put_cell(f, cx, floor):
    o = np.zeros((CELL, CELL, 4), np.uint8); Y, X = np.nonzero(f[..., 3]); y, x = Y - floor + CELL - BELOW, X - cx + CELL // 2
    ok = (y >= 0) & (y < CELL) & (x >= 0) & (x < CELL); o[y[ok], x[ok]] = f[Y[ok], X[ok]]
    if (~ok).sum() > 12: print('  recorta', (~ok).sum())
    return o


def grid(fs):
    h, w = fs[0].shape[:2]; o = np.zeros((h * -(-len(fs) // COLS), w * min(COLS, len(fs)), 4), np.uint8)
    for i, f in enumerate(fs): o[i // COLS * h:(i // COLS + 1) * h, i % COLS * w:(i % COLS + 1) * w] = f
    return Image.fromarray(o, 'RGBA')


def flame(im, x0, y0, x1, y1, w, h, ax=.5, ay=.5, turn=0):
    """un efecto de la lamina, solo fuego, centrado en un hueco de w x h"""
    f = np.pad(im[y0:y1, x0:x1], ((4, 4), (4, 4), (0, 0))); r, g, b = f[..., 0], f[..., 1], f[..., 2]
    m = drop(~is_grid(f) & (g > 60) & (g >= r - 2) & (g > b - 6), 5); hole = plug(m, 40); m |= hole; fv = soft(np.where((r > 185) & (g > 205), 255, .25 * r + .6 * g + .15 * b), m, hole)
    o = np.zeros((*m.shape, 4), np.uint8); o[m, :3] = tones(FIRE, fv, 40, 235, m)[m]; o[m, 3] = 255; o = np.rot90(o, turn)
    ys, xs = np.nonzero(o[..., 3]); o = o[ys.min():ys.max() + 1, xs.min():xs.max() + 1]; c = np.zeros((h, w, 4), np.uint8)
    y, x = int(round((h - o.shape[0]) * ay)), int(round((w - o.shape[1]) * ax)); oy, ox = max(0, -y), max(0, -x); y, x = max(0, y), max(0, x); o = o[oy:oy + h - y, ox:ox + w - x]; c[y:y + o.shape[0], x:x + o.shape[1]] = o
    return c


def effects(im):
    row = lambda L: Image.fromarray(np.concatenate(L, 1), 'RGBA'); os.makedirs(FX, exist_ok=True); S = {}
    S['bolt'] = row([flame(im, a, 1168, b, 1268, 112, 72, .5) for a, b in ((339, 436), (440, 538), (543, 658), (440, 538))])
    S['slash'] = row([flame(im, a, 1168, b, 1268, 100, 96) for a, b in ((663, 743), (885, 984), (1124, 1190))])
    S['burst'] = row([flame(im, *q, 120, 120) for q in ((875, 894, 994, 969), (656, 974, 752, 1107), (757, 974, 871, 1107), (875, 894, 994, 969))])
    S['vortex'] = row([flame(im, 875, 974, 994, 1107, 128, 128, turn=-t) for t in range(4)])
    p = flame(im, 582, 894, 651, 1108, 72, 216, ay=1.); P = []
    for k in (.35, .8, 1., 1., .6):                                                   # la columna sube y se apaga
        q = p.copy(); hide = int(216 * (1 - k)); q[:hide] = 0
        if k < 1: q[hide:hide + 10] = np.where((np.add.outer(np.arange(10), np.arange(72)) % 3 > 0)[..., None], q[hide:hide + 10], 0)
        P.append(q)
    S['pillar'] = row(P)
    for k, v in S.items(): v.save(os.path.join(FX, k + '.png'))
    return S


ev = lambda *L: [dict(frame=f, fn='AnimEvent', arg=a) for f, a in L]


def build(F):
    if os.path.isdir(OUT):
        for r, _, fs in os.walk(OUT):
            for x in fs:
                if x.endswith('.png'): os.remove(os.path.join(r, x))
    out = []

    def put(clip, cat, fs, loop, fps, events=()):
        for side in ('Left', 'Right'):
            rel = f'{cat}/{KEY}_{clip}_{side}.png'; p = os.path.join(OUT, rel); os.makedirs(os.path.dirname(p), exist_ok=True)
            g = grid([f[:, ::-1] for f in fs] if side == 'Left' else fs); g.save(p)
            out.append(dict(name=clip, dir=side, file=rel, frames=len(fs), seq=list(range(len(fs))), fps=float(fps), loop=loop, size=list(g.size), events=list(events)))

    A = F['Attack']; n = len(A) - 1
    slash = ev((0, 'Telegraph'), (4, 'Anticipation'), (6, 'HitOn'), (n, 'HitOff'), (n, 'End'))
    put('Idle', 'Idle', F['Idle'], True, 9); put('Walk', 'Walk', F['Walk'], True, 10); put('Run', 'Run', F['Run'], True, 13)
    put('Attack', 'Attack', A, False, 12, slash); put('HeavyAttack', 'Attack', A, False, 9, slash)
    put('SpecialAttack', 'Special', A[:6], False, 11, ev((2, 'Anticipation'), (5, 'Projectile'), (5, 'End')))
    sp = F['Special']; put('CastSpell', 'Special', [sp[0], sp[1], sp[2], sp[3], sp[3], sp[2]], False, 9, ev((3, 'Projectile'), (5, 'End')))
    J = F['Jump']; put('Dodge', 'Combat', J, False, 14, ev((len(J) - 1, 'End'))); put('Roll', 'Combat', J, False, 14, ev((len(J) - 1, 'End')))
    put('Taunt', 'Special', F['Recover'], False, 8); put('Hurt', 'Hurt', F['Hurt'], False, 12); put('Death', 'Death', F['Die'], False, 7)
    json.dump(dict(character=KEY, source='side-view, Nuevos sprites, SourceArt/WispWraith/espectro_fatuo_v2 (drawn by the user), redrawn by Tools/CharAnim/espectro.py', cell=CELL, pivot=[.5, BELOW / CELL], ppu=16, clips=out),
              open(os.path.join(OUT, f'{KEY}_animations.json'), 'w', encoding='utf8'), indent=1)


def main():
    im = sheet(); F = {}
    for b in BANDS: F[b] = frames(im, b); print(b, len(F[b]))
    build(F); S = effects(im)
    if LOOK:
        W = Image.new('RGBA', (1100, 700), (48, 40, 60, 255)); y = 0
        for v in S.values(): W.alpha_composite(v, (0, y)); y += v.height + 2
        W.save(os.path.join(LOOK, 'efectos.png'))
        os.makedirs(LOOK, exist_ok=True); S = Image.new('RGBA', (CELL * 8, CELL * len(F)), (48, 40, 60, 255))
        for y, r in enumerate(F.values()):
            for x, f in enumerate(r[:8]): S.alpha_composite(Image.fromarray(f, 'RGBA'), (x * CELL, y * CELL))
        S.save(os.path.join(LOOK, 'hoja.png'))
        B = Image.new('RGBA', (1500, 1000), (48, 40, 60, 255))
        for i, (b, k) in enumerate((('Idle', 3), ('Walk', 1), ('Special', 3))): B.alpha_composite(Image.fromarray(F[b][k][50:180, 50:160], 'RGBA').resize((550, 650), 0), (i * 480, 0))
        B.save(os.path.join(LOOK, 'cerca.png'))


if __name__ == '__main__':
    main()
