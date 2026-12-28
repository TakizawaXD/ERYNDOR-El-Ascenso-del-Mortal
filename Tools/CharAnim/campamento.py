"""El campamento de la seleccion de heroe: Assets/Game/Resources/Elegir/*.bytes (PNG), hecho con los dibujos del juego.
cielo + lejos + campo: 440x280 (la pantalla de 320x180 va en el centro). llama / lena: 8 fotogramas de la hoguera."""
import os, math, random
from PIL import Image, ImageDraw, ImageFilter
R = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))); A = os.path.join(R, 'Assets', 'Art', 'World'); OUT = os.path.join(R, 'Assets', 'Game', 'Resources', 'Elegir')
W, H, HOR = 440, 280, 126            # HOR = la linea donde acaba el bosque y empieza el claro
random.seed(7)
op = lambda *p: Image.open(os.path.join(A, *p)).convert('RGBA')
trim = lambda im: im.crop(im.getbbox())
def dye(im, c, k):
    """Hacia el color c (la noche), sin perder el dibujo."""
    r, g, b, a = im.split(); f = lambda ch, t: ch.point(lambda v: int(v * (1 - k) * .75 + (t * (.55 + v / 255 * .7)) * k)); return Image.merge('RGBA', (f(r, c[0]), f(g, c[1]), f(b, c[2]), a))
def put(o, im, x, foot): o.alpha_composite(im, (int(x - im.width / 2), int(foot - im.height))) if 0 <= foot - im.height else o.alpha_composite(im.crop((0, int(im.height - foot), im.width, im.height)), (int(x - im.width / 2), 0))
def safe(o, im, x, foot):
    t = Image.new('RGBA', (W + 400, H + 400)); t.paste(im, (int(x - im.width / 2) + 200, int(foot - im.height) + 200)); o.alpha_composite(t.crop((200, 200, 200 + W, 200 + H)))

def sky():
    top, low = (14, 12, 38), (74, 52, 104); im = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(im); n = 12
    for y in range(H):
        t = min(1, y / HOR); q = t * n; k = int(q) / n if (q % 1) < .8 or y % 2 else (int(q) + 1) / n; d.line((0, y, W, y), fill=tuple(int(a + (b - a) * k) for a, b in zip(top, low)) + (255,))
    for _ in range(170):
        x, y = random.randrange(W), int(random.random() ** 1.4 * (HOR - 10)); c = random.choice([(255, 244, 214), (190, 200, 255), (150, 140, 200)]); im.putpixel((x, y), c + (255,))
        if random.random() < .07:
            for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if 0 <= x + a < W and 0 <= y + b < H: im.putpixel((x + a, y + b), (120, 120, 190, 255))
    cx, cy, r = 334, 52, 9           # la luna
    for y in range(-r - 8, r + 9):
        for x in range(-r - 8, r + 9):
            q = math.hypot(x, y)
            if q <= r: im.putpixel((cx + x, cy + y), (255, 246, 214, 255) if math.hypot(x + 3, y + 2) < r - 1.5 else (222, 206, 188, 255))
            elif q < r + 7 and (x + y) % 2 == 0: o = im.getpixel((cx + x, cy + y)); im.putpixel((cx + x, cy + y), tuple(int(v + (w - v) * .14) for v, w in zip(o[:3], (255, 240, 210))) + (255,))
    for (x, y) in ((312, 60), (362, 48)):
        for i in range(3): d.line((x - 14 + i * 5, y + i, x + 16 - i * 3, y + i), fill=(98, 76, 130, 255))
    return im

def far():
    im = Image.new('RGBA', (W, H)); s = lambda *p: trim(op(*p)); m = [s('Structures', f) for f in ('mountain_big_a.png', 'mountain_big_b.png', 'mountain_snow_a.png')]
    for i, x in ((0, 40), (2, 112), (1, 372), (2, 296), (0, 430)): safe(im, dye(m[i], (58, 46, 96), .8), x, HOR + 4)
    safe(im, dye(s('Structures', 'house_royal.png'), (92, 66, 110), .55), 220, HOR + 1)       # el castillo del rey, al fondo
    tr = [s('Nature', f) for f in ('tree_pine.png', 'tree_oak.png', 'tree_pine.png', 'tree_oak_b.png')]
    for k, (c, f, st) in enumerate((((34, 34, 74), HOR + 6, 15), ((22, 30, 58), HOR + 12, 21))):
        for i, x in enumerate(range(-6, W + 12, st)):
            gap = abs(x - 220); 
            if gap < 66 - k * 10: continue
            safe(im, dye(random.choice(tr), c, .82), x + random.randint(-3, 3), f + random.randint(-2, 3))
    return im

def field():
    im = Image.new('RGBA', (W, H)); px = im.load(); fx, fy = 220, 162
    for y in range(HOR, H):
        for x in range(W):
            edge = HOR + 3 + 2 * math.sin(x * .19) + 1.5 * math.sin(x * .47)
            if y < edge: continue
            q = math.hypot((x - fx) / 1.9, y - fy); t = max(0, 1 - q / 112); n = random.random(); lv = int(t * 7 + n * .8) / 7; dirt = math.hypot((x - fx) / 3.6, y - fy) + 3 * math.sin(x * .3) + 2 * math.sin(y * .7)
            a, b = ((52, 38, 56), (176, 112, 62)) if dirt < 38 else ((24, 38, 54), (112, 122, 58)); c = [u + (v - u) * lv for u, v in zip(a, b)]; k = 1 + (n - .5) * .07; px[x, y] = tuple(int(min(255, v * k)) for v in c) + (255,)
    d = ImageDraw.Draw(im)
    for _ in range(420):              # hierba
        x, y = random.randrange(W), random.randrange(HOR + 8, H - 2)
        if math.hypot((x - fx) / 3.6, y - fy) < 42: continue
        t = max(0, 1 - math.hypot((x - fx) / 1.9, y - fy) / 112); c = tuple(int(u + (v - u) * t) for u, v in zip((34, 56, 66), (150, 158, 70))); d.point((x, y), c + (255,)); d.point((x, y - 1), c + (255,)); d.point((x + 1, y), c + (255,))
    s = lambda *p: trim(op(*p)); keep = os.path.join(R, 'Assets', 'Game', 'Resources', 'Keeps'); tent = lambda k: trim(Image.open(os.path.join(keep, k + '_tent.png')).convert('RGBA')); L = (60, 44, 84)
    x2 = lambda im_: im_.resize((im_.width * 2, im_.height * 2), 0)
    for t, x, f, k in ((tent('a'), 84, 156, .34), (tent('c'), 358, 156, .34), (tent('b'), 134, 147, .45), (tent('d'), 308, 147, .45)): safe(im, dye(t, L, k), x, f)
    for n_, x, f in (('camp_rack.png', 170, 146), ('camp_stash.png', 270, 146), ('well.png', 40, 160)): safe(im, dye(s('Props', n_), L, .42), x, f)
    for x in (52, 388): safe(im, dye(x2(s('Nature', 'tree_oak.png')), (18, 24, 48), .72), x - 60 if x < 200 else x + 60, 212)
    return im

def fire():
    im = op('Props', 'campfire_anim_20x20.png'); fl, wd = Image.new('RGBA', im.size), Image.new('RGBA', im.size)
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = im.getpixel((x, y))
            if a < 40: continue
            if r > 190 and r > b + 50: v = int(120 + min(1, (r * .3 + g * .7) / 225) * 135); fl.putpixel((x, y), (v, v, v, a))
            else: wd.putpixel((x, y), (r, g, b, a))
    return fl, wd

def glow():
    n = 96; im = Image.new('RGBA', (n, n))
    for y in range(n):
        for x in range(n): q = max(0, 1 - math.hypot(x - 47.5, y - 47.5) / 48); im.putpixel((x, y), (255, 255, 255, int(int(q * q * 9 + ((x + y) % 2) * .5) / 9 * 255)))
    return im

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); L = dict(cielo=sky(), lejos=far(), campo=field()); L['llama'], L['lena'] = fire(); L['luz'] = glow()
    for k, v in L.items(): v.save(os.path.join(OUT, k + '.bytes'), 'PNG'); print(k, v.size)
