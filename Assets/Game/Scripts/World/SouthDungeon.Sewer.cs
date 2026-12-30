using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The sewers (2026-12-29): a kind of dungeon of its own. Galleries with a canal down the middle, planks to cross it, pipes that pour, a vault shut by a gate
    /// whose lever is somewhere else, and a beast at the end. Four of them (poison, clean cistern, foundry of lava, dirty water) and four plans that
    /// each world shuffles. The art: Resources/Cloaca, drawn by Tools/ArtGen2/cloacas.py.</summary>
    public partial class SouthDungeon
    {
        class Vault { public Vector2Int gate, chest, lever; }
        static readonly Dictionary<string, Dictionary<Vector2Int, bool>> _bridges = new Dictionary<string, Dictionary<Vector2Int, bool>>();      // cell -> crossed sideways?
        static readonly Dictionary<string, List<(Vector2Int a, Vector2Int b, int dir)>> _runs = new Dictionary<string, List<(Vector2Int, Vector2Int, int)>>();      // the canals, and which way each one runs
        static readonly Dictionary<string, Vault> _vaults = new Dictionary<string, Vault>();
        bool Sewer => _p.kind == "sewer"; string Look => _p.theme.Substring(6);      // sewer_verde -> verde

        static bool SewerTheme(string theme, out Theme t)
        {
            t = default; if (!theme.StartsWith("sewer_")) return false;
            t = new Theme { decor = Bones, tint = Color.white, scale = 1f };
            switch (theme)
            {
                case "sewer_verde": t.water = C(31, 90, 68); t.waterHi = C(116, 184, 108); t.torch = C(150, 240, 90); t.residents = new[] { "RataGigante", "SlimeGreen", "SapoVenenoso", "Bat" };
                    t.boss = "RataGigante"; t.bossName = "EL REY DE LAS RATAS"; t.hp = 100; t.scale = 1.5f; t.minions = new[] { "RataGigante", "SlimeGreen" }; t.trophies = new[] { ("limo", 6), ("colmillo", 4), ("plata", 4) }; break;
                case "sewer_azul": t.water = C(31, 100, 152); t.waterHi = C(116, 200, 232); t.torch = C(110, 200, 255); t.residents = new[] { "Tentacle", "ReptilPantano", "SkeletonWarrior", "Bat" };
                    t.boss = "CangrejoAcorazado"; t.bossName = "EL GUARDIÁN DE LA CISTERNA"; t.hp = 110; t.scale = 1.2f; t.minions = new[] { "Tentacle", "ReptilPantano" }; t.trophies = new[] { ("cristal", 5), ("plata", 5), ("ectoplasma", 2) }; break;
                case "sewer_lava": t.water = C(220, 84, 20); t.waterHi = C(255, 200, 80); t.torch = C(255, 140, 60); t.lava = true; t.residents = new[] { "FlameSkull", "ImpBlade", "GoblinAxe", "Bat" };
                    t.boss = "LavaGolem"; t.bossName = "EL FUNDIDOR"; t.hp = 130; t.scale = 1.1f; t.minions = new[] { "FlameSkull", "ImpBlade" }; t.trophies = new[] { ("hierro", 8), ("brasa", 5), ("obsidiana", 3) }; break;
                default: t.water = C(26, 76, 92); t.waterHi = C(104, 180, 184); t.torch = C(255, 180, 90); t.residents = new[] { "GoblinAxe", "Maw", "Skeleton", "Bat" };
                    t.boss = "GusanoArena"; t.bossName = "EL DEVORADOR DEL POZO"; t.hp = 115; t.scale = 1.2f; t.minions = new[] { "Maw", "GoblinAxe" }; t.trophies = new[] { ("hierro", 6), ("plata", 6), ("hueso", 5) }; break;
            }
            return true;
        }

        // ------------------------------------------------------------------ the plan
        static void CarveSewer(string id, char[,] m, System.Random rng, out Vector2Int entry, out Vector2Int boss)
        {
            int H = m.GetLength(0), W = m.GetLength(1), mid = W / 2; var water = new List<RectInt>(); var links = _bridges[id] = new Dictionary<Vector2Int, bool>(); _vaults.Remove(id);
            void Fill(int x0, int y0, int x1, int y1, char c) { for (int y = Mathf.Max(2, y0); y <= Mathf.Min(H - 3, y1); y++) for (int x = Mathf.Max(2, x0); x <= Mathf.Min(W - 3, x1); x++) m[y, x] = c; }
            var runs = new List<(Vector2Int a, Vector2Int b)>();
            void Run(int x0, int y0, int x1, int y1) { var a = new Vector2Int(Mathf.Min(x0, x1), Mathf.Min(y0, y1)); var b = new Vector2Int(Mathf.Max(x0, x1), Mathf.Max(y0, y1)); runs.Add((a, b)); Fill(a.x - 4, a.y - 4, b.x + 4, b.y + 4, '.'); }
            const int Low = 46; int top = 21 + rng.Next(2), l = 11 + rng.Next(5), r = W - 12 - rng.Next(5), half = 33 + rng.Next(2);
            switch (rng.Next(4))
            {
                case 0: Run(mid, top, mid, Low); Run(l, half, r, half); break;                                           // a cross
                case 1: Run(l, top, r, top); Run(l, Low, r, Low); Run(l, top, l, Low); Run(r, top, r, Low); break;       // a ring
                case 2: { int a = rng.Next(2) == 0 ? l : r, b = a == l ? r : l; Run(mid, Low, a, Low); Run(a, half, a, Low); Run(a, half, b, half); Run(b, top, b, half); Run(b, top, mid, top); break; }     // a snake
                default: Run(l, top, l, Low); Run(r, top, r, Low); Run(l, Low, r, Low); Run(l, top, r, top); Run(mid, half, mid, Low); break;      // parallel galleries
            }
            Fill(mid - 14, 5, mid + 14, 13, '.'); Fill(mid - 2, 13, mid + 2, top, '.'); boss = new Vector2Int(mid, 8);          // the lair
            Fill(mid - 8, 54, mid + 8, 60, '.'); Fill(mid - 2, Low, mid + 2, 54, '.'); entry = new Vector2Int(mid - 5, 56);      // the foot of the ladder
            foreach (var (a, b) in runs) Fill(a.x - 1, a.y - 1, b.x + 1, b.y + 1, '~');
            foreach (float s in new[] { -1f, 1f }) Fill(mid + (int)(s * 11) - 1, 6, mid + (int)(s * 11) + 1, 7, '~');
            _runs[id] = runs.ConvertAll(q => (q.a, q.b, rng.Next(2) * 2 - 1));
            // planks: near both ends of every gallery and along it
            foreach (var (a, b) in runs)
            {
                bool flat = a.y == b.y; int from = flat ? a.x : a.y, to = flat ? b.x : b.y; int step = Mathf.Max(7, (to - from) / Mathf.Max(1, (to - from) / 11));
                for (int k = from + 4; k <= to - 3; k += step) for (int e = 0; e < 2; e++) for (int o = -1; o <= 1; o++) { var c = flat ? new Vector2Int(k + e, a.y + o) : new Vector2Int(a.x + o, k + e); m[c.y, c.x] = '.'; links[c] = !flat; }
            }
            // side rooms; the first one that opens to the south is the vault
            bool Rock(int x0, int y0, int x1, int y1) { if (x0 < 3 || y0 < 4 || x1 > W - 4 || y1 > H - 4) return false; for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (m[y, x] != '#') return false; return true; }
            Vault vault = null; int rooms = 0;
            for (int t = 0; t < 700 && (vault == null || rooms < 4); t++)
            {
                int w = 7 + rng.Next(5), h = 4 + rng.Next(3), x = rng.Next(3, W - w - 3), y = rng.Next(4, H - h - 8); if (!Rock(x - 2, y - 3, x + w + 1, y + h + 2)) continue;
                var way = vault == null ? Vector2Int.up : new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }[rng.Next(4)];      // up = greater row = south
                int cx = x + w / 2, cy = y + h / 2, n = 1, gx = cx + way.x * (w / 2 + 1), gy = way.y > 0 ? y + h : way.y < 0 ? y - 1 : cy; if (way.x > 0) gx = x + w; else if (way.x < 0) gx = x - 1;
                while (n < 18) { int px = gx + way.x * n, py = gy + way.y * n; if (px < 3 || py < 3 || px > W - 4 || py > H - 4) { n = 99; break; } if (m[py, px] != '#') break; n++; }
                if (n >= 18) continue; int ex = gx + way.x * n, ey = gy + way.y * n; if (m[ey, ex] != '.') continue;
                if (way.x == 0 && (m[ey, ex - 1] != '.' || m[ey, ex + 1] != '.') || way.y == 0 && (m[ey - 1, ex] != '.' || m[ey + 1, ex] != '.')) continue;
                Fill(x, y, x + w - 1, y + h - 1, '.'); if (way.x == 0) Fill(gx - 1, Mathf.Min(gy, ey), gx + 1, Mathf.Max(gy, ey), '.'); else Fill(Mathf.Min(gx, ex), gy - 1, Mathf.Max(gx, ex), gy + 1, '.');
                rooms++; if (vault == null) vault = new Vault { gate = new Vector2Int(gx, gy + 1), chest = new Vector2Int(cx, y + 1) };
            }
            if (vault == null) return;
            // the lever: on foot from the door without passing the gate, and well away from it
            var seen = Walk(m, entry, c => c.y == vault.gate.y && Mathf.Abs(c.x - vault.gate.x) <= 1); var spots = new List<Vector2Int>();
            foreach (var c in seen) if (!links.ContainsKey(c) && (c - vault.gate).sqrMagnitude > 200 && (c - entry).sqrMagnitude > 100 && (c - boss).sqrMagnitude > 90 && m[c.y - 1, c.x] == '#' && m[c.y - 2, c.x] == '#' && m[c.y + 1, c.x] == '.' && m[c.y, c.x - 1] == '.' && m[c.y, c.x + 1] == '.') spots.Add(c);
            if (spots.Count == 0) return; spots.Sort((a, b) => a.x != b.x ? a.x - b.x : a.y - b.y); vault.lever = spots[rng.Next(spots.Count)]; _vaults[id] = vault;
        }

        static HashSet<Vector2Int> Walk(char[,] m, Vector2Int from, System.Func<Vector2Int, bool> shut)
        {
            var seen = new HashSet<Vector2Int> { from }; var q = new Queue<Vector2Int>(); q.Enqueue(from);
            while (q.Count > 0) { var c = q.Dequeue(); foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }) { var n = c + d; if (n.x < 1 || n.y < 1 || n.y >= m.GetLength(0) - 1 || n.x >= m.GetLength(1) - 1 || m[n.y, n.x] != '.' || shut(n) || !seen.Add(n)) continue; q.Enqueue(n); } }
            return seen;
        }

        /// <summary>A good plan has its vault: the lever on this side of the gate, the chest only on the other.</summary>
        static bool Locked(string id, char[,] m)
        {
            if (!_vaults.TryGetValue(id, out var v)) return false; var seen = Walk(m, _marks[id].entry, c => c.y == v.gate.y && Mathf.Abs(c.x - v.gate.x) <= 1); return seen.Contains(v.lever) && !seen.Contains(v.chest);
        }
        /// <summary>Is the hero in a sewer? They are lit: water that shines, braziers, light through the grates.</summary>
        public static bool InSewer { get { var p = PlayerController.Current; if (p == null || !WorldInfo.PlayerUnderground) return false; Vector2 at = p.transform.position; foreach (var k in SouthLands.Places) if (k.kind == "sewer" && at.x >= k.inside.x && at.x < k.inside.xMax && -at.y >= k.inside.y && -at.y < k.inside.yMax) return true; return false; } }

        /// <summary>For tests: is there a vault, its lever within reach with the gate shut, and its chest only behind the gate?</summary>
        public static string SewerFault(SouthLands.PlaceInfo p)
        {
            var m = Layout(p); if (!_vaults.TryGetValue(p.id, out var v)) return "sin cámara"; var seen = Walk(m, _marks[p.id].entry, c => c.y == v.gate.y && Mathf.Abs(c.x - v.gate.x) <= 1);
            return !seen.Contains(v.lever) ? "palanca fuera de alcance" : seen.Contains(v.chest) ? "la verja no cierra nada" : !Walk(m, _marks[p.id].entry, c => false).Contains(v.chest) ? "cofre tapiado" : null;
        }
        public static (Vector2 gate, Vector2 lever) VaultOf(SouthLands.PlaceInfo p) { Layout(p); var v = _vaults[p.id]; Vector2 At(Vector2Int c) => SouthLands.World(p.inside.x + c.x, p.inside.y + c.y); return (At(v.gate), At(v.lever)); }

        // ------------------------------------------------------------------ the picture
        static Color32[] Pixels(string name, out int w, out int h)
        {
            var b = Resources.Load<TextAsset>("Cloaca/" + name); w = h = 64; if (b == null) { Debug.LogError("Cloaca/" + name); return new Color32[64 * 64]; }
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(b.bytes); w = t.width; h = t.height; var px = t.GetPixels32(); Destroy(t); return px;
        }

        void PaintSewer()
        {
            const int P = 16; int W = _p.inside.width, H = _p.inside.height, tw = W * P, th = H * P; var px = new Color32[tw * th]; var links = _bridges[_p.id];
            var floor = Pixels("suelo_" + Look, out int fw, out int fh); var wall = Pixels("muro_" + Look, out int ww, out int wh); var night = new Color32(13, 11, 20, 255); var none = new Color32(0, 0, 0, 0);
            Color32[] wood = { C(38, 22, 20), C(104, 64, 40), C(144, 96, 58), C(184, 132, 80) };
            for (int ly = 0; ly < H; ly++) for (int lx = 0; lx < W; lx++)
            {
                char c = At(lx, ly); bool plank = links.TryGetValue(new Vector2Int(lx, ly), out bool side); bool n = At(lx, ly - 1) == '#', w = At(lx - 1, ly) == '#', e = At(lx + 1, ly) == '#';
                bool face = c == '#' && (At(lx, ly + 1) != '#' || At(lx, ly + 2) != '#'); int row = At(lx, ly + 1) != '#' ? 16 : 0; bool bankN = At(lx, ly - 1) != '~', wetN = !bankN, wetS = At(lx, ly + 1) == '~', wetW = At(lx - 1, ly) == '~', wetE = At(lx + 1, ly) == '~';
                for (int iy = 0; iy < P; iy++) for (int ix = 0; ix < P; ix++)
                {
                    Color32 col;
                    if (c == '#')
                    {
                        if (!face) { col = night; if ((At(lx - 1, ly) != '#' && ix < 4) || (At(lx + 1, ly) != '#' && ix > 11) || (At(lx, ly - 1) != '#' && iy < 4)) col = Shade(wall[(wh - 1 - 12) * ww + (lx * P + ix) % ww], 0.5f); }
                        else col = wall[(wh - 1 - (row + iy) % wh) * ww + (lx * P + ix) % ww];
                    }
                    else if (c == '~')
                    {
                        // the side of the canal, and its shadow on the water
                        if (bankN && iy < 8) col = iy > 5 ? night : Shade(wall[(wh - 1 - (8 + iy)) * ww + (lx * P + ix) % ww], 0.7f); else if (At(lx - 1, ly) != '~' && ix < 2 || At(lx + 1, ly) != '~' && ix > 13) col = night; else col = none;
                    }
                    else if (plank)
                    {
                        int u = side ? ix : iy, v = side ? iy : ix, k = u % 8; bool rim = side ? (At(lx, ly - 1) == '~' && iy < 2 || wetS && iy > 13) : (wetW && ix < 2 || wetE && ix > 13); int s = (lx * 3 + ly * 5 + u / 8) % 3;
                        col = rim || k < 2 ? wood[0] : k < 4 ? wood[3] : wood[s == 0 ? 1 : 2]; if (!rim && k >= 2 && (v == 4 || v == 5) && s == 1) col = wood[1];
                    }
                    else
                    {
                        col = floor[(fh - 1 - (ly * P + iy) % fh) * fw + (lx * P + ix) % fw]; if (n && iy < 6) col = Shade(col, iy < 2 ? 0.45f : 0.7f); if (w && ix < 2 || e && ix > 13) col = Shade(col, 0.5f);
                        if (wetS && iy > 11 || wetN && iy < 4 || wetW && ix < 4 || wetE && ix > 11) { bool lip = wetS && iy > 13 || wetN && iy < 2 || wetW && ix < 2 || wetE && ix > 13; col = Shade(col, lip ? 0.62f : 1.28f); }
                    }
                    px[(th - 1 - (ly * P + iy)) * tw + lx * P + ix] = col;
                }
            }
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; tex.SetPixels32(px); tex.Apply(false, true);
            var go = new GameObject("Ground_" + _p.id); go.transform.SetParent(transform, false); go.transform.position = new Vector3(_p.inside.x, -(_p.inside.y + H), 0f); var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = Sprite.Create(tex, new Rect(0, 0, tw, th), Vector2.zero, P); sr.sortingOrder = -100;
            // the liquid lies under the ground, and each canal slides its own way: sideways ones above, the others below at the crossings
            var still = StripArt.Get("Cloaca/agua_" + Look, 64, 32); var fall = StripArt.Get("Cloaca/aguav_" + Look, 64, 32); if (still.Length == 0 || fall.Length == 0) return; float speed = Look == "lava" ? 0.45f : Look == "azul" ? 1.7f : Look == "verde" ? 0.7f : 1.1f;
            void Canal(Vector2 from, Vector2 to, bool flat, int dir, int order)
            {
                var wg = new GameObject("Water_" + _p.id); wg.transform.SetParent(transform, false); wg.transform.position = (from + to) / 2f; var wr = wg.AddComponent<SpriteRenderer>(); wr.sprite = flat ? still[0] : fall[0]; wr.drawMode = SpriteDrawMode.Tiled;
                wr.size = new Vector2(Mathf.Abs(to.x - from.x) + 3f, Mathf.Abs(to.y - from.y) + 3f) + (flat ? new Vector2(8f, 0f) : new Vector2(0f, 8f)); wr.sortingOrder = order; wg.AddComponent<FrameLoop>().Init(flat ? still : fall, _th.lava ? 2f : 4f); wg.AddComponent<Current>().Init((flat ? Vector2.right : Vector2.down) * dir, speed);
            }
            foreach (var (a, b, dir) in _runs[_p.id]) Canal(Cell(a.x, a.y), Cell(b.x, b.y), a.y == b.y, dir, a.y == b.y ? -101 : -102);
            int mid = W / 2; foreach (int s in new[] { -11, 11 }) Canal(Cell(mid + s, 6), Cell(mid + s, 7), true, s > 0 ? 1 : -1, -103);
            go.AddComponent<SewerLife>().Init(this, Look, speed);
            foreach (var c in WaterCells()) if (Hash(c.x, c.y) % (_th.lava ? 9u : 23u) == 0) LightGlow.Attach(go.transform, Cell(c.x, c.y) - (Vector2)go.transform.position, _th.lava ? 2.6f : 1.8f, _th.waterHi, _th.lava ? 0.55f : 0.25f, true);
        }

        // ------------------------------------------------------------------ the things in it
        SpriteRenderer Piece(Transform root, string art, int width, int foot, Vector2 at, int frame, float fps, int order)
        {
            var f = StripArt.Get("Cloaca/" + art, width, foot); if (f.Length == 0) return null; var go = new GameObject(art); go.transform.SetParent(root, false); go.transform.position = at; var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = f[frame % f.Length]; sr.sortingOrder = order; sr.spriteSortPoint = SpriteSortPoint.Pivot; if (fps > 0f) go.AddComponent<FrameLoop>().Init(f, fps); return sr;
        }

        void DressSewer()
        {
            var root = new GameObject("Decor_" + _p.id).transform; root.SetParent(transform, false); var rng = new System.Random(Key(_p.id) ^ WorldSeed * 17 ^ 77); int W = _p.inside.width, H = _p.inside.height; var marks = _marks[_p.id]; var vault = _vaults.TryGetValue(_p.id, out var vv) ? vv : null; var links = _bridges[_p.id];
            bool Wall(int x, int y) => At(x, y) == '.' && At(x, y - 1) == '#' && At(x, y - 2) == '#'; bool Mine(int x, int y) => vault != null && ((new Vector2Int(x, y) - vault.lever).sqrMagnitude < 9 || (new Vector2Int(x, y) - vault.gate).sqrMagnitude < 9) || Mathf.Abs(x - marks.entry.x) < 4 && y < marks.entry.y && y > marks.entry.y - 4;
            // the walls: pipes, grates with something behind, braziers at their foot
            for (int y = 4; y < H - 2; y++) for (int x = 3, since = 3; x < W - 3; x++)
            {
                if (!Wall(x, y) || !Wall(x - 1, y) || !Wall(x + 1, y) || Mine(x, y)) continue; if (++since < 4) continue; since = 0; int k = rng.Next(5); var foot = Cell(x, y) + new Vector2(0, 0.5f);
                if (k < 2) { var b = Piece(root, "brasero_" + Look, 16, 2, Cell(x, y) + new Vector2(0, -0.05f), 0, 8f, 0); if (b) { Block(b.gameObject, 0.5f, 0.35f); LightGlow.Attach(b.transform, new Vector2(0, 1.2f), 4.2f, _th.torch, 0.85f, true); } }
                else if (k < 4) Piece(root, "cano_" + Look, 21, 1, foot + new Vector2(0, -0.1f), 0, 8f, -8); else Piece(root, "rejilla_" + Look, 32, 1, foot, 0, 1.6f, -8);
            }
            // barrels and crates break; the rest is rubbish
            for (int i = 0, tries = 0; i < 40 && tries < 1400; tries++)
            {
                int x = rng.Next(3, W - 3), y = rng.Next(3, H - 3); var c = new Vector2Int(x, y); if (!Open(x, y, 1) || links.ContainsKey(c) || Mine(x, y) || (c - marks.entry).sqrMagnitude < 16 || (c - marks.boss).sqrMagnitude < 30) continue;
                int k = rng.Next(6); var sr = Piece(root, "trastos_" + Look, 21, 3, Cell(x, y), k, 0f, k == 3 ? -50 : 0); i++; if (!sr || k == 3) continue; Block(sr.gameObject, 0.8f, 0.45f); if (k < 2) { var br = sr.gameObject.AddComponent<Breakable>(); br.coinChance = 0.55f; br.potionChance = 0.08f; }
            }
            // the ladder up
            var ladder = Piece(root, "escalera", 32, 1, Cell(marks.entry.x, marks.entry.y - 2) + new Vector2(0, 0.5f), 0, 0f, -8);
            if (ladder)
            {
                LightGlow.Attach(ladder.transform, new Vector2(0, 1.2f), 3.6f, new Color(1f, 0.97f, 0.85f), 0.9f, true); var door = ladder.gameObject.AddComponent<CaveDoor>(); door.promptHeight = 2.2f; door.label = "SALIDA";
                string region = SouthLands.Names.TryGetValue(SouthLands.TerrainRegion(_p.x, _p.r), out var rn) ? rn : "TIERRAS DEL SUR"; door.Use = () => GameManager.TravelTo(_outside, Vector2.down, region, "");
            }
            if (vault == null) return;
            string open = "verja_" + _p.id; bool done = GameManager.State != null && GameManager.State.Has(open);
            PutChest(root, Cell(vault.chest.x, vault.chest.y), "camara_" + _p.id);
            var gate = Piece(root, "verja", 56, 1, Cell(vault.gate.x, vault.gate.y) + new Vector2(0, -0.45f), done ? 4 : 0, 0f, 0); var bars = Block(gate.gameObject, 3.2f, 0.7f); bars.enabled = !done;
            var lever = Piece(root, "palanca", 16, 3, Cell(vault.lever.x, vault.lever.y), done ? 1 : 0, 0f, 0); Block(lever.gameObject, 0.7f, 0.4f); LightGlow.Attach(lever.transform, new Vector2(0, 0.7f), 1.6f, new Color(1f, 0.5f, 0.35f), 0.5f, true);
            Spot.Add(lever.gameObject, () => { GameManager.State.Set(open); lever.sprite = StripArt.Get("Cloaca/palanca", 16, 3)[1]; Sfx.PlayAt("chest", lever.transform.position); StartCoroutine(Raise(gate, bars)); UIRoot.Toast("EN ALGÚN LUGAR SE ALZA UNA VERJA"); }, 1.7f, () => GameManager.State != null && !GameManager.State.Has(open));
            for (int tries = 0; tries < 300; tries++) { int x = rng.Next(4, W - 4), y = rng.Next(16, H - 12); if (!Open(x, y, 1) || Mine(x, y) || links.ContainsKey(new Vector2Int(x, y)) || (new Vector2Int(x, y) - vault.chest).sqrMagnitude < 40) continue; PutChest(root, Cell(x, y), null, 30 + rng.Next(30)); break; }
        }

        static IEnumerator Raise(SpriteRenderer gate, Collider2D bars)
        {
            var f = StripArt.Get("Cloaca/verja", 56, 1); for (int i = 1; i < f.Length; i++) { yield return new WaitForSeconds(0.14f); if (!gate) yield break; gate.sprite = f[i]; } if (bars) bars.enabled = false;
        }

        static BoxCollider2D Block(GameObject g, float w, float h) { var b = g.AddComponent<BoxCollider2D>(); b.size = new Vector2(w, h); b.offset = new Vector2(0, h / 2f); return b; }

        void PutChest(Transform root, Vector2 at, string once, int coins = 0)
        {
            var art = SouthLands.Art("South/Props/chest_anim_16x16"); if (art == null || art.Length == 0) return; var g = new GameObject("Chest"); g.transform.SetParent(root, false); g.transform.position = at; var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = art[0]; sr.spriteSortPoint = SpriteSortPoint.Pivot; Block(g, 0.85f, 0.55f);
            var c = g.AddComponent<Chest>(); c.frames = art; if (once != null) { c.treasure = true; c.onceKey = once; LightGlow.Attach(g.transform, new Vector2(0, 0.5f), 2.4f, new Color(1f, 0.85f, 0.4f), 0.6f, true); } else { c.coins = coins; c.potions = 2; }
        }

        void SewerMouth(GameObject go, SpriteRenderer sr)
        {
            var f = StripArt.Get("Cloaca/boca_" + Look, 104, 4); if (f.Length > 0) { sr.sprite = f[0]; go.AddComponent<FrameLoop>().Init(f, 7f); }
            foreach (float s in new[] { -1f, 1f }) { var b = go.AddComponent<BoxCollider2D>(); b.size = new Vector2(1.5f, 1.4f); b.offset = new Vector2(s * 2.4f, 0.8f); LightGlow.Attach(go.transform, new Vector2(s * 2.3f, 0.6f), 1.6f, _th.waterHi, 0.45f); }
            var back = go.AddComponent<BoxCollider2D>(); back.size = new Vector2(6f, 0.9f); back.offset = new Vector2(0, 2f); LightGlow.Attach(go.transform, new Vector2(0, 1f), 2.6f, _th.torch, 0.5f);
        }

        /// <summary>Which way the liquid of a cell runs (cells per second, in the world), or nothing where there is none.</summary>
        Vector2 RunAt(int x, int y, float speed)
        {
            if (At(x, y) != '~') return Vector2.zero; foreach (var (a, b, dir) in _runs[_p.id]) if (x >= a.x - 1 && x <= b.x + 1 && y >= a.y - 1 && y <= b.y + 1 && a.y == b.y) return Vector2.right * dir * speed;
            foreach (var (a, b, dir) in _runs[_p.id]) if (x >= a.x - 1 && x <= b.x + 1 && y >= a.y - 1 && y <= b.y + 1) return Vector2.down * dir * speed; return Vector2.right * 0.2f;
        }

        /// <summary>Slides a tiled liquid under the ground and brings it back every four cells: it never ends. In steps of one big pixel, like the drawing.</summary>
        public class Current : MonoBehaviour
        {
            Vector2 _from, _dir; float _speed, _t; public Vector2 Moved => (Vector2)transform.position - _from;
            public void Init(Vector2 dir, float speed) { _from = transform.position; _dir = dir; _speed = speed; _t = Random.value * 4f; }
            void Update() { _t = (_t + Time.deltaTime * _speed) % 4f; float k = Mathf.Floor(_t * 8f) / 8f; transform.position = _from + _dir * k; }
        }

        /// <summary>What happens on the liquid near the hero: the poison boils and smokes, the lava bursts and throws sparks, the dirty water drags rubbish and gurgles, the clean water rings and shines.
        /// A fixed set of drawings that is used again and again.</summary>
        public class SewerLife : MonoBehaviour
        {
            class Bit { public SpriteRenderer sr; public int kind; public float t, life; public Vector2 v; public bool on; public Vector2 at; }
            SouthDungeon _d; string _look; float _speed, _next; Sprite[] _f; readonly List<Bit> _bits = new List<Bit>(); public int Alive { get; private set; } public int Born { get; private set; }
            public void Init(SouthDungeon d, string look, float speed) { _d = d; _look = look; _speed = speed; _f = StripArt.Get("Cloaca/vida_" + look, 12, 6); }

            Bit Spawn(int kind, Vector2 at, Vector2 v, float life, int order)
            {
                Bit b = null; foreach (var x in _bits) if (!x.on) { b = x; break; }
                if (b == null) { if (_bits.Count >= 64) return null; var g = new GameObject("vida"); g.transform.SetParent(transform, false); b = new Bit { sr = g.AddComponent<SpriteRenderer>() }; _bits.Add(b); }
                b.on = true; b.kind = kind; b.at = at; b.v = v; b.life = life; b.t = 0f; b.sr.enabled = true; b.sr.sortingOrder = order; b.sr.color = Color.white; Born++; Show(b); return b;
            }

            void Update()
            {
                if (_f == null || _f.Length < 10) return; var cam = Camera.main; float dt = Time.deltaTime; Alive = 0; if (cam == null) return; Vector2 eye = cam.transform.position; bool here = _d.Area.Contains(eye);
                for (int i = _bits.Count - 1; i >= 0; i--) { var b = _bits[i]; if (!b.on) continue; b.t += dt; if (!here || b.t >= b.life) { b.on = false; b.sr.enabled = false; if (here) End(b); continue; } Alive++; Show(b); }
                if (!here || GameManager.Paused || (_next -= dt) > 0f) return; _next = _look == "lava" ? 0.07f : _look == "verde" ? 0.09f : 0.2f; float hh = cam.orthographicSize + 1f, hw = hh * cam.aspect;
                for (int i = 0; i < 6; i++)
                {
                    Vector2 at = eye + new Vector2(Random.Range(-hw, hw), Random.Range(-hh, hh)); int x = Mathf.FloorToInt(at.x) - _d._p.inside.x, y = Mathf.FloorToInt(-at.y) - _d._p.inside.y; var run = _d.RunAt(x, y, _speed); if (run == Vector2.zero) continue;
                    switch (_look)
                    {
                        case "verde": Spawn(0, at, run, 1.1f, -90); break;                                                          // a bubble that grows and bursts into fumes
                        case "lava": if (Random.value < 0.4f) Spawn(0, at, run, 0.9f, -90); else Spark(at); break;
                        case "roca": if (Random.value < 0.45f) Spawn(20 + Random.Range(0, 6), at, run, 6f, -101); else Spawn(3, at, run, 0.7f, -90); break;
                        default: Spawn(Random.value < 0.5f ? 4 : 5, at, run * 0.6f, 0.8f, -90); break;
                    }
                    return;
                }
            }

            void Spark(Vector2 at) { Spawn(2, at, new Vector2(Random.Range(-1.3f, 1.3f), Random.Range(2.4f, 4.6f)), Random.Range(0.6f, 1.1f), 5); }
            /// <summary>A bubble that bursts leaves something: smoke over the poison, three sparks over the lava.</summary>
            void End(Bit b) { if (b.kind != 0) return; if (_look == "verde") { Spawn(1, b.at + Vector2.up * 0.15f, new Vector2(Random.Range(-0.15f, 0.15f), 0.75f), 1.7f, 5); } else if (_look == "lava") for (int i = 0; i < 3; i++) Spark(b.at); }

            void Show(Bit b)
            {
                float k = Mathf.Clamp01(b.t / b.life); Vector2 p = b.at; int f;
                switch (b.kind)
                {
                    case 0: f = _look == "lava" ? Mathf.Min(5, (int)(k * 6f)) : Mathf.Min(4, (int)(k * 5f)); b.at += b.v * Time.deltaTime * 0.5f; break;
                    case 1: f = 5 + Mathf.Min(4, (int)(k * 5f)); p = b.at + b.v * b.t + Vector2.right * Mathf.Sin(b.t * 3f + b.v.x * 20f) * 0.12f; break;
                    case 2: f = 6 + Mathf.Min(3, (int)(k * 4f)); p = b.at + b.v * b.t + Vector2.down * 4.2f * b.t * b.t; break;
                    case 3: f = 6 + Mathf.Min(3, (int)(k * 4f)); b.at += b.v * Time.deltaTime; break;
                    case 4: f = Mathf.Min(4, (int)(k * 5f)); b.at += b.v * Time.deltaTime; break;
                    case 5: f = 5 + Mathf.Min(4, (int)(k * 5f)); b.at += b.v * Time.deltaTime; break;
                    default:        // rubbish: goes with the water, bobs, and sinks where the canal ends or a plank begins
                        f = b.kind - 20; var next = b.at + b.v * Time.deltaTime; int x = Mathf.FloorToInt(next.x) - _d._p.inside.x, y = Mathf.FloorToInt(-next.y) - _d._p.inside.y; if (_d.At(x, y) == '~') b.at = next; else if (b.life - b.t > 0.4f && !_d.Under(x, y)) b.t = b.life - 0.4f; else b.at = next;
                        p = b.at + Vector2.up * (Mathf.Sin(b.t * 3f + b.kind) > 0f ? 0.125f : 0f); float a = Mathf.Min(1f, Mathf.Min(b.t, b.life - b.t) / 0.4f); b.sr.color = new Color(1, 1, 1, a); break;
                }
                b.sr.sprite = _f[f]; b.sr.transform.position = new Vector3(Mathf.Round(p.x * 16f) / 16f, Mathf.Round(p.y * 16f) / 16f, 0f);
            }
        }
        /// <summary>A plank: what floats passes under it.</summary>
        bool Under(int x, int y) => _bridges[_p.id].ContainsKey(new Vector2Int(x, y));
    }
}
