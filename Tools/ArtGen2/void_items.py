"""Icons of the weapons and tools of the Void, the clan's own projectiles and the .meta files of the painted ground (2026-12-25).
  python Tools/ArtGen2/void_items.py [root]     (after void_art.py and paint_void.py; root holds Assets/Game/Resources)"""
import os, sys, uuid
import numpy as np
from PIL import Image, ImageDraw
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '..', '..')); OUT = os.path.join(sys.argv[1] if len(sys.argv) > 1 else ROOT, 'Assets', 'Game', 'Resources')
RES = os.path.join(ROOT, 'Assets', 'Game', 'Resources'); sys.path.insert(0, os.path.join(ROOT, 'Tools', 'CharAnim')); import fix_slicing
CLAN = next((p for p in (os.path.join(ROOT, 'Nuevos sprites', 'Clan de la Sombra'), 'F:/Nueva carpeta/Juegos/Nuevos sprites/Clan de la Sombra') if os.path.isdir(p)), '')
def meta(png, model, cell=0, piv=None):
    t = open(model, encoding='utf-8').read(); first = t.split('guid: ')[1].split('\n')[0]; m = png + '.meta'; g = open(m, encoding='utf-8').read().split('guid: ')[1].split('\n')[0] if os.path.exists(m) else uuid.uuid4().hex
    open(m, 'w', encoding='utf-8', newline='\n').write(t.replace(first, g))
    if cell: fix_slicing.fix_sheet(png, cell, piv, False)
RAMP = [(10, 8, 20), (30, 22, 54), (62, 44, 108), (112, 84, 178), (168, 146, 226), (236, 232, 255)]
def ramp(v, r): x = v * (len(r) - 1); i = min(len(r) - 2, int(x)); f = x - i; return tuple(int(a + (b - a) * f) for a, b in zip(r[i], r[i + 1]))
ACCENT = dict(arco=(90, 240, 205), daga=(120, 200, 255), hacha=(230, 214, 240), lanza=(255, 74, 100), baston=(84, 140, 255), espada=(214, 120, 255))
def weapon(k):
    im = Image.open(os.path.join(RES, 'Icons2', f'inf_{k}.png')).convert('RGBA'); p = np.array(im).astype(float); o = p.copy(); lum = (p[..., 0] * .35 + p[..., 1] * .45 + p[..., 2] * .2) / 255; lum = lum / max(.01, lum[p[..., 3] > 0].max()); hot = (p[..., 0] - p[..., 2] > 90) & (lum > .5)
    for y, x in zip(*np.nonzero(p[..., 3] > 0)): o[y, x, :3] = np.array(ACCENT[k]) * (.55 + .5 * lum[y, x]) if hot[y, x] else ramp(lum[y, x], RAMP)
    return Image.fromarray(np.clip(o, 0, 255).astype(np.uint8), 'RGBA')
def outline(im):
    a = np.array(im)[..., 3] > 0; g = np.zeros_like(a); g[1:] |= a[:-1]; g[:-1] |= a[1:]; g[:, 1:] |= a[:, :-1]; g[:, :-1] |= a[:, 1:]; q = np.array(im); q[g & ~a] = (12, 9, 22, 255); return Image.fromarray(q)
def lamp():
    im = Image.new('RGBA', (32, 32)); d = ImageDraw.Draw(im); d.arc((11, 3, 20, 13), 180, 360, fill=(150, 140, 190), width=2); d.rectangle((9, 9, 22, 11), fill=(98, 88, 140)); d.rectangle((10, 12, 21, 24), fill=(38, 32, 66)); d.rectangle((12, 13, 19, 23), fill=(92, 122, 196)); d.ellipse((12, 14, 19, 23), fill=(178, 212, 255)); d.ellipse((14, 16, 17, 21), fill=(250, 252, 255)); d.rectangle((8, 25, 23, 27), fill=(98, 88, 140)); d.line((9, 9, 22, 9), fill=(188, 178, 226)); d.line((8, 25, 23, 25), fill=(168, 158, 210)); d.line((15, 13, 15, 14), fill=(38, 32, 66)); return outline(im)
def flask():
    im = Image.new('RGBA', (32, 32)); d = ImageDraw.Draw(im); d.rectangle((13, 3, 18, 6), fill=(122, 92, 74)); d.rectangle((14, 7, 17, 12), fill=(150, 160, 210)); d.ellipse((7, 11, 24, 28), fill=(120, 130, 190)); d.ellipse((9, 13, 22, 26), fill=(30, 18, 58)); d.pieslice((9, 13, 22, 26), 0, 180, fill=(92, 44, 150)); d.ellipse((13, 18, 18, 23), fill=(190, 120, 255)); d.point([(12, 16), (18, 25), (20, 19)], fill=(236, 220, 255)); d.line((10, 16, 10, 19), fill=(222, 230, 255)); return outline(im)
def anchor():
    im = Image.new('RGBA', (32, 32)); d = ImageDraw.Draw(im); c, l = (112, 100, 168), (190, 180, 236); d.ellipse((12, 3, 19, 10), outline=l, width=2); d.rectangle((14, 9, 17, 26), fill=c); d.line((14, 10, 14, 25), fill=l); d.rectangle((9, 12, 22, 14), fill=c); d.line((9, 12, 22, 12), fill=l); d.arc((5, 12, 26, 28), 15, 165, fill=c, width=3); d.polygon([(3, 21), (9, 18), (8, 24)], fill=l); d.polygon([(28, 21), (22, 18), (23, 24)], fill=l); d.rectangle((14, 17, 17, 20), fill=(214, 120, 255)); d.point((15, 18), fill=(255, 240, 255)); return outline(im)
if __name__ == '__main__':
    ic = os.path.join(OUT, 'Icons2'); os.makedirs(ic, exist_ok=True); all_ = {f'vac_{k}': weapon(k) for k in ACCENT}; all_.update(farol_bolsillo=lamp(), elixir_vacio=flask(), ancla_vacio=anchor())
    for n, im in all_.items(): im.save(os.path.join(ic, n + '.png')); meta(os.path.join(ic, n + '.png'), os.path.join(RES, 'Icons2', 'inf_espada.png.meta'))
    for src, name, w, h in (('NinjaCalaveraRojo/Proyectil_Estrella_16x16.png', 'estrella', 16, 16), ('GarrasDelSombrero/Proyectil_Sombrero_48x32.png', 'sombrero', 48, 32)):
        im = Image.open(os.path.join(CLAN, src)).convert('RGBA'); n = im.width // w; s = max(w, h); o = Image.new('RGBA', (n * s, s)); [o.paste(im.crop((i * w, 0, i * w + w, h)), (i * s + (s - w) // 2, (s - h) // 2)) for i in range(n)]; f = os.path.join(OUT, 'VoidFx', name + '.png'); o.save(f); meta(f, os.path.join(RES, 'Fx2', 'arcane_anim_48x48.png.meta'), s, [.5, .5]); print(name, n)
    g = os.path.join(OUT, 'VoidGround')
    for f in os.listdir(g):
        if f.startswith('void_ground') and f.endswith('.png'): meta(os.path.join(g, f), os.path.join(RES, 'Fx2', 'arcane_anim_48x48.png.meta'), 512, [.5, .5])
    meta(os.path.join(g, 'map.png'), os.path.join(RES, 'HellGround', 'map.png.meta')); print('ok', len(os.listdir(g)))
