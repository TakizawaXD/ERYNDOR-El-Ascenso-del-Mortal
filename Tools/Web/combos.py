"""Una hoja por personaje para la web: cada fila es un movimiento (reposo, paso, combo...), recortada al mismo hueco para que los pies no se muevan.
   python -X utf8 Tools/Web/combos.py <carpeta Characters>   ->  web/assets/img/combos/<id>.webp  y  web/assets/data/combos.json"""
import sys, glob, json, os
from PIL import Image
C = sys.argv[1]; WEB = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'web'); OUT = os.path.join(WEB, 'assets/img/combos'); os.makedirs(OUT, exist_ok=True)
PACK = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Nuevos sprites', 'Tiny RPG Character Asset Pack 01 v2.0 -Full 22 Characters', 'Characters(100x100 split)')
# heroe: personaje del paquete v2.0, golpes del combo (el ultimo movimiento, d, los encadena todos)
H = dict(knight=('Soldier', 'Attack01 Attack02 Attack03'), royal=('Knight', 'Attack01 Attack02 Attack03'), crusader=('Knight Templar', 'Attack01 Attack02 Attack03'), dark=('Armored Axeman', 'Attack01 Attack02 Attack03'), merc=('Soldier', 'Attack02 Attack01 Attack03'),
         mage=('Wizard', 'Attack01(With_magic_effects) Attack02(With_magic_effects)'), blade=('Swordsman', 'Attack01 Attack02 Attack3'), paladin=('Priest', 'Attack(With_magic_effects) Heal(With_magic_effects)'), ranger=('Archer', 'Attack01 Attack02'), samurai=('Soldier', 'Attack02 Attack01 Attack02'))
def pack(name, anim):
    F = cut(Image.open(f"{PACK}/{name}/{name}/{name}_{anim.replace('_', ' ')}.png").convert('RGBA'))
    if name == 'Soldier':                                                                       # el unico que trae la sombra pintada: un ovalo de un solo color a los pies
        for f in F:
            q = f.load(); y0 = f.getbbox()[3] - 5
            for y in range(y0, f.height):
                for x in range(f.width):
                    if abs(q[x, y][0] - 79) < 14 and abs(q[x, y][1] - 69) < 14 and abs(q[x, y][2] - 69) < 16: q[x, y] = (0, 0, 0, 0)
    return F
def cut(im):
    im.putalpha(im.getchannel('A').point(lambda v: 255 if v > 200 else 0)) if im.height == 100 else None       # sin la sombra pintada en el suelo
    c = im.height; return [im.crop((i * c, 0, i * c + c, c)) for i in range(im.width // c)]
def dye(frames):
    """El samurai del juego es ese soldado con armadura negra y cresta de fuego: el acero azulado pasa a esa rampa y lo demas se queda."""
    ramp = [(30, 24, 30), (74, 32, 36), (150, 40, 34), (236, 128, 52)]
    for f in frames:
        q = f.load()
        for y in range(f.height):
            for x in range(f.width):
                r, g, b, a = q[x, y]
                if a and b >= r - 6 and 30 < g < 205: q[x, y] = (*ramp[min(3, (g - 30) // 44)], a)
    return frames
B = dict(invocador='Invocador', gorgrak='BossOrcWarlord', coloso='BossFrostColossus', madre='BossBloodMother', diablo='HellDevil', arbol='VacioArbol', eco='VacioEco', sepulturero='VacioSepulturero', carcelero='VacioCarcelero', leviatan='VacioLeviatan', nadie='VacioNadie')
meta = {}
for who, folder in {**H, **B}.items():
    F = {}
    if who in H:
        name, hits = folder; hits = hits.split(); F['idle'] = pack(name, 'Idle'); F['walk'] = pack(name, 'Walk01' if name == 'Knight Templar' else 'Walk')
        for k, h in zip('abc', hits): F[k] = pack(name, h)
        F['d'] = [f for h in hits for f in pack(name, h)[1:-1]] + pack(name, hits[-1])[-1:]
        if who == 'samurai': F = {k: dye(v) for k, v in F.items()}
    else:
        for k, m in dict(idle='Idle', a='Attack', b='HeavyAttack', c='CastSpell', d='SpecialAttack', hurt='Hurt', death='Death').items(): F[k] = cut(Image.open(glob.glob(f'{C}/{folder}/*/{folder}_{m}_Right.png')[0]).convert('RGBA'))
    bb = [f.getbbox() for v in F.values() for f in v]; bb = [b for b in bb if b]; x0, y0, x1, y1 = min(b[0] for b in bb), min(b[1] for b in bb), max(b[2] for b in bb), max(b[3] for b in bb); w, h = x1 - x0, y1 - y0
    q = F['idle'][0].getbbox(); n = max(map(len, F.values())); S = Image.new('RGBA', (w * n, h * len(F)))
    for r, v in enumerate(F.values()):
        for i, f in enumerate(v): S.paste(f.crop((x0, y0, x1, y1)), (i * w, r * h))
    S.save(f'{OUT}/{who}.webp', lossless=True, method=6)
    meta[who] = dict(w=w, h=h, n=n, r=len(F), cx=(q[0] + q[2]) / 2 - x0, pies=q[3] - y0, alto=q[3] - q[1], ancho=q[2] - q[0], m={k: [r, len(v)] for r, (k, v) in enumerate(F.items())})
    if who in H:                                                                                  # tiras de 64x64 para las paginas de cuenta y perfil: los pies siempre en (35, 51)
        cx, feet = int((q[0] + q[2]) / 2), q[3]
        for end, k in ('', 'walk'), ('-idle', 'idle'):
            T = Image.new('RGBA', (64 * len(F[k]), 64))
            for i, f in enumerate(F[k]): T.paste(f.crop((cx - 35, feet - 51, cx + 29, feet + 13)), (i * 64, 0))
            T.save(os.path.join(WEB, f'assets/img/classes/{who}{end}.png'), optimize=True)
    print(who, S.size, os.path.getsize(f'{OUT}/{who}.webp') >> 10, 'KB', meta[who]['alto'], meta[who]['pies'], h)
json.dump(meta, open(os.path.join(WEB, 'assets/data/combos.json'), 'w'), separators=(',', ':'))
