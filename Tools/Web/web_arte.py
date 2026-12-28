"""Prepara el arte y la música de la web (1.2.0) a partir del juego.  python -X utf8 Tools/Web/web_arte.py [raíz del juego]
Portada: las mismas capas que la pantalla de título (Resources/Titulo). Jefes: hojas propias (gigantes.py, invocador.py, bestias.py)."""
import glob, json, math, os, sys
from PIL import Image, ImageEnhance, ImageFilter
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); WEB = os.path.join(HERE, '..', '..', 'web')
G = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, '..', '..'); IMG = os.path.join(WEB, 'assets', 'img')
R = os.path.join(G, 'Assets/Game/Resources'); T = os.path.join(R, 'Titulo'); C = os.path.join(G, 'Assets/Art/Characters')
what = sys.argv[2:] or ['portada', 'jefes', 'mapa', 'capturas', 'musica']
def out(*p):
    f = os.path.join(IMG, *p); os.makedirs(os.path.dirname(f), exist_ok=True); return f
def art(n): return Image.open(os.path.join(T, n + '.bytes'))
STAIR = [(1173, 396), (1115, 422), (1047, 474), (1106, 528), (1014, 564), (1078, 619), (978, 650), (1015, 693)]

if 'portada' in what:
    bg = art('fondo').convert('RGB'); bg.save(out('portada', 'fondo.webp'), quality=90, method=6)
    a, b = art('mover1').convert('RGB'), art('mover2').convert('RGB')          # los mapas de movimiento, sin pérdida
    m = Image.new('RGB', (836, 940)); m.paste(a, (0, 0)); m.paste(b, (0, 470)); m.save(out('portada', 'mover.png'), optimize=True)
    names = ['cristales', 'letras', 'halo', 'ventanas'] + ['piedra%d' % i for i in range(8)]
    pos = {'cristales': (60, 0), 'letras': (148, 108), 'halo': (1066, 22), 'ventanas': (1150, 440)}; pos.update({'piedra%d' % i: s for i, s in enumerate(STAIR)})
    W, x, y, h, place = 1048, 4, 4, 0, {}
    for n in names:
        w, hh = art(n).size
        if x + w + 4 > W: x, y, h = 4, y + h + 4, 0
        place[n] = (x, y, w, hh); x += w + 4; h = max(h, hh)
    at = Image.new('RGBA', (W, y + h + 4))
    for n, (px, py, w, hh) in place.items(): at.paste(art(n).convert('RGBA'), (px, py))
    at.save(out('portada', 'capas.webp'), quality=92, method=6, exact=True)
    os.makedirs(os.path.join(WEB, 'assets/data'), exist_ok=True)
    json.dump({'size': at.size, 'layers': {n: {'src': place[n], 'at': pos[n]} for n in names}}, open(os.path.join(WEB, 'assets/data/portada.json'), 'w'))
    full = bg.convert('RGBA')
    for i, s in enumerate(STAIR): full.alpha_composite(art('piedra%d' % i).convert('RGBA'), s)
    full = full.convert('RGB'); full.save(out('portada', 'quieta.webp'), quality=80, method=6)
    # la portada en vertical (teléfono): el título arriba y la escena debajo, igual que la mezcla del shader de la web
    clean = bg.copy(); y0, y1 = 0, 424; strip = bg.crop((1548, y0, 1672, y1)).resize((186, y1 - y0), Image.NEAREST); fill = Image.new('RGB', (420, y1 - y0))
    for n in range(3): fill.paste(strip if n % 2 else strip.transpose(Image.FLIP_LEFT_RIGHT), (420 - 186 * (n + 1), 0))
    dim = np.asarray(fill, float) * (0.35 + 0.5 * np.linspace(0, 1, 420))[None, :, None]; fill = Image.fromarray(dim.astype('uint8'))
    mk = np.ones((y1 - y0, 420)); mk[:, -26:] = np.linspace(1, 0, 26); mk[-60:] *= np.linspace(1, 0, 60)[:, None]; clean.paste(fill, (678, 0), Image.fromarray((mk * 255).astype('uint8')))
    # el título (1036x430) y la escena sin él (912x901): una sola textura para la portada vertical
    LX, SX = (86, 0, 1122, 430), (760, 40, 1672, 941); tall = Image.new('RGB', (1036, 1331), (13, 7, 16)); tall.paste(bg.crop(LX), (0, 0)); tall.paste(clean.crop(SX), (0, 430)); tall.save(out('portada', 'fondo-vertical.webp'), quality=90, method=6)
    st = clean.convert('RGBA')
    for i, q in enumerate(STAIR): st.alpha_composite(art('piedra%d' % i).convert('RGBA'), q)
    PW, PH = 780, 1240; logo = bg.crop(LX).resize((PW, 324), Image.LANCZOS); sc = st.convert('RGB').crop(SX).resize((PW, 771), Image.LANCZOS); top = 250
    p = Image.new('RGB', (PW, PH), (13, 7, 16)); p.paste(sc, (0, top)); a = np.ones((324, PW)); a[-74:] = np.linspace(1, 0, 74)[:, None]
    p.paste(logo, (0, 0), Image.fromarray((a * 255).astype('uint8'))); g = np.asarray(p).astype(float); e = top + 771; g[e - 150:e] = g[e - 150:e] * np.linspace(1, 0, 150)[:, None, None] + np.array([13, 7, 16]) * np.linspace(0, 1, 150)[:, None, None]
    Image.fromarray(g.astype('uint8')).save(out('portada', 'quieta-vertical.webp'), quality=78, method=6)
    og = full.crop((0, 32, 1672, 910)).resize((1200, 630), Image.LANCZOS); og.save(os.path.join(WEB, 'og.jpg'), quality=86, optimize=True)
    print('portada', at.size)

if 'jefes' in what:
    meta = {}
    for id_, c in dict(invocador='Invocador', gorgrak='BossOrcWarlord', coloso='BossFrostColossus', madre='BossBloodMother', diablo='HellDevil', arbol='VacioArbol', eco='VacioEco', sepulturero='VacioSepulturero', carcelero='VacioCarcelero', leviatan='VacioLeviatan', nadie='VacioNadie').items():
        j = json.load(open(glob.glob(f'{C}/{c}/*_animations.json')[0], encoding='utf8')); cell = j['cell']; e = {}
        S = {'quieto': Image.open(f'{C}/{c}/Idle/{c}_Idle_Right.png').convert('RGBA'), 'ataque': Image.open(f'{C}/{c}/Attack/{c}_Attack_Right.png').convert('RGBA')}
        boxes = [s.crop((i * cell, 0, i * cell + cell, cell)).getbbox() for s in S.values() for i in range(s.width // cell)]; boxes = [b for b in boxes if b]
        x0, y0, x1, y1 = min(b[0] for b in boxes), min(b[1] for b in boxes), max(b[2] for b in boxes), max(b[3] for b in boxes); w, h = x1 - x0, y1 - y0
        q = S['quieto'].crop((0, 0, cell, cell)).getbbox(); e = {'w': w, 'h': h, 'cx': (q[0] + q[2]) / 2 - x0, 'alto': q[3] - q[1]}
        for k, s in S.items():
            n = s.width // cell; o = Image.new('RGBA', (w * n, h))
            for i in range(n): o.paste(s.crop((i * cell + x0, y0, i * cell + x1, y1)), (i * w, 0))
            o.save(out('jefes', f'{id_}-{k}.webp'), lossless=True, method=6); e[k] = n
        f = S['quieto'].crop(q); f.save(out('jefes', f'{id_}.webp'), lossless=True, method=6); meta[id_] = e
    json.dump(meta, open(os.path.join(WEB, 'assets/data/jefes.json'), 'w')); print('jefes', meta)

if 'mapa' in what:
    m = Image.open(f'{R}/South/world_full_map.png').convert('RGB'); land = Image.open(f'{R}/Reinos/tierra_mapa.bytes').convert('RGBA')
    X, Y = 240, 230; W, H = 960, 1350; o = Image.new('RGB', (W, H), land.convert('RGB').getpixel((2, 2))); o.paste(m, (X, Y)); o.paste(land, (0, 0), land)
    for l in open(f'{R}/Reinos/tierra.txt', encoding='utf8'):
        if l.startswith('GRID'): break
        if l.startswith('CITY'):
            p = l.split(); t = Image.open(f'{R}/Reinos/{p[1]}/mapa.bytes').convert('RGBA').resize((122, 108), 0); o.paste(t, (int(p[2]) + X, int(p[3]) + Y), t); print(p[1], round((int(p[2]) + X + 61) / W * 100, 1), round((int(p[3]) + Y + 54) / H * 100, 1))
    o.save(out('mapa-mundo.webp'), quality=88, method=6)

if 'capturas' in what:
    for f in glob.glob(os.path.join(HERE, '..', '..', 'Documentation/readme/capturas/*.webp')):
        im = Image.open(f).convert('RGB'); n = os.path.basename(f)
        if n == 'portada.webp': continue
        im.save(out('capturas', n), quality=84, method=6); im.resize((640, 360), Image.LANCZOS).save(out('capturas', n.replace('.webp', '-sm.webp')), quality=80, method=6)

if 'musica' in what:
    import soundfile as sf
    for n, f in dict(menu=f'{R}/Musica/music_menu_loop.ogg', reinos=f'{R}/Musica/music_reino_valtherion_loop.ogg', camp=f'{R}/Musica/music_camp_loop.ogg', jefe=f'{G}/Assets/Game/Audio/Music/music_boss_I_loop.wav', infierno=f'{G}/Assets/Game/Audio/Music/music_hell_loop.wav', vacio=f'{G}/Assets/Game/Audio/Music/music_boss_V_M_loop.wav').items():
        d, r = sf.read(f, always_2d=True); g = os.path.join(WEB, 'assets/audio', n + '.mp3')
        with sf.SoundFile(g, 'w', r, d.shape[1], 'MPEG_LAYER_III', format='MP3', compression_level=0.7, bitrate_mode='VARIABLE') as s:
            for i in range(0, len(d), r): s.write(d[i:i + r])
        print(n, round(len(d) / r, 1), 's', os.path.getsize(g) // 1024, 'KB')
