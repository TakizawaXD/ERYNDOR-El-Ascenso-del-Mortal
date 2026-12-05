"""The horned wraith with green fire hands (SourceArt/WispWraith/wisp_wraith_sheet.webp, 2026-12-05) -> one enemy,
EL ESPECTRO FATUO (WispWraith), and its own green fireball for LichFx.

  python Tools/CharAnim/wispwraith.py

The sheet is one big labelled board (IDLE 6, WALK 8, RUN 6, JUMP 6, ATTACK 6, SPECIAL 4, HURT 4, DIE 4, HURT/RECOVER 4,
EFFECTS, PROJECTILE) drawn at about three times the game's scale. The black label boxes are wiped, every frame is cut
from its band at the sheet's own resolution (HD, 2026-12-05: ~110 px tall at 48 px per unit, so it stands as tall as
the other roster monsters but with three times their detail) and put in a 192 px cell with the robe's bottom 36 px over
the cell's floor and the body (not the flames) centred, like roster.py does. Side view only: the sheet
faces right (its flames trail behind it); Left is the mirror.
  Idle <- IDLE, Walk <- WALK, Run <- RUN, Attack / HeavyAttack <- ATTACK (the crescent is the hit),
  SpecialAttack <- the first four ATTACK frames (the fireball leaves on the 4th), CastSpell <- SPECIAL (the green pillar
  of its blink), Dodge / Roll <- JUMP, Hurt <- HURT, Death <- DIE, Taunt <- HURT/RECOVER.
The PROJECTILE row gives Resources/LichFx/wisp_bolt.png (3 frames, 102 x 66) and the slash burst of ATTACK gives
wisp_impact.png (4 frames, 116 x 116), both HD (LichFx shows them at 68 px per unit).
"""
import json
import os

import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
SRC = os.path.join(ROOT, 'SourceArt', 'WispWraith', 'wisp_wraith_sheet.webp')
KEY = 'WispWraith'
OUT = os.path.join(ROOT, 'Assets', 'Art', 'Characters', KEY)
FXOUT = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'LichFx')
PREVIEW = os.path.join(ROOT, 'Documentation', 'CharacterPreviews', 'wisp_wraith.png')
CELL, BELOW, SCALE, FPS, PPU = 192, 36, 1.0, 10.0, 48      # HD: the sheet's own resolution, 3x the pixels per unit

LABELS = [(6, 95, 6, 25), (563, 659, 6, 25), (6, 88, 161, 180), (578, 665, 161, 180), (6, 113, 298, 317),
          (583, 758, 298, 317), (424, 507, 464, 483), (6, 88, 465, 484), (777, 953, 467, 486), (783, 912, 602, 620),
          (6, 112, 603, 622)]


def even(x0, x1, n):
    w = (x1 - x0) / n
    return [(int(x0 + i * w), int(x0 + (i + 1) * w)) for i in range(n)]


# band -> (y0, y1, frame column ranges)
BANDS = {
    'Idle': (26, 158, [(14, 106), (135, 214), (224, 294), (304, 378), (388, 460), (469, 544)]),
    'Walk': (26, 158, even(570, 1122, 8)),
    'Run': (181, 296, even(8, 562, 6)),
    'Jump': (160, 296, [(582, 671), (687, 768), (790, 872), (890, 961), (980, 1049), (1054, 1115)]),
    'Attack': (318, 460, even(6, 595, 6)),
    'Special': (280, 460, [(609, 694), (723, 820), (846, 954), (973, 1115)]),
    'Hurt': (485, 598, [(12, 88), (105, 180), (195, 265), (277, 380)]),
    'Die': (485, 598, [(421, 483), (493, 550), (562, 649), (656, 743)]),
    'Recover': (487, 598, [(778, 882), (888, 962), (973, 1039), (1054, 1116)]),
}


def sheet():
    im = np.array(Image.open(SRC).convert('RGBA'))
    for x0, x1, y0, y1 in LABELS:
        im[y0 - 1:y1 + 2, x0 - 2:x1 + 3] = 0
    return im


def shrink(f, scale):
    h, w = f.shape[:2]
    if abs(scale - 1.0) < 1e-6:
        a = f.copy(); a[a[..., 3] < 24] = 0
        return a
    im = Image.fromarray(f, 'RGBA').resize((max(1, round(w * scale)), max(1, round(h * scale))), Image.LANCZOS)
    a = np.array(im)
    a[a[..., 3] < 24] = 0                                     # HD: the soft edges stay, only the faint haze goes
    return a


def body_mask(f):
    """the wraith itself (robe and skull), not its green fire"""
    r, g, b, al = [f[..., i].astype(int) for i in range(4)]
    green = (g > r + 30) & (g > b + 10)
    return (al > 0) & ~green


def place(f):
    out = np.zeros((CELL, CELL, 4), np.uint8)
    m = body_mask(f)
    if not m.any():
        m = f[..., 3] > 0
    ys, xs = np.nonzero(m)
    cx, bottom = int(round(xs.mean())), ys.max()            # body centre, robe bottom
    h, w = f.shape[:2]
    for y in range(h):
        Y = y - bottom + (CELL - BELOW)
        if not 0 <= Y < CELL:
            continue
        X = np.arange(w) - cx + CELL // 2
        ok = (X >= 0) & (X < CELL) & (f[y, :, 3] > 0)
        out[Y, X[ok]] = f[y, ok]
    return out


def clean(f):
    """drops the bits of the neighbour frames that an even split leaves on the edges (small specks touching the sides)"""
    from scipy import ndimage
    lab, n = ndimage.label(ndimage.binary_dilation(f[..., 3] > 0, iterations=2))
    w = f.shape[1]
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        touches = sl[1].start == 0 or sl[1].stop == w
        if touches and (lab[sl] == i).sum() < 900:
            f[lab == i] = 0
    return f


def frames(im, band, mirror=False):
    y0, y1, cols = BANDS[band]
    fs = []
    for x0, x1 in cols:
        f = clean(im[y0:y1, x0:x1].copy())
        if mirror:
            f = f[:, ::-1].copy()
        fs.append(place(shrink(f, SCALE)))
    return fs


def ev(items):
    return [dict(frame=f, fn='AnimEvent', arg=a) for f, a in items]


def build(im):
    F = {b: frames(im, b) for b in BANDS}
    clips = []

    def put(clip, cat, fs, loop, events=(), fps=FPS):
        for dname in ('Left', 'Right'):
            out = fs if dname == 'Right' else [np.ascontiguousarray(f[:, ::-1]) for f in fs]
            rel = f'{cat}/{KEY}_{clip}_{dname}.png'
            p = os.path.join(OUT, rel)
            os.makedirs(os.path.dirname(p), exist_ok=True)
            Image.fromarray(np.concatenate(out, axis=1), 'RGBA').save(p)
            clips.append(dict(name=clip, dir=dname, file=rel, frames=len(out), seq=list(range(len(out))), fps=fps,
                              loop=loop, size=[CELL * len(out), CELL], events=ev(events)))

    put('Idle', 'Idle', F['Idle'], True, fps=8)
    put('Walk', 'Walk', F['Walk'], True)
    put('Run', 'Walk', F['Run'], True, fps=12)
    slash = [(0, 'Telegraph'), (2, 'Anticipation'), (4, 'HitOn'), (5, 'HitOff'), (5, 'End')]
    put('Attack', 'Attack', F['Attack'], False, slash)
    put('HeavyAttack', 'Attack', F['Attack'], False, slash, fps=8)
    put('SpecialAttack', 'Special', F['Attack'][:4], False, [(1, 'Anticipation'), (3, 'Projectile'), (3, 'End')], fps=8)
    put('CastSpell', 'Special', F['Special'], False, [(3, 'End')], fps=9)
    put('Dodge', 'Combat', F['Jump'], False, [(5, 'End')], fps=14)
    put('Roll', 'Combat', F['Jump'], False, [(5, 'End')], fps=14)
    put('Taunt', 'Special', F['Recover'], False)
    put('Hurt', 'Hurt', F['Hurt'][:3], False, fps=12)
    put('Death', 'Death', F['Die'], False, fps=8)
    man = dict(character=KEY, source='wisp_wraith_sheet (side-view, own import)', cell=CELL, pivot=[0.5, BELOW / CELL],
               ppu=PPU, body_px=36, clips=clips)          # body_px in game pixels (16 per unit)
    with open(os.path.join(OUT, f'{KEY}_animations.json'), 'w', encoding='utf-8') as fh:
        json.dump(man, fh, indent=1)
    return F


def fit(f, w, h, ax=0.62):
    """a sprite into a w x h cell, its bright head at ax of the width (LichFx bolts use pivot 0.62)"""
    out = np.zeros((h, w, 4), np.uint8)
    ys, xs = np.nonzero(f[..., 3])
    f = f[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    k = min((w - 2) / f.shape[1], (h - 2) / f.shape[0], 1.0)
    f = shrink(f, k) if k < 1 else f
    fh, fw = f.shape[:2]
    x0 = min(w - fw, max(0, int(w * ax) - fw // 2 - (fw // 4 if ax > 0.5 else 0)))
    y0 = (h - fh) // 2
    out[y0:y0 + fh, x0:x0 + fw] = f
    return out


def export_fx(im):
    os.makedirs(FXOUT, exist_ok=True)
    bolts = [im[625:690, x0:x1] for x0, x1 in even(784, 1122, 4)[:3]]           # the three green fireballs (point right)
    strip = [fit(shrink(b, 1.24), 102, 66) for b in bolts]
    Image.fromarray(np.concatenate(strip, axis=1), 'RGBA').save(os.path.join(FXOUT, 'wisp_bolt.png'))
    burst = im[318:460, 497:595]                                                  # the slash burst at the end of ATTACK
    ys, xs = np.nonzero(burst[..., 3])
    burst = burst[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    imp = []
    for s in (0.25, 0.4, 0.5, 0.32):                                              # flares up, then shrinks away
        imp.append(fit(shrink(burst, s * 116 / max(burst.shape[:2]) * 2), 116, 116, 0.5))
    Image.fromarray(np.concatenate(imp, axis=1), 'RGBA').save(os.path.join(FXOUT, 'wisp_impact.png'))
    return strip, imp


def preview(F, strip, imp):
    rows = [F[k] for k in ('Idle', 'Walk', 'Run', 'Attack', 'Special', 'Jump', 'Hurt', 'Die', 'Recover')]
    W = max(len(r) for r in rows) * CELL
    bg = Image.new('RGBA', (W, CELL * len(rows) + 120), (54, 58, 66, 255))
    for j, r in enumerate(rows):
        for i, f in enumerate(r):
            bg.alpha_composite(Image.fromarray(f, 'RGBA'), (i * CELL, j * CELL))
    x = 0
    for f in strip + imp:
        bg.alpha_composite(Image.fromarray(f, 'RGBA'), (x, CELL * len(rows) + 3)); x += f.shape[1] + 4
    os.makedirs(os.path.dirname(PREVIEW), exist_ok=True)
    bg.save(PREVIEW)


def main():
    im = sheet()
    F = build(im)
    strip, imp = export_fx(im)
    preview(F, strip, imp)
    print(KEY, '->', OUT, '| fx -> wisp_bolt.png, wisp_impact.png | preview', PREVIEW)


if __name__ == '__main__':
    main()
