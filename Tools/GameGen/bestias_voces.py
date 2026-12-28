"""Las voces de los monstruos (2026-12-26): cada familia tiene su garganta. idle (grunido suelto), alert, attack, hurt, die; y un rugido propio por jefe.
  python Tools/GameGen/bestias_voces.py  -> Assets/Game/Resources/WorldAudio/sfx_vox_<familia>_<acto>[_1].wav y sfx_rugido_<jefe>.wav   (MonsterVoices.cs elige)"""
import os, sys
from multiprocessing import Pool
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from synth import SR, write_wav, secs, lowpass, highpass, biquad, softclip, reverb  # noqa: E402
from sfx2 import voice, env, mixall, at, msum, norm, N, tone_sweep  # noqa: E402
OUT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Game', 'Resources', 'WorldAudio'))
ACTS = ('idle', 'alert', 'attack', 'hurt', 'die'); DUR = dict(idle=1.1, alert=1.0, attack=.5, hurt=.32, die=1.25)
#          curva del tono y de la boca de cada acto, relativas al tono de la familia
CUR = dict(idle=[(0, .8), (.4, .9), (1, .7)], alert=[(0, .8), (.25, 1.35), (.7, 1.2), (1, .75)], attack=[(0, 1.1), (.3, 1.5), (1, .9)], hurt=[(0, 1.9), (.4, 1.6), (1, 1.1)], die=[(0, 1.6), (.3, 1.3), (1, .45)])
VOW = dict(idle=[(0, 'u'), (.5, 'o'), (1, 'u')], alert=[(0, 'o'), (.3, 'aa'), (1, 'o')], attack=[(0, 'o'), (.35, 'aa'), (1, 'a')], hurt=[(0, 'a'), (1, 'o')], die=[(0, 'aa'), (.5, 'o'), (1, 'u')])
def rn(s): return np.random.default_rng(s)
def flap(x, hz, depth, s=0):      # el temblor de la garganta: lo que hace que un tono sea un grunido
    t = secs(len(x)); j = lowpass(rn(s).uniform(-1, 1, len(x)), 12) * 6; ph = 2 * np.pi * np.cumsum(hz * (1 + .25 * j)) / SR; return x * (1 - depth * (.5 + .5 * np.sin(ph)) ** 1.6)
def garganta(act, v, f, scale, hz=28, depth=.7, rough=1., breath=.35, sub=.5, dur=1., cur=None, vow=None, drive=1.8, s=0):
    d = DUR[act] * dur * (1 + .12 * v); c = [(t, f * k * (1 + .07 * v)) for t, k in (cur or CUR[act])]; w = vow or VOW[act]; s = s + v * 13 + ACTS.index(act) * 101
    x = voice(c, w, d, s, breath, rough=rough, scale=scale); x = x / (np.abs(x).max() + 1e-9)
    if sub: y = voice([(t, h * .5) for t, h in c], w, d, s + 7, .1, rough=rough * .8, scale=scale * .8); x = x + sub * y / (np.abs(y).max() + 1e-9)
    x = flap(x, hz * (1.35 if act == 'attack' else .75 if act == 'idle' else 1), depth * (.6 if act == 'hurt' else 1), s); return env(softclip(x * drive, 1.6), .05 if act == 'idle' else .012, d * (.45 if act != 'attack' else .35))
def soplo(d, f, q, s, a=.02, r=None): return env(biquad(N(d, s), 'bp', f, q), a, r or d * .6)
def siseo(d, s, f=4200): x = highpass(N(d, s), f); return env(x * (.7 + .3 * lowpass(rn(s).uniform(-1, 1, len(x)), 18) * 5), .05, d * .5)
def clics(d, n, s, f=(1800, 4200), dec=.012, even=False):
    r = rn(s); return msum(at(env(biquad(N(.05, s + i), 'bp', r.uniform(*f), 4), .001, dec * 3) * r.uniform(.4, 1), (i / n * d if even else r.uniform(0, d))) for i in range(n))
def golpe(f0, f1, d): return env(tone_sweep(f0, f1, d), .002, d * .8)
def con(x, *l): return mixall(x, *l)
def lobo(a, v):
    if a == 'alert':      # aullido
        d = 1.5 + .2 * v; return env(voice([(0, 230), (.18, 430 + 30 * v), (.6, 445 + 30 * v), (1, 270)], [(0, 'u'), (.3, 'o'), (1, 'u')], d, 40 + v, .12, rough=.15, scale=.95), .08, .5)
    if a == 'hurt': return env(voice([(0, 700), (.3, 980 + 60 * v), (1, 520)], [(0, 'a'), (1, 'e')], .24, 44 + v, .2, rough=.3, scale=1.2), .006, .12)
    if a == 'die': return env(voice([(0, 620), (.3, 520), (1, 210)], [(0, 'e'), (.5, 'u')], 1.1, 47 + v, .25, rough=.4, scale=1.05), .02, .6)
    return garganta(a, v, 92, .82, 32, .85, 1.3, .5, .4, s=50)
def felino(a, v):
    if a in ('attack', 'alert'): x = garganta(a, v, 150, 1.05, 38, .6, 1.4, .9, .35, s=60); return con(x, siseo(len(x) / SR, 61 + v, 2600) * .5)
    return garganta(a, v, 118 if a != 'hurt' else 230, .95, 26, .8, 1.1, .5, .3, s=63)
def oso(a, v): x = garganta(a, v, 66, .62, 24, .7, 1.5, .5, .7, 1.2, s=70); return con(x, soplo(len(x) / SR, 420, 1.1, 71 + v) * .4)
def toro(a, v):
    if a == 'idle': return con(soplo(.42, 700, 1, 80 + v), at(soplo(.5, 560, 1, 82 + v), .5), garganta('idle', v, 58, .6, 20, .8, s=83) * .5)      # resopla
    x = garganta(a, v, 98, .66, 21, .45, .9, .3, .8, 1.25, vow=[(0, 'u'), (.25, 'o'), (.6, 'aa'), (1, 'u')], s=84); return con(x, soplo(.22, 800, 1, 85 + v) * .6)
def ciervo(a, v): return garganta(a, v, 210, .9, 17, .5, .7, .4, .5, cur=CUR['die'] if a == 'alert' else None, s=90)
def mamut(a, v):
    if a in ('alert', 'attack'): d = 1.2 if a == 'alert' else .7; x = voice([(0, 280), (.15, 520 + 40 * v), (.7, 560), (1, 330)], [(0, 'u'), (.3, 'e'), (1, 'o')], d, 95 + v, .25, rough=.6, scale=.8); return con(env(softclip(x * 2, 2), .03, d * .4), garganta(a, v, 48, .5, 18, .6, s=96) * .6)
    return garganta(a, v, 46, .5, 16, .7, 1.2, .4, .9, 1.3, s=97)
def reptil(a, v):
    if a == 'idle': return env(flap(garganta('idle', v, 44, .6, 14, .95, s=100), 11, .9), .1, .5)      # el ronroneo grave del caiman
    x = garganta(a, v, 74, .7, 30, .7, 1.5, .8, .5, s=101); return con(x, siseo(len(x) / SR * 1.2, 102 + v, 3200) * .8)
def dragon(a, v): x = garganta(a, v, 72, .5, 27, .55, 1.6, .7, .9, 1.4, s=110, drive=2.6); return con(x, soplo(len(x) / SR, 900, .7, 111 + v, .1) * .5, golpe(80, 34, .6) * .5)
def insecto(a, v):
    d = DUR[a] * .9; n = {'idle': 9, 'alert': 26, 'attack': 18, 'hurt': 9, 'die': 22}[a]; z = voice([(0, 190), (.5, 260 if a != 'die' else 150), (1, 170 if a != 'die' else 60)], [(0, 'e'), (1, 'a')], d, 120 + v, .4, rough=1.6, scale=1.9, src='pulse'); return con(clics(d, n, 121 + v, even=a != 'die') * 1.2, env(flap(z, 48, .9), .02, d * .5) * (.25 if a == 'idle' else .6))
def avispa(a, v): d = DUR[a]; k = dict(idle=1, alert=1.25, attack=1.6, hurt=1.9, die=.8)[a]; z = voice([(0, 170 * k), (.3, 215 * k), (1, 160 * k if a != 'die' else 50)], [(0, 'e'), (1, 'e')], d, 130 + v, .15, rough=.5, scale=2.0, src='pulse'); return env(flap(z, 24, .3), .05, d * .5)
def rata(a, v):
    r = rn(140 + v); n = dict(idle=2, alert=4, attack=3, hurt=1, die=3)[a]; return msum(at(env(voice([(0, 1100), (.4, r.uniform(1500, 2100)), (1, 1000 if a != 'die' else 500)], [(0, 'e'), (1, 'e')], .11 + (.12 if a == 'die' else 0), 141 + i + v * 9, .2, rough=.6, scale=1.6), .004, .06), i * .13) for i in range(n))
def rana(a, v): d = DUR[a] * .8; x = garganta(a, v, 105, .75, 42 if a != 'idle' else 22, .95, .8, .2, .6, .8, vow=[(0, 'o'), (.5, 'aa'), (1, 'o')], s=150); return con(x, golpe(260, 90, .12) * .5)
def buitre(a, v): x = garganta(a, v, 420, 1.35, 55, .8, 1.8, .9, .2, .8, s=160); return highpass(x, 300)
def murcielago(a, v): n = dict(idle=2, alert=5, attack=3, hurt=1, die=4)[a]; return msum(at(env(voice([(0, 2300), (.3, 3000 + 200 * v), (1, 1700)], [(0, 'e'), (1, 'e')], .07, 170 + i + v * 7, .3, rough=.5, scale=1.9), .002, .04), i * .085) for i in range(n))
def gusano(a, v): d = DUR[a] * 1.3; x = garganta(a, v, 52, .8, 19, .9, 1.9, 1.0, .8, 1.3, s=180); return con(x, env(lowpass(N(d, 181 + v), 140), .1, d * .5) * 3, clics(d, 14, 182 + v, (600, 1800)) * .5, 0 * x if a != 'attack' else siseo(.5, 183, 2000))
def hueso(a, v):
    d = DUR[a] * .9; n = dict(idle=5, alert=12, attack=8, hurt=6, die=18)[a]; r = rn(190 + v + ACTS.index(a) * 5); g = msum(at(env(biquad(N(.09, 191 + i), 'bp', r.uniform(700, 2100), 14), .001, .06) * r.uniform(.4, 1), r.uniform(0, d) ** 1.0) for i in range(n)) * 2.2; return con(g, garganta(a, v, 120, 1.15, 34, .7, .7, 1.4, .2, .9, s=192) * (.35 if a == 'idle' else .6))
def espectro(a, v):
    d = DUR[a] * 1.5; f = dict(idle=240, alert=330, attack=410, hurt=520, die=380)[a] * (1 + .08 * v); m = msum(env(voice([(0, f * k * .8), (.4, f * k * 1.2), (1, f * k * (.7 if a != 'die' else .4))], [(0, 'u'), (.5, 'a'), (1, 'u')], d, 200 + i + v * 5, .6, rough=.12, scale=1 + .1 * i), .15 if a != 'attack' else .03, d * .5) for i, k in enumerate((1, 1.06, .5))); return con(m, soplo(d, 1500, 2, 203 + v, d * .3) * .6)
def piedra(a, v): d = DUR[a] * 1.1; r = rn(210 + v + ACTS.index(a)); g = msum(at(env(biquad(N(.16, 211 + i), 'bp', r.uniform(160, 620), 3), .004, .12) * r.uniform(.5, 1), i * d / 11) for i in range(11)) * 2; return con(g, garganta(a, v, 42, .42, 15, .6, 1.2, .3, .9, 1.1, s=212) * .9, golpe(95, 38, .3) * (.9 if a in ('attack', 'die') else .3))
def cristal(a, v): r = rn(220 + v + ACTS.index(a)); n = dict(idle=4, alert=9, attack=7, hurt=5, die=16)[a]; t = lambda f, d: np.sin(2 * np.pi * f * secs(int(d * SR))) * np.exp(-secs(int(d * SR)) / (d / 4)); return con(msum(at(t(r.uniform(1300, 4600), .5) * r.uniform(.2, .6), r.uniform(0, DUR[a] * .8)) for i in range(n)), piedra(a, v) * .7)
def magma(a, v): d = DUR[a] * 1.2; r = rn(230 + v); b = msum(at(golpe(r.uniform(70, 130), r.uniform(180, 320), .12) * r.uniform(.4, 1), r.uniform(0, d * .85)) for i in range(9)); return con(garganta(a, v, 50, .45, 17, .7, 1.7, .6, .9, 1.2, s=231), b * .8, clics(d, 16, 232 + v, (1500, 5000), .006) * .6)
def hongo(a, v): d = DUR[a] * 1.1; return con(garganta(a, v, 130, .7, 13, .8, .9, 1.6, .4, 1.1, vow=[(0, 'o'), (.5, 'u'), (1, 'o')], s=240) * .7, soplo(d, 520, .8, 241 + v, d * .3) * .9, msum(at(golpe(420 + 60 * k, 700, .05) * .4, k * d / 6) for k in range(5)))
def limo(a, v): d = DUR[a] * .7; r = rn(250 + v + ACTS.index(a)); return con(msum(at(golpe(r.uniform(120, 260), r.uniform(360, 700), .1) * r.uniform(.5, 1), i * d / 7) for i in range(7)), env(lowpass(N(d, 251 + v), 700), .03, d * .5) * .7)
def carne(a, v): x = garganta(a, v, 82, .72, 20, .8, 1.6, .7, .6, 1.1, s=260); return con(x, limo(a, v) * .55)
def tentaculo(a, v): d = DUR[a]; return con(limo(a, v), garganta(a, v, 38, .5, 9, .9, .8, .5, .9, s=270) * .8, env(biquad(N(d, 271 + v), 'bp', 380, 3), .1, d * .5) * .8)
def diablillo(a, v):
    if a in ('idle', 'alert'): n = 4 if a == 'idle' else 6; return msum(at(env(voice([(0, 480 - 25 * i), (.4, 560 - 25 * i), (1, 380)], [(0, 'e'), (1, 'a')], .1, 280 + i + v * 9, .3, rough=1.1, scale=1.45), .005, .06), i * .115) for i in range(n))      # se rie
    return garganta(a, v, 330, 1.4, 44, .6, 1.3, .5, .2, .8, s=285)
def ojo(a, v): d = DUR[a]; t = secs(int(d * SR)); f = dict(idle=70, alert=95, attack=150, hurt=210, die=120)[a]; z = np.sin(2 * np.pi * np.cumsum(f * (1 + .12 * np.sin(2 * np.pi * 7 * t))) / SR + 2.4 * np.sin(2 * np.pi * f * 2.76 * t)); return con(env(z, .06, d * .5) * .7, limo(a, v) * .5, espectro(a, v)[:int(d * SR)] * .3)
def orco(a, v): return garganta(a, v, 88, .72, 26, .65, 1.2, .35, .6, vow=[(0, 'u'), (.4, 'aa'), (1, 'o')], s=290)
def demonio(a, v): x = garganta(a, v, 60, .56, 31, .7, 1.7, .5, .9, 1.15, s=300, drive=2.8); return con(x, siseo(len(x) / SR, 301 + v, 3600) * .35)
def caballero(a, v): x = garganta(a, v, 105, .85, 18, .35, .6, .4, .4, .9, s=310); return softclip(con(x, biquad(x, 'bp', 620, 5) * 2.4), 1.5)      # la voz dentro del yelmo
def dama(a, v): x = garganta(a, v, 235, 1.12, 24, .4, .5, .7, .25, 1.1, s=320); return con(x, espectro(a, v) * .35)
FAM = {f.__name__: f for f in (lobo, felino, oso, toro, ciervo, mamut, reptil, dragon, insecto, avispa, rata, rana, buitre, murcielago, gusano, hueso, espectro, piedra, cristal, magma, hongo, limo, carne, tentaculo, diablillo, ojo, orco, demonio, caballero, dama)}
# ---------------------------------------------------------------- el rugido de cada jefe: su garganta mas grave y larga, y lo que lleva encima
def lento(x, k): i = np.arange(0, len(x) - 1, k); return np.interp(i, np.arange(len(x)), x)      # k < 1: mas grande
def metal(fs, d, s): t = secs(int(d * SR)); return sum(np.sin(2 * np.pi * f * t + i) * np.exp(-t / (d / (3 + i))) / (1 + i * .5) for i, f in enumerate(fs))
def cadenas(d, s): r = rn(s); return msum(at(metal([r.uniform(1500, 2300), r.uniform(2900, 4100)], .12, s) * r.uniform(.3, .8), i * d / 14 + r.uniform(0, .04)) for i in range(14))
def fuego(d, s): return mixall(clics(d, 40, s, (1500, 6000), .005) * .8, env(lowpass(N(d, s + 1), 500), .1, d * .5) * 1.4)
def agua(d, s): r = rn(s); return mixall(env(biquad(N(d, s), 'bp', 900, .7), .15, d * .5), msum(at(golpe(r.uniform(260, 500), r.uniform(700, 1300), .05) * .5, r.uniform(0, d)) for i in range(18)))
def campana(f, d=2.0): return metal([f, f * 2.0, f * 2.76, f * 5.4], d, 0)
def hojas(d, s): x = highpass(N(d, s), 3000); return env(x * (lowpass(rn(s).uniform(-1, 1, len(x)), 9) * 9).clip(0, 1), .1, d * .4)
def motor(d, s): return msum(at(env(biquad(N(.09, s + i), 'bp', 320, 4), .002, .07) * 2 + 0, i * .1) for i in range(int(d / .1)))
J = dict(JefeFenrak=(lobo, .62, lambda: con(lento(garganta('alert', 0, 80, .6, 30, .8, 1.5, s=400), .8), siseo(1.4, 401) * .25)), JefeGrommash=(orco, .72, lambda: cadenas(.8, 402) * .3), JefeCentinela=(piedra, .7, lambda: agua(1.6, 403) * .8), JefeSenescal=(caballero, .7, lambda: con(campana(196) * .5, hueso('alert', 0) * .5)), JefeMinoEscarcha=(toro, .72, lambda: cristal('alert', 0) * .5), JefeAsterionTumbas=(toro, .64, lambda: con(hojas(1.6, 405) * .6, campana(147) * .3)), JefeCorazonMagma=(magma, .62, lambda: con(golpe(70, 30, .3) * 1.6, at(golpe(70, 30, .3) * 1.3, .32), fuego(1.6, 406) * .5)), JefeMorgra=(dama, .62, lambda: con(tentaculo('alert', 0) * .7, agua(1.5, 407) * .5)),
    JefeAsterionEterno=(toro, .56, lambda: con(campana(110) * .6, campana(165) * .4)), JefeInfernal=(dragon, .72, lambda: con(fuego(2, 409) * .7, cadenas(1.2, 410) * .25)), JefeDemonioTorre=(demonio, .66, lambda: msum(at(metal([1900, 3300], .08, 1) * .4, i * .25) for i in range(7))), JefeReyCaido=(caballero, .58, lambda: con(espectro('alert', 0) * .5, campana(98) * .5)), JefeReyLobo=(lobo, .5, lambda: con(hojas(2, 413) * .5, lento(garganta('alert', 1, 74, .55, 26, .8, 1.5, s=414), .7))),
    JefeItzama=(felino, .6, lambda: con(msum(at(golpe(150, 70, .16), i * .19) for i in range(6)) * .8, hojas(1.5, 415) * .3)), JefeArconte=(demonio, .6, lambda: cristal('die', 1) * .6), JefeDamaBruma=(dama, .8, lambda: espectro('alert', 1) * .9), JefeMicelia=(hongo, .62, lambda: con(espectro('idle', 0) * .4, siseo(1.4, 417, 5000) * .3)), JefeKragg=(piedra, .66, lambda: con(motor(1.6, 418) * .5, orco('alert', 1) * .7)), JefeReyBruma=(espectro, .62, lambda: con(campana(131) * .5, caballero('alert', 1) * .6)), JefeEscamas=(reptil, .6, lambda: agua(1.8, 420)), JefeReinaEscarabajo=(insecto, .55, lambda: con(avispa('alert', 0) * .5, garganta('alert', 0, 60, .6, 40, .9, 1.6, s=421))), JefeUrsula=(oso, .7, lambda: con(hojas(1.6, 422) * .4, lento(lobo('idle', 1), .7) * .6)),
    JefeMinoAbismo=(toro, .48, lambda: con(demonio('alert', 1), cadenas(1.6, 423) * .3)), JefeGuardiana=(dama, .7, lambda: con(msum(at(env(highpass(N(.12, 424 + i), 1800), .01, .09) * .6, i * .13) for i in range(9)), reptil('alert', 0) * .5)), JefeCarcelero=(caballero, .52, lambda: con(cadenas(2, 425) * .7, espectro('die', 1) * .4)), JefeCapatazMagma=(magma, .54, lambda: con(motor(1.8, 426) * .7, msum(at(metal([620, 1240, 2100], .4, 2) * .5, i * .6) for i in range(3)))), JefeArchibrujo=(demonio, .74, lambda: con(msum(at(espectro('idle', i % 2) * .4, i * .2) for i in range(3)), campana(87) * .4)))
def corta(x): m = min(len(x), int(.02 * SR)); x = np.array(x, float); x[-m:] *= np.linspace(1, 0, m); return x
def one(j):
    k, n, i = j
    if k == 'v': x = norm(corta(FAM[n](i[0], i[1])), dict(idle=.5, alert=.8, attack=.75, hurt=.65, die=.8)[i[0]]); f = f'sfx_vox_{n}_{i[0]}' + (f'_{i[1]}' if i[1] else '')
    else: g, z, extra = J[n]; b = lento(g('alert', 0), z); b = b / np.abs(b).max(); e = extra(); m = con(b, e / (np.abs(e).max() + 1e-9) * .55); y = np.concatenate([m, np.zeros(int(.7 * SR))]); y = softclip(y * 1.3, 1.3) + reverb(y, .8) * .5; x = norm(corta(y), .92); f = f'sfx_rugido_{n}'
    write_wav(os.path.join(OUT, f + '.wav'), x); sp = np.abs(np.fft.rfft(x)) ** 2; fr = np.fft.rfftfreq(len(x), 1 / SR); return f, round(len(x) / SR, 2), int((sp * fr).sum() / sp.sum()), bool(np.isfinite(x).all()), round(float(np.sqrt((x ** 2).mean())), 3)
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); jobs = [('v', n, (a, v)) for n in FAM for a in ACTS for v in range(2)] + [('j', n, 0) for n in J]
    with Pool(3) as p: R = p.map(one, jobs, chunksize=6)
    print(len(R), 'voces; malas', [r for r in R if not r[3] or r[4] < .02]); print(*[f'{r[0][8:]} {r[1]}s {r[2]}Hz' for r in R if r[0].endswith('alert') or 'rugido' in r[0]], sep=' | ')
