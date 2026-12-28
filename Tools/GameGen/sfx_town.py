"""Town sounds (2026-12-07): the church bell that rings at noon, a gulp of water at a fountain, the splash of wading
through the shallows, the trickle of a fountain.

  python Tools/GameGen/sfx_town.py   -> Assets/Game/Audio/sfx_bell.wav, sfx_drink.wav, sfx_wade_1..3.wav, sfx_fountain.wav
"""
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(__file__))
from synth import SR, write_wav, lowpass, highpass, reverb, noise  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', 'Game', 'Audio'))


def bell(f0=220.0, secs=4.5):
    """a bronze bell: the hum, the prime, the minor third, the fifth and the nominal, each dying at its own pace"""
    n = int(secs * SR); t = np.arange(n) / SR
    partials = [(0.5, 0.55, 2.4), (1.0, 1.0, 1.9), (1.2, 0.55, 1.4), (1.5, 0.35, 1.1), (2.0, 0.5, 0.9), (2.51, 0.2, 0.55), (3.0, 0.15, 0.4)]
    x = np.zeros(n)
    for ratio, amp, dec in partials:
        f = f0 * ratio * (1 + 0.0015 * np.sin(2 * np.pi * 0.7 * t))         # a slow warble, like a real bell
        x += amp * np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / dec)
    strike = lowpass(noise(int(0.03 * SR), 7), 3000) * np.exp(-np.arange(int(0.03 * SR)) / (0.006 * SR)) * 0.6
    x[:len(strike)] += strike
    wet = reverb(x, 1.4, 3000, 0.86)
    y = x * 0.75 + wet * 0.55
    return y / np.max(np.abs(y)) * 0.9


def drink():
    n = int(0.9 * SR); y = np.zeros(n)
    for k, at in enumerate((0.05, 0.32, 0.58)):              # three gulps
        m = int(0.18 * SR); tt = np.arange(m) / SR
        f = 180 + 260 * np.exp(-tt / 0.05)
        g = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-tt / 0.06) * 0.6
        g += lowpass(noise(m, 20 + k), 900) * np.exp(-tt / 0.04) * 0.3
        s = int(at * SR); y[s:s + m] += g[:n - s]
    return y / np.max(np.abs(y)) * 0.8


def wade(seed):
    n = int(0.35 * SR); t = np.arange(n) / SR
    x = highpass(lowpass(noise(n, seed), 2600), 300) * (np.exp(-t / 0.09) * (1 - np.exp(-t / 0.01)))
    for k in range(3):                                        # little bubbles
        m = int(0.05 * SR); tt = np.arange(m) / SR; s = int((0.04 + 0.07 * k + 0.01 * (seed % 3)) * SR)
        x[s:s + m] += np.sin(2 * np.pi * np.cumsum(500 + 900 * tt / 0.05) / SR) * np.exp(-tt / 0.015) * 0.25
    return x / np.max(np.abs(x)) * 0.7


def fountain():
    n = int(2.5 * SR); t = np.arange(n) / SR
    x = highpass(lowpass(noise(n, 77), 4500), 700) * 0.35
    rng = np.random.default_rng(5)
    for s in rng.integers(0, n - 2000, 40):                   # drops on the water
        m = 900; tt = np.arange(m) / SR; f = rng.uniform(700, 1600)
        x[s:s + m] += np.sin(2 * np.pi * np.cumsum(f + 1200 * tt / 0.04) / SR) * np.exp(-tt / 0.01) * 0.2
    fade = int(0.1 * SR); x[:fade] *= np.linspace(0, 1, fade); x[-fade:] *= np.linspace(1, 0, fade)
    return x / np.max(np.abs(x)) * 0.6


def crackle(seed):
    n = int(1.2 * SR); x = lowpass(noise(n, seed), 600) * 0.15
    rng = np.random.default_rng(seed)
    for s in rng.integers(0, n - 400, 26):                    # pops of the burning wood
        m = int(rng.integers(60, 300)); tt = np.arange(m)
        x[s:s + m] += highpass(noise(m, int(s)), 1500) * np.exp(-tt / (m / 4)) * rng.uniform(0.3, 1.0)
    fade = int(0.08 * SR); x[:fade] *= np.linspace(0, 1, fade); x[-fade:] *= np.linspace(1, 0, fade)
    return x / np.max(np.abs(x)) * 0.6


def bubble():
    n = int(1.0 * SR); x = np.zeros(n); rng = np.random.default_rng(9)
    for s in rng.integers(0, n - 3000, 9):
        m = int(rng.integers(1500, 2800)); tt = np.arange(m) / SR; f0 = rng.uniform(140, 320)
        x[s:s + m] += np.sin(2 * np.pi * np.cumsum(f0 + 500 * tt / tt[-1]) / SR) * np.sin(np.pi * tt / tt[-1]) * 0.5
    x += lowpass(noise(n, 3), 400) * 0.1
    return x / np.max(np.abs(x)) * 0.6


if __name__ == '__main__':
    for i in (1, 2, 3): write_wav(os.path.join(ROOT, f'sfx_crackle_{i}.wav'), crackle(i * 11))
    write_wav(os.path.join(ROOT, 'sfx_bubble.wav'), bubble())
    write_wav(os.path.join(ROOT, 'sfx_bell.wav'), bell())
    write_wav(os.path.join(ROOT, 'sfx_drink.wav'), drink())
    for i in (1, 2, 3): write_wav(os.path.join(ROOT, f'sfx_wade_{i}.wav'), wade(i))
    write_wav(os.path.join(ROOT, 'sfx_fountain.wav'), fountain())
    print('ok')
