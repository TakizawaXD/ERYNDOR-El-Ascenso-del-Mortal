"""Los caballos de la guardia (2026-12-26), dibujados como los caballeros: el mismo pixel, contorno oscuro, tres tonos y acero en la testera.
Cada reino tiene su pelaje, su gualdrapa con el emblema de la bandera y su penacho.
Uso (desde la raiz del proyecto): python Tools/reinos/monturas.py -> Resources/Reinos/<reino>/montura.bytes
12 dibujos de 44x32 mirando a la derecha: 6 del caballo (0-1 quieto, 2-5 andando) y 6 de lo que va por delante del jinete (su pierna y el faldon)."""
import io, os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from arte import STYLE, ramp, hx
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Game', 'Resources', 'Reinos')
W, H, INK = 44, 32, (31, 26, 26)
BOB = [0, 0, 0, 1, 0, 1]                                      # cuanto sube el cuerpo en cada dibujo (Walker.Saddle usa los mismos numeros)
COAT = {'valtherion': ('8a4f2c', '4a2618'), 'aurelith': ('e4dfe6', 'c9a45a'), 'noxheim': ('3a3444', '7d7390'), 'valgrimm': ('8f939e', 'dfe4ea'), 'mirasol': ('d29a4e', 'f3e2b4'), 'ytzala': ('5a3324', '1f1616')}
EMB = {'leon': ["#.#.#", "#####", "#.#.#", ".###."], 'sol': ["#.#.#", ".###.", ".###.", "#.#.#"], 'luna': [".##.", "##..", "##..", ".##."], 'lobo': ["#...#", "#####", ".###.", "..#.."], 'girasol': [".#.#.", "##.##", "##.##", ".#.#."], 'jaguar': ["#...#", "#####", "#.#.#", ".###."]}
# cuerpo sin patas; y=0 arriba. L H h pelaje claro/medio/oscuro, M m crin, W S s acero, l F f gualdrapa, E ribete, k ojo, P penacho
BODY = [
"...........................PP.........",
"..........................PPP.L.......",
".........................mPP.LH.......",
"........................MMMWWWH.......",
".......................MMmWWSSSS......",
"......................MMmHWSkSSSS.....",
"......................MMmHSSSSSSSH....",
".....................MMmHHsSSSSSHHH...",
".....................MMmHHHssSSLHHH...",
"....................MMmHHHh.hhHHHhk...",
"....................MmHHHHh...hhhh....",
"....................MmHHHh............",
"....llllllllllllllllEHHHHh............",
".mmllllllllllllllllllEHHHHh...........",
"mMmlFFFFFFFFFFFFFFFFFEHHHHh...........",
"MMmFFFFFFFFFFFFFFFFFFFEHHHh...........",
"MMmFFFFFFFFFFFFFFFFFFFEHHHh...........",
"MMmFFFFFFFFFFFFFFFFFFFEHHh............",
"MM.FFFFFFFFFFFFFFFFFFFEHh.............",
"Mm.FFFfFFFFfFFFFfFFFFFEh..............",
"Mm.fFFfFFFFfFFFFfFFFFfE...............",
".m.fffffffffffffffffffE...............",
"....EE.EEE.EEE.EEE.EEE................"]
OX, TOP = 3, 1                                               # donde cae el cuerpo en el dibujo de 44x32
# patas: (x arriba, x de la pezuna, cuanto se levanta) lejanas y cercanas; empiezan en la fila TOP+21
GAIT = {0: ([(8, 8, 0), (20, 20, 0)], [(5, 5, 0), (17, 17, 0)]), 2: ([(8, 6, 0), (20, 22, 1)], [(5, 8, 1), (17, 15, 0)]), 3: ([(8, 8, 0), (20, 20, 0)], [(5, 6, 2), (17, 17, 0)]),
        4: ([(8, 11, 1), (20, 18, 0)], [(5, 3, 0), (17, 20, 1)]), 5: ([(8, 9, 2), (20, 20, 0)], [(5, 5, 0), (17, 18, 2)])}
GAIT[1] = GAIT[0]
# la pierna del jinete, por delante de la gualdrapa: acero y bota; x desde OX+8, y desde la silla
LEG = ["EEEEEEEEE", "llWSSslll", "FFWSSsFFF", "FFFWSsFFF", "FFFWSsFFF", "FFFsSSsFF", "FFFbbbbFF"]

def ink(a):
    s = a[..., 3] > 0; n = np.zeros_like(s); n[1:] |= s[:-1]; n[:-1] |= s[1:]; n[:, 1:] |= s[:, :-1]; n[:, :-1] |= s[:, 1:]
    a[n & ~s] = (*INK, 255); return a

def dress(rid):
    st = STYLE[rid]; f = [tuple(map(int, c[:3])) for c in ramp(st['flag'])]; mid = np.array(hx(st['flag'])[:3], float); mix = lambda c, t, k: tuple(int(round(v + (u - v) * k)) for v, u in zip(c, t))
    coat, mane = (tuple(hx(c)[:3]) for c in COAT[rid]); E = tuple(hx(st['flag2'])[:3]); dark = (22, 14, 26)
    pal = dict(H=coat, L=mix(coat, (255, 255, 255), .25), h=mix(coat, dark, .35), M=mane, m=mix(mane, dark, .35), W=(197, 208, 213), S=(127, 144, 154), s=(75, 99, 112), l=mix(mid, (255, 255, 255), .2), F=tuple(map(int, mid)), f=mix(mid, dark, .3),
               E=E, k=INK, P=E, b=(76, 48, 41))
    out = np.zeros((H, W * 12, 4), np.uint8); px = lambda a, x, y, c: a.__setitem__((y, x), (*pal[c], 255)) if 0 <= x < W and 0 <= y < H else None
    for n in range(6):
        up = BOB[n]; base = np.zeros((H, W, 4), np.uint8); far, near = GAIT[n]
        def legs(ls, c, hoof):
            a = np.zeros((H, W, 4), np.uint8)
            for x0, x1, lift in ls:
                y0, y1 = TOP + 20 - up, H - 2 - lift
                for y in range(y0, y1 + 1):
                    x = OX + round(x0 + (x1 - x0) * (y - y0) / max(1, y1 - y0))
                    for i in range(3): px(a, x + i, y, hoof if y >= y1 - 1 else (c if i < 2 else 'h'))
            return ink(a)
        def lay(a): base[a[..., 3] > 0] = a[a[..., 3] > 0]
        lay(legs(far, 'h', 'm')); lay(legs(near, 'H', 'm')); b = np.zeros((H, W, 4), np.uint8); head = 1 if n == 1 else 0
        for y, r in enumerate(BODY):
            for x, c in enumerate(r):
                if c != '.': px(b, OX + x, TOP + y - up + (head if x > 22 and y < 11 else 0), c)
        for j, r in enumerate(EMB[st['emblem']]):
            for i, c in enumerate(r):
                if c == '#': px(b, OX + 4 + i - 0, TOP + 15 + j - up, 'E')
        lay(ink(b)); out[:, n * W:(n + 1) * W] = base
        a = np.zeros((H, W, 4), np.uint8)
        for j, r in enumerate(LEG):
            for i, c in enumerate(r): px(a, OX + 9 + i, TOP + 12 + j - up, c)
        out[:, (n + 6) * W:(n + 7) * W] = a
    return Image.fromarray(out)

if __name__ == '__main__':
    for rid in STYLE:
        b = io.BytesIO(); dress(rid).save(b, 'PNG'); open(os.path.join(OUT, rid, 'montura.bytes'), 'wb').write(b.getvalue())
