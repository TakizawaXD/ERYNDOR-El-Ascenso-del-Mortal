"""La cancion de la seleccion de heroe: python hoguera.py  ->  Resources/Musica/music_classselect_loop.ogg (la base) y elegir_<heroe>.ogg
(la misma melodia, cada uno con su instrumento y su manera; todas duran lo mismo y el juego las cruza sin cortar)."""
import sys, math, random, uuid
import numpy as np, soundfile as sf
from pathlib import Path
from multiprocessing import Pool
sys.path.insert(0, str(Path(__file__).parent)); import orquesta as O
from banda import notes, chords, Key, voice, LEVEL, DR
OUT = Path(__file__).parents[2] / 'Assets/Game/Resources/Musica'
KEY = Key('G', 'major'); BPM = 84; SPB = 60 / BPM; BARS = 16; LEN = BARS * 4 * SPB
A = "5:1.5 3:.5 2:1 1:1 | 3:1.5 2:.5 1:2 | 6,:1 1:1 2:1 1:1 | 2:3 -:1 | 5:1.5 3:.5 5:1 6:1 | 6:1.5 5:.5 3:2 | 4:1 6:1 5:1 2:1 | 1:3 -:1"
B = "6:1.5 5:.5 4:1 6:1 | 5:2 3:2 | 4:1.5 3:.5 2:1 1:1 | 2:3 5,:1 | 3:1 6:1 1':1.5 6:.5 | 7:1.5 6:.5 5:2 | 6:1 4:1 5:1 7,:1 | 1:3 -:1"
CH = ['1', '6', '4', '5', '1', '6', '4 5', '1', '4', '1', '4', '5', '6', '3', '4 5', '1']
TUNE = notes(A, KEY) + notes(B, KEY)
#          instrumento, octava, manera, segunda voz
WHO = dict(knight=('trompa', 60, 'llano', None), royal=('metal', 65, 'llano', 'trompa'), crusader=('coro_o', 58, 'llano', 'organo'), dark=('chelo', 50, 'tambor', None), merc=('acordeon', 70, 'picado', None),
           mage=('clarinete', 65, 'adorno', None), maga=('cajita', 84, 'eco', None), blade=('flauta', 78, 'adorno', None), paladin=('coro', 70, 'llano', 'arpa'), ranger=('quena', 75, 'adorno', None), samurai=('salterio', 70, 'trino', None))


def put(M, inst, m, t, d, v, g, pan=0., rev=1.):
    while inst in O.PLAYER and m > 96: m -= 12
    O.play(M, inst, m, max(0., t) % LEN, d, v, g * LEVEL[inst], pan, rev)


def base():
    M = O.Mesa(LEN, 2.2, .3, .3); r = random.Random(3); prev = None
    for k in range(BARS):
        cs = chords(KEY, CH[k]); half = 4 / len(cs); big = k >= 8
        for ci, pcs in enumerate(cs):
            prev = voice(pcs, prev, 60); t0 = (k * 4 + ci * half) * SPB; root = 36 + (pcs[0] - 36) % 12; root += 12 if root < 40 else 0
            for j, m in enumerate(prev[:3]): put(M, 'cuerdas', m, t0, half * SPB * 1.04, .42, .07, (j - 1) * .35, 1.2)
            put(M, 'guitarra', root, t0, half * SPB, .6, .17); pool = sorted(m for m in range(52, 84) if m % 12 in [x % 12 for x in pcs])
            for i in range(int(half * 2)):
                c = [0, 2, 3, 4, 3, 2, 4, 1][i + int(ci * half * 2)]; put(M, 'guitarra', pool[c], t0 + i * SPB / 2 + r.gauss(.004, .004), SPB * 1.6, .42 + .1 * (i % 2 == 0), .13, .18)
            if big or k % 4 == 3:
                for x in range(4): put(M, 'arpa', [m for m in range(67, 96) if m % 12 in [y % 12 for y in pcs]][x], t0 + (half - 2 + x * .5) * SPB, SPB, .36, .07, -.35 + .2 * x, 1.4)
        for x, c in enumerate('x.....o.x...o...' if big else 'x.......o.......'):
            if c != '.': M.put(O.drum('bombo', .6 if c == 'x' else .4, x % 4), (k * 4 + x / 4) * SPB, DR['bombo'] * .3, 0, .6)
        for x in (4, 12) if k >= 4 else (): M.put(O.drum('madera', .4, x % 4), (k * 4 + x / 4) * SPB, DR['madera'] * .22, .3, .8)
        for x in range(0, 16, 2) if big else (): M.put(O.drum('maraca', .4 if x % 4 else .6, x % 4), (k * 4 + x / 4) * SPB, DR['maraca'] * .16, -.3, .5)
    return M.mix(.105, 0.)


def stem(who):
    inst, goal, way, two = WHO[who]; M = O.Mesa(LEN, 2.2, .3, .36); allm = [m for row, _ in TUNE for *_, m in row]; sh = 12 * round((goal - sum(allm) / len(allm)) / 12); r = random.Random(len(who)); g = .24 if inst in O.PLUCK else .155
    for k, (row, _) in enumerate(TUNE):
        cs = chords(KEY, CH[k]); half = 4 / len(cs)
        for j, (b, d, m) in enumerate(row):
            t = (k * 4 + b) * SPB + abs(r.gauss(0, .005)); v = .62 + .14 * (b == 0) + .06 * (d >= 1.5); m1 = m + sh; pcs = [x % 12 for x in cs[min(len(cs) - 1, int(b / half))]]; low = [x for x in range(m1 - 10, m1 - 2) if x % 12 in pcs]
            put(M, inst, m1, t, d * SPB * (.5 if way == 'picado' and d <= 1 else .97), v, g, .08)
            up = min(KEY.scale_midis(m1 + 1, m1 + 3), default=m1 + 2)
            if way == 'adorno' and d >= 1.5: put(M, inst, up, t - .09, .09, v * .6, g * .7, .08); put(M, inst, m1, t + d * SPB * .5, SPB * .2, v * .4, g * .4, .08)
            if way == 'trino' and d >= 1.5:
                for x in range(1, int(d * 4)): put(M, inst, m1, t + x * SPB / 4, SPB / 3, v * (.3 + .25 * x / (d * 4)), g * .7, .08)
            if way == 'eco': put(M, inst, m1 - 12, t + SPB * .5, SPB, v * .4, g * .5, -.3, 1.4)
            if way == 'picado' and low: put(M, inst, low[-1], t + SPB * .5, SPB * .3, v * .5, g * .45, -.2)
            if way in ('llano', 'tambor') and d >= 1.5 and low: put(M, two if two and two != 'arpa' else inst, low[-1], t, d * SPB * .97, v * .6, g * .5, -.2)
            if two == 'arpa' and d >= 1.5:
                for x, q in enumerate([z for z in range(m1 - 5, m1 + 16) if z % 12 in pcs][:5]): put(M, 'arpa', q, t + x * SPB / 4, SPB, .45, .12, -.3 + .15 * x, 1.4)
        if way == 'tambor':
            for x, c in enumerate('x..o..x.o.o.x...'):
                if c != '.': M.put(O.drum('taiko', .8 if c == 'x' else .5, x % 4), (k * 4 + x / 4) * SPB, DR['taiko'] * .32, 0, .6)
        if who == 'crusader' and k % 4 == 0: put(M, 'campana', 55, k * 4 * SPB, 3, .5, .14, 0, 1.4)
    return M.mix(.085, 0.)


def job(n):
    x = base() if n == 'base' else stem(n); f = OUT / ('music_classselect_loop.ogg' if n == 'base' else f'elegir_{n}.ogg'); y = x if n == 'base' else x
    with sf.SoundFile(str(f), 'w', O.SR, 2, format='OGG', subtype='VORBIS', compression_level=.6) as w:
        for a in range(0, y.shape[1], O.SR): w.write(y[:, a:a + O.SR].T)
    ref = (OUT / 'music_camp_loop.ogg.meta').read_text(); meta = f.with_suffix('.ogg.meta')
    if not meta.exists():
        L = ref.split('\n'); L[1] = 'guid: ' + uuid.uuid4().hex; meta.write_text('\n'.join(L).replace('loadType: 2', 'loadType: 1'), newline='\n')
    return f"{n:9s} {y.shape[1]} muestras  rms {20 * math.log10(float(np.sqrt(np.mean(y ** 2)))):.1f} pico {np.abs(y).max():.2f}  {f.stat().st_size // 1024} KB"


if __name__ == '__main__':
    for i, (row, b) in enumerate(TUNE):
        assert abs(b - 4) < 1e-6, i
    with Pool(3) as p:
        for x in p.imap_unordered(job, ['base'] + list(WHO)): print(x, flush=True)
