/* ERYNDOR · Tu cuenta: entrar, crear cuenta, recuperar contraseña y ver tus partidas en la nube.
   Habla con Supabase por su API REST (sin librerías): /auth/v1 para la cuenta y /rest/v1 para los datos. */
(() => {
  'use strict';
  const C = window.ERYNDOR || {};
  const API = C.supabaseUrl, KEY = C.supabaseKey;
  const HERE = `${location.origin}${location.pathname}`;
  const STORE = 'eryndor_session';
  const $ = (s, r = document) => r.querySelector(s);
  const $$ = (s, r = document) => [...r.querySelectorAll(s)];

  const CLASSES = {
    knight: 'Caballero', royal: 'Caballero Real', crusader: 'Cruzado', dark: 'Guerrero del Hacha', merc: 'Mercenario',
    mage: 'Mago', blade: 'Espadachina', paladin: 'Sacerdotisa', ranger: 'Arquera', samurai: 'Samurái',
  };

  // ------------------------------------------------------------------ API
  async function call(path, { method = 'GET', body, token, headers = {} } = {}) {
    const res = await fetch(API + path, {
      method,
      headers: { apikey: KEY, 'Content-Type': 'application/json', ...(token ? { Authorization: `Bearer ${token}` } : {}), ...headers },
      body: body ? JSON.stringify(body) : undefined,
    });
    const text = await res.text();
    let data = null;
    try { data = text ? JSON.parse(text) : null; } catch { data = text; }
    if (!res.ok) { const e = new Error(errorText(data, res.status)); e.status = res.status; throw e; }
    return data;
  }

  /** Los errores de Supabase, en castellano. */
  function errorText(d, status) {
    const raw = (d && (d.msg || d.error_description || d.message || d.error)) || '';
    const m = String(raw).toLowerCase();
    if (m.includes('nombre ocupado')) return 'Ese nombre ya tiene dueño. Elige otro.';
    if (m.includes('should be different')) return 'Esa ya es tu contraseña. Escribe otra o pulsa «Ahora no».';
    if (m.includes('reauthentication')) return 'Por seguridad, vuelve a entrar con Google y prueba otra vez.';
    if (m.includes('invalid login')) return 'Correo o contraseña incorrectos. Si creaste la cuenta con Google, entra con el botón de Google.';
    if (m.includes('email not confirmed')) return 'Todavía no confirmaste tu correo: abre el enlace que te enviamos.';
    if (m.includes('already registered') || m.includes('already been registered')) return 'Ya existe una cuenta con ese correo.';
    if (m.includes('password should be') || m.includes('weak')) return 'La contraseña es demasiado débil (mínimo 8 caracteres).';
    if (m.includes('rate limit') || status === 429) return 'Demasiados intentos. Espera un minuto y vuelve a probar.';
    if (m.includes('invalid email') || m.includes('unable to validate email')) return 'Ese correo no parece válido.';
    if (m.includes('signups not allowed')) return 'Ahora mismo no se pueden crear cuentas.';
    if (status >= 500) return 'El servidor no responde. Prueba de nuevo en un momento.';
    return raw ? `No se pudo: ${raw}` : 'Algo salió mal. Prueba de nuevo.';
  }

  // ------------------------------------------------------------------ sesión
  const save = (s) => localStorage.setItem(STORE, JSON.stringify(s));
  const load = () => { try { return JSON.parse(localStorage.getItem(STORE)); } catch { return null; } };
  const forget = () => localStorage.removeItem(STORE);
  const fromAuth = (d) => ({ access: d.access_token, refresh: d.refresh_token, until: Date.now() + (d.expires_in || 3600) * 1000, user: d.user });

  async function session() {
    let s = load();
    if (!s) return null;
    if (Date.now() > s.until - 60000) {
      try { s = fromAuth(await call('/auth/v1/token?grant_type=refresh_token', { method: 'POST', body: { refresh_token: s.refresh } })); save(s); }
      catch { forget(); return null; }
    }
    return s;
  }

  // ------------------------------------------------------------------ vistas
  const views = $$('[data-view]');
  let googleOn = false;
  function show(name, focus = true) {
    views.forEach((v) => { v.hidden = v.dataset.view !== name; });
    const tabbed = name === 'login' || name === 'register';
    $('[data-tabs]').hidden = !tabbed;
    $('[data-google]').hidden = !(tabbed && googleOn);
    $$('[data-tab]').forEach((t) => t.setAttribute('aria-selected', String(t.dataset.tab === name)));
    $('[data-title]').textContent = { login: 'Entrar', register: 'Crear cuenta', forgot: 'Recuperar acceso', reset: 'Contraseña nueva', welcome: 'Te damos la bienvenida', notice: 'ERYNDOR', authorized: '¡Cuenta autorizada!', profile: 'Tu cuenta' }[name] || 'Tu cuenta';
    $('[data-lead]').hidden = !tabbed;
    $$('[data-msg]').forEach((m) => { m.textContent = ''; m.className = 'account__msg'; });
    sprite(name === 'register' ? 'mage' : name === 'profile' || name === 'authorized' ? 'samurai' : 'knight');
    const first = $(`[data-view="${name}"] input`);
    if (focus && first && matchMedia('(pointer: fine)').matches) first.focus();
  }
  function notice(text) { $('[data-notice]').textContent = text; show('notice'); }
  function msg(form, text, ok = false) { const m = $('[data-msg]', form); m.textContent = text; m.className = `account__msg ${ok ? 'is-ok' : 'is-bad'}`; }
  function busy(form, on) { const b = $('.account__submit', form); if (b) { b.disabled = on; b.classList.toggle('is-busy', on); } }

  $$('[data-tab]').forEach((t) => t.addEventListener('click', () => { show(t.dataset.tab); history.replaceState(null, '', t.dataset.tab === 'register' ? '#registro' : '#entrar'); }));
  $$('[data-go]').forEach((b) => b.addEventListener('click', () => (b.dataset.go === 'profile' ? profile() : show(b.dataset.go))));

  // el héroe que acompaña al formulario (tiras de 64x64 de assets/img/classes)
  function sprite(id) {
    const el = $('[data-sprite]');
    if (el.dataset.id === id) return;
    el.dataset.id = id;
    const url = `assets/img/classes/${id}.png?v=35`;
    const img = new Image();
    img.onload = () => {
      if (el.dataset.id !== id) return;
      el.style.setProperty('--frames', String(Math.max(1, Math.round(img.naturalWidth / img.naturalHeight))));
      el.style.backgroundImage = `url("${url}")`;
    };
    img.src = url;
  }

  // ------------------------------------------------------------------ entrar
  $('[data-view="login"]').addEventListener('submit', async (e) => {
    e.preventDefault();
    const f = e.currentTarget, email = f.email.value.trim(), password = f.password.value;
    if (!email || !password) return msg(f, 'Escribe tu correo y tu contraseña.');
    busy(f, true);
    try {
      save(fromAuth(await call('/auth/v1/token?grant_type=password', { method: 'POST', body: { email, password } })));
      f.reset();
      await profile();
    } catch (err) { msg(f, err.message); } finally { busy(f, false); }
  });

  // un campo se marca en rojo solo si lo dejaste mal escrito (al salir de él o al enviar), y se limpia al corregirlo
  function check(input) { input.classList.toggle('is-bad', input.value !== '' && !input.checkValidity()); }
  $$('.field__input').forEach((i) => {
    i.addEventListener('blur', () => check(i));
    i.addEventListener('input', () => { if (i.classList.contains('is-bad')) check(i); });
  });
  $$('form.account__form').forEach((f) => f.addEventListener('reset', () => $$('.field__input', f).forEach((i) => i.classList.toggle('is-bad', false))));
  function bad(f, name, text) { f[name].classList.add('is-bad'); f[name].focus(); return msg(f, text); }

  // ------------------------------------------------------------------ crear cuenta
  const NAME_OK = /^[A-Za-z0-9_]{3,16}$/;
  let nameTimer = 0;
  const regForm = $('[data-view="register"]');
  regForm.username.addEventListener('input', () => {
    clearTimeout(nameTimer);
    const hint = $('[data-name-hint]'), v = regForm.username.value.trim();
    hint.className = 'field__hint';
    if (!v) { hint.textContent = ''; return; }
    if (!NAME_OK.test(v)) { hint.textContent = v.length < 3 ? '' : 'Solo letras, números o _ (de 3 a 16).'; if (hint.textContent) hint.classList.add('is-bad'); return; }
    nameTimer = setTimeout(async () => {
      try {
        const free = await call('/rest/v1/rpc/username_available', { method: 'POST', body: { p_username: v } });
        if (regForm.username.value.trim() !== v) return;
        hint.textContent = free ? `«${v}» está libre.` : `«${v}» ya tiene dueño. Prueba otro.`;
        hint.classList.add(free ? 'is-ok' : 'is-bad');
      } catch { /* sin conexión: lo dirá al registrar */ }
    }, 350);
  });

  regForm.addEventListener('submit', async (e) => {
    e.preventDefault();
    const f = e.currentTarget;
    const username = f.username.value.trim(), email = f.email.value.trim(), password = f.password.value;
    if (!NAME_OK.test(username)) return bad(f, 'username', 'El nombre de aventurero debe tener de 3 a 16 letras, números o _.');
    if (!email.includes('@')) return bad(f, 'email', 'Escribe un correo válido.');
    if (password.length < 8) return bad(f, 'password', 'La contraseña necesita al menos 8 caracteres.');
    if (password !== f.password2.value) return bad(f, 'password2', 'Las dos contraseñas no coinciden.');
    busy(f, true);
    try {
      try {
        const free = await call('/rest/v1/rpc/username_available', { method: 'POST', body: { p_username: username } });
        if (free === false) { msg(f, `«${username}» ya tiene dueño. Elige otro nombre.`); return; }
      } catch { /* si la comprobación falla, el servidor pondrá un nombre libre parecido */ }
      const d = await call(`/auth/v1/signup?redirect_to=${encodeURIComponent(HERE + '#confirmada')}`, {
        method: 'POST', body: { email, password, data: { username } },
      });
      f.reset();
      if (d && d.access_token) { save(fromAuth(d)); await profile(); return; }   // sin confirmación por correo
      notice(`¡Cuenta forjada, ${username}! Te enviamos un correo a ${email}: abre el enlace para confirmarla y luego entra aquí o en el juego.`);
    } catch (err) { msg(f, err.message); } finally { busy(f, false); }
  });

  // ------------------------------------------------------------------ con Google (OAuth de Supabase)
  // el botón sale solo cuando el servidor tiene Google activado: así nunca lleva a una página de error
  call('/auth/v1/settings').then((s) => {
    googleOn = Boolean(s && s.external && s.external.google);
    const v = views.find((x) => !x.hidden);
    $('[data-google]').hidden = !(googleOn && v && (v.dataset.view === 'login' || v.dataset.view === 'register'));
  }).catch(() => { /* sin conexión: queda el correo */ });
  $('[data-google-go]').addEventListener('click', () => {
    location.assign(`${API}/auth/v1/authorize?provider=google&redirect_to=${encodeURIComponent(HERE)}`);
  });

  /** Primera vuelta desde Google: el juego entra con correo y contraseña, así que se elige aquí. */
  async function welcome(s) {
    const f = $('[data-view="welcome"]'), meta = s.user.user_metadata || {};
    let name = '';
    try { const p = await call(`/rest/v1/profiles?select=username&id=eq.${encodeURIComponent(s.user.id)}`, { token: s.access }); name = (p && p[0] && p[0].username) || ''; } catch { /* se queda sin nombre a la vista */ }
    const temporary = /^heroe_[0-9a-f]/.test(name);
    $('[data-welcome-name]').hidden = !temporary;
    f.username.value = temporary ? String(meta.given_name || meta.full_name || meta.name || '').normalize('NFD').replace(/[^A-Za-z0-9_]/g, '').slice(0, 16) : '';
    f.email.value = s.user.email || '';
    show('welcome');
  }
  $('[data-later]').addEventListener('click', () => profile());
  $('[data-view="welcome"]').addEventListener('submit', async (e) => {
    e.preventDefault();
    const f = e.currentTarget, rename = !$('[data-welcome-name]').hidden, username = f.username.value.trim(), password = f.password.value;
    if (rename && !NAME_OK.test(username)) return bad(f, 'username', 'El nombre debe tener de 3 a 16 letras, números o _.');
    if (password.length < 8) return bad(f, 'password', 'La contraseña necesita al menos 8 caracteres.');
    busy(f, true);
    try {
      const s = await session();
      if (!s) throw new Error('La sesión caducó. Vuelve a entrar con Google.');
      if (rename) await call('/rest/v1/rpc/choose_username', { method: 'POST', token: s.access, body: { p_username: username } });
      const u = await call('/auth/v1/user', { method: 'PUT', token: s.access, body: { password, data: { game_password: true, ...(rename ? { username } : {}) } } });
      s.user = u; save(s); f.reset();
      await profile();
    } catch (err) { msg(f, err.message); } finally { busy(f, false); }
  });

  // ------------------------------------------------------------------ olvidé / nueva contraseña
  $('[data-view="forgot"]').addEventListener('submit', async (e) => {
    e.preventDefault();
    const f = e.currentTarget, email = f.email.value.trim();
    if (!email.includes('@')) return msg(f, 'Escribe el correo de tu cuenta.');
    busy(f, true);
    try {
      await call(`/auth/v1/recover?redirect_to=${encodeURIComponent(HERE + '#nueva')}`, { method: 'POST', body: { email } });
      notice(`Si ${email} tiene cuenta, te llegará un correo con el enlace para cambiar la contraseña.`);
    } catch (err) { msg(f, err.message); } finally { busy(f, false); }
  });

  $('[data-view="reset"]').addEventListener('submit', async (e) => {
    e.preventDefault();
    const f = e.currentTarget, password = f.password.value;
    if (password.length < 8) return msg(f, 'Al menos 8 caracteres.');
    busy(f, true);
    try {
      const s = await session();
      if (!s) throw new Error('El enlace caducó. Pide otro desde «¿Olvidaste tu contraseña?».');
      await call('/auth/v1/user', { method: 'PUT', token: s.access, body: { password } });
      f.reset();
      await profile();
    } catch (err) { msg(f, err.message); } finally { busy(f, false); }
  });

  // ------------------------------------------------------------------ con sesión: perfil y partidas
  async function profile() {
    const s = await session();
    if (!s) { show('login'); return; }
    location.replace('perfil.html');           // la cuenta, los héroes, las misiones y los logros viven en «Mi perfil»
    return;
    show('profile', false);
    history.replaceState(null, '', '#cuenta');
    $('[data-email]').textContent = (s.user && s.user.email) || '—';
    const uid = s.user && s.user.id;
    try {
      const p = await call(`/rest/v1/profiles?select=username&id=eq.${encodeURIComponent(uid)}`, { token: s.access });
      $('[data-username]').textContent = (p && p[0] && p[0].username) || (s.user.user_metadata && s.user.user_metadata.username) || '—';
    } catch { $('[data-username]').textContent = (s.user.user_metadata && s.user.user_metadata.username) || '—'; }
    const list = $('[data-saves]');
    try {
      const rows = await call('/rest/v1/cloud_saves?select=slot,hero,class_id,level,day,updated_at&order=slot', { token: s.access });
      list.replaceChildren();
      for (let slot = 0; slot < 3; slot++) {
        const r = (rows || []).find((x) => x.slot === slot);
        const li = document.createElement('li');
        li.className = r ? 'saves__item' : 'saves__item saves__item--empty';
        const face = document.createElement('span'); face.className = 'saves__face';
        if (r && CLASSES[r.class_id]) face.style.backgroundImage = `url("assets/img/classes/${r.class_id}-idle.png?v=35")`;
        const txt = document.createElement('span'); txt.className = 'saves__txt';
        const name = document.createElement('b');
        const info = document.createElement('small');
        if (r) {
          name.textContent = r.hero || CLASSES[r.class_id] || 'Héroe';
          const when = new Date(r.updated_at).toLocaleString('es', { dateStyle: 'medium', timeStyle: 'short' });
          info.textContent = `${CLASSES[r.class_id] || 'Héroe'} · Nv ${r.level} · Día ${r.day} · guardada ${when}`;
        } else { name.textContent = 'Ranura vacía'; info.textContent = 'Aún no has subido una partida aquí.'; }
        txt.append(name, info);
        const num = document.createElement('span'); num.className = 'saves__num'; num.textContent = String(slot + 1);
        li.append(face, txt, num);
        list.append(li);
      }
    } catch {
      list.innerHTML = '<li class="saves__empty">No se pudieron leer tus partidas ahora mismo.</li>';
    }
  }

  $('[data-logout]').addEventListener('click', async () => {
    const s = load();
    forget();
    if (s) { try { await call('/auth/v1/logout', { method: 'POST', token: s.access }); } catch { /* ya está fuera */ } }
    history.replaceState(null, '', '#entrar');
    show('login');
  });

  // ------------------------------------------------------------------ al abrir la página
  (async () => {
    if (!API || !KEY) { show('login'); msg($('[data-view="login"]'), 'La conexión con el servidor no está configurada.'); return; }
    const h = new URLSearchParams(location.hash.replace(/^#/, ''));
    // vuelta desde un enlace del correo: Supabase deja la sesión en el #
    if (h.get('access_token')) {
      save(fromAuth({ access_token: h.get('access_token'), refresh_token: h.get('refresh_token'), expires_in: +h.get('expires_in') || 3600 }));
      try { const u = await call('/auth/v1/user', { token: h.get('access_token') }); const s = load(); s.user = u; save(s); } catch { /* seguirá con lo que hay */ }
      const type = h.get('type');
      history.replaceState(null, '', location.pathname);
      if (type === 'recovery') { show('reset'); return; }
      if (type === 'signup' || type === 'email' || type === 'invite' || type === 'magiclink') {
        const u = (load() || {}).user || {};
        $('[data-auth-name]').textContent = (u.user_metadata && u.user_metadata.username) || 'aventurero';
        show('authorized');
        return;
      }
      const s = load(), app = (s.user && s.user.app_metadata) || {};
      if (s.user && (app.providers || [app.provider]).includes('google') && !(app.providers || []).includes('email') && !(s.user.user_metadata || {}).game_password) { await welcome(s); return; }
      await profile();
      return;
    }
    if (h.get('error_description')) { history.replaceState(null, '', location.pathname); notice(`No se pudo entrar: ${h.get('error_description')}. Prueba de nuevo.`); return; }
    if (await session()) { await profile(); return; }
    show(location.hash === '#registro' ? 'register' : 'login', false);
  })();
})();
