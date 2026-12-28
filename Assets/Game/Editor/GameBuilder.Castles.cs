// THE TEN CASTLES (2026-12-05): Tools/GameGen/castles.py lays out one castle-dungeon per biome (three floors each) to
// the right of the underground and writes CFLOOR / COBJ lines into World2.txt; this file builds them with the castle
// pack (Tools/ArtGen2/castle_art.py -> Assets/Art/World/Castle): tiled floors and walls in each castle's colour, torches,
// banners, doors and their keys, traps, ambush rooms, things in the dark, secret walls, supplies, the stairs, the boss
// hall's back wall, and each castle's gatehouse on the surface.
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace WoodsGame.EditorTools
{
    public static partial class GameBuilder
    {
        const string CA = WA + "Castle/";
        static readonly Dictionary<Sprite, Tile> _castleTiles = new Dictionary<Sprite, Tile>();

        static Tile CastleTile(Sprite s)
        {
            if (s == null) return null;
            if (_castleTiles.TryGetValue(s, out var t) && t != null) return t;
            string dir = GameRoot + "/Tiles/Castle";
            Ensure(dir);
            string p = $"{dir}/{s.name}.asset";
            t = AssetDatabase.LoadAssetAtPath<Tile>(p);
            if (t == null) { t = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(t, p); }
            t.sprite = s; t.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(t);
            return _castleTiles[s] = t;
        }

        static Dictionary<string, string> Kw(string[] p, int from)
        {
            var kw = new Dictionary<string, string>();
            for (int i = from; i < p.Length; i++) { int k = p[i].IndexOf('='); if (k > 0) kw[p[i].Substring(0, k)] = p[i].Substring(k + 1); }
            return kw;
        }

        static float KF(Dictionary<string, string> kw, string k, float def = 0f) =>
            kw.TryGetValue(k, out var v) && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : def;

        static void BuildCastles(LevelData d, Transform world, string[] lines)
        {
            if (!lines.Any(l => l.StartsWith("CFLOOR "))) return;
            if (One(CA + "castle_floor_0.png") == null) { Debug.LogWarning("[GameBuilder] castle art missing - python Tools/ArtGen2/castle_art.py"); return; }
            var root = new GameObject("Castles").transform; root.SetParent(world);
            var cache = new Dictionary<string, Sprite[]>();
            Sprite[] Fr(string name)
            {
                name = name.Replace(' ', '_');                 // the level text gives the names with spaces
                if (cache.TryGetValue(name, out var f)) return f;
                string file = CA + name + ".png";
                f = name.Contains("_anim_") ? Sheet(file) : new[] { One(file) };
                if (f == null || f.Length == 0 || f[0] == null) { Debug.LogWarning("[GameBuilder] missing castle art " + name); f = new Sprite[0]; }
                return cache[name] = f;
            }
            Vector3 Foot(float x, float row) => new Vector3(x, d.h - row - 0.35f, 0);
            Vector2 Cell(float x, float row) => new Vector2(x, d.h - row);          // a .5 cell centre -> its world centre

            // ---------------------------------------------------------------- floors and walls
            var floors = new[] { One(CA + "castle_floor_0.png"), One(CA + "castle_floor_1.png"), One(CA + "castle_floor_2.png"), One(CA + "castle_floor_3.png") };
            var top = new Dictionary<string, Sprite>();
            foreach (var k in new[] { "tl", "t", "tr", "l", "c", "r", "bl", "b", "br" }) top[k] = One(CA + $"castle_walltop_{k}.png");
            var face = new[] { One(CA + "castle_wallface_0.png"), One(CA + "castle_wallface_1.png"), One(CA + "castle_wallface_2.png") };
            var pitTile = One(CA + "castle_pit.png");
            int nfloors = 0;
            foreach (var l in lines.Where(l => l.StartsWith("CFLOOR ")))
            {
                var p = l.Split(new[] { ' ' }, 10);
                string id = p[1];
                int ox = int.Parse(p[2]), oy = int.Parse(p[3]), w = int.Parse(p[4]), h = int.Parse(p[5]);
                var tint = new Color(Fl(p[6]), Fl(p[7]), Fl(p[8]));
                var grid = new GameObject("Castle_" + id, typeof(Grid)).transform; grid.SetParent(root, false);
                var gFloor = Layer(grid, "Floor", -60); var gWall = Layer(grid, "Walls", -58);
                gFloor.color = tint * 0.9f + new Color(0, 0, 0, 0.1f); gWall.color = tint;
                bool Open(int x, int row) => x >= ox && x < ox + w && row >= oy && row < oy + h && d.T(x, row) != 'k';
                for (int row = oy; row < oy + h; row++)
                    for (int x = ox; x < ox + w; x++)
                    {
                        var cell = new Vector3Int(x, d.h - 1 - row, 0);
                        if (Open(x, row)) { gFloor.SetTile(cell, CastleTile(floors[((x * 7 + row * 13) ^ (x * row)) % 9 < 6 ? 0 : (x + row) % 4])); continue; }
                        bool near = false;
                        for (int dy = -1; dy <= 1 && !near; dy++) for (int dx = -1; dx <= 1; dx++) if (Open(x + dx, row + dy)) { near = true; break; }
                        if (!near) continue;
                        if (Open(x, row + 1)) { gWall.SetTile(cell, CastleTile(face[(x * 5 + row) % 3])); continue; }   // the wall's face, seen from the south
                        // the top of the wall: edges where the floor (or a face) is next to it
                        bool no = Open(x, row - 1), we = Open(x - 1, row), ea = Open(x + 1, row);
                        string k = no ? (we ? "tl" : ea ? "tr" : "t") : (Open(x, row + 2) ? (we ? "bl" : ea ? "br" : "b") : (we ? "l" : ea ? "r" : "c"));
                        gWall.SetTile(cell, CastleTile(top[k]));
                    }
                nfloors++;
                // pits of this floor
                foreach (var pl in lines.Where(q => q.StartsWith("COBJ pit ")))
                {
                    var q = pl.Split(' '); var kw = Kw(q, 4);
                    int x0 = (int)Fl(q[2]), y0 = (int)Fl(q[3]), x1 = (int)KF(kw, "x1"), y1 = (int)KF(kw, "y1");
                    if (x0 < ox || x0 >= ox + w || y0 < oy || y0 >= oy + h) continue;
                    var gPit = grid.Find("Pits")?.GetComponent<Tilemap>() ?? Layer(grid, "Pits", -57);
                    for (int row = y0; row <= y1; row++) for (int x = x0; x <= x1; x++) gPit.SetTile(new Vector3Int(x, d.h - 1 - row, 0), CastleTile(pitTile));
                }
            }

            // ---------------------------------------------------------------- objects
            var ambush = new Dictionary<string, AmbushRoom>();
            var pending = new List<(string id, AmbushBars bars, GameObject reward)>();
            var dark = new Color(0.18f, 0.2f, 0.26f);
            int n = 0;
            foreach (var l in lines.Where(q => q.StartsWith("COBJ ")))
            {
                var body = l; string text = null;
                int bar = l.IndexOf(" | ");
                if (bar >= 0) { body = l.Substring(0, bar); text = l.Substring(bar + 3); }
                var p = body.Split(' ');
                string kind = p[1];
                float x = Fl(p[2]), row = Fl(p[3]);
                var kw = Kw(p, 4);
                string S(string k, string def = "") => kw.TryGetValue(k, out var v) ? v.Replace('_', ' ') : def;
                n++;
                switch (kind)
                {
                    case "torch":
                    {
                        var fr = Fr("castle_torch_anim_16x32");
                        if (fr.Length == 0) break;
                        var go = Deco(root, "CastleTorch", fr[0], Foot(x, row), default, 0, kw.ContainsKey("standing") ? 0 : -8);
                        Loop(go, fr, 8f * (0.85f + (n % 7) * 0.05f));
                        LightGlow.Attach(go.transform, new Vector2(0, 1.2f), 2.6f, new Color(1f, 0.46f, 0.2f), 0.6f, true);
                        break;
                    }
                    case "deco":
                    {
                        var fr = Fr(S("sprite", "castle_skeleton"));
                        if (fr.Length == 0) break;
                        bool banner = S("sprite").Contains("banner");
                        bool flat = kw.ContainsKey("flat"), onWall = kw.ContainsKey("wall"), solid = kw.ContainsKey("solid");
                        bool old = !flat && !onWall && !solid && !kw.ContainsKey("glow");      // the first castle props: a box unless banner/skeleton
                        var col = solid || (old && !banner && !S("sprite").Contains("skeleton")) ? new Vector2(0.8f, 0.4f) : default;
                        // flat: a decal on the flagstones (blood, bones, cobwebs) under everyone; wall: hung on the north wall
                        int order = flat ? -50 : banner || onWall ? -8 : 0;
                        var go = Deco(root, flat ? "CastleDecal" : "CastleDeco", fr[0], flat ? (Vector3)Cell(x, row) : Foot(x, row), col, 0.15f, order);
                        if (flat) go.transform.position += new Vector3(0, -fr[0].bounds.size.y * 0.5f, 0);   // centred on its cell
                        if (fr.Length > 1) Loop(go, fr, KF(kw, "fps", 6f));
                        if (kw.TryGetValue("glow", out var gc))                                       // candles: a small red light
                        {
                            var g = gc.Split(',');
                            LightGlow.Attach(go.transform, new Vector2(0, 0.7f), 1.8f, new Color(Fl(g[0]), Fl(g[1]), Fl(g[2])), 0.55f, true);
                        }
                        break;
                    }
                    case "breakable":
                    {
                        var fr = Fr(S("sprite", "castle_barrel"));
                        if (fr.Length == 0) break;
                        var go = Deco(root, "CastleCrate", fr[0], Foot(x, row), new Vector2(0.8f, 0.5f), 0.25f);
                        var bk = go.AddComponent<Breakable>(); bk.coinChance = 0.35f; bk.potionChance = 0.03f; bk.matDrop = n % 5 == 0 ? "bomba" : null; bk.matChance = 0.4f;
                        break;
                    }
                    case "sign":
                    {
                        var go = Deco(root, "CastleSign", Fr("castle_sign")[0], Foot(x, row), new Vector2(0.7f, 0.35f), 0.2f);
                        go.AddComponent<Sign>().text = text ?? "...";
                        break;
                    }
                    case "chest":
                    {
                        var fr = Fr("castle_chest_anim_32x27");
                        if (fr.Length == 0) break;
                        var go = Deco(root, "CastleChest", fr[0], Foot(x, row), new Vector2(1.2f, 0.6f), 0.3f);
                        var ch = go.AddComponent<Chest>();
                        ch.frames = fr; ch.coins = (int)KF(kw, "coins", 20);
                        string tier = S("tier", "normal");
                        ch.treasure = tier != "normal";
                        ch.potions = tier == "normal" ? 0 : 1;
                        if (tier == "legendary") LightGlow.Attach(go.transform, new Vector2(0, 0.5f), 2.2f, new Color(1f, 0.85f, 0.4f), 0.7f, true);
                        if (kw.TryGetValue("ambush", out var aid)) pending.Add((aid, null, go));
                        break;
                    }
                    case "key":
                    {
                        var fr = Fr("castle_key_anim_26x18");
                        if (fr.Length == 0) break;
                        var go = Deco(root, "CastleKey", fr[0], Foot(x, row), default, 0, 2);
                        Loop(go, fr, 6f);
                        var k = go.AddComponent<CastleKey>(); k.id = kw["id"]; k.keyName = S("name", "LLAVE");
                        LightGlow.Attach(go.transform, new Vector2(0, 0.4f), 1.4f, new Color(1f, 0.85f, 0.35f), 0.7f, true);
                        break;
                    }
                    case "door":
                    {
                        var fr = Fr("castle_door_anim_52x52");
                        if (fr.Length < 3) break;
                        float w = KF(kw, "w", 3), h = KF(kw, "h", 1);
                        var c = Cell(x, row);
                        bool side = h > w;
                        var go = Deco(root, "CastleDoor", fr[0], new Vector3(c.x, c.y - h / 2f, 0), default, 0, 1);
                        if (side) go.transform.localScale = new Vector3(0.45f, h / 3.25f, 1f);
                        var bc = go.AddComponent<BoxCollider2D>();
                        bc.size = new Vector2(side ? w / 0.45f : w, side ? 3.25f : 1.2f); bc.offset = new Vector2(0, side ? 1.62f : 0.5f);
                        var lg = go.AddComponent<LockedGate>();
                        lg.keyFlag = kw["key"]; lg.keyName = S("name", "LLAVE"); lg.openFlag = kw["flag"]; lg.gateName = "PUERTA CERRADA";
                        lg.closed = fr[0]; lg.opened = fr[2]; lg.promptHeight = 2f;
                        break;
                    }
                    case "bars":
                    {
                        var fr = Fr("castle_portcullis_anim_52x52");
                        if (fr.Length == 0) break;
                        float w = KF(kw, "w", 3), h = KF(kw, "h", 1);
                        var c = Cell(x, row);
                        bool side = h > w;
                        var go = Deco(root, "AmbushBars", fr[0], new Vector3(c.x, c.y - h / 2f, 0), default, 0, 1);
                        if (side) go.transform.localScale = new Vector3(0.45f, h / 3.25f, 1f);
                        var bc = go.AddComponent<BoxCollider2D>();
                        bc.size = new Vector2(side ? w / 0.45f : w, side ? 3.25f : 1.2f); bc.offset = new Vector2(0, side ? 1.62f : 0.5f);
                        var b = go.AddComponent<AmbushBars>(); b.frames = fr;
                        pending.Add((kw["ambush"], b, null));
                        break;
                    }
                    case "ambush":
                    {
                        var go = new GameObject("Ambush_" + kw["id"]); go.transform.SetParent(root, false);
                        float x1 = KF(kw, "x1"), y1 = KF(kw, "y1");
                        go.transform.position = Cell((x + x1 + 1) / 2f, (row + y1 + 1) / 2f);
                        var a = go.AddComponent<AmbushRoom>();
                        a.id = kw["id"]; a.waves = kw.TryGetValue("waves", out var wv) ? wv : ""; a.boss = kw.ContainsKey("boss");
                        a.area = Rect.MinMaxRect(x, d.h - (y1 + 1), x1 + 1, d.h - row);
                        ambush[a.id] = a;
                        break;
                    }
                    case "secretwall":
                    {
                        var s = Fr("castle_wallface_crack");
                        if (s.Length == 0) break;
                        float w = KF(kw, "w", 3), h = KF(kw, "h", 1);
                        var c = Cell(x, row);
                        var go = new GameObject("SecretWall"); go.transform.SetParent(root, false); go.transform.position = c;
                        for (int i = 0; i < (int)w; i++)
                            for (int j = 0; j < (int)h; j++)
                            {
                                var t = new GameObject("crack"); t.transform.SetParent(go.transform, false);
                                t.transform.localPosition = new Vector3(i - (w - 1) / 2f, -(j - (h - 1) / 2f), 0);
                                var sr = t.AddComponent<SpriteRenderer>(); sr.sprite = s[0]; sr.sortingOrder = -56; sr.color = dark * 3.2f;
                            }
                        var bc = go.AddComponent<BoxCollider2D>(); bc.size = new Vector2(w, h);
                        var bk = go.AddComponent<Breakable>(); bk.coinChance = 0; bk.potionChance = 0;
                        go.AddComponent<SecretWall>().id = kw["id"];
                        break;
                    }
                    case "spikes":
                    {
                        var fr = Fr("castle_spiketrap_anim_16x24");
                        if (fr.Length == 0) break;
                        var go = Deco(root, "SpikeTrap", fr[0], new Vector3(x, d.h - row - 0.5f, 0), default, 0, -50);
                        var t = go.AddComponent<SpikeTrap>(); t.frames = fr; t.period = KF(kw, "period", 2.6f); t.offset = KF(kw, "offset");
                        break;
                    }
                    case "firejet":
                    {
                        var fr = Fr("castle_firejet_anim_16x48");
                        if (fr.Length == 0) break;
                        var go = Deco(root, "FireJet", fr[0], new Vector3(x, d.h - row - 0.5f, 0), default, 0, 0);
                        LightGlow.Attach(go.transform, new Vector2(0, 1.4f), 2.4f, new Color(1f, 0.5f, 0.15f), 0.7f, true);
                        var t = go.AddComponent<FireJet>(); t.frames = fr; t.period = KF(kw, "period", 3f); t.offset = KF(kw, "offset"); t.damage = 2;
                        break;
                    }
                    case "saw":
                    {
                        var fr = Fr("castle_saw_anim_44x26");
                        if (fr.Length == 0) break;
                        var a = Cell(x, row); var b = Cell(KF(kw, "bx"), KF(kw, "by"));
                        var go = Deco(root, "SawBlade", fr[0], a, default, 0, 0);
                        var t = go.AddComponent<SawBlade>(); t.frames = fr; t.a = a; t.b = b; t.speed = KF(kw, "speed", 2.6f); t.damage = 2;
                        break;
                    }
                    case "pit":
                    {
                        float x1 = KF(kw, "x1"), y1 = KF(kw, "y1");
                        var go = new GameObject("Pit"); go.transform.SetParent(root, false);
                        go.transform.position = Cell((x + x1 + 1) / 2f, (row + y1 + 1) / 2f);
                        var pt = go.AddComponent<PitTrap>();
                        pt.area = Rect.MinMaxRect(x + 0.15f, d.h - (y1 + 1) + 0.1f, x1 + 0.85f, d.h - row - 0.3f);
                        break;
                    }
                    case "platform":
                    {
                        var s = Fr("castle_platform");
                        if (s.Length == 0) break;
                        var a = Cell(x, row); var b = Cell(KF(kw, "bx"), KF(kw, "by"));
                        var go = Deco(root, "MovingPlatform", s[0], a, default, 0, -55);
                        var mp = go.AddComponent<MovingPlatform>(); mp.a = a; mp.b = b; mp.speed = KF(kw, "speed", 1.6f);
                        break;
                    }
                    case "lurker":
                    {
                        var go = new GameObject("Lurker"); go.transform.SetParent(root, false); go.transform.position = Cell(x, row);
                        var lk = go.AddComponent<Lurker>(); lk.types = kw["types"]; lk.radius = KF(kw, "radius", 4.5f);
                        lk.spots = kw.TryGetValue("spots", out var sp)
                            ? sp.Split(';').Where(z => z.Contains(',')).Select(z => { var q = z.Split(','); return Cell(Fl(q[0]), Fl(q[1])); }).ToArray()
                            : new Vector2[0];
                        break;
                    }
                    case "pickup":
                    {
                        var a = GameAssets.I ?? AssetDatabase.LoadAssetAtPath<GameAssets>(GameRoot + "/Resources/GameAssets.asset");
                        string k = S("kind", "heart");
                        int amount = (int)KF(kw, "n", 1);
                        GameObject prefab = k == "arrows" ? AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/ArrowBundle.prefab")
                                                          : AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/Coin.prefab");
                        if (prefab == null) break;
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
                        go.transform.position = Cell(x, row);
                        var pk = go.GetComponent<Pickup>();
                        if (pk == null) break;
                        var sr = go.GetComponentInChildren<SpriteRenderer>();
                        switch (k)
                        {
                            case "heart": pk.kind = PickupKind.Heart; pk.amount = 4 * amount; if (sr) sr.sprite = Fr("castle_heart")[0]; break;
                            case "potion": pk.kind = PickupKind.Material; pk.itemId = "medicina"; pk.amount = amount; if (sr) sr.sprite = Fr("castle_potion_red_anim_18x30")[0]; break;
                            case "bomb": pk.kind = PickupKind.Material; pk.itemId = "bomba"; pk.amount = amount; var bm = CraftDB.Get("bomba"); if (sr && a != null && bm != null) sr.sprite = a.MatIcon(bm.icon); break;
                            case "arrows": pk.kind = PickupKind.Arrows; pk.amount = amount; break;
                        }
                        break;
                    }
                    case "stairs":
                    {
                        var s = One(WA + "Catacombs/stairs_arch.png");
                        if (s == null) break;
                        Deco(root, kw.TryGetValue("dir", out var dir) && dir == "up" ? "StairsUp" : "StairsDown", s, Foot(x, row + 0.6f),
                             new Vector2(1.8f, 0.3f), 1.4f, -5);
                        break;
                    }
                    case "backwall":
                    {
                        var s = Fr("castle_hall_backwall");
                        if (s.Length == 0) break;
                        var go = Deco(root, "HallBackWall", s[0], new Vector3(x, d.h - row - 1f, 0), default, 0, -59);
                        go.transform.localScale = new Vector3(1f, 0.55f, 1f);          // squashed: it is the hall's north wall seen from above
                        break;
                    }
                    case "entrance":
                    {
                        string b = S("biome", "a");
                        var s = One(CA + $"castle_entrance_{b}.png");
                        if (s == null) break;
                        var foot = new Vector3(x + 0.5f, d.h - row, 0);
                        var go = Deco(root, "CastleGate_" + b, s, foot, default, 0, 0);
                        go.transform.localScale = new Vector3(1.6f, 1.6f, 1f);           // a real castle on the map: ~16 x 14 cells (colliders and glows scale with it)
                        foreach (var (cx, cw) in new[] { (-3.1f, 3.8f), (3.1f, 3.8f) })        // the walls each side of the gate
                        {
                            var bc = go.AddComponent<BoxCollider2D>(); bc.size = new Vector2(cw, 2.2f); bc.offset = new Vector2(cx, 1.3f);
                        }
                        var back = go.AddComponent<BoxCollider2D>(); back.size = new Vector2(2.4f, 1.2f); back.offset = new Vector2(0, 2.4f);
                        go.AddComponent<Sign>().text = (text ?? "UN CASTILLO") + ". SUS PUERTAS ESTÁN ABIERTAS... PARA ENTRAR.";
                        LightGlow.Attach(go.transform, new Vector2(-1.9f, 1.6f), 2.2f, new Color(1f, 0.62f, 0.28f), 0.6f, true);
                        LightGlow.Attach(go.transform, new Vector2(1.9f, 1.6f), 2.2f, new Color(1f, 0.62f, 0.28f), 0.6f, true);
                        break;
                    }
                }
            }
            foreach (var (id, bars, reward) in pending)
            {
                if (!ambush.TryGetValue(id, out var a)) continue;
                if (bars) a.bars.Add(bars);
                if (reward) a.reward = reward;
            }
            Debug.Log($"[GameBuilder] castles: {nfloors} floors, {n} objects, {ambush.Count} ambush rooms");
        }
    }
}
