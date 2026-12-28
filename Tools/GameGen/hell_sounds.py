"""Everything Hell and the open sea sound like (2026-12-25), from synth.py and ambience.py.
  python Tools/GameGen/hell_sounds.py -> Assets/Game/Resources/WorldAudio/sfx_<name>[_k].wav and amb_<layer>.wav
AmbienceDirector mixes the layers by region, weather and roof; Sfx plays the others by name (it looks here when the prefab has none)."""
import os, sys, math
import numpy as np
sys.path.insert(0, os.path.dirname(__file__))
from synth import SR, write_wav, secs, lowpass, highpass, biquad, saw, reverb, softclip
from ambience import XF, rng, place, slow_lfo, loop, norm_rms, varbp, wind, lava, fire, corrupt, waves, moan, rumble, whisper, drip, far
OUT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', 'Game', 'Resources', 'WorldAudio'))
P2 = 2 * math.pi
def ns(n, s): return rng(s).uniform(-1, 1, n)
def N(d): return int(d * SR)
def tone(f0, f1, d, decay): n = N(d); return np.sin(P2 * np.cumsum(np.linspace(f0, f1, n)) / SR) * np.exp(-secs(n) / decay)
def env(n, a, r): t = np.linspace(0, 1, n); return np.clip(t / a, 0, 1) * np.clip((1 - t) / r, 0, 1)
# ---------------------------------------------------------------- one shots
def discover():
    out = np.zeros(N(2.2))
    for i, f in enumerate((392, 494, 587, 784)): n = N(1.3); t = secs(n); place(out, (np.sin(P2 * f * t) + .4 * np.sin(P2 * f * 2.01 * t) + .15 * np.sin(P2 * f * 3 * t)) * np.exp(-t / .4) * np.clip(t / .006, 0, 1), i * .13)
    return reverb(out, 1.1, 4200, .8) * .6 + out
def magic(k): n = N(.7); t = secs(n); return sum(np.sin(P2 * f * t * (1 + .5 * t)) * np.exp(-t / .22) for f in (520 + 60 * k, 780 + 60 * k, 1310)) * .4 + varbp(ns(n, k), np.linspace(1500, 5000, n), 3) * env(n, .2, .6) * .6
def stone(k): n = N(.7); t = secs(n); out = lowpass(ns(n, 10 + k), 900) * np.exp(-t / .07) * 2.4 + tone(120, 50, .7, .1); r = rng(20 + k); [place(out, biquad(ns(N(.05), 30 + i + k * 9), 'bp', r.uniform(500, 1900), 3) * np.hanning(N(.05)) * r.uniform(.4, 1), r.uniform(.05, .5)) for i in range(9)]; return out
def dragon(k): n = N(2.4); t = secs(n); f = (95 - 12 * k) * (1 + .35 * np.sin(np.pi * t / 2.4)) * (1 + .04 * slow_lfo(n, 18, k)); x = saw(f) + .7 * saw(f * .503); x = sum(biquad(x, 'bp', c, 3) * g for c, g in ((330, 1.4), (760, 1), (1650, .5))); x += biquad(ns(n, k), 'bp', 900, .8) * .5; return softclip(x * env(n, .12, .5) * 1.6, 1.6) + lowpass(ns(n, 5), 90) * env(n, .2, .5) * 3
def erupt(): n = N(4.2); t = secs(n); x = lowpass(ns(n, 40), 220) * np.exp(-t / 1.1) * 6 + tone(70, 28, 4.2, .9) * 1.4 + lowpass(ns(n, 41), 1600) * np.exp(-t / .5) * .8; r = rng(42); [place(x, stone(i % 3) * r.uniform(.15, .4), r.uniform(.5, 3.4)) for i in range(8)]; return softclip(x, 1.4)
def geyser(k): n = N(1.5); t = secs(n); return highpass(lowpass(ns(n, 50 + k), 5200), 500) * np.clip(t / .08, 0, 1) * np.exp(-t / .45) + lowpass(ns(n, 53 + k), 160) * np.exp(-t / .3) * 4
def portal(): n = N(2.2); t = secs(n); v = 1 + .02 * np.sin(P2 * 6 * t); return (sum(np.sin(P2 * f * v * t * (1 + .12 * t)) for f in (110, 165, 221, 331)) * .4 + varbp(ns(n, 60), 700 + 900 * t, 5) * 1.2) * env(n, .3, .45)
def thunder(k): n = N(3.4); t = secs(n); x = highpass(ns(n, 70 + k), 900) * np.exp(-t / .045) * 1.2 + lowpass(ns(n, 73 + k), 260) * (np.exp(-t / .3) + .6 * np.exp(-((t - .5 - k * .2) / .35) ** 2) + .4 * np.exp(-((t - 1.5) / .5) ** 2)) * 5; return softclip(x, 1.5) * np.clip((3.4 - t) / .8, 0, 1)
def pant(k): n = N(.95); t = secs(n); return biquad(ns(n, 80 + k), 'bp', 1050, 1.4) * np.exp(-((t - .18) / .1) ** 2) + biquad(ns(n, 82 + k), 'bp', 620, 1.2) * np.exp(-((t - .62) / .14) ** 2) * 1.1
def roof(k): n = N(.14); t = secs(n); return biquad(ns(n, 90 + k), 'bp', 700 + 260 * k, 2.4) * np.exp(-t / .02) * 2 + tone(210 + 40 * k, 120, .14, .03) * .7
def plop(k): n = N(.4); return tone(150 + 30 * k, 420, .4, .07) + highpass(ns(n, 100 + k), 2500) * np.exp(-secs(n) / .09) * .25
def sizzle(k): n = N(.7); return highpass(ns(n, 110 + k), 2600) * np.exp(-secs(n) / .16) * (1 + .5 * slow_lfo(n, 40, k))
def splash(k): n = N(.9); t = secs(n); return highpass(lowpass(ns(n, 120 + k), 4200), 350) * np.clip(t / .02, 0, 1) * np.exp(-t / .17) + np.sin(P2 * (260 + 300 * t) * t) * np.exp(-t / .08) * .35
def seawave(k): n = N(3); t = secs(n); return (lowpass(ns(n, 130 + k), 850) * 2.2 * np.exp(-((t - 1) / .6) ** 2) + highpass(lowpass(ns(n, 133 + k), 6000), 1400) * np.exp(-((t - 1.5) / .5) ** 2) * .9) * np.clip((3 - t) / .7, 0, 1)
def lavawave(k): x = seawave(k + 5); return lowpass(x, 1100) * 1.4 + rumble(140 + k, 3.0)[:len(x)] * 1.2
SHOTS = dict(discover=[discover], magic=[lambda k=k: magic(k) for k in range(2)], stone_break=[lambda k=k: stone(k) for k in range(3)], hell_dragon=[lambda k=k: dragon(k) for k in range(2)], hell_eruption=[erupt], hell_geyser=[lambda k=k: geyser(k) for k in range(3)], hell_portal=[portal], hell_rumble=[lambda k=k: rumble(150 + k, 2.8) for k in range(2)],
    hell_thunder=[lambda k=k: thunder(k) for k in range(3)], hell_pant=[lambda k=k: pant(k) for k in range(2)], hell_roof=[lambda k=k: roof(k) for k in range(4)], hell_plop=[lambda k=k: plop(k) for k in range(3)], hell_sizzle=[lambda k=k: sizzle(k) for k in range(3)], hell_wave=[lambda k=k: lavawave(k) for k in range(2)], sea_splash=[lambda k=k: splash(k) for k in range(3)], sea_wave=[lambda k=k: seawave(k) for k in range(2)])
PEAK = dict(hell_eruption=.95, hell_dragon=.9, hell_thunder=.9, hell_pant=.5, hell_roof=.5, hell_sizzle=.45)
# ---------------------------------------------------------------- layers
def patter(L, seed, rate, make):
    n = N(L + XF); out = np.zeros(n); r = rng(seed); t = .02
    while t < L + XF - .5: place(out, make(r, seed) * r.uniform(.2, 1), t); t += r.exponential(1 / rate)
    return out
def drops(lo, hi, dec): return lambda r, s: biquad(r.uniform(-1, 1, N(.09)), 'bp', r.uniform(lo, hi), 2) * np.exp(-secs(N(.09)) / dec)
def souls(L):
    out = corrupt(L, 201) * .25 + wind(L, 202, .4, 380); r = rng(203)
    for i in range(6): place(out, far(moan(210 + i, r.uniform(2, 3.6)), .8, 1.4) * r.uniform(.3, .7), 1 + i * L / 6.4)
    for i in range(5): place(out, far(whisper(230 + i), .6) * .5, 2 + i * L / 5.4)
    return out[:N(L + XF)]
def h_rain(L): n = N(L + XF); return patter(L, 240, 16, lambda r, s: highpass(r.uniform(-1, 1, N(.3)), 2200) * np.exp(-secs(N(.3)) / .06) * .7) + patter(L, 241, 5, lambda r, s: tone(r.uniform(90, 160), 60, .25, .05) * 1.4) + fire(L, 242) * .5 + lowpass(ns(n, 243), 500) * .35
def h_acid(L): n = N(L + XF); return highpass(lowpass(ns(n, 250), 6500), 900) * (.32 + .08 * slow_lfo(n, .4, 251)) + patter(L, 252, 30, drops(700, 2600, .012)) * .7 + patter(L, 253, 3, lambda r, s: highpass(r.uniform(-1, 1, N(.5)), 3000) * np.exp(-secs(N(.5)) / .14) * .5)
def h_storm(L):
    out = wind(L, 260, 1.3, 420, hiss=.35) + lowpass(ns(N(L + XF), 261), 110) * 3 * (.6 + .4 * slow_lfo(N(L + XF), .3, 262)); r = rng(263)
    for i in range(4): place(out, lowpass(thunder(i % 3), 300) * .5, 1.5 + i * L / 4.2)
    return out
def roofrain(L): return lowpass(ns(N(L + XF), 270), 420) * .3 + patter(L, 271, 26, drops(320, 900, .02)) * 1.2
def h_lava(L): return lava(L, 280) + lowpass(fire(L, 281), 1500) * .4 + rumble(282, L + XF)[:N(L + XF)] * .15
AMB = dict(hell_lava=(24, h_lava, .08), hell_wind=(26, lambda L: wind(L, 290, 1, 340, hiss=.12) + corrupt(L, 291) * .18, .06), hell_souls=(30, souls, .05), hell_rain=(18, h_rain, .07), hell_acid=(18, h_acid, .06), hell_storm=(24, h_storm, .1), hell_roofrain=(16, roofrain, .06), sea_storm=(26, lambda L: waves(L, 300) * 1.3 + wind(L, 301, .9, 620, hiss=.3) + lowpass(ns(N(L + XF), 302), 120) * 1.6, .1))
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); bad = 0
    for n, fs in SHOTS.items():
        for k, f in enumerate(fs):
            x = f(); x = x / (np.abs(x).max() or 1) * PEAK.get(n, .75); m = min(len(x), N(.012)); x[-m:] *= np.linspace(1, 0, m); bad += not np.isfinite(x).all(); write_wav(os.path.join(OUT, f'sfx_{n}' + (f'_{k}' if k else '') + '.wav'), x)
    for n, (L, f, rms) in AMB.items(): x = loop(f(L), L); bad += not np.isfinite(x).all(); write_wav(os.path.join(OUT, f'amb_{n}.wav'), norm_rms(x, rms))
    print('ok', sum(map(len, SHOTS.values())), 'shots,', len(AMB), 'layers, bad', bad)
