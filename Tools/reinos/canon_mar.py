"""Canon giratorio de cubierta (2026-12-28): 28x22, bronce sobre horquilla, mira a la derecha. Salida: Resources/Mar/canon.bytes   python canon_mar.py [muestra.png]"""
import os, sys
from PIL import Image
import galeon as G
c = G.Cv(); B = G.GOLD; I = G.IRON; W = G.WOOD
c.r(6, 17, 13, 3, W[2]); c.r(6, 17, 13, 1, W[4]); c.r(11, 10, 3, 8, I[1]); c.r(11, 10, 1, 8, I[3]); c.r(8, 9, 2, 4, I[2]); c.r(15, 9, 2, 4, I[2])                 # peana y horquilla
for x in range(3, 25):
    y = 9 - (x - 3) * .12; h = 6 if x < 9 else 5 if x < 22 else 7; c.r(x, y - (x >= 22), 1, h, B[1]); c.r(x, y - (x >= 22), 1, 1, B[3]); c.r(x, y - (x >= 22) + 1, 1, 1, B[2]); c.r(x, y - (x >= 22) + h - 1, 1, 1, B[0])
for x in (8, 14): c.r(x, 7, 2, 7, B[0]); c.r(x, 7, 2, 1, B[2])
c.r(1, 10, 2, 2, B[2]); c.r(24, 7, 1, 4, I[0]); c.p(6, 6, (255, 150, 60)); c.p(6, 5, (255, 224, 120)); c.ink()
a = c.a[2:22, :28]; t = os.path.join(G.OUT, '..', 'Mar', 'c.png'); Image.fromarray(a).save(t); os.replace(t, os.path.join(G.OUT, '..', 'Mar', 'canon.bytes'))
if len(sys.argv) > 1: S = Image.new('RGBA', (28, 20), (148, 104, 62, 255)); S.alpha_composite(Image.fromarray(a)); S.resize((560, 400), 0).convert('RGB').save(sys.argv[1])
