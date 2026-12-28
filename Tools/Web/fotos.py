"""Las fotos de la pagina: pasa capturas elegidas (Documentation/Screenshots/foto_*.png) a webp grande y pequeno.
uso: python fotos.py <carpeta de capturas> origen=destino [origen=destino ...]"""
import sys, os
from PIL import Image
AQUI = os.path.dirname(os.path.abspath(__file__)); SALE = os.path.join(AQUI, '..', '..', 'web', 'assets', 'img', 'capturas')
for par in sys.argv[2:]:
    a, b = par.split('='); a, _, c = a.partition('@'); im = Image.open(os.path.join(sys.argv[1], 'foto_%s.png' % a)).convert('RGB')
    if c: x, y = map(int, c.split(',')); im = im.crop((x, y, x + 640, y + 360)).resize((1280, 720), Image.NEAREST)   # origen@x,y: de cerca, al doble
    if im.width > 1280: im = im.resize((1280, 720), Image.LANCZOS)
    im.save(os.path.join(SALE, b + '.webp'), quality=88, method=6); im.resize((640, 360), Image.LANCZOS).save(os.path.join(SALE, b + '-sm.webp'), quality=84, method=6)
    print(b, os.path.getsize(os.path.join(SALE, b + '.webp')) // 1024, 'KB')
