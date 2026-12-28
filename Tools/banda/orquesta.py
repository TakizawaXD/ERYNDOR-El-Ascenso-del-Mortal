"""The orchestra of ERYNDOR (2026-12-26): stereo instruments made in numpy, a round hall reverb and a mixer that bends time into a circle,
so every loop closes on itself without a seam (notes and reverb that go past the end come back at the start)."""
import math, zlib
import numpy as np
from functools import lru_cache
from scipy.signal import lfilter, butter, sosfilt, fftconvolve
SR = 44100
F = np.float32


def rng_of(*k): return np.random.default_rng(zlib.crc32(repr(k).encode()))
def hz(m): return 440.0 * 2 ** ((m - 69) / 12)
def filt(x, kind, fc, order=2):
    fc = np.clip(np.atleast_1d(fc), 15, SR * .47); return sosfilt(butter(order, fc if len(fc) > 1 else fc[0], kind, fs=SR, output='sos'), x, axis=-1).astype(F)


def adsr(n, gate, a, d, s, r):
    t = np.arange(n, dtype=F) / SR; e = np.where(t < a, np.sin(np.minimum(t / max(a, 1e-4), 1) * math.pi / 2) ** 1.5, s + (1 - s) * np.exp(-(t - a) / max(d, 1e-3)))
    g = min(gate, n / SR); i = min(n - 1, int(g * SR)); e[i:] = e[i] * np.exp(-(t[i:] - t[i]) / max(r, 1e-3) * 3); e[-min(n, 220):] *= np.linspace(1, 0, min(n, 220)); return e.astype(F)


# ------------------------------------------------------------------ sustained instruments: two wavetables (soft, loud) and a player that breathes
def body(f, peaks): return sum(g * np.exp(-((f - c) / w) ** 2) for c, w, g in peaks) + .12
TIMBRE = {
    'cuerdas': lambda k, f, b: k ** (-1.25 + .35 * b) * body(f, [(300, 260, 1), (800, 500, .8), (2400, 1300, .45 * b + .1)]) * np.exp(-f / (2600 + 4200 * b)),
    'chelo': lambda k, f, b: k ** (-1.1 + .3 * b) * body(f, [(180, 140, 1), (420, 260, .9), (1100, 600, .5)]) * np.exp(-f / (1700 + 2600 * b)),
    'coro': lambda k, f, b: k ** -.85 * body(f, [(620, 160, 1), (1080, 200, .55), (2650, 320, .16 + .1 * b)]) * np.exp(-f / 4200),
    'coro_o': lambda k, f, b: k ** -.95 * body(f, [(380, 120, 1), (800, 140, .5), (2500, 300, .06)]) * np.exp(-f / 2600),
    'trompa': lambda k, f, b: np.exp(-(k - 1) * (.72 - .38 * b)) * body(f, [(420, 380, 1), (1100, 700, .4)]),
    'metal': lambda k, f, b: np.exp(-(k - 1) * (.42 - .27 * b)) * body(f, [(700, 600, 1), (1900, 1100, .6)]),
    'flauta': lambda k, f, b: np.where(k == 1, 1, np.where(k == 2, .22 + .3 * b, np.where(k == 3, .09 + .12 * b, .03 / k))),
    'quena': lambda k, f, b: np.where(k == 1, 1, np.where(k == 2, .12, np.where(k == 3, .3 + .15 * b, .06 / k))),
    'silbato': lambda k, f, b: np.where(k == 1, 1, np.where(k == 2, .4 + .2 * b, np.where(k == 3, .12, .05 / k))),
    'oboe': lambda k, f, b: k ** -.35 * body(f, [(1050, 380, 1), (2800, 700, .4)]) * np.exp(-f / 5200),
    'duduk': lambda k, f, b: np.where(k % 2 == 1, 1, .4) * k ** -.8 * body(f, [(420, 260, 1), (1250, 420, .45)]) * np.exp(-f / 2300),
    'clarinete': lambda k, f, b: np.where(k % 2 == 1, 1, .07 + .12 * b) * k ** (-1.05 + .25 * b) * np.exp(-f / 3600),
    'organo': lambda k, f, b: np.select([k == 1, k == 2, k == 3, k == 4, k == 6, k == 8], [1, .65, .3, .38, .16, .14], .008) * np.exp(-f / 5000),
    'acordeon': lambda k, f, b: k ** -.7 * body(f, [(700, 500, 1), (2100, 900, .6)]) * np.exp(-f / 4600),
    'aire': lambda k, f, b: k ** -1.8 * np.exp(-f / 1500),
}
# voices, detune (cents), vibrato (Hz, depth cents, delay s), attack, release, breath noise, width
PLAYER = {
    'cuerdas': (6, 9, 5.2, 13, .15, .13, .30, .010, .9), 'chelo': (3, 6, 4.9, 14, .2, .09, .26, .010, .4), 'coro': (7, 13, 4.7, 17, .3, .26, .5, .018, 1.), 'coro_o': (6, 12, 4.4, 14, .3, .32, .6, .016, 1.),
    'trompa': (2, 4, 4.6, 5, .5, .07, .22, .004, .35), 'metal': (3, 6, 4.9, 6, .4, .035, .16, .006, .5), 'flauta': (1, 0, 5.0, 15, .28, .055, .13, .055, .15), 'quena': (1, 0, 5.3, 20, .22, .045, .12, .10, .15),
    'silbato': (1, 0, 5.6, 13, .16, .02, .07, .035, .15), 'oboe': (1, 0, 5.1, 13, .25, .035, .1, .006, .15), 'duduk': (1, 0, 4.9, 24, .2, .07, .17, .03, .15), 'clarinete': (1, 0, 4.8, 7, .35, .035, .1, .008, .15),
    'organo': (2, 2, 0, 0, 0, .02, .16, .003, .6), 'acordeon': (3, 9, 0, 0, 0, .03, .08, .004, .5), 'aire': (5, 11, .22, 9, 0, .8, 1.3, .0, 1.),
}


@lru_cache(900)
def table(name, m, loud):
    f0 = hz(m); K = max(1, min(60, int(15000 / f0))); k = np.arange(1, K + 1); a = TIMBRE[name](k, k * f0, loud) * np.ones(K); ph = rng_of(name, 'ph').uniform(0, 2 * math.pi, 64)[:K] * (0 if name in ('trompa', 'metal') else 1)
    x = np.arange(2049) / 2048; t = (a[:, None] * np.sin(2 * math.pi * k[:, None] * x + ph[:, None])).sum(0); return (t / (np.sqrt(np.mean(t ** 2)) + 1e-9) * .3).astype(F)


@lru_cache(160)
def sustain(name, m, ms, vel):
    """(left, right) of one note; m can be a quarter tone (float)"""
    V, det, vr, vd, vdel, a, r, br, wid = PLAYER[name]; g = ms / 1000; n = int((g + r * 1.6 + .05) * SR); t = np.arange(n, dtype=F) / SR; rg = rng_of(name, m, ms); L = np.zeros(n, F); R = np.zeros(n, F); soft, loud = table(name, m, 0.), table(name, m, 1.)
    a = min(a, g * .45); e = adsr(n, g, a, .5, .84, r); b = np.clip(e * (.25 + .75 * vel), 0, 1) if name in ('trompa', 'metal', 'cuerdas', 'chelo') else np.full(n, vel, F)
    for v in range(V):
        drift = np.interp(t, np.linspace(0, n / SR, 7), rg.normal(0, 2.2 if V > 1 else 1.4, 7)); vib = vd * np.sin(2 * math.pi * (vr * rg.uniform(.93, 1.07) * t + (rg.random() if V > 1 else 0))) * np.clip((t - vdel) / .35, 0, 1) if vr else 0
        cents = drift + vib + (det * (2 * v / (V - 1) - 1) + rg.normal(0, 1) if V > 1 else 0) - (28 * np.exp(-t / .03) if name in ('quena', 'duduk', 'silbato') else 0)
        ph = (np.cumsum(hz(m) * 2 ** (cents / 1200)) / SR + rg.random()) % 1 * 2048; i = ph.astype(np.int32); q = (ph - i).astype(F); s = soft[i] * (1 - q) + soft[i + 1] * q; h = loud[i] * (1 - q) + loud[i + 1] * q; s = s * (1 - b) + h * b
        pan = .5 + wid * .5 * (2 * v / (V - 1) - 1 if V > 1 else 0); L += s * math.cos(pan * math.pi / 2); R += s * math.sin(pan * math.pi / 2)
    if br:
        w = filt(rg.normal(0, 1, n), 'bandpass', (hz(m) * .8, min(9000, hz(m) * 3.4)), 1) * br * (1 + 3 * np.exp(-t / .05)); L += w; R += w * .9
    k = (e * (.35 + .75 * vel) / math.sqrt(V)).astype(F); return (L * k).astype(F), (R * k).astype(F)


# ------------------------------------------------------------------ struck and plucked: partials that die at their own pace
#        partials(ratio, level, seconds)      brightness, body
def cuerda(K, dec, pos, inh=.0002, tilt=.9): return [(k * math.sqrt(1 + inh * k * k), abs(math.sin(math.pi * k * pos)) / k ** tilt, dec / (1 + .28 * (k - 1))) for k in range(1, K + 1)]
PLUCK = {
    'arpa': (cuerda(22, 2.7, .31, .00005, 1.35), .002, .25), 'laud': (cuerda(26, 1.35, .14, .0001, 1.0), .0012, .5), 'guitarra': (cuerda(26, 1.9, .19, .0001, 1.15), .0015, .4), 'oud': (cuerda(28, .95, .11, .0002, .85), .001, .7),
    'salterio': (cuerda(30, 1.6, .09, .0004, .8), .0006, .5), 'pizz': (cuerda(16, .38, .2, .0002, 1.1), .002, .6), 'bajo': (cuerda(18, 1.3, .22, .0001, 1.2), .003, .4), 'piano': (cuerda(24, 2.4, .13, .0004, 1.25), .002, .15),
    'celesta': ([(1, 1, 1.6), (3.0, .22, .5), (4.02, .32, .7), (9.1, .06, .15)], .001, .1), 'glock': ([(1, 1, 1.9), (2.76, .5, .9), (5.4, .28, .4), (8.93, .12, .2)], .0005, .1), 'cajita': ([(1, 1, 1.5), (2.0, .1, .9), (5.9, .3, .25), (11.2, .1, .1)], .0005, .35),
    'campana': ([(.5, .5, 5), (1, 1, 4.2), (1.19, .55, 3.4), (1.5, .35, 2.8), (2, .6, 2.4), (2.67, .3, 1.5), (4.1, .2, .9), (5.4, .1, .5)], .001, .2), 'marimba': ([(1, 1, .55), (3.93, .35, .16), (9.4, .12, .06)], .0012, .3),
    'kalimba': ([(1, 1, .95), (2.0, .08, .5), (5.6, .25, .12), (6.3, .18, .09)], .0008, .55), 'cuenco': ([(1, 1, 5.5), (1.006, .7, 5.5), (2.71, .5, 3.2), (5.2, .2, 1.6)], .03, .0),
}


@lru_cache(160)
def pluck(name, m, vel):
    P, a, thump = PLUCK[name]; f = hz(m); longest = max(d for _, _, d in P) * min(1.6, (220 / f) ** .35); n = int(min(7., longest * 2.6) * SR); t = np.arange(n, dtype=F) / SR; rg = rng_of(name, m, vel); x = np.zeros(n, F); y = np.zeros(n, F); sc = min(1.6, (220 / f) ** .35)
    for i, (r, g, d) in enumerate(P):
        if f * r > 15000: continue
        c = g * (.45 + .55 * vel) ** (.55 * i) * np.exp(-t / (d * sc)) if i else g * np.exp(-t / (d * sc)); s = c * np.sin(2 * math.pi * f * r * t + rg.uniform(0, 6.28) * (i > 0)); p = .5 + .28 * math.sin(i * 2.4 + 1); x += s * math.cos(p * math.pi / 2); y += s * math.sin(p * math.pi / 2)
    k = min(n, int(.05 * SR)); w = filt(rg.normal(0, 1, k), 'bandpass', (min(900, f * .7), min(6500, f * 6 + 900)), 1) * np.exp(-np.arange(k) / SR / .009) * thump * vel; x[:k] += w; y[:k] += w
    ed = np.minimum(1, t / a); fd = np.ones(n, F); fd[-2000:] = np.linspace(1, 0, 2000); q = (.42 * vel * ed * fd).astype(F); return (x * q).astype(F), (y * q).astype(F)


# ------------------------------------------------------------------ drums
@lru_cache(300)
def drum(name, vel, var):
    rg = rng_of(name, var); u = rg.uniform(.97, 1.03)
    def T(d): return np.arange(int(d * SR), dtype=F) / SR
    def N(t): return rg.normal(0, 1, len(t)).astype(F)
    def skin(d, f0, f1, dec, sw=.03): t = T(d); return np.sin(2 * math.pi * np.cumsum(f1 * u + (f0 - f1) * np.exp(-t / sw)) / SR) * np.exp(-t / dec), t
    pan = 0.
    if name == 'taiko': x, t = skin(1.6, 130, 58, .42, .05); x = x + .5 * skin(1.6, 190, 96, .2, .03)[0] + filt(N(t), 'lowpass', 900) * np.exp(-t / .03) * .9
    elif name == 'timbal': x, t = skin(2., 118, 98, .7, .02); x = x + .45 * skin(2., 160, 147, .45)[0] + .25 * skin(2., 200, 196, .3)[0] + filt(N(t), 'lowpass', 1500) * np.exp(-t / .014) * .4
    elif name == 'bombo': x, t = skin(.7, 120, 50, .17, .03); x = x + filt(N(t), 'lowpass', 1800) * np.exp(-t / .008) * .35
    elif name == 'dum': x, t = skin(.8, 150, 82, .2, .02); x = x + filt(N(t), 'bandpass', (200, 1400)) * np.exp(-t / .018) * .5; pan = -.15
    elif name == 'tak': x, t = skin(.25, 520, 390, .045, .01); x = x * .6 + filt(N(t), 'bandpass', (1500, 6500)) * np.exp(-t / .022) * .9; pan = .25
    elif name == 'conga': x, t = skin(.5, 260, 205, .13, .01); x = x + filt(N(t), 'bandpass', (500, 2500)) * np.exp(-t / .01) * .4; pan = .3
    elif name == 'conga2': x, t = skin(.5, 180, 142, .17, .01); x = x + filt(N(t), 'bandpass', (400, 2000)) * np.exp(-t / .01) * .4; pan = -.3
    elif name == 'caja': x, t = skin(.4, 240, 185, .07, .01); x = x * .5 + filt(N(t), 'bandpass', (900, 7500)) * np.exp(-t / .085) * .7
    elif name == 'maraca': t = T(.16); x = filt(N(t), 'bandpass', (4200, 11000)) * np.minimum(1, t / .018) * np.exp(-t / .032); pan = .4
    elif name == 'pandero': t = T(.4); x = filt(N(t), 'highpass', 5500) * np.exp(-t / .06) + .35 * sum(np.sin(2 * math.pi * f * u * t) for f in (6400, 7900, 9300)) * np.exp(-t / .1); pan = -.4
    elif name == 'palma': t = T(.25); x = filt(N(t), 'bandpass', (900, 3600)) * (np.exp(-t / .05) + np.exp(-np.abs(t - .012) / .004)); pan = .2
    elif name == 'plato': t = T(3.2); x = filt(N(t), 'highpass', 3200) * np.exp(-t / .9) * .7; pan = .2
    elif name == 'ola': t = T(3.); x = filt(N(t), 'bandpass', (2500, 9500)) * np.sin(np.minimum(1, t / 2.6) * math.pi / 2) ** 4 * np.where(t > 2.6, np.exp(-(t - 2.6) / .12), 1) * .5
    elif name == 'yunque': t = T(1.4); x = sum(g * np.sin(2 * math.pi * f * u * t) * np.exp(-t / d) for f, g, d in ((1180, 1, .35), (2790, .7, .24), (4410, .5, .15), (6900, .3, .08))) * .5 + filt(N(t), 'highpass', 4000) * np.exp(-t / .006); pan = .3
    elif name == 'madera': x, t = skin(.2, 980, 900, .03, .005); pan = -.35
    elif name == 'triangulo': t = T(2.); x = sum(g * np.sin(2 * math.pi * f * t) for f, g in ((3950, .6), (6570, .4), (9100, .25))) * np.exp(-t / .6) * .4; pan = .45
    elif name == 'gong': t = T(6.); x = sum(g * np.sin(2 * math.pi * f * u * t + p) * np.minimum(1, t / at) * np.exp(-t / d) for f, g, d, at, p in ((66, 1, 3, .01, 0), (99, .6, 2.6, .05, 1), (151, .5, 2.2, .1, 2), (227, .4, 1.8, .2, 3), (341, .3, 1.5, .3, 4))) * .6
    elif name == 'cascabel': t = T(.35); x = sum(np.sin(2 * math.pi * f * rg.uniform(.99, 1.01) * t) for f in (4100, 5230, 6120, 7350)) * np.exp(-t / .07) * .25 + filt(N(t), 'highpass', 7000) * np.exp(-t / .03) * .3; pan = -.45
    else: raise KeyError(name)
    x = (x * vel * .55).astype(F); x[-300:] *= np.linspace(1, 0, 300); p = (pan + 1) / 2; return (x * math.cos(p * math.pi / 2) * 1.2).astype(F), (x * math.sin(p * math.pi / 2) * 1.2).astype(F)


# ------------------------------------------------------------------ the hall
@lru_cache(8)
def hall(sec, dark):
    """two uncorrelated noise tails whose highs die first, plus a few early walls"""
    n = int(sec * 1.25 * SR); t = np.arange(n) / SR; out = []
    for ch in (0, 1):
        rg = rng_of('sala', ch); w = rg.normal(0, 1, n); ir = np.zeros(n)
        for lo, hi, k in ((60, 300, 1.05), (300, 1200, 1.), (1200, 3500, .72 - .2 * dark), (3500, 9000, .42 - .15 * dark)): ir += filt(w, 'bandpass', (lo, hi)) * np.exp(-6.9 * t / (sec * k)) * (1 if hi <= 3500 else .6)
        ir *= np.minimum(1, t / .025); ir[:1] = 0
        for j in range(7): ir[int((.009 + .011 * j + rg.uniform(0, .006)) * SR)] += .9 * (.75 ** j) * rg.choice([-1, 1])
        out.append((ir / np.sqrt((ir ** 2).sum())).astype(F))
    return out


class Mesa:
    """The mixing desk: every note is laid on a circle of the length of the piece."""
    def __init__(s, secs, sala=2.2, oscura=.3, rev=.28):
        s.n = int(round(secs * SR)); s.dry = np.zeros((2, s.n), F); s.send = np.zeros((2, s.n), F); s.sala, s.osc, s.rev = sala, oscura, rev
    def put(s, lr, at, gain=1., pan=0., rev=1.):
        i = int(round(at * SR)) % s.n; gl, gr = gain * min(1, 1 - pan), gain * min(1, 1 + pan)
        for ch, (x, g) in enumerate(zip(lr, (gl, gr))):
            x = x * F(g); p = i; k = 0
            while k < len(x): q = min(len(x) - k, s.n - p); s.dry[ch, p:p + q] += x[k:k + q]; s.send[ch, p:p + q] += x[k:k + q] * F(rev); k += q; p = 0
    def mix(s, loud=.13, warm=0.):
        out = []
        for ch in (0, 1):
            wet = fftconvolve(s.send[ch], hall(s.sala, s.osc)[ch]).astype(F); w = np.zeros(s.n, F)
            for k in range(0, len(wet), s.n): c = wet[k:k + s.n]; w[:len(c)] += c
            out.append(s.dry[ch] + w * s.rev)
        x = np.stack(out); X = np.fft.rfft(x, axis=1); f = np.fft.rfftfreq(s.n, 1 / SR); X *= 1 / np.sqrt(1 + (32 / np.maximum(f, 1)) ** 6) * (1 - .3 * np.exp(-((np.log2(np.maximum(f, 1) / 320)) / .6) ** 2)) * (1 + (1.7 - 4 * warm) * f / (f + 2600)) / np.sqrt(1 + (110 / np.maximum(f, 1)) ** 2 * .45) / np.sqrt(1 + (f / 15500) ** 8); x = np.fft.irfft(X, s.n, axis=1).astype(F)      # a circle too: the filter has no start
        # a slow hand on the fader (round the circle) and a soft ceiling
        h = SR // 20; e = np.sqrt(np.array([np.mean(x[:, i:i + h] ** 2) for i in range(0, s.n, h)]) + 1e-9); k = np.hanning(41); k /= k.sum(); e = np.convolve(np.concatenate([e[-20:], e, e[:20]]), k, 'valid'); g = (e / np.sqrt(np.mean(e ** 2))) ** -.3; x *= np.interp(np.arange(s.n), np.arange(len(g)) * h + h / 2, g, period=s.n).astype(F)
        x *= loud / np.sqrt(np.mean(x ** 2)); c = .82; a = np.abs(x); x = np.where(a > c, np.sign(x) * (c + (.97 - c) * np.tanh((a - c) / (.97 - c))), x); return x.astype(F)


def play(m, inst, midi, at, dur, vel, gain, pan=0., rev=1.):
    v = round(min(1., max(.1, vel)) * 8) / 8
    if inst in PLUCK: m.put(pluck(inst, midi, v), at, gain, pan, rev)
    else: m.put(sustain(inst, midi, max(60, int(round(dur * 25)) * 40), v), at, gain, pan, rev)
