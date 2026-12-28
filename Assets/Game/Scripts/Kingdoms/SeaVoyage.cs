using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The harbours of the six capitals and of the first town, and the long ways between them (2026-12-28). From Resources/Reinos/mares.txt
    /// (Tools/reinos/mares.py), which finds them over open water.</summary>
    public static class SeaPorts
    {
        public class Port { public string id, name; public Vector2 at, dir; public Vector2 Berth => at + dir * 11f; }
        public static readonly List<Port> All = new List<Port>(); static readonly Dictionary<string, List<Vector2>> _ways = new Dictionary<string, List<Vector2>>();
        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        public static Port Get(string id) => All.Find(p => p.id == id);

        public static void Read(System.Func<float, float, Vector2> at)
        {
            All.Clear(); _ways.Clear(); var t = Resources.Load<TextAsset>("Reinos/mares"); if (t == null) { Debug.LogError("[Mar] falta Resources/Reinos/mares.txt (python Tools/reinos/mares.py)"); return; }
            foreach (var l in t.text.Replace("\r", "").Split('\n'))
            {
                var p = l.Split(' ');
                if (p[0] == "PUERTO") All.Add(new Port { id = p[1], at = at(F(p[2]), F(p[3])), dir = new Vector2(F(p[4]), -F(p[5])), name = p[6].Replace('_', ' ') });
                else if (p[0] == "MAR") _ways[p[1] + ">" + p[2]] = p[3].Split(';').Select(s => { var q = s.Split(','); return at(F(q[0]), F(q[1])); }).ToList();
            }
            Resources.UnloadAsset(t);
        }
        /// <summary>The course from one harbour to another, from berth to berth.</summary>
        public static List<Vector2> Way(Port a, Port b)
        {
            if (!_ways.TryGetValue(a.id + ">" + b.id, out var w)) { if (!_ways.TryGetValue(b.id + ">" + a.id, out w)) return null; w = Enumerable.Reverse(w).ToList(); } else w = new List<Vector2>(w);
            w[0] = a.Berth; w[w.Count - 1] = b.Berth; return w;
        }
        /// <summary>Nothing grows on a pier or in front of it.</summary>
        public static bool OnPier(Vector2 q) { foreach (var p in All) { Vector2 v = q - p.at; float along = Vector2.Dot(v, p.dir), across = p.dir.x != 0 ? v.y : v.x; if (along > -2f && along < 7f && across > -3f && across < 2.2f) return true; } return false; }
        public static float Length(List<Vector2> w) { float d = 0; for (int i = 1; i < w.Count; i++) d += Vector2.Distance(w[i - 1], w[i]); return d; }

        static Sprite[] _ship; static Sprite _rail; static readonly Dictionary<string, Sprite[]> _art = new Dictionary<string, Sprite[]>();
        internal static Sprite[] Cut(Texture2D t, int n, Vector2 pivot) { var s = new Sprite[n]; int w = t.width / n; for (int i = 0; i < n; i++) s[i] = Sprite.Create(t, new Rect(i * w, 0, w, t.height), pivot, 16f, 0, SpriteMeshType.FullRect); return s; }
        /// <summary>The galleon (four drawings: the sails breathe); it rests on its waterline.</summary>
        public static Sprite[] Ship { get { if (_ship == null || !_ship[0]) { var t = RealmArt.Picture("galeon"); if (t) _ship = Cut(t, 4, new Vector2(0.5f, 18f / t.height)); } return _ship; } }
        public static Sprite Rail { get { if (!_rail) { var t = RealmArt.Picture("galeon_borda"); if (t) _rail = Cut(t, 1, new Vector2(0.5f, 18f / t.height))[0]; } return _rail; } }
        public static Sprite[] Foe(string n, int frames, Vector2 pivot) { if (_art.TryGetValue(n, out var s) && s[0]) return s; var t = Load(n); return _art[n] = t ? Cut(t, frames, pivot) : null; }
        static Texture2D Load(string n) { var b = Resources.Load<TextAsset>("Mar/" + n); if (b == null) { Debug.LogError("[Mar] falta " + n); return null; } var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; t.LoadImage(b.bytes, true); Resources.UnloadAsset(b); return t; }

        /// <summary>The piers, each with its galleon at anchor.</summary>
        public static void Build(Transform parent)
        {
            foreach (var p in All)
            {
                var port = p; var go = new GameObject("Puerto_" + p.id); go.transform.SetParent(parent, false); go.transform.position = p.at + p.dir * 1.3f; var art = SouthLands.Art("South/Art/dock");
                if (art != null && art.Length > 0) for (int k = 0; k < 2; k++) { var d = new GameObject("dock"); d.transform.SetParent(go.transform, false); d.transform.position = p.at + p.dir * (0.6f + k * 2.6f) + (p.dir.x != 0 ? Vector2.right : Vector2.down) * 1.5f; var sr = d.AddComponent<SpriteRenderer>(); sr.sprite = art[0]; sr.sortingOrder = -60 - k; if (p.dir.x != 0) d.transform.rotation = Quaternion.Euler(0, 0, 90); }
                var b = new GameObject("galeon"); b.transform.SetParent(go.transform, false); b.transform.position = p.Berth; var bs = b.AddComponent<SpriteRenderer>(); bs.sprite = Ship != null ? Ship[0] : null; bs.sortingOrder = -40; bs.flipX = p.dir.x < 0; b.AddComponent<Bob>(); var r = new GameObject("borda").AddComponent<SpriteRenderer>(); r.transform.SetParent(b.transform, false); r.sprite = Rail; r.sortingOrder = -39; r.flipX = bs.flipX;
                LightGlow.Attach(go.transform, new Vector2(0, 0.8f), 3f, new Color(1f, 0.85f, 0.5f), 0.7f); var door = go.AddComponent<CaveDoor>(); door.label = "ZARPAR"; door.promptHeight = 1.2f; door.Use = () => Menu(port, b);
                var poi = go.AddComponent<WorldPOI>(); poi.poiName = p.id == "puerto" ? "GALEÓN A LAS CAPITALES" : "PUERTO DE " + p.name; poi.kind = "village";
            }
        }

        public static string Minutes(float length) { float s = SeaVoyage.Seconds(length); return s < 100f ? "minuto y medio" : s < 135f ? "dos minutos" : "tres minutos"; }
        public static void Menu(Port from, GameObject moored)
        {
            var o = new List<string>(); var a = new List<System.Action>(); foreach (var p in All) { if (p == from) continue; var to = p; var w = Way(from, p); if (w == null) continue; o.Add(UIRoot.Pretty(p.name) + " · " + Minutes(Length(w))); a.Add(() => { WorldUI.CloseAll(); SeaVoyage.Begin(from, to, moored); }); }
            o.Add("Quedarse en tierra"); a.Add(WorldUI.CloseAll);
            WorldUI.Choice("Capitán del galeón", "La travesía es larga y el mar tiene hambre. Lleva pociones: en cubierta no hay dónde esconderse. ¿Adónde ponemos rumbo?", o.ToArray(), a.ToArray(), null);
        }
    }

    /// <summary>A long crossing on the deck of the galleon: the hero walks and fights on it. The ship stops when something comes out of the water, and only
    /// sails on when it is dead. What is left alive gnaws at the hull; if the hull gives way, the sea returns you to the shore you left.</summary>
    public class SeaVoyage : MonoBehaviour
    {
        public static SeaVoyage I { get; private set; } public static bool On => I != null;
        public static float Seconds(float length) => Mathf.Clamp(length / 9f, 75f, 160f);
        // the deck, from the waterline of the ship, in units (Tools/reinos/galeon.py)
        public const float X0 = -3.45f, X1 = 3.75f, Y0 = 3.05f, Y1 = 4.05f;

        SeaPorts.Port _a, _b; List<Vector2> _w; float _len, _d, _v, _speed, _wake, _bell; int _wave, _waves; readonly List<float> _at = new List<float>(); GameObject _moored; PlayerController _p; Rigidbody2D _rb; RigidbodyInterpolation2D _interp; LayerMask _excl; float _ortho;
        SpriteRenderer _ship, _rail; Transform _hull; bool _ending, _fell; public Transform Deck { get; private set; } public readonly List<SeaFoe> Foes = new List<SeaFoe>(); public float Hull { get; private set; } = 100f; public bool Fighting { get; private set; } public bool Mirror { get; private set; } public PlayerController Hero => _p; public float Progress => _len <= 0 ? 0 : _d / _len; public int Wave => _wave;
        public static int Sunk, Arrived; static readonly string[] Kinds = { "medusa", "tiburon", "ahogado", "serpiente" };

        public static void Begin(SeaPorts.Port a, SeaPorts.Port b, GameObject moored)
        {
            var p = PlayerController.Current; if (On || SeaRide.On || p == null || p.health.IsDead || GameManager.Transitioning) return; if (SeaLife.Storm > 0.6f) { UIRoot.Toast("CON ESTA TORMENTA NO SALE NINGÚN BARCO", 2.2f); return; } var w = SeaPorts.Way(a, b); if (w == null || SeaPorts.Ship == null) return;
            var go = new GameObject("Travesia_larga"); I = go.AddComponent<SeaVoyage>(); I.Set(a, b, w, p, moored);
        }
        void Set(SeaPorts.Port a, SeaPorts.Port b, List<Vector2> w, PlayerController p, GameObject moored)
        {
            _a = a; _b = b; _w = w; _p = p; _moored = moored; if (moored) moored.SetActive(false); _len = SeaPorts.Length(w); _speed = _len / Seconds(_len); _rb = p.GetComponent<Rigidbody2D>(); _interp = _rb.interpolation; _excl = _rb.excludeLayers; _rb.interpolation = RigidbodyInterpolation2D.None; _rb.excludeLayers = ~0; _rb.linearVelocity = Vector2.zero;
            _hull = new GameObject("casco").transform; _hull.SetParent(transform, false); _ship = _hull.gameObject.AddComponent<SpriteRenderer>(); _ship.sprite = SeaPorts.Ship[0]; _ship.sortingOrder = -38; _rail = new GameObject("borda").AddComponent<SpriteRenderer>(); _rail.transform.SetParent(_hull, false); _rail.sprite = SeaPorts.Rail; _rail.sortingOrder = 5; Deck = new GameObject("cubierta").transform; Deck.SetParent(transform, false);
            LightGlow.Attach(Deck, new Vector2(0, 4.4f), 4.5f, new Color(1f, 0.82f, 0.5f), 0.45f); SeaGun.Make(this, -2.3f); SeaGun.Make(this, 2.5f); transform.position = w[0]; Place(new Vector2(0.6f, 3.5f)); _waves = Mathf.Clamp(Mathf.RoundToInt(Seconds(_len) / 26f), 3, 6); for (int i = 0; i < _waves; i++) _at.Add((i + 0.8f) / (_waves + 0.55f));
            var cam = Camera.main; if (cam) { _ortho = cam.orthographicSize; int n = Screen.height / 180; if (n >= 3) cam.orthographicSize = Screen.height / (32f * (n - 1)); } CameraFollow.Extra = new Vector2(0, 0.7f); CameraFollow.SnapTo((Vector2)p.transform.position + Vector2.up); Sfx.Play("sea_wave", 0.9f); UIRoot.TitleCard("RUMBO A " + b.name, "Lucha en cubierta · E dispara los cañones"); SeaHud.Show(this); _bell = Time.time;
        }
        public Vector2 HeroAt => (Vector2)_p.transform.position - (Vector2)transform.position;
        void Place(Vector2 local) { Vector3 at = (Vector2)transform.position + local; _p.transform.position = at; _rb.position = at; }
        public static Vector2 Inside(Vector2 q) => new Vector2(Mathf.Clamp(q.x, X0, X1), Mathf.Clamp(q.y, Y0, Y1));

        void LateUpdate()
        {
            if (_p == null) { Destroy(gameObject); return; } if (_ending) return; if (_fell && !_p.health.IsDead) { Release(); Destroy(gameObject); return; } if (_p.health.IsDead) { _fell = true; if (Time.timeScale > 0) Clamp(Vector2.zero, false); return; }
            float dt = Time.deltaTime; if (dt <= 0f) return; Foes.RemoveAll(f => f == null); if (Fighting && Foes.Count == 0) Calm();
            if (!Fighting && _wave < _waves && Progress >= _at[_wave]) Attack();
            _v = Mathf.MoveTowards(_v, Fighting ? 0f : _speed * Mathf.Clamp((_len - _d) / (_speed * 2.5f), 0.12f, 1f), dt * _speed * (Fighting ? 1.4f : 0.5f)); _d = Mathf.Min(_len, _d + _v * dt);
            Vector2 old = transform.position, dir = Vector2.right, at = _w[_w.Count - 1]; float left = _d; for (int i = 1; i < _w.Count; i++) { Vector2 s = _w[i] - _w[i - 1]; float l = s.magnitude; if (l < 0.01f) continue; dir = s / l; if (left <= l) { at = _w[i - 1] + dir * left; break; } left -= l; }
            transform.position = at; bool flip = Mathf.Abs(dir.x) > 0.25f && !Fighting ? dir.x < 0 : Mirror; bool turned = flip != Mirror; Mirror = flip; _ship.flipX = _rail.flipX = flip; Clamp(at - old, turned); CameraFollow.Carry(at - old);
            float t = Time.time; _ship.sprite = SeaPorts.Ship[(int)(t * 4f) % 4]; _hull.localPosition = new Vector3(0, Mathf.Sin(t * 1.5f) * 0.05f * (1f + SeaLife.Swell), 0);
            if (t > _wake) { _wake = t + 0.05f; float k = _v / _speed; for (int s = -1; s <= 1; s += 2) Motes.One(at + new Vector2(s * Random.Range(0f, 5.2f), Random.Range(-0.35f, 0.2f)), -dir * (1.2f * k) + Random.insideUnitCircle * 0.3f, new Color(0.86f, 0.96f, 1f, 0.85f), 1.1f, 0.12f, false); if (k > 0.3f) Motes.One(at - dir * Random.Range(4f, 7f) + Random.insideUnitCircle * 0.8f, -dir * 0.6f, new Color(0.86f, 0.96f, 1f, 0.8f), 1.6f, 0.15f, false); }
            if (_d >= _len - 0.05f && !Fighting) StartCoroutine(Land(true));
        }
        /// <summary>The deck carries the hero, and he does not step off it.</summary>
        void Clamp(Vector2 moved, bool turned)
        {
            Vector2 q = HeroAt + moved; if (turned) q.x = -q.x; q = new Vector2(Mirror ? -Mathf.Clamp(-q.x, X0, X1) : Mathf.Clamp(q.x, X0, X1), Mathf.Clamp(q.y, Y0, Y1)); q -= moved * 0; Vector2 want = (Vector2)transform.position + q; if (((Vector2)_p.transform.position - want).sqrMagnitude > 1e-8f) { _p.transform.position = want; }
        }

        // ------------------------------------------------------------ what comes out of the water
        void Attack()
        {
            Fighting = true; bool last = _wave == _waves - 1; int lv = GameManager.State.level, n = Mathf.Clamp(2 + lv / 14, 2, 4); string k = last && _len > 420f ? "kraken" : Kinds[(_wave + Mathf.Abs(_a.id.Length * 3 + _b.id.Length)) % Kinds.Length]; _wave++; Spawn(k, n);
            UIRoot.Toast(k switch { "medusa" => "¡MEDUSAS DE LUTO SOBRE LA CUBIERTA!", "tiburon" => "¡TIBURONES DE HUESO! ESPERA EL SALTO Y REMÁTALOS", "ahogado" => "¡LOS AHOGADOS SUBEN AL BARCO!", "serpiente" => "¡EL LEVIATÁN HA VISTO EL BARCO!", _ => "¡EL KRAKEN! CORTA SUS TENTÁCULOS" }, 2.6f); Sfx.Play(k == "kraken" || k == "serpiente" ? "boss_roar" : "sea_splash", 0.9f); CameraFollow.Shake(k == "kraken" ? 0.9f : 0.35f, 0.12f);
        }
        /// <summary>Also for the tests: these now, whatever the course says.</summary>
        public void Spawn(string k, int n)
        {
            Fighting = true; if (k == "kraken") { CameraFollow.Extra = new Vector2(0, -2.7f); SeaFoe.Make(this, "kraken", new Vector2(0, -4.3f), 0); return; } if (k == "serpiente") { SeaFoe.Make(this, k, new Vector2(Mirror ? -6f : 6f, -0.7f), 0); if (n > 3) SeaFoe.Make(this, "medusa", new Vector2(Mirror ? 4f : -4f, 6f), 1); return; }
            for (int i = 0; i < n; i++) SeaFoe.Make(this, k, k == "medusa" ? new Vector2(i % 2 == 0 ? -4.6f - i * 0.4f : 4.6f + i * 0.4f, 5.4f + i * 0.5f) : k == "tiburon" ? new Vector2(i % 2 == 0 ? -7f : 7f, -1f - i * 0.5f) : new Vector2((i % 2 == 0 ? -1f : 1f) * (1.4f + i * 0.6f), i % 2 == 0 ? Y1 : Y0), i);
        }
        void Calm() { Fighting = false; CameraFollow.Extra = new Vector2(0, 0.7f); Hull = Mathf.Min(100f, Hull + 12f); UIRoot.Toast(_wave < _waves ? "MAR EN CALMA · SEGUIMOS RUMBO" : "¡EL MAR ES NUESTRO! TIERRA A LA VISTA", 2.2f); Sfx.Jingle("discover"); GameManager.State.Set("mar_oleada"); }
        /// <summary>A bite at the ship.</summary>
        public void Gnaw(float part)
        {
            if (_ending) return; Hull = Mathf.Max(0f, Hull - part); CameraFollow.Shake(0.25f, 0.1f); Sfx.Play("sea_splash", 0.8f); for (int i = 0; i < 10; i++) Motes.One((Vector2)transform.position + new Vector2(Random.Range(-3f, 3f), Random.Range(0.4f, 2f)), new Vector2(Random.Range(-2f, 2f), Random.Range(1f, 3f)), new Color(0.55f, 0.36f, 0.2f), 0.7f, 0.14f, false);
            if (Hull <= 0f) { Sunk++; StartCoroutine(Land(false)); }
        }

        System.Collections.IEnumerator Land(bool ok)
        {
            _ending = true; foreach (var f in Foes) if (f) Destroy(f.gameObject); Vector2 to = ok ? _b.at : _a.at; if (!ok) { Sfx.Play("boss_roar", 0.8f); UIRoot.Toast("EL BARCO SE HUNDE…", 2f); for (float t = 0; t < 1.4f; t += Time.deltaTime) { transform.position += Vector3.down * Time.deltaTime * 1.2f; Clamp(Vector2.zero, false); yield return null; } }
            GameManager.Travel(to, Vector2.down, null); yield return new WaitForSecondsRealtime(0.36f); while (UIRoot.FadeAlpha < 0.98f && GameManager.Transitioning) yield return null;
            var s = GameManager.State; if (ok) { Arrived++; s.Set("puerto_" + _b.id); s.Set("puerto_" + _a.id); s.Set("viaje_mar_" + _a.id + "_" + _b.id); int pay = 30 + s.level * 5; s.coins += pay; UIRoot.TitleCard(_b.name, $"Travesía completada · {pay} monedas de la tripulación"); }
            else { int lost = s.coins / 10; s.coins -= lost; if (_p && !_p.health.IsDead) { _p.health.hp = Mathf.Max(1, _p.health.maxHP / 3); s.hp = _p.health.hp; } UIRoot.TitleCard("Naufragio", lost > 0 ? $"El mar te devuelve a la orilla. Se han hundido {lost} monedas" : "El mar te devuelve a la orilla"); }
            Release(); if (_p) { _p.transform.position = to; _rb.position = to; _rb.linearVelocity = Vector2.zero; CameraFollow.SnapTo(to + Vector2.up * 0.5f); } Destroy(gameObject);
        }
        bool _free; void Release()
        {
            if (_free) return; _free = true; if (_rb) { _rb.interpolation = _interp; _rb.excludeLayers = _excl; } if (_moored) _moored.SetActive(true); CameraFollow.Extra = Vector2.zero; var cam = Camera.main; if (cam && _ortho > 0) cam.orthographicSize = _ortho; SeaHud.Hide(); if (I == this) I = null;
        }
        void OnDestroy() => Release();
        /// <summary>For the tests: straight to this part of the way.</summary>
        public void JumpTo(float part) { _d = _len * part; while (_wave < _waves && _at[_wave] <= part) _wave++; }
    }

    /// <summary>What lives in the sea and comes for the ship. Not an EnemyController: it does not walk on land, it lives by the deck. It announces each
    /// blow (a red mark on the planks) and all of the hero's weapons reach it.</summary>
    public class SeaFoe : MonoBehaviour
    {
        public string kind; public Health health; SeaVoyage _s; SpriteRenderer _sr; BoxCollider2D _box; Sprite[] _f; float _hurt; int _i; bool _dead; SeaFoe _lord; public bool Head => kind == "kraken"; int _arms; float _alpha = 1f;
        static PlayerState S => GameManager.State; Vector2 L { get => transform.localPosition; set => transform.localPosition = value; } Vector2 H => _s.HeroAt; float Side => _s.Mirror ? -1f : 1f;
        static bool Out => GameManager.State == null;

        public static SeaFoe Make(SeaVoyage s, string kind, Vector2 at, int i, SeaFoe lord = null)
        {
            var g = new GameObject("Mar_" + kind); g.transform.SetParent(s.Deck, false); g.transform.localPosition = at; var e = g.AddComponent<SeaFoe>(); e.kind = kind; e._s = s; e._i = i; e._lord = lord; e.Setup(); s.Foes.Add(e); return e;
        }
        void Setup()
        {
            (int n, float px, float py) = kind switch { "tiburon" => (6, 0.5f, 0.18f), "medusa" => (4, 0.5f, 0f), "serpiente" => (6, 30f / 96f, 7f / 104f), "tentaculo" => (6, 32f / 72f, 0f), "kraken" => (4, 0.5f, 10f / 128f), _ => (14, 0.5f, 12f / 48f) };
            _f = SeaPorts.Foe(kind == "ahogado" ? (_i % 2 == 0 ? "ahogado_a" : "ahogado_b") : kind, n, new Vector2(px, py)); _sr = gameObject.AddComponent<SpriteRenderer>(); if (_f != null) _sr.sprite = _f[0]; _sr.sortingOrder = kind == "kraken" ? 7 : kind == "tiburon" || kind == "serpiente" ? 7 : kind == "tentaculo" ? -37 : 0; _sr.spriteSortPoint = SpriteSortPoint.Pivot;
            var rb = gameObject.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; _box = gameObject.AddComponent<BoxCollider2D>(); _box.isTrigger = true; (_box.offset, _box.size) = kind switch { "tiburon" => (new Vector2(0, 0.7f), new Vector2(3.6f, 1.3f)), "medusa" => (new Vector2(0, 2f), new Vector2(1.9f, 2.6f)), "serpiente" => (new Vector2(2f, 4.4f), new Vector2(3.2f, 2.2f)), "tentaculo" => (new Vector2(0, 1.6f), new Vector2(1.5f, 4.2f)), "kraken" => (new Vector2(0, 4f), new Vector2(5.4f, 6.4f)), _ => (new Vector2(0, 0.6f), new Vector2(1f, 1.3f)) };
            health = gameObject.AddComponent<Health>(); health.team = Team.Enemy; bool boss = kind == "kraken"; var rank = kind == "serpiente" ? EnemyRank.Champion : kind == "tentaculo" ? EnemyRank.Elite : EnemyRank.Normal; int life = Mathf.RoundToInt(Balance.TypicalBlow * (kind == "serpiente" ? 14f : kind == "tentaculo" ? 5f : boss ? 34f : kind == "tiburon" ? 4f : 3f) * Ascension.Life); health.Init(Mathf.Clamp(life, 4, Mathf.Max(4, Mathf.RoundToInt(Balance.LifeCap(boss, rank) * Ascension.Life)))); health.invulnerableAfterHit = 0.12f;
            health.Damaged += d => { _hurt = Time.time + 0.14f; Motes.Burst((Vector2)transform.position + _box.offset * transform.localScale, new Color(0.7f, 0.08f, 0.14f), 8, 3f, false); if (kind == "ahogado" || kind == "medusa") L = Keep(L + d.direction * Mathf.Min(0.5f, d.knockback * 0.06f)); if (_lord && _lord.health && !_lord.health.IsDead) _lord._hurt = _hurt; }; health.Died += Die;
            Splash(12); StartCoroutine(kind switch { "tiburon" => Shark(), "medusa" => Jelly(), "serpiente" => Serpent(), "tentaculo" => Arm(), "kraken" => Kraken(), _ => Drowned() });
        }
        Vector2 Keep(Vector2 q) => kind == "medusa" ? new Vector2(Mathf.Clamp(q.x, -5.5f, 5.5f), Mathf.Clamp(q.y, 2.9f, 7f)) : new Vector2(Mathf.Clamp(q.x, SeaVoyage.X0, SeaVoyage.X1) , Mathf.Clamp(q.y, SeaVoyage.Y0, SeaVoyage.Y1));
        void Splash(int n) { for (int k = 0; k < n; k++) Motes.One((Vector2)transform.position + new Vector2(Random.Range(-0.8f, 0.8f), 0.1f), new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(1.5f, 4.2f)), new Color(0.85f, 0.96f, 1f, 0.9f), 0.7f, 0.13f, false); }
        void Update() { if (_sr) _sr.color = Time.time < _hurt ? new Color(1f, 0.42f, 0.4f, _alpha) : new Color(1, 1, 1, _alpha); }

        /// <summary>A blow for the hero: a part of his life, as for any other enemy of that rank (never harder).</summary>
        void Bite(float share, Vector2 dir, float push, bool heavy = false, bool far = false) => _s.Hero.health.Damage(new DamageInfo { amount = S.Armor + Mathf.Max(1, Mathf.RoundToInt(S.maxHP * share)) + Ascension.Blow, direction = dir, knockback = push, source = Team.Enemy, heavy = heavy, ranged = far, attacker = transform });
        bool Frozen => _s == null || _s.Hero == null || _s.Hero.health.IsDead;

        // ------------------------------------------------------------ the red mark on the planks
        static Sprite _dot; static Sprite Dot { get { if (!_dot) { var t = new Texture2D(32, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; var c = new Color32[1024]; for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { float r = Mathf.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f)); c[y * 32 + x] = r > 16 ? new Color32(0, 0, 0, 0) : r > 14 ? new Color32(255, 90, 60, 230) : new Color32(210, 30, 30, 90); } t.SetPixels32(c); t.Apply(); _dot = Sprite.Create(t, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f); } return _dot; } }
        SpriteRenderer Mark(Vector2 local, float w, float h, float seconds)
        {
            var g = new GameObject("aviso"); g.transform.SetParent(_s.Deck, false); g.transform.localPosition = local; var r = g.AddComponent<SpriteRenderer>(); r.sprite = Dot; r.sortingOrder = -30; g.transform.localScale = new Vector3(w, h, 1); g.AddComponent<SeaMark>().life = seconds; return r;
        }

        // ------------------------------------------------------------ the bone shark: circles, leaps over the deck and is left gasping on it
        System.Collections.IEnumerator Shark()
        {
            float dir = L.x < 0 ? 1f : -1f, y0 = L.y; int leaps = 0; yield return new WaitForSeconds(_i * 0.9f);
            while (!_dead)
            {
                for (float t = 0, n = Random.Range(2.2f, 3.6f); t < n; t += Time.deltaTime) { L += new Vector2(dir * 3.4f * Time.deltaTime, 0); if (Mathf.Abs(L.x) > 6.8f) dir = -Mathf.Sign(L.x); L = new Vector2(L.x, y0 + Mathf.Sin(Time.time * 2f + _i) * 0.12f); Show((int)(Time.time * 5f) % 2, dir < 0, 7); if (Random.value < 0.3f) Motes.One((Vector2)transform.position - new Vector2(dir * 1.4f, 0), new Vector2(-dir * 0.5f, 0), new Color(0.88f, 0.97f, 1f, 0.8f), 0.8f, 0.11f, false); yield return null; }
                if (Frozen) { yield return null; continue; } if (++leaps % 4 == 0) _s.Gnaw(4f);
                Vector2 land = Keep2(H); Mark(land, 2.6f, 1.2f, 1.5f); Sfx.PlayAt("sea_splash", transform.position, 0.6f); yield return new WaitForSeconds(0.75f); Splash(16); Vector2 a = L; dir = land.x >= a.x ? 1f : -1f; bool bit = false;
                for (float t = 0; t < 0.75f; t += Time.deltaTime) { float k = t / 0.75f; L = Vector2.Lerp(a, land + Vector2.down * 0.3f, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 3.2f; Show(k < 0.25f ? 2 : k < 0.5f ? 3 : k < 0.75f ? 4 : 5, dir < 0, 8); if (!bit && k > 0.72f && !Frozen && Mathf.Abs(H.x - land.x) < 1.25f && Mathf.Abs(H.y - land.y) < 0.75f) { bit = true; Bite(0.15f, new Vector2(dir, 0.1f), 7f, true); } yield return null; }
                CameraFollow.Shake(0.18f, 0.08f); Sfx.PlayAt("hit", transform.position, 0.8f); _box.offset = new Vector2(0, 0.9f);
                for (float t = 0; t < 2.3f; t += Time.deltaTime) { Show(((int)(t * 7f)) % 3 == 0 ? 4 : 3, dir < 0, 1); transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 16f) * 7f); yield return null; }        // gasping: now
                transform.localRotation = Quaternion.identity; _box.offset = new Vector2(0, 0.7f); a = L; Vector2 sea = new Vector2(dir * 6f, y0); for (float t = 0; t < 0.6f; t += Time.deltaTime) { float k = t / 0.6f; L = Vector2.Lerp(a, sea, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 1.8f; Show(k < 0.4f ? 3 : 5, dir < 0, 8); yield return null; } Splash(16);
            }
        }
        static Vector2 Keep2(Vector2 q) => new Vector2(Mathf.Clamp(q.x, SeaVoyage.X0 + 0.4f, SeaVoyage.X1 - 0.4f), Mathf.Clamp(q.y, SeaVoyage.Y0, SeaVoyage.Y1));
        void Show(int f, bool left, int order) { if (_f == null) return; _sr.sprite = _f[f]; _sr.flipX = left; _sr.sortingOrder = order; }

        // ------------------------------------------------------------ the mourning jellyfish: floats in, lights up and bursts around itself
        System.Collections.IEnumerator Jelly()
        {
            float next = Time.time + 1.6f + _i * 0.7f;
            while (!_dead)
            {
                Show((int)(Time.time * 5f + _i) % 4, false, 1); if (Frozen) { yield return null; continue; } Vector2 to = H + new Vector2(Mathf.Sin(Time.time * 0.7f + _i * 2f) * 0.8f, -0.2f), v = to - L; L += Vector2.ClampMagnitude(v, 1f) * (1.15f * Time.deltaTime) + new Vector2(0, Mathf.Sin(Time.time * 2.4f + _i) * 0.15f * Time.deltaTime);
                if (Time.time > next && v.magnitude < 1.5f)
                {
                    Vector2 at = L; Mark(at, 3.4f, 1.7f, 0.95f); Sfx.PlayAt("magic_charge", transform.position, 0.6f); for (float t = 0; t < 0.9f; t += Time.deltaTime) { Show((int)(t * 14f) % 4, false, 1); if (Random.value < 0.6f) Motes.One((Vector2)transform.position + new Vector2(Random.Range(-0.9f, 0.9f), Random.Range(0.6f, 2.6f)), Vector2.up, new Color(0.5f, 1f, 0.92f), 0.3f, 0.12f); yield return null; }
                    Motes.Ring((Vector2)transform.position + Vector2.up * 0.4f, new Color(0.5f, 1f, 0.92f), 26, 5f); Sfx.PlayAt("magic_burst", transform.position, 0.8f); if (!Frozen) { Vector2 d = H - at; if (Mathf.Abs(d.x) < 1.7f && Mathf.Abs(d.y) < 0.95f) Bite(0.11f, d.sqrMagnitude > 0.01f ? d.normalized : Vector2.right, 5f, false, true); } next = Time.time + Random.Range(2.6f, 3.8f);
                }
                yield return null;
            }
        }

        // ------------------------------------------------------------ the drowned: they climb the rail and look for you with the sabre
        System.Collections.IEnumerator Drowned()
        {
            for (float t = 0; t < 0.7f; t += Time.deltaTime) { _alpha = t / 0.7f; transform.localScale = new Vector3(1, Mathf.Clamp01(t / 0.5f), 1); yield return null; } _alpha = 1; transform.localScale = Vector3.one; float next = 0; bool left = false;
            while (!_dead)
            {
                if (Frozen) { Show(0, left, 0); yield return null; continue; } Vector2 v = H - L; left = v.x < 0; foreach (var o in _s.Foes) if (o && o != this && o.kind == kind) { Vector2 w = L - o.L; if (w.sqrMagnitude < 0.8f && w.sqrMagnitude > 0.0001f) L = Keep(L + w.normalized * Time.deltaTime * 0.8f); }
                if (Time.time < _hurt + 0.12f) { Show(12, left, 0); yield return null; continue; }
                if (Mathf.Abs(v.x) > 1f || Mathf.Abs(v.y) > 0.45f) { Vector2 g = new Vector2(H.x - Mathf.Sign(v.x) * 0.85f, H.y) - L; L = Keep(L + Vector2.ClampMagnitude(g * 4f, 1f) * (1.75f * Time.deltaTime)); Show((int)(Time.time * 9f + _i) % 6, left, 0); }
                else if (Time.time > next)
                {
                    Mark(L + new Vector2(left ? -0.85f : 0.85f, 0), 1.7f, 1f, 0.6f); for (float t = 0; t < 0.5f; t += Time.deltaTime) { Show(6 + Mathf.Min(1, (int)(t * 5f)), left, 0); yield return null; }
                    bool hit = false; Sfx.PlayAt("swing", transform.position, 0.7f); for (float t = 0; t < 0.34f; t += Time.deltaTime) { Show(8 + Mathf.Min(3, (int)(t * 12f)), left, 0); if (!hit && !Frozen) { Vector2 d = H - L; if ((left ? -d.x : d.x) > -0.3f && Mathf.Abs(d.x) < 1.6f && Mathf.Abs(d.y) < 0.65f) { hit = true; Bite(0.1f, new Vector2(left ? -1 : 1, 0), 4f); } } yield return null; } next = Time.time + Random.Range(1.1f, 1.9f);
                }
                else Show(0, left, 0);
                yield return null;
            }
        }

        // ------------------------------------------------------------ the leviathan: at the bow; it lunges over half the deck, or spits
        System.Collections.IEnumerator Serpent()
        {
            Vector2 home = L; float s = Side; bool left = s > 0; _box.offset = new Vector2(left ? -2f : 2f, 4.4f); Splash(30); for (float t = 0; t < 0.9f; t += Time.deltaTime) { transform.localScale = new Vector3(1, Mathf.SmoothStep(0, 1, t / 0.9f), 1); Show(0, left, 7); yield return null; } transform.localScale = Vector3.one; int n = 0; float gnaw = Time.time + 13f;
            while (!_dead)
            {
                for (float t = 0; t < 1.5f; t += Time.deltaTime) { Show((int)(Time.time * 4f) % 4, left, 7); L = home + new Vector2(0, Mathf.Sin(Time.time * 1.6f) * 0.12f); yield return null; } if (Frozen) continue; if (Time.time > gnaw) { gnaw = Time.time + 13f; _s.Gnaw(6f); }
                if (++n % 3 == 0)
                {
                    for (float t = 0; t < 0.6f; t += Time.deltaTime) { Show(4, left, 7); yield return null; } for (int k = 0; k < 4 && !Frozen; k++) { Show(5, left, 7); Vector2 to = Keep2(H + new Vector2(Random.Range(-0.5f, 0.5f), 0)); Mark(to, 1.5f, 0.8f, 0.85f); StartCoroutine(Spit((Vector2)L + new Vector2(left ? -2.8f : 2.8f, 4.2f), to)); yield return new WaitForSeconds(0.38f); }
                    continue;
                }
                float x = Mathf.Clamp(H.x * s, 0.6f, 3.2f) * s; Mark(new Vector2(x, 3.5f), 3.4f, 1.7f, 0.95f); Sfx.PlayAt("boss_roar", transform.position, 0.5f); for (float t = 0; t < 0.85f; t += Time.deltaTime) { Show(4, left, 7); L = home + new Vector2(s * t * 0.5f, 0); yield return null; }
                Vector2 a = L, b = new Vector2(x + s * 2.7f, home.y + 0.25f); bool hit = false; for (float t = 0; t < 0.16f; t += Time.deltaTime) { L = Vector2.Lerp(a, b, t / 0.16f); Show(5, left, 8); yield return null; } L = b; CameraFollow.Shake(0.25f, 0.12f); if (!Frozen && Mathf.Abs(H.x - x) < 1.65f && !hit) { hit = true; Bite(0.17f, new Vector2(-s, 0), 8f, true); }
                for (float t = 0; t < 1.1f; t += Time.deltaTime) { Show(5, left, 8); yield return null; } for (float t = 0; t < 0.4f; t += Time.deltaTime) { L = Vector2.Lerp(b, home, t / 0.4f); Show(0, left, 7); yield return null; }
            }
        }
        System.Collections.IEnumerator Spit(Vector2 a, Vector2 b)
        {
            Sfx.PlayAt("sea_splash", transform.position, 0.5f); Vector2 root = _s.Deck.position; for (float t = 0; t < 0.85f; t += Time.deltaTime) { float k = t / 0.85f; Vector2 q = root + Vector2.Lerp(a, b, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 1.4f; Motes.One(q, Vector2.zero, new Color(0.6f, 0.94f, 1f), 0.16f, 0.36f); Motes.One(q + Random.insideUnitCircle * 0.2f, Vector2.down, new Color(0.85f, 0.97f, 1f, 0.8f), 0.3f, 0.12f, false); yield return null; }
            Motes.Burst(root + b, new Color(0.7f, 0.95f, 1f), 14, 3f, false); if (!Frozen && Mathf.Abs(H.x - b.x) < 0.85f && Mathf.Abs(H.y - b.y) < 0.6f) Bite(0.09f, Vector2.down, 3f, false, true);
        }

        // ------------------------------------------------------------ the kraken: three arms over the rail; each one cut costs it dear
        System.Collections.IEnumerator Kraken()
        {
            SeaHud.Boss(this, "KRAKEN, EL HAMBRE DEL FONDO"); Splash(40); for (float t = 0; t < 1.6f; t += Time.deltaTime) { transform.localScale = new Vector3(1, Mathf.SmoothStep(0, 1, t / 1.6f), 1); Show((int)(Time.time * 4f) % 4, false, 7); if (Random.value < 0.4f) CameraFollow.Shake(0.1f, 0.05f); yield return null; } transform.localScale = Vector3.one; Vector2 home = L; float[] when = { 0, 1.1f, 2.2f }; float gnaw = Time.time + 12f; for (int k = 0; k < 3; k++) when[k] += Time.time;
            while (!_dead)
            {
                Show((int)(Time.time * 4f) % 4, false, 7); L = home + new Vector2(Mathf.Sin(Time.time * 0.8f) * 0.25f, Mathf.Sin(Time.time * 1.3f) * 0.15f); if (Frozen) { yield return null; continue; }
                for (int k = 0; k < 3; k++) if (when[k] > 0 && Time.time > when[k]) { when[k] = -1; Make(_s, "tentaculo", new Vector2(-2.7f + k * 2.9f, 3.95f), k, this); }
                for (int k = 0; k < 3; k++) if (when[k] < 0 && !_s.Foes.Exists(f => f && f.kind == "tentaculo" && f._i == k && !f._dead)) when[k] = Time.time + 4.5f;
                if (Time.time > gnaw) { gnaw = Time.time + 12f; _s.Gnaw(5f); } yield return null;
            }
        }
        System.Collections.IEnumerator Arm()
        {
            Splash(14); for (float t = 0; t < 0.7f; t += Time.deltaTime) { transform.localScale = new Vector3(1, Mathf.SmoothStep(0, 1, t / 0.7f), 1); Show((int)(Time.time * 6f) % 4, false, -37); yield return null; } transform.localScale = Vector3.one; yield return new WaitForSeconds(0.5f + _i * 1.1f);
            while (!_dead)
            {
                for (float t = 0, n = Random.Range(1.6f, 2.8f); t < n; t += Time.deltaTime) { Show((int)(Time.time * 6f + _i) % 4, false, -37); yield return null; } if (Frozen) continue;
                float s = H.x >= L.x ? 1f : -1f; Mark(new Vector2(L.x + s * 2.6f, 3.55f), 5.2f, 1.7f, 1f); for (float t = 0; t < 0.95f; t += Time.deltaTime) { Show(4, s < 0, -37); transform.localRotation = Quaternion.Euler(0, 0, s * 9f * Mathf.Min(1, t * 3f)); yield return null; }
                for (float t = 0; t < 0.14f; t += Time.deltaTime) { Show(4, s < 0, 2); transform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(s * 9f, -s * 88f, t / 0.14f)); yield return null; } transform.localRotation = Quaternion.Euler(0, 0, -s * 88f); CameraFollow.Shake(0.28f, 0.13f); Sfx.PlayAt("hit", transform.position, 1f); _s.Gnaw(1.5f);
                float d = (H.x - L.x) * s; if (!Frozen && d > 0.1f && d < 5.4f) Bite(0.15f, new Vector2(s * 0.3f, -1f), 6f, true); _box.offset = new Vector2(0, 2.8f); _box.size = new Vector2(1.5f, 5.4f); yield return new WaitForSeconds(1.5f);       // lying on the deck: cut it
                for (float t = 0; t < 0.35f; t += Time.deltaTime) { transform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-s * 88f, 0, t / 0.35f)); yield return null; } transform.localRotation = Quaternion.identity; _box.offset = new Vector2(0, 1.6f); _box.size = new Vector2(1.5f, 4.2f);
            }
        }

        void Die()
        {
            if (_dead) return; _dead = true; StopAllCoroutines(); _box.enabled = false; var s = S; int k = kind == "kraken" ? 12 : kind == "serpiente" ? 5 : 1; if (kind != "tentaculo") { s.coins += (6 + s.level) * k; Progression.AddXP(Mathf.Max(4, Mathf.RoundToInt(s.XpToNext * (kind == "kraken" ? 0.16f : kind == "serpiente" ? 0.07f : 0.018f)))); s.Set("mar_" + kind); }
            Motes.Burst((Vector2)transform.position + _box.offset, new Color(0.7f, 0.08f, 0.14f), 26, 4f, false); Sfx.PlayAt(Head || kind == "serpiente" ? "boss_roar" : "sea_splash", transform.position, 0.8f);
            if (_lord && !_lord._dead) { _lord.health.Damage(new DamageInfo { amount = Mathf.CeilToInt(_lord.health.maxHP * 0.17f), source = Team.Player, direction = Vector2.up, sure = true, proc = true }); UIRoot.Popup(transform.position + Vector3.up * 2f, "¡CORTADO!", new Color(1f, 0.8f, 0.4f)); }
            if (Head) { foreach (var f in _s.Foes.ToArray()) if (f && f != this && f._lord == this) f.health.Kill(); SeaHud.Boss(null, ""); Pickup.GrantOrDrop("perla_abisal", 2, _s.Hero.transform.position); UIRoot.TitleCard("El kraken se hunde", "El mar te recordará"); CameraFollow.Shake(1.1f, 0.14f); }
            _s.StartCoroutine(Sink());
        }
        System.Collections.IEnumerator Sink() { for (float t = 0; t < 0.9f; t += Time.deltaTime) { if (!this) yield break; _alpha = 1f - t / 0.9f; transform.localPosition += Vector3.down * (Head || kind == "serpiente" ? 3f : 0.8f) * Time.deltaTime; if (Random.value < 0.4f) Splash(2); yield return null; } if (this) Destroy(gameObject); }
    }

    /// <summary>The swivel guns of the deck (2026-12-28): with E the hero fires at the worst beast in sight; the crew loads again by itself.</summary>
    public class SeaGun : Interactable
    {
        public const float Load = 5f; public static int Hits; SeaVoyage _s; SpriteRenderer _r; float _x, _ready, _kick; bool _told = true;
        public override bool CanInteract => _s && _s.Fighting && Time.time > _ready && Target() != null;
        public static void Make(SeaVoyage s, float x) { var g = new GameObject("canon"); g.transform.SetParent(s.Deck, false); g.transform.localPosition = new Vector3(x, SeaVoyage.Y0 - 0.1f, 0); var c = g.AddComponent<SeaGun>(); c._s = s; c._x = x; c.promptHeight = 1.7f; c._r = g.AddComponent<SpriteRenderer>(); var a = SeaPorts.Foe("canon", 1, new Vector2(0.45f, 0.1f)); if (a != null) c._r.sprite = a[0]; c._r.sortingOrder = 4; }
        SeaFoe Target() { SeaFoe best = null; foreach (var f in _s.Foes) if (f && f.health && !f.health.IsDead && (best == null || f.health.maxHP > best.health.maxHP)) best = f; return best; }
        static Vector2 Heart(SeaFoe f) => f.GetComponent<Collider2D>().bounds.center;
        protected override void Update()
        {
            base.Update(); if (!_s) return; float side = _s.Mirror ? -1f : 1f; transform.localPosition = new Vector3(_x * side - _kick * (_r.flipX ? -0.35f : 0.35f), SeaVoyage.Y0 - 0.1f, 0); _kick = Mathf.MoveTowards(_kick, 0, Time.deltaTime * 2.5f); var t = _s.Fighting ? Target() : null; _r.flipX = t ? Heart(t).x < transform.position.x : side < 0; _r.color = Time.time > _ready ? Color.white : new Color(0.62f, 0.6f, 0.66f);
            if (!_told && Time.time > _ready) { _told = true; Sfx.PlayAt("select", transform.position, 0.5f); Motes.Ring((Vector2)transform.position + Vector2.up * 0.6f, new Color(1f, 0.85f, 0.4f), 8, 1.4f); }
        }
        public override void Interact(PlayerController p) { var t = Target(); if (t == null || Time.time < _ready) return; _ready = Time.time + Load; _told = false; _kick = 1f; _s.StartCoroutine(Shot(t)); }
        System.Collections.IEnumerator Shot(SeaFoe t)
        {
            Vector2 a = (Vector2)transform.position + new Vector2(_r.flipX ? -0.9f : 0.9f, 0.8f), b = Heart(t); Sfx.PlayAt("bomb", a, 0.9f); CameraFollow.Shake(0.22f, 0.1f); Motes.Burst(a, new Color(1f, 0.8f, 0.35f), 12, 3f); for (int i = 0; i < 10; i++) Motes.One(a + Random.insideUnitCircle * 0.3f, Random.insideUnitCircle * 0.7f + Vector2.up * 0.5f, new Color(0.8f, 0.8f, 0.84f, 0.7f), 0.9f, 0.22f, false);
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.28f) { if (t) b = Heart(t); Vector2 q = Vector2.Lerp(a, b, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 0.8f; Motes.One(q, Vector2.zero, new Color(0.12f, 0.11f, 0.16f), 0.07f, 0.34f, false); Motes.One(q, Random.insideUnitCircle * 0.3f, new Color(1f, 0.6f, 0.25f), 0.25f, 0.12f); yield return null; }
            Sfx.PlayAt("bomb", b, 0.7f); Motes.Burst(b, new Color(1f, 0.65f, 0.25f), 22, 4.5f); CameraFollow.Shake(0.2f, 0.1f); if (t && t.health && !t.health.IsDead) { Hits++; t.health.Damage(new DamageInfo { amount = Mathf.Max(2, Balance.TypicalBlow * 3), source = Team.Player, sure = true, proc = true, direction = (b - a).normalized, knockback = 4f }); }
        }
    }

    /// <summary>The mark of a blow to come: it fills with red and goes.</summary>
    public class SeaMark : MonoBehaviour { public float life = 1f; float _t; SpriteRenderer _r; void Update() { if (!_r) _r = GetComponent<SpriteRenderer>(); _t += Time.deltaTime; _r.color = new Color(1f, 1f, 1f, Mathf.Clamp01(0.35f + 0.65f * _t / life) * (0.8f + 0.2f * Mathf.Sin(_t * 22f))); if (_t >= life) Destroy(gameObject); } }

    /// <summary>The hull of the ship, how much of the way is left, and the life of the kraken.</summary>
    public class SeaHud : MonoBehaviour
    {
        static SeaHud _i; SeaVoyage _s; SeaFoe _boss; RectTransform _hull, _way, _life, _bossBar; UnityEngine.UI.Text _name; UnityEngine.UI.Image _hullImg;
        public static void Show(SeaVoyage s) { Hide(); var g = new GameObject("SeaHud"); _i = g.AddComponent<SeaHud>(); _i._s = s; _i.Build(); }
        public static void Hide() { if (_i) Destroy(_i.gameObject); _i = null; }
        public static void Boss(SeaFoe f, string name) { if (!_i) return; _i._boss = f; _i._bossBar.gameObject.SetActive(f != null); _i._name.text = name; }
        RectTransform Bar(RectTransform parent, Vector2 at, float w, float h, Color c, out UnityEngine.UI.Image img)
        {
            var b = UIRoot.Img(parent, null, false); b.color = new Color(0.05f, 0.04f, 0.09f, 0.9f); Put(b.rectTransform, at, new Vector2(w + 2, h + 2)); img = UIRoot.Img(b.transform, null, false); img.color = c; var r = img.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 0.5f); r.anchoredPosition = new Vector2(1, 0); r.sizeDelta = new Vector2(w, h); return r;
        }
        static void Put(RectTransform r, Vector2 at, Vector2 size) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 1); r.anchoredPosition = at; r.sizeDelta = size; }
        void Build()
        {
            var root = UIRoot.CreateCanvas(transform, 101); var box = UIRoot.Rect(root, "Travesia", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(130, 24)); UIRoot.Label(box, "Casco del barco", new Vector2(0.5f, 1), new Vector2(0, 0), TextAnchor.UpperCenter, UIRoot.Cream); _hull = Bar(box, new Vector2(0, -11), 110, 4, new Color(0.86f, 0.58f, 0.3f), out _hullImg); _way = Bar(box, new Vector2(0, -19), 110, 1.5f, new Color(0.5f, 0.86f, 1f), out _);
            _bossBar = UIRoot.Rect(root, "Kraken", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(180, 16)); _name = UIRoot.Label(_bossBar, "", new Vector2(0.5f, 1), Vector2.zero, TextAnchor.UpperCenter, UIRoot.Cream); _life = Bar(_bossBar, new Vector2(0, -12), 160, 4, new Color(0.84f, 0.16f, 0.2f), out _); _bossBar.gameObject.SetActive(false);
        }
        void Update()
        {
            if (!_s) return; _hull.sizeDelta = new Vector2(110f * _s.Hull / 100f, 4); _hullImg.color = _s.Hull < 30f ? Color.Lerp(new Color(0.9f, 0.2f, 0.2f), new Color(1f, 0.7f, 0.5f), Mathf.PingPong(Time.unscaledTime * 3f, 1f)) : new Color(0.86f, 0.58f, 0.3f); _way.sizeDelta = new Vector2(110f * _s.Progress, 1.5f); if (_boss && _boss.health) _life.sizeDelta = new Vector2(160f * _boss.health.hp / Mathf.Max(1f, _boss.health.maxHP), 4);
        }
    }
}
