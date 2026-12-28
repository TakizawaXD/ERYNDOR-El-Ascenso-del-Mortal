"""Every enemy of the game drawn from the two packs in "Nuevos sprites/" (2026-12-25).

  python Tools/CharAnim/newpacks.py --preview     only writes the contact sheet (Documentation/CharacterPreviews/enemigos_nuevos.png)
  python Tools/CharAnim/newpacks.py               replaces the art of every enemy in CAST (old sheets and clips are deleted) and
                                                  writes the packs' own magic effects to Assets/Game/Resources/PackFx
Then in Unity: Tools > Game > Build Game (it slices the sheets, makes the clips and controllers, and the prefabs).

The ids stay the same, so levels, quests, the album and saved games keep working: only the drawing changes. Where two enemies
share a pack character one of them is recoloured (see CAST). The packs draw the side view only: sheets are Left / Right.
"""
import glob, json, os, shutil, sys, uuid
import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(__file__))
import tinypack as tp                       # noqa: E402
import tinypack2 as t2                      # noqa: E402
from tinypack3 import recolour              # noqa: E402

SRC = os.path.join(tp.ROOT, 'Nuevos sprites')
P1 = os.path.join(SRC, 'Tiny RPG Character Asset Pack 01 v2.0 -Full 22 Characters', 'Characters(100x100 split)')
P2 = os.path.join(SRC, 'Tiny RPG Character Asset Pack 02 -Full 20 Characters', 'Characters(100x100 split)')
ANIMS = os.path.join(tp.ROOT, 'Assets', 'Art', 'Animations', 'Characters')
FX = os.path.join(tp.ROOT, 'Assets', 'Game', 'Resources', 'PackFx')

# game id: (pack character, None or (grey tint rgb, hue turn, saturation x, brightness x))
CAST = {
    # greenskins
    'GoblinAxe': ('Orc', None), 'GoblinViking': ('Armored Orc', None), 'GoblinShaman': ('Elite Orc', None), 'GoblinRider': ('Orc rider', None),
    'Orc': ('Orc', ((0.95, 0.9, 0.82), -28, 0.95, 0.9)), 'OrcDesert': ('Orc', ((1.1, 0.95, 0.7), -48, 0.95, 1.12)),
    'OrcFrost': ('Armored Orc', ((0.8, 0.97, 1.2), 110, 0.75, 1.12)), 'OrcCorsair': ('Armored Orc', ((0.8, 0.95, 1.0), 58, 0.95, 1.0)),
    'OrcBerserker': ('Elite Orc', ((0.9, 0.72, 0.68), -78, 1.15, 0.98)),
    # beasts
    'Bat': ('Bat', None), 'Werewolf': ('Werebear', None), 'WolfWarrior': ('Werewolf', None), 'Minotaur': ('Minotaur', None),
    'SlimeGreen': ('Slime', None), 'Tentacle': ('Slime', ((0.95, 0.75, 1.0), 185, 0.9, 0.95)),
    # the dead
    'Skeleton': ('Skeleton', None), 'SkeletonSpear': ('Armored Skeleton', None), 'SkeletonWarrior': ('Greatsword Skeleton', None),
    'SkeletonAxe': ('Skeleton Archer', None), 'Reaper': ('Necromancer', None),
    'KnightFallen': ('Armored Axeman', ((0.6, 0.85, 0.85), 150, 0.6, 0.88)), 'DarkSpearman': ('Knight Templar', ((0.42, 0.36, 0.44), 0, 1.3, 0.85)),
    'ShieldBrute': ('Knight', ((1.0, 0.8, 0.52), -18, 0.95, 0.95)),
    'DemonWraith': ('Ghostfire', ((0.95, 1.0, 1.2), 205, 0.8, 1.15)), 'WispWraith': ('Ghostfire', ((0.9, 1.1, 0.9), 105, 1.0, 1.1)),
    # blood
    'BloodMonster': ('Blood Monster_A', None), 'BloodToxic': ('Blood Monster_A', ((0.95, 1.05, 0.85), 125, 1.0, 1.0)),
    'BloodMagma': ('Blood Monster_A', ((1.1, 0.95, 0.75), 45, 1.1, 1.3)), 'HellBlood': ('Blood Monster_A', ((0.8, 0.7, 0.9), -55, 0.9, 0.85)),
    'HellBloodFlyer': ('Blood Monster_B', None), 'Maw': ('Blood Monster_B', ((0.95, 0.85, 1.05), -65, 0.9, 1.05)),
    # hell
    'ImpBlade': ('Demon_A', None), 'ImpSwarm': ('Demon_A', ((0.75, 0.7, 0.95), -75, 0.9, 0.95)), 'ImpCrossbow': ('Demon_B', None),
    'ImpTrident': ('Demon_C', None), 'DemonAxe': ('Demon_D', None), 'DemonGreat': ('Demon_E', None),
    'ScytheCultist': ('Demoness_A', None), 'Demon': ('Demoness_A', ((0.95, 0.8, 1.0), 45, 1.05, 1.0)),
    'DemonQueen': ('Demoness_B', None), 'ImpChain': ('Demoness_B', ((0.85, 0.85, 0.95), 140, 0.85, 0.95)),
    'EyeWatcher': ('Eyeball Monster', None), 'HellEye': ('Eyeball Monster', ((1.5, 0.62, 0.55), 0, 1.3, 1.1)),
    'FlameSkull': ('Ghostfire', None), 'LavaGolem': ('Flame Golem', None), 'DemonAsh': ('Flame Golem', ((1.45, 1.35, 1.3), -8, 0.8, 1.1)),
    'HellBat': ('Hellbat', None), 'Hellhound': ('Hellhound', None), 'LavaSlime': ('Lava Slime', None),
    'FireSlug': ('Lava Slime', ((1.1, 1.0, 0.8), 28, 1.1, 1.12)), 'HellMinotaur': ('Minotaur', ((0.72, 0.5, 0.5), -18, 1.25, 0.8)),
    'HellWarlock': ('Warlock', None), 'HellKnightSpear': ('Black Knight_A', None), 'HellKnightShield': ('Black Knight_B', None),
    # bosses
    'BossBloodMother': ('Blood Monster_A', ((1.05, 0.9, 0.95), -12, 1.15, 1.05)),
    'BossDemonLord': ('Demon_E', ((1.15, 0.9, 0.62), 12, 1.2, 1.05)),
    # Invocador: his own drawing, Tools/CharAnim/invocador_juego.py
    # BossOrcWarlord, BossFrostColossus and HellDevil: Tools/CharAnim/gigantes_juego.py
    
    
    'LichInferno': ('Necromancer', ((2.3, 1.7, 0.7), -60, 1.7, 1.5)), 'LichPlague': ('Necromancer', ((1.5, 1.0, 1.9), 0, 1.6, 1.4)),
}
# enemy art nobody uses any more (no prefab, scene or code names them)
UNUSED = ['BossInvocador', 'BossReySepultado', 'BossReySepultadoRoto', 'BuriedArcher', 'CryptGuard', 'CryptShade', 'CursedKnight', 'FuneralPriest']
SHOOT = {'GoblinShaman', 'SkeletonAxe', 'ImpCrossbow', 'EyeWatcher', 'HellEye', 'FlameSkull', 'DemonQueen', 'DemonGreat', 'Demon', 'DemonAsh',
         'FireSlug', 'LavaSlime', 'HellWarlock', 'HellDevil', 'WispWraith', 'BloodMonster', 'BloodMagma', 'BossDemonLord', 'BossBloodMother',
         'Invocador', 'LichInferno', 'LichPlague'}
CAT = dict(tp.CAT, PrepareAttack='Attack', AttackRecovery='Attack', Dodge='Combat', Roll='Combat', Knockback='Hurt')


def strips(name):
    t2.PACK2 = P1 if os.path.isdir(os.path.join(P1, name)) else P2
    out = t2.strips2(name)
    if 'DEATH' in out:
        out['Death'] = out.pop('DEATH')
    return out


def ev(frame, arg):
    return dict(frame=int(frame), fn='AnimEvent', arg=arg)


def clips(key, fr, cell):
    """[(clip, frames, fps, loop, events)]"""
    walk = fr.get('Walk') or fr['Walk01']
    a1 = fr.get('Attack01') or fr['Attack']
    a2 = fr.get('Attack02') or a1
    a3 = fr.get('Attack03') or a2
    hit = max(1, min(len(a1) - 1, tp.strike_frame(a1)))
    prep, act, rec = a1[:hit], a1[hit:hit + 2], a1[hit + 2:] or a1[-1:]
    shoot = key in SHOOT
    dodge = tp.dodge_frames(fr['Idle'][0], cell)
    cast = fr.get('Summon') or a3
    guard = fr.get('Block')
    out = [('Idle', fr['Idle'], 8, True, []), ('Walk', walk, 10, True, []), ('Run', walk, 14, True, []),
           ('PrepareAttack', prep, max(5, len(prep) / 0.3), False, [ev(0, 'Telegraph')]),
           ('Attack', act, max(5, len(act) / 0.22), False, [ev(0, 'HitOn'), ev(len(act) - 1, 'HitOff')]),
           ('AttackRecovery', rec, max(5, len(rec) / 0.33), False, [ev(len(rec) - 1, 'End')]),
           ('HeavyAttack', a2, 13, False, tp.attack_events(a2, False)),
           ('SpecialAttack', a3, 13, False, tp.attack_events(a3, shoot)),
           ('CastSpell', cast, 11, False, [ev(len(cast) - 1, 'End')]),
           ('Dodge', dodge, 14, False, []), ('Roll', dodge, 14, False, []),
           ('Hurt', fr['Hurt'], 13, False, []), ('Knockback', fr['Hurt'], 10, False, []), ('Death', fr['Death'], 8, False, [])]
    if guard:
        out += [('Block', guard, 10, False, []), ('BlockHit', [guard[-1], guard[-2], guard[-1]], 12, False, [])]
    else:
        out += [('Block', [dodge[0], dodge[0]], 6, False, []), ('BlockHit', [dodge[1], dodge[0]], 12, False, [])]
    return out


def frames_of(key):
    pack, tone = CAST[key]
    raw = strips(pack)
    feet, cx = tp.anchor(raw)
    cell = tp.cell_for(raw, feet, cx)
    if key in ('HellEye',):                       # the iris must stay readable: only the body turns
        pass
    fr = {k: [tp.place(recolour(f, *tone) if tone else f, feet, cx, cell) for f in v] for k, v in raw.items()}
    return fr, cell


def wipe(folder):
    if os.path.isdir(folder):
        for n in os.listdir(folder):
            p = os.path.join(folder, n)
            shutil.rmtree(p) if os.path.isdir(p) else os.remove(p)


def build(key):
    fr, cell = frames_of(key)
    root = os.path.join(tp.OUT, key)
    sheets = []
    for clip, frames, fps, loop, events in clips(key, fr, cell):
        for d in ('Left', 'Right'):
            fs = [np.ascontiguousarray(f[:, ::-1]) for f in frames] if d == 'Left' else frames
            rel = f'{CAT[clip]}/{key}_{clip}_{d}.png'
            sheets.append((rel, np.concatenate(fs, axis=1), dict(name=clip, dir=d, file=rel, frames=len(fs), seq=list(range(len(fs))),
                           fps=round(float(fps), 2), loop=loop, size=[cell * len(fs), cell], events=events)))
    wipe(root)                                    # everything is ready in memory: only now the old drawing goes
    wipe(os.path.join(ANIMS, key))
    os.makedirs(root, exist_ok=True)
    for rel, im, _ in sheets:
        p = os.path.join(root, rel)
        os.makedirs(os.path.dirname(p), exist_ok=True)
        Image.fromarray(im, 'RGBA').save(p)
    with open(os.path.join(root, f'{key}_animations.json'), 'w', encoding='utf-8') as fh:
        json.dump(dict(character=key, source=f'Tiny RPG Character Asset Pack (Nuevos sprites) / {CAST[key][0]}', cell=cell,
                       pivot=[0.5, tp.BELOW / cell], ppu=16, clips=[m for _, _, m in sheets]), fh, indent=1)
    return cell


# ------------------------------------------------------------------ the packs' own magic
EFFECTS = {   # name: (glob of the sheet, 'ground' | 'centre' | 'beam')
    'skullpillar': ('Black Knight_C_Beam.png', 'ground'), 'eyebeam': ('Eyeball Monster_Beam.png', 'beam'), 'firebeam': ('Ghostfire_Beam.png', 'beam'),
    'spikes': ('Lava Slime_Spike.png', 'ground'), 'soulbomb': ('Necromancer_Attack02_Effect.png', 'ground'), 'circle': ('Necromancer_Sumon_Effect.png', 'centre'),
    'light': ('Priest_Attack_effect.png', 'ground'), 'heal': ('Priest_Heal_effect.png', 'ground'), 'firepillar': ('Warlock_Attack02_Effect.png', 'ground'),
    'crystal': ('Wizard_Attack01_Effect.png', 'centre'), 'fireball': ('Wizard_Attack02_Effect.png', 'centre'),
    'cannonball': ('Cannonball_Black Knight_B_Attack03(32x32).png', 'centre'), 'arrow_bone': ('Arrow03(32x32).png', 'centre'),
    'arrow_demon': ('Arrow_Demon_B_Attack01(32x32).png', 'centre'),
}


def effects():
    import fix_slicing
    tmpl = open(os.path.join(FX, '..', 'Fx2', 'arcane_anim_48x48.png.meta'), encoding='utf-8').read()
    os.makedirs(FX, exist_ok=True)
    every = {os.path.basename(p): p for p in glob.glob(glob.escape(SRC) + '/**/*.png', recursive=True)}
    for name, (sheet, kind) in EFFECTS.items():
        im = Image.open(every[sheet]).convert('RGBA'); h = im.height; n = max(1, im.width // h)
        fs = [im.crop((i * h, 0, i * h + h, h)) for i in range(n)]
        b = [f.getbbox() for f in fs if f.getbbox()]
        x0, y0, x1, y1 = min(v[0] for v in b), min(v[1] for v in b), max(v[2] for v in b), max(v[3] for v in b)
        c = -(-(max(x1 - x0, y1 - y0) + 2) // 8) * 8
        ox = 0 if kind == 'beam' else (c - (x1 - x0)) // 2
        oy = c - 1 - (y1 - y0) if kind == 'ground' else (c - (y1 - y0)) // 2
        out = Image.new('RGBA', (c * n, c))
        for i, f in enumerate(fs):
            out.paste(f.crop((x0, y0, x1, y1)), (i * c + ox, oy))
        p = os.path.join(FX, name + '.png'); out.save(p)
        meta = p + '.meta'
        old = open(meta, encoding='utf-8').read() if os.path.exists(meta) else ''
        guid = old.split('guid: ')[1].split('\n')[0] if 'guid: ' in old else uuid.uuid4().hex
        first = tmpl.split('guid: ')[1].split('\n')[0]
        open(meta, 'w', encoding='utf-8', newline='\n').write(tmpl.replace(first, guid))
        pivot = [0.0, 0.5] if kind == 'beam' else [0.5, 1.0 / c] if kind == 'ground' else [0.5, 0.5]
        print('fx', name, n, 'x', c, fix_slicing.fix_sheet(p, c, pivot, False))


def preview():
    S, W, H = 3, 100, 62
    keys = list(CAST); cols = 6
    im = Image.new('RGB', (cols * W * S, -(-len(keys) // cols) * H * S), (62, 82, 58)); d = ImageDraw.Draw(im)
    for i, k in enumerate(keys):
        fr, cell = frames_of(k); a = fr.get('Attack02') or fr.get('Attack') or fr['Attack01']
        x, y = i % cols * W * S, i // cols * H * S
        for j, f in enumerate((fr['Idle'][0], a[tp.strike_frame(a)])):
            g = Image.fromarray(f, 'RGBA').crop(((cell - 50) // 2, cell - 56, (cell + 50) // 2, cell)).resize((50 * S, 56 * S), 0)
            im.paste(g, (x + j * 50 * S, y + 18), g)
        d.text((x + 4, y + 4), f'{k}  <- {CAST[k][0]}', fill='white')
    p = os.path.join(tp.ROOT, 'Documentation', 'CharacterPreviews', 'enemigos_nuevos.png')
    im.save(p); print(p)


if __name__ == '__main__':
    if '--preview' in sys.argv:
        preview()
    elif '--fx' in sys.argv:
        effects()
    else:
        for k in [a for a in sys.argv[1:] if not a.startswith('--')] or CAST:
            print(k, CAST[k][0], build(k), flush=True)
        for k in UNUSED:
            for base in (tp.OUT, ANIMS):
                p = os.path.join(base, k)
                if os.path.isdir(p):
                    shutil.rmtree(p)
                if os.path.exists(p + '.meta'):
                    os.remove(p + '.meta')
        effects()
