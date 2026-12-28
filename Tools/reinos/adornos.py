"""Los adornos de los caballeros de cada reino (2026-12-26): casco y capa sacados de su bandera (leon, sol, luna, lobo, morrion dorado, jaguar).
Uso (desde la raiz del proyecto): python Tools/reinos/adornos.py
  -> Resources/Reinos/<reino>/adorno.bytes : 3 dibujos de 32x32 (capa, capa al viento, casco), mirando a la derecha, con la coronilla en (16,14)
  -> Resources/Reinos/cabezas.txt : donde esta la coronilla en cada dibujo de cada caballero (se busca su cabeza dibujo a dibujo)"""
import io, os, glob, sys
import numpy as np
from PIL import Image
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets')
OUT = os.path.join(ROOT, 'Game', 'Resources', 'Reinos')
INK = (31, 26, 26); AX, AY, N = 16, 14, 32
hx = lambda h: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))
# letra -> color. Los cascos se posan con su ultima fila en la fila AY+1; las capas empiezan en el hombro (AX-3, AY+8)
DEF = {
 'valtherion': dict(pal=dict(B='2c56b0', b='1c3a80', L='5b86e0', G='f0c84c', g='b98a28'),
   crest=["...LLL....", ".LLBBBL...", "LBBBBBBL..", "BBb.bBBBG.", "Bb..GgBGG.", "b..GGGGGG."], at=(-6, 2),
   cape=["..BBB", ".LBBB", ".LBBB", "LBBbB", "LBBbB", "LBBbB", "LBbBB", "GGGGG"]),
 'aurelith': dict(pal=dict(W='f6f3fc', w='b9b3cc', G='e8bd5c', g='a87a28', Y='fff0a8'),
   crest=["....G....", ".G.GGG.G.", "..GYYYG..", ".GGYWYGG.", "..GYYYG..", ".GgGGGgG."], at=(-4, 2),
   cape=[".WW..", "WWWW.", "WwWWW", "WWwWW", ".WWwW", "..WWW", "...GG"]),
 'noxheim': dict(pal=dict(P='45173a', p='2a0d26', M='d8d2e4', m='948ba8', V='7a3468'),
   crest=["M.......M", "MM.....MM", ".Mm...mM.", ".MMm.mMM.", "..MMMMM.."], at=(-4, 1),
   cape=["..VPP", ".VPPP", ".VPpP", "VPPpP", "VPpPP", "VPpPP", "P.PpP", "P.P.P"]),
 'valgrimm': dict(pal=dict(H='a9adb8', h='70747f', D='4b4e58', R='7e2430', W='dfe8f0', E='e8c14a'),
   crest=[".D....D..", ".HD..HD..", ".HHHHHHH.", "HHWHHEHHH", "HhHHHHHWW", "Hh......."], at=(-5, 3),
   cape=["HHWHH", "HWHHh", "hHhHh", ".RRRR", "RRRRR", "RRRRR", "WWWWW"]),
 'mirasol': dict(pal=dict(O='e58a2a', o='a85a14', Y='ffd23c', y='d89a18', B='5a3216', C='fff1c4', G='4d8a38'),
   crest=["....YY.....", "...YCYy....", "..YCYYYy...", "..YYYYyy...", "Y.OOOOOOO.Y", "YYYYYYYYYYY", ".yyyyyyyyy."], at=(-5, 2),
   cape=[".OOOO", "OOoOO", "OoOO.", "OOO..", "OoO..", "COC..", "C.C.."]),
 'ytzala': dict(pal=dict(T='1f7a5c', t='2fa67c', G='f0b93a', g='a8761c', R='c8402c', K='4a2c12'),
   crest=["t...R...G.", "tt..RR..GG", ".tT.RR.GG.", ".tT.RR.Gg.", "..TTRRGg..", "..GGGGGG.."], at=(-5, 1),
   cape=[".GGGG", "GKGGG", "GGGKG", "GGKGG", "KGGGK", ".GKGG", "..GG."]),
}

def ink(a):
    s = a[..., 3] > 0; n = np.zeros_like(s); n[1:] |= s[:-1]; n[:-1] |= s[1:]; n[:, 1:] |= s[:, :-1]; n[:, :-1] |= s[:, 1:]
    a[n & ~s] = (*INK, 255); return a

def draw(rid):
    d = DEF[rid]; pal = {k: hx(v) for k, v in d['pal'].items()}; out = np.zeros((N, N * 3, 4), np.uint8)
    for f in range(2):
        a = np.zeros((N, N, 4), np.uint8)
        for j, r in enumerate(d['cape']):
            back = 0 if f == 0 else (j * 2) // len(d['cape'])                          # al viento: el bajo se va hacia atras
            for i, c in enumerate(r):
                if c != '.': a[AY + 8 + j, AX - 9 - back + i, :] = (*pal[c], 255)
        out[:, f * N:(f + 1) * N] = ink(a)
    a = np.zeros((N, N, 4), np.uint8); x, y = d['at']; h = len(d['crest'])
    for j, r in enumerate(d['crest']):
        for i, c in enumerate(r):
            if c != '.': a[AY + y - h + 1 + j, AX + x + i, :] = (*pal[c], 255)
    out[:, 2 * N:] = ink(a); return Image.fromarray(out)

# ---------------------------------------------------------------- las cabezas
# caballero: (recorte de su cabeza en Idle_Down_0: x0,y0,x1,y1 respecto al pivote, y hacia abajo), coronilla (x,y)
HEAD = {'HeroCrusader': ((-5, -17, 5, -9), (0, -17)), 'HeroAxeKnight': ((-6, -18, 3, -11), (-1, -18)), 'HeroSwordswoman': ((-5, -21, 5, -13), (1, -21)),
        'HeroKnight': ((-4, -16, 4, -9), (1, -16)), 'HeroSoldier': ((-3, -18, 7, -9), (1, -18))}
PIV = {'HeroCrusader': .1875, 'HeroSoldier': .1875}
ANIMS = 'Idle Walk Run Attack Attack2 Attack3 AttackRecovery PrepareAttack HeavyAttack ComboAttack Block BlockHit Hurt Victory Interact'.split()

def sheet(h, a, d):
    p = glob.glob(os.path.join(ROOT, 'Art', 'Characters', h, '*', f'{h}_{a}_{d}.png'));
    return np.array(Image.open(p[0]).convert('RGBA')).astype(np.int32) if p else None

def head(h):
    out = []; bad = 0
    for box, top in [HEAD[h]]:
        s = sheet(h, 'Idle', 'Down'); n = s.shape[0]; c = n // 2; py = n - round(n * PIV.get(h, .125)); x0, y0, x1, y1 = box
        t = s[py + y0:py + y1, c + x0:c + x1]; m = t[..., 3] > 0; tm = {1: (t, m), -1: (t[:, ::-1], m[:, ::-1])}
        for a in ANIMS:
            for d in ('Down', 'Left', 'Right', 'Up'):
                s = sheet(h, a, d)
                if s is None: continue
                for k in range(s.shape[1] // n):
                    f = s[:, k * n:(k + 1) * n]; best = None
                    for side, (tt, mm) in tm.items():
                        w = np.lib.stride_tricks.sliding_window_view(f, tt.shape[:2], axis=(0, 1))          # y,x,canal,h,w
                        ys = slice(max(0, py - 34), py + 2); xs = slice(max(0, c - 22), c + 16)
                        e = np.abs(w[ys, xs][:, :, :3] - tt[None, None, ..., :3].transpose(0, 1, 4, 2, 3)).sum(2) + (w[ys, xs][:, :, 3] == 0) * 500
                        e = (np.minimum(e, 400) * mm).sum((2, 3)) / mm.sum(); i = np.unravel_index(e.argmin(), e.shape)
                        if best is None or e[i] < best[0]: best = (e[i], side, i[1] + xs.start - c, i[0] + ys.start - py)
                    e, side, bx, by = best
                    if e > 170: bad += 1; continue                                      # agachado o tumbado: sin adorno
                    ax = bx + (top[0] - x0 if side > 0 else x1 - top[0]); ay = by + top[1] - y0
                    out.append(f'{h}_{a}_{d}_{k} {ax} {-ay} {side}')
    return out, bad

def heads():
    from multiprocessing import Pool
    with Pool(5) as p: r = p.map(head, HEAD)
    out = [l for o, _ in r for l in o]; open(os.path.join(OUT, 'cabezas.txt'), 'w', newline='\n').write('\n'.join(out) + '\n'); print(len(out), 'cabezas,', sum(b for _, b in r), 'dibujos sin ella')

if __name__ == '__main__':
    for r in DEF:
        b = io.BytesIO(); draw(r).save(b, 'PNG'); open(os.path.join(OUT, r, 'adorno.bytes'), 'wb').write(b.getvalue())
    if 'dibujos' not in sys.argv: heads()
