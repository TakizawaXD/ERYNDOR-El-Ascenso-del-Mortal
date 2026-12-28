"""Las fortalezas del mundo (v2.0), en la piedra de cada bioma.

  python Tools/ArtGen2/keeps.py  ->  Assets/Game/Resources/Keeps/<bioma>_<pieza>.png  y las piezas comunes de los retos

wall 32x56 muralla  | low 32x32 muro bajo de los pasadizos | side 32x32 muro norte-sur visto desde arriba
tower 48x96 torre almenada | post 28x46 torreta del final de un muro | gate 128x112 puerta | gate2 192x124 puerta interior
keep 160x176 torre del homenaje | floor 64x64 losas | tent 44x40 tienda | bars_anim_36x44 rastrillo (cerrado -> alzado)
"""
import os, sys
import numpy as np
from PIL import Image
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Game', 'Resources', 'Keeps')
def hx(s): return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), 255)
# bioma: rampa de piedra (oscuro -> claro), tejado (oscuro, medio, claro), estandarte, luz de ventana, remate
B = {
    'a': (['1e2026', '34373f', '4f535c', '686d77', '888e98', 'b0b6bd'], ['4a1a1e', '7a2a2c', 'a84440'], 'a83030', 'ffb84a', 'moss'),
    'b': (['1a221e', '2c3a32', '435448', '5a6e5c', '7a8f78', 'a4b89c'], ['1e3a26', '2f5a36', '4c8048'], '3f8a44', 'ffd060', 'moss'),
    'c': (['2e2a2c', '4c4644', '6e665e', '8e857a', 'b0a696', 'd6ccb8'], ['2a4a5c', '3c6c80', '62a0b0'], 'c8a040', '7ff0ff', 'rune'),
    'd': (['1a1422', '2c2236', '43354e', '5a4866', '786486', 'a08cae'], ['3a0e1c', '641a2c', '922c40'], '8a1838', 'ff5a5a', 'none'),
    'e': (['26303e', '3e4c60', '5c6e86', '7e92aa', 'a6b8cc', 'd4e2ee'], ['24406a', '386296', '6494c4'], '3a6ab0', '9fe0ff', 'snow'),
    'f': (['3a2a1e', '5e4630', '886846', 'ac8860', 'ceac80', 'ecd2a6'], ['6a3418', '9a5224', 'c87c3a'], 'c88a28', 'ffd070', 'sand'),
    'g': (['140e10', '261a1c', '3c2a2a', '543c3a', '725450', '987872'], ['3a1008', '6e1e0c', 'b03c14'], 'd05018', 'ff7a20', 'lava'),
    'h': (['12101e', '201c32', '342e4a', '4a4262', '665c80', '8e84a6'], ['2c1448', '4a2474', '7440a4'], '7a3ab8', 'c880ff', 'rune'),
    'i': (['22242e', '3a3e4c', '585e70', '787f92', '9ca3b4', 'c8ced8'], ['1e2c50', '30467a', '4e6aa6'], 'b89838', 'ffd878', 'moss'),
    'j': (['14262a', '233c42', '38585e', '50767a', '729a9a', 'a0c2bc'], ['143c44', '205c62', '38868a'], '2a8a8a', '7fffd8', 'moss'),
}

S = []; ROOF = []; FLAG = []; WIN = (0, 0, 0, 255); TOUCH = 'none'
GOLD, BONE, DARK = hx('e0a030'), [hx('8a7c62'), hx('d8ccaa'), hx('f6efd6')], (10, 8, 14, 255)
IRON = [hx('3a3c48'), hx('747886'), hx('aeb4c2')]


def ramp(b):
    global S, ROOF, FLAG, WIN, TOUCH
    st, roof, flag, win, TOUCH = B[b]
    S = [hx(c) for c in st]; ROOF = [hx(c) for c in roof]; WIN = hx(win); f = hx(flag)
    FLAG = [tuple(min(255, int(v * k)) for v in f[:3]) + (255,) for k in (.6, .95, 1.25)]


def new(w, h): return np.zeros((h, w, 4), np.uint8)
def rect(a, x0, y0, x1, y1, c): a[max(0, y0):max(0, y1), max(0, x0):max(0, x1)] = c


def stone(a, x0, y0, x1, y1, seed=1, round_=False, lift=0):
    """sillares de 6 px por hilada; en las torres la luz gira con el cilindro"""
    r = np.random.default_rng(seed); w = x1 - x0; y = y0; k = 0
    while y < y1:
        x = x0 - int(r.integers(0, 8))
        while x < x1:
            bw = int(r.integers(8, 14)); tone = int(r.integers(0, 5) == 0) - int(r.integers(0, 4) == 0)
            for yy in range(y, min(y + 6, y1)):
                for xx in range(max(x, x0), min(x + bw, x1)):
                    u = (xx - x0) / max(1, w - 1)
                    l = (3.6 if u < .1 else 4.1 if u < .32 else 3.4 if u < .58 else 2.5 if u < .82 else 1.6) if round_ else 2.6
                    if yy == y + 5 or xx == x + bw - 1: l -= 1.5
                    elif yy == y: l += .8
                    a[yy, xx] = S[int(np.clip(round(l + tone * .6 + lift), 0, 5))]
            x += bw
        y += 6; k += 1


def merlons(a, x0, x1, y, h=9, step=12, wd=7, back=False):
    for x in range(x0, x1, step):
        e = min(x + wd, x1); rect(a, x, y, e, y + h, S[1 if back else 3]); rect(a, x, y, e, y + 2, S[3 if back else 5]); rect(a, e - 1, y + 2, e, y + h, S[1])


def window(a, x, y, h=11):
    rect(a, x - 1, y, x + 6, y + h + 1, S[0]); rect(a, x, y - 1, x + 5, y, S[0]); rect(a, x, y, x + 5, y + h, WIN)
    dk = tuple(int(v * .68) for v in WIN[:3]) + (255,); a[y + h * 2 // 3:y + h, x:x + 5] = dk; a[y:y + h, x + 2] = S[0]


def banner(a, x, y, w, h):
    rect(a, x - 2, y - 2, x + w + 2, y, GOLD)
    for j in range(h):
        cut = max(0, j - (h - w // 2))
        for i in range(cut, w - cut): a[y + j, x + i] = FLAG[2] if i < w // 4 else FLAG[0] if i >= w * 2 // 3 else FLAG[1]
    m, n = x + w // 2, y + h // 2 - 2
    for dy in range(-3, 4):
        for dx in range(-2, 2):
            if abs(dx + .5) + abs(dy) * .6 < 2.4: a[n + dy, m + dx] = BONE[2] if abs(dy) > 1 or dx in (-2, 1) else FLAG[0]


def cone(a, cx, top, base, half):
    rect(a, cx, top - 8, cx + 2, top + 2, S[4]); a[top - 8:top, cx + 1] = S[2]
    for y in range(top, base):
        w = max(1, half * (y - top + 1) / (base - top))
        for x in range(int(cx - w), int(cx + w) + 1):
            u = (x - cx) / (w + .01); l = 2 if u < -.3 else 1 if u < .35 else 0
            if (y - top) % 6 == 5: l = max(0, l - 1)
            elif (x + (y - top) // 6 * 4) % 8 == 0: l = max(0, l - 1)
            if 0 <= x < a.shape[1]: a[y, x] = ROOF[l]
    rect(a, cx - half, base, cx + half + 1, base + 2, ROOF[0]); rect(a, cx - half + 1, base + 2, cx + half, base + 4, S[1])


def drum(a, x0, y0, x1, y1, seed):
    """torre redonda: el pie es curvo"""
    stone(a, x0, y0, x1, y1, seed, True); w = x1 - x0
    for i in range(4): a[y1 - 1 - i, x0:x0 + (4 - i) * 2] = 0; a[y1 - 1 - i, x1 - (4 - i) * 2:x1] = 0


def crown(a, x0, y, x1):
    """corona de la torre: el borde de atras, el hueco oscuro y las almenas de delante"""
    w = x1 - x0; rect(a, x0 + 1, y + 2, x1 - 1, y + 9, S[1]); merlons(a, x0 + 2, x1 - 1, y, 5, 10, 6, True)
    rect(a, x0 + 3, y + 5, x1 - 3, y + 9, S[0])
    for x in (x0, x1 - 6): rect(a, x, y + 2, x + 6, y + 10, S[4]); rect(a, x, y + 2, x + 6, y + 4, S[5])
    m = (x0 + x1) // 2; q = w // 4
    for x in (m - q - 3, m - 3, m + q - 3): d = 2 if x == m - 3 else 0; rect(a, x, y + 6 + d, x + 6, y + 12 + d, S[4]); rect(a, x, y + 6 + d, x + 6, y + 8 + d, S[5])
    rect(a, x0, y + 9, x1, y + 14, S[3]); rect(a, x0, y + 9, x0 + w // 2, y + 11, S[5]); rect(a, x1 - w // 4, y + 9, x1, y + 14, S[2]); rect(a, x0 + 2, y + 14, x1 - 2, y + 17, S[1])


def skull(a, cx, y, k=1):
    p = ['..#####..', '.#######.', '#########', '##oo#oo##', '##oo#oo##', '.###o###.', '..#####..', '..#o#o#..'] if k else ['.####.', '######', '#o##o#', '.####.', '.#oo#.']
    for j, r in enumerate(p):
        for i, c in enumerate(r):
            if c != '.': a[y + j, cx - len(r) // 2 + i] = DARK if c == 'o' else BONE[2] if j < 3 and i < len(r) * .6 else BONE[1]


def finish(a, seed, ground=False):
    r = np.random.default_rng(seed); H, W = a.shape[:2]
    st = np.zeros((H, W), bool)
    for c in S: st |= (a == np.array(c, np.uint8)).all(-1)
    if TOUCH == 'snow':
        for x in range(W):
            last = -99
            for y in np.where(a[:, x, 3] > 0)[0]:
                if (y == 0 or a[y - 1, x, 3] == 0) and y - last > 8 and y < H - 8:
                    d = 2 + int((np.sin(x * .7) + 1) * 1.2); a[y:y + d, x] = (238, 246, 255, 255); a[y + d - 1, x] = (190, 212, 236, 255); last = y
    for _ in range(W * H // 700):
        x, y = int(r.integers(3, max(4, W - 3))), int(r.integers(H // 3, max(H // 3 + 1, H - 3)))
        if not st[y, x]: continue
        if TOUCH == 'moss':
            for k in range(int(r.integers(2, 6))):
                for dx in (0, 1):
                    if y + k < H and x + dx < W and st[y + k, x + dx]: a[y + k, x + dx] = [hx('3e6a3a'), hx('5a8a46'), hx('2f5230')][int(r.integers(0, 3))]
        elif TOUCH == 'lava' and r.random() < .45:
            for k in range(int(r.integers(5, 12))):
                if y + k < H and 0 <= x < W and st[y + k, x]: a[y + k, x] = (255, min(255, 110 + 12 * k), 30, 255)
                x += int(r.integers(-1, 2))
        elif TOUCH == 'rune' and r.random() < .3 and x < W - 4 and y < H - 6:
            for dx, dy in ((1, 0), (0, 1), (2, 1), (1, 2), (1, 3), (0, 4), (2, 4)):
                if st[y + dy, x + dx]: a[y + dy, x + dx] = WIN
        elif TOUCH == 'sand' and y > H * .75: a[y, x:x + 4] = (232, 200, 140, 255)
    if not ground:                                                                    # contorno
        o = a[..., 3] > 0; n = np.zeros_like(o); n[1:] |= o[:-1]; n[:-1] |= o[1:]; n[:, 1:] |= o[:, :-1]; n[:, :-1] |= o[:, 1:]
        a[n & ~o] = tuple(int(v * .55) for v in S[0][:3]) + (255,)
    return a


def flat(a, seed):
    """piezas que se repiten a los lados: sin contorno lateral"""
    b = finish(a, seed, True); return b


def wall(b):
    a = new(32, 56); rect(a, 0, 0, 32, 2, S[5]); rect(a, 0, 2, 32, 4, S[3]); rect(a, 0, 4, 32, 18, S[1]); merlons(a, 2, 32, 8, 10, 16, 10)
    rect(a, 0, 17, 32, 19, S[5]); rect(a, 0, 19, 32, 21, S[3]); stone(a, 0, 21, 32, 54, 5); rect(a, 0, 21, 32, 24, S[1])
    rect(a, 15, 30, 17, 41, DARK); rect(a, 13, 34, 19, 36, DARK); rect(a, 0, 52, 32, 54, S[1]); rect(a, 0, 54, 32, 56, S[0]); return flat(a, 3)


def low(b):
    a = new(32, 32); rect(a, 0, 0, 32, 2, S[4]); rect(a, 0, 2, 32, 11, S[1]); merlons(a, 1, 32, 2, 8, 8, 5); rect(a, 0, 10, 32, 12, S[5])
    stone(a, 0, 12, 32, 30, 9); rect(a, 0, 12, 32, 14, S[1]); rect(a, 0, 30, 32, 32, S[0]); return flat(a, 4)


def side(b):
    a = new(32, 32); stone(a, 3, 0, 29, 32, 12, False, -.4)
    for y in range(0, 32, 11):
        for x, w in ((2, 7), (23, 7)): rect(a, x, y + 1, x + w, y + 8, S[3]); rect(a, x, y + 1, x + w, y + 3, S[5]); rect(a, x, y + 8, x + w, y + 11, S[1])
    a[:, 2] = np.where(a[:, 2, 3:] > 0, a[:, 2], S[0]); a[:, 29] = S[0]; return flat(a, 6)


def tower(b):
    a = new(48, 96); drum(a, 3, 12, 45, 94, 7); crown(a, 1, 1, 47); banner(a, 18, 32, 12, 30); window(a, 9, 36, 9); window(a, 34, 36, 9); return finish(a, 11)


def post(b): a = new(28, 46); drum(a, 4, 10, 24, 44, 8); crown(a, 1, 1, 27); skull(a, 14, 24, 0); return finish(a, 12)


def arch(a, cx, spring, foot, r=18, bars=True):
    for y in range(spring - r - 5, foot):
        for x in range(cx - r - 5, cx + r + 5):
            d = np.hypot(x + .5 - cx, y - spring) if y < spring else abs(x + .5 - cx)
            if d < r + 4: a[y, x] = S[4] if (y // 5 + x // 6) % 2 else S[3]
            if d < r: a[y, x] = DARK if y < spring + 8 else (0, 0, 0, 0)
    if not bars: return
    for x in range(cx - r + 3, cx + r - 1, 6):
        for y in range(spring - r, spring + 13):
            if np.hypot(x - cx, y - spring) < r or y >= spring: rect(a, x, y, x + 2, y + 1, IRON[1])
        rect(a, x - 1, spring + 9, x + 3, spring + 11, IRON[2]); rect(a, x, spring + 11, x + 2, spring + 14, IRON[2])
    rect(a, cx - r + 1, spring - 2, cx + r - 1, spring, IRON[1])


def gatehouse(a, x, y):
    stone(a, x + 32, y + 36, x + 96, y + 110, 21); rect(a, x + 32, y + 33, x + 96, y + 36, S[5]); rect(a, x + 32, y + 36, x + 96, y + 39, S[1]); merlons(a, x + 38, x + 94, y + 24, 9, 14, 8)
    for q in (0, 86): drum(a, x + 3 + q, y + 34, x + 39 + q, y + 110, 23 + q); cone(a, x + 21 + q, y + 9, y + 31, 20); window(a, x + 18 + q, y + 46, 12); banner(a, x + 15 + q, y + 68, 12, 28)
    arch(a, x + 64, y + 75, y + 112); skull(a, x + 64, y + 41)


def gate(b): a = new(128, 112); gatehouse(a, 0, 0); return finish(a, 31)


def gate2(b):
    a = new(192, 124); gatehouse(a, 32, 11)
    for x in (4, 146): drum(a, x, 36, x + 42, 122, 40 + x); crown(a, x - 2, 25, x + 44); banner(a, x + 15, 56, 12, 30); window(a, x + 5, 60, 9); window(a, x + 32, 60, 9)
    return finish(a, 32)


def bars(b):
    a = new(36 * 4, 44)
    for f in range(4):
        up = f * 13; o = f * 36
        for x in range(3, 34, 6):
            rect(a, o + x, 0, o + x + 2, 38 - up, IRON[1]); a[0:max(0, 38 - up), o + x + 1] = IRON[0]
            if up < 38: rect(a, o + x - 1, 38 - up, o + x + 3, 40 - up, IRON[2]); rect(a, o + x, 40 - up, o + x + 2, 43 - up, IRON[2])
        for y in (6, 18, 30):
            if y - up > 0: rect(a, o + 1, y - up, o + 35, y - up + 2, IRON[1]); rect(a, o + 1, y - up, o + 35, y - up + 1, IRON[2])
    return a


def keep(b):
    a = new(160, 176); c = 80
    drum(a, 57, 46, 103, 100, 41); cone(a, c, 10, 42, 26); window(a, c - 9, 58, 13); window(a, c + 4, 58, 13)
    stone(a, 32, 82, 128, 172, 43); merlons(a, 38, 126, 80, 11, 14, 8); rect(a, 32, 91, 128, 94, S[5]); rect(a, 32, 94, 128, 97, S[1])
    for x in (44, 110): stone(a, x, 98, x + 7, 172, x, True, .6); rect(a, x - 1, 96, x + 8, 98, S[5])
    for x in (3, 121): drum(a, x, 70, x + 36, 174, 50 + x); cone(a, x + 18, 36, 70, 20); window(a, x + 16, 90, 13); window(a, x + 16, 122, 13)
    window(a, 61, 102, 14); window(a, 94, 102, 14)
    for y in range(-8, 9):
        for x in range(-8, 9):
            d = np.hypot(x, y)
            if d < 8.4: a[109 + y, c + x] = S[0] if d > 7 or x == 0 or y == 0 or abs(x) == abs(y) and d > 2 else WIN
    banner(a, 51, 122, 9, 32); banner(a, 100, 122, 9, 32); arch(a, c, 144, 172, 14, False)
    for y in range(140, 172):
        for x in range(c - 14, c + 14): a[y, x] = DARK
    warm = [tuple(int(v * k) for v in WIN[:3]) + (255,) for k in (.34, .55)]
    rect(a, c - 8, 150, c + 9, 172, warm[0]); rect(a, c - 4, 158, c + 5, 172, warm[1])
    for k in range(2): rect(a, c - 23 - k * 4, 170 + k * 3, c + 23 + k * 4, 171 + k * 3, S[5]); rect(a, c - 23 - k * 4, 171 + k * 3, c + 23 + k * 4, 173 + k * 3, S[2])
    return finish(a, 61)


def floor(b):
    a = new(64, 64); r = np.random.default_rng(5); D = [tuple(int(v * k) for v in S[i][:3]) + (255,) for i, k in ((1, .9), (2, .82), (2, .9), (2, .98))]
    for j in range(8):
        off = (j % 2) * 8
        for i in range(4):
            t = D[int(r.integers(1, 4))]
            for y in range(8):
                for x in range(16): a[j * 8 + y, (i * 16 + off + x) % 64] = D[0] if y == 7 or x == 15 else t
    for _ in range(26): a[int(r.integers(0, 64)), int(r.integers(0, 64))] = D[0]
    return a


def tent(b):
    a = new(44, 40); rect(a, 21, 0, 23, 6, hx('8a5a30'))
    for y in range(4, 38):
        w = 1 + (y - 4) * 19 / 33
        for x in range(int(22 - w), int(22 + w) + 1):
            u = (x - 22) / w; a[y, x] = FLAG[2] if u < -.55 else FLAG[1] if u < .3 else FLAG[0]
            if y > 13 and abs(x - 22) < (y - 13) * .26: a[y, x] = DARK
        if y > 6: a[y, int(22 - w)] = GOLD
    return finish(a, 1)


def props():
    """piezas comunes: brasero, runas, raices, cristal, valvula, cuerno, barricada, jaula, estaca, marea"""
    P = {}; ramp('a'); global TOUCH; TOUCH = 'none'
    def bowl(a, o):
        for x, y in ((5, 25), (12, 25), (8, 26)): rect(a, o + x, y - 4, o + x + 2, y + 4, IRON[0])
        for y in range(16, 23): w = 8 - (y - 16) * .7; rect(a, int(o + 10 - w), y, int(o + 10 + w), y + 1, IRON[1] if y < 18 else IRON[0])
        rect(a, o + 2, 16, o + 17, 17, IRON[2])
    a = new(20, 32); bowl(a, 0); P['brazier_off'] = finish(a, 1)
    a = new(80, 32)
    for f in range(4):
        o = f * 20; bowl(a, o)
        for x in range(4, 16):
            h = 5 + 9 * np.exp(-((x - 10 - np.sin(f * 1.6) * 1.5) / 3.2) ** 2) + (x * 3 + f * 5) % 4
            for y in range(int(17 - h), 17): k = (17 - y) / h; a[max(0, y), o + x] = hx('fff2a8') if k < .35 and abs(x - 10) < 3 else hx('ffb838') if k < .7 else hx('f0641c')
    P['brazier_anim_20x32'] = a
    a = new(48, 18)
    for f in range(2):
        for y in range(18):
            for x in range(24):
                d = np.hypot((x - 11.5) / 11.5, (y - 8.5) / 8)
                if d < 1: a[y, f * 24 + x] = S[1] if d > .86 else S[3] if d > .72 else S[2]
        for x, y in ((11, 4), (12, 4), (11, 12), (12, 12), (8, 8), (15, 8), (9, 7), (14, 7), (9, 9), (14, 9), (10, 6), (13, 6), (10, 10), (13, 10), (11, 8), (12, 8)): a[y, f * 24 + x] = hx('7ff4ff') if f else S[0]
    P['rune_anim_24x18'] = a
    a = new(36, 32); r = np.random.default_rng(4)
    for k in range(11):
        x, y = 18., 30.; dx = (k - 5) * .42
        for t in range(26):
            c = [hx('3a2418'), hx('5c3a22'), hx('7e5230')][min(2, k % 3)]; w = 3 if t < 9 else 2 if t < 17 else 1
            X, Y = int(x), int(y)
            if 0 <= Y < 32: a[Y, max(0, X):min(36, X + w)] = c
            x += dx * (.4 + t * .035) + np.sin(t * .6 + k) * .6; y -= 1.15 - abs(dx) * .32 - t * .012
            x = min(33, max(1, x))
            if t % 8 == 7 and 1 <= Y < 32: a[Y - 1, max(0, X)] = hx('8ad04a')
    P['root'] = finish(a, 2)
    a = new(20, 38)
    for y in range(34):
        w = 1 + y * .7 if y < 11 else 8 - max(0, y - 25) * .75
        for x in range(int(10 - w), int(10 + w) + 1): u = (x - 10) / (w + .1); a[y, min(19, x)] = hx('f0d0ff') if u < -.45 else hx('b860f0') if u < .25 else hx('6a2ca8')
    rect(a, 3, 33, 17, 36, S[2]); rect(a, 2, 36, 18, 38, S[1]); P['crystal'] = finish(a, 3)
    a = new(48, 28)
    for f in range(2):
        o = f * 24; rect(a, o + 9, 16, o + 15, 27, IRON[0]); rect(a, o + 6, 25, o + 18, 28, S[2])
        for y in range(20):
            for x in range(24):
                d = np.hypot(x - 11.5, y - 9.5); g = (np.arctan2(y - 9.5, x - 11.5) + (np.pi / 4 if f else 0)) % (np.pi / 2)
                if 6.5 < d < 9.4: a[y, o + x] = hx('58c878') if f else hx('d84838') if y > 7 else hx('ff8468')
                elif d < 2.2 or d < 7 and min(g, np.pi / 2 - g) * d < 1.1: a[y, o + x] = IRON[2]
    P['valve_anim_24x28'] = a
    a = new(30, 26); rect(a, 13, 14, 16, 26, hx('6a4426'))
    for i in range(24): h = 1.2 + i * .2; y = 12 - np.sin(i * .13) * 5; rect(a, 3 + i, int(y - h), 4 + i, int(y + h) + 1, BONE[2] if i < 16 else GOLD)
    P['horn'] = finish(a, 4)
    a = new(36, 24); w = [hx('5a3418'), hx('8a5428'), hx('b87a3c')]
    for x in (3, 13, 23):
        for t in range(18):
            for q, c in ((0, w[2]), (1, w[1]), (2, w[0])): a[3 + t, min(35, x + t // 2 + q)] = c; a[3 + t, min(35, x + 9 - t // 2 + q)] = c
    rect(a, 1, 12, 35, 14, w[1]); rect(a, 1, 14, 35, 15, w[0]); P['barricade'] = finish(a, 5)
    a = new(24, 32); rect(a, 2, 27, 22, 31, S[2]); rect(a, 2, 27, 22, 28, S[4])
    for y in range(3, 9): z = (9 - y); rect(a, 2 + z, y, 22 - z, y + 1, IRON[1])
    rect(a, 11, 0, 13, 4, IRON[2]); rect(a, 4, 9, 20, 27, (18, 16, 24, 255)); skull(a, 12, 20, 0)
    for x in (3, 7, 11, 15, 19): rect(a, x, 9, x + 2, 27, IRON[1]); a[9:27, x] = IRON[2]
    P['cage'] = finish(a, 6)
    a = new(10, 34); rect(a, 4, 7, 6, 34, hx('6a4426')); a[7:34, 4] = hx('9a6a3a'); rect(a, 4, 0, 6, 4, IRON[2]); skull(a, 5, 3, 0); P['stake'] = finish(a, 7)
    a = new(64, 64); yy, xx = np.mgrid[0:64, 0:64]; v = np.sin(xx * np.pi / 16 + np.sin(yy * np.pi / 16) * 2) + np.sin((yy * 2 + xx) * np.pi / 32)
    a[..., :3] = np.where((v > 1.35)[..., None], (190, 246, 240), np.where((v > .1)[..., None], (48, 140, 152), (34, 108, 128))); a[..., 3] = 150; P['tide'] = a
    a = new(34, 18); w = [hx('5a3a20'), hx('8a6034'), hx('ac7e48')]
    for x in range(1, 33): a[1:15, x] = w[0] if x % 8 == 0 else w[1] if x % 8 > 4 else w[2]
    rect(a, 1, 15, 33, 17, w[0]); rect(a, 1, 3, 33, 4, w[0]); P['raft'] = finish(a, 8)
    a = new(28, 18); r = np.random.default_rng(8)
    for k in range(9):
        x, y = int(r.integers(2, 24)), int(r.integers(8, 16))
        for t in range(int(r.integers(5, 9))): a[max(0, y - t), min(27, x + (t // 2) * (1 if k % 2 else -1))] = hx('3c6a34') if t < 4 else hx('78a848')
        a[max(0, y - 6), min(27, x + 1)] = hx('d8488a')
    P['thorns'] = finish(a, 9)
    return P


PIECES = {'wall': wall, 'low': low, 'side': side, 'tower': tower, 'post': post, 'gate': gate, 'gate2': gate2, 'bars_anim_36x44': bars, 'keep': keep, 'floor': floor, 'tent': tent}


def preview(bs, path):
    """el mismo plano que CastleKeeps.Raise"""
    im = Image.new('RGBA', (600 * len(bs), 780), (72, 112, 62, 255))
    for n, b in enumerate(bs):
        ox, oy = 600 * n + 300, 730; L = []
        def put(name, x, y, z=None):
            f = os.path.join(OUT, name + '.png'); i = Image.open(f)
            if 'anim_' in name: i = i.crop((0, 0) + tuple(int(v) for v in name.split('_')[-1].split('x')))
            L.append((-(y if z is None else z), i, int(ox + x * 16 - i.width / 2), int(oy - y * 16 - i.height)))
        fl = Image.open(os.path.join(OUT, b + '_floor.png'))
        for y in range(10):
            for x in range(8): im.paste(fl, (ox - 256 + x * 64, oy - 64 - y * 64 if y < 9 else oy - 608))
        def row(k, x0, x1, y):
            x = x0 + 1
            while x < x1: put(f'{b}_{k}', x, y); x += 2
        row('wall', -16, -4, 0); row('wall', 4, 16, 0); put(b + '_gate', 0, 0)
        row('low', -16, 10, 6.7); put(b + '_post', 10.8, 6.5); row('low', -10, 16, 13); put(b + '_post', -10.8, 12.8)
        row('wall', -16, -6, 20); row('wall', 6, 16, 20); put(b + '_gate2', 0, 20); put(b + '_bars_anim_36x44', 0, 20, 19.9); row('wall', -16, 16, 37); put(b + '_keep', 0, 30)
        for s in (-1, 1):
            for k in range(18): put(b + '_side', s * 16, 1 + k * 2)
            for y in (-.2, 12.6, 25, 36.8): put(b + '_tower', s * 16, y)
            for y in (21, 23, 30, 32, 34): put(b + '_side', s * 8.5, y)
            put(b + '_post', s * 8.5, 24.6); put(b + '_post', s * 8.5, 28.4); put('stake', s * 6.4, -1); put('brazier_anim_20x32', s * 4.6, -.8)
        for x, y in ((-12.3, 31.5), (-12.3, 23.4)): put(b + '_tent', x, y)
        for x, y in ((11, 31.5), (13.4, 31.5), (11, 23.4)): put('cage', x, y)
        put('barricade', -3, 15.8); put('barricade', 6, 9.2)
        for z, i, x, y in sorted(L, key=lambda t: t[0]): im.alpha_composite(i, (x, y))
    im.convert('RGB').save(path)


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for b in B:
        for n, f in PIECES.items(): ramp(b); Image.fromarray(f(b), 'RGBA').save(os.path.join(OUT, f'{b}_{n}.png'))
    for n, a in props().items(): Image.fromarray(a, 'RGBA').save(os.path.join(OUT, n + '.png'))
    preview('aeg', os.path.join(ROOT, 'Documentation', 'Previews', 'castillos_plano.png'))
    print('ok', len([f for f in os.listdir(OUT) if f.endswith('.png')]))
