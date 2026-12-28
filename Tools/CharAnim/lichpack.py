"""AW - Lich King v1.0 (SourceArt/Lich) -> four dungeon bosses (2026-11-28).

  python Tools/CharAnim/lichpack.py

One lich, four palettes: Soul (El Rey Sepultado, the catacombs), Frost (Caverna de Hielo Eterno), Ember (Grieta de Magma),
Blood (Tumbas bajo la Arena). Writes Assets/Art/Characters/Lich<Palette>/ with a manifest the CharacterAnimationBuilder
reads, like every other character:
  Idle <- Idle, Walk / Run <- Float, Attack / HeavyAttack <- StaffSweep (hit frames 5-7), SpecialAttack <- Cast (the Soul
  Bolt leaves on frame 7), CastSpell <- Summon, Dodge / Roll <- TeleportOut + TeleportIn, Hurt, Death.
The pack times every frame on its own (ms lists in Data/lich.json): clips play at 50 fps and each drawn frame is held for
round(ms / 20) ticks, so the motion keeps its weight. The variable-width cells (pivot 96,164 in all of them) are re-cut
into square cells with the pivot centred and 12 px of ground below, like the game's other characters. Side view only:
Left (mirrored) and Right sheets.
"""
import json
import os
import sys

import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
SRC = os.path.join(ROOT, 'SourceArt', 'Lich', 'AW_Lich_King_v1.0')
OUT = os.path.join(ROOT, 'Assets', 'Art', 'Characters')
PREVIEW = os.path.join(ROOT, 'Documentation', 'CharacterPreviews', 'lich_bosses.png')
PALETTES = ['Soul', 'Frost', 'Ember', 'Blood', 'Inferno', 'Plague']
# 'Inferno' is not in the pack: the Ember lich recoloured white-hot (charred robe, blazing trim and flames) for the Hell
# variant (LichInferno), more intense and aggressive than the dungeon liches


def inferno(f):
    import colorsys
    out = f.copy()
    a = f[..., 3] > 0
    rgb = f[..., :3].astype(np.float32) / 255.0
    mx, mn = rgb.max(-1), rgb.min(-1)
    v, s = mx, np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    warm = (r >= g) & (g >= b * 0.8) & (s > 0.3)
    hot = warm & (v > 0.6)                                   # trim, flames, glowing eyes -> white-hot yellow
    robe = a & ~hot & (v < 0.6)                              # robe and shadows -> charred black with a red undertone
    res = rgb.copy()
    res[hot] = np.clip(np.stack([np.ones(hot.sum()), 0.55 + 0.45 * v[hot], 0.15 + 0.6 * (v[hot] - 0.6)], -1), 0, 1)
    lum = (0.3 * r + 0.59 * g + 0.11 * b)[robe]
    res[robe] = np.clip(np.stack([lum * 0.95 + 0.06, lum * 0.42, lum * 0.36], -1), 0, 1)
    out[..., :3] = np.where(a[..., None], (res * 255).astype(np.uint8), f[..., :3])
    return out


def plague(f):
    """'Plague' (2026-12-05, El Lich Pestilente of the caves): the Soul lich turned violet and sick - robe and flames
    purple, the brightest glow a poisonous yellow-green."""
    out = f.copy()
    a = f[..., 3] > 0
    rgb = f[..., :3].astype(np.float32) / 255.0
    mx, mn = rgb.max(-1), rgb.min(-1)
    d = mx - mn + 1e-6
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    h = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    s = np.where(mx > 0, d / np.maximum(mx, 1e-6), 0)
    green = a & (s > 0.18) & (h > 70) & (h < 205)
    hot = green & (mx > 0.85)
    hh = np.where(hot, 78.0, 272 + (h - 150) * 0.35)               # glow -> sickly yellow-green, the rest -> violet
    ss = np.where(hot, np.clip(s * 1.1, 0, 1), np.clip(s * 0.95, 0, 1))
    vv = np.where(hot, mx, mx * 0.92)
    c = vv * ss
    x = c * (1 - np.abs((hh / 60) % 2 - 1))
    m = vv - c
    i = (hh // 60).astype(int) % 6
    z = np.zeros_like(c)
    rr = np.choose(i, [c, x, z, z, x, c]) + m
    gg = np.choose(i, [x, c, c, x, z, z]) + m
    bb = np.choose(i, [z, z, x, c, c, x]) + m
    res = np.stack([rr, gg, bb], -1)
    out[..., :3] = np.where(green[..., None], np.clip(res * 255, 0, 255).astype(np.uint8), f[..., :3])
    return out


BELOW = 12
TICK = 20                   # ms per clip frame (50 fps)
PX, PY = 96, 164            # the pack's pivot in every body cell


def load(meta, pal, anim):
    a = meta['animations'][anim]
    src = 'Ember' if pal == 'Inferno' else 'Soul' if pal == 'Plague' else pal
    path = os.path.join(SRC, src, 'Strips', a['file'].replace('_Soul_', f'_{src}_'))
    im = np.array(Image.open(path).convert('RGBA'))
    w, h = a['cell']
    frames = [im[:h, i * w:(i + 1) * w] for i in range(a['frames'])]
    if pal == 'Inferno':
        frames = [inferno(f) for f in frames]
    if pal == 'Plague':
        frames = [plague(f) for f in frames]
    return frames, a


FXOUT = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'LichFx')


def export_fx():
    """the pack's own projectiles for El Lich Pestilente: plague skulls (Soul FX turned violet) and fire skulls (Ember FX)"""
    os.makedirs(FXOUT, exist_ok=True)
    for src, key, fn in (('Soul', 'plague', plague), ('Ember', 'ember', None)):
        for part, name in (('SoulBolt_51x33_6f', 'bolt'), ('SoulBolt_Impact_58x58_5f', 'impact'), ('SummonCircle_128x80_12f', 'circle')):
            im = np.array(Image.open(os.path.join(SRC, 'FX', src, 'Strips', f'Lich_{src}_{part}.png')).convert('RGBA'))
            if fn is not None:
                im = fn(im)
            Image.fromarray(im, 'RGBA').save(os.path.join(FXOUT, f'{key}_{name}.png'))
    print('fx ->', FXOUT)


def bounds(frames):
    left = right = up = down = 0
    for f in frames:
        ys, xs = np.nonzero(f[:, :, 3])
        if len(xs) == 0:
            continue
        left, right = max(left, PX - xs.min()), max(right, xs.max() + 1 - PX)
        up, down = max(up, PY - ys.min()), max(down, ys.max() + 1 - PY)
    return left, right, up, down


def place(f, cell):
    out = np.zeros((cell, cell, 4), np.uint8)
    cx, gy = cell // 2, cell - BELOW                     # where the pivot goes
    h, w = f.shape[:2]
    for y in range(h):
        Y = y - PY + gy
        if not 0 <= Y < cell:
            continue
        xs = np.arange(w) - PX + cx
        ok = (xs >= 0) & (xs < cell)
        out[Y, xs[ok]] = f[y, ok]
    return out


def seq_for(ms, scale=1.0):
    """frame indices repeated so that each one lasts its own ms at 50 fps; also the first tick of each frame."""
    seq, first = [], []
    for i, m in enumerate(ms):
        first.append(len(seq))
        seq += [i] * max(1, int(round(m * scale / TICK)))
    return seq, first


def ev(first, items):
    return [dict(frame=first[min(f, len(first) - 1)], fn='AnimEvent', arg=a) for f, a in items]


COLS = 8      # Unity shrinks any sheet wider than 2048 px and the lich came out blurry: 8 frames per row (1792 px), then the next row


def grid(fs, cell):
    out = Image.new('RGBA', (cell * min(COLS, len(fs)), cell * -(-len(fs) // COLS)))
    for i, f in enumerate(fs):
        out.paste(Image.fromarray(f, 'RGBA'), (i % COLS * cell, i // COLS * cell))
    return out


def build(pal, meta):
    key = f'Lich{pal}'
    root = os.path.join(OUT, key)
    anims = {n: load(meta, pal, n) for n in meta['animations']}
    allf = [f for fr, _ in anims.values() for f in fr]
    l, r, u, d = bounds(allf)
    cell = max(2 * (max(l, r) + 2), u + BELOW + 2)
    cell = int(-(-cell // 16) * 16)
    placed = {n: [place(f, cell) for f in fr] for n, (fr, _) in anims.items()}
    ms = {n: a['ms'] for n, (_, a) in anims.items()}
    clips = []

    def put(clip, cat, frames, msl, loop, events_fn, scale=1.0):
        seq, first = seq_for(msl, scale)
        events = events_fn(first) if events_fn else []
        for dname in ('Left', 'Right'):
            fs = [np.ascontiguousarray(f[:, ::-1]) for f in frames] if dname == 'Left' else frames
            rel = f'{cat}/{key}_{clip}_{dname}.png'
            p = os.path.join(root, rel)
            os.makedirs(os.path.dirname(p), exist_ok=True)
            grid(fs, cell).save(p)
            clips.append(dict(name=clip, dir=dname, file=rel, frames=len(fs), seq=seq, fps=1000.0 / TICK, loop=loop,
                              size=[cell * min(COLS, len(fs)), cell * -(-len(fs) // COLS)], events=[dict(e) for e in events]))

    put('Idle', 'Idle', placed['Idle'], ms['Idle'], True, None)
    put('Walk', 'Walk', placed['Float'], ms['Float'], True, None)
    put('Run', 'Run', placed['Float'], ms['Float'], True, None, scale=0.7)
    sweep = lambda first: ev(first, [(0, 'Telegraph'), (3, 'Anticipation'), (4, 'HitOn'), (6, 'HitOff'), (11, 'ComboWindow'), (14, 'End')])
    put('Attack', 'Attack', placed['StaffSweep'], ms['StaffSweep'], False, sweep)
    put('HeavyAttack', 'Attack', placed['StaffSweep'], ms['StaffSweep'], False, sweep, scale=1.15)
    put('SpecialAttack', 'Special', placed['Cast'], ms['Cast'], False,
        lambda first: ev(first, [(0, 'Telegraph'), (5, 'Anticipation'), (6, 'Projectile'), (13, 'End')]))
    put('CastSpell', 'Special', placed['Summon'], ms['Summon'], False,
        lambda first: ev(first, [(6, 'Projectile'), (12, 'End')]))
    tele = placed['TeleportOut'] + placed['TeleportIn']
    tms = ms['TeleportOut'] + ms['TeleportIn']
    put('Dodge', 'Combat', tele, tms, False, lambda first: ev(first, [(len(tms) - 1, 'End')]), scale=0.6)
    put('Roll', 'Combat', tele, tms, False, lambda first: ev(first, [(len(tms) - 1, 'End')]), scale=0.6)
    put('Taunt', 'Special', placed['Taunt'], ms['Taunt'], False, None)
    put('Hurt', 'Hurt', placed['Hurt'], ms['Hurt'], False, None)
    put('Death', 'Death', placed['Death'], ms['Death'], False, None)
    man = dict(character=key, source='AW - Lich King v1.0 / ' + pal + ' (side-view)', cell=cell, pivot=[0.5, BELOW / cell], ppu=16, clips=clips)
    with open(os.path.join(root, f'{key}_animations.json'), 'w', encoding='utf-8') as fh:
        json.dump(man, fh, indent=1)
    return key, cell, placed['Idle'][0]


def main():
    meta = json.load(open(os.path.join(SRC, 'Data', 'lich.json'), encoding='utf-8'))
    done = [build(p, meta) for p in (sys.argv[1:] or PALETTES)]
    export_fx()
    for key, cell, _ in done:
        print(f'{key:12s} cell {cell}')
    W = max(c for _, c, _ in done)
    prev = Image.new('RGBA', (W * len(done), W), (36, 28, 56, 255))
    for i, (_, c, idle) in enumerate(done):
        prev.alpha_composite(Image.fromarray(idle, 'RGBA'), (i * W + (W - c) // 2, W - c))
    prev.resize((prev.width * 2, prev.height * 2), Image.NEAREST).save(PREVIEW)
    print('preview ->', PREVIEW)


if __name__ == '__main__':
    main()
