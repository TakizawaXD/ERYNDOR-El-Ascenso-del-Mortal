"""La pantalla de carga: Assets/Game/Resources/Carga/*.bytes (PNG). lejos y bosque: tiras de 480 que se repiten; camino: 480x54; castillo: al final
del camino; andar: cada heroe caminando de lado (8 fotogramas de 48x40 por fila) y andar.txt con que fila es de cada clase."""
import os, re, math, random, io
import numpy as np
from PIL import Image, ImageDraw
import campamento as C
R = C.R; OUT = os.path.join(R, 'Assets', 'Game', 'Resources', 'Carga'); CH = os.path.join(R, 'Assets', 'Art', 'Characters'); SK = os.path.join(R, 'Assets', 'Game', 'Resources', 'Skins'); W = 480
s = lambda *p: C.trim(C.op(*p)); random.seed(11)
def tile(o, im, x, foot):
    for k in (-W, 0, W): t = Image.new('RGBA', o.size); t.paste(im, (int(x - im.width / 2 + k), int(foot - im.height))); o.alpha_composite(t)

def far():
    o = Image.new('RGBA', (W, 110)); m = [s('Structures', f) for f in ('mountain_big_a.png', 'mountain_big_b.png', 'mountain_snow_a.png')]
    for i, x in ((0, 30), (2, 118), (1, 205), (0, 290), (2, 372), (1, 445)): tile(o, C.dye(m[i], (62, 50, 104), .82), x, 104 + i * 3)
    return o
def wood():
    o = Image.new('RGBA', (W, 90)); tr = [s('Nature', f) for f in ('tree_pine.png', 'tree_oak.png', 'tree_pine.png', 'tree_oak_b.png')]
    for c, f, st in (((38, 38, 82), 76, 19), ((24, 32, 62), 88, 27)):
        for x in range(0, W, st): tile(o, C.dye(random.choice(tr), c, .8), x + random.randint(-4, 4), f + random.randint(-3, 2))
    return o
def road():
    H = 64; o = Image.new('RGBA', (W, H)); px = o.load(); TAU = 2 * math.pi / W
    for x in range(W):
        top = 4 + 1.6 * math.sin(x * TAU * 9) + 1.1 * math.sin(x * TAU * 23); a = 17 + 1.5 * math.sin(x * TAU * 7 + 1) + math.sin(x * TAU * 19); b = 40 + 1.5 * math.sin(x * TAU * 5) + math.sin(x * TAU * 17 + 2)
        for y in range(H):
            if y < top: continue
            n = random.random(); dirt = a < y < b; edge = dirt and (y < a + 2 or y > b - 2); c = (92, 66, 66) if edge else (122, 88, 74) if dirt else (38, 58, 62) if y < a else (30, 46, 56)
            k = 1 + (n - .5) * .09 - max(0, y - 44) * .012; px[x, y] = tuple(int(v * k) for v in c) + (255,)
    d = ImageDraw.Draw(o)
    for _ in range(150):
        x, y = random.randrange(1, W - 2), random.choice([random.randrange(9, 16), random.randrange(43, 60)]); c = (66, 92, 74, 255) if y < 20 else (48, 70, 66, 255); d.point([(x, y), (x, y - 1), (x + 1, y)], c)
    for _ in range(34): x, y = random.randrange(2, W - 4), random.randrange(21, 37); d.line((x, y, x + 1, y), fill=(150, 112, 90, 255)); d.point((x + 1, y + 1), (88, 62, 62, 255))
    for n, x, f, k in (('bushes_26x20.png', 0, 0, 0),): pass
    return o
def castle():
    im = s('Structures', 'house_royal.png'); return C.dye(im, (104, 78, 122), .42)
def lamp():
    o = Image.new('RGBA', (12, 34)); d = ImageDraw.Draw(o); K = (31, 26, 26, 255); d.rectangle((5, 10, 7, 33), fill=K); d.line((6, 11, 6, 32), fill=(122, 84, 54, 255)); d.rectangle((2, 1, 10, 10), fill=K); d.rectangle((3, 3, 9, 9), fill=(110, 78, 58, 255)); d.rectangle((4, 4, 8, 8), fill=(255, 255, 255, 255)); d.rectangle((3, 0, 9, 1), fill=K); return o
def walkers():
    t = open(os.path.join(R, 'Assets', 'Game', 'Scripts', 'RPG', 'KnightClass.cs'), encoding='utf8').read(); rows = []; names = []
    for id_, spr in re.findall(r'K\("([a-z_]+)", "[^"]+", "[^"]+", "([A-Za-z]+)"', t): names.append((id_, spr))
    base = dict(names); skin = {}
    for f, cls, sk in re.findall(r'\(("[a-z_]+"|Maga), "([a-z]+)", "[^"]+", (?:true|false), "(Hero[A-Za-z]+)"\)', t):
        f = 'maga' if f == 'Maga' else f.strip('"'); skin[f] = sk
        if f not in base: names.append((f, base[cls]))
    for id_, spr in names:
        fr = []; sk = skin.get(id_); src = os.path.join(CH, spr, 'Walk', f'{spr}_Walk_Right.png')
        if sk and os.path.exists(os.path.join(SK, sk + '.bytes')):
            im = Image.open(os.path.join(SK, sk + '.bytes')).convert('RGBA'); c = im.width // 20; mp = dict(l.rsplit(' ', 1) for l in open(os.path.join(SK, sk + '_map.txt')).read().split('\n') if ' ' in l); fr = [im.crop((int(mp[k]) % 20 * c, int(mp[k]) // 20 * c, int(mp[k]) % 20 * c + c, int(mp[k]) // 20 * c + c)) for k in (f'Walk_Right_{i}' for i in range(8)) if k in mp]
        if not fr: im = Image.open(src).convert('RGBA'); c = im.height; fr = [im.crop((i * c, 0, i * c + c, c)) for i in range(im.width // c)]
        x0 = min(f.getbbox()[0] for f in fr); x1 = max(f.getbbox()[2] for f in fr); y1 = max(f.getbbox()[3] for f in fr); row = Image.new('RGBA', (384, 40)); m = (x0 + x1) // 2
        for i in range(8): row.paste(fr[i * len(fr) // 8].crop((m - 24, y1 - 38, m + 24, y1 + 2)), (i * 48, 0))
        rows.append(row); print(id_, spr, sk, len(fr))
    o = Image.new('RGBA', (384, 40 * len(rows))); [o.paste(r, (0, i * 40)) for i, r in enumerate(rows)]; open(os.path.join(OUT, 'orden.txt'), 'w').write('\n'.join(n for n, _ in names)); return o
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); L = dict(lejos=far(), bosque=wood(), camino=road(), castillo=castle(), farol=lamp(), andar=walkers())
    for k, v in L.items(): v.save(os.path.join(OUT, k + '.bytes'), 'PNG', optimize=True); print(k, v.size, os.path.getsize(os.path.join(OUT, k + '.bytes')))
    p = Image.open(os.path.join(R, 'Assets/Game/Resources/Elegir/cielo.bytes')).convert('RGBA').crop((60, 0, 380, 180)); 
    def b(im, x, y): t = Image.new('RGBA', p.size); t.paste(im, (int(x), int(y))); p.alpha_composite(t)
    b(L['lejos'], -40, 26); b(L['castillo'], 250 - L['castillo'].width // 2, 108 - L['castillo'].height + 8); b(L['bosque'], -90, 36); b(L['camino'], -30, 116)
    for x in (40, 130, 220, 310): b(L['farol'], x, 100)
    for i in range(6): b(L['andar'].crop((i * 48, i * 80 % L['andar'].height, i * 48 + 48, i * 80 % L['andar'].height + 40)), 10 + i * 48, 108)
    p.resize((1280, 720), 0).save('G:/Temp/claude/s/321058835608/scratchpad/carga.png')
