"""Tiny RPG Character Asset Pack 02 (20 demons, black knights and fiends) -> the creatures of Hell (2026-11-28).

  python Tools/CharAnim/tinypack2.py

Uses the machinery of tinypack.py (same cell rules, timing fitted to the old clips, side-view manifests):
  * MERGE: the pack's real animations replace the old placeholder art of the Hell prefabs that already exist
    (ImpBlade, ImpCrossbow, ImpTrident, DemonAxe, DemonGreat, Demon, DemonQueen, DemonAsh, DemonWraith, HellBat, Hellhound)
  * NEW: brand-new characters for new Hell enemies (GameBuilder.Roster.cs rows: HellKnightSpear, HellKnightShield,
    HellDevil, HellBlood, HellBloodFlyer, HellEye, LavaSlime, HellMinotaur, HellWarlock)
File names of this pack: "<Name>_<Anim>.png" (pack 1 used '-'); the flying ones have "Flying" instead of Idle / Walk;
"(No beam effects)" / "(No spike effects)" versions are preferred (beams and projectiles are separate objects in the game).
"""
import glob
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
import tinypack as tp          # noqa: E402

PACK2 = os.path.join(tp.ROOT, 'SourceArt', 'Tiny RPG Character Asset Pack 02 -Full 20 Characters', 'Characters(100x100 split)')
PREVIEW2 = os.path.join(tp.ROOT, 'Documentation', 'CharacterPreviews', 'tinypack2_infierno.png')

MERGE = {
    'Demon_A': 'ImpBlade', 'Demon_B': 'ImpCrossbow', 'Demon_C': 'ImpTrident', 'Demon_D': 'DemonAxe', 'Demon_E': 'DemonGreat',
    'Demoness_A': 'Demon', 'Demoness_B': 'DemonQueen', 'Flame Golem': 'DemonAsh', 'Ghostfire': 'DemonWraith',
    'Hellbat': 'HellBat', 'Hellhound': 'Hellhound',
}
NEW = {
    'Black Knight_A': 'HellKnightSpear', 'Black Knight_B': 'HellKnightShield', 'Black Knight_C': 'HellDevil',
    'Blood Monster_A': 'HellBlood', 'Blood Monster_B': 'HellBloodFlyer', 'Eyeball Monster': 'HellEye',
    'Lava Slime': 'LavaSlime', 'Minotaur': 'HellMinotaur', 'Warlock': 'HellWarlock',
}
SHOOT = {'Demon_B', 'Demoness_B', 'Eyeball Monster', 'Warlock', 'Ghostfire'}


def strips2(name):
    folder = os.path.join(PACK2, name, name)
    out, clean = {}, {}
    for p in sorted(glob.glob(os.path.join(folder, f'{name}_*.png'))):
        anim = os.path.basename(p)[len(name) + 1:-4]
        if any(k in anim for k in ('Beam', 'Spike', 'Effect', 'With magic')):
            continue
        no_fx = '(No' in anim
        anim = anim.split('(')[0].strip()
        if anim.startswith('Attack') and anim[6:].isdigit() and len(anim) == 7:
            anim = 'Attack0' + anim[6:]
        if anim in clean and not no_fx:
            continue                                   # the version without effects already won
        im = np.array(Image.open(p).convert('RGBA'))
        h = im.shape[0]
        out[anim] = [im[:, i * h:(i + 1) * h] for i in range(im.shape[1] // h)]
        if no_fx:
            clean[anim] = True
    if 'Flying' in out:                                # flyers: the flight loop is their idle and their walk
        out.setdefault('Idle', out['Flying'])
        out.setdefault('Walk', out['Flying'])
    return out


def main():
    tp.strips = strips2                                # tinypack's merge() / build() read frames through this
    for n in SHOOT:
        tp.SHOOTERS.add(n)
    names = {**MERGE, **NEW}
    tp.GAME.update({k: (v, False) for k, v in MERGE.items()})
    custom = dict(NEW)
    orig_name = tp.game_name
    tp.game_name = lambda n: custom.get(n, orig_name(n))
    done = []
    for n in names:
        if not os.path.isdir(os.path.join(PACK2, n)):
            print('missing in the pack:', n); continue
        fresh = n in MERGE and not os.path.exists(os.path.join(tp.OUT, MERGE[n], f'{MERGE[n]}_animations.json'))
        if fresh:                                         # a fresh clone: made from scratch under the game's name
            custom[n] = MERGE[n]
        key, cell, idle, nclips = tp.merge(n) if n in MERGE and not fresh else tp.build(n)
        done.append((key, cell, idle, nclips))
        print(f'{n:18s} -> {key:18s} cell {cell:3d}  {nclips} clips')
    tp.PREVIEW = PREVIEW2
    tp.preview(done)
    print('preview ->', PREVIEW2)


if __name__ == '__main__':
    main()
