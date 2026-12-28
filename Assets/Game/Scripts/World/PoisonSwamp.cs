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
                _next = Time.time + 0.5f;
                if (near) { Chunks(hero); Pools(hero); }
            }
            Bubbles(hero, near && b.Contains(hero));
            if (near) Wade(p); else PlayerController.WadeSwamp = 1f;
        }

        /// <summary>The green of the poisoned water, a soft sprite per 16x16 cells (1 pixel = 1 cell).</summary>
        void Chunks(Vector2 hero)
        {
            int hx = Mathf.FloorToInt(hero.x), hrow = _wi.height - 1 - Mathf.FloorToInt(hero.y);
            for (int cy = (Row0 / Chunk); cy <= Row1 / Chunk; cy++)
                for (int cx = X0 / Chunk; cx <= X1 / Chunk; cx++)
                {
                    var key = new Vector2Int(cx, cy);
                    float dx = cx * Chunk + Chunk / 2 - hx, dy = cy * Chunk + Chunk / 2 - hrow;
                    bool want = dx * dx + dy * dy < 34f * 34f;
                    if (want && !_chunks.ContainsKey(key)) _chunks[key] = MakeChunk(cx, cy);
                    else if (!want && _chunks.TryGetValue(key, out var go)) { if (go) Destroy(go); _chunks.Remove(key); }
                }
        }

        GameObject MakeChunk(int cx, int cy)
        {
            const int pad = 1, n = Chunk + pad * 2;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            bool any = false;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int x = cx * Chunk + i - pad, row = cy * Chunk + (n - 1 - j) - pad;
                    char tc = T(x, row);
                    bool w = (R(x, row) == Region || tc == Bog) && Water.IndexOf(tc) >= 0;
                    if (w) any = true;
                    float k = Mathf.PerlinNoise(x * 0.31f, row * 0.31f);
                    px[j * n + i] = w ? new Color32((byte)(70 + 40 * k), (byte)(170 + 50 * k), 30, (byte)((tc == Bog ? 165 : 120) + 40 * k)) : new Color32(70, 170, 30, 0);
                }
            if (!any) return new GameObject("Swamp_empty");
            tex.SetPixels32(px); tex.Apply();
            var go = new GameObject("SwampWater");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, n, n), Vector2.zero, 1f);
            sr.sortingOrder = -95;
            go.transform.position = new Vector3(cx * Chunk - pad, _wi.height - (cy * Chunk + Chunk) - pad + 0f, 0f);
            return go;
        }

        void Pools(Vector2 hero)
        {
            for (int i = 0; i < _poolSpots.Count; i++)
            {
                bool want = (_poolSpots[i] - hero).sqrMagnitude < 22f * 22f;
                bool has = _pools.TryGetValue(i, out var pool) && pool != null;
                if (want && !has) _pools[i] = ToxicPool.Make(transform, _poolSpots[i], 0.9f + (i % 3) * 0.25f, i, false);
                else if (!want && has) { Destroy(pool.gameObject); _pools.Remove(i); }
            }
        }

        /// <summary>Bubbles rising from the green water near the hero; they swell and pop.</summary>
        void Bubbles(Vector2 hero, bool inside)
        {
            if (_bubble == null)
            {
                var t = new Texture2D(3, 3, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                var c = new Color32(180, 255, 110, 255); var o = new Color32(0, 0, 0, 0);
                t.SetPixels32(new[] { o, c, o, c, o, c, o, c, o }); t.Apply();
                _bubble = Sprite.Create(t, new Rect(0, 0, 3, 3), new Vector2(0.5f, 0.5f), 16f);
            }
            float dt = Time.deltaTime;
            for (int i = _bubbles.Count - 1; i >= 0; i--)
            {
                _bubbleLife[i] -= dt;
                var t = _bubbles[i];
                if (_bubbleLife[i] <= 0f || t == null) { if (t) Destroy(t.gameObject); _bubbles.RemoveAt(i); _bubbleLife.RemoveAt(i); continue; }
                t.position += Vector3.up * dt * 0.25f;
                float s = 1f + (1.6f - _bubbleLife[i]) * 0.5f;
                t.localScale = new Vector3(s, s, 1f);
            }
            if (!inside || _bubbles.Count >= 14 || Random.value > 0.25f) return;
            Vector2 at = hero + new Vector2(Random.Range(-9f, 9f), Random.Range(-5f, 5f));
            int x = Mathf.FloorToInt(at.x), row = _wi.height - 1 - Mathf.FloorToInt(at.y);
            if (R(x, row) != Region || Water.IndexOf(T(x, row)) < 0) return;
            var go = new GameObject("Bubble");
            go.transform.SetParent(transform, false);
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = _bubble; sr.sortingOrder = -88; sr.color = new Color(1, 1, 1, 0.8f);
            _bubbles.Add(go.transform); _bubbleLife.Add(Random.Range(0.8f, 1.6f));
            if (Random.value < 0.15f) Sfx.PlayAt("dng_drip", at, 0.12f);
        }
    }
}
