/* ERYNDOR · la portada viva: las mismas capas y el mismo movimiento que la pantalla de título del juego
   (TitleScreen.cs y TitleLife.shader), en WebGL. Sin WebGL, o si se pide menos movimiento, queda la imagen quieta de debajo. */
(() => {
  'use strict';
  const hero = document.querySelector('.cover'), cv = document.querySelector('[data-cover]');
  if (!hero || !cv || matchMedia('(prefers-reduced-motion: reduce)').matches) return;
  const W = 1672, H = 941, tallMq = matchMedia('(max-aspect-ratio: 1/1)');
  const gl = cv.getContext('webgl', { alpha: false, antialias: false, powerPreference: 'low-power' });
  if (!gl) return;

  const QUAD = 'attribute vec2 a; void main() { gl_Position = vec4(a, 0., 1.); }';
  const LIFE = `precision highp float;
    uniform sampler2D pic, mov; uniform vec2 res; uniform float t, tall, dawn; uniform vec3 za, zb;   // zona: desplazamiento y escala
    const vec2 S = vec2(1672., 941.);
    float grid(float v) { return floor(v / 3. + .5) * 3.; }
    vec3 at(vec2 p, float z) {
      if (tall < .5) return texture2D(pic, p / S).rgb;
      if (z < .5) return texture2D(pic, clamp(p - vec2(86., 0.), vec2(1.), vec2(1035., 428.)) / vec2(1036., 1331.)).rgb;
      return texture2D(pic, (clamp(p - vec2(760., 40.), vec2(1.), vec2(911., 900.)) + vec2(0., 430.)) / vec2(1036., 1331.)).rgb;
    }
    vec3 life(vec2 p, float z) {
      vec2 m = clamp(p / S, .002, .998), q = p; m.y *= .5;
      vec3 a = texture2D(mov, m).rgb, b = texture2D(mov, m + vec2(0., .5)).rgb;
      float s = clamp(864. - p.x, 0., 200.);
      q.x -= grid(a.r * 3.5 * sin(t * 3. - s * .045));
      q.y -= grid(a.r * 8. * sin(t * 3.6 - s * .05 + .6));
      vec2 d = p - vec2(1316., 272.); float r = length(d) + .001, th = atan(d.y, d.x);
      q -= d / r * a.g * (8. * sin(th * 7. + t * 1.7) + 6. * sin(th * 12. - t * 2.6) + 5. * sin(th * 23. + t * 3.7));
      q.x -= b.b * 3.2 * sin(t * 1.5 + p.x * .021 + p.y * .013);
      vec2 f = vec2(b.r * 22. - b.g * 26., a.b * 46.);
      float k = a.b > .02 ? 1.1 : .07, p0 = fract(t * k), p1 = fract(t * k + .5);
      return mix(at(q - f * (p0 - .5), z), at(q - f * (p1 - .5), z), abs(p0 * 2. - 1.));
    }
    void main() {
      vec2 s = vec2(gl_FragCoord.x, res.y - gl_FragCoord.y); vec3 c;
      if (tall < .5) c = life((s - za.xy) / za.z, 0.);
      else {
        vec2 lp = (s - za.xy) / za.z, sp = (s - zb.xy) / zb.z; float w = smoothstep(430., 332., lp.y);
        c = vec3(.051, .027, .063); if (sp.y < 941. && w < 1.) c = mix(life(sp, 1.), c, smoothstep(765., 936., sp.y));
        if (w > 0.) c = mix(c, life(lp, 0.), w);
      }
      gl_FragColor = vec4(c * dawn, 1.);
    }`;
  const BITS_V = 'attribute vec2 a, u; attribute vec4 c; uniform vec2 res; varying vec2 v; varying vec4 k; void main() { v = u; k = c; gl_Position = vec4(a.x / res.x * 2. - 1., 1. - a.y / res.y * 2., 0., 1.); }';
  const BITS_F = `precision mediump float; uniform sampler2D pic; uniform vec2 size; uniform float sheen; varying vec2 v; varying vec4 k;
    void main() {
      if (v.x < 0.) { gl_FragColor = k; return; }
      vec4 c = texture2D(pic, v / size) * k;
      if (sheen > -900.) { vec2 l = v - vec2(4., 428.); c = vec4(1., .97, .85, c.a * .55 * (1. - smoothstep(18., 22., abs((l.x - sheen) * .9135 + (l.y - 96.) * .4067)))); }
      gl_FragColor = c;
    }`;
  const make = (v, f) => {
    const p = gl.createProgram();
    for (const [type, src] of [[gl.VERTEX_SHADER, v], [gl.FRAGMENT_SHADER, f]]) { const s = gl.createShader(type); gl.shaderSource(s, src); gl.compileShader(s); gl.attachShader(p, s); }
    gl.linkProgram(p); if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(p) || 'shader');
    const u = {}; for (let i = 0; i < gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS); i++) { const n = gl.getActiveUniform(p, i).name; u[n] = gl.getUniformLocation(p, n); }
    return { p, u, at: (n) => gl.getAttribLocation(p, n) };
  };
  const image = (src) => new Promise((ok, no) => { const i = new Image(); i.decoding = 'async'; i.onload = () => ok(i); i.onerror = no; i.src = src; });
  const texture = (im) => {
    const t = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, t);
    gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, false); gl.pixelStorei(gl.UNPACK_COLORSPACE_CONVERSION_WEBGL, gl.NONE);
    gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, im);
    for (const k of [gl.TEXTURE_WRAP_S, gl.TEXTURE_WRAP_T]) gl.texParameteri(gl.TEXTURE_2D, k, gl.CLAMP_TO_EDGE);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
    return t;
  };

  const DIR = 'assets/img/portada/', back = {}, rnd = (a, b) => a + Math.random() * (b - a);
  let sky, bits, full, dyn, mov, atlas, plan, t = 0, last = 0, raf = 0, seen = true, dead = false, ready = false;
  const stars = Array.from({ length: 24 }, () => ({ x: rnd(400, 1660), y: rnd(6, 100), p: rnd(0, 6.28), s: rnd(.8, 2.8) }));
  const light = (e) => Object.assign(e, { age: 0, life: rnd(5, 11), x: rnd(760, 1672), y: rnd(480, 960), vx: rnd(-70, -20), vy: rnd(14, 52) });
  const embers = Array.from({ length: 46 }, (_, i) => { const e = light({ size: i % 4 ? 3 : 6 }); e.age = Math.random() * e.life; e.x += e.vx * e.age; e.y -= e.vy * e.age; return e; });
  const buf = new Float32Array(90 * 48); let n = 0;

  async function setup() {
    const [m, a, j] = await Promise.all([image(`${DIR}mover.png`), image(`${DIR}capas.webp`), fetch('assets/data/portada.json').then((r) => r.json())]);
    sky = make(QUAD, LIFE); bits = make(BITS_V, BITS_F); mov = texture(m); atlas = texture(a); plan = j;
    full = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, full); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
    dyn = gl.createBuffer(); await scene(); ready = true; size(); play();
  }
  async function scene() {
    const k = tallMq.matches ? 'fondo-vertical' : 'fondo';
    if (!back[k]) back[k] = texture(await image(`${DIR}${k}.webp`));
  }
  /** Dónde cae la imagen: la misma cuenta que hace el juego (y que main.css para el menú). */
  function zones() {
    const w = cv.width, h = cv.height;
    if (tallMq.matches) { const kl = w / 1036, ks = w / 912; return { tall: 1, a: [-86 * kl, 0, kl], b: [-760 * ks, w * 250 / 780 - 40 * ks, ks] }; }
    const k = Math.min(Math.max(w / W, h / H), h / 700), a = [-Math.min((W * k - w) / 2, 66 * k), -(H * k - h) * .39, k];
    return { tall: 0, a, b: a };
  }
  function size() {
    const d = Math.min(devicePixelRatio || 1, 1.5), w = Math.round(cv.clientWidth * d), h = Math.round(cv.clientHeight * d);
    if (cv.width !== w || cv.height !== h) { cv.width = w; cv.height = h; }
  }
  function quad(z, x, y, w, h, u, v, r, g, b, a) {
    const X = z[0] + x * z[2], Y = z[1] + y * z[2], X1 = X + w * z[2], Y1 = Y + h * z[2], U1 = u < 0 ? u : u + w, V1 = v + h;
    for (const [px, py, pu, pv] of [[X, Y, u, v], [X1, Y, U1, v], [X, Y1, u, V1], [X1, Y, U1, v], [X1, Y1, U1, V1], [X, Y1, u, V1]]) { buf.set([px, py, pu, pv, r, g, b, a], n); n += 8; }
  }
  const layer = (z, name, a, dy = 0) => { const l = plan.layers[name]; quad(z, l.at[0], l.at[1] + dy, l.src[2], l.src[3], l.src[0], l.src[1], 1, 1, 1, Math.max(0, a)); };
  function flush(sheen) {
    gl.bufferData(gl.ARRAY_BUFFER, buf.subarray(0, n), gl.DYNAMIC_DRAW); gl.uniform1f(bits.u.sheen, sheen); gl.drawArrays(gl.TRIANGLES, 0, n / 8); n = 0;
  }
  function draw(now) {
    raf = requestAnimationFrame(draw);
    const dt = Math.min(.1, (now - last) / 1000 || 0); last = now; t += dt;
    const pic = back[tallMq.matches ? 'fondo-vertical' : 'fondo']; if (!pic) return;
    const z = zones(), res = [cv.width, cv.height]; gl.viewport(0, 0, ...res);
    gl.disable(gl.BLEND); gl.useProgram(sky.p); gl.bindBuffer(gl.ARRAY_BUFFER, full);
    let at = sky.at('a'); gl.enableVertexAttribArray(at); gl.vertexAttribPointer(at, 2, gl.FLOAT, false, 0, 0);
    gl.activeTexture(gl.TEXTURE1); gl.bindTexture(gl.TEXTURE_2D, mov); gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, pic);
    gl.uniform1i(sky.u.pic, 0); gl.uniform1i(sky.u.mov, 1); gl.uniform2f(sky.u.res, ...res); gl.uniform1f(sky.u.t, t); gl.uniform1f(sky.u.tall, z.tall); gl.uniform1f(sky.u.dawn, 1);
    gl.uniform3f(sky.u.za, ...z.a); gl.uniform3f(sky.u.zb, ...z.b); gl.drawArrays(gl.TRIANGLES, 0, 3);

    gl.enable(gl.BLEND); gl.blendFunc(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA); gl.useProgram(bits.p); gl.bindBuffer(gl.ARRAY_BUFFER, dyn); gl.bindTexture(gl.TEXTURE_2D, atlas);
    [['a', 2, 0], ['u', 2, 8], ['c', 4, 16]].forEach(([k, c, o]) => { at = bits.at(k); gl.enableVertexAttribArray(at); gl.vertexAttribPointer(at, c, gl.FLOAT, false, 32, o); });
    gl.uniform1i(bits.u.pic, 0); gl.uniform2f(bits.u.res, ...res); gl.uniform2f(bits.u.size, ...plan.size);
    layer(z.b, 'halo', .35 + .25 * Math.sin(t * 1.3)); layer(z.b, 'ventanas', .45 + .2 * Math.sin(t * 2.1) + .12 * Math.sin(t * 5.3));
    layer(z.a, 'cristales', .35 + .35 * Math.sin(t * 1.8));
    for (let i = 0; i < 8; i++) layer(z.b, `piedra${i}`, 1, -Math.sin(t * .9 + i * .9) * 4.5);
    for (const s of stars) quad(z.a, s.x, s.y, 3, 3, -1, 0, 1, .72, .6, .9 * (.5 + .5 * Math.sin(t * s.s + s.p)) ** 3);
    for (const e of embers) {
      e.age += dt; if (e.age > e.life) light(e);
      e.x += e.vx * dt; e.y -= (e.vy + Math.sin(t * 2 + e.life * 9) * 14) * dt; const k = Math.sin(e.age / e.life * Math.PI);
      if (!z.tall || e.y < 900) quad(z.b, e.x, e.y, e.size, e.size, -1, 0, 1, .42 + .25 * k, .2, k * .9);
    }
    flush(-999); layer(z.a, 'letras', 1); flush(-120 + (t % 7) * 620);
    if (!hero.classList.contains('is-live')) hero.classList.add('is-live');
  }
  function play() { const on = ready && seen && !dead && !document.hidden; if (on && !raf) { last = performance.now(); raf = requestAnimationFrame(draw); } else if (!on && raf) { cancelAnimationFrame(raf); raf = 0; } }
  const still = () => { dead = true; play(); hero.classList.remove('is-live'); };
  new ResizeObserver(size).observe(cv);
  tallMq.addEventListener('change', () => { if (ready) scene().then(size).catch(still); });
  new IntersectionObserver((e) => { seen = e[0].isIntersecting; play(); }).observe(hero);
  document.addEventListener('visibilitychange', play);
  cv.addEventListener('webglcontextlost', (e) => { e.preventDefault(); still(); });
  setup().catch(still);
})();
