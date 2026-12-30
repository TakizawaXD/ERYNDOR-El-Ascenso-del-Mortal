using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace WoodsGame
{
    /// <summary>THE SOUTHERN LANDS (2026-12-07): a second continent across the Southern Sea, below the old world, which is
    /// not touched. Its data comes from Tools/GameGen/south.py (Resources/South/south.txt): six biomes, six living towns,
    /// each with its own kind of buildings, four castles with a road to their gate, and six dungeons hidden in the wild
    /// (no road, a ring of rock with one narrow gap, a pack of guards and a champion). Two ferries join it to the old world.
    ///
    /// Coordinates: south row r is world row 480 + r, so world y = -1 - r. The rows are added to the world's terrain and
    /// regions when the map loads, so regions, spawns, footsteps and the map work as anywhere else. The painted ground
    /// (Resources/South/Ground, 512 px chunks), the scenery and the collision are streamed in 32-cell chunks around the
    /// camera, so the new lands cost nothing while you are in the old world. The insides of the dungeons and castles lie
    /// to the right of the new lands (x 740+), built when the hero first comes near (SouthDungeon).</summary>
    public class SouthLands : MonoBehaviour
    {
        public const int SW = 720, SH = 640, IX0 = 740, ChunkCells = 32;     // 640 rows since all the biomes came (2026-12-07)
        public static SouthLands Current { get; private set; }

        // ------------------------------------------------------------------ the data
        public class TownDef { public string id, name, style; public int x0, r0, x1, r1, cx, cy; }
        public class BuildDef { public string town, kind; public int x, r; }
        public class PlaceInfo { public string kind, id, theme, name; public char region; public int x, r; public RectInt inside; }
        public class GuardDef { public string place, type; public float x, r; public bool elite; }
        public class DockDef { public string id, name; public int oldX, oldRow, x, r; }

        static bool _loaded;
        static string[] _ter, _reg, _ent;
        public static readonly List<TownDef> Towns = new List<TownDef>();
        public static readonly List<BuildDef> Builds = new List<BuildDef>();
        public static readonly List<PlaceInfo> Places = new List<PlaceInfo>();
        public static readonly List<GuardDef> Guards = new List<GuardDef>();
        public static readonly List<DockDef> Docks = new List<DockDef>();
        public static readonly Dictionary<char, string> Names = new Dictionary<char, string>();

        /// <summary>World y of the middle of a south cell row.</summary>
        public static float Y(float r) => -0.5f - r;
        public static Vector2 World(float x, float r) => new Vector2(x + 0.5f, Y(r));
        public static bool InSouth(Vector2 p) => p.y < 0f && p.x < SW;
        public static bool IsSouthCastle(char r) => r == 'N' || r == 'O' || r == 'Q' || r == 'U';
        public static bool IsSouthRegion(char r) => "PYMRTSNOQUXZ1234567890!$%&@+^*><)[]{}".IndexOf(r) >= 0;

        /// <summary>The old region whose music and sounds a new biome borrows (2026-12-07); any other region: itself.</summary>
        public static char Kin(char r)
        {
            switch (r)
            {
                case '5': case '6': return 'e';            // fjords, glacier: the snows of Valgrimm
                case '7': case '&': return 'c';            // petrified forest, crystal plains: the still air of Aurelith
                case '8': case ')': return 'f';            // salt flats, dunes: the desert
                case '9': case '*': return 'a';            // cherry valley, savanna: open green land
                case '0': case '%': return 'b';            // autumn wood, fairy glade: the forest
                case '!': case '$': return 'h';            // haunted moor, corrupted land: the Forbidden Tower
                case '@': case '<': return 'j';            // sky ruins, archipelago: the Eternal Ruins by the sea
                case '+': return 'd';                       // mangrove: the swamp
                case '^': return 'c';                       // the delta: the lake
                case '[': return 'k'; case ']': return 'c'; case '{': return 'g'; case '}': return 'l';      // the sewers
                case '>': return 'g';                       // volcanic lands: Drakmor
            }
            return r;
        }

        public static bool Load()
        {
            if (_loaded) return _ter != null;
            _loaded = true;
            var ta = Resources.Load<TextAsset>("South/south");
            if (ta == null) return false;
            var L = ta.text.Replace("\r", "").Split('\n');
            int i = 0;
            string[] Block(string head)
            {
                int k = System.Array.IndexOf(L, head);
                var a = new string[SH];
                for (int j = 0; j < SH; j++) a[j] = L[k + 1 + j];
                return a;
            }
            _ter = Block("TERRAIN"); _reg = Block("REGIONS"); _ent = Block("ENTITIES");
            for (i = 0; i < L.Length; i++)
            {
                var l = L[i];
                if (l.Length < 6) continue;
                var p = l.Split(' ');
                switch (p[0])
                {
                    case "REGIONNAME": Names[p[1][0]] = l.Substring(13); break;
                    case "TOWN":
                        Towns.Add(new TownDef { id = p[1], x0 = int.Parse(p[2]), r0 = int.Parse(p[3]), x1 = int.Parse(p[4]), r1 = int.Parse(p[5]),
                            cx = int.Parse(p[6]), cy = int.Parse(p[7]), style = p[8], name = string.Join(" ", p, 9, p.Length - 9) });
                        break;
                    case "BUILD": Builds.Add(new BuildDef { town = p[1], kind = p[2], x = int.Parse(p[3]), r = int.Parse(p[4]) }); break;
                    case "PLACE":
                        Places.Add(new PlaceInfo { kind = p[1], id = p[2], region = p[3][0], x = int.Parse(p[4]), r = int.Parse(p[5]), theme = p[6],
                            name = string.Join(" ", p, 7, p.Length - 7) });
                        break;
                    case "GUARD":
                        Guards.Add(new GuardDef { place = p[1], type = p[2], x = float.Parse(p[3], System.Globalization.CultureInfo.InvariantCulture),
                            r = float.Parse(p[4], System.Globalization.CultureInfo.InvariantCulture), elite = p[5] == "1" });
                        break;
                    case "DOCK":
                        Docks.Add(new DockDef { id = p[1], oldX = int.Parse(p[2]), oldRow = int.Parse(p[3]), x = int.Parse(p[4]), r = int.Parse(p[5]),
                            name = string.Join(" ", p, 6, p.Length - 6) });
                        break;
                }
            }
            // the insides: five to a row, to the right of the new lands
            for (int k = 0; k < Places.Count; k++)
            {
                var pl = Places[k];
                var size = SouthDungeon.Size(pl.kind);
                pl.inside = new RectInt(IX0 + (k % 5) * 96, 20 + (k / 5) * 80, size.x, size.y);
            }
            SettleBuilds();
            return true;
        }

        /// <summary>Houses off the roads (2026-12-07): the fronts of the old world are wider than the huts the map was
        /// laid out for, and some stood on the street. Each building (biggest first) moves to the nearest spot where its
        /// base is on open ground: no road (_ p), no water or rock, not on another building, with free ground before its
        /// door. Runs once at load, so the editor's door anchors (HouseRooms) and the game agree.</summary>
        static void SettleBuilds()
        {
            var taken = new HashSet<Vector2Int>();
            int Half(BuildDef b)
            {
                if (!BuildSpecs.TryGetValue(b.kind, out var sp)) return -1;
                if (b.kind == "market" || b.kind == "market_b" || b.kind == "fountain" || b.kind == "well" || b.kind == "lamp" || b.kind == "cart"
                    || b.kind == "totem" || b.kind == "haystack" || b.kind == "netrack" || b.kind == "glowshroom") return -1;   // the plaza's pieces stay put
                float w = sp.colW;
                if (System.Array.IndexOf(Homes, b.kind) >= 0 || b.kind == "manor" || b.kind == "chapel" || b.kind == "guild") w = Mathf.Max(w, 4.8f);
                return w < 1.5f ? -1 : Mathf.CeilToInt(w / 2f);
            }
            bool Road(char c) => c == '_' || c == 'p' || c == '=' || c == '#';
            bool Fits(int x, int r, int half)
            {
                for (int dr = -3; dr <= 0; dr++)
                    for (int dx = -half; dx <= half; dx++)
                    {
                        int xx = x + dx, rr = r + dr;
                        if (xx < 0 || rr < 0 || xx >= SW || rr >= SH) return false;
                        char c = _ter[rr][xx];
                        if (Road(c) || WorldInfo.SolidTerrain.IndexOf(c) >= 0 || c == 's') return false;
                        if (taken.Contains(new Vector2Int(xx, rr))) return false;
                    }
                // the step before the door: walkable (a road there is fine: the door opens onto the street)
                char f = r + 1 < SH ? _ter[r + 1][x] : 'O';
                return WorldInfo.SolidTerrain.IndexOf(f) < 0 && !taken.Contains(new Vector2Int(x, r + 1));
            }
            void Take(int x, int r, int half)
            {
                for (int dr = -4; dr <= 1; dr++) for (int dx = -half - 1; dx <= half + 1; dx++) taken.Add(new Vector2Int(x + dx, r + dr));
            }
            var order = new List<BuildDef>(Builds);
            order.Sort((a, b) => Half(b).CompareTo(Half(a)));
            int moved = 0;
            foreach (var b in order)
            {
                int half = Half(b);
                if (half < 0) continue;
                if (Fits(b.x, b.r, half)) { Take(b.x, b.r, half); continue; }
                bool done = false;
                for (int d = 1; d <= 9 && !done; d++)
                    foreach (var (dx, dr) in new[] { (d, 0), (-d, 0), (0, -d), (0, d), (d, -d), (-d, -d), (d, d), (-d, d) })
                        if (Fits(b.x + dx, b.r + dr, half)) { b.x += dx; b.r += dr; done = true; moved++; break; }
                Take(b.x, b.r, half);
            }
            if (moved > 0) Debug.Log($"SouthLands: {moved} buildings moved off the roads");
        }

        public static char TerrainAt(int x, int r) => _ter != null && r >= 0 && r < SH && x >= 0 && x < SW ? _ter[r][x] : 'O';
        public static char TerrainRegion(int x, int r) => _reg != null && r >= 0 && r < SH && x >= 0 && x < SW ? _reg[r][x] : 'O';
        /// <summary>Changes one cell of the south (the land bridge, 2026-12-07); before the chunks there are made.</summary>
        public static void SetCell(int x, int r, char t, char g)
        {
            if (_ter == null || r < 0 || r >= SH || x < 0 || x >= SW) return;
            var a = _ter[r].ToCharArray(); a[x] = t; _ter[r] = new string(a);
            var b = _reg[r].ToCharArray(); b[x] = g; _reg[r] = new string(b);
        }
        /// <summary>A whole row at once (RealmLand), its scenery cleared where asked.</summary>
        public static void SetRow(int r, string t, string g, System.Predicate<int> clear)
        {
            if (_ter == null || r < 0 || r >= SH) return;
            _ter[r] = t.Length > SW ? t.Substring(0, SW) : t; _reg[r] = g.Length > SW ? g.Substring(0, SW) : g; var e = _ent[r].ToCharArray();
            for (int x = 0; x < e.Length; x++) if (e[x] != ' ' && clear(x)) e[x] = ' '; _ent[r] = new string(e);
        }
        /// <summary>Clears or changes the scenery mark of a cell (before its chunk is built): EgyptZone clears its ground.</summary>
        public static void SetEntity(int x, int r, char e)
        {
            if (_ent == null || r < 0 || r >= SH || x < 0 || x >= SW) return;
            var a = _ent[r].ToCharArray(); a[x] = e; _ent[r] = new string(a);
        }
        public static char EntityAt(int x, int r) => _ent != null && r >= 0 && r < SH && x >= 0 && x < SW ? _ent[r][x] : ' ';

        /// <summary>MapDB: the towns and the insides as places (in world rows).</summary>
        public static void AddPlaces(List<MapDB.PlaceDef> places, int worldH)
        {
            if (!Load()) return;
            foreach (var t in Towns)
                if (!places.Exists(p => p.id == "S_" + t.id))
                    places.Add(new MapDB.PlaceDef { id = "S_" + t.id, kind = "town", title = t.name, subtitle = "TIERRAS DEL SUR",
                        region = _reg[t.cy][t.cx], cells = new RectInt(t.x0, worldH + t.r0, t.x1 - t.x0, t.r1 - t.r0) });
            foreach (var p in Places)
                if (!places.Exists(q => q.id == p.id))
                    places.Add(new MapDB.PlaceDef { id = p.id, kind = "cave", title = p.name, subtitle = "TIERRAS DEL SUR", region = p.region,
                        cells = new RectInt(p.inside.x, worldH + p.inside.y, p.inside.width - 1, p.inside.height - 1) });
        }

        public static void AddNames(Dictionary<char, string> names)
        {
            if (!Load()) return;
            foreach (var kv in Names) names[kv.Key] = kv.Value;
        }

        // ------------------------------------------------------------------ joining the world
        WorldInfo _wi;
        int _base;                                     // world row of south row 0 (the world's height)

        public static void Apply(WorldInfo wi)
        {
            if (Current != null || wi.terrainRows == null || wi.regionRows == null || !Load()) return;
            int baseRow = wi.terrainRows.Length;
            if (baseRow != wi.height) return;          // already joined, or a map of another shape
            int width = IX0 + 5 * 96;
            var ter = new string[SH]; var reg = new string[SH];
            var t = new char[width]; var g = new char[width];
            for (int r = 0; r < SH; r++)
            {
                for (int x = 0; x < width; x++)
                {
                    t[x] = x < SW ? _ter[r][x] : 'k';
                    g[x] = x < SW ? _reg[r][x] : 'O';
                }
                foreach (var p in Places)
                {
                    if (r < p.inside.y || r >= p.inside.yMax) continue;
                    for (int x = p.inside.x; x < p.inside.xMax; x++)
                    {
                        char c = SouthDungeon.LayoutAt(p, x - p.inside.x, r - p.inside.y);
                        t[x] = c == '.' ? 'p' : c == '~' ? 's' : 'k';
                        g[x] = p.region;
                    }
                }
                ter[r] = new string(t); reg[r] = new string(g);
            }
            var nt = new string[baseRow + SH]; var nr = new string[baseRow + SH];
            System.Array.Copy(wi.terrainRows, nt, baseRow); System.Array.Copy(ter, 0, nt, baseRow, SH);
            System.Array.Copy(wi.regionRows, nr, wi.regionRows.Length); System.Array.Copy(reg, 0, nr, baseRow, SH);
            wi.terrainRows = nt; wi.regionRows = nr;
            wi.southRows = SH;
            foreach (var kv in Names) PoisonSwamp.AddName(wi, kv.Key, kv.Value);
            var full = Resources.Load<Sprite>("South/world_full_map");
            if (full == null) full = PlainFullMap(wi.mapSprite);                 // not painted yet: built from the terrain
            if (full != null) wi.mapSprite = full;
            var go = new GameObject("SouthLands");
            go.transform.SetParent(wi.transform, false);
            var s = go.AddComponent<SouthLands>();
            s._wi = wi; s._base = baseRow;
            Current = s;
            WaterFx.Apply();                                          // the sea of the south lives too
            foreach (var p in Places) SouthDungeon.Create(s.transform, p, wi);
            SouthFloods.Create(s.transform);                          // the floods of the delta
        }

        void OnDestroy() { if (Current == this) Current = null; }

        // ------------------------------------------------------------------ streaming
        // ------------------------------------------------------------------ plain pictures (before the painter has run)
        static Color32 CellColor(int x, int r)
        {
            char t = TerrainAt(x, r), g = TerrainRegion(x, r);
            Color c;
            switch (t)
            {
                case 'O': c = new Color(0.12f, 0.3f, 0.52f); break;
                case 'w': c = new Color(0.2f, 0.45f, 0.75f); break;
                case 's': case 'b': c = new Color(0.25f, 0.38f, 0.28f); break;
                case 'd': c = new Color(0.86f, 0.76f, 0.5f); break;
                case 'n': c = new Color(0.93f, 0.95f, 0.98f); break;
                case 'c': c = new Color(0.55f, 0.32f, 0.22f); break;
                case 'C': c = new Color(0.78f, 0.8f, 0.85f); break;
                case 'k': c = new Color(0.25f, 0.24f, 0.27f); break;
                case 'a': c = new Color(0.27f, 0.23f, 0.23f); break;
                case 'L': c = new Color(0.95f, 0.4f, 0.1f); break;
                case 'v': c = new Color(0.42f, 0.3f, 0.52f); break;
                case 'f': c = new Color(0.17f, 0.38f, 0.2f); break;
                case '_': case '=': c = new Color(0.62f, 0.54f, 0.4f); break;
                case 'p': c = new Color(0.6f, 0.58f, 0.56f); break;
                case 'F': c = new Color(0.72f, 0.6f, 0.3f); break;
                default: c = new Color(0.3f, 0.55f, 0.27f); break;
            }
            if (t == '.' || t == 'f' || t == 'h' || t == 'v')
                switch (g)
                {
                    case '9': c = Color.Lerp(c, new Color(0.9f, 0.65f, 0.78f), 0.35f); break;
                    case '0': c = Color.Lerp(c, new Color(0.8f, 0.45f, 0.15f), 0.45f); break;
                    case '!': c = Color.Lerp(c, new Color(0.25f, 0.27f, 0.33f), 0.5f); break;
                    case '$': c = Color.Lerp(c, new Color(0.3f, 0.12f, 0.38f), 0.5f); break;
                    case '%': c = Color.Lerp(c, new Color(0.3f, 0.78f, 0.7f), 0.3f); break;
                    case '&': c = Color.Lerp(c, new Color(0.55f, 0.65f, 0.9f), 0.35f); break;
                    case '@': c = Color.Lerp(c, new Color(0.82f, 0.8f, 0.72f), 0.3f); break;
                    case '*': case 'P': c = Color.Lerp(c, new Color(0.78f, 0.68f, 0.3f), 0.45f); break;
                    case '7': c = Color.Lerp(c, new Color(0.47f, 0.46f, 0.49f), 0.6f); break;
                    case '+': c = Color.Lerp(c, new Color(0.16f, 0.28f, 0.2f), 0.35f); break;
                }
            if (g == '8' && t == 'd') c = new Color(0.94f, 0.93f, 0.9f);
            float n = ((Hash(x, r) & 255) / 255f - 0.5f) * 0.06f;
            return new Color(Mathf.Clamp01(c.r + n), Mathf.Clamp01(c.g + n), Mathf.Clamp01(c.b + n), 1f);
        }

        static Sprite PlainGround(int x0, int r0)
        {
            const int n = ChunkCells;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) px[j * n + i] = CellColor(x0 + i, r0 + (n - 1 - j));
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 1f);
        }

        /// <summary>The old world's map on top and the south (one pixel per cell) below.</summary>
        static Sprite PlainFullMap(Sprite old)
        {
            if (old == null || !old.texture.isReadable) return null;
            int w = SW, oh = (int)old.rect.height, h = oh + SH;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            var src = old.texture.GetPixels32();
            int ow = old.texture.width;
            for (int y = 0; y < oh; y++) for (int x = 0; x < Mathf.Min(w, ow); x++) px[(y + SH) * w + x] = src[y * ow + x];
            for (int r = 0; r < SH; r++) for (int x = 0; x < w; x++) px[(SH - 1 - r) * w + x] = CellColor(x, r);
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f);
        }

        class Chunk { public GameObject root, col; public SpriteRenderer ground; public Sprite sprite; public bool plain; }
        readonly Dictionary<Vector2Int, Chunk> _chunks = new Dictionary<Vector2Int, Chunk>();
        Transform _grid;
        int _colLayer;
        TileBase _tile;
        float _nextStream;
        static readonly Dictionary<string, Sprite[]> _art = new Dictionary<string, Sprite[]>();

        public static Sprite[] Art(string path)
        {
            if (_art.TryGetValue(path, out var s)) return s;
            var all = Resources.LoadAll<Sprite>(path);
            if (all != null && all.Length > 1)
                System.Array.Sort(all, (a, b) => string.CompareOrdinal(a.name.PadLeft(40), b.name.PadLeft(40)));
            _art[path] = all;
            return all;
        }

        void Start()
        {
            _colLayer = 0;
            foreach (var tm in FindObjectsByType<Tilemap>(FindObjectsInactive.Exclude))
                if (tm.gameObject.name == "Collision") { _colLayer = tm.gameObject.layer; break; }
            var t = ScriptableObject.CreateInstance<Tile>(); t.colliderType = Tile.ColliderType.Grid; _tile = t;
            _grid = new GameObject("SouthGrid", typeof(Grid)).transform;
            _grid.SetParent(transform, false);
            BuildTowns();
            BuildDocks();
        }

        void Update()
        {
            if (Time.unscaledTime < _nextStream) return;
            _nextStream = Time.unscaledTime + 0.2f;
            var cam = Camera.main;
            if (cam == null) return;
            Vector2 c = cam.transform.position;
            float h = cam.orthographicSize + 14f, w = h * cam.aspect + 14f;
            // chunks in view (a margin around it); the far ones go
            var want = _want; want.Clear();
            if (c.y - h < 0f && c.x - w < SW)
            {
                int cx0 = Mathf.Max(0, Mathf.FloorToInt((c.x - w) / ChunkCells)), cx1 = Mathf.Min((SW - 1) / ChunkCells, Mathf.FloorToInt((c.x + w) / ChunkCells));
                int cy0 = Mathf.Max(0, Mathf.FloorToInt(-(c.y + h) / ChunkCells)), cy1 = Mathf.Min((SH - 1) / ChunkCells, Mathf.FloorToInt(-(c.y - h) / ChunkCells));
                for (int cy = cy0; cy <= cy1; cy++) for (int cx = cx0; cx <= cx1; cx++) want.Add(new Vector2Int(cx, cy));
            }
            int made = 0;
            foreach (var k in want)
                if (!_chunks.ContainsKey(k) && made < 2) { _chunks[k] = MakeChunk(k); made++; }
            if (made > 0) _nextStream = 0f;               // more to make: next frame
            List<Vector2Int> drop = null;
            foreach (var kv in _chunks)
            {
                if (want.Contains(kv.Key)) continue;
                Vector2 mid = new Vector2(kv.Key.x * ChunkCells + 16, -kv.Key.y * ChunkCells - 16);
                if (Mathf.Abs(mid.x - c.x) > w + 40 || Mathf.Abs(mid.y - c.y) > h + 40) (drop ??= new List<Vector2Int>()).Add(kv.Key);
            }
            if (drop != null) foreach (var k in drop) Unload(k);
        }

        readonly HashSet<Vector2Int> _want = new HashSet<Vector2Int>();
        void Unload(Vector2Int k)
        {
            var ch = _chunks[k];
            _chunks.Remove(k);
            if (ch.sprite != null) WorldPictures.RemoveGround(ch.sprite);
            if (ch.root) Destroy(ch.root);
            if (ch.col) Destroy(ch.col);
            if (ch.sprite != null) { if (ch.plain) { Destroy(ch.sprite.texture); Destroy(ch.sprite); } else Resources.UnloadAsset(ch.sprite.texture); }
        }

        Chunk MakeChunk(Vector2Int k)
        {
            var ch = new Chunk();
            ch.root = new GameObject($"south_{k.x}_{k.y}");
            ch.root.transform.SetParent(transform, false);
            int x0 = k.x * ChunkCells, r0 = k.y * ChunkCells, x1 = Mathf.Min(SW, x0 + ChunkCells), r1 = Mathf.Min(SH, r0 + ChunkCells);
            // the painted ground
            var sp = Resources.Load<Sprite>($"South/Ground/s_{k.x}_{k.y}");
            if (sp == null) { sp = PlainGround(x0, r0); ch.plain = true; }       // not painted yet: a plain one from the terrain
            if (sp != null)
            {
                var g = new GameObject("ground");
                g.transform.SetParent(ch.root.transform, false);
                var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = sp; sr.sortingOrder = -100; if (WaterFx.Ground != null) sr.sharedMaterial = WaterFx.Ground;
                Vector2 size = sp.bounds.size;
                Vector2 topLeft = new Vector2(x0, -r0);
                g.transform.position = topLeft + new Vector2(size.x / 2f, -size.y / 2f) - (Vector2)sp.bounds.center;
                ch.ground = sr; ch.sprite = sp;
                WorldPictures.AddGround(sp, new Rect(topLeft.x, topLeft.y - size.y, size.x, size.y));
            }
            // the collision: solid cells that touch open ground
            var tmGo = new GameObject("collision");
            tmGo.layer = _colLayer;
            tmGo.transform.SetParent(_grid, false);                 // a tilemap must stay under its grid
            ch.col = tmGo;
            var tm = tmGo.AddComponent<Tilemap>();
            var cells = new List<Vector3Int>();
            for (int r = r0; r < r1; r++)
                for (int x = x0; x < x1; x++)
                {
                    if (!Solid(x, r)) continue;
                    bool touches = false;
                    for (int dy = -1; dy <= 1 && !touches; dy++) for (int dx = -1; dx <= 1 && !touches; dx++) if (!Solid(x + dx, r + dy)) touches = true;
                    if (touches) cells.Add(new Vector3Int(x, -1 - r, 0));
                }
            if (cells.Count > 0)
            {
                var tiles = new TileBase[cells.Count];
                for (int i = 0; i < tiles.Length; i++) tiles[i] = _tile;
                tm.SetTiles(cells.ToArray(), tiles);
                var rb = tmGo.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Static;
                var tc = tmGo.AddComponent<TilemapCollider2D>(); tc.compositeOperation = Collider2D.CompositeOperation.Merge;
                tmGo.AddComponent<CompositeCollider2D>().geometryType = CompositeCollider2D.GeometryType.Polygons;
            }
            // the scenery
            var nature = new GameObject("nature").transform; nature.SetParent(ch.root.transform, false);
            for (int r = r0; r < r1; r++)
                for (int x = x0; x < x1; x++)
                {
                    char e = _ent[r][x];
                    if (e != ' ') Scenery(nature, e, x, r);
                    else Fill(nature, x, r);
                }
            return ch;
        }

        static bool Solid(int x, int r)
        {
            if (x < 0 || r < 0 || x >= SW || r >= SH) return true;
            return WorldInfo.SolidTerrain.IndexOf(_ter[r][x]) >= 0 && !WorldInfo.ShoreCell(TerrainAt, x, r);     // the shallows stay open
        }

        static uint Hash(int x, int y) { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); }

        // char -> (picture, frame, collider w, h, y, order)
        struct Spec { public string path; public int frame; public float w, h, y; public int order; public bool glow; }
        static Spec S(string p, float w = 0, float h = 0, float y = 0, int frame = 0, int order = 0, bool glow = false) =>
            new Spec { path = p, w = w, h = h, y = y, frame = frame, order = order, glow = glow };
        static readonly Dictionary<char, Spec[]> Specs = new Dictionary<char, Spec[]>
        {
            ['J'] = new[] { S("South/Art/jungle_tree", 0.9f, 0.45f, 0.25f), S("South/Art/jungle_tree_b", 0.8f, 0.45f, 0.25f) },
            ['j'] = new[] { S("South/Art/fern"), S("South/Art/fern_b") },
            ['Y'] = new[] { S("South/Nature/tree_palm", 0.4f, 0.3f, 0.15f) },
            ['T'] = new[] { S("South/Nature/tree_oak", 0.9f, 0.45f, 0.25f) },
            ['U'] = new[] { S("South/Nature/tree_oak_b", 0.9f, 0.45f, 0.25f) },
            ['t'] = new[] { S("South/Nature/tree_oak_small", 0.7f, 0.4f, 0.2f) },
            ['A'] = new[] { S("South/Nature/tree_autumn", 0.9f, 0.45f, 0.25f) },
            ['u'] = new[] { S("South/Nature/tree_corrupt_small", 0.7f, 0.4f, 0.2f) },
            ['i'] = new[] { S("South/Nature/tree_pine", 0.6f, 0.4f, 0.2f) },
            ['I'] = new[] { S("South/Nature/tree_pine_snow", 0.6f, 0.4f, 0.2f) },
            ['g'] = new[] { S("South/Nature/bushes_26x22", 1f, 0.45f, 0.25f, 0) },
            ['G'] = new[] { S("South/Nature/bushes_26x22", 1f, 0.45f, 0.25f, 1) },
            ['q'] = new[] { S("South/Nature/bushes_26x22", 1f, 0.45f, 0.25f, 2) },
            ['y'] = new[] { S("South/Nature/plants_16x16", 0, 0, 0, 0, -10) },
            ['z'] = new[] { S("South/Nature/plants_16x16", 0, 0, 0, 1, -10) },
            ['e'] = new[] { S("South/Nature/cattails", 0, 0, 0, 0, -5) },
            ['r'] = new[] { S("South/Nature/rock_small", 0.7f, 0.4f, 0.2f) },
            ['R'] = new[] { S("South/Nature/rock_big", 1.2f, 0.5f, 0.3f) },
            ['W'] = new[] { S("South/Nature/rock_snow", 1.2f, 0.5f, 0.3f) },
            ['4'] = new[] { S("South/Nature/mesa", 2.4f, 1.2f, 0.6f) },
            ['H'] = new[] { S("South/Art/giant_mushroom", 0.6f, 0.4f, 0.2f, 0, 0, true), S("South/Art/giant_mushroom_b", 0.6f, 0.4f, 0.2f, 0, 0, true),
                            S("South/Art/giant_mushroom_c", 0.5f, 0.4f, 0.2f) },
            ['h'] = new[] { S("South/Art/mushrooms"), S("South/Art/glowshroom", 0, 0, 0, 0, 0, true), S("South/Art/glowshroom_b") },
            ['b'] = new[] { S("South/Art/red_boulder", 1.2f, 0.5f, 0.3f), S("South/Art/red_boulder_b", 1.2f, 0.5f, 0.3f) },
            ['K'] = new[] { S("South/Art/cactus", 0.5f, 0.4f, 0.2f), S("South/Art/cactus_b", 0.5f, 0.4f, 0.2f) },
            ['o'] = new[] { S("South/Art/coral"), S("South/Art/coral_b"), S("South/Art/coral_c") },
            // the new biomes (2026-12-07, Tools/ArtGen2/biome_art.py)
            ['C'] = new[] { S("South/Art/cherry_tree", 0.9f, 0.45f, 0.25f), S("South/Art/cherry_tree_b", 0.9f, 0.45f, 0.25f) },
            ['c'] = new[] { S("South/Art/cherry_tree_b", 0.9f, 0.45f, 0.25f) },
            ['B'] = new[] { S("South/Art/bamboo", 1.4f, 0.5f, 0.25f), S("South/Art/bamboo_b", 1.4f, 0.5f, 0.25f) },
            ['a'] = new[] { S("South/Art/acacia", 0.7f, 0.4f, 0.2f) },
            ['l'] = new[] { S("South/Art/savanna_grass", 0, 0, 0, 0, -5) },
            ['p'] = new[] { S("South/Art/petrified_tree", 0.8f, 0.45f, 0.22f) },
            ['P'] = new[] { S("South/Art/petrified_tree_b", 0.8f, 0.45f, 0.22f) },
            ['x'] = new[] { S("South/Art/salt_crystal", 1.1f, 0.45f, 0.22f) },
            ['X'] = new[] { S("South/Art/salt_crystal_b", 1.1f, 0.45f, 0.22f) },
            ['Q'] = new[] { S("South/Art/crystal", 0.9f, 0.45f, 0.22f, 0, 0, true), S("South/Art/crystal_b", 0.8f, 0.4f, 0.2f, 0, 0, true) },
            ['D'] = new[] { S("South/Art/gravestone", 0.7f, 0.35f, 0.18f), S("South/Art/gravestone_b", 0.7f, 0.35f, 0.18f),
                            S("South/Art/dead_tree", 0.6f, 0.4f, 0.2f), S("South/Art/dead_tree_b", 0.6f, 0.4f, 0.2f) },
            ['k'] = new[] { S("South/Art/dead_tree_b", 0.6f, 0.4f, 0.2f) },
            ['V'] = new[] { S("South/Art/corrupt_crystal", 0.9f, 0.45f, 0.22f, 0, 0, true) },
            ['F'] = new[] { S("South/Art/fairy_flowers", 0, 0, 0, 0, -5, true) },
            ['f'] = new[] { S("South/Art/fairy_ring", 0, 0, 0, 0, -8, true) },
            ['L'] = new[] { S("South/Art/ruin_column", 0.8f, 0.4f, 0.2f), S("South/Art/ruin_column_b", 0.8f, 0.4f, 0.2f), S("South/Art/ruin_arch", 0.6f, 0.4f, 0.2f) },
            ['m'] = new[] { S("South/Art/mangrove", 1.0f, 0.4f, 0.2f) },
            ['N'] = new[] { S("South/Art/ice_spike", 0.9f, 0.4f, 0.2f) },
            ['O'] = new[] { S("South/Art/obsidian_spike", 1.0f, 0.45f, 0.22f) },
            ['v'] = new[] { S("South/Art/vent", 0, 0, 0, 0, -8, true) },
            ['s'] = new[] { S("South/Art/dune_grass", 0, 0, 0, 0, -5) },
            ['d'] = new[] { S("South/Art/driftwood", 1.2f, 0.3f, 0.15f) },
        };

        // ------------------------------------------------------------------ the old world's scenery over the south (2026-12-07)
        // The south had half the scenery of the old world (4 % of its land against 8 %). The empty ground now gets the
        // same pieces as the north, chosen by biome: stumps, logs, bushes, plants and grass tufts in the green lands, dead
        // and corrupt trees with gravestones on the moors, frost shrubs and snow drifts in the cold, rocks in the dry.
        static readonly Spec[] FillGreen =
        {
            S("South/Nature/tree_oak_small", 0.7f, 0.4f, 0.2f), S("South/Nature/tree_oak", 0.9f, 0.45f, 0.25f), S("South/Nature/stump", 0.7f, 0.35f, 0.2f),
            S("South/Nature/log", 1.6f, 0.45f, 0.25f), S("South/Nature/bushes_26x22", 1f, 0.45f, 0.25f, 0), S("South/Nature/bushes_26x22", 1f, 0.45f, 0.25f, 1),
            S("South/Nature/bushes_26x22", 1f, 0.45f, 0.25f, 2), S("South/Nature/rock_small", 0.7f, 0.4f, 0.2f),
        };
        static readonly Spec[] FillWood =
        {
            S("South/Nature/tree_oak", 0.9f, 0.45f, 0.25f), S("South/Nature/tree_oak_b", 0.9f, 0.45f, 0.25f), S("South/Nature/stump", 0.7f, 0.35f, 0.2f),
            S("South/Nature/log", 1.6f, 0.45f, 0.25f), S("South/Nature/bushes_26x22", 1f, 0.45f, 0.25f, 1), S("South/Nature/bushes_26x22", 1f, 0.45f, 0.25f, 2),
        };
        static readonly Spec[] FillAutumn =
        {
            S("South/Nature/tree_autumn", 0.9f, 0.45f, 0.25f), S("South/Nature/stump", 0.7f, 0.35f, 0.2f), S("South/Nature/log", 1.6f, 0.45f, 0.25f),
            S("South/Nature/bushes_26x22", 1f, 0.45f, 0.25f, 2),
        };
        static readonly Spec[] FillCold =
        {
            S("South/Nature/tree_pine_snow", 0.6f, 0.4f, 0.2f), S("South/Nature/rock_snow", 1.2f, 0.5f, 0.3f), S("South/Nature/frost_shrub"),
            S("South/Nature/ice_crystals"), S("South/Nature/snow_drift", 0, 0, 0, 0, -9),
        };
        static readonly Spec[] FillDry =
        {
            S("South/Nature/rock_small", 0.7f, 0.4f, 0.2f), S("South/Nature/rock_big", 1.2f, 0.5f, 0.3f), S("South/Nature/tree_dead", 0.7f, 0.4f, 0.2f),
        };
        static readonly Spec[] FillDark =
        {
            S("South/Nature/tree_dead", 0.7f, 0.4f, 0.2f), S("South/Nature/tree_corrupt", 0.9f, 0.45f, 0.25f), S("South/Nature/tree_corrupt_small", 0.7f, 0.4f, 0.2f),
            S("South/Nature/gravestones_16x16", 0.7f, 0.35f, 0.18f, 0), S("South/Nature/gravestones_16x16", 0.7f, 0.35f, 0.18f, 1),
            S("South/Nature/gravestones_16x16", 0.7f, 0.35f, 0.18f, 2), S("South/Nature/rock_small", 0.7f, 0.4f, 0.2f),
        };
        static readonly Spec[] FillSmall =
        {
            S("South/Nature/plants_16x16", 0, 0, 0, 0, -10), S("South/Nature/plants_16x16", 0, 0, 0, 1, -10), S("South/Nature/plants_16x16", 0, 0, 0, 3, -10),
            S("South/Nature/grass_tufts_16x16", 0, 0, 0, 0, -10), S("South/Nature/grass_tufts_16x16", 0, 0, 0, 1, -10), S("South/Nature/grass_tufts_16x16", 0, 0, 0, 2, -10),
            S("South/Nature/grass_tufts_16x16", 0, 0, 0, 3, -10), S("South/Nature/grass_tufts_16x16", 0, 0, 0, 4, -10), S("South/Nature/grass_tufts_16x16", 0, 0, 0, 5, -10),
        };

        // every land its own things (2026-12-07): the north's pieces mixed with the art that belongs only to that land
        static Spec J(string p, float w = 0, float h = 0, float y = 0, bool glow = false) => S("South/Art/" + p, w, h, y, 0, 0, glow);
        static readonly Dictionary<char, Spec[]> FillLand = new Dictionary<char, Spec[]>
        {
            ['Y'] = new[] { J("jungle_tree", 0.9f, 0.45f, 0.25f), J("jungle_tree_b", 0.8f, 0.45f, 0.25f), J("fern"), J("fern_b"), J("bamboo", 1.4f, 0.5f, 0.25f), S("South/Nature/log", 1.6f, 0.45f, 0.25f) },
            ['M'] = new[] { J("giant_mushroom", 0.6f, 0.4f, 0.2f, true), J("giant_mushroom_c", 0.5f, 0.4f, 0.2f), J("mushrooms"), J("glowshroom", 0, 0, 0, true), S("South/Nature/stump", 0.7f, 0.35f, 0.2f) },
            ['R'] = new[] { J("red_boulder", 1.2f, 0.5f, 0.3f), J("red_boulder_b", 1.2f, 0.5f, 0.3f), J("cactus", 0.5f, 0.4f, 0.2f), S("South/Nature/rock_small", 0.7f, 0.4f, 0.2f), S("South/Nature/tree_dead", 0.7f, 0.4f, 0.2f) },
            ['T'] = new[] { S("South/Nature/tree_pine", 0.6f, 0.4f, 0.2f), S("South/Nature/rock_big", 1.2f, 0.5f, 0.3f), S("South/Nature/rock_small", 0.7f, 0.4f, 0.2f), S("South/Nature/frost_shrub") },
            ['S'] = new[] { S("South/Nature/tree_palm", 0.4f, 0.3f, 0.15f), J("coral"), J("coral_b"), J("driftwood", 1.2f, 0.3f, 0.15f), J("dune_grass") },
            ['5'] = new[] { S("South/Nature/tree_pine_snow", 0.6f, 0.4f, 0.2f), S("South/Nature/rock_snow", 1.2f, 0.5f, 0.3f), J("ice_spike", 0.9f, 0.4f, 0.2f), S("South/Nature/frost_shrub") },
            ['6'] = new[] { J("ice_spike", 0.9f, 0.4f, 0.2f), S("South/Nature/ice_crystals"), S("South/Nature/snow_drift"), S("South/Nature/rock_snow", 1.2f, 0.5f, 0.3f) },
            ['7'] = new[] { J("petrified_tree", 0.8f, 0.45f, 0.22f), J("petrified_tree_b", 0.8f, 0.45f, 0.22f), S("South/Nature/rock_big", 1.2f, 0.5f, 0.3f), S("South/Nature/rock_small", 0.7f, 0.4f, 0.2f) },
            ['8'] = new[] { J("salt_crystal", 1.1f, 0.45f, 0.22f), J("salt_crystal_b", 1.1f, 0.45f, 0.22f), S("South/Nature/rock_small", 0.7f, 0.4f, 0.2f) },
            ['9'] = new[] { J("cherry_tree", 0.9f, 0.45f, 0.25f), J("cherry_tree_b", 0.9f, 0.45f, 0.25f), J("fairy_flowers", 0, 0, 0, true), S("South/Nature/bushes_26x22", 1f, 0.45f, 0.25f, 2), S("South/Nature/stump", 0.7f, 0.35f, 0.2f) },
            ['0'] = new[] { S("South/Nature/tree_autumn", 0.9f, 0.45f, 0.25f), S("South/Nature/tree_autumn", 0.9f, 0.45f, 0.25f), S("South/Nature/stump", 0.7f, 0.35f, 0.2f), S("South/Nature/log", 1.6f, 0.45f, 0.25f), J("mushrooms") },
            ['!'] = new[] { J("gravestone", 0.7f, 0.35f, 0.18f), J("gravestone_b", 0.7f, 0.35f, 0.18f), J("dead_tree", 0.6f, 0.4f, 0.2f), S("South/Nature/tree_dead", 0.7f, 0.4f, 0.2f), S("South/Nature/gravestones_16x16", 0.7f, 0.35f, 0.18f, 1) },
            ['$'] = new[] { J("corrupt_crystal", 0.9f, 0.45f, 0.22f, true), S("South/Nature/tree_corrupt", 0.9f, 0.45f, 0.25f), S("South/Nature/tree_corrupt_small", 0.7f, 0.4f, 0.2f), J("dead_tree_b", 0.6f, 0.4f, 0.2f) },
            ['%'] = new[] { J("fairy_flowers", 0, 0, 0, true), J("fairy_ring", 0, 0, 0, true), J("glowshroom_b"), S("South/Nature/tree_oak_b", 0.9f, 0.45f, 0.25f), S("South/Nature/bushes_26x22", 1f, 0.45f, 0.25f, 1) },
            ['&'] = new[] { J("crystal", 0.9f, 0.45f, 0.22f, true), J("crystal_b", 0.8f, 0.4f, 0.2f, true), S("South/Nature/rock_small", 0.7f, 0.4f, 0.2f) },
            ['@'] = new[] { J("ruin_column", 0.8f, 0.4f, 0.2f), J("ruin_column_b", 0.8f, 0.4f, 0.2f), J("ruin_arch", 0.6f, 0.4f, 0.2f), S("South/Nature/rock_small", 0.7f, 0.4f, 0.2f) },
            ['+'] = new[] { J("mangrove", 1.0f, 0.4f, 0.2f), S("South/Nature/cattails"), S("South/Nature/bushes_26x22", 1f, 0.45f, 0.25f, 1), S("South/Nature/log", 1.6f, 0.45f, 0.25f) },
            ['^'] = new[] { S("South/Nature/cattails"), S("South/Nature/bushes_26x22", 1f, 0.45f, 0.25f, 0), S("South/Nature/tree_oak_small", 0.7f, 0.4f, 0.2f), S("South/Nature/stump", 0.7f, 0.35f, 0.2f) },
            ['*'] = new[] { J("acacia", 0.7f, 0.4f, 0.2f), J("acacia", 0.7f, 0.4f, 0.2f), J("savanna_grass"), S("South/Nature/rock_small", 0.7f, 0.4f, 0.2f), S("South/Nature/tree_dead", 0.7f, 0.4f, 0.2f) },
            ['>'] = new[] { J("obsidian_spike", 1.0f, 0.45f, 0.22f), J("vent", 0, 0, 0, true), S("South/Nature/rock_big", 1.2f, 0.5f, 0.3f), S("South/Nature/tree_dead", 0.7f, 0.4f, 0.2f) },
            ['<'] = new[] { S("South/Nature/tree_palm", 0.4f, 0.3f, 0.15f), J("driftwood", 1.2f, 0.3f, 0.15f), J("dune_grass"), S("South/Nature/bushes_26x22", 1f, 0.45f, 0.25f, 0) },
            [')'] = new[] { J("dune_grass"), J("cactus_b", 0.5f, 0.4f, 0.2f), S("South/Nature/tree_palm", 0.4f, 0.3f, 0.15f), S("South/Nature/rock_small", 0.7f, 0.4f, 0.2f) },
            ['P'] = new[] { S("South/Nature/tree_oak_small", 0.7f, 0.4f, 0.2f), S("South/Nature/tree_oak", 0.9f, 0.45f, 0.25f), S("South/Nature/bushes_26x22", 1f, 0.45f, 0.25f, 0), S("South/Nature/stump", 0.7f, 0.35f, 0.2f), J("savanna_grass"), S("South/Nature/log", 1.6f, 0.45f, 0.25f) },
        };
        static readonly Spec[] SmallSnow = { S("South/Nature/snow_drift", 0, 0, 0, 0, -9), S("South/Nature/ice_crystals") };
        static readonly Spec[] SmallDry = { J("dune_grass"), S("South/Nature/plants_16x16", 0, 0, 0, 3, -10) };
        static readonly Spec[] SmallFlowers = { J("fairy_flowers", 0, 0, 0, true), S("South/Nature/plants_16x16", 0, 0, 0, 0, -10), S("South/Nature/plants_16x16", 0, 0, 0, 1, -10),
                                                S("South/Nature/grass_tufts_16x16", 0, 0, 0, 2, -10) };

        // the swamp (2026-12-07): mangroves and dead trees standing in the water, logs, reeds, and lily pads all over
        static readonly Spec[] SwampBig = { J("mangrove", 1.0f, 0.4f, 0.2f), J("mangrove", 1.0f, 0.4f, 0.2f), S("South/Nature/tree_dead", 0.7f, 0.4f, 0.2f),
                                            S("South/Nature/log", 1.6f, 0.45f, 0.25f), S("South/Nature/cattails"), S("South/Nature/bushes_26x22", 1f, 0.45f, 0.25f, 1) };
        static readonly Spec[] SwampSmall = { S("South/Nature/lilypads_16x16", 0, 0, 0, 0, -10), S("South/Nature/lilypads_16x16", 0, 0, 0, 0, -10),
                                              S("South/Nature/lilypads_16x16", 0, 0, 0, 0, -10), S("South/Nature/cattails"), S("South/Nature/cattails"),
                                              S("South/Nature/grass_tufts_16x16", 0, 0, 0, 0, -10) };

        static Spec[] FillFor(char region, char terrain)
        {
            if (terrain == 's') return SwampBig;
            if (FillLand.TryGetValue(region, out var own)) return own;
            if (terrain == 'n') return FillCold;
            if (terrain == 'd' || terrain == 'a') return FillDry;
            if (terrain == 'f') return FillWood;
            return FillGreen;
        }

        static readonly Spec[] SmallWet = { S("South/Nature/cattails"), S("South/Nature/grass_tufts_16x16", 0, 0, 0, 0, -10), S("South/Nature/plants_16x16", 0, 0, 0, 0, -10) };
        static readonly Spec[] SmallDark = { S("South/Nature/grass_tufts_16x16", 0, 0, 0, 0, -10), S("South/Nature/plants_16x16", 0, 0, 0, 0, -10), J("mushrooms") };
        static readonly Spec[] SmallMush = { J("mushrooms"), J("glowshroom_b"), S("South/Nature/grass_tufts_16x16", 0, 0, 0, 0, -10) };
        static readonly Spec[] SmallJungle = { J("fern"), J("fern_b"), S("South/Nature/grass_tufts_16x16", 0, 0, 0, 0, -10), S("South/Nature/plants_16x16", 0, 0, 0, 0, -10) };

        static Spec[] SmallFor(char region, char terrain)
        {
            if (terrain == 's') return SwampSmall;
            if (region == '+') return SmallWet;
            if (region == '!' || region == '$') return SmallDark;
            if (region == 'M') return SmallMush;
            if (region == 'Y') return SmallJungle;
            if (terrain == 'n' || region == '5' || region == '6') return SmallSnow;
            if (terrain == 'd' || terrain == 'a' || region == '8' || region == ')' || region == 'R' || region == '>') return SmallDry;
            if (region == '9' || region == '%') return SmallFlowers;
            return FillSmall;
        }

        static bool Open(int x, int r) => x >= 0 && r >= 0 && x < SW && r < SH && ".fhdnavs".IndexOf(_ter[r][x]) >= 0;

        static bool NearBuilt(int x, int r)
        {
            foreach (var t in Towns) if (x >= t.x0 - 3 && x <= t.x1 + 3 && r >= t.r0 - 3 && r <= t.r1 + 3) return true;
            foreach (var p in Places) if (Mathf.Abs(x - p.x) < 12 && Mathf.Abs(r - p.r) < 12) return true;
            foreach (var d in Docks) if (Mathf.Abs(x - d.x) < 6 && Mathf.Abs(r - d.r) < 6) return true;
            return false;
        }

        void Fill(Transform parent, int x, int r)
        {
            if (!Open(x, r) || Trails.On(World(x, r))) return;
            uint h = Hash(x * 3 + 17, r * 5 + 3);
            int roll = (int)(h % 1000);
            // 2026-12-07: much more life on the ground: big pieces 5.5%, undergrowth (tufts, plants, flowers) 13%
            bool swamp = _ter[r][x] == 's';
            float veg = GfxSettings.VegetationMul;                  // Opciones > Gráficos: vegetation density
            int bigCut = Mathf.RoundToInt((swamp ? 40 : 55) * Mathf.Min(1f, veg)), smallCut = bigCut + Mathf.RoundToInt((swamp ? 260 : 130) * veg);
            bool own = !swamp && BiomeLife.Is(_reg[r][x]); int rank = own ? BiomeLife.Rank(roll, veg) : -1;      // the mushroom forest and the crystal plains grow their own
            bool big = own ? rank == 2 : roll < bigCut, small = own ? rank >= 0 && !big : !big && roll < smallCut;
            if (!big && !small) return;
            if (big)
            {
                // room around it: no other scenery next to it, and open ground two cells round (it blocks)
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        if (!Open(x + dx, r + dy)) return;
                        if ((dx != 0 || dy != 0) && Mathf.Abs(dx) <= 1 && Mathf.Abs(dy) <= 1 && EntityAt(x + dx, r + dy) != ' ') return;
                    }
            }
            else if (EntityAt(x, r) != ' ') return;               // undergrowth grows in clumps, right next to anything
            if (RealmLand.Bare(x, r + 480)) return;              // the country of the kingdoms grows its own
            if (NearBuilt(x, r) && (big || roll % 3 != 0)) return;  // a few tufts even by the towns
            if (own) { BiomeLife.Grow(parent, _reg[r][x], rank, x, r, h); return; }
            char t = _ter[r][x];
            var opts = big ? FillFor(_reg[r][x], t) : SmallFor(_reg[r][x], t);
            var s = opts[(h >> 10) % (uint)opts.Length];
            var go = Place(parent, s, x, r, h, "fill");
            if (go != null) Vary(go, s, _reg[r][x], h, big);
        }

        /// <summary>Every plant its own (2026-12-07): a little bigger or smaller, a shade of its land's colour (the
        /// autumn trees go from gold to red, the cherries from white to deep pink, the golden plains are warm), and the
        /// sheets of plants and tufts pick any of their pictures.</summary>
        void Vary(GameObject go, Spec s, char region, uint h, bool big)
        {
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) return;
            string p = s.path;
            bool plant = p.Contains("tree") || p.Contains("bush") || p.Contains("plant") || p.Contains("grass") || p.Contains("fern") || p.Contains("flower")
                      || p.Contains("mushroom") || p.Contains("shroom") || p.Contains("cattail") || p.Contains("lily") || p.Contains("acacia") || p.Contains("bamboo") || p.Contains("mangrove") || p.Contains("cactus") || p.Contains("shrub");
            if (s.frame == 0 && (p.EndsWith("_16x16") || p.EndsWith("_26x22")))
            {
                var fr = Art(p);
                if (fr != null && fr.Length > 1) sr.sprite = fr[(h >> 22) % (uint)fr.Length];
            }
            float sc = big ? 0.86f + ((h >> 5) % 8) * 0.04f : 0.8f + ((h >> 5) % 6) * 0.08f;
            go.transform.localScale = new Vector3(sc, sc, 1);
            if (!plant) return;
            float v = ((h >> 25) % 9) / 8f;                                  // 0..1, the shade of this one
            Color c = region switch
            {
                '0' => Color.Lerp(new Color(1f, 0.92f, 0.6f), new Color(1f, 0.62f, 0.5f), v),          // autumn: gold to red
                '9' => Color.Lerp(new Color(1f, 0.95f, 0.97f), new Color(1f, 0.72f, 0.85f), v),        // cherries: white to pink
                'P' => Color.Lerp(new Color(1f, 0.97f, 0.72f), new Color(0.95f, 1f, 0.85f), v),        // the golden plains: warm
                '*' => Color.Lerp(new Color(1f, 0.93f, 0.7f), new Color(0.92f, 0.95f, 0.75f), v),      // savanna: straw
                '%' => Color.Lerp(new Color(0.85f, 1f, 1f), new Color(1f, 0.88f, 1f), v),              // the fairy glade: cool and pink
                'M' => Color.Lerp(new Color(0.9f, 0.9f, 1f), new Color(1f, 0.85f, 0.95f), v),          // mushrooms
                '$' or '!' => Color.Lerp(new Color(0.85f, 0.8f, 0.9f), new Color(0.75f, 0.8f, 0.75f), v), // the dead lands: grey
                '5' or '6' => Color.Lerp(new Color(0.92f, 0.96f, 1f), Color.white, v),                  // the cold
                'Y' or '+' => Color.Lerp(new Color(0.85f, 1f, 0.85f), new Color(1f, 1f, 0.9f), v),      // jungle and mangrove: lush
                _ => Color.Lerp(new Color(0.9f, 1f, 0.88f), new Color(1f, 0.98f, 0.88f), v),           // the rest: greener or warmer
            };
            float bright = 0.92f + ((h >> 28) % 5) * 0.03f;
            sr.color = new Color(c.r * bright, c.g * bright, c.b * bright, 1f);
        }

        void Scenery(Transform parent, char e, int x, int r)
        {
            if (!Specs.TryGetValue(e, out var opts)) return;
            uint h = Hash(x, r); if ((e == 'H' || e == 'h' || e == 'Q') && BiomeLife.Is(_reg[r][x])) { BiomeLife.Grow(parent, _reg[r][x], e == 'h' || h % 5 < 2 ? 1 : 2, x, r, h); return; }
            var s = opts[h % (uint)opts.Length];
            Place(parent, s, x, r, h, e.ToString());
        }

        GameObject Place(Transform parent, Spec s, int x, int r, uint h, string name)
        {
            var fr = Art(s.path);
            if (fr == null || fr.Length == 0) return null;
            var sprite = fr[Mathf.Min(s.frame, fr.Length - 1)];
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector2(x + 0.5f + ((h >> 8) % 7 - 3) * 0.05f, -1 - r + ((h >> 12) % 5) * 0.04f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite; sr.sortingOrder = s.order; sr.spriteSortPoint = SpriteSortPoint.Pivot;
            sr.flipX = ((h >> 16) & 1) == 1 && s.w < 2f;
            if (s.w > 0) { var bc = go.AddComponent<BoxCollider2D>(); bc.size = new Vector2(s.w, s.h); bc.offset = new Vector2(0, s.y); }
            if (s.glow && (h >> 20) % 3 == 0)
                LightGlow.Attach(go.transform, new Vector2(0, 1.6f), 2.2f, (h & 1) == 0 ? new Color(0.45f, 0.75f, 1f) : new Color(1f, 0.5f, 0.7f), 0.5f);
            return go;
        }

        // ------------------------------------------------------------------ the towns
        struct BuildSpec { public string art; public float colW, colH; public string service; }
        static BuildSpec B(string a, float w, float h = 1.2f, string service = null) => new BuildSpec { art = a, colW = w, colH = h, service = service };
        static readonly Dictionary<string, BuildSpec> BuildSpecs = new Dictionary<string, BuildSpec>
        {
            // the houses of the old world (2026-12-07): the same cabins, and fronts that say what they are (Tools/ArtGen2/house_kinds.py)
            ["manor"] = B("@Structures/house_royal", 5.0f, 1.6f), ["townhouse"] = B("@Structures/house_red", 4.0f, 1.3f),
            ["townhouse_b"] = B("@Structures/house_blue", 4.0f, 1.3f), ["inn"] = B("@Structures/house_inn", 5.0f, 1.4f),
            ["library"] = B("@Structures/house_library", 4.4f, 1.4f),
            ["tower"] = B("@Structures/watchtower", 1.8f), ["chapel"] = B("@Structures/house_chapel", 3.8f, 1.6f),
            ["guild"] = B("@Structures/house_smithy", 4.6f, 1.4f, "smith"),
            ["market"] = B("market", 2.4f, 0.8f, "shop"), ["market_b"] = B("market_b", 2.4f, 0.8f, "shop"), ["fountain"] = B("fountain", 2.2f, 0.9f),
            ["farmhouse"] = B("@Structures/house_thatch", 4.0f, 1.3f), ["farmhouse_b"] = B("@Structures/house_red", 4.0f, 1.3f), ["barn"] = B("barn", 4.4f, 1.6f),
            ["silo"] = B("silo", 1.4f), ["haystack"] = B("haystack", 1.4f, 0.7f), ["windmill"] = B("@Structures/windmill", 2.4f, 1.0f),
            ["treehouse"] = B("treehouse", 1.8f, 1.0f), ["treehouse_b"] = B("treehouse_b", 1.8f, 1.0f), ["hut"] = B("hut", 2.4f, 0.9f, "shop"), ["totem"] = B("totem", 0.7f, 0.5f),
            ["mushhouse"] = B("mushhouse", 2.6f), ["mushhouse_b"] = B("mushhouse_b", 2.4f), ["mushtower"] = B("mushtower", 1.6f, 1.0f, "shop"),
            ["glowshroom"] = B("glowshroom", 0f), ["adobe"] = B("adobe", 3.4f), ["adobe_b"] = B("adobe_b", 3.8f, 1.4f, "shop"),
            ["minehead"] = B("minehead", 3.0f, 1.2f, "smith"), ["cart"] = B("cart", 1.2f, 0.6f),
            ["stilt"] = B("stilt", 3.4f, 1.0f), ["stilt_b"] = B("stilt_b", 3.4f, 1.0f, "shop"), ["shellhouse"] = B("shellhouse", 3.2f),
            ["lighthouse"] = B("@Structures/lighthouse", 1.6f, 0.9f), ["netrack"] = B("netrack", 2.2f, 0.6f),
            ["lamp"] = B("lamp", 0.4f, 0.3f), ["well"] = B("@Props/well", 1.2f, 0.6f),
        };

        // ------------------------------------------------------------------ houses you can enter (2026-12-07)
        /// <summary>A house of the south with a room inside. The rooms are built by the editor with the old world's
        /// (GameBuilder.BuildSouthInteriors, out past the east edge) and their doors stand where these houses are drawn.</summary>
        public class HouseRoom { public string town, kind, room, front; public int x, r; public Vector2 Foot => new Vector2(x + 0.5f, -1 - r); }

        static readonly string[] Homes = { "townhouse", "townhouse_b", "farmhouse", "farmhouse_b" };
        static readonly string[] Huts = { "adobe", "shellhouse", "mushhouse", "mushhouse_b", "treehouse", "treehouse_b", "stilt" };
        static readonly string[] Tall = { "house_tall_red", "house_tall_blue", "house_tall_thatch", "house_tall_slate" };

        /// <summary>Which buildings have a room, which room, and the front they get: the town's first home is its inn;
        /// the other homes are big two-floor houses; the chapel, the guild and the manor show what they are; the huts of
        /// each land (adobe, shells, mushrooms, trees, stilts) keep their own look and get a cabin inside.</summary>
        public static List<HouseRoom> HouseRooms()
        {
            var list = new List<HouseRoom>();
            if (!Load()) return list;
            var innDone = new HashSet<string>();
            // a town with no plain homes gets its inn in its first hut
            var hasHome = new HashSet<string>();
            foreach (var b in Builds) if (System.Array.IndexOf(Homes, b.kind) >= 0) hasHome.Add(b.town);
            foreach (var b in Builds)
            {
                string room = null, front = null;
                bool home = System.Array.IndexOf(Homes, b.kind) >= 0, hut = System.Array.IndexOf(Huts, b.kind) >= 0;
                if (b.kind == "chapel") { room = "capilla"; front = "house_chapel"; }
                else if (b.kind == "guild") { room = "herreria"; front = "house_smithy"; }
                else if (b.kind == "manor") { room = "cuartel"; front = "house_royal"; }
                else if (home || hut)
                {
                    bool inn = !innDone.Contains(b.town) && (home || !hasHome.Contains(b.town));
                    if (inn) { innDone.Add(b.town); room = "posada"; front = home ? "house_inn" : null; }
                    else if (home) { room = "casa"; front = Tall[(int)(Hash(b.x, b.r) % (uint)Tall.Length)]; }
                    else room = "cabana";
                }
                if (room != null) list.Add(new HouseRoom { town = b.town, kind = b.kind, room = room, front = front, x = b.x, r = b.r });
            }
            return list;
        }

        readonly List<(Vector2 door, TownDef town)> _doors = new List<(Vector2, TownDef)>();

        void BuildTowns()
        {
            var root = new GameObject("SouthTowns").transform;
            root.SetParent(transform, false);
            var rooms = HouseRooms();
            Campfire fireSrc = null;
            foreach (var cf in FindObjectsByType<Campfire>(FindObjectsInactive.Include)) { fireSrc = cf; break; }
            foreach (var b in Builds)
            {
                var town = Towns.Find(t => t.id == b.town);
                Vector2 foot = new Vector2(b.x + 0.5f, -1 - b.r);
                if (b.kind == "campfire")
                {
                    if (fireSrc == null) continue;
                    bool was = fireSrc.gameObject.activeSelf;
                    fireSrc.gameObject.SetActive(false);
                    var f = Instantiate(fireSrc.gameObject, foot, Quaternion.identity, root);
                    fireSrc.gameObject.SetActive(was);
                    f.name = "Hoguera_" + b.town;
                    var c = f.GetComponent<Campfire>(); if (c) c.campName = "HOGUERA DE " + town?.name;
                    f.SetActive(true);
                    continue;
                }
                if (b.kind == "sign")
                {
                    var props = Art("South/Props/props_16x16");
                    var s = Put(root, props != null && props.Length > 2 ? props[2] : null, foot, new Vector2(0.7f, 0.35f), 0.2f);
                    if (s) s.AddComponent<Sign>().text = SouthFolk.SignText(b.town, town?.name);
                    continue;
                }
                if (!BuildSpecs.TryGetValue(b.kind, out var spec)) continue;
                var hr = rooms.Find(q => q.x == b.x && q.r == b.r);
                if (hr != null && hr.front != null)                     // a front that says what is inside (and bigger homes)
                    spec = new BuildSpec { art = "@Structures/" + hr.front, colW = hr.front == "house_chapel" ? 3.8f : hr.front == "house_royal" ? 5.0f : 4.6f,
                                           colH = 1.4f, service = spec.service };
                string path = spec.art.StartsWith("@") ? "South/" + spec.art.Substring(1) : "South/Art/" + spec.art;
                var fr = Art(path);
                if (fr == null || fr.Length == 0) continue;
                var go = Put(root, fr[0], foot, spec.colW > 0 ? new Vector2(spec.colW, spec.colH) : default, spec.colH * 0.5f);
                if (go == null) continue;
                go.name = b.kind + "_" + b.town;
                if (fr.Length > 1) go.AddComponent<FrameLoop>().Init(fr, 8f);
                if (b.kind.StartsWith("glowshroom") || b.kind.StartsWith("mush"))
                    LightGlow.Attach(go.transform, new Vector2(0, 2.4f), 3f, new Color(0.45f, 0.75f, 1f), 0.6f);
                if (b.kind == "chapel") go.AddComponent<ChurchBell>();                     // noon bells (2026-12-07)
                if (b.kind == "fountain") go.AddComponent<Fountain>();                    // drink, wash, a coin for luck
                if (b.kind == "lamp") LightGlow.Attach(go.transform, new Vector2(0, 2f), 3f, new Color(1f, 0.85f, 0.5f), 0.7f);
                if (spec.service == "shop" || spec.service == "smith")
                {
                    // a house you can enter keeps its counter outside, by the forge shed, away from the door
                    var host = go;
                    if (hr != null) { host = new GameObject("counter"); host.transform.SetParent(go.transform, false); host.transform.localPosition = new Vector3(2.2f, -0.2f, 0); }
                    var st = host.AddComponent<ShopStall>(); st.smith = spec.service == "smith"; st.promptHeight = 2.4f;
                }
                if (spec.colW >= 2.4f && spec.service == null) _doors.Add((foot + new Vector2(0, -0.8f), town));
            }
            // the people of each town
            var bodies = new List<Villager>(FindObjectsByType<Villager>(FindObjectsInactive.Include));
            bodies.RemoveAll(v => v == null || v.Def == null || v.Def.nightOwl);
            if (bodies.Count == 0) return;
            int n = 0;
            foreach (var t in Towns)
                foreach (var def in SouthFolk.Of(t.id))
                {
                    var src = bodies[(n++ * 7) % bodies.Count];
                    SpawnVillager(root, src, def, t);
                }
        }

        void SpawnVillager(Transform root, Villager src, NpcDef def, TownDef t)
        {
            var doors = _doors.FindAll(d => d.town == t);
            Vector2 plaza = new Vector2(t.cx + 0.5f, -1 - t.cy);
            Vector2 home = doors.Count > 0 ? doors[Mathf.Abs(def.id.GetHashCode()) % doors.Count].door : plaza + Vector2.down * 4f;
            bool was = src.gameObject.activeSelf;
            src.gameObject.SetActive(false);
            var go = Instantiate(src.gameObject, home, Quaternion.identity, root);
            src.gameObject.SetActive(was);
            go.name = "NPC_" + def.id;
            var v = go.GetComponent<Villager>();
            v.npcId = def.id;
            var rng = new System.Random(def.id.GetHashCode());
            Vector2 R(float rad) => plaza + new Vector2((float)(rng.NextDouble() * 2 - 1) * rad, (float)(rng.NextDouble() * 2 - 1) * rad * 0.6f);
            v.work = new[] { R(9f), R(9f), home + Vector2.down * 1.5f };
            v.workFace = new[] { Vector2.down, Vector2.down, Vector2.down };
            v.social = new[] { R(3.5f), R(3.5f) };
            v.socialFace = new[] { Vector2.left, Vector2.right };
            v.sleepSpot = home; v.sleepFace = Vector2.up;
            go.AddComponent<VillagerHome>();
            go.SetActive(true);
        }

        static GameObject Put(Transform root, Sprite s, Vector2 foot, Vector2 col, float colY)
        {
            if (s == null) return null;
            var go = new GameObject(s.name);
            go.transform.SetParent(root, false);
            go.transform.position = foot;
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = s; sr.spriteSortPoint = SpriteSortPoint.Pivot;
            if (col != default) { var bc = go.AddComponent<BoxCollider2D>(); bc.size = col; bc.offset = new Vector2(0, colY); }
            return go;
        }

        // ------------------------------------------------------------------ the ferries
        void BuildDocks()
        {
            var root = new GameObject("SouthFerries").transform;
            root.SetParent(transform, false);
            foreach (var d in Docks)
            {
                if (d.id == "ferry_norte" && SeaRoutes.Has("norte")) continue;          // that crossing is sailed for real now
                Vector2 south = new Vector2(d.x + 0.5f, -1 - d.r);
                Vector2 north = OldShore(d.oldX, d.oldRow);
                Vector2 southSea = SeaSide(south, true), northSea = SeaSide(north, false);
                string oldName = d.id == "ferry_coral" ? "PUERTO DE LAS RUINAS" : "LA COSTA DE VALTHERION";
                Ferry(root, south, southSea, north, "BARCO A " + oldName, oldName, "EL VIEJO MUNDO");
                Ferry(root, north, northSea, south, "BARCO A " + d.name, d.name, "TIERRAS DEL SUR");
            }
        }

        /// <summary>A shore cell of the old world near a point: firm ground with the open sea next to it.</summary>
        Vector2 OldShore(int x, int row)
        {
            float best = float.MaxValue; Vector2 at = new Vector2(x + 0.5f, _wi.height - 1 - row);
            for (int r = row - 30; r <= row + 30; r++)
                for (int xx = x - 30; xx <= x + 30; xx++)
                {
                    if (r < 2 || r >= _base - 2 || xx < 2 || xx >= SW - 2) continue;
                    string line = _wi.terrainRows[r];
                    if (xx >= line.Length || WorldInfo.SolidTerrain.IndexOf(line[xx]) >= 0) continue;
                    bool sea = false;
                    for (int k = 1; k <= 3 && !sea; k++) if (r + k < _base && _wi.terrainRows[r + k][xx] == 'O') sea = true;
                    if (!sea) continue;
                    bool firm = true;
                    for (int dy = -2; dy <= 0 && firm; dy++) for (int dx = -1; dx <= 1 && firm; dx++)
                        if (WorldInfo.SolidTerrain.IndexOf(_wi.terrainRows[r + dy][xx + dx]) >= 0) firm = false;
                    if (!firm) continue;
                    float dd = (xx - x) * (xx - x) + (r - row) * (r - row);
                    if (dd < best) { best = dd; at = new Vector2(xx + 0.5f, _wi.height - 1 - r + 0.5f); }
                }
            return at;
        }

        Vector2 SeaSide(Vector2 land, bool south)
        {
            Vector2[] dirs = { Vector2.down, Vector2.up, Vector2.left, Vector2.right };
            foreach (var d in dirs)
                for (int k = 1; k <= 4; k++)
                    if (!_wi.Walkable(land + d * k)) return d;
            return Vector2.down;
        }

        void Ferry(Transform root, Vector2 land, Vector2 seaDir, Vector2 dest, string label, string title, string subtitle)
        {
            var go = new GameObject("Ferry_" + title);
            go.transform.SetParent(root, false);
            go.transform.position = land + seaDir * 1.6f;
            var dockArt = Art("South/Art/dock");
            if (dockArt != null && dockArt.Length > 0)
            {
                var dk = new GameObject("dock"); dk.transform.SetParent(go.transform, false);
                dk.transform.position = land + seaDir * 0.6f + Vector2.down * 1.5f;
                var dsr = dk.AddComponent<SpriteRenderer>(); dsr.sprite = dockArt[0]; dsr.sortingOrder = -60;
                if (seaDir.x != 0) dk.transform.rotation = Quaternion.Euler(0, 0, 90);
            }
            var boat = Art("South/Structures/boat");
            if (boat != null && boat.Length > 0)
            {
                var b = new GameObject("boat"); b.transform.SetParent(go.transform, false);
                b.transform.position = land + seaDir * 3.4f;
                var bsr = b.AddComponent<SpriteRenderer>(); bsr.sprite = boat[0]; bsr.sortingOrder = -40;
                b.AddComponent<Bob>();
            }
            LightGlow.Attach(go.transform, new Vector2(0, 0.8f), 2.4f, new Color(1f, 0.85f, 0.5f), 0.6f);
            var door = go.AddComponent<CaveDoor>();
            door.label = label; door.promptHeight = 1.2f;
            Vector2 arrive = dest + SeaSide(dest, false) * -0.6f;
            door.Use = () => GameManager.TravelTo(arrive, Vector2.up, title, subtitle);
            var poi = go.AddComponent<WorldPOI>(); poi.poiName = label; poi.kind = "village";
        }
    }

    /// <summary>A boat rocking on the water.</summary>
    public class Bob : MonoBehaviour
    {
        Vector3 _p; float _t;
        void Start() { _p = transform.localPosition; _t = Random.value * 6f; }
        void Update() { _t += Time.deltaTime; transform.localPosition = _p + new Vector3(0, Mathf.Sin(_t * 1.6f) * 0.06f, 0); transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_t * 1.1f) * 2f); }
    }

    /// <summary>The townsfolk of the south go into their house to sleep (they are hidden until morning).</summary>
    public class VillagerHome : MonoBehaviour
    {
        Villager _v; Renderer[] _r; Collider2D[] _c; bool _hidden; float _next;
        void Start() { _v = GetComponent<Villager>(); _r = GetComponentsInChildren<Renderer>(true); _c = GetComponentsInChildren<Collider2D>(true); }
        void Update()
        {
            if (Time.time < _next || _v == null) return;
            _next = Time.time + 0.5f;
            bool hide = _v.Sleeping;
            if (hide == _hidden) return;
            _hidden = hide;
            foreach (var r in _r) if (r) r.enabled = !hide;
            foreach (var c in _c) if (c) c.enabled = !hide;
        }
    }
}
