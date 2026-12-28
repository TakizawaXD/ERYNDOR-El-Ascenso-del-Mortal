"""What the Void sounds like (2026-12-25): one slow piece for each region (music_void_<letter>_loop.wav), its layers and its one-shots.
  python Tools/GameGen/void_sounds.py [root]   -> <root>/Assets/Game/Audio/Music and <root>/Assets/Game/Resources/WorldAudio
The pieces are drones, wide pads and a few bells that arrive late: almost music. The bosses' themes are in chiptune.py (V_*)."""
import os, sys, math
import numpy as np
sys.path.insert(0, os.path.dirname(__file__))
from synth import SR, write_wav, secs, lowpass, highpass, biquad, reverb
from ambience import XF, rng, place, slow_lfo, loop, norm_rms, varbp, wind, corrupt, moan, rumble, whisper, far
ROOT = sys.argv[1] if len(sys.argv) > 1 else os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
MUS, WA = os.path.join(ROOT, 'Assets/Game/Audio/Music'), os.path.join(ROOT, 'Assets/Game/Resources/WorldAudio'); P2 = 2 * math.pi
def N(d): return int(d * SR)
def ns(n, s): return rng(s).uniform(-1, 1, n)
def hz(m): return 440 * 2 ** ((m - 69) / 12)
def env(n, a, r): t = np.linspace(0, 1, n); return np.clip(t / a, 0, 1) * np.clip((1 - t) / r, 0, 1)
def tone(f0, f1, d, dec): n = N(d); return np.sin(P2 * np.cumsum(np.linspace(f0, f1, n)) / SR) * np.exp(-secs(n) / dec)

MODES = dict(minor=[0, 2, 3, 5, 7, 8, 10], phryg=[0, 1, 3, 5, 7, 8, 10], lydian=[0, 2, 4, 6, 7, 9, 11], locr=[0, 1, 3, 5, 6, 8, 10], harm=[0, 2, 3, 5, 7, 8, 11])
# letter: tonic, mode, chords, seconds a chord, bells a chord, timbre of the bells, seed
PIECES = dict(P=(45, 'minor', [0, 5, 3, 0], 9, 3, 'glass', 1), B=(43, 'phryg', [0, 1, 0, 5], 9, 4, 'wood', 2), A=(48, 'lydian', [0, 1, 4, 0], 8, 5, 'echo', 3), C=(41, 'harm', [0, 3, 5, 4], 9, 3, 'bell', 4),
              M=(38, 'minor', [0, 6, 5, 6], 10, 2, 'deep', 5), F=(40, 'phryg', [0, 1, 6, 0], 8, 4, 'bell', 6), T=(47, 'locr', [0, 4, 2, 1], 7, 6, 'glass', 7), N=(36, 'harm', [0, 5, 1, 4], 8, 5, 'choir', 8))
def bell(f, kind):
    d = dict(glass=2.6, wood=.7, echo=1.6, bell=3.6, deep=4., choir=3.2)[kind]; n = N(d); t = secs(n); parts = dict(glass=((1, 1), (2.76, .35), (5.4, .12)), wood=((1, 1), (3.9, .3)), echo=((1, 1), (2, .3)), bell=((.5, .5), (1, 1), (1.19, .5), (2, .4), (2.74, .25)), deep=((1, 1), (1.5, .4)), choir=((1, 1), (1.005, .9), (2, .4), (3, .15)))[kind]
    return sum(g * np.sin(P2 * f * r * t) * np.exp(-t * (1 + .4 * r) / d * 2) for r, g in parts) * np.clip(t / (.35 if kind == 'choir' else .005), 0, 1)
def pad(f, d, s):
    n = N(d); t = secs(n); r = rng(s); x = sum(np.sin(P2 * f * h * (1 + r.uniform(-.004, .004)) * t + r.uniform(0, 6)) / h ** 1.3 for h in (1, 1, 2, 2, 3, 4)); return x * env(n, .35, .4) * (1 + .15 * np.sin(P2 * .23 * t + s))
def piece(k):
    tonic, mode, chords, d, bells, kind, seed = PIECES[k]; sc = MODES[mode]; r = rng(900 + seed); L = d * len(chords); out = np.zeros(N(L + 6)); deg = lambda i: tonic + sc[i % 7] + 12 * (i // 7)
    for c, ch in enumerate(chords):
        for j, i in enumerate((0, 2, 4)): place(out, pad(hz(deg(ch + i) + 12), d + 3, seed * 50 + c * 5 + j) * .16, c * d)
        place(out, pad(hz(deg(ch)), d + 3, seed * 70 + c) * .3, c * d)
        for b in range(bells):
            if r.random() < .22: continue
            at = c * d + (b + r.uniform(.05, .6)) * d / bells; x = bell(hz(deg(ch + int(r.choice([0, 2, 4, 7, 9, 6]))) + 24), kind) * r.uniform(.12, .24); place(out, x, at)
            if kind == 'echo': [place(out, x * .5 ** e, at + e * .42) for e in (1, 2, 3)]
        if k in 'FN': [place(out, tone(70, 36, .5, .13) * .5, c * d + b * d / 4 + o) for b in range(4) for o in (0, .28)]
    m = N(L); out[:len(out) - m] += out[m:]; x = out[:m]; w = reverb(np.concatenate([x, x]), 2.4, 3600, .5)[m:2 * m]; x = x + w * .55; return norm_rms(x, .11)

def portal(): n = N(3); t = secs(n); return (sum(np.sin(P2 * f * t * (1 - .1 * t)) for f in (55, 82, 110, 233)) * .4 + varbp(ns(n, 1), 1900 - 520 * t, 6) * 1.3) * env(n, .5, .3)
def rift(k): n = N(1.1); t = secs(n); return varbp(ns(n, 5 + k), np.linspace(600, 4200, n), 5) * env(n, .6, .15) + tone(220, 880 + 90 * k, 1.1, .5) * .35 * env(n, .3, .3)
def omen(): n = N(4); t = secs(n); return (np.sin(P2 * 49 * t) + .8 * np.sin(P2 * 51.7 * t) + .5 * np.sin(P2 * 73 * t) + corrupt(4, 12)[:n] * .4) * env(n, .45, .4)
def boss(): n = N(3.6); t = secs(n); return tone(90, 27, 3.6, 1.1) * 1.5 + lowpass(ns(n, 32), 300) * np.exp(-t / .5) * 3 + sum(np.sin(P2 * f * t) for f in (146, 155, 220)) * .22 * env(n, .15, .6)
def bolt(k): n = N(1.3); t = secs(n); return highpass(ns(n, 40 + k), 1800) * np.exp(-t / .035) + tone(900 - 120 * k, 40, 1.3, .16) + lowpass(ns(n, 45 + k), 200) * np.exp(-t / .3) * 3
def shard(k): n = N(.9); t = secs(n); return sum(np.sin(P2 * f * t) * np.exp(-t / d) for f, d in ((2100 + 230 * k, .12), (3170 + 190 * k, .08), (1370, .2))) * .5 + highpass(ns(n, 50 + k), 4000) * np.exp(-t / .03) * .6
def whisp(k): return whisper(60 + k)
def hum(): n = N(3); t = secs(n); return (np.sin(P2 * 62 * t) + .6 * np.sin(P2 * 93.4 * t) + .3 * np.sin(P2 * 187 * t * (1 + .01 * np.sin(5 * t)))) * env(n, .3, .4)
SHOTS = dict(void_portal=[portal], void_rift=[lambda k=k: rift(k) for k in range(2)], void_omen=[omen], void_boss=[boss], void_bolt=[lambda k=k: bolt(k) for k in range(3)], void_shard=[lambda k=k: shard(k) for k in range(3)], void_whisper=[lambda k=k: whisp(k) for k in range(3)], void_hum=[hum])
def a_whispers(L):
    out = corrupt(L, 301) * .3; r = rng(302); [place(out, far(whisper(310 + i), .7) * r.uniform(.4, .9), .4 + i * L / 11) for i in range(10)]; [place(out, far(moan(330 + i, 2.6), .85, 1.6) * .4, 2 + i * L / 3.2) for i in range(3)]; return out[:N(L + XF)]
def a_storm(L):
    out = wind(L, 340, 1.1, 300, hiss=.2) * .8; r = rng(341); [place(out, bolt(i % 3) * r.uniform(.15, .4), .5 + i * L / 9.5) for i in range(9)]; return out[:N(L + XF)]
def a_hum(L): n = N(L + XF); t = secs(n); return (np.sin(P2 * 55 * t) + .7 * np.sin(P2 * 55.31 * t) + .3 * np.sin(P2 * 110.4 * t)) * (.6 + .4 * slow_lfo(n, .2, 350)) + corrupt(L, 351)[:n] * .3
AMB = dict(void_wind=(26, lambda L: wind(L, 360, .8, 240, hiss=.06) + corrupt(L, 361) * .3, .055), void_whispers=(28, a_whispers, .05), void_storm=(20, a_storm, .06), void_hum=(18, a_hum, .05))

if __name__ == '__main__':
    os.makedirs(MUS, exist_ok=True); os.makedirs(WA, exist_ok=True); bad = 0
    for n, fs in SHOTS.items():
        for k, f in enumerate(fs):
            x = np.asarray(f(), float); x = x / (np.abs(x).max() or 1) * .8; m = min(len(x), N(.012)); x[-m:] *= np.linspace(1, 0, m); bad += not np.isfinite(x).all(); write_wav(os.path.join(WA, f'sfx_{n}' + (f'_{k}' if k else '') + '.wav'), x)
    for n, (L, f, rms) in AMB.items(): x = loop(f(L), L); bad += not np.isfinite(x).all(); write_wav(os.path.join(WA, f'amb_{n}.wav'), norm_rms(x, rms))
    print('efectos ok', flush=True)
    for k in PIECES: x = piece(k); bad += not np.isfinite(x).all(); write_wav(os.path.join(MUS, f'music_void_{k}_loop.wav'), np.clip(x, -.95, .95)); print(k, round(len(x) / SR, 1), 's', round(float(np.abs(x).max()), 2), flush=True)
    print('ok, bad', bad)
