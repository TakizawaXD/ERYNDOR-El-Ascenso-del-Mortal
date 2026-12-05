"""The dark side of the castles (2026-12-05): blood on the flagstones, cobwebs in the corners, chains on the walls,
coffins, bone heaps, skulls on pikes, a sacrificial altar and black candles - pixel art at the scale of the Casttle pack
(16 px a cell). Also `haunt(img, b)`: the gloom pass castle_art.py runs on every gatehouse (soot-dark stone, windows that
glow like embers, skulls on the battlements, blood running from the gate).

    python Tools/ArtGen2/castle_dark_art.py      (castle_art.py runs it too)
Output: Assets/Art/World/Castle/castle_<name>.png"""
import os
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Art', 'World', 'Castle')

INK = (22, 14, 18, 255)
BONE, BONE_D, BONE_S = (222, 212, 188, 255), (168, 154, 130, 255), (110, 96, 84, 255)
BLOOD, BLOOD_D, BLOOD_H = (118, 10, 16, 255), (70, 4, 10, 255), (172, 26, 30, 255)
IRON, IRON_D, IRON_H = (78, 78, 88, 255), (44, 44, 52, 255), (132, 132, 146, 255)
WOOD, WOOD_D, WOOD_H = (74, 44, 32, 255), (44, 24, 20, 255), (104, 66, 44, 255)
STONE, STONE_D, STONE_H = (88, 84, 96, 255), (56, 52, 64, 255), (122, 118, 130, 255)


def canvas(w, h): return np.zeros((h, w, 4), np.uint8)


def put(a, x, y, c):
    if 0 <= y < a.shape[0] and 0 <= x < a.shape[1]: a[y, x] = c


def rect(a, x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1): put(a, x, y, c)


def blob(a, cx, cy, rx, ry, c, rnd=None, rough=0.0):
    for y in range(int(cy - ry - 1), int(cy + ry + 2)):
        for x in range(int(cx - rx - 1), int(cx + rx + 2)):
            d = ((x - cx) / max(rx, .5)) ** 2 + ((y - cy) / max(ry, .5)) ** 2
            if d <= 1 + (rnd.uniform(-rough, rough) if rnd is not None else 0): put(a, x, y, c)


def outline(a, c=INK):
    m = a[..., 3] > 0
    o = np.zeros_like(m)
    o[1:] |= m[:-1]; o[:-1] |= m[1:]; o[:, 1:] |= m[:, :-1]; o[:, :-1] |= m[:, 1:]
    a[o & ~m] = c
    return a


def skull(a, x, y, big=False):
    """a skull with its top-left corner at x, y (7 x 7, or 9 x 8)"""
    w, h = (9, 8) if big else (7, 7)
    blob(a, x + (w - 1) / 2, y + (h - 3) / 2, (w - 1) / 2, (h - 3) / 2 + .3, BONE)
    rect(a, x + 2, y + h - 3, x + w - 3, y + h - 1, BONE)                 # the jaw
    for xx in range(x + 2, x + w - 2, 2): put(a, xx, y + h - 1, BONE_S)  # teeth
    e = 1 if not big else 2
    rect(a, x + e, y + 3, x + e + 1, y + 4, INK); rect(a, x + w - 2 - e, y + 3, x + w - 1 - e, y + 4, INK)
    put(a, x + w // 2, y + 5, BONE_S)
    for xx in range(x + 1, x + w - 1): put(a, xx, y + 1, BONE_D if xx > x + w // 2 else BONE)
    put(a, x + 2, y + 1, (245, 240, 225, 255))


def save(name, a):
    os.makedirs(OUT, exist_ok=True)
    Image.fromarray(a.astype(np.uint8), 'RGBA').save(os.path.join(OUT, name + '.png'))
    written.append((name, a))


written = []


# ------------------------------------------------------------------ floor decals
def blood(i):
    r = np.random.default_rng(100 + i)
    a = canvas(32, 20)
    blob(a, 16, 10, 9 + i, 5.5, BLOOD, r, 0.35)
    for _ in range(4 + i):
        ang = r.uniform(0, 2 * np.pi); d = r.uniform(9, 13)
        blob(a, 16 + np.cos(ang) * d, 10 + np.sin(ang) * d * 0.55, r.uniform(0.8, 2), r.uniform(0.6, 1.4), BLOOD)
    blob(a, 14, 9, 5 + i, 2.5, BLOOD_D, r, 0.4)                     # it has soaked into the stone
    for _ in range(3): put(a, int(r.integers(10, 22)), int(r.integers(6, 10)), BLOOD_H)
    a[..., 3] = np.where(a[..., 3] > 0, 225, 0)
    return a


def bloodtrail():
    r = np.random.default_rng(7)
    a = canvas(48, 12)
    for x in range(2, 46):                                           # something was dragged along here
        y = 6 + int(2 * np.sin(x / 7))
        for k in (-1, 0, 1):
            if r.random() < 0.85 - 0.25 * abs(k): put(a, x, y + k, BLOOD if k else BLOOD_D)
        if r.random() < 0.08: blob(a, x, y + r.integers(-3, 4), 1.2, 1, BLOOD)
    blob(a, 44, 6, 3, 2.4, BLOOD, r, 0.3)
    a[..., 3] = np.where(a[..., 3] > 0, 215, 0)
    return a


def bones():
    a = canvas(22, 12)
    def bone(x0, y0, x1, y1):
        n = max(abs(x1 - x0), abs(y1 - y0))
        for k in range(n + 1):
            put(a, round(x0 + (x1 - x0) * k / n), round(y0 + (y1 - y0) * k / n), BONE)
        for (x, y) in ((x0, y0), (x1, y1)):
            blob(a, x, y, 1.2, 1.2, BONE)
    bone(2, 8, 12, 5); bone(9, 10, 19, 8); bone(14, 3, 18, 6)
    outline(a)
    return a


def skullpile():
    a = canvas(30, 20)
    for (x, y, big) in ((1, 11, False), (8, 12, True), (17, 11, False), (23, 12, False), (5, 5, False), (12, 4, True), (19, 5, False), (10, 0, False)):
        skull(a, x, y, big)
    outline(a)
    return a


def cobweb(left=True):
    a = canvas(22, 22)
    c = (205, 205, 215, 170)
    for ang in np.linspace(0, np.pi / 2, 5):                          # spokes from the corner
        for t in range(0, 22):
            put(a, int(t * np.cos(ang)), int(t * np.sin(ang)), c)
    for rad in (5, 9, 13, 17):                                       # sagging threads
        for k in range(0, 40):
            ang = np.pi / 2 * k / 39
            sag = 1.2 * np.sin(ang * 4)
            put(a, int((rad + sag) * np.cos(ang)), int((rad + sag) * np.sin(ang)), c)
    return a if left else a[:, ::-1].copy()


# ------------------------------------------------------------------ standing things
def chains():
    a = canvas(16, 40)
    rect(a, 1, 0, 14, 2, IRON_D); rect(a, 2, 0, 13, 1, IRON)        # the bracket in the wall
    for cx, n in ((4, 9), (11, 7)):
        for k in range(n):
            y = 3 + k * 3
            if k % 2 == 0: rect(a, cx - 1, y, cx + 1, y + 2, IRON); put(a, cx, y + 1, IRON_D)
            else: rect(a, cx, y, cx, y + 2, IRON_H)
        y = 3 + n * 3                                               # a shackle at the end
        blob(a, cx, y + 2, 2.5, 2, IRON); blob(a, cx, y + 2, 1.2, 0.9, (0, 0, 0, 0)); put(a, cx, y + 4, BLOOD)
    outline(a)
    return a


def coffin():
    a = canvas(20, 36)
    pts = [(4, 0), (15, 0), (19, 9), (16, 35), (3, 35), (0, 9)]
    for y in range(36):
        xl = np.interp(y, [0, 9, 35], [4, 0, 3]); xr = np.interp(y, [0, 9, 35], [15, 19, 16])
        rect(a, int(round(xl)), y, int(round(xr)), y, WOOD)
    for y in range(0, 36, 6): rect(a, 1, y, 18, y, WOOD_D)           # the planks
    for y in range(36):
        if a[y, :, 3].any():
            xs = np.nonzero(a[y, :, 3])[0]; put(a, xs[0] + 1, y, WOOD_H)
    rect(a, 9, 7, 10, 20, IRON_H); rect(a, 6, 11, 13, 12, IRON_H)    # an iron cross on the lid
    put(a, 3, 30, BLOOD); put(a, 4, 31, BLOOD); put(a, 4, 32, BLOOD_D)
    outline(a)
    return a


def pike():
    a = canvas(12, 36)
    rect(a, 5, 9, 6, 35, WOOD); rect(a, 5, 9, 5, 35, WOOD_H)
    put(a, 5, 6, IRON_H); put(a, 6, 6, IRON_H); put(a, 5, 7, IRON); put(a, 6, 7, IRON)
    skull(a, 2, 5)
    for y in range(12, 19): put(a, 6, y, BLOOD)                    # running down the shaft
    put(a, 5, 19, BLOOD_D)
    outline(a)
    return a


def altar():
    a = canvas(42, 30)
    rect(a, 2, 10, 39, 27, STONE); rect(a, 2, 10, 39, 12, STONE_H); rect(a, 2, 24, 39, 27, STONE_D)
    for x in (8, 20, 32): rect(a, x, 14, x, 23, STONE_D)
    blob(a, 21, 11, 11, 2.2, BLOOD)                                 # the slab is wet
    for x in (12, 17, 27, 31):
        h = 3 + (x % 4) * 2
        rect(a, x, 12, x, 12 + h, BLOOD); put(a, x, 13 + h, BLOOD_D)
    skull(a, 17, 2, True)
    for x in (4, 36):                                              # two black candles
        rect(a, x, 3, x + 1, 9, (40, 34, 40, 255)); put(a, x, 2, (255, 150, 60, 255)); put(a, x, 1, (255, 220, 120, 255))
    outline(a)
    return a


def candles():
    frames = []
    for f in range(3):
        a = canvas(18, 20)
        for (x, top) in ((3, 9), (8, 5), (13, 11)):
            rect(a, x, top, x + 2, 18, (44, 36, 44, 255)); rect(a, x, top, x, 18, (70, 60, 72, 255))
            put(a, x + 1, top + 2, (90, 80, 92, 255))
            fl = (f + x) % 3
            rect(a, x + 1, top - 3 + (fl == 1), x + 1, top - 1, (255, 120, 40, 255))
            put(a, x + 1 - (fl == 2), top - 4 + (fl == 1), (255, 60, 30, 255))
            put(a, x + 1, top - 1, (255, 230, 150, 255))
        rect(a, 1, 18, 16, 19, (52, 40, 44, 255))                   # melted wax
        for x in (2, 7, 14): put(a, x, 17, (52, 40, 44, 255))
        outline(a)
        frames.append(a)
    return np.concatenate(frames, 1)


def main():
    for i in range(3): save(f'castle_blood_{i}', blood(i))
    save('castle_bloodtrail', bloodtrail())
    save('castle_bones', bones())
    save('castle_skullpile', skullpile())
    save('castle_cobweb_l', cobweb(True)); save('castle_cobweb_r', cobweb(False))
    save('castle_chains', chains())
    save('castle_coffin', coffin())
    save('castle_pike', pike())
    save('castle_altar', altar())
    save('castle_candles_anim_18x20', candles())
    print(len(written), 'dark sprites ->', OUT)


# ------------------------------------------------------------------ the gatehouses
def haunt(img, b):
    """darken a gatehouse: soot-black stone, ember windows, skulls on pikes on the battlements, blood from the gate"""
    r = np.random.default_rng(900 + ord(b))
    m = img[..., 3] > 0
    rgb = img[..., :3].astype(np.float32)
    grey = rgb.mean(-1, keepdims=True)
    rgb = (rgb * 0.55 + grey * 0.45) * np.array([0.62, 0.56, 0.62])  # desaturated, soot, a touch of bruise
    img[..., :3] = np.where(m[..., None], np.clip(rgb, 0, 255), img[..., :3]).astype(np.uint8)
    for tx in (0, 120):                                             # the arrow slits glow like a forge
        img[60:76, tx + 18:tx + 22] = (150, 20, 14, 255)
        img[62:74, tx + 19:tx + 21] = (255, 90, 30, 255)
        img[66:70, tx + 19:tx + 21] = (255, 200, 110, 255)
    for x in (40, 72, 104):                                         # windows above the gate
        img[50:58, x:x + 4] = (120, 14, 12, 255); img[52:56, x + 1:x + 3] = (255, 110, 40, 255)
    pk = pike()
    for x in (2, 26, 122, 146):                                     # heads on the towers
        sub = img[0:pk.shape[0], x:x + pk.shape[1]]
        msk = pk[:sub.shape[0], :sub.shape[1], 3:4] > 0
        img[0:pk.shape[0], x:x + pk.shape[1]] = np.where(msk, pk[:sub.shape[0], :sub.shape[1]], sub)
    for x in range(58, 102):                                        # blood running from under the portcullis arch
        if r.random() < 0.3:
            y0 = 86 + int(r.integers(0, 4)); h = int(r.integers(4, 16))
            for y in range(y0, min(img.shape[0], y0 + h)):
                if img[y, x, 3]: img[y, x] = BLOOD if y < y0 + h - 1 else BLOOD_D
    for _ in range(90):                                             # cracks and grime
        x, y = int(r.integers(0, img.shape[1])), int(r.integers(20, img.shape[0] - 4))
        if img[y, x, 3]: img[y:y + int(r.integers(1, 4)), x] = (24, 18, 24, 255)
    return img


if __name__ == '__main__':
    main()
