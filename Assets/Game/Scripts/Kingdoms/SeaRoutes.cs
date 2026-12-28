using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The sea between the two continents (2026-12-26): piers on both coasts and on the islands of the strait, ships that go to and fro, and
    /// voyages that are sailed for real: you go aboard and watch the islands go by (E: skip the crossing). The routes come from
    /// Tools/reinos/comarca.py, which finds them over open water.</summary>
    public class SeaRoutes : MonoBehaviour
    {
        public class Route { public string id, toA, toB; public Vector2 a, b, da, db; public List<Vector2> pts = new List<Vector2>(); public float length; }
        public static readonly List<Route> All = new List<Route>();
        public static bool Has(string id) => RealmLand.On && All.Exists(r => r.id == id);
        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        /// <summary>RUTA id ax ar dax dar bx br dbx dbr TITLE_OF_B TITLE_OF_A x,r;x,r... (rows grow to the south).</summary>
        public static void Read(string[] p, System.Func<float, float, Vector2> at)
        {
            var r = new Route { id = p[1], a = at(F(p[2]), F(p[3])), da = new Vector2(F(p[4]), -F(p[5])), b = at(F(p[6]), F(p[7])), db = new Vector2(F(p[8]), -F(p[9])), toB = p[10].Replace('_', ' '), toA = p[11].Replace('_', ' ') };
            r.pts.Add(r.a + r.da * 3.6f); foreach (var s in p[12].Split(';')) { var q = s.Split(','); r.pts.Add(at(F(q[0]), F(q[1]))); } r.pts.Add(r.b + r.db * 3.6f);
            for (int i = 1; i < r.pts.Count; i++) r.length += Vector2.Distance(r.pts[i - 1], r.pts[i]); All.Add(r);
        }
        public static Vector2 Along(Route r, float d, out Vector2 dir)
        {
            dir = Vector2.right; for (int i = 1; i < r.pts.Count; i++) { Vector2 v = r.pts[i] - r.pts[i - 1]; float l = v.magnitude; if (l < 0.01f) continue; dir = v / l; if (d <= l) return r.pts[i - 1] + dir * Mathf.Max(0, d); d -= l; } return r.pts[r.pts.Count - 1];
        }

        static Sprite[] _ship; static Sprite _rail;
        /// <summary>The brigantine of the short trips (four drawings, Tools/reinos/bergantin.py): it rests on its waterline.</summary>
        public static Sprite[] Ships { get { if (_ship == null || !_ship[0]) { var t = RealmArt.Picture("bergantin"); if (t) _ship = SeaPorts.Cut(t, 4, new Vector2(0.5f, 18f / t.height)); } return _ship; } }
        public static Sprite Ship => Ships != null ? _ship[(int)(Time.time * 4f) % 4] : null;
        /// <summary>Its front rail, a child of the ship: over the feet of whoever sails.</summary>
        public static SpriteRenderer Rail(SpriteRenderer ship, int order) { if (!_rail) { var t = RealmArt.Picture("bergantin_borda"); if (t) _rail = SeaPorts.Cut(t, 1, new Vector2(0.5f, 18f / t.height))[0]; } var r = new GameObject("borda").AddComponent<SpriteRenderer>(); r.transform.SetParent(ship.transform, false); r.sprite = _rail; r.sortingOrder = order; return r; }
        /// <summary>Where it lies at anchor: off the end of the pier, masts and all, on any side.</summary>
        static Vector2 Berth(Vector2 land, Vector2 sea) => land + (sea.y < -0.5f ? sea * 9.6f : sea.y > 0.5f ? sea * 3.6f : sea * 7.4f + Vector2.down * 1.6f);
        class Sail { public Route r; public float phase, speed; public GameObject go; public SpriteRenderer sr, rail; public float wake; }
        readonly List<Sail> _sails = new List<Sail>();

        void Start()
        {
            SeaPorts.Build(transform); foreach (var r in All)
            {
                Pier(r, true); Pier(r, false); int n = r.length > 60f ? 2 : 1; for (int k = 0; k < n; k++) _sails.Add(new Sail { r = r, phase = (k + 0.35f) / n * 2f * r.length, speed = 1.9f + 0.3f * k });
            }
        }
        void Pier(Route r, bool atA)
        {
            Vector2 land = atA ? r.a : r.b, sea = atA ? r.da : r.db; string to = atA ? r.toB : r.toA; var go = new GameObject("Muelle_" + r.id + (atA ? "_a" : "_b")); go.transform.SetParent(transform, false); go.transform.position = land + sea * 1.3f;
            var art = SouthLands.Art("South/Art/dock"); if (art != null && art.Length > 0) { var d = new GameObject("dock"); d.transform.SetParent(go.transform, false); d.transform.position = land + sea * 0.6f + (sea.x != 0 ? Vector2.right : Vector2.down) * 1.5f; var sr = d.AddComponent<SpriteRenderer>(); sr.sprite = art[0]; sr.sortingOrder = -60; if (sea.x != 0) d.transform.rotation = Quaternion.Euler(0, 0, 90); }
            var b = new GameObject("barco"); b.transform.SetParent(go.transform, false); b.transform.position = Berth(land, sea); var bs = b.AddComponent<SpriteRenderer>(); bs.sprite = Ship; bs.sortingOrder = -40; bs.flipX = sea.x < 0; Rail(bs, -39).flipX = bs.flipX; b.AddComponent<Bob>();
            LightGlow.Attach(go.transform, new Vector2(0, 0.8f), 2.6f, new Color(1f, 0.85f, 0.5f), 0.6f); var door = go.AddComponent<CaveDoor>(); door.label = "ZARPAR: " + to; door.promptHeight = 1.2f; door.Use = () => SeaRide.Begin(r, atA, b);
            var poi = go.AddComponent<WorldPOI>(); poi.poiName = "BARCO A " + to; poi.kind = "village";
        }

        void Update()
        {
            var hero = PlayerController.Current; if (hero == null) return; Vector2 p = hero.transform.position;
            foreach (var s in _sails)
            {
                float d = Mathf.PingPong(Time.time * s.speed + s.phase, s.r.length); bool back = Mathf.Repeat(Time.time * s.speed + s.phase, s.r.length * 2f) > s.r.length; Vector2 at = Along(s.r, d, out var dir); bool near = (at - p).sqrMagnitude < 34f * 34f && d > 6f && d < s.r.length - 6f && !(SeaRide.On && (at - p).sqrMagnitude < 25f);
                if (!near) { if (s.go) { Destroy(s.go); s.go = null; } continue; }
                if (!s.go) { s.go = new GameObject("velero"); s.go.transform.SetParent(transform, false); s.sr = s.go.AddComponent<SpriteRenderer>(); s.sr.sprite = Ship; s.sr.sortingOrder = -39; s.rail = Rail(s.sr, -38); }
                Float(s.go.transform, s.sr, at, back ? -dir : dir, ref s.wake); s.rail.flipX = s.sr.flipX;
            }
        }
        public static void Float(Transform t, SpriteRenderer sr, Vector2 at, Vector2 dir, ref float wake)
        {
            t.position = at + new Vector2(0, Mathf.Sin(Time.time * 1.7f) * 0.07f * (1f + SeaLife.Swell) - 0.6f); t.rotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 1.1f) * (1.2f + 2.4f * SeaLife.Swell)); sr.sprite = Ship; if (Mathf.Abs(dir.x) > 0.15f) sr.flipX = dir.x < 0;
            if (Time.time < wake) return; wake = Time.time + 0.12f; Motes.One(at - dir * 3.4f + new Vector2(Random.Range(-0.3f, 0.3f), -0.5f + Random.Range(-0.2f, 0.2f)), -dir * 0.5f + Random.insideUnitCircle * 0.25f, new Color(0.88f, 0.97f, 1f, 0.85f), 1.2f, 0.11f, false);
        }
        void OnDestroy() { if (_ship != null && _ship[0]) Destroy(_ship[0].texture); _ship = null; if (_rail) Destroy(_rail.texture); _rail = null; }
    }

    /// <summary>A crossing: the ship carries the hero along the route; nobody attacks aboard.</summary>
    public class SeaRide : MonoBehaviour
    {
        public static bool On => _i != null; static SeaRide _i;
        const float Speed = 5.2f; SeaRoutes.Route _r; bool _fromA, _ending; float _d, _v, _wake, _from; PlayerController _p; Rigidbody2D _rb; SpriteRenderer _sr, _rail; GameObject _moored;
        public static void Begin(SeaRoutes.Route r, bool fromA, GameObject moored)
        {
            var p = PlayerController.Current; if (On || p == null || p.health.IsDead || GameManager.Transitioning) return; if (SeaLife.Storm > 0.6f) { UIRoot.Toast("CON ESTA TORMENTA NO SALE NINGÚN BARCO", 2.2f); return; }
            var go = new GameObject("Travesia"); _i = go.AddComponent<SeaRide>(); _i._r = r; _i._fromA = fromA; _i._p = p; _i._moored = moored; if (moored) moored.SetActive(false); _i._sr = go.AddComponent<SpriteRenderer>(); _i._sr.sprite = SeaRoutes.Ship; _i._sr.sortingOrder = -38; _i._rail = SeaRoutes.Rail(_i._sr, 5); _i._from = Time.time;
            _i._rb = p.GetComponent<Rigidbody2D>(); _i._rb.linearVelocity = Vector2.zero; _i._rb.simulated = false; p.health.SetInvulnerable(true); Sfx.Play("sea_wave", 0.8f); UIRoot.Toast("Rumbo a " + UIRoot.Pretty(fromA ? r.toB : r.toA) + " · tecla E: llegar ya", 3f); _i.LateUpdate();
        }
        Vector2 Landing => _fromA ? _r.b : _r.a;
        void LateUpdate()
        {
            if (_p == null) { Destroy(gameObject); return; } if (GameManager.Paused) return; _v = Mathf.MoveTowards(_v, Speed * Mathf.Clamp((_r.length - _d) / 6f, 0.25f, 1f), Time.deltaTime * 3f); _d += _v * Time.deltaTime; Vector2 at = SeaRoutes.Along(_r, _fromA ? _d : _r.length - _d, out var dir); if (!_fromA) dir = -dir;
            SeaRoutes.Float(transform, _sr, at, dir, ref _wake); _rail.flipX = _sr.flipX; var pos = transform.TransformPoint(new Vector3(_sr.flipX ? -0.6f : 0.6f, 3.25f, 0)); _p.transform.position = pos; _rb.position = pos; if (_ending) return;
            bool skip = GameInput.Interact && Time.time > _from + 0.6f; if (_d < _r.length - 0.3f && !skip) return; if (skip) { _ending = true; GameManager.Travel(Landing, Vector2.up, null); StartCoroutine(Skip()); } else End();
        }
        System.Collections.IEnumerator Skip() { yield return new WaitForSecondsRealtime(0.36f); while (UIRoot.FadeAlpha < 0.98f && GameManager.Transitioning) yield return null; End(); }
        void End()
        {
            if (_p) { _rb.simulated = true; _rb.position = Landing; _rb.linearVelocity = Vector2.zero; _p.transform.position = Landing; _p.health.SetInvulnerable(false); CameraFollow.SnapTo(Landing + Vector2.up * 0.5f); }
            GameManager.State?.Set("viaje_mar_" + _r.id); UIRoot.Toast(_fromA ? _r.toB : _r.toA, 2.2f); _i = null; if (_moored) _moored.SetActive(true); Destroy(gameObject);
        }
        void OnDestroy() { if (_i == this) { _i = null; if (_p) { _rb.simulated = true; _p.health.SetInvulnerable(false); } if (_moored) _moored.SetActive(true); } }
    }
}
