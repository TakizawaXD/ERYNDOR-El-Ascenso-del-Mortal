"""Repaints the Mercenario of a web sheet (41x29 cells, 6 rows) with mercenario.py:  python mercenario_web.py <merc.webp> <out.webp>"""
import sys, numpy as np
from PIL import Image
import mercenario as M
if __name__ == '__main__':
    a = np.array(Image.open(sys.argv[1]).convert('RGBA')); a[a[..., 3] == 0] = 0; o = a.copy()
    for r in range(a.shape[0] // 29):
        for i in range(a.shape[1] // 41):
            f = a[r * 29:r * 29 + 29, i * 41:i * 41 + 41]
            if not f[..., 3].any(): continue
            b = np.zeros((64, 64, 4), np.uint8); b[24:53, 12:53] = f; o[r * 29:r * 29 + 29, i * 41:i * 41 + 41] = M.paint((b, ('web', r, i)))[0][24:53, 12:53]
    Image.fromarray(o).save(sys.argv[2], lossless=True, method=6)
