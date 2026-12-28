using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace WoodsGame
{
    /// <summary>High ground you can climb (2026-12-07). The painted world draws its rock cells ('C') as raised plateaus with
    /// a cliff face, but they were plain solid rock: the hero bumped into a picture of a plateau, or stood on its painted
    /// edge. Now every plateau is real: its top is walkable, its edges are cliffs nobody walks off or into, and a stone
    /// staircase is cut into its face (on the south side when it can, next to the cave if one is up there). Little rocks
    /// (under 12 cells) stay solid. Enemies and spawns still keep to the low ground (WorldInfo.Walkable is unchanged).</summary>
    public class Plateaus : MonoBehaviour
    {
        const int MinCells = 12, StairW = 2, MaxPocket = 90;
        const int MountainCells = 40;         // a plateau this big is a mountain: a boulder bars its stairs, a treasure waits on top
        const int Px = 16;

        WorldInfo _wi;
        int _rows, _w;

        public static void Schedule(WorldInfo wi)
        {
            if (FindAnyObjectByType<Plateaus>() != null) return;
            var go = new GameObject("Plateaus");
            go.transform.SetParent(wi.transform, false);
            go.AddComponent<Plateaus>()._wi = wi;
        }

        void Start() => WorldPrep.Run("Tallando las montañas", this, Make);
        void Make()
        {
            if (_wi == null || _wi.terrainRows == null) return;
            try { Build(); }
            catch (System.Exception e) { Debug.LogWarning("Plateaus: " + e); }
        }

        char T(int x, int r) => r < 0 || r >= _rows || x < 0 || x >= _w || x >= _wi.terrainRows[r].Length ? 'O' : _wi.terrainRows[r][x];
        static bool Solid(char c) => WorldInfo.SolidTerrain.IndexOf(c) >= 0;

        static readonly Vector2Int[] N4 = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

        void Build()
        {
            _rows = _wi.terrainRows.Length - Mathf.Max(0, _wi.southRows);          // the old world only: the south has no plateaus
            _w = Mathf.Min(_wi.surfaceWidth > 0 ? _wi.surfaceWidth : 720, _wi.terrainRows[0].Length);
            var col = WorldCollision();
            if (col == null) return;

            // the plateaus: 4-connected groups of 'C'
            var comp = new int[_w, _rows];
            var groups = new List<List<Vector2Int>>();
            for (int r = 0; r < _rows; r++)
                for (int x = 0; x < _w; x++)
                {
                    if (T(x, r) != 'C' || comp[x, r] != 0) continue;
                    var g = new List<Vector2Int>();
                    int id = groups.Count + 1;
                    var q = new Queue<Vector2Int>(); q.Enqueue(new Vector2Int(x, r)); comp[x, r] = id;
                    while (q.Count > 0)
                    {
                        var c = q.Dequeue(); g.Add(c);
                        foreach (var d in N4)
                        {
                            var n = c + d;
                            if (n.x < 0 || n.y < 0 || n.x >= _w || n.y >= _rows || comp[n.x, n.y] != 0 || T(n.x, n.y) != 'C') continue;
                            comp[n.x, n.y] = id; q.Enqueue(n);
                        }
                    }
                    groups.Add(g);
                }

            // pockets of open ground walled in by a plateau (a cave's path up on the rock) belong to its top
            var seen = new bool[_w, _rows];
            for (int r = 0; r < _rows; r++)
                for (int x = 0; x < _w; x++)
                {
                    if (seen[x, r] || Solid(T(x, r))) continue;
                    var pocket = new List<Vector2Int>();
                    int owner = 0; bool closed = true;
                    var q = new Queue<Vector2Int>(); q.Enqueue(new Vector2Int(x, r)); seen[x, r] = true;
                    while (q.Count > 0)
                    {
                        var c = q.Dequeue(); pocket.Add(c);
                        foreach (var d in N4)
                        {
                            var n = c + d;
                            if (n.x < 0 || n.y < 0 || n.x >= _w || n.y >= _rows) { closed = false; continue; }
                            char t = T(n.x, n.y);
                            if (t == 'C') { if (owner == 0) owner = comp[n.x, n.y]; else if (owner != comp[n.x, n.y]) closed = false; continue; }
                            if (Solid(t)) { closed = false; continue; }
                            if (seen[n.x, n.y]) continue;
                            seen[n.x, n.y] = true; q.Enqueue(n);
                        }
                        if (pocket.Count > MaxPocket) closed = false;
                    }
                    if (!closed || owner == 0 || pocket.Count > MaxPocket) continue;
                    foreach (var c in pocket) comp[c.x, c.y] = owner;
                    groups[owner - 1].AddRange(pocket);
                }

            var entrances = new List<Vector2>();
            foreach (var de in FindObjectsByType<DungeonEntrance>(FindObjectsInactive.Include)) entrances.Add(de.transform.position);

            var remove = new List<Vector3Int>();
            var add = new List<Vector3Int>();
            var hSegs = new List<(int y, int x0, int x1)>();      // world-space edges (y fixed)
            var vSegs = new List<(int x, int y0, int y1)>();      // (x fixed)
            var stairs = new List<(Vector2 at, int dir)>();       // dir: 0 south, 1 north, 2 west, 3 east
            var mountains = new List<(int stair, Vector2 summit, Vector2 mid, int climb)>();
            int made = 0;

            for (int gi = 0; gi < groups.Count; gi++)
            {
                var g = groups[gi];
                int rock = 0; foreach (var c in g) if (T(c.x, c.y) == 'C') rock++;
                if (rock < MinCells) continue;
                bool town = false;                                   // town walls and keeps are drawn as rock too: not those
                foreach (var c in g) if (_wi.TownAt(new Vector2(c.x + 0.5f, _wi.height - 1 - c.y + 0.5f)) != null) { town = true; break; }
                if (town) continue;
                int id = gi + 1;
                bool High(int x, int r) => x >= 0 && r >= 0 && x < _w && r < _rows && comp[x, r] == id;

                // edges toward open low ground; solid neighbours (sea, rock) get a collision tile of their own
                var south = new List<Vector2Int>(); var north = new List<Vector2Int>(); var west = new List<Vector2Int>(); var east = new List<Vector2Int>();
                var myRemove = new List<Vector3Int>(); var myAdd = new List<Vector3Int>();
                foreach (var c in g)
                {
                    if (T(c.x, c.y) == 'C') myRemove.Add(new Vector3Int(c.x, _wi.height - 1 - c.y, 0));
                    foreach (var d in N4)
                    {
                        int nx = c.x + d.x, nr = c.y + d.y;
                        if (High(nx, nr)) continue;
                        if (Solid(T(nx, nr))) { myAdd.Add(new Vector3Int(nx, _wi.height - 1 - nr, 0)); continue; }
                        if (d.y == 1) south.Add(c); else if (d.y == -1) north.Add(c); else if (d.x == -1) west.Add(c); else east.Add(c);
                    }
                }

                // the stairs: near a cave up there, else the middle of the longest south edge (then the sides, then north)
                Vector2? cave = null;
                foreach (var e in entrances)
                {
                    int ex = Mathf.FloorToInt(e.x), er = _wi.height - 1 - Mathf.FloorToInt(e.y);
                    for (int dy = -2; dy <= 2 && cave == null; dy++) for (int dx = -2; dx <= 2; dx++) if (High(ex + dx, er + dy)) { cave = e; break; }
                }
                var cut = new HashSet<(Vector2Int, int)>();
                bool placed = PickStairs(south, 0, true, cave, cut, stairs) || PickStairs(west, 2, false, cave, cut, stairs)
                           || PickStairs(east, 3, false, cave, cut, stairs) || PickStairs(north, 1, true, cave, cut, stairs);
                if (!placed) continue;          // no way up: it would be a trap; it stays plain rock
                made++;
                if (rock >= MountainCells && cave == null)
                {
                    // the summit: the inner rock cell farthest (on foot) from the top of the stairs
                    var dist = new Dictionary<Vector2Int, int>();
                    var from = new Dictionary<Vector2Int, Vector2Int>();
                    var q = new Queue<Vector2Int>();
                    foreach (var (c, _) in cut) if (!dist.ContainsKey(c)) { dist[c] = 0; q.Enqueue(c); }
                    Vector2Int best = default; int far = -1;
                    while (q.Count > 0)
                    {
                        var c = q.Dequeue();
                        bool inner = T(c.x, c.y) == 'C';
                        foreach (var d in N4) if (!High(c.x + d.x, c.y + d.y)) inner = false;
                        if (inner && dist[c] > far) { far = dist[c]; best = c; }
                        foreach (var d in N4)
                        {
                            var n = c + d;
                            if (!High(n.x, n.y) || dist.ContainsKey(n)) continue;
                            dist[n] = dist[c] + 1; from[n] = c; q.Enqueue(n);
                        }
                    }
                    if (far >= 5)
                    {
                        var half = best;                                  // halfway up the path to the summit
                        for (int k = 0; k < far / 2 && from.ContainsKey(half); k++) half = from[half];
                        mountains.Add((stairs.Count - 1, new Vector2(best.x + 0.5f, _wi.height - 1 - best.y + 0.3f),
                                       new Vector2(half.x + 0.5f, _wi.height - 1 - half.y + 0.2f), far));
                    }
                }
                remove.AddRange(myRemove); add.AddRange(myAdd);

                foreach (var c in south) if (!cut.Contains((c, 0))) hSegs.Add((_wi.height - 1 - c.y, c.x, c.x + 1));
                foreach (var c in north) if (!cut.Contains((c, 1))) hSegs.Add((_wi.height - c.y, c.x, c.x + 1));
                foreach (var c in west) if (!cut.Contains((c, 2))) vSegs.Add((c.x, _wi.height - 1 - c.y, _wi.height - c.y));
                foreach (var c in east) if (!cut.Contains((c, 3))) vSegs.Add((c.x + 1, _wi.height - 1 - c.y, _wi.height - c.y));
            }
            if (made == 0) return;

            // collision: open the rock, close the solid ground next to it, then the cliff edges
            var rm = new List<Vector3Int>(); foreach (var c in remove) if (col.HasTile(c)) rm.Add(c);
            if (rm.Count > 0) col.SetTiles(rm.ToArray(), new TileBase[rm.Count]);
            var tile = ScriptableObject.CreateInstance<Tile>(); tile.colliderType = Tile.ColliderType.Grid;
            var ad = new List<Vector3Int>(); var seenAdd = new HashSet<Vector3Int>();
            foreach (var c in add) if (seenAdd.Add(c) && !col.HasTile(c)) ad.Add(c);
            if (ad.Count > 0) { var tl = new TileBase[ad.Count]; for (int i = 0; i < tl.Length; i++) tl[i] = tile; col.SetTiles(ad.ToArray(), tl); }

            var edges = new GameObject("CliffEdges");
            edges.transform.SetParent(transform, false);
            edges.layer = col.gameObject.layer;
            int nEdges = MergeH(edges, hSegs) + MergeV(edges, vSegs);

            foreach (var (at, dir) in stairs) MakeStairs(at, dir);
            foreach (var m in mountains) MakeMountain(stairs[m.stair].at, stairs[m.stair].dir, m.summit, m.mid, m.climb);
            Debug.Log($"Plateaus: {made} plateaus climbable, {nEdges} cliff edges, {stairs.Count} stairs, {mountains.Count} mountains");
        }

        /// <summary>Picks a run of edge cells at least StairW long and cuts the stairs in it.</summary>
        bool PickStairs(List<Vector2Int> side, int dir, bool horizontal, Vector2? near, HashSet<(Vector2Int, int)> cut, List<(Vector2, int)> stairs)
        {
            if (side.Count < StairW) return false;
            var set = new HashSet<Vector2Int>(side);
            var step = horizontal ? new Vector2Int(1, 0) : new Vector2Int(0, 1);
            List<Vector2Int> best = null; float bestScore = float.MinValue;
            foreach (var c in side)
            {
                if (set.Contains(c - step)) continue;                // not the start of a run
                var run = new List<Vector2Int>();
                for (var p = c; set.Contains(p); p += step) run.Add(p);
                if (run.Count < StairW) continue;
                var mid = run[run.Count / 2];
                float score = run.Count;
                if (near.HasValue)
                {
                    Vector2 w = new Vector2(mid.x + 0.5f, _wi.height - 1 - mid.y + 0.5f);
                    score = 1000f - Vector2.Distance(w, near.Value);
                }
                if (score > bestScore) { bestScore = score; best = run; }
            }
            if (best == null) return false;
            int start = Mathf.Clamp(best.Count / 2 - StairW / 2, 0, best.Count - StairW);
            for (int i = 0; i < StairW; i++) cut.Add((best[start + i], dir));
            var a = best[start];
            // the stairs' anchor: the edge they cross, at their left (horizontal) or bottom (vertical) end
            Vector2 at = dir switch
            {
                0 => new Vector2(a.x, _wi.height - 1 - a.y),
                1 => new Vector2(a.x, _wi.height - a.y),
                2 => new Vector2(a.x, _wi.height - 1 - (a.y + StairW - 1)),
                _ => new Vector2(a.x + 1, _wi.height - 1 - (a.y + StairW - 1)),
            };
            stairs.Add((at, dir));
            return true;
        }

        static int MergeH(GameObject host, List<(int y, int x0, int x1)> segs)
        {
            segs.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x0.CompareTo(b.x0));
            int n = 0;
            for (int i = 0; i < segs.Count;)
            {
                var (y, x0, x1) = segs[i]; int j = i + 1;
                while (j < segs.Count && segs[j].y == y && segs[j].x0 == x1) { x1 = segs[j].x1; j++; }
                Edge(host, new Vector2(x0, y), new Vector2(x1, y)); n++;
                i = j;
            }
            return n;
        }

        static int MergeV(GameObject host, List<(int x, int y0, int y1)> segs)
        {
            segs.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y0.CompareTo(b.y0));
            int n = 0;
            for (int i = 0; i < segs.Count;)
            {
                var (x, y0, y1) = segs[i]; int j = i + 1;
                while (j < segs.Count && segs[j].x == x && segs[j].y0 == y1) { y1 = segs[j].y1; j++; }
                Edge(host, new Vector2(x, y0), new Vector2(x, y1)); n++;
                i = j;
            }
            return n;
        }

        static void Edge(GameObject host, Vector2 a, Vector2 b)
        {
            var e = host.AddComponent<EdgeCollider2D>();
            e.points = new[] { a, b };
            e.edgeRadius = 0.05f;
        }

        // ---------------------------------------------------------------- the mountains (2026-12-07)
        /// <summary>A mountain: boulders bar the top of its stairs (break them to go on; they stay broken in this save),
        /// and on the summit a cairn with a banner guards a treasure that is opened once: gold, gear, two golden seeds and
        /// +5 max HP for good. The longer the climb, the more boulders.</summary>
        void MakeMountain(Vector2 at, int dir, Vector2 summit, Vector2 mid, int climb)
        {
            char region = _wi.RegionAt(summit);
            bool snow = region == 'e' || region == '5' || region == '6';
            var rock = Resources.Load<Sprite>(snow ? "South/Nature/rock_snow" : "South/Nature/rock_big");
            string key = $"summit_{Mathf.RoundToInt(summit.x)}_{Mathf.RoundToInt(summit.y)}";
            // the boulder on the stairs (where they meet the top)
            Vector2 top = dir switch
            {
                0 => new Vector2(at.x + 1f, at.y + 0.15f),
                1 => new Vector2(at.x + 1f, at.y - 1.2f),
                2 => new Vector2(at.x + 0.6f, at.y + 0.3f),
                _ => new Vector2(at.x - 0.6f, at.y + 0.3f),
            };
            Boulder(top, rock, key + "_b0", 4 + climb / 10);
            // a second one halfway up a long climb, in the way of the obvious path
            if (climb >= 14) Boulder(mid, rock, key + "_b1", 5 + climb / 8);

            var go = new GameObject("Summit");
            go.transform.SetParent(transform, false);
            go.transform.position = summit;
            // the cairn and its banner
            var cairn = new GameObject("Cairn");
            cairn.transform.SetParent(go.transform, false);
            cairn.transform.localPosition = new Vector3(-1.1f, 0.1f, 0);
            var csr = cairn.AddComponent<SpriteRenderer>();
            csr.sprite = SummitCairn(); csr.sortingOrder = Mathf.RoundToInt(-(summit.y + 0.1f) * 10);
            // the treasure
            var a = GameAssets.I;
            if (a != null && a.hellChest != null && a.hellChest.Length > 0)
            {
                var ch = new GameObject("SummitChest");
                ch.transform.SetParent(go.transform, false);
                var sr = ch.AddComponent<SpriteRenderer>();
                sr.sprite = a.hellChest[0]; sr.sortingOrder = Mathf.RoundToInt(-summit.y * 10);
                ch.transform.localScale = new Vector3(1.4f, 1.4f, 1);
                var bc = ch.AddComponent<BoxCollider2D>(); bc.size = new Vector2(0.85f, 0.55f); bc.offset = new Vector2(0, 0.3f);
                var chest = ch.AddComponent<Chest>();
                chest.frames = a.hellChest; chest.treasure = true; chest.promptHeight = 1.4f;
                chest.onceKey = key;
                string name = _wi.NameOf(region);
                chest.summitName = string.IsNullOrEmpty(name) ? "LA MONTAÑA" : name.ToUpperInvariant();
                LightGlow.Attach(ch.transform, new Vector2(0, 0.4f), 2.4f, new Color(1f, 0.85f, 0.45f), 0.8f, true);
            }
        }

        void Boulder(Vector2 at, Sprite rock, string key, int hits)
        {
            var go = new GameObject("MountainBoulder");
            go.transform.SetParent(transform, false);
            go.transform.position = at;
            go.transform.localScale = new Vector3(1.55f, 1.55f, 1);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = rock; sr.sortingOrder = Mathf.RoundToInt(-at.y * 10);
            var bc = go.AddComponent<BoxCollider2D>(); bc.size = new Vector2(1.35f, 0.75f); bc.offset = new Vector2(0, 0.35f);
            var b = go.AddComponent<Breakable>();
            b.hits = hits; b.onceKey = key; b.coinChance = 1f; b.potionChance = 0f; b.matDrop = "hierro"; b.matChance = 0.6f;
        }

        static Sprite _cairn;
        /// <summary>A pile of stones with a pole and a red pennant: someone climbed here before.</summary>
        static Sprite SummitCairn()
        {
            if (_cairn) return _cairn;
            const int W = 16, H = 30;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            var dark = new Color32(70, 64, 60, 255); var mid = new Color32(122, 114, 104, 255); var hi = new Color32(170, 160, 146, 255);
            var pole = new Color32(92, 62, 38, 255); var red = new Color32(186, 44, 40, 255); var redD = new Color32(120, 26, 30, 255);
            void Stone(int cx, int cy, int rx, int ry)
            {
                for (int y = cy - ry; y <= cy + ry; y++)
                    for (int x = cx - rx; x <= cx + rx; x++)
                    {
                        if (x < 0 || y < 0 || x >= W || y >= H) continue;
                        float d = (x - cx) * (x - cx) / (float)(rx * rx) + (y - cy) * (y - cy) / (float)(ry * ry);
                        if (d > 1f) continue;
                        px[y * W + x] = d > 0.7f ? dark : (y > cy && x < cx ? hi : mid);
                    }
            }
            for (int y = 8; y < 29; y++) px[y * W + 8] = pole;
            for (int y = 21; y < 28; y++) for (int x = 9; x < 9 + (28 - y); x++) if (x < W) px[y * W + x] = y == 21 || x == 9 + (27 - y) ? redD : red;
            Stone(8, 2, 6, 2); Stone(6, 5, 4, 2); Stone(10, 5, 3, 2); Stone(8, 8, 3, 2);
            tex.SetPixels32(px); tex.Apply();
            return _cairn = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0f), 16);
        }

        // ---------------------------------------------------------------- the stairs' picture
        static Sprite _stairsS, _stairsSnowS, _stairsSide, _stairsSnowSide;

        void MakeStairs(Vector2 at, int dir)
        {
            char region = _wi.RegionAt(at + new Vector2(1f, 0.5f));
            bool snow = region == 'e';
            bool side = dir >= 2;
            var sp = side ? (snow ? (_stairsSnowSide ??= Draw(true, true)) : (_stairsSide ??= Draw(true, false)))
                          : (snow ? (_stairsSnowS ??= Draw(false, true)) : (_stairsS ??= Draw(false, false)));
            var go = new GameObject("Stairs");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp; sr.sortingOrder = -88;
            // south stairs hang down over the cliff face below the edge; north ones go up behind; side ones lie along it
            switch (dir)
            {
                case 0: go.transform.position = new Vector3(at.x, at.y - 1.1f, 0); break;
                case 1: go.transform.position = new Vector3(at.x, at.y - 0.2f, 0); sr.flipY = true; break;
                case 2: go.transform.position = new Vector3(at.x - 1.1f, at.y, 0); break;
                default: go.transform.position = new Vector3(at.x - 0.1f, at.y, 0); sr.flipX = true; break;
            }
        }

        /// <summary>Stone steps, 2 cells wide and ~1.6 long, lighter treads and dark risers between two side walls.</summary>
        static Sprite Draw(bool side, bool snow)
        {
            int w = side ? 20 : StairW * Px, h = side ? StairW * Px : 26;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Stairs" };
            Color tread = snow ? new Color(0.78f, 0.82f, 0.9f) : new Color(0.72f, 0.66f, 0.58f);
            Color riser = snow ? new Color(0.42f, 0.47f, 0.58f) : new Color(0.4f, 0.35f, 0.3f);
            Color rail = snow ? new Color(0.32f, 0.36f, 0.46f) : new Color(0.3f, 0.26f, 0.22f);
            Color snowCap = new Color(0.93f, 0.95f, 1f);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int along = side ? x : y, across = side ? y : x, len = side ? w : h, wide = side ? h : w;
                    Color c;
                    if (across < 2 || across >= wide - 2) c = rail;
                    else
                    {
                        int k = along % 5;
                        c = k == 0 ? riser : k == 1 ? Color.Lerp(riser, tread, 0.5f) : tread;
                        if (snow && k == 4 && ((across * 7 + along * 3) % 5) < 3) c = snowCap;
                        float n = ((x * 73856093 ^ y * 19349663) & 15) / 15f * 0.05f - 0.025f;
                        c = new Color(c.r + n, c.g + n, c.b + n);
                    }
                    if (along == 0 || along == len - 1) c = Color.Lerp(c, Color.black, 0.25f);
                    px[y * w + x] = c;
                }
            tex.SetPixels32(px); tex.Apply(false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), Vector2.zero, Px);
        }

        Tilemap WorldCollision()
        {
            Tilemap col = null;
            foreach (var tm in FindObjectsByType<Tilemap>(FindObjectsInactive.Exclude))
                if (tm.gameObject.name == "Collision" && tm.GetComponent<TilemapCollider2D>() != null)
                {
                    var b = tm.cellBounds;
                    if (col == null || b.size.x * (long)b.size.y > col.cellBounds.size.x * (long)col.cellBounds.size.y) col = tm;
                }
            return col;
        }
    }
}
