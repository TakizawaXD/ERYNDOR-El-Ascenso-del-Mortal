"""El salon de los 27 jefes de la portada: una hoja por jefe (reposo, golpe fuerte y ataque especial), su rugido y la lista.
   python -X utf8 Tools/Web/jefes27.py <carpeta Assets del juego>"""
import sys, os, json
from PIL import Image
import soundfile as sf, numpy as np
A = sys.argv[1]; WEB = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'web'); J = json.load(open(f'{WEB}/assets/data/jefes.json', encoding='utf8')); D = f'{WEB}/assets/img/jefes'; S = f'{WEB}/assets/audio/rugidos'; os.makedirs(D, exist_ok=True); os.makedirs(S, exist_ok=True)
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'jefes.py'), encoding='utf8').read(); G = eval(src[src.index('G = [') + 4:src.index('pics, where')]); out = []; tot = 0
for title, L in G:
    for flag, art, name, place, *_ in L:
        if not art.startswith('Jefe'): continue
        m = json.load(open(f'{A}/Art/Characters/{art}/{art}_animations.json', encoding='utf8')); c = m['cell']; by = {x['name']: x for x in m['clips'] if x['dir'] == 'Right'}; R = []
        for n in ('Idle', 'HeavyAttack', 'SpecialAttack'):
            k = by[n]; im = Image.open(f'{A}/Art/Characters/{art}/{k["file"]}').convert('RGBA'); w = im.width // c; R.append([im.crop((i % w * c, i // w * c, i % w * c + c, i // w * c + c)) for i in range(k['frames'])])
        bb = [f.getchannel('A').getbbox() for r in R for f in r]; h = max(c // 2 - min(b[0] for b in bb), max(b[2] for b in bb) - c // 2); t = min(b[1] for b in bb); u = max(b[3] for b in bb); W, H = 2 * h, u - t; N = max(map(len, R)); o = Image.new('RGBA', (W * N, H * 3))
        for y, r in enumerate(R):
            for x, f in enumerate(r): o.paste(f.crop((c // 2 - h, t, c // 2 + h, u)), (x * W, y * H))
        p = f'{D}/{art[4:].lower()}.webp'; o.save(p, lossless=True, method=6); x, sr = sf.read(f'{A}/Game/Resources/WorldAudio/sfx_rugido_{art}.wav'); a = f'{S}/{art[4:].lower()}.mp3'; sf.write(a, x, sr, format='MP3', subtype='MPEG_LAYER_III', compression_level=.6); tot += os.path.getsize(p) + os.path.getsize(a)
        ib = R[0][0].getchannel('A').getbbox(); out.append(dict(id=art[4:].lower(), name=name, place=place, zone=title, w=W, h=H, n=[len(r) for r in R], cols=N))
json.dump(out, open(f'{WEB}/assets/data/jefes27.json', 'w', encoding='utf8'), ensure_ascii=False, separators=(',', ':')); print(len(out), 'jefes', tot >> 10, 'KB', max(o['w'] for o in out), max(o['h'] for o in out))
