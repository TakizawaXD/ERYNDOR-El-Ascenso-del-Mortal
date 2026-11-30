"""Art of the Hell dimension (pixel art from code), into Assets/Art/World/Hell/:

  hell_ground_seamless.png             64x64  basalt floor with glowing cracks (tiles seamlessly)
  hell_lava_seamless_anim_32x32.png    8 frames of flowing lava (each frame tiles seamlessly, the flow loops)
  hell_spire.png                       24x48  obsidian spike (border walls, cover)
  hell_bones.png                       16x16  scattered bones
  hell_crack_glow.png                  32x16  a glowing fissure decal

Run: python Tools/ArtGen2/hell.py
"""
import os
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Art', 'World', 'Hell')
rng = np.random.default_rng(666)


def tile_noise(n, scale, seed):
    """seamless value noise on an n x n torus."""
    r = np.random.default_rng(seed)
    g = r.random((scale, scale))
    ys, xs = np.mgrid[0:n, 0:n] / n * scale
    x0, y0 = np.floor(xs).astype(int), np.floor(ys).astype(int)
    fx, fy = xs - x0, ys - y0
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    x1, y1 = (x0 + 1) % scale, (y0 + 1) % scale
    x0, y0 = x0 % scale, y0 % scale
    a = g[y0, x0] * (1 - fx) + g[y0, x1] * fx
    b = g[y1, x0] * (1 - fx) + g[y1, x1] * fx
    return a * (1 - fy) + b * fy


def fbm(n, seed, octaves=((4, 1.0), (8, 0.5), (16, 0.25))):
    v = sum(tile_noise(n, s, seed + i) * w for i, (s, w) in enumerate(octaves))
    return (v - v.min()) / (v.max() - v.min())


def quant(v, pal):
    idx = np.clip((v * len(pal)).astype(int), 0, len(pal) - 1)
    return np.array(pal, np.uint8)[idx]


def ground():
    n = 64
    v = fbm(n, 11)
    pal = [(28, 16, 20), (38, 22, 26), (48, 28, 30), (58, 34, 34), (70, 42, 40)]
    img = quant(v, pal)
    # cracks: ridges of another noise, glowing
    c = fbm(n, 31, ((2, 1.0), (4, 0.5), (8, 0.2)))
    ridge = np.abs(c - 0.5)
    img[ridge < 0.018] = (120, 34, 20)
    img[ridge < 0.007] = (240, 100, 34)
    # pebbles / highlights
    for _ in range(26):
        x, y = rng.integers(0, n, 2)
        img[y, x] = (86, 54, 48)
        img[(y + 1) % n, x] = (24, 14, 18)
    a = np.full((n, n, 1), 255, np.uint8)
    return np.concatenate([img, a], 2)


def lava_frames():
    n, frames = 32, 8
    out = []
    base = [fbm(n, 70 + k, ((4, 1.0), (8, 0.5), (16, 0.2))) for k in range(2)]
    pal = [(120, 18, 10), (176, 36, 12), (222, 70, 16), (250, 120, 30), (255, 180, 60), (255, 236, 150)]
    for f in range(frames):
        sh = int(round(f * n / frames))
        a = np.roll(base[0], sh, axis=1)                  # the flow: one layer scrolls a full tile per loop
        b = np.roll(base[1], -sh // 2 * 2 // 2, axis=0)
        t = f / frames * 2 * np.pi
        v = 0.6 * a + 0.4 * np.roll(b, int(round(np.sin(t) * 2)), axis=1)
        v = (v - v.min()) / (v.max() - v.min())
        img = quant(v ** 1.7, pal)
        out.append(np.concatenate([img, np.full((n, n, 1), 255, np.uint8)], 2))
    return np.concatenate(out, axis=1)


def spire():
    w, h = 24, 48
    im = np.zeros((h, w, 4), np.uint8)
    for y in range(h):
        half = max(1, int(round((y / h) ** 0.8 * 10)))
        for x in range(12 - half, 12 + half):
            shade = (34, 22, 40) if x < 12 - half // 3 else (58, 40, 66) if x < 12 + half // 3 else (20, 12, 24)
            im[y, x] = shade + (255,)
    for y in range(10, h, 7):                                   # glowing veins
        x = 12 + int(np.sin(y) * 3)
        im[y, x] = (255, 90, 30, 255)
        im[min(h - 1, y + 1), x] = (170, 40, 20, 255)
    im[h - 3:, 2:22][im[h - 3:, 2:22, 3] == 0] = (30, 18, 22, 160)   # soft base
    return outline(im)


def bones():
    im = np.zeros((16, 16, 4), np.uint8)
    b = (220, 210, 190, 255)
    for x in range(3, 13):
        im[9, x] = b
    for (x, y) in ((2, 8), (2, 10), (13, 8), (13, 10), (6, 5), (7, 5), (6, 4), (8, 6), (9, 12), (10, 13), (11, 13)):
        im[y, x] = b
    im[4:6, 5:9] = b
    im[5, 6] = (40, 20, 20, 255)
    return outline(im)


def crack():
    im = np.zeros((16, 32, 4), np.uint8)
    y = 8
    for x in range(1, 31):
        y = int(np.clip(y + rng.integers(-1, 2), 3, 12))
        im[y, x] = (255, 140, 40, 255)
        im[y - 1, x] = (170, 40, 20, 200)
        im[y + 1, x] = (90, 20, 14, 160)
    return im


def outline(im):
    a = im[..., 3] > 200
    o = np.zeros_like(a)
    for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        o |= np.roll(np.roll(a, dy, 0), dx, 1)
    o &= ~a
    im[o & (im[..., 3] == 0)] = (12, 6, 10, 255)
    return im


def main():
    os.makedirs(OUT, exist_ok=True)
    Image.fromarray(ground(), 'RGBA').save(os.path.join(OUT, 'hell_ground_seamless.png'))
    Image.fromarray(lava_frames(), 'RGBA').save(os.path.join(OUT, 'hell_lava_seamless_anim_32x32.png'))
    Image.fromarray(spire(), 'RGBA').save(os.path.join(OUT, 'hell_spire.png'))
    Image.fromarray(bones(), 'RGBA').save(os.path.join(OUT, 'hell_bones.png'))
    Image.fromarray(crack(), 'RGBA').save(os.path.join(OUT, 'hell_crack_glow.png'))
    # preview
    g = Image.open(os.path.join(OUT, 'hell_ground_seamless.png'))
    l = Image.open(os.path.join(OUT, 'hell_lava_seamless_anim_32x32.png'))
    prev = Image.new('RGBA', (256, 160), (0, 0, 0, 255))
    for x in range(0, 256, 64):
        for y in range(0, 128, 64):
            prev.paste(g, (x, y))
    for x in range(0, 256, 32):
        prev.paste(l.crop((0, 0, 32, 32)), (x, 48))
    prev.alpha_composite(Image.open(os.path.join(OUT, 'hell_spire.png')), (20, 80))
    prev.alpha_composite(Image.open(os.path.join(OUT, 'hell_bones.png')), (60, 110))
    prev.alpha_composite(Image.open(os.path.join(OUT, 'hell_crack_glow.png')), (90, 100))
    prev.paste(l, (0, 128))
    path = os.path.join(ROOT, 'Documentation', 'CharacterPreviews', 'hell_art.png')
    prev.resize((768, 480), Image.NEAREST).save(path)
    print('ok', path)


if __name__ == '__main__':
    main()
