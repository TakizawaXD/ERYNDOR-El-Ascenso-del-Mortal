"""GIF de los 27 jefes: uno con todos juntos y uno por jefe, con todas sus animaciones y sus efectos.   python -X utf8 jefes27_gif.py <salida>"""
import json, os, sys
from multiprocessing import Pool
from PIL import Image, ImageDraw, ImageFont
R = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); CH = R + '/Assets/Art/Characters/'; FX = R + '/Assets/Game/Resources/JefeFx/'
NAMES = dict(JefeFenrak='Fenrak', JefeGrommash='Grommash', JefeCentinela='El Centinela del Lago', JefeSenescal='El Senescal Caído', JefeMinoEscarcha='Minotauro de Escarcha', JefeAsterionTumbas='Asterión de las Tumbas', JefeCorazonMagma='El Corazón de Magma', JefeMorgra='Morgra',
  JefeReyLobo='El Rey Lobo', JefeAsterionEterno='Asterión el Eterno', JefeInfernal='El Infernal de Drakmor', JefeDemonioTorre='Demonio de la Torre', JefeReyCaido='El Rey Caído',
  JefeItzama='Itzamá', JefeArconte='Arconte de Obsidiana', JefeDamaBruma='La Dama de Brumagris', JefeUrsula='Úrsula', JefeMicelia='Micelia', JefeKragg='Kragg', JefeReyBruma='El Rey de Bruma', JefeEscamas='Escamas', JefeReinaEscarabajo='La Reina Escarabajo',
  JefeMinoAbismo='Minotauro del Abismo', JefeGuardiana='Guardiana de los Libros', JefeCarcelero='Carcelero de Almas', JefeCapatazMagma='El Capataz de Magma', JefeArchibrujo='El Archibrujo')
ACT = [('Idle', 'Reposo', 2), ('Walk', 'Caminar', 2), ('Run', 'Correr', 2), ('PrepareAttack', 'Preparar', 1), ('Attack', 'Ataque', 1), ('AttackRecovery', 'Recuperarse', 1), ('HeavyAttack', 'Golpe fuerte', 1), ('SpecialAttack', 'Ataque especial', 1), ('CastSpell', 'Conjuro', 1), ('Dodge', 'Esquivar', 1), ('Hurt', 'Herido', 1), ('Death', 'Muerte', 1)]
BG = (34, 38, 46)
def font(n):
    for f in ('C:/Windows/Fonts/segoeuib.ttf', 'C:/Windows/Fonts/arialbd.ttf'):
        if os.path.exists(f): return ImageFont.truetype(f, n)
def load(id):
    m = json.load(open(f'{CH}{id}/{id}_animations.json', encoding='utf8')); c = m['cell']; by = {x['name']: x for x in m['clips'] if x['dir'] == 'Right'}; o = {}
    for n, *_ in ACT:
        k = by[n]; im = Image.open(f'{CH}{id}/{k["file"]}').convert('RGBA'); w = im.width // c; o[n] = [im.crop((i % w * c, i // w * c, i % w * c + c, i // w * c + c)) for i in range(k['frames'])]
    return c, round(m['pivot'][1] * c), o
def strip(id, k):
    im = Image.open(f'{FX}{id}_{k}.png').convert('RGBA'); h = im.height; return [im.crop((i * h, 0, i * h + h, h)) for i in range(im.width // h)]
def tint(l): return sum(([(n, t, i)] for n, t, r in ACT for _ in range(r) for i in [None]), [])
def one(id):
    """cada jefe: a la izquierda se mueve, y sus propios efectos salen con sus golpes"""
    c, foot, A = load(id); bolt, boom, slash = strip(id, 'bolt'), strip(id, 'boom'), strip(id, 'slash'); W, H = c + 170, c + 40; gx, gy = c // 2 + 4, H - 30; out = []; f = font(15)
    for n, t, rep in ACT:
        for _ in range(rep):
            F = A[n]; extra = {'Attack': 2, 'HeavyAttack': 5, 'SpecialAttack': 6, 'CastSpell': 7}.get(n, 3 if n == 'Death' else 0)
            for i in range(len(F) + extra):
                im = Image.new('RGBA', (W, H), BG + (255,)); d = ImageDraw.Draw(im); d.ellipse((gx - 46, gy - 9, gx + 46, gy + 9), fill=(24, 27, 33, 255)); b = F[min(i, len(F) - 1)]; im.alpha_composite(b, (gx - c // 2, max(0, gy - (c - foot))))
                if n in ('Attack', 'HeavyAttack') and 0 <= (j := i - 1) < len(slash): im.alpha_composite(slash[j], (min(W - 112, gx + 30), max(0, gy - 110)))
                if n in ('HeavyAttack', 'CastSpell') and 0 <= (j := i - 3) < len(boom): im.alpha_composite(boom[j], (W - 134, gy - 114))
                if n == 'SpecialAttack' and 0 <= (j := i - 3): im.alpha_composite(bolt[j % len(bolt)], (min(W - 64, gx + 20 + j * 18), max(0, gy - 90)))
                d.text((8, 6), NAMES[id], font=f, fill=(255, 214, 120)); d.text((8, H - 24), t, font=f, fill=(220, 224, 232)); out.append(im.convert('RGB'))
    save([x.resize((W * 2, H * 2), 0) for x in out], f'{OUT}/{NAMES[id]}.gif', 95); return id, len(out)
def save(fr, path, ms):
    s = Image.new('RGB', (fr[0].width, fr[0].height * min(8, len(fr)))); [s.paste(fr[i * len(fr) // min(8, len(fr))], (0, i * fr[0].height)) for i in range(min(8, len(fr)))]
    p = s.quantize(255, method=Image.Quantize.MEDIANCUT, dither=0); q = [x.quantize(palette=p, dither=0) for x in fr]; q[0].save(path, save_all=True, append_images=q[1:], duration=ms, loop=0, optimize=False, disposal=1)
def row(a):
    ids, n, i, t = a; CW, CHh = 236, 206; im = Image.new('RGBA', (CW * 7, CHh * 4 + 40), BG + (255,)); d = ImageDraw.Draw(im); f, g = font(14), font(22)
    for k, id in enumerate(ids):
        if id not in LD: LD[id] = load(id)
        c, foot, A = LD[id]; x, y = k % 7 * CW + CW // 2, k // 7 * CHh + CHh - 24 + 36; b = A[n][min(i, len(A[n]) - 1)]; h = c - foot; b = b.crop((0, max(0, h - y), c, c)); im.alpha_composite(b, (max(0, x - c // 2), max(0, y - h))) if x >= c // 2 else im.alpha_composite(b.crop((c // 2 - x, 0, c, b.height)), (0, max(0, y - h)))
        d.text((x, y + 13), NAMES[id], font=f, fill=(214, 218, 226), anchor='mm')
    d.text((CW * 7 // 2, 20), 'LOS 27 JEFES  ·  ' + t.upper(), font=g, fill=(255, 214, 120), anchor='mm'); return im.convert('RGB')
LD = {}; OUT = sys.argv[1] if len(sys.argv) > 1 else '.'
if __name__ == '__main__':
    ids = list(NAMES); T = []; _, _, A = load(ids[0])
    for n, t, r in ACT: T += [(ids, n, i, t) for _ in range(r) for i in range(len(A[n]))] + ([(ids, n, len(A[n]) - 1, t)] * 4 if n == 'Death' else [])
    with Pool(3) as p:
        if '--uno' not in sys.argv: save(p.map(row, T, chunksize=10), f'{OUT}/LOS 27 JEFES.gif', 100); print('todos', len(T), flush=True)
        for r in p.imap(one, ids): print(*r, flush=True)
