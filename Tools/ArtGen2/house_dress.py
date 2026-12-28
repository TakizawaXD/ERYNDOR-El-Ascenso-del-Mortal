"""A detail pass over the house fronts (2026-12-07): ivy climbing the corners, flower boxes under the lit windows, shrubs
and flowers by the door, moss on the foundation stones and a warm glow around the windows. It works on the finished
pictures (house_kinds.py writes them), so every front gets the same care.

  python Tools/ArtGen2/house_dress.py
"""
import os, random
from PIL import Image

OUT = 'G:/Juegos/Assets/Art/World/Structures'
SOUTH = 'G:/Juegos/Assets/Game/Resources/South/Structures'
NAMES = ['smithy', 'chapel', 'royal', 'library', 'inn', 'tall_red', 'tall_blue', 'tall_thatch', 'tall_slate']
OUTL = (36, 24, 30, 255)
LEAF = [(34, 74, 44, 255), (52, 104, 54, 255), (82, 140, 62, 255), (126, 176, 78, 255)]
FLOW = [(236, 116, 148, 255), (246, 214, 96, 255), (240, 240, 250, 255), (170, 120, 230, 255), (240, 120, 80, 255)]
BOX = [(92, 56, 34, 255), (130, 82, 46, 255)]


def lit(p):            # the warm glass of a lit window
    r, g, b, a = p
    return a > 0 and r > 240 and 120 < g < 200 and b < 80          # the 'yl' glass (254, 174, 52) and its darker band


def dress(im, seed):
    rnd = random.Random(seed)
    w, h = im.size
    px = im.load()
    src = im.copy(); sp = src.load()
    solid = lambda x, y: 0 <= x < w and 0 <= y < h and sp[x, y][3] > 200
    # the base line of the walls: the lowest opaque row of each column (ignoring the soft shadow)
    base = {}
    for x in range(w):
        for y in range(h - 1, -1, -1):
            if solid(x, y): base[x] = y; break
    xs = sorted(base)
    if not xs: return im
    left, right, cx = xs[0], xs[-1], w // 2
    ground = max(base.values())

    # 1. warm glow around the lit windows (only onto wall pixels)
    glow = set()
    for y in range(h):
        for x in range(w):
            if lit(sp[x, y]):
                for dy in range(-2, 3):
                    for dx in range(-2, 3):
                        xx, yy = x + dx, y + dy
                        if solid(xx, yy) and not lit(sp[xx, yy]) and abs(dx) + abs(dy) <= 3: glow.add((xx, yy))
    for (x, y) in glow:
        r, g, b, a = px[x, y]
        if (r, g, b) == OUTL[:3]: continue
        px[x, y] = (min(255, int(r * 1.1 + 14)), min(255, int(g * 1.06 + 8)), int(b * 0.96), a)

    # 2. flower boxes under the windows: find each window's bottom edge
    done = set()
    for y in range(h - 1):
        for x in range(w):
            if lit(sp[x, y]) and not lit(sp[x, y + 1]) and (x, y) not in done:
                x0 = x
                while x0 > 0 and lit(sp[x0 - 1, y]): x0 -= 1
                x1 = x
                while x1 < w - 1 and lit(sp[x1 + 1, y]): x1 += 1
                for k in range(x0, x1 + 1): done.add((k, y))
                if x1 - x0 < 3 or y + 4 >= ground - 2: continue
                by = y + 2                                      # under the sill
                r0, g0, b0, _ = sp[(x0 + x1) // 2, min(h - 1, by)]
                if not (abs(r0 - g0) < 26 and abs(g0 - b0) < 30): continue   # only stone walls: the homes have their boxes
                for k in range(x0 - 1, x1 + 2):
                    if solid(k, by) and solid(k, by + 1):
                        px[k, by] = BOX[1]; px[k, by + 1] = BOX[0]
                        if rnd.random() < 0.75:
                            px[k, by - 1] = rnd.choice(LEAF[1:])
                            if rnd.random() < 0.45: px[k, by - 1] = rnd.choice(FLOW)
                        if rnd.random() < 0.3 and solid(k, by + 2): px[k, by + 2] = LEAF[1]      # a trailing leaf
    # 3. ivy from one or two corners, climbing the wall (never onto the roof's outline)
    def wall(x, y):
        if not solid(x, y): return False
        r, g, b, a = sp[x, y]
        return not lit(sp[x, y]) and (r, g, b) != OUTL[:3]
    for side in rnd.sample([0, 1], rnd.choice([1, 2])):
        x = (left + 4 + rnd.randint(0, 3)) if side == 0 else (right - 4 - rnd.randint(0, 3))
        y = base.get(x, ground) - 1
        height = rnd.randint(int(h * 0.25), int(h * 0.5))
        for step in range(height):
            if not wall(x, y): break
            px[x, y] = LEAF[0] if step % 3 == 0 else LEAF[1]
            for dx in (-1, 1):
                if rnd.random() < 0.55 and wall(x + dx, y): px[x + dx, y] = rnd.choice(LEAF)
            if rnd.random() < 0.12 and wall(x + 2, y): px[x + 2, y] = LEAF[2]
            if rnd.random() < 0.04 and wall(x - 2, y): px[x - 2, y] = rnd.choice(FLOW[:2])
            y -= 1
            if rnd.random() < 0.3: x += rnd.choice((-1, 1))
    # 4. moss on the lowest stones
    for x in xs:
        for y in range(base[x] - 6, base[x] + 1):
            if solid(x, y) and rnd.random() < 0.16:
                r, g, b, a = px[x, y]
                if (r, g, b) != OUTL[:3] and not lit(px[x, y]): px[x, y] = (int(r * 0.6 + 30), int(g * 0.7 + 52), int(b * 0.5 + 18), a)
    # 5. shrubs and flowers at the foot of the walls, leaving the door clear
    def shrub(x0, size):
        for dx in range(-size, size + 1):
            hgt = int((size + 1 - abs(dx)) * 1.3) + rnd.randint(0, 1)
            x = x0 + dx
            if not (0 <= x < w): continue
            gy = base.get(x, ground)
            for k in range(hgt):
                y = gy - k
                if y < 0: break
                c = LEAF[0] if k == hgt - 1 or abs(dx) == size else LEAF[1 + min(2, (k + abs(dx)) % 3)]
                px[x, y] = c
            if hgt >= 1 and rnd.random() < 0.35: px[x, gy - hgt + 1] = rnd.choice(FLOW)
            if 0 <= gy - hgt < h: px[x, gy - hgt] = OUTL if px[x, gy - hgt][3] < 200 else px[x, gy - hgt]
    spots = []
    for x in range(left + 3, right - 2, 7):
        if abs(x - cx) > 14 and rnd.random() < 0.7: spots.append(x)
    for x in spots: shrub(x, rnd.randint(1, 3))
    return im


def main():
    for i, n in enumerate(NAMES):
        for root in (OUT, SOUTH):
            p = os.path.join(root, f'house_{n}.png')
            if not os.path.exists(p): continue
            im = Image.open(p).convert('RGBA')
            dress(im, 1000 + i * 37).save(p)
            print('dressed', p)


if __name__ == '__main__':
    main()
