"""Los heroes redibujados (hachero vikingo, mercenario, mago y maga) en el formato de la web, y sus libros de tecnicas (2026-12-28).
   python -X utf8 Tools/Web/heroes_nuevos.py   (despues de combos.py)   ->  web/assets/img/{combos,classes}  web/assets/data/{combos,libros}.json"""
import json, os, re
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..'); FIG = os.path.join(ROOT, 'Tools', 'CharAnim', 'figuras'); WEB = os.path.join(ROOT, 'web', 'assets')
ROWS = [('idle', 'Idle', 'Idle'), ('walk', 'Walk', 'Walk'), ('a', 'Attack', 'Attack2'), ('b', 'Attack', 'Attack3'), ('d', 'Attack', 'HeavyAttack')]
J = os.path.join(WEB, 'data', 'combos.json'); meta = json.load(open(J, encoding='utf8'))
def limpio(f):
    """sin la sombra parda pintada bajo los pies"""
    q = f.load()
    for y in range(f.height):
        for x in range(f.width):
            if q[x, y][3] and max(abs(q[x, y][i] - SOMBRA[i]) for i in range(3)) < 7: q[x, y] = (0, 0, 0, 0)
    return f
SAM = os.path.join(ROOT, 'Assets', 'Art', 'Characters', 'KnightSamurai'); SOMBRA = Image.open(os.path.join(SAM, 'Idle', 'KnightSamurai_Idle_Right.png')).convert('RGBA'); SOMBRA = SOMBRA.crop((0, 0, 64, 64)); SOMBRA = SOMBRA.getpixel((32, SOMBRA.getbbox()[3] - 1))
def samurai():
    tira = lambda im: [limpio(im.crop((i * 64, 0, i * 64 + 64, 64))) for i in range(im.width // 64)]
    F = {k: tira(Image.open(os.path.join(SAM, d, f'KnightSamurai_{a}_Right.png')).convert('RGBA')) for k, d, a in (('idle', 'Idle', 'Idle'), ('walk', 'Walk', 'Walk'), ('a', 'Attack', 'Attack'), ('b', 'Attack', 'HeavyAttack'))}; F['idle'] = [f for f in F['idle'] for _ in (0, 1)]
    H = Image.open(os.path.join(ROOT, 'Documentation', 'Combos', 'hojas', 'KnightSamurai_Katana.png')).convert('RGBA'); fila = lambda n: tira(H.crop((0, n * 192, 512, n * 192 + 64))); F['c'] = fila(2); F['d'] = fila(0) + fila(3); return F
for who, h in dict(dark='HeroBerserker', mage='HeroArchmage', maga='HeroSorceress', merc='HeroMercenary', samurai='').items():
    F = {} if h else samurai()
    for k, d, a in ROWS if h else (): s = Image.open(os.path.join(FIG, h, d, f'{h}_{a}_Right.png')).convert('RGBA'); c = s.height; F[k] = [s.crop((i * c, 0, i * c + c, c)) for i in range(s.width // c)]
    bb = [b for b in (f.getbbox() for v in F.values() for f in v) if b]; x0, y0, x1, y1 = (f(b[i] for b in bb) for i, f in enumerate((min, min, max, max))); w, hh = x1 - x0, y1 - y0; n = max(map(len, F.values())); S = Image.new('RGBA', (w * n, hh * len(F))); q = F['idle'][0].getbbox()
    for r, v in enumerate(F.values()): [S.paste(f.crop((x0, y0, x1, y1)), (i * w, r * hh)) for i, f in enumerate(v)]
    S.save(os.path.join(WEB, 'img', 'combos', who + '.webp'), lossless=True, method=6); meta[who] = dict(w=w, h=hh, n=n, r=len(F), cx=(q[0] + q[2]) / 2 - x0, pies=q[3] - y0, alto=q[3] - q[1], ancho=q[2] - q[0], m={k: [r, len(v)] for r, (k, v) in enumerate(F.items())})
    cx, feet = int((q[0] + q[2]) / 2), q[3]
    for end, k in ('', 'walk'), ('-idle', 'idle'):
        T = Image.new('RGBA', (64 * len(F[k]), 64)); [T.paste(f.crop((cx - 35, feet - 51, cx + 29, feet + 13)), (i * 64, 0)) for i, f in enumerate(F[k])]; T.save(os.path.join(WEB, 'img', 'classes', who + end + '.png'), optimize=True)
    print(who, S.size, meta[who])
json.dump(meta, open(J, 'w', encoding='utf8'), separators=(',', ':'))
src = open(os.path.join(ROOT, 'Documentation', 'Combos', 'clases.js'), encoding='utf8').read(); p = json.loads(re.search(r'const PODER = (.*)', src).group(1).rstrip(';')); json.dump({k: [x[1:] for x in v] for k, v in p.items()}, open(os.path.join(WEB, 'data', 'libros.json'), 'w', encoding='utf8'), ensure_ascii=False, separators=(',', ':')); print({k: v[:2] for k, v in p.items()})
