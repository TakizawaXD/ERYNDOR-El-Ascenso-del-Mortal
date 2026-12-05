"""The enemies that still wore the OLD made-up art get the real animations of the Tiny RPG pack v1.03 (2026-12-05).

  python Tools/CharAnim/tinypack3.py [OrcFrost ...]       then  python Tools/CharAnim/fix_slicing.py

tinypack.py --merge only covered the 20 characters cut from the pack's preview. These enemies were drawn by roster.py from
those same cut-outs and never got the real frames: they looked flat, front-facing and stiff next to the others.
Each one takes the animations of a pack character, recoloured so it keeps its own identity (a frost orc is blue, the dark
spearman black and red...): grey metal / cloth gets a tint, coloured parts (skin, cloth, plumes) a hue turn.
Same machinery as tinypack.merge (timing kept, paths and every clip the pack doesn't draw). Clips the pack can't feed
(roll, knockback, sit... from the old cut-out) are remade from the new frames, so nothing of the old art is left.
"""
import os
import sys
import time

import numpy as np

sys.path.insert(0, os.path.dirname(__file__))
import tinypack as tp          # noqa: E402

# game character: (pack character, grey tint rgb, hue turn in degrees, saturation x, brightness x, skin hue or None)
RETARGET = {
    'Orc':          ('Orc',            (0.95, 0.92, 0.85), -12, 0.95, 0.92, None),
    'OrcBerserker': ('Elite Orc',      (0.85, 0.7, 0.66),  -70, 1.15, 0.95, None),     # reddish skin, bloody war-paint
    'OrcCorsair':   ('Armored Orc',    (0.78, 0.92, 1.0),   55, 0.9, 1.0, None),       # sea-green skin, teal steel
    'OrcDesert':    ('Orc',            (1.08, 0.95, 0.72), -45, 0.9, 1.08, None),      # sand-yellow skin
    'OrcFrost':     ('Armored Orc',    (0.8, 0.95, 1.18),  110, 0.7, 1.12, None),      # icy blue skin
    'DarkSpearman': ('Knight Templar', (0.42, 0.36, 0.42), 0, 1.3, 0.85, None),        # black steel, the red cross kept
    'KnightFallen': ('Armored Axeman', (0.62, 0.72, 0.7),  150, 0.5, 0.85, None),      # rusted grey-green, dead knight
    'KnightDark':   ('Knight',         (0.5, 0.4, 0.62),    60, 1.1, 0.85, None),      # black-violet
    'ShieldBrute':  ('Knight',         (0.95, 0.78, 0.55), -20, 0.9, 0.95, None),      # bronze plate
    'Soldier':      ('Soldier',        (0.95, 0.85, 0.8),  -15, 1.1, 0.95, None),      # rust-red tabard
}


def recolour(f, tint, hue, sat, val, _skin=None):
    a = f[:, :, 3] > 0
    rgb = f[:, :, :3].astype(np.float32) / 255.0
    mx, mn = rgb.max(2), rgb.min(2)
    s = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
    out = rgb.copy()
    grey = a & (s < 0.22)
    out[grey] = np.clip(rgb[grey] * np.array(tint, np.float32), 0, 1)
    col = a & ~grey
    if col.any():
        r, g, b = rgb[col].T
        cmax, cmin = np.maximum(np.maximum(r, g), b), np.minimum(np.minimum(r, g), b)
        d = cmax - cmin + 1e-6
        h = np.where(cmax == r, ((g - b) / d) % 6, np.where(cmax == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
        sv = np.where(cmax > 0, d / np.maximum(cmax, 1e-6), 0)
        h = (h + hue) % 360
        sv = np.clip(sv * sat, 0, 1)
        v = np.clip(cmax * val, 0, 1)
        c = v * sv
        x = c * (1 - np.abs((h / 60) % 2 - 1))
        m = v - c
        i = (h // 60).astype(int) % 6
        rr = np.choose(i, [c, x, 0 * c, 0 * c, x, c])
        gg = np.choose(i, [x, c, c, x, 0 * c, 0 * c])
        bb = np.choose(i, [0 * c, 0 * c, x, c, c, x])
        out[col] = np.stack([rr + m, gg + m, bb + m], 1)
    res = f.copy()
    res[:, :, :3] = (out * 255 + 0.5).astype(np.uint8)
    return res


# old clips the pack can't feed -> remade from the new frames
SUBST = {'Roll': 'dodge', 'Jump': 'dodge', 'Fall': 'dodge', 'Land': 'dodge', 'Dodge': 'dodge',
         'Knockback': 'Hurt', 'Defeat': 'Death', 'ChargeEnergy': 'Attack02', 'ChargedAttack_Charge': 'Attack02',
         'ChargedAttack_Release': 'Attack02', 'ComboAttack': 'Attack03', 'CriticalAttack': 'Attack03',
         'PrepareAttack': 'Attack01', 'AttackRecovery': 'Attack01'}


# clips tinypack.merge draws from the pack itself
MERGED = {'Idle', 'Walk', 'Run', 'Dodge', 'PrepareAttack', 'Attack', 'AttackRecovery', 'HeavyAttack', 'SpecialAttack',
          'CastSpell', 'Block', 'BlockHit', 'Hurt', 'Death', 'Attack2', 'Attack3'}


def retarget(key):
    pack, tint, hue, sat, val, skin = RETARGET[key]
    real_strips = tp.strips
    tp.strips = lambda n: {k: [recolour(f, tint, hue, sat, val, skin) for f in v] for k, v in real_strips(n).items()}
    tp.GAME[pack + '#' + key] = (key, False)
    real_strips_name = pack
    t0 = time.time() - 1
    try:
        orig = tp.strips
        tp.strips = lambda n, o=orig: o(real_strips_name)
        res = tp.merge(pack + '#' + key)
    finally:
        tp.strips = real_strips
        del tp.GAME[pack + '#' + key]
    # leftovers: sheets merge did not rewrite still hold the old cut-out -> new frames
    import json
    from PIL import Image
    root = os.path.join(tp.OUT, key)
    mpath = os.path.join(root, f'{key}_animations.json')
    man = json.load(open(mpath, encoding='utf-8'))
    cell = man['cell']
    fr = {k: [recolour(f, tint, hue, sat, val, skin) for f in v] for k, v in real_strips(pack).items()}
    feet, cx = tp.anchor({k: [f for f in v] for k, v in real_strips(pack).items()})
    placed = {k: [tp.place(f, feet, cx, cell) for f in v] for k, v in fr.items()}
    a1 = placed.get('Attack01') or placed.get('Attack')
    pool = {'Hurt': placed['Hurt'], 'Death': placed['Death'], 'Attack01': a1,
            'Attack02': placed.get('Attack02') or a1, 'Attack03': placed.get('Attack03') or placed.get('Attack02') or a1,
            'Idle': placed['Idle'], 'dodge': tp.dodge_frames(placed['Idle'][0], cell)}
    fixed = 0
    for c in man['clips']:
        p = os.path.join(root, c['file'])
        if c['name'] in MERGED:
            continue
        frames = pool[SUBST.get(c['name'], 'Idle')]
        if c['name'] == 'Defeat':
            frames = frames[-1:] * 4
        if c['dir'] == 'Left':
            frames = [np.ascontiguousarray(f[:, ::-1]) for f in frames]
        dur = len(c['seq']) / float(c['fps']) if c.get('fps') else 0.6
        n = len(frames)
        Image.fromarray(np.concatenate(frames, axis=1), 'RGBA').save(p)
        scale = (n - 1) / max(1, c['frames'] - 1)
        for e in c.get('events') or []:
            e['frame'] = min(n - 1, int(round(e['frame'] * scale)))
        c.update(frames=n, seq=list(range(n)), fps=round(float(np.clip(n / max(dur, 0.05), tp.FPS_MIN, tp.FPS_MAX)), 2),
                 size=[cell * n, cell])
        fixed += 1
    man['source'] = f'Tiny RPG Character Asset Pack v1.03 / {pack} (recoloured for {key}; real animations)'
    with open(mpath, 'w', encoding='utf-8') as fh:
        json.dump(man, fh, indent=1)
    return res, fixed


if __name__ == '__main__':
    names = sys.argv[1:] or list(RETARGET)
    done = []
    for k in names:
        (key, cell, idle, nclips), fixed = retarget(k)
        done.append((key, cell, idle, nclips))
        print(f'{key:16s} <- {RETARGET[k][0]:16s} cell {cell:3d}  {nclips} clips, {fixed} old sheets remade')
    tp.PREVIEW = os.path.join(tp.ROOT, 'Documentation', 'CharacterPreviews', 'tinypack3_retarget.png')
    tp.preview(done)
    print('preview ->', tp.PREVIEW)
