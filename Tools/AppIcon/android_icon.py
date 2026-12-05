"""ERYNDOR app icon for Android (2026-12-05).

  python Tools/AppIcon/android_icon.py

Takes the knight of the web icon (web/icon-512.png, a 14 px pixel grid) and builds:
  Assets/Game/Icon/icon_android_bg.png   432x432  adaptive background: night sky, purple moon, stars, gold ring
  Assets/Game/Icon/icon_android_fg.png   432x432  adaptive foreground: the knight inside the 66% safe zone
  Assets/Game/Icon/icon_android.png      512x512  legacy / round / Play Store icon (both layers + rounded frame)
Everything is drawn on a 48x48 pixel grid and scaled with nearest neighbour, so it stays crisp pixel art.
"""
import os, random
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Game', 'Icon')
N = 48                                  # the pixel grid of the icon (432 = 48 * 9)

def knight():
    a = np.array(Image.open(os.path.join(ROOT, 'web', 'icon-512.png')).convert('RGBA')).astype(int)
    step, ox, oy = 14, 4, 2
    cells = {}
    for j in range((512 - oy) // step):
        for i in range((512 - ox) // step):
            cells[(i, j)] = tuple(a[oy + j * step + 7, ox + i * step + 7])
    bg = {(60, 32, 96), (24, 14, 40)}                                        # the old icon's moon and night
    def is_bg(c):
        r, g, b, al = c
        if al < 128: return True
        if any(abs(r - x) + abs(g - y) + abs(b - z) < 30 for x, y, z in bg): return True
        if r > 230 and g > 180 and b < 120: return True                      # the gold frame
        return False
    pts = {k: v for k, v in cells.items() if not is_bg(v) and 5 <= k[0] <= 30 and 10 <= k[1] <= 27}
    # keep only the biggest connected blob (the knight), not stray edge cells of the old moon
    seen, best = set(), set()
    for start in pts:
        if start in seen: continue
        comp, stack = set(), [start]
        while stack:
            c = stack.pop()
            if c in seen or c not in pts: continue
            seen.add(c); comp.add(c)
            i, j = c
            stack += [(i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)]
        if len(comp) > len(best): best = comp
    pts = {k: pts[k] for k in best}
    xs = [k[0] for k in pts]; ys = [k[1] for k in pts]
    x0, y0 = min(xs), min(ys)
    w, h = max(xs) - x0 + 1, max(ys) - y0 + 1
    spr = np.zeros((h, w, 4), np.uint8)
    for (i, j), c in pts.items(): spr[j - y0, i - x0] = c
    return spr

def put(img, x, y, c):
    if 0 <= x < N and 0 <= y < N: img[y, x] = c

def background():
    img = np.zeros((N, N, 4), np.uint8)
    top, bot = np.array([0x22, 0x10, 0x3a]), np.array([0x0b, 0x08, 0x20])
    for y in range(N):
        img[y, :, :3] = top + (bot - top) * y / (N - 1); img[y, :, 3] = 255
    cx, cy = 24, 21
    for y in range(N):                                                       # the big purple moon and its halo
        for x in range(N):
            d = ((x - cx) ** 2 + (y - cy) ** 2) ** 0.5
            if d < 13: img[y, x, :3] = (0x45, 0x22, 0x6e) if d < 12 else (0x5a, 0x2e, 0x8a)
            elif d < 16 and (x + y) % 2 == 0: img[y, x, :3] = (0x2e, 0x16, 0x4c)
    rnd = random.Random(7)
    for _ in range(26):                                                      # stars
        x, y = rnd.randrange(N), rnd.randrange(N)
        if ((x - cx) ** 2 + (y - cy) ** 2) ** 0.5 < 17: continue
        put(img, x, y, (0xff, 0xe8, 0xa8, 255) if rnd.random() < 0.3 else (0xa9, 0xa3, 0xd8, 255))
    for k in range(10):
        x, y = rnd.randrange(6, 42), rnd.randrange(34, 46)
        put(img, x, y, (0xff, 0x6a, 0x3d, 255))
    return img

def foreground():
    img = np.zeros((N, N, 4), np.uint8)
    spr = knight()
    h, w = spr.shape[:2]
    x0, y0 = (N - w) // 2, (N - h) // 2 + 2
    for y in range(h):
        for x in range(w):
            if spr[y, x, 3]: img[y0 + y, x0 + x] = spr[y, x]
    # dark outline so the knight reads on any launcher wallpaper
    m = img[..., 3] > 0
    out = np.zeros_like(m)
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        out |= np.roll(np.roll(m, dy, 0), dx, 1)
    img[out & ~m] = (0x0b, 0x06, 0x14, 255)
    return img

def up(a, s): return Image.fromarray(a).resize((a.shape[1] * s, a.shape[0] * s), Image.NEAREST)

def legacy(bg, fg):
    comp = Image.alpha_composite(up(bg, 9), up(fg, 9)).resize((512, 512), Image.NEAREST)
    a = np.array(comp)
    r, b = 64, 14                                                            # rounded corners + gold frame
    yy, xx = np.mgrid[0:512, 0:512]
    def inside(m):
        cx = np.clip(xx, r + m, 511 - r - m); cy = np.clip(yy, r + m, 511 - r - m)
        return (xx - cx) ** 2 + (yy - cy) ** 2 <= (r) ** 2
    outer, inner = inside(0), inside(b)
    a[~outer] = 0
    a[outer & ~inner] = (0xff, 0xc8, 0x5a, 255)
    return Image.fromarray(a)

def main():
    os.makedirs(OUT, exist_ok=True)
    bg, fg = background(), foreground()
    up(bg, 9).save(os.path.join(OUT, 'icon_android_bg.png'))
    up(fg, 9).save(os.path.join(OUT, 'icon_android_fg.png'))
    legacy(bg, fg).save(os.path.join(OUT, 'icon_android.png'))
    print('ok', OUT)

if __name__ == '__main__':
    main()
