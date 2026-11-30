"""Re-slices character sheets in their Unity .meta files to match each character's manifest (cell size + pivot).

  python Tools/CharAnim/fix_slicing.py [--check] [Character ...]

Unity's import rules (ArtImportPostprocessor) slice a sheet only when it is first imported, so when a tool changes the
cell size of EXISTING sheets (tinypack.py --merge made some 80, 96 or 112 px) Unity keeps cutting them on the old 64 px
grid and the characters show torn, mixed frames. This rewrites spriteSheet.sprites and nameFileIdTable of every sheet:
one sprite per cell, custom pivot from the manifest, and the SAME spriteID / internalID for every frame that already
existed (animation clips and prefabs keep pointing at the right sprites); new frames get new unique ids.
With --check it only reports the sheets that are wrong.
"""
import glob, json, os, random, re, sys
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
CHARS = os.path.join(ROOT, 'Assets', 'Art', 'Characters')

ENTRY = """    - serializedVersion: 2
      name: {name}
      rect:
        serializedVersion: 2
        x: {x}
        y: 0
        width: {cell}
        height: {cell}
      alignment: 9
      pivot: {{x: {px}, y: {py}}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      customData:
      outline: []
      physicsShape: []
      tessellationDetail: -1
      bones: []
      spriteID: {sid}
      internalID: {iid}
      vertices: []
      indices:
      edges: []
      weights: []
"""


def fmt(v):
    s = repr(float(v))
    return s[:-2] if s.endswith('.0') else s


def existing_ids(meta):
    ids = {}
    for m in re.finditer(r"      name: (\S+)\n(?:.*\n)*?      spriteID: (\w*)\n      internalID: (-?\d+)", meta):
        ids[m.group(1)] = (m.group(2), m.group(3))
    return ids


def current_rects(meta):
    return re.findall(r"        width: (\d+)\n        height: (\d+)", meta)


def fix_sheet(png, cell, pivot, check):
    mp = png + '.meta'
    if not os.path.exists(mp):
        return 'nometa'
    meta = open(mp, encoding='utf-8').read()
    w, h = Image.open(png).size
    n = w // cell
    base = os.path.splitext(os.path.basename(png))[0]
    rects = current_rects(meta)
    ok = len(rects) == n and all(int(a) == cell and int(b) == cell for a, b in rects) and f"pivot: {{x: {fmt(pivot[0])}, y: {fmt(pivot[1])}}}" in meta
    if ok or check:
        return 'ok' if ok else 'wrong'
    ids = existing_ids(meta)
    used = {v[1] for v in ids.values()}
    entries, table = [], []
    for i in range(n):
        name = f'{base}_{i}'
        if name in ids and ids[name][0]:
            sid, iid = ids[name]
        else:
            sid = '%016x' % random.getrandbits(64) + '0800000000000000'
            while True:
                iid = str(random.getrandbits(63) * random.choice((1, -1)))
                if iid not in used:
                    used.add(iid); break
        entries.append(ENTRY.format(name=name, x=i * cell, cell=cell, px=fmt(pivot[0]), py=fmt(pivot[1]), sid=sid, iid=iid))
        table.append(f'      {name}: {iid}\n')
    meta = re.sub(r"(  spriteSheet:\n    serializedVersion: 2\n    sprites:\n)(?:    - .*\n|      .*\n)*", lambda m: m.group(1) + ''.join(entries), meta, count=1)
    meta = re.sub(r"(    nameFileIdTable:)(?: \{\})?\n(?:      .*\n)*", lambda m: m.group(1) + '\n' + ''.join(table), meta, count=1)
    meta = re.sub(r"  spriteMode: \d", "  spriteMode: 2", meta, count=1)
    open(mp, 'w', encoding='utf-8', newline='\n').write(meta)
    return 'fixed'


def main():
    check = '--check' in sys.argv
    names = [a for a in sys.argv[1:] if not a.startswith('--')]
    chars = names or sorted(d for d in os.listdir(CHARS) if os.path.isdir(os.path.join(CHARS, d)) and d != 'WeaponSets')
    if not names:                                   # the player's weapon sets have their own manifests
        chars += sorted(os.path.relpath(os.path.dirname(p), CHARS) for p in glob.glob(os.path.join(CHARS, 'WeaponSets', '*', '*', '*_animations.json')))
    totals = {}
    for ch in chars:
        js = glob.glob(os.path.join(CHARS, ch, '*_animations.json'))
        if not js:
            continue
        man = json.load(open(js[0], encoding='utf-8'))
        cell, pivot = man['cell'], man.get('pivot', [0.5, 12 / man['cell']])
        res = {}
        for c in man['clips']:
            r = fix_sheet(os.path.join(CHARS, ch, c['file']), cell, pivot, check)
            res[r] = res.get(r, 0) + 1
        bad = res.get('wrong', 0) + res.get('fixed', 0)
        if bad or res.get('nometa'):
            print(f'{ch:18s} cell {cell:3d}  {res}')
        for k, v in res.items():
            totals[k] = totals.get(k, 0) + v
    print('total:', totals)


if __name__ == '__main__':
    main()
