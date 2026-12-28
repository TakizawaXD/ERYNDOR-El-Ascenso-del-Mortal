/* ERYNDOR · sitio web (v20, la del eclipse). Sin dependencias. La portada animada va aparte, en portada.js. */
(() => {
  'use strict';

  const $ = (s, el = document) => el.querySelector(s);
  const $$ = (s, el = document) => [...el.querySelectorAll(s)];
  const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  const finePointer = window.matchMedia('(pointer: fine)').matches;
  const store = {
    get(k) { try { return localStorage.getItem(k); } catch { return null; } },
    set(k, v) { try { localStorage.setItem(k, v); } catch { /* sin almacenamiento */ } },
  };

  // ================================================================ aviso flotante
  const toastEl = $('[data-toast]');
  let toastTimer = 0;
  function toast(text, ms = 2600) {
    toastEl.textContent = text;
    toastEl.classList.add('is-on');
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => toastEl.classList.remove('is-on'), ms);
  }

  // ================================================================ sonido: la música y los efectos del juego (Web Audio, sin cortes en los bucles)
  const Sound = (() => {
    const TRACKS = {
      heroica: { url: 'assets/audio/heroica.mp3', name: 'El ascenso del mortal' },
      menu: { url: 'assets/audio/menu.mp3', name: 'Tema del título' },
      reinos: { url: 'assets/audio/reinos.mp3', name: 'Los reinos' },
      camp: { url: 'assets/audio/camp.mp3', name: 'Junto a la hoguera' },
      jefe: { url: 'assets/audio/jefe.mp3', name: 'Contra un jefe' },
      infierno: { url: 'assets/audio/infierno.mp3', name: 'El Infierno' },
      vacio: { url: 'assets/audio/vacio.mp3', name: 'El Vacío' },
    };
    const SFX = ['select', 'confirm', 'swing', 'page'];
    const KEY = 'eryndor-sound';
    const VOL_KEY = 'eryndor-volume';

    let ctx = null, master = null, sfxBus = null;
    const buffers = {};
    let current = null;          // { id, src, gain }
    let wanted = 'heroica';
    let on = false;
    const ui = $('[data-sound]');
    const btn = $('[data-sound-toggle]');
    const label = $('[data-sound-label]');
    const vol = $('[data-sound-volume]');
    vol.value = store.get(VOL_KEY) || vol.value;

    async function load(url) {
      if (buffers[url]) return buffers[url];
      const res = await fetch(url);
      const data = await res.arrayBuffer();
      buffers[url] = await ctx.decodeAudioData(data);
      return buffers[url];
    }

    function ensureCtx() {
      if (ctx) return;
      const AC = window.AudioContext || window.webkitAudioContext;
      if (!AC) return;
      ctx = new AC();
      master = ctx.createGain();
      master.gain.value = (vol.value / 100) * 0.8;
      master.connect(ctx.destination);
      sfxBus = ctx.createGain();
      sfxBus.gain.value = 0.55;
      sfxBus.connect(master);
      SFX.forEach((n) => load(`assets/audio/sfx-${n}.mp3`).catch(() => {}));
    }

    async function play(id) {
      wanted = id;
      if (!on || !ctx || (current && current.id === id)) return;
      let buf;
      try { buf = await load(TRACKS[id].url); } catch { return; }
      if (!on || wanted !== id || (current && current.id === id)) return;
      const src = ctx.createBufferSource();
      src.buffer = buf;
      src.loop = true;
      const gain = ctx.createGain();
      gain.gain.value = 0;
      src.connect(gain).connect(master);
      src.start();
      const t = ctx.currentTime;
      gain.gain.linearRampToValueAtTime(1, t + 1.4);
      if (current) {
        const old = current;
        old.gain.gain.cancelScheduledValues(t);
        old.gain.gain.setValueAtTime(old.gain.gain.value, t);
        old.gain.gain.linearRampToValueAtTime(0, t + 1.4);
        old.src.stop(t + 1.5);
      }
      current = { id, src, gain };
    }

    function sfx(name, volume = 1) {
      if (!on || !ctx) return;
      const buf = buffers[`assets/audio/sfx-${name}.mp3`];
      if (!buf) return;
      const src = ctx.createBufferSource();
      const g = ctx.createGain();
      g.gain.value = volume;
      src.buffer = buf;
      src.playbackRate.value = 0.94 + Math.random() * 0.12;
      src.connect(g).connect(sfxBus);
      src.start();
    }

    function render() {
      ui.classList.toggle('is-on', on);
      btn.setAttribute('aria-pressed', String(on));
      label.textContent = on ? 'Música' : 'Activar música';
    }

    async function enable(announce = true) {
      ensureCtx();
      if (!ctx) return;
      if (ctx.state === 'suspended') await ctx.resume();
      on = true;
      ui.classList.remove('is-hint');
      store.set(KEY, 'on');
      render();
      await play(wanted);
      if (announce) toast(`♪ ${TRACKS[wanted].name}`);
    }

    function disable() {
      on = false;
      store.set(KEY, 'off');
      if (current && ctx) {
        const t = ctx.currentTime;
        current.gain.gain.setValueAtTime(current.gain.gain.value, t);
        current.gain.gain.linearRampToValueAtTime(0, t + 0.4);
        current.src.stop(t + 0.5);
        current = null;
      }
      render();
    }

    btn.addEventListener('click', () => (on ? disable() : enable()));
    vol.addEventListener('input', () => {
      store.set(VOL_KEY, vol.value);
      if (master) master.gain.setTargetAtTime((vol.value / 100) * 0.8, ctx.currentTime, 0.05);
    });
    document.addEventListener('visibilitychange', () => {
      if (!ctx) return;
      if (document.hidden) ctx.suspend(); else if (on) ctx.resume();
    });

    // preferencia: si ya la activó, vuelve a sonar en el primer gesto; si nunca eligió, se le invita
    const pref = store.get(KEY);
    if (pref === 'on') {
      const start = () => { enable(false); };
      ['pointerdown', 'keydown'].forEach((ev) => window.addEventListener(ev, start, { once: true, capture: true }));
    } else if (pref !== 'off') {
      ui.classList.add('is-hint');
    }
    render();

    // la música sigue a la sección que ocupa el centro de la pantalla
    const sections = $$('[data-music]');
    let raf = 0;
    function pick() {
      raf = 0;
      const mid = window.innerHeight / 2;
      for (const s of sections) {
        const r = s.getBoundingClientRect();
        if (r.top <= mid && r.bottom >= mid) { play(s.dataset.music); return; }
      }
    }
    window.addEventListener('scroll', () => { if (!raf) raf = requestAnimationFrame(pick); }, { passive: true });
    pick();

    /** Un sonido suelto que se descarga la primera vez que se pide. */
    async function once(url, volume = 1) {
      if (!on || !ctx) return; let buf; try { buf = await load(url); } catch { return; } if (!on) return;
      const src = ctx.createBufferSource(), g = ctx.createGain(); g.gain.value = volume; src.buffer = buf; src.connect(g).connect(sfxBus); src.start();
    }
    return { sfx, once, get on() { return on; } };
  })();

  // ================================================================ barra
  const bar = $('[data-bar]'), toggle = $('.bar__toggle'), links = $$('.bar__links a'), cover = $('.cover');
  const setMenu = (open) => { bar.classList.toggle('is-open', open); toggle.setAttribute('aria-expanded', String(open)); };
  toggle.addEventListener('click', () => setMenu(!bar.classList.contains('is-open')));
  links.forEach((a) => a.addEventListener('click', () => setMenu(false)));
  document.addEventListener('keydown', (e) => { if (e.key === 'Escape' && bar.classList.contains('is-open')) { setMenu(false); toggle.focus(); } });
  let onCover = true;
  new IntersectionObserver(([e]) => { onCover = e.isIntersecting; bar.classList.toggle('is-on', !onCover); if (onCover) setMenu(false); }, { rootMargin: '-90px 0px 0px' }).observe(cover);
  const here = new IntersectionObserver((es) => es.forEach((e) => {
    if (e.isIntersecting) links.forEach((a) => a.classList.toggle('is-here', a.getAttribute('href') === `#${e.target.id}`));
  }), { rootMargin: '-45% 0px -50%' });
  $$('main > section[id]').forEach((s) => here.observe(s));
  document.addEventListener('click', (e) => { if (e.target.closest('a, summary')) Sound.sfx('confirm', 0.25); });

  // con la sesión abierta (la guarda la página de cuenta), «Iniciar sesión» pasa a «Mi cuenta»
  try {
    const ses = JSON.parse(localStorage.getItem('eryndor_session') || 'null');
    if (ses && ses.refresh) $$('[data-account-link]').forEach((a) => { a.textContent = 'Mi cuenta'; a.href = 'perfil.html'; });
  } catch { /* sin almacenamiento: se queda como está */ }

  // ================================================================ el menú de la portada, como en el juego
  const items = $$('[data-menu] a');
  let item = 0;
  const pickItem = (i, sound) => { item = (i + items.length) % items.length; items.forEach((a, k) => a.classList.toggle('is-on', k === item)); if (sound) Sound.sfx('select', 0.5); };
  items.forEach((a, i) => { a.addEventListener('pointerenter', () => { if (i !== item) pickItem(i, true); }); a.addEventListener('focus', () => pickItem(i, false)); });
  $('[data-menu]').addEventListener('keydown', (e) => {
    const d = e.key === 'ArrowDown' ? 1 : e.key === 'ArrowUp' ? -1 : 0;
    if (d) { e.preventDefault(); pickItem(item + d, true); items[item].focus(); }
  });
  // sin foco en ningún sitio, las flechas mueven el menú si la portada está entera en pantalla, igual que en el juego
  document.addEventListener('keydown', (e) => {
    if (document.activeElement !== document.body || window.scrollY > 4 || e.ctrlKey || e.metaKey || e.altKey) return;
    if (e.key === 'ArrowDown' || e.key === 'ArrowUp') { e.preventDefault(); pickItem(item + (e.key === 'ArrowDown' ? 1 : -1), true); }
    else if (e.key === 'Enter') { e.preventDefault(); items[item].click(); }
  });

  // ================================================================ pestañas (reinos, héroes y jefes se manejan igual)
  function tabs(buttons, show) {
    const go = (i, focus, sound) => {
      const n = (i + buttons.length) % buttons.length;
      buttons.forEach((b, k) => { b.setAttribute('aria-selected', String(k === n)); b.tabIndex = k === n ? 0 : -1; });
      if (focus) buttons[n].focus();
      if (sound) Sound.sfx('select', 0.5);
      show(n);
    };
    buttons.forEach((b, i) => {
      b.addEventListener('click', () => go(i, false, true));
      b.addEventListener('keydown', (e) => {
        const d = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1 }[e.key];
        if (d) { e.preventDefault(); go(i + d, true, true); }
      });
    });
    go(0);
    return go;
  }
  const realms = $$('.realm');
  tabs($$('.flag'), (n) => realms.forEach((r, k) => { r.hidden = k !== n; }));

  // ================================================================ mapa: acercarse a cada lugar
  const view = $('[data-map]'), paper = $('.atlas__paper', view), pins = $$('.pin', view), places = $$('[data-goto]');
  pins.forEach((p) => { p.style.left = `${p.dataset.x}%`; p.style.top = `${p.dataset.y}%`; });
  let place = -1;
  function look(i) {
    place = i;
    [pins, places].forEach((l) => l.forEach((b, k) => { if (k === i) b.setAttribute('aria-current', 'true'); else b.removeAttribute('aria-current'); }));
    const w = paper.offsetWidth, h = paper.offsetHeight, W = view.clientWidth, H = view.clientHeight, left = (W - w) / 2;
    if (i < 0) { paper.style.transform = ''; paper.style.setProperty('--zoom', 1); return; }
    const z = Math.max(2.6, W / w), p = pins[i], keep = (v, lo, hi) => Math.min(hi, Math.max(lo, v));
    const x = keep(W / 2 - p.dataset.x / 100 * w * z, W - w * z, 0) - left, y = keep(H / 2 - p.dataset.y / 100 * h * z, H - h * z, 0);
    paper.style.setProperty('--zoom', z); paper.style.transform = `translate(${x}px, ${y}px) scale(${z})`;
  }
  const visit = (i) => { look(i === place ? -1 : i); Sound.sfx('page', 0.6); };
  pins.forEach((p, i) => p.addEventListener('click', () => visit(i)));
  places.forEach((p, i) => p.addEventListener('click', () => visit(i)));
  $('[data-map-all]').addEventListener('click', () => visit(-1));
  new ResizeObserver(() => look(place)).observe(view);

  // ================================================================ sprites: tiras de fotogramas, todas con el mismo reloj y solo las que se ven
  const live = new Set();
  const inView = new IntersectionObserver((es) => es.forEach((e) => { const s = e.target.sprite; if (e.isIntersecting) live.add(s); else live.delete(s); }), { rootMargin: '80px' });
  function sprite(el) {
    let n = 1, fps = 8, f = 0, acc = 0, loop = true, end = null, w = 0;
    const s = {
      step: null,
      /** row y rows: la hoja tiene un movimiento por fila; sheet: fotogramas de ancho que tiene la hoja. */
      play(url, frames, width, height, speed, once, row = 0, rows = 1, sheet = frames) {
        n = frames; fps = speed; f = 0; acc = 0; w = width; loop = !once; end = once || null;
        el.style.backgroundImage = `url("${url}")`; el.style.backgroundSize = `${w * sheet}px ${height * rows}px`; el.style.backgroundPosition = `0px ${-row * height}px`;
      },
      tick(dt) {
        if (s.step) s.step(dt);
        if (reduceMotion && loop) return;
        acc += dt;
        while (acc >= 1 / fps) {
          acc -= 1 / fps; f++;
          if (f >= n) { if (loop) f = 0; else { f = n - 1; const cb = end; end = null; if (cb) cb(); break; } }
        }
        el.style.backgroundPositionX = `${-f * w}px`;
      },
    };
    el.sprite = s; inView.observe(el);
    return s;
  }
  let last = 0;
  requestAnimationFrame(function clock(t) { const dt = Math.min(0.1, (t - last) / 1000); last = t; live.forEach((s) => s.tick(dt)); requestAnimationFrame(clock); });
  const json = (u) => fetch(u).then((r) => { if (!r.ok) throw new Error(u); return r.json(); });

  // ================================================================ héroes (KnightClass.cs y SkillDB.cs)
  const STATS = ['Fuerza', 'Vitalidad', 'Agilidad', 'Destreza', 'Defensa'];
  const HEROES = [
    { id: 'knight', name: 'Caballero', kit: 'Espada larga y cota de malla', stats: [3, 4, 3, 3, 3], perk: 'Versátil: 6 puntos por nivel en vez de 5', desc: 'Soldado del rey. Equilibrado en todo.', say: '¡Por el reino!' },
    { id: 'royal', name: 'Caballero Real', kit: 'Espada de caballero y armadura de placas', stats: [4, 4, 2, 2, 5], perk: 'Baluarte: recibe 1 de daño menos', desc: 'Espada y escudo de la guardia real.', say: '¡Firmes, guardia!' },
    { id: 'crusader', name: 'Cruzado', kit: 'Lanza y armadura bendita', stats: [3, 5, 2, 3, 4], perk: 'Sagrado: sus golpes castigan a los demonios', desc: 'Lanza bendita y fe inquebrantable.', say: '¡La luz me guía!' },
    { id: 'dark', name: 'Guerrero del Hacha', kit: 'Hacha y cuero', stats: [6, 4, 2, 2, 3], perk: 'Sed de sangre: cada enemigo te cura', desc: 'Casco de cuernos, hacha y muy poca paciencia. Vive al límite.', say: '¡Más sangre!' },
    { id: 'merc', name: 'Mercenario', kit: 'Espada corta y cuero', stats: [4, 3, 4, 3, 2], perk: 'Codicia: 50 % más de monedas', desc: 'Capucha roja y espada de alquiler. Cepos, dagas y golpes sucios.', say: '¿Cuánto pagan?' },
    { id: 'mage', name: 'Mago', kit: 'Bastón de roble y túnica', stats: [2, 3, 3, 6, 2], perk: 'Arcano: sus saetas hacen 1 de daño más', desc: 'Archimago de sombrero azul. Rayos en cadena, hielo y meteoros.', say: '¡Apartaos!' },
    { id: 'maga', book: 'maga', kin: 'mage', name: 'Maga', kit: 'Bastón de roble y túnica', stats: [2, 3, 3, 6, 2], perk: 'Arcana: sus saetas hacen 1 de daño más', desc: 'La otra cara del Mago, con brujería propia: estrellas fugaces y mariposas que persiguen.', say: '¡Mirad qué bonito!' },
    { id: 'blade', name: 'Espadachina', kit: 'Estoque y cuero', stats: [3, 3, 6, 4, 2], perk: 'Filo certero: 10 % más de crítico', desc: 'Veloz y precisa con el estoque.', say: '¡En guardia!' },
    { id: 'paladin', name: 'Sacerdotisa', kit: 'Maza sagrada, armadura bendita y 3 pociones', stats: [2, 6, 3, 3, 4], perk: 'Fe: pociones un 50 % mejores y vida que vuelve sola', desc: 'Sanadora de Aurelith. Resiste lo que sea.', say: '¡Que la fe te cure!' },
    { id: 'ranger', name: 'Arquera', kit: 'Arco largo, daga y 30 flechas', stats: [2, 3, 5, 6, 2], perk: 'Ojo de halcón: sus flechas atraviesan', desc: 'Combos con el arco de lejos y con la cuchilla de cerca.', say: '¡Ni lo verás venir!' },
    { id: 'samurai', name: 'Samurái', kit: 'Katana y cuero', stats: [5, 3, 5, 3, 2], perk: 'Bushido: 2 de daño más con katana', desc: 'Katana recta, arco propio y la calma de quien solo golpea una vez.', say: '¡Por el honor!' },
  ];
  const node = (tag, text, cls) => { const e = document.createElement(tag); if (text) e.textContent = text; if (cls) e.className = cls; return e; };
  const FPS = { idle: 6, walk: 10, a: 13, b: 14, c: 15, d: 19, hurt: 14, death: 9 }, CHAIN = ['a', 'b', 'c', 'd'];
  const art = (id) => `assets/img/combos/${id}.webp?v=35`;

  /** Un combo: cada pulsación encadena el golpe siguiente; si se deja pasar un momento, vuelve al primero. */
  function chain(play, moves, opt = {}) {
    let step = 0, busy = false, queue = 0, timer = 0, run = 0;
    const next = () => {
      const mine = run, move = moves()[step % moves().length], n = step + 1; busy = true; clearTimeout(timer); if (opt.hit) opt.hit(move, n); step = n % moves().length;
      play(move, FPS[move], () => { if (mine !== run) return; busy = false; if (queue > 0) { queue--; next(); return; } play('idle', FPS.idle); if (opt.rest) opt.rest(); timer = setTimeout(() => { step = 0; if (opt.end) opt.end(); }, 900); });
    };
    return { hit() { if (busy) queue = Math.min(queue + 1, 3); else next(); }, full() { if (!busy) { step = 0; queue = moves().length - 1; next(); } }, reset() { run++; busy = false; queue = 0; step = 0; clearTimeout(timer); if (opt.end) opt.end(); }, get busy() { return busy; } };
  }
  const pop = (el, text) => { el.textContent = text; el.classList.remove('is-on'); void el.offsetWidth; if (text) el.classList.add('is-on'); };
  const TURN = { yaw: 0, drag: false };
  /** Girar arrastrando, sin que el arrastre cuente como golpe. */
  function spin(el, turn) { let x = 0, far = 0, down = false; el.addEventListener('pointerdown', (e) => { down = true; x = e.clientX; far = 0; }); window.addEventListener('pointermove', (e) => { if (!down) return; const d = e.clientX - x; x = e.clientX; far += Math.abs(d); if (far > 8) turn.yaw += d * .012; }); window.addEventListener('pointerup', () => { down = false; setTimeout(() => { far = 0; }, 0); }); el.addEventListener('click', (e) => { if (far > 8) { e.stopImmediatePropagation(); e.preventDefault(); } }, true); }
  const col = (h) => Vox.rgb(parseInt(h.slice(1), 16)), unit = (h) => col(h).map((v) => v / 255);
  // ---------------------------------------------------------------- lo que vive en el mar
  const SEA = [['Kraken', 'mar-kraken', 'El Kraken abraza el galeón', 'Tres tentáculos caen sobre la cubierta. Córtalos y tendrás la cabeza a tiro.'], ['Leviatán', 'mar-leviatan', 'El Leviatán muerde la proa', 'Asoma por un costado, abre la boca y muerde. Espera a que falle y contesta.'], ['Tiburones de hueso', 'mar-tiburon', 'Un tiburón de hueso salta la borda', 'Rodean el casco y saltan a la cubierta. Al caer se quedan un momento sin agua: es el tuyo.'], ['Medusas de luto', 'mar-medusa', 'Medusas de luto sobre las velas', 'Bajan flotando entre las velas y descargan sobre la madera. Mira el círculo rojo y apártate.'], ['Ahogados', 'mar-ahogado', 'Los ahogados suben al barco', 'Fueron la tripulación de otro barco. Suben de cuatro en cuatro y no hablan.']];
  const seaPic = $('[data-sea-pic]');
  if (seaPic) tabs(SEA.map(([name]) => { const b = node('button', name); b.type = 'button'; b.setAttribute('role', 'tab'); $('[data-sea-tabs]').append(b); return b; }), (i) => {
    const [, pic, cap, text] = SEA[i], img = $('img', seaPic); seaPic.dataset.full = img.src = `assets/img/capturas/${pic}.webp`; img.alt = $('.shot__cap', seaPic).textContent = cap; $('[data-sea-text]').textContent = text;
  });

  let hero = HEROES[0];

  Promise.all([json('assets/data/combos.json'), json('assets/data/skills.json').catch(() => ({})), json('assets/data/libros.json').catch(() => ({}))]).then(([meta, skills, books]) => {
    const act = (s, id, move, k, fps, once) => { const f = meta[id], m = f.m[move]; s.play(art(id), m[1], f.w * k, f.h * k, fps, once, m[0], f.r, f.n); };
    /** Coloca la hoja de alguien con los pies en el punto (x, y) de su hueco. */
    const stand = (el, id, k, x, y) => { const f = meta[id]; Object.assign(el.style, { position: 'absolute', width: `${f.w * k}px`, height: `${f.h * k}px`, left: `${x - f.cx * k}px`, top: `${y - f.pies * k}px` }); };

    // -------------------------------------------------------------- el héroe elegido, en 3D
    const stageBtn = $('[data-hero-attack]'), flatEl = $('[data-hero-sprite]'), flat = sprite(flatEl), count = $('[data-hero-combo]'), roster = $('[data-hero-roster]'), turn = { yaw: -.45 };
    let actor = null, stage3 = null, wish = '';
    const playHero = (move, fps, then) => { if (actor) actor.go(move, fps, then); else if (stage3) { if (then) setTimeout(then, 300); } else act(flat, hero.id, move, 6, fps, then); };
    const combo = chain(playHero, () => CHAIN.filter((k) => meta[hero.id].m[k]), { hit: (m, n) => { pop(count, n > 1 ? `x${n}` : ''); Sound.sfx('swing', .6 + n * .1); }, end: () => pop(count, '') });
    stageBtn.addEventListener('click', () => combo.hit()); $('[data-hero-full]').addEventListener('click', () => { combo.full(); });
    async function cast() {
      const id = hero.id; wish = id; if (!stage3) { flatEl.hidden = false; stand(flatEl, id, 6, stageBtn.clientWidth / 2, stageBtn.clientHeight * .74); act(flat, id, 'idle', 6, FPS.idle); return; }
      try { const a = await Vox.Actor.load(stage3, id, 3); if (wish === id) { actor = a; a.go('idle', FPS.idle); } } catch { /* se queda el anterior */ }
    }
    if (window.Vox && Vox.ok) {
      const cv = $('[data-hero-3d]');
      new IntersectionObserver((es, ob) => {
        if (!es.some((e) => e.isIntersecting)) return; ob.disconnect();
        try { stage3 = new Vox.Stage(cv); } catch { return; }
        flatEl.hidden = true; const base = new Vox.Boxes(), dust = new Vox.Boxes(); let t = 0;
        for (let x = -15; x <= 15; x++) for (let z = -15; z <= 15; z++) { const e = Math.hypot(x, z); if (e < 15.4) base.add(x, -2, z, 1, 2, 1, e > 13.6 ? [201, 143, 62] : (Math.floor(x / 3) + Math.floor(z / 3)) & 1 ? [86, 66, 104] : [102, 80, 122]); if (e < 17.4) base.add(x, -4, z, 1, 2, 1, [52, 38, 66]); }
        for (let i = 0; i < 6; i++) { const a = i / 6 * 6.283; base.add(Math.cos(a) * 15.4, -2, Math.sin(a) * 15.4, 1.6, 4, 1.6, [70, 52, 84]); base.add(Math.cos(a) * 15.4, 2, Math.sin(a) * 15.4, 1, 1.4, 1, [255, 170, 70], { glow: 1, kind: 3, phase: i * 40 }); }
        for (let i = 0; i < 26; i++) dust.add(Math.random() * 60 - 30, -8, Math.random() * 40 - 34, .4, .4, .4, [255, 170, 90], { glow: 1, kind: 7, phase: Math.random() * 255, amp: Math.random() * 60 });
        const floor = stage3.mesh(base), motes = stage3.mesh(dust), env = { top: unit('#2a1838'), bot: unit('#5b2843'), fog: unit('#3a1c40'), fogd: [90, 220], sun: [.5, .62, .6], sunc: [.9, .82, .72], amb: [.62, .56, .7], stars: .5, core: [0, 0, 0], halo: unit('#ff5b34'), orb: [.5, .72, .1, .55] };
        spin(stageBtn, turn);
        Vox.loop(stageBtn, stage3, (dt) => { if (!reduceMotion) t += dt; const yaw = turn.yaw + (reduceMotion ? 0 : Math.sin(t * .5) * .35), m = [Math.sin(-yaw) * 92, 36, Math.cos(yaw) * 92]; if (actor) actor.tick(dt); stage3.draw(env, { eye: m, at: [0, 8, 0], fov: .6 }, [{ mesh: floor }, { mesh: motes }, { mesh: actor && actor.mesh }], t); });
        cast();
      }, { rootMargin: '1200px 0px' }).observe(stageBtn);
    }

    const dl = $('[data-hero-stats]');
    STATS.forEach((n) => { const row = node('div'), dd = node('dd'); for (let i = 0; i < 6; i++) dd.append(node('i')); row.append(node('dt', n), dd); dl.append(row); });
    tabs(HEROES.map((h) => {
      const b = node('button'), box = node('i'), face = node('u'), f = meta[h.id]; b.type = 'button'; b.setAttribute('role', 'tab'); b.setAttribute('aria-controls', 'hero-panel');
      box.append(face); b.append(box, node('span', h.name)); roster.append(b); stand(face, h.id, 3, 39, 70); face.style.background = `url("${art(h.id)}") 0 0 / ${f.w * f.n * 3}px ${f.h * f.r * 3}px no-repeat`; return b;
    }), (i) => {
      hero = HEROES[i]; combo.reset();
      for (const [k, v] of [['name', hero.name], ['desc', hero.desc], ['weapon', hero.kit], ['perk', hero.perk]]) $(`[data-hero-${k}]`).textContent = v;
      [...dl.children].forEach((row, k) => { [...$('dd', row).children].forEach((p, n) => p.classList.toggle('on', n < hero.stats[k])); $('dd', row).setAttribute('aria-label', `${hero.stats[k]} de 6`); $('dd', row).setAttribute('role', 'img'); });
      const sk = skills[hero.kin || hero.id] || { actives: [], passives: [] };
      $('[data-hero-skills]').replaceChildren(...sk.actives.map((a) => { const li = node('li'); li.append(node('b', a.name), node('span', a.desc)); return li; }));
      $('[data-hero-passives]').textContent = sk.passives.length ? `Pasivas: ${sk.passives.join(', ')}.` : '';
      const book = books[hero.id] || []; $('[data-hero-book]').hidden = !book.length; $('[data-hero-book] ul').replaceChildren(...book.map(([name, what, , tone]) => { const li = node('li', name); li.title = what; li.style.setProperty('--t', tone); return li; }));
      cast(); document.dispatchEvent(new CustomEvent('heroe'));
    });

    // -------------------------------------------------------------- la compañía en marcha: cada quien hace su combo entero
    const road = $('[data-march]');
    HEROES.forEach((h, i) => {
      const el = node('button', '', 'walker'), pic = node('i'), bubble = node('span', h.say); el.type = 'button'; el.setAttribute('aria-label', `${h.name}: hacer su combo`); el.append(pic, bubble); road.append(el); stand(pic, h.id, 3, 60, 150);
      const s = sprite(pic), speed = 30 + (i % 4) * 7; let x = (i + 0.15) * road.clientWidth / HEROES.length;
      const put = () => { el.style.transform = `translateX(${Math.round(x)}px)`; }, walk = () => act(s, h.id, reduceMotion ? 'idle' : 'walk', 3, FPS.walk);
      const c = chain((m, fps, then) => (m === 'idle' ? walk() : act(s, h.id, m, 3, fps, then)), () => ['a', 'b', 'c'].filter((k) => meta[h.id].m[k]), { hit: () => Sound.sfx('swing', .5) });
      el.addEventListener('click', () => { if (c.busy) return; c.full(); el.classList.remove('is-talking'); void el.offsetWidth; el.classList.add('is-talking'); });
      s.step = (dt) => { if (c.busy || reduceMotion) return; x += speed * dt; if (x > road.clientWidth + 10) x = -150; put(); };
      inView.unobserve(pic); (road.walkers = road.walkers || []).push(s); put(); walk();
    });
    new IntersectionObserver(([e]) => road.walkers.forEach((s) => (e.isIntersecting ? live.add(s) : live.delete(s)))).observe(road);

    $$('[data-creator]').forEach((el) => { const id = el.dataset.creator, box = el.parentElement; stand(el, id, 5, box.clientWidth / 2, box.clientHeight * .9); act(sprite(el), id, 'idle', 5, FPS.idle); });
  }).catch((e) => { console.error(e); });

  // ================================================================ jefes, Diablo y señores del Vacío
  const BOSSES = [
    { id: 'invocador', name: 'El Invocador', lair: 'Catacumba de los Condenados, en Noxheim', color: '#b98cf5', text: 'Un mago de hueso cinco veces más alto que tú. Mientras le quede un siervo en pie, no le haces nada.', tip: 'Cuando caen todos, el escudo de almas estalla y queda de rodillas con el corazón al aire.',
      phases: ['Calaveras Errantes y Páginas Prohibidas', 'Anillo de Almas: busca el hueco', 'Réquiem: se apaga la luz, quédate junto a la vela'] },
    { id: 'gorgrak', name: 'Gorgrak el Caudillo', lair: 'Fosos de Guerra Orcos, en el desierto', color: '#f08a45', text: 'Lanza el hacha y el hacha vuelve. Salta, parte el suelo y embiste como si le debieras dinero.', tip: 'Esquiva la embestida y se queda sin aliento. Derriba su estandarte: mientras siga en pie, recibe la mitad de daño.',
      phases: ['El hacha que vuelve a su mano', 'Planta su estandarte de guerra', 'Gira como un torbellino'] },
    { id: 'coloso', name: 'Coloso de Escarcha', lair: 'Cripta de Escarcha', color: '#77cdf2', text: 'Púas que corren hacia ti, una prisión de hielo y avalanchas que dejan bloques por el suelo.', tip: 'No rompas los bloques. Cuando llega la ventisca, solo te salva esconderte detrás de uno.',
      phases: ['Púas de hielo y prisiones', 'Avalancha: guarda los bloques', 'Ventisca: escóndete'] },
    { id: 'madre', name: 'La Madre de Sangre', lair: 'Cripta Carmesí, en Noxheim', color: '#f2546a', text: 'La jefa de los monstruos de sangre. Escupe en anillos y llena la sala de cosas que también escupen.', tip: 'Entre anillo y anillo siempre hay un hueco. Acaba primero con sus crías.',
      phases: ['Anillos de sangre', 'Llama a sus crías', 'Espirales por toda la sala'] },
  ];
  json('assets/data/combos.json').then((meta) => {
    /** Una criatura en 2D: los pies en el centro de su hueco y al mayor tamaño que quepa. Cada pulsación es un ataque distinto. */
    function creature(el, box, fit) {
      const s = sprite(el); let id = '', k = 1;
      const pose = (move, fps, once) => { const f = meta[id], m = f && f.m[move]; if (m) s.play(art(id), m[1], f.w * k, f.h * k, fps, once, m[0], f.r, f.n); };
      const c = chain(pose, () => CHAIN);
      const api = { set(next) { id = next; const f = meta[id]; if (!f) return; k = Math.min(box.clientHeight * fit / f.alto, box.clientWidth * 1.25 / f.w); if (k >= 2) k = Math.floor(k * 2) / 2; el.style.width = `${f.w * k}px`; el.style.height = `${f.h * k}px`; el.style.marginLeft = `${-f.cx * k}px`; el.style.marginBottom = `${-(f.h - f.pies) * k}px`; c.reset(); pose('idle', FPS.idle); }, hit: c.hit };
      let w = box.clientWidth; new ResizeObserver(() => { if (box.clientWidth !== w) { w = box.clientWidth; if (id) api.set(id); } }).observe(box);
      return api;
    }
    $$('[data-foe]').forEach((b) => { const c = creature($('.foe', b), b, 0.86); c.set(b.dataset.foe); b.addEventListener('click', () => { c.hit(); Sound.sfx('swing', 0.7); }); });

    // -------------------------------------------------------------- la arena: tu héroe contra el jefe
    const pit = $('.pit'), foe = $('[data-boss-hit]'), foeEl = $('.foe', foe), line = $('[data-boss-bar]'), phase = $('[data-boss-phase]'), count = $('[data-boss-combo]');
    let boss = BOSSES[0], hp = 1, timer = 0, c2 = null, st = null, me = null, him = null, hits = 0, shake = 0, lunge = 0, wishB = '', wishH = '', floor = null, angry = false;
    const draw = () => { line.style.width = `${hp * 100}%`; phase.textContent = hp > 0 ? `Fase ${hp > 0.6 ? 1 : hp > 0.3 ? 2 : 3}. ${boss.phases[hp > 0.6 ? 0 : hp > 0.3 ? 1 : 2]}` : 'Ha caído. Su alma es tuya.'; };
    const DMG = { a: .05, b: .06, c: .075, d: .14 };
    function number(v, bad) { const n = node('span', v, bad ? 'num num--bad' : 'num'); n.style.left = `${(bad ? 24 : 52) + Math.random() * 14}%`; n.style.top = `${34 + Math.random() * 20}%`; foe.append(n); setTimeout(() => n.remove(), 900); }
    function answer() {                                             // el jefe contesta, cada vez con un ataque
      if (!him || angry || hp <= 0) return; angry = true; const m = CHAIN[Math.floor(Math.random() * 4)];
      him.go(m, 11, () => { him.go('idle', FPS.idle); angry = false; }); setTimeout(() => { if (hp > 0) { lunge = -1; number(`-${9 + Math.floor(Math.random() * 14)}`, true); shake = .5; } }, him.secs * 550);
    }
    function wound(move, n) {
      if (hp <= 0) return; const d = DMG[move] || .06; lunge = 1; Sound.sfx('swing', .6 + n * .1); pop(count, n > 1 ? `Combo x${n}` : '');
      setTimeout(() => { if (hp <= 0) return; hp = Math.max(0, hp - d); if (hp < .02) hp = 0; draw(); number(Math.round(d * 2400 + Math.random() * 30)); shake = move === 'd' ? 1 : .45; foe.classList.add('is-hit'); setTimeout(() => foe.classList.remove('is-hit'), 90);
        if (hp === 0) { if (him) { him.hold = true; him.go('death', FPS.death); } timer = setTimeout(() => go(BOSSES.indexOf(boss)), 3000); } else if (++hits % 4 === 0) answer(); else if (him && !angry) him.go('hurt', FPS.hurt, () => him.go('idle', FPS.idle)); }, 190);
    }
    const fight = chain((m, fps, then) => { if (me) me.go(m, fps, then); else if (then) setTimeout(then, 330); }, () => CHAIN.filter((k) => meta[hero.id].m[k]), { hit: wound, end: () => pop(count, '') });
    async function enter() {
      if (!st) return; const b = boss, h = hero; wishB = b.id; wishH = h.id;
      Vox.Actor.load(st, h.id, 3).then((a) => { if (wishH === h.id) { me = a; a.go('idle', FPS.idle); } }).catch(() => {});
      Vox.Actor.load(st, b.id, 9).then((a) => { if (wishB === b.id) { him = a; a.hold = false; a.go('idle', FPS.idle); } }).catch(() => {});
      const f = new Vox.Boxes(), tone = col(b.color); for (let x = -26; x <= 26; x++) for (let z = -12; z <= 12; z++) { const e = Math.hypot(x / 2.1, z); if (e > 12.6) continue; const rim = e > 11.4, r = Math.abs(e - 7) < .5; f.add(x * 6, -6, z * 6, 6, 6, 6, rim ? tone.map((v) => v * .55) : r ? tone.map((v) => v * .8) : [38 + ((x + z) & 1) * 9, 26 + ((x + z) & 1) * 7, 46 + ((x + z) & 1) * 10], r ? { glow: .7 } : undefined); }
      for (let i = 0; i < 8; i++) { const x = (i - 3.5) * 40, z = -66 + Math.abs(i - 3.5) * 9; for (let k = 0; k < 9 - (i * 5) % 4; k++) f.add(x, k * 12, z, 14 - (k % 2) * 2, 12, 14 - (k % 2) * 2, k % 2 ? [54, 40, 62] : [64, 48, 74]); if (i % 2) f.add(x, 0, z + 24, 6, 14, 6, [58, 42, 48]), f.add(x, 14, z + 24, 8, 12, 8, tone, { glow: 1, kind: 3, phase: i * 50 }); }
      for (let i = 0; i < 40; i++) f.add(Math.random() * 300 - 150, Math.random() * 40, Math.random() * 120 - 70, 1.6, 1.6, 1.6, tone, { glow: 1, kind: 7, phase: Math.random() * 255, amp: Math.random() * 60 }); floor = st.mesh(f);
    }
    const go = tabs(BOSSES.map((b) => { const t = node('button', b.name); t.type = 'button'; t.setAttribute('role', 'tab'); t.setAttribute('aria-controls', 'boss-panel'); t.style.setProperty('--b', b.color); $('[data-boss-tabs]').append(t); return t; }), (i) => {
      boss = BOSSES[i]; hp = 1; hits = 0; angry = false; clearTimeout(timer); fight.reset(); pit.style.setProperty('--b', boss.color);
      for (const k of ['name', 'lair', 'text', 'tip']) $(`[data-boss-${k}]`).textContent = boss[k];
      if (st) enter(); else { c2 = c2 || creature(foeEl, foe, 0.68); c2.set(boss.id); } draw();
    });
    foe.addEventListener('click', () => { if (hp <= 0) return; if (!st) c2.hit(); fight.hit(); });
    document.addEventListener('heroe', () => { fight.reset(); enter(); });
    if (window.Vox && Vox.ok) new IntersectionObserver((es, ob) => {
      if (!es.some((e) => e.isIntersecting)) return; ob.disconnect(); try { st = new Vox.Stage($('[data-pit-3d]')); } catch { return; } foeEl.hidden = true; enter(); let t = 0, sh = 0, lu = 0; const turn = { yaw: 0 }; spin(foe, turn);
      Vox.loop(foe, st, (dt) => {
        if (!reduceMotion) t += dt; if (me) me.tick(dt); if (him) him.tick(dt); shake *= .86; lunge *= .9; sh = shake; lu += (lunge - lu) * .35; const tone = unit(boss.color), f = meta[boss.id], g = Math.min(f.ancho, 130) / 2, tall = foe.clientWidth / foe.clientHeight;
        const env = { top: [.03, .015, .04], bot: tone.map((v) => v * .28 + .02), fog: tone.map((v) => v * .12 + .02), fogd: [330, 720], sun: [-.42, .66, .62], sunc: [.95, .86, .8], amb: [.56, .5, .6], stars: 0, core: [0, 0, 0], halo: tone, orb: [.62, .72, .14, .45] };
        const yaw = turn.yaw + (reduceMotion ? 0 : Math.sin(t * .35) * .22), dist = (f.alto * 1.15 + 190) * Math.max(1, 1.25 / tall), at = [-g * .35 + (Math.random() - .5) * sh * 9, f.alto * .46 + 6 + (Math.random() - .5) * sh * 9, 0];
        st.draw(env, { eye: [at[0] - Math.sin(yaw) * dist, at[1] + 46, Math.cos(yaw) * dist], at, fov: .62 }, [{ mesh: floor }, { mesh: him && him.mesh, model: Vox.place(26, 0, 0, Math.PI + .18) }, { mesh: me && me.mesh, model: Vox.place(-g - 30 + lu * 16, 0, 26, -.12, 2.5) }], t);
      });
    }, { rootMargin: '1200px 0px' }).observe(foe);
  }).catch((e) => { console.error(e); });

  // ================================================================ profundidad al bajar: el anillo de capturas, el cubo de las estaciones y lo que entra inclinado
  (() => {
    const ring = $('[data-anillo]'), ringIn = $('[data-anillo-in]'), cards = $$('.ring__card', ringIn), cube = $('[data-cubo]'), cubeIn = $('[data-cubo-in]'), faces = $$('.face', cubeIn), seas = $$('[data-estacion]'), tilt = $$('.head, .realm__pics, .atlas__view, .online__pic, .hero-sheet, .pit, .hell__pic, .lords li, .notes div, .get__grid .box, .makers .box, .shots li, .ledger li, .steps li'), near = new Set();
    let R = 0, W = 0, turn = 0, raf = 0; const part = (el) => Math.min(1, Math.max(0, -el.getBoundingClientRect().top / Math.max(1, el.offsetHeight - innerHeight)));
    const size = () => {
      const w = cards[0].offsetWidth; R = w / 2 / Math.tan(Math.PI / cards.length) * 1.12; cards.forEach((c, i) => { c.style.transform = `rotateY(${i * 360 / cards.length}deg) translateZ(${R.toFixed(1)}px)`; });
      W = cubeIn.offsetWidth; faces.forEach((f, i) => { f.style.transform = `rotateY(${i * 90}deg) translateZ(${(W / 2).toFixed(1)}px)`; }); paint();
    };
    function paint() {
      raf = 0; const p = part(ring) * (cards.length - 1); turn = reduceMotion ? Math.round(p) : p; ringIn.style.transform = `translateZ(${(-R).toFixed(1)}px) rotateX(-4deg) rotateY(${(-turn * 360 / cards.length).toFixed(2)}deg)`; cards.forEach((c, i) => { let d = Math.abs(i - turn) % cards.length; d = Math.min(d, cards.length - d); c.style.filter = `brightness(${Math.max(.25, 1.05 - d * .24).toFixed(2)})`; c.tabIndex = d < 2.5 ? 0 : -1; });
      const q = part(cube) * 3, i = Math.floor(q), k = q - i, e = Math.min(1, Math.max(0, (k - .25) / .5)), a = i + e * e * (3 - 2 * e); cubeIn.style.transform = `translateZ(${(-W / 2 - Math.sin(e * Math.PI) * W * .22).toFixed(1)}px) rotateX(${(-3 - Math.sin(e * Math.PI) * 9).toFixed(1)}deg) rotateY(${(-a * 90).toFixed(2)}deg)`; const now = Math.round(a); seas.forEach((s, n) => s.classList.toggle('is-on', n === now)); cube.dataset.en = now;
      if (!reduceMotion) near.forEach((el) => { const r = el.par.getBoundingClientRect(), f = Math.min(1, Math.max(0, (r.top + el.off - innerHeight * .72) / (innerHeight * .34))); el.style.transform = f > .002 ? `perspective(1100px) translate3d(0, ${(f * 46).toFixed(1)}px, ${(-f * 130).toFixed(1)}px) rotateX(${(f * 24).toFixed(2)}deg)` : ''; });
    }
    const ask = () => { if (!raf) raf = requestAnimationFrame(paint); };
    // se mide contra el padre, que no se inclina, para que el giro no cambie su propia medida
    if (!reduceMotion) { const io = new IntersectionObserver((es) => { es.forEach((e) => { if (e.isIntersecting) { const el = e.target; el.par = el.parentElement; const was = el.style.transform; el.style.transform = ''; el.off = el.getBoundingClientRect().top - el.par.getBoundingClientRect().top; el.style.transform = was; near.add(el); } else near.delete(e.target); }); ask(); }, { rootMargin: '25% 0px 25%' }); tilt.forEach((el) => io.observe(el)); }
    window.addEventListener('scroll', ask, { passive: true }); new ResizeObserver(size).observe(ring); size();
  })();

  // ================================================================ filtros de la galería
  const wall = $$('[data-shots] li'), filters = $$('[data-filter]');
  filters.forEach((b) => b.addEventListener('click', () => { const g = b.dataset.filter; filters.forEach((x) => x.setAttribute('aria-pressed', String(x === b))); wall.forEach((li) => { li.hidden = Boolean(g) && li.dataset.g !== g; }); Sound.sfx('select', .5); }));

  // ================================================================ capturas a pantalla completa
  const box = $('#lightbox'), boxImg = $('img', box), all = $$('.shot'), shots = all.filter((s, i) => all.findIndex((o) => o.dataset.full === s.dataset.full) === i);
  let shot = 0;
  function openShot(i) {
    shot = (i + shots.length) % shots.length; const s = shots[shot];
    boxImg.src = s.dataset.full; boxImg.alt = $('img', s).alt; $('p', box).textContent = $('.shot__cap', s).textContent;
    if (!box.open) box.showModal();
    Sound.sfx('page', 0.6);
  }
  all.forEach((s) => s.addEventListener('click', () => openShot(shots.findIndex((o) => o.dataset.full === s.dataset.full))));
  $$('[data-lb]', box).forEach((b) => b.addEventListener('click', () => openShot(shot + Number(b.dataset.lb))));
  box.addEventListener('keydown', (e) => { if (e.key === 'ArrowRight') openShot(shot + 1); if (e.key === 'ArrowLeft') openShot(shot - 1); });
  box.addEventListener('click', (e) => { if (e.target === box) box.close(); });

  // ================================================================ última versión (GitHub Releases)
  const REPO = 'TakizawaXD/ERYNDOR-El-Ascenso-del-Mortal';
  const ASSET_SUFFIX = '-Windows.zip';                         // el mismo que usa el autoactualizador del juego
  const RELEASES = `https://github.com/${REPO}/releases`;
  const API = `https://api.github.com/repos/${REPO}/releases/latest`;
  const CACHE_KEY = 'eryndor-release-v3';
  const ANDROID_SUFFIX = '-Android.apk';                       // the phone build, when a release has one
  const CACHE_MS = 2 * 60 * 1000;                              // a new release shows up within 2 minutes

  const fmtSize = (bytes) => bytes >= 1e9 ? `${(bytes / 1e9).toFixed(1).replace('.', ',')} GB` : `${Math.round(bytes / 1e6)} MB`;
  const fmtDate = (iso) => new Date(iso).toLocaleDateString('es', { day: 'numeric', month: 'long', year: 'numeric' });

  async function latestRelease() {
    try {
      const hit = JSON.parse(sessionStorage.getItem(CACHE_KEY) || 'null');
      if (hit && Date.now() - hit.t < CACHE_MS) return hit.v;
    } catch { /* sin caché */ }
    const res = await fetch(API, { headers: { Accept: 'application/vnd.github+json' } });
    let value = null;
    if (res.ok) {
      const rel = await res.json();
      // el .zip del autoactualizador primero; si no, cualquier paquete del juego que se haya subido
      const assets = (rel.assets || []).filter((a) => a.name && a.state === 'uploaded');
      const rank = (n) => { n = n.toLowerCase(); return n.endsWith(ASSET_SUFFIX.toLowerCase()) ? 0 : n.endsWith('.zip') ? 1 : n.endsWith('.7z') ? 2 : n.endsWith('.exe') ? 3 : 9; };
      const asset = assets.filter((a) => rank(a.name) < 9).sort((a, b) => rank(a.name) - rank(b.name))[0];
      const apk = assets.find((a) => a.name.toLowerCase().endsWith(ANDROID_SUFFIX.toLowerCase()));
      if (asset) value = { version: String(rel.tag_name || '').replace(/^v/i, ''), url: asset.browser_download_url, size: asset.size, date: rel.published_at,
                           apk: apk ? { url: apk.browser_download_url, size: apk.size } : null };
    } else if (res.status !== 404) {
      throw new Error(`GitHub respondió ${res.status}`);
    }
    try { sessionStorage.setItem(CACHE_KEY, JSON.stringify({ t: Date.now(), v: value })); } catch { /* sin caché */ }
    return value;
  }

  const NEXT = '1.2.2';                                         // la versión que cuenta esta página
  const older = (a, b) => { const x = a.split('.').map(Number), y = b.split('.').map(Number); for (let i = 0; i < 3; i++) if ((x[i] || 0) !== (y[i] || 0)) return (x[i] || 0) < (y[i] || 0); return false; };
  const pc = $('[data-download-main]'), droid = $('[data-download-android]'), status = $('[data-release-status]');
  latestRelease().then((rel) => {
    if (!rel) {
      [pc, droid].forEach((b) => { b.href = RELEASES; b.setAttribute('aria-disabled', 'true'); });
      status.textContent = 'Todavía no hay ninguna versión publicada. Aparecerá aquí en cuanto salga.'; return;
    }
    const soon = older(rel.version, NEXT);
    $$('[data-release-version]').forEach((el) => { el.textContent = `v${rel.version}`; });
    status.replaceChildren('La última versión publicada es la ', node('b', rel.version), rel.date ? `, del ${fmtDate(rel.date)}. ` : '. ', soon ? `La ${NEXT}, la que cuenta esta página, sale muy pronto.` : 'Gratis, sin anuncios y sin ventajas de pago.');
    if (soon) $('[data-next]').textContent = `Próxima versión: ${NEXT}`;
    pc.href = rel.url; $('[data-release-meta]').textContent = `Versión ${rel.version} · Windows 10 y 11 de 64 bits · ${fmtSize(rel.size)}`;
    if (rel.apk) { droid.href = rel.apk.url; $('[data-android-meta]').textContent = `Versión ${rel.version} · Android 8 o superior · ${fmtSize(rel.apk.size)}`; }
    else { droid.href = RELEASES; droid.setAttribute('aria-disabled', 'true'); $('span', droid).textContent = 'Muy pronto'; $('[data-android-meta]').textContent = `La versión ${rel.version} solo tiene paquete para PC.`; }
  }).catch(() => {
    [pc, droid].forEach((b) => { b.href = `${RELEASES}/latest`; });
    status.textContent = 'No se pudo consultar la última versión. Los botones te llevan a la página de descargas.';
  });

  $$('[data-year]').forEach((el) => { el.textContent = String(new Date().getFullYear()); });
})();
