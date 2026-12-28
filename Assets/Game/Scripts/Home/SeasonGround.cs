using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>What each season leaves on the land (v2.0): flowers in spring, dry grass in summer, fallen leaves in autumn and
    /// snow in winter on the ground around the hero, and petals, fireflies, leaves or snowflakes in the air. Always the same
    /// pieces in the same places; nothing here blocks the way.</summary>
    public class SeasonGround : MonoBehaviour
    {
        const int RX = 21, RY = 14, Air = 44;
        static readonly string[] Sheets = { "flores", "seco", "hojas", "nieve" };
        static readonly int[] PerThousand = { 26, 18, 38, 64 };
        readonly Dictionary<Vector2Int, SpriteRenderer> _live = new Dictionary<Vector2Int, SpriteRenderer>();
        readonly Stack<SpriteRenderer> _pool = new Stack<SpriteRenderer>(); readonly List<Vector2Int> _gone = new List<Vector2Int>();
        readonly SpriteRenderer[] _air = new SpriteRenderer[Air]; readonly Vector2[] _pos = new Vector2[Air]; readonly float[] _ph = new float[Air];
        Vector2Int _at = new Vector2Int(int.MinValue, 0); Season _of; Transform _root;
        public int Pieces => _live.Count;
        public static SeasonGround Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (Current == null) { var go = new GameObject("SeasonGround"); DontDestroyOnLoad(go); Current = go.AddComponent<SeasonGround>(); } }

        void Awake()
        {
            _root = transform;
            for (int i = 0; i < Air; i++)
            {
                var sr = new GameObject("air").AddComponent<SpriteRenderer>(); sr.transform.SetParent(_root, false);
                sr.sprite = DayNightLighting.White; sr.enabled = false; sr.sortingOrder = DayNightLighting.OverlayOrder - 2; _air[i] = sr; _ph[i] = Random.value * 40f;
            }
        }

        static uint Hash(int x, int y) { uint h = (uint)(x * 19349663) ^ (uint)(y * 83492791); h ^= h >> 13; h *= 0x5bd1e995; return h ^ (h >> 15); }

        /// <summary>Lands that the seasons do not change: deserts, burnt lands; the eternal snows only know winter.</summary>
        static bool Touches(char r, Season s)
        {
            if (Survival.ColdRegion(r)) return s == Season.Winter;
            switch (r) { case 'f': case ')': case '8': case 'R': case '>': case 'g': case '&': case '@': case 'h': return false; }
            return true;
        }

        void Update()
        {
            var p = PlayerController.Current; var wi = WorldInfo.Current;
            bool on = p != null && wi != null && wi.IsWorld && GameManager.State != null && !WorldInfo.PlayerUnderground && !RealmCity.PlayerInside && Interior.Current == null && !Beyond.Inside;
            if (!on) { if (_live.Count > 0) Clear(); foreach (var a in _air) a.enabled = false; return; }
            var season = Seasons.Current; if (season != _of) { _of = season; Clear(); }
            Ground(wi, p.transform.position, season); Sky(wi, p.transform.position, season);
        }

        void Ground(WorldInfo wi, Vector2 hero, Season s)
        {
            var c = new Vector2Int(Mathf.FloorToInt(hero.x), Mathf.FloorToInt(hero.y)); if ((c - _at).sqrMagnitude < 4) return;
            _at = c; _gone.Clear();
            foreach (var kv in _live) if (Mathf.Abs(kv.Key.x - c.x) > RX + 3 || Mathf.Abs(kv.Key.y - c.y) > RY + 3) _gone.Add(kv.Key);
            foreach (var k in _gone) { _live[k].enabled = false; _pool.Push(_live[k]); _live.Remove(k); }
            var art = HomeArt.Frames("suelo_" + Sheets[(int)s] + "_anim_32x24"); if (art == null || art.Length == 0) return;
            for (int y = c.y - RY; y <= c.y + RY; y++)
                for (int x = c.x - RX; x <= c.x + RX; x++)
                {
                    uint h = Hash(x, y); if (h % 1000 >= PerThousand[(int)s]) continue;
                    var k = new Vector2Int(x, y); if (_live.ContainsKey(k)) continue;
                    Vector2 at = new Vector2(x + 0.5f, y + 0.5f);
                    if (!wi.Walkable(at) || !wi.Walkable(at + Vector2.right) || !wi.Walkable(at + Vector2.left) || Fishing.Water(at) || Fishing.Water(at + Vector2.right) || Fishing.Water(at + Vector2.left) || Fishing.Water(at + Vector2.up)
                        || CastleKeeps.Near(at) != null || !Touches(wi.RegionAt(at), s) || BuildMode.AnyBuiltNear(at, 1.2f)) continue;
                    var sr = _pool.Count > 0 ? _pool.Pop() : New();
                    sr.sprite = art[(int)(h / 1000 % (uint)art.Length)]; sr.flipX = (h & 4096) != 0; sr.transform.position = at; sr.enabled = true; _live[k] = sr;
                }
        }

        SpriteRenderer New() { var sr = new GameObject("ground").AddComponent<SpriteRenderer>(); sr.transform.SetParent(_root, false); sr.sortingOrder = -90; return sr; }

        void Sky(WorldInfo wi, Vector2 hero, Season s)
        {
            var cam = Camera.main; if (cam == null) return;
            float h = cam.orthographicSize + 0.5f, w = h * cam.aspect + 0.5f, t = Time.time, dt = Time.deltaTime; Vector2 c = cam.transform.position;
            bool here = Touches(wi.RegionAt(hero), s), night = DayNight.IsNight; bool show = here && (s != Season.Summer || night);
            int n = !show ? 0 : s == Season.Winter ? Air : s == Season.Autumn ? 26 : 20;
            for (int i = 0; i < Air; i++)
            {
                var sr = _air[i]; if (i >= n) { sr.enabled = false; continue; }
                if (!sr.enabled) { sr.enabled = true; _pos[i] = c + new Vector2(Random.Range(-w, w), Random.Range(-h, h)); }
                Vector2 v; Color col; float size = 0.0625f;
                switch (s)
                {
                    case Season.Spring: v = new Vector2(0.7f + Mathf.Sin(t + _ph[i]) * 0.5f, -0.55f); col = i % 3 == 0 ? new Color(1f, 0.95f, 0.98f, 0.9f) : new Color(1f, 0.66f, 0.8f, 0.9f); size = 0.1f; break;
                    case Season.Summer: v = new Vector2(Mathf.Sin(t * 0.7f + _ph[i]), Mathf.Cos(t * 0.9f + _ph[i] * 2f)) * 0.4f; col = new Color(0.95f, 1f, 0.45f, Mathf.Clamp01(Mathf.Sin(t * 1.8f + _ph[i]) * 1.2f)); size = 0.09f; break;
                    case Season.Autumn: v = new Vector2(1.1f + Mathf.Sin(t * 1.4f + _ph[i]) * 0.9f, -0.9f); col = i % 3 == 0 ? new Color(0.94f, 0.7f, 0.25f) : i % 3 == 1 ? new Color(0.86f, 0.42f, 0.12f) : new Color(0.65f, 0.25f, 0.12f); size = 0.13f; break;
                    default: v = new Vector2(Mathf.Sin(t * 0.8f + _ph[i]) * 0.5f - 0.3f, -0.9f - (i % 4) * 0.2f); col = new Color(1f, 1f, 1f, 0.85f); size = i % 4 == 0 ? 0.125f : 0.0625f; break;
                }
                var q = _pos[i] + v * dt;
                if (q.x > c.x + w) q.x -= 2 * w; if (q.x < c.x - w) q.x += 2 * w; if (q.y > c.y + h) q.y -= 2 * h; if (q.y < c.y - h) q.y += 2 * h;
                _pos[i] = q; sr.color = col; sr.transform.position = q; sr.transform.localScale = new Vector3(size, s == Season.Autumn || s == Season.Spring ? size * 0.7f : size, 1);
                sr.transform.rotation = s == Season.Autumn || s == Season.Spring ? Quaternion.Euler(0, 0, t * 90f + _ph[i] * 30f) : Quaternion.identity;
            }
        }

        void Clear() { foreach (var v in _live.Values) { v.enabled = false; _pool.Push(v); } _live.Clear(); _at = new Vector2Int(int.MinValue, 0); }
    }
}
