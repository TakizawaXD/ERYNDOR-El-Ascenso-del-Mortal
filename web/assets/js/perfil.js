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
  let bosses = null;
  const roster = () => (bosses = bosses || fetch('assets/data/jefes.json?v=33').then((r) => r.json()));
  /** Todos los jefes del juego, por lugares: a color los que han caído, en silueta los que siguen en pie. */
  async function trophies(g) {
    const flags = g.flags || [], hunt = g.huntKills || [], root = $('[data-trophies]'), d = await roster();
    const won = (f) => (f.startsWith('caza:') ? hunt.some((h) => h.id === f.slice(5) && h.n > 0) : flags.includes(f));
    const all = d.groups.flatMap((x) => x[1]), down = all.filter((x) => won(x[0])).length;
    $('[data-boss-total]').textContent = `${down} de ${all.length} vencidos`;
    document.querySelectorAll('[data-boss-count]').forEach((e) => { e.textContent = `${down}/${all.length}`; });
    root.replaceChildren(...d.groups.map(([title, list]) => {
      const part = el('div', 'realm'), head = el('h3', null, title), ul = el('ul');
      head.append(el('span', null, `${list.filter((x) => won(x[0])).length}/${list.length}`));
      ul.append(...list.map(([flag, name, place, i]) => {
        const [x, y, w, h] = d.pics[i], k = h > 90 ? 1 : Math.min(112 / h, 140 / w, 4.6), li = el('li', won(flag) ? 'is-won' : ''), box = el('div', 'trophy'), pic = el('i');
        Object.assign(pic.style, { width: `${w * k}px`, height: `${h * k}px`, left: `calc(50% - ${Math.round(w * k / 2)}px)`, backgroundImage: 'url("assets/img/jefes.webp?v=33")', backgroundSize: `${d.size[0] * k}px ${d.size[1] * k}px`, backgroundPosition: `${-x * k}px ${-y * k}px` });
        box.append(pic); li.append(box, el('b', null, name), el('small', null, place), el('em', null, won(flag) ? 'Vencido' : 'En pie')); return li;
      }));
      part.append(head, ul); return part;
    }));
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
      const r = saves.find((x) => x.slot === i), on = Boolean(r) && i === current, b = el('button', 'slot');
      b.type = 'button';
      b.disabled = !r;
      b.setAttribute('aria-pressed', String(on));
      const face = el('span', 'slot__face');
      if (r && CLASSES[r.class_id]) face.style.backgroundImage = `url("assets/img/classes/${r.class_id}-idle.png?v=35")`;
      const txt = el('span', 'slot__txt');
      txt.append(el('b', null, r ? (r.hero || CLASSES[r.class_id] || 'Héroe') : 'Pedestal libre'), el('small', null, r ? `${CLASSES[r.class_id] || 'Héroe'}, nivel ${r.level}` : `Ranura ${i + 1}`));
      b.append(face, txt);
      if (r) b.addEventListener('click', () => { if (i === current) { window.Sala.hit(); return; } current = i; slots(); detail(); });
      nav.append(b);
    }
    window.Sala.set([0, 1, 2].map((i) => { const r = saves.find((x) => x.slot === i); return r ? (CLASSES[r.class_id] ? r.class_id : 'knight') : null; }), current);
  }

  function detail() {
    const r = saves.find((x) => x.slot === current);
    document.querySelectorAll('[data-detail]').forEach((e) => { e.hidden = !r; });
    if (!r) return;
    const g = r.game || {};

    // resumen
    const flags = g.flags || [];
    const regions = flags.filter((f) => f.startsWith('region_')).length;
    const ach = g.achView || [];
    const when = new Date(r.updated_at).toLocaleString('es', { dateStyle: 'long', timeStyle: 'short' });
    $('[data-hero-name]').textContent = r.hero || CLASSES[r.class_id] || 'Héroe';
    $('[data-hero-line]').textContent = `${CLASSES[r.class_id] || 'Héroe'} de nivel ${r.level}. Guardada el ${when}.`;
    const stats = [['Días vividos', r.day], ['Enemigos', g.kills], ['Monedas', g.coins], ['Cofres abiertos', g.chestsOpened], ['Regiones', `${Math.min(10, regions)}/10`]];
    $('[data-stats]').replaceChildren(...stats.map(([k, v]) => { const li = el('li'); li.append(el('b', null, typeof v === 'number' ? v.toLocaleString('es') : String(v ?? '—')), el('span', null, k)); return li; }));
    const li = el('li'), link = el('a'); link.href = '#jefes'; link.append(el('b'), el('span', null, 'Jefes vencidos')); link.firstChild.dataset.bossCount = ''; li.append(link); $('[data-stats]').append(li);
    trophies(g).catch(() => {});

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

  /** Quien entró con Google y saltó ese paso aún no tiene contraseña con la que entrar en el juego. */
  function gamePass(user, s) {
    const app = user.app_metadata || {}, from = app.providers || [app.provider], f = $('[data-gamepass]'), msg = $('[data-gamepass-msg]');
    if (!from.includes('google') || from.includes('email') || (user.user_metadata || {}).game_password) return;
    f.hidden = false;
    f.addEventListener('submit', async (e) => {
      e.preventDefault(); const password = f.password.value, b = $('button', f); if (password.length < 8) { msg.textContent = 'Usa al menos 8 caracteres.'; return; }
      b.disabled = true; msg.textContent = 'Guardando…';
      try { const u = await call('/auth/v1/user', { method: 'PUT', token: s.access, body: { password, data: { game_password: true } } }); s.user = u; save(s); f.reset(); $('.gamepass__row', f).hidden = true; msg.textContent = 'Listo. Ya puedes entrar en el juego con tu correo y esa contraseña.'; } catch { msg.textContent = 'No se pudo guardar. Prueba con otra contraseña, más larga y con números.'; }
      b.disabled = false;
    });
  }
  $('[data-copy]').addEventListener('click', async () => { const l = $('[data-copy-label]'); try { await navigator.clipboard.writeText($('[data-friend]').textContent); l.textContent = 'Copiado'; } catch { l.textContent = 'Cópialo a mano'; } setTimeout(() => { l.textContent = 'Copiar'; }, 1800); });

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
    document.querySelectorAll('[data-email]').forEach((e) => { e.textContent = user.email || '—'; });
    gamePass(user, s);
    $('[data-since]').textContent = user.created_at ? new Date(user.created_at).toLocaleDateString('es', { dateStyle: 'long' }) : '—';
    let name = (user.user_metadata && user.user_metadata.username) || 'Aventurero';
    try {
      const p = await call(`/rest/v1/profiles?select=username&id=eq.${encodeURIComponent(user.id)}`, { token: s.access });
      if (p && p[0] && p[0].username) name = p[0].username;
    } catch { /* se queda el del registro */ }
    $('[data-username]').textContent = name;
    try {
      const code = await call('/rest/v1/rpc/my_friend_code', { method: 'POST', body: {}, token: s.access });
      if (code) { $('[data-friend]').textContent = code; $('[data-copy]').disabled = false; }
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
current = 1;
      $('[data-begin]').hidden = !$('[data-empty]').hidden;
      trophies({}).catch(() => {});
    }
    slots();
    detail();
    $('#contenido').setAttribute('aria-busy', 'false');
  })();
})();
