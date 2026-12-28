/* ERYNDOR · la sala de los héroes: tres pedestales, uno por ranura. Quien tiene partida está de pie en el suyo;
   en los libres espera una espada clavada. Necesita vox.js */
(() => {
  'use strict';
  const box = document.querySelector('[data-sala]'), cv = box && box.querySelector('canvas'); let who = [null, null, null], now = 0, api = { set() {}, hit() {} };
  window.Sala = { set(list, i) { who = list; now = i; api.set(); }, hit() { api.hit(); } };
  if (!box || !window.Vox || !Vox.ok) { if (box) box.classList.add('is-flat'); return; }
  let st; try { st = new Vox.Stage(cv); } catch { box.classList.add('is-flat'); return; }
  const { Boxes, Actor, place } = Vox, calm = matchMedia('(prefers-reduced-motion: reduce)').matches, C = (h) => Vox.rgb(h).map((v) => v / 255);
  let seed = 11; const rnd = () => (seed = (seed * 16807) % 2147483647) / 2147483647, R = (a, b) => a + rnd() * (b - a);

  // la nave: suelo de losas con una alfombra, columnas y estandartes al fondo; entre ellas se ve el eclipse
  const hall = new Boxes(), GOLD = 0xe0a94a;
  for (let x = -34; x <= 34; x++) for (let z = -9; z <= 7; z++) { const rug = z > -1 && z < 4, k = R(.9, 1.1), c = rug ? (z === 0 || z === 3 ? [201, 143, 62] : [112, 30, 50]) : (x + z) & 1 ? [62, 46, 76] : [72, 55, 88]; hall.add(x * 5, -6, z * 5, 5, 6, 5, c.map((v) => v * k)); }
  for (let i = -6; i <= 6; i++) { const x = i * 26 + 13; for (const w of [[11, 0, 4], [8, 4, 44], [11, 48, 4]]) for (let y = 0; y < w[2]; y += 4) hall.add(x, w[1] + y, -44, w[0], 4, w[0], y / 4 & 1 ? 0x57446c : 0x4d3b61); hall.add(x, 52, -44, 27, 5, 9, 0x4d3b61); hall.add(x, 57, -44, 27, 2, 10, GOLD);
    for (let y = 0; y < 22; y++) for (let s = -3; s <= 3; s++) if (y > Math.abs(s) * 1.2) hall.add(x + s, 22 + y, -39.2, 1, 1, .4, Math.abs(s) === 3 || y === 21 ? GOLD : Math.abs(s) + Math.abs(y - 13) < 3 ? 0xf2c84c : i & 1 ? 0x6b2140 : 0x4a2a7c, { kind: 9, amp: 6 }); }
  for (const x of [-117, -91, -65, -39, 39, 65, 91, 117]) { hall.add(x, 0, -30, 2, 9, 2, 0x3a2b33); hall.add(x, 9, -30, 4, 1.4, 4, 0x57404a); for (const [s, c] of [[3, 0xff8a3d], [1.7, 0xffdf8f]]) hall.add(x, 10.4, -30, s, s * 1.5, s, c, { glow: 1, kind: 3, phase: rnd() * 255 }); }
  for (let i = 0; i < 70; i++) hall.add(R(-120, 120), R(-4, 18), R(-38, 26), .5, .5, .5, rnd() < .5 ? 0xffc978 : 0xbd8cf0, { glow: 1, kind: 7, phase: rnd() * 255, amp: rnd() * 40 });
  function pedestal(on) {
    const b = new Boxes(); for (const [r, y, h, c] of [[11.5, 0, 2, 0x41304f], [10, 2, 4, 0x5a4670], [11, 6, 1.6, on ? 0xffc978 : 0x7a628f]]) for (let x = -12; x <= 12; x++) { const w = Math.floor(Math.sqrt(Math.max(0, r * r - x * x))) * 2 + 1; if (Math.abs(x) <= r) b.add(x, y, 0, 1, h, w, c, y === 6 && on ? { glow: .55 } : undefined); }
    for (let x = -9; x <= 9; x++) { const w = Math.floor(Math.sqrt(90 - x * x)) * 2 + 1; b.add(x, 7.1, 0, 1, .8, w, on ? 0x8c6a5a : 0x5f4b74); }
    if (on) for (let i = 0; i < 14; i++) { const a = i / 14 * 6.283; b.add(Math.cos(a) * 11.5, 8, Math.sin(a) * 11.5, .6, .6, .6, 0xffdf8f, { glow: 1, kind: 7, phase: i * 37, amp: 50 }); } return st.mesh(b);
  }
  const blade = new Boxes(); for (let y = 0; y < 15; y++) { blade.add(0, y, 0, 2.4, 1, .8, 0x9fb0c8, { glow: .25 }); blade.add(.6, y, .2, .8, 1, .8, 0xe6f0ff, { glow: .35 }); } blade.add(0, 15, 0, 8, 1.4, 1.6, GOLD); blade.add(0, 16.4, 0, 1.4, 4, 1.4, 0x5b2a3a); blade.add(0, 20.4, 0, 2.2, 1.8, 2.2, 0xbd8cf0, { glow: 1 });
  for (let i = 0; i < 8; i++) blade.add(R(-5, 5), 0, R(-5, 5), .5, .5, .5, 0xbd8cf0, { glow: 1, kind: 7, phase: rnd() * 255, amp: 30 });
  const M = { hall: st.mesh(hall), off: pedestal(false), on: pedestal(true), blade: st.mesh(blade) }, cast = [null, null, null], size = [1, 1, 1]; let busy = false, t = 0, px = 0, mx = 0;

  api = {
    set() { who.forEach((id, i) => { if (!id) { cast[i] = null; return; } if (cast[i] && cast[i].who === id) return; Actor.load(st, id, 3).then((a) => { if (who[i] === id) cast[i] = a; }).catch(() => {}); }); },
    hit() { const a = cast[now]; if (!a || busy) return; busy = true; a.go(a.s.m.m.d ? 'd' : 'a', 18, () => { a.go('idle', 6); busy = false; }); },
  };
  api.set(); addEventListener('pointermove', (e) => { mx = e.clientX / innerWidth - .5; }, { passive: true });
  const env = { top: C(0x0d0716), bot: C(0x7a2436), fog: C(0x2a1230), fogd: [120, 330], sun: [-.35, .7, .62], sunc: [.95, .82, .7], amb: [.6, .54, .7], stars: .7, core: [.02, .01, .03], halo: C(0xff6a3d), orb: [.5, .7, .11, 1] };
  Vox.loop(box, st, (dt) => {
    if (!calm) t += dt; px += (mx - px) * Math.min(1, dt * 3); const asp = cv.clientWidth / cv.clientHeight, dist = 116, fov = .5, gap = .6667 * asp * dist * Math.tan(fov / 2), k = Math.min(1.02, gap / 27), items = [{ mesh: M.hall }];
    for (let i = 0; i < 3; i++) {
      const on = i === now; size[i] += ((on ? 1 : .8) - size[i]) * Math.min(1, dt * 8); const s = k * size[i], x = (i - 1) * gap; items.push({ mesh: on ? M.on : M.off, model: place(x, 0, 0, 0, s) });
      const a = cast[i]; if (a) { a.tick(calm ? 0 : dt); items.push({ mesh: a.mesh, model: place(x, 7.9 * s, 0, (calm ? 0 : Math.sin(t * .6 + i) * .22) - .15 - (i - 1) * .2, s * 1.05) }); } else if (!who[i]) items.push({ mesh: M.blade, model: place(x, 7.9 * s, 0, .35 + (calm ? 0 : Math.sin(t * .5 + i * 2) * .3), s * .95) });
    }
    st.draw(env, { eye: [px * 10, 30, dist], at: [0, asp > 1.2 ? 17 : 15, 0], fov }, items, t);
  });
})();
