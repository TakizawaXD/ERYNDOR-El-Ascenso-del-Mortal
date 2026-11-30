"""Painted ground of the Hell dimension, like the Earth's (2026-11-28).

  python Tools/ArtGen2/paint_hell.py   (after Tools/GameGen/hell_world.py)
  -> Assets/Art/World/Hell/Ground/hell_ground_<cx>_<cy>.png   (512 x 512 chunks, 16 px per cell, cy = 0 at the north)

Every pixel looks up its cell through a noise warp, so the borders between ash, bone dust, basalt and scorched earth melt
into each other, and the lava shores are organic instead of square. Lava and bridges are left TRANSPARENT: the game draws
the flowing lava (and the bridges) underneath, so the painted world sits on a moving sea of fire. Around the lava: a black
crust and an orange glow. Obsidian mountains get a lit rim on top and a dark face below; roads are cobbled; basalt and
scorched earth carry thin glowing fissures; ash and bone fields their speckles.
"""
import os

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
SRC = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'Hell.txt')
OUT = os.path.join(ROOT, 'Assets', 'Art', 'World', 'Hell', 'Ground')
PREVIEW = os.path.join(ROOT, 'Documentation', 'CharacterPreviews', 'hell_ground.png')
CELL, CHUNK = 16, 512

PAL = {
    '.': [(30, 18, 22), (40, 24, 28), (50, 30, 32), (60, 36, 36), (72, 44, 42)],
    ',': [(62, 56, 60), (76, 70, 74), (90, 84, 86), (104, 98, 98), (120, 114, 112)],
    ';': [(104, 92, 80), (120, 108, 92), (136, 124, 106), (152, 140, 120), (168, 156, 134)],
    'r': [(58, 22, 20), (74, 30, 24), (90, 38, 28), (106, 48, 32), (124, 60, 38)],
    'p': [(22, 18, 24), (30, 26, 32), (38, 33, 40), (46, 40, 48), (56, 50, 58)],
    'c': [(12, 7, 16), (20, 12, 26), (30, 20, 38), (42, 30, 52), (58, 44, 70)],
}


def load():
    L = open(SRC, encoding='utf-8').read().split('\n')
    W, H = map(int, L[0].split()[1:3])
    i = L.index('TERRAIN') + 1
    return W, H, np.array([list(r) for r in L[i:i + H]])


_LAT = {}


def lattice(scale, seed, pw, ph):
    key = (scale, seed)
    if key not in _LAT:
        _LAT[key] = np.random.default_rng(seed).random((ph // scale + 4, pw // scale + 4)).astype(np.float32)
    return _LAT[key]


def vnoise(x0, y0, w, h, scale, seed, pw, ph):
    """value noise of the WHOLE painting, evaluated on one window (same values in every chunk: no seams)."""
    g = lattice(scale, seed, pw, ph)
    ys = ((np.arange(h, dtype=np.float32) + y0) / scale)[:, None]
    xs = ((np.arange(w, dtype=np.float32) + x0) / scale)[None, :]
    xi, yi = np.floor(xs), np.floor(ys)
    fx, fy = xs - xi, ys - yi
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    xi, yi = np.clip(xi.astype(np.int32), 0, g.shape[1] - 2), np.clip(yi.astype(np.int32), 0, g.shape[0] - 2)
    a = g[yi, xi] * (1 - fx) + g[yi, xi + 1] * fx
    b = g[yi + 1, xi] * (1 - fx) + g[yi + 1, xi + 1] * fx
    return (a * (1 - fy) + b * fy).astype(np.float32)


def fbm(x0, y0, w, h, seed, scales, pw, ph):
    tot = sum(wt for _, wt in scales)
    return sum(vnoise(x0, y0, w, h, s, seed + i, pw, ph) * wt for i, (s, wt) in enumerate(scales)) / tot


def paint_window(T, W, H, x0, y0, w, h, pw, ph):
    # each octave with its own reach: broad bends, then bumps, then a fine fringe (shores and borders never run straight)
    def warp(seed):
        return sum((vnoise(x0, y0, w, h, s, seed + k, pw, ph) - 0.5) * amp for k, (s, amp) in enumerate(((28, 14), (10, 12), (4, 6))))
    wx, wy = warp(1), warp(11)
    Y = (np.arange(h, dtype=np.float32) + y0)[:, None] + np.zeros((1, w), np.float32)
    X = (np.arange(w, dtype=np.float32) + x0)[None, :] + np.zeros((h, 1), np.float32)
    cx = np.clip(((X + wx) // CELL).astype(np.int32), 0, W - 1)
    cy = np.clip(((Y + wy) // CELL).astype(np.int32), 0, H - 1)
    ter = T[cy, cx]
    ter[(X >= W * CELL) | (Y >= H * CELL) | (X < 0) | (Y < 0)] = 'c'
    tex = fbm(x0, y0, w, h, 5, ((32, 1.0), (12, 0.6), (4, 0.35), (2, 0.2)), pw, ph)
    tex = np.clip((tex - 0.25) / 0.5, 0, 0.999)
    img = np.zeros((h, w, 4), np.uint8)
    img[..., 3] = 255
    for k, pal in PAL.items():
        m = ter == k
        idx = (tex[m] * len(pal)).astype(int)
        img[m, :3] = np.array(pal, np.uint8)[idx]
    road = ter == 'p'
    bx = (((X + (Y // 6 % 2) * 4) % 8) == 0) | ((Y % 6) == 0)
    img[road & bx, :3] = (14, 11, 16)
    rock = ter == 'c'
    up_open = rock & ~np.roll(rock, 3, axis=0)
    img[up_open, :3] = (70, 54, 86)
    face = rock & ~np.roll(rock, -6, axis=0)
    img[face, :3] = (img[face, :3] * 0.55).astype(np.uint8)
    shadow = ~rock & (np.roll(rock, 5, axis=0) | np.roll(rock, 9, axis=0))
    img[shadow, :3] = (img[shadow, :3] * 0.7).astype(np.uint8)
    rid = np.abs(fbm(x0, y0, w, h, 9, ((48, 1.0), (20, 0.5), (8, 0.2)), pw, ph) - 0.5)
    soil = (ter == '.') | (ter == 'r')
    img[soil & (rid < 0.0032), :3] = (230, 96, 34)
    img[soil & (rid >= 0.0032) & (rid < 0.0075), :3] = (112, 34, 22)
    sp = np.random.default_rng(int((x0 + 64) * 7 + (y0 + 64) * 13)).random((h, w)) < 0.012
    img[sp & (ter == ','), :3] = (150, 144, 140)
    img[sp & (ter == ';'), :3] = (222, 212, 190)
    hole = (ter == 'L') | (ter == '=') | (ter == 'S')
    img[hole, 3] = 0
    dist = ndimage.distance_transform_edt(~hole).astype(np.float32)
    shore = ~hole & (dist <= 6)
    k = np.clip(dist[shore] / 6.0, 0, 1)[:, None]
    glow = np.array([255, 110, 30], np.float32)
    crust = np.array([18, 8, 10], np.float32)
    base = img[shore, :3].astype(np.float32)
    near = (dist[shore] <= 1.6)[:, None]
    col = np.where(near, crust, base * (0.35 + 0.65 * k) + glow * (1 - k) * 0.55)
    img[shore, :3] = np.clip(col, 0, 255).astype(np.uint8)
    return img


def main():
    W, H, T = load()
    cols, rows = -(-W * CELL // CHUNK), -(-H * CELL // CHUNK)
    pw, ph = cols * CHUNK, rows * CHUNK
    print('painting', pw, 'x', ph, 'in', cols * rows, 'chunks')
    os.makedirs(OUT, exist_ok=True)
    M = 16                                                   # margin: shores and rims see past the chunk edge
    prev = Image.new('RGBA', (W * 4, H * 4), (240, 96, 24, 255))
    for j in range(rows):
        for i in range(cols):
            x0, y0 = i * CHUNK, j * CHUNK
            img = paint_window(T, W, H, x0 - M, y0 - M, CHUNK + 2 * M, CHUNK + 2 * M, pw, ph)[M:M + CHUNK, M:M + CHUNK]
            im = Image.fromarray(np.ascontiguousarray(img), 'RGBA')
            im.save(os.path.join(OUT, f'hell_ground_{i}_{j}.png'))
            small = im.resize((CHUNK // 4, CHUNK // 4), Image.BOX)
            prev.alpha_composite(small, (x0 // 4, y0 // 4)) if x0 // 4 < prev.width and y0 // 4 < prev.height else None
            if (i, j) == (2, 3):
                bg = Image.new('RGBA', im.size, (240, 96, 24, 255)); bg.alpha_composite(im)
                bg.save(PREVIEW.replace('.png', '_detalle.png'))
    prev.save(PREVIEW)
    print(f'ok {cols}x{rows} chunks -> {OUT}')


if __name__ == '__main__':
    main()
