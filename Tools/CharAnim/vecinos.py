"""The villagers with the art of the heroes (2026-12-28): the 17 of them were the soldier dyed, helmet and quiver included. Now each has a
head, hair, hat, beard and clothes of their own, painted over every frame of their sheets (same size and frames: clips stay valid).
The pose of each frame (where the head is, how it is turned) is found once, on Tomás, and serves for all.
  python vecinos.py [NpcClara ...]        originals: Backups/antes_vecinos_2026-12-28 (every run starts from them)
  python vecinos.py lamina <salida.png>   only the portraits, writes nothing in the game"""
import glob, os, shutil, sys
from multiprocessing import Pool
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '..', '..')); CH = os.path.join(ROOT, 'Assets', 'Art', 'Characters')
BAK = os.path.join(ROOT, 'Backups', 'antes_vecinos_2026-12-28')
hx = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)); INK = hx('1f1a1a'); W, X0, UP = 20, 22, 5          # canvas of a head: 20 wide from x 22; 5 rows above it
SLEEVE = [hx(c) for c in ('6e5a36', '8e7646', 'ae9458', 'ccb070', 'e2cc90', 'f4e6b8')]; CLOTH = [hx(c) for c in ('7a5a20', '9a7428', 'ba9034', 'd8ae48')]
QUIVER = {hx(c) for c in ('c9c0be', 'b19e9a')}; STRAP = {hx(c) for c in ('8d6534', '431a0b')}; BELT = {hx('7b4e16'): 0, hx('946835'): 1, hx('b78c61'): 2}; SHADOW = hx('5a4a38'); DARK = {(0, 0, 0), INK}


def ramp(c, n=4, lo=.52, hi=1.28):
    c = np.array(hx(c), float); out = []
    for k in np.linspace(lo, hi, n): out.append(tuple(int(v) for v in np.clip(c * k + (np.array([18, 10, 0]) if k > 1 else np.array([0, 0, 10])) * abs(k - 1), 0, 255)))
    return out


# ---- the parts of a head: rows centred in the canvas; row 5 = top of the skull, 15 = chin.  H h d hair  S s skin  W E eye  A a k hat  G g gold  . nothing
def art(top, s): return top, [r.strip('|') for r in s.split()]
FACE = {'Down': art(9, """|#SSSSSSSSSS#| |#SsSSSSSSsS#| |#SWESSSSEWS#| |#SWESSSSEWS#| |#sSSSSSSSSs#| |.##sSSSSs##.| |...######...|"""),
        'Right': art(9, """|..#SSSSSSSSS#| |..#SSSsSSSSs#| |..#SSSWESSSE#| |..#SSSWESSSE#| |..#sSSSSSSSs#| |...##sSSSSs#.| |.....#####...|"""), 'Up': art(9, '|#dddddddddd#|')}
HAIR = {
 'short': {'Down': art(4, """|....######....| |..##hhhHHH##..| |.#hhHHHHHHHd#.| |#hHHhHHHHHHHd#| |#HHHHHHhHHHHd#| |#HHHdHHdHHdHd#| |#Hd.d..d..dHd#| |.#..........#.|"""),
           'Right': art(4, """|.....######...| |..###hhhHHH##.| |.#hhHHHHHHHHd#| |#hHHHhHHHHHHHd#| |#HHHHHHHHhHHHd#| |#HHHHHHdHHHdd#.| |#dHHHd.d..dd..| |.#dHd.........| |..##..........|"""),
           'Up': art(4, """|....######....| |..##hhhHHH##..| |.#hhHHHHHHHd#.| |#hHHHHHHHHHHd#| |#HHHhHHHHhHHd#| |#HHHHHHHHHHHd#| |#dHHHHHHHHHdd#| |.#dHHdHHdHHd#.| |.#ddHHddHHdd#.| |..#ddddddddd#..| |...##ssss##...|""")},
 'long': {'Down': art(4, """|....######....| |..##hhhHHH##..| |.#hhHHHHHHHd#.| |#hHHHHhdHHHHd#| |#HHHHhd.dHHHd#| |#HHHd....dHHd#| |#HHd......dHd#| |#HH........Hd#| |#Hd........Hd#| |#HHd......dHd#| |#HHd......dHd#| |#Hd#......#dd#| |#dd#......#dd#| |.##........##.|"""),
          'Right': art(4, """|.....######...| |..###hhhHHH##.| |.#hhHHHHHHHHd#| |#hHHHHHHhdHHHd#| |#HHHHHHhd.dHHd#| |#HHhHHHd...dd#.| |#HHHHHd.....d..| |#HHHHd.........| |#HHhHd.........| |#HHHHd.........| |#dHHHd#........| |#dHHd#.........| |.#dd#..........| |..##...........|"""),
          'Up': art(4, """|....######....| |..##hhhHHH##..| |.#hhHHHHHHHd#.| |#hHHHHHHHHHHd#| |#HHHhHHHHhHHd#| |#HHHHHHHHHHHd#| |#HHHhHHHHHHHd#| |#HHHHHHhHHHHd#| |#dHHHHHHHHHdd#| |#dHHhHHHhHHHd#| |#dHHHHHHHHHdd#| |.#dHHdHHdHHd#.| |.#ddHddHddHd#.| |..##########..|""")}}
HAIR['bun'] = {v: (1, [r.center(14, '.') for r in ('.####.', '#hHHd#', '#HHdd#')] + HAIR['short'][v][1]) for v in HAIR['short']}
HAIR['braids'] = {v: (t, r[:]) for v, (t, r) in HAIR['long'].items()}
HAIR['braids']['Down'] = art(4, """|....######....| |..##hhhHHH##..| |.#hhHHHHHHHd#.| |#hHHHHhdHHHHd#| |#HHHHd..dHHHd#| |#HHd......dHd#| |#Hd........Hd#| |#H..........d#| |##..........##| |#Hd........Hd#| |#dH#......#Hd#| |#Hd#......#dH#| |#GG#......#GG#| |#dd#......#dd#| |.##........##.|""")
HAIR['bald'] = {'Down': art(5, """|...######...| |.##SSSSSS##.| |#SSSSSSSSSS#| |#SSSSSSSSSS#|"""), 'Right': art(5, """|....######..| |..##SSSSSS#.| |.#SSSSSSSSS#| |.#dSSSSSSSS#| |.#dd........| |.#dd........|"""), 'Up': art(5, """|...######...| |.##SSSSSS##.| |#SSSSSSSSSS#| |#SSSSSSSSSS#| |#sSSSSSSSSs#| |#dsSSSSSSsd#| |#dddddddddd#| |#dddddddddd#| |.#dddddddd#.| |..##ssss##..|""")}
HAIR['messy'] = {v: (3, [('.' * 14, '...#..#.##....')[k] if k < 1 else r for k, r in enumerate([('...#.##.#.#...')] + t[1])]) for v, t in HAIR['short'].items()}
BEARD = {
 'full': {'Down': art(13, """|#dHHHHHHHHd#| |#HHHdddddHHH#|.strip| |.#hHHHHHHHd#.| |..#dHHHHHd#..| |...##ddd##...|""".replace('|.strip|', '|').replace('#HHHdddddHHH#', '#HHHddddHHH#').replace('#hHHHHHHHd#', '#hHHHHHHd#').replace('#dHHHHHd#', '#dHHHHd#').replace('##ddd##', '#dddd#')),
          'Right': art(13, """|..#dHHHHHHHd#| |..#HHHHddddH#| |...#hHHHHHHd#| |....#dHHHHd#.| |.....#dddd#..|"""), 'Up': None},
 'long': {'Down': art(13, """|#dHHHHHHHHd#| |#HHHddddHHH#| |.#hHHHHHHd#.| |.#HhHHHHHd#.| |..#HhHHHd#..| |..#dHHHd#...| |...#dHd#....| |....###.....|"""),
          'Right': art(13, """|..#dHHHHHHHd#| |..#HHHHddddH#| |...#hHHHHHHd#| |...#HhHHHHHd#| |....#HhHHHd#.| |....#dHHHd#..| |.....#dHd#...| |......###....|"""), 'Up': None},
 'mustache': {'Down': art(13, """|.dHHHddHHHd.|"""), 'Right': art(13, """|.....dHHHHHd.|"""), 'Up': None}}
SLOPE = lambda rows, top: {v: (top, rows) for v in ('Down', 'Right', 'Up')}
HAT = {
 'straw': SLOPE("""|....########....| |...#aAaAaAaA#...| |...#AaAaAaAk#...| |...#GGGGGGGG#...| |.##aAaAaAaAaA##.| |#aAaAaAaAaAaAak#| |#kAkAkAkAkAkAkk#| |.##############.|""".replace('|', '').split(), 2),
 'cap': SLOPE("""|...########...| |.##aaaAAAAA##.| |#aaAAAAAAAAAk#| |#aAAAAAAAAAAk#| |#kAAAkAAAkAAk#| |#kkkkkkkkkkkk#|""".replace('|', '').split(), 3),
 'knit': SLOPE("""|......##......| |....##aA##....| |..##aaAAAA##..| |.#aAAkAAkAAk#.| |#aAkAAkAAkAAk#| |#aAAkAAkAAkAk#| |#GgGgGgGgGgGg#| |#gGgGgGgGgGgG#|""".replace('|', '').split(), 1),
 'bandana': SLOPE("""|....######....| |..##aaaAAA##..| |.#aaAAAAAAAk#.| |#aAAaAAAaAAAk#| |#AAAAAAAAAAAk#| |#kkkkkkkkkkkk#|""".replace('|', '').split(), 4),
 'kettle': SLOPE("""|....######....| |..##aaaAAA##..| |.#aaaAAAAAAk#.| |.#aaAAAAAAkk#.| |#############.| |#aaaAAAAAAAAkk#| |.##############|""".replace('|', '').replace('#############.', '.#kkkkkkkkkk#.').replace('.##############', '.#############.').split(), 3),
 'hunter': SLOPE("""|..........##....| |....####.#G#....| |...#aAAA##G#....| |..#aAAAAAkg#....| |.#aAAAAAAAk#....| |.#kkkkkkkkkkk#..| |#aAAAAAAAAAAAk##| |.##############.|""".replace('|', '').split(), 1),
 'tricorn': SLOPE("""|......####......| |...##aAAAk##....| |.##aAAAAAAAk##..| |#GAAAAAAAAAAAG#.| |#AGAAAAGGAAAGA#.| |#AAGGGGGGGGGAA#.| |.##############.|""".replace('|', '').split(), 2),
 'turban': SLOPE("""|....######....| |..##aaaAAA##..| |.#aaAAkkAAAk#.| |#aAAkkaaAAAAk#| |#AkkaaAAAkAAk#| |#kaaAAGGAAkAk#| |#aAAAkggkAAkk#| |.############.|""".replace('|', '').split(), 2),
 'tiara': {'Down': (6, ['..........', '.GgGGGGgG.'.replace(' ', ''), '....gg....']), 'Right': (6, ['............', '...GgGGGGgG.', '........gg..']), 'Up': (7, ['GgGGGGGGgG'])},
 'cowl': {'Down': art(3, """|....######....| |..##aaaAAA##..| |.#aaAAAAAAAk#.| |#aAAAAAAAAAAk#| |#aAAkkkkkkAAk#| |#aAk......kAk#| |#aA........Ak#| |#aA........Ak#| |#aA........Ak#| |#aA........Ak#| |#AAk......kAk#| |#AAAk....kAAk#| |.#AAk....kAk#.| |..##......##..|"""),
          'Right': art(3, """|.....######...| |..###aaaAAA##.| |.#aaAAAAAAAAk#| |#aAAAAAAAAAAAk#| |#aAAAAAkkkkkAk#| |#aAAAAk.....kk.| |#aAAAk.........| |#aAAAk.........| |#aAAAk.........| |#aAAAk.........| |#AAAAAk........| |#AAAAAAk......| |.#AAAAAk.......| |..#####........|"""),
          'Up': art(3, """|....######....| |..##aaaAAA##..| |.#aaAAAAAAAk#.| |#aAAAAAAAAAAk#| |#aAAAAAAAAAAk#| |#aAAAAaAAAAAk#| |#aAAAAAAAAAAk#| |#aAAAAAAAAAAk#| |#aAAAAAAaAAAk#| |#aAAAAAAAAAAk#| |#AAAAAAAAAAkk#| |#AAAkAAAkAAAk#| |.#kAAkAAkAAk#.| |..##########..|""")}}
T_ = lambda t, top: SLOPE(t.replace('|', '').split(), top)
HAT.update(
 beret=T_("""|...#######....| |.##aaAAAAA##..| |#aaAAAAAAAAA#.| |#aAAAAAAAAAAk#| |.#kkkkkkkkkkk#|""", 3),
 tophat=T_("""|...########...| |...#aAAAAk#...| |...#aAAAAk#...| |...#AAAAAk#...| |...#GGGGGG#...| |.############.| |#aaAAAAAAAAkk#| |.############.|""", 0),
 fez=T_("""|....######....| |...#aAAAAk#...| |...#aAAAAk#G..| |...#AAAAAk#G..| |..##kkkkkk##..|""", 2),
 fur=T_("""|....######....| |..##aaAAAA##..| |.#aAAAAAAAAk#.| |#GGgGGgGGgGGg#| |#gGGgGGgGGgGG#| |.#gggggggggg#.|""", 2),
 feathers=T_("""|..#F##AA##F#..| |.#FF#aAAa#FF#.| |#AFF#AAAA#FFA#| |#AAFfAAAAfFAA#| |.#AfFAAAAFfA#.| |#GGGGGGGGGGGG#| |#gGgGgFFgGgGg#|""", 1),
 plume=T_("""|..........#F#.| |.........#FF#.| |.........#Ff#.| |.#GGGGGGGGGG#.| |#gGgGgGgGgGgG#|""", 3))
HAT['flowers'] = {'Down': (6, ['GFgFGGFgFG']), 'Right': (6, ['..GFgFGFgFG.']), 'Up': (6, ['GFgFGGFgFG'])}; HAT['band'] = {'Down': (7, ['AAAAGGAAAA']), 'Right': (7, ['..AAAAAAGAA.']), 'Up': (7, ['AAAAAAAAAA'])}
HAT['veil'] = {v: (t, [r.replace('k', 'G') if k == 4 else r for k, r in enumerate(rows)]) for v, (t, rows) in HAT['cowl'].items()}
SKIN = {'pale': ('f2dad2', 'd0a08c'), 'tan': ('dca582', 'b07a5a'), 'olive': ('e0bc94', 'b48c64'), 'dark': ('9a6448', '6e4430')}
#            hair style, colour | hat, colour, trim | beard | skin eyes | sleeves torso legs | apron skirt stripes belt
P = lambda hair, hc, hat, ac, gold, beard, skin, eyes, sl, to, leg, **k: dict(hair=hair, hc=hc, hat=hat, ac=ac, gold=gold, beard=beard, skin=skin, eyes=eyes, sl=sl, to=to, leg=leg, **k)
WHO = {
 'NpcBruna': P('bun', '6a2c1c', 'bandana', 'b03a2c', 'e8c060', None, 'dark', '3a1c10', None, 'a8553a', '4a3a34', apron='7a4e2c'),
 'NpcTomas': P('short', 'b08a50', 'cap', 'ece4d4', 'e8c060', 'mustache', 'pale', '4a6a8a', 'cdb68c', 'b99a68', '6a5238', apron='f0eadc'),
 'NpcElvira': P('long', '7a4a2a', 'straw', 'd8b45c', '5c9a4c', None, 'olive', '3c7a3c', 'e4dcc4', '4e8a46', '5a3e28', skirt=1),
 'NpcRamiro': P('short', '5a3c26', 'kettle', '9babb8', 'e8c060', None, 'tan', '3a5a8a', '8a9aa8', '2f5f9e', '4a4a58'),
 'NpcLucia': P('bun', '2e2430', None, '', 'f0c850', None, 'pale', '6a3a8a', 'e8d8ee', '84489c', '4a2e3a', skirt=1),
 'NpcNico': P('messy', 'd8a83c', None, '', 'e8c060', None, 'tan', '3a7a4a', 'e4d8b8', '4e9a4c', '7a5a38'),
 'NpcMartin': P('short', '6e4526', 'hunter', '4f7a3c', 'e85a3a', 'full', 'olive', '4a5a2a', '8a6a42', '5a7a40', '5a3e28'),
 'NpcTordo': P('bald', '33272a', None, '', 'e8c060', 'full', 'pale', '5a3a24', None, '6a6a78', '3a343c', apron='84552e'),
 'NpcIlmaro': P('long', 'dcdce4', 'cowl', '58449a', 'f0c850', 'long', 'pale', '4a4ab0', '58449a', '6a54ae', '3a3060', skirt=1),
 'NpcClara': P('long', 'c87a4a', 'veil', 'f0ece2', 'f0c040', None, 'tan', '4a7ab0', 'ece6da', 'f0ece2', '9a8a78', skirt=1, belt='e0b040'),
 'NpcGalen': P('short', 'a8a8b0', 'kettle', 'b4bcc6', 'e8c060', 'full', 'dark', '3a2a20', '9aa4b0', 'a82a30', '4a4048'),
 'NpcInes': P('long', 'ecc45c', 'tiara', '', 'f8d860', None, 'pale', '2c8a90', 'c8ecea', '2f938e', '3a5a5a', skirt=1, belt='f0c850'),
 'NpcMarta': P('braids', 'd86a2c', 'bandana', 'f0eadc', 'f0eadc', None, 'tan', '3a7a3a', 'f0e6d4', 'c8622a', '5a3a2a', skirt=1, apron='f4efe4'),
 'NpcBartolo': P('short', 'c8c8cc', 'knit', '34548c', 'dcdce0', 'full', 'olive', '3a6a9a', 'e4dcc8', '3a5a90', '8a7448', stripes='e8e4d8'),
 'NpcRocio': P('long', '2a2024', 'tricorn', '3a303c', 'f0c040', None, 'tan', '7a3a20', 'b02a34', 'b02a34', '2e2830', belt='f0c040'),
 'NpcHassan': P('short', '241c1c', 'turban', 'f0e2c0', 'd83a3a', 'full', 'dark', '3a2418', '2c8a76', 'e0b048', '5a4430', skirt=1, belt='b03030'),
 'NpcPip': P('messy', '8a5630', 'bandana', '3a78b8', 'e8c060', None, 'pale', '4a80b0', 'e8e4d8', 'e8e4d8', 'b85030', stripes='4a80c0')}


def mix(a, b, k): return tuple(int(x + (y - x) * k) for x, y in zip(a, b))
def eyes_(o, p):
    e = hx(p['eyes']); return [(y, x) for y, x in zip(*np.nonzero(np.all(o[..., :3] == e, -1) & (o[..., 3] > 0)))]
def face_(o, p, view, hr, sk):
    ey = eyes_(o, p); top = min(y for y, _ in ey); S, d = hx(sk[0]), hx(sk[1]); lady = p.get('lady', p['beard'] is None and p.get('skirt')); lip = mix(d, (176, 48, 62), .55 if lady else .18); rose = mix(S, (232, 96, 96), .34)
    def dot(y, x, c):
        if np.all(o[y, x, :3] == S) or np.all(o[y, x, :3] == d): o[y, x, :3] = c
    if view == 'Down':
        for x in (6, 13): dot(top - 1, x, mix(hr[0], S, .25))                            # cejas
        for x in (5, 14): dot(top + 2, x, rose)
        for x in ((9, 10) if lady else (9, 10)): dot(top + 3, x, lip)
    else:
        for x in {x for _, x in ey}: dot(top - 1, x, mix(hr[0], S, .25))
        x = max(x for _, x in ey); dot(top + 2, x - 3 if x > 12 else x, rose); dot(top + 3, x, lip)
def jewels(o, p, view, hr, hat, g):
    if p.get('ear'):                                                                     # pendientes
        c = hx(p['ear'])
        for x in ((4, 15) if view == 'Down' else (8,) if view == 'Right' else ()):
            for y in (14, 15):
                if o[y, x, 3]: o[y, x] = (*(c if y == 14 else mix(c, (60, 30, 10), .35)), 255)
    if p['hat'] in ('cowl', 'veil', 'turban', 'cap', 'beret', 'bandana', 'fez') and p.get('dots', 1):       # la tela del tocado, bordada
        q = hx(p.get('dots') if isinstance(p.get('dots'), str) else p['gold'])
        for y in range(3, 9):
            for x in range(3, 17):
                if (x + 2 * y) % 6 == 0 and np.all(o[y, x, :3] == hat[1]): o[y, x, :3] = mix(hat[1], q, .5)


# ---- what they carry: drawn at the side of the upright body (idle, walking). '#' ink, letters from the palette of each thing
C_ = lambda **k: {a: hx(b) for a, b in k.items()}
WICK = dict(b='a8743c', B='d0a058', d='7a5028')
THINGS = {
 'cesta_hierba': (['.#gG#.', '#GgGg#', '#BbBb#', '#bBbB#', '.####.'], C_(**WICK, g='4e8a3a', G='86bc58'), 2), 'cesta_fruta': (['.#rR#.', '#oRrO#', '#BbBb#', '#bBbB#', '.####.'], C_(**WICK, r='b83028', R='e85a40', o='d87a24', O='f4a840'), 2),
 'cesta_pan': (['.#pP#.', '#PpPp#', '#BbBb#', '#bBbB#', '.####.'], C_(**WICK, p='c88a44', P='ecc07c'), 2), 'cesta_flor': (['#fFwf#', '#FgfG#', '#BbBb#', '#bBbB#', '.####.'], C_(**WICK, f='d85a8a', F='f4a0c0', w='fff4f0', g='4e8a3a', G='86bc58'), 2),
 'baston': (['.##.', '#wW#', '#W##', '#w#.', '#w#.', '#w#.', '#w#.', '#w#.', '#d#.', '.#..'], C_(w='8a5a34', W='b88050', d='5a3a24'), -2), 'baculo': (['.##.', '#aA#', '#Aa#', '.##.', '#w#.', '#w#.', '#w#.', '#w#.', '#w#.', '#w#.', '#d#.', '.#..'], C_(a='7a6ae8', A='c8c0ff', w='8a5a34', d='5a3a24'), -4),
 'farol': (['.##.', '#kk#', '#yY#', '#Yy#', '#kk#', '.##.'], C_(k='4a4454', y='f0b040', Y='fff0a0'), 1), 'abanico': (['.####.', '#aAaA#', '#AaAa#', '.#aA#.', '..##..'], C_(a='d888b0', A='fbe4ee'), 1), 'libro': (['#####', '#rRg#', '#rRr#', '#wwg#', '#####'], C_(r='8a2c34', R='b84a4a', g='f0c84c', w='f4ecd8'), 1),
 'cantaro': (['.###.', '.#c#.', '#cCd#', '#CtC#', '#cCd#', '.###.'], C_(c='c8703c', C='e8965a', d='8a4420', t='2c8a96'), 1), 'cuerno': (['..##.', '.#wW#', '#wWk#', '#kw#.', '.##..'], C_(w='e4d4b0', W='fbf2dc', k='8a5a34'), 1), 'jarra': (['.###..', '#fFf#.', '#bBb##', '#bBb.#', '#dbd##', '.###..'], C_(f='f0e8d8', F='ffffff', b='a8743c', B='d0a058', d='7a5028'), 1),
 'martillo': (['######', '#mMMd#', '######', '..#w#.', '..#w#.', '..#w#.', '...#..'], C_(m='8a8a98', M='c4c8d4', d='5a5a68', w='8a5a34'), -1), 'pez': (['..##..', '.#pP#.', '.#Pp#.', '.#pP#.', '..##..', '.#pp#.', '..##..'], C_(p='5a8aa8', P='b0d4e4'), 1),
 'espadita': (['.#..', '#w#.', '#W#.', '#w#.', '###.', '.#..'], C_(w='c89a60', W='e8c890'), 0), 'pelota': (['.##.', '#rR#', '#wr#', '.##.'], C_(r='c8402c', R='f07850', w='fff0dc'), 3), 'pluma': (['..##', '.#gG', '#gG#', '#Gg#', '#w#.', '.#..'], C_(g='1f9a70', G='60d8a0', w='f0e8d0'), 0),
 'rollo': (['####', '#pP#', '#rr#', '#Pp#', '####'], C_(p='d8c090', P='f4e6c0', r='b83028'), 2), 'saco': (['..##..', '.#ss#.', '#sSSd#', '#SSsd#', '#sSdd#', '.####.'], C_(s='b89a68', S='d8c090', d='8a7048'), 1), 'maiz': (['.#g#.', '#gyg#', '#gYg#', '#gyg#', '.###.'], C_(g='4e8a3a', y='f0b93a', Y='ffe080'), 1)}
HOLDS = ('Idle', 'Walk')


MORE = {
 'NpcBruna': dict(cuff='e8c060', boots='3a2a24', buttons='e8c060', hold='martillo', ear='f0c840'), 'NpcTomas': dict(boots='4a3422', buttons='7a5028', hold='saco'), 'NpcElvira': dict(lace='c8e0a0', neck='f0c850', hold='cesta_hierba', ear='f0c850'),
 'NpcRamiro': dict(boots='2a2a38', buttons='f0d070', cuff='1f3f70'), 'NpcLucia': dict(neck='f0c850', lace='f0d8f8', ear='f8e080', hold='abanico', cuff='f0c850'), 'NpcNico': dict(kid=1, boots='5a3a24', buttons='e8d8a0', hold='espadita'),
 'NpcMartin': dict(boots='3a2a1c', cuff='4f7a3c', buttons='e0b060'), 'NpcTordo': dict(boots='2a2428', hold='martillo'), 'NpcIlmaro': dict(lace='f0c850', neck='f0c850', hold='baculo', cuff='f0c850'),
 'NpcClara': dict(lace='f0c040', neck='f0c040', hold='libro', cuff='f0c040'), 'NpcGalen': dict(boots='2a2430', buttons='f0d070', cuff='7a1e24'), 'NpcInes': dict(neck='fff4c0', lace='f8d860', ear='f8d860', cuff='f0c850'),
 'NpcMarta': dict(lace='f8d8b0', ear='f0c850', hold='jarra', buttons='7a3a18'), 'NpcBartolo': dict(boots='3a3a44', hold='pez'), 'NpcRocio': dict(boots='1f1a20', buttons='f0c040', cuff='f0c040', ear='f0c040', neck='fff0dc'),
 'NpcHassan': dict(neck='f8d860', lace='b03030', hold='rollo', cuff='f8d860'), 'NpcPip': dict(kid=1, boots='3a2a24', hold='pelota')}
for n_, m_ in MORE.items(): WHO[n_].update(m_)


def head(who, view):
    """(rgba canvas, rows 0.. ; row UP = top of the skull at y 34 of the idle frame)"""
    p = WHO[who]; o = np.zeros((26, W, 4), np.uint8); hr = ramp(p['hc'], 3, .6, 1.3); hat = ramp(p['ac'], 3, .66, 1.12) if p['ac'] else hr; g = ramp(p['gold'], 2, .74, 1.05); sk = SKIN[p['skin']]
    fx = ramp(p.get('fx') or p['gold'], 2, .74, 1.08)
    ink = {'F': fx[1], 'f': fx[0], '#': INK, 'H': hr[1], 'h': hr[2], 'd': hr[0], 'S': hx(sk[0]), 's': hx(sk[1]), 'W': (255, 255, 255), 'E': hx(p['eyes']), 'A': hat[1], 'a': hat[2], 'k': hat[0], 'G': g[1], 'g': g[0]}
    def lay(part):
        if part is None: return
        top, rows = part
        for y, r in enumerate(rows):
            x = (W - len(r) + (len(r) % 2)) // 2
            for i, c in enumerate(r):
                if c != '.' and 0 <= x + i < W: o[top + y, x + i] = (*ink[c], 255)
    if view != 'Up': lay(FACE[view]); face_(o, p, view, hr, sk)
    lay(HAIR[p['hair']][view]); lay(p['beard'] and BEARD[p['beard']][view])
    if p['hat']:
        t = HAT[p['hat']][view][0]
        if p['hat'] not in ('tiara', 'flowers', 'band', 'straw', 'hunter', 'tricorn'): o[:t + 2] = 0                                   # nothing of the hair sticks out over the cloth
        elif p['hat'] not in ('tiara', 'flowers', 'band'): o[:t + 4] = 0
        lay(HAT[p['hat']][view])
    jewels(o, p, view, hr, hat, g); return o


# ---- the poses, read on Tomás
key = lambda f: np.where(f[..., 3] > 0, (f[..., 0].astype(int) << 16) | (f[..., 1].astype(int) << 8) | f[..., 2], -1)
def turn(a, o): a = a[:, ::-1] if o & 4 else a; return np.rot90(a, o & 3)
def sheets(n): return sorted(glob.glob(os.path.join(BAK, n, '**', '*.png'), recursive=True))
def cells(p): im = np.array(Image.open(p).convert('RGBA')); return [im[:, i:i + 64] for i in range(0, im.shape[1], 64)]


def models():
    m = {}
    for v in ('Down', 'Up', 'Right'):
        f = cells(glob.glob(os.path.join(BAK, 'NpcTomas', 'Idle', f'*_Idle_{v}.png'))[0])[0]; k = key(f)[34:45, 25:39].copy(); k[k == 0] = -1; k[k == key(np.array([[[*INK, 255]]]))[0, 0]] = -1
        if v == 'Right': k[6:, :3] = -1
        m[v] = k
    return m


def pose(a):
    p, i = a; f = cells(p)[i]; k = np.pad(key(f), 16, constant_values=-1); view = os.path.basename(p)[:-4].split('_')[-1]; m = models(); best = (0, 'Down', 0, 34, 25, 11)
    for v in ({'Down': ('Down',), 'Up': ('Up',), 'Left': ('Right',), 'Right': ('Right',)}[view]):
        for hh in (11, 10, 9, 8):
            src = m[v][(np.arange(hh) * 11 / hh).astype(int)]
            for o in range(8):
                if hh < 11 and o & 3: continue
                t = turn(src, o); ys, xs = np.nonzero(t >= 0); val = t[ys, xs]; h, w = t.shape
                for y in range(0, 96 - h):
                    for x in range(6, 90 - w):
                        s = (k[y + ys, x + xs] == val).mean() - (11 - hh) * .02
                        if s > best[0] + 1e-9: best = (s, v, o, y - 16, x - 16, hh)
    return (os.path.basename(p)[9:], i), best


def child(im, hy, hx_, hh, o):
    """A child is not a small adult: the same drawing with shorter legs and trunk and a slightly smaller head (pixels keep their size)."""
    ax = o & 1; im = im.transpose(1, 0, 2) if ax else im; top, left, tall, wide = (hx_, hy, hh, 14) if ax else (hy, hx_, hh, 14); flip = (o & 3) in (1, 2); n = len(im); W = tall + 11
    at = lambda w: top + (W - 1 - w if False else w); body = [tall + 2, tall + 4]
    if flip and not ax or ax and (o & 3) == 3: rows = [top - 3, top - 5, top + tall - 4]; keep_low = False
    else: rows = [top + b for b in body] + [top + 3]; keep_low = True
    rows = [r for r in rows if 0 <= r < n]; im = np.delete(im, rows, 0); pad = np.zeros((len(rows),) + im.shape[1:], im.dtype); im = np.concatenate([pad, im] if keep_low else [im, pad])
    L, R_ = left + 1, left + wide - 2; z = np.zeros((n, 1, 4), im.dtype); im = np.concatenate([z, im[:, :L], im[:, L + 1:R_], im[:, R_ + 1:], z], 1); return im.transpose(1, 0, 2) if ax else im


def paint(who, f, view, ps, act=''):
    s, v, o, hy, hx_, hh = ps; p = WHO[who]; f = f.copy(); a = f[..., 3] > 0; rgb = f[..., :3].astype(int); H = head(who, v)
    sl = ramp(p['sl'], 6, .55, 1.15) if p['sl'] else [hx(SKIN[p['skin']][1])] * 2 + [hx(SKIN[p['skin']][0])] * 4; to = ramp(p['to'], 4, .62, 1.16); leg = ramp(p['leg'], 4, .7, 1.2); ap = ramp(p['apron'], 4, .7, 1.06) if p.get('apron') else None
    st = ramp(p['stripes'], 4, .7, 1.05) if p.get('stripes') else None; belt = ramp(p.get('belt', '7a5028'), 3, .7, 1.25); up = o in (0, 4); mir = bool(o & 4)
    # the frame of the figure, in the axes of the upright body: (u, w) = columns and rows from the centre / top of the head
    hw, hl = (14, hh) if not o & 1 else (hh, 14); cy, cx = hy + (hl - 1) / 2, hx_ + (hw - 1) / 2; yy, xx = np.mgrid[0:64, 0:64]; r = o & 3
    dy, dx = yy - cy, xx - cx; w_, u_ = [(dy, dx), (-dx, dy), (-dy, -dx), (dx, -dy)][r] if False else {0: (dy, dx), 1: (dx, -dy), 2: (-dy, -dx), 3: (-dx, dy)}[r]
    if mir: u_ = -u_
    w_ = w_ + (hh - 1) / 2; out = np.zeros_like(f); outcol = lambda m, c: out.__setitem__(m, (*c, 255))
    same = lambda c: a & np.all(rgb == c, -1); body = np.zeros((64, 64), bool); legs = w_ >= hh + 4.5
    quiver = np.zeros((64, 64), bool)
    for c in QUIVER: quiver |= same(c)
    for c in STRAP: quiver |= same(c) & ((u_ < -3.5) | ((v == 'Up') & (w_ < hh)))
    known = same((0, 0, 0)) | same(INK) | same(SHADOW) | quiver
    for i, c in enumerate(SLEEVE): m = same(c); outcol(m, sl[i]); known |= m; body |= m
    for i, c in enumerate(CLOTH):
        m = same(c); outcol(m & ~legs, to[i]); outcol(m & legs, leg[i]); known |= m; body |= m
        if st: outcol(m & ~legs & (np.round(w_) % 2 == 0), st[i])
        if ap and v != 'Up': outcol(m & (np.abs(u_ - (1 if v == 'Right' else 0)) < 3.2) & (w_ > hh + .5), ap[i])
    # the clothes of the capitals (gente_reinos.py): shawl, collar, embroidered front, woven rows, sash
    for i, c in enumerate(CLOTH):
        m = same(c) & ~legs
        if p.get('weave'): wv_ = ramp(p['weave'], 4, .7, 1.12); outcol(m & (np.round(w_) % 2 == 1) & (np.round(u_ + 20.5) % 2 == 0), wv_[i])
        if p.get('front') and v != 'Up': outcol(m & (np.abs(u_ - (1.5 if v == 'Right' else 0)) < 1.1), ramp(p['front'], 4, .75, 1.12)[i])
        if p.get('shawl'): outcol(m & ((w_ < hh + 1.6) | (v == 'Up')), ramp(p['shawl'], 4, .68, 1.12)[i])
        if p.get('collar'): outcol(m & (w_ < hh + .9), ramp(p['collar'], 4, .85, 1.1)[i])
        if p.get('hem'): outcol(same(c) & legs & (w_ < hh + 5.7), ramp(p['hem'], 4, .8, 1.12)[i])
    if p.get('shawl') and not p.get('collar'):
        for i, c in enumerate(SLEEVE): outcol(same(c) & (w_ < hh + 1.6), ramp(p['shawl'], 6, .55, 1.15)[i])
    for c in STRAP: m = same(c) & ~quiver; outcol(m, (ap or to)[1]); known |= m; body |= m
    for c, i in BELT.items(): m = same(c); outcol(m, (ap[i + 1] if ap and v != 'Up' else belt[i])); outcol(m & (w_ < hh + 2.6), to[i + 1]); known |= m; body |= m
    for c, k in ((hx('e0b8a8'), 1), (hx('f6dcd0'), 0)): m = same(c); outcol(m, hx(SKIN[p['skin']][k])); known |= m; body |= m
    mark = lambda m, c: outcol(m & body & (out[..., 3] > 0), c)
    cl = np.zeros((64, 64), bool)
    for c in CLOTH: cl |= same(c)
    slv = np.zeros((64, 64), bool)
    for c in SLEEVE: slv |= same(c)
    hand = same(hx('e0b8a8')) | same(hx('f6dcd0')); hand &= w_ > hh + 1.5; by = np.zeros_like(hand)
    for sy, sx in ((0, 1), (0, -1), (1, 0), (-1, 0)): by |= np.roll(np.roll(hand, sy, 0), sx, 1)
    if p.get('cuff'): mark(slv & by, hx(p['cuff']))                                             # punos
    if p.get('boots'): b_ = ramp(p['boots'], 4, .7, 1.25); [outcol(same(c) & (w_ > hh + 6.4), b_[i]) for i, c in enumerate(CLOTH)]
    mid = 1.5 if v == 'Right' else 0
    if v != 'Up':
        if p.get('buttons'): mark(cl & ~legs & (np.abs(u_ - mid) < .8 if v == 'Right' else (u_ > 0) & (u_ < 1)) & (np.round(w_ - hh) % 2 == 1), hx(p['buttons']))
        if p.get('neck'): n_ = hx(p['neck']); mark((cl | slv) & (w_ > hh - .8) & (w_ < hh + .3) & (np.abs(u_ - mid) < 3) & (np.round(u_ + 20.5) % 2 == 0), n_); mark(cl & (w_ >= hh + .3) & (w_ < hh + 1.3) & (np.abs(u_ - mid) < 1), mix(n_, (255, 255, 255), .3))
        if p.get('buckle', 1): k_ = same(hx('946835')) | same(hx('7b4e16')) | same(hx('b78c61')); mark(k_ & (np.abs(u_ - mid) < 1) & (w_ > hh + 2.6), hx('f4d470'))
    if p.get('lace'): l_ = hx(p['lace']); mark(cl & (w_ > hh + 5.2) & (w_ < hh + 6.3) & (np.round(u_ + 20.5) % 2 == 0), l_)       # cenefa del bajo
    rest = a & ~known; out[rest] = f[rest]                                                    # swords, sparks, dust, glows: as they were
    line = same((0, 0, 0)) | same(INK); solid = body | rest; near = np.zeros_like(solid)
    for sy, sx in ((0, 1), (0, -1), (1, 0), (-1, 0), (1, 1), (1, -1), (-1, 1), (-1, -1)): near |= np.roll(np.roll(solid, sy, 0), sx, 1)
    outcol(line & near, INK)
    if s < .5: return None
    if up and p.get('skirt') and hh == 11 and w_[a & ~same(SHADOW)].max() > 13:               # the skirt: closes over the legs, the feet peep out
        x0 = hx_ + 6.5; top = hy + hh + 4
        for j, half in ((0, 4.6), (1, 5.4)):
            y = top + j
            for x in range(int(np.ceil(x0 - half - 1)), int(np.floor(x0 + half + 1)) + 1):
                if not 0 <= y < 64 or not 0 <= x < 64: continue
                d = abs(x - x0); c = INK if d > half - .2 else (ap[2] if ap and v != 'Up' and abs(x - x0) < 2.7 else to[2 if x < x0 else 1])
                if j == 1 and d <= half - .2 and (x % 3 == 0): c = to[0] if not (ap and abs(x - x0) < 2.7 and v != 'Up') else ap[1]
                if j == 0 and d <= half - .2 and p.get('lace') and x % 2 == 0: c = hx(p['lace'])
                out[y, x] = (*c, 255)
    # the head goes on last, through the same turn as the old one
    rows = np.minimum(25, np.concatenate([np.arange(UP), UP + (np.arange(hh) * 11 / hh).astype(int), np.arange(UP + 11, 26)])); T = H[rows]; pad = 3; th = len(rows)
    gone = (w_ > -1.6) & (w_ < hh - .6) & (np.abs(u_) < 7.6) & ~rest; out[gone] = 0
    Ty, Tx = np.nonzero(T[..., 3]); wv = Ty - UP - (hh - 1) / 2; uv = Tx - pad - 6.5
    if mir: uv = -uv
    py, px = {0: (wv, uv), 1: (-uv, wv), 2: (-wv, -uv), 3: (uv, -wv)}[r]; py = np.round(py + cy).astype(int); px = np.round(px + cx).astype(int); ok = (py >= 0) & (py < 64) & (px >= 0) & (px < 64)
    out[py[ok], px[ok]] = T[Ty[ok], Tx[ok]]
    if p.get('kid'): out = child(out, hy, hx_, hh, o); hy += 1
    if up and hh >= 10 and p.get('hold') and act in HOLDS:                                      # lo que lleva en la mano: al lado del cuerpo
        rows_, col, drop = THINGS[p['hold']]; side = {'Down': 1, 'Right': 1, 'Up': -1}[v] * (-1 if mir else 1); w0 = len(rows_[0]); base = hy + hh + (2 if drop < 0 else 0) + drop; near_ = (4 if v == 'Right' else 6) - (1 if p.get('kid') else 0)
        xc = hx_ + 6.5 + side * near_; x0 = int(round(xc if side > 0 else xc - w0 + 1))
        for j, r_ in enumerate(rows_):
            for i, c in enumerate(r_ if side > 0 else r_[::-1]):
                y, x = base + j, x0 + i
                if c == '.' or not (0 <= y < 64 and 0 <= x < 64) or (v == 'Up' and out[y, x, 3]): continue
                out[y, x] = (*(INK if c == '#' else col[c]), 255)
    return out


def one(a):
    who, poses = a; low = 0
    for p in sheets(who):
        b = os.path.basename(p); view = b[:-4].split('_')[-1]; fr = cells(p.replace(who, 'NpcTomas')); res = []; last = None
        for i, f in enumerate(fr):
            q = poses[(b[len(who) + 1:], i)]; r = paint(who, f, view, q, b[len(who) + 1:].split('_')[0])
            if r is None: low += 1
            res.append(r)
        good = [r for r in res if r is not None]
        if not good: continue
        for i, r in enumerate(res):
            if r is None: res[i] = next((res[j] for j in sorted(range(len(res)), key=lambda j: abs(j - i)) if res[j] is not None and j != i and poses[(b[len(who) + 1:], j)][0] >= .5), good[0])
        o = os.path.join(CH, os.path.relpath(p, BAK)); Image.fromarray(np.concatenate(res, 1)).save(o, optimize=True)
    return who, low


if __name__ == '__main__':
    for n in WHO:
        if not os.path.isdir(os.path.join(BAK, n)): shutil.copytree(os.path.join(CH, n), os.path.join(BAK, n))
    if len(sys.argv) > 1 and sys.argv[1] == 'lamina':
        L = Image.new('RGB', (9 * 150, 6 * 150), (92, 120, 80))
        for i, n in enumerate(WHO):
            for j, v in enumerate(('Down', 'Right', 'Up')):
                p = glob.glob(os.path.join(BAK, 'NpcTomas', 'Idle', f'*_Idle_{v}.png'))[0]; _, q = pose((p, 0)); im = Image.fromarray(paint(n, cells(p)[0], v, q, 'Idle')).crop((20, 26, 45, 56)).resize((125, 150), 0) if False else Image.fromarray(paint(n, cells(p)[0], v, q, 'Idle')).crop((20, 27, 44, 53)).resize((120, 130), 0)
                k = i * 3 + j; L.paste(im, (k % 9 * 150 + 15, k // 9 * 150 + 10), im)
        L.save(sys.argv[2]); sys.exit()
    with Pool(6) as pool:
        cache = os.path.join(HERE, '__pycache__', 'vecinos_poses.npy')
        if os.path.exists(cache): P_ = np.load(cache, allow_pickle=True).item()
        else:
            P_ = dict(pool.imap_unordered(pose, [(p, i) for p in sheets('NpcTomas') for i in range(len(cells(p)))], chunksize=4)); np.save(cache, P_)
        bad = [(k, round(float(v[0]), 2)) for k, v in P_.items() if v[0] < .5]; print(len(P_), 'dibujos, sin pose clara', len(bad), bad[:12])
        for r in pool.imap_unordered(one, [(n, P_) for n in (sys.argv[1:] or WHO)]): print(*r)
