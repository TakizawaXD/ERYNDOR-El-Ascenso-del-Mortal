using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Every dungeon wears the look of its lord (user, 2026-12-25): the ground is painted by Tools/GameGen/guaridas.py and this
    /// adds what stands on it and hangs from its walls (Resources/Lair/&lt;theme&gt;_floor|wall|prop, 11 themes), lit in the theme's colour.
    /// It works by squares of 16 cells: a square is dressed the first time the hero comes near, always the same way, and switched off
    /// when far; outside the underground it does nothing at all.</summary>
    public class LairLook : MonoBehaviour
    {
        const int Side = 16; const float Near = 26f, Far = 34f;
        public static readonly Dictionary<char, string> Themes = new Dictionary<char, string>
        {
            ['k'] = "reyes", ['l'] = "reyes", ['m'] = "reyes", ['n'] = "reyes", ['o'] = "reyes", ['p'] = "reyes", ['x'] = "reyes", ['q'] = "guerra", ['r'] = "hielo", ['y'] = "hielo", ['s'] = "almas", ['t'] = "sangre",
            ['u'] = "lobos", ['v'] = "minas", ['w'] = "lago", ['z'] = "arena", ['A'] = "magma", ['B'] = "marea",
            ['C'] = "guerra", ['D'] = "lobos", ['E'] = "lago", ['F'] = "sangre", ['G'] = "almas", ['H'] = "arena", ['I'] = "magma", ['J'] = "almas", ['K'] = "reyes", ['L'] = "marea",
        };
        static readonly Dictionary<string, Color> Lights = new Dictionary<string, Color>
        {
            ["sangre"] = new Color(1f, 0.16f, 0.22f), ["guerra"] = new Color(1f, 0.5f, 0.2f), ["hielo"] = new Color(0.45f, 0.8f, 1f), ["almas"] = new Color(0.7f, 0.4f, 1f), ["reyes"] = new Color(0.45f, 1f, 0.55f), ["lobos"] = new Color(0.8f, 0.9f, 0.35f),
            ["minas"] = new Color(1f, 0.76f, 0.3f), ["lago"] = new Color(0.3f, 1f, 0.9f), ["arena"] = new Color(1f, 0.85f, 0.45f), ["magma"] = new Color(1f, 0.45f, 0.12f), ["marea"] = new Color(0.4f, 0.85f, 0.95f),
        };
        public static string ThemeOf(char region) => Themes.TryGetValue(region, out var t) ? t : "";
        public static Color LightOf(char region) => Lights.TryGetValue(ThemeOf(region), out var c) ? c : Color.white;
        static bool Castle(char r) => r >= 'C' && r <= 'L';

        static LairLook _i; readonly Dictionary<Vector2Int, GameObject> _squares = new Dictionary<Vector2Int, GameObject>(); WorldInfo _world; float _next;
        /// <summary>Squares dressed so far and pieces standing in them (tests).</summary>
        public static int Squares => _i ? _i._squares.Count : 0;
        public static int Pieces { get { int n = 0; if (_i) foreach (var g in _i._squares.Values) if (g) n += g.transform.childCount; return n; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (_i) return; var go = new GameObject("LairLook"); DontDestroyOnLoad(go); _i = go.AddComponent<LairLook>(); }

        void Update()
        {
            if (Time.unscaledTime < _next) return; _next = Time.unscaledTime + 0.25f;
            var p = PlayerController.Current; var w = WorldInfo.Current; if (w != _world) { _world = w; _squares.Clear(); }
            if (p == null || w == null) return; Vector2 at = p.transform.position;
            bool under = w.IsWorld && w.Underground(at) && Interior.Current == null && !RealmCity.Contains(at);
            if (!under && _squares.Count == 0) return;
            foreach (var kv in _squares) if (kv.Value) { bool on = under && Away(kv.Key, at) < Far; if (kv.Value.activeSelf != on && (!on || Away(kv.Key, at) < Near)) kv.Value.SetActive(on); }
            if (!under) return; Vector2Int c = Vector2Int.FloorToInt(at / Side); Vector2Int best = default; float bd = Near;      // one square a time: never a hitch
            for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) { var q = c + new Vector2Int(x, y); if (_squares.ContainsKey(q)) continue; float d = Away(q, at); if (d < bd) { bd = d; best = q; } }
            if (bd < Near) _squares[best] = Dress(w, best);
        }
        /// <summary>Distance from the hero to the nearest edge of a square.</summary>
        static float Away(Vector2Int q, Vector2 at) { Vector2 a = (Vector2)q * Side; float x = Mathf.Max(a.x - at.x, 0f, at.x - a.x - Side), y = Mathf.Max(a.y - at.y, 0f, at.y - a.y - Side); return Mathf.Sqrt(x * x + y * y); }

        static GameObject Dress(WorldInfo w, Vector2Int q)
        {
            var root = new GameObject("Lair_" + q.x + "_" + q.y); root.transform.position = new Vector3(q.x * Side, q.y * Side); var old = Random.state; Random.InitState(q.x * 7919 + q.y * 104729 + 17);
            var used = new List<Vector2>(); int decals = 0, walls = 0, props = 0;
            for (int k = 0; k < 130; k++)
            {
                int x = q.x * Side + Random.Range(0, Side), y = q.y * Side + Random.Range(0, Side); var at = new Vector2(x + 0.5f, y + 0.5f); char r = w.RegionAt(at); string th = ThemeOf(r); if (th == "" || !w.Walkable(at)) continue;
                bool wall = !w.Walkable(at + Vector2.up) && !w.Walkable(at + Vector2.up * 2f);
                if (wall) { if (walls < 4 && Row(w, at) && Clear(used, at, 3.4f)) { Piece(root.transform, th, "wall", at + new Vector2(0, 1.9f), -8, r, false); used.Add(at); walls++; } continue; }
                if (decals < 7 && Clear(used, at, 2.2f) && Open(w, at, 1)) { Piece(root.transform, th, "floor", at, -48, r, false); used.Add(at); decals++; continue; }
                // standing pieces keep to the sides, never in a doorway, and never in the castles nor in the King's halls of riddles
                if (props < 3 && !Castle(r) && !(r >= 'k' && r <= 'p') && Clear(used, at, 4.2f) && Open(w, at, 2) && !Open(w, at, 4) && Physics2D.OverlapBox(at + Vector2.up * 0.5f, new Vector2(4.4f, 4f), 0f) == null) { Piece(root.transform, th, "prop", at, 0, r, true); used.Add(at); props++; }
            }
            Random.state = old; return root;
        }
        static bool Row(WorldInfo w, Vector2 at) { for (int i = -1; i <= 1; i++) { var c = at + Vector2.right * i; if (!w.Walkable(c) || w.Walkable(c + Vector2.up) || w.Walkable(c + Vector2.up * 2f)) return false; } return true; }
        static bool Open(WorldInfo w, Vector2 at, int r) { for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (!w.Walkable(at + new Vector2(x, y))) return false; return true; }
        static bool Clear(List<Vector2> used, Vector2 at, float d) { foreach (var u in used) if ((u - at).sqrMagnitude < d * d) return false; return true; }

        static void Piece(Transform root, string th, string kind, Vector2 at, int order, char region, bool solid)
        {
            var f = SouthLands.Art("Lair/" + th + "_" + kind); if (f == null || f.Length == 0) return; int n = Random.Range(0, f.Length); bool flip = Random.value < 0.5f;
            var go = new GameObject(th + "_" + kind + n); go.transform.SetParent(root, false); go.transform.position = at; var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = f[n]; sr.flipX = flip; sr.sortingOrder = order;
            if (kind == "floor") { sr.color = new Color(1f, 1f, 1f, 0.85f); return; }
            var c = LightOf(region); if (kind == "wall") { if (n == 0) LightGlow.Attach(go.transform, new Vector2(0, -0.6f), 2.6f, c, 0.5f, true); return; }
            sr.spriteSortPoint = SpriteSortPoint.Pivot; LightGlow.Attach(go.transform, new Vector2(0, 1.3f), 3.2f, c, 0.6f, true);
            if (solid) { var b = go.AddComponent<BoxCollider2D>(); b.size = new Vector2(1.9f, 0.7f); b.offset = new Vector2(0, 0.35f); }
        }
    }
}
