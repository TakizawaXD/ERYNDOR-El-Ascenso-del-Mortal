"""Imports hand-drawn (or AI-generated) front / back walk views for a side-view hero (2026-11-29).

  python Tools/CharAnim/import_views.py HeroSwordswoman sheet.png [--cols 4] [--rows 2] [--native]

sheet.png: row 1 = walking DOWN (front), row 2 = walking UP (back), `cols` frames each, any size (a 128 x 64 sheet of
32 px cells, or the same scaled up, even a bit blurry). For every frame:
  1. alpha cut at 50 % (no soft edges) and the figure's bounding box
  2. back to the real pixel grid: scaled (nearest neighbour) so the figure is as tall as the hero's side view
  3. every colour snapped to the hero's own palette (taken from its side-view sheets)
  4. placed in the hero's cell with the feet on its ground row and the body centred, like the side views
Writes the Down / Up sheets of Walk, Run and Idle into Assets/Art/Characters/<hero>/, updates their manifest entries
(frame count, timing) and marks the manifest views = "4dir", so the animation builder keeps the Up / Down clips.
Then runs fix_slicing.py so Unity cuts the new sheets right. In Unity: Tools > Art > Build Character Animations.
"""
import json
import os
import subprocess
import sys

import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
CH = os.path.join(ROOT, 'Assets', 'Art', 'Characters')


def bbox(a):
    ys, xs = np.nonzero(a)
    return xs.min(), xs.max() + 1, ys.min(), ys.max() + 1


def body_center(f):
    a = f[..., 3] > 0
    ys, xs = np.nonzero(a)
    top, feet = ys.min(), ys.max() + 1
    band = a[top + int((feet - top) * 0.3): top + int((feet - top) * 0.75)]
    cols = band.sum(0)
    body = np.nonzero(cols >= max(1, cols.max() * 0.5))[0]
    return (body.min() + body.max()) / 2.0


def palette_of(root, man):
    cols = set()
    for c in man['clips']:
        if c['dir'] == 'Right' and c['name'] in ('Idle', 'Walk'):
            im = np.array(Image.open(os.path.join(root, c['file'])).convert('RGBA'))
            for p in im[im[..., 3] > 0][:, :3]:
                cols.add(tuple(int(v) for v in p))
    return np.array(sorted(cols), np.int32)


def snap(f, pal):
    out = f.copy()
    a = out[..., 3] >= 128
    px = out[a][:, :3].astype(np.int32)
    d = ((px[:, None, :] - pal[None, :, :]) ** 2).sum(-1)
    out[a, :3] = pal[d.argmin(1)].astype(np.uint8)
    out[a, 3] = 255
    out[~a] = 0
    return out


def main():
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    if len(args) < 2:
        print(__doc__); sys.exit(1)
    hero, sheet = args[0], args[1]
    cols = int(sys.argv[sys.argv.index('--cols') + 1]) if '--cols' in sys.argv else 4
    rows = int(sys.argv[sys.argv.index('--rows') + 1]) if '--rows' in sys.argv else 2
    root = os.path.join(CH, hero)
    mpath = os.path.join(root, f'{hero}_animations.json')
    man = json.load(open(mpath, encoding='utf-8'))
    cell = man['cell']
    ground = cell - int(round(man['pivot'][1] * cell))
    clips = {(c['name'], c['dir']): c for c in man['clips']}
    side = np.array(Image.open(os.path.join(root, clips[('Idle', 'Right')]['file'])).convert('RGBA'))[:, :cell]
    sx0, sx1, sy0, sy1 = bbox(side[..., 3] > 0)
    target_h = sy1 - sy0
    pal = palette_of(root, man)

    src = np.array(Image.open(sheet).convert('RGBA'))
    fh, fw = src.shape[0] // rows, src.shape[1] // cols
    views = []
    for r in range(rows):
        row = []
        for c in range(cols):
            f = src[r * fh:(r + 1) * fh, c * fw:(c + 1) * fw]
            a = f[..., 3] >= 128
            if not a.any():
                raise SystemExit(f'frame {r},{c} is empty: is the background transparent?')
            x0, x1, y0, y1 = bbox(a)
            crop = Image.fromarray(f[y0:y1, x0:x1], 'RGBA')
            if '--native' not in sys.argv:                    # drawn at the game's own pixel size: keep it as it is
                k = target_h / (y1 - y0)
                crop = crop.resize((max(1, int(round((x1 - x0) * k))), target_h), Image.NEAREST)
            g = snap(np.array(crop), pal)
            out = np.zeros((cell, cell, 4), np.uint8)
            if '--native' in sys.argv:
                # drawn in place: one offset for the whole row (from its 2nd frame, feet together), so nothing shakes
                if c == 0:
                    ref = snap(src[r * fh:(r + 1) * fh, min(1, cols - 1) * fw:(min(1, cols - 1) + 1) * fw], pal)
                    ra = ref[..., 3] > 0
                    rcx = body_center(ref)
                    rfeet = np.nonzero(ra)[0].max() + 1
                    row_off = (int(round((cell - 1) / 2 - rcx)), ground - rfeet)
                g = snap(f, pal)
                ox, oy = row_off
            else:
                cx = body_center(g)
                ox = int(round((cell - 1) / 2 - cx))
                oy = ground - g.shape[0]
            for y in range(g.shape[0]):
                for x in range(g.shape[1]):
                    X, Y = x + ox, y + oy
                    if 0 <= X < cell and 0 <= Y < cell and g[y, x, 3]:
                        out[Y, X] = g[y, x]
            row.append(out)
        views.append(row)

    def write(name, d, frames, fps, loop):
        c = clips.get((name, d))
        if c is None:
            return
        Image.fromarray(np.concatenate(frames, axis=1), 'RGBA').save(os.path.join(root, c['file']))
        c.update(frames=len(frames), seq=list(range(len(frames))), fps=round(fps, 2), loop=loop,
                 size=[cell * len(frames), cell], events=[])

    walk_dur = clips[('Walk', 'Right')]['frames'] / float(clips[('Walk', 'Right')]['fps'])
    run_dur = clips[('Run', 'Right')]['frames'] / float(clips[('Run', 'Right')]['fps']) if ('Run', 'Right') in clips else walk_dur * 0.6
    for d, fr in (('Down', views[0]), ('Up', views[1] if len(views) > 1 else views[0])):
        n = len(fr)
        write('Walk', d, fr, n / walk_dur, True)
        write('Run', d, fr, n / run_dur, True)
        still = fr[1] if n > 1 else fr[0]                     # a "feet together" frame, breathing by one pixel
        # breathing: the upper body sinks one pixel, the feet stay on the ground
        feet_row = np.nonzero(still[..., 3] > 0)[0].max()
        cut = max(1, feet_row - 4)
        breathe = still.copy(); breathe[1:cut] = still[0:cut - 1]; breathe[0] = 0
        write('Idle', d, [still, still, breathe, breathe], 4 / 1.0, True)
    man['views'] = '4dir'
    with open(mpath, 'w', encoding='utf-8') as fh_:
        json.dump(man, fh_, indent=1)
    prev = Image.new('RGBA', (cols * cell * 4, rows * cell * 4), (58, 92, 64, 255))
    for r, row in enumerate(views):
        for c, f in enumerate(row):
            prev.alpha_composite(Image.fromarray(f, 'RGBA').resize((cell * 4, cell * 4), Image.NEAREST), (c * cell * 4, r * cell * 4))
    pp = os.path.join(ROOT, 'Documentation', 'CharacterPreviews', f'{hero}_vistas.png')
    prev.save(pp)
    print('ok', hero, 'Down/Up of Walk, Run and Idle written; preview', pp)
    subprocess.run([sys.executable, os.path.join(os.path.dirname(__file__), 'fix_slicing.py')], check=False)


if __name__ == '__main__':
    main()
