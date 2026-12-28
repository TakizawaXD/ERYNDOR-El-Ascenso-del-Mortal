"""The Caballero's sword, drawn to look like one (2026-12-27): long and narrow, a sharp point, light on one edge and dark on the other,
golden crossguard, leather grip and pommel. It replaces 'sword' of weaponart (three pixels wide, no guard: it looked like a club).
`python espada.py` redraws the animations with the Sword of every knight whose sheets still come from weaponsets.py."""
import os, sys
import numpy as np
import weaponart as WA

NUEVA = dict(grip=(3, 14), rows=[
    "...S...",
    "...SU..",
    "...SV..",
    "...SV..",
    "...SV..",
    "...SV..",
    "...SV..",
    "...SV..",
    "...SV..",
    "...SV..",
    "...SV..",
    "...SV..",
    ".GGGgg.",
    "...W...",
    "...w...",
    "...G...",
])
VIEJA = WA.WEAPONS['sword']


def usar(): WA.WEAPONS['sword'] = NUEVA


def todo(write):
    import weaponsets as WS, tempfile, shutil
    from PIL import Image
    real = WS.SETS_ROOT; old, new = tempfile.mkdtemp(), tempfile.mkdtemp(); R = WS.Renderer('Soldier'); maps = dict(Soldier=None, **WS.class_maps())
    for where, art in ((old, VIEJA), (new, NUEVA)):
        WA.WEAPONS['sword'] = art; WS.SETS_ROOT = where; data = WS.render_set(R, WS.KINDS['Sword']); meta = dict(reach_px=round(WA.reach_px('sword'), 1), set_type='melee')
        for cls, cm in maps.items(): WS.write_set(cls, 'Sword', data, cm, meta=meta)
    for cls in maps:
        same = other = size = n = 0
        for d, _, fs in os.walk(os.path.join(new, cls)):
            for f in fs:
                if not f.endswith('.png'): continue
                p = os.path.join(d, f); rel = os.path.relpath(p, new); disk = os.path.join(real, rel); n += 1
                if not os.path.exists(disk): other += 1; continue
                a, b, c = (np.array(Image.open(x).convert('RGBA')) for x in (disk, os.path.join(old, rel), p))
                if a.shape != b.shape or not np.array_equal(a * (a[..., 3:] > 0), b * (b[..., 3:] > 0)): other += 1; continue
                if a.shape != c.shape: size += 1; print('  otro tamaño', rel); continue
                same += 1
                if write: shutil.copyfile(p, disk)
        print(cls, n, 'hojas; iguales al original y cambiables', same, '; tocadas a mano', other, '; otro tamaño', size)
    shutil.rmtree(old); shutil.rmtree(new)


if __name__ == '__main__': todo('escribir' in sys.argv)
