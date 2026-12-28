"""Boss themes in a chiptune style (2026-11-30): pulse waves, a triangle bass, noise drums, fast catchy melodies.
One original piece per boss, composed and synthesized in code (every melody is generated from its own motif).

  python Tools/GameGen/chiptune.py            -> Assets/Game/Audio/Music/music_boss_<id>_loop.wav  (all bosses)
  python Tools/GameGen/chiptune.py K D        -> only those

Voices: lead (pulse 25 %, vibrato), counter-arpeggio (pulse 12.5 %, 16ths), bass (triangle, octave eighths),
drums (noise snare / hats, pitched kick), a light echo. Form over 16 bars: A (motif on the progression) A' (varied, ending
on a cadence) B (second motif an octave up, busier) A'' (the motif again, leading back to the start). Loops cleanly.
"""
import os
import sys

import numpy as np
import soundfile as sf

SR = 44100
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.environ.get('MUSIC_OUT') or os.path.join(ROOT, 'Assets', 'Game', 'Audio', 'Music')

MODES = {
    'minor': [0, 2, 3, 5, 7, 8, 10], 'harmonic': [0, 2, 3, 5, 7, 8, 11], 'dorian': [0, 2, 3, 5, 7, 9, 10],
    'phrygian': [0, 1, 3, 5, 7, 8, 10], 'phrygdom': [0, 1, 4, 5, 7, 8, 10],
}

# id: tonic (midi), mode, bpm, progression (scale degrees, 0 = i), seed, character
BOSSES = {
    'I': (62, 'harmonic', 150, [0, 5, 3, 4], 11, 'eerie'),        # El Invocador
    'K': (64, 'phrygdom', 168, [0, 1, 0, 6], 12, 'brutal'),       # Gorgrak
    'Q': (61, 'harmonic', 142, [0, 3, 5, 4], 13, 'eerie'),        # Madre de Sangre
    'F': (59, 'minor', 132, [0, 6, 5, 6], 14, 'icy'),             # Coloso de Escarcha
    'R': (67, 'minor', 156, [0, 5, 2, 6], 15, 'heroic'),          # El Rey Sepultado
    'L1': (66, 'minor', 160, [0, 4, 5, 6], 16, 'icy'),            # Lich de Escarcha
    'L2': (69, 'minor', 176, [0, 6, 5, 4], 17, 'brutal'),         # Lich de Brasas
    'L3': (62, 'harmonic', 150, [0, 3, 4, 0], 18, 'eerie'),       # Lich de Sangre
    'HX': (60, 'minor', 165, [0, 5, 6, 0], 19, 'brutal'),         # Gólem del Horno
    'HY': (63, 'dorian', 158, [0, 3, 0, 6], 20, 'heroic'),        # Archibrujo
    'HZ': (64, 'minor', 180, [0, 0, 5, 6], 21, 'brutal'),         # Minotauro del Abismo
    'LichInferno': (59, 'phrygian', 186, [0, 1, 6, 1], 22, 'brutal'),
    'D': (69, 'harmonic', 172, [0, 5, 3, 4], 23, 'heroic'),       # El Diablo
    # the lords of the Void (2026-12-25)
    'V_B': (57, 'minor', 126, [0, 3, 5, 0], 31, 'eerie'),         # El Árbol que Recuerda
    'V_A': (65, 'harmonic', 152, [0, 5, 0, 4], 32, 'icy'),        # La que Repite
    'V_C': (58, 'phrygian', 118, [0, 1, 5, 0], 33, 'eerie'),      # El Sepulturero de Mundos
    'V_F': (60, 'phrygdom', 164, [0, 1, 6, 0], 34, 'brutal'),     # El Carcelero del Olvido
    'V_M': (55, 'minor', 140, [0, 6, 3, 4], 35, 'icy'),           # El Leviatán sin Orilla
    'V_N': (62, 'harmonic', 178, [0, 5, 1, 4], 36, 'heroic'),     # Nadie
}


def freq(m):
    return 440.0 * 2 ** ((m - 69) / 12.0)


def pulse(f, n, duty, vib=0.0, t0=0.0):
    t = np.arange(n) / SR + t0
    ff = f * (1 + vib * np.sin(2 * np.pi * 6 * t) * np.clip((t - t0) * 4 - 0.4, 0, 1))
    ph = np.cumsum(ff) / SR
    return np.where((ph % 1.0) < duty, 1.0, -1.0)


def tri(f, n):
    ph = (np.arange(n) * f / SR) % 1.0
    return 4 * np.abs(ph - 0.5) - 1


def env(n, a=0.004, d=0.06, s=0.7, r=0.03):
    e = np.ones(n) * s
    na, nd, nr = int(a * SR), int(d * SR), int(r * SR)
    na = min(na, n); e[:na] = np.linspace(0, 1, na) if na else e[:na]
    if na + nd < n:
        e[na:na + nd] = np.linspace(1, s, nd)
    if nr and n > nr:
        e[-nr:] *= np.linspace(1, 0, nr)
    return e


rng_noise = np.random.default_rng(5)
NOISE = rng_noise.uniform(-1, 1, SR)


def kick(n):
    t = np.arange(n) / SR
    f = 50 + 140 * np.exp(-t * 40)
    x = np.sign(np.sin(2 * np.pi * np.cumsum(f) / SR))
    return x * np.exp(-t * 18) * 0.9


def snare(n):
    t = np.arange(n) / SR
    return (NOISE[:n] * 0.8 + np.sign(np.sin(2 * np.pi * 200 * t)) * 0.3) * np.exp(-t * 22)


def hat(n):
    t = np.arange(n) / SR
    x = NOISE[1000:1000 + n]
    x = x - np.concatenate([[0], x[:-1]])                     # brighter (first difference)
    return x * np.exp(-t * 90) * 0.5


def compose(tonic, mode, bpm, prog, seed, style):
    rng = np.random.default_rng(seed)
    scale = MODES[mode]
    step = 60.0 / bpm / 4                                     # a 16th
    bar = 16
    bars = 16
    L = bars * bar
    total = int(L * step * SR)
    buf = np.zeros(total + SR * 2)

    def deg(d, octave=0):
        o, i = divmod(d, 7)
        return tonic + scale[i] + 12 * (o + octave)

    def put(x, at, gain):
        i = int(at * SR)
        buf[i:i + len(x)] += x * gain

    # ---------------------------------------------------------- melody: two motifs
    RHYTHMS = {
        'brutal': [[2, 2, 1, 1, 2, 2, 2, 4], [1, 1, 2, 1, 1, 2, 2, 2, 4], [3, 3, 2, 2, 2, 4]],
        'eerie': [[4, 2, 2, 4, 4], [3, 1, 2, 2, 4, 4], [2, 2, 2, 2, 8]],
        'icy': [[2, 2, 2, 2, 2, 2, 4], [4, 4, 2, 2, 4], [1, 1, 1, 1, 4, 4, 4]],
        'heroic': [[3, 1, 2, 2, 4, 4], [2, 1, 1, 2, 2, 4, 4], [4, 2, 2, 2, 2, 4]],
    }
    pool = RHYTHMS[style]

    def motif():
        rhythm = pool[rng.integers(0, len(pool))]
        contour, cur = [], 0
        for k, _ in enumerate(rhythm):
            if k == 0:
                cur = int(rng.choice([0, 2, 4]))
            else:
                cur += int(rng.choice([-2, -1, 1, 1, 2, 3, -3], p=[0.12, 0.22, 0.25, 0.15, 0.14, 0.06, 0.06]))
                cur = int(np.clip(cur, -3, 7))
            contour.append(cur)
        return rhythm, contour

    A, B = motif(), motif()

    def play_motif(m, b, root, octave, var, cadence):
        rhythm, contour = m
        t = 0
        for k, (dur, c) in enumerate(zip(rhythm, contour)):
            d = root + c + (var if k in (2, 3) else 0)
            if t in (0, 8):                                   # strong beats lean on chord tones
                d = root + min((0, 2, 4, 7), key=lambda x: abs(x - (d - root)))
            if cadence and k == len(rhythm) - 1:
                d = root + 4 if cadence == 'half' else root
            n = int(dur * step * SR * 0.92)
            note = pulse(freq(deg(d, octave)), n, 0.25, vib=0.004) * env(n, s=0.75)
            put(note, (b * bar + t) * step, 0.16)
            t += dur

    for b in range(bars):
        root = prog[b % len(prog)]
        sec = b // 4
        if sec == 0:
            play_motif(A, b, root, 1, 0, 'half' if b == 3 else None)
        elif sec == 1:
            play_motif(A, b, root, 1, 1 if b % 2 else -1, 'full' if b == 7 else None)
        elif sec == 2:
            play_motif(B, b, root, 2 if style != 'eerie' else 1, 0, 'half' if b == 11 else None)
        else:
            play_motif(A if b < 15 else B, b, root, 1, 0, 'half' if b == 15 else None)

        # counter arpeggio (16ths, chord tones going up and down)
        arp = [0, 2, 4, 7, 4, 2] if style != 'icy' else [0, 4, 7, 9, 11, 7]
        for s in range(bar):
            if style == 'eerie' and s % 2:
                continue
            d = root + arp[s % len(arp)]
            n = int(step * SR * 0.6)
            put(pulse(freq(deg(d, 1 if style != 'icy' else 2)), n, 0.125) * env(n, d=0.03, s=0.4), (b * bar + s) * step, 0.05)

        # bass: octave eighths with a walk on the last beat
        for s in range(0, bar, 2):
            d = root
            octv = -1 if (s // 2) % 2 == 0 else 0
            if s == 14:
                d = root + (1 if prog[(b + 1) % len(prog)] > root else -1)
            n = int(2 * step * SR * 0.85)
            put(tri(freq(deg(d, octv)), n) * env(n, d=0.02, s=0.9), (b * bar + s) * step, 0.34)

        # drums
        kicks = {'brutal': (0, 3, 6, 8, 11), 'heroic': (0, 6, 8, 10), 'icy': (0, 8, 10), 'eerie': (0, 10)}[style]
        for s in range(bar):
            at = (b * bar + s) * step
            if s in kicks:
                put(kick(int(0.18 * SR)), at, 0.55)
            if s in (4, 12):
                put(snare(int(0.16 * SR)), at, 0.32)
            if s % 2 == 0 or style == 'brutal':
                put(hat(int(0.05 * SR)), at, 0.12 if s % 4 else 0.18)
        if b % 4 == 3:                                       # fill
            for s in (13, 14, 15):
                put(snare(int(0.08 * SR)), (b * bar + s) * step, 0.24)

    # loop: tail onto the start, a light echo
    out = buf[:total].copy()
    out[:len(buf) - total] += buf[total:]
    d = int(step * 3 * SR)
    echo = np.zeros_like(out); echo[d:] = out[:-d] * 0.22; echo[:d] = out[-d:] * 0.22
    out += echo
    out = np.tanh(out * 1.2)
    out /= max(1e-6, np.abs(out).max()) / 0.85
    rms = np.sqrt((out ** 2).mean())
    if rms > 0.22:
        out *= 0.22 / rms
    return out


def main():
    ids = [a for a in sys.argv[1:]] or list(BOSSES)
    os.makedirs(OUT, exist_ok=True)
    for i in ids:
        tonic, mode, bpm, prog, seed, style = BOSSES[i]
        x = compose(tonic, mode, bpm, prog, seed, style)
        st = np.stack([x, np.roll(x, 90)], 1)                # a hair of stereo width
        path = os.path.join(OUT, f'music_boss_{i}_loop.wav')
        sf.write(path, st.astype(np.float32), SR, subtype='PCM_16')
        intro = os.path.join(OUT, f'music_boss_{i}_intro.wav')
        if os.path.exists(intro):                            # the old orchestral intros would play before the chiptune
            os.remove(intro)
            if os.path.exists(intro + '.meta'):
                os.remove(intro + '.meta')
        print(f'ok boss_{i}: {bpm} bpm {mode} {style} {len(x) / SR:.1f}s')


if __name__ == '__main__':
    main()
