"""The warrior form of the demons (user, 2026-12-25): every frame of the pack's own sheets (Nuevos sprites, pack 02) armed on top, so they keep
who they are: longer horns, spiked black-iron pauldrons, war paint of light in the eyes, a torn war cape and the weapon red hot.

  python Tools/CharAnim/guerreros.py [--preview] [Name ...]  -> Assets/Art/Characters/<Name>War

The head is followed frame by frame (template of the first idle frame), so the armour rides with the body through every attack. When the head
cannot be found (tumbling on the floor) only the colours of war stay. File names, cells, timing and events are those of the original."""
import colorsys, glob, hashlib, json, os, re, sys
import numpy as np
from PIL import Image, ImageDraw
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')); 
if not os.path.isdir(os.path.join(ROOT, 'Assets')): ROOT = 'G:/ERYNDOR_trabajo'
CH = os.path.join(ROOT, 'Assets', 'Art', 'Characters')
INK = (0, 0, 0, 255); I0, I1, I2, I3 = [(a, b, c, 255) for a, b, c in ((26, 22, 30), (52, 46, 58), (92, 84, 98), (148, 140, 150))]   # black iron
E0, E1, E2, E3 = [(a, b, c, 255) for a, b, c in ((150, 34, 20), (226, 84, 28), (255, 162, 52), (255, 236, 160))]                      # embers
V0, V1, V2, V3 = [(a, b, c, 255) for a, b, c in ((74, 24, 110), (142, 60, 200), (206, 128, 255), (244, 220, 255))]                    # violet fire
G0, G1, G2, G3 = [(a, b, c, 255) for a, b, c in ((30, 84, 30), (74, 160, 40), (160, 236, 70), (236, 255, 190))]                       # green fire
B0, B1, B2, B3 = [(a, b, c, 255) for a, b, c in ((24, 60, 130), (50, 128, 214), (120, 206, 255), (226, 248, 255))]                    # blue fire
EMB, VIO, GRE, BLU = (E0, E1, E2, E3), (V0, V1, V2, V3), (G0, G1, G2, G3), (B0, B1, B2, B3)
# every point in the 40 px crop of the first idle frame (origin: cell/2 - 20, cell - 48). horns: root and lean; sh: shoulders; eyes; cape: neck, width
WAR = {
 'ImpBlade':    dict(head=(17, 19, 27, 28), horns=((15, 16, -1), (25, 16, 1)), sh=((16, 27), (24, 28)), eyes=((21, 24), (24, 24)), cape=(18, 26, 5, 9), fire=EMB, skin=(352, .95, .78)),
 'ImpTrident':  dict(head=(20, 18, 29, 26), horns=((19, 15, -1), (27, 15, 1)), sh=((18, 26), (26, 27)), eyes=((23, 23), (26, 23)), cape=None, fire=EMB, skin=(340, .9, .8)),
 'ImpCrossbow': dict(head=(19, 20, 27, 28), horns=((22, 18, -1), (26, 18, 1)), sh=((16, 28), (25, 28)), eyes=((21, 25), (24, 25)), cape=(18, 27, 5, 7), fire=GRE, skin=(352, .8, .72)),
 'Demon':       dict(head=(18, 18, 26, 28), horns=((15, 15, -1), (26, 15, 1)), sh=((16, 27), (25, 27)), eyes=((21, 25), (24, 25)), cape=(18, 27, 5, 8), fire=VIO, skin=None),
 'DemonAxe':    dict(head=(17, 17, 25, 25), horns=((14, 13, -1), (22, 13, 1)), sh=((14, 24), (24, 25)), eyes=((20, 22), (23, 22)), cape=(18, 24, 7, 11), fire=EMB, skin=(350, .95, .74)),
 'DemonQueen':  dict(head=(17, 15, 25, 24), horns=((17, 14, -1), (27, 14, 1)), sh=((18, 24), (25, 24)), eyes=((21, 21), (23, 21)), cape=None, fire=BLU, skin=None),
 'DemonGreat':  dict(head=(20, 17, 28, 26), horns=((20, 13, -1), (28, 13, 1)), sh=((18, 26), (29, 27)), eyes=((23, 23), (26, 23)), cape=None, fire=EMB, skin=(346, .95, .74)),
 'HellWarlock': dict(head=(16, 18, 25, 28), horns=((16, 13, -1), (21, 13, 1)), sh=((14, 26), (23, 27)), eyes=((19, 24), (22, 24)), cape=(17, 25, 6, 9), fire=GRE, skin=None),
}
def cells(path, c): im = Image.open(path).convert('RGBA'); return [im.crop((i * c, 0, (i + 1) * c, c)) for i in range(im.width // c)]
class Follow:
    def __init__(s, idle, head, c):
        a = np.array(idle).astype(int); s.x, s.y = head[0] + c // 2 - 20, head[1] + c - 48; t = a[s.y:head[3] + c - 48, s.x:head[2] + c // 2 - 20]; s.t = np.where(t[..., 3:] > 8, t[..., :3], -90); s.h, s.w = t.shape[:2]
    def at(s, im):
        a = np.pad(np.array(im).astype(int), ((16, 16), (16, 16), (0, 0))); q = np.where(a[..., 3:] > 8, a[..., :3], -90); best = (999, 0, 0)
        for dy in range(-14, 15):
            for dx in range(-18, 19):
                y, x = s.y + 16 + dy, s.x + 16 + dx
                if y < 0 or x < 0 or y + s.h > a.shape[0] or x + s.w > a.shape[1]: continue
                e = np.abs(q[y:y + s.h, x:x + s.w] - s.t).mean()
                if e < best[0]: best = (e, dx, dy)
        return best
def ink(im):
    a = np.array(im); m = a[..., 3] > 0; o = np.zeros_like(m); o[1:] |= m[:-1]; o[:-1] |= m[1:]; o[:, 1:] |= m[:, :-1]; o[:, :-1] |= m[:, 1:]; a[o & ~m] = INK; return Image.fromarray(a)
def colours(im, w, hit=False):
    """the skin darker, the grey metal as iron with a hot edge"""
    q = im.load(); f = w['fire']; W, H = im.size
    src = im.copy().load()
    for y in range(H):
        for x in range(W):
            r, g, b, a = src[x, y]
            if a < 8 or max(r, g, b) < 18: continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255); deg = h * 360
            if w['skin'] and s > .4 and (deg > 335 or deg < 14): t, sm, vm = w['skin']; q[x, y] = tuple(round(k * 255) for k in colorsys.hsv_to_rgb(((deg + 360 if deg < 90 else deg) * .5 + (t + 0) * .5) % 360 / 360, min(1, s * 1.12), v * vm)) + (a,)
            elif hit and s < .2 and v > .72: n = sum(0 <= x + a < W and 0 <= y + b < H and src[x + a, y + b][3] > 8 and max(src[x + a, y + b][:3]) > 170 for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))); q[x, y] = f[1 if n < 3 else 2 if n < 4 else 3]
            elif s < .26 and v > .3 and y > H - 30:      # blades, chain and buckles
                edge = y + 1 < H and max(src[x, y + 1][:3]) < 18 or x + 1 < W and max(src[x + 1, y][:3]) < 18
                q[x, y] = f[2] if edge and v > .5 else tuple(round(k * .72) for k in (r, g, b)) + (a,)
    return im
def arm(im, w, c, dx, dy, t, found, hit=False):
    ox, oy = c // 2 - 20 + dx, c - 48 + dy; f = w['fire']; body = colours(im.copy(), w, hit); under = Image.new('RGBA', im.size); d = ImageDraw.Draw(under); foot = c - 13
    if found and w['cape']:
        x, y, half, L = w['cape']; x += ox; y += oy; y1 = min(foot + 1, y + L); sway = (0, 1, 1, 0, -1, -1)[t % 6]
        for i, yy in enumerate(range(y, y1 + 1)):
            k = i / max(1, y1 - y); l = round(x - half - k * 4 + sway * k); r = round(x + half * .4)
            for xx in range(l, r + 1):
                if i >= y1 - y - 2 and (xx + t // 2) % 3 == 0: continue             # torn hem
                d.point((xx, yy), fill=f[0] if (xx - l) > 1 and k < .8 else tuple(round(v * .62) for v in f[0][:3]) + (255,))
            d.point((l, yy), fill=f[1])
        under = ink(under)
    out = Image.alpha_composite(under, body)
    if not found: return out
    top = Image.new('RGBA', im.size); d = ImageDraw.Draw(top)
    for x, y, s in w['horns']:                       # the horn goes on, thinner, to a burning tip
        x += ox; y += oy                         # a bull's horn: out, up and back in
        d.rectangle((min(x, x + s), y, max(x, x + s), y + 1), fill=I1); d.line((x + s, y - 1, x + s * 3, y - 1), fill=I2); d.line((x + s, y, x + s * 3, y), fill=I1); d.line((x + s * 4, y - 3, x + s * 4, y - 1), fill=I2); d.point((x + s * 3, y - 2), fill=I3); d.point((x + s * 4, y - 4), fill=f[1]); d.point((x + s * 3, y - 5), fill=f[2])
    for i, (x, y) in enumerate(w['sh']):             # pauldron with two spikes
        x += ox; y += oy; s = -1 if i == 0 else 1; a, b = (x - 2, x) if s < 0 else (x, x + 2); d.rectangle((a, y - 1, b, y + 1), fill=I1); d.line((a, y - 1, b, y - 1), fill=I2); d.point((x, y - 1), fill=I3)
        d.line((a, y + 1, b, y + 1), fill=f[1]); d.point((x + s * 2, y - 2), fill=I2); d.point((x + s * 3, y - 3), fill=I3)
    out = Image.alpha_composite(out, ink(top)); d = ImageDraw.Draw(out)
    for x, y in w['eyes']: d.point((x + ox, y + oy), fill=f[3])
    ex, ey = w['eyes'][0]; k = (t // 2) % 2; d.point((ex + ox - 1, ey + oy), fill=f[2]); d.point((ex + ox - 2 - k, ey + oy - 1), fill=f[1])
    return out
def make(kind):
    w = WAR[kind]; man = json.load(open(os.path.join(CH, kind, kind + '_animations.json'), encoding='utf-8')); c = man['cell']; key = kind + 'War'; track = Follow(cells(os.path.join(CH, kind, 'Idle', kind + '_Idle_Right.png'), c)[0], w['head'], c); out = {}; memo = {}
    for cl in man['clips']:
        if cl['dir'] != 'Right': continue
        fs = []; last = None; name = cl['name']
        for t, im in enumerate(cells(os.path.join(CH, kind, cl['file']), c)):
            b = im.tobytes()
            if b not in memo: memo[b] = track.at(im)
            e, dx, dy = memo[b]; ok = e < 45 and not (name == 'Death' and (t > 3 or e > 38))
            fs.append(arm(im, w, c, dx, dy, t, ok, 'Attack' in name or name == 'CastSpell'))
        out[cl['name']] = (cl, fs)
    return key, man, c, out
def save(kind):
    key, man, c, out = make(kind); base = os.path.join(CH, key); os.makedirs(base, exist_ok=True); clips = []
    for cl in man['clips']:
        fs = out[cl['name']][1]; rel = cl['file'].replace(kind + '_', key + '_'); p = os.path.join(base, rel); os.makedirs(os.path.dirname(p), exist_ok=True); s = Image.new('RGBA', (c * len(fs), c))
        for i, f in enumerate(fs): s.paste(f.transpose(Image.FLIP_LEFT_RIGHT) if cl['dir'] == 'Left' else f, (i * c, 0))
        s.save(p); meta = open(os.path.join(CH, kind, cl['file'] + '.meta'), encoding='utf-8').read()          # same slicing and pivot, its own identity
        meta = re.sub(r'(?m)^guid: \w+', 'guid: ' + hashlib.md5(('war/' + rel).encode()).hexdigest(), meta, count=1).replace(kind + '_', key + '_'); open(p + '.meta', 'w', encoding='utf-8', newline='\n').write(meta); clips.append(dict(cl, file=rel))
    json.dump(dict(man, character=key, source=man['source'] + ' + armour of Tools/CharAnim/guerreros.py', clips=clips), open(os.path.join(base, key + '_animations.json'), 'w', encoding='utf-8'), indent=1); print(key, len(clips), 'hojas')
def preview(path, kinds, z=9):
    names = ('Idle', 'PrepareAttack', 'Attack', 'SpecialAttack', 'Death'); S = 48; sheet = Image.new('RGBA', ((len(names) + 1) * S * z // 2, len(kinds) * S * z // 2), (94, 48, 57, 255)); z2 = z / 2
    for r, k in enumerate(kinds):
        key, man, c, out = make(k); box = (c // 2 - 24, c - 52, c // 2 + 24, c - 4)
        ims = [cells(os.path.join(CH, k, 'Idle', k + '_Idle_Right.png'), c)[0]] + [out[n][1][len(out[n][1]) // 2 if n != 'Idle' else 0] for n in names]
        for i, im in enumerate(ims): sheet.alpha_composite(im.crop(box).resize((int(S * z2),) * 2, 0), (int(i * S * z2), int(r * S * z2)))
    sheet.save(path)
if __name__ == '__main__':
    a = [x for x in sys.argv[1:] if not x.startswith('-') and x in WAR] or list(WAR)
    if '--preview' in sys.argv: preview(sys.argv[-1], a)
    else: [save(k) for k in a]
