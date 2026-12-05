"""Castle art (2026-12-05) from the user's castle pack in Casttle/ (castle_tileset.png, caslePropsSheet.png,
castleBg.png) -> Assets/Art/World/Castle/, for the ten castle-dungeons (Tools/GameGen/castles.py).

  python Tools/ArtGen2/castle_art.py

The pack is drawn for a side view; the game looks from above, so:
  * floors  : the pack's dark back-wall bricks, lifted and flattened into flagstones (4 variants)
  * walls   : the bordered stone block is the top of a wall (cut as a 3x3 nine-slice), the brick block is the wall's
              face seen from the south (the row under each wall top), the cracked blocks mark secret walls
  * props   : torches, chests, keys, potions, banners, armour, doors, portcullis, spikes, saws, cages, barrels,
              crates, skeletons and signs, with their animation frames as *_anim_WxH strips (the importer slices them)
  * traps   : spikes rising (4 frames), a fire jet (6 frames, drawn here), a pit, the moving platform
  * the back wall of the boss hall: castleBg.png (arches and windows)
  * one entrance per biome: a gatehouse with two towers drawn from the same stones, each in its own colours and with
    its own touch (snow on the battlements, sand, moss, lava cracks, sea weed ...), 10 x 9 cells.
Everything is written at the game's 16 px per unit. Preview: Tools/ArtGen2/previews/castle_art.png
"""
import os

import numpy as np
from PIL import Image

import castle_dark_art
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
SRC = os.path.join(ROOT, 'Casttle')
OUT = os.path.join(ROOT, 'Assets', 'Art', 'World', 'Castle')
PREV = os.path.join(ROOT, 'Tools', 'ArtGen2', 'previews', 'castle_art.png')
COL = 384                                      # the props sheet keeps each animation frame in its own 384 px column

TILES = np.array(Image.open(os.path.join(SRC, 'castle_tileset.png')).convert('RGBA'))
PROPS = np.array(Image.open(os.path.join(SRC, 'caslePropsSheet.png')).convert('RGBA'))
BG = np.array(Image.open(os.path.join(SRC, 'castleBg.png')).convert('RGBA'))
rng = np.random.default_rng(77)
written = []


def save(name, arr):
    os.makedirs(OUT, exist_ok=True)
    Image.fromarray(np.ascontiguousarray(arr).astype(np.uint8), 'RGBA').save(os.path.join(OUT, name + '.png'))
    written.append((name, arr))


def tile(tx, ty, w=1, h=1):
    return TILES[ty * 16:(ty + h) * 16, tx * 16:(tx + w) * 16].copy()


def adjust(a, k=1.0, add=0, sat=1.0):
    out = a.copy().astype(np.float32)
    rgb = out[..., :3]
    grey = rgb.mean(-1, keepdims=True)
    rgb = grey + (rgb - grey) * sat
    out[..., :3] = np.clip(rgb * k + add, 0, 255)
    return out.astype(np.uint8)


# ------------------------------------------------------------------ tiles
def tiles():
    dark = tile(11, 1, 2, 2)                    # the 2x2 back-wall bricks
    big = tile(11, 5, 3, 3)                     # the 3x3 dark brick block
    floors = [dark[:16, :16], dark[:16, 16:], dark[16:, :16], big[16:32, 16:32]]
    for i, f in enumerate(floors):
        f = adjust(f, 1.5, 14, 0.8)
        f[..., 3] = 255
        save(f'castle_floor_{i}', f)
    top = tile(1, 1, 3, 3)                      # bordered block: the top of a wall seen from above
    names = [['tl', 't', 'tr'], ['l', 'c', 'r'], ['bl', 'b', 'br']]
    for j in range(3):
        for i in range(3):
            t = top[j * 16:(j + 1) * 16, i * 16:(i + 1) * 16].copy()
            t[..., 3] = 255
            save(f'castle_walltop_{names[j][i]}', adjust(t, 0.9))
    face = tile(5, 5, 3, 2)                     # brick block: the south face of a wall
    for i in range(3):
        f = face[0:16, i * 16:(i + 1) * 16].copy(); f[..., 3] = 255
        save(f'castle_wallface_{i}', f)
    crack = tile(6, 9, 3, 3)                    # cracked bricks: a wall that sounds hollow (secret passage)
    c = crack[16:32, 16:32].copy(); c[..., 3] = 255
    save('castle_wallface_crack', c)
    rune = tile(1, 9, 3, 3)                     # blue-veined bricks: the rune walls of the boss floor
    r = rune[16:32, 16:32].copy(); r[..., 3] = 255
    save('castle_wallface_rune', r)
    for i, (tx, ty) in enumerate(((10, 9), (12, 9), (10, 11), (12, 11))):
        save(f'castle_vine_{i}', tile(tx, ty))
    # the pit: a black hole with the bricks of its rim falling into the dark
    pit = np.zeros((16, 16, 4), np.uint8); pit[..., 3] = 255
    for y in range(16):
        pit[y, :, :3] = int(4 + 10 * max(0, 1 - y / 6))
    rim = adjust(face[0:5, 0:16], 0.55)
    pit[0:5] = rim; pit[0:5, :, 3] = 255
    save('castle_pit', pit)
    # moving platform: the pack's ledge (3 tiles) seen from above, with its iron ring
    plat = tile(5, 1, 3, 1)
    plat = np.concatenate([plat, adjust(plat[::-1], 0.6)], 0)
    plat[..., 3] = np.where(plat[..., 3] > 0, 255, 0)
    save('castle_platform', plat)


# ------------------------------------------------------------------ props
def prop_frames(x, y, w, h, n, pad=1):
    fr = [PROPS[y - pad:y + h + pad, x + c * COL - pad:x + c * COL + w + pad].copy() for c in range(n)]
    return fr


def strip(name, fr, cw=None, ch=None, anchor='bottom'):
    h = max(f.shape[0] for f in fr); w = max(f.shape[1] for f in fr)
    cw, ch = max(cw or w, w), max(ch or h, h)                    # never smaller than the frames
    cells = []
    for f in fr:
        c = np.zeros((ch, cw, 4), np.uint8)
        fh, fw = f.shape[:2]
        x0 = (cw - fw) // 2
        y0 = ch - fh if anchor == 'bottom' else (ch - fh) // 2
        c[y0:y0 + fh, x0:x0 + fw] = f[:ch, :cw]
        cells.append(c)
    if len(cells) == 1:
        save(name, cells[0])
    else:
        save(f'{name}_anim_{cw}x{ch}', np.concatenate(cells, 1))


def props():
    strip('castle_torch', prop_frames(129, 84, 13, 28, 4), 16, 32)
    strip('castle_chest', prop_frames(78, 89, 30, 25, 4), 32, 26)
    strip('castle_key', prop_frames(160, 96, 24, 16, 4), 24, 16, anchor='mid')
    for k, x in (('red', 208), ('blue', 240), ('yellow', 272)):
        strip(f'castle_potion_{k}', prop_frames(x, 86, 16, 28, 4), 16, 30)
    strip('castle_banner', prop_frames(79, 127, 34, 49, 5), 36, 50)
    strip('castle_armor', prop_frames(130, 127, 28, 50, 1), 30, 52)
    strip('castle_door', prop_frames(175, 127, 50, 50, 3), 52, 52)
    strip('castle_portcullis', prop_frames(239, 127, 50, 50, 4), 52, 52)
    strip('castle_cage', prop_frames(335, 159, 33, 82, 1), 36, 84)
    strip('castle_spikes_row', prop_frames(79, 191, 49, 34, 1), 50, 36)
    strip('castle_painting', prop_frames(159, 191, 34, 34, 1), 36, 36)
    strip('castle_saw', prop_frames(255, 201, 41, 24, 3), 44, 26)
    for name, x in (('castle_skeleton', 31), ('castle_barrel', 79), ('castle_crate', 127), ('castle_sign_arrow', 207)):
        strip(name, prop_frames(x, 248, 25, 25, 1), 26, 26)
    strip('castle_sign', prop_frames(175, 247, 25, 26, 1), 26, 28)
    # a single spike tile that rises: holes -> tips -> half -> up (two spikes of the pack's row in one cell)
    sp = PROPS[191:225, 79:128]
    two = sp[:, 0:17]
    frames = []
    for k, show in enumerate((0, 6, 14, 34)):
        c = np.zeros((24, 16, 4), np.uint8)
        for hx in (3, 11):                                       # the holes in the floor
            c[19:22, hx - 2:hx + 2] = (12, 12, 16, 255)
        if show:
            part = two[34 - show:34, 0:16]
            part = np.array(Image.fromarray(part).resize((16, max(1, int(show * 0.62))), Image.NEAREST))
            c[21 - part.shape[0]:21] = np.where(part[..., 3:4] > 0, part, c[21 - part.shape[0]:21])
        frames.append(c)
    save('castle_spiketrap_anim_16x24', np.concatenate(frames, 1))
    # the fire jet: a nozzle in the floor that spits a column of flame (drawn here, 6 frames)
    fj = []
    for k in range(6):
        c = np.zeros((48, 16, 4), np.uint8)
        c[42:46, 4:12] = (40, 36, 40, 255); c[43:45, 6:10] = (14, 10, 10, 255)
        hgt = [0, 10, 26, 40, 34, 16][k]
        for y in range(44 - hgt, 44):
            t = (44 - y) / max(1, hgt)
            half = max(1, int(5 * (1 - t * 0.7) + rng.integers(-1, 2)))
            col = (255, 240, 170) if t < 0.25 else (255, 170, 50) if t < 0.6 else (220, 70, 25)
            c[y, 8 - half:8 + half] = (*col, 255)
        fj.append(c)
    save('castle_firejet_anim_16x48', np.concatenate(fj, 1))
    # a heart (life) to pick up: drawn here, in the pack's red
    heart = ["..##.##..", ".#oo#oo#.", "#oowoooo#", "#ooooooo#", ".#ooooo#.", "..#ooo#..", "...#o#...", "....#...."]
    hc = np.zeros((10, 11, 4), np.uint8)
    for y, r in enumerate(heart):
        for x, ch in enumerate(r):
            if ch == '#': hc[y + 1, x + 1] = (90, 16, 24, 255)
            elif ch == 'o': hc[y + 1, x + 1] = (220, 40, 52, 255)
            elif ch == 'w': hc[y + 1, x + 1] = (255, 200, 200, 255)
    save('castle_heart', hc)
    # the boss hall's back wall: the arches and windows of castleBg.png (20 x 11 cells)
    save('castle_hall_backwall', BG.copy())


# ------------------------------------------------------------------ entrances, one per biome
BIOMES = {
    # id: (stone tint rgb multipliers, accent, touch)
    'a': ((1.0, 1.0, 1.0), (200, 40, 40), 'grass'),       # Valles de Valtherion
    'b': ((0.85, 1.05, 0.85), (40, 140, 60), 'moss'),     # Bosque Eterno
    'c': ((1.25, 1.2, 1.05), (230, 190, 70), 'gold'),     # Aurelith
    'd': ((0.95, 0.8, 1.1), (130, 40, 150), 'shadow'),    # Noxheim
    'e': ((0.95, 1.08, 1.3), (90, 160, 230), 'snow'),     # Valgrimm
    'f': ((1.35, 1.1, 0.8), (220, 140, 40), 'sand'),      # Desierto
    'g': ((0.8, 0.65, 0.6), (255, 90, 20), 'lava'),       # Drakmor
    'h': ((0.8, 0.75, 1.0), (160, 60, 220), 'rune'),      # Torre Prohibida
    'i': ((1.1, 1.05, 1.0), (40, 70, 200), 'royal'),      # Reino de Valtherion
    'j': ((0.85, 1.05, 1.05), (40, 160, 160), 'sea'),     # Ruinas Eternas
}


def tint(a, m):
    out = a.copy().astype(np.float32)
    out[..., :3] *= np.array(m, np.float32)
    return np.clip(out, 0, 255).astype(np.uint8)


def paste(dst, src, x, y):
    h, w = min(src.shape[0], dst.shape[0] - y), min(src.shape[1], dst.shape[1] - x)     # clipped at the edges
    if h <= 0 or w <= 0: return
    src = src[:h, :w]
    m = src[..., 3:4] > 0
    dst[y:y + h, x:x + w] = np.where(m, src, dst[y:y + h, x:x + w])


def entrance(b):
    m, accent, touch = BIOMES[b]
    W, H = 160, 144
    img = np.zeros((H, W, 4), np.uint8)
    face = tile(5, 5, 3, 2)
    top = tile(1, 1, 3, 3)
    col = tile(9, 1, 1, 3)
    ledge = tile(5, 1, 3, 1)
    # the curtain wall between the towers
    for y in range(40, 128, 16):
        for x in range(32, 128, 16):
            paste(img, face[(y // 16 % 2) * 16:(y // 16 % 2) * 16 + 16, (x // 16 % 3) * 16:(x // 16 % 3) * 16 + 16], x, y)
    for x in range(32, 128, 16):                                 # battlements
        paste(img, ledge[:, (x // 16 % 3) * 16:(x // 16 % 3) * 16 + 16], x, 32)
        if (x // 16) % 2 == 0: paste(img, top[0:16, 16:32], x, 16)
    # two towers
    for tx in (0, 120):
        for y in range(24, 136, 16):
            for x in range(tx, tx + 40, 16):
                paste(img, face[(y // 16 % 2) * 16:(y // 16 % 2) * 16 + 16, ((x - tx) // 16 % 3) * 16:((x - tx) // 16 % 3) * 16 + 16], x, y)
        for x in range(tx, tx + 40, 16):
            paste(img, ledge[:, ((x - tx) // 16 % 3) * 16:((x - tx) // 16 % 3) * 16 + 16], x, 16)
        for x in (tx, tx + 24):
            paste(img, top[0:16, 0:16] if x == tx else top[0:16, 32:48], x, 0)
        paste(img, col, tx + 12, 40)                             # an arrow-slit pillar
        img[60:76, tx + 18:tx + 22] = (8, 8, 12, 255)
    img[..., :3] = tint(img, m)[..., :3]
    # the gate: the pack's portcullis in its stone arch, two banners, two torches
    gate = PROPS[127:177, 239:289]
    paste(img, gate, 55, 86)
    ban = PROPS[127:176, 79:113].copy()
    ban[..., :3] = np.where((ban[..., 0:1] > 120) & (ban[..., 1:2] < 90), np.array(accent, np.uint8), ban[..., :3])
    paste(img, ban, 36, 52); paste(img, ban, 90, 52)
    torch = PROPS[84:112, 129:142]
    paste(img, torch, 44, 104); paste(img, torch, 104, 104)
    # the touch of the biome
    r = np.random.default_rng(ord(b))
    if touch == 'snow':
        for y0 in (0, 16, 32):
            for x in range(W):
                if img[y0 + 1, x, 3] and r.random() < 0.85:
                    img[y0:y0 + 3 + r.integers(0, 2), x] = (236, 244, 255, 255)
        for _ in range(40):
            x, y = r.integers(0, W), r.integers(36, 130)
            if img[y, x, 3]: img[y, x] = (225, 238, 255, 255)
    elif touch == 'sand':
        img[128:144, :, :] = 0
        for x in range(W):
            hgt = 4 + int(3 * np.sin(x / 9)) + r.integers(0, 2)
            img[136 - hgt:136, x] = np.where(img[136 - hgt:136, x, 3:4] > 0, (200, 160, 90, 255), img[136 - hgt:136, x])
    elif touch in ('moss', 'sea'):
        c = (60, 130, 50) if touch == 'moss' else (40, 120, 110)
        for _ in range(260):
            x, y = r.integers(0, W), r.integers(20, 136)
            if img[y, x, 3] and r.random() < 0.7:
                img[y:y + r.integers(1, 4), x] = (*c, 255)
    elif touch == 'lava':
        for _ in range(16):
            x, y = r.integers(4, W - 4), r.integers(40, 130)
            for k in range(r.integers(4, 10)):
                if 0 <= y + k < H and img[y + k, x, 3]:
                    img[y + k, x] = (255, 120 + 10 * k, 30, 255)
                x += r.integers(-1, 2)
    elif touch == 'rune':
        for _ in range(30):
            x, y = r.integers(0, W), r.integers(30, 130)
            if img[y, x, 3]: img[y, x:x + 2] = (190, 110, 255, 255)
    elif touch in ('gold', 'royal'):
        img[31:33, 32:128] = np.where(img[31:33, 32:128, 3:4] > 0, (*accent, 255), img[31:33, 32:128])
    elif touch == 'grass':
        for x in range(W):
            if img[134, x, 3] and r.random() < 0.7: img[130 + r.integers(0, 3):136, x] = (70, 130, 50, 255)
    elif touch == 'shadow':
        img[..., :3] = (img[..., :3] * 0.85).astype(np.uint8)
    img = castle_dark_art.haunt(img, b)                          # 2026-12-05: every castle is a dark one
    save(f'castle_entrance_{b}', img)


def preview():
    pad = 4
    W = 720
    x = y = 0; rowh = 0
    pos = []
    for name, a in written:
        h, w = a.shape[:2]
        if x + w > W: x = 0; y += rowh + pad; rowh = 0
        pos.append((x, y, a)); x += w + pad; rowh = max(rowh, h)
    bg = Image.new('RGBA', (W, y + rowh + pad), (70, 74, 84, 255))
    for (x, y, a) in pos:
        bg.alpha_composite(Image.fromarray(a.astype(np.uint8), 'RGBA'), (x, y))
    os.makedirs(os.path.dirname(PREV), exist_ok=True)
    bg.resize((bg.width * 2, bg.height * 2), Image.NEAREST).save(PREV)


def main():
    tiles(); props(); castle_dark_art.main()
    for b in BIOMES: entrance(b)
    preview()
    print(len(written), 'sprites ->', OUT, '| preview', PREV)


if __name__ == '__main__':
    main()
