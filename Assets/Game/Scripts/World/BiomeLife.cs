using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The forest of giant mushrooms ('M') and the plains of crystal ('&amp;'), alive (2026-12-29). They were the same half dozen still
    /// pictures as the rest of the south, thinly scattered. Now nearly everything there is a strip of six frames (Resources/Vivos, drawn by
    /// Tools/ArtGen2/vivos.py): caps that breathe and light their spots in turn, light running along the mycelium, crystals a gleam travels
    /// up, flowers of glass that open and close. And it answers: a cap dips and lets its spores go when you brush past, a crystal rings
    /// and flashes, the puffballs burst. Little walking mushrooms and crystal beetles go about their day and run from you.</summary>
    public static class BiomeLife
    {
        public enum Kind { Mushroom, Crystal, Ground, Float, Puff }
        class Piece { public string art; public int w; public float foot; public Kind kind; public Color light; public float colW; public int rank; }      // rank 2 big, 1 middle, 0 small
        static readonly Color Red = new Color(1f, 0.55f, 0.35f), Blue = new Color(0.4f, 0.85f, 1f), Violet = new Color(0.78f, 0.5f, 1f), Green = new Color(0.55f, 1f, 0.65f), Rose = new Color(1f, 0.5f, 0.8f);
        static Piece P(string art, int w, float foot, Kind k, Color c, int rank, float colW = 0f) => new Piece { art = art, w = w, foot = foot, kind = k, light = c, rank = rank, colW = colW };
        static readonly Piece[] BigM = { P("seta_grande_rojo", 56, 3, Kind.Mushroom, Red, 2, 0.8f), P("seta_grande_azul", 56, 3, Kind.Mushroom, Blue, 2, 1.3f), P("seta_grande_violeta", 56, 3, Kind.Mushroom, Violet, 2, 0.8f) };
        static readonly Piece[] MidM = { P("seta_media_rojo", 32, 2, Kind.Mushroom, Red, 1), P("seta_media_azul", 32, 2, Kind.Mushroom, Blue, 1), P("seta_media_violeta", 32, 2, Kind.Mushroom, Violet, 1), P("seta_media_verde", 32, 2, Kind.Mushroom, Green, 1), P("helecho", 32, 2, Kind.Mushroom, Green, 1), P("pedo", 24, 2, Kind.Puff, new Color(1f, 0.9f, 0.6f), 1) };
        static readonly Piece[] LowM = { P("seta_chica_rojo", 24, 2, Kind.Mushroom, Red, 0), P("seta_chica_azul", 24, 2, Kind.Mushroom, Blue, 0), P("seta_chica_violeta", 24, 2, Kind.Mushroom, Violet, 0), P("seta_chica_verde", 24, 2, Kind.Mushroom, Green, 0), P("micelio", 48, 16, Kind.Ground, Blue, 0), P("micelio", 48, 16, Kind.Ground, Green, 0) };
        static readonly Piece[] BigC = { P("cristal_grande_cian", 56, 3, Kind.Crystal, Blue, 2, 2f), P("cristal_grande_violeta", 56, 3, Kind.Crystal, Violet, 2, 2f), P("cristal_grande_rosa", 56, 3, Kind.Crystal, Rose, 2, 2f) };
        static readonly Piece[] MidC = { P("cristal_medio_cian", 32, 2, Kind.Crystal, Blue, 1, 1f), P("cristal_medio_violeta", 32, 2, Kind.Crystal, Violet, 1, 1f), P("cristal_medio_rosa", 32, 2, Kind.Crystal, Rose, 1, 1f), P("flotante", 24, -6, Kind.Float, Blue, 1), P("flor", 24, 2, Kind.Crystal, Rose, 1), P("flor", 24, 2, Kind.Crystal, Violet, 1) };
        static readonly Piece[] LowC = { P("cristal_chico_cian", 24, 2, Kind.Crystal, Blue, 0), P("cristal_chico_violeta", 24, 2, Kind.Crystal, Violet, 0), P("cristal_chico_rosa", 24, 2, Kind.Crystal, Rose, 0), P("veta", 48, 16, Kind.Ground, Blue, 0) };

        /// <summary>These two lands grow their own things.</summary>
        public static bool Is(char region) => region == 'M' || region == '&';
        /// <summary>How crowded: thousandths of the open cells with a big piece, a middle one and a small one.</summary>
        public const int Big = 26, Middle = 62, Small = 125;
        /// <summary>What a cell grows: 2 big, 1 middle, 0 small, -1 nothing.</summary>
        public static int Rank(int roll, float veg)
        {
            int b = Mathf.RoundToInt(Big * Mathf.Min(1f, veg)), m = b + Mathf.RoundToInt(Middle * veg), s = m + Mathf.RoundToInt(Small * veg); return roll < b ? 2 : roll < m ? 1 : roll < s ? 0 : -1;
        }
        /// <summary>The same colours grow together: patches of blue, of red, of violet.</summary>
        static Piece Pick(Piece[] l, int x, int r, uint h) { int hue = (int)(Mathf.PerlinNoise(x * 0.045f + 11f, r * 0.045f + 5f) * 2.999f + 0.0f); return (h >> 9) % 3 != 0 && hue < l.Length ? l[hue] : l[(h >> 13) % (uint)l.Length]; }

        public static GameObject Grow(Transform parent, char region, int rank, int x, int r, uint h)
        {
            bool m = region == 'M'; var p = Pick(rank == 2 ? (m ? BigM : BigC) : rank == 1 ? (m ? MidM : MidC) : m ? LowM : LowC, x, r, h); return Make(parent, p, new Vector2(x + 0.5f + ((h >> 8) % 7 - 3) * 0.0625f, -1 - r + ((h >> 12) % 5) * 0.0625f), h);
        }
        static GameObject Make(Transform parent, Piece p, Vector2 at, uint h)
        {
            var f = StripArt.Get("Vivos/" + p.art, p.w, p.foot); if (f.Length == 0) return null; var go = new GameObject("vivo_" + p.art); go.transform.SetParent(parent, false); go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>(); sr.spriteSortPoint = SpriteSortPoint.Pivot; sr.sortingOrder = p.kind == Kind.Ground ? -80 : 0; sr.flipX = ((h >> 16) & 1) == 1; sr.sprite = f[0];
            if (p.colW > 0f) { var c = go.AddComponent<BoxCollider2D>(); c.size = new Vector2(p.colW, 0.45f); c.offset = new Vector2(0f, 0.2f); }
            bool shine = p.kind == Kind.Crystal || p.kind == Kind.Float; if (p.rank == 2 || p.rank == 1 && (h >> 20) % 3 == 0) LightGlow.Attach(go.transform, new Vector2(0f, p.rank == 2 ? 1.5f : 0.8f), p.rank == 2 ? 3.4f : 2f, p.light, p.rank == 2 ? 0.6f : 0.45f, shine);
            if (p.kind == Kind.Crystal && p.rank == 2) go.AddComponent<MirrorCrystal>();      // the great crystals give back what is shot at them
            go.AddComponent<LivePiece>().Set(sr, f, p.kind, p.light, p.rank, h); return go;
        }
    }

    /// <summary>One living thing of those lands: plays its strip only while it is seen, and answers when the hero goes by.</summary>
    public class LivePiece : MonoBehaviour
    {
        SpriteRenderer _sr; Sprite[] _f; BiomeLife.Kind _k; Color _c; int _rank; float _phase, _fps, _hop, _ready, _look, _y0, _lampS; LightGlow _lamp; bool _lampSought; static float _ring;
        public void Set(SpriteRenderer sr, Sprite[] f, BiomeLife.Kind k, Color c, int rank, uint h) { _sr = sr; _f = f; _k = k; _c = c; _rank = rank; _phase = (h >> 6) % 97 * 0.21f; _fps = k == BiomeLife.Kind.Crystal ? 9f : k == BiomeLife.Kind.Ground ? 5f : k == BiomeLife.Kind.Float ? 7f : 4f; _y0 = transform.position.y; enabled = false; }
        void OnBecameVisible() => enabled = true;
        void OnBecameInvisible() { enabled = false; transform.localScale = Vector3.one; }

        void Update()
        {
            if (GameManager.Paused || _f == null) return; float t = Time.time + _phase; int n = _f.Length, i = (int)(t * _fps);
            // a gleam climbs a crystal, and then it rests; struck, it gleams without a pause
            if (_k == BiomeLife.Kind.Crystal && _hop <= 0f) { i %= n * 4; if (i >= n) i = 0; } _sr.sprite = _f[i % n];
            if (_k == BiomeLife.Kind.Float) { var p = transform.position; p.y = _y0 + Mathf.Round(Mathf.Sin(t * 1.7f) * 2.4f) / 16f; transform.position = p; }
            if (_hop > 0f) { _hop -= Time.deltaTime; if (_k == BiomeLife.Kind.Mushroom || _k == BiomeLife.Kind.Puff) { float a = Mathf.Max(0f, _hop) / 0.6f, q = Mathf.Sin(a * Mathf.PI * 3f) * a * (_rank == 2 ? 0.07f : 0.2f); transform.localScale = new Vector3(1f + q, 1f - q, 1f); } if (_hop <= 0f) transform.localScale = Vector3.one; }
            if (Time.time < _look) return; _look = Time.time + 0.15f; if (_k != BiomeLife.Kind.Crystal && _k != BiomeLife.Kind.Float) { if (!_lampSought) { _lampSought = true; _lamp = GetComponentInChildren<LightGlow>(); if (_lamp) _lampS = _lamp.strength; } if (_lamp) _lamp.strength = Mathf.MoveTowards(_lamp.strength, BiomePlay.Awake ? _lampS * 1.8f : _lampS, 0.05f); }
            if (_k != BiomeLife.Kind.Ground && Random.value < (_rank == 2 ? 0.05f : 0.012f)) Motes.One((Vector2)transform.position + new Vector2(Random.Range(-0.5f, 0.5f) * (1 + _rank), 0.6f + _rank * 0.8f), new Vector2(Random.Range(-0.25f, 0.25f), _k == BiomeLife.Kind.Mushroom ? 0.35f : 0.12f), _c, 1.8f, _rank == 2 ? 1.2f : 0.8f);
            var hero = PlayerController.Current; if (hero == null || Time.time < _ready || _k == BiomeLife.Kind.Ground) return; Vector2 d = hero.transform.position - transform.position; float reach = _rank == 2 ? 1.9f : 0.9f; if (d.sqrMagnitude > reach * reach) return;
            _ready = Time.time + (_k == BiomeLife.Kind.Puff ? 6f : 2.6f); Touched();
        }
        void Touched()
        {
            Vector2 top = (Vector2)transform.position + Vector2.up * (0.4f + _rank * 0.7f); bool cry = _k == BiomeLife.Kind.Crystal || _k == BiomeLife.Kind.Float; _hop = cry ? 1.3f : 0.6f; if (_rank == 0 && Random.value < 0.5f) return;
            Motes.Burst(top, _c, _k == BiomeLife.Kind.Puff ? 16 : 4 + _rank * 3, cry ? 1.6f : 1.1f, true, cry ? 0.4f : 1.1f, 0.35f + _rank * 0.3f);
            if (Time.time < _ring) return; _ring = Time.time + 0.5f; Sfx.PlayAt(cry ? "void_shard" : _k == BiomeLife.Kind.Puff ? "hell_plop" : "dng_drip", top, cry ? 0.16f : 0.2f);
        }
    }

    /// <summary>The small folk of the two lands: mushrooms on legs and beetles that carry crystals. A handful around the hero, none elsewhere.</summary>
    public class LiveFolk : MonoBehaviour
    {
        class Bug { public Transform t; public SpriteRenderer sr; public Sprite[] f; public Vector2 dir; public float until, phase, gift; public bool run, moon; }
        readonly List<Bug> _l = new List<Bug>(); float _next; public static int Count { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if (FindAnyObjectByType<LiveFolk>() == null) { var g = new GameObject("LiveFolk"); DontDestroyOnLoad(g); g.AddComponent<LiveFolk>(); } }

        void Update()
        {
            var p = PlayerController.Current; var w = WorldInfo.Current; if (GameManager.Paused) return; Count = _l.Count;
            if (p == null || w == null || !w.IsWorld) { Clear(); return; } Vector2 at = p.transform.position;
            if (Time.time > _next)
            {
                _next = Time.time + 0.7f; char r = w.RegionAt(at);
                if (_l.Count < 6 && BiomeLife.Is(r) && at.y < 0f && !WorldInfo.PlayerUnderground)
                {
                    Vector2 q = at + (Vector2)(Quaternion.Euler(0, 0, Random.value * 360f) * Vector2.right) * Random.Range(5f, 9f); char rq = w.RegionAt(q);
                    if (BiomeLife.Is(rq) && w.Walkable(q)) { var f = StripArt.Get(rq == 'M' ? BiomePlay.Awake ? "Juego/seta_lunar" : "Vivos/seta_viva" : "Vivos/escarabajo", 16, 2); if (f.Length >= 6) { var go = new GameObject("LiveFolk_" + rq); go.transform.position = q; var sr = go.AddComponent<SpriteRenderer>(); sr.spriteSortPoint = SpriteSortPoint.Pivot; sr.sprite = f[0]; bool moon = rq == 'M' && BiomePlay.Awake; if (moon) LightGlow.Attach(go.transform, new Vector2(0, 0.5f), 1.8f, new Color(0.55f, 0.85f, 1f), 0.7f, true); _l.Add(new Bug { t = go.transform, sr = sr, f = f, phase = Random.value * 9f, moon = moon, gift = Time.time + Random.Range(6f, 14f) }); Fx.Spawn(FxKind.Sparkle, q); } }
                }
            }
            for (int i = _l.Count - 1; i >= 0; i--)
            {
                var b = _l[i]; if (b.t == null) { _l.RemoveAt(i); continue; } Vector2 q = b.t.position, d = q - at; if (d.sqrMagnitude > 17f * 17f) { Destroy(b.t.gameObject); _l.RemoveAt(i); continue; }
                // the moon mushrooms are not afraid: they come along, and now and then one shares its spores
                if (b.moon) { b.run = false; if (Time.time > b.until) { b.until = Time.time + Random.Range(0.6f, 1.4f); b.dir = d.sqrMagnitude > 4f ? (-d + Random.insideUnitCircle * 1.5f).normalized : Random.value < 0.6f ? Vector2.zero : Random.insideUnitCircle.normalized; } if (Time.time > b.gift && d.sqrMagnitude < 4f) { b.gift = Time.time + 30f; if (p.health.hp < p.health.maxHP) { p.Heal(Mathf.Max(1, p.health.maxHP / 20)); Fx.Spawn(FxKind.Heal, at); } Motes.Burst(q + Vector2.up * 0.6f, new Color(0.6f, 0.9f, 1f), 12, 1.6f); } }
                else if (d.sqrMagnitude < 5.5f) { if (!b.run) Motes.Burst(q + Vector2.up * 0.5f, new Color(1f, 1f, 0.7f), 4, 1.2f); b.run = true; b.dir = (d + Random.insideUnitCircle * 0.6f).normalized; b.until = Time.time + 0.9f; }
                else if (Time.time > b.until) { b.run = false; b.dir = Random.value < 0.45f ? Vector2.zero : Random.insideUnitCircle.normalized; b.until = Time.time + Random.Range(0.8f, 2.6f); }
                bool go = b.dir != Vector2.zero; float sp = b.run ? 4.2f : b.moon ? 1.7f : 0.9f; if (go) { var to = q + b.dir * sp * Time.deltaTime; if (w.Walkable(to)) b.t.position = to; else { b.dir = -b.dir; go = false; } if (Mathf.Abs(b.dir.x) > 0.1f) b.sr.flipX = b.dir.x < 0f; }
                float t = Time.time + b.phase; b.sr.sprite = go ? b.f[2 + (int)(t * (b.run ? 16f : 8f)) % 4] : b.f[t % 3f < 0.14f ? 1 : 0];
            }
        }
        void Clear() { foreach (var b in _l) if (b.t) Destroy(b.t.gameObject); _l.Clear(); }
    }
}
