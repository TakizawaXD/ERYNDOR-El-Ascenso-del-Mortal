"""El ascenso del mortal: the heroic theme of the web page (2026-12-26).   python heroica.py <out.mp3>
D minor, 116. The call of the game (A D E F) on the horns, then brass and choir, a wide string song in F, a climb over the dominant and the
theme again a tone higher; Gm and A bring it home, so the loop has no seam. Harmony worked out with MusicTheoryJS (i VI III VII | i VI iv V)."""
import sys, math, random
import numpy as np, soundfile as sf
import orquesta as O
BPM = 116; Q = 60 / BPM; BAR = 4 * Q; rnd = random.Random(7)
PC = dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11)
def midi(s): return 12 * (int(s[-1]) + 1) + PC[s[0]] + s.count('#') - s[1:].count('b')
CH = {'Dm': 'D F A', 'Bb': 'Bb D F', 'F': 'F A C', 'C': 'C E G', 'Gm': 'G Bb D', 'A': 'A C# E', 'Am': 'A C E', 'Em': 'E G B', 'G': 'G B D', 'D': 'D F# A', 'B': 'B D# F#'}
def pcs(c): return [midi(x + '0') % 12 for x in CH[c].split()]
def tune(s): return [[(None if n == '-' else midi(n), float(d)) for n, d in (t.split(':') for t in b.split())] for b in s.split('|')]

A = tune('A3:1 D4:1 E4:.5 F4:1.5|D4:1 F4:1 Bb4:2|A4:1.5 G4:.5 F4:1 C5:1|G4:3 E4:.5 F4:.5|A4:1 D5:1 E5:.5 F5:1.5|F5:1.5 E5:.5 D5:2|D5:1 C5:.5 Bb4:.5 G4:1 Bb4:1|A4:2 C#5:1 E5:1')
B = tune('C5:2 A4:1 F5:1|E5:1.5 D5:.5 C5:2|D5:1 F5:1 A5:2|E5:1.5 G5:.5 C5:2|D5:1.5 F5:.5 Bb5:2|A5:1.5 G5:.5 F5:1 C5:1|Bb4:1 D5:1 G5:1 F5:1|E5:2 C#5:2')
C = tune('E5:4|F5:4|G5:2 A5:2|F#5:2 B5:2')
UP = [[(m + 2, d) for m, d in b] for b in A[:6]] + A[6:]
FORM = [('intro', 'Dm Dm Bb A', None), ('A1', 'Dm Bb F C Dm Bb Gm A', A), ('A2', 'Dm Bb F C Dm Bb Gm A', A), ('B', 'F C Dm Am Bb F Gm A', B), ('sube', 'A Bb A B', C), ('A3', 'Em C G D Em C Gm A', UP)]
DR = {'intro': {'taiko': 'x.....o.x...o.oo'}, 'A1': {'taiko': 'x.....o.x.......', 'timbal': 'x.......o.......', 'caja': '....g.gg....g.gg'},
      'A2': {'taiko': 'x..x..o.x..x..o.', 'timbal': 'x.......x.....o.', 'caja': '..g.x.gg..g.x.gg', 'bombo': 'x.....x...x.....'}, 'B': {'timbal': 'x...............', 'pandero': '....g.......g...', 'bombo': 'o.......o.......'},
      'sube': {'caja': 'g.g.g.g.o.o.o.oo', 'timbal': 'o...o...x...x.x.'}, 'A3': {'taiko': 'x..x..x.x..x..xx', 'timbal': 'x.......x.....x.', 'caja': '..g.x.gg..g.x.xg', 'bombo': 'x..x..x...x..x..', 'pandero': 'g.o.g.o.g.o.g.o.'}}
GAIN = dict(taiko=.2, timbal=.15, caja=.1, bombo=.15, pandero=.05)


def main(out):
    bars = sum(len(c.split()) for _, c, _ in FORM); M = O.Mesa(bars * BAR, 2.9, .2, .34)
    def put(inst, m, bar, beat, dur, vel, g, pan=0., rev=1.): O.play(M, inst, m, max(0, bar * BAR + beat * Q + rnd.gauss(0, .005)), dur * Q, vel, g, pan, rev)
    b0 = 0; off = tot = 0; prev = [53, 57, 62]
    for name, chords, mel in FORM:
        cs = chords.split(); big = name in ('A2', 'A3'); amt = dict(intro=.55, A1=.7, A2=.95, B=.75, sube=.85, A3=1.)[name]
        for k, c in enumerate(cs):
            bar = b0 + k; p = pcs(c); arc = amt * (.92 + .1 * math.sin(math.pi * (k + .5) / len(cs))); push = (.7 + .1 * k) if name == 'sube' else 1
            # strings and choir: each voice moves as little as it can
            prev = min(([x, y, z] for x in range(48, 62) for y in range(x + 3, x + 10) for z in range(y + 3, y + 10) if {x % 12, y % 12, z % 12} == set(p)), key=lambda v: sum(abs(a - b) for a, b in zip(v, prev)))
            for j, m in enumerate(prev): put('cuerdas', m, bar, 0, 4.05, .45 + .35 * arc, .075, (j - 1) * .35, 1.1)
            if name != 'A1':
                for j, m in enumerate(prev[1:]): put('coro' if name != 'intro' else 'coro_o', m + 12, bar, 0, 4.05, (.4 + .4 * arc) * push, .075 if name in ('B', 'intro') else .1, (j - .5) * .6, 1.4)
            # bass and the galloping low strings
            r = 36 + (p[0] - 36) % 12; r = r - 12 if r > 43 else r
            if name == 'sube' and k < 3: r = 33
            put('chelo', r + 12, bar, 0, 4, .7, .1, .1, .6); put('trompa', r + 12 if r < 36 else r, bar, 0, 3.9, .5 * arc, .06, -.1, .7)
            fig = [0, 0, 7, 0, 12, 0, 7, 0] if name != 'B' else [0, 7, 12, 16 if c in ('F', 'C', 'Bb', 'A') else 15, 12, 7, 12, 7]
            for i, x in enumerate(fig):
                m = r + 12 + x; put('chelo', m, bar, i * .5, .3 if name != 'B' else .5, (.75 if i % 4 == 0 else .5) * (.7 + .4 * arc), .1 if name != 'B' else .075, .25, .7)
                if name in ('A2', 'A3', 'sube'): put('chelo', m, bar, i * .5 + .25, .16, .45 * arc, .075, -.25, .7)
            if name in ('B', 'A3'):
                pool = [m for m in range(62, 92) if m % 12 in p]
                for i in range(8): put('arpa', pool[[0, 2, 4, 5, 6, 5, 4, 2][i] % len(pool)], bar, i * .5, 2, .45, .11, -.4, 1.2)
            # the tune
            t = 0
            for m, d in (mel[k] if mel else []):
                if t == 0 or d >= 2: tot += 1; off += m % 12 not in p
                v = min(1, (.6 + .15 * (t == 0) + .1 * (d >= 1.5)) * (.65 + .4 * arc))
                lead = {'A1': [('trompa', 0, .19), ('trompa', -12, .08)], 'A2': [('metal', 0, .15), ('trompa', 0, .13), ('cuerdas', 12, .07)], 'B': [('cuerdas', 0, .14), ('cuerdas', 12, .05), ('oboe', 0, .05)],
                        'sube': [('coro', 0, .14), ('trompa', -12, .13), ('cuerdas', 0, .09)], 'A3': [('metal', 0, .17), ('trompa', -12, .13), ('cuerdas', 12, .09), ('coro', 0, .07)]}[name]
                for ins, o, g in lead: put(ins, m + o, bar, t, d * .97, v, g, .06 if o == 0 else -.2, 1.)
                if big and d >= 1:                                                            # the second trumpet, under the first
                    h = [x for x in range(m - 9, m - 2) if x % 12 in p]
                    if h: put('metal', h[-1], bar, t, d * .95, v * .75, .08, -.3, 1.)
                t += d
            assert not mel or abs(t - 4) < 1e-6, (name, k, t)
            if name in ('intro',) and k < 3: put('trompa', midi('D3') if c == 'Dm' else midi('F3'), bar, 0, 1.5, .7, .12); put('trompa', midi('A3') if c == 'Dm' else midi('Bb3'), bar, 1.5, 2.4, .8, .14, .1)
            # drums
            for ins, pat in DR[name].items():
                for x, h in enumerate(pat):
                    v = {'x': .95, 'o': .65, 'g': .36}.get(h, 0)
                    if v: M.put(O.drum(ins, round(min(1, v * (.65 + .4 * arc) * push), 1), (bar * 7 + x) % 4), bar * BAR + x * Q / 4, GAIN[ins], 0, .6)
            if k == len(cs) - 1:
                for x in range(6): M.put(O.drum('taiko', round(.4 + .1 * x, 1), x % 4), bar * BAR + (2.5 + x * .25) * Q, .13, 0, .7)
                M.put(O.drum('ola', .8, 0), (bar + 1) * BAR - 2.6, .13)
            if k == 0 and name != 'intro': M.put(O.drum('plato', .7, 0), bar * BAR, .15 if big else .09)
            if k == 0 and name in ('intro', 'A3'): M.put(O.drum('gong', .7, 0), bar * BAR, .15)
            if name == 'A3' and k % 2 == 0: put('campana', 48 + p[0], bar, 0, 4, .6, .06, .3, 1.4)
        b0 += len(cs)
    x = M.mix(.155); sf.write(out, x.T, O.SR, format='MP3', subtype='MPEG_LAYER_III', compression_level=.55, bitrate_mode='VARIABLE')
    rms = [20 * math.log10(float(np.sqrt(np.mean(x[:, int(i * BAR * O.SR):int((i + 1) * BAR * O.SR)] ** 2)))) for i in range(bars)]
    X = np.abs(np.fft.rfft(x.mean(0))) ** 2; f = np.fft.rfftfreq(x.shape[1], 1 / O.SR)
    print(f'{x.shape[1] / O.SR:.1f}s  pico {np.abs(x).max():.2f}  fuera de acorde {off}/{tot}  costura {np.abs(x[:, 0] - x[:, -1]).max():.3f}  graves {X[f < 160].sum() / X.sum():.2f} agudos {X[f > 3000].sum() / X.sum():.3f}'); print('dB por compás', ' '.join(f'{r:.0f}' for r in rms))


main(sys.argv[1])
