"""La gente de las seis capitales (2026-12-28): ocho vecinos por reino, cada uno con la ropa de su tierra, pintados como los aldeanos (vecinos.py)
sobre las animaciones de NpcTomas. Salida: Assets/Game/Resources/Skins/Gente/<reino>_<quien>.bytes (celdas de 48) y su _map.txt; los viste HeroSkin.
quien: f1 f2 vecinas, f3 noble, m1 m2 vecinos, m3 noble, a anciano, k nino.   python gente_reinos.py [lamina <png>] [valgrimm ...]"""
import os, sys, glob, hashlib
from multiprocessing import Pool
import numpy as np
from PIL import Image
import vecinos as V
OUT = os.path.join(V.ROOT, 'Assets', 'Game', 'Resources', 'Skins', 'Gente'); CELL, OX, OY = 48, 8, 14      # la ventana de 48 dentro del dibujo de 64
SKIP = ('ComboAttack', 'CriticalAttack', 'Charge', 'Defeat', 'Dodge', 'Land', 'Fall', 'Push', 'Pull', 'Victory', 'Death', 'Knockback', 'Roll', 'Block', 'Parry', 'Dash', 'Special', 'Heavy', 'Jump', 'Climb', 'Swim', 'Shoot', 'Bow', 'Cast')
P = V.P
WHO = {
 # Valtherion: Castilla azul y oro. Tocas, cofias, jubones con el frente bordado
 'valtherion_f1': P('long', '6a4028', 'cowl', 'ece4d4', 'f0c84c', None, 'tan', '3a5a8a', 'ece4d4', '2c56b0', '4a3a34', skirt=1, apron='f0eadc'),
 'valtherion_f2': P('braids', '3a2a24', 'band', '2c56b0', 'f0c84c', None, 'olive', '5a3a24', 'e8dcc4', '8a3040', '4a3a34', skirt=1, front='f0c84c'),
 'valtherion_f3': P('bun', '8a5a30', 'tiara', '', 'f8d860', None, 'pale', '3a6ab0', '4a78d0', '24489a', '1c3470', skirt=1, front='f0c84c', collar='f4efe4', belt='f0c84c'),
 'valtherion_m1': P('short', '4a3022', 'cap', '2c56b0', 'f0c84c', 'mustache', 'tan', '4a3a24', 'ece4d4', '7a5a38', '4a4a58', front='2c56b0'),
 'valtherion_m2': P('messy', '8a5a34', None, '', 'e8c060', None, 'olive', '3a6a4a', 'cdb68c', '3a64a8', '6a5238', apron='84552e'),
 'valtherion_m3': P('short', '2e2424', 'beret', '24489a', 'f0c84c', 'full', 'pale', '3a5a8a', '24489a', '2c56b0', '2a2a48', front='f0c84c', collar='f4efe4', belt='f0c84c'),
 'valtherion_a': P('short', 'd4d0cc', 'cap', '6a5a4a', 'e8c060', 'long', 'tan', '4a5a7a', '8a7a68', '4a5a88', '5a4a3a', shawl='6a5a4a'),
 'valtherion_k': P('messy', 'b07a3c', None, '', 'e8c060', None, 'tan', '3a6a4a', 'ece4d4', '2c56b0', '7a5a38', front='f0c84c'),
 # Aurelith: marfil, lavanda y oro. Boinas, moños, chales de encaje
 'aurelith_f1': P('bun', 'd8a860', 'band', 'b89ad8', 'f0d070', None, 'pale', '4a7ab0', 'f4f0f8', 'b89ad8', '7a6a90', skirt=1, collar='f8f4fc'),
 'aurelith_f2': P('long', '9a5a34', 'beret', 'd88aa0', 'f0d070', None, 'tan', '3a7a5a', 'f4f0f8', 'e8dcc8', '8a7a6a', skirt=1, apron='d88aa0'),
 'aurelith_f3': P('bun', 'ecd890', 'flowers', '', 'f8e080', None, 'pale', '6a5ab0', 'f8f4fc', 'f0e8f4', 'c79a3e', skirt=1, front='c79a3e', shawl='c8b0e0', belt='f0d070', fx='e888b0'),
 'aurelith_m1': P('short', 'b8823c', 'beret', '6a5a98', 'f0d070', 'mustache', 'pale', '4a6a8a', 'f4f0f8', '8a7ab8', '5a5070', stripes='f4f0f8'),
 'aurelith_m2': P('messy', '6a4028', None, '', 'e8c060', None, 'tan', '4a5a2a', 'f4f0f8', 'e0c898', '7a6a58', apron='f8f4ec', collar='d88aa0'),
 'aurelith_m3': P('long', 'e8e0d8', None, '', 'f0d070', 'mustache', 'pale', '4a7ab0', 'f4f0f8', 'e9e4f4', '9a8ab0', front='c79a3e', collar='ffffff', belt='c79a3e'),
 'aurelith_a': P('bald', 'dcdce4', None, '', 'e8c060', 'full', 'pale', '5a5a8a', 'd8d0e4', '9a88b8', '6a6078', shawl='e8dcc8'),
 'aurelith_k': P('long', 'ecc45c', 'band', 'e888b0', 'f8e080', None, 'pale', '4a8ab0', 'f8f4fc', 'e8b0c8', '9a7a90', skirt=1),
 # Noxheim: luto elegante. Capuchas, chisteras, velos, granate y plata
 'noxheim_f1': P('long', '2a2028', 'cowl', '45283e', 'd8d2e4', None, 'pale', '8a3a4a', '6a5a70', '5a2440', '2a2030', skirt=1, belt='d8d2e4'),
 'noxheim_f2': P('braids', '7a2a2a', None, '', 'd8d2e4', None, 'pale', '4a6a5a', 'd8d2e4', '3a2a44', '2a2030', skirt=1, apron='8a7a94', collar='d8d2e4'),
 'noxheim_f3': P('bun', '1f1a24', 'veil', '2e2434', 'c0304a', None, 'pale', 'a03048', '8a1f3a', '5a1430', '2a1420', skirt=1, front='d8d2e4', belt='c0304a'),
 'noxheim_m1': P('short', '3a3038', 'tophat', '3a3044', '8a1f3a', 'mustache', 'pale', '5a4a6a', '4a4054', '3a3044', '2a2434', front='d8d2e4'),
 'noxheim_m2': P('messy', '6a5a58', 'cap', '4a3a4a', 'd8d2e4', None, 'pale', '4a6a6a', '8a8094', '5a4a58', '3a3440', apron='3a2a34'),
 'noxheim_m3': P('long', 'c8c4d0', 'tophat', '45173a', 'd8d2e4', None, 'pale', 'a03048', '45173a', '6a1f3c', '2a1a28', front='d8d2e4', collar='f0ecf4', belt='d8d2e4'),
 'noxheim_a': P('bald', 'a8a4b0', 'cowl', '3a3444', 'd8d2e4', 'long', 'pale', '6a5a8a', '3a3444', '4a4054', '2a2434', skirt=1),
 'noxheim_k': P('messy', '1f1a24', None, '', 'd8d2e4', None, 'pale', '8a3a5a', 'd8d2e4', '6a1f3c', '3a3040', collar='f0ecf4'),
 # Valgrimm: norte. Pieles al cuello, trenzas, barbas, lana roja
 'valgrimm_f1': P('braids', 'e8c878', 'band', '7e2430', 'dfe8f0', None, 'pale', '4a8ac0', 'dfe0dc', '7e2430', '4a3a34', skirt=1, shawl='b8a890'),
 'valgrimm_f2': P('braids', 'c85a2c', 'fur', '6a4a34', 'ece4d8', None, 'pale', '3a7a5a', 'a89880', '4a6a80', '4a3a34', skirt=1, collar='ece4d8', apron='8a6a4a'),
 'valgrimm_f3': P('long', 'f0e4b8', 'tiara', '', 'dfe8f0', None, 'pale', '5a9ad0', 'dfe8f0', '9a2c3a', '4a2430', skirt=1, shawl='f4f0ea', belt='dfe8f0'),
 'valgrimm_m1': P('long', 'd8a850', None, '', 'e8c060', 'long', 'pale', '4a8ac0', '8a7a68', '7e2430', '5a4838', shawl='a89880'),
 'valgrimm_m2': P('short', 'a8482c', 'fur', '7e2430', 'ece4d8', 'full', 'tan', '4a6a4a', 'a89880', '5a6a78', '4a3a34', collar='ece4d8'),
 'valgrimm_m3': P('long', '4a3428', 'fur', '9a2c3a', 'f4f0ea', 'long', 'pale', '5a9ad0', '6a2430', '9a2c3a', '3a3038', shawl='f4f0ea', belt='dfe8f0'),
 'valgrimm_a': P('bald', 'e8e8ec', None, '', 'e8c060', 'long', 'pale', '6a8aa8', '7a6a58', '5a5a68', '4a3a34', shawl='c8bca8'),
 'valgrimm_k': P('messy', 'f0dc98', 'fur', '4a6a80', 'ece4d8', None, 'pale', '4a8ac0', 'a89880', 'a83a40', '5a4838', collar='ece4d8'),
 # Mirasol: sur caliente. Turbantes, feces, velos, naranja y turquesa
 'mirasol_f1': P('long', '2a1c1a', 'veil', 'e58a2a', 'fff1c4', None, 'olive', '3a6a4a', 'fff1d8', 'e58a2a', '8a4a24', skirt=1, belt='2c8a96'),
 'mirasol_f2': P('braids', '2a1c1a', 'straw', 'e8c468', 'd8503a', None, 'dark', '3a2418', 'fff1d8', '2c8a96', '5a4430', skirt=1, front='fff1c4'),
 'mirasol_f3': P('long', '1f1618', 'veil', 'c0304a', 'f8d860', None, 'olive', '2c7a6a', 'fff1c4', 'd8602a', 'a03a20', skirt=1, front='f8d860', shawl='c0304a', belt='f8d860'),
 'mirasol_m1': P('short', '2a1c1a', 'turban', 'fff1d8', 'e58a2a', 'full', 'dark', '3a2418', 'fff1d8', 'e58a2a', 'c8b088', belt='2c8a96'),
 'mirasol_m2': P('short', '2e2020', 'fez', 'b83028', 'f8d860', 'mustache', 'olive', '4a3a24', 'fff1d8', '2c8a96', '7a5a40', front='fff1c4', belt='b83028'),
 'mirasol_m3': P('short', '1f1618', 'turban', '2c8a96', 'f8d860', 'long', 'dark', '3a2418', 'fff1c4', 'f0c060', 'c87a2a', skirt=1, front='d8503a', belt='d8503a'),
 'mirasol_a': P('short', 'e4e0dc', 'turban', 'e8dcc4', 'c87a2a', 'long', 'dark', '3a2a20', 'e8dcc4', 'c8a878', '8a7458', skirt=1),
 'mirasol_k': P('messy', '2a1c1a', 'fez', 'e58a2a', 'fff1c4', None, 'dark', '3a2418', 'fff1d8', '3aa0a8', 'c8b088', belt='e58a2a'),
 # Ytzala: selva. Tocados de plumas, ponchos tejidos, jade y oro
 'ytzala_f1': P('braids', '1f1614', 'flowers', '', 'f0b93a', None, 'dark', '3a2418', 'f4ecd8', 'c8402c', '6a4430', skirt=1, weave='f0b93a', fx='e84a6a'),
 'ytzala_f2': P('long', '241a18', 'band', '1f7a5c', 'f0b93a', None, 'olive', '3a2a1a', None, 'f4ecd8', '8a5a34', skirt=1, hem='1f7a5c', front='c8402c', belt='1f7a5c'),
 'ytzala_f3': P('long', '1a1414', 'feathers', '1f9a70', 'f8d050', None, 'dark', '2a5a3a', 'f8d050', '1f7a5c', '145040', skirt=1, weave='f8d050', collar='f8d050', fx='d8403a'),
 'ytzala_m1': P('short', '1f1614', 'band', 'c8402c', 'f0b93a', None, 'dark', '3a2418', None, 'c87a34', 'f4ecd8', weave='1f7a5c'),
 'ytzala_m2': P('long', '241a18', 'plume', '1f7a5c', 'f0b93a', None, 'olive', '3a2a1a', None, '1f7a5c', '8a5a34', weave='f4ecd8', belt='c8402c', fx='d8403a'),
 'ytzala_m3': P('long', '1a1414', 'feathers', 'c8402c', 'f8d050', None, 'dark', '3a2418', 'f8d050', 'b8342c', '6a2a24', weave='f8d050', collar='f8d050', belt='1f9a70', fx='2ab088'),
 'ytzala_a': P('long', 'd8d4d0', 'band', '1f7a5c', 'f0b93a', None, 'dark', '3a2a20', 'e8dcc4', '7a5a48', '5a4030', skirt=1, shawl='1f7a5c', weave='f0b93a'),
 'ytzala_k': P('messy', '1f1614', 'plume', 'c8402c', 'f0b93a', None, 'dark', '3a2418', None, 'f0b93a', '1f7a5c', fx='1f9a70')}
D = dict; O = 'f0c84c'
MORE = {
 'valtherion_f1': D(hold='cesta_pan', lace='f0c84c', neck=O, dots='2c56b0'), 'valtherion_f2': D(hold='cesta_fruta', lace=O, ear=O, neck='f4efe4'), 'valtherion_f3': D(hold='abanico', lace='f8e8a0', ear='f8e080', cuff=O, neck='ffffff'), 'valtherion_m1': D(boots='4a3422', buttons=O, hold='saco'),
 'valtherion_m2': D(boots='4a3422', cuff=O, hold='martillo'), 'valtherion_m3': D(boots='2a2230', cuff=O, buttons='ffffff', hold='rollo'), 'valtherion_a': D(boots='3a2a24', hold='baston'), 'valtherion_k': D(boots='4a3422', hold='espadita'),
 'aurelith_f1': D(hold='cesta_flor', lace='f8f4fc', ear=O, neck=O), 'aurelith_f2': D(hold='cesta_pan', lace='d88aa0', ear=O, dots='f8f4fc'), 'aurelith_f3': D(hold='abanico', lace='f0d070', ear='f8e080', neck='ffffff', cuff='c79a3e'), 'aurelith_m1': D(boots='4a3a50', cuff='6a5a98', hold='rollo'),
 'aurelith_m2': D(boots='6a5040', buttons='d88aa0', hold='cesta_fruta'), 'aurelith_m3': D(boots='f4f0f8', cuff='c79a3e', buttons='c79a3e', hold='libro'), 'aurelith_a': D(boots='5a5068', hold='baston', neck='c79a3e'), 'aurelith_k': D(lace='ffffff', ear=O, hold='pelota', neck='ffffff'),
 'noxheim_f1': D(hold='farol', lace='8a6a94', neck='d8d2e4', dots='c0304a'), 'noxheim_f2': D(hold='cesta_fruta', lace='d8d2e4', ear='c0304a', neck='c0304a'), 'noxheim_f3': D(hold='abanico', lace='c0304a', ear='f0ecf4', neck='f0ecf4', cuff='c0304a'), 'noxheim_m1': D(boots='1f1a24', cuff='d8d2e4', buttons='c0304a', hold='farol'),
 'noxheim_m2': D(boots='2a2430', cuff='d8d2e4', hold='saco', dots='d8d2e4'), 'noxheim_m3': D(boots='1f1a24', cuff='f0ecf4', buttons='c0304a', hold='libro'), 'noxheim_a': D(hold='baston', lace='d8d2e4', neck='d8d2e4'), 'noxheim_k': D(boots='1f1a24', buttons='d8d2e4', hold='libro'),
 'valgrimm_f1': D(hold='cesta_pan', lace='dfe8f0', ear='dfe8f0', neck='dfe8f0'), 'valgrimm_f2': D(hold='jarra', lace='ece4d8', ear=O, cuff='7e2430'), 'valgrimm_f3': D(lace='dfe8f0', ear='dfe8f0', cuff='f4f0ea', neck='5a9ad0'), 'valgrimm_m1': D(boots='4a3020', cuff='c8a878', hold='cuerno', buttons='dfe8f0'),
 'valgrimm_m2': D(boots='4a3020', cuff='ece4d8', hold='martillo', buttons=O), 'valgrimm_m3': D(boots='2a2024', cuff='f4f0ea', buttons='dfe8f0', hold='cuerno'), 'valgrimm_a': D(boots='4a3020', hold='baston'), 'valgrimm_k': D(boots='4a3020', cuff='ece4d8', hold='espadita'),
 'mirasol_f1': D(hold='cantaro', lace='fff1c4', neck='f8d860', dots='c0304a'), 'mirasol_f2': D(hold='cesta_fruta', lace='f8d860', ear='f8d860', neck='d8503a'), 'mirasol_f3': D(hold='abanico', lace='f8d860', neck='f8d860', cuff='f8d860', dots='f8d860'), 'mirasol_m1': D(boots='8a5a34', cuff='e58a2a', hold='saco', dots='2c8a96'),
 'mirasol_m2': D(boots='6a3a24', cuff='b83028', buttons='f8d860', hold='rollo'), 'mirasol_m3': D(lace='d8503a', cuff='f8d860', neck='f8d860', dots='f8d860', hold='libro'), 'mirasol_a': D(hold='baston', lace='c87a2a', neck='2c8a96'), 'mirasol_k': D(boots='8a5a34', buttons='fff1c4', hold='pelota'),
 'ytzala_f1': D(hold='maiz', lace='f0b93a', ear='2ab088', neck='2ab088'), 'ytzala_f2': D(hold='cesta_fruta', lace='c8402c', ear='f0b93a', neck='2ab088'), 'ytzala_f3': D(hold='pluma', lace='f8d050', ear='f8d050', neck='d8403a'), 'ytzala_m1': D(boots='8a5a34', neck='f0b93a', hold='maiz', ear='f0b93a'),
 'ytzala_m2': D(boots='8a5a34', neck='c8402c', hold='cantaro', ear='f0b93a'), 'ytzala_m3': D(boots='f8d050', neck='1f9a70', cuff='1f9a70', hold='pluma', ear='f8d050'), 'ytzala_a': D(hold='baston', lace='f0b93a', neck='f0b93a', ear='2ab088'), 'ytzala_k': D(boots='8a5a34', neck='f0b93a', hold='pelota')}
# los otros dos ninos de cada reino: (ropa, detalles)
KIDS = {
 'valtherion_k2': (P('braids', '6a4028', 'flowers', '', 'f0c84c', None, 'tan', '3a5a8a', 'ece4d4', '3a64a8', '4a3a34', skirt=1, apron='f0eadc', fx='e85a6a'), D(lace='f0c84c', hold='cesta_flor', neck=O)),
 'valtherion_k3': (P('short', '2e2424', 'cap', '8a3040', 'f0c84c', None, 'olive', '5a3a24', 'e8dcc4', '7a5a38', '4a4a58'), D(boots='4a3422', buttons=O, hold='cesta_pan')),
 'aurelith_k2': (P('messy', 'b8823c', 'beret', '8a7ab8', 'f0d070', None, 'tan', '3a7a5a', 'f4f0f8', 'e0c898', '6a6078', stripes='f8f4fc'), D(boots='6a5040', hold='libro')),
 'aurelith_k3': (P('bun', '9a5a34', 'flowers', '', 'f8e080', None, 'pale', '6a5ab0', 'f8f4fc', 'b89ad8', '7a6a90', skirt=1, collar='ffffff', fx='e888b0'), D(lace='ffffff', ear=O, hold='cesta_flor')),
 'noxheim_k2': (P('braids', '1f1a24', None, '', 'd8d2e4', None, 'pale', 'a03048', 'd8d2e4', '3a2a44', '2a2030', skirt=1, collar='f0ecf4'), D(lace='8a7a94', neck='c0304a', hold='farol')),
 'noxheim_k3': (P('messy', '7a2a2a', 'tophat', '3a3044', '8a1f3a', None, 'pale', '4a6a5a', '6a5a70', '4a3a4a', '2a2434'), D(boots='1f1a24', buttons='d8d2e4', hold='pelota')),
 'valgrimm_k2': (P('braids', 'c85a2c', 'band', '4a6a80', 'dfe8f0', None, 'pale', '3a7a5a', 'dfe0dc', '7e2430', '4a3a34', skirt=1, shawl='ece4d8'), D(lace='dfe8f0', hold='cesta_pan')),
 'valgrimm_k3': (P('long', 'e8c878', 'fur', '7e2430', 'f4f0ea', None, 'pale', '4a8ac0', '8a7a68', '5a6a78', '4a3a34', collar='ece4d8'), D(boots='4a3020', cuff='ece4d8', hold='cuerno')),
 'mirasol_k2': (P('braids', '1f1618', 'veil', 'd8503a', 'f8d860', None, 'olive', '3a6a4a', 'fff1c4', 'e58a2a', '8a4a24', skirt=1, front='fff1c4'), D(lace='f8d860', neck='f8d860', hold='cesta_fruta')),
 'mirasol_k3': (P('short', '2a1c1a', 'turban', 'fff1d8', '2c8a96', None, 'dark', '3a2418', 'fff1d8', 'c0304a', 'c8b088', belt='f8d860'), D(boots='8a5a34', hold='cantaro')),
 'ytzala_k2': (P('braids', '241a18', 'flowers', '', 'f0b93a', None, 'olive', '3a2a1a', None, 'f4ecd8', 'c8402c', skirt=1, weave='c8402c', fx='2ab088'), D(lace='1f7a5c', ear='f0b93a', neck='2ab088', hold='maiz')),
 'ytzala_k3': (P('long', '1a1414', 'band', 'c8402c', 'f8d050', None, 'dark', '2a5a3a', None, '1f7a5c', '6a2a24', weave='f0b93a'), D(boots='8a5a34', neck='f0b93a', hold='pluma'))}
for n_, (w_, m_) in KIDS.items(): WHO[n_] = w_; MORE[n_] = m_
WHO = {k: WHO[k] for r in ('valtherion', 'aurelith', 'noxheim', 'valgrimm', 'mirasol', 'ytzala') for k in WHO if k.startswith(r)}
for n_ in WHO:
    if n_.split('_')[1][0] == 'k': MORE[n_]['kid'] = 1
for n_, m_ in MORE.items(): WHO[n_].update(m_)
V.WHO.update(WHO); POSES = None
def frames():
    seen = {}; order = []; mp = []
    for p in V.sheets('NpcTomas'):
        n = os.path.basename(p)[9:-4]; act, view = n.rsplit('_', 1)
        if act.startswith(SKIP) or any(k in act for k in SKIP): continue
        for i, f in enumerate(V.cells(p)):
            h = (hashlib.md5(f.tobytes()).digest(), view)
            if h not in seen: seen[h] = len(order); order.append((f, view, (n + '.png', i)))
            mp.append((f'{n}_{i}', seen[h]))
    return order, mp
def one(who):
    poses = np.load(os.path.join(V.HERE, '__pycache__', 'vecinos_poses.npy'), allow_pickle=True).item(); order, mp = frames(); res = [V.paint(who, f, v, poses[k], k[0].split('_')[0]) for f, v, k in order]
    last = next(r for r in res if r is not None); cut = 0
    for i, r in enumerate(res):
        if r is None: res[i] = last
        else: last = r
        c = res[i].copy(); c[OY:OY + CELL, OX:OX + CELL] = 0; cut = max(cut, int((c[..., 3] > 0).sum()))
    rows = -(-len(res) // 20); im = np.zeros((rows * CELL, 20 * CELL, 4), np.uint8)
    for i, r in enumerate(res): im[i // 20 * CELL:i // 20 * CELL + CELL, i % 20 * CELL:i % 20 * CELL + CELL] = r[OY:OY + CELL, OX:OX + CELL]
    p = os.path.join(OUT, who + '.bytes'); Image.fromarray(im).save(p, 'PNG', optimize=True)
    with open(os.path.join(OUT, who + '_map.txt'), 'w') as f: f.write(f'@crop {OX},{64 - OY - CELL}\n' .replace(',', 'x') + '\n'.join(f'{k} {i}' for k, i in mp))
    return who, len(res), len(mp), os.path.getsize(p) // 1024, cut
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    if len(sys.argv) > 1 and sys.argv[1] == 'lamina':
        poses = np.load(os.path.join(V.HERE, '__pycache__', 'vecinos_poses.npy'), allow_pickle=True).item(); L = Image.new('RGB', (20 * 112, 6 * 120), (92, 120, 80)); cs = {v: V.cells(glob.glob(os.path.join(V.BAK, 'NpcTomas', 'Idle', f'*_Idle_{v}.png'))[0])[0] for v in ('Down', 'Right', 'Up')}
        for i, n in enumerate(WHO):
            for j, v in enumerate(('Down', 'Right' if i % 2 else 'Up')): im = Image.fromarray(V.paint(n, cs[v], v, poses[(f'Idle_{v}.png', 0)], 'Idle')).crop((19, 28, 47, 56)).resize((112, 112), 0); L.paste(im, ((i % 10 * 2 + j) * 112, i // 10 * 120 + 4), im)
        L.save(sys.argv[2]); ks = [n for n in WHO if '_k' in n]; L = Image.new('RGB', (9 * 200, 6 * 118 // 1), (92, 120, 80)); ad = {}
        tests = [('Idle_Down', 0), ('Walk_Down', 1), ('Walk_Right', 1), ('Sit_Down', 0), ('Sleep_Down', -1), ('Hurt_Down', 1), ('Attack_Down', 2), ('PickUp_Down', 1), ('Run_Up', 1)]
        for i, n in enumerate(['valtherion_m2'] + ks[::4]):
            for j, (t, c) in enumerate(tests):
                fs_ = glob.glob(os.path.join(V.BAK, 'NpcTomas', '*', f'*_{t}.png'))
                if not fs_: continue
                cl = V.cells(fs_[0]); c = c % len(cl); r = V.paint(n, cl[c], t.split('_')[1], poses[(t + '.png', c)], t.split('_')[0])
                if r is not None: im = Image.fromarray(r).crop((12, 24, 52, 60)).resize((120, 108), 0); L.paste(im, (j * 200, i * 118 + 4), im)
        L.save(sys.argv[2].replace('.png', '_ninos.png')); sys.exit()
    with Pool(5) as pool:
        for r in pool.imap_unordered(one, [n for n in WHO if len(sys.argv) < 2 or any(n.startswith(a) for a in sys.argv[1:])]): print(*r, flush=True)
