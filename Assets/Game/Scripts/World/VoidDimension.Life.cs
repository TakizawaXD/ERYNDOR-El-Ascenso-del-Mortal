using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WoodsGame
{
    /// <summary>The sky and the breath of the Void. One table (Events): each phenomenon has an omen, a peak and an end (Power 0..1), its own light, mist
    /// and sound, does something to the hero and to the creatures, and leaves something behind. The light of a lamp, of a stone or
    /// of the lamp you carry (LampUntil) keeps you safe from the dark. Between them: shadows that cross, bursts of energy, dust.</summary>
    public partial class VoidDimension
    {
        public enum Event { None, BlackAsh, EnergyStorm, Fragments, TotalDark, BlackMeteors, Gravity, EnergyWave, Eclipse, Cracks }
        public class EventDef { public Event e; public string name, line, after, leaves, loop; public float seconds, dark, mist; public Color tint, mistCol; public bool dread; }
        static Color C(float r, float g, float b) => new Color(r, g, b, 1f);
        public static readonly EventDef[] Events =
        {
            new EventDef { e = Event.BlackAsh, name = "LLUVIA DE CENIZA NEGRA", line = "CAE LO QUE QUEDÓ DE UN MUNDO · BUSCA LA LUZ DE UN FAROL", after = "LA CENIZA DEJA RESTOS DE ALGO VIVO", leaves = "residuo_entidad", loop = "void_wind", seconds = 55, dark = 0.14f, mist = 0.3f, tint = C(0.78f, 0.76f, 0.84f), mistCol = C(0.1f, 0.09f, 0.13f), dread = true },
            new EventDef { e = Event.EnergyStorm, name = "TORMENTA DE ENERGÍA", line = "COLUMNAS DE NADA BAJAN DEL CIELO · NO TE PARES", after = "EL AIRE SIGUE CARGADO", leaves = "esencia_vacio", loop = "void_storm", seconds = 48, dark = 0.12f, mist = 0.1f, tint = C(0.8f, 0.68f, 1f), mistCol = C(0.24f, 0.12f, 0.4f) },
            new EventDef { e = Event.Fragments, name = "LLUVIA DE REALIDAD", line = "SE ROMPE EL CIELO: LO QUE CAE CORTA, Y VALE", after = "LOS TROZOS SIGUEN REFLEJANDO OTRO LUGAR", leaves = "fragmento_realidad", loop = "void_hum", seconds = 46, dark = 0f, mist = 0.06f, tint = C(0.9f, 0.95f, 1f), mistCol = C(0.2f, 0.3f, 0.45f) },
            new EventDef { e = Event.TotalDark, name = "OSCURIDAD ABSOLUTA", line = "LA NIEBLA SE COME LA LUZ · QUÉDATE JUNTO A UN FAROL O UNA PIEDRA", after = "VUELVES A VERTE LAS MANOS", leaves = "cristal_oscuridad", loop = "void_whispers", seconds = 44, dark = 0.5f, mist = 0.5f, tint = C(0.6f, 0.58f, 0.8f), mistCol = C(0.02f, 0.02f, 0.05f), dread = true },
            new EventDef { e = Event.BlackMeteors, name = "METEORITOS NEGROS", line = "MIRA EL SUELO, NO EL CIELO", after = "LOS CRÁTERES GUARDAN MINERAL ABISMAL", leaves = "mineral_abismal", loop = "void_storm", seconds = 44, dark = 0.08f, mist = 0.08f, tint = C(0.86f, 0.74f, 0.92f), mistCol = C(0.16f, 0.08f, 0.2f) },
            new EventDef { e = Event.Gravity, name = "LA GRAVEDAD DUDA", line = "EL SUELO TIRA HACIA OTRO LADO", after = "ABAJO VUELVE A ESTAR ABAJO", leaves = "nucleo_dimensional", loop = "void_hum", seconds = 40, dark = 0.04f, mist = 0.05f, tint = C(0.8f, 0.82f, 1f), mistCol = C(0.14f, 0.16f, 0.36f) },
            new EventDef { e = Event.EnergyWave, name = "OLEADAS DE ENERGÍA", line = "CRUZAN TODO EL VACÍO · PASA POR EL HUECO", after = "LA ÚLTIMA OLA SE HA IDO", leaves = "esencia_vacio", loop = "void_storm", seconds = 42, dark = 0.05f, mist = 0.06f, tint = C(0.86f, 0.74f, 1f), mistCol = C(0.28f, 0.14f, 0.46f) },
            new EventDef { e = Event.Eclipse, name = "ECLIPSE DE LO QUE FUE", line = "SUS HIJOS ENLOQUECEN Y LLEVAN MÁS ENCIMA", after = "EL ECLIPSE PASA. ALGO TE HA VISTO", leaves = "cristal_oscuridad", loop = "void_whispers", seconds = 58, dark = 0.26f, mist = 0.14f, tint = C(1f, 0.6f, 0.68f), mistCol = C(0.22f, 0.03f, 0.08f) },
            new EventDef { e = Event.Cracks, name = "LA REALIDAD SE AGRIETA", line = "LAS GRIETAS TE BUSCAN LOS PIES", after = "LAS GRIETAS SE CIERRAN SOBRE ALGO BRILLANTE", leaves = "fragmento_realidad", loop = "void_storm", seconds = 42, dark = 0.06f, mist = 0.05f, tint = C(0.88f, 0.76f, 1f), mistCol = C(0.18f, 0.08f, 0.28f) },
        };
        static readonly Dictionary<char, Event[]> Climate = new Dictionary<char, Event[]>
        {
            ['P'] = new[] { Event.BlackAsh, Event.Fragments, Event.Eclipse }, ['B'] = new[] { Event.TotalDark, Event.BlackAsh, Event.Eclipse }, ['A'] = new[] { Event.EnergyWave, Event.Gravity, Event.EnergyStorm }, ['C'] = new[] { Event.BlackMeteors, Event.BlackAsh, Event.Cracks },
            ['M'] = new[] { Event.TotalDark, Event.EnergyWave, Event.EnergyStorm }, ['F'] = new[] { Event.Eclipse, Event.EnergyStorm, Event.Cracks }, ['T'] = new[] { Event.Gravity, Event.Fragments, Event.Cracks }, ['N'] = new[] { Event.Eclipse, Event.EnergyStorm, Event.Gravity },
        };

        public const float Omen = 9f, Rise = 6f, Fade = 8f; public static Vector2 EventGap = new Vector2(60f, 110f);
        public static Event Now { get; private set; } public static EventDef Current { get; private set; } public static float Power { get; private set; }
        /// <summary>0 whole .. 1 the dark has you.</summary>
        public static float Exposure { get; private set; }
        public static bool Lit { get; private set; }
        /// <summary>The lamp you carry burns until then.</summary>
        public static float LampUntil;
        public static string Loop => Now != Event.None && Current != null ? Current.loop : null;
        public static bool Eclipse => Now == Event.Eclipse && Power > 0.4f && PlayerInside;
        float _began, _end, _nextEvent, _next2, _nextPain, _nextShadow, _nextBurst, _pullUntil, _nextRage; Vector2 _pull; readonly List<Event> _recent = new List<Event>();
        /// <summary>How fast you walk here: black water drags, gravity helps or holds you.</summary>
        public static float PaceMul { get { if (!PlayerInside) return 1f; var c = _root.Cell(PlayerController.Current.transform.position); return (_root.T(c.x, c.y) == 'w' ? 0.84f : 1f) * (Now == Event.Gravity ? 1f + 0.12f * Power : 1f); } }

        public static void Begin(Event e)
        {
            if (_root == null) return; _root.StopEvent(false); foreach (var d in Events) if (d.e == e) Current = d; if (Current == null) return; Now = e; _root._began = Time.time; _root._end = Time.time + Omen + Rise + Current.seconds; _root._next2 = Time.time + Omen + Rise * 0.5f;
            UIRoot.TitleCard(Current.name, Current.line); Sfx.Play("void_omen", 0.8f); _root._recent.Add(e); if (_root._recent.Count > 3) _root._recent.RemoveAt(0);
        }
        public static void Peak() { if (_root != null && Now != Event.None) { _root._began = Time.time - Omen - Rise - 0.1f; _root._next2 = Time.time; Power = _root.Course(); } }
        public static void Finish() { if (_root != null && Now != Event.None) _root.StopEvent(true); }
        float Course() { float t = Time.time - _began, up = t < Omen ? 0.25f * t / Omen : Mathf.Lerp(0.25f, 1f, (t - Omen) / Rise); return Now == Event.None ? 0f : Mathf.Clamp01(Mathf.Min(up, (_end - Time.time) / Fade)); }

        void StopEvent(bool leave)
        {
            var d = Current; bool was = Now != Event.None; Now = Event.None; Current = null; _pull = default; _nextEvent = Time.time + Random.Range(EventGap.x, EventGap.y); if (!was || !leave || d == null) return;
            var p = PlayerController.Current; if (p == null) return; int n = 0; for (int i = 0; i < 3; i++) { var at = FreeNear(p.transform.position, 3f, 9f); if (at == null) continue; Ore(d.leaves, at.Value); Fx.Spawn(FxKind.Sparkle, at.Value + Vector2.up * 0.5f); n++; }
            GameManager.State.Set("void_ev_" + d.e); UIRoot.Toast(d.after + (n > 0 ? " · RECOGE LO QUE HA DEJADO" : ""), 3f); Quests.Refresh();
        }

        /// <summary>Within the light of a lamp, a stone or your own.</summary>
        public static bool InLight(Vector2 p)
        {
            if (_root == null) return false; if (Time.time < LampUntil) return true; foreach (var l in _root._lamps) if ((l - p).sqrMagnitude < 12f) return true; foreach (var s in _root._stones.Values) if ((s - p).sqrMagnitude < 16f) return true; return false;
        }

        void Live(PlayerController p, Vector2 pp)
        {
            Power = Course(); Lit = InLight(pp); bool boss = Fighting;
            if (Now == Event.None) { if (Time.time >= _nextEvent && !boss && !GameManager.Transitioning) Begin(Pick()); }
            else if (Time.time >= _end) StopEvent(true); else if (boss) _end = Mathf.Min(_end, Time.time + Fade); else if (Power > 0.55f) Act(p, pp);
            // the dark gets into you little by little
            float take = Now != Event.None && Current.dread && !Lit ? Power / 9f : -0.25f; Exposure = Mathf.Clamp01(Exposure + take * Time.deltaTime);
            if (Exposure >= 1f && Time.time >= _nextPain) { _nextPain = Time.time + 2f; p.health.Damage(new DamageInfo { amount = 2, source = Team.Enemy, dot = true, direction = Vector2.up }); Sfx.Play("void_whisper", 0.5f); if (GameManager.State.Set("void_hint_light")) UIRoot.Toast("LA OSCURIDAD TE ESTÁ ENTRANDO: CORRE A UNA LUZ", 2.6f); }
            // the sky
            Color sky = Lands.TryGetValue(_cur, out var land) ? land.sky : Color.white; var lord = boss ? Near(pp) : null; if (lord != null) sky = Color.Lerp(sky, VoidLords.Sky(lord.bossFlag), 0.5f);
            float dark = 0f; if (Current != null) { sky = Color.Lerp(sky, sky * Current.tint, Power); dark = Current.dark * Power * (Lit ? 0.7f : 1f); } sky *= 1f - dark; sky.a = 1f; Tint = Color.Lerp(Tint, sky, Time.deltaTime * 1.4f);
            // small lives: a shadow crosses, the air bursts
            if (Time.time >= _nextShadow) { _nextShadow = Time.time + Random.Range(10f, 24f) * (Now == Event.TotalDark ? 0.3f : 1f); StartCoroutine(Shadow(pp)); }
            if (Time.time >= _nextBurst) { _nextBurst = Time.time + Random.Range(5f, 12f); var at = pp + Random.insideUnitCircle * 9f; if (!NoFloor(at)) { Motes.Gather(at, Random.value < 0.5f ? Violet : Abyssal, 12, 1.4f, 0.5f); } }
            if (_pullUntil > Time.time && !p.health.IsDead) { var rb = p.GetComponent<Rigidbody2D>(); if (rb) rb.position += _pull * Time.deltaTime; }
        }
        EnemyController Near(Vector2 pp) { EnemyController best = null; float bd = 1e9f; foreach (var b in _bosses.Values) if (b != null && !b.health.IsDead && b.Engaged) { float d = ((Vector2)b.transform.position - pp).sqrMagnitude; if (d < bd) { bd = d; best = b; } } return best; }

        Event Pick()
        {
            if (Climate.TryGetValue(_cur, out var own) && Random.value < 0.7f) { var l = new List<Event>(); foreach (var e in own) if (!_recent.Contains(e)) l.Add(e); if (l.Count > 0) return l[Random.Range(0, l.Count)]; }
            for (int k = 0; k < 20; k++) { var e = Events[Random.Range(0, Events.Length)].e; if (!_recent.Contains(e)) return e; } return Event.BlackAsh;
        }

        /// <summary>What it does at its height.</summary>
        void Act(PlayerController p, Vector2 pp)
        {
            if (Now == Event.Eclipse || Now == Event.TotalDark) { if (Time.time >= _nextRage) { _nextRage = Time.time + 4f; foreach (var e in EnemyController.Active) if (e != null && !e.isBoss && !e.ally && !e.health.IsDead && ((Vector2)e.transform.position - pp).sqrMagnitude < 196f) { e.Frenzy(5f); if (Now == Event.Eclipse) Motes.Burst(e.Body, Blood, 5, 1.2f); } } }
            if (Time.time < _next2) return; bool safe = (pp - Entry).sqrMagnitude < 64f; Vector2 v = p.GetComponent<Rigidbody2D>() ? p.GetComponent<Rigidbody2D>().linearVelocity : Vector2.zero;
            switch (Now)
            {
                case Event.BlackAsh: _next2 = Time.time + 4f; if (!Lit) UIRoot.Popup(p.Body + Vector2.up, "CENIZA", new Color(0.7f, 0.68f, 0.8f)); break;
                case Event.EnergyStorm: _next2 = Time.time + Random.Range(0.9f, 1.7f); if (!safe) for (int i = 0; i < 2; i++) Fall(i == 0 ? pp + v * 0.6f : pp + Random.insideUnitCircle * 5f, 1.1f, 1f, 3, "columna_vacio", "void_bolt", null); break;
                case Event.Fragments: _next2 = Time.time + Random.Range(0.5f, 1.1f); if (!safe) Fall(pp + Random.insideUnitCircle * 5f, 0.85f, 1.1f, 2, "estallido", "void_shard", Random.value < 0.14f ? "fragmento_realidad" : null, "gota_fragmento", 0.8f); break;
                case Event.BlackMeteors: _next2 = Time.time + Random.Range(0.9f, 1.7f); if (!safe) Fall(pp + v * 0.5f + Random.insideUnitCircle * 3.6f, 1.5f, 1.35f, 3, "estallido", "void_bolt", Random.value < 0.2f ? "mineral_abismal" : null, "gota_meteoro", 1.2f); break;
                case Event.Gravity:
                    _next2 = Time.time + 6f; _pull = new[] { Vector2.left, Vector2.right, Vector2.up, Vector2.down }[Random.Range(0, 4)] * 1.7f; _pullUntil = Time.time + 4.4f; Sfx.Play("void_hum", 0.8f); CameraFollow.Shake(0.5f, 0.05f);
                    foreach (var e in EnemyController.Active) if (e != null && !e.isBoss && ((Vector2)e.transform.position - pp).sqrMagnitude < 100f) e.Glide(_pull); break;
                case Event.EnergyWave: _next2 = Time.time + 7f; if (!safe) StartCoroutine(Wave(pp)); break;
                case Event.Cracks: _next2 = Time.time + 2.6f; if (!safe) StartCoroutine(Crack(p)); break;
                case Event.TotalDark: _next2 = Time.time + 7f; if (!Lit) { var at = FreeNear(pp, 6f, 9f); if (at != null) { var e = Foe(Random.value < 0.5f ? "CapaEmboscada" : "AcechadorCalavera", at.Value, EnemyRank.Normal, transform); if (e != null) { e.spawned = true; e.Alert(); Fx.Spawn(FxKind.Poof, at.Value); } } } break;
                default: _next2 = Time.time + 5f; break;
            }
        }

        /// <summary>A mark on the ground, something that falls on it, and what it breaks.</summary>
        void Fall(Vector2 at, float r, float delay, int dmg, string fx, string sound, string leaves, string drop = null, float scale = 1f) { if (!NoFloor(at)) StartCoroutine(FallRoutine(at, r, delay, dmg, fx, sound, leaves, drop, scale)); }
        IEnumerator FallRoutine(Vector2 at, float r, float delay, int dmg, string fx, string sound, string leaves, string drop, float scale)
        {
            var m = Sprite("VoidMark", _circle, at, -93); m.transform.localScale = new Vector3(r, r * 0.65f, 1f); SpriteRenderer d = drop == null ? null : Anim(drop, at + Vector2.up * 9f, 120, 10f, false);
            for (float t = 0; t < delay; t += Time.deltaTime) { float k = t / delay; m.color = new Color(0.8f, 0.55f, 1f, 0.12f + 0.4f * k * (0.6f + 0.4f * Mathf.Sin(t * 22f))); if (d) d.transform.position = at + Vector2.up * 9f * (1f - k * k); yield return null; }
            Destroy(m.gameObject); if (d) Destroy(d.gameObject); PackFx.Play("VoidFx/" + fx, at, Color.white, scale, 14f, 20); Sfx.PlayAt(sound, at, 0.7f); Motes.Burst(at, Violet, 12, 3f); Hurt(at, r, dmg); if (leaves != null) Pickup.DropMat(leaves, at, 1);
        }
        /// <summary>It hurts everyone: also those who live here.</summary>
        static void Hurt(Vector2 at, float r, int dmg)
        {
            var p = PlayerController.Current; if (p && !p.health.IsDead && Vector2.Distance(p.transform.position, at) < r + 0.15f) p.health.Damage(new DamageInfo { amount = dmg, source = Team.Enemy, direction = ((Vector2)p.transform.position - at).normalized, knockback = 3f, ranged = true });
            foreach (var e in new List<EnemyController>(EnemyController.Active)) if (e != null && !e.isBoss && !e.health.IsDead && Vector2.Distance(e.transform.position, at) < r) e.health.Damage(new DamageInfo { amount = dmg * 2, source = Team.Player, direction = Vector2.up, dot = true });
        }
        IEnumerator Wave(Vector2 pp)
        {
            bool side = Random.value < 0.5f; float dir = Random.value < 0.5f ? 1f : -1f, gap = Random.Range(-3.5f, 3.5f); Sfx.Play("void_omen", 0.6f);
            for (int step = -7; step <= 7; step++)
            {
                for (int i = -6; i <= 6; i++) { float across = i * 1.35f; if (Mathf.Abs(across - gap) < 1.7f) continue; float along = step * 1.4f * dir; Fall(pp + (side ? new Vector2(along, across) : new Vector2(across, along)), 0.7f, 0.85f, 2, "estallido", step % 2 == 0 && i == 0 ? "void_shard" : "", null, null, 0.6f); }
                yield return new WaitForSeconds(0.24f);
            }
        }
        IEnumerator Crack(PlayerController p)
        {
            Vector2 at = (Vector2)p.transform.position + Random.insideUnitCircle.normalized * 5f; for (int i = 0; i < 9 && p != null; i++) { at += ((Vector2)p.transform.position - at).normalized * 0.95f; Fall(at, 0.8f, 0.55f, 2, "puas_vacio", i % 3 == 0 ? "stone_break" : "", i == 8 && Random.value < 0.3f ? "fragmento_realidad" : null, null, 0.8f); yield return new WaitForSeconds(0.13f); }
        }
        IEnumerator Shadow(Vector2 pp)
        {
            float dir = Random.value < 0.5f ? 1f : -1f; var s = Anim("sombra_cruza", pp + new Vector2(-15f * dir, Random.Range(-5f, 6f)), 60, 8f, false); s.transform.localScale = Vector3.one * Random.Range(0.8f, 2.4f); s.flipX = dir < 0f;
            for (float t = 0; t < 7f && s; t += Time.deltaTime) { s.color = new Color(1f, 1f, 1f, 0.55f * Mathf.Sin(Mathf.Clamp01(t / 7f) * Mathf.PI)); s.transform.position += new Vector3(dir * 4.6f * Time.deltaTime, Mathf.Sin(t * 2f) * 0.4f * Time.deltaTime, 0); yield return null; } if (s) Destroy(s.gameObject);
        }

        // ------------------------------------------------------------ dust and mist around the camera
        Sprite _dot, _circle, _soft; readonly List<(Transform t, SpriteRenderer sr, float ph)> _dust = new List<(Transform, SpriteRenderer, float)>(), _mist = new List<(Transform, SpriteRenderer, float)>(); float _mistNow;
        static Sprite Disc(int n, float ppu, Func<float, float> alpha)
        {
            var t = new Texture2D(n, n) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; var px = new Color32[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = new Vector2(x - n / 2f + 0.5f, y - n / 2f + 0.5f).magnitude / (n / 2f); px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(alpha(d)))); }
            t.SetPixels32(px); t.Apply(); return UnityEngine.Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), ppu);
        }
        void MakeDots()
        {
            _dot = Disc(2, 2, d => 1f); _circle = Disc(32, 16, d => d <= 1f ? d > 0.86f ? 1f : 0.6f : 0f); _soft = Disc(64, 8, d => Mathf.Floor(Mathf.Clamp01(1f - d) * 7f) / 7f * 0.8f); var root = new GameObject("Air").transform; root.SetParent(transform, false); int n = Application.isMobilePlatform ? 36 : 70;
            for (int i = 0; i < n; i++) { var sr = Sprite("dust", _dot, Vector2.zero, DayNightLighting.OverlayOrder + 3); sr.transform.SetParent(root, true); float s = 0.05f + 0.07f * Random.value; sr.transform.localScale = new Vector3(s, s, 1); sr.gameObject.SetActive(false); _dust.Add((sr.transform, sr, Random.value * 9f)); }
            for (int i = 0; i < 12; i++) { var sr = Sprite("mist", _soft, Vector2.zero, 70); sr.transform.SetParent(root, true); sr.transform.localScale = Vector3.one * Random.Range(0.9f, 1.7f); sr.gameObject.SetActive(false); _mist.Add((sr.transform, sr, Random.value * 9f)); }
        }
        static bool Around(Transform t, bool on, Vector2 c, float w, float h, Vector2 move)
        {
            if (!on) { if (t.gameObject.activeSelf) t.gameObject.SetActive(false); return false; } if (!t.gameObject.activeSelf || Mathf.Abs(t.position.x - c.x) > w * 1.5f || Mathf.Abs(t.position.y - c.y) > h * 1.5f) { t.gameObject.SetActive(true); t.position = c + new Vector2(Random.Range(-w, w), Random.Range(-h, h)); }
            var p = (Vector2)t.position + move * Time.deltaTime; if (p.y > c.y + h) p = new Vector2(c.x + Random.Range(-w, w), c.y - h); else if (p.y < c.y - h) p = new Vector2(c.x + Random.Range(-w, w), c.y + h); if (p.x < c.x - w) p.x += 2 * w; else if (p.x > c.x + w) p.x -= 2 * w; t.position = p; return true;
        }
        void Dust(bool on)
        {
            var cam = Camera.main; if (cam == null) return; float h = cam.orthographicSize + 0.5f, w = h * cam.aspect + 0.5f; bool ash = Now == Event.BlackAsh, up = Now == Event.Gravity;
            for (int i = 0; i < _dust.Count; i++)
            {
                var (t, sr, ph) = _dust[i]; var v = new Vector2(Mathf.Sin(Time.time * 0.7f + ph) * 0.25f, ash ? -1.4f - 0.5f * (i % 3) : up ? 1.8f : 0.16f + 0.1f * (i % 4)); if (_pullUntil > Time.time) v += _pull * 1.6f; if (!Around(t, on, cam.transform.position, w, h, v)) continue;
                sr.color = ash && i % 4 != 0 ? new Color(0.08f, 0.07f, 0.1f, 0.9f) : i % 9 == 0 ? new Color(1f, 0.35f, 0.42f, 0.7f) : i % 3 == 0 ? new Color(0.55f, 0.72f, 1f, 0.6f) : new Color(0.8f, 0.68f, 1f, 0.25f + 0.35f * Mathf.Abs(Mathf.Sin(Time.time + ph)));
            }
        }
        void Clouds(bool on)
        {
            var cam = Camera.main; if (cam == null) return; float h = cam.orthographicSize + 5f, w = h * cam.aspect + 5f, want = 0.13f + (Current != null ? Current.mist * Power : 0f); _mistNow = Mathf.MoveTowards(_mistNow, want, Time.deltaTime * 0.12f);
            var c = Current != null ? Color.Lerp(new Color(0.13f, 0.1f, 0.22f), Current.mistCol, Power) : new Color(0.13f, 0.1f, 0.22f); foreach (var (t, sr, ph) in _mist) if (Around(t, on, cam.transform.position, w, h, new Vector2(0.35f + 0.1f * ph, 0.05f * Mathf.Sin(Time.time * 0.3f + ph)))) sr.color = new Color(c.r, c.g, c.b, _mistNow * (0.75f + 0.25f * Mathf.Sin(Time.time * 0.4f + ph)));
        }
    }
}
