using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The floods of the Delta de las Crecidas (2026-12-07). The delta's floodplain ('h' cells) is dry grass most
    /// of the time. Every few minutes a flood comes: a warning (the ground rumbles, the birds go quiet), then the rivers
    /// burst their banks and the water spreads out from them over the plain, cell by cell, the nearest to a river first.
    /// In the flood you wade (slow) and the current pushes you downstream. When it goes down, the water leaves behind what
    /// it carried: driftwood with chests and materials scattered over the plain, worth coming back for.
    /// Made only around the hero; nothing exists far away.</summary>
    public class SouthFloods : MonoBehaviour
    {
        public static SouthFloods Current { get; private set; }
        public const char Plain = 'h';
        const int MaxDepth = 14;                 // how far from a river the biggest flood reaches (cells)
        const int Chunk = 16;

        enum Phase { Calm, Warning, Rising, Flood, Receding }
        Phase _phase = Phase.Calm;
        float _until, _level;                    // 0 = dry, 1 = the whole plain under water
        byte[,] _dist;                           // per south cell: cells to the nearest river, 255 = not floodplain
        readonly Dictionary<Vector2Int, (GameObject go, Texture2D tex, float level)> _chunks = new Dictionary<Vector2Int, (GameObject, Texture2D, float)>();
        readonly List<GameObject> _spoils = new List<GameObject>();
        RectInt _area;                            // the floodplain's bounds (cells)
        bool _any;

        public static bool Flooding => Current != null && Current._level > 0.02f;

        public static void Create(Transform parent)
        {
            if (Current != null) return;
            var go = new GameObject("SouthFloods");
            go.transform.SetParent(parent, false);
            go.AddComponent<SouthFloods>();
        }

        void Awake()
        {
            Current = this;
            int W = SouthLands.SW, H = SouthLands.SH;
            _dist = new byte[W, H];
            var q = new Queue<Vector2Int>();
            int x0 = W, y0 = H, x1 = -1, y1 = -1;
            for (int r = 0; r < H; r++)
                for (int x = 0; x < W; x++)
                {
                    char t = SouthLands.TerrainAt(x, r);
                    _dist[x, r] = 255;
                    if (t == Plain) { x0 = Mathf.Min(x0, x); y0 = Mathf.Min(y0, r); x1 = Mathf.Max(x1, x); y1 = Mathf.Max(y1, r); }
                    if ((t == 'w' || t == '=') && Near(x, r)) { _dist[x, r] = 0; q.Enqueue(new Vector2Int(x, r)); }
                }
            _any = x1 >= 0;
            if (!_any) return;
            _area = new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
            // distance to the rivers, over the floodplain only
            while (q.Count > 0)
            {
                var c = q.Dequeue(); int d = _dist[c.x, c.y];
                if (d >= MaxDepth) continue;
                foreach (var o in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) })
                {
                    var n = c + o;
                    if (n.x < 0 || n.y < 0 || n.x >= W || n.y >= H || _dist[n.x, n.y] != 255 || SouthLands.TerrainAt(n.x, n.y) != Plain) continue;
                    _dist[n.x, n.y] = (byte)(d + 1); q.Enqueue(n);
                }
            }
            _until = Time.time + Random.Range(90f, 150f);
        }

        /// <summary>A river cell next to the floodplain.</summary>
        static bool Near(int x, int r)
        {
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (SouthLands.TerrainAt(x + dx, r + dy) == Plain) return true;
            return false;
        }

        void OnDestroy() { if (Current == this) Current = null; PlayerController.WadeFlood = 1f; }

        bool Flooded(int x, int r) => _dist != null && x >= 0 && r >= 0 && x < SouthLands.SW && r < SouthLands.SH && _dist[x, r] != 255 && _dist[x, r] <= _level * MaxDepth + 0.01f && _level > 0.02f;

        void Update()
        {
            if (!_any || GameManager.Paused) return;
            var p = PlayerController.Current;
            if (p == null) return;
            Vector2 hero = p.transform.position;
            int hx = Mathf.FloorToInt(hero.x), hr = -1 - Mathf.FloorToInt(hero.y);
            bool near = hr > _area.yMin - 50 && hr < _area.yMax + 50 && hx > _area.xMin - 50 && hx < _area.xMax + 50;
            Cycle(near);
            if (near) Chunks(hx, hr);
            else if (_chunks.Count > 0) ClearChunks();
            // the hero in the water: slow, and the current pushes downstream (south)
            bool wet = Flooded(hx, hr);
            PlayerController.WadeFlood = wet ? 0.55f : 1f;
            if (wet && !p.health.IsDead)
            {
                Vector2 to = hero + new Vector2(0f, -0.55f) * Time.deltaTime;
                var wi = WorldInfo.Current;
                if (wi != null && wi.Walkable(to)) p.transform.position = to;
                if (Random.value < 0.02f) Fx.Spawn(FxKind.Sparkle, hero + Vector2.up * 0.1f);
            }
        }

        void Cycle(bool near)
        {
            float t = Time.time;
            switch (_phase)
            {
                case Phase.Calm:
                    if (t < _until) return;
                    _phase = Phase.Warning; _until = t + 8f;
                    if (near) { UIRoot.Toast("EL SUELO RETUMBA... ¡SE ACERCA UNA CRECIDA!", 4f); Sfx.Play("dng_rumble", 0.6f); }
                    break;
                case Phase.Warning:
                    if (t < _until) return;
                    _phase = Phase.Rising; _until = t + 14f;
                    if (near) { UIRoot.Toast("¡LOS RÍOS SE DESBORDAN!", 3f); Sfx.Play("dng_rumble", 0.8f); }
                    break;
                case Phase.Rising:
                    _level = Mathf.Clamp01(1f - (_until - t) / 14f);
                    if (t >= _until) { _phase = Phase.Flood; _until = t + Random.Range(35f, 55f); _level = 1f; }
                    break;
                case Phase.Flood:
                    if (t >= _until) { _phase = Phase.Receding; _until = t + 16f; }
                    break;
                case Phase.Receding:
                    _level = Mathf.Clamp01((_until - t) / 16f);
                    if (t >= _until)
                    {
                        _phase = Phase.Calm; _level = 0f; _until = t + Random.Range(150f, 260f);
                        if (near) Spoils();
                    }
                    break;
            }
        }

        // ------------------------------------------------------------------ the water
        void Chunks(int hx, int hr)
        {
            for (int cy = _area.yMin / Chunk; cy <= _area.yMax / Chunk; cy++)
                for (int cx = _area.xMin / Chunk; cx <= _area.xMax / Chunk; cx++)
                {
                    var key = new Vector2Int(cx, cy);
                    float dx = cx * Chunk + Chunk / 2 - hx, dy = cy * Chunk + Chunk / 2 - hr;
                    bool want = dx * dx + dy * dy < 40f * 40f && _level > 0.01f;
                    bool has = _chunks.TryGetValue(key, out var ch);
                    if (want && (!has || Mathf.Abs(ch.level - _level) > 0.04f)) _chunks[key] = Paint(cx, cy, has ? ch : default);
                    else if (!want && has) { Drop(ch); _chunks.Remove(key); }
                }
        }

        (GameObject, Texture2D, float) Paint(int cx, int cy, (GameObject go, Texture2D tex, float level) old)
        {
            const int n = Chunk;
            var tex = old.tex != null ? old.tex : new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int x = cx * n + i, r = cy * n + (n - 1 - j);
                    float k = Mathf.PerlinNoise(x * 0.27f, r * 0.27f);
                    px[j * n + i] = Flooded(x, r) ? new Color32((byte)(60 + 30 * k), (byte)(120 + 30 * k), (byte)(170 + 40 * k), (byte)(150 + 50 * k)) : new Color32(60, 120, 170, 0);
                }
            tex.SetPixels32(px); tex.Apply();
            var go = old.go;
            if (go == null)
            {
                go = new GameObject("Flood");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Sprite.Create(tex, new Rect(0, 0, n, n), Vector2.zero, 1f);
                sr.sortingOrder = -92;
                go.transform.position = new Vector3(cx * n, -(cy * n + n), 0f);
            }
            return (go, tex, _level);
        }

        static void Drop((GameObject go, Texture2D tex, float level) ch) { if (ch.go) Destroy(ch.go); if (ch.tex) Destroy(ch.tex); }

        void ClearChunks() { foreach (var c in _chunks.Values) Drop(c); _chunks.Clear(); }

        // ------------------------------------------------------------------ what the water leaves behind
        void Spoils()
        {
            foreach (var g in _spoils) if (g) Destroy(g);
            _spoils.Clear();
            var p = PlayerController.Current; if (p == null) return;
            Vector2 hero = p.transform.position;
            var chestArt = SouthLands.Art("South/Props/chest_anim_16x16");
            var wood = Resources.Load<Sprite>("South/Art/driftwood");
            int made = 0;
            for (int tries = 0; tries < 400 && made < 5; tries++)
            {
                Vector2 at = hero + Random.insideUnitCircle * 26f;
                int x = Mathf.FloorToInt(at.x), r = -1 - Mathf.FloorToInt(at.y);
                if (x < 0 || r < 0 || x >= SouthLands.SW || r >= SouthLands.SH || _dist[x, r] == 255 || _dist[x, r] == 0) continue;
                if (Vector2.Distance(at, hero) < 5f) continue;
                Vector2 c = new Vector2(x + 0.5f, -r - 0.5f);
                var root = new GameObject("FloodSpoils");
                root.transform.SetParent(transform, false);
                root.transform.position = c;
                if (wood)
                {
                    var w = new GameObject("Driftwood"); w.transform.SetParent(root.transform, false); w.transform.localPosition = new Vector3(0.7f, -0.1f, 0);
                    var sr = w.AddComponent<SpriteRenderer>(); sr.sprite = wood; sr.spriteSortPoint = SpriteSortPoint.Pivot;
                }
                if (made < 2 && chestArt != null && chestArt.Length > 0)
                {
                    var csr = root.AddComponent<SpriteRenderer>(); csr.sprite = chestArt[0]; csr.spriteSortPoint = SpriteSortPoint.Pivot;
                    var bc = root.AddComponent<BoxCollider2D>(); bc.size = new Vector2(0.85f, 0.55f); bc.offset = new Vector2(0, 0.3f);
                    var chest = root.AddComponent<Chest>(); chest.frames = chestArt; chest.coins = 15 + Random.Range(0, 25); chest.potions = 1;
                    chest.treasure = false;
                }
                else
                {
                    // materials washed up on the bank
                    string[] mats = { "madera", "hierba", "tela", "cuero", "frasco", "cristal" };
                    for (int i = 0; i < 2; i++) Pickup.DropMat(mats[Random.Range(0, mats.Length)], c + Vector2.down * 0.3f, 1 + Random.Range(0, 2));
                }
                _spoils.Add(root); made++;
            }
            if (made > 0) UIRoot.Toast("EL AGUA BAJA Y DEJA TESOROS ARRASTRADOS EN LA LLANURA", 3.5f);
        }
    }
}
