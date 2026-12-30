"""Mide el cuerpo dibujado de cada enemigo y escribe Resources/Cuerpos.txt (EnemyBody: el hitbox sale del dibujo, no de un circulo a los pies).
python -X utf8 cuerpos.py            escribe la tabla
python -X utf8 cuerpos.py <salida>   ademas los GIF a escala con un caballero (cada uno al tamano real del juego)"""
import glob, json, os, re, sys
from multiprocessing import Pool
import numpy as np
from PIL import Image, ImageDraw, ImageFont
NAMES = eval(re.search(r'NAMES = (dict\(.*?\))\nACT', open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'jefes27_gif.py'), encoding='utf8').read(), re.S).group(1))
R = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); A = R + '/Assets/'; CH = A + 'Art/Characters/'
def sheet(id, m, n, side='Right'):
    k = next((c for c in m['clips'] if c['name'] == n and c['dir'] == side), None) or next((c for c in m['clips'] if c['name'] == n), None)
    if not k: return None, []
    c = m['cell']; im = Image.open(f'{CH}{id}/{k["file"]}').convert('RGBA'); w = max(1, im.width // c); s = k.get('seq') or range(k['frames'])
    return k, [im.crop((i % w * c, i // w * c, i % w * c + c, i // w * c + c)) for i in s if (i // w + 1) * c <= im.height]
def measure(id):
    """en pixeles del dibujo, desde los pies y mirando a la derecha: centro, medio ancho, base, alto, medio ancho de los pies, alcance del golpe, alto total"""
    m = json.load(open(f'{CH}{id}/{id}_animations.json', encoding='utf8')); c = m['cell']; px, py = m['pivot'][0] * c, c - m['pivot'][1] * c
    _, F = sheet(id, m, 'Idle')
    if not F: return id, None
    a = np.mean([np.asarray(f)[..., 3] > 90 for f in F], 0) >= .5
    if a.sum() < 12: a = np.asarray(F[0])[..., 3] > 90
    full = np.where(a.any(1))[0]; cols = a.sum(0); ok = np.where(cols >= max(2, .24 * cols.max()))[0]; b = a[:, ok[0]:ok[-1] + 1]; rows = b.sum(1); kr = np.where(rows >= max(2, .2 * rows.max()))[0]     # fuera cuernos, colas, lanzas y banderas
    x0, x1, y0, y1 = ok[0], ok[-1] + 1, kr[0], kr[-1] + 1; h = y1 - y0; feet = np.where(a[int(y1 - max(2, .16 * h)):y1].any(0))[0]; fw = (feet[-1] - feet[0] + 1) / 2 if len(feet) else (x1 - x0) / 2
    k, G = sheet(id, m, 'Attack'); ev = {e['arg']: e['frame'] for e in (k or {}).get('events') or [] if 'arg' in e}; g = G[ev.get('HitOn', 0):ev.get('HitOff', len(G)) + 1] or G; r = max([f.getchannel('A').getbbox()[2] - px for f in g if f.getchannel('A').getbbox()] or [x1 - px])
    return id, ((x0 + x1) / 2 - px, (x1 - x0) / 2, py - y1, h, fw, r, py - full[0])
def prefabs():
    guid = {}
    for p in glob.glob(CH + '*/Idle/*_Idle_*.png.meta'): guid[re.search(r'guid: (\w+)', open(p).read()).group(1)] = p.replace('\\', '/')[len(CH):].split('/')[0]
    for p in glob.glob(A + 'Game/Cuerpos/*.png.meta'):                                                    # los prefabs solo llevan un retrato (Ligeros.cs)
        n = os.path.basename(p)[:-9]
        if os.path.isdir(CH + n): guid[re.search(r'guid: (\w+)', open(p).read()).group(1)] = n
    size = {m[1]: int(m[0]) for m in re.findall(r'N\((\d), "(\w+)"', open(A + 'Game/Scripts/Actors/BeastDB.cs', encoding='utf8').read())}; T = (1, .62, .62, .56, .56, .6, .6); o = []
    for p in sorted(glob.glob(A + 'Game/Prefabs/*.prefab')):
        t = open(p, encoding='utf8').read(); ty = re.search(r'\n  typeId: (\S+)', t); n = os.path.basename(p)[:-7]
        if not ty: continue
        ty = ty.group(1); obj = dict(re.findall(r'--- !u!1 &(-?\d+)\n.*?m_Name: ([^\n]*)', t, re.S)); sc = {obj.get(g): float(s) for g, s in re.findall(r'--- !u!4 &.*?m_GameObject: \{fileID: (-?\d+)\}.*?m_LocalScale: \{x: ([\d.]+)', t, re.S)}
        art = ty if os.path.isdir(CH + ty) else next((guid[g] for g in re.findall(r'm_Sprite: \{fileID: -?\d+, guid: (\w+)', t) if g in guid), None)
        if not art: print('sin dibujo', n, ty); continue
        q = re.search(r'\n  displayName: ("(?:[^"\\]|\\.)*"|[^\n]*)', t); nm = q.group(1) if q else ty
        if nm.startswith('"'): nm = json.loads(re.sub(r'\\x(\w\w)', r'\\u00\1', re.sub(r'\s*\n\s*', ' ', nm)))
        if ty in NAMES: nm = NAMES[ty].upper()
        o.append(dict(prefab=n, type=ty, art=art, k=sc.get('Sprite', 1), root=sc.get(n, 1) * T[size.get(ty, 0)], name=nm.strip("'"), boss='isBoss: 1' in t))
    return o
def font(n): return ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', n)
def page(a):
    L, i, title, box, Z = a; W, H = 1500, 660 if Z == 3 else 420; G = H - 74; im = Image.new('RGBA', (W, H), (40, 46, 52, 255)); d = ImageDraw.Draw(im); hero, base = FR('HeroKnight', 1, Z); hh = B['HeroKnight'][3] * Z
    for n in range(1, 12):
        y = G - n * hh
        if y < 44: break
        d.line((0, y, W, y), fill=(58, 66, 74, 255)); d.text((6, y - 17), f'x{n}', font=font(13), fill=(128, 142, 156, 255))
    d.rectangle((0, G, W, H), fill=(28, 33, 38, 255)); kw = 34 * Z; xs = 46; S = [span(e, Z) for e in L]; w = [kw + b - a for a, b in S]; gap = (W - 50 - sum(w)) / max(1, len(L))
    for e, ww, sp in zip(L, w, S):
        s = e['k'] * e['root']; F, bs = FR(e['art'], s, Z); f = F[i % len(F)]; b = B[e['art']]; x0 = xs + gap / 2; cx = x0 + kw - sp[0]; paste(im, f, cx, G + bs)
        if box:
            x = cx + b[0] * s * Z; q = (x - b[1] * s * Z, G - (b[2] + b[3]) * s * Z, x + b[1] * s * Z, G - max(0, b[2]) * s * Z); d.rounded_rectangle(q, 14, outline=(255, 70, 70, 255), width=2)
        k = hero[i % len(hero)]; paste(im, k, x0 + kw * .36, G + base); cx = x0 + ww / 2; d.text((cx, H - 52), e['name'][:26], font=font(13), fill=(240, 226, 190, 255), anchor='mm'); d.text((cx, H - 28), 'x%.1f' % (b[6] * s / B['HeroKnight'][3]), font=font(18), fill=(255, 208, 92, 255), anchor='mm'); xs += ww + gap
    d.text((W / 2, 22), title, font=font(22), fill=(255, 214, 120, 255), anchor='mm'); return im.convert('RGB')
def paste(im, f, x, y): im.alpha_composite(f, (int(max(0, x - f.width / 2)), int(max(0, y - f.height))), (int(max(0, f.width / 2 - x)), int(max(0, f.height - y))))
C_ = {}; B = {}
def FR(id, s, Z):
    q = (id, s, Z)
    if q not in C_:
        m = json.load(open(f'{CH}{id}/{id}_animations.json', encoding='utf8')); F = [f.resize((max(1, round(f.width * s * Z)), max(1, round(f.height * s * Z))), 0) for f in sheet(id, m, 'Idle')[1]]; C_[q] = F, m['pivot'][1] * m['cell'] * s * Z
    return C_[q]
def init(b): B.update(b)
def span(e, Z):
    F, _ = FR(e['art'], e['k'] * e['root'], Z); q = [f.getchannel('A').getbbox() for f in F]; return min(x[0] for x in q) - F[0].width / 2, max(x[2] for x in q) - F[0].width / 2
def gif(L, title, out, pool, per, box, Z=3):
    hp = 660 if Z == 3 else 420
    L = sorted(L, key=lambda e: B[e['art']][6] * e['k'] * e['root']); P = [[]]; room = 0
    for e in L:
        a, b = span(e, Z); v = 34 * Z + max(b - a, 150) + 24
        if P[-1] and (room + v > 1450 or len(P[-1]) >= per): P.append([]); room = 0
        P[-1].append(e); room += v
    C_.clear(); T = [(p, i, f'{title}  ·  {n + 1} de {len(P)}', box, Z) for n, p in enumerate(P) for i in range(16)]
    fr = pool.map(page, T, chunksize=16); s = Image.new('RGB', (1500, hp * len(P))); [s.paste(fr[n * 16], (0, n * hp)) for n in range(len(P))]; p = s.quantize(255, method=Image.Quantize.MEDIANCUT, dither=0); q = [x.quantize(palette=p, dither=0) for x in fr]; q[0].save(out + '.gif', save_all=True, append_images=q[1:], duration=170, loop=0, disposal=1); s.save(out + '.png', optimize=True); print(out, len(P), 'paginas', len(L))
if __name__ == '__main__':
    P = prefabs(); ids = sorted({e['art'] for e in P} | {'HeroKnight'})
    with Pool(4) as p: M = dict(p.map(measure, ids, chunksize=4))
    B.update({k: v for k, v in M.items() if v}); seen = {}
    for e in P:
        if e['art'] in B: seen.setdefault(e['type'], e['art'])
    open(A + 'Game/Resources/Cuerpos.txt', 'w', encoding='utf8', newline='\n').write('# tipo centro medioAncho base alto pies alcance total (pixeles del dibujo; Tools/CharAnim/cuerpos.py)\n' + ''.join(f'{t} ' + ' '.join('%g' % round(float(v), 1) for v in B[a]) + '\n' for t, a in sorted(seen.items())))
    print(len(seen), 'cuerpos medidos')
    if len(sys.argv) > 1:
        o = sys.argv[1]; os.makedirs(o, exist_ok=True); U = {e['type']: e for e in P if e['art'] in B and not e['type'].startswith(('Hero', 'Knight')) or e['type'] in ('KnightFallen', 'KnightFallenCave')}.values(); J = [e for e in U if e['boss'] or B[e['art']][6] * e['k'] * e['root'] > 62]; N = [e for e in U if e not in J]
        with Pool(4, init, (B,)) as p: gif(J, 'JEFES A ESCALA CON EL CABALLERO', f'{o}/Escala - jefes', p, 4, '--caja' in sys.argv); gif(N, 'ENEMIGOS A ESCALA CON EL CABALLERO', f'{o}/Escala - enemigos', p, 6, '--caja' in sys.argv, 4)
