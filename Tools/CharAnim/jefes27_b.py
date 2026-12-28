# ================================================================= CASTILLOS (lo carga jefes27.py)
ORO = R('3A1C08 7E4C12 BE8420 ECBE4C FFF4B0'); PDE = R('2A1810 5C3C20 98703C CCA45C F4DCA0')
def ala(c, r, tip, dedos, col, borde, dark=0, n=4):
    """ala de membrana: hueso del hombro a la muneca y dedos que la tensan"""
    d0 = c.dark; c.dark = dark or d0; P = [r, tip] + [x for i in range(len(dedos)) for x in ([mix(mix(dedos[i - 1] if i else tip, dedos[i], .5), r, .18)] if i else []) + [dedos[i]]]
    c.poly(P, col); [c.tube([tip, mix(add(mix(tip, d, .5), 0, -3), tip, 0), d], [2.4, 2, 1], borde) for d in dedos]; c.tube([r, add(mix(r, tip, .55), 0, -4), tip], [5, 4, 3], borde); c.spike(tip, -1.2 if tip[0] > r[0] else -1.9, 12, 3, BONE, .5); c.dark = d0
@boss('JefeAsterionEterno', .8)
def asterion_eterno(c, p):
    """cuerpo de toro y torso de rey: un centauro de oro con el sol por corona y un hacha de dos filos"""
    f = p.fall; q = p.strike; t = p.t; y = -44 * (1 - .6 * f) + p.dy * 1.1; F = (8 + p.dx * 1.5, y - 1 - 7 * max(0, -q)); Bk = (-44 + p.dx * .8, y + 1)
    def lg(b0, x, far, front):
        fx, fy = foot_of(p, (0 if front else .25) + (.5 if far else 0), 15 * p.step, 9 * min(1, p.step * 1.4)); g = (b0[0] + x + fx, -4 + fy)
        if front and p.arm2 < 0 and not f: g = (F[0] + (30 if far else 22), y + 14 + (0 if far else 12))
        if f: g = (b0[0] + x + (14 if front else 8) * f, -4)
        k = ik(b0, g, 24, 24, -1 if front else 1); c.tube([b0, k, g] if front else [b0, k, add(mix(k, g, .35), -5, 0), g], [13, 7.6, 5.4] if front else [16, 8.4, 5.6, 5.2], ORO, 'metal'); c.ball(k, 6.4, 6, PDE, 'metal'); c.poly([add(g, -6, -4), add(g, 5, -4), add(g, 9, 4), add(g, -7, 4)], OBS); c.limb(add(g, -5, -5), add(g, 5, -5), 2, 2, ORO, 'metal')
    c.dark = .35; lg(add(F, 6, 2), 6, True, True); lg(add(Bk, 7, 2), 3, True, False); c.dark = 0
    T = [add(Bk, -12, -8)]; A = 2.4
    for i in range(6): T.append(low(at(T[-1], A, 9), -5)); A -= .28 + .12 * wv(p, i)
    c.tube(T, [3.4, 3, 2.6, 2.4, 2.2, 2, 2], ORO, 'metal'); fire(c, T[-1], 5, 14, p, AMB, 2, .4)
    [fire(c, add(mix(Bk, F, i / 6), -6, -12), 6, 24 + 8 * (i % 2), p, AMB, i, -.7) for i in range(6)]
    c.tube([Bk, mix(Bk, F, .5), F], [18, 17, 21], ORO, 'metal', 1); [c.limb(add(mix(Bk, F, k), -3, -17), add(mix(Bk, F, k), 2, 15), 1.5, 1.5, PDE) for k in (.12, .34, .56, .78)]; cloth(c, [add(Bk, -4, -18), add(F, -10, -20), add(F, -13, 13), add(mix(Bk, F, .5), -3, 20 + 2 * wv(p)), add(Bk, 2, 12)], LAP, 5, (add(Bk, -2, -16), add(F, -12, -17)), (add(Bk, 2, 11), add(F, -14, 12))); sg = add(mix(Bk, F, .42), 0, -2); c.ball(sg, 8, 8, ORO, 'metal'); [c.spike(at(sg, i * pi / 4, 7), i * pi / 4, 6, 1.8, ORO) for i in range(8)]; c.ball(sg, 4, 4, RED + RED[-1:], line=False)
    lg(add(Bk, -3, 3), -2, False, False)
    a = .1 + p.lean * .9 + .7 * f; u = fr(add(F, 4, -8), a); S = u(6, 62 + 2 * p.cast); R0 = 26 + 5 * p.cast      # el disco del sol
    for i in range(16): A = i * pi / 8 + t * .05; c.spike(at(S, A, R0 - 2), A, (17 if i % 2 else 10) + 5 * p.cast, 4, ORO)
    c.ball(S, R0, R0, ORO, 'metal'); c.ball(S, R0 - 5, R0 - 5, R('5C2008 A84C10 E08A24 F8C850 FFF6C0')); [c.limb(at(S, i * pi / 4 + .2, 8), at(S, i * pi / 4 + .2, R0 - 7), 1.2, 1.2, ORO, line=False) for i in range(8)]
    c.dark = .35; s = u(19, 34); h = tri2(p.arm2, add(s, 24, 14), add(s, 12, -30), add(s, 30, 4)); arm(c, s, h, 50, 9, PDE, 'muscle', 1, 7); c.dark = 0; orb(c, add(h, 5, -9), 6 + 5 * p.cast, AMB); glows(c, add(h, 5, -9), 11 + 5 * p.cast, 8, t, AMB); [c.line(at(add(h, 5, -9), i * pi / 3 + t * .3, 7), at(add(h, 5, -9), i * pi / 3 + t * .3, 14 + 8 * p.cast), AMB[3], True) for i in range(6)]; c.ball(h, 6, 5.4, PDE)
    c.tube([u(-2, -4), u(0, 18), u(2, 34)], [17, 16, 21], PDE, 'muscle'); c.ball(u(1, 36), 25, 14, PDE, 'muscle', a); [c.line(u(5, 22 - i * 7), u(15, 23 - i * 7), PDE[1], on=True) for i in range(3)]; c.line(u(8, 28), u(9, 2), PDE[1], on=True); [c.crack(u(x, y1), u(x2, y2), AMB, i + 2, 2, t) for i, (x, y1, x2, y2) in enumerate(((-14, 40, -4, 12), (10, 12, 2, -6)))]
    c.poly([u(-26, 47), u(0, 52), u(26, 45), u(17, 34), u(3, 28), u(-15, 35)], ORO); c.ball(u(5, 38), 5.6, 5.6, LAP, 'wet'); [c.line(u(-20 + i * 5, 45), u(-14 + i * 4, 35), ORO[1], on=True) for i in range(8)]; c.limb(u(-18, -1), u(20, 0), 4, 4, ORO, 'metal')
    z = u(4, 14); c.ball(z, 12, 11, ORO, 'metal'); [c.spike(at(z, i * pi / 6, 10), i * pi / 6, 7, 2.7, ORO) for i in range(12)]; [c.ball(add(z, x, -2), 2.6, 2, (K,) * 5, line=False) for x in (-4, 5)]; [orb(c, add(z, x, -2), 1.4, ORA) for x in (-4, 5)]; c.ball(add(z, 1, 5), 6, 2.4 + 2 * p.jaw, (K, SANG_[1], SANG_[2], ORA[2], ORA[3]), line=False); [c.spike(add(z, -3 + i * 3, 3), pi / 2, 4, 1.1, BONE) for i in range(4)]      # el sol del cinturon ensena los dientes
    [trofeo(c, p, add(F, -12 - i * 13, 12), 9, .76, GOLD, i, AMB) for i in range(3)]
    h = add(u(13, 62), 2 * max(0, q), 6 * p.head); c.z = (h, 1.16); c.tube([u(2, 46), h], [14, 11], PDE, 'muscle'); [c.spike(add(h, 1 - i * 5, 10), pi / 2 + .5 - i * .1, 22 - i * 3, 5, ORO, .3) for i in range(4)]; c.spike(add(h, -6, -9), -2.7, 40, 7.4, HORN, 2.4); c.ball(h, 13, 12, PDE, 'muscle'); c.tube([add(h, 5, 3), add(h, 21, 10)], [10, 7], PDE); c.limb(add(h, 6, 12), add(h, 17, 16 + 6 * p.jaw), 5, 4, PDE); c.dots([add(h, 25, 8), add(h, 26, 8), add(h, 22, 8)], K); c.ball(add(h, 26, 14), 3.6, 4.4, ORO, 'metal'); c.ball(add(h, 26, 13), 1.8, 2.4, PDE, line=False)
    c.poly([add(h, -9, -9), add(h, 9, -12), add(h, 22, 3), add(h, 14, 4), add(h, 3, -3), add(h, -9, -2)], ORO); [c.spike(add(h, -8 + i * 6, -10), -pi / 2 - .3 + i * .15, 13 - abs(i - 1) * 3, 3, ORO) for i in range(4)]; orb(c, add(h, 9, 0), 2.6, AMB); c.spike(add(h, 4, -9), -.75, 42, 7.4, HORN, -1.7)
    estela(c, p, add(h, 9, 0), 18, AMB); [c.spike(add(h, 9 + i * 4, 13 + i * .6), pi / 2, 6, 1.7, BONE) for i in range(3)]; [c.dots([add(h, 28 + (i * 4 + t * 3) % 16, 9 + (i % 5 - 2) * (1 + ((i * 4 + t * 3) % 16) / 9))], AMB[3 - i % 2], True) for i in range(10)]; [c.line(add(h, -4 + i * 5, -8), add(h, 4 + i * 5, 0), ORO[1], on=True) for i in range(3)]
    c.z = None
    s = u(-20, 38); h = tri2(q, add(s, 10, 38), add(s, -16, -32), add(s, 46, 14)); _, h = arm(c, s, h, 56, 11, PDE, 'muscle', 1 if q >= 0 else -1, 8); w = tri(q, -.12, -2.35, .5); v = wf(h, w); c.limb(v(-24), v(46), 2.8, 2.8, LAP); [c.limb(v(k), v(k + 3), 3.8, 3.8, ORO, 'metal') for k in (-24, -8, 14, 43)]
    for s2 in (-1, 1): E1 = [v(34 + 17 * sin(i / 6 * pi - pi / 2), s2 * (24 + 6 * cos(i / 6 * pi - pi / 2))) for i in range(7)]; c.poly([v(30, s2 * 2)] + E1 + [v(39, s2 * 2)], ORO); [c.line(E1[i], E1[i + 1], ORO[4]) for i in range(6)]; c.ball(v(34, s2 * 15), 3, 3, RED + RED[-1:])
    manchas(c, [v(28 + i * 6, 25 - (i % 2) * 3) for i in range(4)]); [c.line(v(33, s2 * k), v(38, s2 * (k + 3)), ORO[1], on=True) for s2 in (-1, 1) for k in (7, 20)]
    c.spike(v(46), w, 13, 3.4, STEEL); c.ball(h, 8, 7, PDE); c.limb(mix(s, h, .72), mix(s, h, .9), 8.6, 7.6, ORO, 'metal'); c.ball(u(-24, 42), 14, 11, ORO, 'metal', a); [c.spike(u(-34 + i * 8, 48), -pi / 2 - .6 + i * .3, 13, 3.6, ORO) for i in range(3)]
    if not (p.arm2 < 0): lg(add(F, 0, 4), 1, False, True)
    else: lg(add(F, 0, 4), 1, False, True)

INF = R('1E0A0C 48181A 7E2A20 B84C2C EC8C50'); CEN2 = R('0E0C10 24202A 403A44 645C64 94898C')
@boss('JefeInfernal', .7)
def infernal(c, p):
    """el dragon-hombre de Drakmor: alas de brasa, craneo en llamas, el pecho abierto como un horno"""
    o, u, f, a = base(p, 40, 14, .62); q = p.strike; t = p.t; fl = wv(p); up = 10 * fl + 26 * max(0, -q) + 16 * p.cast - 34 * f
    for far in (True, False):
        r = u(-6 if not far else 4, 44); k = 1 if not far else .86; tip = add(r, (-52 if not far else 30) * k, -46 * k - up); D = [add(r, (-88 if not far else 70) * k, -16 - up * .7), add(r, (-76 if not far else 72) * k, 18 - up * .3), add(r, (-46 if not far else 48) * k, 32)]
        ala(c, r, tip, D, R('240808 5A1414 942818 D05020 F89838') if not far else R('240808 4A1010 7A2014 B04018 E07828'), CEN2, .0 if not far else .25); [c.crack(mix(r, d, .3), mix(r, d, .92), ORA, i + 3, 2, t) for i, d in enumerate(D)]; [fire(c, d, 3.4, 11, p, ORA, i) for i, d in enumerate(D)]
    [c.dots([u(-60 + (i * 29) % 124, 10 + (i * 19 + t * 11) % 96)], ORA[2 + i % 2], True) for i in range(26)]
    c.dark = .35; leg(c, p, u(8, 0), 17, True, 40, 11, INF, 'scale', foot='claw', bend=-1); s = u(18, 44); h = tri2(p.arm2, add(s, 24, 18), add(s, 16, -30), add(s, 34, 8)); arm(c, s, h, 52, 9, INF, 'scale', 1, 7); c.dark = 0; c.ball(h, 7, 6, CEN2, 'rot'); [c.spike(h, .1 + i * .45, 15, 3, OBS, .8) for i in range(4)]
    fire(c, add(h, 3, -5), 6 + 5 * p.cast, 16 + 22 * p.cast, p, ORA, 3)
    T = [u(-12, 2)]; A = pi - .5
    for i in range(8): T.append(low(at(T[-1], A, 10), -5)); A -= -.1 if i < 3 else .42 + .08 * wv(p, i)
    c.tube(T, [11, 9.4, 8, 7, 6, 5, 4, 3, 2], INF, 'scale'); [c.spike(add(T[i], 0, -6 + i * .5), -2.1, 9, 3, CEN2) for i in range(1, 7)]; fire(c, T[-1], 5, 17, p, ORA, 1)
    leg(c, p, u(-6, 0), -8, False, 40, 13, INF, 'scale', foot='claw', bend=-1); c.tube([u(-2, 2), u(0, 22), u(3, 42)], [15, 15, 22], INF, 'scale'); c.ball(u(3, 44), 25, 16, INF, 'scale', a * .6)
    c.ball(u(9, 30), 11, 15, (K, (70, 14, 8), (110, 24, 8), (170, 44, 10), ORA[2]), '', a); orb(c, u(9, 29), 7 + 2 * p.cast + fl * .7, ORA); [c.tube([u(-4, 42 - i * 7), u(8, 46 - i * 8), u(20, 40 - i * 7)], [2.4, 2.6, 1.6], CEN2) for i in range(4)]; fire(c, u(8, 26), 5, 16, p, ORA, 4)
    [c.crack(u(x, y), u(x2, y2), ORA, i, 2.4, t) for i, (x, y, x2, y2) in enumerate(((-18, 48, -8, 20), (-8, 18, 2, 0)))]; [c.spike(u(-14 + i * 1.5, 14 + i * 11), pi + .7 + i * .1, 16 + i * 2, 4.6, CEN2, .4) for i in range(5)]
    [(c.spike(u(1 + i * 4, 43 - abs(i - 2) * 2), pi / 2 + a, 9, 2.7, BONE), c.spike(u(1 + i * 4, 16 + abs(i - 2) * 2), -pi / 2 + a, 9, 2.7, BONE)) for i in range(5)]
    h = add(u(18, 62), 0, 8 * p.head + 2 * f); c.z = (h, 1.2); c.tube([u(6, 48), u(12, 56), h], [14, 11, 10], INF, 'scale')
    for i in range(6): fire(c, add(h, -13 + i * 3.6, -4 - (3 - abs(i - 3)) * 2), 5, 25 + 7 * (i % 2) + 9 * p.rage, p, ORA, i * 1.3, -.7 + i * .1)
    [c.spike(add(h, -5 + i * 4, -7), -2.75 + i * .25, 40 - i * 10, 6.4, OBS, .9) for i in (0, 1)]; c.ball(h, 12, 11, BONE, 'bone'); c.tube([add(h, 5, 2), add(h, 24, 7)], [9, 5], BONE, 'bone'); c.spike(add(h, 21, 2), -1.1, 11, 3, OBS, .4)
    if p.jaw > .2: c.tube([add(h, 5, 9), add(h, 22, 11 + 5 * p.jaw)], [5, 3], MAG)
    c.tube([add(h, 2, 9), add(h, 21, 13 + 12 * p.jaw)], [5.4, 3.4], BONE, 'bone'); [c.spike(add(h, 8 + i * 4.4, 10 + i * .4), pi / 2, 6.4, 1.5, BONE) for i in range(4)]; [c.spike(add(h, 9 + i * 4.4, 11 + i * .4 + 9 * p.jaw * (.4 + i * .15)), -pi / 2, 5.4, 1.4, BONE) for i in range(3)]; c.ball(add(h, 6, 0), 4.6, 4, (K,) * 5, line=False); orb(c, add(h, 7, 0), 2.6, ORA); c.dots([add(h, 23, 4), add(h, 22, 4)], K)
    [baba(c, p, add(h, 9 + i * 5, 14 + 8 * p.jaw), 9 + i * 2, MAG, i) for i in range(3)]; estela(c, p, add(h, 7, 0), 15, ORA); c.crack(add(h, -3, -8), add(h, 12, 1), ORA, 5, 1, t); [c.spike(add(h, 12 + i * 5, 3 + i), -1.7, 8, 2.7, OBS) for i in range(2)]; [c.spike(add(h, -6, 8 + i * 3), pi - .3 - i * .3, 17, 4, OBS, .6) for i in range(3)]
    c.z = None
    s = u(-17, 46); h = tri2(q, add(s, -2, 36), add(s, -14, -34), add(s, 50, 16)); _, h = arm(c, s, h, 58, 12, INF, 'scale', 1 if q >= 0 else -1, 9); c.crack(mix(s, h, .2), mix(s, h, .8), ORA, 6, 2, t); c.ball(h, 10, 8, CEN2, 'rot'); A = tri(q, 1.2, -1.9, .3); [c.spike(at(h, A + (i - 1.5) * .5, 6), A + (i - 1.5) * .3, 20, 4, OBS, .7) for i in range(4)]; c.ball(u(-20, 50), 13, 11, CEN2, 'rot'); [c.spike(u(-28 + i * 7, 57), -2.3 + i * .35, 17, 4.4, OBS) for i in range(3)]

DEM = R('14081C 34143E 5E2464 924088 D07CB4'); BAN = R('0C0814 221634 3E2858 624482 9470B4')
@boss('JefeDemonioTorre', .9)
def demonio_torre(c, p):
    """el senor de la torre: patas de macho cabrio, seis ojos, alas de murcielago como capa y dos obeliscos runicos que le obedecen"""
    o, u, f, a = base(p, 48, 6, .65); q = p.strike; t = p.t; fl = wv(p); op = 18 * p.cast + 10 * max(0, -q)
    def obel(x, y, s):
        m = add(u(x, y), 0, 3 * wv(p, x)); c.poly([add(m, -7 * s, 22 * s), add(m, -9 * s, -14 * s), add(m, 0, -28 * s), add(m, 9 * s, -14 * s), add(m, 7 * s, 22 * s), add(m, 0, 30 * s)], OBS); c.line(add(m, 1, -26 * s), add(m, 1, 28 * s), OBS[3], on=True)
        for i in range(4): y1 = (-12 + i * 9) * s; c.dots([add(m, -3, y1), add(m, -2, y1 - 1), add(m, -1, y1), add(m, -2, y1 + 1), add(m, -2, y1 + 2), add(m, -1, y1 + 3)] if i % 2 else [add(m, -3, y1), add(m, -2, y1), add(m, -1, y1), add(m, -3, y1 + 1), add(m, -3, y1 + 2), add(m, -1, y1 + 2)], VIO[2 + (i + t) % 2], True)
    sombras(c, p, u(0, 14), 52, 96, VIO, 9, R('0A0414 1C0C34 341A58 522C84 7A4AB4'))
    obel(54, 66 + 12 * p.cast, .9)
    for far in (True, False): r = u(4 if far else -8, 52); sx = 1 if far else -1; tip = add(r, sx * (30 + op), -40 - op * .7 - 3 * fl + 40 * f); ala(c, r, tip, [add(r, sx * (54 + op), -4 - 3 * fl), add(r, sx * (46 + op * .7), 34), add(r, sx * (30 + op * .4), 58), add(r, sx * 12, 62)], BAN, DEM, .3 if far else 0)
    def cab(x, hip, far, r):
        fx, fy = foot_of(p, .5 if far else 0, 16 * p.step, 8 * min(1, p.step * 1.4)); g = (p.dx * .5 + x + fx, -4 + fy); H = 48 * (1 - .65 * f); k = add(mix(hip, g, .38), 12, 0); an = add(mix(hip, g, .72), -10, 0); c.tube([hip, k, an, g], [r * 1.2, r * .95, r * .55, r * .5], FUR['negro'], 'fur'); [c.spike(add(mix(k, an, i / 3), -5, 0), 2.2, 9, 3, FUR['negro']) for i in range(4)]; c.poly([add(g, -6, -5), add(g, 5, -5), add(g, 11, 4), add(g, 2, 4), add(g, 1, 0), add(g, 0, 4), add(g, -7, 4)], OBS)
    c.dark = .35; cab(17, u(8, 0), True, 12); s = u(22, 52); h = tri2(p.arm2, add(s, 26, 8), add(s, 14, -34), add(s, 34, -4)); arm(c, s, h, 54, 10, DEM, 'muscle', 1, 8); c.dark = 0; c.ball(h, 7.4, 6, DEM); [c.spike(h, -1.2 + i * .5, 13, 2.8, OBS, .9) for i in range(4)]; orb(c, add(h, 8, -10), 4 + 7 * p.cast, VIO); glows(c, add(h, 8, -10), 9 + 9 * p.cast, 9, t, VIO)
    cab(-9, u(-7, 0), False, 14); c.tube([u(0, 2), u(1, 24), u(2, 48)], [15, 16, 24], DEM, 'muscle'); c.ball(u(1, 50), 28, 17, DEM, 'muscle', a * .5); c.poly([u(0, 60), u(18, 58), u(14, 40), u(4, 34), u(-6, 42)], DEM[1:] + (DEM[4],)); c.line(u(6, 58), u(5, 6), DEM[1], on=True); [c.line(u(-3, 26 - i * 7), u(14, 27 - i * 7), DEM[1], on=True) for i in range(3)]
    [c.crack(u(x, y), u(x2, y2), VIO, i + 5, 2.4, t) for i, (x, y, x2, y2) in enumerate(((-20, 54, -6, 40), (20, 56, 8, 40), (4, 36, 3, 12)))]; c.ball(u(5, 45), 5, 5, OBS); orb(c, u(5, 45), 3, VIO); cloth(c, [u(-13, 6), u(17, 6), (o[0] + 11 + 2 * fl, -16), (o[0] + 2 + 3 * fl, -8), (o[0] - 8 + 2 * fl, -16)], BAN, 3, (u(-11, 4), u(15, 4)), ((o[0] - 7, -16), (o[0] + 10, -16))); c.limb(u(-17, 6), u(19, 6), 4, 4, OBS, 'metal'); bonehead(c, p, u(3, 5), 0, 6, VIO)
    m2 = u(5, 21); o2 = 3 + 6 * p.jaw + p.cast * 3; c.ball(m2, 12, o2 + 2, DEM); c.ball(m2, 10, o2, (K, SANG_[1], SANG_[2], VIO[1], VIO[2]), line=False); [(c.spike(add(m2, -8 + i * 4, -o2 + abs(i - 2)), pi / 2, 6, 1.8, BONE), c.spike(add(m2, -6 + i * 4, o2 - abs(i - 1.5)), -pi / 2, 5, 1.7, BONE)) for i in range(5)]; [ojo(c, p, u(x, y), r, VIO, i) for i, (x, y, r) in enumerate(((-17, 44, 3.6), (22, 46, 3), (-10, 33, 2.6)))]
    h = add(u(10, 74), 0, 6 * p.head); c.z = (h, 1.16); [c.spike(add(h, sx * 9, -7), -pi / 2 + sx * 1.35, 58, 8, HORN, -sx * 2.3) for sx in (-1, 1)]; [c.spike(add(h, sx * 6, -10), -pi / 2 + sx * .35, 26, 5, HORN, sx * .5) for sx in (-1, 1)]; c.tube([u(3, 58), h], [15, 11], DEM, 'muscle')
    c.ball(h, 14, 14, DEM, 'muscle'); c.poly([add(h, -8, 6), add(h, 16, 4), add(h, 13, 17 + 4 * p.jaw), add(h, 6, 23 + 4 * p.jaw), add(h, -1, 17)], DEM); c.ball(add(h, 7, 10 + 2 * p.jaw), 8, 2.4 + 4 * p.jaw, (K, SANG_[1], SANG_[2], VIO[1], VIO[2]), line=False); [c.spike(add(h, 1 + i * 3.2, 8 - p.jaw), pi / 2, 7 if i % 4 == 0 else 4, 1.4, BONE) for i in range(5)]; [c.spike(add(h, 2 + i * 9, 13 + 5 * p.jaw), -pi / 2, 7, 1.6, BONE) for i in (0, 1)]; [orb(c, add(h, x, y), r, VIO if i else RED) for i, (x, y, r) in enumerate(((4, -1, 2.2), (12, -1, 2.2), (2, -7, 1.6), (12, -7, 1.6), (-3, -2, 1.5), (7, -10, 1.7)))]; [c.spike(add(h, 6 + i * 3, 20 + 4 * p.jaw), pi / 2 + .2 - i * .2, 12, 3, FUR['negro']) for i in (0, 1)]; c.spike(add(h, -11, 0), pi + .3, 18, 5, DEM, .4)
    estela(c, p, add(h, 4, -1), 15, RED); estela(c, p, add(h, 12, -7), 9, VIO, -1); baba(c, p, add(h, 4, 17 + 5 * p.jaw), 9, VIO); [c.crack(add(h, sx * 8, -8), add(h, sx * 14, -34), VIO, 4, 1, t) for sx in (-1, 1)]
    c.z = None
    obel(-52, 58 + 12 * p.cast, 1); s = u(-22, 54); h = tri2(q, add(s, 2, 42), add(s, -14, -32), add(s, 50, 16)); _, h = arm(c, s, h, 60, 13, DEM, 'muscle', 1 if q >= 0 else -1, 9.4); w = tri(q, .02, -2.3, .45); v = wf(h, w)
    c.limb(v(-16), v(8), 2.8, 2.8, LEATH); c.spike(v(-16), w + pi, 9, 3, OBS); c.poly([v(6, -4), v(4, -17), v(12, -13), v(14, 0), v(12, 13), v(4, 17), v(6, 4)], OBS); Z = [v(12, -6), v(30, -9), v(34, -14), v(38, -8), v(56, -9), v(60, -14), v(64, -7), v(82, 0), v(64, 7), v(60, 14), v(56, 9), v(38, 8), v(34, 14), v(30, 9), v(12, 6)]; c.poly(Z, BAN); c.crack(v(12, 0), v(76, 0), VIO, 7, 1.8, t); [c.line(Z[i], Z[i + 1], VIO[2]) for i in range(7)]; c.ball(h, 9, 8, DEM); c.ball(u(-26, 57), 15, 12, OBS, 'metal', a); [c.spike(u(-37 + i * 8, 63), -2.4 + i * .4, 19, 5, OBS) for i in range(3)]

ESPE = R('101A38 24406C 467CA4 86BCD4 E0F8FC'); NEG = R('0A0C16 1C2032 343A54 565E80 8E98B8')
@boss('JefeReyCaido', .8)
def rey_caido(c, p):
    """el rey que no bajo del caballo: jinete de armadura negra sobre un corcel de huesos y fuego azul"""
    f = p.fall; q = p.strike; t = p.t; y = -50 * (1 - .6 * f) + p.dy * 1.2; F = (18 + p.dx * 1.4, y - 2 - 9 * max(0, -p.arm2)); Bk = (-32 + p.dx, y + 2)
    def lg(b0, x, far, front):
        fx, fy = foot_of(p, (0 if front else .25) + (.5 if far else 0), 18 * p.step, 11 * min(1, p.step * 1.4)); g = (b0[0] + x + fx, -4 + fy)
        if front and p.arm2 < 0 and not f: g = (F[0] + (32 if far else 25), y + 16 + (0 if far else 10))
        if f: g = (b0[0] + x + (16 if front else -6) * f, -4)
        k = ik(b0, g, 27, 27, -1 if front else 1); an = add(mix(k, g, .5), -4 if not front else 0, 0); c.tube([b0, k, an, g], [9, 4.6, 3, 3], BONE, 'bone'); c.ball(k, 5, 4.6, BONE, 'bone'); c.poly([add(g, -5, -4), add(g, 4, -4), add(g, 7, 4), add(g, -6, 4)], NEG); fire(c, add(g, -3, -3), 3.4, 13, p, BLU, x + far, -.7 if p.step else 0)
    c.dark = .35; lg(add(F, 6, 4), 6, True, True); lg(add(Bk, 6, 4), 2, True, False); c.dark = 0
    z = add(mix(Bk, F, .25), 0, -20); e = add(z, -16 - 14 * p.lean, -104 + 60 * f); c.limb(z, e, 2, 2, IRON, 'metal'); c.limb(add(e, -12, 8), add(e, 12, 8), 1.7, 1.7, IRON, 'metal'); c.spike(e, -pi / 2, 15, 3.4, STEEL); cloth(c, [add(e, -11, 9), add(e, 11, 9), add(e, 9 + 2 * wv(p, 1), 34), add(e, 3 + 2 * wv(p, 2), 27), add(e, -3 + 3 * wv(p, 2), 48), add(e, -9 + 3 * wv(p, 3), 36), add(e, -15 + 3 * wv(p, 3), 44)], CLOTH, 2, (add(e, -10, 10), add(e, 10, 10)), (add(e, -13, 42), add(e, 8, 33))); calavera(c, add(e, 0, 20), .85, eye=BLU)      # el estandarte roto
    [cara(c, p, add(Bk, -34 - i * 17, -26 + i * 15), 1 - i * .16, (BLU[1], BLU[1], BLU[1], BLU[2], BLU[2]), i * 2) for i in range(3)]
    for i in range(6): fire(c, add(Bk, -14 - i * 5, -4 + i * 4 + 2 * wv(p, i)), 6 - i * .5, 17, p, BLU, i, -1.0)      # la cola arde
    c.tube([Bk, F], [13, 17], (K, (20, 24, 44), (26, 34, 58), (34, 44, 72), (44, 56, 90))); c.tube([add(Bk, -4, -9), add(mix(Bk, F, .5), 0, -8), add(F, 8, -13)], [4, 3.4, 4.4], BONE, 'bone'); [c.tube([add(mix(Bk, F, .3 + i * .13), 0, -9 - i), add(mix(Bk, F, .3 + i * .13), 6, 2), add(mix(Bk, F, .3 + i * .13), 0, 13 + i)], [2.2, 2.4, 1.6], BONE) for i in range(6)]; orb(c, add(F, -7, 1), 4, BLU)
    n0 = add(F, 10, -10); hd = add(F, 34 + 3 * max(0, q), -36 + 26 * f + 10 * p.head + 6 * max(0, q)); [fire(c, mix(add(n0, -6, -4), add(hd, -8, -10), i / 5), 7, 23, p, BLU, i, -.95) for i in range(6)]; c.tube([n0, add(mix(n0, hd, .5), 4, 4), hd], [15, 10, 8], BONE, 'bone'); [c.line(add(mix(n0, hd, k), -8, -3), add(mix(n0, hd, k), 9, 6), BONE[1], on=True) for k in (.2, .4, .6, .8)]
    A = .75 + p.head * .6; H = lambda s_, k_: at(at(hd, A, s_), A + pi / 2, k_); c.spike(H(-5, -8), A - 2, 13, 3.6, BONE); c.tube([hd, H(12, 0), H(28, 1)], [10, 8, 5.4], BONE, 'bone'); c.tube([H(3, 9), H(24, 9 + 8 * p.jaw)], [4.6, 3], BONE, 'bone'); [c.line(H(14 + i * 3, 5), H(14 + i * 3, 9), K) for i in range(5)]; c.poly([H(-9, -8), H(6, -11), H(26, -6), H(26, -1), H(8, -3), H(-6, -1)], NEG); c.spike(H(4, -9), A - 1.1, 22, 4, STEEL); c.ball(H(5, 1), 3.4, 3, (K,) * 5, line=False); orb(c, H(5, 1), 2, BLU); c.dots([H(28, 0), H(27, 1)], K)
    [c.spike(add(F, 4 + i * 3, -10 + i * 9), .1 + i * .3, 13, 3.4, STEEL) for i in range(3)]; [baba(c, p, H(16 + i * 5, 12 + 8 * p.jaw), 8, BLU, i) for i in range(2)]; estela(c, p, H(5, 1), 13, BLU)
    cloth(c, [add(Bk, -10, -13), add(F, 6, -17), add(F, 8, 6), add(F, -4, 18), add(mix(Bk, F, .5), 0, 14), add(Bk, 4, 22 + 2 * wv(p)), add(Bk, -10, 10)], ESPE[:1] + R('1C2C58 2C4884 4C74B4 90B8E0'), 6, (add(Bk, -8, -11), add(F, 4, -15)), (add(Bk, -4, 14), add(F, 4, 8))); lg(add(Bk, -3, 4), -4, False, False); lg(add(F, 0, 5), 0, False, True)
    # el rey
    a = .06 + p.lean * .9 + .6 * f; u = fr(add(mix(Bk, F, .52), 0, -15), a); w = [3 * wv(p, i) for i in range(4)]
    cloth(c, [u(-15, 44), u(4, 46), u(-4, 6), add(Bk, -10, -4), add(Bk, -30 + w[0], 4 + w[1]), add(Bk, -38 + w[2], -10 + w[3]), add(Bk, -26 + w[1], -20), u(-24, 20)], CLOTH, 5, (u(-13, 40), u(2, 40)), (add(Bk, -36 + w[2], -8), add(Bk, -10, -2)))
    c.dark = .35; s = u(16, 38); h = tri2(p.arm2, add(s, 18, 22), add(s, 10, -26), add(s, 28, 6)); arm(c, s, h, 44, 8, NEG, 'metal', 1, 6.4); c.dark = 0; c.line(h, H(20, 5), LEATH[3]) if not f else None
    if p.cast: orb(c, add(h, 2, -9), 3 + 6 * p.cast, BLU); glows(c, add(h, 2, -9), 12, 9, t, BLU)
    c.tube([u(0, 0), add(u(16, -6), 0, 4), add(u(12, -26), 0, 6)], [11, 9, 6], NEG, 'metal'); c.ball(add(u(16, -26), 0, 6), 9, 4.4, NEG, 'metal'); c.poly([u(-18, 44), u(18, 44), u(16, 22), u(9, 0), u(-10, 0), u(-16, 22)], NEG); c.ball(u(0, 32), 18, 13, NEG, 'metal'); c.crack(u(-7, 42), u(5, 8), BLU, 4, 2.6, t); [c.line(u(-8, 14 - i * 4), u(10, 14 - i * 4), NEG[3], on=True) for i in range(3)]; c.limb(u(-13, 3), u(13, 3), 3, 3, GOLD, 'metal'); [c.ball(u(-14 + i * 5.6, 45 - abs(i - 2.5)), 5, 4.4, FUR['nieve'], 'fur') for i in range(6)]
    [c.limb(u(-14 + i * 2, 24 - i * 5), u(15 - i * 2, 24 - i * 5), 1.4, 1.4, STEEL, 'metal') for i in range(3)]; calavera(c, u(3, 34), .95, eye=BLU)
    h = add(u(4, 60), 0, 5 * p.head); c.z = (h, 1.26); c.ball(h, 11.4, 13, NEG, 'metal'); c.poly([add(h, 0, -6), add(h, 13, -5), add(h, 11, 13), add(h, 5, 17), add(h, 1, 9)], NEG); c.poly([add(h, 2, -2), add(h, 13, -2), add(h, 7, 2), add(h, 7, 13), add(h, 5, 13), add(h, 5, 2)], (K,) * 5); [orb(c, add(h, 4 + i * 6, -1), 1.9, BLU) for i in (0, 1)]; [c.line(add(h, 4 + i * 6, -1), add(h, -3 + i * 6 - 4 * p.rage, -5 - i), BLU[2], True) for i in (0, 1)]
    c.poly([add(h, -12, -7), add(h, 13, -8), add(h, 14, -14), add(h, -13, -13)], GOLD); [c.spike(add(h, -11 + i * 6, -13), -pi / 2 - .2 + i * .1, (13, 19, 25, 15, 9)[i], 4, GOLD) for i in range(5)]; [c.ball(add(h, -6 + i * 7, -10), 1.8, 1.8, (RED + RED[-1:]), line=False) for i in range(3)]; [c.tube([add(h, -8 + i * 2, 5), add(h, -16 + i * 2 + w[i], 22)], [3, 1.2], FUR['nieve']) for i in range(3)]
    [estela(c, p, add(h, 4 + i * 6, -1), 14, BLU) for i in (0, 1)]; [c.spike(add(h, 1, 3 + i * 4), pi - .2 + i * .25, 11, 2.7, STEEL) for i in range(3)]; c.crack(add(h, -8, -4), add(h, 0, 12), BLU, 2, 1.4, t)
    c.z = None
    s = u(-17, 40); h = tri2(q, add(s, -4, 32), add(s, -16, -28), add(s, 46, 16)); _, h = arm(c, s, h, 52, 9.6, NEG, 'metal', 1 if q >= 0 else -1, 7); z = tri(q, .55, -2.25, .35); v = wf(h, z); c.limb(v(-17), v(5), 2.6, 2.6, LEATH); c.ball(v(-18), 4.4, 4.4, GOLD, 'metal'); c.poly([v(4, -4), v(3, -15), v(9, -13), v(11, 0), v(9, 13), v(3, 15), v(4, 4)], GOLD); c.poly([v(10, -7), v(46, -7), v(54, -10), v(52, -2), v(62, 2), v(48, 7), v(10, 7)], ESPE[:1] + R('2C4470 5480A8 94C4DC F0FCFF')); c.limb(v(12), v(46), 1.4, 1.2, NEG, line=False); [c.dots([v(18 + i * 7, -4 + (i * 5 + t) % 8)], BLU[3], True) for i in range(5)]; fire(c, v(50), 5, 12 + 12 * p.rage, p, BLU, 5); [c.poly([v(k, -3), v(k + 5, -4), v(k + 7, 2), v(k + 2, 3)], ESPE) for k in (68, 78)]; c.ball(h, 7.4, 6.6, NEG, 'metal')
    c.ball(u(-20, 44), 13, 11, NEG, 'metal', a); [c.spike(u(-28 + i * 7, 51), -2.3 + i * .35, 14, 4, STEEL) for i in range(3)]; c.limb(u(-31, 39), u(-10, 41), 1.8, 1.8, GOLD, 'metal')

LOB = R('16120E 3A3226 645840 948460 CCBC92'); RAI = R('1A100A 3E2816 6A4826 987040 C8A268'); HOJ = R('0E1E10 20441E 3E7430 72A844 BCE070')
@boss('JefeReyLobo', .8)
def rey_lobo(c, p):
    """el lobo coronado por el bosque: erguido, cornamenta de ciervo, armadura de raices, capa de hojas y una alabarda viva"""
    o, u, f, a = base(p, 46, 16, .62); q = p.strike; t = p.t; w = [3 * wv(p, i) for i in range(6)]
    T = [u(-12, 4)]; A = pi - .25
    for i in range(7): T.append(low(at(T[-1], A, 8), -5)); A -= .12 + .12 * wv(p, i)
    c.tube(T, [6, 9, 11, 12, 11, 8, 4.4, 1.4], LOB, 'fur'); [c.spike(T[i], pi - .3 - .1 * i, 13, 4, LOB) for i in range(3, 8)]
    for r in range(6):      # capa de hojas, por hileras
        y = 6 + (5 - r) * 10
        for i in range(7): z = u(-32 + i * 6.4 + (r % 2) * 3 - (5 - y / 12) * .5 * 0 - (60 - y) * .18, y); c.spike(add(z, 0, -4), pi / 2 + .55 - i * .06 + .08 * w[i % 6] * .4, 17, 5.4, HOJ if (i + r) % 4 else R('2A1408 6A3410 A85C1C DC942C F8D070'))
    c.dark = .35; leg(c, p, u(8, 0), 17, True, 46, 11, LOB, 'fur', foot='claw', bend=-1); s = u(18, 48); h = tri2(p.arm2, add(s, 24, 20), add(s, 14, -32), add(s, 36, 6)); arm(c, s, h, 54, 9, LOB, 'fur', 1, 7); c.dark = 0; c.ball(h, 7.4, 6, LOB, 'fur'); [c.spike(h, -.2 + i * .45, 14, 3, BONE, .8) for i in range(4)]
    if p.cast: [c.spike((p.dx + 46 + i * 11, -2), -pi / 2 + .2 * sin(i + t), (18 + 13 * (i % 2)) * p.cast, 4.4, RAI, .4) for i in range(5)]; orb(c, add(h, 6, -8), 5 * p.cast, GRN)
    leg(c, p, u(-6, 0), -9, False, 46, 13, LOB, 'fur', foot='claw', bend=-1); c.tube([u(-1, 0), u(-1, 20), u(1, 46)], [13, 13, 22], LOB, 'fur'); c.ball(u(2, 47), 25, 16, LOB, 'fur', a * .5); c.tube([u(8, 50), u(10, 28)], [10, 6], FUR['gris'], 'fur')
    for i, P in enumerate((((-22, 54), (-6, 44), (14, 30), (16, 16)), ((22, 54), (12, 42), (-6, 30), (-14, 14)), ((-16, 34), (0, 24), (14, 6)), ((-14, 14), (2, 12), (14, 16)))): c.tube([u(*z) for z in P], [4.4, 3.8, 3.4, 2.6][:len(P)], RAI, 'rot')
    orb(c, u(5, 38), 4.4 + p.cast, GRN); glows(c, u(5, 38), 8, 7, t, GRN); [c.spike(u(x, y), an, 9, 2.8, HOJ) for x, y, an in ((-12, 46, -2), (12, 33, -.6), (-4, 28, 2.4), (15, 14, .4))]; cloth(c, [u(-13, 6), u(14, 6), (o[0] + 12 + w[0], -14), (o[0] + 3 + w[1], -6), (o[0] - 7 + w[2], -15)], HOJ, 4, (u(-12, 4), u(13, 4)), ((o[0] - 6, -14), (o[0] + 11, -13)))
    [c.tube([u(-13, 40 - i * 6), u(2, 37 - i * 6), u(15, 42 - i * 6)], [1.7, 1.9, 1.1], BONE) for i in range(3)]; [trofeo(c, p, u(x, 6), 8, .72, RAI, x, GRN) for x in (-12, 15)]; [c.crack(u(x, 50), u(x + 6, 20), GRN, x + 30, 2, t) for x in (-20, 14)]
    h = add(u(16, 66), 0, 8 * p.head); [c.spike(mix(u(-8, 54), add(h, -8, -8), i / 4), -2.5 + i * .12, 20, 6, LOB if i % 2 else FUR['pardo'], .4) for i in range(5)]
    for sx, dk in ((1, .3), (-1, 0)):      # cornamenta
        c.dark = dk; b0 = add(h, -3 + sx * 3, -10); A = -pi / 2 + sx * .62; P = [b0]
        for i in range(6): P.append(at(P[-1], A, 9)); A -= sx * .2 * (1 if i > 1 else -1.2)
        [c.spike(P[i], -pi / 2 + sx * (.95 if i % 2 else -.45), 17 - i, 3.4, RAI, -sx * .6) for i in range(1, 6)]; c.tube(P, [5, 4.4, 4, 3.4, 3, 2.4, 1.2], RAI); [c.spike(P[i], -1 + i, 6, 2.7, HOJ) for i in (2, 4)]
    [trofeo(c, p, add(h, x, y), L, .68, RAI, x, GRN) for x, y, L in ((-30, -44, 9), (25, -42, 9))]; [(c.ball(z, 3.4, 2.7, OBS), c.spike(add(z, 3, -1), .2, 4, 1.2, GOLD), c.spike(add(z, -2, 0), pi - .3, 6, 2, OBS), c.dots([add(z, 1, -1)], RED[2], True)) for z in (add(h, 34, -62), add(h, -38, -56))]
    c.dark = 0; c.tube([u(4, 50), h], [16, 12], LOB, 'fur'); an = .1 + p.head * .7 + .3 * f; [c.spike(at(h, an - pi / 2 - .5 - i * .55, 9), an - 1.95 - i * .25, 18, 5.4, LOB) for i in (1, 0)]
    c.z = (h, 1.2); head_beast(c, h, an, p, 12, 16, LOB, BONE, [(4, 4, 1)], GRN, dict(teeth=6, tooth=6.4, tex='fur', gape=.75, flat=.6, jawr=.42, snout=.6, tall=1)); nz = at(h, an - .16, 28); c.ball(nz, 3.2, 2.8, OBS); orb(c, at(at(h, an, 5), an - pi / 2, 4), 2.4, GRN); [c.spike(at(h, an + 1.9 + i * .3, 9), an + 1.8 + i * .4, 15, 4.4, FUR['gris'], .3) for i in range(3)]; c.poly([at(h, an - 2.3, 13), at(h, an - 1.1, 13), at(h, an - 1.1, 17), at(h, an - 2.3, 17)], GOLD); c.ball(at(h, an - 1.7, 14), 2.6, 2.6, GRN + GRN[-1:])
    estela(c, p, at(at(h, an, 5), an - pi / 2, 4), 15, GRN); [baba(c, p, at(at(h, an, 12 + i * 5), an + pi / 2, 8 + 7 * p.jaw), 7 + i, GRN, i) for i in range(3)]; manchas(c, [at(at(h, an, 13 + i * 5), an + pi / 2, 5) for i in range(3)]); c.z = None
    s = u(-18, 50); h = tri2(q, add(s, 14, 40), add(s, -16, -32), add(s, 48, 16)); _, h = arm(c, s, h, 58, 11.4, LOB, 'fur', 1 if q >= 0 else -1, 8.4); z = tri(q, .12, -2.3, .4); v = wf(h, z); c.tube([v(-34), v(0, 2), v(30, -1), v(54)], [2.6, 3, 2.8, 2.8], RAI); [c.spike(v(k, 0), z + sg * 1.1, 7, 2.7, HOJ) for k, sg in ((-20, 1), (12, -1), (24, 1))]
    c.poly([v(36, 2), v(30, 14), v(34, 25), v(48, 28), v(60, 20), v(56, 8), v(50, 2)], STEEL); c.line(v(34, 25), v(48, 28), STEEL[4]); c.spike(v(42, -2), z - 1.3, 17, 4, STEEL, -.6); c.spike(v(52), z, 21, 4.4, STEEL); c.crack(v(38, 6), v(50, 22), GRN, 3, 1.5, t); c.ball(h, 8.4, 7, LOB, 'fur'); [c.spike(at(h, z + 1.2, 5), z + 1.4 + i * .3, 6, 1.6, BONE) for i in range(3)]; c.tube([u(-32, 46), u(-24, 58), u(-10, 58)], [6, 9, 5], RAI, 'rot'); [c.spike(u(-31 + i * 7, 58), -2.4 + i * .4, 15, 4.4, RAI, .3) for i in range(4)]; [c.ball(u(-28 + i * 8, 55), 3, 2.2, MOSS) for i in range(3)]
