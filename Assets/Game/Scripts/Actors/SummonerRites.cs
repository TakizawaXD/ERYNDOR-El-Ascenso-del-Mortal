using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The rites of El Invocador (2026-12-25): what he casts while his servants keep him immune. Ten, all of them announced:
    ///   from the start  CALAVERAS ERRANTES skulls that turn toward you · MANOS DE LOS MUERTOS a row of hands that grab your feet ·
    ///                   LLUVIA DE ALMAS · PÁGINAS PROHIBIDAS pages of his book that circle him and dart at you
    ///   phase 2         ANILLO DE ALMAS a ring with one gap · CADENAS DEL OLVIDO tie you to a spot while the sky falls ·
    ///                   SACRIFICIO he burns a servant to heal: kill it first and the rite turns against him · ECOS copies of him
    ///   phase 3         RÉQUIEM the light goes out: only next to the great candle the dead cannot reach you
    ///   every phase     ESTALLIDO DE FURIA columns of fire open around him
    /// Everything a rite leaves in the world hangs from one object, so ending the fight clears the floor.</summary>
    [RequireComponent(typeof(EnemyController))]
    public class SummonerRites : MonoBehaviour
    {
        public enum Rite { Skulls, Hands, Rain, Pages, Ring, Chains, Sacrifice, Echoes, Requiem }
        const string Fxs = "SummonerFx/";
        public static readonly Color Violet = new Color(0.65f, 0.3f, 1f), Pale = new Color(0.85f, 0.65f, 1f);

        EnemyController _e; SummonerPose _pose; SummonerBoss _boss; Transform _root; float _next; bool _busy;
        readonly List<Rite> _bag = new List<Rite>();
        public int Phase { get; private set; } = 1;
        public int Done { get; private set; }
        public string Last { get; private set; } = "";
        public bool Busy => _busy;
        public Transform Root { get { if (_root == null) _root = new GameObject("SummonerRites").transform; return _root; } }

        void Awake() { _e = GetComponent<EnemyController>(); _boss = GetComponent<SummonerBoss>(); _pose = GetComponent<SummonerPose>(); if (_pose == null) _pose = gameObject.AddComponent<SummonerPose>(); }
        void OnDestroy() { if (_root) Destroy(_root.gameObject); }

        public void Clear(bool toStart)
        {
            StopAllCoroutines(); _busy = false; _next = Time.time + 2.5f; if (_root) { Destroy(_root.gameObject); _root = null; }
            if (toStart) { Phase = 1; _bag.Clear(); }
        }

        int Dmg(int add = 0) => Mathf.Max(2, _e.rangedDamage) + add + (Phase == 3 ? 1 : 0);
        Vector2 Feet => transform.position;

        // ------------------------------------------------------------ rhythm
        /// <summary>Called by SummonerBoss every frame while his servants stand.</summary>
        public void Tick(PlayerController p)
        {
            if (_busy || p == null || Time.time < _next || _e.health.IsDead) return;
            StartCoroutine(Run(NextRite(), p));
        }

        Rite NextRite()
        {
            if (_bag.Count == 0)                                   // every rite once before any repeats
            {
                _bag.AddRange(new[] { Rite.Skulls, Rite.Hands, Rite.Rain, Rite.Pages });
                if (Phase >= 2) _bag.AddRange(new[] { Rite.Ring, Rite.Chains, Rite.Sacrifice, Rite.Echoes });
                if (Phase >= 3) _bag.Add(Rite.Requiem);
            }
            int i = Random.Range(0, _bag.Count); var r = _bag[i]; _bag.RemoveAt(i);
            return r == Rite.Sacrifice && _boss.MinionsAlive < 2 ? Rite.Skulls : r;
        }

        /// <summary>Casts one now (tests).</summary>
        public void Force(Rite r) { var p = PlayerController.Current; if (p != null) { StopAllCoroutines(); _busy = false; StartCoroutine(Run(r, p)); } }

        IEnumerator Run(Rite r, PlayerController p)
        {
            _busy = true; Last = r.ToString();
            yield return Cast(r, p);
            Done++; _busy = false; _next = Time.time + (Phase == 1 ? 3.4f : Phase == 2 ? 2.6f : 1.9f) * Random.Range(0.85f, 1.15f);
        }

        void Say(string name, string anim, float hold, PlayerController p)
        {
            _e.Hold(hold); if (p) _e.Face(p.Body - _e.Body); _e.PlayAnim(anim);
            Motes.Gather(_e.Body + Vector2.up, Violet, 22, 2.4f, 0.5f); Sfx.PlayAt("magic_charge", Feet, 0.8f);
        }

        IEnumerator Cast(Rite r, PlayerController p)
        {
            switch (r)
            {
                case Rite.Skulls:
                {
                    Say("CALAVERAS ERRANTES", "SpecialAttack", 1f, p); yield return new WaitForSeconds(0.45f);
                    int n = Phase == 1 ? 3 : Phase == 2 ? 4 : 5; Vector2 from = _e.Body + _e.facing * 1.6f, aim = Aim(p, from);
                    for (int i = 0; i < n; i++)
                    {
                        var s = Shoot("skull", from, Turn(aim, (i - (n - 1) / 2f) * 32f), 4.6f, 12f); if (s == null) continue;
                        s.life = 3.6f; var h = s.gameObject.AddComponent<HomingShot>(); h.speed = 4.6f; h.turn = 85f; h.seconds = 1.7f;
                    }
                    Sfx.PlayAt("magic_burst", Feet, 0.8f); yield return new WaitForSeconds(0.4f); break;
                }
                case Rite.Hands:
                {
                    Say("MANOS DE LOS MUERTOS", "HeavyAttack", 1.1f, p); yield return new WaitForSeconds(0.45f); CameraFollow.Shake(0.2f, 0.08f);
                    Vector2 aim = Aim(p, Feet); int lines = Phase == 3 ? 3 : 1, n = 7;
                    for (int l = 0; l < lines; l++)
                        for (int i = 0; i < n; i++) StartCoroutine(Grab(Feet + Turn(aim, (l - (lines - 1) / 2f) * 38f) * (1.5f + i * 1.05f), 0.4f + i * 0.13f));
                    yield return new WaitForSeconds(0.6f); break;
                }
                case Rite.Rain:
                {
                    Say("LLUVIA DE ALMAS", "CastSpell", 1f, p); yield return new WaitForSeconds(0.4f); StartCoroutine(Rain(p, 5 + Phase * 2)); yield return new WaitForSeconds(0.6f); break;
                }
                case Rite.Pages:
                {
                    Say("PÁGINAS PROHIBIDAS", "CastSpell", 1.2f, p); int n = 5 + Phase; var pages = new List<Transform>();
                    for (int i = 0; i < n; i++) pages.Add(Play("page", _e.Body, Color.white, 1.5f, 10f, 117, true).transform);
                    for (float t = 0; t < 1.1f; t += Time.deltaTime)
                    {
                        for (int i = 0; i < n; i++) if (pages[i]) { float a = (i / (float)n) * 6.283f + t * 4f, k = Mathf.Min(1f, t * 2.5f); pages[i].position = _e.Body + Vector2.up * 0.6f + new Vector2(Mathf.Cos(a) * 3.2f, Mathf.Sin(a) * 1.9f) * k; }
                        yield return null;
                    }
                    foreach (var g in pages)
                    {
                        if (g == null) continue; if (p == null || _e.health.IsDead) { Destroy(g.gameObject); continue; }
                        Vector2 at = g.position, d = Aim(p, at);
                        for (int k = 1; k < 9; k++) Motes.One(at + d * k * 0.6f, Vector2.zero, Pale, 0.25f, 1f);       // where it will go
                        yield return new WaitForSeconds(0.16f); if (g) Destroy(g.gameObject);
                        var s = Shoot("page", at, d, 10f, 14f); if (s) { s.life = 1.6f; s.transform.localScale *= 1.5f; } Sfx.PlayAt("page", at, 0.8f);
                    }
                    break;
                }
                case Rite.Ring:
                {
                    Say("ANILLO DE ALMAS", "HeavyAttack", 1.1f, p); yield return new WaitForSeconds(0.45f);
                    for (int i = 0; i < (Phase == 3 ? 2 : 1); i++)
                    {
                        float gap = Vector2.SignedAngle(Vector2.right, Aim(p, Feet)) + Random.Range(35f, 85f) * (Random.value < 0.5f ? -1f : 1f);
                        SoulRing.Spawn(Feet, gap, Phase == 3 ? 58f : 70f, 4f, 10f, Dmg(), _e, Root); CameraFollow.Shake(0.25f, 0.1f); Sfx.PlayAt("dng_moan", Feet, 1f);
                        yield return new WaitForSeconds(1.1f);
                    }
                    break;
                }
                case Rite.Chains:
                {
                    Say("CADENAS DEL OLVIDO", "CastSpell", 1.1f, p); Vector2 at = p.transform.position; var m = Mark(at, 1.2f, 0.85f, 0, "");
                    yield return new WaitForSeconds(0.86f);
                    if (p != null && !p.health.IsDead && !p.health.Invulnerable && ((Vector2)p.transform.position - at).magnitude < 1.25f)
                    {
                        SoulTether.Spawn(at, p, 2.1f, 3.4f, Root); Sfx.PlayAt("dng_chain", at, 1f); UIRoot.Popup(p.Body + Vector2.up * 0.8f, "¡ENCADENADO!", Violet);
                        StartCoroutine(Rain(p, 4 + Phase));
                    }
                    yield return new WaitForSeconds(0.4f); break;
                }
                case Rite.Sacrifice: yield return Sacrifice(p); break;
                case Rite.Echoes: yield return Echoes(p); break;
                case Rite.Requiem: yield return Requiem(p); break;
            }
        }

        // ------------------------------------------------------------ pieces
        static Vector2 Turn(Vector2 v, float deg) => Quaternion.Euler(0, 0, deg) * v;
        static Vector2 Aim(PlayerController p, Vector2 from) { var d = p ? p.Body - from : Vector2.right; return d.sqrMagnitude < 0.01f ? Vector2.right : d.normalized; }

        GameObject Play(string fx, Vector2 at, Color c, float scale = 1f, float fps = 12f, int order = 90, bool loop = false)
        {
            var go = PackFx.Play(Fxs + fx, at, c, scale, fps, order); if (go == null) { go = new GameObject(fx); go.transform.position = at; Destroy(go, 1f); }
            go.transform.SetParent(Root, true); if (loop && go.TryGetComponent<SpriteAnim>(out var an)) { an.loop = true; an.destroyAtEnd = false; }
            return go;
        }

        SkillMark Mark(Vector2 at, float r, float delay, int dmg, string fx, float scale = 1f)
        {
            var m = SkillMark.Spawn(at, r, delay, dmg, _e, fx == "" ? "" : Fxs + fx, Violet, Color.white, Element.None, scale); m.transform.SetParent(Root, true); return m;
        }

        Projectile Shoot(string art, Vector2 from, Vector2 dir, float speed, float fps)
        {
            var ga = GameAssets.I; if (ga == null) return null;
            var s = Projectile.Fire(ga.fireballPrefab, from, dir, speed, Dmg(), _e.health.team, transform); if (s == null) return null;
            var sr = s.GetComponentInChildren<SpriteRenderer>(); var f = PackFx.Frames(Fxs + art);
            if (sr && f.Length > 0)
            {
                sr.sprite = f[0]; sr.color = Color.white; sr.flipY = art == "skull" && dir.x < 0f;
                var an = sr.GetComponent<SpriteAnim>(); if (an == null) an = sr.gameObject.AddComponent<SpriteAnim>();
                an.frames = f; an.fps = fps; an.loop = true; an.destroyAtEnd = false;
            }
            s.gameObject.AddComponent<MoteTrail>().color = Violet; s.transform.SetParent(Root, true); return s;
        }

        /// <summary>Hands break the floor: they hurt, and hold your feet for a moment if they reach you.</summary>
        IEnumerator Grab(Vector2 at, float delay)
        {
            var p = PlayerController.Current; Mark(at, 0.7f, delay, Dmg(), "hands");
            yield return new WaitForSeconds(delay - 0.02f); int before = p ? p.health.hp : 0;
            yield return new WaitForSeconds(0.06f);
            if (p != null && !p.health.IsDead && p.health.hp < before && ((Vector2)p.transform.position - at).magnitude < 1f) { p.Stun(0.7f); UIRoot.Popup(p.Body + Vector2.up * 0.8f, "¡TE AGARRAN!", Pale); }
        }

        IEnumerator Rain(PlayerController p, int n)
        {
            for (int i = 0; i < n && p != null && !p.health.IsDead; i++)
            {
                Vector2 at = (Vector2)p.transform.position + (i % 3 == 0 ? Vector2.zero : Random.insideUnitCircle * 3.2f); StartCoroutine(Fall(at, 0.95f));
                yield return new WaitForSeconds(0.2f);
            }
        }

        IEnumerator Fall(Vector2 at, float delay)
        {
            Mark(at, 0.85f, delay, Dmg(), ""); yield return new WaitForSeconds(delay - 0.3f); Play("soulfall", at + Vector2.down * 0.2f, Color.white, 1f, 13f);
        }

        IEnumerator Sacrifice(PlayerController p)
        {
            EnemyController m = null; foreach (var o in _boss.Minions) if (o != null && !o.health.IsDead && (m == null || o.health.hp > m.health.hp)) m = o;
            if (m == null) yield break;
            Say("SACRIFICIO", "CastSpell", 2.4f, p); _pose.Play("revive", 4f);
            var circle = Play("circle", m.transform.position, Color.white, 0.7f, 4f, -20); float next = 0f;
            for (float t = 0; t < 2.3f; t += Time.deltaTime)
            {
                if (m == null || m.health.IsDead)                  // it died first: the rite breaks and burns him instead
                {
                    if (circle) Destroy(circle); UIRoot.Popup(_e.Body + Vector2.up * 3.4f, "¡RITO INTERRUMPIDO!", UIRoot.Gold); _pose.Play("guard", 6f); Play("burst", _e.Body + Vector2.up, Color.white, 1.6f);
                    _boss.Backfire(0.05f); Motes.Burst(_e.Body + Vector2.up, Violet, 30, 4f); yield return new WaitForSeconds(0.8f); yield break;
                }
                if (circle) circle.transform.position = m.transform.position;
                if (Time.time > next) { next = Time.time + 0.06f; Vector2 a = m.Body, d = _e.Body + Vector2.up - a; Motes.One(a + d * Random.value, d.normalized * 3f, Violet, 0.4f, 2f); }
                yield return null;
            }
            Vector2 at = m.transform.position; _boss.Consume(m);
            Play("pillar", at, Color.white, 1.2f); Combat.Hit(at + Vector2.up * 0.4f, 2f, new DamageInfo { amount = Dmg(1), knockback = 9f, source = _e.health.team, heavy = true, ranged = true }, transform);
            CameraFollow.Shake(0.35f, 0.15f); Sfx.PlayAt("magic_burst", at, 1f);
            int got = _e.health.Heal(Mathf.Max(1, _e.health.maxHP / 14)); if (got > 0) UIRoot.Popup(_e.Body + Vector2.up * 3f, "+" + got, Pale);
        }

        bool Free(Vector2 at)
        {
            var arena = BossArena.For(_e); if (arena != null && !arena.Contains(at, 0.8f)) return false;
            var c = Physics2D.OverlapCircle(at + Vector2.up * 0.95f, 1f, ~0); return c == null || c.isTrigger || c.GetComponentInParent<Actor>() != null;
        }

        IEnumerator Echoes(PlayerController p)
        {
            Say("ECOS", "CastSpell", 2.2f, p); _pose.Play("teleport", 13f); Sfx.PlayAt("blink", Feet, 1f); yield return new WaitForSeconds(0.28f);
            int n = Phase == 3 ? 4 : 3; float off = Random.value * 360f; var spots = new List<Vector2>(); Vector2 c = p ? (Vector2)p.transform.position : Feet;
            for (int i = 0; i < n; i++) for (int k = 0; k < 6; k++) { Vector2 at = c + Turn(Vector2.right, off + i * 360f / n + k * 14f) * (4.6f - k * 0.25f); if (Free(at)) { spots.Add(at); break; } }
            if (spots.Count == 0) yield break;
            int me = Random.Range(0, spots.Count); _e.PlaceAt(spots[me]); if (p) _e.Face(p.Body - _e.Body);
            var f = PackFx.Frames(Fxs + "pose_revive"); var copies = new List<SpriteRenderer>();
            for (int i = 0; i < spots.Count; i++)
            {
                if (i == me || f.Length == 0) continue; var g = Play("pose_revive", spots[i], new Color(0.8f, 0.6f, 1f, 0.6f), 1f, 6f, 0); var sr = g.GetComponent<SpriteRenderer>();
                if (sr) { sr.flipX = p && p.transform.position.x < spots[i].x; sr.spriteSortPoint = SpriteSortPoint.Pivot; copies.Add(sr); } Motes.Burst(spots[i] + Vector2.up * 2f, Violet, 14, 2.5f);
            }
            yield return new WaitForSeconds(0.25f); _pose.Play("revive", 7f); yield return new WaitForSeconds(0.6f);
            foreach (var at in spots) { if (p == null) break; Vector2 from = at + Vector2.up * 1.8f, aim = Aim(p, from); for (int i = -1; i <= 1; i++) Shoot("skull", from + aim, Turn(aim, i * 16f), 6f, 12f); }
            Sfx.PlayAt("magic_burst", Feet, 1f); yield return new WaitForSeconds(0.3f);
            foreach (var sr in copies) if (sr) { Motes.Burst((Vector2)sr.transform.position + Vector2.up * 2f, Violet, 18, 2.5f); Destroy(sr.gameObject); }
        }

        IEnumerator Requiem(PlayerController p)
        {
            Say("RÉQUIEM", "CastSpell", 1.4f, p); _pose.Play("rage", 7f, true); Sfx.Play("bell");
            Vector2 a = p.transform.position, at = a; for (int k = 0; k < 14; k++) { at = a + Random.insideUnitCircle.normalized * 2.6f; if (Free(at)) break; at = a; }
            var night = RequiemNight.Spawn(at, 2.3f, _e, Root); float half = Time.time + 4f; bool moved = false; float skull = Time.time + 2.2f;
            yield return new WaitForSeconds(1.2f); _pose.Stop();
            for (float end = Time.time + 7f; Time.time < end && night != null && p != null && !p.health.IsDead;)
            {
                if (!moved && Time.time > half) { moved = true; for (int k = 0; k < 14; k++) { Vector2 q = at + Random.insideUnitCircle.normalized * 3.6f; if (Free(q)) { night.MoveTo(q); UIRoot.Toast("¡LA VELA SE MUEVE!", 1.4f); Sfx.Play("bell"); break; } } }
                if (Time.time > skull) { skull = Time.time + 1.5f; Vector2 from = _e.Body + Vector2.up; Shoot("skull", from + Aim(p, from) * 1.6f, Aim(p, from), 5f, 12f); }
                yield return null;
            }
            if (night) night.End(); yield return new WaitForSeconds(0.5f);
        }

        /// <summary>He passes to the next phase: rage, and columns of fire open around him in circles.</summary>
        public IEnumerator Fury(int to)
        {
            Phase = to; _bag.Clear(); _busy = true; _e.Hold(2.6f); _pose.Play("rage", 8f, true); Sfx.Play("boss_phase"); Sfx.Play("boss_roar"); CameraFollow.Shake(0.6f, 0.2f);
            UIRoot.Toast(to == 2 ? "«CADA MUERTO ME DEBE UN FAVOR»" : "«ENTONCES MORIREMOS TODOS»", 2.4f); BossHud.Phase(to);
            var arena = BossArena.For(_e); if (arena) arena.Flare(to);
            for (int ring = 0; ring < to; ring++)
            {
                float r = 2.3f + ring * 1.9f; int n = 7 + ring * 4; float off = ring * 17f;
                for (int i = 0; i < n; i++) Mark(Feet + Turn(Vector2.right, off + i * 360f / n) * new Vector2(r, r * 0.8f), 0.75f, 0.8f, Dmg(1), "pillar");
                yield return new WaitForSeconds(0.55f);
            }
            yield return new WaitForSeconds(0.6f); _pose.Stop(); _busy = false; _next = Time.time + 2f;
        }
    }

    /// <summary>A ring of souls that opens along the floor with one gap: run to it, or roll through.</summary>
    public class SoulRing : MonoBehaviour
    {
        float _r = 1.4f, _gap, _open, _speed, _max; int _dmg; bool _hit; EnemyController _o; Transform[] _g; float[] _a;
        public static SoulRing Spawn(Vector2 at, float gap, float open, float speed, float max, int dmg, EnemyController owner, Transform root)
        {
            var go = new GameObject("SoulRing"); go.transform.SetParent(root); go.transform.position = at; var s = go.AddComponent<SoulRing>();
            s._gap = gap; s._open = open; s._speed = speed; s._max = max; s._dmg = dmg; s._o = owner; var list = new List<Transform>(); var ang = new List<float>();
            for (float a = open / 2f; a < 360f - open / 2f; a += 9f)
            {
                var g = PackFx.Play("SummonerFx/ghost", at, Color.white, 1f, 9f, 95); if (g == null) break; g.transform.SetParent(go.transform, true);
                var an = g.GetComponent<SpriteAnim>(); an.loop = true; an.destroyAtEnd = false; g.transform.rotation = Quaternion.Euler(0, 0, gap + a); list.Add(g.transform); ang.Add((gap + a) * Mathf.Deg2Rad);
            }
            s._g = list.ToArray(); s._a = ang.ToArray(); s.Lay(); return s;
        }
        void Lay() { for (int i = 0; i < _g.Length; i++) if (_g[i]) _g[i].localPosition = new Vector3(Mathf.Cos(_a[i]), Mathf.Sin(_a[i])) * _r; }
        void Update()
        {
            if (GameManager.Paused) return;
            _r += _speed * Time.deltaTime; Lay(); if (_r > _max || _o == null || _o.health.IsDead) { Destroy(gameObject); return; }
            var p = PlayerController.Current; if (_hit || p == null || p.health.IsDead || p.health.Invulnerable) return;
            Vector2 d = (Vector2)p.transform.position - (Vector2)transform.position; if (Mathf.Abs(d.magnitude - _r) > 0.32f) return;
            if (Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, _gap)) < _open / 2f) return;
            _hit = p.health.Damage(new DamageInfo { amount = _dmg, direction = d.normalized, knockback = 6f, source = _o.health.team, ranged = true, attacker = _o.transform });
        }
    }

    /// <summary>Chains from a skull on the floor to your feet: you can move and roll, but not leave.</summary>
    public class SoulTether : MonoBehaviour
    {
        PlayerController _p; Rigidbody2D _rb; float _r, _end; readonly List<Transform> _links = new List<Transform>(); public static bool Holding { get; private set; }
        public static SoulTether Spawn(Vector2 at, PlayerController p, float r, float seconds, Transform root)
        {
            var go = PackFx.Play("SummonerFx/lock", at, Color.white, 1f, 4f, -5) ?? new GameObject("SoulTether"); go.transform.SetParent(root, true); go.transform.position = at;
            if (go.TryGetComponent<SpriteAnim>(out var an)) { an.loop = true; an.destroyAtEnd = false; }
            var t = go.AddComponent<SoulTether>(); t._p = p; t._rb = p.GetComponent<Rigidbody2D>(); t._r = r; t._end = Time.time + seconds; Holding = true;
            var f = PackFx.Frames("SummonerFx/chain");
            for (int i = 0; i < 9 && f.Length > 0; i++) { var l = new GameObject("link"); l.transform.SetParent(go.transform, false); var sr = l.AddComponent<SpriteRenderer>(); sr.sprite = f[i % f.Length]; sr.sortingOrder = -4; t._links.Add(l.transform); }
            return t;
        }
        void FixedUpdate()
        {
            if (_p == null || _rb == null) return; Vector2 a = transform.position, d = _rb.position - a;
            if (d.magnitude > _r) { _rb.position = a + d.normalized * _r; Vector2 n = d.normalized; float o = Vector2.Dot(_rb.linearVelocity, n); if (o > 0) _rb.linearVelocity -= n * o; }
        }
        void LateUpdate()
        {
            if (_p == null || _p.health.IsDead || Time.time > _end) { Motes.Burst(transform.position, SummonerRites.Pale, 14, 2.5f); Sfx.PlayAt("break", transform.position, 0.7f); Destroy(gameObject); return; }
            Vector2 a = transform.position, d = (Vector2)_p.transform.position + Vector2.up * 0.15f - a; float slack = Mathf.Max(0f, _r - d.magnitude) * 0.35f, ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            for (int i = 0; i < _links.Count; i++) { float k = (i + 1f) / (_links.Count + 1f); _links[i].position = a + d * k + Vector2.down * Mathf.Sin(k * Mathf.PI) * slack; _links[i].rotation = Quaternion.Euler(0, 0, ang); }
        }
        void OnDestroy() { Holding = false; }
    }

    /// <summary>Réquiem: darkness over everything but the light of one great candle. Outside it, the dead bite.</summary>
    public class RequiemNight : MonoBehaviour
    {
        static Sprite _dark; SpriteRenderer _sr; EnemyController _o; float _r, _born, _next, _end = -1f; Vector2 _to; GameObject _candle; public float Radius => _r;
        public static RequiemNight Spawn(Vector2 at, float radius, EnemyController owner, Transform root)
        {
            if (_dark == null)
            {
                const int N = 256; var tx = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; var px = new Color32[N * N];
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float q = new Vector2(x - N / 2 + 0.5f, y - N / 2 + 0.5f).magnitude / 20f;             // 20 px = the edge of the light
                    byte al = (byte)(q < 0.9f ? 0 : q < 1f ? 95 : q < 1.1f ? 165 : 215); px[y * N + x] = q >= 0.94f && q < 1f ? new Color32(166, 77, 255, 200) : new Color32(9, 5, 20, al);
                }
                tx.SetPixels32(px); tx.Apply(); _dark = Sprite.Create(tx, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 20f, 0, SpriteMeshType.FullRect);
            }
            var go = new GameObject("RequiemNight"); go.transform.SetParent(root); go.transform.position = at; var n = go.AddComponent<RequiemNight>(); n._r = radius; n._o = owner; n._born = Time.time; n._to = at;
            var d = new GameObject("dark"); d.transform.SetParent(go.transform, false); d.transform.localScale = new Vector3(radius, radius, 1f); n._sr = d.AddComponent<SpriteRenderer>(); n._sr.sprite = _dark; n._sr.sortingOrder = 112; n._sr.color = new Color(1, 1, 1, 0);
            n._candle = PackFx.Play("SummonerFx/altar", at, Color.white, 1f, 8f, 0); if (n._candle) { n._candle.transform.SetParent(go.transform, true); var an = n._candle.GetComponent<SpriteAnim>(); an.loop = true; an.destroyAtEnd = false; n._candle.GetComponent<SpriteRenderer>().spriteSortPoint = SpriteSortPoint.Pivot; }
            LightGlow.Attach(go.transform, new Vector2(0, 1f), radius * 1.5f, new Color(1f, 0.85f, 0.6f), 0.9f, true); return n;
        }
        public void MoveTo(Vector2 at) { _to = at; }
        public void End() { if (_end < 0) _end = Time.time; }
        public bool Safe(Vector2 at) => (at - (Vector2)transform.position).magnitude < _r;
        void Update()
        {
            if (GameManager.Paused) return;
            transform.position = Vector2.MoveTowards(transform.position, _to, 1.9f * Time.deltaTime); float t = Time.time - _born; if (_o == null || _o.health.IsDead || t > 12f) End();
            float al = Mathf.Clamp01(t / 1.1f); if (_end >= 0) al = 1f - (Time.time - _end) / 0.5f; if (al <= 0f && _end >= 0) { Destroy(gameObject); return; }
            _sr.color = new Color(1, 1, 1, al);
            var p = PlayerController.Current; if (_end >= 0 || t < 1.7f || p == null || p.health.IsDead || Time.time < _next) return;
            if (Safe(p.transform.position)) return; _next = Time.time + 0.75f;
            p.health.Damage(new DamageInfo { amount = 2, source = _o.health.team, ranged = true }); PackFx.Play("SummonerFx/hands", (Vector2)p.transform.position + Vector2.down * 0.1f, Color.white, 0.8f, 16f, 118); Sfx.PlayAt("dng_whisper", p.transform.position, 1f);
        }
    }
}
