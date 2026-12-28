"""The soundtrack of the Earth of ERYNDOR.   python banda.py <out folder> [ids]     (ids: region_a region_a:noche ...)
Every piece breathes: an opening with only the accompaniment, the tune alone, the tune passed to another voice with an answer under it, a second
tune, and everyone together. The night is the same score, the same length, with fewer and softer hands: the game fades between both in step."""
import sys, os, math, re, random
import numpy as np, soundfile as sf
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent.parent / 'GameGen'))
from theory import Key, voice
import orquesta as O
from partituras import P
LEVEL = dict(cuerdas=.62, chelo=.95, coro=.7, coro_o=1., trompa=.9, metal=.75, flauta=.8, quena=.75, silbato=.62, oboe=.7, duduk=.8, clarinete=.85, organo=.6, acordeon=.62, aire=.6, arpa=1.2, laud=1.6, guitarra=1.5, oud=1.7, salterio=1.4, pizz=1.7, bajo=1.6, piano=1.8, celesta=.85, glock=.55, cajita=.9, campana=.6, marimba=1.2, kalimba=1.2, cuenco=.7)
DR = dict(taiko=.36, timbal=.28, bombo=.3, dum=.3, tak=.28, conga=.38, conga2=.42, caja=.26, maraca=.17, pandero=.12, palma=.24, plato=.13, ola=.22, yunque=.07, madera=.18, triangulo=.2, gong=.5, cascabel=.14)
HIGH = {'glock', 'celesta', 'cajita', 'silbato', 'flauta', 'quena', 'kalimba', 'salterio'}


def notes(s, key):
    """'5,:1 3b:2' -> per bar [(beat, dur, midi around octave 4)]"""
    out = []
    for bar in s.split('|'):
        b = 0.; row = []
        for tk in bar.split():
            h, d = tk.split(':'); d = float(d)
            if h != '-': g = re.match(r"(\d+)([,']*)([#b]?)([,']*)$", h); o = g[2] + g[4]; row.append((b, d, key.degree_midi(int(g[1]), 4) + (o.count("'") - o.count(',')) * 12 + {'#': 1, 'b': -1, '': 0}[g[3]]))
            b += d
        out.append((row, b))
    return out


def chords(key, c): return [key.chord(x) for x in c.split()]


def plan(q):
    bar = q['met'] * 60 / q['bpm']; full = ['i', 'A1', 'A2', 'B1', 'B2', 'A3']
    for seq in (full, ['i', 'A1', 'A2', 'B1', 'A3'], ['i', 'A1', 'B1', 'A3'], ['A1', 'B1', 'A3']):
        if sum(4 if s == 'i' else 8 for s in seq) * bar <= 118: break
    return seq, bar


def render(id, night=False):
    q = P[id]; key = Key(q['key'], q['mode']); E = q['noche'] if night else q['dia']; seq, barS = plan(q); met = q['met']; spb = 60 / q['bpm']; eighths = met if met == 6 else met * 2; per = 1 if met == 6 else .5; rnd = random.Random(id + str(night)); sw = q.get('swing', 0) * .5
    total = sum(4 if s == 'i' else 8 for s in seq); M = O.Mesa(total * barS, q.get('sala', 2.3), .5 if night else .25, q.get('rev', .3) * (1.15 if night else 1.))
    A, B = notes(q['A'], key), notes(q['B'], key); allm = [m for r, _ in A + B for *_, m in r]; mid = sum(allm) / len(allm); low = q.get('low', False)
    def shift(inst, extra=0):          # the octave where this voice sings best
        goal = {'glock': 84, 'celesta': 82, 'cajita': 82, 'silbato': 79, 'flauta': 77, 'quena': 74, 'kalimba': 74, 'salterio': 72, 'trompa': 60, 'chelo': 55, 'duduk': 64, 'metal': 65, 'coro': 67, 'coro_o': 60, 'organo': 67, 'marimba': 67, 'oud': 60}.get(inst, 63 if low else 71)
        return 12 * round((goal - mid) / 12) + extra
    def at(bar, beat, jit=.006):
        if sw and abs((beat % 1) - .5) < 1e-6: beat += sw * .5
        return (bar * met + beat) * spb + rnd.gauss(0, jit)
    def put(inst, m, bar, beat, dur, vel, g, pan=0., rev=1., jit=.006):
        while inst in O.PLAYER and m > 96: m -= 12
        O.play(M, inst, m, max(-.02, at(bar, beat, jit)) if bar or beat else abs(at(bar, beat, jit)), dur * spb, vel, g * LEVEL[inst], pan, rev)
    b0 = 0; prev = None; cprev = None; aprev = None
    for si, s in enumerate(seq):
        nb = 4 if s == 'i' else 8; mel = B if s[0] == 'B' else A; ch = q['Bc'] if s[0] == 'B' else q['Ac']; tutti = s in ('A3', 'B2'); amt = {'i': .55, 'A1': .72, 'A2': .85, 'B1': .92, 'B2': 1., 'A3': 1.}[s]
        for k in range(nb):
            bar = b0 + k; cs = chords(key, ch[k]); arc = 1 + .12 * math.sin(math.pi * (k + .5) / nb); half = met / len(cs)
            for ci, pcs in enumerate(cs):
                prev = voice(pcs, prev, 60); t0 = ci * half
                if E['pad']:
                    for j, m in enumerate(prev[:3]): put(E['pad'], m + (0 if E['pad'] != 'aire' else 0), bar, t0, half * 1.02, .4 + .25 * amt, (.105 if night else .085) * (1.25 if s == 'i' else 1), (j - 1) * .3, 1.2, .012)
                root = pcs[0]; r0 = 36 + (root - 36) % 12; r0 = r0 if r0 >= 38 else r0 + 12; ins, pat = E['bass']; fifth = r0 + (pcs[2] - pcs[0]) % 12
                if not (s == 'i' and k < 2):
                    steps = {'r': [(0, half, r0)], 'r5': [(0, half * .5, r0), (half * .5, half * .5, fifth if fifth - r0 < 8 else fifth - 12)], 'v': [(0, .9, r0)] + ([(1, .6, fifth), (2, .6, r0 + 12)] if tutti else []), 'j': [(0, 2, r0), (3, 2, fifth)] if half == 6 else [(0, 2, r0)], 'p': [(0, half, 36 + (key.tonic - 36) % 12)] + ([(half * .5, half * .5, r0)] if tutti else []), 'w': [(i, .9, x) for i, x in enumerate([r0, fifth, r0 + 12, fifth][:int(half)])], 'o': [(i * .5, .42, r0 + (12 if i % 4 == 3 else 0)) for i in range(int(half * 2))]}[pat]
                    for t, d, m in steps: put(ins, m, bar, t0 + t, d, (.62 if t == 0 else .5) * (.8 + .3 * amt), (.095 if pat != 'o' else .085) * (.85 if night else 1), 0, .5, .004)
                # the hands that keep moving
                ins, pat = E['arp']; pool = sorted({m for m in range(50 if low or ins in ('chelo', 'oud', 'laud', 'guitarra') else 55, 90) if m % 12 in [x % 12 for x in pcs]}); st = min(range(len(pool) - 5), key=lambda i: abs(pool[i] - (aprev or (57 if ins in ('chelo', 'oud', 'laud', 'guitarra', 'cuerdas') else 64)))); aprev = pool[st] if abs(pool[st] - 60) < 9 else None
                for i in range(int(eighths * half / met + .01)):
                    c = pat[(i + int(t0 / per)) % len(pat)]
                    if c == '_': continue
                    m = pool[min(len(pool) - 1, st + int(c))] - (12 if ins == 'chelo' else 0); put(ins, m, bar, t0 + i * per, per * (.55 if ins == 'chelo' else 4 if ins in O.PLAYER else 1), (.55 if i == 0 else .42 + .08 * (i % 2 == 0)) * arc * (.8 + .25 * amt), (.12 if ins in O.PLUCK else .085) * (1.15 if s == 'i' else 1), -.28 if ins not in ('chelo',) else .2, .9)
                # the answer: one inner voice that moves as little as it can and never sings the note of the tune
                if s in ('A2', 'B2', 'A3') and E['counter']:
                    row = mel[k][0]
                    for t in ([0, half / 2] if half >= 4 and tutti else [0]):
                        sung = {m % 12 for b, d, m in row if b <= t0 + t < b + d}; lo, hi = (48, 64) if E['counter'] in ('chelo', 'trompa', 'coro_o') else (57, 73); opts = [m for m in range(lo, hi) if m % 12 in pcs and m % 12 not in sung]; cprev = min(opts, key=lambda m: abs(m - (cprev or (lo + hi) // 2)) + (3 if m == cprev and t else 0)); put(E['counter'], cprev, bar, t0 + t, half / (2 if half >= 4 and tutti else 1) * .98, .5 * arc, .115, .35, 1.)
            # the tune
            if s != 'i':
                L = E['lead'] if s in ('A1', 'A3', 'B2') else E['lead2']; other = E['lead2'] if s == 'A3' else None; row = mel[k][0]
                for j, (b, d, m) in enumerate(row):
                    v = (.62 + .16 * (b == 0) + .1 * (d >= 1.5)) * arc * (.85 if night else 1) * (.92 + .1 * amt); m1 = m + shift(L); g = (.24 if L in O.PLUCK else .155) * (1.35 if id.startswith('combat') or E['drums'] and low else 1); put(L, m1, bar, b, d * .97, v, g, .08, 1.)
                    if L in ('oud', 'laud', 'guitarra', 'salterio', 'marimba') and d >= 1.5 and not night:            # plucked strings hold a long note by rolling it
                        for x in range(1, int(d * 4)): put(L, m1, bar, b + x * .25, .25, v * (.42 + .1 * (x % 2 == 0)), g * .8, .08, 1.)
                    elif d >= 1.5 and s in ('A2', 'A3', 'B2') and j and rnd.random() < .5:                         # a grace from the step above
                        up = min((x for x in key.scale_midis(m1 + 1, m1 + 3)), default=m1 + 2); put(L, up, bar, b - .12, .12, v * .6, g * .7, .08, 1.)
                    pcs = cs[min(len(cs) - 1, int(b / half))]
                    if s in ('B1', 'A3', 'B2') and d >= 1:                                                        # a third or a sixth below
                        L2 = other or (E['lead2'] if L == E['lead'] else L); h = [x for x in range(m1 - 10, m1 - 2) if x % 12 in pcs]
                        if h: put(L2, h[-1], bar, b, d * .97, v * .7, .085 if L2 in O.PLAYER else .13, -.2, 1.)
                    if s == 'A3' and other and other not in ('chelo', 'trompa', 'metal') and not night: put(other, m1 + (12 if m1 < 72 else 0), bar, b, d * .97, v * .6, .07 if other in O.PLAYER else .11, -.25, 1.2)
            # small lights at the end of each half phrase
            if E['spark'] and E['spark'] in O.PLUCK and k % 4 == 3 and s in ('i', 'A2', 'B1', 'A3'):
                pcs = cs[-1]; pool = [m for m in range(72, 97) if m % 12 in pcs] if E['spark'] != 'campana' and E['spark'] != 'cuenco' else [48 + (pcs[0] % 12)]
                for x in range(min(4, len(pool))): put(E['spark'], pool[x], bar, met - 2 + x * .5, .5, .4 + .05 * x, .07, .35 - .2 * x, 1.4)
            # drums
            if E['drums'] and not (s == 'i' and k < 2):
                n = 16 if met == 4 else 12; stp = met / n
                for name, pat in E['drums'].items():
                    if name not in DR: continue
                    if s in ('i', 'A1') and name in ('caja', 'pandero', 'conga', 'palma', 'madera') and not id.startswith('combat'): continue
                    for x, c in enumerate(pat):
                        v = {'x': .95, 'o': .65, 'g': .36}.get(c, 0)
                        if v: O_v = round(min(1, v * (.7 + .3 * amt) * rnd.uniform(.9, 1.05)) * 10) / 10; M.put(O.drum(name, O_v, (bar * 7 + x) % 4), max(0, at(bar, x * stp, .003)), DR[name] * (.36 if night else .46), 0, .55)
                hard = any(z in E['drums'] for z in ('taiko', 'caja', 'timbal')) and not night
                if hard and k == nb - 1 and (id.startswith('combat') or s in ('A2', 'B1', 'B2')):
                    for x in range(6): M.put(O.drum('taiko' if 'taiko' in E['drums'] else 'timbal', round(.35 + .1 * x, 1), x % 4), at(bar, met - 1.5 + x * .25, .003), .15, 0, .7)
                if k == 0 and s in ('A3', 'B1', 'B2') and (hard or 'ola' in E['drums']): M.put(O.drum('plato', .6, 0), at(bar, 0, 0) % (M.n / O.SR), .11 if not id.startswith('combat') else .2)
            if k == nb - 1 and (s in ('i', 'A2', 'B2', 'B1')) and not night and ('ola' in E['drums'] or 'timbal' in E['drums']) : M.put(O.drum('ola', .8, 0), (bar + 1) * barS - 2.6, .16)
            if 'gong' in E['drums'] and k == 0: M.put(O.drum('gong', .7, 0), bar * barS, .16)
        b0 += nb
    return M.mix(1.32 * q.get('loud', .13) * (.86 if night else 1), .12 if night else 0.)


def check(id):
    """every bar is full, and how many held notes do not belong to their chord"""
    q = P[id]; key = Key(q['key'], q['mode']); bad = []; off = tot = 0
    for ph, cc in ((q['A'], q['Ac']), (q['B'], q['Bc'])):
        N = notes(ph, key); assert len(N) == len(cc) == 8, (id, len(N), len(cc))
        for i, (row, b) in enumerate(N):
            if abs(b - q['met']) > 1e-6: bad.append((i + 1, b))
            cs = chords(key, cc[i])
            for t, d, m in row:
                if t == 0 or d >= 2: tot += 1; off += m % 12 not in [x % 12 for x in cs[min(len(cs) - 1, int(t / (q['met'] / len(cs))))]]
    return bad, off, tot


def main():
    out = Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=True); ids = sys.argv[2:] or [x for k in P for x in ([k, k + ':noche'] if P[k]['noche'] else [k])]
    for i in ids:
        n = i.split(':')[0]; night = ':' in i; O.pluck.cache_clear(); O.sustain.cache_clear(); x = render(n, night); f = out / f"music_{n}_{'night' if night else 'loop'}.ogg"
        with sf.SoundFile(str(f), 'w', O.SR, 2, format='OGG', subtype='VORBIS', compression_level=.55) as w:
            for a in range(0, x.shape[1], O.SR): w.write(x[:, a:a + O.SR].T)
        r = lambda z: 20 * math.log10(float(np.sqrt(np.mean(z ** 2))) + 1e-9); e = [r(x[:, a:a + O.SR * 2]) for a in range(0, x.shape[1] - O.SR, O.SR * 2)]; X = np.abs(np.fft.rfft(x.mean(0)[:O.SR * 60])) ** 2; fq = np.fft.rfftfreq(min(x.shape[1], O.SR * 60), 1 / O.SR); T = X.sum(); jump = float(np.abs(x[:, 0] - x[:, -1]).max())
        print(f"{i:26s} {x.shape[1] / O.SR:5.0f}s rms {r(x):5.1f} pico {np.abs(x).max():.2f} 2s[{min(e):.0f},{max(e):.0f}] graves {X[fq < 160].sum() / T:.2f} medios {X[(fq >= 160) & (fq < 1500)].sum() / T:.2f} agudos {X[fq > 3000].sum() / T:.3f} costura {jump:.3f} LR {np.corrcoef(x[0], x[1])[0, 1]:.2f} {f.stat().st_size >> 10}KB", flush=True)


if __name__ == '__main__': main()
