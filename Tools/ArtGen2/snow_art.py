"""Winter art of the Tierras Heladas (2026-12-05), our own pixel art (16 px per unit, like the boar):

  python Tools/ArtGen2/snow_art.py

Assets/Art/World/Nature/
  animal_penguin_32x32.png    penguin: row 0 idle (2 frames), row 1 waddle (2 frames), facing left
  animal_wolfwhite_32x32.png  white wolf of the snow: idle, trot
  animal_snowman_32x32.png    living snowman with a hat and a carrot nose: idle (bob), hop
  snow_pond.png  snow_drift.png  ice_crystals.png  frost_shrub.png  snowman_deco.png   (scenery that never blocks)
"""
import math, os
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Art', 'World', 'Nature')

OUTLINE = (34, 32, 52, 255)
SNOW, SNOW_M, SNOW_D = (240, 244, 252, 255), (200, 214, 236, 255), (150, 170, 208, 255)


class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.p = [[(0, 0, 0, 0)] * w for _ in range(h)]

    def set(self, x, y, c):
        x, y = int(x), int(y)
        if 0 <= x < self.w and 0 <= y < self.h: self.p[y][x] = c

    def get(self, x, y): return self.p[y][x] if 0 <= x < self.w and 0 <= y < self.h else (0, 0, 0, 0)

    def ellipse(self, cx, cy, rx, ry, c, shade=None, light=None):
        """filled ellipse; shade: colour of its lower-right part, light: of its upper-left rim"""
        for y in range(int(cy - ry - 1), int(cy + ry + 2)):
            for x in range(int(cx - rx - 1), int(cx + rx + 2)):
                dx, dy = (x + 0.5 - cx) / rx, (y + 0.5 - cy) / ry
                d = dx * dx + dy * dy
                if d > 1: continue
                col = c
                if shade and dx * 0.5 + dy * 0.8 > 0.45: col = shade
                if light and dx * -0.6 + dy * -0.8 > 0.55 and d > 0.35: col = light
                self.set(x, y, col)

    def rect(self, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): self.set(x, y, c)

    def poly(self, pts, c):
        xs, ys = [p[0] for p in pts], [p[1] for p in pts]
        for y in range(int(min(ys)), int(max(ys)) + 1):
            for x in range(int(min(xs)), int(max(xs)) + 1):
                px, py, inside, j = x + 0.5, y + 0.5, False, len(pts) - 1
                for i in range(len(pts)):
                    xi, yi = pts[i]; xj, yj = pts[j]
                    if (yi > py) != (yj > py) and px < (xj - xi) * (py - yi) / (yj - yi) + xi: inside = not inside
                    j = i
                if inside: self.set(x, y, c)

    def outline(self, c=OUTLINE, skip_alpha=200):
        src = [row[:] for row in self.p]
        for y in range(self.h):
            for x in range(self.w):
                if src[y][x][3] > 0: continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    q = src[y + dy][x + dx] if 0 <= x + dx < self.w and 0 <= y + dy < self.h else (0, 0, 0, 0)
                    if q[3] >= skip_alpha: self.p[y][x] = c; break

    def under(self, other):
        """draw this canvas over `other` where this one is clear (used for shadows)"""
        for y in range(self.h):
            for x in range(self.w):
                if self.p[y][x][3] == 0: self.p[y][x] = other.p[y][x]

    def image(self):
        im = Image.new('RGBA', (self.w, self.h))
        im.putdata([c for row in self.p for c in row])
        return im


def shadow(cx, cy, rx, w=32, h=32):
    s = Canvas(w, h)
    s.ellipse(cx, cy, rx, 1.6, (20, 24, 50, 70))
    return s


def sheet(frames, path):
    im = Image.new('RGBA', (64, 64))
    for i, f in enumerate(frames):
        im.paste(f.image(), ((i % 2) * 32, (i // 2) * 32))
    im.save(path)


# ---------------------------------------------------------------------------------------------- penguin
def penguin(bob=0, step=0, flap=0):
    c = Canvas(32, 32)
    navy, navy_d, navy_l = (44, 50, 84, 255), (28, 32, 58, 255), (70, 80, 122, 255)
    orange, orange_d = (246, 150, 44, 255), (196, 96, 30, 255)
    y0 = 17 - bob
    # feet (orange), one forward when waddling
    fx = [(12 - step, 27), (17 + step, 27)]
    for (x, y) in fx: c.rect(x, y - 1, x + 2, y, orange); c.set(x, y, orange_d)
    c.ellipse(16, y0, 6.5, 8.5, navy, shade=navy_d, light=navy_l)              # body
    c.ellipse(14.2, y0 + 2, 4.2, 6.2, (238, 242, 250, 255), shade=(196, 206, 228, 255))   # belly
    # flipper (moves when it waddles or flaps)
    c.poly([(20, y0 - 2 - flap), (23 + flap, y0 + 4 - flap), (20, y0 + 5)], navy_d)
    # face: white cheek, eye, beak pointing left
    c.ellipse(12.5, y0 - 5, 2.4, 2.2, (238, 242, 250, 255))
    c.set(12, y0 - 6, (20, 20, 30, 255)); c.set(12, y0 - 5, (20, 20, 30, 255)); c.set(11, y0 - 6, (255, 255, 255, 255))
    c.poly([(7.5, y0 - 4), (11, y0 - 5.5), (11, y0 - 2.5)], orange)
    c.set(8, y0 - 4, orange_d)
    c.outline()
    c.under(shadow(16, 28.5, 7))
    return c


# ---------------------------------------------------------------------------------------------- white wolf
def wolf(step=0, bob=0, tail=0):
    c = Canvas(32, 32)
    fur, fur_d, fur_l, back = (214, 220, 232, 255), (164, 172, 194, 255), (246, 248, 252, 255), (150, 158, 184, 255)
    y0 = 18 - bob
    # legs: back pair and front pair, alternating while it trots
    legs = [(11, -step), (14, step), (21, step), (24, -step)]
    for (x, s) in legs:
        c.rect(x + s, y0 + 2, x + s + 1, 26, fur_d if x in (14, 24) else fur)
        c.set(x + s, 26, (120, 124, 146, 255)); c.set(x + s + 1, 26, (120, 124, 146, 255))
    c.ellipse(18, y0, 9, 4.6, fur, shade=fur_d, light=fur_l)                  # body
    c.ellipse(19, y0 - 3, 7, 1.8, back)                                         # darker back
    # bushy tail up and back
    c.poly([(26, y0 - 2), (30, y0 - 6 - tail), (31, y0 - 3 - tail), (27, y0 + 1)], fur)
    c.set(30, y0 - 5 - tail, fur_l)
    # head, ears, snout
    c.ellipse(9, y0 - 3, 4.4, 3.8, fur, shade=fur_d, light=fur_l)
    c.poly([(7, y0 - 6), (8, y0 - 10), (10, y0 - 6)], fur_d)
    c.poly([(10, y0 - 6), (12, y0 - 9), (12.5, y0 - 5)], fur)
    c.ellipse(5, y0 - 1.5, 2.6, 1.6, fur, shade=fur_d)
    c.set(3, y0 - 2, (40, 36, 52, 255))                                         # nose
    c.set(8, y0 - 4, (180, 40, 46, 255)); c.set(7, y0 - 4, (60, 20, 30, 255))  # eye
    c.outline()
    c.under(shadow(17, 27.5, 10))
    return c


# ---------------------------------------------------------------------------------------------- living snowman
def snowman(bob=0, squash=0, arms=0):
    c = Canvas(32, 32)
    hat, hat_d, band = (156, 92, 54, 255), (112, 62, 38, 255), (214, 96, 52, 255)
    wood = (110, 72, 44, 255)
    base = 27 - bob
    # arms (sticks), raised when it hops
    c.poly([(9, base - 11), (4, base - 15 - arms), (5, base - 16 - arms), (10, base - 12)], wood)
    c.poly([(22, base - 11), (27, base - 15 + arms), (28, base - 14 + arms), (22, base - 10)], wood)
    c.set(4, base - 16 - arms, wood); c.set(28, base - 15 + arms, wood)
    c.ellipse(16, base - 5 + squash * 0.5, 7.2 + squash * 0.6, 5.6 - squash * 0.6, SNOW, shade=SNOW_M, light=(255, 255, 255, 255))  # bottom
    c.ellipse(16, base - 13, 5.4, 4.6, SNOW, shade=SNOW_M, light=(255, 255, 255, 255))                                              # head
    # coal buttons, eyes, carrot nose to the left
    c.set(15, base - 6, (40, 40, 52, 255)); c.set(15, base - 3, (40, 40, 52, 255))
    c.set(13, base - 15, (30, 30, 40, 255)); c.set(17, base - 15, (30, 30, 40, 255))
    c.poly([(7.5, base - 13), (13, base - 14.2), (13, base - 12)], (246, 132, 38, 255))
    # brown hat with an orange band
    c.rect(10, base - 19, 21, base - 18, hat_d)
    c.rect(12, base - 24, 19, base - 19, hat)
    c.rect(12, base - 20, 19, base - 20, band)
    c.rect(18, base - 24, 19, base - 21, hat_d)
    c.outline()
    c.under(shadow(16, 28.5, 8))
    return c


# ---------------------------------------------------------------------------------------------- scenery
def snow_pond():
    c = Canvas(56, 28)
    c.ellipse(28, 14, 27, 13, SNOW, shade=SNOW_M)                               # snowy rim
    c.ellipse(28, 14.5, 24, 10.8, (176, 220, 240, 255), shade=(140, 192, 226, 255))   # ice
    c.ellipse(26, 13, 14, 5, (196, 232, 248, 255))
    for k in range(5):                                                          # white streaks
        x0, y0 = 12 + k * 7, 9 + (k * 5) % 9
        for i in range(5): c.set(x0 + i, y0 + i // 2, (250, 254, 255, 255))
    for (x, y) in [(30, 16), (31, 17), (32, 17), (33, 18), (31, 15), (20, 19), (21, 19), (22, 20)]:  # a crack
        c.set(x, y, (110, 160, 200, 255))
    return c


def snow_drift():
    c = Canvas(48, 20)
    for (cx, cy, rx, ry) in [(14, 13, 12, 6.5), (27, 11, 13, 8), (38, 14, 9, 5)]:
        c.ellipse(cx, cy, rx, ry, SNOW, shade=SNOW_M, light=(255, 255, 255, 255))
    for x in range(4, 46):                                                      # blue shadow where it meets the ground
        for y in range(19, 15, -1):
            if c.get(x, y)[3]: c.set(x, y, SNOW_D); break
    c.outline((170, 186, 220, 255))
    return c


def ice_crystals():
    c = Canvas(16, 20)
    ice, ice_d, ice_l = (150, 214, 240, 255), (92, 156, 210, 255), (236, 250, 255, 255)
    for (x, top, w) in [(8, 1, 3), (4, 7, 2.5), (12, 6, 2.5)]:
        c.poly([(x - w, 19), (x, top), (x + w, 19)], ice)
        c.poly([(x, top), (x + w, 19), (x + 0.5, 19)], ice_d)
        c.set(x - 1, top + 3, ice_l); c.set(x - 1, top + 4, ice_l)
    c.ellipse(8, 18.5, 7.5, 1.6, SNOW)
    c.outline((40, 70, 110, 255))
    return c


def frost_shrub():
    c = Canvas(16, 14)
    g, gd = (54, 104, 86, 255), (34, 70, 62, 255)
    for (cx, cy, r) in [(5, 9, 4), (11, 9, 4), (8, 6, 4.5)]:
        c.ellipse(cx, cy, r, r * 0.9, g, shade=gd)
    for (cx, cy, r) in [(8, 3.5, 3.5), (4, 6.8, 2.2), (12, 6.8, 2.2)]:          # snow caps
        c.ellipse(cx, cy, r, r * 0.55, SNOW, shade=SNOW_M)
    c.outline()
    return c


def snowman_deco():
    big = snowman()
    c = Canvas(16, 24)
    src = big.image().crop((8, 4, 24, 28))                                    # the still snowman, cropped
    im = Image.new('RGBA', (16, 24)); im.paste(src, (0, 0))
    return im


def main():
    os.makedirs(OUT, exist_ok=True)
    sheet([penguin(0, 0, 0), penguin(1, 0, 1), penguin(1, 1, 2), penguin(0, -1, 0)], os.path.join(OUT, 'animal_penguin_32x32.png'))
    sheet([wolf(0, 0, 0), wolf(0, 1, 1), wolf(1, 1, 0), wolf(0, -1, 1)], os.path.join(OUT, 'animal_wolfwhite_32x32.png'))
    sheet([snowman(0, 0, 0), snowman(1, 0, 1), snowman(4, -1, 3), snowman(0, 2, 0)], os.path.join(OUT, 'animal_snowman_32x32.png'))
    snow_pond().image().save(os.path.join(OUT, 'snow_pond.png'))
    snow_drift().image().save(os.path.join(OUT, 'snow_drift.png'))
    ice_crystals().image().save(os.path.join(OUT, 'ice_crystals.png'))
    frost_shrub().image().save(os.path.join(OUT, 'frost_shrub.png'))
    snowman_deco().save(os.path.join(OUT, 'snowman_deco.png'))
    # a preview, 4x, on a snowy background
    names = ['animal_penguin_32x32', 'animal_wolfwhite_32x32', 'animal_snowman_32x32', 'snow_pond', 'snow_drift',
             'ice_crystals', 'frost_shrub', 'snowman_deco']
    ims = [Image.open(os.path.join(OUT, n + '.png')) for n in names]
    W = sum(i.width for i in ims) + 8 * (len(ims) + 1)
    pv = Image.new('RGBA', (W, 72), (226, 234, 246, 255))
    x = 8
    for i in ims: pv.alpha_composite(i, (x, 4)); x += i.width + 8
    pv = pv.resize((W * 4, 72 * 4), Image.NEAREST)
    pv.save(os.path.join(ROOT, 'Tools', 'ArtGen2', 'previews', 'snow_art.png'))
    print('snow art written to', OUT)


if __name__ == '__main__':
    main()
