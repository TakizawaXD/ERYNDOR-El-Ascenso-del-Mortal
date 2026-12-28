"""Documentation/Combos/sprites_nuevos.gif: the nine combos moving, one row per hero (from the sheets of combos.py)."""
import os
from PIL import Image, ImageDraw, ImageFont
import combos as C
ROWS = [('Soldier_Sword', 'Caballero'), ('HeroKnight', 'Caballero Real'), ('HeroCrusader', 'Cruzado'), ('HeroAxeKnight', 'Hachero'), ('HeroMercenary', 'Mercenario'), ('HeroWizard', 'Mago'),
        ('HeroSwordswoman', 'Espadachina'), ('HeroPriestess', 'Sacerdotisa'), ('HeroRanger', 'Arquera'), ('KnightSamurai_Katana', 'Samurái')]
NAMES = ['Cadena', 'Rompeguardias', 'Torbellino', 'Ejecución', 'Terremoto', 'Embestida', 'Caída del verdugo', 'Danza de filos', 'Castigo']
W, H, L, T, Z = 84, 66, 92, 20, 2
try: font = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 13)
except OSError: font = ImageFont.load_default()
sheets = [Image.open(os.path.join(C.DOC, n + '.png')).convert('RGBA') for n, _ in ROWS]; frames = []
for t in range(14):
    im = Image.new('RGBA', (L + W * 9 * Z // 1, T + H * len(ROWS) * Z), (52, 72, 56, 255)); d = ImageDraw.Draw(im)
    for c, n in enumerate(NAMES): d.text((L + (c + .5) * W * Z, 3), n, font=font, fill=(255, 232, 180), anchor='ma')
    for r, (s, (_, who)) in enumerate(zip(sheets, ROWS)):
        d.text((6, T + (r + .5) * H * Z), who, font=font, fill=(244, 237, 234), anchor='lm'); cell = s.width // C.COLS; views = s.height // cell // 9; foot = cell - (12 if views == 3 else 26)
        for c, (_, cnt, hit, _p) in enumerate(C.COMBOS):
            i = min(cnt - 1, t); y0 = (c * views) * cell; x = i * cell + cell // 2 - W // 2; f = Image.new('RGBA', (W, H)); cut = s.crop((i * cell, y0, i * cell + cell, y0 + cell)); f.paste(cut, (W // 2 - cell // 2, H - 14 - foot))
            im.alpha_composite(f.resize((W * Z, H * Z), 0), (L + c * W * Z, T + r * H * Z))
    frames.append(im.convert('P', palette=Image.ADAPTIVE, colors=200))
out = os.path.join(C.ROOT, 'Documentation', 'Combos', 'sprites_nuevos.gif')
frames[0].save(out, save_all=True, append_images=frames[1:], duration=[90] * 13 + [500], loop=0, optimize=True)
frames[5].convert('RGB').save('G:/Temp/claude/s/321058835608/scratchpad/gif5.png'); print(frames[0].size, os.path.getsize(out) // 1024, 'KB')
