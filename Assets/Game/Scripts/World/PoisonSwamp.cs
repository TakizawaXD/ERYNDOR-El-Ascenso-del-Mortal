using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The Poison Swamp (2026-12-07): a new biome in the west of Noxheim. When the world loads, that part of the
    /// region becomes its own region ('V', "PANTANO VENENOSO": its own name card, green air and spores, its own creatures,
    /// muddy steps). Its water turns a sickly green, bubbles rise from it, and pools of poison (ToxicPool) lie on the
    /// ground between the reeds: step in one and you are poisoned. Everything is made around the hero as he walks, so it
    /// costs nothing elsewhere. Beneath it lies the Sunken Mire (SunkenCave), whose mouth opens in the middle of the swamp.</summary>
    public class PoisonSwamp : MonoBehaviour
    {
        public const char Region = 'V', From = 'd';
        public const string Name = "PANTANO VENENOSO";
        // the area in cells (x, row from the top of the map): the west half of Noxheim
        public const int X0 = 14, X1 = 124, Row0 = 316, Row1 = 446;
        const int Chunk = 16;
        /// <summary>Terrain of the poison bog (2026-12-07): green poison you can wade through (it poisons and slows you).
        /// Every pond of the swamp became bog, and two winding streams of it cross the swamp from side to side and a moat
        /// rings the mouth of the Sunken Mire: to go on you have to wade through the poison.</summary>
        public const char Bog = 'b';
        const string Water = "sb";
        float _nextSting;

        WorldInfo _wi;
        readonly Dictionary<Vector2Int, GameObject> _chunks = new Dictionary<Vector2Int, GameObject>();
        readonly List<Vector2> _poolSpots = new List<Vector2>();
        readonly Dictionary<int, ToxicPool> _pools = new Dictionary<int, ToxicPool>();
        readonly List<Transform> _bubbles = new List<Transform>();
        readonly List<float> _bubbleLife = new List<float>();
        float _next;
        static Sprite _bubble;

        /// <summary>Turns the cells of Noxheim inside the area into the swamp's region (rows = region letters per row).</summary>
        public static void Carve(string[] rows)
        {
            if (rows == null) return;
            for (int r = Row0; r <= Row1 && r < rows.Length; r++)
            {
                var row = rows[r];
                if (row == null || row.Length <= X0) continue;
                char[] c = null;
                for (int x = X0; x <= X1 && x < row.Length; x++)
                    if (row[x] == From) { if (c == null) c = row.ToCharArray(); c[x] = Region; }
                if (c != null) rows[r] = new string(c);
            }
        }

        public static void Apply(WorldInfo wi)
        {
            if (wi.regionRows == null || wi.regionRows.Length <= Row1) return;
            Carve(wi.regionRows);
            AddName(wi, Region, Name);
            MakeBog(wi);
            var go = new GameObject("PoisonSwamp");
            go.transform.SetParent(wi.transform, false);
            go.AddComponent<PoisonSwamp>()._wi = wi;
        }

        /// <summary>Adds "X NAME" to the map's region names (WorldInfo.NameOf).</summary>
        public static void AddName(WorldInfo wi, char id, string name)
        {
            var list = new List<string>(wi.regionNames ?? new string[0]);
            list.RemoveAll(n => n.Length > 0 && n[0] == id);
            list.Add(id + " " + name);
            wi.regionNames = list.ToArray();
        }

        /// <summary>World rect of the area.</summary>
        public static Rect Bounds(WorldInfo wi) => new Rect(X0, wi.height - 1 - Row1, X1 - X0 + 1, Row1 - Row0 + 1);

        char T(int x, int row) => row >= 0 && row < _wi.terrainRows.Length && x >= 0 && x < _wi.terrainRows[row].Length ? _wi.terrainRows[row][x] : 'k';
        char R(int x, int row) => row >= 0 && row < _wi.regionRows.Length && x >= 0 && x < _wi.regionRows[row].Length ? _wi.regionRows[row][x] : '\0';
        Vector2 Cell(int x, int row) => new Vector2(x + 0.5f, _wi.height - 1 - row + 0.5f);

        /// <summary>Ponds become bog, and two streams of bog wind across the swamp (only over open ground).</summary>
        static void MakeBog(WorldInfo wi)
        {
            var rows = wi.terrainRows;
            for (int row = Row0; row <= Row1 && row < rows.Length; row++)
            {
                char[] t = rows[row].ToCharArray(); bool ch = false;
                for (int x = X0; x <= X1 && x < t.Length; x++)
                    if (wi.regionRows[row][x] == Region && t[x] == 's') { t[x] = Bog; ch = true; }
                if (ch) rows[row] = new string(t);
            }
            foreach (var (mid, seed) in new[] { (348, 11f), (412, 37f) })
                for (int x = X0; x <= X1; x++)
                {
                    float c = mid + (Mathf.PerlinNoise(x * 0.045f, seed) - 0.5f) * 22f;
                    float half = 1.6f + Mathf.PerlinNoise(x * 0.12f, seed + 5f) * 1.6f;
                    for (int row = Mathf.FloorToInt(c - half); row <= Mathf.CeilToInt(c + half); row++) SetBog(wi, x, row);
                }
        }

        static void SetBog(WorldInfo wi, int x, int row)
        {
            if (row < Row0 || row > Row1 || row >= wi.terrainRows.Length || x < 0 || x >= wi.terrainRows[row].Length) return;
            if (wi.regionRows[row][x] != Region) return;
            char c = wi.terrainRows[row][x];
            if (c == Bog || (WorldInfo.SolidTerrain.IndexOf(c) >= 0 && c != 's')) return;
            var t = wi.terrainRows[row].ToCharArray(); t[x] = Bog; wi.terrainRows[row] = new string(t);
        }

        /// <summary>A moat of bog around the mouth of the Sunken Mire, and no collision on the bog (the ponds had it).</summary>
        void OpenBog()
        {
            if (SunkenCave.MouthAt is Vector2 m)
            {
                int mx = Mathf.FloorToInt(m.x), mrow = _wi.height - 1 - Mathf.FloorToInt(m.y);
                for (int dy = -9; dy <= 9; dy++)
                    for (int dx = -10; dx <= 10; dx++)
                    {
                        float d = Mathf.Sqrt(dx * dx / 1.2f + dy * dy);
                        if (d >= 5.5f && d <= 8f) SetBog(_wi, mx + dx, mrow + dy);
                    }
            }
            UnityEngine.Tilemaps.Tilemap col = null;
            foreach (var tm in FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(FindObjectsInactive.Exclude))
                if (tm.gameObject.name == "Collision" && tm.GetComponent<UnityEngine.Tilemaps.TilemapCollider2D>() != null) { col = tm; break; }
            if (col == null) return;
            var tile = ScriptableObject.CreateInstance<UnityEngine.Tilemaps.Tile>();
            tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.Grid;
            for (int row = Row0; row <= Row1; row++)
                for (int x = X0; x <= X1; x++)
                {
                    if (T(x, row) != Bog) continue;
                    var cell = new Vector3Int(x, _wi.height - 1 - row, 0);
                    if (col.HasTile(cell)) col.SetTile(cell, null);
                    // a solid neighbour that was deep inside a pond now borders open ground: it needs its own tile
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            char n = T(x + dx, row + dy);
                            if (n == Bog || WorldInfo.SolidTerrain.IndexOf(n) < 0) continue;
                            var nc = new Vector3Int(x + dx, _wi.height - 1 - (row + dy), 0);
                            if (!col.HasTile(nc)) col.SetTile(nc, tile);
                        }
                }
        }

        /// <summary>Wading: the bog poisons the hero and slows him while he is in it.</summary>
        void Wade(PlayerController p)
        {
            Vector2 at = p.transform.position;
            int x = Mathf.FloorToInt(at.x), row = _wi.height - 1 - Mathf.FloorToInt(at.y);
            bool inBog = T(x, row) == Bog;
            PlayerController.WadeSwamp = inBog ? 0.62f : 1f;
            if (!inBog || Time.time < _nextSting || p.health == null || p.health.IsDead) return;
            _nextSting = Time.time + 0.9f;
            Poison.Apply(p.health, 4f, Mathf.Max(1, Mathf.RoundToInt(p.health.maxHP * 0.025f)));
            if (Random.value < 0.5f) Sfx.PlayAt("dng_drip", at, 0.25f);
        }

        void Start()
        {
            OpenBog();
            // the pools: on firm ground next to the water, one every few cells (always the same places)
            var rng = new System.Random(4127);
            for (int row = Row0 + 1; row < Row1; row++)
                for (int x = X0 + 1; x < X1; x++)
                {
                    if (R(x, row) != Region || Water.IndexOf(T(x, row)) >= 0 || !_wi.Walkable(Cell(x, row))) continue;
                    bool shore = false;
                    for (int dy = -2; dy <= 2 && !shore; dy++)
                        for (int dx = -2; dx <= 2 && !shore; dx++)
                            if (Water.IndexOf(T(x + dx, row + dy)) >= 0) shore = true;
                    double chance = shore ? 0.03 : 0.006;
                    if (rng.NextDouble() < chance) _poolSpots.Add(Cell(x, row) + new Vector2((float)rng.NextDouble() * 0.6f - 0.3f, (float)rng.NextDouble() * 0.6f - 0.3f));
                }
            // keep them apart
            for (int i = _poolSpots.Count - 1; i >= 0; i--)
                for (int j = 0; j < i; j++)
                    if ((_poolSpots[i] - _poolSpots[j]).sqrMagnitude < 9f) { _poolSpots.RemoveAt(i); break; }
        }

        void Update()
        {
            var p = PlayerController.Current;
            if (p == null || _wi == null) return;
            Vector2 hero = p.transform.position;
            var b = Bounds(_wi);
            bool near = new Rect(b.x - 24, b.y - 24, b.width + 48, b.height + 48).Contains(hero);
            if (Time.time >= _next)
            {
                _next = Time.time + 0.15f;
                if (near) { Chunks(hero); Pools(hero); }
            }
            Bubbles(hero, near && b.Contains(hero));
            if (near) Wade(p); else PlayerController.WadeSwamp = 1f;
        }

        /// <summary>The poisoned water, painted pixel by pixel in 16x16-cell pictures (2026-12-29). It was a blurred green veil of one dot per
        /// cell whose borders overlapped: seams and squares all over. Now it has a bank, three flat greens and scum, and every picture
        /// reads the same map-wide field, so they meet without a seam. The nearest one missing is painted, one at a time.</summary>
        void Chunks(Vector2 hero)
        {
            int hx = Mathf.FloorToInt(hero.x), hrow = _wi.height - 1 - Mathf.FloorToInt(hero.y); Vector2Int? best = null; float bd = 1e9f;
            for (int cy = (Row0 / Chunk); cy <= Row1 / Chunk; cy++)
                for (int cx = X0 / Chunk; cx <= X1 / Chunk; cx++)
                {
                    var key = new Vector2Int(cx, cy);
                    float dx = cx * Chunk + Chunk / 2 - hx, dy = cy * Chunk + Chunk / 2 - hrow, d = dx * dx + dy * dy;
                    if (d < 30f * 30f) { if (!_chunks.ContainsKey(key)) { if (d < 17f * 17f) _chunks[key] = MakeChunk(cx, cy); else if (d < bd) { bd = d; best = key; } } }
                    else if (d > 38f * 38f && _chunks.TryGetValue(key, out var go)) { if (go) { var sr = go.GetComponent<SpriteRenderer>(); if (sr && sr.sprite) { Destroy(sr.sprite.texture); Destroy(sr.sprite); } Destroy(go); } _chunks.Remove(key); }
                }
            if (best is Vector2Int k) _chunks[k] = MakeChunk(k.x, k.y);
        }

        bool Wet(int x, int row) { char tc = T(x, row); return Water.IndexOf(tc) >= 0 && (tc == Bog || R(x, row) == Region); }
        static readonly Color32 Bank = new Color32(30, 34, 24, 255), Rim = new Color32(52, 82, 34, 255), Low = new Color32(74, 122, 38, 255), Mid = new Color32(92, 150, 42, 255), Deep = new Color32(72, 126, 44, 255), Scum = new Color32(150, 204, 70, 255), Shine = new Color32(206, 240, 120, 255);

        GameObject MakeChunk(int cx, int cy)
        {
            const int S = 16, n = Chunk * S; var wet = new float[Chunk + 4, Chunk + 4]; bool any = false; int left = cx * Chunk, top = cy * Chunk;
            for (int j = 0; j < Chunk + 4; j++) for (int i = 0; i < Chunk + 4; i++) if (Wet(left + i - 2, top + j - 2)) { wet[i, j] = 1f; any = true; }
            if (!any) return new GameObject("Swamp_empty") { transform = { parent = transform } };
            // how wet each point is: the cells, smoothed, with a wavy edge. One value for every two pixels is enough for the wave
            var px = new Color32[n * n]; const int w2 = n / 2; var wx = new float[w2 + 1, w2 + 1]; var wy = new float[w2 + 1, w2 + 1]; var sc = new float[w2 + 1, w2 + 1];
            for (int j = 0; j <= w2; j++) for (int i = 0; i <= w2; i++) { float gx = left + i * 2f / S, gy = top + j * 2f / S; wx[i, j] = (Mathf.PerlinNoise(gx * 0.9f + 7f, gy * 0.9f) - 0.5f) * 0.9f; wy[i, j] = (Mathf.PerlinNoise(gx * 0.9f, gy * 0.9f + 31f) - 0.5f) * 0.9f; sc[i, j] = Mathf.PerlinNoise(gx * 0.55f + 3f, gy * 1.1f + 9f); }
            float At(int i, int j)
            {
                int a = Mathf.Clamp(i / 2, 0, w2), b = Mathf.Clamp(j / 2, 0, w2); float x = i / (float)S - 0.5f + 2f + wx[a, b], y = j / (float)S - 0.5f + 2f + wy[a, b];
                int x0 = Mathf.Clamp((int)x, 0, Chunk + 2), y0 = Mathf.Clamp((int)y, 0, Chunk + 2); float u = Mathf.Clamp01(x - x0), v = Mathf.Clamp01(y - y0);
                return Mathf.Lerp(Mathf.Lerp(wet[x0, y0], wet[x0 + 1, y0], u), Mathf.Lerp(wet[x0, y0 + 1], wet[x0 + 1, y0 + 1], u), v);
            }
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float f = At(i & ~1, j & ~1); if (f < 0.4f) continue; float s = sc[i / 2, j / 2]; Color32 c;
                    if (f < 0.52f) c = Bank; else if (f < 0.64f) c = Rim; else if (f < 0.86f) c = Low; else c = s < 0.42f ? Deep : Mid;
                    if (f > 0.7f) { if (s > 0.735f) c = Scum; if (s > 0.8f) c = Shine; else if (s > 0.6f && s < 0.625f) c = Low; }
                    px[(n - 1 - j) * n + i] = c;
                }
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; tex.SetPixels32(px); tex.Apply(false, true);
            var go = new GameObject("SwampWater"); go.transform.SetParent(transform, false); var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, n, n), Vector2.zero, S, 0, SpriteMeshType.FullRect); sr.sortingOrder = -95; go.transform.position = new Vector3(left, _wi.height - top - Chunk, 0f); return go;
        }

        void Pools(Vector2 hero)
        {
            for (int i = 0; i < _poolSpots.Count; i++)
            {
                bool want = (_poolSpots[i] - hero).sqrMagnitude < 22f * 22f;
                bool has = _pools.TryGetValue(i, out var pool) && pool != null;
                if (want && !has) _pools[i] = ToxicPool.Make(transform, _poolSpots[i], 1f, i, false);
                else if (!want && has) { Destroy(pool.gameObject); _pools.Remove(i); }
            }
        }

        /// <summary>Bubbles rising from the green water near the hero; they swell and pop.</summary>
        void Bubbles(Vector2 hero, bool inside)
        {
            if (_bubble == null)
            {
                var t = new Texture2D(6, 6, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; var px = new Color32[36]; Color32 k = Bank, c = Scum, w = new Color32(240, 255, 190, 255);
                for (int v = 0; v < 6; v++) for (int u = 0; u < 6; u++) { bool eu = u == 0 || u == 5, ev = v == 0 || v == 5; px[v * 6 + u] = eu && ev ? default : eu || ev ? k : v == 3 && (u == 1 || u == 2) ? w : c; }
                t.SetPixels32(px); t.Apply(); _bubble = Sprite.Create(t, new Rect(0, 0, 6, 6), new Vector2(0.5f, 0.5f), 16f);
            }
            float dt = Time.deltaTime;
            for (int i = _bubbles.Count - 1; i >= 0; i--)
            {
                _bubbleLife[i] -= dt;
                var t = _bubbles[i];
                if (_bubbleLife[i] <= 0f || t == null) { if (t) Destroy(t.gameObject); _bubbles.RemoveAt(i); _bubbleLife.RemoveAt(i); continue; }
                t.position += Vector3.up * dt * 0.25f;
                t.localScale = Vector3.one * (_bubbleLife[i] > 0.9f ? 0.5f : 1f);      // small, then grown: no thin pixels in between
            }
            if (!inside || _bubbles.Count >= 18 || Random.value > 0.25f) return;
            Vector2 at = hero + new Vector2(Random.Range(-9f, 9f), Random.Range(-5f, 5f));
            int x = Mathf.FloorToInt(at.x), row = _wi.height - 1 - Mathf.FloorToInt(at.y);
            if (R(x, row) != Region || Water.IndexOf(T(x, row)) < 0) return;
            var go = new GameObject("Bubble");
            go.transform.SetParent(transform, false);
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = _bubble; sr.sortingOrder = -88; 
            _bubbles.Add(go.transform); _bubbleLife.Add(Random.Range(0.8f, 1.6f));
            if (Random.value < 0.15f) Sfx.PlayAt("dng_drip", at, 0.12f);
        }
    }
}
