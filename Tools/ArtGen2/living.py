# Arte del mundo vivo (2026-12-25): fauna salvaje sin silla, carromato, banderines, charcos, tienda, tesoros e iconos de granja.
# python Tools/ArtGen2/living.py  -> Assets/Game/Resources/Living y Icons2
import os, sys, random
from PIL import Image, ImageDraw
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Game', 'Resources')
O = os.path.join(R, 'Living'); os.makedirs(O, exist_ok=True)
H = lambda s: tuple(int(s[i:i+2], 16) for i in (0, 2, 4)) + (255,)
def save(im, n): im.save(os.path.join(O, n + '.png')); print(n, im.size)
def recolor(src, m, out):
    im = Image.open(os.path.join(R, 'Pets', src + '.png')).convert('RGBA'); px = im.load(); m = {H(k): H(v) if v else (0, 0, 0, 0) for k, v in m.items()}
    for y in range(im.height):
        for x in range(im.width):
            if px[x, y][3] and px[x, y] in m: px[x, y] = m[px[x, y]]
    # las chispas mágicas sueltas alrededor del animal
    seen = set()
    for y in range(im.height):
        for x in range(im.width):
            if (x, y) in seen or not px[x, y][3]: continue
            q, g = [(x, y)], []; seen.add((x, y))
            while q:
                a, b = q.pop(); g.append((a, b))
                for u in (-1, 0, 1):
                    for v in (-1, 0, 1):
                        n = (a + u, b + v)
                        if 0 <= n[0] < im.width and 0 <= n[1] < im.height and n not in seen and px[n][3]: seen.add(n); q.append(n)
            if len(g) < 12:
                for a in g: px[a] = (0, 0, 0, 0)
    save(im, out)
# el ciervo real pierde la magia y la silla: pardo, astas de hueso; la cierva, sin astas
deer = {'5c6c94': '3a2418', 'e4ecf6': 'a8703c', 'b8c4d8': '7c4c28', 'ffffff': 'c08a50', '48a0b4': '9c6434', 'f0c860': '8a5a34', 'c89838': '5a3824', 'f0d070': 'd8c4a0', 'd4deec': 'e8d8bc',
        'fff0f0': 'e8d8bc', '2c6c84': '7c4c28', '3868b8': '1c1210', 'e8d8e0': 'd0a880', 'a8f0ff': None, '4a3050': '2a1a14'}
recolor('ciervo_mount_anim_48x40', deer, 'ciervo_anim_48x40')
wolf = {'7048a0': '5a6070', 'e0c060': '6c7280', '4a2c6c': '3c4048', '5a6888': '6a6e78', '1e2236': '1c1c22', '3c4660': '42454e', '8696b4': '8e929c'}
recolor('lobo_terrible_mount_anim_48x40', wolf, 'lobo_anim_48x40')
horse = {'c03c4c': 'a8683c', 'd84848': 'b87444', 'f0b04c': '8a5230', '8a2434': '6a4034'}
recolor('caballo_mount_anim_48x40', horse, 'caballo_anim_48x40')

def grid(frames, pal):
    h, w = len(frames[0]), len(frames[0][0]); im = Image.new('RGBA', (w * len(frames), h))
    for i, f in enumerate(frames):
        for y, r in enumerate(f):
            for x, c in enumerate(r.ljust(w, '.')[:w]):
                if c in pal: im.putpixel((i * w + x, y), H(pal[c]))
    return im
# conejo: 2 quieto, 2 saltando (mira a la derecha)
hare = dict(o='3a2a20', b='9a7a58', l='c8a880', w='f0e8dc', e='1a1210', p='d89a90')
c0 = ["................", "................", "..........oo.oo.", ".........obpobpo", ".........obpobpo", "..........oboboo", ".....ooooobbbbo.", "...oobbbbbbbebo.", "..obbbbbbbbbbbpo", "..obbbbbbbbblloo", ".owobbbbbbbllo..", ".owobbllbbbllo..", "..oobbbbooobbo..", "...oooooo.oooo.."]
c1 = ["................"] + c0[1:3] + ["..........oboobo", ".........obpobpo"] + c0[5:]
c2 = ["................", "................", "...........oo.oo", "..........obpobp", ".........obpobpo", "..........oboboo", "....oooooobbbbo.", "..oobbbbbbbbebo.", ".obbbbbbbbbbbbpo", "owobbbbbbbblloo.", "owobbbbbbbllobo.", ".oobbloo.oolobbo", ".obboo....oo.oo.", "..oo............"]
c3 = ["................", "..........oo.oo.", ".........obpobpo", ".........obpobpo", "..........oboboo", ".....ooooobbbbo.", "...oobbbbbbbebo.", "..obbbbbbbbbbbpo", ".owbbbbbbbbblloo", ".owobbbbbbbllo..", "..oobblobbollo..", "...obbo.obbo....", "...ooo..ooo.....", "................"]
save(grid([c0, c1, c2, c3], hare), 'conejo_anim_16x14')
# carromato cubierto (mira a la derecha), dos fotogramas de rueda
def wagon(k, cloth):
    im = Image.new('RGBA', (48, 40)); d = ImageDraw.Draw(im); ink = H('2c1c18')
    d.pieslice([5, 3, 41, 41], 180, 360, fill=H(cloth[0]), outline=ink)
    for i, x in enumerate((12, 19, 26, 33)): d.line([x, 7 if i in (1, 2) else 11, x, 22], fill=H(cloth[1]))
    d.line([9, 13, 14, 7], fill=H(cloth[2])); d.line([16, 6, 24, 5], fill=H(cloth[2])); d.rectangle([33, 13, 39, 21], fill=H('4a3428'))
    d.rectangle([4, 22, 42, 28], fill=H('8a5a34'), outline=ink); d.line([5, 23, 41, 23], fill=H('b8804c')); d.line([5, 26, 41, 26], fill=H('6a4028'))
    for x in (13, 23, 33): d.line([x, 23, x, 27], fill=H('6a4028'))
    d.line([42, 26, 47, 27], fill=ink)
    for cx in (12, 34):
        d.ellipse([cx - 6, 26, cx + 6, 38], outline=ink, fill=(0, 0, 0, 0)); d.ellipse([cx - 5, 27, cx + 5, 37], outline=H('a87040'))
        a = [(0, 5), (5, 0)] if k == 0 else [(4, 4), (4, -4)]
        for ax, ay in a: d.line([cx - ax, 32 - ay, cx + ax, 32 + ay], fill=H('7a4c2c'))
        d.rectangle([cx - 1, 31, cx + 1, 33], fill=ink)
    return im
for n, c in (('gremio', ('e8dcc0', 'b8a888', 'fff8e4')), ('azul', ('7c9cc8', '54749c', 'a8c4e8')), ('rojo', ('c06858', '8c4038', 'e09080'))):
    im = Image.new('RGBA', (96, 40)); im.paste(wagon(0, c), (0, 0)); im.paste(wagon(1, c), (48, 0)); save(im, f'carro_{n}_anim_48x40')
im = Image.new('RGBA', (48, 40)); w = wagon(0, ('8a8070', '5c5448', 'a09684')).rotate(14, resample=0, center=(24, 34)); im.paste(w, (0, 0)); d = ImageDraw.Draw(im)
d.polygon([(14, 8), (22, 6), (20, 16), (15, 14)], fill=(0, 0, 0, 0)); d.line([13, 9, 16, 15, 21, 17, 23, 6], fill=H('2c1c18')); save(im, 'carro_roto')
# banderines entre dos postes (fiesta), se mueven con el viento
cols = ['d84c50', 'f0b848', '58a868', '5088d0', 'c070c8']; im = Image.new('RGBA', (64 * 3, 32))
for f in range(3):
    t = Image.new('RGBA', (64, 32)); d = ImageDraw.Draw(t); d.rectangle([1, 4, 2, 31], fill=H('5c3e28')); d.rectangle([61, 4, 62, 31], fill=H('5c3e28')); d.point([(1, 3), (62, 3)], fill=H('ffd65a'))
    for x in range(3, 61): d.point((x, 5 + int(6 * (1 - ((x - 32) / 29) ** 2))), fill=H('e8dcc0'))
    for i, x in enumerate(range(6, 58, 6)):
        y = 6 + int(6 * (1 - ((x - 32) / 29) ** 2)); s = (f + i) % 3 - 1; c = H(cols[i % 5]); d.polygon([(x - 2, y), (x + 2, y), (x + s, y + 5)], fill=c); d.point((x - 2, y), fill=H('ffffff'))
    im.paste(t, (64 * f, 0))
save(im, 'banderines_anim_64x32')
# charcos: cuatro formas; el agua refleja un cielo gris
random.seed(4); im = Image.new('RGBA', (128, 16))
for i in range(4):
    t = Image.new('RGBA', (32, 16)); d = ImageDraw.Draw(t)
    for _ in range(4): x, y, w, h = random.randint(4, 14), random.randint(3, 6), random.randint(8, 14), random.randint(4, 7); d.ellipse([x, y, x + w, y + h], fill=(92, 118, 146, 150))
    p = t.load(); src = t.copy().load()
    for y in range(16):
        for x in range(32):
            if src[x, y][3]:
                if y == 0 or not src[x, y - 1][3]: p[x, y] = (52, 62, 80, 170)
                elif y > 1 and src[x, y - 2][3] and not (y > 2 and src[x, y - 3][3]) and x % 5 < 3: p[x, y] = (196, 214, 232, 190)
    im.paste(t, (32 * i, 0))
save(im, 'charco_anim_32x16')
# tienda de campaña (tres telas), hoguera apagada, altar, tierra removida, huellas, pila de heno para puestos
def tent(c):
    t = Image.new('RGBA', (40, 32)); d = ImageDraw.Draw(t); ink = H('2a1c1c')
    d.polygon([(20, 2), (38, 29), (2, 29)], fill=H(c[0]), outline=ink); d.polygon([(20, 3), (37, 28), (24, 28)], fill=H(c[1])); d.polygon([(19, 12), (25, 29), (13, 29)], fill=H('1c1418'), outline=ink)
    d.line([20, 0, 20, 4], fill=ink); d.line([9, 18, 12, 28], fill=H(c[1])); d.line([1, 30, 4, 28], fill=ink); d.line([39, 30, 36, 28], fill=ink); return t
im = Image.new('RGBA', (120, 32))
for i, c in enumerate((('c0a878', '94805c'), ('8c3038', '5c1c28'), ('4c6c58', '34503f'))): im.paste(tent(c), (40 * i, 0))
save(im, 'tienda_anim_40x32')
t = Image.new('RGBA', (24, 14)); d = ImageDraw.Draw(t); d.ellipse([2, 4, 21, 12], fill=H('3a3034')); d.ellipse([5, 5, 18, 10], fill=H('5c5458'))
for x, y in ((3, 6), (7, 3), (13, 3), (18, 5), (19, 9), (14, 11), (8, 11), (3, 9)): d.rectangle([x - 1, y - 1, x + 1, y + 1], fill=H('8a8890'), outline=H('4c4a54'))
d.line([8, 8, 15, 6], fill=H('1c1418')); d.line([9, 6, 15, 9], fill=H('2c2024')); save(t, 'cenizas')
def altar(glow):
    t = Image.new('RGBA', (28, 34)); d = ImageDraw.Draw(t); ink = H('24202c')
    d.rectangle([2, 26, 25, 32], fill=H('6c6a78'), outline=ink); d.rectangle([5, 20, 22, 26], fill=H('86848f'), outline=ink); d.line([6, 21, 21, 21], fill=H('b0aebc'))
    d.polygon([(9, 20), (18, 20), (17, 5), (13, 1), (10, 5)], fill=H('787684'), outline=ink); d.line([11, 6, 11, 18], fill=H('a4a2b0'))
    for x, y in ((14, 7), (13, 9), (15, 11), (14, 13), (14, 15)): d.point((x, y), fill=H(glow))
    d.point([(4, 27), (3, 28), (22, 31), (6, 20), (21, 24)], fill=H('5c8448')); return t
im = Image.new('RGBA', (84, 34))
for i, g in enumerate(('80e8ff', 'ffd870', 'ff6080')): im.paste(altar(g), (28 * i, 0))
save(im, 'altar_anim_28x34')
t = Image.new('RGBA', (20, 12)); d = ImageDraw.Draw(t); d.ellipse([1, 3, 18, 11], fill=H('5a4030'), outline=H('3a281e')); d.ellipse([5, 4, 14, 8], fill=H('7a5a40')); d.line([7, 2, 12, 8], fill=H('c8a05c')); d.line([12, 2, 7, 8], fill=H('c8a05c')); save(t, 'tesoro')
t = Image.new('RGBA', (22, 18)); d = ImageDraw.Draw(t); ink = H('2a1c14')
d.rectangle([1, 7, 20, 16], fill=H('8a5a30'), outline=ink); d.pieslice([1, 1, 20, 14], 180, 360, fill=H('a87038'), outline=ink); d.line([1, 8, 20, 8], fill=ink); d.rectangle([9, 6, 12, 11], fill=H('f0c050'), outline=ink); d.line([3, 14, 18, 14], fill=H('6a4424')); save(t, 'cofre')
# espantapájaros, farolillos y huellas de animal
t = Image.new('RGBA', (22, 32)); d = ImageDraw.Draw(t); d.line([11, 8, 11, 31], fill=H('6a4a30'), width=2); d.line([1, 14, 21, 14], fill=H('6a4a30'), width=2)
d.polygon([(6, 13), (16, 13), (18, 24), (5, 24)], fill=H('a04848'), outline=H('3a2020')); d.ellipse([7, 4, 15, 12], fill=H('e0c080'), outline=H('4a3420')); d.polygon([(4, 6), (18, 6), (13, 0), (9, 0)], fill=H('7a5c34'), outline=H('3a2a18'))
d.point([(9, 8), (13, 8)], fill=H('2a1c14')); d.line([9, 10, 13, 10], fill=H('2a1c14')); d.point([(0, 13), (0, 15), (21, 13), (21, 15), (8, 25), (12, 25), (15, 26)], fill=H('e8d070')); save(t, 'espantapajaros')
im = Image.new('RGBA', (24, 16))
for i, c in enumerate((('f08048', 'ffd080'), ('d84c60', 'ffb0a0'), ('58a0e0', 'c0ecff'))):
    d = ImageDraw.Draw(im); x = i * 8; d.rectangle([x + 1, 4, x + 6, 12], fill=H(c[0])); d.rectangle([x + 2, 5, x + 4, 11], fill=H(c[1])); d.rectangle([x + 2, 2, x + 5, 3], fill=H('4a3028')); d.rectangle([x + 2, 13, x + 5, 13], fill=H('4a3028')); d.line([x + 3, 0, x + 3, 1], fill=H('4a3028'))
save(im, 'farolillo_anim_8x16')
im = Image.new('RGBA', (36, 10)); d = ImageDraw.Draw(im)                       # sombra de peces: tres nados
for i, s in enumerate((-1, 0, 1)): x = i * 12; d.ellipse([x + 3, 3, x + 10, 6], fill=(16, 28, 52, 130)); d.polygon([(x + 4, 4), (x + 1, 2 + s), (x + 1, 7 + s)], fill=(16, 28, 52, 130))
save(im, 'pez_anim_12x10')
# iconos 32x32
def icon(n, f):
    a = Image.new('RGBA', (16, 16)); f(ImageDraw.Draw(a)); a.resize((32, 32), 0).save(os.path.join(R, 'Icons2', n + '.png')); print('icono', n)
def egg(d): d.ellipse([3, 2, 12, 14], fill=H('f4e4cc'), outline=H('6a4a38')); d.ellipse([5, 4, 7, 7], fill=H('fffaf0')); d.line([10, 9, 10, 11], fill=H('d8b898'))
def milk(d):
    d.rectangle([4, 5, 11, 14], fill=H('f4f4fa'), outline=H('48485c')); d.rectangle([5, 2, 10, 5], fill=H('b0b4c4'), outline=H('48485c')); d.line([6, 8, 6, 12], fill=H('ffffff')); d.line([10, 7, 10, 13], fill=H('c8ccdc')); d.arc([10, 6, 14, 12], 270, 90, fill=H('48485c'))
def wool(d):
    for x, y in ((2, 5), (6, 3), (8, 6), (4, 8), (7, 8)): d.ellipse([x, y, x + 6, y + 6], fill=H('f0ece4'), outline=H('6c6470'))
    d.ellipse([4, 5, 12, 12], fill=H('f8f4ee')); d.arc([5, 6, 9, 10], 0, 270, fill=H('c4bcc0')); d.arc([8, 8, 12, 12], 90, 360, fill=H('c4bcc0'))
icon('huevo', egg); icon('leche', milk); icon('lana', wool)
