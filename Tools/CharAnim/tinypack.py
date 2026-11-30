"""Puts the REAL animations of the Tiny RPG Character Asset Pack v1.03 (Full, 20 characters) into the game.

  python Tools/CharAnim/tinypack.py --merge [Archer "Orc rider" ...]   (default; run it after roster.py / hero_actions.py)
     -> replaces the art of the 20 game characters that were cut from the pack's preview picture (see GAME below):
        Idle, Walk, Run, the attack chain, HeavyAttack, SpecialAttack, CastSpell, Block, Hurt, Death, + Attack2/3 for heroes;
        every other clip stays; each blow keeps the exact timing it had (fps fitted to the old HitOn / Projectile time)
  python Tools/CharAnim/tinypack.py --standalone [...]   -> separate Tiny<Name> characters instead (not used by the game)
     Documentation/CharacterPreviews/tinypack.png   (every character, idle frame, for review)
Then: python Tools/CharAnim/fix_slicing.py (re-slices the .meta files to the new cells), and in Unity
Tools > Art > Build Character Animations and Tools > Game > Build Game.

Source: SourceArt/Tiny RPG Character Asset Pack v1.03 -Full 20 Characters/Characters(100x100)/<Name>/<Name>/<Name>-<Anim>.png
(the plain strips, 100x100 cells; read only). The pack draws only the side view, so:
  Right = the original frames, Left = their mirror, Down / Up = the side view as well.
Each character is placed with its ground on the row 12 px above the cell bottom and its legs centred. The cell is the game's
usual 64x64 when every frame fits; characters with long weapons or effects (archer, greatsword, rider...) get a bigger cell so
nothing is cut, and the manifest says so (the Unity importer reads cell + pivot from it).
Then in Unity: Tools > Art > Build Character Animations makes the clips and an Animator controller for each one.

Clips: Idle, Walk, Run, Attack (+ Anticipation / HitOn / HitOff / ComboWindow / End events, or Projectile for shooters),
HeavyAttack, SpecialAttack, CastSpell (healers and casters), Block + BlockHit (when drawn), Hurt, Death.
"""
import glob, json, os, sys
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
PACK = os.path.join(ROOT, 'SourceArt', 'Tiny RPG Character Asset Pack v1.03 -Full 20 Characters', 'Characters(100x100)')
OUT = os.path.join(ROOT, 'Assets', 'Art', 'Characters')
PREVIEW = os.path.join(ROOT, 'Documentation', 'CharacterPreviews', 'tinypack.png')
BELOW = 12                      # rows under the feet in every cell (the game's characters use 64 - 52)
SHOOTERS = {'Archer', 'Skeleton Archer', 'Wizard', 'Priest'}
CAT = {'Idle': 'Idle', 'Walk': 'Walk', 'Run': 'Run', 'Attack': 'Attack', 'HeavyAttack': 'Attack', 'SpecialAttack': 'Special',
       'CastSpell': 'Special', 'Block': 'Combat', 'BlockHit': 'Combat', 'Hurt': 'Hurt', 'Death': 'Death'}
DIRS = ('Down', 'Up', 'Left', 'Right')


def game_name(name):
    return 'Tiny' + ''.join(w[:1].upper() + w[1:] for w in name.replace('-', ' ').split())


def strips(name):
    """{anim: [100x100 RGBA frames]} from the plain (no shadow) folder; anim names normalised (DEATH -> Death, Attack3 -> Attack03)."""
    folder = os.path.join(PACK, name, name)
    out = {}
    for p in sorted(glob.glob(os.path.join(folder, f'{name}-*.png'))):
        anim = os.path.basename(p)[len(name) + 1:-4]
        anim = anim[:1].upper() + anim[1:].lower() if anim.isupper() else anim
        if anim.startswith('Attack') and anim[6:].isdigit() and len(anim) == 7:
            anim = 'Attack0' + anim[6:]
        if anim.lower().startswith('shadow'):
            continue
        im = np.array(Image.open(p).convert('RGBA'))
        out[anim] = [im[:, i * 100:(i + 1) * 100] for i in range(im.shape[1] // 100)]
    return out


def anchor(frames):
    """feet row from the first idle frame, and the centre of the BODY (2026-11-29). The body is the solid part of the torso
    band (columns at least half as full as the fullest one), so a sword tip, a cape or a spear touching the ground no
    longer pulls the centre aside: the character stays in place when it turns and is mirrored."""
    a = frames['Idle'][0][:, :, 3] > 0
    ys, xs = np.nonzero(a)
    feet = ys.max() + 1
    top = ys.min()
    band = a[top + int((feet - top) * 0.3): top + int((feet - top) * 0.75)]
    cols = band.sum(0)
    body = np.nonzero(cols >= max(1, cols.max() * 0.5))[0]
    if len(body) == 0:
        legs = xs[ys >= feet - 3]
        return feet, (legs.min() + legs.max()) / 2.0
    return feet, (body.min() + body.max()) / 2.0


def cell_for(frames, feet, cx):
    left = right = up = down = 0
    for fs in frames.values():
        for f in fs:
            ys, xs = np.nonzero(f[:, :, 3])
            if len(xs) == 0:
                continue
            left, right = max(left, cx - xs.min()), max(right, xs.max() - cx)
            up, down = max(up, feet - ys.min()), max(down, ys.max() + 1 - feet)
    if max(left, right) <= 31 and up <= 64 - BELOW and down <= BELOW:
        return 64
    need = max(2 * (max(left, right) + 2), up + BELOW + 2, 64)
    return int(-(-need // 16) * 16)            # round up to 16 px


def place(f, feet, cx, cell):
    """100x100 source cell -> cell x cell, ground on row cell-BELOW, legs centred on (cell-1)/2."""
    out = np.zeros((cell, cell, 4), np.uint8)
    x0 = int(round(cx + .5)) - cell // 2
    y0 = feet - (cell - BELOW)
    for y in range(cell):
        Y = y + y0
        if not 0 <= Y < 100:
            continue
        xs = np.arange(cell) + x0
        ok = (xs >= 0) & (xs < 100)
        out[y, ok] = f[Y, xs[ok]]
    out[out[:, :, 3] == 0] = 0
    return out


def strike_frame(frames):
    """the frame where the weapon reaches furthest forward (the hit)."""
    best, bi = -1, len(frames) // 2
    for i, f in enumerate(frames):
        xs = np.nonzero(f[:, :, 3])[1]
        if len(xs) and xs.max() > best:
            best, bi = xs.max(), i
    return bi


def attack_events(frames, shooter, combo=False):
    n = len(frames)
    if shooter:
        rel = max(1, min(n - 2, int(round(n * 0.6))))
        ev = [dict(frame=max(0, rel - 2), fn='AnimEvent', arg='Anticipation'), dict(frame=rel, fn='AnimEvent', arg='Projectile')]
    else:
        hit = max(1, min(n - 1, strike_frame(frames)))
        ev = [dict(frame=max(0, hit - 1), fn='AnimEvent', arg='Anticipation'), dict(frame=hit, fn='AnimEvent', arg='HitOn'),
              dict(frame=min(n - 1, hit + 1), fn='AnimEvent', arg='HitOff')]
        if combo:
            ev.append(dict(frame=n - 1, fn='AnimEvent', arg='ComboWindow'))
    ev.append(dict(frame=n - 1, fn='AnimEvent', arg='End'))
    return ev


def clips_for(name, fr):
    """[(clip, frames, fps, loop, events)] picked from the pack's animations."""
    shooter = name in SHOOTERS
    walk = fr.get('Walk') or fr.get('Walk01')
    a1 = fr.get('Attack01') or fr.get('Attack')
    a2 = fr.get('Attack02') or a1
    a3 = fr.get('Attack03') or a2
    out = [('Idle', fr['Idle'], 8, True, []), ('Walk', walk, 10, True, []), ('Run', fr.get('Walk02') or walk, 14, True, []),
           ('Attack', a1, 12, False, attack_events(a1, shooter, combo=True)),
           ('HeavyAttack', a2, 11, False, attack_events(a2, shooter)),
           ('SpecialAttack', a3, 11, False, attack_events(a3, shooter))]
    if 'Heal' in fr:
        out.append(('CastSpell', fr['Heal'], 10, False, [dict(frame=len(fr['Heal']) // 2, fn='AnimEvent', arg='Projectile'),
                                                         dict(frame=len(fr['Heal']) - 1, fn='AnimEvent', arg='End')]))
    elif name == 'Wizard':
        out.append(('CastSpell', a2, 10, False, attack_events(a2, True)))
    if 'Block' in fr:
        b = fr['Block']
        out.append(('Block', b, 10, False, []))
        out.append(('BlockHit', [b[-1], b[-2] if len(b) > 1 else b[-1], b[-1]], 12, False, []))
    out += [('Hurt', fr['Hurt'], 10, False, []), ('Death', fr['Death'], 8, False, [])]
    return out


def build(name):
    fr = strips(name)
    feet, cx = anchor(fr)
    cell = cell_for(fr, feet, cx)
    key = game_name(name)
    root = os.path.join(OUT, key)
    man = []
    for clip, frames, fps, loop, events in clips_for(name, fr):
        right = [place(f, feet, cx, cell) for f in frames]
        for d in DIRS:
            fs = [np.ascontiguousarray(f[:, ::-1]) for f in right] if d == 'Left' else right
            rel = f'{CAT[clip]}/{key}_{clip}_{d}.png'
            path = os.path.join(root, rel)
            os.makedirs(os.path.dirname(path), exist_ok=True)
            sheet = np.concatenate(fs, axis=1)
            Image.fromarray(sheet, 'RGBA').save(path)
            man.append(dict(name=clip, dir=d, file=rel, frames=len(fs), seq=list(range(len(fs))), fps=fps, loop=loop,
                            size=[cell * len(fs), cell], events=events))
    with open(os.path.join(root, f'{key}_animations.json'), 'w', encoding='utf-8') as fh:
        json.dump(dict(character=key, source='Tiny RPG Character Asset Pack v1.03 / ' + name, cell=cell,
                       pivot=[0.5, BELOW / cell], ppu=16, clips=man), fh, indent=1)
    return key, cell, place(fr['Idle'][0], feet, cx, cell), len({m['name'] for m in man})


def preview(items, cols=5):
    """grid of idle frames, the central 80x64 of each cell at x4, ground aligned."""
    S, W, H = 4, 80, 64
    rows = -(-len(items) // cols)
    im = Image.new('RGBA', (cols * W * S, rows * H * S), (36, 28, 56, 255))
    for i, (key, cell, idle, _) in enumerate(items):
        c = Image.fromarray(idle, 'RGBA')
        x0, y0 = (cell - W) // 2, cell - H
        crop = c.crop((x0, y0, x0 + W, y0 + H)).resize((W * S, H * S), Image.NEAREST)
        im.alpha_composite(crop, ((i % cols) * W * S, (i // cols) * H * S))
    os.makedirs(os.path.dirname(PREVIEW), exist_ok=True)
    im.save(PREVIEW)


# =============================================================== replace the game's old versions (default mode)
# The game already had these 20 characters, cut from the pack's single preview picture (SourceArt/Referencias, roster.py)
# with made-up motion. --merge puts the pack's real animations into those same characters, keeping their names, file
# paths and every clip the pack does not draw (roll, dodge, charge... for the playable heroes).
GAME = {   # pack name: (game character, is a playable/NPC hero that also gets the Attack2 / Attack3 combo clips)
    'Knight': ('HeroKnight', True), 'Knight Templar': ('HeroCrusader', True), 'Armored Axeman': ('HeroAxeKnight', True),
    'Soldier': ('HeroSoldier', True), 'Wizard': ('HeroWizard', True), 'Swordsman': ('HeroSwordswoman', True),
    'Priest': ('HeroPriestess', True), 'Archer': ('HeroRanger', True), 'Lancer': ('HeroRider', True),
    'Werebear': ('Werewolf', False), 'Werewolf': ('WolfWarrior', False), 'Slime': ('SlimeGreen', False),
    'Orc': ('GoblinAxe', False), 'Armored Orc': ('GoblinViking', False), 'Elite Orc': ('GoblinShaman', False),
    'Orc rider': ('GoblinRider', False), 'Skeleton': ('Skeleton', False), 'Armored Skeleton': ('SkeletonSpear', False),
    'Greatsword Skeleton': ('SkeletonWarrior', False), 'Skeleton Archer': ('SkeletonAxe', False),
}
# nothing is kept from the old cut-out pose any more (2026-11-28): even the ranger's J attack uses her real bow frames
KEEP = {}
# clips Tools/CharAnim/hero_actions.py derives for the heroes (roll, sit, swim, combo...). They were made from the OLD pose,
# so --merge removes them and hero_actions.py is run again afterwards: it rebuilds them from the real frames.
DERIVED = {'ChargeEnergy', 'ChargedAttack_Charge', 'ChargedAttack_Release', 'ComboAttack', 'CriticalAttack', 'Climb', 'Defeat',
           'Jump', 'Fall', 'Land', 'Interact', 'Knockback', 'PickUp', 'Push', 'Pull', 'Roll', 'Sit', 'Sleep', 'Swim', 'Victory'}
FPS_MIN, FPS_MAX = 5.0, 30.0


def _clipdur(c):
    return len(c['seq']) / float(c['fps']) if c else 0.0


def _ev_time(c, args):
    """time (s) of the first event named in args inside clip c, following its frame sequence."""
    if not c:
        return None
    for e in c.get('events') or []:
        if e['arg'] in args and e['frame'] in c['seq']:
            return c['seq'].index(e['frame']) / float(c['fps'])
    return None


def _fps(n_frames_to_t, t, fallback):
    if t and t > 0 and n_frames_to_t > 0:
        return float(np.clip(n_frames_to_t / t, FPS_MIN, FPS_MAX))
    return float(np.clip(fallback, FPS_MIN, FPS_MAX))


def _pad_sheet(path, old, new):
    """re-place every old cell x cell frame of a sheet into the bigger cell (centred, ground row kept 12 px from the bottom)."""
    im = np.array(Image.open(path).convert('RGBA'))
    n = im.shape[1] // old
    out = np.zeros((new, new * n, 4), np.uint8)
    dx, dy = (new - old) // 2, new - old
    for i in range(n):
        out[dy:dy + old, i * new + dx:i * new + dx + old] = im[:old, i * old:(i + 1) * old]
    Image.fromarray(out, 'RGBA').save(path)
    return n


def events_like(old, n, s, default_proj):
    """events for an n-frame clip whose blow is frame s, with the SAME kinds of event the old clip had
    (a melee hit stays a melee hit, a shot stays a shot); default_proj decides when there is no old clip."""
    kinds = {e['arg'] for e in (old.get('events') or [])} if old else ({'Projectile'} if default_proj else {'HitOn', 'HitOff'})
    ev = []
    if 'Telegraph' in kinds:
        ev.append(dict(frame=0, fn='AnimEvent', arg='Telegraph'))
    ev.append(dict(frame=max(0, s - 1), fn='AnimEvent', arg='Anticipation'))
    if 'HitOn' in kinds or 'Projectile' not in kinds:
        ev.append(dict(frame=s, fn='AnimEvent', arg='HitOn'))
        ev.append(dict(frame=min(n - 1, s + 1), fn='AnimEvent', arg='HitOff'))
    if 'Projectile' in kinds:
        ev.append(dict(frame=s, fn='AnimEvent', arg='Projectile'))
    if 'ComboWindow' in kinds:
        ev.append(dict(frame=n - 1, fn='AnimEvent', arg='ComboWindow'))
    ev.append(dict(frame=n - 1, fn='AnimEvent', arg='End'))
    return ev


def dodge_frames(idle, cell):
    """a crouched forward dash made from the real idle frame (facing right): squash, slide, recover."""
    im = Image.fromarray(idle, 'RGBA')
    feet = cell - BELOW
    out = []
    for sy, dx in ((0.86, 2), (0.8, 5), (0.82, 7), (0.9, 5), (1.0, 2)):
        h = max(1, int(round(cell * sy)))
        g = im.resize((cell, h), Image.NEAREST)
        o = Image.new('RGBA', (cell, cell), (0, 0, 0, 0))
        o.paste(g, (dx, feet - int(round(feet * sy))), g)
        out.append(np.array(o))
    return out


def merge(name):
    key, hero = GAME[name]
    root = os.path.join(OUT, key)
    mpath = os.path.join(root, f'{key}_animations.json')
    man = json.load(open(mpath, encoding='utf-8'))
    fr = strips(name)
    feet, cx = anchor(fr)
    old_cell = man['cell']
    cell = max(old_cell, cell_for(fr, feet, cx))
    if cell > old_cell:                                   # make room: every sheet of the character grows to the new cell
        for c in man['clips']:
            p = os.path.join(root, c['file'])
            if os.path.exists(p):
                _pad_sheet(p, old_cell, cell)
            c['size'] = [cell * c['frames'], cell]
    clips = {(c['name'], c['dir']): c for c in man['clips']}
    right = lambda n: clips.get((n, 'Right'))
    keep = KEEP.get(key, set())
    shooter = name in SHOOTERS
    placed = {k: [place(f, feet, cx, cell) for f in v] for k, v in fr.items()}

    def put(clip, frames, fps, loop, events):
        """write the 4 direction sheets (reusing the old file paths) and the manifest entries of one clip."""
        if clip in keep:
            return
        for d in DIRS:
            if man.get('views') == '4dir' and d in ('Down', 'Up') and clip in ('Idle', 'Walk', 'Run'):
                continue                                  # drawn front / back views (import_views.py) are never overwritten
            fs = [np.ascontiguousarray(f[:, ::-1]) for f in frames] if d == 'Left' else frames
            old = clips.get((clip, d))
            rel = old['file'] if old else f'{CAT.get(clip, "Attack")}/{key}_{clip}_{d}.png'
            path = os.path.join(root, rel)
            os.makedirs(os.path.dirname(path), exist_ok=True)
            Image.fromarray(np.concatenate(fs, axis=1), 'RGBA').save(path)
            entry = dict(name=clip, dir=d, file=rel, frames=len(fs), seq=list(range(len(fs))), fps=round(fps, 2), loop=loop,
                         size=[cell * len(fs), cell], events=[dict(e) for e in events])
            if old:
                old.clear(); old.update(entry)
            else:
                man['clips'].append(entry); clips[(clip, d)] = entry

    def strike(frames):
        return max(1, min(len(frames) - 1, int(round(len(frames) * 0.6)) if shooter else strike_frame(frames)))

    walk = placed.get('Walk') or placed.get('Walk01')
    a1 = placed.get('Attack01') or placed.get('Attack')
    a2 = placed.get('Attack02') or a1
    a3 = placed.get('Attack03') or a2

    # loops: the idle at its own pace, the walk cycle as long as the old one (the feet match the movement speed)
    put('Idle', placed['Idle'], 8, True, [])
    put('Walk', walk, len(walk) / (_clipdur(right('Walk')) or len(walk) / 10.0), True, [])
    run = placed.get('Walk02') or walk                    # the run: the second walk when drawn, else the walk played faster
    put('Run', run, len(run) / (_clipdur(right('Run')) or len(run) / 14.0), True, [])
    if hero or right('Dodge'):                            # the dodge: crouched dash from the real idle pose (no old frames)
        put('Dodge', dodge_frames(placed['Idle'][0], cell), len(dodge_frames(placed['Idle'][0], cell)) / (_clipdur(right('Dodge')) or 0.4), False, [])

    # the attack chain keeps its three phases and their timing: wind-up until the blow, the blow, the recovery
    hit = strike(a1)
    prep, act, rec = a1[:hit] or a1[:1], a1[hit:hit + 2], a1[hit + 2:] or a1[-1:]
    pc, ac, rc = right('PrepareAttack'), right('Attack'), right('AttackRecovery')
    act_ev = [dict(frame=0, fn='AnimEvent', arg='HitOn')]
    if (ac and any(e['arg'] == 'Projectile' for e in ac.get('events') or [])) or (not ac and shooter):
        act_ev.append(dict(frame=0, fn='AnimEvent', arg='Projectile'))
    act_ev.append(dict(frame=len(act) - 1, fn='AnimEvent', arg='HitOff'))
    if pc and rc:
        put('PrepareAttack', prep, len(prep) / (_clipdur(pc) or 0.3), False, [dict(frame=0, fn='AnimEvent', arg='Telegraph')])
        put('Attack', act, len(act) / (_clipdur(ac) or 0.25), False, act_ev)
        put('AttackRecovery', rec, len(rec) / (_clipdur(rc) or 0.33), False, [dict(frame=len(rec) - 1, fn='AnimEvent', arg='End')])
    else:
        put('Attack', a1, _fps(hit, _ev_time(ac, ('HitOn', 'Projectile')), 12), False, attack_events(a1, shooter, combo=True))

    # one-shot moves: the blow lands when it did before (fps chosen so the strike frame meets the old HitOn / Projectile)
    def single(clip, frames, fallback_fps=11):
        old = right(clip)
        s = strike(frames)
        t = _ev_time(old, ('HitOn', 'Projectile'))
        if t is not None and t > 0:
            if s / t > FPS_MAX:                            # wind-up too long for the old timing: start the move later
                cut = s - max(1, int(t * FPS_MAX))
                frames, s = frames[cut:], s - cut
            elif s / t < FPS_MIN:                          # too short: hold the first pose a little longer
                hold = int(np.ceil(t * FPS_MIN)) - s
                frames, s = [frames[0]] * hold + list(frames), s + hold
        fps = _fps(s, t, len(frames) / (_clipdur(old) or len(frames) / fallback_fps))
        put(clip, frames, fps, False, events_like(old, len(frames), s, shooter))

    single('HeavyAttack', a2)
    single('SpecialAttack', a3 if key != 'HeroRanger' else a1)       # the ranger's bow shot (SpecialAttack) is Attack01
    if 'Heal' in placed:
        single('CastSpell', placed['Heal'])
    elif name == 'Wizard':
        single('CastSpell', a2)
    elif right('CastSpell'):                              # warriors' "spell" (interact, charge energy...): their special swing
        single('CastSpell', a3)
    if hero:                                              # real combo hits for the player chain Attack -> Attack2 -> Attack3
        t = (_clipdur(pc) + _ev_time(ac, ('HitOn', 'Projectile'))) if pc and ac and _ev_time(ac, ('HitOn', 'Projectile')) is not None else 0.3
        for clip, frames in (('Attack2', a2), ('Attack3', a3)):
            if clip in keep:
                continue
            s = strike(frames)
            like = dict(events=[dict(arg=k) for k in ('HitOn', 'HitOff', 'ComboWindow')] +
                        ([dict(arg='Projectile')] if ac and any(e['arg'] == 'Projectile' for e in ac.get('events') or []) else []))
            put(clip, frames, _fps(s, t, 12), False, events_like(like, len(frames), s, shooter))

    # reactions: as long as before
    if 'Block' in placed:
        b = placed['Block']
        put('Block', b, len(b) / (_clipdur(right('Block')) or 0.4), False, [])
        put('BlockHit', [b[-1], b[-2] if len(b) > 1 else b[-1], b[-1]], 3 / (_clipdur(right('BlockHit')) or 0.25), False, [])
    elif right('Block'):                                  # no block drawn: a guard crouch and a recoil from the real idle pose
        g = dodge_frames(placed['Idle'][0], cell)
        put('Block', [g[0], g[0]], 2 / (_clipdur(right('Block')) or 0.4), False, [])
        put('BlockHit', [np.roll(g[0], -2, axis=1), np.roll(g[0], -3, axis=1), g[0]], 3 / (_clipdur(right('BlockHit')) or 0.25), False, [])
    put('Hurt', placed['Hurt'], len(placed['Hurt']) / (_clipdur(right('Hurt')) or 0.3), False, [])
    put('Death', placed['Death'], len(placed['Death']) / (_clipdur(right('Death')) or 0.75), False, [])

    if hero:                                              # hero_actions.py rebuilds these from the new frames
        man['clips'] = [c for c in man['clips'] if c['name'] not in DERIVED]
    man['cell'] = cell
    man['pivot'] = [0.5, BELOW / cell]
    man['source'] = 'Tiny RPG Character Asset Pack v1.03 / ' + name + ' (real animations; other clips derived)'
    with open(mpath, 'w', encoding='utf-8') as fh:
        json.dump(man, fh, indent=1)
    return key, cell, placed['Idle'][0], len(man['clips'])


if __name__ == '__main__':
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    standalone = '--standalone' in sys.argv              # Tiny<Name> folders instead of replacing the game's characters
    names = args or sorted(os.listdir(PACK))
    done = []
    for n in names:
        fresh = not standalone and n in GAME and not os.path.exists(os.path.join(OUT, GAME[n][0], f'{GAME[n][0]}_animations.json'))
        if fresh:                                         # a fresh clone: the character does not exist yet -> made from scratch
            keep_name = game_name
            globals()['game_name'] = lambda nm: GAME[nm][0]
            key, cell, idle, nclips = build(n)
            globals()['game_name'] = keep_name
        else:
            key, cell, idle, nclips = build(n) if standalone else merge(n)
        done.append((key, cell, idle, nclips))
        print(f'{key:24s} cell {cell:3d}  {nclips} clips')
    if not args:
        preview(done)
        print('preview ->', PREVIEW)
