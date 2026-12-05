"""The wild boar's own voice (2026-12-04), with the same tools as sfx2.py:
  sfx_boar_1..3        calm grunts while it grazes (low, rough, short bursts)
  sfx_boar_snort_1..2  the warning: an air snort through the snout plus a growl (it is about to charge)
  sfx_boar_charge_1..2 the charge: a harsh rising squeal-roar
  python Tools/GameGen/boar_sfx.py  -> Assets/Game/Audio/sfx_boar*.wav"""
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(__file__))
from synth import write_wav, biquad, lowpass, softclip  # noqa: E402
from sfx2 import ROOT, N, voice, env, cat, mixall, at, norm  # noqa: E402


def grunt(v, k, f0):
    """one grunt: a deep, rough, nasal 'ohn' that drops in pitch."""
    d = 0.11 + 0.03 * ((v + k) % 3)
    g = voice([(0, f0), (0.5, f0 * 0.92), (1, f0 * 0.7)], [(0, 'o'), (1, 'u')], d, 2100 + v * 13 + k, 0.35,
              rough=1.1, nasal=1.0, scale=0.75)
    return env(g, .004, d * 0.5)


def calm(v):
    f0 = (95, 85, 105)[v]
    n = (3, 2, 4)[v]
    return norm(env(cat(*[grunt(v, k, f0 - 6 * (k % 2)) for k in range(n)], gap=0.045), .003, .05), 0.65)


def snort(v):
    # the air: a short burst of breathy noise through the snout, band-passed and fluttering
    d = 0.32
    air = biquad(N(d, 2200 + v), 'bp', 900 + 150 * v, 1.2)
    t = np.arange(len(air)) / len(air)
    flutter = 0.6 + 0.4 * np.sin(2 * np.pi * 38 * t * d)
    air = env(air * flutter, .01, .18)
    growl = voice([(0, 80), (1, 70)], [(0, 'o'), (1, 'aa')], 0.45, 2300 + v, 0.4, rough=1.4, nasal=0.6, scale=0.65)
    growl = env(growl, .05, .2) * 0.8
    stamp = env(lowpass(N(0.08, 2400 + v), 300), .002, .06) * 0.9                 # a hoof scraping the ground
    return norm(softclip(mixall(air, at(growl, 0.12), at(stamp, 0.38)) * 1.6, 2), 0.7)


def charge(v):
    d = 0.6 + 0.08 * v
    roar = voice([(0, 160), (0.3, 320 + 30 * v), (0.8, 300), (1, 200)], [(0, 'o'), (0.3, 'aa'), (1, 'a')], d, 2500 + v, 0.35,
                 rough=1.6, nasal=0.7, scale=0.95)
    squeal = voice([(0, 500), (0.35, 900 + 60 * v), (1, 650)], [(0, 'a'), (0.5, 'e'), (1, 'a')], d * 0.8, 2600 + v, 0.2,
                   rough=0.7, scale=1.4) * 0.35
    rumble = env(lowpass(N(d, 2700 + v), 160), .05, d * 0.6) * 0.7                # hooves pounding
    return norm(env(softclip(mixall(roar, at(squeal, 0.06), rumble) * 1.1, 1.5), .01, .15), 0.65)


def main(root=ROOT):
    made = 0
    for v in range(3):
        write_wav(os.path.join(root, f'sfx_boar_{v + 1}.wav'), calm(v)); made += 1
    for v in range(2):
        write_wav(os.path.join(root, f'sfx_boar_snort_{v + 1}.wav'), snort(v)); made += 1
        write_wav(os.path.join(root, f'sfx_boar_charge_{v + 1}.wav'), charge(v)); made += 1
    print(made, 'boar sounds')


if __name__ == '__main__':
    main()
