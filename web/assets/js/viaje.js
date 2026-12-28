/* ERYNDOR · el viaje: cinco islas de vóxeles que se recorren al bajar por la página. Necesita vox.js */
(() => {
  'use strict';
  const sec = document.querySelector('[data-viaje]'); if (!sec) return;
  const steps = [...sec.querySelectorAll('[data-parada]')], dots = [...sec.querySelectorAll('[data-ir]')], cv = sec.querySelector('canvas'), calm = matchMedia('(prefers-reduced-motion: reduce)').matches;
  const N = steps.length; let shown = -1;
  const span = () => sec.offsetHeight - innerHeight, progress = () => Math.min(1, Math.max(0, -sec.getBoundingClientRect().top / span()));
  dots.forEach((b, i) => b.addEventListener('click', () => scrollTo({ top: sec.offsetTop + span() * i / (N - 1), behavior: calm ? 'auto' : 'smooth' })));
  const caption = (s) => { const i = Math.round(s); steps.forEach((el, k) => { const d = s - k, a = Math.max(0, 1 - Math.max(0, Math.abs(d) - .2) * 4.5); el.style.opacity = a; el.style.visibility = a > .02 ? 'visible' : 'hidden'; el.style.transform = `perspective(900px) translateY(${(-d * 90).toFixed(1)}px) rotateX(${(d * 38).toFixed(1)}deg)`; }); if (i !== shown) { shown = i; dots.forEach((b, k) => b.setAttribute('aria-current', String(k === i))); sec.dataset.en = i; sec.dataset.music = steps[i].dataset.musica; } };
  const flat = () => { sec.classList.add('is-flat'); };
  if (!window.Vox || !Vox.ok) { flat(); return; }
  const { Boxes, Stage, Actor, place, rgb } = Vox;

  // ================================================================ herramientas de paisaje
  let seed = 7; const rnd = () => (seed = (seed * 16807) % 2147483647) / 2147483647, R = (a, b) => a + rnd() * (b - a), pick = (l) => l[Math.floor(rnd() * l.length)];
  const h2 = (x, y) => { const s = Math.sin(x * 127.1 + y * 311.7) * 43758.5453; return s - Math.floor(s); };
  const noise = (x, y) => { const i = Math.floor(x), j = Math.floor(y), u = x - i, v = y - j, s = (k) => k * k * (3 - 2 * k), a = h2(i, j), b = h2(i + 1, j), c = h2(i, j + 1), d = h2(i + 1, j + 1); return a + (b - a) * s(u) + (c - a) * s(v) + (a - b - c + d) * s(u) * s(v); };
  const tint = (c, k) => { const q = typeof c === 'number' ? rgb(c) : c; return q.map((v) => Math.min(255, v * k)); };
  /** Suelo de una isla: ground(x, z) -> { h, top, fx } o null. Por debajo, roca que se va estrechando. */
  function island(b, rad, ground, dirt, rock, deep = 20) {
    const top = new Map(), real = new Map(), key = (x, z) => x * 1000 + z, cells = [];
    for (let x = -rad; x <= rad; x++) for (let z = -rad; z <= rad; z++) { const e = Math.hypot(x, z) + noise(x * .16 + 40, z * .16) * 7 - 3.5; if (e > rad - 2) continue; const g = ground(x, z); if (!g) continue; cells.push([x, z, e, g]); top.set(key(x, z), g.h); real.set(key(x, z), g.h); }
    const at = (x, z) => top.get(key(Math.round(x), Math.round(z)));
    return { at, raise(x, z, h) { const k = key(Math.round(x), Math.round(z)); if (top.has(k)) top.set(k, Math.max(top.get(k), h)); },
      /** Se llama al final, cuando ya se sabe qué da sombra. */
      bake() { for (const [x, z, e, g] of cells) {
        let sh = 1; for (let k = 1; k < 15; k++) { const o = at(x + k * .62, z + k * .45); if (o !== undefined && o > g.h + k * .95 + .4) { sh = .58; break; } }
        const j = .93 + h2(x, z) * .13, low = g.h - 1, bot = -4 - (1 - (e / rad) ** 2) * deep * (.55 + noise(x * .2, z * .2 + 9) * .8);
        b.add(x, low, z, 1, 1, 1, tint(g.top, j * sh), g.fx);
        const near = [[1, 0], [-1, 0], [0, 1], [0, -1]].map(([i, k]) => real.get(key(x + i, z + k))), rim = near.some((v) => v === undefined), side = rim ? 99 : g.h - Math.min(...near);
        if (!rim) { b.add(x, bot, z, 1, 3, 1, tint(rock, .8 + noise(x * .5, z * .5) * .4)); if (side > 1) b.add(x, g.h - side, z, 1, side - 1, 1, tint(g.h > 6 ? g.top : dirt, j * (g.h > 6 ? .88 : .95))); continue; }          // por dentro no se ve nada: solo la tapa de abajo y el escalón
        b.add(x, low - 2, z, 1, 2, 1, tint(g.h > 6 ? g.top : dirt, j * (g.h > 6 ? .88 : .95))); if (low - 2 > bot) b.add(x, bot, z, 1, low - 2 - bot, 1, tint(rock, .8 + noise(x * .5, z * .5) * .4));
      } } };
  }
  const tree = (b, g, x, z, leaf, s = 1) => { const y = g.at(x, z); if (y === undefined) return; b.add(x, y, z, 1, 3.2 * s, 1, 0x6b4327); const ph = rnd() * 255; for (const [dx, dy, dz, w, h] of [[0, 2.4, 0, 5, 2.4], [0, 4.4, 0, 3.8, 1.8], [.8, 3, .9, 3.6, 2], [-.9, 3.2, -.6, 3.4, 2], [0, 5.8, 0, 2, 1]]) b.add(x + dx * s, y + dy * s, z + dz * s, w * s, h * s, w * s, tint(leaf, R(.88, 1.12)), { kind: 2, phase: ph, amp: 8 }); for (let i = -2; i <= 2; i++) for (let k = -2; k <= 2; k++) g.raise(x + i, z + k, y + 5 * s); };
  const pine = (b, g, x, z, snow) => { const y = g.at(x, z); if (y === undefined) return; b.add(x, y, z, 1, 2, 1, 0x5b3a26); for (let i = 0; i < 4; i++) { b.add(x, y + 1.6 + i * 1.7, z, 5 - i * 1.2, 1.7, 5 - i * 1.2, tint(0x2f7a5a, R(.9, 1.1))); if (snow) b.add(x, y + 3.2 + i * 1.7, z, 4.4 - i * 1.2, .3, 4.4 - i * 1.2, 0xeaf4ff); } g.raise(x, z, y + 8); };
  const house = (b, g, x, z, w, d, wall, roof) => { const y = (g.at(x, z) || 1) - .3; b.add(x, y, z, w, 4, d, wall); for (const [i, k] of [[-1, -1], [1, -1], [-1, 1], [1, 1]]) b.add(x + i * w / 2, y, z + k * d / 2, .7, 4.1, .7, 0x5b3a26); for (let i = 0; i < 4; i++) b.add(x, y + 4 + i * .9, z, w + 1.6, .9, d + 1.6 - i * (d + 1) / 4, tint(roof, 1 - i * .03 + (i % 2) * .08)); b.add(x, y, z + d / 2, 1.5, 2.4, .5, 0x4a2c1a); for (const s of [-1, 1]) b.add(x + s * w * .32, y + 1.5, z + d / 2, 1.1, 1.2, .4, 0xffd98a, { glow: 1 }); b.add(x + w * .3, y + 5, z - d * .2, 1, 3.4, 1, 0x8b8590); for (let i = -w / 2; i <= w / 2; i++) for (let k = -d / 2; k <= d / 2; k++) g.raise(x + i, z + k, y + 6); };
  const flame = (b, x, y, z, s = 1, c = 0xff9a3d) => { const ph = rnd() * 255; b.add(x, y, z, .9 * s, 1.1 * s, .9 * s, c, { glow: 1, kind: 3, phase: ph }); b.add(x, y + .4 * s, z, .5 * s, 1.1 * s, .5 * s, 0xffe59a, { glow: 1, kind: 3, phase: ph + 60 }); };
  const flag = (b, x, y, z, c, m, h = 7) => { b.add(x, y, z, .4, h, .4, 0x4b3a33); for (let i = 0; i < 5; i++) b.add(x + .7 + i * .8, y + h - 3, z, .8, 2.8, .3, i === 2 ? m : c, { kind: 9, amp: 6 + i * 6 }); };
  const folk = (b, x, y, z, c) => { b.add(x, y, z, 1, 1.5, .8, c); b.add(x, y + 1.5, z, .9, .9, .9, pick([0xe8b890, 0xc98d63, 0x8d5b3c])); b.add(x, y + 2.2, z, 1, .4, 1, pick([0x3a2418, 0x8a4b22, 0xd9b25a, 0x241a2c])); };

  // ================================================================ las cinco islas
  function valle() {
    const b = new Boxes(), river = (z) => Math.sin(z * .13) * 5 - 7 - z * .12, path = (z) => Math.sin(z * .1 + 1) * 4 + 7;
    const g = island(b, 27, (x, z) => {
      const m = Math.max(0, 1 - Math.hypot(x + 13, z + 13) / 13), hill = Math.round(1 + noise(x * .1, z * .1) * 2.6), rd = Math.abs(x - river(z)); if (rd < 1.8 && z > -13) return { h: 0, top: 0x3f9ad8, fx: { kind: 1, amp: 9, glow: .15 } };
      const h = Math.round(Math.max(rd < 3 ? 1 : hill, m * m * 27 + noise(x * .35, z * .35) * m * 6)); if (h > 14) return { h, top: 0xf2f7ff }; if (h > 6) return { h, top: 0x8d8f9c }; if (Math.abs(x - path(z)) < 1.4 && z > -6) return { h: Math.min(h, 2), top: 0xd0a768 };
      return { h, top: h2(x * 3, z) > .94 ? pick([0xf4d35e, 0xf08bb4, 0xf2f2f2]) : noise(x * .22, z * .22 + 5) > .55 ? 0x5fae3f : 0x74c24a };
    }, 0x8a5a35, 0x6d6473);
    house(b, g, 13, -4, 7, 5, 0xead9b8, 0xb8402f); house(b, g, 17, 7, 6, 5, 0xe2cda4, 0xc4552f); house(b, g, 1, -9, 7, 5, 0xead9b8, 0x3f66b0);
    for (let i = 0; i < 34; i++) { const x = Math.round(R(-22, 22)), z = Math.round(R(-20, 21)), y = g.at(x, z); if (y === undefined || y < 1 || y > 6 || Math.abs(x - river(z)) < 5 || Math.abs(x - path(z)) < 4 || Math.hypot(x - 13, z + 4) < 8 || Math.hypot(x - 17, z - 7) < 7 || Math.hypot(x - 1, z + 9) < 7 || Math.hypot(x, z - 9) < 7) continue; if (x < -8 && z < -2) pine(b, g, x, z, y > 4); else tree(b, g, x, z, pick([0x4fae3d, 0x3f9a3a, 0x5fc04a, 0xf0a63a, 0xf28fb8]), R(.8, 1.15)); }
    const by = 1; for (let i = -3; i <= 3; i++) b.add(river(6) + i, by + .8 - Math.abs(i) * .12, 6, .9, .5, 3.4, i % 2 ? 0x9a6a3c : 0x85582f);
    for (const [x, z] of [[4, 17], [9, 15], [13, 13], [6, 21], [-2, 18], [12, 19]]) { const y = g.at(x, z); if (y) { b.add(x, y + .5, z, 1.8, 1.2, 1.1, 0xf6f1e6); b.add(x + 1.1, y + 1, z, .7, .7, .7, 0x3a3036); } }
    const rz = 25, fx = river(rz); for (let i = 0; i < 70; i++) b.add(fx + R(-2, 2), -i * .42 - 2, 23.6 + R(0, 1.4), 1.1, 2.2, .7, pick([0x5fb4e8, 0x8fd0f4, 0xd7f1ff]), { kind: 5, phase: rnd() * 40, glow: .2 });
    const cx = river(-13), ct = g.at(cx, -14) || 14; for (let i = 0; i < 90; i++) b.add(cx + R(-1.6, 1.6), R(0, ct - 1), -13 + R(-.4, .5), 1.1, 2.2, .7, pick([0x5fb4e8, 0x8fd0f4, 0xd7f1ff]), { kind: 5, phase: rnd() * 40, glow: .2 }); for (let i = 0; i < 12; i++) b.add(cx + R(-2, 2), .6, -11.6 + R(-.6, .8), 1, .8, 1, 0xf2fbff, { kind: 4, phase: rnd() * 255, amp: 8 });
    const mx = 5, mz = -17, my = g.at(mx, mz) || 2; for (let i = 0; i < 5; i++) b.add(mx, my + i * 2, mz, 5 - i * .5, 2, 5 - i * .5, i % 2 ? 0xe9dfc8 : 0xdccfb2); for (let i = 0; i < 3; i++) b.add(mx, my + 10 + i, mz, 4 - i * 1.1, 1, 4 - i * 1.1, 0x9a3b2d); for (let i = -2; i <= 2; i++) for (let k = -2; k <= 2; k++) g.raise(mx + i, mz + k, my + 11);
    for (let i = 0; i < 26; i++) b.add(R(-20, 20), R(6, 26), R(-18, 18), .35, .35, .35, pick([0xffe9a6, 0xffc4dd, 0xffffff]), { kind: 8, phase: rnd() * 255, amp: rnd() * 60, glow: .6 });
    flame(b, 4, g.at(4, 7) || 2, 7, 1.2); g.bake();
    const vane = new Boxes(); vane.add(0, -.5, 0, 1, 1, 1, 0x4a2c1a); for (let a = 0; a < 4; a++) for (let i = 1; i < 8; i++) { const c = [[1, 0], [0, 1], [-1, 0], [0, -1]][a], s = c[0] ? 1 : 0; vane.add(c[0] * i, c[1] * i - .5, 0, 1, 1, .3, 0x6b4327); if (i > 1) vane.add(c[0] * i + (s ? 0 : -c[1]), c[1] * i - .5 + (s ? c[0] : 0), 0, 1, 1, .2, 0xf4ecd8); }
    return { b, parts: [{ boxes: vane, at: (t) => place(mx, my + 9, mz + 3, 0, 1, t * .9) }], hero: [0, (g.at(0, 11) || 2), 11] };
  }

  function capital() {
    const b = new Boxes(), W = 15;
    const g = island(b, 30, (x, z) => {
      const i = Math.max(Math.abs(x), Math.abs(z)), n = noise(x * .12 + 3, z * .12); if (i <= W + 1) return { h: 4, top: (Math.floor(x / 2) + Math.floor(z / 2)) % 2 ? 0xb9b6c4 : 0xa9a6b6 }; if (Math.abs(x) < 2.2 && z > 0) return { h: 4 - Math.min(2, Math.floor((z - W) / 4)), top: 0xc9b48a };
      if (i <= W + 4) return { h: 1, top: 0x3f8fd0, fx: { kind: 1, amp: 6, glow: .15 } }; if (x > 17 && Math.abs(z) < 9) return { h: 3, top: Math.abs(z) % 2 ? 0xe5b93f : 0xb98a2c }; return { h: 2 + Math.round(n * 1.8), top: n > .5 ? 0x63b045 : 0x78c250 };
    }, 0x7c5636, 0x676276);
    const S = 0x9d9bad, S2 = 0xb4b2c4, BLUE = 0x3a62bd, GOLD = 0xf2c84c, y = 4;
    const tower = (x, z, r, h) => { for (let i = 0; i < h; i += 2) b.add(x, y + i, z, r, 2, r, tint(i % 4 ? S : S2, R(.95, 1.04))); b.add(x, y + h, z, r + 1.2, 1.4, r + 1.2, S2); const n = Math.ceil(r / 1.1) + 2; for (let i = 0; i < n; i++) b.add(x, y + h + 1.4 + i * 1.3, z, r + .6 - i * (r + .6) / n, 1.3, r + .6 - i * (r + .6) / n, tint(BLUE, 1 + (i % 2) * .14)); b.add(x, y + h + 1.4 + n * 1.3, z, .5, 2, .5, GOLD, { glow: .5 }); b.add(x, y + h * .6, z + r / 2, .8, 1.6, .3, 0xffd98a, { glow: 1 }); for (let i = -r / 2; i <= r / 2; i++) for (let k = -r / 2; k <= r / 2; k++) g.raise(x + i, z + k, y + h + 4); };
    for (let i = -W; i <= W; i++) for (const s of [-1, 1]) { const hi = 6 + (i % 2 === 0 ? 1 : 0); b.add(s * W, y, i, 1.6, hi, 1, tint(S, .94 + (i & 1) * .06)); if (s < 0 || Math.abs(i) > 2) b.add(i, y, s * W, 1, hi, 1.6, tint(S, .94 + (i & 1) * .06)); g.raise(s * W, i, y + 7); g.raise(i, s * W, y + 7); }
    for (const x of [-W, W]) for (const z of [-W, W]) tower(x, z, 5, 11); tower(-3.8, W, 3, 9); tower(3.8, W, 3, 9); b.add(0, y + 6, W, 5, 2.6, 2, S2); for (let i = -2; i <= 2; i++) b.add(i, y + 3.6, W, .4, 2.6, .4, 0x4b3a33); for (let i = 0; i < 7; i++) b.add(0, y - .6, W + 1.4 + i, 4, .5, .9, i % 2 ? 0x8a5f37 : 0x9a6d42);
    b.add(0, y, -5, 15, 10, 10, S); b.add(0, y + 10, -5, 16, 1, 11, S2); for (let i = -7; i <= 7; i += 2) b.add(i, y + 11, .2, 1, 1.2, 1, S2); b.add(0, y, .3, 3.4, 4.6, .6, 0x3c2416); b.add(0, y + 4.6, .4, 2.2, .9, .6, 0x3c2416); for (const x of [-5, -3, 3, 5]) b.add(x, y + 4.5, .1, 1, 2.6, .4, 0xffd98a, { glow: 1 });
    tower(-7.5, 0, 4, 14); tower(7.5, 0, 4, 14); tower(0, -7, 7, 21); for (let i = -7; i <= 7; i++) for (let k = -10; k <= 0; k++) g.raise(i, k, y + 11);
    for (const x of [-2.2, 2.2]) for (let k = 0; k < 6; k++) b.add(x, y + 4 + k, .9, 1.4, 1, .25, k === 3 ? GOLD : BLUE, { kind: 9, amp: 4 });
    b.add(0, y, 7, 5, 1, 5, S2); b.add(0, y + .7, 7, 4, .6, 4, 0x4aa8e0, { kind: 1, amp: 3, glow: .3 }); b.add(0, y, 7, 1, 3.4, 1, S2); b.add(0, y + 3, 7, 1.6, .8, 1.6, 0x8fd0f4, { kind: 5, glow: .4 });
    for (const [x, z, c] of [[-9, 8, 0x3f9b4a], [9, 8, 0x8a4bb0], [-9, 12, 0xc4552f], [9, 12, 0x3a62bd]]) { b.add(x, y, z, 3.4, 1.3, 1.8, 0x7a4e2c); for (const s of [-1.5, 1.5]) b.add(x + s, y, z, .3, 3.2, .3, 0x4a2c1a); for (let i = -2; i <= 2; i++) b.add(x + i * .8, y + 3.2, z, .8, .5, 2.6, i % 2 ? 0xf4ecd8 : c); }
    for (let i = 0; i < 20; i++) { const x = R(-12, 12), z = R(3, 13); if (Math.hypot(x, z - 7) > 4) folk(b, x, y, z, pick([BLUE, 0xb8402f, 0x3f9b4a, 0x8a4bb0, 0xd9a13a, 0x54465e])); } for (const x of [-3.4, 3.4]) { b.add(x, y, 11.6, .6, 2.6, .6, 0x4b3a33); flame(b, x, y + 2.6, 11.6); }
    flag(b, -7.5, y + 24, 0, BLUE, GOLD, 5); flag(b, 0, y + 38, -7, BLUE, GOLD, 6); for (const [x, z] of [[-23, 8], [-24, -5], [22, 15]]) house(b, g, x, z, 5, 4, 0xead9b8, 0x3f66b0);
    for (let i = 0; i < 26; i++) { const a = rnd() * 6.28, r = R(21, 27), x = Math.round(Math.cos(a) * r), z = Math.round(Math.sin(a) * r); if ((x > 15 && Math.abs(z) < 11) || Math.abs(x) < 4 || Math.hypot(x + 23, z - 8) < 6 || Math.hypot(x + 24, z + 5) < 6 || Math.hypot(x - 22, z - 15) < 6) continue; tree(b, g, x, z, pick([0x4fae3d, 0x3f9a3a, 0x5fc04a]), R(.7, 1)); }
    g.bake(); return { b, parts: [] };
  }

  function mar() {
    const b = new Boxes(), rad = 32; for (let x = -rad; x <= rad; x += 2) for (let z = -rad; z <= rad; z += 2) { const e = Math.hypot(x, z); if (e > rad) continue; const sh = Math.hypot(x - 15, z + 8) < 11 || Math.hypot(x + 19, z - 7) < 7; b.add(x, -1, z, 2, 2, 2, sh ? 0x3fb0c8 : noise(x * .1, z * .1) > .5 ? 0x1f5fa8 : 0x2a72bd, { kind: 1, amp: 34, glow: .12 }); if (e > rad - 2.4) for (let i = 0; i < 9; i++) b.add(x, -3.4 - i * 2.4, z, 2, 2.4, 2, tint(0x3f8fd0, 1 - i * .085), { kind: 5, phase: h2(x, z) * 60, glow: .15 }); else b.add(x, -7, z, 2, 1, 2, 0x153f7a); }
    const sand = (cx, cz, r, hi) => { const top = new Map(); for (let x = -r; x <= r; x++) for (let z = -r; z <= r; z++) { const e = Math.hypot(x, z) + noise(x * .4 + cx, z * .4) * 3; if (e > r) continue; const h = Math.round((1 - e / r) * hi) + 1; b.add(cx + x, -1, cz + z, 1, h + 1, 1, tint(h > 2 ? 0x6fbf4b : 0xe8cf94, .94 + h2(x, z) * .12)); top.set(`${x},${z}`, h); } return (x, z) => top.get(`${Math.round(x)},${Math.round(z)}`) || 1; };
    const a1 = sand(15, -8, 9, 6), a2 = sand(-19, 7, 6, 4);
    const palm = (x, y, z) => { for (let i = 0; i < 6; i++) b.add(x + i * .22, y + i, z, .7, 1, .7, i % 2 ? 0x8a5f37 : 0x9a6d42); for (const [i, k] of [[1, 0], [-1, 0], [0, 1], [0, -1], [.8, .8], [-.8, -.8]]) for (let s = 1; s < 4; s++) b.add(x + 1.3 + i * s, y + 6 - s * s * .16, z + k * s, 1.1, .5, 1.1, 0x4fae3d, { kind: 2, amp: 10 }); }; palm(-20, a2(-1, 0), 8); palm(-17, a2(2, -1), 5); palm(20, a1(5, 2), -5);
    const ly = a1(0, 0); for (let i = 0; i < 7; i++) b.add(15, ly + i * 2.4, -8, 4.6 - i * .3, 2.4, 4.6 - i * .3, i % 2 ? 0xc8443a : 0xf2ece0); b.add(15, ly + 16.8, -8, 4.4, .6, 4.4, 0x3c3440); b.add(15, ly + 17.4, -8, 2, 2.2, 2, 0xfff0b0, { glow: 1 }); for (let i = 0; i < 3; i++) b.add(15, ly + 19.6 + i * .8, -8, 3.4 - i, .8, 3.4 - i, 0x8c3028);
    for (let i = 0; i < 30; i++) b.add(R(-28, 28), R(10, 30), R(-24, 24), .3, .3, .3, 0xffffff, { kind: 8, phase: rnd() * 255, amp: rnd() * 50, glow: .5 });
    const ship = new Boxes(), WD = 0x7d4c29, WL = 0xa2683a; for (let i = 0; i < 4; i++) for (let x = -7 - i * .5; x <= 7 + i * .7; x++) { const w = (2.6 + i * .9) * Math.sqrt(Math.max(.08, 1 - (x / (8.6 + i)) ** 2)); ship.add(x, i, 0, 1, 1, w * 1.6, i === 3 ? 0xd9a13a : i % 2 ? WD : tint(WD, 1.18)); }
    ship.add(-6.5, 4, 0, 4.4, 2.6, 5.4, WD); ship.add(-6.5, 6.6, 0, 4.8, .5, 5.8, 0xd9a13a); ship.add(-8.8, 4.8, 0, .3, 1.2, 3, 0xffd98a, { glow: 1 }); ship.add(0, 4, 0, 11, .3, 4.6, WL); for (let i = 0; i < 5; i++) ship.add(8.5 + i, 4 + i * .45, 0, 1, .5, .5, WL);
    for (const [x, h] of [[-3, 15], [3.4, 17]]) { ship.add(x, 4, 0, .7, h, .7, 0x5b3a26); for (const [y0, hh, w] of [[6, 5, 8], [11.4, 4, 6]]) for (let k = 0; k < hh; k++) for (let s = -w / 2; s < w / 2; s++) ship.add(x + .6 + Math.sin((k + .5) / hh * 3.14) * 1.2, y0 + k, s + .5, 1, 1, 1, h > 15 && y0 === 6 && k > 1 && k < 4 && Math.abs(s + .5) < 1.6 ? 0xb8402f : tint(0xf6efe0, .95 + (k % 2) * .05)); for (let i = 0; i < 4; i++) ship.add(x - .7 - i * .7, 3 + h, 0, .7, 1.1, .2, 0xc8443a, { kind: 9, amp: 10 + i * 6 }); }
    const beam = new Boxes(); for (let i = 1; i < 16; i++) for (const s of [-1, 1]) beam.add(s * i * 2, -i * .16, 0, 2, i * .32, i * .32, 0xffe9a0, { glow: 1 });
    const beast = new Boxes(); for (let i = 0; i < 22; i++) { const a = i / 21 * Math.PI, r = 3.6 - Math.abs(i - 10) * .19; beast.add(Math.cos(a) * 9, Math.sin(a) * 9 - 3, 0, 2, r, r, i % 3 ? 0x24507e : 0x2f6a9e); if (i % 2) beast.add(Math.cos(a) * (10.6), Math.sin(a) * 10.6 - 2.4, 0, .9, 1.7, .5, 0x66d3e4, { glow: .5 }); }
    const swim = (o, s, r) => (t) => { const a = t * .16 + o; return place(Math.cos(a) * r - 2, -1.5 + Math.sin(t * .7 + o) * 2.4, Math.sin(a) * r + 2, -a + Math.PI / 2, s); };
    return { b, parts: [{ boxes: ship, at: (t) => { const a = t * .09 + 1.1; return place(Math.cos(a) * 13 - 3, .6 + Math.sin(t * 1.1) * .5, Math.sin(a) * 11 + 9, -a - Math.PI / 2, 1, Math.sin(t * .9) * .05); } }, { boxes: beast, at: swim(3.4, .9, 24) }, { boxes: beast, at: swim(3.85, .62, 24) }, { boxes: beam, alpha: .22, at: (t) => place(15, ly + 18.4, -8, t * .5) }] };
  }

  function infierno() {
    const b = new Boxes(), pool = (x, z) => Math.hypot((x + 12) * .9, z - 7) < 6.5 || Math.abs(z - 7 - Math.sin(x * .3) * 2) < 1.3 && x < -8 || Math.hypot(x - 17, z - 1) < 4.5;
    const g = island(b, 28, (x, z) => { if (pool(x, z)) return { h: 0, top: pick([0xff7a22, 0xff9a3d, 0xffb84a]), fx: { glow: 1, kind: 1, amp: 8 } }; const c = Math.abs(noise(x * .2, z * .2) - .5) < .03; const back = Math.max(0, -z - 10) * .55, h = Math.round(1 + noise(x * .13, z * .13) * 2.4 + back * noise(x * .3, z * .1 + 4) * 2); return c && h < 4 ? { h: h - .4, top: 0xff6a1f, fx: { glow: 1 } } : { h, top: noise(x * .3, z * .3 + 8) > .55 ? 0x6b2230 : 0x521a28 }; }, 0x3f1420, 0x35121c, 26);
    for (let i = 0; i < 80; i++) b.add(-26 + R(-.4, 1.4), -i * .4, 7 + Math.sin(-26 * .3) * 2 + R(-1.6, 1.6), .9, 2.4, 1.1, pick([0xff7a22, 0xff9a3d, 0xffd06a]), { glow: 1, kind: 5, phase: rnd() * 40 });
    const K = 0x2a1a2c, K2 = 0x3b2740, y = g.at(4, -7) || 2; for (const s of [-1, 1]) for (let i = 0; i < 8; i++) b.add(4 + s * 7, y + i * 2, -8, 3.6 - (i % 2) * .4, 2, 3.8, i % 2 ? K : K2); for (let i = -9; i <= 9; i++) b.add(4 + i, y + 15.5 + (1 - (i / 9) ** 2) * 3, -8, 1, 2.6, 4, i % 2 ? K : K2);
    for (let i = -5; i <= 5; i++) for (let k = 0; k < 16; k++) b.add(4 + i, y + k, -8, 1, 1, .5, tint([210, 70 + (k * 7) % 60, 40 + Math.abs(i) * 16], 1), { glow: 1, kind: 10, phase: (i * i + k * 9) & 255 });
    b.add(4, y + 18.6, -6, 6, 4.4, 4.4, 0xe9dcc4); b.add(4, y + 17.6, -5.6, 4, 1.4, 3.6, 0xd8c8ac); for (const s of [-1, 1]) { b.add(4 + s * 1.5, y + 20, -3.7, 1.5, 1.5, .4, 0xff4b1f, { glow: 1 }); for (let i = 0; i < 6; i++) b.add(4 + s * (3.4 + i * 1.1), y + 21 + i * i * .22, -6.4, 1.4, 1.6 - i * .12, 1.6 - i * .16, 0x8c7a66); } b.add(4, y + 19.2, -3.7, .6, .8, .3, 0x3a1418);
    for (let i = 0; i < 30; i++) { const x = R(-24, 25), z = R(-20, 20), q = g.at(x, z); if (q === undefined || q < 1 || Math.hypot(x - 4, z - 5) < 11 || pool(Math.round(x), Math.round(z))) continue; const n = Math.round(R(2, 6)); for (let k = 0; k < n; k++) b.add(x, q + k * 1.2, z, 2.2 - k * 2 / n, 1.2, 2.2 - k * 2 / n, tint(0x8a2436, 1 + k * .08)); g.raise(x, z, q + n); }
    for (const [x, z] of [[-3, -3], [11, -3], [-3, 10], [12, 11]]) { const q = g.at(x, z) || 1; b.add(x, q, z, 1.2, 3.4, 1.2, K2); b.add(x, q + 3.4, z, 2, .6, 2, K); flame(b, x, q + 4, z, 1.8); }
    for (let i = 0; i < 90; i++) b.add(R(-26, 26), R(-6, 4), R(-20, 22), .4, .4, .4, pick([0xff7a22, 0xffd06a, 0xff4b1f]), { glow: 1, kind: 7, phase: rnd() * 255, amp: rnd() * 90 });
    g.bake(); return { b, parts: [], devil: [4, (g.at(4, 5) || 2), 4] };
  }

  function vacio() {
    const b = new Boxes(), g = island(b, 17, (x, z) => { const c = Math.abs(noise(x * .22 + 9, z * .22) - .5) < .035; return { h: Math.round(1 + noise(x * .15, z * .15) * 2.6), top: c ? 0xb98cf5 : noise(x * .3, z * .3) > .5 ? 0x4a3870 : 0x3b2c5e, fx: c ? { glow: .9 } : undefined }; }, 0x2c2148, 0x21183a, 24);
    const crystal = (o, x, y, z, s, c) => { const n = Math.round(R(3, 6)); for (let i = 0; i < n; i++) o.add(x + i * .12, y + i * 1.2 * s, z, (1.9 - i * 1.5 / n) * s, 1.2 * s, (1.9 - i * 1.5 / n) * s, tint(c, .9 + i * .08), { glow: .7 }); };
    for (let i = 0; i < 16; i++) { const a = rnd() * 6.28, r = R(9, 14), x = Math.cos(a) * r, z = Math.sin(a) * r, q = g.at(x, z); if (q !== undefined && z < 8) crystal(b, x, q, z, R(.7, 1.4), pick([0xa770f0, 0x7ad0f2, 0xe06ab4])); }
    const arch = (x, z, h) => { const q = g.at(x, z) || 1; for (const s of [-1, 1]) for (let i = 0; i < h; i++) if (s < 0 || i < h - 3) b.add(x + s * 3.4, q + i * 1.4, z, 1.8, 1.4, 1.8, i % 2 ? 0x5a4a80 : 0x6a5a92); b.add(x - 1.6, q + h * 1.4, z, 5.6, 1.4, 2, 0x5a4a80); }; arch(-1, -9, 9); g.bake();
    const parts = [], bits = [[27, 5, -8, 6], [-25, -4, -10, 7], [-21, 9, 13, 4], [24, -9, 14, 5], [2, 16, -30, 6], [38, 13, -22, 5], [-40, 8, -20, 6]];
    bits.forEach(([x, y, z, r], n) => { const o = new Boxes(); for (let i = -r; i <= r; i++) for (let k = -r; k <= r; k++) { const e = Math.hypot(i, k) + h2(i + n * 9, k) * 2; if (e > r) continue; o.add(i, 0, k, 1, 1, 1, tint(0x54417e, .9 + h2(i, k) * .2)); const d = (1 - e / r) * r * 1.5 + 1; o.add(i, -d, k, 1, d, 1, tint(0x2b2048, .85 + h2(k, i) * .3)); } crystal(o, 0, 1, 0, 1.5, [0x7ad0f2, 0xa770f0, 0xe06ab4][n % 3]); parts.push({ boxes: o, at: (t) => place(x, y + Math.sin(t * .6 + n * 1.7) * 2, z, t * .05 * (n % 2 ? 1 : -1) + n) }); });
    for (let i = 0; i < 9; i++) for (let k = -1; k <= 1; k++) b.add(15 + i * 1.6, 1.4 + i * .42, -3 - i * .6 + k * 1.4, 1.4, .6, 1.3, 0x7d63b8, { kind: 6, phase: i * 14, glow: .25 }); for (let i = 0; i < 9; i++) for (let k = -1; k <= 1; k++) b.add(-14 - i * 1.4, 1 - i * .5, -4 - i * .7 + k * 1.4, 1.3, .6, 1.3, 0x7d63b8, { kind: 6, phase: 128 + i * 14, glow: .25 });
    const dust = new Boxes(); for (let i = 0; i < 150; i++) { const a = rnd() * 6.28, r = R(26, 58), s = R(.3, 1.5); dust.add(Math.cos(a) * r, R(-22, 30), Math.sin(a) * r, s, s, s, pick([0x4a3870, 0x6a5a92, 0x2c2148, 0xb98cf5]), { kind: 4, phase: rnd() * 255, amp: 40, glow: rnd() < .25 ? .9 : 0 }); } parts.push({ boxes: dust, at: (t) => place(0, 0, 0, t * .025) });
    return { b, parts, lord: [1, (g.at(1, 3) || 2), 3] };
  }

  // ================================================================ paradas: dónde está cada isla, su cielo y la cámara
  const C = (h) => rgb(h).map((v) => v / 255), SUN = [.72, .61, .33];
  const STOPS = [
    { make: valle, pos: [0, 0, 0], az: .5, el: .42, dist: 78, up: 5, env: { top: C(0x3d86cf), bot: C(0xcdeaf2), fog: C(0xbfe0ec), fogd: [85, 230], sunc: [.86, .78, .6], amb: [.5, .55, .66], stars: 0, core: C(0xfffbe0), halo: C(0xffe9a0), orb: [.9, .8, .045, .5] } },
    { make: capital, pos: [120, 6, -40], az: .42, el: .46, dist: 100, up: 12, env: { top: C(0x4a3f86), bot: C(0xffb978), fog: C(0xf0a878), fogd: [100, 260], sunc: [1.02, .66, .4], amb: [.5, .44, .6], stars: .15, core: C(0xffe9b0), halo: C(0xff9a4a), orb: [.92, .5, .07, .75] } },
    { make: mar, pos: [70, -95, 60], az: -.45, el: .4, dist: 94, up: 5, env: { top: C(0x0c1c46), bot: C(0x2f6fa8), fog: C(0x24588c), fogd: [95, 250], sunc: [.52, .66, .85], amb: [.42, .52, .72], stars: .8, core: C(0xf4f8ff), halo: C(0x9fc6f0), orb: [.42, .8, .045, .6] } },
    { make: infierno, pos: [-30, -210, 0], az: .3, el: .36, dist: 88, up: 10, env: { top: C(0x1b0508), bot: C(0xa82c14), fog: C(0x6a1810), fogd: [90, 230], sunc: [.95, .45, .28], amb: [.62, .36, .38], stars: 0, core: C(0x14040a), halo: C(0xff5b34), orb: [.46, .74, .08, 1] } },
    { make: vacio, pos: [40, -330, -50], az: -.35, el: .3, dist: 82, up: 7, env: { top: C(0x040209), bot: C(0x2a1550), fog: C(0x160b30), fogd: [95, 260], sunc: [.6, .5, .9], amb: [.58, .5, .78], stars: 1, core: C(0x000000), halo: C(0xa25cf0), orb: [.88, .68, .12, 1] } },
  ];
  let stage; try { stage = new Stage(cv); } catch { flat(); return; }
  const lerp = (a, b, k) => a + (b - a) * k, mix = (a, b, k) => (typeof a === 'number' ? lerp(a, b, k) : a.map((v, i) => lerp(v, b[i], k))), ease = (k) => k * k * (3 - 2 * k);
  /** Cada isla se construye la primera vez que hace falta (y la siguiente, un poco antes). */
  function ready(i) {
    const s = STOPS[i]; if (!s || s.items) return; seed = 7 + i * 101; const w = s.make(), at = (x, y, z, r, k) => place(s.pos[0] + x, s.pos[1] + y, s.pos[2] + z, r, k); s.items = [{ mesh: stage.mesh(w.b), model: at(0, 0, 0, 0, 1) }];
    for (const p of w.parts) { const o = { mesh: stage.mesh(p.boxes), alpha: p.alpha }; o.move = (t) => { const m = p.at(t); m[12] += s.pos[0]; m[13] += s.pos[1]; m[14] += s.pos[2]; o.model = m; }; s.items.push(o); }
    const cast = (who, spot, k, turn, fat, moves) => { if (!spot) return; Actor.load(stage, who, fat).then((a) => { const o = { get mesh() { return a.mesh; }, model: at(...spot, turn, k), tick: (dt) => a.tick(dt) }; s.items.splice(1, 0, o); let n = 0; const next = () => { a.go(moves[n % moves.length], moves[n % moves.length] === 'idle' ? 4 : 9, next); n++; }; next(); }).catch(() => {}); };
    cast('knight', w.hero, .46, .38, 3, ['idle', 'idle', 'idle', 'a', 'b', 'd', 'idle']); cast('diablo', w.devil, .115, .16, 9, ['idle', 'idle', 'b', 'idle', 'd']); cast('nadie', w.lord, .16, -.2, 7, ['idle', 'idle', 'c', 'idle', 'a']);
  }
  let s = progress() * (N - 1), t = 0, mx = 0, my = 0, px = 0, py = 0, first = true;
  addEventListener('pointermove', (e) => { mx = e.clientX / innerWidth - .5; my = e.clientY / innerHeight - .5; }, { passive: true });
  function frame(dt) {
    const goal = progress() * (N - 1); s = calm || first ? goal : s + (goal - s) * Math.min(1, dt * 7); first = false; if (!calm) t += dt; px += (mx - px) * Math.min(1, dt * 3); py += (my - py) * Math.min(1, dt * 3);
    const i = Math.min(N - 2, Math.floor(s)), raw = s - i, k = ease(Math.min(1, Math.max(0, (raw - .18) / .64))), A = STOPS[i], B = STOPS[i + 1]; ready(k < 1 ? i : i + 1); if (raw > .05) ready(i + 1); if (raw < .4 && i && k === 0) ready(i - 1);
    const env = { sun: SUN }; for (const q in A.env) env[q] = mix(A.env[q], B.env[q], k);
    const asp = cv.clientWidth / cv.clientHeight, tall = asp < 1, fit = tall ? Math.min(1.75, 1.25 / asp) : Math.max(1, 1.5 / asp), hop = Math.sin(k * Math.PI), az = lerp(A.az, B.az, k) + hop * 1.1 + (s - Math.round(s)) * .7 + px * .22 + Math.sin(t * .11) * .05, el = lerp(A.el, B.el, k) + hop * .1 + py * .1, dist = (lerp(A.dist, B.dist, k) + hop * 40) * fit;
    const at = A.pos.map((v, n) => lerp(v, B.pos[n], k) + (n === 1 ? lerp(A.up, B.up, k) : 0)), eye = [at[0] + Math.sin(az) * Math.cos(el) * dist, at[1] + Math.sin(el) * dist, at[2] + Math.cos(az) * Math.cos(el) * dist]; env.fogd = env.fogd.map((v) => v * fit);
    const items = []; for (const [w, on] of [[A, k < 1], [B, k > 0]]) if (on && w.items) for (const it of w.items) { if (it.move) it.move(t); if (it.tick && !calm) it.tick(dt); items.push(it); } items.sort((a, b) => (b.alpha || 1) - (a.alpha || 1));
    stage.draw(env, { eye, at, fov: .62, ox: tall ? 0 : .36, oy: tall ? .3 : 0 }, items, t); caption(s);
    if (!sec.classList.contains('is-3d')) sec.classList.add('is-3d');
  }
  caption(s); Vox.loop(sec, stage, frame); window.addEventListener('scroll', () => caption(s), { passive: true });
})();
