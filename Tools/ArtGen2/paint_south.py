"""Ground of the Southern Lands (2026-12-07), painted like the old world (the same dark painter, in tiles with global
coordinates) and then tinted per biome: golden plains, deep jungle, red canyons, misty grey highlands, pale coral coast.

  python Tools/ArtGen2/paint_south.py            (everything)
  python Tools/ArtGen2/paint_south.py --tile 2 1 (one tile, preview only)

Input:  Assets/Game/Resources/South/south.txt (Tools/GameGen/south.py)
Output: Assets/Game/Resources/South/Ground/s_<cx>_<cy>.png (512 px chunks, streamed by SouthLands.cs)
        Assets/Game/Resources/South/south_map.png (1 px per cell) and world_full_map.png (old world on top, 720 x 960)
"""
import math, os, sys, time, uuid
import numpy as np
import scipy.ndimage as nd
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import paint_world_merged as M     # noqa: E402  (TilePainter)
import painter_dark as PD          # noqa: E402

T = M.T
ROOT = M.ROOT
SOUTH = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'South')
OUT = os.path.join(SOUTH, 'Ground')
META = os.path.join(ROOT, 'Assets', 'Art', 'World', 'Ground', 'ground_0_0.png.meta')
CHUNK = 512
TW, TH, MARGIN = 120, 100, 8

# per biome: multiply, then mix toward a colour (amount) for land pixels.
# OLD_TINT: the first, heavy tints (2026-12-07 morning). They muddied the grass into olive and brown, so they are undone
# from the cached tiles (the tint is linear: it can be reversed) and the soft ones below (NEW_TINT) used instead.
OLD_TINT = {
    'P': ((1.18, 1.06, 0.62), (214, 186, 92), 0.16),      # golden plains
    'Y': ((0.78, 1.02, 0.86), (24, 92, 60), 0.10),        # deep jungle
    'M': ((0.95, 0.92, 1.08), (90, 60, 130), 0.10),       # the mushroom wood
    'R': ((1.16, 0.74, 0.58), (176, 84, 52), 0.20),       # red canyons
    'T': ((0.92, 0.97, 1.04), (132, 140, 150), 0.26),     # misty highlands
    'S': ((1.06, 1.06, 1.0), (240, 226, 190), 0.06),      # coral coast
    '5': ((0.85, 0.95, 1.05), (90, 120, 140), 0.12),      # frost fjords
    '6': ((1.0, 1.04, 1.1), (200, 225, 245), 0.18),       # eternal glacier
    '7': ((0.85, 0.85, 0.88), (120, 118, 125), 0.35),     # petrified forest (stone grey)
    '8': ((1.15, 1.15, 1.15), (240, 238, 230), 0.45),     # white salt flats
    '9': ((1.1, 0.95, 1.05), (230, 170, 200), 0.18),      # cherry valley
    '0': ((1.25, 0.9, 0.55), (200, 110, 40), 0.25),       # autumn wood
    '!': ((0.75, 0.78, 0.85), (60, 64, 80), 0.25),        # haunted moor
    '$': ((0.9, 0.7, 1.05), (70, 30, 90), 0.25),          # corrupted land
    '%': ((0.9, 1.1, 1.08), (80, 200, 180), 0.12),        # fairy glade
    '&': ((0.95, 1.0, 1.15), (140, 170, 230), 0.2),       # crystal plains
    '@': ((1.05, 1.05, 1.0), (210, 205, 185), 0.15),      # sky ruins
    '+': ((0.8, 0.9, 0.8), (40, 70, 50), 0.15),           # sunken mangrove
    '^': ((0.95, 1.08, 0.9), (90, 150, 80), 0.1),         # the delta of the floods
    '*': ((1.25, 1.1, 0.6), (200, 170, 80), 0.25),        # savanna
    '>': ((0.9, 0.7, 0.65), (60, 30, 25), 0.2),           # volcanic lands
    '<': ((1.05, 1.08, 1.0), (120, 190, 120), 0.06),      # archipelago
    ')': ((1.15, 1.02, 0.75), (230, 190, 120), 0.2),      # oasis dunes
}
# The natural variant (2026-12-07): the same painted ground as the old world, only nudged per biome, so the south looks
# like a sunnier, warmer cousin of the north and not like another game. Small multipliers, light mixes.
TINT = {
    'P': ((1.06, 1.07, 0.88), (150, 170, 70), 0.07),      # golden plains: warm yellow-green
    'Y': ((0.92, 1.04, 0.94), (30, 96, 60), 0.05),        # deep jungle: deeper, bluer green
    'M': ((0.98, 0.96, 1.04), (90, 70, 120), 0.05),       # the mushroom wood
    'R': ((1.10, 0.92, 0.80), (150, 90, 60), 0.10),       # red canyons
    'T': ((0.96, 0.99, 1.02), (120, 130, 135), 0.10),     # misty highlands
    'S': ((1.03, 1.04, 0.98), (200, 200, 160), 0.04),     # coral coast
    '5': ((0.94, 0.99, 1.03), (90, 120, 140), 0.06),      # frost fjords
    '6': ((1.0, 1.02, 1.05), (200, 225, 245), 0.10),      # eternal glacier
    '7': ((0.94, 0.95, 0.96), (120, 118, 125), 0.16),     # petrified forest (stone grey)
    '8': ((1.08, 1.08, 1.08), (235, 232, 222), 0.25),     # white salt flats
    '9': ((1.04, 1.0, 1.02), (200, 150, 175), 0.07),      # cherry valley
    '0': ((1.10, 0.98, 0.80), (170, 110, 50), 0.10),      # autumn wood
    '!': ((0.88, 0.9, 0.94), (60, 64, 80), 0.12),         # haunted moor
    '$': ((0.95, 0.85, 1.02), (70, 30, 90), 0.12),        # corrupted land
    '%': ((0.96, 1.05, 1.04), (80, 200, 180), 0.06),      # fairy glade
    '&': ((0.98, 1.0, 1.07), (140, 170, 230), 0.10),      # crystal plains
    '@': ((1.02, 1.02, 1.0), (200, 200, 180), 0.07),      # sky ruins
    '+': ((0.9, 0.96, 0.9), (40, 70, 50), 0.07),          # sunken mangrove
    '^': ((0.98, 1.04, 0.95), (90, 150, 80), 0.05),       # the delta of the floods
    '*': ((1.10, 1.05, 0.80), (180, 160, 80), 0.12),      # savanna
    '>': ((0.95, 0.85, 0.82), (60, 30, 25), 0.10),        # volcanic lands
    '<': ((1.02, 1.04, 1.0), (120, 190, 120), 0.04),      # archipelago
    ')': ((1.08, 1.0, 0.85), (220, 185, 120), 0.12),      # oasis dunes
}
# terrains the painter does not know: the floodplain is grass until it floods, the bog is marsh
PAINT_AS = {'h': '.', 'b': 's'}


def load():
    L = open(os.path.join(SOUTH, 'south.txt'), encoding='utf-8').read().splitlines()
    W, H = map(int, L[0].split()[1:3])
    t0, r0, e0 = L.index('TERRAIN'), L.index('REGIONS'), L.index('ENTITIES')
    return W, H, L[t0 + 1:t0 + 1 + H], L[r0 + 1:r0 + 1 + H], L[e0 + 1:e0 + 1 + H]


def weights(reg, W, H):
    """per biome a soft 0..1 weight on the cell grid"""
    w = {}
    arr = np.array([[ord(c) for c in r] for r in reg])
    for k in TINT:
        w[k] = nd.gaussian_filter((arr == ord(k)).astype(np.float32), 5.0)     # wide: one land fades into the next
    return w


CACHE = os.path.join(ROOT, 'Tools', 'ArtGen2', 'previews', 'south_tiles')     # finished tiles, so a crash can resume


RAW = os.path.join(ROOT, 'Tools', 'ArtGen2', 'previews', 'south_raw')     # the painter's own picture, before any tint


def paint_tile(args):
    """the finished tile: the raw painting (cached) with today's tint on top"""
    ter, wts, W, H, tx, ty, tid = args
    x0, y0 = tx * TW, ty * TH
    x1, y1 = min(W, x0 + TW), min(H, y0 + TH)
    rpath = os.path.join(RAW, f't_{tx}_{ty}.png')
    cpath = os.path.join(CACHE, f't_{tx}_{ty}.png')
    if os.path.exists(rpath):
        raw = np.asarray(Image.open(rpath).convert('RGB'))
    elif os.path.exists(cpath):                       # an old tinted tile: the heavy tint is undone
        raw = untint(np.asarray(Image.open(cpath).convert('RGB')), ter, wts, x0, y0, x1, y1)
        os.makedirs(RAW, exist_ok=True); Image.fromarray(raw).save(rpath)
    else:
        raw = _paint_tile(ter, W, H, tx, ty, tid)
        os.makedirs(RAW, exist_ok=True); Image.fromarray(raw).save(rpath)
    return tint(raw, ter, wts, x0, y0, x1, y1, TINT), (x0, y0)


def _paint_tile(ter, W, H, tx, ty, tid):
    x0, y0 = tx * TW, ty * TH
    x1, y1 = min(W, x0 + TW), min(H, y0 + TH)
    rows = []
    for y in range(y0 - MARGIN, y1 + MARGIN):
        r = ter[min(H - 1, max(0, y))]
        rows.append(''.join(PAINT_AS.get(r[min(W - 1, max(0, x))], r[min(W - 1, max(0, x))]) for x in range(x0 - MARGIN, x1 + MARGIN)))
    p = M.TilePainter(rows, x0 - MARGIN, y0 - MARGIN, W, H, tid)     # its own noise field (the seeds differ from the old world)
    img = p.paint()
    m = MARGIN * T
    return np.ascontiguousarray(img[m:m + (y1 - y0) * T, m:m + (x1 - x0) * T, :3]).astype(np.uint8)


def _weights_px(ter, wts, x0, y0, x1, y1, shape, table):
    """per biome its weight on every pixel; water, ocean, roads and plazas keep their colours"""
    terr = np.array([[ord(c) for c in r[x0:x1]] for r in ter[y0:y1]])
    keep = np.isin(terr, [ord(c) for c in 'wOs=_pD']).astype(np.float32)
    keep_px = np.clip(nd.zoom(keep, T, order=1, grid_mode=True, mode='nearest'), 0, 1)[:shape[0], :shape[1]]
    for k, (mul, col, amt) in table.items():
        wk = wts[k][y0:y1, x0:x1]
        if wk.max() < 0.01: continue
        wp = np.clip(nd.zoom(wk, T, order=1, grid_mode=True, mode='nearest'), 0, 1)[:shape[0], :shape[1]]
        yield wp * (1 - keep_px), np.array(mul, np.float32), np.array(col, np.float32), amt


def tint(raw, ter, wts, x0, y0, x1, y1, table):
    """the tint of each biome, soft at the borders: out = img + sum w * (img * mul * (1 - amt) + col * amt - img)"""
    img = raw.astype(np.float32)
    out = img.copy()
    for wp, mul, col, amt in _weights_px(ter, wts, x0, y0, x1, y1, img.shape, table):
        out += (img * mul * (1 - amt) + col * amt - img) * wp[:, :, None]
    return np.clip(out, 0, 255).astype(np.uint8)


def untint(tinted, ter, wts, x0, y0, x1, y1):
    """the old tint was linear per pixel (out = img * A + B), so the painting under it comes back: img = (out - B) / A"""
    A = np.ones(tinted.shape, np.float32); B = np.zeros(tinted.shape, np.float32)
    for wp, mul, col, amt in _weights_px(ter, wts, x0, y0, x1, y1, tinted.shape, OLD_TINT):
        A += (mul * (1 - amt) - 1) * wp[:, :, None]
        B += col * amt * wp[:, :, None]
    return np.clip((tinted.astype(np.float32) - B) / np.maximum(A, 0.05), 0, 255).astype(np.uint8)


def write_meta(path):
    if os.path.exists(path + '.meta'): return
    s = open(META, encoding='utf-8').read().splitlines()
    s[1] = 'guid: ' + uuid.uuid4().hex
    open(path + '.meta', 'w', encoding='utf-8', newline='\n').write('\n'.join(s) + '\n')


def main():
    t = time.time()
    W, H, ter, reg, ent = load()
    wts = weights(reg, W, H)
    only = None
    if len(sys.argv) > 3 and sys.argv[1] == '--tile': only = (int(sys.argv[2]), int(sys.argv[3]))
    full = np.zeros((H * T, W * T, 3), np.uint8)
    jobs = [(tx, ty) for ty in range(math.ceil(H / TH)) for tx in range(math.ceil(W / TW)) if not only or (tx, ty) == only]
    args = [(ter, wts, W, H, tx, ty, 5000 + ty * 97 + tx) for (tx, ty) in jobs]
    workers = int(os.environ.get('PAINT_WORKERS', '3'))
    if workers > 1 and len(args) > 1:
        import multiprocessing as mp
        with mp.Pool(workers) as pool:
            for img, (x0, y0) in pool.imap_unordered(paint_tile, args):
                full[y0 * T:y0 * T + img.shape[0], x0 * T:x0 * T + img.shape[1]] = img
                print(f'  tile {x0},{y0} ({round(time.time() - t)} s)', flush=True)
    else:
        for a in args:
            img, (x0, y0) = paint_tile(a)
            full[y0 * T:y0 * T + img.shape[0], x0 * T:x0 * T + img.shape[1]] = img
    if only:
        x0, y0 = only[0] * TW * T, only[1] * TH * T
        out = os.path.join(ROOT, 'Tools', 'ArtGen2', 'previews', f'south_tile_{only[0]}_{only[1]}.png')
        Image.fromarray(full[y0:y0 + TH * T, x0:x0 + TW * T]).save(out); print('preview', out); return
    os.makedirs(OUT, exist_ok=True)
    n = 0
    for cy in range(0, H * T, CHUNK):
        for cx in range(0, W * T, CHUNK):
            part = full[cy:cy + CHUNK, cx:cx + CHUNK]
            path = os.path.join(OUT, f's_{cx // CHUNK}_{cy // CHUNK}.png')
            Image.fromarray(part).save(path); write_meta(path); n += 1
    # the map: one pixel per cell, like the old world's, and both together
    mp_path = os.path.join(SOUTH, 'south_map.png')
    PD.world_map(full, [r[:W] for r in ent], mp_path)
    old = Image.open(os.path.join(ROOT, 'Assets', 'Art', 'World', 'world_map.png')).convert('RGB')
    new = Image.open(mp_path).convert('RGB')
    both = Image.new('RGB', (W, old.height + new.height))
    both.paste(old, (0, 0)); both.paste(new.resize((W, new.height)), (0, old.height))
    fpath = os.path.join(SOUTH, 'world_full_map.png'); both.save(fpath)
    for pth in (mp_path, fpath):
        if not os.path.exists(pth + '.meta'):
            s = open(os.path.join(ROOT, 'Assets', 'Art', 'World', 'world_map.png.meta'), encoding='utf-8').read().splitlines()
            s[1] = 'guid: ' + uuid.uuid4().hex
            open(pth + '.meta', 'w', encoding='utf-8', newline='\n').write('\n'.join(s) + '\n')
    Image.fromarray(full).resize((W * T // 8, H * T // 8), Image.BOX).save(os.path.join(ROOT, 'Tools', 'ArtGen2', 'previews', 'south_ground_preview.png'))
    print('chunks', n, 'secs', round(time.time() - t))


if __name__ == '__main__':
    main()
