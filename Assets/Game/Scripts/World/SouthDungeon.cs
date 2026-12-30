using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace WoodsGame
{
    /// <summary>The dungeons and castles of the Southern Lands (2026-12-07). Each one has a door in the world (a castle
    /// gate at the end of its road, or a rock mouth hidden in the wild behind its ring of rock and its guards) and an
    /// inside to the right of the new lands, carved into the world's terrain when the map loads and painted, lit,
    /// dressed and populated the first time the hero comes near. The dungeons are caverns joined by tunnels; the castles
    /// are nine stone halls around a throne room. Each has its own boss (CaveBoss) at the far end.
    /// The hidden dungeons are not on the map until you find them.</summary>
    public partial class SouthDungeon : MonoBehaviour
    {
        public static Vector2Int Size(string kind) => kind == "castle" ? new Vector2Int(88, 66) : kind == "sewer" ? new Vector2Int(76, 64) : new Vector2Int(76, 58);

        // ------------------------------------------------------------------ themes
        struct Theme
        {
            public Color32 floor, floor2, wall, moss, water, waterHi, torch;
            public bool lava, flagstones;
            public string[] residents, decor;
            public string boss, bossName; public int hp; public float scale; public Color tint; public string[] minions;
            public (string, int)[] trophies;
            public string mouth;   // cave mouth picture (dungeons)
        }
        static Color32 C(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);
        static readonly string[] Bones = { "CastleDecor/castle_bones", "CastleDecor/castle_skullpile", "CastleDecor/castle_skeleton", "CastleDecor/castle_bones" };
        static readonly string[] Hall = { "CastleDecor/castle_armor", "CastleDecor/castle_pike", "CastleDecor/castle_cage", "CastleDecor/castle_chains", "CastleDecor/castle_coffin", "CastleDecor/castle_altar" };

        static Theme Get(string theme)
        {
            if (SewerTheme(theme, out var sewer)) return sewer;
            switch (theme)
            {
                case "roots": return new Theme { floor = C(66, 50, 36), floor2 = C(78, 60, 42), wall = C(92, 68, 46), moss = C(58, 108, 40), torch = C(255, 160, 70),
                    residents = new[] { "Werewolf", "WolfWarrior", "GoblinShaman", "WolfWarrior" }, decor = Bones,
                    boss = "JefeUrsula", bossName = "ÚRSULA, LA LOBA DE LAS RAÍCES", hp = 95, scale = 1f, tint = new Color(0.8f, 1f, 0.7f),
                    minions = new[] { "WolfWarrior", "Werewolf" }, trophies = new[] { ("piel_lobo", 6), ("colmillo", 4), ("flor_luna", 2) }, mouth = "CaveMouth/cave_mouth_rock" };
                case "fungus": return new Theme { floor = C(50, 42, 62), floor2 = C(60, 50, 74), wall = C(76, 60, 92), moss = C(60, 160, 150), water = C(70, 150, 40), waterHi = C(170, 255, 110), torch = C(120, 200, 255),
                    residents = new[] { "SlimeGreen", "Tentacle", "Maw", "BloodToxic" }, decor = new[] { "CastleDecor/castle_bones", "CastleDecor/castle_vine_0", "CastleDecor/castle_vine_2" },
                    boss = "JefeMicelia", bossName = "MICELIA, LA ESPORA REINA", hp = 100, scale = 1f, tint = new Color(0.85f, 0.7f, 1f),
                    minions = new[] { "SlimeGreen", "BloodToxic" }, trophies = new[] { ("limo", 8), ("cristal", 3), ("ectoplasma", 2) }, mouth = "CaveMouth/cave_mouth_toxic" };
                case "mine": return new Theme { floor = C(86, 56, 42), floor2 = C(98, 64, 46), wall = C(122, 72, 50), moss = C(150, 110, 60), torch = C(255, 170, 80),
                    residents = new[] { "GoblinAxe", "Orc", "OrcBerserker", "GoblinShaman" }, decor = new[] { "CastleDecor/castle_bones", "CastleDecor/castle_chains", "CastleDecor/castle_pike" },
                    boss = "JefeKragg", bossName = "KRAGG, CAPATAZ DE ROCAROJA", hp = 105, scale = 1f, tint = new Color(1f, 0.75f, 0.6f),
                    minions = new[] { "GoblinAxe", "Orc" }, trophies = new[] { ("hierro", 8), ("plata", 5), ("oreja_goblin", 3) }, mouth = "CaveMouth/cave_mouth_rock" };
                case "crypt": return new Theme { floor = C(62, 64, 74), floor2 = C(70, 72, 84), wall = C(92, 94, 108), moss = C(150, 170, 196), torch = C(140, 210, 255), flagstones = true,
                    residents = new[] { "SkeletonWarrior", "Reaper", "Skeleton", "SkeletonSpear" }, decor = new[] { "CastleDecor/castle_coffin", "CastleDecor/castle_skullpile", "CastleDecor/castle_candles_anim_18x20", "CastleDecor/castle_bones" },
                    boss = "JefeReyBruma", bossName = "EL REY DE BRUMA", hp = 115, scale = 1f, tint = new Color(0.7f, 0.85f, 1f),
                    minions = new[] { "SkeletonWarrior", "Reaper" }, trophies = new[] { ("filacteria", 2), ("ectoplasma", 4), ("plata", 5) }, mouth = "CaveMouth/cave_mouth_ice" };
                case "tide": return new Theme { floor = C(58, 72, 78), floor2 = C(66, 82, 88), wall = C(70, 92, 98), moss = C(60, 124, 110), water = C(36, 104, 168), waterHi = C(120, 210, 255), torch = C(120, 230, 255),
                    residents = new[] { "OrcCorsair", "GoblinViking", "SlimeGreen", "OrcCorsair" }, decor = new[] { "CastleDecor/castle_bones", "CastleDecor/castle_chains", "CastleDecor/castle_cage" },
                    boss = "JefeEscamas", bossName = "ESCAMAS, CAPITÁN DE LAS MAREAS", hp = 100, scale = 1f, tint = new Color(0.65f, 1f, 0.95f),
                    minions = new[] { "OrcCorsair", "GoblinViking" }, trophies = new[] { ("plata", 6), ("aceite_fuego", 2), ("bomba", 3) }, mouth = "CaveMouth/cave_mouth_rock" };
                case "hive": return new Theme { floor = C(86, 72, 38), floor2 = C(98, 82, 44), wall = C(124, 98, 50), moss = C(200, 160, 60), water = C(170, 110, 20), waterHi = C(255, 200, 80), torch = C(255, 200, 90),
                    residents = new[] { "Bat", "BloodToxic", "EyeWatcher", "Bat" }, decor = new[] { "CastleDecor/castle_bones", "CastleDecor/castle_cobweb_l", "CastleDecor/castle_cobweb_r", "CastleDecor/castle_skullpile" },
                    boss = "JefeReinaEscarabajo", bossName = "LA REINA ESCARABAJO", hp = 110, scale = 1f, tint = new Color(1f, 0.85f, 0.4f),
                    minions = new[] { "Bat", "BloodToxic" }, trophies = new[] { ("sangre", 4), ("cristal", 4), ("colmillo", 3) }, mouth = "CaveMouth/cave_mouth_rock" };
                // the castles
                case "jungle": return new Theme { floor = C(92, 98, 76), floor2 = C(100, 108, 82), wall = C(110, 118, 92), moss = C(62, 120, 46), water = C(40, 110, 90), waterHi = C(120, 220, 170), torch = C(255, 170, 70), flagstones = true,
                    residents = new[] { "WolfWarrior", "GoblinShaman", "Werewolf", "Minotaur" }, decor = Hall,
                    boss = "JefeItzama", bossName = "ITZAMÁ, EL SACERDOTE JAGUAR", hp = 270, scale = 1f, tint = new Color(0.85f, 1f, 0.6f),
                    minions = new[] { "WolfWarrior", "GoblinShaman" }, trophies = new[] { ("plata", 8), ("cristal", 5), ("flor_luna", 4) } };
                case "obsidian": return new Theme { floor = C(40, 32, 50), floor2 = C(48, 38, 60), wall = C(60, 48, 76), moss = C(150, 60, 40), water = C(220, 90, 20), waterHi = C(255, 200, 80), torch = C(255, 120, 50), lava = true, flagstones = true,
                    residents = new[] { "DemonAxe", "FlameSkull", "Demon", "ImpBlade" }, decor = Hall,
                    boss = "JefeArconte", bossName = "EL ARCONTE DE OBSIDIANA", hp = 340, scale = 1f, tint = new Color(1f, 0.8f, 0.8f),
                    minions = new[] { "DemonAxe", "FlameSkull" }, trophies = new[] { ("obsidiana", 6), ("nucleo", 3), ("brasa", 6) } };
                case "frost": return new Theme { floor = C(150, 160, 178), floor2 = C(160, 170, 188), wall = C(176, 188, 206), moss = C(220, 235, 250), water = C(110, 170, 220), waterHi = C(220, 245, 255), torch = C(140, 210, 255), flagstones = true,
                    residents = new[] { "OrcFrost", "SkeletonWarrior", "WolfWarrior", "Reaper" }, decor = Hall,
                    boss = "JefeDamaBruma", bossName = "LA DAMA DE BRUMAGRIS", hp = 320, scale = 1f, tint = new Color(0.7f, 0.9f, 1f),
                    minions = new[] { "SkeletonWarrior", "OrcFrost" }, trophies = new[] { ("corazon_escarcha", 4), ("cristal", 6), ("plata", 6) } };
                default: return new Theme { floor = C(150, 112, 112), floor2 = C(160, 120, 120), wall = C(196, 140, 146), moss = C(70, 150, 140), water = C(40, 120, 170), waterHi = C(130, 220, 255), torch = C(120, 230, 255), flagstones = true,
                    residents = new[] { "OrcCorsair", "GoblinViking", "Tentacle", "OrcCorsair" }, decor = Hall,
                    boss = "OrcChieftain", bossName = "EL LEVIATÁN DEL CORAL", hp = 330, scale = 1f, tint = new Color(0.65f, 1f, 0.95f),
                    minions = new[] { "OrcCorsair", "GoblinViking" }, trophies = new[] { ("plata", 9), ("bomba", 4), ("aceite_fuego", 3) } };
            }
        }

        // ------------------------------------------------------------------ layouts
        static readonly Dictionary<string, char[,]> _layouts = new Dictionary<string, char[,]>();
        static readonly Dictionary<string, (Vector2Int entry, Vector2Int boss)> _marks = new Dictionary<string, (Vector2Int, Vector2Int)>();

        public static char LayoutAt(SouthLands.PlaceInfo p, int x, int y)
        {
            var m = Layout(p);
            return x < 0 || y < 0 || y >= m.GetLength(0) || x >= m.GetLength(1) ? '#' : m[y, x];
        }

        static int _seed = -1;
        /// <summary>The seed of this game (v2.0): every world has its own dungeons.</summary>
        static int WorldSeed => GameManager.State == null ? 0 : WorldEvents.Seed;

        /// <summary>The plan of a place in this world. A plan whose lair cannot be reached on foot is thrown away.</summary>
        static char[,] Layout(SouthLands.PlaceInfo p)
        {
            if (_seed != WorldSeed) { _layouts.Clear(); _marks.Clear(); _seed = WorldSeed; }
            if (_layouts.TryGetValue(p.id, out var have)) return have;
            for (int k = 0; k < 40; k++) { var m = Carve(p, _seed * 31 + k); if (Reaches(m, _marks[p.id].entry, _marks[p.id].boss) && (p.kind != "sewer" || Locked(p.id, m))) return m; }
            Debug.LogError("SouthDungeon: no way to the lair of " + p.id);
            return _layouts[p.id];
        }

        public static bool Reaches(char[,] m, Vector2Int a, Vector2Int b)
        {
            int H = m.GetLength(0), W = m.GetLength(1); var seen = new bool[H, W]; var q = new Queue<Vector2Int>();
            if (m[a.y, a.x] != '.' || m[b.y, b.x] != '.') return false;
            q.Enqueue(a); seen[a.y, a.x] = true;
            // two cells of room: the hero is not a thread
            bool Wide(int x, int y) => m[y, x] == '.' && (m[y, x - 1] == '.' || m[y, x + 1] == '.') && (m[y - 1, x] == '.' || m[y + 1, x] == '.');
            while (q.Count > 0)
            {
                var c = q.Dequeue(); if (c == b) return true;
                foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    var n = c + d; if (n.x < 1 || n.y < 1 || n.x >= W - 1 || n.y >= H - 1 || seen[n.y, n.x] || !Wide(n.x, n.y)) continue;
                    seen[n.y, n.x] = true; q.Enqueue(n);
                }
            }
            return false;
        }

        /// <summary>For tests: the plan, its door and its lair.</summary>
        public static (char[,] map, Vector2Int entry, Vector2Int boss) Plan(SouthLands.PlaceInfo p) { var m = Layout(p); return (m, _marks[p.id].entry, _marks[p.id].boss); }

        static char[,] Carve(SouthLands.PlaceInfo p, int seed)
        {
            var size = Size(p.kind);
            int W = size.x, H = size.y;
            var m = new char[H, W];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) m[y, x] = '#';
            var rng = new System.Random(Key(p.id) ^ seed);
            var th = Get(p.theme);
            bool wet = th.water.a > 0;
            Vector2Int entry, boss;
            void Fill(int x0, int y0, int x1, int y1, char c) { for (int y = Mathf.Max(1, y0); y <= Mathf.Min(H - 2, y1); y++) for (int x = Mathf.Max(1, x0); x <= Mathf.Min(W - 2, x1); x++) m[y, x] = c; }
            if (p.kind == "sewer") CarveSewer(p.id, m, rng, out entry, out boss);
            else if (p.kind == "castle")
            {
                // nine halls (3 x 3), the throne room across the top middle, corridors between them
                int cw = (W - 4) / 3, ch = (H - 4) / 3;
                var rooms = new RectInt[3, 3];
                for (int j = 0; j < 3; j++)
                    for (int i = 0; i < 3; i++)
                    {
                        int x0 = 2 + i * cw + 2, y0 = 2 + j * ch + 2, x1 = 2 + (i + 1) * cw - 3, y1 = 2 + (j + 1) * ch - 3;
                        if (j == 0 && i == 1) { x0 -= 4; x1 += 4; y0 -= 1; }
                        rooms[i, j] = new RectInt(x0, y0, x1 - x0, y1 - y0);
                        Fill(x0, y0, x1, y1, '.');
                    }
                void Door(RectInt a, RectInt b)
                {
                    Vector2Int ca = Vector2Int.RoundToInt(a.center), cb = Vector2Int.RoundToInt(b.center);
                    if (Mathf.Abs(ca.x - cb.x) > Mathf.Abs(ca.y - cb.y)) Fill(Mathf.Min(ca.x, cb.x), ca.y - 1, Mathf.Max(ca.x, cb.x), ca.y + 1, '.');
                    else Fill(ca.x - 1, Mathf.Min(ca.y, cb.y), ca.x + 1, Mathf.Max(ca.y, cb.y), '.');
                }
                // a winding way: up the middle is barred, you must go round
                // (v2.0) another maze in every world: a random tree over the nine halls, and a shortcut or two. The throne
                // room has a single way in
                var way = new List<(Vector2Int a, Vector2Int b)>();
                for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++)
                {
                    if (i < 2 && j > 0) way.Add((new Vector2Int(i, j), new Vector2Int(i + 1, j)));
                    if (j == 1 || j == 0 && i != 1) way.Add((new Vector2Int(i, j), new Vector2Int(i, j + 1)));
                }
                for (int k = way.Count - 1; k > 0; k--) { int o = rng.Next(k + 1); (way[k], way[o]) = (way[o], way[k]); }
                var team = new int[9]; for (int k = 0; k < 9; k++) team[k] = k;
                int extra = rng.Next(2); bool straight = false;
                foreach (var (ca, cb) in way)
                {
                    int ta = team[ca.y * 3 + ca.x], tb = team[cb.y * 3 + cb.x];
                    if (ta == tb && extra-- <= 0) continue;
                    for (int k = 0; k < 9; k++) if (team[k] == tb) team[k] = ta;
                    Door(rooms[ca.x, ca.y], rooms[cb.x, cb.y]); straight |= ca.x == 1 && cb.x == 1;
                }
                var last = straight ? rng.Next(2) * 2 : rng.Next(3);        // never straight up from the door to the throne
                Door(last == 0 ? rooms[0, 0] : last == 1 ? rooms[1, 1] : rooms[2, 0], rooms[1, 0]);
                // pillars, and pools (water or lava) in the side halls
                for (int j = 0; j < 3; j++)
                    for (int i = 0; i < 3; i++)
                    {
                        var r = rooms[i, j]; int sx = 5 + rng.Next(3), sy = 4 + rng.Next(2);
                        for (int y = r.yMin + 2; y < r.yMax - 1; y += sy)
                            for (int x = r.xMin + 2; x < r.xMax - 1; x += sx)
                                if (Mathf.Abs(x - r.center.x) > 2.5f && Mathf.Abs(y - r.center.y) > 1.5f) m[y, x] = '#';
                        if (wet && (i != 1) && j < 2)
                        {
                            int px = Mathf.RoundToInt(r.center.x), py = Mathf.RoundToInt(r.center.y);
                            Fill(px - 3, py - 1, px + 3, py + 1, '~');
                        }
                    }
                entry = new Vector2Int(Mathf.RoundToInt(rooms[1, 2].center.x), rooms[1, 2].yMax - 1);
                boss = new Vector2Int(Mathf.RoundToInt(rooms[1, 0].center.x), rooms[1, 0].yMin + 3);
                Fill(entry.x - 1, entry.y, entry.x + 1, H - 2, '.');
            }
            else
            {
                // caverns joined by winding tunnels, the lair at the top
                void Room(float cx, float cy, float rx, float ry, char c)
                {
                    float seed = (float)rng.NextDouble() * 50f;
                    for (int y = 1; y < H - 1; y++)
                        for (int x = 1; x < W - 1; x++)
                        {
                            float n = Mathf.PerlinNoise(x * 0.33f + seed, y * 0.33f + seed) * 0.45f;
                            if (((x - cx) / rx) * ((x - cx) / rx) + ((y - cy) / ry) * ((y - cy) / ry) < 0.8f + n) m[y, x] = c;
                        }
                }
                void Tunnel(Vector2 a, Vector2 b, float w)
                {
                    int steps = Mathf.CeilToInt(Vector2.Distance(a, b) * 2f);
                    for (int i = 0; i <= steps; i++)
                    {
                        Vector2 q = Vector2.Lerp(a, b, i / (float)steps) + new Vector2(Mathf.Sin(i * 0.37f) * 1.2f, Mathf.Cos(i * 0.29f) * 0.7f);
                        for (int y = Mathf.FloorToInt(q.y - w); y <= Mathf.CeilToInt(q.y + w); y++)
                            for (int x = Mathf.FloorToInt(q.x - w); x <= Mathf.CeilToInt(q.x + w); x++)
                                if (x > 0 && y > 0 && x < W - 1 && y < H - 1 && (x - q.x) * (x - q.x) + (y - q.y) * (y - q.y) <= w * w) m[y, x] = '.';
                    }
                }
                var pts = new List<Vector2> { new Vector2(W / 2, H - 8) };
                Room(W / 2, H - 8, 7, 4.5f, '.');
                int n = 3 + rng.Next(3), flip = rng.Next(2);                     // three to five caverns, starting left or right
                for (int k = 0; k < n; k++)
                {
                    float y = H - 18 - k * (H - 30) / (float)n;
                    float x = (k + flip) % 2 == 0 ? 14 + (float)rng.NextDouble() * 16 : W - 30 + (float)rng.NextDouble() * 16;
                    Room(x, y, 8 + (float)rng.NextDouble() * 4, 4.5f + (float)rng.NextDouble() * 2, '.');
                    pts.Add(new Vector2(x, y));
                }
                Room(W / 2, 10, 14, 6.5f, '.');
                pts.Add(new Vector2(W / 2, 10));
                for (int k = 0; k + 1 < pts.Count; k++) Tunnel(pts[k], pts[k + 1], 1.5f);
                // a dead-end grotto with a treasure, off the second cavern
                Vector2 side = new Vector2(W / 2, (pts[2].y + pts[3].y) / 2f);
                Room(side.x, side.y, 5, 3.5f, '.'); Tunnel(pts[2], side, 1.2f);
                // sometimes a second one, or a loop that cuts the way short
                if (rng.Next(2) == 0) { var far = new Vector2(pts[3].x < W / 2f ? W - 12 : 12, pts[3].y); Room(far.x, far.y, 5, 3.2f, '.'); Tunnel(pts[3], far, 1.3f); }
                if (rng.Next(3) == 0) Tunnel(pts[1], pts[3], 1.3f);
                if (wet) { Room(pts[2].x, pts[2].y, 3.5f, 1.6f, '~'); Room(pts[4].x, pts[4].y, 3f, 1.4f, '~'); }
                for (int pass = 0; pass < 2; pass++)
                    for (int y = 1; y < H - 1; y++)
                        for (int x = 1; x < W - 1; x++)
                        {
                            int rock = 0;
                            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (m[y + dy, x + dx] == '#') rock++;
                            if (m[y, x] == '#' && rock <= 3) m[y, x] = '.';
                            else if (m[y, x] == '.' && rock >= 7) m[y, x] = '#';
                        }
                entry = new Vector2Int(W / 2, H - 7);
                boss = new Vector2Int(W / 2, 9);
                Fill(entry.x - 1, entry.y, entry.x + 1, H - 3, '.');
            }
            _layouts[p.id] = m;
            _marks[p.id] = (entry, boss);
            return m;
        }

        // ------------------------------------------------------------------ in the world
        SouthLands.PlaceInfo _p;
        WorldInfo _wi;
        Theme _th;
        bool _built, _guarded, _found;
        Vector2 _door, _inside, _outside;
        string FoundFlag => "found_" + _p.id;
        string BossKey => _p.name;

        public static void Create(Transform parent, SouthLands.PlaceInfo p, WorldInfo wi)
        {
            var go = new GameObject("South_" + p.id);
            go.transform.SetParent(parent, false);
            var d = go.AddComponent<SouthDungeon>();
            d._p = p; d._wi = wi; d._th = Get(p.theme);
            Layout(p);
            CaveBoss.Bosses[p.name] = new CaveBoss.Def
            {
                flag = "boss_S_" + p.id, name = d._th.bossName, hp = d._th.hp, dmgAdd = p.kind == "castle" ? 5 : 3, scale = d._th.scale,
                glow = JefeDB.Get(d._th.boss)?.c ?? d._th.tint, minions = d._th.minions, trophies = d._th.trophies,
            };
        }

        Vector2 Cell(int lx, int ly) => SouthLands.World(_p.inside.x + lx, _p.inside.y + ly);
        Rect Area => new Rect(_p.inside.x, -(_p.inside.y + _p.inside.height), _p.inside.width, _p.inside.height);
        char At(int x, int y) => LayoutAt(_p, x, y);

        void Start()
        {
            _door = SouthLands.World(_p.x, _p.r) + new Vector2(0, -0.5f);
            _outside = _door + Vector2.down * 1.6f;
            var marks = _marks[_p.id];
            _inside = Cell(marks.entry.x, marks.entry.y);
            var go = new GameObject("Entrance_" + _p.id);
            go.transform.SetParent(transform, false);
            go.transform.position = _door;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            if (_p.kind == "castle")
            {
                // v2.0: a real fortress in the stone of its land (CastleKeeps), not the little gate picture
                char stone = _p.theme == "jungle" ? 'b' : _p.theme == "obsidian" ? 'g' : _p.theme == "frost" ? 'e' : 'j';
                CastleKeeps.Keep(go.transform, stone, _door, _th.torch);
                foreach (float side in new[] { -1f, 1f })
                    CastleKeeps.Put(go.transform, CastleKeeps.Art(stone + "_tower"), _door + new Vector2(side * 7.2f, -5f), new Vector2(2.8f, 1.5f), 0.75f);
                LightGlow.Attach(go.transform, new Vector2(0, 2.4f), 3.4f, _th.torch, 0.7f);
            }
            else if (Sewer) SewerMouth(go, sr);
            else
            {
                sr.sprite = Resources.Load<Sprite>(_th.mouth);
                sr.color = Color.Lerp(Color.white, _th.tint, 0.3f);
                foreach (float side in new[] { -1f, 1f })
                {
                    var bc = go.AddComponent<BoxCollider2D>(); bc.size = new Vector2(1.4f, 1.6f); bc.offset = new Vector2(side * 2.1f, 0.9f);
                }
                LightGlow.Attach(go.transform, new Vector2(0, 1f), 2.4f, _th.torch, 0.6f);
            }
            var door = go.AddComponent<CaveDoor>();
            door.label = _p.name; door.promptHeight = 2.4f;
            door.Use = () => { Build(); GameManager.TravelTo(_inside, Vector2.up, _p.name, "TIERRAS DEL SUR"); };
            _found = GameManager.State != null && GameManager.State.Has(FoundFlag);
            if (_p.kind == "castle" || _found) Reveal(false);
        }

        void Reveal(bool announce)
        {
            _found = true;
            var e = transform.Find("Entrance_" + _p.id);
            if (e != null && e.GetComponent<WorldPOI>() == null)
            {
                var poi = e.gameObject.AddComponent<WorldPOI>(); poi.poiName = _p.name; poi.kind = _p.kind == "castle" ? "tower" : "dungeon";
            }
            if (announce)
            {
                GameManager.State.Set(FoundFlag);
                UIRoot.TitleCard(_p.name, "HAS ENCONTRADO UN LUGAR OCULTO");
                Sfx.Jingle("discover");
            }
        }

        void Update()
        {
            var pl = PlayerController.Current;
            if (pl == null) return;
            Vector2 at = pl.transform.position;
            float d = Vector2.Distance(at, _door);
            if (!_found && d < 9f) Reveal(true);
            if (!_guarded && d < 45f) SpawnGuards();
            if (!_built && (d < 40f || Area.Contains(at))) Build();
        }

        // ------------------------------------------------------------------ the guards at the door
        void SpawnGuards()
        {
            _guarded = true;
            var a = GameAssets.I;
            if (a == null) return;
            foreach (var g in SouthLands.Guards)
            {
                if (g.place != _p.id) continue;
                var prefab = a.EnemyPrefab(g.type);
                if (prefab == null) continue;
                var pos = new Vector2(g.x + 0.5f, -0.5f - g.r);
                if (_wi != null && !_wi.Walkable(pos)) continue;
                var go = Instantiate(prefab, pos, Quaternion.identity, transform);
                var e = go.GetComponent<EnemyController>();
                if (e == null) continue;
                e.activeAt = ActiveTime.Always;
                if (g.elite) e.Setup(_p.kind == "castle" ? EnemyRank.Elite : EnemyRank.Champion, Mathf.Max(3, GameManager.State.Threat), false);
                else e.Setup(EnemyRank.Normal, Mathf.Max(3, GameManager.State.Threat), false);
            }
        }

        // ------------------------------------------------------------------ the inside
        void Build()
        {
            if (_built) return;
            _built = true;
            Paint();
            Collide();
            Dress();
            Populate();
            // a game saved here before the world had its own dungeons may wake up inside the rock
            var hero = PlayerController.Current;
            if (hero != null && Area.Contains(hero.transform.position) && !_wi.Walkable(hero.transform.position)) GameManager.TravelTo(_inside, Vector2.up, _p.name, "TIERRAS DEL SUR");
        }

        /// <summary>The same number for a name on every machine.</summary>
        static int Key(string id) { int h = 17; foreach (char c in id) h = h * 31 + c; return h; }

        static uint Hash(int x, int y) { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); }

        static Color32 Shade(Color32 c, float k) => new Color32((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), 255);

        void Paint()
        {
            if (Sewer) { PaintSewer(); return; }
            const int P = 16;
            int W = _p.inside.width, H = _p.inside.height;
            int tw = W * P, th = H * P;
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[tw * th];
            for (int py = 0; py < th; py++)
            {
                int ly = H - 1 - py / P, iy = P - 1 - py % P;
                for (int pxx = 0; pxx < tw; pxx++)
                {
                    int lx = pxx / P, ix = pxx % P;
                    char c = At(lx, ly);
                    uint h = Hash(pxx >> 1, py >> 1);
                    float n = (h % 1000) / 1000f;
                    Color32 col;
                    if (c == '.')
                    {
                        float big = Mathf.PerlinNoise(pxx * 0.02f, py * 0.02f);
                        col = Shade((h >> 3) % 3 == 0 ? _th.floor2 : _th.floor, 0.9f + 0.2f * big + 0.08f * n);
                        if (_th.flagstones)
                        {
                            int sx = (lx * P + ix + ((ly & 1) == 1 ? 8 : 0)) % 16, sy = (ly * P + iy) % 16;
                            if (sx == 0 || sy == 0) col = Shade(_th.floor, 0.6f);
                            else if (sx == 1 || sy == 1) col = Shade(col, 1.12f);
                        }
                        bool wallN = At(lx, ly - 1) == '#', wallW = At(lx - 1, ly) == '#', wallE = At(lx + 1, ly) == '#';
                        float moss = 0f;
                        if (wallN) moss = Mathf.Max(moss, 1f - iy / 8f);
                        if (wallW) moss = Mathf.Max(moss, 1f - ix / 6f);
                        if (wallE) moss = Mathf.Max(moss, (ix - 10) / 6f);
                        if (moss > 0 && n < moss * 0.7f) col = Shade(_th.moss, 0.8f + 0.3f * n);
                        if ((h >> 10) % 97 == 0) col = Shade(_th.floor, 1.4f);
                        if (wallN && iy < 2) col = C(16, 14, 18);
                    }
                    else if (c == '~')
                    {
                        float k = Mathf.PerlinNoise(pxx * 0.06f, py * 0.06f);
                        col = Shade(_th.water, 0.8f + 0.4f * k);
                        bool shore = At(lx, ly - 1) != '~' && iy < 3 || At(lx - 1, ly) != '~' && ix < 2 || At(lx + 1, ly) != '~' && ix > 13 || At(lx, ly + 1) != '~' && iy > 13;
                        if (shore) col = _th.waterHi; else if (n > 0.94f) col = _th.waterHi;
                    }
                    else
                    {
                        bool face = At(lx, ly + 1) != '#';
                        bool edge = false;
                        for (int dy = -1; dy <= 1 && !edge; dy++) for (int dx = -1; dx <= 1 && !edge; dx++) if (At(lx + dx, ly + dy) != '#') edge = true;
                        if (face)
                        {
                            float k = Mathf.PerlinNoise(pxx * 0.12f, py * 0.3f);
                            col = Shade(_th.wall, 0.75f + 0.35f * k + 0.1f * n);
                            if (_th.flagstones && ((iy % 5) == 4 || ((pxx + (iy / 5) * 4) % 9) == 0)) col = Shade(_th.wall, 0.6f);
                            if (iy < 2) col = Shade(_th.wall, 1.35f);
                            if (iy > 13) col = Shade(_th.wall, 0.45f);
                            if (iy < 5 && n < 0.14f) col = _th.moss;
                        }
                        else if (edge) col = (h % 7 == 0) ? Shade(_th.wall, 0.4f) : Shade(_th.wall, 0.28f);
                        else col = new Color32(0, 0, 0, 0);
                    }
                    px[py * tw + pxx] = col;
                }
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            var go = new GameObject("Ground_" + _p.id);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(_p.inside.x, -(_p.inside.y + H), 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, tw, th), Vector2.zero, P);
            sr.sortingOrder = -100;
            if (_th.lava || (_th.water.a > 0 && _p.theme == "fungus"))
                foreach (var w in WaterCells()) if (Hash(w.x, w.y) % 6 == 0)
                    LightGlow.Attach(go.transform, Cell(w.x, w.y) - (Vector2)go.transform.position, 2f, _th.waterHi, 0.5f);
        }

        IEnumerable<Vector2Int> WaterCells()
        {
            for (int y = 0; y < _p.inside.height; y++) for (int x = 0; x < _p.inside.width; x++) if (At(x, y) == '~') yield return new Vector2Int(x, y);
        }

        void Collide()
        {
            int layer = 0;
            foreach (var t in FindObjectsByType<Tilemap>(FindObjectsInactive.Exclude))
                if (t.gameObject.name == "Collision") { layer = t.gameObject.layer; break; }
            var grid = new GameObject("Grid_" + _p.id, typeof(Grid)).transform;
            grid.SetParent(transform, false);
            var go = new GameObject("collision"); go.layer = layer; go.transform.SetParent(grid, false);
            var tm = go.AddComponent<Tilemap>();
            var cells = new List<Vector3Int>();
            for (int y = -1; y <= _p.inside.height; y++)
                for (int x = -1; x <= _p.inside.width; x++)
                {
                    char c = At(x, y);
                    if (c == '.') continue;
                    bool touches = c == '~';
                    for (int dy = -1; dy <= 1 && !touches; dy++) for (int dx = -1; dx <= 1 && !touches; dx++) if (At(x + dx, y + dy) == '.') touches = true;
                    if (touches) cells.Add(new Vector3Int(_p.inside.x + x, -1 - (_p.inside.y + y), 0));
                }
            var tile = ScriptableObject.CreateInstance<Tile>(); tile.colliderType = Tile.ColliderType.Grid;
            var tiles = new TileBase[cells.Count];
            for (int i = 0; i < tiles.Length; i++) tiles[i] = tile;
            tm.SetTiles(cells.ToArray(), tiles);
            var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Static;
            var tc = go.AddComponent<TilemapCollider2D>(); tc.compositeOperation = Collider2D.CompositeOperation.Merge;
            go.AddComponent<CompositeCollider2D>().geometryType = CompositeCollider2D.GeometryType.Polygons;
        }

        bool Open(int x, int y, int r)
        {
            for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++) if (At(x + dx, y + dy) != '.') return false;
            return true;
        }

        GameObject Put(Transform root, string path, Vector2 at, int order, float fps)
        {
            var fr = SouthLands.Art(path);
            if (fr == null || fr.Length == 0) return null;
            var go = new GameObject(System.IO.Path.GetFileName(path));
            go.transform.SetParent(root, false);
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = fr[0]; sr.sortingOrder = order; sr.spriteSortPoint = SpriteSortPoint.Pivot;
            if (fr.Length > 1 && fps > 0f) go.AddComponent<FrameLoop>().Init(fr, fps);
            return go;
        }

        void Dress()
        {
            if (Sewer) { DressSewer(); return; }
            var root = new GameObject("Decor_" + _p.id).transform;
            root.SetParent(transform, false);
            var rng = new System.Random(Key(_p.id) ^ WorldSeed * 17 ^ 77);
            int W = _p.inside.width, H = _p.inside.height;
            int since = 4;
            for (int y = 2; y < H - 2; y++)
                for (int x = 2; x < W - 2; x++)
                {
                    if (At(x, y) != '.' || At(x, y - 1) != '#' || At(x, y - 2) != '#') continue;
                    if (++since < 6 || rng.NextDouble() < 0.35) continue;
                    since = 0;
                    var t = Put(root, "CastleDecor/castle_torch_anim_16x32", Cell(x, y) + new Vector2(0, 0.55f), -8, 8f);
                    if (t) LightGlow.Attach(t.transform, new Vector2(0, 1.2f), 3.8f, _th.torch, 0.8f, true);
                }
            for (int i = 0, tries = 0; i < (_p.kind == "castle" ? 34 : 24) && tries < 900; tries++)
            {
                int x = rng.Next(2, W - 2), y = rng.Next(2, H - 2);
                if (!Open(x, y, 1)) continue;
                var marks = _marks[_p.id];
                if ((new Vector2Int(x, y) - marks.entry).sqrMagnitude < 16 || (new Vector2Int(x, y) - marks.boss).sqrMagnitude < 25) continue;
                string s = _th.decor[rng.Next(_th.decor.Length)];
                var d = Put(root, s, Cell(x, y), s.Contains("bones") || s.Contains("blood") ? -50 : 0, 6f);
                if (d && !s.Contains("bones") && !s.Contains("vine") && !s.Contains("cobweb"))
                {
                    var bc = d.AddComponent<BoxCollider2D>(); bc.size = new Vector2(0.8f, 0.5f); bc.offset = new Vector2(0, 0.25f);
                }
                if (d && s.Contains("candles")) LightGlow.Attach(d.transform, new Vector2(0, 0.6f), 2.2f, _th.torch, 0.6f, true);
                i++;
            }
            // the way out: a shaft of light
            var marksE = _marks[_p.id];
            Vector2 exit = Cell(marksE.entry.x, Mathf.Min(H - 3, marksE.entry.y + 3));
            var ex = new GameObject("Exit_" + _p.id);
            ex.transform.SetParent(root, false);
            ex.transform.position = exit;
            var lsr = ex.AddComponent<SpriteRenderer>();
            lsr.sprite = TownLife.Pixels(new[] { "o..o", "####", "o..o", "o..o", "####", "o..o", "o..o", "####", "o..o" }, new Color32(150, 110, 70, 255), new Vector2(0.5f, 0f));
            lsr.sortingOrder = -8;
            LightGlow.Attach(ex.transform, new Vector2(0, 0.6f), 3.2f, new Color(1f, 0.97f, 0.85f), 0.9f, true);
            var door = ex.AddComponent<CaveDoor>(); door.promptHeight = 1.1f; door.label = "SALIDA";
            string region = SouthLands.Names.TryGetValue(SouthLands.TerrainRegion(_p.x, _p.r), out var rn) ? rn : "TIERRAS DEL SUR";
            door.Use = () => GameManager.TravelTo(_outside, Vector2.down, region, "");
            // a treasure in the hidden grotto
            var chestArt = SouthLands.Art("South/Props/chest_anim_16x16");
            if (chestArt != null && chestArt.Length > 0)
                for (int tries = 0; tries < 300; tries++)
                {
                    int x = rng.Next(4, W - 4), y = rng.Next(H / 3, H - 10);
                    if (!Open(x, y, 1)) continue;
                    var cg = new GameObject("Chest"); cg.transform.SetParent(root, false); cg.transform.position = Cell(x, y);
                    var csr = cg.AddComponent<SpriteRenderer>(); csr.sprite = chestArt[0]; csr.spriteSortPoint = SpriteSortPoint.Pivot;
                    var bc = cg.AddComponent<BoxCollider2D>(); bc.size = new Vector2(0.85f, 0.55f); bc.offset = new Vector2(0, 0.3f);
                    var chest = cg.AddComponent<Chest>(); chest.frames = chestArt; chest.coins = 40 + rng.Next(40); chest.potions = 2;
                    break;
                }
        }

        void Populate()
        {
            var a = GameAssets.I;
            if (a == null) return;
            var rng = new System.Random(Key(_p.id) ^ WorldSeed * 17 ^ 991);
            int W = _p.inside.width, H = _p.inside.height;
            var marks = _marks[_p.id];
            int want = _p.kind == "castle" ? 26 : 16;
            for (int i = 0, tries = 0; i < want && tries < 1200; tries++)
            {
                int x = rng.Next(3, W - 3), y = rng.Next(3, H - 6);
                if (!Open(x, y, 1) || (new Vector2Int(x, y) - marks.entry).sqrMagnitude < 64 || (new Vector2Int(x, y) - marks.boss).sqrMagnitude < 36) continue;
                string beast = rng.Next(100) < 25 ? BeastDB.Keep(_p.region, rng.NextDouble()) : null;      // some beasts of the land above came down
                var prefab = a.EnemyPrefab(beast ?? CaveForms.Pick(_th.residents[rng.Next(_th.residents.Length)], x, y));
                if (prefab == null) continue;
                var go = Instantiate(prefab, Cell(x, y), Quaternion.identity, transform);
                var e = go.GetComponent<EnemyController>();
                if (e)
                {
                    e.activeAt = ActiveTime.Always;
                    var rank = rng.NextDouble() < (_p.kind == "castle" ? 0.22 : 0.15) ? EnemyRank.Elite : EnemyRank.Normal;
                    e.Setup(rank, Mathf.Max(4, GameManager.State.Threat), false);
                }
                i++;
            }
            var s = GameManager.State;
            if (s != null && s.Has("boss_S_" + _p.id)) return;
            var bp = a.EnemyPrefab(_th.boss);
            if (bp == null) return;
            var boss = Instantiate(bp, Cell(marks.boss.x, marks.boss.y), Quaternion.identity, transform);
            var be = boss.GetComponent<EnemyController>();
            if (be == null || !CaveBoss.Setup(be, CaveBoss.GuardianPrefix + BossKey)) { Destroy(boss); return; }
            if (!JefeDB.Is(_th.boss)) foreach (var r in boss.GetComponentsInChildren<SpriteRenderer>()) if (r.sortingOrder >= 0) r.color = _th.tint;
            if (_p.theme == "fungus") boss.AddComponent<SwampQueen>();
        }
    }
}
