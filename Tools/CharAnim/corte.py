"""Las seis cortes (2026-12-29): reyes, consortes, herederos y consejeros vestidos de lo que son, con el taller de la gente de las capitales
(gente_reinos.py, vecinos.py) mas coronas, mantos de arminio, capas y cetros. Salida: Resources/Skins/Gente/<reino>_<puesto>.bytes y su _map.txt.
  python corte.py lamina <png>      python corte.py ya [reino ...]
puestos: rey (quien reina) con (consorte) h1 h2 (herederos) h1r h2r (los mismos, coronados) reyd (quien reinaba, sin corona) tes emb esp cha mag sac"""
import os, sys, glob
from multiprocessing import Pool
import numpy as np
from PIL import Image
AQUI = os.path.dirname(os.path.abspath(__file__)); TALLER = AQUI if os.path.exists(os.path.join(AQUI, 'gente_reinos.py')) else 'F:/Nueva carpeta/Juegos/Tools/CharAnim'
sys.path.insert(0, TALLER); import vecinos as V, gente_reinos as G
G.OUT = os.path.join(AQUI, '..', '..', 'Assets', 'Game', 'Resources', 'Skins', 'Gente'); P = V.P; D = dict; T_ = V.T_
# ---- coronas: G oro, g oro en sombra, F joya, f joya en sombra, A a k la tela de dentro
V.HAT.update(
 corona=T_(""".#....##....#. #G#..#GG#..#G# #GG##GFFG##GG# #GAGGAffAGGAG# #GGFGGGGGGFGG# #gggggggggggg#""", 0),
 sol=T_("""......##...... .#.#.#GG#.#.#. #G#G##GG##G#G# #GGGGGFFGGGGG# .#GGGGffGGGG#. .#gggggggggg#.""", 0),
 espinas=T_(""".#..#..#..#..# #G##G##G##G##G #G##G##G##G##G #GG#GG#FF#GG#G #GGGGGGffGGGGG #ggggggggggggg""".replace('..#..# #G', '..#.. #G').replace('##G##G ', '##G## ').replace('##G##G ', '##G## '), 0) if False else
         T_(""".#...#..#...#. #G#.#G##G#.#G# #G#.#G##G#.#G# #GG#GGFFGG#GG# #GGGGGffGGGGG# #gggggggggggg#""", 0),
 hielo=T_("""......##...... .##..#FF#..##. #FG##GFFG##GF# #GGGGGffGGGGG# #aAaAaAaAaAaA# .#kkkkkkkkkk#.""", 0),
 joyel=T_("""......##...... .....#FG#..... ....##FG##.... ..##aAFFAk##.. .#aAAkGGkAAk#. #GAAkkaakkAAG# #GGAkaAAakAGG# .#gGGGGGGGGg#.""", 0),
 quetzal=T_(""".#F##A##A##F#. #FF#FA##AF#FF# #FAF#FAAF#FAF# .#FAFfAAfFAF#. ..#GGGFFGGG#.. #GGFGGffGGFGG# #gggggggggggg#""", 0),
 aro={'Down': (6, ['GGGGFFGGGG', 'g........g']), 'Right': (6, ['..GGGGGGFFG.']), 'Up': (7, ['gGGGGGGGGg'])},
 mitra=T_("""......##...... .....#aA#..... ....#aGGA#.... ...#aAGGAA#... ..#aGGGGGGA#.. ..#aAAGGAAk#.. ..#aAAGGAAk#.. ..#GGGGGGGG#..""", -0),
 pico=T_("""........##.... ......##Ak#... .....#aAk#.... ....#aAAk#.... ...#aAAGAk#... ..#aAGAAAAk#.. #GGGGGGGGGGGG# #kkkkkkkkkkkk#""", 0),
 sombra=V.HAT['cowl'])
V.THINGS.update(
 cetro=(['.##.', '#rR#', '#GG#', '.##.', '#g#.', '#G#.', '#g#.', '#G#.', '#g#.', '#g#.', '.#..'], V.C_(r='b0203a', R='f0607a', G='ffd860', g='c8922c'), -4),
 cetro_luna=(['.##.', '#Ww#', '#W#.', '#Ww#', '.##.', '#k#.', '#g#.', '#k#.', '#k#.', '#k#.', '.#..'], V.C_(W='f0ecf4', w='a8a0bc', k='4a3a54', g='c0304a'), -4),
 cetro_sol=(['#.#.', '#G#G', '#GY#', '#GG#', '.##.', '#g#.', '#G#.', '#g#.', '#g#.', '#g#.', '.#..'], V.C_(G='ffd860', Y='fff4c0', g='c8922c'), -4),
 hacha=(['.####.', '#mMw#.', '#MMw#.', '#mMw#.', '.##w#.', '..#w#.', '..#w#.', '..#w#.', '..#d#.', '...#..'], V.C_(m='9ab0c4', M='e4f0fa', w='8a5a34', d='5a3a24'), -3),
 cetro_jade=(['.##.', '#jJ#', '#Jj#', '#GG#', '.##.', '#w#.', '#G#.', '#w#.', '#w#.', '#w#.', '.#..'], V.C_(j='1f9a70', J='70e8b0', G='f8d050', w='8a4a24'), -4),
 orbe=(['.##.', '#GG#', '.##.', '#bB#', '#Gg#', '#bb#', '.##.'], V.C_(G='ffd860', g='c8922c', b='2c56b0', B='78a8f0'), 1), bolsa=(['.#G#.', '..#..', '.#s#.', '#sSs#', '#sGs#', '.###.'], V.C_(s='8a5a34', S='b8804c', G='ffd860'), 1),
 llaves=(['.##.', '#G.#', '.##.', '#G#.', '#g#.', '#GG#', '.##.'], V.C_(G='ffd860', g='c8922c'), 1), carta=(['#####', '#wWw#', '#wrw#', '#WwW#', '#####'], V.C_(w='e8dcc0', W='fff8e4', r='c02c3c'), 2),
 pocion=(['.##.', '.wW.', '#ww#', '#pP#', '#pp#', '.##.'], V.C_(w='c8d8e0', W='f4fbff', p='3aa06a', P='90f0b0'), 1), frasco=(['.##.', '.GG.', '#pP#', '#pp#', '.##.'], V.C_(G='ffd860', p='c04a80', P='ffa0c8'), 2),
 nudos=(['####', '#wW#', '#r.y', '#y.r', '#r.y', '#..#'], V.C_(w='c89a5c', W='ecc88c', r='c8402c', y='f0b93a'), 1), calavera=(['.###.', '#wWw#', '#kwk#', '#wWw#', '.#w#.', '.#k#.', '.#k#.', '.#k#.', '.#k#.', '..#..'], V.C_(w='c8c0b4', W='f4eee0', k='2a2030'), -3))
ORO = 'ffd860'; O2 = 'e8b840'
#      quien es: el taller de siempre + capa (color), arminio (borde blanco con motas), manto (hombros)
W = {
 # Valtherion, azul y oro
 'valtherion_rey': P('long', '8a7460', 'corona', '24489a', ORO, 'full', 'tan', '3a5a8a', '1f3f8c', '2c56b0', '24386a', skirt=1, front=ORO, belt=ORO, fx='d8304a', capa='a01c30', arminio=1, hold='cetro', lace=ORO, cuff=ORO, neck=ORO),
 'valtherion_con': P('long', 'c08040', 'corona', '3a6ad0', ORO, None, 'pale', '3a7a5a', 'dfe8fa', '3a6ad0', '24489a', skirt=1, front='f4efe4', belt=ORO, fx='58b0f0', capa='24489a', arminio=1, lady=1, lace=ORO, ear='f8e080', neck='ffffff', cuff=ORO, hold='abanico'),
 'valtherion_h1': P('braids', 'c08040', 'aro', '', ORO, None, 'pale', '3a5a9a', 'c8d0dc', '2c56b0', '3a3a4a', front='f4efe4', belt=ORO, fx='58b0f0', capa='2c56b0', lady=1, boots='4a3422', cuff=ORO, buttons=ORO, ear=ORO),
 'valtherion_h2': P('messy', '6a4a30', 'aro', '', ORO, None, 'tan', '3a6a4a', 'f4efe4', '3a64a8', '2a2a48', belt=ORO, fx='d8304a', capa='24489a', boots='4a3422', collar='f4efe4', buttons=ORO, hold='libro'),
 'valtherion_tes': P('bun', '4a3022', 'band', '6a2440', ORO, None, 'tan', '4a3a24', 'ece4d4', '6a2440', '3a1828', skirt=1, collar='f4efe4', belt=ORO, lady=1, neck=ORO, ear=ORO, lace=ORO, hold='bolsa'),
 'valtherion_emb': P('short', '3a2a24', 'beret', '1f7a6a', ORO, 'mustache', 'olive', '3a5a3a', 'f4efe4', '1f7a6a', '2a3a44', front=ORO, collar='ffffff', boots='2a2230', capa='1a4a54', hold='carta', buttons=ORO),
 'valtherion_esp': P('long', '8a8a94', 'sombra', '5a5a68', 'c8c8d4', None, 'pale', '6a7a8a', '5a5a68', '6a6a7a', '3a3a48', skirt=1, belt='c8c8d4', lady=1, capa='4a4a58', dots='8a8a9a'),
 'valtherion_cha': P('bald', 'b0a8a0', None, '', ORO, 'mustache', 'pale', '4a4a5a', '1c3470', '2a2a3c', '1a1a28', front='f4efe4', collar='ffffff', boots='1a1a24', buttons=ORO, belt=ORO, hold='rollo'),
 'valtherion_mag': P('long', 'e8e8f0', 'pico', '2c3a9a', ORO, 'long', 'pale', '4a6ad0', '2c3a9a', '3a4ab0', '20286a', skirt=1, belt=ORO, lace=ORO, capa='20286a', neck=ORO, hold='baculo'),
 'valtherion_sac': P('short', 'd0ccc8', 'mitra', 'f8f4e8', ORO, 'full', 'dark', '3a2a20', 'f8f4e8', 'f8f4e8', 'c8b890', skirt=1, front='c02c3c', belt=ORO, lace=ORO, capa='c02c3c', neck=ORO, hold='cetro'),
 # Aurelith, marfil, lavanda y oro: la corona es un sol
 'aurelith_rey': P('long', 'f0e0a8', 'sol', 'b89ad8', ORO, None, 'pale', '6a5ac0', 'fffaf0', 'f8f0fc', 'c8a8e0', skirt=1, front=ORO, belt=ORO, fx='9a7ae8', capa='8a6ac8', arminio=1, lady=1, lace=ORO, ear=ORO, neck='b89af0', cuff=ORO, hold='cetro_sol'),
 'aurelith_con': P('short', '9a6a3c', 'corona', 'b89ad8', ORO, 'mustache', 'tan', '4a6a4a', 'f8f4fc', '9a88c8', '5a5070', front='f8f4fc', belt=ORO, fx='9a7ae8', capa='5a4a90', arminio=1, boots='4a3a50', cuff=ORO, hold='rollo'),
 'aurelith_h1': P('long', 'ecd890', 'aro', '', ORO, None, 'pale', '4a8ab0', 'fffaf0', 'b0a0dc', '6a6088', front='fffaf0', fx='58c0e8', capa='c8b0e8', boots='5a4a68', collar='ffffff', hold='carta', belt=ORO),
 'aurelith_h2': P('bun', 'e08a50', 'aro', '', ORO, None, 'pale', '3a8a6a', 'fff0f6', 'e89ab8', 'a86a88', skirt=1, collar='ffffff', fx='e8508a', lady=1, capa='d87aa0', lace='ffffff', ear=ORO, neck=ORO, hold='libro'),
 'aurelith_tes': P('bald', '8a7a70', None, '', ORO, 'full', 'olive', '4a4a3a', 'f4f0f8', '7a6a4a', '4a4238', shawl='e8dcc8', belt=ORO, boots='4a3a30', hold='libro', neck=ORO),
 'aurelith_emb': P('long', '4a2c24', 'beret', 'f0e8f4', ORO, None, 'dark', '3a2a4a', 'f8f4fc', '58b0b8', '2c6a78', skirt=1, front='fffaf0', belt=ORO, lady=1, capa='2c6a78', lace=ORO, ear=ORO, neck=ORO, hold='abanico'),
 'aurelith_esp': P('short', 'b8b4c0', 'sombra', '4a4468', 'c8b0e0', 'full', 'pale', '5a5a8a', '4a4468', '5a5478', '34304c', skirt=1, belt='c8b0e0', capa='34304c', hold='llaves'),
 'aurelith_cha': P('bun', '2e2430', 'flowers', '', ORO, None, 'tan', '5a3a6a', 'f8f4fc', 'c79a3e', '8a6a28', skirt=1, front='fffaf0', collar='ffffff', fx='c8a0f0', lady=1, ear='ffffff', neck='ffffff', lace='fffaf0', hold='baston'),
 'aurelith_mag': P('long', 'c8d8f0', 'pico', '6a5ac0', ORO, None, 'pale', '58a0e8', '6a5ac0', '8a78d8', '4a3e90', skirt=1, belt=ORO, lady=1, capa='4a3e90', lace=ORO, neck=ORO, ear=ORO, hold='baculo'),
 'aurelith_sac': P('long', 'e8c878', 'veil', 'fffdf4', ORO, None, 'pale', '4a8a6a', 'fffdf4', 'fffdf4', 'd8c8a0', skirt=1, front=ORO, belt=ORO, lady=1, lace=ORO, neck=ORO, hold='farol'),
 # Noxheim, luto, granate y plata: corona de espinas
 'noxheim_rey': P('long', '2a2430', 'espinas', '45173a', 'd8d4e8', None, 'pale', '7a1a34', '3a2038', '4a2440', '241420', skirt=1, front='c0304a', belt='d8d4e8', fx='e0405c', capa='2a1430', arminio=1, lady=0, hold='cetro_luna', lace='c0304a', cuff='f0ecf4', neck='f0ecf4', collar='f0ecf4'),
 'noxheim_con': P('long', '1a1620', 'espinas', '6a1f3c', 'd8d4e8', None, 'pale', '9a50b0', '7a2444', '6a1f3c', '34101e', skirt=1, front='1f1a24', belt='d8d4e8', fx='b060e0', capa='1f1a28', lady=1, lace='d8d4e8', ear='d8d4e8', neck='c0304a', cuff='d8d4e8', hold='abanico'),
 'noxheim_h1': P('braids', '1a1620', 'aro', '', 'd8d4e8', None, 'pale', 'a04060', '5a5264', '3a2a48', '241c2c', belt='d8d4e8', fx='e0405c', capa='14101a', lady=1, boots='1a1620', cuff='d8d4e8', front='6a1f3c', hold='pluma'),
 'noxheim_h2': P('messy', '3a3040', 'aro', '', 'd8d4e8', None, 'pale', '7a5aa0', 'f0ecf4', '4a3a5a', '2a2434', belt='c0304a', fx='b060e0', capa='45173a', boots='1f1a24', collar='f0ecf4', buttons='d8d4e8', hold='farol'),
 'noxheim_tes': P('short', '8a8490', 'tophat', '2a2434', 'd8b850', 'mustache', 'pale', '5a6a4a', 'd8d2e4', '3a4438', '24282a', front='d8b850', boots='1a1620', buttons='d8b850', belt='d8b850', hold='bolsa'),
 'noxheim_emb': P('long', 'c04a3a', 'veil', '4a2a54', 'd8d4e8', None, 'pale', '4a7a5a', '6a4a78', '5a3a68', '34203e', skirt=1, belt='d8d4e8', lady=1, lace='d8d4e8', neck='d8d4e8', hold='carta', front='d8d2e4'),
 'noxheim_esp': P('bald', '8a8490', 'sombra', '2a2230', 'c0304a', None, 'pale', '8a3a4a', '2a2230', '34283c', '1a1420', skirt=1, belt='c0304a', capa='1a1420', neck='d8d4e8', hold='llaves'),
 'noxheim_cha': P('short', 'd8d4e0', None, '', 'd8d4e8', 'mustache', 'pale', '5a5a6a', '2a2434', '1f1a28', '1a1620', front='f0ecf4', collar='ffffff', boots='14101a', buttons='c0304a', cuff='f0ecf4', hold='rollo'),
 'noxheim_mag': P('long', '6a5a7a', 'sombra', '3a1f5a', '90f0a0', 'long', 'pale', '50c070', '3a1f5a', '4a2a70', '24143a', skirt=1, belt='90f0a0', capa='24143a', lace='90f0a0', neck='d8d4c8', hold='calavera'),
 'noxheim_sac': P('short', 'a8a4b0', 'mitra', '3a3444', 'd8d4e8', 'full', 'pale', '6a5a8a', '3a3444', '4a4458', '24202c', skirt=1, front='d8d4e8', belt='d8d4e8', capa='6a1f3c', lace='d8d4e8', hold='farol'),
 # Valgrimm, rojo, pieles y plata: corona de hielo sobre piel
 'valgrimm_rey': P('braids', 'f0e4b8', 'hielo', 'f4f0ea', 'c8d8e8', None, 'pale', '4aa0e0', 'dfe8f0', '9a2c3a', '4a2430', skirt=1, front='dfe8f0', belt='dfe8f0', fx='70d0ff', capa='7e2430', arminio=1, lady=1, boots='4a3020', lace='dfe8f0', cuff='f4f0ea', ear='dfe8f0', neck='70d0ff', hold='hacha'),
 'valgrimm_con': P('long', 'c85a2c', 'hielo', 'b8a890', 'c8d8e8', 'long', 'pale', '3a7a9a', '8a7a68', '4a6a80', '3a3038', belt='dfe8f0', fx='70d0ff', capa='34505f', arminio=1, boots='4a3020', cuff='f4f0ea', hold='cuerno'),
 'valgrimm_h1': P('braids', 'f0dc98', 'aro', '', 'c8d8e8', None, 'pale', '4a9ad0', 'a89880', '7e2430', '4a3a34', shawl='ece4d8', belt='dfe8f0', fx='70d0ff', capa='5a4636', lady=1, boots='4a3020', cuff='ece4d8', hold='hacha'),
 'valgrimm_h2': P('messy', 'e8b058', 'aro', '', 'c8d8e8', None, 'pale', '4a8a6a', 'dfe0dc', '3a6a8a', '4a3a34', shawl='c8b8a0', belt='dfe8f0', fx='f0605a', capa='7e2430', boots='4a3020', hold='rollo'),
 'valgrimm_tes': P('bun', 'a8482c', 'fur', '6a4a34', 'ece4d8', None, 'tan', '3a6a4a', 'dfe0dc', '8a5a34', '4a3a34', skirt=1, apron='ece4d8', belt=ORO, lady=1, lace='dfe8f0', ear=ORO, hold='saco'),
 'valgrimm_emb': P('long', '6a4a30', 'fur', '34505f', 'dfe8f0', 'full', 'tan', '4a6a8a', 'a89880', '34505f', '3a3038', belt=ORO, capa='4a6a80', boots='3a2820', cuff='ece4d8', hold='carta'),
 'valgrimm_esp': P('long', 'd8d8e0', 'sombra', '5a6a78', 'c8d8e8', None, 'pale', '90c8e8', '5a6a78', '6a7a88', '3a444e', skirt=1, belt='c8d8e8', lady=1, shawl='c8bca8', neck='f4eee0', hold='baston'),
 'valgrimm_cha': P('bald', 'c87a3a', None, '', ORO, 'long', 'pale', '4a6a4a', '8a7a68', '7e2430', '3a3038', shawl='6a4a34', belt=ORO, boots='3a2820', cuff=ORO, hold='cuerno'),
 'valgrimm_mag': P('long', '9aa4b0', 'fur', '2a4a6a', 'c8d8e8', 'long', 'pale', '50d0f0', '2a4a6a', '34608a', '20344a', skirt=1, belt='70d0ff', capa='20344a', lace='70d0ff', neck='70d0ff', hold='baculo'),
 'valgrimm_sac': P('short', 'f0f0f4', 'fur', 'e8f4fa', 'ffffff', 'long', 'pale', '6ab0e0', 'e8f4fa', 'c8dcea', '7a94a8', skirt=1, belt='70a8d0', capa='a8c8dc', neck='70d0ff', lace='ffffff', hold='farol'),
 # Mirasol, naranja, turquesa y oro: turbante con joya, coronado
 'mirasol_rey': P('long', '1f1618', 'corona', 'e58a2a', ORO, None, 'dark', '3a8a5a', 'fff1c4', 'f0901c', 'b0481c', skirt=1, front='fff1c4', belt='2c8a96', fx='30c0c8', capa='c0304a', arminio=1, lady=1, lace=ORO, ear=ORO, neck=ORO, cuff=ORO, hold='cetro_sol'),
 'mirasol_con': P('short', '1f1618', 'joyel', 'fff1d8', ORO, 'full', 'dark', '4a2a18', 'fff1d8', '2c8a96', 'c8b088', skirt=1, front='fff1c4', belt='e58a2a', fx='f05040', capa='1f6a78', cuff=ORO, neck=ORO, lace=ORO, hold='jarra'),
 'mirasol_h1': P('short', '2a1c1a', 'joyel', '2c8a96', ORO, 'mustache', 'olive', '3a2a18', 'fff1d8', 'f0c060', 'fff1d8', belt='c0304a', fx='30c0c8', capa='e58a2a', boots='8a5a34', cuff=ORO, neck=ORO, hold='bolsa'),
 'mirasol_h2': P('braids', '1f1618', 'aro', '', ORO, None, 'olive', '2c8a7a', 'ffe0d0', 'e8506a', 'a03048', skirt=1, front='fff1c4', belt=ORO, fx='30c0c8', lady=1, capa='f0a040', lace=ORO, ear=ORO, neck=ORO, hold='cesta_fruta'),
 'mirasol_tes': P('bun', '2a1c1a', 'band', '7a3a8a', ORO, None, 'dark', '3a2418', 'fff1d8', '7a3a8a', '4a2458', skirt=1, belt=ORO, lady=1, lace=ORO, ear=ORO, neck=ORO, hold='libro'),
 'mirasol_emb': P('short', 'e4e0dc', 'turban', 'c87a2a', ORO, 'full', 'dark', '3a2418', 'fff1d8', 'c87a2a', '8a5030', skirt=1, belt='2c8a96', capa='8a5030', lace=ORO, hold='carta'),
 'mirasol_esp': P('long', '4a2030', 'veil', '5a2a5a', ORO, None, 'olive', '7a4a9a', '6a3a6a', '5a2a5a', '341834', skirt=1, belt=ORO, lady=1, lace=ORO, neck=ORO, hold='frasco'),
 'mirasol_cha': P('short', '2a1c1a', 'fez', '1f6a78', ORO, 'mustache', 'dark', '3a2418', 'fff1d8', '1f6a78', '6a4a30', front=ORO, belt=ORO, boots='6a3a24', buttons=ORO, hold='llaves'),
 'mirasol_mag': P('messy', '3a2420', 'veil', '3a9a6a', ORO, None, 'olive', '50b070', 'fff1c4', '3a9a6a', '1f5a40', skirt=1, belt=ORO, lady=1, capa='1f5a40', lace=ORO, hold='pocion'),
 'mirasol_sac': P('long', '1f1618', 'sol', 'fff1c4', ORO, None, 'dark', 'c08030', 'fffaea', 'fff1c4', 'd8a850', skirt=1, front=ORO, belt=ORO, fx='ff9030', lady=1, capa='f8d068', lace=ORO, neck=ORO, hold='farol'),
 # Ytzala, jade, rojo y oro: tocado de quetzal
 'ytzala_rey': P('long', '1a1414', 'quetzal', 'c8402c', 'f8d050', None, 'dark', '3a5a24', 'f8d050', '1f7a5c', 'f4ecd8', skirt=1, weave='f8d050', collar='f8d050', belt='c8402c', fx='2ad890', capa='145c44', boots='f8d050', neck='f8d050', ear='f8d050', cuff='f8d050', lace='c8402c', hold='cetro_jade', motas='f0b93a', beard_=0),
 'ytzala_con': P('long', '1a1414', 'quetzal', '1f9a70', 'f8d050', None, 'dark', '2a7a4a', 'f8d050', 'f4ecd8', 'c8a878', skirt=1, weave='c8402c', belt='f8d050', fx='f05a80', capa='b8342c', lady=1, lace='c8402c', ear='2ad890', neck='2ad890', cuff='f8d050', hold='pluma'),
 'ytzala_h1': P('short', '1f1614', 'plume', '1f9a70', 'f8d050', None, 'dark', '3a2418', None, 'c8402c', 'f4ecd8', weave='f8d050', belt='1f9a70', fx='2ad890', capa='1f7a5c', boots='c89a5c', neck='f8d050', ear='f8d050', hold='rollo'),
 'ytzala_h2': P('braids', '1a1414', 'aro', '', 'f8d050', None, 'dark', '3a3a7a', 'f8d050', '3a4aa0', '20285a', skirt=1, weave='f8d050', belt='f8d050', fx='2ad890', lady=1, capa='20285a', lace='f8d050', ear='2ad890', neck='2ad890', hold='libro'),
 'ytzala_tes': P('short', 'a8a4a0', 'band', 'c8402c', 'f8d050', None, 'dark', '3a2418', 'e8dcc4', 'c87a34', '7a4a28', weave='f4ecd8', belt='f8d050', boots='8a5a34', neck='f8d050', hold='nudos'),
 'ytzala_emb': P('long', '241a18', 'feathers', '3a8ac0', 'f8d050', None, 'olive', '3a2a1a', 'f4ecd8', '3a8ac0', '24586a', skirt=1, weave='f4ecd8', belt='f8d050', fx='f0b93a', lady=1, ear='f8d050', neck='f8d050', hold='carta'),
 'ytzala_esp': P('long', '1a1414', 'sombra', '2a4a38', '90c080', None, 'olive', '5a8a4a', '2a4a38', '345a44', '1c3226', skirt=1, belt='90c080', lady=1, dots='5a8a5a'),
 'ytzala_cha': P('bald', 'd8d4d0', 'feathers', 'e8dcc4', 'f8d050', None, 'dark', '3a2418', 'e8dcc4', '5a4a3a', '3a2e26', skirt=1, weave='f8d050', belt='f8d050', fx='f4ecd8', neck='2ab088', hold='baston'),
 'ytzala_mag': P('long', 'c8c4c0', 'quetzal', '20285a', 'f8d050', None, 'dark', '6a8af0', '20285a', '2c3a7a', '161c44', skirt=1, weave='f8d050', belt='f8d050', fx='6a9af0', capa='161c44', lace='f8d050', neck='f8d050', hold='baculo'),
 'ytzala_sac': P('long', 'f0ece8', 'feathers', 'f8d050', 'f8d050', None, 'dark', '3a2418', 'f4ecd8', 'f4ecd8', 'c8402c', skirt=1, front='f8d050', belt='1f9a70', fx='c8402c', capa='c8402c', neck='2ab088', ear='2ab088', lace='f8d050', hold='cetro_jade')}
CORONA = dict(valtherion=('corona', '24489a'), aurelith=('sol', 'b89ad8'), noxheim=('espinas', '45173a'), valgrimm=('hielo', 'f4f0ea'), mirasol=('corona', 'e58a2a'), ytzala=('quetzal', 'c8402c'))
for r, (h, c) in CORONA.items():
    for k in ('h1', 'h2'): W[f'{r}_{k}r'] = dict(W[f'{r}_{k}'], hat=h, ac=c, arminio=W[f'{r}_rey'].get('arminio'), hold=W[f'{r}_rey']['hold'])
for r in CORONA: W[f'{r}_reyd'] = dict(W[f'{r}_rey'], hat='aro', arminio=None, hold='libro')      # quien deja el trono
V.WHO.update(W)

_pinta = V.paint
def paint(who, f, view, ps, act=''):
    """El de siempre y, encima o detras, la capa: por la espalda entera, por los lados de frente, y el arminio en los hombros."""
    out = _pinta(who, f, view, ps, act); p = V.WHO[who]
    if out is None or not p.get('capa'): return out
    s, v, o, hy, hx_, hh = ps
    if o not in (0, 4) or hh != 11: return out
    mir = -1 if o == 4 else 1; x0 = hx_ + 6.5; top = hy + hh; c = V.ramp(p['capa'], 4, .6, 1.18); ink = V.INK; feet = np.nonzero((f[..., 3] > 0) & ~np.all(f[..., :3] == V.SHADOW, -1))[0].max(); bottom = min(feet - 1, top + 11); sit = act in ('Sit', 'Sleep')
    if sit: bottom = min(bottom, top + 7)
    orn = V.hx(p['gold'])
    def put(y, x, col, over):
        if 0 <= y < 64 and 0 <= x < 64 and (over or out[y, x, 3] == 0 or np.all(out[y, x, :3] == V.SHADOW)): out[y, x] = (*col, 255)
    n = bottom - top + 1
    for y in range(top, bottom + 1):
        k = (y - top) / max(1, n - 1)
        if v == 'Up':                                                                   # la espalda: toda ella capa, con dos pliegues
            half = 5.2 + 1.9 * k
            for x in range(int(np.ceil(x0 - half)), int(np.floor(x0 + half)) + 1):
                d = x - x0; col = ink if abs(d) > half - 1 or y == bottom else c[1 if round(d) in (-3, 2) and k > .25 else 3 if d < -2.4 and k < .7 else 2]
                if y == bottom - 1 and col != ink: col = (250, 246, 240) if p.get('arminio') else orn
                if y == bottom - 1 and col != ink and p.get('arminio') and x % 3 == 0: col = (60, 50, 60)
                put(y, x, col, True)
        elif v == 'Down':                                                              # de frente asoma a los dos lados, detras del cuerpo
            half = 6.3 + .9 * k
            for x in range(int(np.ceil(x0 - half - 1)), int(np.floor(x0 + half + 1)) + 1):
                d = abs(x - x0)
                if d < 3 : continue
                col = ink if d > half or y == bottom else c[2 if x < x0 else 1]
                if y == bottom - 1 and col != ink: col = (250, 246, 240) if p.get('arminio') else orn
                if y > top: put(y, x, col, False)
        else:                                                                          # de lado cuelga por detras
            back = 4.8 + 1.9 * k
            for j in range(0, int(back) + 2):
                x = int(np.floor(x0 - mir * j + .5 * (mir < 0))); col = ink if j > back or y == bottom else c[2 if j < back - 1.5 else 1]
                if y == bottom - 1 and col != ink: col = (250, 246, 240) if p.get('arminio') else orn
                if y > top: put(y, x, col, False)
    if p.get('arminio'):                                                                # cuello de arminio sobre los hombros
        for y, half in ((top, 5.6), (top + 1, 6.1)):
            for x in range(int(np.ceil(x0 - half)), int(np.floor(x0 + half)) + 1):
                if out[y, x, 3] == 0 or np.all(out[y, x, :3] == ink) and abs(x - x0) > half - 1.2: continue
                if v != 'Up' and abs(x - x0 - (1.5 * mir if v == 'Right' else 0)) < (1.2 if y == top + 1 else .1): continue
                out[y, x] = (*((74, 62, 72) if (x + 2 * (y - top)) % 4 == 0 else (252, 248, 240) if y == top else (218, 210, 206)), 255)
    return out
V.paint = paint

_frames = G.frames
def frames():
    """El mismo dibujo sirve a varias acciones: si alguna es estar o andar, lleva en la mano lo suyo (si no, el cetro desaparecia)."""
    order, mp = _frames(); acts = {}
    for n, i in mp: acts.setdefault(i, []).append(n.split('_')[0])
    global QUIETO; QUIETO = [next((a for a in acts[i] if a in V.HOLDS), None) for i in range(len(order))]
    return [(f, v, Clave(k, QUIETO[i])) for i, (f, v, k) in enumerate(order)], mp
class Texto(str):
    def split(self, *a): r = super().split(*a); return [self.act] + r[1:] if self.act else r
class Clave(tuple):
    """La clave de la pose, igual que la de siempre; solo cambia la accion que lee quien pinta."""
    def __new__(c, k, act): t = Texto(k[0]); t.act = act; return super().__new__(c, (t, k[1]))
G.frames = frames

if __name__ == '__main__':
    pp = lambda: np.load(os.path.join(V.HERE, '__pycache__', 'vecinos_poses.npy'), allow_pickle=True).item()
    if sys.argv[1] == 'lamina':
        poses = pp(); cs = {v: V.cells(glob.glob(os.path.join(V.BAK, 'NpcTomas', 'Idle', f'*_Idle_{v}.png'))[0])[0] for v in ('Down', 'Right', 'Up')}
        K = ('rey', 'con', 'h1', 'h2', 'tes', 'emb', 'esp', 'cha', 'mag', 'sac'); Z = 4; L = Image.new('RGB', (10 * 172 + 70, 6 * 160), (86, 92, 104))
        for i, r in enumerate(CORONA):
            for j, k in enumerate(K):
                for q, v in enumerate(('Down', 'Up', 'Right') if j == 0 else ('Down',)):
                    im = Image.fromarray(paint(f'{r}_{k}', cs[v], v, poses[(f'Idle_{v}.png', 0)], 'Idle')).crop((14, 24, 52, 60)).resize((38 * Z, 36 * Z), 0); L.paste(im, (j * 172 + 8, i * 160 + 8), im) if q == 0 else None
        L.save(sys.argv[2]); L = Image.new('RGB', (12 * 156, 6 * 150), (86, 92, 104))
        for i, r in enumerate(CORONA):
            j = 0
            for k in ('rey', 'con', 'h1r', 'h2'):
                for v in ('Down', 'Right', 'Up'):
                    im = Image.fromarray(paint(f'{r}_{k}', cs[v], v, poses[(f'Idle_{v}.png', 0)], 'Idle')).crop((14, 24, 52, 60)).resize((38 * Z, 36 * Z), 0); L.paste(im, (j * 156, i * 150 + 4), im); j += 1
        L.save(sys.argv[2].replace('.png', '_giros.png')); sys.exit()
    names = [n for n in W if len(sys.argv) < 3 or any(n.startswith(a) for a in sys.argv[2:])]
    with Pool(4) as pool:
        for r in pool.imap_unordered(G.one, names): print(*r, flush=True)
