"""Rock / metal pieces for Hell (2026-11-28), composed and synthesized in code.

  python Tools/GameGen/rock.py   -> Assets/Game/Audio/Music/music_hell_loop.wav      (Hell: driving rock beat, 150 BPM)
                                    Assets/Game/Audio/Music/music_boss_D_loop.wav    (the Devil: faster, double kick, lead)

Drums (kick, snare, hats, crash), a distorted bass and two double-tracked distorted rhythm guitars (power chords, palm
mutes, panned left / right), a screaming lead over the boss piece. Loops are seamless: the tail of the last bar is folded
back onto the start.
"""
import os
import numpy as np
import soundfile as sf

SR = 44100
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Game', 'Audio', 'Music')
rng = np.random.default_rng(13)


def midi(n):
    return 440.0 * 2 ** ((n - 69) / 12.0)


def env(n, a, d, s=0.0, curve=4.0):
    t = np.arange(n) / SR
    e = np.exp(-t / max(1e-4, d)) * (1 - s) + s
    at = int(a * SR)
    if at > 0:
        e[:at] *= np.linspace(0, 1, at)
    return e


def onepole_lp(x, cut):
    a = np.exp(-2 * np.pi * cut / SR)
    y = np.empty_like(x)
    acc = 0.0
    for i in range(len(x)):
        acc = (1 - a) * x[i] + a * acc
        y[i] = acc
    return y


def lp_fast(x, cut):
    """cheap low-pass: moving average of a size set by the cutoff (fine for guitars / noise colour)."""
    k = max(1, int(SR / cut / 2))
    c = np.cumsum(np.concatenate([[0], x]))
    y = (c[k:] - c[:-k]) / k
    return np.concatenate([y, np.zeros(len(x) - len(y))])


def hp_fast(x, cut):
    return x - lp_fast(x, cut)


# ---------------------------------------------------------------- drums
def kick(dur=0.32):
    n = int(dur * SR); t = np.arange(n) / SR
    f = 46 + 110 * np.exp(-t * 28)
    ph = 2 * np.pi * np.cumsum(f) / SR
    click = rng.standard_normal(n) * np.exp(-t * 400) * 0.4
    return (np.sin(ph) * np.exp(-t * 9) + click) * 0.95


def snare(dur=0.25):
    n = int(dur * SR); t = np.arange(n) / SR
    tone = np.sin(2 * np.pi * 185 * t) * np.exp(-t * 30) * 0.5
    noise = hp_fast(rng.standard_normal(n), 900) * np.exp(-t * 16) * 0.75
    return (tone + noise) * 0.8


def hat(dur=0.05, open_=False):
    n = int((0.22 if open_ else dur) * SR); t = np.arange(n) / SR
    x = hp_fast(rng.standard_normal(n), 6000)
    return x * np.exp(-t * (12 if open_ else 70)) * 0.28


def crash(dur=1.6):
    n = int(dur * SR); t = np.arange(n) / SR
    x = hp_fast(rng.standard_normal(n), 3500)
    return x * np.exp(-t * 2.2) * 0.35


# ---------------------------------------------------------------- strings
def saw(f, n, detune=0.0):
    t = np.arange(n) / SR
    ph = (t * f * (1 + detune)) % 1.0
    return 2 * ph - 1


def dist(x, gain):
    return np.tanh(x * gain) / np.tanh(gain)


def power_chord(root, dur, mute=False, detune=0.003):
    n = int(dur * SR)
    x = sum(saw(midi(root + iv), n, d) for iv in (0, 7, 12) for d in (-detune, detune)) / 6
    x = dist(x, 9.0)
    x = lp_fast(x, 2400 if not mute else 900)
    e = env(n, 0.003, 0.08 if mute else 0.9, 0.0 if mute else 0.35)
    return x * e * (0.9 if mute else 1.0)


def bass_note(root, dur):
    n = int(dur * SR)
    x = dist(saw(midi(root - 12), n) * 0.7 + np.sign(np.sin(2 * np.pi * midi(root - 12) * np.arange(n) / SR)) * 0.3, 3.0)
    return lp_fast(x, 700) * env(n, 0.002, 0.35, 0.5) * 0.8


def lead_note(note, dur, vib=True):
    n = int(dur * SR); t = np.arange(n) / SR
    f = midi(note) * (1 + (0.012 * np.sin(2 * np.pi * 5.5 * t) * np.clip(t * 3 - 0.3, 0, 1) if vib else 0))
    ph = np.cumsum(f) / SR
    x = (2 * (ph % 1.0) - 1) * 0.6 + np.sign(np.sin(2 * np.pi * ph)) * 0.4
    x = lp_fast(dist(x, 6.0), 3200)
    return x * env(n, 0.01, 1.2, 0.6) * 0.5


# ---------------------------------------------------------------- arrangement
def place(buf, x, at, gain=1.0, pan=0.0):
    i = int(at * SR)
    if i >= buf.shape[0]:
        return
    seg = x[: buf.shape[0] - i] * gain
    buf[i:i + len(seg), 0] += seg * np.sqrt(0.5 * (1 - pan))
    buf[i:i + len(seg), 1] += seg * np.sqrt(0.5 * (1 + pan))


def render(bpm, riff, bars, boss=False, name='hell'):
    beat = 60.0 / bpm
    bar = beat * 4
    L = bars * bar
    tail = 2.0
    buf = np.zeros((int((L + tail) * SR), 2))
    K, S, H, HO, C = kick(), snare(), hat(), hat(open_=True), crash()
    for b in range(bars):
        t0 = b * bar
        chord_seq = riff[b % len(riff)]
        # drums: a driving rock beat; the boss piece doubles the kick on the 16ths in its second half
        if b % 4 == 0:
            place(buf, C, t0, 0.9, 0.3)
        for s in range(16):
            t = t0 + s * beat / 4
            if boss and b >= bars // 2:
                if s % 2 == 0:
                    place(buf, K, t, 0.75)
            elif s in (0, 6, 8, 10) or (s == 14 and b % 2 == 1):
                place(buf, K, t, 0.9)
            if s in (4, 12):
                place(buf, S, t, 1.0, -0.05)
            if s % 2 == 0:
                place(buf, HO if (s == 14 and b % 4 == 3) else H, t, 0.8 if s % 4 == 0 else 0.55, 0.35)
        if b % 4 == 3:                                    # fill on the last bar of each phrase
            for k in range(4):
                place(buf, S, t0 + 3 * beat + k * beat / 4, 0.7 + 0.1 * k, -0.1)
        # guitars + bass: each bar is a list of (root, length in 8ths, kind) — kind: m = palm-muted chug, o = open chord
        t = t0
        for root, eighths, kind in chord_seq:
            d = eighths * beat / 2
            if kind == 'm':
                for k in range(eighths * (2 if boss else 1)):
                    sub = d / (eighths * (2 if boss else 1))
                    pc = power_chord(root, sub * 0.95, mute=True)
                    place(buf, pc, t + k * sub, 0.55, -0.75)
                    place(buf, power_chord(root, sub * 0.95, mute=True, detune=0.005), t + k * sub + 0.004, 0.55, 0.75)
            else:
                place(buf, power_chord(root, d), t, 0.5, -0.75)
                place(buf, power_chord(root, d, detune=0.005), t + 0.006, 0.5, 0.75)
            for k in range(eighths):
                place(buf, bass_note(root, beat / 2 * 0.95), t + k * beat / 2, 0.55)
            t += d
    if boss:
        # the lead: E harmonic minor screams over the second half
        mel = [76, 74, 72, 71, 72, 74, 75, 76, 79, 78, 76, 75, 76, 71, 72, 71]
        for b in range(bars // 2, bars):
            for k in range(4):
                n = mel[((b - bars // 2) * 4 + k) % len(mel)]
                place(buf, lead_note(n, beat * 0.98), b * bar + k * beat, 0.42, 0.1)
    # loop: fold the tail onto the start
    n = int(L * SR)
    out = buf[:n].copy()
    out[: buf.shape[0] - n] += buf[n:]
    # a touch of room: short stereo delay
    d = int(0.11 * SR)
    room = np.zeros_like(out)
    room[d:, 0] = out[:-d, 1] * 0.18
    room[d:, 1] = out[:-d, 0] * 0.18
    room[:d] += out[-d:, ::-1] * 0.18
    out += room
    out = np.tanh(out * 1.1) * 0.9                    # glue
    for ch in range(2):                               # tame the fizz of the distortion and the cymbals above ~9 kHz
        out[:, ch] = lp_fast(lp_fast(out[:, ch], 9000), 11000)
    out /= max(1e-6, np.abs(out).max()) / 0.86
    rms = np.sqrt((out ** 2).mean())
    if rms > 0.23:                                    # as loud as the rest of the soundtrack, not louder
        out *= 0.23 / rms
    path = os.path.join(OUT, f'music_{name}_loop.wav')
    sf.write(path, out.astype(np.float32), SR, subtype='PCM_16')
    print('ok', path, f'{L:.1f}s')


E, G, A, B, C, D, F = 40, 43, 45, 47, 48, 50, 41      # E2 and friends (low tuning)
HELL_RIFF = [
    [(E, 4, 'm'), (E, 2, 'm'), (G, 1, 'o'), (A, 1, 'o')],
    [(E, 4, 'm'), (E, 2, 'm'), (C, 1, 'o'), (B, 1, 'o')],
    [(E, 4, 'm'), (E, 2, 'm'), (G, 1, 'o'), (A, 1, 'o')],
    [(C, 2, 'o'), (D, 2, 'o'), (B, 4, 'o')],
]
DEVIL_RIFF = [
    [(E, 3, 'm'), (F, 1, 'o'), (E, 3, 'm'), (G, 1, 'o')],
    [(E, 3, 'm'), (F, 1, 'o'), (A, 2, 'o'), (G, 2, 'o')],
    [(E, 3, 'm'), (F, 1, 'o'), (E, 3, 'm'), (B - 12 + 12, 1, 'o')],
    [(C, 2, 'o'), (B, 2, 'o'), (F, 2, 'o'), (E, 2, 'o')],
]

if __name__ == '__main__':
    render(150, HELL_RIFF, 16, boss=False, name='hell')
    render(172, DEVIL_RIFF, 16, boss=True, name='boss_D')
