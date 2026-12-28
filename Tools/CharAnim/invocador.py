"""El Invocador, jefe: hoja 1 (8 x 10 celdas) dibujada por codigo.
python Tools/CharAnim/invocador.py [salida.png] -> Nuevos sprites/Invocador/hoja1.png"""
import math, random, sys
from PIL import Image, ImageDraw, ImageChops
H = lambda s: tuple(int(s[i:i+2], 16) for i in (0, 2, 4)) + (255,)
K, R0, R1, R2, R3 = map(H, ('0B0812', '1A1426', '2B2140', '43345F', '65518A'))
B1, B2, B3, B4, G1, G2 = map(H, ('E0D6B8', 'A89A78', '6B5F4C', '3F3733', 'B08A3E', '6E5324'))
M1, M2, M3, M4 = map(H, ('7A2FD6', 'A64DFF', 'D9A6FF', 'F6E9FF'))
GREEN, CYAN = (0, 255, 0, 255), (0, 255, 255, 255)
CW0, CH0, OX, OY = 132, 128, 12, 17               # cell, and where the drawing starts inside it
O = 34; S = (112 + 2 * O, 104 + 2 * O); GY = 96
sin, cos, pi = math.sin, math.cos, math.pi

def layer():
    im = Image.new('RGBA', S); return im, ImageDraw.Draw(im)
def p(*pts): return [(round(x) + O, round(y) + O) for x, y in pts]
def shift(a, x, y):
    o = Image.new('L', S); o.paste(a, (x, y)); return o
def tint(im, mask, col): im.paste(Image.new('RGBA', S, col), (0, 0), mask)
def outline(im, col=K):
    a = im.getchannel('A'); m = a
    for x, y in ((1, 0), (-1, 0), (0, 1), (0, -1)): m = ImageChops.lighter(m, shift(a, x, y))
    o = Image.new('RGBA', S); tint(o, m, col); o.alpha_composite(im); return o
def shade(im, hi=None, lo=None, n=1, m=2):
    """light from above-left, shadow below-right, like the packs"""
    a = im.getchannel('A')
    if lo: tint(im, ImageChops.subtract(a, shift(a, -m, -m)), lo)
    if hi: tint(im, ImageChops.subtract(a, shift(a, n, n)), hi)
    return im
def stamp(im, rows, x, y, key):
    q = im.load()
    for j, r in enumerate(rows):
        for i, c in enumerate(r):
            if c in key: q[round(x) + i + O, round(y) + j + O] = key[c]

SKULL = ["....dddddd.....", "..ddbbbbbbdd...", ".ddbbbbebbbbd..", ".dbbbbeeebbbbd.", ".dbbbbbebbbbbd.", ".kkkbbbbbbbkkk.", ".dkkkkbbbkkkkb.", ".dbkeekkbkeekB.",
         ".dbbkeekkeekBB.", ".ddbbkkBBkkBBb.", "..ddbbBkkBBBb..", "...dbBBkkBBb...", "...kBkBkBkBkB..", "...kBkBkBkBkB.."]
JAW = ["...BkBkBkBkB...", "...dBkBkBkBd...", "....dbbbbbd....", ".....dbbbd.....", "......dbd......"]

def flame(cv, x, y, n, t):
    if n <= 0: return
    im, d = layer(); h = 2 + n * 2; s = (0, 1, 0, -1)[int(t) % 4]
    d.polygon(p((x - 1, y), (x + 2, y), (x + 2, y - h * .5), (x + s, y - h - 1), (x - 1, y - h * .5)), fill=M1)
    d.line(p((x, y), (x, y - h * .7)), fill=M3); d.line(p((x + 1, y), (x + 1, y - h * .4)), fill=M4); cv.alpha_composite(im)
def candle(cv, x, y, h, fire, t):
    im, d = layer(); d.rectangle(p((x - 1, y - h), (x + 1, y)), fill=B1); d.line(p((x + 1, y - h), (x + 1, y)), fill=B3)
    d.point(p((x - 2, y - h + 3), (x - 2, y - h + 4), (x + 2, y - 1), (x - 2, y), (x + 2, y)), fill=B2); cv.alpha_composite(outline(im)); flame(cv, x, y - h - 1, fire, t)

def hand(cv, x, y, f, k=1.0, curl=.5, col=(B1, B2, B3), spread=.42, n=4):
    """a great claw: palm and jointed fingers"""
    im, d = layer(); r = 2.1 * k; d.ellipse(p((x - r, y - r), (x + r, y + r)), fill=col[1]); d.ellipse(p((x - r, y - r), (x + r - 1.5, y + r - 1.5)), fill=col[0])
    for i in range(n):
        g = f + (i - (n - 1) / 2) * spread; L = (4.6 if 0 < i < n - 1 else 3.6) * k
        a = (x + cos(g) * (r + L * .7), y + sin(g) * (r + L * .7)); g2 = g + curl; b = (a[0] + cos(g2) * L, a[1] + sin(g2) * L)
        d.line(p((x + cos(g) * r, y + sin(g) * r), a), fill=col[0], width=2 if k >= .9 else 1); d.line(p(a, b), fill=col[1]); d.point(p(b), fill=col[2]); d.point(p(a), fill=col[2])
    cv.alpha_composite(outline(im))

def arm(cv, s, h, L=(24, 24), bend=1, far=False, curl=.5, turn=0, k=1.15, sleeve=True, orb=0, t=0):
    (sx, sy), (hx, hy) = s, h; dx, dy = hx - sx, hy - sy; D = max(.1, math.hypot(dx, dy)); a, b = L
    if D > a + b - .5: q = D / (a + b - .5); a *= q; b *= q
    m = (a * a - b * b + D * D) / (2 * D); q = math.sqrt(max(0, a * a - m * m)) * bend
    ex, ey = sx + dx * m / D - dy * q / D, sy + dy * m / D + dx * q / D; f = math.atan2(hy - ey, hx - ex); nx, ny = -sin(f), cos(f)
    col = (B2, B3, B4) if far else (B1, B2, B3)
    im, d = layer()
    d.line(p((ex + nx * 1.3, ey + ny * 1.3), (hx + nx, hy + ny)), fill=col[1], width=2); d.line(p((ex - nx * 1.3, ey - ny * 1.3), (hx - nx, hy - ny)), fill=col[0], width=2)
    cv.alpha_composite(outline(im)); hand(cv, hx + cos(f) * 2, hy + sin(f) * 2, f + turn, k, curl, col)
    if sleeve:
        im, d = layer(); cx, cy = ex + (hx - ex) * .38, ey + (hy - ey) * .38; w = sin(t * .8) * 1.5
        pts = ((sx - 5, sy - 5), (sx + 5, sy - 4), (ex + 3, ey - 5), (cx, cy - 5), (cx + 2, cy + 3), (cx + 1 + w, cy + 11), (cx - 3, cy + 8), (cx - 5 + w, cy + 16), (cx - 8, cy + 9), (ex - 7 + w, ey + 13), (ex - 5, ey + 3), (sx - 6, sy + 6))
        d.polygon(p(*((x, min(y, GY - 1)) for x, y in pts)), fill=R0 if far else R1)
        shade(im, None if far else R2, R0, 2, 2)
        d.line(p((cx, cy - 4), (cx + 2, cy + 3), (cx + 1 + w, cy + 10)), fill=G2); cv.alpha_composite(outline(im))
    if orb:
        im, d = layer(); cx, cy = hx + cos(f) * 8, hy + sin(f) * 8
        for r, c in ((orb, M1), (orb * .75, M2), (orb * .45, M4)): d.ellipse(p((cx - r, cy - r), (cx + r, cy + r)), fill=c)
        for i in range(7): g = i * .9 + t; d.line(p((cx + cos(g) * (orb + 1), cy + sin(g) * (orb + 1)), (cx + cos(g) * (orb + 3), cy + sin(g) * (orb + 3))), fill=M2)
        cv.alpha_composite(im)

def staff(cv, gx, gy, ang, up=34, down=42, glow=1, t=0):
    a = math.radians(ang); ux, uy = sin(a), -cos(a); nx, ny = -uy, ux; q = lambda s, n=0: (gx + ux * s + nx * n, gy + uy * s + ny * n)
    im, d = layer(); d.line(p(q(-down), q(up)), fill=B3, width=3); d.line(p(q(-down, -.6), q(up, -.6)), fill=B2)
    for i in range(int(-down) + 2, int(up), 5): d.line(p(q(i, -2.6), q(i + 1, 2.6)), fill=B1); d.line(p(q(i + 1, -2), q(i + 2, 2.6)), fill=B2)
    for n in (-1, 1): d.line(p(q(up - 1, n * 2), q(up + 6, n * 7), q(up + 14, n * 5)), fill=B2, width=2); d.point(p(q(up + 15, n * 4)), fill=B1)
    im = outline(im); d = ImageDraw.Draw(im); c = {0: (R1, R2, R3), 1: (M1, M2, M3), 2: (M2, M3, M4), 3: (M2, M4, M4)}[glow]
    d.polygon(p(q(up + 3), q(up + 9, -4), q(up + 17), q(up + 9, 4)), fill=c[0]); d.polygon(p(q(up + 5), q(up + 9, -2.4), q(up + 15), q(up + 9, 1.6)), fill=c[1]); d.line(p(q(up + 7), q(up + 12)), fill=c[2])
    if glow > 1:
        x, y = q(up + 9)
        for i in range(4 * glow): g = i * 2.4 + t; r = 9 + i % 3 * 2; d.line(p((x + r * cos(g), y + r * sin(g)), (x + (r + 1) * cos(g), y + (r + 1) * sin(g))), fill=(M2, M3)[i % 2])
    cv.alpha_composite(im)

def book(cv, x, y, t=0, glow=0, burn=0):
    im, d = layer()
    d.polygon(p((x - 13, y - 5), (x, y), (x + 13, y - 6), (x + 13, y + 6), (x, y + 12), (x - 13, y + 7)), fill=G2); d.line(p((x - 13, y + 7), (x, y + 12), (x + 13, y + 6)), fill=B4)
    a, b, l = (B1, B2, B3) if not glow else ((M3, M3, M1) if glow == 1 else (M4, M4, M2))
    d.polygon(p((x - 12, y - 7), (x - 1, y - 2), (x - 1, y + 9), (x - 12, y + 4)), fill=a); d.polygon(p((x + 1, y - 2), (x + 12, y - 8), (x + 12, y + 3), (x + 1, y + 9)), fill=b)
    for i in (0, 3, 6): d.line(p((x - 10, y - 3 + i), (x - 4, y - .3 + i)), fill=l); d.line(p((x + 4, y - 1 + i), (x + 10, y - 4 + i)), fill=l)
    k = t % 4
    if k and not burn: X = (7, 0, -7)[k - 1]; d.polygon(p((x, y - 2), (x + X - 1, y - 12), (x + X + 2, y - 11), (x + 2, y + 5)), fill=B1 if not glow else M4)
    im = outline(im)
    if burn:
        for i in range(-10, 11, 4): flame(im, x + i, y + 4, burn + (i + t) % 2, t + i)
    cv.alpha_composite(im)

def head(cv, x, y, mouth=0, eyes=2, fire=1, t=0, hood=True):
    """x, y: corner of the 15 x 18 skull"""
    if hood:
        for cx, cy, h in ((-9, -1, 5), (15, 0, 4)): candle(cv, x + cx, y + cy, h, fire, t + cx)
        im, d = layer()
        d.polygon(p((x + 7, y - 9), (x + 1, y - 7), (x - 6, y - 1), (x - 9, y + 8), (x - 10, y + 20), (x - 2, y + 25), (x + 9, y + 26), (x + 17, y + 19), (x + 18, y + 8), (x + 15, y - 1), (x + 12, y - 6)), fill=R1)
        shade(im, R3, None, 2); shade(im, None, R0, 1, 3)
        d.polygon(p((x + 7, y - 4), (x + 1, y - 1), (x - 2, y + 7), (x - 2, y + 18), (x + 7, y + 23), (x + 15, y + 17), (x + 16, y + 7), (x + 13, y - 1)), fill=K)
        d.line(p((x + 7, y - 5), (x + 1, y - 2), (x - 3, y + 7), (x - 3, y + 18)), fill=G1); d.line(p((x + 7, y - 5), (x + 13, y - 2), (x + 16, y + 7)), fill=G2)
        cv.alpha_composite(outline(im))
    im, d = layer(); key = {'B': B1, 'b': B2, 'd': B3, 'k': K, 'e': (R1, M1, M2, M3)[eyes]}
    if mouth: d.rectangle(p((x + 3, y + 13), (x + 11, y + 14 + mouth)), fill=K if mouth < 4 else M1)
    if mouth >= 4: d.rectangle(p((x + 5, y + 14), (x + 9, y + 13 + mouth)), fill=M3)
    stamp(im, JAW, x, y + 14 + mouth, key); stamp(im, SKULL, x, y, key)
    if eyes >= 2: d.point(p((x + 4, y + 7), (x + 10, y + 7), (x + 7, y + 3)), fill=M4)
    if eyes == 3:                                                   # the fire leaves the sockets
        for ex, ey in ((3, 6), (12, 6), (7, 1)): d.line(p((x + ex, y + ey), (x + ex - 3, y + ey - 4)), fill=M2); d.point(p((x + ex - 4, y + ey - 6)), fill=M1)
    cv.alpha_composite(outline(im))
    if hood:                                                       # the edge of the hood throws its shadow on the brow
        im, d = layer(); d.line(p((x + 1, y - 1), (x + 7, y - 3), (x + 13, y - 1)), fill=R0, width=2); cv.alpha_composite(im); candle(cv, x + 4, y - 8, 7, fire, t)
    else:
        for cx, h in ((3, 3), (7, 6), (11, 2)): candle(cv, x + cx, y, h, fire, t + cx)

def draw(t=0, bob=0, lean=0, crouch=0, sway=1, flare=0, headd=(0, 0), mouth=0, eyes=2, fire=1, core=1, stf=(91, 54, 0), glow=1, near=(52, 70), curl=.5, turn=0, orb=0, back=False,
         bk=(79, 76), bglow=0, burn=0, x0=0, hasstaff=True, hasbook=True, front=False, farhand=None, two=False, dis=0, ash=False, smoke=0, aura=0, reach=1.0, skull=True, bend=1):
    cv = Image.new('RGBA', S)
    def T(x, y): k = (GY - y) / 60.0; return x + x0 + lean * k, y + bob + crouch * k
    w = lambda i: sway * sin(t * pi / 4 + i * 1.3)
    sx, sy = stf[0] + x0, stf[1] + bob; fs, ns = T(72, 42), T(32, 42)
    # the dead that push out of his back
    for i, (x, y, X, Y) in enumerate(((36, 38, 24, 8), (30, 42, 12, 16), (28, 50, 6, 31), (30, 60, 9, 49))):
        a = T(x, y); r = reach; b = (a[0] + (X - x) * r + 2 * sin(t * pi / 4 + i * 2), a[1] + (Y - y) * r + 1.5 * cos(t * pi / 4 + i))
        m = ((a[0] + b[0]) / 2 - 3, (a[1] + b[1]) / 2 + 3); im, d = layer(); d.line(p(a, m, b), fill=B4, width=3); d.line(p(m, b), fill=B3); cv.alpha_composite(outline(im))
        hand(cv, b[0], b[1], math.atan2(b[1] - m[1], b[0] - m[0]), .72, .5 + .3 * sin(t * pi / 4 + i), (B2, B3, B4), .5, 3)
    def far_arm():
        if hasstaff: staff(cv, sx, sy, *stf[2:3], *(stf[3:] or (34, 40)), glow=glow, t=t)
        arm(cv, fs, (sx, sy) if farhand is None else (farhand[0] + x0, farhand[1] + bob), (18, 18), 1, True, .9, 0, 1.05, t=t)
    if not front: far_arm()
    # smoke and souls instead of legs
    im, d = layer()
    for i in range(9):
        x = 20 + i * 8 + x0 + w(i); r = 6 + 2 * sin(i * 2 + t * pi / 4); d.ellipse(p((x - r - 2, GY - 4 - r * .6 + min(bob, 1)), (x + r + 2, GY - 3 + r * .5 + min(bob, 1))), fill=(R1, M1, R2)[i % 3])
    shade(im, R3, None, 1); cv.alpha_composite(outline(im))
    # robe
    im, d = layer(); xs = [14 - flare, 21 - flare * .7, 28, 35, 42, 49, 56, 63, 70, 77 + flare * .5, 84 + flare * .8]; hy = (92, 84, 95, 86, 94, 85, 96, 86, 95, 84, 91)
    hem = [T(x + w(i) * 1.4, hy[i] + w(i + 2) * .7) for i, x in enumerate(xs)]
    d.polygon(p(*hem, T(76, 72), T(70, 60), T(76, 46), T(70, 34), T(34, 32), T(26, 46), T(29, 62), T(20, 78)), fill=R1); shade(im, R2, R0, 2, 3)
    d.polygon(p(T(52, 60), T(70, 60), T(74, 74), T(74, 88), T(64, 84), T(56, 88), T(50, 74)), fill=R0)
    for i in (2, 4, 6, 8): x = xs[i]; d.polygon(p(T(40 + (x - 40) * .45, 62), T(x - 2, 78), (hem[i][0] - 1, hem[i][1] - 2), T(x + 2, 78)), fill=R0)
    for i in (3, 5): d.line(p(T(40 + (xs[i] - 40) * .5, 62), (hem[i][0], hem[i][1] - 2)), fill=R2)
    for i in range(10): d.line(p((hem[i][0], hem[i][1] - 1), (hem[i+1][0], hem[i+1][1] - 1)), fill=G2)
    d.line(p(T(52, 60), T(50, 74), T(56, 87)), fill=G1)
    for x, y in ((24, 78), (38, 74), (31, 86)):                      # faces under the cloth
        a, b = T(x, y); d.ellipse(p((a - 2, b - 3), (a + 3, b + 2)), fill=B3); d.point(p((a - 1, b - 1), (a + 2, b - 1), (a, b + 1), (a + 1, b + 1)), fill=K)
    cv.alpha_composite(outline(im))
    def ribs():
        im, d = layer(); a, b = T(60, 41); c = {0: (R0, R0, R1), 1: (M1, M1, M2), 2: (M1, M2, M4), 3: (M2, M3, M4)}[core]; g = 0 if core < 3 else 2
        d.polygon(p((a - 9 - g, b), (a + 11 + g, b), (a + 8, b + 20), (a - 3, b + 21)), fill=K)
        d.ellipse(p((a - 5 - g, b + 4 - g), (a + 7 + g, b + 16 + g)), fill=c[0]); d.ellipse(p((a - 3 - g, b + 6 - g), (a + 5 + g, b + 14 + g)), fill=c[1]); d.ellipse(p((a - 1, b + 8), (a + 3, b + 12)), fill=c[2])
        for i in range(4):
            y = b + 2 + i * 5; q = (1 if i < 3 else .6)
            d.line(p((a - 9 - g, y - 1), (a - 5 * q - g, y + 1), (a - (1 - g * 2) * q - g * 2, y)), fill=B1, width=2); d.line(p((a + 10 + g, y - 1), (a + 6 * q + g, y + 1), (a + 3 * q + g, y)), fill=B2, width=2)
        if core < 3: d.line(p((a + 1, b), (a + 1, b + 19)), fill=B2)
        cv.alpha_composite(outline(im))
        if core == 3:
            im, d = layer()
            for i in range(10): h = i * pi / 5 + t * .4; d.line(p((a + 1 + 12 * cos(h), b + 10 + 12 * sin(h)), (a + 1 + 15 * cos(h), b + 10 + 15 * sin(h))), fill=(M2, M3)[i % 2])
            cv.alpha_composite(im)
    ribs()
    if hasbook:
        bx, by = bk[0] + x0, bk[1] + bob; s2 = T(66, 58)
        arm(cv, (s2[0], s2[1]), (bx + 9, by + 7), (13, 14), 1, True, .8, 0, .75, False); book(cv, bx, by, t, bglow, burn); arm(cv, (s2[0] - 10, s2[1] + 3), (bx - 12, by + 6), (13, 14), 1, False, .8, 0, .75, False)
    # mantle over the shoulders
    im, d = layer()
    d.polygon(p(T(50, 28), T(36, 28), T(24, 33), T(18, 41), T(16, 52), T(22, 48), T(25, 57), T(31, 50), T(37, 56), T(42, 47), T(50, 45), T(62, 42), T(70, 45), T(74, 53), T(79, 46), T(84, 50), T(82, 38), T(74, 31), T(64, 28)), fill=R1); shade(im, R3, R0, 2, 2)
    d.line(p(T(16, 51), T(22, 47), T(25, 56), T(31, 49), T(37, 55), T(42, 46), T(50, 44), T(62, 41), T(70, 44), T(74, 52), T(79, 45), T(84, 49)), fill=G1)
    for x, y, X, Y in ((25, 34, 20, 24), (31, 31, 28, 21), (78, 34, 84, 25)): a, b = T(x, y), T(X, Y); d.line(p(a, b), fill=B2, width=2); d.point(p(b), fill=B1)
    cv.alpha_composite(outline(im))
    nh = (near[0] + x0, near[1] + bob)
    if two: g = math.radians(stf[2]); nh = (sx - sin(g) * 13, sy + cos(g) * 13)
    na = lambda: arm(cv, ns, nh, (24, 24), bend, False, curl, turn, 1.3, orb=orb, t=t)
    if back: na()
    hx, hy = T(50 + headd[0], 20 + headd[1])
    if skull: head(cv, hx, hy, mouth, eyes, fire, t)
    if front: far_arm()
    if not back: na()
    if core == 3: ribs()
    a = cv.getchannel('A'); edge = ImageChops.subtract(a, ImageChops.lighter(shift(a, 1, 0), shift(a, 0, 1)))     # violet light on the back
    mk = Image.new('L', S); ImageDraw.Draw(mk).rectangle((0, 0, O + 48 + x0, O + 80), fill=255); tint(cv, ImageChops.multiply(edge, mk), M1)
    if aura:
        im, d = layer()
        for i in range(aura * 12): x = 12 + (i * 17 + t * 5) % 88; y = GY - 2 - (i * 23 + t * 9) % 80; d.line(p((x, y), (x, y - 1 - i % 3)), fill=(M1, M2, M3)[i % 3])
        im.alpha_composite(cv); cv = im
    if dis: cv = dissolve(cv, dis, ash)
    if smoke: cv.alpha_composite(dissolve(cloud(t, smoke), .34, False))
    return cv

def cloud(t, n):
    im, d = layer(); u = {1: 1.0, 2: .72}[n]
    pf = [(48, 82, 17), (30, 78, 12), (66, 78, 13), (40, 62, 15), (60, 60, 14), (32, 48, 10), (52, 44, 13), (66, 42, 8), (48, 30, 10), (60, 26, 7), (44, 18, 5), (55, 13, 4)]
    pf = [(a + 2 * sin(t * 1.3 + i * 2), b - 2 * (t % 2), k * u) for i, (a, b, k) in enumerate(pf)]
    for c, m, e in ((K, -1, 0), (R1, 0, 0), (R2, 2, 1), (R3, 5.5, 2), (M1, 8.5, 3)):
        for a, b, k in pf:
            k -= m
            if k > .7: d.ellipse(p((a - k - e, b - k - e), (a + k - e, b + k - e)), fill=c)
    for x, y in ((54, 27), (62, 27), (58, 22)): d.line(p((x, y), (x + 2, y + 1)), fill=M4); d.line(p((x, y - 1), (x + 1, y - 1)), fill=M2)
    return im

NOISE = [[((sin(x * .31 + y * .13) + sin(y * .27 - x * .19) + 2) / 4 * .75 + random.Random(x * 991 + y * 77).random() * .25) for x in range(S[0])] for y in range(S[1])]
def dissolve(im, k, ash):
    out = Image.new('RGBA', S); a = im.load(); o = out.load(); c = (B3, R2, R1) if ash else (M1, M2, R2)
    for y in range(S[1]):
        for x in range(S[0]):
            if not a[x, y][3]: continue
            n = NOISE[y][x]
            if ash: n = n * .5 + .5 * (y - O) / GY
            if n < k - .1:
                if n > k - .3 and (x * 3 + y * 5) % 9 == 0:
                    X, Y = x + (4 if ash else 0) + int(4 * sin(y)), y - 5 - (x * 7 % 9)
                    if 0 < X < S[0] and 0 < Y < S[1]: o[X, Y] = c[(x + y) % 2]
            elif n < k + .08: o[x, y] = c[0] if n < k else c[2]
            else: o[x, y] = a[x, y]
    return out

def remains(t, y, eyes, pile, base=None):
    cv = base or Image.new('RGBA', S); im, d = layer(); w = 32 * pile
    d.polygon(p((52 - w, GY), (52 - w * .6, GY - 6 * pile), (52 - w * .2, GY - 9 * pile), (54, GY - 13 * pile), (52 + w * .5, GY - 7 * pile), (52 + w, GY)), fill=R1); shade(im, R2, R0, 1, 2)
    for i in range(int(12 * pile)): d.point(p((28 + i * 4, GY - 1 - i * 3 % 5)), fill=(B2, G1, R3)[i % 3])
    d.line(p((60, GY - 1), (92, GY - 4)), fill=B3, width=3)
    for x in range(64, 90, 6): d.line(p((x, GY - 4), (x + 1, GY + 1)), fill=B1)
    d.polygon(p((90, GY - 5), (97, GY - 9), (99, GY - 4), (95, GY - 1)), fill=R3); cv.alpha_composite(outline(im)); head(cv, 45, y, 0, eyes, 0, t, False)
    im, d = layer()
    for i in range(8): x = 28 + (i * 13 + t * 3) % 54; q = GY - 24 - (i * 11 + t * 7) % 40; d.line(p((x, q), (x, q - 1)), fill=(M1, R3)[i % 2])
    cv.alpha_composite(im); return cv

def rows():
    s = lambda k, a=1: a * sin(k * pi / 4); R = []; D = dict
    R.append([D(t=k, bob=round(s(k, 2)) - 2, near=(52 + s(k, 1), 70 + s(k + 1, 2)), curl=.5 + s(k, .3), stf=(91, 54 + s(k + 6, 1), 0), core=(1, 1, 2, 2, 2, 1, 1, 1)[k], mouth=(0, 0, 1, 2, 2, 1, 0, 0)[k]) for k in range(8)])
    R.append([D(t=k, bob=round(s(2 * k, 1)) - 1, lean=7, sway=2, x0=-3, near=(56 + s(k, 4), 68 - s(k, 2)), curl=.3, stf=(92, 54, 7 + s(k, 2)), mouth=1, reach=.9) for k in range(8)])
    R.append([D(t=1, lean=-3, stf=(86, 48, -14)), D(t=2, lean=-6, stf=(82, 34, -48, 32, 24), front=True, mouth=1, sway=2), D(t=2, lean=-9, stf=(80, 30, -66, 32, 18), front=True, glow=2, mouth=2, eyes=3, sway=2, x0=2),
              D(t=3, lean=9, stf=(78, 50, 52, 26, 30), glow=3, mouth=5, eyes=3, sway=2, x0=-8, reach=1.15), D(t=3, lean=11, stf=(78, 62, 92, 23, 30), front=True, glow=3, mouth=5, eyes=3, sway=2, x0=-9, crouch=4, reach=1.15), D(t=4, lean=9, stf=(78, 63, 88, 23, 30), front=True, glow=2, mouth=3, x0=-9, crouch=4),
              D(t=5, lean=4, stf=(82, 58, 40, 28, 34), x0=-4), D(t=6, stf=(90, 54, 8))])
    R.append([D(t=0, stf=(86, 48, 0), near=(66, 58)), D(t=1, stf=(84, 40, -14), near=(74, 50), lean=-3, mouth=1), D(t=2, stf=(82, 28, -52, 30, 22), front=True, near=(80, 42), turn=-.6, lean=-6, mouth=2, glow=2), D(t=2, stf=(80, 24, -72, 30, 18), front=True, near=(80, 38), turn=-.8, lean=-9, mouth=3, glow=3, eyes=3, x0=2, reach=1.1),
              D(t=3, two=True, stf=(84, 58, 6, 28, 34), lean=12, crouch=12, mouth=5, glow=3, eyes=3, flare=5, x0=-4, reach=1.2, bk=(72, 80)), D(t=4, two=True, stf=(84, 58, 6, 28, 34), lean=10, crouch=10, mouth=3, glow=2, flare=3, x0=-4, bk=(72, 80)),
              D(t=5, two=True, stf=(86, 57, 3), lean=5, crouch=5, x0=-2), D(t=6, stf=(90, 55, 0), crouch=2)])
    R.append([D(t=k, near=((48, 60), (42, 54), (38, 50), (36, 48))[k], turn=-.5, curl=.8, orb=(2, 4, 6, 7)[k], lean=-k * 2, eyes=2 + (k > 2), bglow=int(k > 1), mouth=k // 2) for k in range(4)] +
             [D(t=4, near=(80, 48), curl=.1, orb=9, lean=8, mouth=5, eyes=3, bglow=2, sway=2, x0=-9, stf=(88, 66, 22, 26, 28), bk=(74, 78), reach=1.15), D(t=5, near=(81, 48), curl=.1, orb=4, lean=8, mouth=4, eyes=3, bglow=1, sway=2, x0=-9, stf=(88, 66, 22, 26, 28), bk=(74, 78), reach=1.15),
              D(t=6, near=(70, 58), lean=4, mouth=1, x0=-4), D(t=7, near=(56, 68))])
    R.append([D(t=k, near=((50, 68), (36, 56), (20, 36), (18, 22), (17, 19), (18, 22), (22, 38), (46, 66))[k], back=1 < k < 7, bend=(1, 1, 1, 1, 1, 1, 1, 1)[k], turn=(0, 0, 0, .3, .3, .3, 0, 0)[k], curl=(.5, .5, .2, .1, 0, .1, .3, .5)[k], stf=(91, (54, 52, 48, 45, 44, 45, 49, 53)[k], 0, 30, 40),
                lean=(0, -1, -3, -4, -5, -4, -2, 0)[k], bob=(-1, 0, 0, -1, -1, -1, 0, -1)[k], mouth=(0, 1, 3, 5, 6, 5, 2, 0)[k], eyes=2 + (1 < k < 6), fire=(1, 1, 2, 2, 3, 2, 2, 1)[k], glow=(1, 1, 2, 3, 3, 3, 2, 1)[k], bglow=(0, 1, 1, 2, 2, 2, 1, 0)[k],
                core=(1, 2, 2, 2, 2, 2, 2, 1)[k], flare=(0, 0, 1, 3, 4, 3, 1, 0)[k], sway=1.8, bk=(80, (76, 74, 70, 67, 66, 67, 71, 75)[k]), reach=(1, 1, 1.1, 1.15, 1.2, 1.15, 1.1, 1)[k], x0=2, aura=(0, 0, 0, 1, 2, 1, 0, 0)[k]) for k in range(8)])
    R.append([D(t=k, dis=d, smoke=m, core=2, eyes=3) for k, (d, m) in enumerate(((.14, 0), (.4, 0), (.62, 1), (.82, 2), (.82, 2), (.62, 1), (.4, 0), (0, 0)))])
    R.append([D(t=0, lean=-7, mouth=3, eyes=3, x0=2, headd=(-2, -1)), D(t=1, lean=-15, crouch=5, mouth=5, eyes=1, fire=0, x0=5, headd=(-4, 0), near=(64, 58), curl=-.4, stf=(86, 56, 14), sway=2, glow=0), D(t=2, lean=-9, crouch=3, mouth=3, eyes=1, x0=3, near=(58, 66), stf=(88, 55, 8)), D(t=3, lean=-3, x0=1, mouth=1)] +
             [D(t=4, bk=(78, 66), near=(62, 60), crouch=2), D(t=0, bk=(80, 52), near=(68, 62), lean=-3, crouch=7, bglow=1, front=False), D(t=0, bk=(80, 50), near=(70, 60), lean=-4, crouch=9, bglow=2), D(t=0, bk=(80, 52), near=(68, 62), lean=-3, crouch=7, bglow=1)])
    R.append([D(t=k, crouch=26 + (k in (1, 2)), lean=8, x0=-4, eyes=1, fire=0, core=3, glow=0, stf=(92, 62, 4, 26, 32), near=(20, 88), bend=-1, headd=(4, -4), bk=(86, 82), mouth=(2, 3, 4, 3)[k], reach=(.45, .42, .4, .42)[k], sway=.6) for k in range(4)] +
             [D(t=4, crouch=12, lean=3, eyes=2, fire=2, core=2, mouth=3, glow=2, aura=1, reach=.9), D(t=5, lean=-4, eyes=3, fire=3, core=2, mouth=5, glow=3, back=True, near=(16, 34), curl=.1, stf=(92, 50, 6, 30, 40), flare=3, aura=2, bglow=1, sway=2, reach=1.15, x0=2),
              D(t=6, lean=-5, bob=0, eyes=3, fire=3, core=2, mouth=6, glow=3, back=True, near=(15, 28), curl=0, stf=(92, 48, 8, 30, 40), flare=5, aura=3, bglow=2, sway=2, reach=1.2, x0=2), D(t=7, lean=-4, eyes=3, fire=3, core=2, mouth=5, glow=3, back=True, near=(16, 31), curl=.1, stf=(92, 49, 6, 30, 40), flare=4, aura=3, bglow=2, sway=2, reach=1.15, x0=2)])
    return R

def death():
    f = [draw(t=0, lean=-8, mouth=5, eyes=1, x0=3, near=(56, 52), core=3, stf=(88, 54, -4)),
         draw(t=1, lean=6, crouch=12, mouth=4, eyes=1, fire=0, core=3, near=(58, 62), stf=(84, 72, 34, 24, 26), glow=0, farhand=(82, 62), burn=1, x0=-4, reach=.7),
         draw(t=2, lean=9, crouch=26, mouth=2, eyes=1, fire=0, core=1, near=(64, 88), hasstaff=False, farhand=(86, 86), burn=2, bk=(76, 84), x0=-4, reach=.4)]
    def down(t, k, y, pile, burn): return remains(t, y, 1 if t < 5 else 0, pile, draw(t=t, lean=9, crouch=28, fire=0, core=0, near=(64, 89), hasstaff=False, farhand=(86, 87), hasbook=burn > 0, burn=burn, bk=(76, 85), x0=-4, skull=False, reach=.3, dis=k, ash=True))
    return f + [down(3, .5, 58, .35, 2), down(4, .66, 66, .6, 1), down(5, .82, 70, .85, 0), remains(6, 73, 0, 1), remains(7, 74, 0, 1)]

def frames(): return [[draw(**k) for k in r] for r in rows()] + [death()]

def main(out):
    CW, CH, L = CW0 * 2, CH0 * 2, 6; im = Image.new('RGB', (8 * CW + 9 * L, 10 * CH + 11 * L), CYAN[:3]); near = []
    fr = frames(); X, Y = O - OX, O - OY
    for r, row in enumerate(fr):
        for c, f in enumerate(row):
            b = f.getbbox(); near.append((b[0] - X, b[1] - Y, X + CW0 - b[2], Y + CH0 - b[3], r + 1, c + 1))
            cell = Image.new('RGBA', (CW0, CH0), GREEN); cell.alpha_composite(f.crop((X, Y, X + CW0, Y + CH0))); im.paste(cell.resize((CW, CH), 0).convert('RGB'), (L + c * (CW + L), L + r * (CH + L)))
    im.save(out)
    for i, n in enumerate(('izq', 'arriba', 'der', 'abajo')): print(n, sorted((w[i], w[4], w[5]) for w in near)[:10])
    print('colores', len(im.getcolors(9999)), im.size, 'alto', fr[0][0].getbbox())
if __name__ == '__main__': main(sys.argv[1] if len(sys.argv) > 1 else 'Nuevos sprites/Invocador/hoja1.png')
