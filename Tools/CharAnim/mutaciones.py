"""What a mutation puts on a body, and the nests (2026-12-25): 32 px strips, 4 frames, worn on the back by Mutation.cs. The creature looks to the right."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bestias_motor import *
from bestias import *
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Game', 'Resources', 'Mutations')
def strip(name, fn, n=4):
    im = Image.new('RGBA', (32 * n, 32))
    for t in range(n): c = Cv(32, 4); fn(c, t); im.paste(c.done(), (32 * t, 0))
    im.save(os.path.join(OUT, name + '_anim_32x32.png'))
W = lambda t, k=1: k * sin(t * pi / 2)
def corrupto(c, t):
    for x, y, r in ((-7, -4, 4), (0, -6, 5), (6, -3, 3.4), (-3, -1, 3)): c.ball((x, y - (r > 4) * W(t, .5)), r, r, R('1A2408 3E5A10 74A41C B8E84C F4FFB4'), 'wet')
    for i, (x, a) in enumerate(((-6, -2.1), (1, -1.6), (6, -1))): q = (x, -8); [c.limb(q, (q := at(q, a + .2 * j + .15 * W(t + i), 4)), 1.6 - j * .4, 1.2 - j * .35, SKIN['pantano']) for j in range(3)]
    c.eye((0, -6), AMB, 1.6)
def alfa(c, t): [c.spike((x, -2), -pi / 2 - .5 + (x + 10) * .03 + .06 * W(t + x), L, 2.6, FUR['negro'] if i % 2 else GOLD, .3) for i, (x, L) in enumerate(((-10, 12), (-6, 17), (-1, 20), (4, 18), (8, 13), (11, 9)))]
def ancestral(c, t): [c.rock((x, y), a, b, i + 3, STONE) for i, (x, y, a, b) in enumerate(((-7, -4, 5, 4), (1, -7, 6, 5), (8, -3, 4.4, 4)))]; [c.crack((x, -10), (x + 4, -2), GRN, i + 5, 1, t) for i, x in enumerate((-6, 2))]; c.ball((-5, -8), 3, 1.6, MOSS, 'fur'); c.ball((4, -12), 2.6, 1.4, MOSS, 'fur')
def colosal(c, t): [c.spike((x, 0), a, L, 3.8, HORN, b) for x, a, L, b in ((-9, -2.3, 17, .9), (-3, -1.9, 23, .7), (4, -1.4, 22, -.5), (9, -.9, 15, -.9))]
def voraz(c, t):
    o = 1.6 + 1.6 * abs(W(t))
    for x, y, a in ((-4, -5, 7), (6, -9, 5)): c.ball((x, y), a + 1.6, o + 3.2, SKIN['carne'], 'wet'); c.ball((x, y), a, o, (K, (50, 0, 14), (86, 8, 24), (130, 18, 36), (180, 50, 60)), line=False); [(c.spike((x - a + 2 + i * 2.6, y - o), pi / 2, 2.4, .7, BONE), c.spike((x - a + 3 + i * 2.6, y + o), -pi / 2, 2.2, .7, BONE)) for i in range(int(a * .7))]
def sanguinario(c, t): [c.spike((x, -1), a + .05 * W(t + x), L, 2, BLOOD, .5) for x, a, L in ((-10, -2.5, 12), (-6, -2.1, 18), (-1, -1.8, 22), (4, -1.4, 18), (9, -1, 12))]; [c.dots([(-10 + i * 5, -4 + (t * 2 + i * 3) % 7)], BLOOD[4]) for i in range(5)]
def volcanico(c, t): [c.rock((x, y), a, b, i + 9, OBS) for i, (x, y, a, b) in enumerate(((-7, -3, 5.4, 4), (0, -7, 5.4, 5.4), (8, -3, 4.6, 4)))]; c.crack((-9, -2), (9, -4), MAG, 3, 2, t); c.ball((0, -11), 2.6, 1.2, MAG, line=False); [flame(c, (x, y), 9, Pose(t=t), ORA, i) for i, (x, y) in enumerate(((-6, -7), (0, -13), (7, -7)))]
def glacial(c, t): [c.spike((x, 0), a, L, w, ICEM) for x, a, L, w in ((-10, -2.4, 13, 2.4), (-5, -2, 20, 3), (0, -1.6, 24, 3.2), (6, -1.2, 18, 2.8), (10, -.8, 12, 2.2))]; c.dots([((t * 5) % 16 - 8, -10 - t * 2)], (255, 255, 255), True)
def coraza(c, t): [(c.poly([(x - 5, 0), (x - 6, -7), (x, -11), (x + 5, -6), (x + 4, 1)], BONE), c.spike((x, -10), -pi / 2 - .3, 6, 1.6, BONE)) for x in (-8, 0, 8)]
def nido(c, t):
    r = np.random.default_rng(t); base = (LEATH, HORN, BONE, OBS)[t]
    for i in range(26): a = r.uniform(0, 6.28); p = (cos(a) * 11, sin(a) * 4 - 3); c.limb(p, at(p, a + 1.4 + r.uniform(-.5, .5), 7), 1.1, .7, base)
    [c.ball((x, y), 3, 3.8, (R('4A4030 8A7C5C C4B48C E8DCB8 FFF8E4'), R('2C3A20 5A7038 90A85C C4D890 F4FFD0'), R('3A1020 7A2438 B84C5C E48C8C FFD0C4'), R('3A1408 8A300C E06818 FFB040 FFF0B0'))[t], 'wet') for x, y in ((-4, -5), (3, -6), (0, -3))]; [c.limb((-10 + i * 4, 0), (-7 + i * 4, -1), 1.1, .8, base) for i in range(6)]
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); [strip(f.__name__, f) for f in (corrupto, alfa, ancestral, colosal, voraz, sanguinario, volcanico, glacial, coraza, nido)]
    fs = sorted(x for x in os.listdir(OUT) if x.endswith('.png')); o = Image.new('RGBA', (256, 32 * 5), (74, 88, 70, 255)); [o.paste(i := Image.open(os.path.join(OUT, f)), (k % 2 * 128, k // 2 * 32), i) for k, f in enumerate(fs)]; o.resize((1024, 640), 0).save(sys.argv[1]) if len(sys.argv) > 1 else None
