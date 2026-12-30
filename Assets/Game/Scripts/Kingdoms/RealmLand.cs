using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace WoodsGame
{
    /// <summary>The world grew (2026-12-26): new coasts west, north and south-east of the old map, so that the capitals of the six kingdoms stand in
    /// the open world, each in a country of its own kind (jungle, snow, dark earth, golden fields...). The cells of the old map
    /// (WorldInfo.terrainRows) do not reach there: WorldInfo.Cell asks here. Drawn by Tools/reinos/tierra.py, which weaves the ground out of
    /// the game's own painted ground and proves that a road joins every city gate to the roads of the world. The cities: RealmCity.</summary>
    public class RealmLand : MonoBehaviour
    {
        /// <summary>How far the map now goes beyond the old one, in cells.</summary>
        public const int West = 240, North = 230;
        public const int CW = 122, CH = 108;                       // the streets of a capital
        public class Land { public Realms.Def def; public int cx, cr; public Vector2 gate; public Rect city; }
        public static readonly List<Land> All = new List<Land>();
        struct Plant { public string n; public Vector2 at; public int frame; }
        static readonly List<Plant> _plants = new List<Plant>(); static readonly Dictionary<Vector2Int, List<int>> _byPlace = new Dictionary<Vector2Int, List<int>>();
        static string[] _g; static int _x0, _r0, _w, _h; static readonly char[] _region = new char[128], _soil = new char[128];
        public static bool On { get; private set; } public static bool Built { get; private set; }
        static int _height = 480; WorldInfo _wi;

        // ------------------------------------------------------------ the cells
        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        /// <summary>Joined-map row (0 = north edge of the old world) to world height.</summary>
        static Vector2 At(float x, float row) => new Vector2(x, _height - row);
        static bool Load(WorldInfo wi)
        {
            _height = wi.height; if (All.Count == Realms.All.Length) return true; All.Clear(); SeaRoutes.All.Clear(); _plants.Clear(); _byPlace.Clear(); SeaPorts.Read(At); var txt = Resources.Load<TextAsset>("Reinos/tierra"); if (txt == null) { Debug.LogError("[Reinos] falta Resources/Reinos/tierra.txt (python Tools/reinos/tierra.py plan)"); return false; }
            var lines = txt.text.Replace("\r", "").Split('\n'); Resources.UnloadAsset(txt); int gi = Array.IndexOf(lines, "GRID") + 1;
            for (int i = 0; i < gi - 1; i++)
            {
                var p = lines[i].Split(' ');
                switch (p[0])
                {
                    case "FRAME": _x0 = int.Parse(p[1]); _r0 = int.Parse(p[2]); _w = int.Parse(p[3]); _h = int.Parse(p[4]); break;
                    case "CITY": { var l = new Land { def = Realms.Get(p[1]), cx = int.Parse(p[2]), cr = int.Parse(p[3]), gate = At(F(p[4]), F(p[5])) }; l.city = new Rect(l.cx, _height - l.cr - CH, CW, CH); All.Add(l); char u = (char)('0' + All.Count); _region[u] = l.def.region; _soil[u] = 'p'; break; }
                    case "RUTA": SeaRoutes.Read(p, At); break;
                    case "KIND": _region[p[1][0]] = _region[char.ToUpperInvariant(p[1][0])] = p[2][0]; _soil[p[1][0]] = p[3][0]; _soil[char.ToUpperInvariant(p[1][0])] = '_'; break;
                    case "ART": { var a = new Plant { n = p[1], at = At(F(p[2]), F(p[3])), frame = int.Parse(p[4]) }; if (SeaPorts.OnPier(a.at)) break; var k = Place(a.at); if (!_byPlace.TryGetValue(k, out var here)) _byPlace[k] = here = new List<int>(); here.Add(_plants.Count); _plants.Add(a); break; }
                }
            }
            All.Sort((a, b) => a.def.Index.CompareTo(b.def.Index)); _soil['_'] = '_'; _soil['w'] = 'w'; for (int i = 0; i < 6; i++) { char k = (char)('a' + i), free = (char)('M' + i), solid = (char)('S' + i); _region[free] = _region[solid] = _region[k]; _soil[free] = _soil[k]; _soil[solid] = 'c'; } _g = new string[_h]; for (int r = 0; r < _h; r++) _g[r] = lines[gi + r]; return All.Count == Realms.All.Length;
        }
        const int Patch = 16; static Vector2Int Place(Vector2 p) => new Vector2Int(Mathf.FloorToInt(p.x / Patch), Mathf.FloorToInt(p.y / Patch));
        static char Raw(int x, int row) { row -= _r0; x -= _x0; if (row < 0 || row >= _h || x < 0) return ' '; var l = _g[row]; return x < l.Length ? l[x] : ' '; }
        /// <summary>This cell belongs to the new land (its roads and cities too).</summary>
        public static bool Covers(int x, int row) => On && Raw(x, row) != ' ';
        /// <summary>The south plants nothing here: the land of a kingdom, a road, a city.</summary>
        public static bool Bare(int x, int row) { if (!On) return false; char c = Raw(x, row); return c != ' ' && (c < 'i' || c > 'k'); }
        public static bool InCity(int x, int row) { if (!On) return false; char c = Raw(x, row); return c >= '1' && c <= '6'; }
        /// <summary>The suburbs of a capital, inside the outer walls (M..R open ground, S..X walls and houses): no monsters there.</summary>
        public static bool Suburb(Vector2 at) { if (!On) return false; int x = Mathf.FloorToInt(at.x), row = _height - 1 - Mathf.FloorToInt(at.y); char c = Raw(x, row); if (c >= 'M' && c <= 'X') return true; if (c < 'A' || c > 'F') return false; for (int i = -5; i <= 5; i += 5) for (int j = -5; j <= 5; j += 5) { char n = Raw(x + i, row + j); if (n >= 'M' && n <= 'R') return true; } return false; }
        public static Land Of(Realms.Def d) => On ? All.Find(l => l.def == d) : null;
        /// <summary>The ground beyond the old map: land, or the sea around it ('\0' = nothing is there).</summary>
        public static char Terrain(int x, int row)
        {
            if (!On || x >= 0 && row >= 0 || x < -West || row < -North || x >= 720 || row >= 1120) return '\0'; char c = Raw(x, row); return c == ' ' ? 'O' : _soil[c];
        }
        public static char Region(int x, int row) { if (!On || x < -West || row < -North || x >= 720 || row >= 1120) return '\0'; char c = Raw(x, row); if (c != ' ') return _region[c]; return '\0'; }

        /// <summary>The new land rises when the map loads: its cells enter the map before anything reads it.</summary>
        public static void Apply(WorldInfo wi)
        {
            On = false; Built = false; if (wi.southRows <= 0 || wi.terrainRows == null || !Load(wi)) return; On = true; int south = wi.terrainRows.Length - wi.southRows;
            for (int row = 0; row < wi.terrainRows.Length && row < _h + _r0; row++)
            {
                var line = _g[row - _r0]; int end = Mathf.Min(line.Length + _x0, 720); char[] t = null, g = null;
                for (int x = 0; x < end; x++) { char c = line[x - _x0]; if (c == ' ') continue; if (t == null) { t = wi.terrainRows[row].ToCharArray(); g = wi.regionRows[row].ToCharArray(); } t[x] = _soil[c]; if (_region[c] != '\0') g[x] = _region[c]; }
                if (t == null) continue; wi.terrainRows[row] = new string(t); wi.regionRows[row] = new string(g); int r = row; if (row >= south) SouthLands.SetRow(row - south, wi.terrainRows[row], wi.regionRows[row], x => Raw(x, r) != ' ');
            }
            var go = new GameObject("TierraDeReinos"); go.transform.SetParent(wi.transform, false); go.AddComponent<RealmLand>()._wi = wi; var sea = new GameObject("RutasDelMar"); sea.transform.SetParent(wi.transform, false); sea.AddComponent<SeaRoutes>();
        }

        // ------------------------------------------------------------ making room
        void Start() { WorldPrep.Run("Abriendo las costas", this, OpenShore); WorldPrep.Run("Plantando los reinos", this, () => { Clear(); Sea(); Built = true; }); }
        bool Solid(int x, int row) { char c = _wi.Cell(x, row); return c == '\0' || WorldInfo.SolidTerrain.IndexOf(c) >= 0 && !WorldInfo.ShoreCell(_wi.Cell, x, row); }
        /// <summary>The collision of the old world opens where there is land now, and the sea around it closes: tiles inside the old map, boxes outside.</summary>
        void OpenShore()
        {
            Tilemap col = null; foreach (var tm in FindObjectsByType<Tilemap>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (tm.name == "Collision" && tm.GetComponent<TilemapCollider2D>() != null && (col == null || Area(tm) > Area(col))) col = tm;
            var tile = ScriptableObject.CreateInstance<Tile>(); tile.colliderType = Tile.ColliderType.Grid; int south = _wi.terrainRows.Length - _wi.southRows; var shore = new GameObject("Orillas"); shore.transform.SetParent(transform, false); var boxes = new Dictionary<Vector2Int, GameObject>();
            var near = new bool[_h, _w]; for (int j = 0; j < _h; j++) { var line = _g[j]; for (int i = 0; i < line.Length; i++) if (line[i] != ' ') for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) if (j + dy >= 0 && j + dy < _h && i + dx >= 0 && i + dx < _w) near[j + dy, i + dx] = true; }
            var wall = new bool[_h, _w]; var clear = new List<Vector3Int>(); var fill = new List<Vector3Int>();
            for (int j = 0; j < _h; j++) for (int i = 0; i < _w; i++)
                {
                    if (!near[j, i]) continue; int x = _x0 + i, row = _r0 + j; bool solid = Solid(x, row), outside = x < 0 || row < 0;
                    if (col != null && row < south && x >= -8 && row >= -8) { var c = new Vector3Int(x, _height - 1 - row, 0); bool has = col.HasTile(c); if (has && (!solid || outside)) clear.Add(c); else if (!has && solid && !outside) { char m = Raw(x, row); if (m == ' ' || m == 'w' || m >= 'S' && m <= 'X') fill.Add(c); } }
                    wall[j, i] = solid && outside;
                }
            if (col != null) { col.SetTiles(clear.ToArray(), new TileBase[clear.Count]); var tiles = new TileBase[fill.Count]; for (int i = 0; i < tiles.Length; i++) tiles[i] = tile; col.SetTiles(fill.ToArray(), tiles); }
            for (int j = 0; j < _h; j++) for (int i = 0; i < _w; i++)
                {
                    if (!wall[j, i]) continue; int w = 0; while (i + w < _w && wall[j, i + w]) w++; int h = 1; while (j + h < _h) { bool ok = true; for (int k = 0; k < w && ok; k++) ok = wall[j + h, i + k]; if (!ok) break; h++; }
                    for (int dy = 0; dy < h; dy++) for (int k = 0; k < w; k++) wall[j + dy, i + k] = false; int bx = i >> 5, by = j >> 5; var key = new Vector2Int(bx, by); if (!boxes.TryGetValue(key, out var g)) { g = new GameObject("orilla"); g.transform.SetParent(shore.transform, false); boxes[key] = g; } var b = g.AddComponent<BoxCollider2D>(); b.size = new Vector2(w, h); b.offset = At(_x0 + i + w / 2f, _r0 + j + h / 2f);
                }
        }
        static long Area(Tilemap t) { var b = t.cellBounds; return b.size.x * (long)b.size.y; }

        /// <summary>The trees and tufts of the old coast go where new land covers it.</summary>
        bool Covered(Vector2 p) => SeaPorts.OnPier(p) || p.x >= 0 && p.x < 720 && p.y >= 0 && Raw(Mathf.FloorToInt(p.x), _height - 1 - Mathf.FloorToInt(p.y)) != ' ';
        void Clear()
        {
            int n = SceneryStore.Clear(Covered, true); foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (sr == null) continue; var t = sr.transform; Vector2 p = t.position; if (!Covered(p) || !CastleKeeps.Scenery(t) && !(t.parent && t.parent.name == "WaterGlints")) continue; t.gameObject.SetActive(false); Destroy(t.gameObject); n++;
            }
            Debug.Log($"[Reinos] tierra lista: {n} adornos de la costa vieja quitados, {_plants.Count} plantas nuevas");
        }
        /// <summary>The open sea where the old map ended.</summary>
        void Sea()
        {
            var t = RealmArt.Picture("mar"); if (t == null) return; t.wrapMode = TextureWrapMode.Repeat; var sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0, 0), 16f, 0, SpriteMeshType.FullRect); int low = -_wi.southRows;
            void Lay(float x, float y, float w, float h) { var g = new GameObject("mar"); g.transform.SetParent(transform, false); g.transform.position = new Vector3(x, y, 0); var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = sp; sr.drawMode = SpriteDrawMode.Tiled; sr.size = new Vector2(w, h); sr.sortingOrder = -120; if (WaterFx.Ground) sr.sharedMaterial = WaterFx.Ground; }
            Lay(-256, low, 256, _height - low + 256); Lay(0, _height, 736, 256);
        }

        // ------------------------------------------------------------ what is near the hero
        const float Wake = 26f, Doze = 44f; float _next; readonly Dictionary<Vector2Int, SpriteRenderer> _chunks = new Dictionary<Vector2Int, SpriteRenderer>(); readonly Dictionary<int, GameObject> _art = new Dictionary<int, GameObject>();
        readonly Dictionary<string, Sprite[]> _pics = new Dictionary<string, Sprite[]>(); readonly List<Vector2Int> _gone = new List<Vector2Int>(); readonly List<int> _goneArt = new List<int>(); Vector2 _last = new Vector2(1e6f, 0);
        public static int Pieces { get; private set; }
        static float Gap(Rect r, Vector2 p) => Mathf.Max(Mathf.Max(r.xMin - p.x, p.x - r.xMax), Mathf.Max(r.yMin - p.y, p.y - r.yMax));
        void Update()
        {
            if (Time.time < _next) return; _next = Time.time + 0.12f; var hero = PlayerController.Current; if (hero == null || !Built) return; Vector2 p = hero.transform.position; if (p.x > 760f) return; bool now = (p - _last).sqrMagnitude > 400f; _last = p; int budget = now ? 999 : 14, pics = now ? 99 : 1;
            int ci = Mathf.FloorToInt((p.x - _x0) / 32f), cj = Mathf.FloorToInt((_height - _r0 - p.y) / 32f);
            for (int j = cj - 1; j <= cj + 1; j++) for (int i = ci - 1; i <= ci + 1; i++)
                {
                    var key = new Vector2Int(i, j); if (i < 0 || j < 0 || i * 32 >= _w || j * 32 >= _h || pics <= 0 || _chunks.ContainsKey(key) || Gap(ChunkRect(key), p) > Wake) continue; var t = RealmArt.Picture($"tierra/t_{i}_{j}"); if (t == null) { _chunks[key] = null; continue; } pics--;
                    var go = new GameObject("tierra"); go.transform.SetParent(transform, false); var r = ChunkRect(key); go.transform.position = new Vector2(r.xMin, r.yMax); var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0, 1), 16f, 0, SpriteMeshType.FullRect); sr.sortingOrder = -99; if (WaterFx.Ground) sr.sharedMaterial = WaterFx.Ground; _chunks[key] = sr;
                }
            var at = Place(p); for (int y = at.y - 2; y <= at.y + 2 && budget > 0; y++) for (int x = at.x - 2; x <= at.x + 2 && budget > 0; x++) if (_byPlace.TryGetValue(new Vector2Int(x, y), out var here)) foreach (int i in here) { if (budget <= 0) break; var a = _plants[i]; if (Mathf.Abs(a.at.x - p.x) > Wake || Mathf.Abs(a.at.y - p.y) > Wake || _art.ContainsKey(i)) continue; _art[i] = Grow(a, i); budget--; }
            _gone.Clear(); foreach (var kv in _chunks) if (Gap(ChunkRect(kv.Key), p) > Doze) _gone.Add(kv.Key); foreach (var k in _gone) { var sr = _chunks[k]; if (sr) { var s = sr.sprite; Destroy(sr.gameObject); Destroy(s.texture); Destroy(s); } _chunks.Remove(k); }
            _goneArt.Clear(); foreach (var kv in _art) { var a = _plants[kv.Key].at; if (Mathf.Abs(a.x - p.x) > Doze || Mathf.Abs(a.y - p.y) > Doze) _goneArt.Add(kv.Key); } foreach (var k in _goneArt) { if (_art[k]) Destroy(_art[k]); _art.Remove(k); } Pieces = _art.Count + _chunks.Count;
        }
        static Rect ChunkRect(Vector2Int k) => new Rect(_x0 + k.x * 32, _height - _r0 - (k.y + 1) * 32, 32, 32);
        static bool IsSouth(string n) => n.StartsWith("Nature/") || n.StartsWith("Art/") || n.StartsWith("Structures/") || n.StartsWith("Props/");
        Sprite[] Pic(string n)
        {
            if (IsSouth(n)) return SouthLands.Art("South/" + n) ?? new Sprite[0];
            if (_pics.TryGetValue(n, out var s) && s.Length > 0 && s[0]) return s; var t = RealmArt.Picture(n); if (t == null) return _pics[n] = new Sprite[0]; int f = n.EndsWith("/brasero") ? 5 : n.EndsWith("/muralla") ? t.width / 16 : 1, w = t.width / f; s = new Sprite[f]; for (int i = 0; i < f; i++) s[i] = Sprite.Create(t, new Rect(i * w, 0, w, t.height), new Vector2(0.5f, 0), 16f, 0, SpriteMeshType.FullRect); return _pics[n] = s;
        }
        static readonly string[] Doors = { "LLAMAS A LA PUERTA\n«¡Ahora no! Se me quema el pan.»", "LLAMAS A LA PUERTA\n«La muralla vieja la levantó mi abuelo. Torcida, como él.»", "LLAMAS A LA PUERTA\nNadie responde. Dentro ronca alguien.", "LLAMAS A LA PUERTA\n«Si vienes por las gallinas, ya estaban aquí cuando llegué.»", "LLAMAS A LA PUERTA\n«La ciudad está siguiendo el camino. Aquí fuera se duerme mejor.»" };
        static readonly string[] Inn = { "TABERNA DEL CAMINO\n«Los barcos salen de la costa todos los días que no hay tormenta. Lleva algo de abrigo.»", "TABERNA DEL CAMINO\n«Dicen que hay un tesoro en cada isla con nombre del estrecho. Dicen muchas cosas, aquí.»" };
        /// <summary>What the islands hide: a treasure each, once; and the wreck of a ship.</summary>
        GameObject Thing(Plant a)
        {
            string n = a.n.Substring(5); bool wreck = n == "naufragio"; if (!wreck && GameManager.State != null && GameManager.State.Has("isla_" + n)) return null; var go = new GameObject(n); go.transform.SetParent(transform, false); go.transform.position = a.at; var sr = go.AddComponent<SpriteRenderer>(); sr.spriteSortPoint = SpriteSortPoint.Pivot; if (wreck) { sr.sprite = SeaRoutes.Ship; sr.color = new Color(0.62f, 0.56f, 0.5f); go.transform.rotation = Quaternion.Euler(0, 0, -17); } else { var f = Pic("valtherion/arcon"); if (f.Length == 0) return go; sr.sprite = f[0]; }
            var b = go.AddComponent<BoxCollider2D>(); b.size = wreck ? new Vector2(3.6f, 1f) : new Vector2(1.4f, 0.6f); b.offset = new Vector2(0, 0.35f); if (wreck) Spot.Add(go, () => UIRoot.ShowDialog("EL ALBA DE CORAL\nEl casco está abierto como una nuez. En la madera, a cuchillo: «Contamos las islas y siempre sobra una»."), 2.2f);
            else Spot.Add(go, () => { var s = GameManager.State; s.Set("isla_" + n); s.coins += 150 + s.level * 12; Pickup.GrantOrDrop("perla_abisal", 1, a.at); Sfx.Play("coin", 0.9f); Motes.Burst(a.at + Vector2.up * 0.5f, new Color(1f, 0.92f, 0.6f), 26, 3f); UIRoot.Toast("TESORO DE LA ISLA: " + (150 + s.level * 12) + " MONEDAS Y UNA PERLA", 3f); go.SetActive(false); }, 1.4f); return go;
        }
        static readonly string[] Soft = { "grass", "plants", "drift", "estandarte" };
        GameObject Grow(Plant a, int i)
        {
            if (a.n.StartsWith("Cosa/")) return Thing(a); var f = Pic(a.n); if (f.Length == 0) return null; string n = a.n.Substring(a.n.IndexOf('/') + 1), realm = a.n.Substring(0, a.n.IndexOf('/')); var go = new GameObject(n); go.transform.SetParent(transform, false); go.transform.position = a.at; var sr = go.AddComponent<SpriteRenderer>(); bool nature = IsSouth(a.n), mill = n == "windmill", wall = n == "muralla" || n == "torreon", house = !nature && (n.StartsWith("casa") || n == "taberna" || n == "almacen"), tree = n.StartsWith("arbol") || n.StartsWith("tree"); sr.sprite = f[nature || wall ? a.frame % f.Length : 0]; sr.spriteSortPoint = SpriteSortPoint.Pivot;
            if (nature) go.transform.position = a.at - new Vector2(0, sr.sprite.bounds.min.y); if (nature && Mathf.Abs(sr.sprite.bounds.min.y) > 0.02f) sr.sortingOrder = 0;
            if ((!nature || mill) && !wall && f.Length > 1) go.AddComponent<FrameLoop>().Init(f, 8f); float size = 1; if (tree) { sr.flipX = i % 2 == 0; size = 0.86f + (i * 37 % 29) / 100f; go.transform.localScale = Vector3.one * size; if (nature) go.transform.position = a.at - new Vector2(0, sr.sprite.bounds.min.y * size); }
            if (!wall && !house && !mill && Array.FindIndex(Soft, q => n.Contains(q)) < 0) { var b = go.AddComponent<BoxCollider2D>(); b.size = tree ? new Vector2(0.9f, 0.5f) : n.Contains("big") || n == "log" ? new Vector2(1.3f, 0.5f) : new Vector2(0.6f, 0.4f); b.offset = new Vector2(0, (nature ? sr.sprite.bounds.min.y : 0) + b.size.y / 2f); }
            if (nature) return go; var l = All.Find(q => q.def.id == realm);
            if (n == "farola" || n == "brasero") LightGlow.Attach(go.transform, new Vector2(0, n == "farola" ? 1.8f : 1.05f), 3.4f, realm == "noxheim" ? new Color(0.86f, 0.62f, 1f) : new Color(1f, 0.78f, 0.45f), 0.7f);
            if (house && n != "almacen") { go.AddComponent<BoxCollider2D>().isTrigger = true; var bc = go.GetComponent<BoxCollider2D>(); bc.size = new Vector2(1.6f, 0.6f); bc.offset = new Vector2(0, -0.3f); int k = i; Spot.Add(go, () => UIRoot.ShowDialog(n == "taberna" ? Inn[k % Inn.Length] : Doors[k % Doors.Length]), 1.6f); }
            if (n == "letrero" && l != null) Spot.Add(go, () => UIRoot.ShowDialog("A " + l.def.name.ToUpperInvariant() + "\nSigue el camino hasta la muralla. Las puertas no se cierran."), 1.9f); return go;
        }
        void OnDestroy() { foreach (var sr in _chunks.Values) if (sr && sr.sprite) { Destroy(sr.sprite.texture); } foreach (var s in _pics.Values) if (s.Length > 0 && s[0]) Destroy(s[0].texture); foreach (var t in _maps.Values) if (t) Destroy(t); _maps.Clear(); Built = false; Pieces = 0; }

        // ------------------------------------------------------------ map
        static readonly Dictionary<string, Texture2D> _maps = new Dictionary<string, Texture2D>();
        static Texture2D MapOf(string path) { if (!_maps.TryGetValue(path, out var t) || !t) _maps[path] = t = RealmArt.Picture(path); return t; }
        /// <summary>The new land and its capitals on the world map: pictures, and where they go.</summary>
        public static IEnumerable<(Texture2D tex, Rect rect)> MapPictures()
        {
            if (!On) yield break; var all = MapOf("tierra_mapa"); if (all) yield return (all, new Rect(_x0, _height - _r0 - _h, _w, _h)); foreach (var l in All) { var t = MapOf(l.def.id + "/mapa"); if (t) yield return (t, l.city); }
        }
    }
}
