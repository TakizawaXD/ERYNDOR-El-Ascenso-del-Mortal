using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The lords of the ten castles fight in three phases (v2.0), each lord with his own attacks. Every one is
    /// announced: a mark on the ground, a ring you jump through with a roll, or a pause before the shots.</summary>
    [RequireComponent(typeof(EnemyController))]
    public class LordBrain : MonoBehaviour
    {
        enum A { Charge, Waves, Rain, Lines, Cross, Ring, Spiral, Leap, Blink, Rows, Chase, Pools }
        class Lord { public string[] names; public A[][] sets; public Color color; public Element element; }
        static Lord L(Color c, Element el, string p1, string p2, string p3, A[] a, A[] b, A[] d) => new Lord { color = c, element = el, names = new[] { p1, p2, p3 }, sets = new[] { a, b, d } };
        static A[] S(params A[] a) => a;

        static readonly Dictionary<string, Lord> Lords = new Dictionary<string, Lord>
        {
            ["boss_K0"] = L(new Color(1f, 0.6f, 0.3f), Element.None, "EL SEÑOR DE LA GUERRA", "LA EMBESTIDA", "EL TERREMOTO", S(A.Charge, A.Waves), S(A.Charge, A.Lines, A.Charge), S(A.Waves, A.Rain, A.Charge)),
            ["boss_K1"] = L(new Color(0.6f, 1f, 0.5f), Element.None, "LA CACERÍA", "SALTOS DEL ALFA", "HAMBRE", S(A.Leap, A.Chase), S(A.Leap, A.Leap, A.Lines), S(A.Leap, A.Rain, A.Leap)),
            ["boss_K2"] = L(new Color(0.5f, 0.95f, 1f), Element.Holy, "EL GUARDIÁN DESPIERTA", "LAS RUNAS CRUZADAS", "EL SELLO ROTO", S(A.Cross, A.Waves), S(A.Cross, A.Ring), S(A.Cross, A.Spiral, A.Cross)),
            ["boss_K3"] = L(new Color(1f, 0.2f, 0.3f), Element.None, "EL PRIMER TRAGO", "CHARCOS DE SANGRE: NO DEJES QUE BEBA", "EL BANQUETE", S(A.Rain, A.Blink), S(A.Pools, A.Ring), S(A.Pools, A.Blink, A.Rain)),
            ["boss_K4"] = L(EspectroFx.Glow, Element.Frost, "LA LUZ QUE ENGAÑA", "APARECE Y DESAPARECE", "LA TORMENTA HELADA", S(A.Blink, A.Ring), S(A.Blink, A.Chase, A.Blink), S(A.Blink, A.Spiral, A.Rain)),
            ["boss_K5"] = L(new Color(1f, 0.8f, 0.35f), Element.None, "EL TORO DE LAS ARENAS", "EL LABERINTO", "LA ESTAMPIDA", S(A.Charge, A.Lines), S(A.Rows, A.Charge), S(A.Charge, A.Charge, A.Charge, A.Waves)),
            ["boss_K6"] = L(new Color(1f, 0.45f, 0.1f), Element.Fire, "LA FRAGUA ARDE", "LLUVIA DE BRASAS", "EL CORAZÓN DEL VOLCÁN", S(A.Ring, A.Chase), S(A.Rain, A.Ring), S(A.Rain, A.Spiral, A.Waves)),
            ["boss_K7"] = L(new Color(0.75f, 0.4f, 1f), Element.None, "EL PRIMER RELOJ", "EL TIEMPO SE TUERCE", "LA ÚLTIMA ARENA", S(A.Spiral, A.Blink), S(A.Cross, A.Blink, A.Ring), S(A.Spiral, A.Cross, A.Blink, A.Rain)),
            ["boss_K8"] = L(new Color(0.6f, 0.8f, 1f), Element.Holy, "EL REY DESENVAINA", "LA LLUVIA DE ESPADAS", "EL JURAMENTO", S(A.Lines, A.Waves), S(A.Rows, A.Charge), S(A.Rows, A.Waves, A.Cross, A.Charge)),
            ["boss_K9"] = L(new Color(0.4f, 1f, 0.9f), Element.None, "TODOS A CUBIERTA", "FUEGO DE CAÑONES", "EL ABISMO LLAMA", S(A.Rows, A.Chase), S(A.Rows, A.Rain), S(A.Pools, A.Rows, A.Waves)),
        };
        public static bool Has(string flag) => flag != null && Lords.ContainsKey(flag);

        EnemyController _e; Lord _l; Rigidbody2D _rb; int _phase = -1, _i; float _next; bool _busy;
        public int Phase => _phase;
        /// <summary>Attacks launched so far (tests).</summary>
        public int Cast { get; private set; }

        void Start()
        {
            _e = GetComponent<EnemyController>(); _rb = GetComponent<Rigidbody2D>();
            if (!Lords.TryGetValue(_e.bossFlag ?? "", out _l)) enabled = false;
        }

        void OnDisable() { StopAllCoroutines(); _busy = false; if (_e) _e.shielded = false; }

        bool Ghost => _e.typeId == EspectroFx.TypeId;      // El Espectro Fatuo: green columns, comets, slashes and vortices of his own

        int Dmg(float k) => Mathf.Max(2, Mathf.RoundToInt(_e.damage * k));

        void Update()
        {
            var p = PlayerController.Current;
            if (_e.health.IsDead || p == null || p.health.IsDead || !_e.Engaged || GameManager.Paused) return;
            float f = _e.health.hp / (float)Mathf.Max(1, _e.health.maxHP);
            int ph = f > 0.66f ? 0 : f > 0.33f ? 1 : 2;
            if (ph > _phase)
            {
                _phase = ph; _i = 0; _next = Time.time + 2.2f;
                UIRoot.TitleCard(ph == 0 ? _e.displayName : "FASE " + (ph + 1), _l.names[ph]);
                if (ph > 0) StartCoroutine(Turn());
                return;
            }
            if (_busy || Time.time < _next || _e.Stunned) return;
            var set = _l.sets[_phase]; StartCoroutine(Do(set[_i++ % set.Length], p));
        }

        /// <summary>The change of phase: a moment untouchable and a ring that pushes you back.</summary>
        IEnumerator Turn()
        {
            _e.shielded = true; Sfx.Play("boss_phase"); CameraFollow.Shake(0.4f, 0.14f);
            BossWave.Spawn(transform.position, _l.color, 7f, 8f, Dmg(0.5f), transform);
            yield return new WaitForSeconds(1.4f);
            _e.shielded = false;
        }

        IEnumerator Do(A a, PlayerController p)
        {
            _busy = true; Cast++;
            yield return One(a, p);
            _busy = false; _next = Time.time + (_phase == 0 ? 4.2f : _phase == 1 ? 3.2f : 2.4f);
        }

        bool Ground(Vector2 at) { var wi = WorldInfo.Current; return wi == null || wi.Walkable(at); }
        void Mark(Vector2 at, float r, float delay, float k = 1f) { if (!Ground(at)) return; var m = BossMarker.Spawn(at, _l.color, r, delay, Dmg(k), transform, _l.element == Element.Fire ? FxKind.Explosion : FxKind.Dust); if (Ghost) m.onEnd = () => EspectroFx.Pillar(at); }

        void Shot(Vector2 dir, float speed, bool slash = false)
        {
            if (Ghost) { var c = EspectroFx.Comet(_e.Body + dir * 0.8f, dir, speed, Dmg(0.7f), transform, slash); if (c) c.element = _l.element; return; }
            var a = GameAssets.I; if (a == null) return;
            var pf = _l.element == Element.Fire || a.magicBoltPrefab == null ? a.fireballPrefab : a.magicBoltPrefab;
            var s = Projectile.Fire(pf, _e.Body + dir * 0.8f, dir, speed, Dmg(0.7f), Team.Enemy, transform);
            if (s == null) return;
            s.element = _l.element; var sr = s.GetComponentInChildren<SpriteRenderer>(); if (sr) sr.color = _l.color;
        }

        static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));

        /// <summary>Slides to a place, stopping at the walls.</summary>
        IEnumerator Slide(Vector2 to, float time)
        {
            Vector2 from = _rb.position;
            for (float t = 0; t < time; t += Time.deltaTime)
            {
                Vector2 at = Vector2.Lerp(from, to, t / time);
                if (!Ground(at)) yield break;
                _rb.position = at; yield return null;
            }
        }

        IEnumerator One(A a, PlayerController p)
        {
            Vector2 me = transform.position, him = p.transform.position, d = (him - me).sqrMagnitude > 0.01f ? (him - me).normalized : Vector2.down;
            switch (a)
            {
                case A.Charge:                                                  // the road he will take is marked first
                    for (int i = 1; i <= 6; i++) Mark(me + d * i * 1.2f, 0.7f, 0.75f + i * 0.05f, 0.9f);
                    MonsterVoices.Roar(_e, 0.6f); _e.HoldStill(0.75f); yield return new WaitForSeconds(0.75f);
                    yield return Slide(me + d * 7f, 0.4f); CameraFollow.Shake(0.2f, 0.08f); break;
                case A.Waves:
                    for (int i = 0; i <= _phase; i++) { BossWave.Spawn(transform.position, _l.color, 5.5f + i, 9f, Dmg(0.8f), transform); Sfx.Play("quake", 0.6f); yield return new WaitForSeconds(0.85f); }
                    break;
                case A.Rain:
                    for (int i = 0; i < 6 + _phase * 3; i++) { Mark((Vector2)p.transform.position + (i % 3 == 0 ? Vector2.zero : Random.insideUnitCircle * 4f), 0.95f, 1f, 0.9f); yield return new WaitForSeconds(0.16f); }
                    break;
                case A.Lines:                                                   // three cracks that open like a fan
                    for (int i = 1; i <= 7; i++) { for (int k = -1; k <= 1; k++) Mark(me + Dir(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + k * 28f) * i * 1.15f, 0.62f, 0.8f, 0.8f); yield return new WaitForSeconds(0.07f); }
                    break;
                case A.Cross:                                                   // a cross on you, then the same turned 45 degrees
                    for (int k = 0; k < 2; k++)
                    {
                        Vector2 c = p.transform.position;
                        for (int i = -4; i <= 4; i++) { Mark(c + Dir(k * 45f) * i * 1.1f, 0.6f, 1f, 0.9f); if (i != 0) Mark(c + Dir(90f + k * 45f) * i * 1.1f, 0.6f, 1f, 0.9f); }
                        Sfx.Play("summon", 0.5f); yield return new WaitForSeconds(0.9f);
                    }
                    break;
                case A.Ring:
                    for (int k = 0; k <= _phase; k++) { int n = 10 + _phase * 2; for (int i = 0; i < n; i++) Shot(Dir((i + k * 0.5f) * 360f / n), 4.6f); Sfx.Play("fire_ignite", 0.6f); yield return new WaitForSeconds(0.7f); }
                    break;
                case A.Spiral:
                    float from = Random.Range(0f, 360f);
                    for (int i = 0; i < 22 + _phase * 6; i++) { Shot(Dir(from + i * 23f), 4.4f); if (_phase == 2) Shot(Dir(from + 180f + i * 23f), 4.4f); yield return new WaitForSeconds(0.08f); }
                    break;
                case A.Leap:                                                    // he lands where you were
                    if (!Ground(him)) break;
                    Mark(him, 1.5f, 0.7f, 1.1f); Sfx.Play("roll"); yield return new WaitForSeconds(0.25f);
                    yield return Slide(him, 0.42f); CameraFollow.Shake(0.2f, 0.1f); break;
                case A.Blink:
                    Vector2 to = him - d * 2.4f;
                    for (int i = 0; i < 12; i++) { var t = him + Dir(Random.Range(0f, 360f)) * Random.Range(2.6f, 4f); if (Ground(t)) { to = t; break; } }
                    if (!Ground(to)) break;
                    if (Ghost) { EspectroFx.Vortex(me); EspectroFx.Vortex(to); }
                    Fx.Spawn(FxKind.Poof, me); _rb.position = to; transform.position = to; Fx.Spawn(FxKind.Poof, to); Sfx.Play("summon", 0.6f); yield return new WaitForSeconds(0.45f);
                    for (int i = -1; i <= 1; i++) { Vector2 v = (Vector2)p.transform.position - to; Shot(Dir(Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg + i * 18f), 5.6f, Ghost); }
                    break;
                case A.Rows:                                                    // rows across the hall with one safe gap each
                    for (int r = 0; r < 3; r++)
                    {
                        Vector2 c = p.transform.position; int gap = Random.Range(-2, 3); bool flat = r % 2 == 0;
                        for (int i = -5; i <= 5; i++) if (i != gap) for (int q = -1; q <= 1; q++) Mark(c + (flat ? new Vector2(i * 1.3f, q * 1.3f) : new Vector2(q * 1.3f, i * 1.3f)), 0.62f, 1.15f, 0.9f);
                        yield return new WaitForSeconds(1.25f);
                    }
                    break;
                case A.Chase:                                                   // marks that follow your steps
                    for (int i = 0; i < 8 + _phase * 3; i++) { Mark(p.transform.position, 0.85f, 0.7f, 0.8f); yield return new WaitForSeconds(0.28f); }
                    break;
                case A.Pools:                                                   // while he stands near one, he heals: burn time or push him away
                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 at = me + Dir(i * 120f + Random.Range(0f, 60f)) * 3f; if (!Ground(at)) continue;
                        var g = new GameObject("pool"); g.transform.position = at; g.AddComponent<LordPool>().Init(_e, _l.color);
                    }
                    yield return new WaitForSeconds(0.6f); break;
            }
        }
    }
}
