"""Painted ground of the Void (2026-12-25): the painter of Hell (paint_hell.py) with another matter, broken land over a sky without a bottom.

  python Tools/ArtGen2/paint_void.py [out folder]      (after Tools/GameGen/void_world.py)
  -> Resources/VoidGround/void_ground_<cx>_<cy>.png (512 x 512, 16 px a cell, cy 0 = north) + map.png (3 px a cell)
The abyss and the bridges stay transparent: the game draws the moving stars and the bridges underneath."""
import os, sys, uuid
import numpy as np
from PIL import Image
from scipy import ndimage
import paint_hell as ph

ROOT = ph.ROOT
SRC = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'Void.txt')
OUT = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'VoidGround')
CELL, CHUNK = 16, 512
ph.VOID, ph.INK = (9, 8, 14), (14, 11, 24)
ph.RED = [(74, 62, 112), (60, 50, 94), (38, 31, 64), (27, 22, 48)]           # the cliffs over the abyss
ph.OCH = [(142, 128, 190), (112, 98, 160), (78, 66, 122), (52, 43, 86)]      # their corners, spectral
# each region its own darkness: charcoal, green night, abyssal blue, ash, dark red, violet
FLOOR = {'P': (66, 62, 82), 'B': (40, 54, 58), 'A': (46, 58, 88), 'M': (52, 56, 80), 'C': (76, 72, 80), 'F': (74, 50, 62), 'T': (66, 50, 94), 'N': (42, 32, 58), '~': (19, 26, 52)}
VEIN = {'P': (112, 96, 160), 'B': (66, 132, 118), 'A': (92, 156, 214), 'M': (84, 120, 190), 'C': (150, 142, 156), 'F': (176, 58, 72), 'T': (178, 112, 240), 'N': (222, 52, 84), '~': (44, 62, 112)}
ph.FLOOR = FLOOR


def load():
    L = open(SRC, encoding='utf-8').read().split('\n'); W, H = map(int, L[0].split()[1:3]); i, j = L.index('TERRAIN') + 1, L.index('REGIONS') + 1
    return W, H, np.array([list(r) for r in L[i:i + H]]), np.array([list(r) for r in L[j:j + H]])


def dress(img, T, R, W, H):
    """veins of light under the ground, the mirror of the sea, dust of stars: computed on the whole picture in bands"""
    h, w = img.shape[:2]
    for y0 in range(0, h, 512):
        y1 = min(h, y0 + 512); ph.ORG[:] = [y0, 0]; q = img[y0:y1]; n = y1 - y0
        cell = lambda A: np.repeat(np.repeat(A[y0 // CELL:(y1 + CELL - 1) // CELL], CELL, 0)[y0 % CELL:y0 % CELL + n], CELL, 1)
        reg, ter = cell(R), cell(T); solid = q[..., 3] == 255; ground = solid & np.isin(ter, ['.', 'p', 'w'])
        inner = ndimage.binary_erosion(ground, iterations=5)
        a, b = ph.noise(n, w, 34, 41), ph.noise(n, w, 13, 42); vein = np.abs(a + .35 * b - .67); hot = ph.noise(n, w, 90, 43)
        Y, X = np.mgrid[y0:y1, 0:w]; mirror = reg == '~'
        for r, c in VEIN.items():
            m = inner & (reg == r) & (hot > (.52 if r in 'TNAF' else .62))
            if r == '~': continue
            q[m & (vein < .030), :3] = (q[m & (vein < .030), :3] * .62).astype(np.uint8); k = m & (vein < .011); q[k, :3] = c
            k = m & (vein < .004); q[k, :3] = np.minimum(255, np.array(c) * 1.25).astype(np.uint8)
        # the sea: long still strokes and a few stars that are not in any sky
        s = mirror & inner & (((Y // 2 + (a * 22).astype(int)) % 11) == 0) & (ph.noise(n, w, 9, 44) > .56); q[s, :3] = (38, 52, 96)
        g = np.random.default_rng(77 + y0).random((n, w)); q[mirror & inner & (g < .0011), :3] = (146, 164, 224)
        dust = inner & ~mirror & (g > .9985); q[dust, :3] = np.minimum(255, q[dust, :3] * 1.7 + 14).astype(np.uint8)
        # ash of dead worlds, roots of the forest, worn slabs of the fortress
        m = inner & (reg == 'C') & (ph.noise(n, w, 20, 45) > .64) & ((X + Y) % 2 == 0); q[m, :3] = (q[m, :3] * 1.16).astype(np.uint8)
        m = inner & (reg == 'F') & (((X + (Y // 16 % 2) * 12) % 24 == 0) | (Y % 16 == 0)) & (ph.noise(n, w, 30, 46) > .42); q[m, :3] = (q[m, :3] * .72).astype(np.uint8)
        m = inner & (reg == 'B') & (np.abs(ph.noise(n, w, 22, 47) - .5) < .02); q[m, :3] = (24, 32, 36)
        img[y0:y1] = q


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else OUT; real = out == OUT
    W, H, T, R = load(); R = np.where(T == 'w', '~', R); P = np.where(np.isin(T, ['H']), 'L', np.where(T == 'G', '=', np.where(T == 'w', '.', T)))
    img = ph.world(P, R, W, H, W)
    for old, new in (((150, 40, 62), (34, 29, 46)), ((196, 84, 96), (74, 66, 96))): img[(img[..., :3] == old).all(-1), :3] = new      # the ember pebbles of Hell are plain here
    dress(img, T, R, W, H); os.makedirs(out, exist_ok=True)
    tm = open(os.path.join(ph.FXD, '..', 'Fx2', 'arcane_anim_48x48.png.meta'), encoding='utf-8').read(); first = tm.split('guid: ')[1].split('\n')[0]
    cols, rows = -(-W * CELL // CHUNK), -(-H * CELL // CHUNK)
    if real: sys.path.insert(0, os.path.join(ROOT, 'Tools', 'CharAnim')); import fix_slicing
    for j in range(rows):
        for i in range(cols):
            c = np.zeros((CHUNK, CHUNK, 4), np.uint8); c[..., :3] = ph.VOID; c[..., 3] = 255; q = img[j * CHUNK:(j + 1) * CHUNK, i * CHUNK:(i + 1) * CHUNK]; c[:q.shape[0], :q.shape[1]] = q
            f = os.path.join(out, f'void_ground_{i}_{j}.png'); Image.fromarray(c, 'RGBA').save(f)
            if real:
                m = f + '.meta'; g = open(m, encoding='utf-8').read().split('guid: ')[1].split('\n')[0] if os.path.exists(m) else uuid.uuid4().hex
                open(m, 'w', encoding='utf-8', newline='\n').write(tm.replace(first, g)); fix_slicing.fix_sheet(f, CHUNK, [.5, .5], False)
    a = np.zeros((H * 3, W * 3, 3), np.uint8)
    for y in range(H * 3): r = img[(y * 16) // 3 + 2, (np.arange(W * 3) * 16) // 3 + 2]; a[y] = np.where(r[:, 3:] > 0, np.minimum(255, r[:, :3] * 1.35), (8, 6, 16))
    a[np.kron(T == '=', np.ones((3, 3), bool))] = (150, 134, 206); Image.fromarray(a).save(os.path.join(out, 'map.png'))
    bg = np.zeros((*img.shape[:2], 3), np.uint8); bg[...] = (6, 5, 14); al = img[..., 3:] > 0
    Image.fromarray(np.where(al, img[..., :3], bg)).save(os.path.join(ROOT, 'Documentation', 'CharacterPreviews', 'void_ground.png') if real else os.path.join(out, 'prev.png')); print('ok', cols, 'x', rows)


if __name__ == '__main__': main()
