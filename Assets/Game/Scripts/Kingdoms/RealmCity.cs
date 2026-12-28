using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WoodsGame
{
    /// <summary>A royal capital (2026-12-26): the city, the castle and every room behind a door, read from Resources/Reinos/&lt;id&gt;.txt
    /// (Tools/reinos/ciudad.py, which also proves on the plan that every door, stair and counter can be reached). Its
    /// streets stand in the open world, inside the country of the kingdom (RealmLand): you walk in through the gate of the walls. The rooms
    /// behind the doors are kept far east of the Earth. Only one city is built at a time, when the hero comes near.</summary>
    public partial class RealmCity : MonoBehaviour
    {
        public const float X0 = 3200, Y0 = 60, StepX = 260, StepY = 300; public const int W = 232, H = 256;
        public class Area { public string kind, name; public Rect rect; }
        public class Post { public string kind, extra, room; public Vector2 at; public int i; public Walker w; public float again; public Vector2? to; public RealmFolk.Person who; }
        public class Use { public string kind, extra, room; public Vector2 at; }
        public class Home { public string id; public Vector2 door; public int price; }

        static RealmCity _root; static float _awaySince;
        public static RealmCity I => _root;
        public Realms.Def def; Vector2 _o; string[] _g; int _cw, _ch; string _title, _castleName; Vector2 _last, _ahead;
        public readonly List<Area> areas = new List<Area>(); public readonly List<Post> posts = new List<Post>(); public readonly List<Use> uses = new List<Use>(); public readonly List<Home> homes = new List<Home>();
        public readonly Dictionary<string, Interior> rooms = new Dictionary<string, Interior>(); public readonly List<RealmStair> stairs = new List<RealmStair>(); public readonly List<RealmBar> bars = new List<RealmBar>();
        public Vector2 Entry { get; private set; } public Vector2 ExitAt { get; private set; } public Vector2 Plaza { get; private set; } public Vector2 CastleDoor { get; private set; } public float PlazaSize { get; private set; } = 9;
        public string Title => _title; public string CastleName => _castleName;
        /// <summary>The streets, without the rooms.</summary>
        public Rect Streets => StreetsOf(def.Index);
        const int CW = RealmLand.CW, CH = RealmLand.CH;
        public static Rect StreetsOf(int i) { var l = RealmLand.On ? RealmLand.All[i] : null; return l != null ? l.city : new Rect(OriginOf(i).x, OriginOf(i).y + H - CH, CW, CH); }
        /// <summary>How far a point is from the walls of a capital (0 or less: inside).</summary>
        public static float Gap(int i, Vector2 p) => Gap(StreetsOf(i), p);
        /// <summary>In the city, or so close to its gate that its people can be seen.</summary>
        public bool Close(Vector2 p) => IndexAt(p) == def.Index || Gap(def.Index, p) < 18f;

        // ------------------------------------------------------------ where things are
        public static Vector2 OriginOf(int i) => new Vector2(X0 + i % 3 * StepX, Y0 + i / 3 * StepY);
        public static int IndexAt(Vector2 p)
        {
            if (p.x < X0 - 1) { if (!RealmLand.On || p.x > 720f) return -1; for (int k = 0; k < RealmLand.All.Count; k++) if (RealmLand.All[k].city.Contains(p)) return k; return -1; }
            int i = Mathf.FloorToInt((p.x - X0) / StepX), j = Mathf.FloorToInt((p.y - Y0) / StepY); if (i < 0 || i > 2 || j < 0 || j > 1) return -1;
            var o = OriginOf(j * 3 + i); return p.x <= o.x + W && p.y <= o.y + H ? j * 3 + i : -1;
        }
        public static bool Contains(Vector2 p) => IndexAt(p) >= 0;
        public static bool PlayerInside { get { var p = PlayerController.Current; return p != null && Contains(p.transform.position); } }
        /// <summary>The kingdom the hero is in (null = none).</summary>
        public static Realms.Def Here { get { var p = PlayerController.Current; int i = p != null ? IndexAt(p.transform.position) : -1; return i < 0 ? null : Realms.All[i]; } }
        public static char RegionOf(Vector2 p) { int i = IndexAt(p); return i < 0 ? '\0' : Realms.All[i].region; }
        const string Hard = "#wWTxXc";
        char T(int x, int row) => row >= 0 && row < H && x >= 0 && x < W ? _g[row][x] : 'x';
        public static bool Walkable(Vector2 p)
        {
            if (_root == null || _root._g == null) return false; var c = _root.CellOf(p); return Hard.IndexOf(_root.T(c.x, c.y)) < 0;
        }
        public static Rect ViewOf(Vector2 p)
        {
            var r = Interior.At(p); if (r != null) return r.bounds; if (p.x < X0 - 1) return StreetsOf(Mathf.Max(0, IndexAt(p))); var o = OriginOf(Mathf.Max(0, IndexAt(p))); return new Rect(o.x, o.y, W, H);
        }
        public Area AreaAt(Vector2 p) { Area best = null; foreach (var a in areas) if (a.rect.Contains(p) && (best == null || a.rect.width * a.rect.height < best.rect.width * best.rect.height)) best = a; return best; }
        public Area Get(string kind) => areas.Find(a => a.kind == kind);
        /// <summary>Plan to world: the streets lie in the kingdom's land, the rooms in their own place.</summary>
        Vector2 At(float x, float y) => Outdoors(x, y) ? new Vector2(Streets.xMin + x, Streets.yMax - y) : new Vector2(_o.x + x, _o.y + H - y);
        static bool Outdoors(float x, float y) => x <= CW && y <= CH + 0.5f;
        public Vector2 FromPlan(float x, float y) => At(x, y);
        Vector2Int CellOf(Vector2 p) { var s = Streets; return s.Contains(p) ? new Vector2Int(Mathf.FloorToInt(p.x - s.xMin), CH - 1 - Mathf.FloorToInt(p.y - s.yMin)) : new Vector2Int(Mathf.FloorToInt(p.x - _o.x), H - 1 - Mathf.FloorToInt(p.y - _o.y)); }

        /// <summary>A free spot inside a district or a room: always the same for the same salt.</summary>
        public Vector2? SpotIn(string kind, int salt)
        {
            var a = Get(kind); if (a == null) return null; var rnd = new System.Random(salt * 7919 + kind.Length * 31 + def.Index);
            for (int k = 0; k < 60; k++) { var q = new Vector2(a.rect.xMin + 1f + (float)rnd.NextDouble() * (a.rect.width - 2f), a.rect.yMin + 1f + (float)rnd.NextDouble() * (a.rect.height - 2f)); if (Roomy(q)) return q; }
            return null;
        }
        /// <summary>The cell and its neighbours can be walked.</summary>
        public static bool Roomy(Vector2 q) => Walkable(q) && Walkable(q + Vector2.up * 0.7f) && Walkable(q + Vector2.down * 0.6f) && Walkable(q + Vector2.left * 0.7f) && Walkable(q + Vector2.right * 0.7f);

        /// <summary>The way along the streets between two points, a stop every few steps (null = none).</summary>
        public List<Vector2> Path(Vector2 a, Vector2 b)
        {
            Vector2Int C(Vector2 p) => CellOf(p); Vector2Int s = C(a), e = C(b); var from = new Dictionary<Vector2Int, Vector2Int> { [s] = s }; var q = new Queue<Vector2Int>(); q.Enqueue(s); bool Ok(Vector2Int c, int r) { for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++) if (Hard.IndexOf(T(c.x + dx, c.y + dy)) >= 0) return false; return true; }
            foreach (int wide in new[] { 1, 0 })
            {
                from.Clear(); from[s] = s; q.Clear(); q.Enqueue(s);
                while (q.Count > 0 && !from.ContainsKey(e)) { var c = q.Dequeue(); foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }) { var n = c + d; if (from.ContainsKey(n) || n != e && !Ok(n, wide)) continue; from[n] = c; q.Enqueue(n); } }
                if (!from.ContainsKey(e)) continue; var way = new List<Vector2>(); int k = 0; for (var c = e; c != s; c = from[c]) { var pr = from[c]; bool turn = pr != s && from[pr] - pr != pr - c; if (k++ % 4 == 0 || turn) way.Add(At(c.x + 0.5f, c.y + 0.5f)); } way.Add(a); way.Reverse(); return way;
            }
            return null;
        }

        // ------------------------------------------------------------ travel
        public static RealmCity Ready(Realms.Def d)
        {
            if (_root != null && _root.def == d) return _root; if (_root != null) { DestroyImmediate(_root.gameObject); _root = null; }
            RealmArt.Begin(d.id); _root = new GameObject("Reino_" + d.id).AddComponent<RealmCity>(); _root.def = d; _root._o = OriginOf(d.Index); _root.Make(); return _root;
        }
        public static void Enter(Realms.Def d)
        {
            var c = Ready(d); c._ahead = c.Entry; GameManager.TravelTo(c.Entry, Vector2.up, "", "");
        }
        /// <summary>The hero walks in through the gate.</summary>
        public static void Visit(Realms.Def d)
        {
            var c = _root; if (c == null || c.def != d) return; var s = GameManager.State; bool first = s.Set("reino_" + d.id); if (Interior.Current == null) UIRoot.TitleCard(c._title, first ? "CAPITAL DE " + d.name.ToUpperInvariant() : Court.Greeting(d)); if (!first) return; Sfx.Jingle("discover");
            Progression.AddXP(60 + s.level * 10); Quests.Refresh(); WorldSim.Tell(d.town, "corona", $"Las puertas de {d.name} se han abierto para {s.DisplayName}.");
        }
        public static void Leave()
        {
            var d = Here; if (d == null) return; Vector2 to = RealmGate.ArrivalOf(d); Court.LeftCity(); GameManager.TravelTo(to, Vector2.down, d.lands.Length > 0 ? "FUERA DE " + d.name.ToUpperInvariant() : "", "");
        }
        /// <summary>Between rooms, through a wall: the same city.</summary>
        public static void Jump(Vector2 to, Vector2 face, string title = "") { if (_root) _root._ahead = to; GameManager.TravelTo(to, face, title, ""); }
        /// <summary>After any trip (GameManager): the room you arrive at, or none.</summary>
        public static void Arrived(Vector2 at) { if (Contains(at) || Interior.Current != null && Contains(Interior.Current.entry)) { Interior.Current = Contains(at) ? Interior.At(at) : null; Interior.EnteredAt = Time.time; } }
        /// <summary>A game that was saved inside a kingdom: the city is built around the hero before the first frame is seen.</summary>
        public static void Resume(Vector2 at) { int i = IndexAt(at); if (i < 0) return; Ready(Realms.All[i]); if (at.x >= X0 - 1 && Interior.At(at) == null) { at = _root.Entry; var hero = PlayerController.Current; if (hero) { hero.transform.position = at; hero.GetComponent<Rigidbody2D>().position = at; } } Interior.Current = Interior.At(at); _root._last = at; _root.Stream(at, true); CameraFollow.SnapTo(at + Vector2.up * 0.5f); }

        // ------------------------------------------------------------ build
        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        void Make()
        {
            var txt = Resources.Load<TextAsset>("Reinos/" + def.id); if (txt == null) { Debug.LogError("[Reinos] falta Resources/Reinos/" + def.id + ".txt (python Tools/reinos/ciudad.py)"); return; }
            var lines = txt.text.Replace("\r", "").Split('\n'); Resources.UnloadAsset(txt); int gi = Array.IndexOf(lines, "GRID") + 1; _g = new string[H]; for (int r = 0; r < H; r++) _g[r] = lines[gi + r];
            _ground = new GameObject("Suelo").transform; _ground.SetParent(transform, false); Boxes(new GameObject("Muros")); var glow = new Color(1f, 0.78f, 0.45f); if (def.id == "noxheim") glow = new Color(0.86f, 0.62f, 1f);
            for (int li = 0; li < gi - 1; li++)
            {
                var l = lines[li]; var p = l.Split(' '); if (p.Length < 2) continue; string Rest(int k) => p.Length > k ? string.Join(" ", p, k, p.Length - k) : ""; Vector2 P(int k) => At(F(p[k]), F(p[k + 1]));
                switch (p[0])
                {
                    case "SIZE": _cw = int.Parse(p[3]); _ch = int.Parse(p[4]); break;
                    case "CITY": _title = Rest(1); break;
                    case "CASTLENAME": _castleName = Rest(1); break;
                    case "FRAMES": RealmArt.Frames(p[1], int.Parse(p[2])); break;
                    case "AREA": { float x = F(p[2]), y = F(p[3]), w = F(p[4]), h = F(p[5]); var tl = At(x, y); areas.Add(new Area { kind = p[1], name = Rest(6), rect = new Rect(tl.x, tl.y - h, w, h) }); break; }
                    case "ENTRY": Entry = P(1); break;
                    case "EXIT": ExitAt = P(1); break;
                    case "PLAZA": Plaza = P(1); PlazaSize = F(p[3]); break;
                    case "CASTLE": CastleDoor = P(1); break;
                    case "ART": { string n = p[1]; var q = P(2); int ord = p.Length > 4 ? int.Parse(p[4]) : 0; Later(q, () => Art(n, RealmArt.Get(n), q, ord)); break; }
                    case "ARTX": { string n = p[1]; var q = P(2); int ord = p.Length > 4 ? int.Parse(p[4]) : 0; Later(q, () => Art(n, RealmArt.Old(n), q, ord)); break; }
                    case "LIGHT": { var q = P(1); float rad = F(p[3]), str = F(p[4]); bool room = q.x >= X0 - 1; Later(q, () => { var g = new GameObject("Luz"); g.transform.SetParent(_into, false); g.transform.position = q; LightGlow.Attach(g.transform, Vector2.zero, rad, glow, str, room); }); break; }
                    case "POST": posts.Add(new Post { kind = p[1], at = P(2), extra = Rest(4), i = posts.Count }); break;
                    case "USE": uses.Add(new Use { kind = p[1], at = P(2), extra = Rest(4) }); break;
                    case "ROOM": Room(p[1], F(p[2]), F(p[3]), F(p[4]), F(p[5]), P(6), p[8], P(9), Rest(11)); break;
                    case "HOME": homes.Add(new Home { id = p[1], door = P(2), price = int.Parse(p[4]) }); break;
                    case "STAIR": { var g = Thing("Escalera", P(1)); var st = g.AddComponent<RealmStair>(); st.to = p[3]; st.back = p[4] == "1"; st.city = this; stairs.Add(st); break; }
                    case "HIDDEN": { Vector2 a = P(1), b = P(3); Hidden(a, b); break; }
                    case "GUARD": { float x = F(p[2]), y = F(p[3]), w = F(p[4]), h = F(p[5]); var g = Thing("Paso_" + p[1], At(x + w / 2f, y + h / 2f)); var bar = g.AddComponent<RealmBar>(); bar.Init(this, p[1], new Vector2(w, h), int.Parse(p[6])); bars.Add(bar); break; }
                    case "SIGN": { var q = P(1); string n = Rest(3); Later(q, () => { var sr = Art("letrero", RealmArt.Get("letrero"), q, 0); if (sr) Spot.Add(sr.gameObject, () => UIRoot.ShowDialog(n + "\n" + Court.SignLine(this)), 1.9f); }); break; }
                    case "HORSE": { var q = P(1); bool flip = li % 2 == 0; Later(q, () => { var sr = Art("caballo", SouthLands.Art("Living/caballo_anim_48x40"), q, 0, 2.5f, 2); if (sr) { sr.flipX = flip; Spot.Add(sr.gameObject, () => { Sfx.Play("eat", 0.5f); UIRoot.Say(sr.transform, "Te huele la mano y resopla."); }, 1.8f); } }); break; }
                    case "CART": { var q = P(1); Later(q, () => Art("carro", SouthLands.Art("Living/carro_azul_anim_48x40"), q, 0, 0, 1)); break; }
                }
            }
            foreach (var u in uses) { var v = u; v.room = RoomIdAt(v.at); Later(v.at, () => { var g = Thing("Uso_" + v.kind, v.at); g.transform.SetParent(_into, true); Court.Wire(this, v, g); }); }
            foreach (var q in posts) q.room = RoomIdAt(q.at); foreach (var h in homes) { var v = h; Later(v.door, () => { var g = Thing("Venta", v.door + new Vector2(1.3f, 0)); g.transform.SetParent(_into, true); Court.WireHome(this, v, g); }); }
            foreach (var kv in rooms) if (kv.Key == "castillo") { var q = CastleDoor + Vector2.up * 0.95f; Later(q, () => { var sr = Art("castillo_puerta", RealmArt.Get("castillo_puerta"), q, 0, 0, 1); if (sr) sr.gameObject.AddComponent<RealmDoor>().frames = RealmArt.Get("castillo_puerta"); }); }
            gameObject.AddComponent<RealmFolk>().city = this; gameObject.AddComponent<Court>().city = this; Chimneys(lines, gi);
        }
        string RoomIdAt(Vector2 p) { foreach (var kv in rooms) if (kv.Value.bounds.Contains(p)) return kv.Key; return ""; }
        GameObject Thing(string n, Vector2 at) { var g = new GameObject(n); g.transform.SetParent(transform, false); g.transform.position = at; return g; }

        void Room(string id, float x0, float y0, float x1, float y1, Vector2 entry, string template, Vector2 outside, string title)
        {
            var g = Thing("Interior_" + id, entry); g.SetActive(false); var r = g.AddComponent<Interior>(); r.title = title; r.template = template; r.bounds = new Rect(_o.x + x0, _o.y + H - y1 - 1f, x1 - x0 + 1f, y1 - y0 + 1f); r.entry = entry; r.outside = outside; g.SetActive(true); rooms[id] = r;
            if (id == "alta" || id == "mazmorra") return;                                     // these are left by the stairs
            var e = Thing("Exit", entry + Vector2.down * 0.5f); e.transform.SetParent(g.transform, true); var c = e.AddComponent<BoxCollider2D>(); c.isTrigger = true; c.size = new Vector2(1.6f, 0.7f); e.AddComponent<InteriorExit>().interior = r;
            var d = Thing("Puerta_" + id, outside + Vector2.up * 0.75f); var hd = d.AddComponent<HouseDoor>(); hd.interior = r; hd.promptHeight = 1.5f;
        }

        /// <summary>The passage nobody mentions: behind the library's shelves, down to the secret chamber.</summary>
        void Hidden(Vector2 a, Vector2 b)
        {
            string flag = "reino_pasadizo_" + def.id; var go = Thing("Pasadizo", a + Vector2.down * 0.3f);
            Spot.Add(go, () =>
            {
                var s = GameManager.State; if (s.Has(flag)) { Sfx.Play("door_open", 0.7f); Jump(b, Vector2.down, "CÁMARA SECRETA"); return; }
                WorldUI.Choice("Estantería", "Un libro no tiene polvo. Todos los demás, sí.", new[] { "Tirar del libro", "Dejarlo estar" }, new Action[] { () => { WorldUI.CloseAll(); s.Set(flag); Sfx.Play("quake", 0.6f); CameraFollow.Shake(0.4f, 0.05f); Court.Secret(this, "pasadizo"); Jump(b, Vector2.down, "CÁMARA SECRETA"); }, WorldUI.CloseAll });
            }, 1.3f);
            var up = Thing("PasadizoVuelta", b + Vector2.up * 0.4f); Spot.Add(up, () => { Sfx.Play("door_open", 0.7f); Jump(a + Vector2.down * 0.9f, Vector2.down, "BIBLIOTECA"); }, 1.3f);
        }

        /// <summary>The solid cells, joined in as few boxes as possible.</summary>
        void Boxes(GameObject on)
        {
            on.transform.SetParent(transform, false); var used = new bool[H, W]; bool S(int x, int r) => Hard.IndexOf(_g[r][x]) >= 0; bool Out(int x, int r) => x < CW && r < CH;
            for (int r = 0; r < H; r++) for (int x = 0; x < W; x++)
                {
                    if (used[r, x] || !S(x, r)) continue; int w = 0; bool street = Out(x, r); while (x + w < W && Out(x + w, r) == street && !used[r, x + w] && S(x + w, r)) w++; int h = 1;
                    while (r + h < H) { bool ok = true; for (int k = 0; k < w && ok; k++) ok = !used[r + h, x + k] && Out(x + k, r + h) == street && S(x + k, r + h); if (!ok) break; h++; }
                    for (int dy = 0; dy < h; dy++) for (int k = 0; k < w; k++) used[r + dy, x + k] = true;
                    var bc = on.AddComponent<BoxCollider2D>(); bc.size = new Vector2(w, h); var st = Streets; bc.offset = new Vector2((street ? st.xMin : _o.x) + x + w / 2f, (street ? st.yMax : _o.y + H) - r - h / 2f);
                }
        }

        SpriteRenderer Art(string n, Sprite[] f, Vector2 at, int order, float fps = 8f, int frames = 0)
        {
            if (f == null || f.Length == 0) return null; var go = new GameObject(n); go.transform.SetParent(_into ? _into : transform, false); go.transform.position = at; var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = f[0]; sr.sortingOrder = order; sr.spriteSortPoint = SpriteSortPoint.Pivot;
            if (n == "campana") { go.AddComponent<RealmBell>().frames = f; return sr; }
            if (n == "Living/cofre") return sr; int k = frames > 0 ? Mathf.Min(frames, f.Length) : f.Length; if (k > 1 && fps > 0) { var an = go.AddComponent<FrameLoop>(); var use = new Sprite[k]; Array.Copy(f, use, k); an.Init(use, fps); }
            if (n == "fuente") { var snd = go.AddComponent<RoomSound>(); snd.sound = "fountain"; snd.every = 4f; snd.volume = 0.3f; Spot.Add(go, () => Court.Fountain(this), 2.2f); }
            return sr;
        }

        /// <summary>Smoke over the kitchens, inns and forges.</summary>
        void Chimneys(string[] lines, int gi)
        {
            for (int i = 0; i < gi - 1; i++)
            {
                if (!lines[i].StartsWith("ART ")) continue; var p = lines[i].Split(' '); float up = p[1] == "casa1" ? 4.9f : p[1] == "casa2" ? 4.7f : p[1] == "casa3" ? 4f : p[1] == "posada" ? 4.8f : p[1] == "taberna" ? 5f : p[1] == "herreria" ? 4.5f : 0f; if (up == 0) continue;
                var q = At(F(p[2]), F(p[3])) + new Vector2(1.2f, up); int salt = i; Later(q, () => { var g = Thing("Humo", q); g.transform.SetParent(_into, true); g.AddComponent<RealmSmoke>().salt = salt; });
            }
        }

        // ------------------------------------------------------------ nearness
        const int Sec = 20; const float Wake = 24f, Doze = 40f, Chunk = 32f;
        class Sector { public Transform root; public Rect rect; public readonly List<Action> build = new List<Action>(); public int next; }
        readonly Dictionary<Vector2Int, Sector> _sectors = new Dictionary<Vector2Int, Sector>(); readonly Dictionary<Vector3Int, SpriteRenderer> _chunks = new Dictionary<Vector3Int, SpriteRenderer>(); Transform _into, _ground; float _nextStream;
        public int SectorsAwake { get { int n = 0; foreach (var s in _sectors.Values) if (s.root && s.root.gameObject.activeSelf) n++; return n; } }
        public int ChunksLoaded => _chunks.Count;
        static float Gap(Rect r, Vector2 p) => Mathf.Max(Mathf.Max(r.xMin - p.x, p.x - r.xMax), Mathf.Max(r.yMin - p.y, p.y - r.yMax));
        void Later(Vector2 at, Action make)
        {
            int i = Mathf.FloorToInt(at.x / Sec), j = Mathf.FloorToInt(at.y / Sec); var k = new Vector2Int(i, j); if (!_sectors.TryGetValue(k, out var s)) _sectors[k] = s = new Sector { rect = new Rect(i * Sec, j * Sec, Sec, Sec) }; s.build.Add(make);
        }
        public void Stream(Vector2 p, bool now)
        {
            int budget = now ? int.MaxValue : 14;
            foreach (var s in _sectors.Values)
            {
                float d = Gap(s.rect, p); if (d > Doze) { if (s.root && s.root.gameObject.activeSelf) s.root.gameObject.SetActive(false); continue; }
                if (d > Wake) continue; if (s.root == null) { s.root = new GameObject("Sector").transform; s.root.SetParent(transform, false); } if (!s.root.gameObject.activeSelf) s.root.gameObject.SetActive(true);
                if (s.next >= s.build.Count || budget <= 0) continue; _into = s.root; try { while (s.next < s.build.Count && budget-- > 0) s.build[s.next++](); } finally { _into = null; }
            }
            if (!now && Time.time < _nextStream) return; _nextStream = Time.time + 0.2f; int part = p.x < X0 - 1 ? 0 : 1; var st = Streets; int ci = Mathf.FloorToInt((p.x - (part == 0 ? st.xMin : _o.x)) / Chunk), cj = Mathf.FloorToInt(((part == 0 ? st.yMax : _o.y + H) - p.y) / Chunk); bool one = false;
            for (int j = cj - 1; j <= cj + 1; j++) for (int i = ci - 1; i <= ci + 1; i++)
                {
                    var k = new Vector3Int(i, j, part); if (part == 0 && (i * 32 >= CW || j * 32 >= CH) || _chunks.ContainsKey(k) || i < 0 || j < 0 || i * 32 >= W || j * 32 >= H || one && !now || Gap(ChunkRect(k), p) > Wake) continue;
                    var t = RealmArt.Picture($"{def.id}/suelo_{i}_{j}"); if (t == null) { _chunks[k] = null; continue; }
                    var go = new GameObject("suelo"); go.transform.SetParent(_ground, false); go.transform.position = new Vector2(ChunkRect(k).xMin, ChunkRect(k).yMax); var sr = go.AddComponent<SpriteRenderer>(); int cw = part == 0 ? Mathf.Min(t.width, (CW - i * 32) * 16) : t.width, ch = part == 0 ? Mathf.Min(t.height, (CH - j * 32) * 16) : t.height; sr.sprite = Sprite.Create(t, new Rect(0, t.height - ch, cw, ch), new Vector2(0, 1), 16f, 0, SpriteMeshType.FullRect); sr.sortingOrder = part == 0 ? -98 : -101; _chunks[k] = sr; one = true;
                }
            List<Vector3Int> gone = null; foreach (var kv in _chunks) if (kv.Value != null && Gap(ChunkRect(kv.Key), p) > Doze) (gone ??= new List<Vector3Int>()).Add(kv.Key);
            if (gone != null) foreach (var k in gone) { Free(_chunks[k]); _chunks.Remove(k); }
        }
        static void Free(SpriteRenderer sr) { if (sr == null) return; var s = sr.sprite; Destroy(sr.gameObject); if (s) { Destroy(s.texture); Destroy(s); } }
        Rect ChunkRect(Vector3Int k) { var s = Streets; return new Rect((k.z == 0 ? s.xMin : _o.x) + k.x * Chunk, (k.z == 0 ? s.yMax : _o.y + H) - (k.y + 1) * Chunk, Chunk, Chunk); }

        void Update()
        {
            var p = PlayerController.Current; if (p == null) return; Vector2 pp = p.transform.position; bool here = IndexAt(pp) == def.Index || Gap(def.Index, pp) < 70f;
            if (!here && !(GameManager.Transitioning && _ahead != default)) { if (_awaySince == 0) _awaySince = Time.time; if (Time.time - _awaySince > 12f && !GameManager.Transitioning) Destroy(gameObject); return; }
            _awaySince = 0; Vector2 near = GameManager.Transitioning && _ahead != default ? _ahead : pp; Stream(near, (near - _last).sqrMagnitude > 400f); _last = near; if (!GameManager.Transitioning) _ahead = default;
        }
        void OnDestroy() { foreach (var sr in _chunks.Values) Free(sr); if (_root == this || _root == null) { _root = null; RealmArt.Drop(); } if (_map) Destroy(_map); }

        // ------------------------------------------------------------ map
        Texture2D _map; public static Texture2D MapTexture() { if (_root == null) return null; if (_root._map == null) _root._map = RealmArt.Picture(_root.def.id + "/mapa"); return _root._map; }
        public static Rect MapRect => _root != null ? _root.Streets : new Rect(0, 0, 1, 1);
    }

    // ================================================================ the pieces
    /// <summary>A stair inside the castle.</summary>
    public class RealmStair : Interactable
    {
        public string to; public bool back; public RealmCity city; public override bool CanInteract => Interior.Current != null; void Start() => promptHeight = 1.4f;
        public override void Interact(PlayerController p)
        {
            var room = city.rooms.TryGetValue(to, out var r) ? r : null; if (room == null) return; Vector2 at = room.entry;
            if (back) { string mine = null; foreach (var kv in city.rooms) if (kv.Value.bounds.Contains(transform.position)) mine = kv.Key; foreach (var s in city.stairs) if (s.to == mine && !s.back) at = (Vector2)s.transform.position + Vector2.down * 1.2f; }
            RealmCity.Jump(at, Vector2.down, back ? "" : room.title);
        }
    }

    /// <summary>The great door of the castle: it opens by itself when somebody comes.</summary>
    public class RealmDoor : MonoBehaviour
    {
        public Sprite[] frames; float _k; bool _open; SpriteRenderer _sr; void Awake() => _sr = GetComponent<SpriteRenderer>();
        void Update()
        {
            var p = PlayerController.Current; if (p == null || frames == null || frames.Length == 0) return; bool open = ((Vector2)p.transform.position - (Vector2)transform.position).sqrMagnitude < 30f; if (open != _open) { _open = open; Sfx.PlayAt("dng_chain", transform.position, 0.5f); }
            _k = Mathf.MoveTowards(_k, open ? frames.Length - 1 : 0, Time.deltaTime * 9f); _sr.sprite = frames[Mathf.RoundToInt(_k)];
        }
    }

    /// <summary>The bell: it rings the hours of the day (and the alarm).</summary>
    public class RealmBell : MonoBehaviour
    {
        public Sprite[] frames; SpriteRenderer _sr; float _until, _next; int _hour = -1; public static float Alarm; void Awake() { _sr = GetComponent<SpriteRenderer>(); _hour = DayNight.Hour; }
        void Update()
        {
            int h = DayNight.Hour; if (h != _hour) { _hour = h; if (h % 3 == 0) _until = Time.time + 5f; } bool on = Time.time < _until || Time.time < Alarm; if (!on) { _sr.sprite = frames[0]; return; }
            _sr.sprite = frames[(int)(Time.time * 7f) % frames.Length]; if (Time.time > _next) { _next = Time.time + (Time.time < Alarm ? 0.7f : 1.6f); Sfx.PlayAt("bell", transform.position, 0.45f); }
        }
    }

    public class RealmSmoke : MonoBehaviour
    {
        public int salt; float _t; void Update() { if (Time.time < _t) return; int h = DayNight.Hour; bool lit = h >= 5 && h < 9 || h >= 12 && h < 15 || h >= 18 && h < 23 || salt % 3 == 0; _t = Time.time + (lit ? 0.42f : 3f); if (lit && Walker.OnScreen(transform.position)) Motes.One((Vector2)transform.position + Random.insideUnitCircle * 0.12f, new Vector2(0.22f, 0.6f), new Color(0.78f, 0.76f, 0.78f, 0.45f), 2.1f, 1.7f, false); }
    }

    /// <summary>A door of the castle that is not for everybody: two halberds until your title is enough.</summary>
    public class RealmBar : MonoBehaviour
    {
        public string room; public int need; RealmCity _c; BoxCollider2D _box; Walker _a; Vector2 _size; float _next, _say;
        public bool Shut => Realms.Of(_c.def.id).rank < need;
        public void Init(RealmCity c, string id, Vector2 size, int rank) { _c = c; room = id; need = rank; _size = size; _box = gameObject.AddComponent<BoxCollider2D>(); _box.size = size; _box.enabled = Shut; }
        void Update()
        {
            if (Time.time < _next) return; _next = Time.time + 0.3f; bool shut = Shut; if (_box.enabled != shut) _box.enabled = shut; var p = PlayerController.Current; bool near = p != null && ((Vector2)p.transform.position - (Vector2)transform.position).sqrMagnitude < 144f && Interior.Current != null;
            if (near && shut && _a == null)
            {
                _a = Walker.Rent(Looks.Get("HeroCrusader"), transform.position, "Guardia real", "realeza"); if (_a == null) return; _a.busy = true; _a.Uniform(_c.def.id); _a.face = _size.x > _size.y ? Vector2.down : transform.position.x > _c.Get("vestibulo").rect.center.x ? Vector2.left : Vector2.right;
                _a.talk = w => UIRoot.ShowDialog($"GUARDIA REAL: Solo pasa quien tenga el título de «{Realms.Title(_c.def, need)}» o uno mayor. Gánate el favor de la corona y vuelve.");
            }
            else if ((!near || !shut) && _a != null) { _a.Return(); _a = null; }
            if (_a != null && Time.time > _say && ((Vector2)p.transform.position - (Vector2)transform.position).sqrMagnitude < 5f) { _say = Time.time + 9f; _a.Say("Alto. Esta puerta no es para visitas."); }
        }
        void OnDestroy() { if (_a) _a.Return(); }
    }
}
