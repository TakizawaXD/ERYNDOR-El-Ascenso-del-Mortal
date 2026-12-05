"""A real roll for the heroes (2026-12-05).

The "Roll" sheets of the hero art were derived poses (the character crouched or leaning, no turn), so a roll looked
like a slide. This redraws every Roll sheet of the player's characters as a real tumble: the hero tucks into a ball
and turns a full circle along the ground, then comes up.

  python Tools/CharAnim/real_roll.py

Each sheet keeps its size, cell grid and frame count, so the existing .anim clips and slices stay valid. Frames that
the clip's sequence plays before its last one turn through 360 degrees (clockwise to the right and down, counter-
clockwise to the left and up); the last frame is the hero coming back up. The ball always rests on the feet line.
The originals are kept in Backups/antes_rodada_2026-12-05/ and every run starts from them (it can be run again).
Rotation is "rotsprite-lite": 4x nearest upscale, rotate, then back down by majority, so the pixels stay crisp.
"""
import glob, json, os, shutil
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
BAK = os.path.join(ROOT, 'Backups', 'antes_rodada_2026-12-05')
HEROES = ['HeroAxeKnight', 'HeroCrusader', 'HeroKnight', 'HeroPriestess', 'HeroRanger', 'HeroSoldier', 'HeroSwordswoman',
          'HeroWizard', 'KnightSamurai', 'Soldier']
SETS = ['Soldier', 'KnightSamurai', 'KnightDark', 'KnightPaladin', 'KnightRanger']        # per-weapon sheets
UP = 4


def original(path):
    rel = os.path.relpath(path, ROOT)
    b = os.path.join(BAK, rel)
    if not os.path.exists(b):
        os.makedirs(os.path.dirname(b), exist_ok=True); shutil.copy(path, b)
    return np.array(Image.open(b).convert('RGBA'))


def bbox(a):
    ys, xs = np.nonzero(a[..., 3] > 0)
    return (xs.min(), ys.min(), xs.max(), ys.max()) if len(xs) else None


def squash(cell, k, feet):
    """squash a frame vertically towards the feet line (the tuck)"""
    h, w = cell.shape[:2]
    im = Image.fromarray(cell)
    nh = max(1, int(round(h * k)))
    s = np.array(im.resize((w, nh), Image.NEAREST))
    out = np.zeros_like(cell)
    top = int(round(feet - feet * k))                    # the feet stay on their row
    y0, y1 = max(0, top), min(h, top + nh)
    out[y0:y1] = s[y0 - top:y1 - top]
    return out


def rotate(cell, deg, cx, cy):
    """rotsprite-lite around (cx, cy): crisp edges, no blur"""
    h, w = cell.shape[:2]
    big = np.array(Image.fromarray(cell).resize((w * UP, h * UP), Image.NEAREST))
    r = np.array(Image.fromarray(big).rotate(deg, resample=Image.NEAREST, center=(cx * UP + UP / 2, cy * UP + UP / 2)))
    blocks = r.reshape(h, UP, w, UP, 4)
    cover = (blocks[..., 3] > 0).sum(axis=(1, 3))                  # how much of each output pixel is solid
    centre = blocks[:, UP // 2, :, UP // 2]
    # where the centre sample is empty but the block is mostly solid, take any solid sample of it
    alt = blocks.reshape(h, UP, w, UP, 4).transpose(0, 2, 1, 3, 4).reshape(h, w, UP * UP, 4)
    idx = np.argmax(alt[..., 3] > 0, axis=2)
    any_solid = np.take_along_axis(alt, idx[..., None, None].repeat(4, -1), 2)[:, :, 0]
    out = np.where((centre[..., 3:4] > 0), centre, any_solid)
    out[cover < (UP * UP) // 2] = 0
    return out


def place_on_feet(frame, feet, cx):
    """move the drawing so its lowest pixel rests on the feet row and it is centred on cx"""
    b = bbox(frame)
    if b is None: return frame
    x0, y0, x1, y1 = b
    dy = int(feet - y1); dx = int(round(cx - (x0 + x1) / 2))
    out = np.zeros_like(frame)
    h, w = frame.shape[:2]
    ys, xs = slice(max(0, dy), min(h, h + dy)), slice(max(0, dx), min(w, w + dx))
    yo, xo = slice(max(0, -dy), min(h, h - dy)), slice(max(0, -dx), min(w, w - dx))
    out[ys, xs] = frame[yo, xo]
    return out


def reroll(path, pivot_y, seq):
    sheet = original(path)
    H, W = sheet.shape[:2]
    cell = H
    n = W // cell
    if n < 3: return False
    seq = seq or list(range(n))
    last = seq[-1]
    cycle = list(dict.fromkeys(f for f in seq[:-1] if f != last))
    if len(cycle) < 2: cycle = [f for f in range(n) if f != last]
    d = os.path.basename(path).rsplit('_', 1)[1][:-4]                  # Right / Left / Up / Down
    sign = -1 if d in ('Right', 'Down') else 1                       # PIL turns counter-clockwise for positive angles
    feet = int(round(cell * (1 - pivot_y))) - 1
    src = sheet[:, 0:cell].copy()                                  # the pose the roll starts from
    if bbox(src) is None: return False
    cx = cell / 2
    ball = squash(src, 0.78, feet)
    bx0, by0, bx1, by1 = bbox(ball)
    bcx, bcy = (bx0 + bx1) / 2, (by0 + by1) / 2
    out = np.zeros_like(sheet)
    for k, f in enumerate(cycle):
        ang = sign * 360.0 * k / len(cycle)
        fr = rotate(ball, ang, bcx, bcy) if k else ball
        out[:, f * cell:(f + 1) * cell] = place_on_feet(fr, feet, cx)
    up = squash(src, 0.92, feet)                                   # coming back up
    out[:, last * cell:(last + 1) * cell] = place_on_feet(up, feet, cx)
    for f in range(n):                                             # any frame the clip never plays: keep a sane pose
        if f not in cycle and f != last: out[:, f * cell:(f + 1) * cell] = place_on_feet(up, feet, cx)
    Image.fromarray(out).save(path)
    return True


def main():
    done = 0
    for h in HEROES:
        base = os.path.join(ROOT, 'Assets', 'Art', 'Characters', h)
        j = json.load(open(os.path.join(base, f'{h}_animations.json'), encoding='utf-8'))
        py = j['pivot'][1]
        for c in j['clips']:
            if c['name'] != 'Roll': continue
            if reroll(os.path.join(base, c['file']), py, c.get('seq')): done += 1
    for s in SETS:
        jp = os.path.join(ROOT, 'Assets', 'Art', 'Characters', s, f'{s}_animations.json')
        py = json.load(open(jp, encoding='utf-8'))['pivot'][1] if os.path.exists(jp) else 0.1875
        for p in glob.glob(os.path.join(ROOT, 'Assets', 'Art', 'Characters', 'WeaponSets', s, '*', 'Dodge', f'{s}_*_Roll_*.png')):
            if reroll(p, py, None): done += 1
    print(done, 'roll sheets redrawn')


if __name__ == '__main__':
    main()
