"""Builds the website's assets (web/assets) from the game's own art, so the site always matches the game.

    python Tools/Web/build_assets.py

  -> web/assets/fonts/eryndor-pixel.woff2   the game's pixel font (Assets/Game/Fonts) as a real web font
  -> web/assets/img/classes/<id>.png         walking sprite strips of the ten classes (animated with CSS steps())
  -> web/assets/img/bosses/<id>.png          three poses of each boss (idle, attack, raised), 256 px cells
  -> web/assets/img/props, img/cursor        bonfire, torch, fireflies; the sword cursor (steel and gold)
  -> web/assets/audio/*.mp3                  four music loops and four effects from Assets/Game/Audio
  -> web/assets/data/classes.json            frame counts of the class animations
  -> web/assets/img/*.webp                   title art, screenshots and maps, resized and compressed
  -> web/icon-*.png, web/favicon.ico, web/og.jpg

Needs Pillow, fontTools and soundfile (pip install pillow fonttools brotli soundfile).
"""
import json
import os

from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
WEB = os.path.join(ROOT, 'web')
OUT = os.path.join(WEB, 'assets')


def p(*a):
    return os.path.join(ROOT, *a)


def ensure(path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    return path


# ---------------------------------------------------------------- font
def build_font():
    from fontTools.fontBuilder import FontBuilder
    from fontTools.pens.ttGlyphPen import TTGlyphPen

    atlas = Image.open(p('Assets', 'Game', 'Fonts', 'pixelfont.png')).convert('RGBA')
    meta = json.load(open(p('Assets', 'Game', 'Fonts', 'pixelfont.json'), encoding='utf-8'))
    PX = 50            # one atlas pixel in font units; cells are 20 atlas px tall -> 1000 units per em
    BASE = 18          # atlas row where the baseline sits (rows 0-17 above it, 18-19 descenders)
    CELL_H = 20

    order, glyphs, metrics, cmap = ['.notdef'], {}, {}, {}
    empty = TTGlyphPen(None)
    glyphs['.notdef'] = empty.glyph()
    metrics['.notdef'] = (6 * PX, 0)

    for g in meta['glyphs']:
        c = g['c']
        name = 'uni%04X' % c
        w, adv = g['w'] * 2, g['adv'] * 2
        pen = TTGlyphPen(None)
        for row in range(CELL_H):
            y0 = (BASE - row - 1) * PX
            x = 0
            while x < 12:
                if atlas.getpixel((g['x'] + x, g['y'] + row))[3] > 128:
                    start = x
                    while x < 12 and atlas.getpixel((g['x'] + x, g['y'] + row))[3] > 128:
                        x += 1
                    # clockwise rectangle (TrueType outer contour)
                    pen.moveTo((start * PX, y0))
                    pen.lineTo((start * PX, y0 + PX))
                    pen.lineTo((x * PX, y0 + PX))
                    pen.lineTo((x * PX, y0))
                    pen.closePath()
                else:
                    x += 1
        glyphs[name] = pen.glyph()
        metrics[name] = (max(adv, w) * PX if c != 32 else adv * PX, 0)
        order.append(name)
        cmap[c] = name

    # the game draws Ñ, accents and ¿¡ itself; keep a non-breaking space too
    if 32 in cmap:
        cmap[0xA0] = cmap[32]

    fb = FontBuilder(1000, isTTF=True)
    fb.setupGlyphOrder(order)
    fb.setupCharacterMap(cmap)
    fb.setupGlyf(glyphs)
    fb.setupHorizontalMetrics(metrics)
    fb.setupHorizontalHeader(ascent=900, descent=-150)
    fb.setupNameTable({'familyName': 'Eryndor Pixel', 'styleName': 'Regular'})
    fb.setupOS2(sTypoAscender=900, sTypoDescender=-150, sTypoLineGap=0, usWinAscent=900, usWinDescent=150)
    fb.setupPost()
    fb.font.flavor = 'woff2'
    fb.save(ensure(os.path.join(OUT, 'fonts', 'eryndor-pixel.woff2')))


# ---------------------------------------------------------------- sprites
CLASSES = [  # id, sprite folder (Assets/Art/Characters), from Assets/Game/Scripts/RPG/KnightClass.cs
    ('knight', 'Soldier'), ('royal', 'HeroKnight'), ('crusader', 'HeroCrusader'), ('dark', 'HeroAxeKnight'),
    ('merc', 'HeroSoldier'), ('mage', 'HeroWizard'), ('blade', 'HeroSwordswoman'), ('paladin', 'HeroPriestess'),
    ('ranger', 'HeroRanger'), ('samurai', 'KnightSamurai'),
]


ANIMS = [('walk', 'Walk', 'Walk_Right'), ('idle', 'Idle', 'Idle_Right'), ('attack', 'Attack', 'Attack_Right')]


def build_classes():
    """Three strips per class (walk / idle / attack, facing right, 64x64 frames) + a manifest with the frame counts."""
    frames = {}
    for cid, sprite in CLASSES:
        frames[cid] = {}
        for key, folder, suffix in ANIMS:
            src = p('Assets', 'Art', 'Characters', sprite, folder, f'{sprite}_{suffix}.png')
            if not os.path.exists(src):
                continue
            im = Image.open(src).convert('RGBA')
            name = f'{cid}.png' if key == 'walk' else f'{cid}-{key}.png'
            im.save(ensure(os.path.join(OUT, 'img', 'classes', name)), optimize=True)
            frames[cid][key] = im.width // im.height
    with open(ensure(os.path.join(OUT, 'data', 'classes.json')), 'w', encoding='utf-8') as f:
        json.dump(frames, f, separators=(',', ':'))
    return frames


BOSSES = ['invocador', 'gorgrak', 'madre', 'demonio', 'coloso']    # row order of Documentation/CharacterPreviews/bosses.png


def build_bosses():
    sheet = Image.open(p('Documentation', 'CharacterPreviews', 'bosses.png')).convert('RGBA')
    bg = sheet.getpixel((2, 2))
    cell = 256
    poses = [0, 3, 5]                         # columns: front idle, front attack, raised (spell / slam)
    for i, bid in enumerate(BOSSES):
        strip = Image.new('RGBA', (cell * len(poses), cell), (0, 0, 0, 0))
        for k, col in enumerate(poses):
            im = sheet.crop((col * cell, i * cell, (col + 1) * cell, (i + 1) * cell))
            px = im.load()
            for y in range(im.height):        # the sheet's flat background -> transparent
                for x in range(im.width):
                    r, g, b, a = px[x, y]
                    if abs(r - bg[0]) < 6 and abs(g - bg[1]) < 6 and abs(b - bg[2]) < 6:
                        px[x, y] = (0, 0, 0, 0)
            strip.paste(im, (k * cell, 0))
        strip.save(ensure(os.path.join(OUT, 'img', 'bosses', f'{bid}.png')), optimize=True)


# ---------------------------------------------------------------- props, cursors
def build_props():
    props = {
        'bonfire': ('Assets/Art/World/Props/bonfire_anim_32x40.png', 8),
        'torch': ('Assets/Art/Props/prop_torch_anim_16x32.png', 4),
        'firefly': ('Assets/Art/Environments/Ambient/amb_firefly_anim_8x8.png', 4),
    }
    for name, (src, _) in props.items():
        Image.open(p(*src.split('/'))).convert('RGBA').save(ensure(os.path.join(OUT, 'img', 'props', f'{name}.png')), optimize=True)


def build_cursors():
    """The sword of the item icons (16x16), mirrored so the tip is the hotspot (top-left), at 2x: steel and gold."""
    sheet = Image.open(p('Assets', 'Art', 'UI', 'Icons', 'ui_icons_items_16x16.png')).convert('RGBA')
    sword = sheet.crop((0, 0, 16, 16)).transpose(Image.FLIP_LEFT_RIGHT)
    big = sword.resize((32, 32), Image.NEAREST)
    big.save(ensure(os.path.join(OUT, 'img', 'cursor', 'sword.png')), optimize=True)
    gold = big.copy()
    px = gold.load()
    for y in range(32):
        for x in range(32):
            r, g, b, a = px[x, y]
            if a and abs(r - g) < 28 and abs(g - b) < 28 and r > 70:      # the steel blade -> gold
                lum = (r + g + b) / 3 / 255
                px[x, y] = (min(255, int(255 * (0.55 + 0.5 * lum))), min(255, int(200 * (0.45 + 0.6 * lum))), int(90 * lum), a)
    gold.save(os.path.join(OUT, 'img', 'cursor', 'sword-gold.png'), optimize=True)


# ---------------------------------------------------------------- audio (the game's own music and effects, as small mp3)
MUSIC = {  # web name: source wav
    'menu': 'Assets/Game/Audio/Music/music_menu_loop.wav',          # title + chronicle
    'world': 'Assets/Game/Audio/Music/music_region_a_loop.wav',     # the world and the heroes
    'boss': 'Assets/Game/Audio/music_boss_loop.wav',                # the bosses
    'camp': 'Assets/Game/Audio/Music/music_camp_loop.wav',          # gallery and download, by the bonfire
}
SFX = {'select': 'sfx_select', 'confirm': 'sfx_confirm', 'swing': 'sfx_swing_light_1', 'page': 'sfx_page'}


def build_audio():
    import soundfile as sf
    for name, src in MUSIC.items():
        data, rate = sf.read(p(*src.split('/')))
        sf.write(ensure(os.path.join(OUT, 'audio', f'{name}.mp3')), data, rate, format='MP3', compression_level=0.55)
    for name, src in SFX.items():
        data, rate = sf.read(p('Assets', 'Game', 'Audio', f'{src}.wav'))
        sf.write(os.path.join(OUT, 'audio', f'sfx-{name}.mp3'), data, rate, format='MP3', compression_level=0.5)


# ---------------------------------------------------------------- pictures
SHOTS = {  # output name: source
    'title': ('Assets/Art/UI/Title/eryndor_title.png', 1672),
    'shot-aldea': ('Documentation/Screenshots/30_aldea_plaza.png', 1280),
    'shot-ciudadela': ('Documentation/Screenshots/37_ciudadela_puerta_sur.png', 1280),
    'shot-puerto': ('Documentation/Screenshots/39_puerto_muelles.png', 1280),
    'shot-noche': ('Documentation/Screenshots/17_night_village.png', 1280),
    'shot-demonio': ('Documentation/Screenshots/42_monte_ceniza_senor_demonio.png', 1280),
    'shot-posada': ('Documentation/Screenshots/18_interior_posada.png', 1280),
    'shot-guardian': ('Documentation/Screenshots/31_aldea_puerta_norte.png', 1280),
    'shot-mapa': ('Documentation/Screenshots/33_mapa_del_mundo.png', 1280),
    'mapa-mundo': ('Documentation/readme/mapa_mundo.png', 1400),
    'subsuelo': ('Documentation/readme/subsuelo.png', 1200),
}


def build_pictures():
    for name, (src, width) in SHOTS.items():
        im = Image.open(p(*src.split('/'))).convert('RGB')
        if im.width > width:
            im = im.resize((width, round(im.height * width / im.width)), Image.LANCZOS)
        im.save(ensure(os.path.join(OUT, 'img', f'{name}.webp')), 'WEBP', quality=82, method=6)
        if name.startswith('shot-'):                       # small version for the gallery grid
            t = im.resize((640, round(im.height * 640 / im.width)), Image.LANCZOS)
            t.save(os.path.join(OUT, 'img', f'{name}-sm.webp'), 'WEBP', quality=80, method=6)

    # social preview card 1200x630 from the title art
    title = Image.open(p('Assets', 'Art', 'UI', 'Title', 'eryndor_title.png')).convert('RGB')
    h = round(1200 * title.height / title.width)
    og = title.resize((1200, h), Image.LANCZOS).crop((0, (h - 630) // 2, 1200, (h - 630) // 2 + 630))
    og.save(os.path.join(WEB, 'og.jpg'), 'JPEG', quality=85, optimize=True, progressive=True)


def build_icons():
    icon = Image.open(p('Assets', 'Game', 'Icon', 'GameIcon.png')).convert('RGBA')
    for s in (32, 180, 192, 512):
        icon.resize((s, s), Image.NEAREST if s >= 256 else Image.LANCZOS).save(os.path.join(WEB, f'icon-{s}.png'), optimize=True)
    icon.save(os.path.join(WEB, 'favicon.ico'), sizes=[(16, 16), (32, 32), (48, 48)])


if __name__ == '__main__':
    build_font()
    frames = build_classes()
    build_bosses()
    build_props()
    build_cursors()
    build_audio()
    build_pictures()
    build_icons()
    print('class frames:', frames)
    print('ok ->', OUT)
