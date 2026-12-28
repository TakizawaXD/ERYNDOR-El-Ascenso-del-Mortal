"""The Samurai's own katana (2026-12-27): straight and slender instead of the curved one of the other fighters. Renders his Katana sheets again
with the same body, poses, frames and order as the originals (Backups/antes_samurai_2026-12-27) into Backups/samurai_katana_recta, from where
samurai.py paints them.   python katana_recta.py [check]    check = render the curved one and compare it with the originals"""
import glob, json, os, sys
import numpy as np
from PIL import Image
import weaponart as WA, weaponsets as WS, samurai as SM
RECTA = dict(grip=(1, 14), rows=[".S."] * 12 + ["GGG", ".w.", ".W.", ".w.", ".W."])
OUT = os.path.join(SM.ROOT, 'Backups', 'samurai_katana_recta')


def main(check):
    if not check: WA.WEAPONS['katana'] = RECTA
    base = os.path.join(SM.CH, 'WeaponSets', 'KnightSamurai', 'Katana'); man = json.load(open(os.path.join(base, 'KnightSamurai_Katana_animations.json')))
    data = WS.render_set(WS.Renderer('Soldier'), WS.KINDS['Katana']); cm = WS.class_maps()['KnightSamurai']; bad = []
    for c in man['clips']:
        frames = data[(c['name'], c['dir'])][0]; p = os.path.join(base, c['file']); old = np.array(Image.open(SM.kept(p)).convert('RGBA')); n = old.shape[1] // 64; new = np.zeros_like(old)
        for i in range(n): new[:, i * 64:i * 64 + 64] = WS.recolor_np(frames[c['seq'].index(i)], cm)
        new[new[..., 3] == 0] = 0; old[old[..., 3] == 0] = 0
        if check:
            if not np.array_equal(new, old): bad.append(f"{c['name']}_{c['dir']}:{int((new != old).any(-1).sum())}")
        else: q = os.path.join(OUT, os.path.basename(p)); os.makedirs(OUT, exist_ok=True); Image.fromarray(new).save(q)
    print(len(man['clips']), 'hojas', 'distintas:' if check else '', bad)


if __name__ == '__main__': main('check' in sys.argv)
