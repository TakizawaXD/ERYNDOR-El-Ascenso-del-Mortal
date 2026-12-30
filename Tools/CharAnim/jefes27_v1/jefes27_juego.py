"""Hojas de los 27 jefes: cada uno en la celda justa, cuadros en filas de 8 (Unity encoge lo que pasa de 2048)."""
import json, os, sys, shutil
from multiprocessing import Pool
import numpy as np
from PIL import Image, ImageDraw, ImageOps
from bestias_juego import CAT, EV
import jefes27 as J
from jefes27 import b, ids
from bestias_motor import CLIPS
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); COLS = 8
USE = ['Idle', 'Walk', 'Run', 'PrepareAttack', 'Attack', 'AttackRecovery', 'HeavyAttack', 'SpecialAttack', 'CastSpell', 'Dodge', 'Hurt', 'Death']
def one(a): return b.frame(*a)
def look(a):
    id, poses = a; N = dict((x[0], x[1]) for x in CLIPS); im = Image.new('RGBA', (256 * len(poses), 230), (74, 88, 70, 255))
    for i, (n, k) in enumerate(poses): f = b.frame(id, n, k, N[n]); f = f.crop((22, 0, 278, 300)); im.paste(f, (i * 256, -66), f)
    return im
def main(av):
    if av and av[0] == '--hoja':
        L = av[2:] or ids; P = [('Idle', 0), ('Walk', 2), ('HeavyAttack', 3), ('HeavyAttack', 4), ('CastSpell', 4), ('Death', 3)]
        with Pool(3) as pool: ims = pool.map(look, [(i, P) for i in L])
        o = Image.new('RGBA', (ims[0].width, sum(i.height for i in ims))); y = 0
        for i in ims: o.paste(i, (0, y)); y += i.height
        o.save(av[1]); print(o.size); return
    L = [a for a in av if a != '--exporta'] or ids
    T = [(i, n, k, N) for i in L for n, N, *_ in CLIPS if n in USE for k in range(N)]
    with Pool(4) as pool: F = pool.map(one, T, chunksize=16)
    by = {}
    for (i, n, k, N), f in zip(T, F): by.setdefault(i, {}).setdefault(n, []).append(f)
    with Pool(4) as pool:
        for r in pool.imap(write, [(i, by[i]) for i in L]): print(*r, flush=True)
def write(a):
    """celda justa y simetrica (el pie en el centro), 8 cuadros por fila; izquierda = espejo"""
    id, C = a; d = b.B[id]; V = d['cell']; m = V // 2; foot = V - d['foot']; base = os.path.join(ROOT, 'Assets', 'Art', 'Characters', id); shutil.rmtree(base, ignore_errors=True)
    bb = [f.getchannel('A').getbbox() for fs in C.values() for f in fs]; l, t, r, u = min(x[0] for x in bb), min(x[1] for x in bb), max(x[2] for x in bb), max(x[3] for x in bb)
    cut = [f'{n}{k}' for n, fs in C.items() for k, f in enumerate(fs) if (lambda q: q[0] <= 0 or q[1] <= 0 or q[2] >= V or q[3] >= V)(f.getchannel('A').getbbox())]
    half = max(m - l, r - m) + 2; below = max(0, u - foot) + 2; cell = max(2 * half, foot - t + 2 + below); cell = -(-cell // 8) * 8; box = (m - cell // 2, foot + below - cell, m + cell // 2, foot + below); man = []; fps = {n: (f, lo) for n, _, f, lo in CLIPS}
    C = {n: [f.crop(box) for f in fs] for n, fs in C.items()}
    jobs = [(n, CAT[n], C[n], *fps[n], EV.get(n, [])) for n in USE] + [('Roll', 'Combat', None, 14, False, []), ('Knockback', 'Hurt', None, 9, False, [])]
    for n, cat, fs, f, loop, ev in jobs:
        src = dict(Roll='Dodge', Knockback='Hurt').get(n, n); N = len(C[src])      # las dos ultimas usan la misma hoja: no se guardan dos veces
        for side in ('Left', 'Right'):
            rel = f'{CAT[src]}/{id}_{src}_{side}.png'
            if fs:
                os.makedirs(os.path.join(base, cat), exist_ok=True); im = Image.new('RGBA', (cell * min(COLS, N), cell * -(-N // COLS))); [im.paste(ImageOps.mirror(x) if side == 'Left' else x, (i % COLS * cell, i // COLS * cell)) for i, x in enumerate(fs)]; im.save(os.path.join(base, rel), optimize=True)
            man.append(dict(name=n, dir=side, file=rel, frames=N, seq=list(range(N)), fps=float(f), loop=loop, size=[cell * min(COLS, N), cell * -(-N // COLS)], events=ev))
    i0 = C['Idle'][0].getchannel('A').getbbox(); at = C['Attack'][1].getchannel('A').getbbox(); reach = at[2] - cell // 2
    json.dump(dict(character=id, source='drawn by Tools/CharAnim/jefes27.py', cell=cell, pivot=[.5, below / cell], ppu=16, reach_px=int(reach * .3), body_px=i0[3] - i0[1], clips=man), open(os.path.join(base, f'{id}_animations.json'), 'w', encoding='utf8'), indent=1)
    return id, 'celda', cell, 'cuerpo %dx%d' % (i0[2] - i0[0], i0[3] - i0[1]), 'alcance', reach, ('CORTADO ' + ' '.join(cut)) if cut else ''
