"""Cada mazmorra con la estetica de su jefe (2026-12-25).
  python Tools/GameGen/guaridas.py suelos    repinta el suelo y los muros de las 13 cuevas y los 10 castillos (Assets/Art/World/Ground);
                                             parte siempre de Tools/GameGen/ground_base (copia intacta), asi que se puede repetir.
                                             Hay que volver a pasarlo despues de regenerar el mapa (merge_world / castles).
  python Tools/GameGen/guaridas.py adornos   Resources/Lair/<tema>_floor|wall|prop: lo que LairLook reparte por cada guarida"""
import math, os, random, shutil, sys, uuid
import numpy as np
from PIL import Image, ImageDraw
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); sys.path.insert(0, os.path.join(ROOT, 'Tools', 'CharAnim'))
sin, cos, pi = math.sin, math.cos, math.pi
GR = os.path.join(ROOT, 'Assets', 'Art', 'World', 'Ground'); BASE = os.path.join(ROOT, 'Tools', 'GameGen', 'ground_base'); H = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
# palette (5 tones, floor), wall (3 tones), crack (colour, heart, share), pool (dark, light, share), grain colour
T = {
 'sangre':  dict(p='16060A 2C0C14 45141E 621E2A 84343E', w='1E060E 4A0E1C 8A1E30', crack=('A01428', 'F0364A', .030), pool=('6A0814', 'D83A48', .30), grain='C8404E'),
 'guerra':  dict(p='1A0F0A 332014 4E3220 6C482E 8E6644', w='1C100C 4A2A1C 7E4C30', crack=('1A0C08', '100604', .020), pool=('4A1410', '7A2218', .20), grain='B08A5A'),
 'hielo':   dict(p='0E1C30 1C3654 2E5478 4C7CA0 7CB0CC', w='12243C 34608A 86BCDC', crack=('8AD0F0', 'E4FAFF', .022), pool=('88B4D0', 'E6F6FF', .28), grain='D8F2FF'),
 'almas':   dict(p='120C1E 241A38 382A54 504070 70608E', w='140C22 3A2658 6E50A0', crack=('6A2CC0', 'C890FF', .022), pool=('2A1448', '6A3CA8', .16), grain='B898E0'),
 'reyes':   dict(p='0E1412 1C2824 2E403A 485E54 6C8474', w='101814 2E4438 5C8066', crack=('2C8A4A', '90F8A0', .016), pool=('1E4430', '3E7A50', .22), grain='B8C8A8'),
 'lobos':   dict(p='12140C 262A18 3C4226 585E38 7A8050', w='16160C 3E3A20 6E6438', crack=('241A0E', '140E08', .034), pool=('2E4418', '5A7C2C', .32), grain='A8A070'),
 'minas':   dict(p='16110E 2C231C 453830 62523F 86725A', w='1A120C 48341E 806038', crack=('B07820', 'FFD86A', .012), pool=('3A2A1A', '5C4428', .20), grain='E8B848'),
 'lago':    dict(p='08181C 123038 1E4C54 327078 56989A', w='0C2024 1E5054 48988E', crack=('2CB0A0', 'A8FFE8', .016), pool=('0E4A5C', '5CD8D8', .34), grain='8AF0C8'),
 'arena':   dict(p='241808 46320F 6E5120 96743A C09E5C', w='2A1A08 6A4818 B08838', crack=('3A2408', '1E1204', .018), pool=('A88444', 'E0C27C', .34), grain='FFE08A'),
 'magma':   dict(p='140A0A 281416 3E2020 5A302A 7C463A', w='180A0A 40181A 7A3026', crack=('E0480E', 'FFD860', .034), pool=('3A0E08', 'A82C0C', .16), grain='FF8A30'),
 'marea':   dict(p='0C1418 1A2A30 2C444A 48666A 6E8E8C', w='0E1A20 28464E 5A8488', crack=('10262C', '081418', .016), pool=('123C48', '58A8B0', .30), grain='D8C890'),
}
CAVES = [('k', 740, 6, 909, 135, 'reyes'), ('q', 740, 150, 839, 225, 'guerra'), ('r', 852, 150, 951, 225, 'hielo'), ('s', 740, 238, 839, 313, 'almas'), ('t', 852, 238, 951, 313, 'sangre'),
         ('u', 980, 6, 1079, 81, 'lobos'), ('v', 980, 94, 1079, 169, 'minas'), ('w', 980, 182, 1079, 257, 'lago'), ('x', 980, 270, 1079, 345, 'reyes'), ('y', 1092, 6, 1191, 81, 'hielo'),
         ('z', 1092, 94, 1191, 169, 'arena'), ('A', 1092, 182, 1191, 257, 'magma'), ('B', 1092, 270, 1191, 345, 'marea')]
CASTLES = ['guerra', 'lobos', 'lago', 'sangre', 'almas', 'arena', 'magma', 'almas', 'reyes', 'marea']
def places():
    out = list(CAVES)
    for i, th in enumerate(CASTLES): x = 1210 + 400 * (i % 2); y = 4 + 84 * (i // 2); out += [('CDEFGHIJKL'[i], x + 100 * k, y, x + 100 * k + 95, y + 79, th) for k in range(4)]
    return out

def noise(h, w, cell, seed):
    r = np.random.default_rng(seed); g = (r.random((h // cell + 3, w // cell + 3)) * 255).astype('uint8'); im = Image.fromarray(g).resize(((w // cell + 3) * cell, (h // cell + 3) * cell), Image.BICUBIC); return np.asarray(im, 'float32')[cell:cell + h, cell:cell + w] / 255
def terrain():
    L = open(os.path.join(ROOT, 'Assets', 'Game', 'Levels', 'World2.txt'), encoding='utf-8', errors='replace').read().split('\n'); i = L.index('TERRAIN') + 1; return L[i:i + 480]
def chunks(x0, y0, x1, y1): return [(cx, cy) for cx in range(x0 // 32, x1 // 32 + 1) for cy in range(y0 // 32, y1 // 32 + 1) if os.path.exists(os.path.join(GR, f'ground_{cx}_{cy}.png'))]
def one(job):
    n, (z, x0, y0, x1, y1, th) = job; TR = terrain(); todo = {}
    if 1:
        t = T[th]; W, Hh = (x1 - x0 + 1) * 16, (y1 - y0 + 1) * 16; cells = chunks(x0, y0, x1, y1); im = np.zeros((Hh, W, 3), 'float32'); 
        for cx, cy in cells:
            f = f'ground_{cx}_{cy}.png'; b = os.path.join(BASE, f)
            if (cx, cy) not in todo: todo[(cx, cy)] = Image.open(b).convert('RGB')
            c = Image.new('RGB', (W, Hh)); c.paste(todo[(cx, cy)], ((cx * 32 - x0) * 16, (cy * 32 - y0) * 16)); im = np.maximum(im, np.asarray(c, 'float32'))
        M = np.array([[ch in 'p=_' for ch in TR[y][x0:x1 + 1]] for y in range(y0, y1 + 1)]); up = lambda a: np.kron(a, np.ones((16, 16), bool)); fl = up(M); face = np.zeros_like(M); face[:-1] |= M[1:] & ~M[:-1]; face[:-2] |= M[2:] & ~M[:-2] & ~M[1:-1]; wl = up(face) & ~fl
        lum = im.max(2); a, b = np.percentile(lum[fl], (3, 97)); q = np.clip((lum - a) / max(1, b - a), 0, 1); s = 7000 + n * 31; big = noise(Hh, W, 96, s) * .6 + noise(Hh, W, 28, s + 1) * .4; v1 = noise(Hh, W, 44, s + 2) * .72 + noise(Hh, W, 14, s + 3) * .28; r = np.random.default_rng(s + 4).random((Hh, W))
        pal = np.array([H(c) for c in t['p'].split()], float); k = np.clip(q * .52 + (big - .5) * .5 + .24 + (r - .5) * .05, 0, .999) * 4; ix = k.astype(int); d = ((np.indices((Hh, W)).sum(0) % 2) * .5 + .25) < (k - ix); f = pal[np.clip(ix + d, 0, 4)] * (.82 + .26 * q[..., None]); out = im.copy(); out[fl] = f[fl]
        # distance to the wall: things gather against it
        near = np.zeros((Hh, W)); m = ~fl
        for g in (6, 12, 20):
            z_ = m.copy()
            for ax in (0, 1):
                e = z_.copy()
                for o in range(-g, g + 1, 3): e |= np.roll(z_, o, ax)
                z_ = e
            near += z_ / 3
        # pools
        thr = np.quantile((big + near * .1)[fl], 1 - t['pool'][2] * .55); P = (big + near * .1); po = fl & (P > thr); dk, li = (np.array(H(c), float) for c in t['pool'][:2]); mix = .74; out[po] = out[po] * (1 - mix) + dk * mix; rim = po & (P < thr + .012); out[rim] = out[rim] * .35 + li * .65; shine = po & (np.abs(v1 - .62) < .008) & (P > thr + .03); out[shine] = out[shine] * .3 + li * .7
        # veins and cracks
        w = t['crack'][2] * .55; c0, c1 = (np.array(H(c), float) for c in t['crack'][:2]); band = np.abs(v1 - .5) + np.clip(.42 - big, 0, 1) * .25; ha = fl & (band < w * 1.9); out[ha] = out[ha] * .62 + c0 * .38; cr = fl & (band < w * .9); out[cr] = out[cr] * .25 + c0 * .75; co = fl & (band < w * .32); out[co] = out[co] * .3 + c1 * .7
        g = fl & (r > .9975); out[g] = H(t['grain'])
        # shadow under the wall
        sh = np.zeros_like(fl); sh[5:] = wl[:-5]; sh &= fl; out[sh] *= .5
        # the face of the wall, with what runs down it
        wp = np.array([H(c) for c in t['w'].split()], float); qw = np.clip(lum / max(1, np.percentile(lum[wl], 96)), 0, .999) * 2; ix = qw.astype(int); mw = wp[ix] * (1 - (qw - ix))[..., None] + wp[np.minimum(ix + 1, 2)] * (qw - ix)[..., None]; out[wl] = mw[wl]
        top = np.zeros(face.shape, int); 
        for y in range(1, face.shape[0]): top[y] = np.where(face[y] & face[y - 1], top[y - 1] + 1, 0)
        dep = np.kron(top, np.ones((16, 16), int)) * 16 + (np.arange(Hh) % 16)[:, None]; col = np.random.default_rng(s + 5); run = np.kron(col.random(W // 2 + 1), np.ones(2))[:W]; hot = np.convolve(run, np.ones(5) / 5, 'same'); LN = np.clip((hot - .56) * 130, 0, 30); dr = wl & (dep < LN[None, :]); out[dr] = out[dr] * .3 + np.array(H(t['crack'][0] if th in ('sangre', 'magma', 'almas', 'reyes', 'lago') else t['pool'][1]), float) * .7
        res = Image.fromarray(np.clip(out, 0, 255).astype('uint8')); keep = Image.fromarray(((fl | wl) * 255).astype('uint8'))
        return n, res, keep
def suelos():
    from multiprocessing import Pool
    os.makedirs(BASE, exist_ok=True); P = places(); todo = {}
    for _, x0, y0, x1, y1, _t in P:
        for q in chunks(x0, y0, x1, y1):
            b = os.path.join(BASE, 'ground_%d_%d.png' % q)
            if not os.path.exists(b): shutil.copy2(os.path.join(GR, 'ground_%d_%d.png' % q), b)
            if q not in todo: todo[q] = Image.open(b).convert('RGB')
    with Pool(4) as pool:
        for n, res, keep in pool.imap_unordered(one, list(enumerate(P))):
            _, x0, y0, x1, y1, _t = P[n]
            for cx, cy in chunks(x0, y0, x1, y1): todo[(cx, cy)].paste(res, (-(cx * 32 - x0) * 16, -(cy * 32 - y0) * 16), keep)
    for q, im in todo.items(): im.save(os.path.join(GR, 'ground_%d_%d.png' % q))
    print('suelos', len(todo), 'trozos,', len(P), 'lugares')
if __name__ == '__main__':
    if 'suelos' in sys.argv or len(sys.argv) == 1: suelos()
    if 'adornos' in sys.argv or len(sys.argv) == 1: import guaridas_adornos; guaridas_adornos.main()
