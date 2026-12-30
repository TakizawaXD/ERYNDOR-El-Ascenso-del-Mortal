using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WoodsGame
{
    /// <summary>What you can do in the forest of mushrooms and on the plains of crystal (user, 2026-12-29: "haz las seis"). Mushrooms that throw you over a wall or a river, mushrooms that burst in venom
    /// or sleep, a grove whose roots only open at night; crystals that lead a ray of light to a lock and mirrors that give back what is shot at them.
    /// Planned once with the trails (which keep their ground clear), raised when you come near; what they hold comes back every six days. The art: Resources/Juego (Tools/ArtGen2/biomas_juego.py).</summary>
    public class BiomePlay : MonoBehaviour
    {
        const int Side = 24; const float Near = 24f, Far = 36f; const int Again = 6;
        public class Site
        {
            public string kind; public Vector2 at, to; public GameObject root; public int seed;
            public string Key => $"bioma_{kind}_{(int)at.x}_{(int)at.y}_{(S == null ? 0 : S.day) / Again}"; public string Seen => $"bioma_{(int)at.x}_{(int)at.y}"; public bool Done => S != null && S.Has(Key);
        }
        public static readonly List<Site> All = new List<Site>(); static BiomePlay _i; float _next; bool _toldNight; static PlayerState S => GameManager.State;
        static readonly string[] InM = { "salto", "bombas", "claro" }, InC = { "luz", "espejos" };
        static float Room(string k) => k == "salto" || k == "claro" ? 6f : k == "luz" ? 5.4f : k == "espejos" ? 5f : 3.6f;
        public static string NameOf(string k) => k switch { "salto" => "CERCADO DE LAS SETAS", "cruce" => "SETAS TRAMPOLÍN", "bombas" => "SETAS QUE REVIENTAN", "claro" => "CLARO DE LA LUNA", "luz" => "CRISTALES DE LUZ", _ => "CORRO DE ESPEJOS" };
        void OnDestroy() { if (_i == this) { _i = null; All.Clear(); } }

        // ------------------------------------------------------------------ where they are
        /// <summary>Called by Trails between its own plan and the clearing of the ground.</summary>
        public static void Plan()
        {
            All.Clear(); var wi = WorldInfo.Current; if (wi == null || wi.terrainRows == null) return; var clock = System.Diagnostics.Stopwatch.StartNew(); if (_i == null) { var go = new GameObject("BiomePlay"); go.transform.SetParent(wi.transform, false); _i = go.AddComponent<BiomePlay>(); }
            var off = new List<Vector2>(); foreach (var p in SouthLands.Places) off.Add(SouthLands.World(p.x, p.r)); foreach (var p in WorldPOI.All) if (p != null) off.Add(p.transform.position);
            var area = wi.PaintedArea; int nm = 0, nc = 0, cross = 0;
            for (int gy = Mathf.FloorToInt(area.yMin / Side); gy * Side < area.yMax; gy++) for (int gx = 0; gx * Side < area.xMax; gx++)
            {
                var rng = new System.Random(gx * 6151 + gy * 92821 + 11); bool put = false;
                for (int k = 0; k < 24; k++)
                {
                    var at = new Vector2(gx * Side + rng.Next(Side) + 0.5f, gy * Side + rng.Next(Side) + 0.5f); if (!area.Contains(at)) continue; char g = wi.RegionAt(at); if (!BiomeLife.Is(g)) continue;
                    if (g == 'M' && cross < 8 && Crossing(wi, at, rng, off, out var to)) { cross++; Add("cruce", at, to, rng, off); continue; }
                    if (put) continue; string kind = g == 'M' ? InM[nm % 3] : InC[nc % 2]; if (!Free(wi, at, Room(kind), g, off, 11f)) continue; Add(kind, at, at, rng, off); if (g == 'M') nm++; else nc++; put = true;
                }
            }
            Debug.Log($"[Biomas] {All.Count} sitios de juego: {string.Join(", ", All.GroupBy(s => s.kind).Select(q => q.Key + " " + q.Count()))}, {clock.ElapsedMilliseconds} ms");
        }
        static void Add(string kind, Vector2 at, Vector2 to, System.Random rng, List<Vector2> off)
        {
            All.Add(new Site { kind = kind, at = at, to = to, seed = rng.Next(1 << 20) }); off.Add(at); if (kind == "cruce") { off.Add(to); Trails.Keep(at, 1.6f); Trails.Keep(to, 1.6f); } else Trails.Keep(at, Room(kind) - 0.6f);
        }
        static bool Free(WorldInfo wi, Vector2 at, float r, char region, List<Vector2> off, float apart)
        {
            foreach (var o in off) if ((o - at).sqrMagnitude < apart * apart) return false; if (!Roads.Clear(wi, at) || RealmCity.Contains(at)) return false; int q = Mathf.CeilToInt(r);
            for (int y = -q; y <= q; y++) for (int x = -q; x <= q; x++) { if (x * x + y * y > r * r) continue; var c = at + new Vector2(x, y); if (!wi.Walkable(c) || wi.InShallows(c) || Roads.Paved(c) || Trails.On(c) || region != ' ' && wi.RegionAt(c) != region) return false; } return true;
        }
        /// <summary>Two banks with water or rock between them, near enough to jump.</summary>
        static bool Crossing(WorldInfo wi, Vector2 at, System.Random rng, List<Vector2> off, out Vector2 to)
        {
            to = at; if (!Free(wi, at, 1.5f, ' ', off, 14f)) return false; int start = rng.Next(8);
            for (int k = 0; k < 8; k++)
            {
                var d = (Vector2)(Quaternion.Euler(0, 0, (start + k) * 45f) * Vector2.right); int shut = 0; for (int s = 2; s <= 9; s++) { if (!wi.Walkable(at + d * s)) { shut++; continue; } if (shut < 3) continue; var end = at + d * (s + 1); if (Free(wi, end, 1.5f, ' ', off, 6f)) { to = new Vector2(Mathf.Floor(end.x) + 0.5f, Mathf.Floor(end.y) + 0.5f); return true; } }
            }
            return false;
        }

        // ------------------------------------------------------------------ coming and going
        void Update()
        {
            var p = PlayerController.Current; if (p == null || GameManager.Paused || Time.unscaledTime < _next) return; _next = Time.unscaledTime + 0.35f; Vector2 at = p.transform.position;
            foreach (var s in All)
            {
                float d = (s.at - at).sqrMagnitude; if (s.root == null) { if (d < Near * Near) { Raise(s); return; } } else if (d > Far * Far) { Destroy(s.root); s.root = null; return; }
                else if (d < 30f && !S.Has(s.Seen)) { S.Set(s.Seen); UIRoot.Toast(NameOf(s.kind)); }
            }
            // the forest wakes at night
            var wi = WorldInfo.Current; bool night = Awake && wi != null && wi.IsWorld && at.y < 0f && !WorldInfo.PlayerUnderground && wi.RegionAt(at) == 'M'; if (night && !_toldNight) { _toldNight = true; UIRoot.Toast("EL BOSQUE DE HONGOS DESPIERTA"); Sfx.Play("void_shard", 0.3f); } else if (!Awake) _toldNight = false;
        }
        /// <summary>The night of the mushrooms: their light doubles, the roots of the groves open and the moon mushrooms come out.</summary>
        public static bool Awake => S != null && DayNight.IsNight;

        public static void Raise(Site s)
        {
            if (s.root != null) return; s.root = new GameObject("Bioma_" + s.kind); s.root.transform.position = s.at; var r = s.root.transform;
            switch (s.kind) { case "salto": Walled(s, r); break; case "cruce": Pad(r, s.at, () => s.to + (s.to - s.at).normalized * 1.4f); Pad(r, s.to, () => s.at + (s.at - s.to).normalized * 1.4f); break; case "bombas": Bombs(s, r); break; case "claro": Grove(s, r); break; case "luz": Light(s, r); break; default: Mirrors(s, r); break; }
        }
        static Sprite[] Art(string n, int w, float foot) => StripArt.Get("Juego/" + n, w, foot);
        static SpriteRenderer Put(Transform root, string n, Sprite[] f, Vector2 at, int frame = 0, int order = 0) { var g = new GameObject(n); g.transform.SetParent(root, false); g.transform.position = at; var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = f.Length == 0 ? null : f[Mathf.Clamp(frame, 0, f.Length - 1)]; sr.sortingOrder = order; sr.spriteSortPoint = SpriteSortPoint.Pivot; return sr; }
        static BoxCollider2D Block(SpriteRenderer sr, float w, float h = 0.4f) { var b = sr.gameObject.AddComponent<BoxCollider2D>(); b.size = new Vector2(w, h); b.offset = new Vector2(0, h * 0.5f); return b; }
        static void Won(Site s, string say, int coins, string item, int n)
        {
            if (s.Done) return; S.Set(s.Key); S.coins += coins; S.AddXpSafe(6 + S.level * 2); if (item != null) Pickup.GrantOrDrop(item, n, PlayerController.Current.transform.position); Fx.Spawn(FxKind.Sparkle, s.at + Vector2.up * 0.6f); Sfx.Play("victory", 0.45f); UIRoot.Toast(say + (coins > 0 ? $" · +{coins} MONEDAS" : ""), 2.4f);
        }
        static void Chest(Site s, Transform root, Vector2 at, string say, int coins, string item, int n, Func<bool> when = null)
        {
            var art = SouthLands.Art("South/Props/chest_anim_16x16"); if (art == null || art.Length == 0) return; var sr = Put(root, "Cofre", art, at, s.Done ? art.Length - 1 : 0); Block(sr, 0.9f);
            Spot.Add(sr.gameObject, () => { sr.sprite = art[art.Length - 1]; Sfx.Play("chest"); Won(s, say, coins, item, n); }, 1.1f, () => !s.Done && (when == null || when()));
        }

        // ------------------------------------------------------------------ mushrooms that throw you
        static void Pad(Transform root, Vector2 at, Func<Vector2> to) { var sr = Put(root, "Trampolin", Art("trampolin", 34, 4), at); LightGlow.Attach(sr.transform, new Vector2(0, 0.7f), 1.6f, new Color(1f, 0.6f, 0.4f), 0.4f); sr.gameObject.AddComponent<BouncePad>().Set(sr, Art("trampolin", 34, 4), to); }
        /// <summary>A wall of mushrooms all around; gap: how much is left open at the south (a gate goes there).</summary>
        static void Wall(Transform root, Vector2 c, float r, float gap, int seed)
        {
            string[] kinds = { "rojo", "azul", "violeta", "verde" }; int n = Mathf.RoundToInt(r * 2f * Mathf.PI / 0.95f); var pts = new List<Vector2>(); float half = gap <= 0f ? 0f : Mathf.Asin(Mathf.Clamp(gap / (2f * r), 0f, 1f)) * Mathf.Rad2Deg;
            for (int k = 0; k <= 48; k++) { float a = Mathf.Lerp(-90f + half, 270f - half, k / 48f) * Mathf.Deg2Rad; pts.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.86f) * r); }
            var g = new GameObject("Cerco"); g.transform.SetParent(root, false); g.transform.position = c; var e = g.AddComponent<EdgeCollider2D>(); e.points = pts.ToArray(); e.edgeRadius = 0.22f;
            for (int k = 0; k < n; k++)
            {
                float a = Mathf.Lerp(-90f + half, 270f - half, (k + 0.5f) / n) * Mathf.Deg2Rad; var f = StripArt.Get("Vivos/seta_media_" + kinds[(seed + k * 7 / 3) % 4], 32, 2); if (f.Length == 0) continue; var sr = Put(root, "cerco", f, c + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.86f) * r); sr.flipX = (k & 1) == 1;
                sr.gameObject.AddComponent<LivePiece>().Set(sr, f, BiomeLife.Kind.Mushroom, new Color(0.6f, 0.85f, 1f), 1, (uint)(seed + k * 977)); if (k % 5 == 0) LightGlow.Attach(sr.transform, new Vector2(0, 0.8f), 2f, new Color(0.6f, 0.85f, 1f), 0.4f);
            }
        }
        static void Walled(Site s, Transform root)
        {
            Vector2 c = s.at + Vector2.up * 0.8f; Wall(root, c, 3.4f, 0f, s.seed); Pad(root, s.at + new Vector2(0.6f, -4.3f), () => c + new Vector2(1.3f, 0.2f)); Pad(root, c + new Vector2(-1.5f, -0.6f), () => s.at + new Vector2(-1.6f, -4.4f)); Chest(s, root, c + Vector2.up * 1.3f, "NADIE LLEGABA HASTA AQUÍ", 35 + S.level * 3, "seta_roja", 4);
        }

        // ------------------------------------------------------------------ mushrooms that burst
        static void Bombs(Site s, Transform root)
        {
            var rng = new System.Random(s.seed); int up = 0; for (int k = 0; k < 7; k++)
            {
                float a = k * 2.399f; var at = s.at + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f) * (0.4f + 1.05f * Mathf.Sqrt(k)); Bomb(root, at, rng.Next(3) == 0, () => { up++; if (up == 7) Won(s, "CAMPO DESPEJADO", 10 + S.level, "seta_roja", 3); });
            }
        }
        public static BurstShroom Bomb(Transform root, Vector2 at, bool sleep, Action gone) { var f = Art(sleep ? "bomba_sueno" : "bomba_veneno", 26, 3); var sr = Put(root, "Bomba", f, at); Block(sr, 0.7f); var b = sr.gameObject.AddComponent<BurstShroom>(); b.Set(sr, f, sleep, gone); return b; }

        // ------------------------------------------------------------------ the grove of the night
        static void Grove(Site s, Transform root)
        {
            Vector2 c = s.at + Vector2.up * 0.8f; float r = 3.6f; Wall(root, c, r, 2.6f, s.seed); var gate = Put(root, "Raices", Art("raices", 40, 4), c + Vector2.down * r * 0.86f); var b = Block(gate, 2.7f, 0.5f); gate.gameObject.AddComponent<NightGate>().Set(gate, Art("raices", 40, 4), b, c, r);
            Spot.Add(gate.gameObject, () => UIRoot.Toast("LAS RAÍCES SOLO SE ABREN DE NOCHE"), 2f, () => b.enabled); Chest(s, root, c + Vector2.up * 1.5f, "EL TESORO DE LA LUNA", 30 + S.level * 3, "flor_luna", 3); LightGlow.Attach(root, new Vector2(0, 2f), 4.5f, new Color(0.55f, 0.85f, 1f), 0.6f);
            for (int k = 0; k < 4; k++) { var f = StripArt.Get("Vivos/seta_chica_azul", 24, 2); var sr = Put(root, "corro", f, c + new Vector2((k - 1.5f) * 1.2f, 0.4f + (k % 3 == 0 ? 0.5f : 1.9f) * 0.6f)); sr.gameObject.AddComponent<LivePiece>().Set(sr, f, BiomeLife.Kind.Mushroom, new Color(0.5f, 0.85f, 1f), 0, (uint)(s.seed + k * 31)); }
        }

        // ------------------------------------------------------------------ light led by crystals
        public static readonly Vector2[] Dirs = { Vector2.right, Vector2.up, Vector2.left, Vector2.down };
        static void Light(Site s, Transform root) => root.gameObject.AddComponent<LightPuzzle>().Set(s);
        internal static void LightSolved(Site s) => Fx.Spawn(FxKind.Sparkle, s.at + Vector2.up);
        internal static SpriteRenderer Piece(Transform root, string n, int w, Vector2 at, int frame, float block) { var sr = Put(root, n, Art(n, w, 4), at, frame); if (block > 0f) Block(sr, block); return sr; }
        internal static void LightChest(Site s, Transform root, Vector2 at, Func<bool> open) => Chest(s, root, at, "LA LUZ ABRE EL CRISTAL", 35 + S.level * 3, "cristal", 4, open);

        // ------------------------------------------------------------------ mirrors
        static void Mirrors(Site s, Transform root)
        {
            var l = new List<MirrorCrystal>(); for (int k = 0; k < 4; k++) { float a = (45f + k * 90f) * Mathf.Deg2Rad; var sr = Piece(root, "espejo", 28, s.at + new Vector2(Mathf.Cos(a) * 4f, Mathf.Sin(a) * 3f), 0, 0.9f); LightGlow.Attach(sr.transform, new Vector2(0, 1.2f), 2f, new Color(1f, 0.55f, 0.8f), 0.45f, true); var t = sr.gameObject.AddComponent<BoxCollider2D>(); t.isTrigger = true; t.size = new Vector2(1.1f, 1.9f); t.offset = new Vector2(0, 1f); var m = sr.gameObject.AddComponent<MirrorCrystal>(); m.Set(sr, Art("espejo", 28, 4), l); l.Add(m); }
            foreach (var m in l) m.OnLit = () => { int n = l.Count(x => x.Lit); if (s.Done) return; if (n == l.Count) { foreach (var x in l) x.Keep(); S.arrows += 10; Won(s, "LOS ESPEJOS CANTAN · +10 FLECHAS", 25 + S.level * 2, "cristal", 3); } else UIRoot.Toast($"{n} DE {l.Count} ESPEJOS ENCENDIDOS"); };
            var mark = Put(root, "Disparo", StripArt.Get("Vivos/veta", 48, 16), s.at, 0, -80); Spot.Add(mark.gameObject, () => UIRoot.Toast("DISPARA A UN ESPEJO: ENCIENDE LOS CUATRO SEGUIDOS"), 0.8f, () => !s.Done);
        }

        /// <summary>The hero flies from where he is to a spot, over anything.</summary>
        public static float FlyingUntil;
        public static IEnumerator Fly(PlayerController p, Vector2 to)
        {
            if (p == null) yield break; if (Mount.Riding) Mount.Current.Dismount(); FlyingUntil = Time.time + 0.8f; p.AbilityLock(0.75f, "Roll"); var rb = p.GetComponent<Rigidbody2D>(); var body = p.BodyRenderer ? p.BodyRenderer.transform : null; Vector3 home = body ? body.localPosition : Vector3.zero; Vector2 from = p.transform.position; float t = 0f, secs = 0.62f; bool sim = rb && rb.simulated; if (rb) rb.simulated = false; p.health.SetInvulnerable(true);
            while (t < secs && p != null) { t += Time.deltaTime; float k = Mathf.Clamp01(t / secs); Vector2 at = Vector2.Lerp(from, to, k); if (rb) rb.position = at; p.transform.position = at; if (body) body.localPosition = home + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2.6f; yield return null; }
            if (p == null) yield break; if (body) body.localPosition = home; if (rb) rb.simulated = sim; p.health.SetInvulnerable(false); Fx.Spawn(FxKind.Dust, to); Sfx.PlayAt("hit", to, 0.35f);
        }
        public static void Launch(PlayerController p, Vector2 to) { if (_i) _i.StartCoroutine(Fly(p, to)); }
    }

    /// <summary>Step on it and it throws you.</summary>
    public class BouncePad : MonoBehaviour
    {
        SpriteRenderer _sr; Sprite[] _f; Func<Vector2> _to; float _ready, _anim = -1f; public Vector2 To => _to();
        public void Set(SpriteRenderer sr, Sprite[] f, Func<Vector2> to) { _sr = sr; _f = f; _to = to; }
        void Update()
        {
            if (GameManager.Paused || _f == null || _f.Length < 4) return; if (_anim >= 0f) { _anim += Time.deltaTime; _sr.sprite = _f[_anim < 0.1f ? 2 : _anim < 0.24f ? 3 : 1]; if (_anim > 0.4f) _anim = -1f; } else _sr.sprite = _f[(int)(Time.time * 1.6f + transform.position.x) % 2];
            var p = PlayerController.Current; if (p == null || Time.time < _ready || Time.time < BiomePlay.FlyingUntil || p.health.IsDead) return; Vector2 d = p.transform.position - transform.position; if (Mathf.Abs(d.x) > 0.75f || d.y < -0.4f || d.y > 0.7f) return;
            _ready = Time.time + 1.3f; _anim = 0f; Sfx.PlayAt("hell_plop", transform.position, 0.6f); Motes.Burst((Vector2)transform.position + Vector2.up * 0.8f, new Color(1f, 0.85f, 0.6f), 10, 1.8f); BiomePlay.Launch(p, _to());
        }
    }

    /// <summary>A swollen mushroom: a blow, an arrow or a neighbour bursts it, and its cloud poisons or puts to sleep whoever breathes it, friend or foe. It grows again.</summary>
    public class BurstShroom : MonoBehaviour
    {
        static readonly List<BurstShroom> Live = new List<BurstShroom>(); SpriteRenderer _sr; Sprite[] _f; bool _sleep; Action _gone; Collider2D _c; float _back, _fuse = -1f; public bool Up => _back <= 0f; public bool Sleep => _sleep;
        void OnEnable() => Live.Add(this); void OnDisable() => Live.Remove(this);
        public void Set(SpriteRenderer sr, Sprite[] f, bool sleep, Action gone) { _sr = sr; _f = f; _sleep = sleep; _gone = gone; _c = GetComponent<Collider2D>(); Arm(); }
        void Arm() { var b = gameObject.AddComponent<Breakable>(); b.coinChance = b.potionChance = 0f; b.broken = _f[0]; b.OnBreak = Burst; }
        public void Light(float secs) { if (Up && _fuse < 0f) _fuse = secs; }
        void Update()
        {
            if (GameManager.Paused || _f == null) return; float t = Time.time;
            if (_back > 0f) { if (t < _back) return; _back = 0f; _gone = null; _c.enabled = true; _sr.enabled = true; _sr.sortingOrder = 0; Arm(); Fx.Spawn(FxKind.Poof, transform.position); }
            _sr.sprite = _f[(int)(t * (_fuse >= 0f ? 18f : 5f) + transform.position.x * 3f) % _f.Length]; if (_fuse >= 0f) { _fuse -= Time.deltaTime; if (_fuse < 0f && TryGetComponent<Breakable>(out var b)) b.Break(); }
        }
        void Burst()
        {
            _fuse = -1f; _back = Time.time + 45f; _sr.enabled = false; Destroy(GetComponent<Breakable>()); Vector2 at = transform.position; SporeCloud.Make(at, _sleep); _gone?.Invoke(); _gone = null;
            foreach (var o in Live.ToArray()) if (o != this && o.Up && ((Vector2)o.transform.position - at).sqrMagnitude < 2.6f * 2.6f) o.Light(0.28f);
        }
    }

    /// <summary>The cloud a burst mushroom leaves.</summary>
    public class SporeCloud : MonoBehaviour
    {
        public const float Lasts = 3.4f, Reach = 1.7f; bool _sleep; float _born, _tick; SpriteRenderer _sr; Sprite[] _f; readonly HashSet<Health> _slept = new HashSet<Health>();
        public static void Make(Vector2 at, bool sleep) { var g = new GameObject("Esporas"); g.transform.position = at; var c = g.AddComponent<SporeCloud>(); c._sleep = sleep; c._born = Time.time; c._f = StripArt.Get("Juego/nube_" + (sleep ? "sueno" : "veneno"), 56, 14); c._sr = g.AddComponent<SpriteRenderer>(); c._sr.sortingOrder = 60; Sfx.PlayAt("hell_plop", at, 0.7f); Motes.Burst(at + Vector2.up * 0.5f, sleep ? new Color(0.8f, 0.55f, 1f) : new Color(0.55f, 1f, 0.5f), 16, 2f); Destroy(g, Lasts); }
        void Update()
        {
            float k = (Time.time - _born) / Lasts; if (_f.Length > 0) _sr.sprite = _f[k < 0.05f ? 0 : k < 0.12f ? 1 : k < 0.65f ? 2 + (int)(Time.time * 3f) % 2 : k < 0.85f ? 4 : Mathf.Min(5, _f.Length - 1)]; if (k > 0.8f || Time.time < _tick) return; _tick = Time.time + 0.7f;
            foreach (var c in Physics2D.OverlapCircleAll((Vector2)transform.position + Vector2.up * 0.4f, Reach))
            {
                var h = c.GetComponentInParent<Health>(); if (h == null || h.IsDead || !_slept.Add(h) && _sleep) continue; if (!_sleep) { if (h.team != Team.Player || !h.Invulnerable) Poison.Apply(h, 3.5f, 1); continue; }
                if (h.TryGetComponent<EnemyController>(out var e)) { if (!e.isBoss) e.Stun(3.5f); } else if (h.team == Team.Player && !h.Invulnerable && h.TryGetComponent<PlayerController>(out var p)) { p.Stun(1.1f); p.DrainStamina(25f); UIRoot.Popup((Vector2)p.transform.position + Vector2.up * 1.3f, "SUEÑO", new Color(0.8f, 0.6f, 1f)); }
            }
        }
    }

    /// <summary>Roots across a gap: shut by day, drawn back by night (and while you are inside).</summary>
    public class NightGate : MonoBehaviour
    {
        SpriteRenderer _sr; Sprite[] _f; Collider2D _c; Vector2 _mid; float _r, _k = -1f; public bool Open => !_c.enabled;
        public void Set(SpriteRenderer sr, Sprite[] f, Collider2D c, Vector2 mid, float r) { _sr = sr; _f = f; _c = c; _mid = mid; _r = r; }
        void Update()
        {
            if (_f == null || _f.Length < 5 || GameManager.Paused) return; var p = PlayerController.Current; bool inside = p != null && ((Vector2)p.transform.position - _mid).sqrMagnitude < (_r + 0.6f) * (_r + 0.6f), want = BiomePlay.Awake || inside && Open; float to = want ? 4f : 0f; if (_k < 0f) _k = to; bool was = Open;
            _k = Mathf.MoveTowards(_k, to, Time.deltaTime * 5f); _sr.sprite = _f[Mathf.RoundToInt(_k)]; _c.enabled = _k < 3f; if (Open && !was) { Sfx.PlayAt("chest", transform.position, 0.5f); Motes.Burst((Vector2)transform.position + Vector2.up, new Color(0.5f, 0.85f, 1f), 14, 1.4f); }
        }
    }

    /// <summary>A sun on its stone, three crystals you turn with E, and a lock of light. The chest stands in the straight way, so the ray has to go around.</summary>
    public class LightPuzzle : MonoBehaviour
    {
        class Node { public Vector2 at; public int dir; public SpriteRenderer sr; public char kind; public bool lit; } readonly List<Node> _n = new List<Node>(); readonly List<LineRenderer> _rays = new List<LineRenderer>(); BiomePlay.Site _s; Sprite[] _sun, _pr; public bool Solved { get; private set; } SpriteRenderer _case; bool _ready;
        static readonly Vector2 Eye = new Vector2(0, 1.05f);
        public void Set(BiomePlay.Site s)
        {
            _s = s; float m = (s.seed & 1) == 0 ? 1f : -1f; var rng = new System.Random(s.seed); Vector2 P(float x, float y) => s.at + new Vector2(x * m, y); _sun = StripArt.Get("Juego/emisor", 30, 4); _pr = StripArt.Get("Juego/prisma", 30, 4); int Side(int d) => m > 0 || d % 2 == 1 ? d : 2 - d;
            Add('s', "emisor", P(-3.6f, -2f), Side(0)); int[] right = { 1, Side(0), 3 }; Vector2[] at = { P(0, -2f), P(0, 1.7f), P(3.6f, 1.7f) };
            for (int k = 0; k < 3; k++) { var n = Add('p', "prisma", at[k], s.Done ? right[k] : (right[k] + 1 + rng.Next(3)) % 4); Spot.Add(n.sr.gameObject, () => { n.dir = (n.dir + 1) % 4; Sfx.PlayAt("void_shard", n.at, 0.4f); Trace(); }, 2f, () => !Solved); }
            Add('r', "receptor", P(3.6f, -2f), 0); _case = BiomePlay.Piece(transform, "urna", 40, P(1.8f, -2.3f), 0, 2.2f); _n.Add(new Node { at = P(1.8f, -2f), kind = 'x', sr = _case }); BiomePlay.LightChest(s, transform, P(1.8f, -2.1f), () => Solved); LightGlow.Attach(_n[0].sr.transform, Eye, 2.6f, new Color(1f, 0.85f, 0.45f), 0.7f, true); _ready = true; Trace();
        }
        Node Add(char kind, string art, Vector2 at, int dir) { var n = new Node { at = at, dir = dir, kind = kind, sr = BiomePlay.Piece(transform, art, 30, at, 0, 1f) }; _n.Add(n); return n; }
        /// <summary>For tests: turns the crystals until the light arrives.</summary>
        public void Solve() { var p = _n.Where(n => n.kind == 'p').ToList(); for (int c = 0; c < 64 && !Solved; c++) { p[0].dir = c % 4; p[1].dir = c / 4 % 4; p[2].dir = c / 16; Trace(); } }
        void Trace()
        {
            if (!_ready) return; foreach (var n in _n) n.lit = false; int rays = 0; var at = _n[0]; at.lit = true; bool end = false;
            for (int k = 0; k < 6; k++)
            {
                var d = BiomePlay.Dirs[at.dir]; Node hit = null; float best = 6f; foreach (var n in _n) { if (n == at || n.kind == 'x' && Solved) continue; Vector2 v = n.at - at.at; float along = Vector2.Dot(v, d); if (along < 0.5f || along > best || Mathf.Abs(v.x * d.y - v.y * d.x) > 0.4f) continue; best = along; hit = n; }
                Ray(rays++, at.at + Eye, at.at + Eye + d * (hit != null ? best - (hit.kind == 'x' ? 0.9f : 0f) : 4.5f)); if (hit == null || hit.lit || hit.kind == 'x' || hit.kind == 's') break; hit.lit = true; if (hit.kind == 'r') { end = true; break; } at = hit;
            }
            for (int k = rays; k < _rays.Count; k++) _rays[k].enabled = false; foreach (var n in _n) if (n.kind == 'p' && _pr.Length >= 8) n.sr.sprite = _pr[n.dir + (n.lit ? 4 : 0)]; var lockSr = _n.First(n => n.kind == 'r'); var rf = StripArt.Get("Juego/receptor", 30, 4); if (rf.Length > 1) lockSr.sr.sprite = rf[end ? 1 : 0];
            if (end && !Solved) { Solved = true; _case.sprite = StripArt.Get("Juego/urna", 40, 4)[1]; _case.sortingOrder = -1; _case.GetComponent<Collider2D>().enabled = false; if (!_s.Done) { Sfx.Play("bell", 0.7f); Sfx.PlayAt("break", _case.transform.position); Motes.Burst(_case.transform.position + Vector3.up, new Color(0.8f, 0.6f, 1f), 26, 2.6f); UIRoot.Toast("LA LUZ ENCUENTRA SU CAMINO"); BiomePlay.LightSolved(_s); } }
        }
        void Ray(int k, Vector2 a, Vector2 b)
        {
            while (_rays.Count <= k) { var g = new GameObject("Rayo"); g.transform.SetParent(transform, false); var l = g.AddComponent<LineRenderer>(); l.sharedMaterial = GameAssets.I.matAdditive; l.useWorldSpace = true; l.positionCount = 2; l.sortingOrder = 4; l.numCapVertices = 0; l.alignment = LineAlignment.View; _rays.Add(l); }
            var r = _rays[k]; r.enabled = true; r.SetPosition(0, a); r.SetPosition(1, b); r.startColor = r.endColor = new Color(1f, 0.88f, 0.5f, 0.85f);
        }
        void Update() { if (GameManager.Paused || !_ready) return; if (_sun.Length > 0) _n[0].sr.sprite = _sun[(int)(Time.time * 6f) % _sun.Length]; float w = 0.1875f + ((int)(Time.time * 8f) % 2) * 0.0625f; foreach (var r in _rays) if (r.enabled) { r.startWidth = r.endWidth = w; if (Random.value < 0.05f) Motes.One(Vector3.Lerp(r.GetPosition(0), r.GetPosition(1), Random.value), Random.insideUnitCircle * 0.3f, new Color(1f, 0.9f, 0.5f), 0.7f, 0.7f); } }
    }

    /// <summary>Whatever is shot at it comes back: at the nearest foe, at the next dark mirror of its ring, or like a ball off a wall. An enemy's shot becomes yours.</summary>
    public class MirrorCrystal : MonoBehaviour
    {
        SpriteRenderer _sr; Sprite[] _f; List<MirrorCrystal> _ring; float _until; bool _kept; public Action OnLit; public bool Lit => _kept || Time.time < _until; public const int Most = 3;
        public void Set(SpriteRenderer sr, Sprite[] f, List<MirrorCrystal> ring) { _sr = sr; _f = f; _ring = ring; }
        public void Keep() => _kept = true;
        void Update() { if (_f == null || _f.Length < 5) return; int k = (int)(Time.time * 7f + transform.position.x * 5f) % 14; _sr.sprite = _f[Lit ? 4 : k < 3 ? k + 1 : 0]; }
        /// <summary>Turns the shot around; false = it has bounced enough and breaks here.</summary>
        public bool Turn(Projectile p)
        {
            Vector2 me = (Vector2)transform.position + Vector2.up * 0.7f, from = p.transform.position; Motes.Burst(from, new Color(1f, 0.7f, 0.9f), 10, 2f); Sfx.PlayAt("void_shard", me, 0.5f); bool dark = !Lit; if (_ring != null) { _until = Time.time + 7f; if (dark) OnLit?.Invoke(); } if (p.bounces >= Most) return false;
            EnemyController foe = null; float best = 9f; foreach (var e in EnemyController.Active) { if (!e || e.health.IsDead) continue; float d = ((Vector2)e.transform.position - me).magnitude; if (d < best) { best = d; foe = e; } }
            Vector2 dir; if (foe != null) dir = (Vector2)foe.transform.position + Vector2.up * 0.4f - from; else { MirrorCrystal next = null; best = 99f; if (_ring != null) foreach (var m in _ring) if (m && m != this && !m.Lit) { float d = (m.transform.position - transform.position).sqrMagnitude; if (d < best) { best = d; next = m; } } dir = next != null ? (Vector2)next.transform.position + Vector2.up * 0.7f - from : Vector2.Reflect(p.Velocity, (from - me).normalized); }
            if (dir.sqrMagnitude < 0.01f) dir = -p.Velocity; p.Bounce(dir.normalized, this); return true;
        }
    }
}
