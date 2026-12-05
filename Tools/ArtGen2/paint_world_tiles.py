"""Repaint only some surface tiles of the ONE merged map (2026-12-05), after a small edit of World2.txt.

  python Tools/ArtGen2/paint_world_tiles.py 0 0 1 0 ...     (pairs: tile x, tile y; a tile is 120 x 100 cells)

The other chunks stay as they are: the existing Assets/Art/World/Ground/ground_<cx>_<cy>.png are read back, the given
tiles are painted on top with the same global-coordinate painter as paint_world_merged.py (so they meet the old ones
without seams), only the chunks they touch are written again, and world_map.png is rebuilt from the whole surface.
"""
import os, sys, time
import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import paint_world_merged as PW   # noqa: E402

T, CHUNK, OUT = PW.T, PW.CHUNK, PW.OUT


def main():
    nums = [int(a) for a in sys.argv[1:]]
    tiles = list(zip(nums[0::2], nums[1::2]))
    if not tiles: raise SystemExit(__doc__)
    t = time.time()
    W, H, SW, SH, ter, ent = PW.load()
    full = np.zeros((H * T, W * T, 3), np.uint8); full[:] = PW.VOID
    for f in os.listdir(OUT):
        if not (f.startswith('ground_') and f.endswith('.png')): continue
        cx, cy = map(int, f[7:-4].split('_'))
        im = np.asarray(Image.open(os.path.join(OUT, f)).convert('RGB'))
        full[cy * CHUNK:cy * CHUNK + im.shape[0], cx * CHUNK:cx * CHUNK + im.shape[1]] = im
    touched = set()
    for (tx, ty) in tiles:
        img, (x0, y0) = PW.paint_surface_tile(ter, SW, SH, tx, ty, ty * 97 + tx)
        full[y0 * T:y0 * T + img.shape[0], x0 * T:x0 * T + img.shape[1]] = img[:, :, :3]
        for cy in range(y0 * T // CHUNK, (y0 * T + img.shape[0] - 1) // CHUNK + 1):
            for cx in range(x0 * T // CHUNK, (x0 * T + img.shape[1] - 1) // CHUNK + 1): touched.add((cx, cy))
        print(f'  tile {tx},{ty} painted ({round(time.time() - t)} s)', flush=True)
    for (cx, cy) in sorted(touched):
        part = full[cy * CHUNK:(cy + 1) * CHUNK, cx * CHUNK:(cx + 1) * CHUNK]
        Image.fromarray(part).save(os.path.join(OUT, f'ground_{cx}_{cy}.png'))
    surf = full[:SH * T, :SW * T]
    PW.PD.world_map(surf, [r[:SW] for r in ent[:SH]], os.path.join(OUT, '..', 'world_map.png'))
    print(f'chunks rewritten {len(touched)}, world_map.png updated, {round(time.time() - t, 1)} s')


if __name__ == '__main__':
    main()
