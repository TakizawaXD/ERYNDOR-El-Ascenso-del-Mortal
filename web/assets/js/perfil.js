/* ERYNDOR · Mi perfil: la cuenta, los héroes guardados en la nube, sus misiones pendientes y sus logros.
   Las misiones y los logros vienen dentro de la partida (el juego escribe un resumen legible al guardar). */
(() => {
  'use strict';
  const C = window.ERYNDOR || {};
  const API = C.supabaseUrl, KEY = C.supabaseKey;
  const STORE = 'eryndor_session';
  const $ = (s, r = document) => r.querySelector(s);
  const el = (tag, cls, text) => { const e = document.createElement(tag); if (cls) e.className = cls; if (text != null) e.textContent = text; return e; };

  const CLASSES = {
    knight: 'Caballero', royal: 'Caballero Real', crusader: 'Cruzado', dark: 'Guerrero del Hacha', merc: 'Mercenario',
    mage: 'Mago', blade: 'Espadachina', paladin: 'Sacerdotisa', ranger: 'Arquera', samurai: 'Samurái',
  };
  const BOSSES = ['boss_I', 'boss_K', 'boss_Q', 'boss_F', 'boss_D'];
  const KINDS = { main: 'Historia', side: 'Secundarias', contract: 'Encargos de los aldeanos' };

  // ------------------------------------------------------------------ API y sesión (la misma que la página de cuenta)
  async function call(path, { method = 'GET', body, token } = {}) {
    const res = await fetch(API + path, {
      method,
      headers: { apikey: KEY, 'Content-Type': 'application/json', ...(token ? { Authorization: `Bearer ${token}` } : {}) },
      body: body ? JSON.stringify(body) : undefined,
    });
    const text = await res.text();
    let data = null;
    try { data = text ? JSON.parse(text) : null; } catch { data = text; }
    if (!res.ok) { const e = new Error(String(res.status)); e.status = res.status; throw e; }
    return data;
  }
  const load = () => { try { return JSON.parse(localStorage.getItem(STORE)); } catch { return null; } };
  const save = (s) => localStorage.setItem(STORE, JSON.stringify(s));
  const forget = () => localStorage.removeItem(STORE);
  async function session() {
    let s = load();
    if (!s) return null;
    if (Date.now() > s.until - 60000) {
      try {
        const d = await call('/auth/v1/token?grant_type=refresh_token', { method: 'POST', body: { refresh_token: s.refresh } });
        s = { access: d.access_token, refresh: d.refresh_token, until: Date.now() + (d.expires_in || 3600) * 1000, user: d.user };
        save(s);
      } catch { forget(); return null; }
    }
    return s;
  }
  const toLogin = () => location.replace('cuenta.html#entrar');

  // ------------------------------------------------------------------ dibujo
  function sprite(id) {
    const node = $('[data-sprite]');
    const url = `assets/img/classes/${CLASSES[id] ? id : 'knight'}.png`;
    const img = new Image();
    img.onload = () => {
      node.style.setProperty('--frames', String(Math.max(1, Math.round(img.naturalWidth / img.naturalHeight))));
      node.style.backgroundImage = `url("${url}")`;
    };
    img.src = url;
  }

  function bar(n, goal) {
    const b = el('span', 'pbar');
    const f = el('span');
    f.style.width = `${Math.round(Math.min(1, goal > 0 ? n / goal : 0) * 100)}%`;
    b.append(f);
    return b;
  }

  let saves = [];
  let current = 0;

  function slots() {
    const nav = $('[data-slots]');
    nav.replaceChildren();
    for (let i = 0; i < 3; i++) {
      const r = saves.find((x) => x.slot === i);
      const b = el('button', 'slot');
      b.type = 'button';
      b.disabled = !r;
      b.setAttribute('aria-pressed', String(i === current));
      const face = el('span', 'slot__face');
      if (r && CLASSES[r.class_id]) face.style.backgroundImage = `url("assets/img/classes/${r.class_id}-idle.png")`;
      const txt = el('span', 'slot__txt');
      txt.append(el('b', null, r ? (r.hero || CLASSES[r.class_id] || 'Héroe') : 'Ranura vacía'),
        el('small', null, r ? `${CLASSES[r.class_id] || 'Héroe'} · Nv ${r.level}` : `Ranura ${i + 1}`));
      b.append(face, txt);
      if (r) b.addEventListener('click', () => { current = i; slots(); detail(); });
      nav.append(b);
    }
  }

  function detail() {
    const r = saves.find((x) => x.slot === current);
    $('[data-detail]').hidden = !r;
    if (!r) return;
    const g = r.game || {};
    sprite(r.class_id);

    // resumen
    const flags = g.flags || [];
    const regions = flags.filter((f) => f.startsWith('region_')).length;
    const bosses = BOSSES.filter((b) => flags.includes(b)).length;
    const ach = g.achView || [];
    const when = new Date(r.updated_at).toLocaleString('es', { dateStyle: 'medium', timeStyle: 'short' });
    const stats = [
      ['Clase', CLASSES[r.class_id] || '—'], ['Nivel', r.level], ['Día', r.day], ['Monedas', g.coins ?? '—'],
      ['Enemigos', g.kills ?? '—'], ['Jefes', `${bosses}/${BOSSES.length}`], ['Cofres', g.chestsOpened ?? '—'],
      ['Regiones', `${regions}/10`], ['Logros', ach.length ? `${ach.filter((a) => a.got).length}/${ach.length}` : '—'], ['Guardada', when],
    ];
    const ul = $('[data-stats]');
    ul.replaceChildren(...stats.map(([k, v]) => { const li = el('li', 'stat'); li.append(el('span', 'stat__k', k), el('b', 'stat__v', String(v))); return li; }));

    // misiones
    const box = $('[data-quests]');
    box.replaceChildren();
    const journal = g.journal;
    if (!journal) box.append(el('p', 'profile__hint', 'Guarda la partida en el juego (versión 1.0.5 o posterior) para ver aquí tus misiones.'));
    else if (journal.length === 0) box.append(el('p', 'profile__hint', '¡No te queda nada pendiente! Has completado todas las misiones.'));
    else {
      for (const kind of Object.keys(KINDS)) {
        const list = journal.filter((q) => q.kind === kind);
        if (!list.length) continue;
        box.append(el('h3', 'quests__group', KINDS[kind]));
        const ol = el('ul', 'quests');
        for (const q of list) {
          const li = el('li', `quest quest--${kind}`);
          const head = el('div', 'quest__head');
          head.append(el('b', 'quest__title', q.title));
          if (q.goal > 1) head.append(el('span', 'quest__count', `${q.n}/${q.goal}`));
          li.append(head, el('p', 'quest__desc', q.desc));
          if (q.goal > 1) li.append(bar(q.n, q.goal));
          ol.append(li);
        }
        box.append(ol);
      }
    }

    // logros
    const wrap = $('[data-achievements]');
    wrap.replaceChildren();
    const got = ach.filter((a) => a.got).length;
    $('[data-ach-total]').textContent = ach.length ? `${got} de ${ach.length} · ${Math.round((got / ach.length) * 100)}%` : '';
    $('[data-ach-bar]').style.width = ach.length ? `${(got / ach.length) * 100}%` : '0';
    if (!ach.length) { wrap.append(el('p', 'profile__hint', 'Los logros aparecen aquí cuando guardas en el juego (versión 1.0.5 o posterior).')); return; }
    const groups = [...new Set(ach.map((a) => a.group))];
    for (const grp of groups) {
      wrap.append(el('h3', 'quests__group', grp));
      const grid = el('ul', 'ach');
      for (const a of ach.filter((x) => x.group === grp)) {
        const li = el('li', a.got ? 'ach__item is-got' : 'ach__item');
        li.append(el('span', 'ach__icon', a.got ? '✦' : '?'));
        const t = el('div', 'ach__txt');
        t.append(el('b', null, a.name), el('small', null, a.desc));
        if (!a.got && a.goal > 1) { const p = el('div', 'ach__prog'); p.append(bar(a.n, a.goal), el('span', null, `${a.n}/${a.goal}`)); t.append(p); }
        li.append(t);
        grid.append(li);
      }
      wrap.append(grid);
    }
  }

  function empty(text) { const p = $('[data-empty]'); p.textContent = text; p.hidden = false; }

  // ------------------------------------------------------------------ al abrir
  $('[data-logout]').addEventListener('click', async () => {
    const s = load();
    forget();
    if (s) { try { await call('/auth/v1/logout', { method: 'POST', token: s.access }); } catch { /* ya está fuera */ } }
    location.replace('cuenta.html#entrar');
  });

  (async () => {
    if (!API || !KEY) { empty('La conexión con el servidor no está configurada.'); return; }
    const s = await session();
    if (!s) { toLogin(); return; }
    let user = s.user || {};
    try { user = await call('/auth/v1/user', { token: s.access }); s.user = user; save(s); } catch (e) { if (e.status === 401) { forget(); toLogin(); return; } }
    $('[data-email]').textContent = user.email || '—';
    $('[data-since]').textContent = user.created_at ? new Date(user.created_at).toLocaleDateString('es', { dateStyle: 'long' }) : '—';
    let name = (user.user_metadata && user.user_metadata.username) || 'Aventurero';
    try {
      const p = await call(`/rest/v1/profiles?select=username&id=eq.${encodeURIComponent(user.id)}`, { token: s.access });
      if (p && p[0] && p[0].username) name = p[0].username;
    } catch { /* se queda el del registro */ }
    $('[data-username]').textContent = name;
    try {
      const code = await call('/rest/v1/rpc/my_friend_code', { method: 'POST', body: {}, token: s.access });
      if (code) $('[data-friend]').textContent = code;
    } catch { /* aún sin códigos de amigo en el servidor */ }
    document.title = `${name} · ERYNDOR`;

    try {
      const rows = await call('/rest/v1/cloud_saves?select=slot,data,hero,class_id,level,day,updated_at&order=slot', { token: s.access });
      saves = (rows || []).map((r) => { let game = null; try { game = JSON.parse(r.data); } catch { /* partida ilegible */ } return { ...r, game }; });
    } catch { empty('No se pudieron leer tus partidas ahora mismo. Prueba a recargar la página.'); }
    $('[data-count]').textContent = `${saves.length} de 3`;
    if (saves.length) {
      const newest = [...saves].sort((a, b) => new Date(b.updated_at) - new Date(a.updated_at))[0];
      current = newest.slot;
    } else {
      sprite('knight');
      if ($('[data-empty]').hidden) empty('Aún no tienes partidas en la nube. Inicia sesión en el juego (Opciones → Cuenta) con este correo y guarda: tu héroe, sus misiones y sus logros aparecerán aquí.');
    }
    slots();
    detail();
    $('#contenido').setAttribute('aria-busy', 'false');
  })();
})();
