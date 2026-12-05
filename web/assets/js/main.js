/* ERYNDOR — sitio web (v4). Sin dependencias.
   Música del juego por secciones, efectos, partículas, cursor-espada, menú de título, diálogo, héroes y jefes. */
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
      menu: { url: 'assets/audio/menu.mp3', name: 'Tema principal' },
      world: { url: 'assets/audio/world.mp3', name: 'Valles de Valtherion' },
      boss: { url: 'assets/audio/boss.mp3', name: 'Batalla contra el jefe' },
      camp: { url: 'assets/audio/camp.mp3', name: 'Junto a la hoguera' },
    };
    const SFX = ['select', 'confirm', 'swing', 'page'];
    const KEY = 'eryndor-sound';
    const VOL_KEY = 'eryndor-volume';

    let ctx = null, master = null, sfxBus = null;
    const buffers = {};
    let current = null;          // { id, src, gain }
    let wanted = 'menu';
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
      setTimeout(() => { if (!on) toast('♪ Activa la música del juego abajo a la derecha', 4200); }, 2200);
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

    return { sfx, get on() { return on; } };
  })();

  // ================================================================ navegación
  const nav = $('#nav');
  const toggle = $('.nav__toggle');
  const onScroll = () => nav.classList.toggle('is-scrolled', window.scrollY > 40);
  onScroll();
  window.addEventListener('scroll', onScroll, { passive: true });
  const setMenu = (open) => {
    nav.classList.toggle('is-open', open);
    toggle.setAttribute('aria-expanded', String(open));
    toggle.setAttribute('aria-label', open ? 'Cerrar menú' : 'Abrir menú');
  };
  toggle.addEventListener('click', () => setMenu(!nav.classList.contains('is-open')));
  $$('.nav__links a').forEach((a) => a.addEventListener('click', () => setMenu(false)));
  document.addEventListener('keydown', (e) => { if (e.key === 'Escape') setMenu(false); });

  // enlace activo según la sección visible
  const navLinks = $$('.nav__links a:not(.nav__cta)');
  if ('IntersectionObserver' in window) {
    const io = new IntersectionObserver((entries) => {
      entries.forEach((en) => {
        if (!en.isIntersecting) return;
        navLinks.forEach((a) => a.classList.toggle('is-active', a.getAttribute('href') === `#${en.target.id}`));
      });
    }, { rootMargin: '-45% 0px -50% 0px' });
    navLinks.forEach((a) => { const t = $(a.getAttribute('href')); if (t) io.observe(t); });
    io.observe($('#inicio'));                                   // en la portada no se marca ninguno
  }

  // sonidos de interfaz: pasar por encima y confirmar, como en los menús del juego
  document.addEventListener('pointerover', (e) => {
    const el = e.target.closest('a, button, summary, [role="tab"]');
    if (el && !el.contains(e.relatedTarget)) Sound.sfx('select', 0.35);
  });
  document.addEventListener('click', (e) => {
    if (e.target.closest('a, button:not([data-sound-toggle]), summary')) Sound.sfx('confirm', 0.25);
  });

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

  const mainBtn = $('[data-download-main]');
  latestRelease().then((rel) => {
    const status = $('[data-release-status]');
    if (rel) {
      mainBtn.href = rel.url;
      $$('[data-release-version]').forEach((el) => { el.textContent = `v${rel.version}`; });
      status.textContent = 'Última versión: ';
      const b = document.createElement('b'); b.textContent = `v${rel.version}`; status.append(b);
      if (rel.date) status.append(`, publicada el ${fmtDate(rel.date)}.`);
      $('[data-release-meta]').textContent = `Windows 10 y 11 · 64 bits · ${fmtSize(rel.size)} · Gratis`;
      const droid = $('[data-download-android]');
      if (droid && rel.apk) {
        droid.href = rel.apk.url;
        droid.hidden = false;
        $('[data-android-meta]').textContent = `Android 8 o superior · ${fmtSize(rel.apk.size)} · Gratis`;
      }
    } else {
      mainBtn.href = RELEASES;
      mainBtn.setAttribute('aria-disabled', 'true');
      $('[data-download-label]').textContent = 'Próximamente';
      $$('[data-release-version]').forEach((el) => { el.textContent = 'Próximamente'; });
      status.textContent = 'Aún no hay ninguna versión publicada. Muy pronto podrás descargarlo aquí.';
    }
  }).catch(() => {
    mainBtn.href = `${RELEASES}/latest`;
    $('[data-release-status]').textContent = 'No se pudo consultar la última versión; el botón te lleva a la página de descargas.';
  });

  // ================================================================ pantalla de título: menú con teclado y paralaje
  const titleScreen = $('#inicio');
  // con la sesión abierta (guardada por la página de cuenta), «Iniciar sesión» pasa a «Mi cuenta»
  try {
    const ses = JSON.parse(localStorage.getItem('eryndor_session') || 'null');
    if (ses && ses.refresh) $$('[data-account-link]').forEach((a) => { a.textContent = 'Mi cuenta'; a.href = 'perfil.html'; });
  } catch { /* sin almacenamiento: se queda «Iniciar sesión» */ }

  const titleItems = $$('.title-menu a');
  let titleIndex = 0;
  const selectTitle = (i, sound = true) => {
    titleIndex = (i + titleItems.length) % titleItems.length;
    titleItems.forEach((a, k) => a.classList.toggle('is-selected', k === titleIndex));
    if (sound) Sound.sfx('select', 0.5);
  };
  titleItems.forEach((a, i) => {
    a.addEventListener('pointerenter', () => { if (i !== titleIndex) selectTitle(i, false); });
    a.addEventListener('focus', () => selectTitle(i, false));
  });
  let titleVisible = true;
  if ('IntersectionObserver' in window) {
    new IntersectionObserver(([en]) => { titleVisible = en.intersectionRatio > 0.5; }, { threshold: [0, 0.5, 1] }).observe(titleScreen);
  }
  document.addEventListener('keydown', (e) => {
    if (!titleVisible || e.target.closest('input, textarea, dialog') || window.innerWidth <= 760) return;
    if (e.key === 'ArrowDown' || e.key === 's' || e.key === 'S') { e.preventDefault(); selectTitle(titleIndex + 1); }
    else if (e.key === 'ArrowUp' || e.key === 'w' || e.key === 'W') { e.preventDefault(); selectTitle(titleIndex - 1); }
    else if ((e.key === 'Enter' || e.key === 'e' || e.key === 'E') && !e.target.closest('a, button')) { e.preventDefault(); titleItems[titleIndex].click(); }
  });

  const stage = $('.title-screen__stage');
  if (finePointer && !reduceMotion) {
    titleScreen.addEventListener('pointermove', (e) => {
      const r = titleScreen.getBoundingClientRect();
      const dx = (e.clientX - r.left) / r.width - 0.5;
      const dy = (e.clientY - r.top) / r.height - 0.5;
      stage.style.transform = `translate3d(${(-dx * 14).toFixed(1)}px, ${(-dy * 10).toFixed(1)}px, 0)`;
    });
    titleScreen.addEventListener('pointerleave', () => { stage.style.transform = ''; });
  }

  // ================================================================ partículas: luciérnagas, ascuas y tajos de espada al hacer clic
  const FX = (() => {
    const cv = $('#fx');
    const g = cv.getContext('2d');
    let w = 0, h = 0, dpr = 1;
    const motes = [];
    const sparks = [];
    const slashes = [];
    const resize = () => {
      dpr = Math.min(window.devicePixelRatio || 1, 2);
      w = window.innerWidth; h = window.innerHeight;
      cv.width = w * dpr; cv.height = h * dpr;
      g.setTransform(dpr, 0, 0, dpr, 0, 0);
      const want = reduceMotion ? 0 : Math.round(Math.min(70, (w * h) / 26000));
      while (motes.length < want) motes.push(spawn(true));
      motes.length = want;
    };
    function spawn(anywhere) {
      const ember = Math.random() < 0.35;
      return {
        x: Math.random() * w, y: anywhere ? Math.random() * h : h + 10,
        vx: (Math.random() - 0.5) * 0.25, vy: ember ? -(0.25 + Math.random() * 0.5) : -(0.05 + Math.random() * 0.2),
        s: Math.random() < 0.25 ? 3 : 2, ph: Math.random() * Math.PI * 2,
        c: ember ? (Math.random() < 0.5 ? '255,154,60' : '255,200,90') : (Math.random() < 0.6 ? '215,255,140' : '217,168,255'),
      };
    }
    window.addEventListener('resize', resize);
    resize();

    function slash(x, y) {
      if (reduceMotion) return;
      const a = -0.9 + (Math.random() - 0.5) * 0.6;
      slashes.push({ x, y, a, t: 0 });
      for (let i = 0; i < 12; i++) {
        const ang = a + (Math.random() - 0.5) * 1.6;
        const sp = 1.5 + Math.random() * 3.5;
        sparks.push({ x, y, vx: Math.cos(ang) * sp, vy: Math.sin(ang) * sp - 1, life: 1, c: Math.random() < 0.5 ? '255,200,90' : '244,237,232' });
      }
    }

    let last = performance.now();
    function frame(now) {
      const dt = Math.min(50, now - last) / 16.67;
      last = now;
      g.clearRect(0, 0, w, h);
      // luciérnagas y ascuas: cuadraditos que laten
      for (const m of motes) {
        m.ph += 0.03 * dt;
        m.x += (m.vx + Math.sin(m.ph) * 0.15) * dt;
        m.y += m.vy * dt;
        if (m.y < -10 || m.x < -10 || m.x > w + 10) Object.assign(m, spawn(false));
        const a = 0.35 + 0.45 * (0.5 + 0.5 * Math.sin(m.ph * 1.7));
        g.fillStyle = `rgba(${m.c},${(a * 0.25).toFixed(3)})`;
        g.fillRect(Math.round(m.x) - m.s, Math.round(m.y) - m.s, m.s * 3, m.s * 3);
        g.fillStyle = `rgba(${m.c},${a.toFixed(3)})`;
        g.fillRect(Math.round(m.x), Math.round(m.y), m.s, m.s);
      }
      // tajos
      for (let i = slashes.length - 1; i >= 0; i--) {
        const s = slashes[i];
        s.t += 0.08 * dt;
        if (s.t >= 1) { slashes.splice(i, 1); continue; }
        const r = 34 + s.t * 10;
        g.save();
        g.translate(s.x, s.y);
        g.rotate(s.a);
        g.lineCap = 'round';
        g.strokeStyle = `rgba(255,236,190,${(1 - s.t).toFixed(3)})`;
        g.lineWidth = 5 * (1 - s.t) + 1;
        g.beginPath();
        g.arc(0, 0, r, -1.1 + s.t * 0.6, 1.1 * Math.min(1, s.t * 3));
        g.stroke();
        g.strokeStyle = `rgba(183,123,255,${(0.6 * (1 - s.t)).toFixed(3)})`;
        g.lineWidth = 2;
        g.beginPath();
        g.arc(0, 0, r - 6, -1.0 + s.t * 0.6, 1.0 * Math.min(1, s.t * 3));
        g.stroke();
        g.restore();
      }
      // chispas
      for (let i = sparks.length - 1; i >= 0; i--) {
        const p = sparks[i];
        p.x += p.vx * dt; p.y += p.vy * dt; p.vy += 0.12 * dt; p.vx *= 0.97; p.life -= 0.035 * dt;
        if (p.life <= 0) { sparks.splice(i, 1); continue; }
        g.fillStyle = `rgba(${p.c},${p.life.toFixed(3)})`;
        g.fillRect(Math.round(p.x), Math.round(p.y), 3, 3);
      }
      requestAnimationFrame(frame);
    }
    requestAnimationFrame(frame);
    return { slash };
  })();

  document.addEventListener('pointerdown', (e) => {
    if (e.button !== 0 || e.target.closest('input, textarea, select, dialog')) return;
    FX.slash(e.clientX, e.clientY);
    Sound.sfx('swing', 0.5);
  });

  // ================================================================ crónica: diálogo que se escribe solo y contadores
  const dlg = $('[data-typewriter]');
  const dlgText = $('[data-typewriter-text]', dlg);
  const fullText = dlgText.textContent.trim();
  let typing = null;
  function typeDialog() {
    if (reduceMotion) { dlg.classList.add('is-done'); return; }
    dlgText.textContent = '';
    const caret = document.createElement('span'); caret.className = 'caret';
    const textNode = document.createTextNode('');
    dlgText.append(textNode, caret);
    let i = 0;
    typing = setInterval(() => {
      i += 1;
      textNode.data = fullText.slice(0, i);
      if (i % 3 === 0 && fullText[i] !== ' ') Sound.sfx('select', 0.12);
      if (i >= fullText.length) finishDialog();
    }, 26);
  }
  function finishDialog() {
    clearInterval(typing); typing = null;
    dlgText.textContent = fullText;
    dlg.classList.add('is-done');
  }
  dlg.addEventListener('click', () => { if (typing) finishDialog(); });

  const counters = $$('[data-count]');
  function countUp(el) {
    const target = Number(el.dataset.count);
    if (reduceMotion) { el.textContent = target; return; }
    const t0 = performance.now(); const dur = 1400;
    const step = (t) => {
      const k = Math.min(1, (t - t0) / dur);
      el.textContent = Math.round(target * (1 - Math.pow(1 - k, 3)));
      if (k < 1) requestAnimationFrame(step);
    };
    requestAnimationFrame(step);
  }
  if ('IntersectionObserver' in window) {
    const once = new IntersectionObserver((entries) => {
      entries.forEach((en) => {
        if (!en.isIntersecting) return;
        once.unobserve(en.target);
        if (en.target === dlg) typeDialog(); else countUp(en.target);
      });
    }, { threshold: 0.45 });
    once.observe(dlg);
    counters.forEach((c) => { c.textContent = '0'; once.observe(c); });
  } else {
    dlg.classList.add('is-done');
  }

  // ================================================================ mapa: lugares marcados
  $$('.biomes li').forEach((li) => li.style.setProperty('--c', li.dataset.c));
  const mapView = $('.map__view');
  const tip = $('.map__tip');
  $$('.pin', mapView).forEach((pin) => {
    pin.style.setProperty('--x', `${pin.dataset.x}%`);
    pin.style.setProperty('--y', `${pin.dataset.y}%`);
    const ring = document.createElement('span');
    ring.className = `pin-ring${pin.classList.contains('pin--danger') ? ' pin-ring--danger' : ''}`;
    ring.style.setProperty('--x', `${pin.dataset.x}%`);
    ring.style.setProperty('--y', `${pin.dataset.y}%`);
    mapView.insertBefore(ring, pin);
    const show = () => {
      $$('.pin', mapView).forEach((p) => p.classList.toggle('is-on', p === pin));
      $('b', tip).textContent = pin.dataset.pin;
      $('span', tip).textContent = pin.dataset.text;
      const x = Number(pin.dataset.x), y = Number(pin.dataset.y);
      tip.style.left = x > 60 ? '' : `calc(${x}% + 22px)`;
      tip.style.right = x > 60 ? `calc(${100 - x}% + 22px)` : '';
      tip.style.top = y > 70 ? '' : `calc(${y}% - 12px)`;
      tip.style.bottom = y > 70 ? `calc(${100 - y}% - 12px)` : '';
      tip.classList.add('is-on');
    };
    pin.addEventListener('pointerenter', show);
    pin.addEventListener('focus', show);
    pin.addEventListener('click', show);
    pin.addEventListener('pointerleave', () => { tip.classList.remove('is-on'); pin.classList.remove('is-on'); });
    pin.addEventListener('blur', () => { tip.classList.remove('is-on'); pin.classList.remove('is-on'); });
  });

  // ================================================================ animador de tiras de sprites
  function makeSprite(el, sizeVar = '--s') {
    let strip = null, frames = 1, fps = 8, loop = true, frame = 0, acc = 0, onEnd = null, last = 0;
    const size = () => parseFloat(getComputedStyle(el).getPropertyValue(sizeVar)) || el.clientHeight;
    function set(url, n, opts = {}) {
      strip = url; frames = n; fps = opts.fps || 8; loop = opts.loop !== false; onEnd = opts.onEnd || null;
      frame = 0; acc = 0;
      el.style.backgroundImage = `url("${url}")`;
      draw();
    }
    function draw() { el.style.backgroundPositionX = `${-frame * size()}px`; }
    function tick(t) {
      const dt = last ? (t - last) / 1000 : 0; last = t;
      if (strip && frames > 1 && !reduceMotion) {
        acc += dt;
        const step = 1 / fps;
        while (acc >= step) {
          acc -= step;
          frame += 1;
          if (frame >= frames) {
            if (loop) frame = 0;
            else { frame = frames - 1; const cb = onEnd; onEnd = null; if (cb) cb(); break; }
          }
        }
        draw();
      }
      requestAnimationFrame(tick);
    }
    requestAnimationFrame(tick);
    window.addEventListener('resize', draw);
    return { set, setFrame(f) { frame = f; draw(); } };
  }

  // ================================================================ héroes (datos de Assets/Game/Scripts/RPG/KnightClass.cs)
  const STAT_NAMES = ['Fuerza', 'Vitalidad', 'Agilidad', 'Destreza', 'Defensa'];
  const HEROES = [
    { id: 'knight', name: 'Caballero', weapon: 'Espada larga · cota de malla', stats: [3, 4, 3, 3, 3], perk: 'Versátil: +4 puntos por nivel', desc: 'Soldado del rey. Equilibrado en todo.' },
    { id: 'royal', name: 'Caballero Real', weapon: 'Espada de caballero · armadura de placas', stats: [4, 4, 2, 2, 5], perk: 'Baluarte: recibe 1 daño menos', desc: 'Espada y escudo de la guardia real.' },
    { id: 'crusader', name: 'Cruzado', weapon: 'Lanza · armadura de paladín', stats: [3, 5, 2, 3, 4], perk: 'Sagrado: castiga a los demonios', desc: 'Lanza bendita y fe inquebrantable.' },
    { id: 'dark', name: 'Guerrero del Hacha', weapon: 'Hacha · cuero', stats: [6, 4, 2, 2, 3], perk: 'Sed de sangre: cada enemigo te cura', desc: 'Golpes brutales. Vive al límite.' },
    { id: 'merc', name: 'Mercenario', weapon: 'Espada corta · cuero', stats: [4, 3, 4, 3, 2], perk: 'Codicia: +50 % de monedas', desc: 'Lucha por oro y nunca pierde una moneda.' },
    { id: 'mage', name: 'Mago', weapon: 'Bastón de roble · túnica', stats: [2, 3, 3, 6, 2], perk: 'Arcano: saetas mágicas +1 daño', desc: 'Bastón y saetas de energía arcana.' },
    { id: 'blade', name: 'Espadachina', weapon: 'Estoque · cuero', stats: [3, 3, 6, 4, 2], perk: 'Filo certero: +10 % de crítico', desc: 'Veloz y precisa con el estoque.' },
    { id: 'paladin', name: 'Sacerdotisa', weapon: 'Maza sagrada · armadura de paladín', stats: [2, 6, 3, 3, 4], perk: 'Fe: pociones +50 % y regenera vida', desc: 'Sanadora de Aurelith. Resiste lo que sea.' },
    { id: 'ranger', name: 'Arquera', weapon: 'Arco y daga · armadura de exploradora', stats: [2, 3, 5, 6, 2], perk: 'Ojo de halcón: flechas perforantes', desc: 'Rápida y certera con el arco.' },
    { id: 'samurai', name: 'Samurái', weapon: 'Katana · cuero', stats: [5, 3, 5, 3, 2], perk: 'Bushido: +2 daño con katana', desc: 'Guerrero de Oriente. La katana es su alma.' },
  ];
  const heroRoster = $('[data-hero-roster]');
  const heroSpriteEl = $('[data-hero-sprite]');
  const heroSprite = makeSprite(heroSpriteEl);
  const statsEl = $('[data-hero-stats]');
  let frames = {};
  let heroIndex = 0;
  const heroImg = (id, anim) => `assets/img/classes/${anim === 'walk' ? id : `${id}-${anim}`}.png`;

  STAT_NAMES.forEach((n) => {
    const row = document.createElement('div');
    row.innerHTML = `<dt>${n}</dt><dd>${'<i></i>'.repeat(6)}</dd>`;
    statsEl.append(row);
  });

  HEROES.forEach((h, i) => {
    const b = document.createElement('button');
    b.type = 'button';
    b.className = 'roster-btn';
    b.setAttribute('role', 'tab');
    b.setAttribute('aria-controls', 'hero-panel');
    b.innerHTML = '<span class="roster-btn__img" aria-hidden="true"></span><span class="roster-btn__name"></span>';
    b.firstChild.style.backgroundImage = `url("${heroImg(h.id, 'idle')}")`;
    b.lastChild.textContent = h.name;
    b.addEventListener('click', () => showHero(i));
    heroRoster.append(b);
  });

  function idle() {
    const h = HEROES[heroIndex];
    heroSprite.set(heroImg(h.id, 'walk'), frames[h.id] ? frames[h.id].walk : 6, { fps: 9 });
  }
  function showHero(i, focus = false) {
    heroIndex = (i + HEROES.length) % HEROES.length;
    const h = HEROES[heroIndex];
    $$('.roster-btn', heroRoster).forEach((b, k) => {
      b.setAttribute('aria-selected', String(k === heroIndex));
      b.tabIndex = k === heroIndex ? 0 : -1;
      if (k === heroIndex && focus) b.focus();
    });
    $('[data-hero-name]').textContent = h.name;
    $('[data-hero-weapon]').textContent = h.weapon;
    $('[data-hero-perk]').textContent = h.perk;
    $('[data-hero-desc]').textContent = h.desc;
    heroSpriteEl.setAttribute('aria-label', `${h.name} caminando`);
    $$('div', statsEl).forEach((row, k) => {
      $$('i', row).forEach((pip, n) => pip.classList.toggle('on', n < h.stats[k]));
      row.setAttribute('aria-label', `${STAT_NAMES[k]}: ${h.stats[k]} de 6`);
    });
    idle();
  }
  function attack() {
    const h = HEROES[heroIndex];
    const n = frames[h.id] && frames[h.id].attack;
    if (!n) return;
    Sound.sfx('swing', 0.8);
    heroSprite.set(heroImg(h.id, 'attack'), n, { fps: 12, loop: false, onEnd: () => setTimeout(idle, 160) });
  }
  $('[data-hero-attack]').addEventListener('click', attack);
  heroSpriteEl.addEventListener('click', attack);
  heroRoster.addEventListener('keydown', (e) => {
    if (e.key === 'ArrowRight') { e.preventDefault(); showHero(heroIndex + 1, true); Sound.sfx('select', 0.5); }
    if (e.key === 'ArrowLeft') { e.preventDefault(); showHero(heroIndex - 1, true); Sound.sfx('select', 0.5); }
  });
  fetch('assets/data/classes.json').then((r) => r.json()).then((f) => { frames = f; showHero(heroIndex); }).catch(() => showHero(heroIndex));

  // ================================================================ jefes: arena con fases
  const BOSSES = [
    { id: 'gorgrak', name: 'Gorgrak el Caudillo', lair: 'Fosos de Guerra Orcos', hp: 55, dmg: 3, color: '#ff8a3d', attacks: 'Ondas de choque, llamada a saqueadores y hachas lanzadas en abanico.' },
    { id: 'madre', name: 'Madre de Sangre', lair: 'Cripta Carmesí', hp: 55, dmg: 2, color: '#ff4d6d', attacks: 'Anillos de escupitajos, limos tóxicos y espirales de sangre.' },
    { id: 'coloso', name: 'Coloso de Escarcha', lair: 'Cripta de Escarcha', hp: 80, dmg: 4, color: '#6fd3ff', attacks: 'Ondas heladas, carámbanos que caen y estallidos de hielo.' },
    { id: 'invocador', name: 'El Invocador', lair: 'Catacumba de los Condenados', hp: 60, dmg: 3, color: '#b77bff', attacks: 'Orbes en abanico, anillos de almas, espirales y esbirros que vuelven de la tumba.' },
    { id: 'demonio', name: 'Señor Demonio', lair: 'Monte Ceniza · jefe final', hp: 70, dmg: 3, color: '#ffb547', attacks: 'Abanicos de fuego, meteoros que caen sobre ti, espirales ígneas y diablillos.' },
  ];
  const bossSection = $('#jefes');
  const bossRoster = $('[data-boss-roster]');
  const bossEl = $('[data-boss-sprite]');
  const bossSprite = makeSprite(bossEl);
  const bar = $('[data-boss-bar]');
  let bossIndex = 0, bossHp = 1, poseTimer = 0;

  BOSSES.forEach((b, i) => {
    const btn = document.createElement('button');
    btn.type = 'button';
    btn.className = 'roster-btn';
    btn.setAttribute('role', 'tab');
    btn.setAttribute('aria-controls', 'boss-panel');
    btn.innerHTML = '<span class="roster-btn__img" aria-hidden="true"></span><span class="roster-btn__name"></span>';
    btn.firstChild.style.backgroundImage = `url("assets/img/bosses/${b.id}.png")`;
    btn.lastChild.textContent = b.name.replace(' el Caudillo', '');
    btn.addEventListener('click', () => showBoss(i));
    bossRoster.append(btn);
  });

  function poseLoop() {
    clearTimeout(poseTimer);
    if (reduceMotion) return;
    poseTimer = setTimeout(() => {
      const pose = Math.random() < 0.6 ? 1 : 2;
      bossSprite.setFrame(pose);
      setTimeout(() => bossSprite.setFrame(0), 520);
      poseLoop();
    }, 1800 + Math.random() * 1800);
  }
  function showBoss(i, focus = false) {
    bossIndex = (i + BOSSES.length) % BOSSES.length;
    const b = BOSSES[bossIndex];
    bossHp = 1;
    bar.style.width = 'calc(100% - 6px)';
    bossSection.style.setProperty('--boss', b.color);
    $$('.roster-btn', bossRoster).forEach((btn, k) => {
      btn.setAttribute('aria-selected', String(k === bossIndex));
      btn.tabIndex = k === bossIndex ? 0 : -1;
      if (k === bossIndex && focus) btn.focus();
    });
    $('[data-boss-name]').textContent = b.name;
    $('[data-boss-lair]').textContent = b.lair;
    $('[data-boss-hp]').textContent = b.hp;
    $('[data-boss-dmg]').textContent = b.dmg;
    $('[data-boss-attacks]').textContent = b.attacks;
    bossEl.setAttribute('aria-label', b.name);
    bossSprite.set(`assets/img/bosses/${b.id}.png`, 1);
    poseLoop();
  }
  // golpea al jefe: pierde vida y cambia de fase como en el juego
  bossEl.addEventListener('click', () => {
    const before = bossHp;
    bossHp = Math.max(0, bossHp - (0.06 + Math.random() * 0.08));
    bar.style.width = `calc(${(bossHp * 100).toFixed(1)}% - 6px)`;
    bossEl.classList.remove('is-hit'); void bossEl.offsetWidth; bossEl.classList.add('is-hit');
    Sound.sfx('swing', 0.7);
    if (before > 0.66 && bossHp <= 0.66) toast('¡Fase 2! El jefe estrena ataques');
    else if (before > 0.33 && bossHp <= 0.33) toast('¡Fase 3! Ya no te da respiro');
    else if (bossHp === 0) { toast(`¡${BOSSES[bossIndex].name} ha caído!`); setTimeout(() => showBoss(bossIndex), 1600); }
  });
  bossRoster.addEventListener('keydown', (e) => {
    if (e.key === 'ArrowRight') { e.preventDefault(); showBoss(bossIndex + 1, true); Sound.sfx('select', 0.5); }
    if (e.key === 'ArrowLeft') { e.preventDefault(); showBoss(bossIndex - 1, true); Sound.sfx('select', 0.5); }
  });
  showBoss(0);

  // ================================================================ galería con flechas
  const box = $('#lightbox');
  const boxImg = $('img', box);
  const boxCap = $('.lightbox__caption', box);
  const shots = $$('.shot');
  let shotIndex = 0;
  function openShot(i) {
    shotIndex = (i + shots.length) % shots.length;
    const s = shots[shotIndex];
    boxImg.src = s.dataset.full;
    boxImg.alt = $('img', s).alt;
    boxCap.textContent = $('span', s).textContent;
    if (!box.open) { if (typeof box.showModal === 'function') box.showModal(); else window.open(s.dataset.full, '_blank', 'noopener'); }
    Sound.sfx('page', 0.6);
  }
  shots.forEach((s, i) => s.addEventListener('click', () => openShot(i)));
  $$('[data-lb]', box).forEach((b) => b.addEventListener('click', () => openShot(shotIndex + Number(b.dataset.lb))));
  box.addEventListener('keydown', (e) => {
    if (e.key === 'ArrowRight') openShot(shotIndex + 1);
    if (e.key === 'ArrowLeft') openShot(shotIndex - 1);
  });
  box.addEventListener('click', (e) => { if (e.target === box) box.close(); });

  // ================================================================ aparición al hacer scroll
  if (!reduceMotion && 'IntersectionObserver' in window) {
    const io = new IntersectionObserver((entries) => {
      entries.forEach((en) => { if (en.isIntersecting) { en.target.classList.add('is-in'); io.unobserve(en.target); } });
    }, { rootMargin: '0px 0px -8% 0px', threshold: 0.08 });
    $$('.reveal').forEach((el, i) => {
      if (el.getBoundingClientRect().top < window.innerHeight) return;
      el.style.transitionDelay = `${(i % 5) * 60}ms`;
      el.classList.add('is-armed');
      io.observe(el);
    });
  }


  // ================================================================ v5: la compañía en marcha, habilidades y creadores
  // Sprites del juego: tiras de fotogramas de 64×64 (caminar, quieto, atacar) de assets/img/classes.
  const sheet = (id, anim) => `assets/img/classes/${anim === 'walk' ? id : `${id}-${anim}`}.png`;
  const SAYINGS = {
    knight: '¡Por el reino!', royal: '¡Firmes, guardia!', crusader: '¡La luz me guía!', dark: '¡Más sangre!',
    merc: '¿Cuánto pagan?', mage: '¡Bola de fuego!', blade: '¡En guardia!', paladin: '¡Que la fe te cure!',
    ranger: '¡Ni lo verás venir!', samurai: '¡Por el honor!',
  };

  /** Un sprite animado sobre un elemento: anim(nombre, fotogramas, fps, bucle, alTerminar). */
  function spriteOn(el, id, size) {
    let anim = '', n = 1, fps = 8, loop = true, f = 0, acc = 0, done = null;
    const api = {
      /** Cambia de personaje (el explorador de habilidades reutiliza el mismo elemento para todas las clases). */
      setId(newId) { if (newId !== id) { id = newId; anim = ''; } },
      play(name, frames, speed = 8, isLoop = true, onEnd = null) {
        if (anim === name && isLoop && loop) return;
        anim = name; n = Math.max(1, frames || 1); fps = speed; loop = isLoop; done = onEnd; f = 0; acc = 0;
        el.style.backgroundImage = `url("${sheet(id, name)}")`;
        el.style.backgroundSize = `${n * size()}px ${size()}px`;
        draw();
      },
      tick(dt) {
        if (reduceMotion || n <= 1) return;
        acc += dt;
        while (acc >= 1 / fps) {
          acc -= 1 / fps; f++;
          if (f >= n) { if (loop) f = 0; else { f = n - 1; const cb = done; done = null; if (cb) cb(); break; } }
        }
        draw();
      },
    };
    function draw() { el.style.backgroundPositionX = `${-f * size()}px`; }
    return api;
  }

  fetch('assets/data/classes.json').then((r) => r.json()).then((FR) => {
    const fr = (id, a) => (FR[id] && FR[id][a]) || 1;

    // ---------------------------------------------------------------- el desfile
    const road = $('[data-parade]');
    if (road) {
      const walkers = HEROES.map((h, i) => {
        const el = document.createElement('button');
        el.type = 'button';
        el.className = 'walker';
        el.setAttribute('aria-label', `${h.name}: hacer que ataque`);
        const bubble = document.createElement('span');
        bubble.className = 'walker__bubble';
        el.append(bubble);
        road.append(el);
        const size = () => el.clientHeight || 96;
        const w = { h, el, bubble, s: spriteOn(el, h.id, size), x: 0, speed: 34 + (i % 4) * 9, state: 'walk', until: 0 };
        w.x = (i + Math.random() * 0.6) * (road.clientWidth / HEROES.length) - 40;   // already spread along the road
        w.s.play('walk', fr(h.id, 'walk'), 9);
        el.addEventListener('click', () => strike(w, true));
        return w;
      });

      function strike(w, talk) {
        if (w.state === 'attack') return;
        w.state = 'attack';
        w.s.play('attack', fr(w.h.id, 'attack'), 12, false, () => {
          w.state = 'rest'; w.until = performance.now() + 450;
          w.s.play('idle', fr(w.h.id, 'idle'), 4);
        });
        if (talk) {
          w.bubble.textContent = SAYINGS[w.h.id] || '¡Adelante!';
          w.el.classList.remove('is-talking'); void w.el.offsetWidth; w.el.classList.add('is-talking');
          Sound.sfx('swing', 0.6);
        }
      }

      let last = 0, visible = false;
      new IntersectionObserver((en) => { visible = en[0].isIntersecting; }).observe(road);
      function step(t) {
        const dt = last ? Math.min(0.05, (t - last) / 1000) : 0; last = t;
        if (visible) {
          const W = road.clientWidth;
          for (const w of walkers) {
            if (w.state === 'walk' && !reduceMotion) {
              w.x += w.speed * dt;
              if (w.x > W + 40) w.x = -140 - Math.random() * 200;
              if (Math.random() < dt / 9) strike(w, Math.random() < 0.35);       // de vez en cuando, un tajo al aire
            } else if (w.state === 'rest' && t >= w.until) {
              w.state = 'walk'; w.s.play('walk', fr(w.h.id, 'walk'), 9);
            }
            w.el.style.transform = `translateX(${Math.round(reduceMotion ? (walkers.indexOf(w) + 0.5) * W / walkers.length - 48 : w.x)}px)`;
            w.s.tick(dt);
          }
        }
        requestAnimationFrame(step);
      }
      requestAnimationFrame(step);
    }

    // ---------------------------------------------------------------- avatares de los creadores
    $$('[data-creator]').forEach((el) => {
      const id = el.dataset.creator;
      const s = spriteOn(el, id, () => el.clientHeight || 128);
      s.play('idle', fr(id, 'idle'), 4);
      let last = 0;
      const loop = (t) => { s.tick(last ? (t - last) / 1000 : 0); last = t; requestAnimationFrame(loop); };
      requestAnimationFrame(loop);
      el.addEventListener('mouseenter', () => s.play('attack', fr(id, 'attack'), 12, false, () => s.play('idle', fr(id, 'idle'), 4)));
    });

    // ---------------------------------------------------------------- explorador de habilidades
    const tabs = $('[data-skill-tabs]');
    if (!tabs) return;
    fetch('assets/data/skills.json').then((r) => r.json()).then((SK) => {
      const spriteEl = $('[data-skill-sprite]');
      const hero = spriteOn(spriteEl, 'knight', () => spriteEl.clientHeight || 192);
      let last = 0;
      const loop = (t) => { hero.tick(last ? (t - last) / 1000 : 0); last = t; requestAnimationFrame(loop); };
      requestAnimationFrame(loop);
      let cur = 0;

      HEROES.forEach((h, i) => {
        const b = document.createElement('button');
        b.type = 'button'; b.className = 'skills__tab'; b.setAttribute('role', 'tab');
        const face = document.createElement('span'); face.className = 'skills__face';
        face.style.backgroundImage = `url("${sheet(h.id, 'idle')}")`;
        const label = document.createElement('span'); label.textContent = h.name;
        b.append(face, label);
        b.addEventListener('click', () => { show(i); Sound.sfx('select', 0.5); });
        tabs.append(b);
      });

      function card(sk) {
        const c = document.createElement('article');
        c.className = 'skill-card';
        const t = document.createElement('h4'); t.textContent = sk.name;
        const d = document.createElement('p'); d.className = 'skill-card__desc'; d.textContent = sk.desc;
        const u = document.createElement('p'); u.className = 'skill-card__use'; u.textContent = sk.use;
        c.append(t, d, u);
        c.addEventListener('mouseenter', () => {
          const id = HEROES[cur].id;
          hero.play('attack', fr(id, 'attack'), 12, false, () => hero.play('idle', fr(id, 'idle'), 4));
        });
        return c;
      }

      function show(i) {
        cur = (i + HEROES.length) % HEROES.length;
        const h = HEROES[cur], data = SK[h.id];
        $$('.skills__tab', tabs).forEach((b, k) => b.setAttribute('aria-selected', String(k === cur)));
        $('[data-skill-name]').textContent = h.name;
        $('[data-skill-perk]').textContent = h.perk;
        spriteEl.setAttribute('aria-label', h.name);
        hero.setId(h.id);
        hero.play('idle', fr(h.id, 'idle'), 4);
        $$('[data-band]').forEach((band) => {
          band.replaceChildren(...(data ? data.actives.filter((a) => a.band === band.dataset.band).map(card) : []));
        });
        const list = $('[data-skill-passives]');
        list.replaceChildren(...(data ? data.passives : []).map((p) => { const li = document.createElement('li'); li.textContent = p; return li; }));
      }
      show(0);
    }).catch(() => {});
  }).catch(() => {});

  $$('[data-year]').forEach((el) => { el.textContent = String(new Date().getFullYear()); });
})();
