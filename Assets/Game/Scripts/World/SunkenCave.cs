using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace WoodsGame
{
    /// <summary>The Sunken Mire (2026-12-07): a dungeon beneath the Poison Swamp, carved into the deep rock of the one big
    /// map when the world loads (cells 760..835 x rows 360..415, solid rock nobody used). Its mouth is a natural rock arch
    /// covered in poisoned moss in the middle of the swamp. Inside: an entry hall, a great cavern around a lake of poison,
    /// two side grottoes, and at the end the lair of its boss, VERMIS, MADRE DE LA PONZOÑA (SwampQueen). The floor and the
    /// walls are painted at runtime into one picture, the walls get colliders on the map's collision layer, and it is lit
    /// by torches and glowing pools. It is built the first time the hero comes near, so loading the world costs nothing.</summary>
    public class SunkenCave : MonoBehaviour
    {
        public const string Id = "Cave_Cienaga", Title = "LA CIÉNAGA HUNDIDA", BossCave = "LA CIÉNAGA HUNDIDA", BossFlag = "boss_S1";
        public const char Region = 'W';
        public const int X0 = 760, Row0 = 360, W = 76, H = 56;

        static char[,] _map;               // '#' rock, '.' floor, '~' poison water (local: [row, x])
        WorldInfo _wi;
        bool _built;
        Vector2 _mouth, _outside, _inside;
        /// <summary>Where the mouth stands (the poison moat of the swamp rings it).</summary>
        public static Vector2? MouthAt;
        static readonly Vector2Int EntryCell = new Vector2Int(38, 50), ExitCell = new Vector2Int(38, 54), BossCell = new Vector2Int(38, 11);

        static SunkenCave()
        {
            CaveBoss.Bosses[BossCave] = new CaveBoss.Def
            {
                flag = BossFlag, name = "VERMIS, MADRE DE LA PONZOÑA", hp = 85, dmgAdd = 3, scale = 2.1f,
                glow = new Color(0.5f, 1f, 0.25f), minions = new[] { "SlimeGreen", "BloodToxic" },
                trophies = new[] { ("limo", 6), ("cristal", 3), ("pagina_prohibida", 1) },
            };
        }

        public static MapDB.PlaceDef Place() => new MapDB.PlaceDef
        {
            id = Id, kind = "cave", title = Title, subtitle = "BAJO EL PANTANO VENENOSO", region = Region,
            cells = new RectInt(X0, Row0, W - 1, H - 1),
        };

        public static void CarveRegions(string[] rows)
        {
            if (rows == null) return;
            for (int r = Row0; r < Row0 + H && r < rows.Length; r++)
            {
                if (rows[r] == null || rows[r].Length < X0 + W) continue;
                var c = rows[r].ToCharArray();
                for (int x = X0; x < X0 + W; x++) c[x] = Region;
                rows[r] = new string(c);
            }
        }

        // ------------------------------------------------------------------ the layout
        static char[,] Layout()
        {
            if (_map != null) return _map;
            var m = new char[H, W];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) m[y, x] = '#';
            var rng = new System.Random(9137);
            void Room(float cx, float cy, float rx, float ry, char c = '.')
            {
                for (int y = 1; y < H - 1; y++)
                    for (int x = 1; x < W - 1; x++)
                    {
                        float n = Mathf.PerlinNoise(x * 0.35f + cx, y * 0.35f + cy) * 0.45f;
                        if (((x - cx) / rx) * ((x - cx) / rx) + ((y - cy) / ry) * ((y - cy) / ry) < 0.8f + n) m[y, x] = c;
                    }
            }
            void Tunnel(Vector2 a, Vector2 b, float w)
            {
                int steps = Mathf.CeilToInt(Vector2.Distance(a, b) * 2f);
                for (int i = 0; i <= steps; i++)
                {
                    Vector2 p = Vector2.Lerp(a, b, i / (float)steps);
                    p += new Vector2(Mathf.Sin(i * 0.4f) * 0.8f, Mathf.Cos(i * 0.3f) * 0.5f);
                    for (int y = Mathf.FloorToInt(p.y - w); y <= Mathf.CeilToInt(p.y + w); y++)
                        for (int x = Mathf.FloorToInt(p.x - w); x <= Mathf.CeilToInt(p.x + w); x++)
                            if (x > 0 && y > 0 && x < W - 1 && y < H - 1 && (x - p.x) * (x - p.x) + (y - p.y) * (y - p.y) <= w * w) m[y, x] = '.';
                }
            }
            Room(38, 49, 7, 4.5f);                                   // entry hall
            Tunnel(new Vector2(38, 45), new Vector2(38, 36), 1.6f);
            Room(38, 30, 14, 6.5f);                                  // the great cavern
            Room(12, 29, 7, 5f);                                     // west grotto
            Tunnel(new Vector2(25, 30), new Vector2(17, 29), 1.4f);
            Room(64, 31, 7, 5f);                                     // east grotto
            Tunnel(new Vector2(51, 30), new Vector2(59, 31), 1.4f);
            Tunnel(new Vector2(38, 24), new Vector2(38, 17), 1.7f);
            Room(38, 10, 14, 6.5f);                                  // the lair
            Tunnel(new Vector2(38, 52), new Vector2(38, 54), 1.2f);  // the way out (a shaft of light)
            // the lake of poison in the middle of the great cavern, and two pools in the grottoes
            Room(38, 30.5f, 7.5f, 2.6f, '~');
            Room(10, 30, 2.4f, 1.6f, '~');
            Room(66, 32, 2.6f, 1.6f, '~');
            // smooth: lone rocks in the floor go, lone floor cells in the rock fill
            for (int pass = 0; pass < 2; pass++)
                for (int y = 1; y < H - 1; y++)
                    for (int x = 1; x < W - 1; x++)
                    {
                        int rock = 0;
                        for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (m[y + dy, x + dx] == '#') rock++;
                        if (m[y, x] == '#' && rock <= 3) m[y, x] = '.';
                        else if (m[y, x] == '.' && rock >= 7) m[y, x] = '#';
                    }
            // a few rock pillars in the cavern
            foreach (var (px, py) in new[] { (28, 27), (49, 33), (30, 9), (46, 12) }) { m[py, px] = '#'; if (rng.NextDouble() < 0.6) m[py, px + 1] = '#'; }
            _map = m;
            return m;
        }

        static char At(int x, int y) => x < 0 || y < 0 || x >= W || y >= H ? '#' : Layout()[y, x];

        public static void Apply(WorldInfo wi)
        {
            if (wi.terrainRows == null || wi.regionRows == null || wi.terrainRows.Length < Row0 + H || wi.terrainRows[Row0].Length < X0 + W) return;
            var m = Layout();
            for (int y = 0; y < H; y++)
            {
                var t = wi.terrainRows[Row0 + y].ToCharArray();
                for (int x = 0; x < W; x++) t[X0 + x] = m[y, x] == '.' ? 'p' : m[y, x] == '~' ? 's' : 'k';
                wi.terrainRows[Row0 + y] = new string(t);
            }
            CarveRegions(wi.regionRows);
            PoisonSwamp.AddName(wi, Region, Title);
            var go = new GameObject("SunkenCave");
            go.transform.SetParent(wi.transform, false);
            var sc = go.AddComponent<SunkenCave>();
            sc._wi = wi;
            sc.FindMouth();
        }

        /// <summary>Once the kingdoms have laid their roads and sands the mouth is chosen again on the finished ground.</summary>
        public static void Settle(WorldInfo wi) { var c = wi.GetComponentInChildren<SunkenCave>(true); if (c != null) c.FindMouth(); }

        Vector2 World(int lx, int ly) => new Vector2(X0 + lx + 0.5f, _wi.height - 1 - (Row0 + ly) + 0.5f);
        Rect Area => new Rect(X0, _wi.height - (Row0 + H), W, H);

        /// <summary>The mouth: a patch of firm ground in the middle of the swamp, the nearest to a chosen point.</summary>
        void FindMouth()
        {
            Vector2Int want = new Vector2Int(92, 402);              // 2026-12-26: far from the walls of Noxheim
            float best = float.MaxValue; Vector2Int at = want;
            // firm ground, never on a road; if the swamp has no such clearing, a tighter one will do
            foreach (var (side, up, down, road) in new[] { (3, 4, 2, 5), (3, 4, 2, 3), (2, 3, 1, 3), (2, 2, 1, 3) })
            {
                if (best < float.MaxValue) break;
                for (int row = PoisonSwamp.Row0 + 6; row < PoisonSwamp.Row1 - 6; row++)
                    for (int x = PoisonSwamp.X0 + 6; x < PoisonSwamp.X1 - 6; x++)
                    {
                        float d = (x - want.x) * (x - want.x) + (row - want.y) * (row - want.y);
                        if (d >= best || _wi.regionRows[row][x] != PoisonSwamp.Region) continue;
                        bool ok = true;
                        for (int dy = -up; dy <= down && ok; dy++)
                            for (int dx = -side; dx <= side && ok; dx++)
                                if (!_wi.Walkable(new Vector2(x + dx + 0.5f, _wi.height - 1 - (row + dy) + 0.5f)) || _wi.terrainRows[row + dy][x + dx] == PoisonSwamp.Bog) ok = false;
                        for (int dy = -road; dy <= 2 && ok; dy++) for (int dx = -road; dx <= road && ok; dx++) if ("_pP#=H".IndexOf(_wi.terrainRows[row + dy][x + dx]) >= 0) ok = false;
                        if (ok) { best = d; at = new Vector2Int(x, row); }
                    }
            }
            Debug.Log($"[Ciénaga] boca en {at}, {(best < float.MaxValue ? "a " + Mathf.Sqrt(best).ToString("0") + " de lo pedido" : "SIN SITIO")}");
            _mouth = new Vector2(at.x + 0.5f, _wi.height - 1 - at.y);
            _outside = _mouth + new Vector2(0f, -1.2f);
            MouthAt = _mouth;
        }

        void Start()
        {
            // the mouth is always there (it is on the map), the inside is built when the hero comes near
            var mouthSprite = Resources.Load<Sprite>("CaveMouth/cave_mouth_toxic");
            var go = new GameObject("Entrance_" + Id);
            go.transform.SetParent(transform, false);
            go.transform.position = _mouth;
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = mouthSprite;
            var bc = go.AddComponent<BoxCollider2D>(); bc.size = new Vector2(5.2f, 2.4f); bc.offset = new Vector2(0f, 1.7f);
            var door = go.AddComponent<CaveDoor>(); door.promptHeight = 2.4f;
            door.label = Title; door.Use = () => { Build(); GameManager.TravelTo(_inside, Vector2.up, Title, "BAJO EL PANTANO VENENOSO"); };
            var poi = go.AddComponent<WorldPOI>(); poi.poiName = Title; poi.kind = "dungeon";
            LightGlow.Attach(go.transform, new Vector2(0, 1.0f), 2.6f, new Color(0.5f, 1f, 0.3f), 0.7f, true);
            ToxicPool.Make(transform, _mouth + new Vector2(-2.6f, -0.6f), 0.8f, 1, false);
            ToxicPool.Make(transform, _mouth + new Vector2(2.9f, -0.3f), 0.7f, 2, false);
        }

        void Update()
        {
            if (_built || _wi == null) return;
            var p = PlayerController.Current;
            if (p == null) return;
            Vector2 at = p.transform.position;
            if (Vector2.Distance(at, _mouth) < 40f || Area.Contains(at)) Build();
        }

        // ------------------------------------------------------------------ build the inside
        void Build()
        {
            if (_built) return;
            _built = true;
            _inside = World(EntryCell.x, EntryCell.y);
            Paint();
            Collide();
            Dress();
            Populate();
        }

        /// <summary>The whole cave in one picture: mossy stone floor, wall faces, the green lake.</summary>
        void Paint()
        {
            const int P = 16;
            int tw = W * P, th = H * P;
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[tw * th];
            for (int py = 0; py < th; py++)
            {
                int ly = H - 1 - py / P;               // local row (from the top)
                int iy = P - 1 - py % P;               // pixel inside the cell, from its top
                for (int pxx = 0; pxx < tw; pxx++)
                {
                    int lx = pxx / P, ix = pxx % P;
                    char c = At(lx, ly);
                    uint h = Hash(pxx >> 1, py >> 1);
                    float n = (h % 1000) / 1000f;
                    Color32 col;
                    if (c == '.')
                    {
                        // stone floor with moss toward the walls and a few pebbles
                        bool wallN = At(lx, ly - 1) == '#', wallS = At(lx, ly + 1) == '#', wallW = At(lx - 1, ly) == '#', wallE = At(lx + 1, ly) == '#';
                        float moss = 0f;
                        if (wallN) moss = Mathf.Max(moss, 1f - iy / 9f);
                        if (wallS) moss = Mathf.Max(moss, (iy - 8) / 8f);
                        if (wallW) moss = Mathf.Max(moss, 1f - ix / 7f);
                        if (wallE) moss = Mathf.Max(moss, (ix - 9) / 7f);
                        float big = Mathf.PerlinNoise(pxx * 0.02f, py * 0.02f);
                        byte r = (byte)(46 + 18 * n + 14 * big), g = (byte)(50 + 18 * n + 16 * big), b = (byte)(42 + 14 * n + 8 * big);
                        col = new Color32(r, g, b, 255);
                        if (moss > 0f && n < moss * 0.9f) col = n < moss * 0.4f ? new Color32(52, 96, 34, 255) : new Color32(40, 74, 30, 255);
                        if ((h >> 10) % 97 == 0) col = new Color32(96, 100, 86, 255);              // pebble
                        if (wallN && iy < 2) col = new Color32(18, 18, 20, 255);                    // contact shadow under the wall
                        if (At(lx, ly + 1) == '~' && iy > 13) col = new Color32(40, 70, 26, 255);   // wet rim of the lake
                    }
                    else if (c == '~')
                    {
                        float k = Mathf.PerlinNoise(pxx * 0.06f, py * 0.06f);
                        col = new Color32((byte)(56 + 40 * k), (byte)(130 + 60 * k), (byte)(24 + 10 * k), 255);
                        bool shore = At(lx, ly - 1) != '~' && iy < 3 || At(lx - 1, ly) != '~' && ix < 2 || At(lx + 1, ly) != '~' && ix > 13 || At(lx, ly + 1) != '~' && iy > 13;
                        if (shore) col = new Color32(150, 230, 80, 255);
                        else if (n > 0.93f) col = new Color32(190, 255, 120, 255);
                    }
                    else
                    {
                        bool face = At(lx, ly + 1) != '#';            // the floor is south of it: a visible wall face
                        bool edge = false;
                        for (int dy = -1; dy <= 1 && !edge; dy++) for (int dx = -1; dx <= 1 && !edge; dx++) if (At(lx + dx, ly + dy) != '#') edge = true;
                        if (face)
                        {
                            float k = Mathf.PerlinNoise(pxx * 0.12f, py * 0.3f);
                            byte v = (byte)(62 + 34 * k + 10 * n);
                            col = new Color32(v, (byte)(v - 4), (byte)(v + 4), 255);
                            if (iy < 2) col = new Color32(118, 112, 116, 255);             // the lit top of the wall
                            if (iy > 13) col = new Color32(34, 32, 38, 255);               // its foot in shadow
                            if ((iy == 6 || iy == 11) && n > 0.3f) col = new Color32((byte)(v - 18), (byte)(v - 20), (byte)(v - 14), 255);   // strata
                            if (iy < 5 && n < 0.18f) col = new Color32(56, 100, 36, 255);  // moss hanging over the edge
                        }
                        else if (edge) col = (h % 7 == 0) ? new Color32(34, 32, 38, 255) : new Color32(24, 22, 28, 255);
                        else col = new Color32(0, 0, 0, 0);
                    }
                    px[py * tw + pxx] = col;
                }
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            var go = new GameObject("SunkenCave_Ground");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(X0, _wi.height - (Row0 + H), 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, tw, th), Vector2.zero, P);
            sr.sortingOrder = -100;
        }

        static uint Hash(int x, int y)
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return h ^ (h >> 16);
        }

        /// <summary>The walls and the lake block the way: tiles on the map's own collision layer.</summary>
        void Collide()
        {
            Tilemap col = null;
            foreach (var tm in FindObjectsByType<Tilemap>(FindObjectsInactive.Exclude))
                if (tm.gameObject.name == "Collision" && tm.GetComponent<TilemapCollider2D>() != null) { col = tm; break; }
            var cells = new List<Vector3Int>();
            for (int y = -1; y <= H; y++)
                for (int x = -1; x <= W; x++)
                {
                    char c = At(x, y);
                    if (c == '.') continue;
                    bool touches = c == '~';
                    for (int dy = -1; dy <= 1 && !touches; dy++) for (int dx = -1; dx <= 1 && !touches; dx++) if (At(x + dx, y + dy) == '.') touches = true;
                    if (touches) cells.Add(new Vector3Int(X0 + x, _wi.height - 1 - (Row0 + y), 0));
                }
            if (col != null)
            {
                var tile = ScriptableObject.CreateInstance<Tile>();
                tile.colliderType = Tile.ColliderType.Grid;
                var tiles = new TileBase[cells.Count];
                for (int i = 0; i < tiles.Length; i++) tiles[i] = tile;
                col.SetTiles(cells.ToArray(), tiles);
            }
            else
            {
                // no collision layer found: plain boxes, merged per row
                var root = new GameObject("SunkenCave_Walls"); root.transform.SetParent(transform, false);
                var rb = root.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Static;
                foreach (var c in cells)
                {
                    var b = root.AddComponent<BoxCollider2D>(); b.size = Vector2.one; b.offset = new Vector2(c.x + 0.5f, c.y + 0.5f);
                }
            }
        }

        /// <summary>Torches on the walls, glowing pools, bones, webs and vines, the exit.</summary>
        void Dress()
        {
            var root = new GameObject("SunkenCave_Decor").transform;
            root.SetParent(transform, false);
            var rng = new System.Random(311);
            // torches: on wall faces, one every ~7 cells of wall
            int sinceTorch = 4;
            for (int y = 2; y < H - 2; y++)
                for (int x = 2; x < W - 2; x++)
                {
                    if (At(x, y) != '.' || At(x, y - 1) != '#' || At(x, y - 2) != '#') continue;
                    if (++sinceTorch < 7 || rng.NextDouble() < 0.4) continue;
                    sinceTorch = 0;
                    var t = Put(root, "CastleDecor/castle_torch_anim_16x32", World(x, y) + new Vector2(0, 0.55f), -8, 8f);
                    if (t) LightGlow.Attach(t.transform, new Vector2(0, 1.2f), 3.6f, rng.NextDouble() < 0.5 ? new Color(1f, 0.55f, 0.25f) : new Color(0.6f, 1f, 0.35f), 0.75f, true);
                }
            // pools of poison on the floor, glowing
            int pools = 0;
            for (int tries = 0; tries < 400 && pools < 12; tries++)
            {
                int x = rng.Next(3, W - 3), y = rng.Next(3, H - 6);
                if (!Open(x, y, 1) || Mathf.Abs(x - EntryCell.x) < 4 && Mathf.Abs(y - EntryCell.y) < 4 || Mathf.Abs(x - BossCell.x) < 3 && Mathf.Abs(y - BossCell.y) < 3) continue;
                ToxicPool.Make(root, World(x, y), 0.8f + (float)rng.NextDouble() * 0.6f, tries, true);
                pools++;
            }
            // bones, skulls, webs, vines
            string[] floor = { "CastleDecor/castle_bones", "CastleDecor/castle_skullpile", "CastleDecor/castle_skeleton", "CastleDecor/castle_bones", "CastleDecor/castle_blood_2" };
            for (int i = 0, tries = 0; i < 22 && tries < 600; tries++)
            {
                int x = rng.Next(2, W - 2), y = rng.Next(2, H - 2);
                if (!Open(x, y, 0)) continue;
                string s = floor[rng.Next(floor.Length)];
                Put(root, s, World(x, y) + new Vector2((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f), s.EndsWith("blood_2") || s.EndsWith("bones") ? -50 : 0, 0f);
                i++;
            }
            for (int y = 2; y < H - 2; y++)
                for (int x = 2; x < W - 2; x++)
                {
                    if (At(x, y) != '.' || At(x, y - 1) != '#' || rng.NextDouble() > 0.06) continue;
                    string s = rng.NextDouble() < 0.5 ? "CastleDecor/castle_vine_0" : rng.NextDouble() < 0.5 ? "CastleDecor/castle_vine_2" : (At(x - 1, y) == '#' ? "CastleDecor/castle_cobweb_l" : "CastleDecor/castle_cobweb_r");
                    var v = Put(root, s, World(x, y) + new Vector2(0, 0.45f), -9, 0f);
                    if (v) v.GetComponent<SpriteRenderer>().color = new Color(0.75f, 1f, 0.7f);
                }
            // the way out: a shaft of light and a rope ladder
            Vector2 exit = World(ExitCell.x, ExitCell.y);
            var ladder = new GameObject("SunkenCave_Exit");
            ladder.transform.SetParent(root, false);
            ladder.transform.position = exit;
            var lsr = ladder.AddComponent<SpriteRenderer>();
            lsr.sprite = TownLife.Pixels(new[] { "o..o", "####", "o..o", "o..o", "####", "o..o", "o..o", "####", "o..o", "o..o", "####", "o..o" }, new Color32(150, 110, 70, 255), new Vector2(0.5f, 0f));
            lsr.sortingOrder = -8;
            LightGlow.Attach(ladder.transform, new Vector2(0, 0.6f), 3.2f, new Color(0.95f, 1f, 0.85f), 0.9f, true);
            var door = ladder.AddComponent<CaveDoor>(); door.promptHeight = 1.1f; door.label = "SALIDA";
            door.Use = () => GameManager.TravelTo(_outside, Vector2.down, PoisonSwamp.Name, "");
        }

        bool Open(int x, int y, int r)
        {
            for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++) if (At(x + dx, y + dy) != '.') return false;
            return true;
        }

        static GameObject Put(Transform root, string path, Vector2 at, int order, float fps)
        {
            var fr = Resources.LoadAll<Sprite>(path);
            if (fr == null || fr.Length == 0) return null;
            System.Array.Sort(fr, (a, b) => string.CompareOrdinal(a.name.PadLeft(40), b.name.PadLeft(40)));
            var go = new GameObject(System.IO.Path.GetFileName(path));
            go.transform.SetParent(root, false);
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = fr[0]; sr.sortingOrder = order;
            if (fr.Length > 1 && fps > 0f) go.AddComponent<FrameLoop>().Init(fr, fps);
            return go;
        }

        /// <summary>The creatures of the mire and its mother.</summary>
        void Populate()
        {
            var a = GameAssets.I;
            if (a == null) return;
            var s = GameManager.State;
            (string type, int x, int y)[] residents =
            {
                ("SlimeGreen", 36, 44), ("BloodToxic", 30, 30), ("BloodToxic", 46, 28), ("SlimeGreen", 40, 34),
                ("BloodToxic", 11, 27), ("SlimeGreen", 14, 32), ("Bat", 63, 29), ("BloodToxic", 65, 33), ("Bat", 38, 21),
            };
            foreach (var (type, x, y) in residents)
            {
                var prefab = a.EnemyPrefab(CaveForms.Pick(type, x, y));
                if (prefab == null || At(x, y) != '.') continue;
                var go = Instantiate(prefab, World(x, y), Quaternion.identity, transform);
                var e = go.GetComponent<EnemyController>();
                if (e) e.activeAt = ActiveTime.Always;
            }
            if (s != null && s.Has(BossFlag)) return;
            var bp = a.EnemyPrefab("BloodToxic");
            if (bp == null) return;
            var boss = Instantiate(bp, World(BossCell.x, BossCell.y), Quaternion.identity, transform);
            var be = boss.GetComponent<EnemyController>();
            if (be == null || !CaveBoss.Setup(be, CaveBoss.GuardianPrefix + BossCave)) { Destroy(boss); return; }
            boss.name = "VERMIS";
            foreach (var r in boss.GetComponentsInChildren<SpriteRenderer>()) if (r.sortingOrder >= 0) r.color = new Color(0.7f, 1f, 0.55f);
            boss.AddComponent<SwampQueen>();
        }
    }

    /// <summary>A door made at runtime (the Sunken Mire's mouth and its exit): E to go through.</summary>
    public class CaveDoor : Interactable
    {
        protected override bool Cullable => true;
        public string label = "ENTRADA";
        public System.Action Use;
        public override void Interact(PlayerController p) { Use?.Invoke(); }
    }

    /// <summary>Plays a list of frames in a loop.</summary>
    public class FrameLoop : MonoBehaviour
    {
        Sprite[] _f; float _fps, _t; SpriteRenderer _sr;
        public void Init(Sprite[] f, float fps) { _f = f; _fps = fps; _sr = GetComponent<SpriteRenderer>(); _t = Random.value * f.Length; PerfCuller.Register(this); }
        void Update() { if (_f == null || _sr == null) return; _t += Time.deltaTime * _fps; _sr.sprite = _f[(int)_t % _f.Length]; }
    }
}
