/* ERYNDOR · motor de vóxeles de la web: cajas de colores en WebGL2, sin librerías.
   Los personajes salen de sus propias hojas de sprites: cada píxel se levanta según lo lejos que esté del borde. */
(() => {
  'use strict';
  const VS = `#version 300 es
    precision highp float;
    in vec3 p, n, ip, sz; in vec4 ic, ia;
    uniform mat4 vp, model; uniform float t; uniform vec3 sun, sunc, amb, eye;
    flat out vec3 col; out float dist; flat out float glow;
    void main() {
      vec3 q = p * sz, c = ip; float k = ia.x, ph = ia.y * .02464, am = ia.z, add = 0.; vec3 rgb = ic.rgb; glow = ic.a;
      if (k == 1.) { c.y += sin(t * 1.6 + ip.x * .33 + ip.z * .24) * am * .02; add = step(.955, sin(ip.x * 1.71 + ip.z * 2.37 + t * 1.1)) * .35; }
      else if (k == 2.) c.x += sin(t * 1.3 + ph + ip.y * .3) * am * .02;
      else if (k == 3.) { float f = .75 + .35 * sin(t * 9. + ph) + .15 * sin(t * 17. + ph * 3.); q *= vec3(f, f * 1.25, f); c.y += f * sz.y * .3; }
      else if (k == 4.) c.y += sin(t * .8 + ph) * am * .05;
      else if (k == 5.) add = step(.6, fract(ip.y * .09 + t * .8 + ph)) * .22;
      else if (k == 6.) { float f = smoothstep(-.35, .15, sin(t * .7 - ph)); q *= f; c.y -= (1. - f) * 6.; }
      else if (k == 7.) { float f = fract(t * (.05 + am * .0009) + ph * .159); c.y += f * 34.; c.x += sin(t + ph * 5.) * 1.5; q *= sin(f * 3.1416); }
      else if (k == 8.) { float f = fract(t * (.04 + am * .0007) + ph * .159); c.y -= f * 30.; c.x += sin(t * .8 + ph * 5.) * 2.; q *= smoothstep(0., .1, f) * smoothstep(1., .9, f); }
      else if (k == 9.) c.z += sin(t * 3.2 + ip.x * .7 + ip.y * .35 + ph) * am * .03;
      else if (k == 10.) { add = .35 * sin(t * 2.4 + ph * 2. + length(ip.xy) * .8); }
      vec4 w = model * vec4(c + q, 1.); vec3 nn = normalize(mat3(model) * n);
      vec3 l = amb * (.72 + .28 * nn.y) + sunc * max(dot(nn, sun), 0.);
      col = mix(rgb * l, rgb * 1.12, glow) + rgb * add + add * .12; dist = distance(w.xyz, eye); gl_Position = vp * w;
    }`;
  const FS = `#version 300 es
    precision mediump float; flat in vec3 col; in float dist; flat in float glow; uniform vec3 fog; uniform vec2 fogd; uniform float alpha; out vec4 o;
    void main() { float f = clamp((dist - fogd.x) / (fogd.y - fogd.x), 0., 1.); o = vec4(mix(col, fog, f * f * (1. - glow * .45)), 1.) * alpha; }`;
  const SVS = '#version 300 es\nin vec2 p; void main() { gl_Position = vec4(p, .9999, 1.); }';
  const SFS = `#version 300 es
    precision highp float; uniform vec2 res; uniform vec3 top, bot, core, halo; uniform vec4 orb; uniform float stars, t; out vec4 o;
    float h(vec2 v) { return fract(sin(dot(v, vec2(12.99, 78.23))) * 43758.5); }
    void main() {
      vec2 u = gl_FragCoord.xy / res; vec3 c = mix(bot, top, smoothstep(0., .95, u.y)) + (h(gl_FragCoord.xy) - .5) / 128.;
      vec2 g = floor(gl_FragCoord.xy * 420. / res.y); float s = h(g); c += stars * step(.9982, s) * (.55 + .45 * sin(t * 2. + s * 900.));
      vec2 d = (u - orb.xy) * vec2(res.x / res.y, 1.); float r = length(d), a = atan(d.y, d.x), e = orb.z * (1. + .16 * sin(a * 9. + t) + .1 * sin(a * 17. - t * 1.7));
      c += halo * orb.w * (.9 * smoothstep(e * 2.1, orb.z, r) + .35 * smoothstep(orb.z * 5., orb.z, r)); c = mix(c, core, orb.w * smoothstep(orb.z + 1.5 / res.y, orb.z - 1.5 / res.y, r));
      o = vec4(c, 1.);
    }`;

  // ---------------------------------------------------------------- matrices (por columnas)
  const mul = (a, b) => { const o = new Float32Array(16); for (let c = 0; c < 4; c++) for (let r = 0; r < 4; r++) o[c * 4 + r] = a[r] * b[c * 4] + a[4 + r] * b[c * 4 + 1] + a[8 + r] * b[c * 4 + 2] + a[12 + r] * b[c * 4 + 3]; return o; };
  /** Posición, giro (y, z) y escala. */
  const place = (x = 0, y = 0, z = 0, ry = 0, s = 1, rz = 0) => { const c = Math.cos(ry), n = Math.sin(ry), a = Math.cos(rz), b = Math.sin(rz); return new Float32Array([c * a * s, b * s, -n * a * s, 0, -c * b * s, a * s, n * b * s, 0, n * s, 0, c * s, 0, x, y, z, 1]); };
  const persp = (fov, asp, near, far, ox, oy) => { const f = 1 / Math.tan(fov / 2); return new Float32Array([f / asp, 0, 0, 0, 0, f, 0, 0, -ox, -oy, (far + near) / (near - far), -1, 0, 0, 2 * far * near / (near - far), 0]); };
  const look = (e, c) => {
    let zx = e[0] - c[0], zy = e[1] - c[1], zz = e[2] - c[2]; const l = Math.hypot(zx, zy, zz); zx /= l; zy /= l; zz /= l;
    let xx = zz, xz = -zx; const m = Math.hypot(xx, xz) || 1; xx /= m; xz /= m; const yx = zy * xz, yy = zz * xx - zx * xz, yz = -zy * xx;
    return new Float32Array([xx, yx, zx, 0, 0, yy, zy, 0, xz, yz, zz, 0, -(xx * e[0] + xz * e[2]), -(yx * e[0] + yy * e[1] + yz * e[2]), -(zx * e[0] + zy * e[1] + zz * e[2]), 1]);
  };
  const rgb = (h) => [(h >> 16) & 255, (h >> 8) & 255, h & 255];

  // ---------------------------------------------------------------- un montón de cajas
  class Boxes {
    constructor() { this.a = []; }
    /** Caja por su centro en x y z, y por su base en y. color: 0xrrggbb o [r, g, b]. fx: { glow, kind, phase, amp } */
    add(x, y, z, w, h, d, color, fx) { const c = typeof color === 'number' ? rgb(color) : color; this.a.push([x, y + h / 2, z, w, h, d, c[0], c[1], c[2], fx || Boxes.none]); return this; }
    get length() { return this.a.length; }
    pack() {
      const b = new ArrayBuffer(this.a.length * 32), f = new Float32Array(b), u = new Uint8Array(b), k8 = (v) => Math.max(0, Math.min(255, v));
      this.a.forEach((q, i) => { for (let k = 0; k < 6; k++) f[i * 8 + k] = q[k]; const o = i * 32 + 24, e = q[9]; u[o] = k8(q[6]); u[o + 1] = k8(q[7]); u[o + 2] = k8(q[8]); u[o + 3] = (e.glow || 0) * 255; u[o + 4] = e.kind || 0; u[o + 5] = (e.phase || 0) & 255; u[o + 6] = e.amp === undefined ? 10 : e.amp; });
      return b;
    }
  }
  Boxes.none = {};

  // ---------------------------------------------------------------- lienzo
  class Stage {
    constructor(canvas) {
      const gl = canvas.getContext('webgl2', { alpha: false, antialias: true, powerPreference: 'high-performance' }); if (!gl) throw new Error('sin WebGL2');
      this.gl = gl; this.canvas = canvas;  this.lost = false; this.slow = 0;
      canvas.addEventListener('webglcontextlost', (e) => { e.preventDefault(); this.lost = true; });
      this.box = this.program(VS, FS); this.sky = this.program(SVS, SFS);
      const F = [[0, 0, 1], [0, 0, -1], [1, 0, 0], [-1, 0, 0], [0, 1, 0], [0, -1, 0]], v = [];
      for (const n of F) { const u = n[1] ? [1, 0, 0] : [0, 1, 0], w = [n[1] * u[2] - n[2] * u[1], n[2] * u[0] - n[0] * u[2], n[0] * u[1] - n[1] * u[0]]; for (const [a, b] of [[-1, -1], [-1, 1], [1, 1], [-1, -1], [1, 1], [1, -1]]) v.push(...[0, 1, 2].map((i) => (n[i] + u[i] * a + w[i] * b) / 2), ...n); }
      this.cube = this.buffer(new Float32Array(v)); this.tri = this.buffer(new Float32Array([-1, -1, 3, -1, -1, 3]));
      this.skyVao = gl.createVertexArray(); gl.bindVertexArray(this.skyVao); gl.bindBuffer(gl.ARRAY_BUFFER, this.tri); const l = gl.getAttribLocation(this.sky.p, 'p'); gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l, 2, gl.FLOAT, false, 0, 0);
      gl.enable(gl.DEPTH_TEST); gl.enable(gl.CULL_FACE); gl.frontFace(gl.CW);         // las caras del cubo están escritas en sentido horario
    }
    buffer(data) { const { gl } = this, b = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, b); gl.bufferData(gl.ARRAY_BUFFER, data, gl.STATIC_DRAW); return b; }
    program(vs, fs) {
      const { gl } = this, p = gl.createProgram();
      for (const [type, src] of [[gl.VERTEX_SHADER, vs], [gl.FRAGMENT_SHADER, fs]]) { const s = gl.createShader(type); gl.shaderSource(s, src); gl.compileShader(s); if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(s)); gl.attachShader(p, s); }
      gl.linkProgram(p); const u = {}; for (let i = 0; i < gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS); i++) { const n = gl.getActiveUniform(p, i).name; u[n] = gl.getUniformLocation(p, n); } return { p, u };
    }
    mesh(boxes) {
      const { gl } = this, vao = gl.createVertexArray(), at = (n) => gl.getAttribLocation(this.box.p, n), buf = this.buffer(boxes.pack()); gl.bindVertexArray(vao);
      const ptr = (n, size, type, norm, off, div, b, st) => { const l = at(n); if (l < 0) return; gl.bindBuffer(gl.ARRAY_BUFFER, b); gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l, size, type, norm, st, off); gl.vertexAttribDivisor(l, div); };
      ptr('p', 3, gl.FLOAT, false, 0, 0, this.cube, 24); ptr('n', 3, gl.FLOAT, false, 12, 0, this.cube, 24);
      ptr('ip', 3, gl.FLOAT, false, 0, 1, buf, 32); ptr('sz', 3, gl.FLOAT, false, 12, 1, buf, 32); ptr('ic', 4, gl.UNSIGNED_BYTE, true, 24, 1, buf, 32); ptr('ia', 4, gl.UNSIGNED_BYTE, false, 28, 1, buf, 32);
      gl.bindVertexArray(null); return { vao, count: boxes.length };
    }
    fit() {
      const c = this.canvas, w = c.clientWidth, h = c.clientHeight, k = (1 + this.slow * .3) / Math.min(devicePixelRatio || 1, 2), W = Math.max(1, Math.round(w / k)), H = Math.max(1, Math.round(h / k));
      if (c.width !== W || c.height !== H) { c.width = W; c.height = H; } this.asp = W / H;
    }
    /** env: top bot fog fogd sun sunc amb stars core halo orb · cam: eye at fov ox oy · items: [{ mesh, model, alpha }] */
    draw(env, cam, items, t) {
      const { gl } = this; if (this.lost) return; this.fit(); const c = this.canvas; gl.viewport(0, 0, c.width, c.height); gl.clear(gl.DEPTH_BUFFER_BIT);
      let { p, u } = this.box; gl.useProgram(p); gl.uniformMatrix4fv(u.vp, false, mul(persp(cam.fov || .7, this.asp, 1, 900, cam.ox || 0, cam.oy || 0), look(cam.eye, cam.at)));
      gl.uniform3fv(u.eye, cam.eye); gl.uniform1f(u.t, t); for (const k of ['sun', 'sunc', 'amb', 'fog']) gl.uniform3fv(u[k], env[k]); gl.uniform2fv(u.fogd, env.fogd);
      const put = (it) => { if (!it.mesh) return; const a = it.alpha === undefined ? 1 : it.alpha; if (a < 1) { gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE); gl.depthMask(false); } gl.uniform1f(u.alpha, a); gl.uniformMatrix4fv(u.model, false, it.model || Stage.one); gl.bindVertexArray(it.mesh.vao); gl.drawArraysInstanced(gl.TRIANGLES, 0, 36, it.mesh.count); if (a < 1) { gl.disable(gl.BLEND); gl.depthMask(true); } };
      for (const it of items) if (it.alpha === undefined) put(it);
      // el cielo, después: así solo se pinta donde no lo tapa nada
      ({ p, u } = this.sky); gl.useProgram(p); gl.depthMask(false); gl.depthFunc(gl.LEQUAL); gl.disable(gl.CULL_FACE); gl.uniform2f(u.res, c.width, c.height); for (const k of ['top', 'bot', 'core', 'halo']) gl.uniform3fv(u[k], env[k]); gl.uniform4fv(u.orb, env.orb); gl.uniform1f(u.stars, env.stars); gl.uniform1f(u.t, t);
      gl.bindVertexArray(this.skyVao); gl.drawArrays(gl.TRIANGLES, 0, 3); gl.depthMask(true); gl.enable(gl.CULL_FACE);
      ({ p, u } = this.box); gl.useProgram(p); for (const it of items) if (it.alpha !== undefined) put(it);
    }
  }
  Stage.one = place();

  // ---------------------------------------------------------------- personajes en relieve
  let sheets = null; const pics = {};
  const data = () => (sheets = sheets || fetch('assets/data/combos.json').then((r) => r.json()));
  async function sheet(who) {
    return pics[who] = pics[who] || (async () => {
      const m = (await data())[who], im = new Image(); im.src = `assets/img/combos/${who}.webp?v=35`; await im.decode(); const c = document.createElement('canvas'); c.width = im.width; c.height = im.height; const x = c.getContext('2d', { willReadFrequently: true }); x.drawImage(im, 0, 0);
      return { m, px: x.getImageData(0, 0, im.width, im.height).data, W: im.width };
    })();
  }
  /** Las cajas de un fotograma: tiras horizontales del mismo color y grosor. El origen queda entre los pies. */
  function relief(s, row, i, fat) {
    const { w, h, cx, pies } = s.m, on = (x, y) => x >= 0 && y >= 0 && x < w && y < h && s.px[((row * h + y) * s.W + i * w + x) * 4 + 3] > 90, D = new Uint8Array(w * h), b = new Boxes();
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (on(x, y)) { let d = 1; for (; d < fat; d++) if (!(on(x - d, y) && on(x + d, y) && on(x, y - d) && on(x, y + d))) break; D[y * w + x] = d; }
    for (let y = 0; y < h; y++) for (let x = 0; x < w;) {
      const d = D[y * w + x]; if (!d) { x++; continue; } const o = ((row * h + y) * s.W + i * w + x) * 4; let e = x + 1;
      while (e < w && D[y * w + e] === d) { const q = o + (e - x) * 4; if (Math.abs(s.px[q] - s.px[o]) + Math.abs(s.px[q + 1] - s.px[o + 1]) + Math.abs(s.px[q + 2] - s.px[o + 2]) > 6) break; e++; }
      const r = s.px[o], g = s.px[o + 1], a = s.px[o + 2], hot = Math.max(r, g, a) > 235 && Math.max(r, g, a) - Math.min(r, g, a) < 190 ? .75 : .12; b.add((x + e) / 2 - cx, pies - y - 1, 0, e - x, 1, d * 1.7, [r, g, a], { glow: hot }); x = e;
    }
    return b;
  }
  /** Un personaje que sabe estar quieto, encadenar golpes y morir. */
  class Actor {
    constructor(stage, who, s, fat) { this.st = stage; this.who = who; this.s = s; this.fat = fat; this.cache = {}; this.queue = []; this.go('idle', 5); }
    static async load(stage, who, fat = 4) { return new Actor(stage, who, await sheet(who), fat); }
    go(move, fps, then) { this.move = move; this.fps = fps; this.then = then || null; this.f = 0; this.acc = 0; }
    get frames() { return this.s.m.m[this.move][1]; }
    get secs() { return this.frames / this.fps; }
    tick(dt) { this.acc += dt; while (this.acc >= 1 / this.fps) { this.acc -= 1 / this.fps; if (++this.f >= this.frames) { if (this.then) { const g = this.then; this.then = null; this.f = this.frames - 1; g(); break; } this.f = this.hold ? this.frames - 1 : 0; } } }
    get mesh() { const [row, n] = this.s.m.m[this.move], i = Math.min(this.f, n - 1), k = `${this.move}${i}`; return this.cache[k] = this.cache[k] || this.st.mesh(relief(this.s, row, i, this.fat)); }
  }

  /** Reloj compartido: solo se dibuja lo que está en pantalla, y si el aparato va justo se bajan los puntos por pulgada. */
  function loop(el, stage, frame) {
    let on = false, raf = 0, last = 0, sum = 0, n = 0, drawn = false;
    const run = (now) => { raf = 0; if (!on || document.hidden) return; const raw = (now - last) / 1000, dt = Math.min(.05, raw); last = now; if (raw < .12) { sum += raw; if (++n === 50) { if (sum / n > .042 && stage.slow < 2) stage.slow++; sum = 0; n = 0; } } frame(dt); if (!drawn) { drawn = true; stage.canvas.classList.add('is-drawn'); } raf = requestAnimationFrame(run); };
    const wake = () => { if (on && !raf && !document.hidden) { last = performance.now(); raf = requestAnimationFrame(run); } };
    new IntersectionObserver(([e]) => { on = e.isIntersecting; wake(); }, { rootMargin: '10% 0px' }).observe(el); document.addEventListener('visibilitychange', wake);
  }
  const ok = (() => { try { return Boolean(document.createElement('canvas').getContext('webgl2')); } catch { return false; } })();
  window.Vox = { ok, Boxes, Stage, Actor, place, rgb, loop, data };
})();
