"""The Clan of the Shadow in the game's format: the twelve enemies of "Nuevos sprites/Clan de la Sombra" keep every frame and every beat (ms).
  python clan_juego.py "<folder of the clan>" [out root]   -> Assets/Art/Characters/<Id>, projectiles in Resources/VoidFx"""
import glob, json, os, sys
from PIL import Image
import fix_slicing
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
TICK = 60.0      # every sequence repeats frames in steps of 60 ms


def main(src, root):
    D = json.load(open(os.path.join(src, 'clan_de_la_sombra.json'), encoding='utf-8'))
    for id, d in D.items():
        c, ch = d['celda']; base = os.path.join(root, 'Assets', 'Art', 'Characters', id); man = []; A = d['animaciones']; px, py = d['pivote_px']
        S = {(n, s): Image.open(os.path.join(src, id, f'{id}_{n}_{s}_{c}x{ch}.png')).convert('RGBA') for n in A for s in ('Left', 'Right')}
        hit = A['Attack']['golpe'][0]; last = A['Attack']['golpe'][-1]; na = len(A['Attack']['ms']); sh = A['Special']['golpe'][0]; ns = len(A['Special']['ms'])
        # name, folder, sheet, frames, loop, speed, events (on frames of the drawing)
        C = [('Idle', 'Idle', 'Idle', None, True, 1, []), ('Walk', 'Walk', 'Walk', None, True, 1, []), ('Run', 'Run', 'Walk', None, True, 1.5, []),
             ('PrepareAttack', 'Attack', 'Attack', range(0, hit), False, 1, [(0, 'Telegraph')]), ('Attack', 'Attack', 'Attack', range(hit, min(na, last + 2)), False, 1, [(0, 'HitOn'), (min(na, last + 2) - hit - 1, 'HitOff')]),
             ('AttackRecovery', 'Attack', 'Attack', range(min(na - 1, last + 2), na), False, 1, [(na - min(na - 1, last + 2) - 1, 'End')]),
             ('HeavyAttack', 'Attack', 'Attack', None, False, 1, [(max(0, hit - 1), 'Anticipation'), (hit, 'HitOn'), (min(na - 1, last + 1), 'HitOff'), (na - 1, 'End')]),
             ('SpecialAttack', 'Special', 'Special', None, False, 1, [(max(0, sh - 1), 'Anticipation'), (sh, 'Projectile'), (ns - 1, 'End')]), ('CastSpell', 'Special', 'Special', None, False, 1, [(ns - 1, 'End')]),
             ('Dodge', 'Combat', 'Walk', range(0, 5), False, 1.6, []), ('Roll', 'Combat', 'Walk', range(0, 5), False, 1.6, []), ('Block', 'Combat', 'Attack', range(0, 2), False, 1, []), ('BlockHit', 'Combat', 'Hurt', range(1, 3), False, 1, []),
             ('Hurt', 'Hurt', 'Hurt', None, False, 1, []), ('Knockback', 'Hurt', 'Hurt', None, False, 1, []), ('Death', 'Death', 'Death', None, False, 1, [])]
        for name, cat, sheet, fr, loop, k, ev in C:
            ms = A[sheet]['ms']; fr = list(fr if fr is not None else range(len(ms))); os.makedirs(os.path.join(base, cat), exist_ok=True); seq, start = [], []
            for i, f in enumerate(fr): start.append(len(seq)); seq += [i] * max(1, round(ms[f] / TICK))
            for s in ('Left', 'Right'):
                # square cells: the slicer and the builder work with them; the feet stay where they were
                im = Image.new('RGBA', (c * len(fr), c)); [im.paste(S[(sheet, s)].crop((f * c, 0, f * c + c, ch)), (i * c, c - ch)) for i, f in enumerate(fr)]; rel = f'{cat}/{id}_{name}_{s}.png'; im.save(os.path.join(base, rel))
                man.append(dict(name=name, dir=s, file=rel, frames=len(fr), seq=seq, fps=round(1000 / TICK * k, 3), loop=loop, size=[c * len(fr), c], events=[dict(frame=start[min(i, len(start) - 1)], fn='AnimEvent', arg=a) for i, a in ev]))
        piv = [px / c, (ch - py) / c]; bb = S[('Idle', 'Right')].crop((0, 0, c, ch)).getchannel('A').getbbox()
        json.dump(dict(character=id, source='Nuevos sprites/Clan de la Sombra (Tools/CharAnim/clan_juego.py)', cell=c, pivot=piv, ppu=16, reach_px=max(16, (bb[2] - bb[0]) // 2 + 6), body_px=bb[3] - bb[1], clips=man), open(os.path.join(base, f'{id}_animations.json'), 'w', encoding='utf-8'), indent=1)
        for q in glob.glob(os.path.join(base, '*', '*.png')): fix_slicing.fix_sheet(q, c, piv, False)
        print(id, bb[2] - bb[0], 'x', bb[3] - bb[1], 'hit', hit, 'special', sh)


if __name__ == '__main__': main(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else ROOT)
