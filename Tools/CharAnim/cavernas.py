"""The cave form of the Earth's monsters (user, 2026-12-25): what lives in the dark grows into something worse. Same method as the war form of the
demons (guerreros.py: the pack's own frames, dressed on top and followed through every attack), another idea: the deep has got into the body.
Darker hide, spines of crystal, bone or thorn along the back, longer horns, veins of light under the skin and eyes that leave a trail.
The colour is that of the lair where each one lives (Tools/GameGen/guaridas.py).

  python Tools/CharAnim/cavernas.py [--preview file.png] [Name ...]  -> Assets/Art/Characters/<Name>Cave"""
import colorsys, hashlib, json, math, os, re, sys
import numpy as np
from multiprocessing import Pool
from PIL import Image, ImageDraw
from guerreros import CH, I0, I1, I2, I3, Follow, cells, ink
H = lambda s: [tuple(int(x[i:i + 2], 16) for i in (0, 2, 4)) + (255,) for x in s.split()]
RED, ICE, VIO, GRN, EMB, TEA, GLD, TOX = map(H, ('5A0814 C01A2E FF4A50 FFD0C0', '1E4C8A 3A94D8 90DCFF F0FCFF', '3C1470 8038D0 C888FF F8E8FF', '145A30 2CA85A 7CF498 E8FFE8', '8A200C E8580E FFAC34 FFF4B8', '08505A 18A09C 5CF0D8 E8FFF8', '6E4410 C88C28 FFD458 FFF8D0', '2C5A10 5CB01C B4F43C F8FFC8'))
BONE = H('6E5C48 B8A688 EADFC4 FFFFFF')
# in the 40 px crop of the first idle frame: head (template), eyes, spines (root x, y, length, lean in degrees: 0 up, negative to the back), horns (x, y, side), hide (hue, how much of it, darkness), light
def F(head, eyes, spines, horns, hide, light, mat=None, veins=3, sh=(), jaw=None): return dict(head=head, eyes=eyes, spines=spines, horns=horns, hide=hide, fire=light, mat=mat or light, veins=veins, sh=sh, jaw=jaw)
CAVE = {
 'Werewolf':        F((17, 19, 26, 28), ((21, 24), (24, 24)), ((16, 26, 6, -40), (13, 28, 8, -48), (11, 31, 6, -62)), ((17, 20, -1), (24, 20, 1)), (95, .35, .62), GRN, BONE, 4),
 'WolfWarrior':     F((17, 21, 26, 30), ((21, 26), (24, 26)), ((16, 29, 6, -45), (14, 31, 7, -60), (18, 24, 5, -30)), ((18, 21, -1),), (100, .45, .62), GRN, BONE),
 'GoblinAxe':       F((11, 22, 20, 31), ((14, 26), (17, 26)), ((11, 29, 6, -50), (10, 32, 6, -68), (12, 25, 5, -40)), ((12, 22, -1), (17, 22, 1)), (28, .5, .62), GLD, None, 4),
 'GoblinShaman':    F((11, 18, 21, 29), ((14, 23), (18, 23)), ((10, 24, 6, -45), (8, 27, 7, -58), (9, 31, 6, -72)), (), (285, .6, .66), VIO, None, 4),
 'GoblinViking':    F((11, 18, 21, 29), ((14, 25), (17, 25)), ((10, 25, 6, -48), (8, 28, 7, -62)), ((10, 17, -1), (20, 17, 1)), (180, .55, .6), TEA, None, 3),
 'Orc':             F((11, 22, 20, 31), ((14, 26), (17, 26)), ((11, 29, 6, -50), (10, 32, 6, -68), (12, 25, 5, -40)), ((12, 22, -1), (17, 22, 1)), (8, .6, .6), RED, BONE, 4),
 'OrcBerserker':    F((11, 17, 21, 28), ((14, 23), (18, 23)), ((10, 24, 7, -45), (8, 27, 8, -58), (9, 31, 6, -72)), (), (358, .5, .62), RED, BONE, 5),
 'OrcFrost':        F((11, 18, 21, 29), ((14, 23), (17, 23)), ((10, 24, 8, -40), (8, 27, 9, -56), (13, 19, 6, -25)), ((10, 17, -1), (20, 17, 1)), (212, .6, .62), ICE, None, 4),
 'OrcCorsair':      F((11, 18, 21, 29), ((14, 23), (17, 23)), ((10, 24, 6, -45), (8, 27, 7, -58)), ((10, 17, -1), (20, 17, 1)), (186, .6, .62), TEA, None, 4),
 'Skeleton':        F((13, 21, 22, 30), ((17, 26), (20, 26)), ((13, 29, 7, -45), (12, 32, 6, -66), (14, 25, 5, -32)), ((13, 21, -1), (20, 21, 1)), (135, .3, .6), GRN, BONE, 3),
 'SkeletonWarrior': F((17, 18, 28, 29), ((21, 23), (24, 23)), ((16, 27, 7, -45), (15, 30, 7, -62)), ((17, 19, -1), (25, 19, 1)), (150, .35, .6), GRN, None, 4),
 'SkeletonSpear':   F((14, 18, 25, 29), ((17, 25), (21, 25)), ((14, 28, 7, -48), (13, 31, 7, -64)), ((14, 17, -1), (22, 17, 1)), (185, .4, .6), TEA, None, 4),
 'SkeletonAxe':     F((15, 17, 26, 28), ((19, 25), (22, 25)), ((15, 27, 6, -45), (13, 30, 6, -62)), ((16, 19, -1), (22, 19, 1)), (38, .5, .62), GLD, BONE, 4),
 'Reaper':          F((17, 9, 28, 20), ((21, 13), (24, 13)), ((16, 19, 7, -48), (15, 23, 8, -60), (15, 28, 7, -74)), (), (275, .5, .62), VIO, None, 5),
 'ScytheCultist':   F((16, 18, 27, 29), ((20, 24), (24, 24)), ((16, 23, 6, -45), (14, 28, 7, -62)), ((17, 17, -1), (25, 17, 1)), (352, .4, .6), RED, BONE, 4),
 'Bat':             F((20, 27, 29, 35), ((23, 31), (25, 31)), ((21, 29, 5, -30), (19, 31, 5, -55)), ((21, 28, -1), (25, 28, 1)), (350, .75, .72), RED, None, 5),
 'SlimeGreen':      F((13, 25, 29, 35), ((21, 30), (25, 30)), ((18, 27, 9, -14), (14, 29, 7, -34), (22, 26, 7, 8), (11, 32, 5, -50)), (), (176, .75, .66), TEA, None, 6),
 'EyeWatcher':      F((15, 23, 26, 35), ((20, 27),), ((17, 26, 6, -38), (16, 30, 6, -62), (22, 25, 5, 32)), ((17, 24, -1), (22, 24, 1)), (282, .7, .66), VIO, None, 4),
 'Tentacle':        F((13, 25, 29, 35), ((21, 30), (25, 30)), ((18, 27, 8, -12), (14, 29, 8, -36), (22, 26, 6, 12)), (), (196, .8, .6), TEA, H('8A2A4A D85070 FF9CA8 FFE8E0'), 6),
 'Maw':             F((15, 22, 28, 34), ((19, 24), (24, 23)), ((17, 24, 6, -35), (15, 28, 6, -62), (22, 22, 5, 4)), ((17, 23, -1), (24, 22, 1)), (350, .85, .66), RED, BONE, 5),
 'BloodMonster':    F((15, 20, 27, 32), ((19, 24), (22, 23)), ((16, 25, 7, -40), (13, 29, 8, -54), (11, 32, 6, -68)), ((17, 21, -1), (22, 20, 1)), (350, .7, .56), RED, BONE, 6),
 'BloodToxic':      F((15, 20, 27, 32), ((19, 24), (22, 23)), ((16, 25, 7, -40), (13, 29, 8, -54), (11, 32, 6, -68)), ((17, 21, -1), (22, 20, 1)), (84, .5, .56), TOX, None, 6),
 'Minotaur':        F((19, 17, 31, 27), ((23, 21), (26, 21)), ((18, 22, 7, -40), (15, 25, 8, -52), (13, 29, 7, -66)), (), (30, .5, .58), GLD, BONE, 5),
 'KnightFallen':    F((13, 18, 23, 28), ((16, 23), (20, 23)), ((13, 26, 7, -45), (12, 30, 7, -64)), ((14, 18, -1), (20, 18, 1)), (145, .55, .56), GRN, None, 4),
 'DarkSpearman':    F((15, 19, 25, 28), ((19, 23), (22, 23)), ((15, 27, 7, -45), (13, 30, 7, -62)), ((16, 19, -1), (22, 19, 1)), (274, .55, .62), VIO, None, 4),
 'FireSlug':        F((12, 25, 29, 35), ((18, 24), (25, 24)), ((15, 27, 7, -34), (20, 26, 8, -6), (12, 30, 6, -56)), (), (8, .75, .6), EMB, H('1C141E 34263A 6A4A50 FF9428'), 7),
 'FlameSkull':      F((15, 24, 27, 35), ((18, 30), (22, 30)), ((15, 28, 6, -52), (25, 28, 6, 52)), ((15, 26, -1), (23, 26, 1)), (14, .5, .6), EMB, H('1C141E 34263A 56425A FFAC34'), 4),
 'ShieldBrute':     F((15, 19, 26, 29), ((19, 23), (22, 23)), ((14, 27, 7, -46), (12, 30, 7, -64)), ((16, 19, -1), (22, 19, 1)), (190, .55, .6), TEA, None, 4),
}
def hide(im, w):
    """the body, darker and toned to the lair; blades and bones keep their shine but cold"""
    a = np.array(im).astype(float); m = a[..., 3] > 8; rgb = a[..., :3] / 255; v = rgb.max(2); s = np.where(v > 0, (v - rgb.min(2)) / np.maximum(v, 1e-6), 0); hue, part, dark = w['hide']; body = m & (v > .1)
    tint = np.array(colorsys.hsv_to_rgb(hue / 360, .62, 1)); bright = np.clip((v - .72) / .28, 0, 1)[..., None]; vv = (v ** 1.12)[..., None]
    t = rgb * (1 - part) + vv * tint * part; out = t * (dark + (1 - dark) * .75 * bright); a[..., :3] = np.where(body[..., None], np.clip(out, 0, 1) * 255, a[..., :3]); return Image.fromarray(a.astype('uint8'))
def spine(d, x, y, L, lean, c, glow, t):
    u = (math.sin(math.radians(lean)), -math.cos(math.radians(lean))); n = (-u[1], u[0])
    for i in range(L + 1):
        k = 1 - i / L; h = 1.5 * k + .1; X, Y = x + u[0] * i, y + u[1] * i
        for o in np.arange(-h, h + .1, .5): d.point((round(X + n[0] * o), round(Y + n[1] * o)), fill=c[0] if o > h * .35 else c[2] if o < -h * .35 else c[1])
    d.point((round(x + u[0] * L), round(y + u[1] * L)), fill=c[3] if (t // 2 + x) % 3 else glow[3])
def wear(im, w, c, dx, dy, t, found):
    ox, oy = c // 2 - 20 + dx, c - 48 + dy; f = w['fire']; body = hide(im, w); under = Image.new('RGBA', im.size)
    if not found: return body
    d = ImageDraw.Draw(under)
    for x, y, L, lean in w['spines']: spine(d, x + ox, y + oy, L, lean, w['mat'], f, t)
    out = Image.alpha_composite(ink(under), body); a = np.array(out); src = np.array(im)
    # veins of light: a broken line that climbs the body, always at the same place of it
    r = np.random.default_rng(int(hashlib.md5(str(w['head']).encode()).hexdigest()[:8], 16)); x0, y0 = w['head'][0] + ox, w['head'][1] + oy; span = w['head'][2] - w['head'][0]
    for i in range(w['veins']):
        x, y = x0 + int(r.integers(0, span)), y0 + int(r.integers(3, 14))
        for j in range(3):
            if 0 <= y < c and 0 <= x < c and src[y, x, 3] > 8 and src[y, x, :3].max() > 40: a[y, x] = f[2 if (t // 2 + i + j) % 4 else 1]
            x += int(r.integers(-1, 2)); y += 1
    out = Image.fromarray(a); top = Image.new('RGBA', im.size); d = ImageDraw.Draw(top); q = w['mat']
    for x, y, s in w['horns']: x += ox; y += oy; d.rectangle((min(x, x + s), y - 1, max(x, x + s), y), fill=q[1]); d.line((x + s * 2, y - 3, x + s * 2, y - 1), fill=q[1]); d.point((x + s, y - 2), fill=q[2]); d.line((x + s * 3, y - 5, x + s * 3, y - 3), fill=q[2]); d.point((x + s * 2, y - 6), fill=q[3])
    out = Image.alpha_composite(out, ink(top)); d = ImageDraw.Draw(out)
    for x, y in w['eyes']: d.point((x + ox, y + oy), fill=f[3]); d.point((x + ox, y + oy + 1), fill=f[1])
    ex, ey = w['eyes'][0]; k = (t // 2) % 2; d.point((ex + ox - 1, ey + oy), fill=f[2]); d.point((ex + ox - 2 - k, ey + oy - 1), fill=f[2]); d.point((ex + ox - 4 - k, ey + oy - 2 + k), fill=f[1]); return out
def make(kind):
    w = CAVE[kind]; man = json.load(open(os.path.join(CH, kind, kind + '_animations.json'), encoding='utf-8')); c = man['cell']; idle = [x for x in man['clips'] if x['name'] == 'Idle' and x['dir'] == 'Right'][0]; track = Follow(cells(os.path.join(CH, kind, idle['file']), c)[0], w['head'], c); out = {}; memo = {}
    for cl in man['clips']:
        if cl['dir'] != 'Right': continue
        fs = []; name = cl['name']
        for t, im in enumerate(cells(os.path.join(CH, kind, cl['file']), c)):
            b = im.tobytes()
            if b not in memo: memo[b] = track.at(im)
            e, dx, dy = memo[b]; fs.append(wear(im, w, c, dx, dy, t, e < 48 and not (name == 'Death' and (t > 3 or e > 40))))
        out[name] = fs
    return kind + 'Cave', man, c, out
def save(kind):
    key, man, c, out = make(kind); base = os.path.join(CH, key); os.makedirs(base, exist_ok=True); clips = []
    for cl in man['clips']:
        fs = out[cl['name']]; rel = cl['file'].replace(kind + '_', key + '_'); q = os.path.join(base, rel); os.makedirs(os.path.dirname(q), exist_ok=True); s = Image.new('RGBA', (c * len(fs), c))
        for i, f in enumerate(fs): s.paste(f.transpose(Image.FLIP_LEFT_RIGHT) if cl['dir'] == 'Left' else f, (i * c, 0))
        s.save(q); meta = open(os.path.join(CH, kind, cl['file'] + '.meta'), encoding='utf-8').read(); meta = re.sub(r'(?m)^guid: \w+', 'guid: ' + hashlib.md5(('cave/' + rel).encode()).hexdigest(), meta, count=1).replace(kind + '_', key + '_'); open(q + '.meta', 'w', encoding='utf-8', newline='\n').write(meta); clips.append(dict(cl, file=rel))
    json.dump(dict(man, character=key, source=str(man.get('source', '')) + ' + the deep (Tools/CharAnim/cavernas.py)', clips=clips), open(os.path.join(base, key + '_animations.json'), 'w', encoding='utf-8'), indent=1); return f'{key} {len(clips)}'
def shots(kind):
    key, man, c, out = make(kind); box = (c // 2 - 24, c - 52, c // 2 + 24, c - 4); at = [n for n in ('Attack', 'SpecialAttack') if n in out]; return kind, [im.crop(box) for im in [cells(os.path.join(CH, kind, 'Idle', kind + '_Idle_Right.png'), c)[0], out['Idle'][0]] + [out[n][len(out[n]) // 2] for n in at[:1]]]
if __name__ == '__main__':
    names = [x for x in sys.argv[1:] if x in CAVE] or list(CAVE)
    with Pool(5) as pool:
        if '--preview' in sys.argv:
            Z = 144; sh = Image.new('RGBA', (4 * (3 * Z + 12), 7 * Z), (58, 50, 62, 255)); d = ImageDraw.Draw(sh)
            for i, (k, ims) in enumerate(pool.map(shots, names)):
                for j, im in enumerate(ims): sh.alpha_composite(im.resize((Z, Z), 0), (i % 4 * (3 * Z + 12) + j * Z, i // 4 * Z))
                d.text((i % 4 * (3 * Z + 12) + 4, i // 4 * Z + 2), k, fill='yellow')
            sh.save(sys.argv[sys.argv.index('--preview') + 1])
        else: print(*pool.map(save, names, chunksize=1), sep='\n')
