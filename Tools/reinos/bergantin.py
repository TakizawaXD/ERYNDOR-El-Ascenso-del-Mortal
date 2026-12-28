"""El bergantin de los viajes cortos (2026-12-28): el hermano pequeno del galeon, dos palos y 140x146. Mismas piezas que galeon.py, con el casco acortado.
Salida: Resources/Reinos/bergantin.bytes (4 celdas) y bergantin_borda.bytes.   python bergantin.py [muestra.png]"""
import os, sys, math
import numpy as np
from PIL import Image
import galeon as G
A, B, UP = 69, 141, 22; WW = G.W - (B - A)
corta = lambda a: np.concatenate([a[:, :A], a[:, B:]], 1)[UP:]
def palos(f):
    c = G.Cv()
    for i, (x, top, a, b, h1, h2) in enumerate(((60, 33, 24, 28, 15, 21), (86, 36, 22, 27, 14, 20))):
        c.line(x, top, x - 20 if i else 44, 74, G.WOOD[1]); c.line(x, top, x + 18, 76, G.WOOD[1]); c.r(x - 1, top - 4, 3, 92 - top, G.WOOD[3]); c.r(x - 1, top - 4, 1, 92 - top, G.WOOD[5]); c.r(x + 1, top - 4, 1, 92 - top, G.WOOD[1]); c.r(x - 3, 88, 7, 4, G.WOOD[2]); c.r(x - 3, 88, 7, 1, G.GOLD[1])
    for i, (x, top, a, b, h1, h2) in enumerate(((60, 33, 22, 25, 15, 21), (86, 36, 20, 24, 14, 20))):
        G.sail(c, x, top + 3, a - 4, a, h1, f, i); G.sail(c, x, top + h1 + 5, a + 1, b, h2, f, i + 1)
        for q in range(12):
            y = top - 8 + math.sin(q * .6 - f * math.pi / 2) * 1.2; h = 4 - q // 4
            for j in range(h): c.p(x - 2 - q, y + j, G.RED[2 if j < h - 1 else 1] if (q // 4) % 2 == 0 else G.GOLD[2])
        c.r(x - 1, top - 9, 2, 6, G.WOOD[4])
    for j in range(26):                                                                       # foque
        t = j / 25; w = t * 24 + 1
        for x in np.arange(0, w, .5): c.p(93 + t * 9 + x, 44 + j + x * .3, G.SAIL[int(np.clip(4 - x / w * 2.3 - (int(x) % 9 == 8), 0, 4))])
    return c.a
def build(f):
    b = G.Cv(); G.prow(b); G.hull(b); G.deck(b); G.castle(b); a = np.concatenate([b.a[:, :A], b.a[:, B:]], 1); m = palos(f)[:, :WW]; w = m[..., 3] > 0
    w[92:] = False; keep = np.zeros_like(w); keep[70:, :47] = True; w &= ~keep; a[w] = m[w]                                 # los palos delante de la cubierta, detras del castillo
    s = G.Cv(); s.a = a; s.ink(); a = s.a; r = G.Cv(); G.front(r); r.a = np.concatenate([r.a[:, :A], r.a[:, B:]], 1); r.ink()
    for x in range(WW):
        q = 150 + math.sin(x * .35 + f * math.pi / 2) * 1.1; col = np.nonzero(a[140:, x, 3])[0]
        if not len(col): continue
        y = int(round(q)); low = a[y:, x]; k = low[..., 3] > 0; low[k, :3] = (low[k, :3] * .35 + np.array((22, 60, 104)) * .65).astype(np.uint8); low[k, 3] = 120
        if a[y, x, 3] or a[y - 1, x, 3]:
            a[y, x] = (232, 248, 252, 255); a[y + 1, x] = (142, 196, 216, 255 if (x + f * 2) % 5 < 3 else 150)
            if (x + f * 3) % 7 < 2: a[y - 1, x] = (255, 255, 255, 255)
    return a[UP:], r.a[UP:]
if __name__ == '__main__':
    fr = [build(f) for f in range(4)]
    for n, a in (('bergantin', np.concatenate([a for a, _ in fr], 1)), ('bergantin_borda', fr[0][1])): t = os.path.join(G.OUT, 'b.png'); Image.fromarray(a).save(t); os.replace(t, os.path.join(G.OUT, n + '.bytes'))
    print(fr[0][0].shape)
    if len(sys.argv) > 1:
        h, w = fr[0][0].shape[:2]; S = Image.new('RGBA', (w * 2, h), (20, 52, 96, 255))
        for i in (0, 1): S.alpha_composite(Image.fromarray(fr[i * 2][0]), (i * w, 0)); S.alpha_composite(Image.fromarray(fr[i * 2][1]), (i * w, 0))
        S.resize((w * 8, h * 4), 0).convert('RGB').save(sys.argv[1])
