"""Pone al dia la pagina Documentation/Combos con lo que dice el juego: figuras (img/*.webp) y nombres de combos y habilidades (clases.js).
   python Tools/CharAnim/pagina_combos.py"""
import json, os, re
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(os.path.dirname(HERE)); DOC = os.path.join(ROOT, 'Documentation', 'Combos'); CODE = os.path.join(ROOT, 'Assets', 'Game', 'Scripts')
FIG = dict(dark='HeroBerserker', mage='HeroArchmage', maga='HeroSorceress', merc='HeroMercenary'); ROWS = [('idle', 'Idle', 'Idle'), ('walk', 'Walk', 'Walk'), ('a', 'Attack', 'Attack2'), ('b', 'Attack', 'Attack3'), ('d', 'Attack', 'HeavyAttack')]
meta = {}
for who, h in FIG.items():
    strips = [Image.open(os.path.join(HERE, 'figuras', h, d, f'{h}_{a}_Right.png')).convert('RGBA') for _, d, a in ROWS]; c = strips[0].height
    im = Image.new('RGBA', (max(s.width for s in strips), c * len(strips))); [im.paste(s, (0, i * c)) for i, s in enumerate(strips)]
    im.save(os.path.join(DOC, 'img', who + '.webp'), lossless=True); box = strips[0].crop((0, 0, c, c)).getbbox()
    meta[who] = dict(w=c, h=c, n=im.width // c, r=len(strips), cx=c / 2, pies=box[3], alto=box[3] - box[1], ancho=box[2] - box[0], m={k: [i, strips[i].width // c] for i, (k, _, _) in enumerate(ROWS)})
# la Arquera con la cuchilla: su figura sale de la hoja de combos
s = Image.open(os.path.join(DOC, 'hojas', 'HeroRangerKnife.png')).convert('RGBA'); c = s.width // 9; v = s.height // c // 9; f = lambda combo, i: s.crop((i * c, combo * v * c, i * c + c, combo * v * c + c))
im = Image.new('RGBA', (c * 8, c * 5)); K = dict(idle=[(0, 0)] * 2, walk=[(0, 0)] * 8, a=[(1, i) for i in range(8)], b=[(0, i) for i in range(8)], d=[(5, i) for i in range(8)])
for r, (k, fr) in enumerate(K.items()): [im.paste(f(*x), (i * c, r * c)) for i, x in enumerate(fr)]
im.save(os.path.join(DOC, 'img', 'knife.webp'), lossless=True); box = f(0, 0).getbbox(); meta['knife'] = dict(w=c, h=c, n=8, r=5, cx=c / 2, pies=c - (12 if v == 3 else 26), alto=box[3] - box[1], ancho=box[2] - box[0], m={k: [i, len(x)] for i, (k, x) in enumerate(K.items())})
low = lambda s: s[0] + s[1:].lower() if s else s
def nice(s):
    s = low(s)
    for a, b in (('rey', 'Rey'), ('dios', 'Dios')): s = re.sub(rf'\b{a}\b', b, s) if a == 'dios' else s
    return s
IDS = ['cadena', 'rompeguardias', 'torbellino', 'ejecucion', 'terremoto', 'embestida', 'verdugo', 'danza', 'castigo']; combos = {}
for who, cid, name, what in re.findall(r'case "([a-z]+\*?):([a-z]+)": Is\("([^"]+)", "([^"]+)"', open(os.path.join(CODE, 'Combat', 'ClassCombos.cs'), encoding='utf-8-sig').read()):
    combos.setdefault(who, [None] * 9)[IDS.index(cid)] = [nice(name), nice(what) + '.']
powers = {}; src = open(os.path.join(CODE, 'Actors', 'PlayerAbilities.Spells.cs'), encoding='utf-8-sig').read()
for who, arr in (('mage', 'All'), ('paladin', 'Prayers'), ('merc', 'Tricks'), ('samurai', 'Bushido'), ('blade', 'Fencing'), ('knight', 'Chivalry'), ('maga', 'Witchcraft')):
    part = src[src.index(f'SpellDef[] {arr} ='):]; part = part[:part.index('};')]
    powers[who] = [[k, nice(n), nice(w) + '.', int(lv), '#' + c] for k, n, w, _, lv, c in re.findall(r'\w\((?:"[a-z]+", )?"(\w+)", "([^"]+)", "([^"]+)", (\d+), (\d+), 0x([0-9a-fA-F]{6})', part)]
voz = {}; src = open(os.path.join(CODE, 'Actors', 'HeroVoice.cs'), encoding='utf-8-sig').read()
for who, arr in (('dark', 'Dark'), ('merc', 'Merc'), ('mage', 'Mage'), ('maga', 'Witch')):
    part = src[src.index(f' {arr} = new Dictionary'):]; voz[who] = re.findall(r'"([^"]+)"', part[:part.index('};\n')])
open(os.path.join(DOC, 'clases.js'), 'w', encoding='utf-8', newline='\n').write('// lo escribe Tools/CharAnim/pagina_combos.py a partir del juego\nconst META2 = ' + json.dumps(meta) + ';\nconst CLASE = ' + json.dumps(combos, ensure_ascii=False) + ';\nconst PODER = ' + json.dumps(powers, ensure_ascii=False) + '\nconst VOZ = ' + json.dumps(voz, ensure_ascii=False) + ';\n')
print({k: sum(x is not None for x in v) for k, v in combos.items()}, {k: len(v) for k, v in powers.items()})
