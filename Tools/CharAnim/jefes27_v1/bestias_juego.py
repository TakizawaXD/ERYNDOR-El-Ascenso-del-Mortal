"""Sheets, manifest and previews of the bestiary (drawn by bestias.py)."""
import json, os, sys, uuid, glob
from multiprocessing import Pool
from PIL import Image, ImageDraw, ImageOps
import bestias as b
from bestias_motor import CLIPS
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); CAT = dict(Idle='Idle', Walk='Walk', Run='Run', PrepareAttack='Attack', Attack='Attack', AttackRecovery='Attack', HeavyAttack='Attack', SpecialAttack='Special', CastSpell='Special', Dodge='Combat', Block='Combat', Hurt='Hurt', Death='Death')
E = lambda f, a: dict(frame=f, fn='AnimEvent', arg=a)
EV = dict(PrepareAttack=[E(0, 'Telegraph')], Attack=[E(0, 'HitOn'), E(2, 'HitOff')], AttackRecovery=[E(1, 'End')], HeavyAttack=[E(3, 'Anticipation'), E(4, 'HitOn'), E(5, 'HitOff'), E(7, 'End')], SpecialAttack=[E(2, 'Anticipation'), E(4, 'Projectile'), E(7, 'End')], CastSpell=[E(7, 'End')])
def _fr(a): return b.frame(*a)
def look(a):
    id, poses = a; c = b.B[id]['cell']; im = Image.new('RGBA', (c * len(poses), c), (74, 88, 70, 255))
    for i, (n, k) in enumerate(poses): f = b.frame(id, n, k, dict((x[0], x[1]) for x in CLIPS)[n]); im.paste(f, (i * c, 0), f)
    return im
def write(id):
    d = b.B[id]; c = d['cell']; foot = d['foot']; base = os.path.join(ROOT, 'Assets', 'Art', 'Characters', id); man = []; cut = []; cache = {n: b.clip(id, n) for n, *_ in CLIPS}
    for n, fs in cache.items():
        for i, f in enumerate(fs):
            x = f.getchannel('A'); bb = x.getbbox()
            if bb and (bb[0] == 0 or bb[1] == 0 or bb[2] == c or bb[3] == c): cut.append(f'{n}{i}')
    extra = [('Roll', 'Combat', cache['Dodge'], 14, False, []), ('Knockback', 'Hurt', cache['Hurt'], 9, False, []), ('BlockHit', 'Combat', cache['Block'][::-1], 12, False, [])]
    for name, cat, fs, fps, loop, ev in [(n, CAT[n], cache[n], fps, loop, EV.get(n, [])) for n, _, fps, loop in CLIPS] + extra:
        os.makedirs(os.path.join(base, cat), exist_ok=True)
        for side in ('Left', 'Right'):
            im = Image.new('RGBA', (c * len(fs), c)); [im.paste(ImageOps.mirror(f) if side == 'Left' else f, (i * c, 0)) for i, f in enumerate(fs)]; rel = f'{cat}/{id}_{name}_{side}.png'; im.save(os.path.join(base, rel)); man.append(dict(name=name, dir=side, file=rel, frames=len(fs), seq=list(range(len(fs))), fps=float(fps), loop=loop, size=[c * len(fs), c], events=ev))
    bb = cache['Idle'][0].getchannel('A').getbbox(); json.dump(dict(character=id, source='drawn by Tools/CharAnim/bestias.py', cell=c, pivot=[.5, foot / c], ppu=16, reach_px=max(16, (bb[2] - bb[0]) // 2 + 6), body_px=bb[3] - bb[1], clips=man), open(os.path.join(base, f'{id}_animations.json'), 'w', encoding='utf-8'), indent=1)
    import fix_slicing
    for q in glob.glob(os.path.join(base, '*', '*.png')): fix_slicing.fix_sheet(q, c, [.5, foot / c], False)
    return id, (bb[2] - bb[0], bb[3] - bb[1]), cut
def main(av):
    if av and av[0] == '--hoja':
        ids = av[2:] or list(b.B); P = [('Idle', 0), ('Walk', 2), ('Run', 5), ('HeavyAttack', 3), ('HeavyAttack', 4), ('CastSpell', 4), ('Death', 4)]
        with Pool(2) as pool: ims = pool.map(look, [(i, P) for i in ids])
        W = max(i.width for i in ims); H = sum(i.height for i in ims); o = Image.new('RGBA', (W, H), (74, 88, 70, 255)); y = 0; d = ImageDraw.Draw(o)
        for id, i in zip(ids, ims): o.paste(i, (0, y)); d.text((2, y + 1), id, fill=(255, 255, 255)); y += i.height
        o.save(av[1]); print(o.size); return
    with Pool(2) as pool:
        for id, size, cut in pool.imap_unordered(write, av or list(b.B)): print(id, '%dx%d px' % size, ('CORTADO ' + ' '.join(cut)) if cut else '')
