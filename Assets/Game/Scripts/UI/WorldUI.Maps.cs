using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>Map screen (M) and minimap, redesigned 2026-12-05.
    /// No more names written over the map: every important place is a symbol (towns, campfires and your rest point, caves
    /// and their bosses, the bosses of the story with a "!" when they are your next mission, townsfolk with a job for you,
    /// champions and elites, chests, shops, gates, what you built), and the name of the one under the cursor is shown below.
    /// Zoom (mouse wheel, Q/E, +/-, the buttons): far away the painted map; close up the map is built from the game's own
    /// pictures (WorldPictures) - its ground, houses, trees and rocks - so it looks like the game.
    /// Mark your destination (Enter / Space / click; again to remove it): a pin on the map and the minimap, and in the
    /// world an arrow by the hero points the way (to the cave mouth or the cave's exit first, if it is above or below).
    /// In a cave the map and the minimap show that cave (its real ground, its exits, chests, enemies and its boss) so you
    /// do not get lost; T switches to the world map.</summary>
    public partial class WorldUI
    {
        const float MapW = 312, MapH = 178, ViewW = 298, ViewH = 142;
        MapView _mapView, _miniView;
        Text _mapTitle, _mapHint, _mapZoomText;
        Texture2D _worldFog;
        string _worldFogKey;
        bool _worldView;                       // false: the cave / local map
        Vector2 _cursor;
        float _zoom = 1f;
        Vector2 _lastMouse;
        Vector2 _lastLayersCenter; float _lastLayersPpu = -1; bool _lastDetail;
        static readonly float[] Zooms = { 1f, 1.5f, 2f, 3f, 4f, 6f, 8f, 12f };
        int _zoomI;
        static readonly float[] Small = { 0.45f, 0.6f, 0.8f };
        static readonly Color Unseen = new Color(0.72f, 0.68f, 0.62f, 0.85f);

        public static bool MapOpen => _i != null && _i._map.gameObject.activeSelf;
        /// <summary>True while the map screen shows the world map (false: the cave or the local map).</summary>
        public static bool MapShowsWorld => _i != null && _i._worldView;

        static WorldInfo Wi => WorldInfo.Current;
        static bool InWorldMap => Wi == null || Wi.IsWorld;

        // ================================================================ points of interest
        /// <summary>In Hell the map (M) and the minimap show Hell; T shows the Earth.</summary>
        static bool InVoid => VoidDimension.PlayerInside; static bool InRealm => RealmCity.PlayerInside && RealmCity.I != null; static bool InHell => Beyond.Inside || InRealm;
        static string HellDungeon { get { var p = PlayerController.Current; return p != null && !InVoid && !InRealm ? HellDimension.DungeonAt(p.transform.position) : null; } }
        static Rect HellRect() { if (InRealm) return RealmCity.MapRect; if (InVoid) return VoidDimension.Bounds; var p = PlayerController.Current; return HellDungeon != null ? HellDimension.ViewRect(p.transform.position) : HellDimension.OpenMap; }
        bool HellView => InHell && !_worldView;

        /// <summary>The places of the Void you know: stones, rifts, lords, people, ores close to you.</summary>
        void GatherVoid()
        {
            var s = GameManager.State; var me = (Vector2)PlayerController.Current.transform.position;
            foreach (var (id, at) in VoidDimension.Stones) { bool on = s.Has(VoidDimension.StonePrefix + id); if (on || VoidDimension.Known(id[0])) Add(at, MapIcons.Icon.Bed, on ? MapIcons.Cyan : new Color(0.6f, 0.55f, 0.6f), "PIEDRA SIN NOMBRE: " + VoidDimension.RegionName(id[0]) + (on ? "" : " (DORMIDA)"), 8f, true); }
            foreach (var f in VoidDimension.Rifts) if (f && VoidDimension.Known(VoidDimension.RegionOf(f.transform.position))) Add(f.transform.position, MapIcons.Icon.Portal, new Color(0.8f, 0.6f, 1f), "FISURA" + (s.Has("void_rift_" + f.id) ? " A " + VoidDimension.RegionName(VoidDimension.RegionOf(f.to)) : ""), 8f, true);
            foreach (var l in VoidLords.All) if (VoidDimension.Lair(l.r) is Vector2 lair && VoidDimension.Known(l.r)) Add(lair, MapIcons.Icon.Boss, VoidDimension.Down(l.r) ? MapIcons.Built : MapIcons.Red, l.name + (VoidDimension.Down(l.r) ? " · VENCIDO" : ""), 11f, true);
            foreach (var n in VoidPerson.All) if (n && VoidDimension.Known(VoidDimension.RegionOf(n.transform.position))) Add(n.transform.position, MapIcons.Icon.Npc, MapIcons.Gold, VoidPerson.NameOf(n.id), 7f, true);
            Add(VoidDimension.Entry, MapIcons.Icon.Portal, MapIcons.Cyan, "PORTAL A LA TIERRA", 9f, true);
            foreach (var g in Object.FindObjectsByType<Gatherable>(FindObjectsSortMode.None)) if (VoidDimension.Contains(g.transform.position) && g.Ready && ((Vector2)g.transform.position - me).sqrMagnitude < 900f) Add(g.transform.position, MapIcons.Icon.Ore, new Color(0.8f, 0.7f, 1f), CraftDB.Get(g.MatId).name.ToUpperInvariant(), 6f);
            foreach (var ch in Object.FindObjectsByType<Chest>(FindObjectsSortMode.None)) if (!ch.IsOpen && ((Vector2)ch.transform.position - me).sqrMagnitude < 22f * 22f) Add(ch.transform.position, MapIcons.Icon.Chest, MapIcons.Chest, "COFRE", 6f, true);
            foreach (var e in EnemyController.Active) if (e != null && !e.isBoss && !e.health.IsDead && !e.ally && e.rank != EnemyRank.Normal && VoidDimension.Known(VoidDimension.RegionOf(e.transform.position))) Add(e.transform.position, MapIcons.Icon.Elite, MapIcons.Fire, e.displayName, 6f);
            if (QuestGuide.Target is Vector2 qt && VoidDimension.Contains(qt) && QuestGuide.Tracked(s) is { } fq) Add(qt, MapIcons.Icon.Quest, MapIcons.Quest, "SIGUES: " + fq.title, 10f, true); if (HeroSoulAt() is Vector2 soul && VoidDimension.Contains(soul)) Add(soul, MapIcons.Icon.Soul, Color.white, "TU ALMA", 9f, true);
        }

        /// <summary>The places of Hell you know: stones, portals, dungeons, giants, people, ores you have seen; what is missing, in the title.</summary>
        void GatherHell()
        {
            if (InRealm) { GatherRealm(); return; }
            if (InVoid) { GatherVoid(); return; }
            var s = GameManager.State; var r = HellRect(); bool deep = HellDungeon != null; var me = (Vector2)PlayerController.Current.transform.position; bool close = _zoomI >= 3;
            if (deep) Add(me, MapIcons.Icon.Dot, Color.clear, "", 1f);
            foreach (var (id, at) in HellDimension.Stones) if (r.Contains(at)) { bool on = s.Has("hell_ws_" + id); if (on || HellDimension.Known(id[0])) Add(at, MapIcons.Icon.Bed, on ? MapIcons.Cyan : new Color(0.6f, 0.55f, 0.6f), "PIEDRA DE RETORNO: " + HellDimension.RegionName(id[0]) + (on ? "" : " (DORMIDA)"), 8f, true); }
            foreach (var d in HellDimension.Dungeons) if (r.Contains(d.at) && HellDimension.Known(HellDimension.RegionOf(d.at))) { bool shut = d.id == "Q" && HellDimension.GiantsDown < 3; Add(d.at, shut ? MapIcons.Icon.Lock : MapIcons.Icon.Dungeon, s.Has("boss_H" + d.id) ? MapIcons.Built : MapIcons.Fire, shut ? $"ESCALERA SELLADA · {HellDimension.GiantsDown} DE 3 SELLOS" : d.name + (s.Has("boss_H" + d.id) ? " · CONQUISTADA" : ""), 9f, true); }
            foreach (char g in "EKM") if (HellDimension.Lair(g) is Vector2 lair && r.Contains(lair) && HellDimension.Known(g)) Add(lair, MapIcons.Icon.Boss, HellDimension.Calm(g) ? MapIcons.Built : MapIcons.Red, (g == 'E' ? "EL TITÁN DE MAGMA" : g == 'K' ? "IGNARATH, EL DRAGÓN" : "EL GENERAL CAÍDO") + (HellDimension.Calm(g) ? " · VENCIDO" : ""), 11f, true);
            if (HellDimension.Devil != null && !HellDimension.Devil.health.IsDead && r.Contains(HellDimension.Devil.transform.position)) Add(HellDimension.Devil.transform.position, MapIcons.Icon.Quest, MapIcons.Quest, "EL DIABLO", 11f, true);
            foreach (var q in HellDimension.Places)
            {
                if (!r.Contains(q.at) || !HellDimension.Known(q.region)) continue; bool near = (q.at - me).sqrMagnitude < 30f * 30f;
                switch (q.kind)
                {
                    case "mineral": if (close || near) Add(q.at, MapIcons.Icon.Ore, new Color(1f, 0.75f, 0.35f), q.name, 6f); break;
                    case "portal": bool open = HellRift.AwakeAt(q.at); Add(q.at, MapIcons.Icon.Portal, open ? MapIcons.Cyan : new Color(0.65f, 0.5f, 0.55f), q.name + (open ? "" : " (DORMIDO)"), 9f, true); break;
                    case "refugio": if (close || near) Add(q.at, MapIcons.Icon.Roof, new Color(0.6f, 0.85f, 1f), q.name, 7f); break;
                    case "jaula": if (!s.Has(q.name) && (close || near)) Add(q.at, MapIcons.Icon.Soul, new Color(0.5f, 1f, 0.95f), "ALMA ENJAULADA", 7f); break;
                    case "secreto": if (s.Has(q.name)) Add(q.at, MapIcons.Icon.Elite, MapIcons.PinCol, "PASO SECRETO", 7f); break;
                    case "camara": Add(q.at, MapIcons.Icon.Lock, MapIcons.Chest, q.name, 8f, true); break;
                    case "altar": Add(q.at, MapIcons.Icon.Elite, MapIcons.Red, q.name, 8f, true); break;
                    case "forja": Add(q.at, MapIcons.Icon.Shop, MapIcons.Fire, "FORJA INFERNAL: " + q.name, 8f, true); break;
                    case "mercader": Add(q.at, MapIcons.Icon.Shop, MapIcons.Gold, "MERCADER DE ALMAS: " + q.name, 8f, true); break;
                    case "npc": Add(q.at, MapIcons.Icon.Npc, MapIcons.Gold, q.name, 7f, true); break;
                    default: Add(q.at, q.kind == "castillo" ? MapIcons.Icon.Castle : q.kind == "volcan" ? MapIcons.Icon.Volcano : MapIcons.Icon.Elite, q.kind == "volcan" ? MapIcons.Red : MapIcons.Gold, q.name, q.kind == "volcan" ? 12f : 9f, true); break;
                }
            }
            if (HellDimension.EventPlace is Vector2 ev) Add(ev, MapIcons.Icon.Elite, MapIcons.Fire, "EVENTO: " + HellDimension.Current.name, 10f, true);
            if (QuestGuide.Target is Vector2 qt && r.Contains(qt) && QuestGuide.Tracked(s) is { } fq) Add(qt, MapIcons.Icon.Quest, MapIcons.Quest, "SIGUES: " + fq.title, 10f, true);
            foreach (var e in EnemyController.Active) if (e != null && !e.isBoss && !e.health.IsDead && !e.ally && e.rank != EnemyRank.Normal && r.Contains(e.transform.position) && HellDimension.Known(HellDimension.RegionOf(e.transform.position))) Add(e.transform.position, MapIcons.Icon.Elite, MapIcons.Fire, e.displayName, 6f);
            foreach (var ch in Object.FindObjectsByType<Chest>(FindObjectsSortMode.None)) if (!ch.IsOpen && r.Contains(ch.transform.position) && ((Vector2)ch.transform.position - me).sqrMagnitude < 22f * 22f) Add(ch.transform.position, MapIcons.Icon.Chest, MapIcons.Chest, "COFRE", 6f, true);
            if (HeroSoulAt() is Vector2 soul && r.Contains(soul)) Add(soul, MapIcons.Icon.Soul, Color.white, "TU ALMA", 9f, true);
        }
        static Vector2? HeroSoulAt() { var h = HeroSoul.Current; return h != null ? (Vector2?)h.transform.position : null; }

        struct Poi { public Vector2 pos; public MapIcons.Icon icon; public Color col; public string name; public float size; public bool always; }
        readonly List<Poi> _pois = new List<Poi>();
        float _poiAt = -10f;
        Poi? _hover;

        void BuildMapTexts()
        {
            var box = _map.Find("Box");
            _mapTitle = Label(box, "MAPA DEL MUNDO", new Vector2(0.5f, 1), new Vector2(0, -3), TextAnchor.UpperCenter, Ink);
            _mapHint = Label(box, "", new Vector2(0.5f, 0), new Vector2(0, 6), TextAnchor.LowerCenter, Ink2);
            _mapZoomText = Label(box, "", new Vector2(1, 1), new Vector2(-44, -3), TextAnchor.UpperRight, Ink2);
            // zoom buttons (mouse and touch)
            for (int i = 0; i < 2; i++)
            {
                int dir = i == 0 ? -1 : 1;
                var b = UIRoot.Rect(box, i == 0 ? "ZoomOut" : "ZoomIn", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30 + i * 12, -4), new Vector2(11, 11));
                var img = b.gameObject.AddComponent<Image>(); img.color = new Color(0.1f, 0.07f, 0.16f, 0.95f); img.raycastTarget = true; img.raycastPadding = new Vector4(i == 0 ? -5 : 0, -5, 0, -5);
                var t = Label(b, i == 0 ? "-" : "+", new Vector2(0.5f, 0.5f), new Vector2(0, 5), TextAnchor.MiddleCenter, SheetGold);
                var trig = b.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
                AddTrigger(trig, UnityEngine.EventSystems.EventTriggerType.PointerClick, () => ZoomBy(dir, _cursor));
            }
            // 2026-12-06: the mouse passing over never moves the map (the view ran off); 2026-12-29: the wheel and two fingers zoom, dragging pans
        }

        // ---------------------------------------------------------------- what the map shows
        /// <summary>World rectangle of the map being shown.</summary>
        Rect MapRect()
        {
            var wi = Wi;
            if (_worldView)
            {
                if (wi != null && wi.IsWorld) return wi.MapArea;
                return new Rect(0, 0, MapDB.SurfaceW, MapDB.SurfaceH);
            }
            if (InHell) return HellRect();
            var cave = WorldInfo.PlayerCave;
            if (cave != null) { var b = cave.Bounds; return new Rect(b.xMin - 2, b.yMin - 2, b.width + 4, b.height + 4); }
            return wi != null ? new Rect(0, 0, wi.width, wi.height) : new Rect(0, 0, 100, 100);
        }

        bool LiveWorld => Wi != null && (!_worldView || Wi.IsWorld);      // the objects of the shown map are in this scene

        Vector2 PlayerMapPos(PlayerController p)
        {
            if (p == null) return Vector2.zero;
            if (Interior.Current != null) return Interior.Current.outside;
            if (_worldView && Beyond.Inside) return HellGate.Current != null ? (Vector2)HellGate.Current.transform.position : Vector2.zero;
            if (_worldView && Wi != null && Wi.IsWorld)
            {
                var cave = WorldInfo.PlayerCave;                     // underground: you are shown at the cave's mouth
                var g = cave != null ? Gate(cave.id + ":IN") : null;
                if (g != null) return g.transform.position;
            }
            if (_worldView && Wi != null && !Wi.IsWorld)
            {
                var here = MapDB.Get(Wi.mapId);
                if (here != null && here.hasArea) return here.WorldAnchor;
            }
            return p.transform.position;
        }

        float FitPpu(Rect r, Vector2 view) => Mathf.Min(view.x / r.width, view.y / r.height);

        // ---------------------------------------------------------------- textures
        /// <summary>The painted overworld with the undiscovered regions greyed (works from any map).</summary>
        Texture2D WorldMapTexture(bool fog)
        {
            var wi = Wi;
            var sprite = wi != null && wi.IsWorld ? wi.mapSprite : (GameAssets.I ? GameAssets.I.worldMap : null);
            if (sprite == null) return null;
            var src = sprite.texture;
            string[] rows = wi != null && wi.IsWorld ? wi.regionRows : MapDB.WorldRegions;
            if (!fog || rows == null || rows.Length == 0) return src;
            // Stutter fix (2026-11-30): the regions you know are read once into a table, and the picture is only redrawn
            // when that set changes.
            var known = KnownRegions(out string sig);
            if (_worldFog != null && _worldFog.width == src.width && _worldFog.height == src.height && sig == _worldFogKey) return _worldFog;
            if (_worldFog == null || _worldFog.width != src.width || _worldFog.height != src.height)
                _worldFog = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color32[] px;
            try { px = src.GetPixels32(); } catch { return src; }
            _worldFogKey = sig;
            int w = src.width, h = src.height, rh = rows.Length, sw = MapDB.SurfaceW;
            for (int y = 0; y < h; y++)
            {
                string row = rows[rh - 1 - y * rh / h];
                for (int x = 0; x < w; x++)
                {
                    char r = row[Mathf.Min(row.Length - 1, x * Mathf.Min(sw, row.Length) / w)];
                    if (r < 128 && known[r]) continue;
                    int i = y * w + x;
                    var c = px[i];
                    byte g = (byte)((c.r + c.g + c.b) / 9 + 20);
                    px[i] = ((x + y) & 1) == 0 ? new Color32(g, g, (byte)(g + 12), 255) : new Color32((byte)(g - 8), (byte)(g - 8), g, 255);
                }
            }
            _worldFog.SetPixels32(px);
            _worldFog.Apply();
            return _worldFog;
        }

        static bool[] KnownRegions(out string sig)
        {
            var known = new bool[128];
            var key = new System.Text.StringBuilder();
            foreach (var f in GameManager.State.flags)
                if (f.Length == 8 && f.StartsWith("region_") && f[7] < 128) known[f[7]] = true;
            for (int c = 0; c < 128; c++) if (known[c]) key.Append((char)c);
            sig = key.ToString();
            return known;
        }

        Texture2D _cavePlan; string _cavePlanId;

        /// <summary>The plan of a cave from its cells: floor, the walls around it, water. One pixel per cell.</summary>
        Texture2D CavePlan(WorldInfo wi, MapDB.PlaceDef cave)
        {
            if (_cavePlan != null && _cavePlanId == cave.id) return _cavePlan;
            var b = cave.Bounds;
            int w = Mathf.RoundToInt(b.width), h = Mathf.RoundToInt(b.height), x0 = Mathf.RoundToInt(b.xMin), y0 = Mathf.RoundToInt(b.yMin);
            if (_cavePlan == null || _cavePlan.width != w || _cavePlan.height != h)
                _cavePlan = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            char T(int x, int y)
            {
                int row = wi.height - 1 - y;
                return wi.terrainRows != null && row >= 0 && row < wi.terrainRows.Length && x >= 0 && x < wi.terrainRows[row].Length ? wi.terrainRows[row][x] : 'k';
            }
            bool Open(int x, int y) => WorldInfo.SolidTerrain.IndexOf(T(x, y)) < 0;
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    int x = x0 + i, y = y0 + j;
                    char t = T(x, y);
                    Color32 c = new Color32(0, 0, 0, 0);
                    if (Open(x, y)) c = ((i + j) & 1) == 0 ? new Color32(104, 96, 88, 255) : new Color32(96, 88, 82, 255);
                    else if (t == 'w' || t == 'O' || t == 's') c = t == 's' ? new Color32(70, 150, 40, 255) : new Color32(50, 80, 140, 255);
                    else
                    {
                        bool edge = false;
                        for (int dy = -1; dy <= 1 && !edge; dy++) for (int dx = -1; dx <= 1 && !edge; dx++) if (Open(x + dx, y + dy)) edge = true;
                        if (edge) c = new Color32(46, 40, 52, 255);
                    }
                    px[j * w + i] = c;
                }
            _cavePlan.SetPixels32(px); _cavePlan.Apply();
            _cavePlanId = cave.id;
            return _cavePlan;
        }

        Texture2D LocalMapTexture() => Wi != null && Wi.mapSprite != null ? Wi.mapSprite.texture : null;

        // ================================================================ opening / input
        void ShowMap(bool world)
        {
            bool canArea = !InWorldMap || WorldInfo.PlayerCave != null || InHell;
            _worldView = world || !canArea;
            var r = MapRect();
            _zoomI = 0; _zoom = 1f;
            _cursor = PlayerMapPos(PlayerController.Current);
            if (!r.Contains(_cursor)) _cursor = r.center;
            if (!_worldView || Wi == null || !Wi.IsWorld) { }                         // caves and local maps open whole
            // the world opens whole (2026-12-26): E brings it closer to the cursor, which waits on you
            _poiAt = -10f; _lastLayersPpu = -1;
            _lastMouse = Input.mousePosition;
            var cave = WorldInfo.PlayerCave;
            var def = Wi != null ? MapDB.Get(Wi.mapId) : null;
            if (HellView && InRealm) { _mapTitle.text = UIRoot.Pretty(RealmCity.I.Title); return; }
            if (HellView && InVoid) { _zoomI = 1; _zoom = Zooms[1]; _mapTitle.text = UIRoot.Pretty($"EL VACÍO · {VoidDimension.KnownCount} DE 8 REGIONES"); return; }
            if (HellView) { int known = 0; foreach (char k in "ABCDIJHEFKNMG") if (HellDimension.Known(k)) known++; if (HellDungeon == null) { _zoomI = 1; _zoom = Zooms[1]; } _mapTitle.text = UIRoot.Pretty(HellDungeon ?? $"EL INFIERNO · {known} DE 13 REGIONES"); return; }
            _mapTitle.text = UIRoot.Pretty(!_worldView && cave != null ? cave.title : _worldView ? "MAPA DEL MUNDO" : def != null ? def.title : "MAPA");
        }

        void MapInput()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            var view = _mapView;
            // switch between the cave / local map and the world
            bool canArea = !InWorldMap || WorldInfo.PlayerCave != null || InHell;
            if (canArea && Input.GetKeyDown(KeyCode.T)) { ShowMap(!_worldView); Sfx.Play("select", 0.5f); return; }
            // cursor: keys / stick move it at a steady pace (2026-12-06: no mouse, it ran across the map)
            Vector2 mv = GameInput.Move;
            if (mv.sqrMagnitude > 0.01f) _cursor += mv.normalized * Mathf.Min(1f, mv.magnitude) * (70f / view.Ppu) * dt;
            var r = MapRect();
            _cursor = new Vector2(Mathf.Clamp(_cursor.x, r.xMin, r.xMax), Mathf.Clamp(_cursor.y, r.yMin, r.yMax));
            // zoom
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Plus) || Input.GetKeyDown(KeyCode.KeypadPlus) || Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.PageUp)) ZoomBy(1, _cursor);
            else if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus) || Input.GetKeyDown(KeyCode.PageDown)) ZoomBy(-1, _cursor);
            PointerInput();
            // destination
            if (GameInput.Confirm || Input.GetKeyDown(KeyCode.Space)) TogglePin();
            else if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Delete)) ClearPin(true);
            else if (Input.GetKeyDown(KeyCode.Home)) { _cursor = PlayerMapPos(PlayerController.Current); Sfx.Play("select", 0.4f); }
        }

        /// <summary>Tests: closer (+1) or farther (-1) around a point, and how many places the map marks.</summary>
        public static void MapZoom(int dir, Vector2 at) { _i._cursor = at; _i.ZoomBy(dir, at); }
        public static List<string> MapNames { get { var l = new List<string>(); foreach (var p in _i._pois) l.Add(p.name); return l; } }

        void ZoomBy(int dir, Vector2 around)
        {
            int n = Mathf.Clamp(_zoomI + dir, 0, Zooms.Length - 1);
            if (n == _zoomI) return;
            _zoomI = n; _zoom = Zooms[n];
            Sfx.Play("select", 0.35f);
        }

        // ---------------------------------------------------------------- mouse and fingers (2026-12-29)
        int _hold; Vector2 _grab; float _spread, _wheel;                  // 0 nothing, 1 dragging, 2 two fingers; what is held stays under the pointer
        void PointerInput()
        {
            if (Input.touchCount >= 2)
            {
                Vector2 a = Input.GetTouch(0).position, b = Input.GetTouch(1).position, mid = (a + b) / 2f; float d = Mathf.Max(1f, Vector2.Distance(a, b));
                if (_hold != 2) { if (!OnMap(mid) || !MouseToWorld(mid, out _grab)) return; _hold = 2; _spread = d; }
                Pinch(d, mid); return;
            }
            if (_hold == 2) _hold = 0;                                        // one finger left: it does not drag until it is put down again
            bool down = Input.touchCount == 1 ? Input.GetTouch(0).phase == TouchPhase.Began : Input.GetMouseButtonDown(0), held = Input.touchCount == 1 || Input.GetMouseButton(0);
            Vector2 at = Input.touchCount == 1 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
            if (down && OnMap(at) && MouseToWorld(at, out _grab)) _hold = 1; else if (!held) _hold = 0;
            if (_hold == 1) Keep(_grab, at, true);
            if (Input.touchCount > 0) return;
            _wheel += Mathf.Clamp(Input.mouseScrollDelta.y, -1f, 1f); if (Mathf.Abs(_wheel) < 0.9f) return;
            int dir = _wheel > 0 ? 1 : -1; _wheel = 0f; ZoomAt(dir, at);
        }

        /// <summary>Each step of the zoom comes when the fingers have opened, or closed, as much as the step does.</summary>
        void Pinch(float d, Vector2 mid)
        {
            while (_zoomI < Zooms.Length - 1 && d / _spread >= Zooms[_zoomI + 1] / Zooms[_zoomI]) { _spread *= Zooms[_zoomI + 1] / Zooms[_zoomI]; ZoomBy(1, _grab); }
            while (_zoomI > 0 && d / _spread <= Zooms[_zoomI - 1] / Zooms[_zoomI]) { _spread *= Zooms[_zoomI - 1] / Zooms[_zoomI]; ZoomBy(-1, _grab); }
            Keep(_grab, mid, true);
        }

        /// <summary>Closer or farther with the place under the pointer staying where it is.</summary>
        void ZoomAt(int dir, Vector2 screen) { int was = _zoomI; bool on = MouseToWorld(screen, out var w); if (!on) return; ZoomBy(dir, w); if (_zoomI != was) Keep(w, screen, false); }

        /// <summary>Moves the window so that this place lies under this point of the screen. A side that already shows whole does not move.</summary>
        void Keep(Vector2 world, Vector2 screen, bool drag)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_mapView.Root, screen, null, out var local)) return;
            var r = MapRect(); float ppu = FitPpu(r, _mapView.Size) * _zoom; Vector2 c = world - local / ppu, half = _mapView.Size / (2f * ppu);
            if (r.width > half.x * 2f + 0.01f) _cursor.x = Mathf.Clamp(c.x, r.xMin + half.x, r.xMax - half.x); else if (!drag) _cursor.x = Mathf.Clamp(world.x, r.xMin, r.xMax);
            if (r.height > half.y * 2f + 0.01f) _cursor.y = Mathf.Clamp(c.y, r.yMin + half.y, r.yMax - half.y); else if (!drag) _cursor.y = Mathf.Clamp(world.y, r.yMin, r.yMax);
        }

        static readonly List<UnityEngine.EventSystems.RaycastResult> _under = new List<UnityEngine.EventSystems.RaycastResult>();
        /// <summary>Nothing else (a button, the pad on the phone) lies over the map at this point.</summary>
        bool OnMap(Vector2 screen)
        {
            var es = UnityEngine.EventSystems.EventSystem.current; if (es == null) return true;
            _under.Clear(); es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = screen }, _under);
            return _under.Count == 0 || _under[0].gameObject.transform == _map || _under[0].gameObject.transform.IsChildOf(_mapView.Root) || _under[0].gameObject.name == "Box" || _under[0].gameObject.name == "Image" && _under[0].gameObject.transform.IsChildOf(_map);
        }

        /// <summary>Tests: the wheel, a drag and two fingers at points of the screen, and the place under a point.</summary>
        public static void MapWheel(int dir, Vector2 screen) => _i.ZoomAt(dir, screen);
        public static void MapDrag(Vector2 from, Vector2 to) { if (_i.MouseToWorld(from, out var w)) _i.Keep(w, to, true); }
        public static void MapPinch(float from, float to, Vector2 mid) { if (!_i.MouseToWorld(mid, out _i._grab)) return; _i._spread = from; _i.Pinch(to, mid); }
        public static Vector2? MapAt(Vector2 screen) => _i.MouseToWorld(screen, out var w) ? w : (Vector2?)null;
        public static int MapZoomLevel => _i._zoomI;

        bool MouseToWorld(Vector2 screen, out Vector2 world)
        {
            world = default;
            if (_mapView == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(_mapView.Root, screen, null, out var local)) return false;
            if (Mathf.Abs(local.x) > _mapView.Size.x / 2f || Mathf.Abs(local.y) > _mapView.Size.y / 2f) return false;
            world = _mapView.ToWorld(local);
            return true;
        }

        // ---------------------------------------------------------------- destination pin
        void TogglePin()
        {
            var s = GameManager.State;
            string here = GameManager.CurrentMap;
            if (s.HasPin && s.pinMap == here && _mapView.ToView(_cursor) is var cv && (_mapView.ToView(new Vector2(s.pinX, s.pinY)) - cv).magnitude < 6f) { ClearPin(true); return; }
            Vector2 at = _hover.HasValue ? _hover.Value.pos : _cursor;
            s.pinX = at.x; s.pinY = at.y; s.pinMap = here;
            s.pinName = _hover.HasValue ? _hover.Value.name : "DESTINO";
            Sfx.Play("equip", 0.6f);
            UIRoot.Toast("DESTINO MARCADO: " + UIRoot.Pretty(s.pinName).ToUpperInvariant(), 1.8f);
        }

        static void ClearPin(bool sound)
        {
            var s = GameManager.State;
            if (!s.HasPin) return;
            s.pinX = s.pinY = -1; s.pinName = ""; s.pinMap = "";
            if (sound) { Sfx.Play("cancel", 0.5f); UIRoot.Toast("DESTINO BORRADO", 1.2f); }
        }

        // ================================================================ drawing the map screen
        void UpdateMapView(WorldInfo wi, PlayerController p)
        {
            var view = _mapView;
            var r = MapRect();
            float fit = FitPpu(r, view.Size);
            float ppu = fit * _zoom;
            // the window follows the cursor, never showing beyond the map
            Vector2 half = view.Size / (2f * ppu);
            Vector2 c = _cursor;
            c.x = r.width <= half.x * 2 ? r.center.x : Mathf.Clamp(c.x, r.xMin + half.x, r.xMax - half.x);
            c.y = r.height <= half.y * 2 ? r.center.y : Mathf.Clamp(c.y, r.yMin + half.y, r.yMax - half.y);
            view.Look(c, ppu);

            // layers: the painted map far away, the game's own pictures close up (caves: always)
            bool hasGround = LiveWorld && WorldPictures.Ground.Count > 0 && !HellView;
            bool detail = hasGround && (!_worldView || ppu >= 3f);
            if (detail != _lastDetail || _lastLayersPpu < 0 || view.NeedsLayout)
            {
                _lastDetail = detail; _lastLayersPpu = ppu; _lastLayersCenter = c;
                view.Layout(); bool lands = false;
                var clipCave = _worldView ? null : WorldInfo.PlayerCave;
                view.Clip(clipCave != null ? clipCave.Bounds : (Rect?)null);
                if (HellView) { view.Clip(HellRect()); view.Painted(InRealm ? RealmCity.MapTexture() : InVoid ? VoidDimension.MapTexture() : HellDimension.MapTexture(), InRealm ? RealmCity.MapRect : InVoid ? VoidDimension.Bounds : HellDimension.Bounds); view.Fog(null, r); }
                else if (_worldView)
                {
                    view.Painted(detail && wi != null && wi.southRows == 0 ? null : WorldMapTexture(false), wi != null && wi.IsWorld ? wi.PaintedArea : r); lands = true;   // the streamed south: the painting under it
                    view.Fog(null, r);
                }
                else
                {
                    var local = InWorldMap ? null : LocalMapTexture();
                    var inCave = WorldInfo.PlayerCave;
                    // caves and castles: a plan of the real ground under the pictures (the castles are built of pieces the
                    // ground layer does not hold, so their map used to be black, 2026-12-07)
                    if (inCave != null && wi != null) view.Painted(CavePlan(wi, inCave), inCave.Bounds);
                    else view.Painted(detail ? null : local, new Rect(0, 0, wi != null ? wi.width : r.width, wi != null ? wi.height : r.height));
                    view.Fog(null, r);
                }
                view.Sea(lands); view.Patches(lands ? RealmLand.MapPictures() : null); view.Ground(detail);
                view.Decor(detail && ppu >= 2.2f, 1400);
            }

            if (Time.unscaledTime - _poiAt > 0.75f) { _poiAt = Time.unscaledTime; GatherPois(p); }

            // markers
            view.BeginMarkers();
            bool blink = (_blink % 0.8f) < 0.55f;
            _hover = null;
            float best = _worldView && _zoomI < 3 ? 3.5f + _zoomI : 7f;
            Vector2 cv = view.ToView(_cursor);
            foreach (var poi in _pois)
            {
                if (!poi.always && ppu < 2.5f && poi.icon == MapIcons.Icon.Enemy) continue;
                float size = poi.size * Mathf.Lerp(1f, 1.35f, Mathf.Clamp01((ppu - 2f) / 6f)); if (_worldView && _zoomI < 3) size *= Small[_zoomI];     // the whole world: small symbols, so none hides another
                var img = view.Mark(poi.pos, MapIcons.Get(poi.icon), poi.col, size);
                if (img == null) continue;
                float d = (img.rectTransform.anchoredPosition - cv).magnitude;
                if (d < best && !string.IsNullOrEmpty(poi.name)) { best = d; _hover = poi; }
            }
            var s = GameManager.State;
            if (s.HasPin && s.pinMap == GameManager.CurrentMap)
            {
                var pin = view.Mark(new Vector2(s.pinX, s.pinY), MapIcons.Get(MapIcons.Icon.Pin), MapIcons.PinCol, 10f, 0f, true);
                if (pin != null) pin.rectTransform.anchoredPosition += new Vector2(0, 3 + Mathf.Sin(_blink * 4f));
            }
            if (p != null)
            {
                var pm = view.Mark(PlayerMapPos(p), MapIcons.Get(MapIcons.Icon.Player), blink ? Color.white : new Color(1f, 0.85f, 0.4f), _worldView && _zoomI == 0 ? 7f : 9f,
                                   Vector2.SignedAngle(Vector2.up, p.facing.sqrMagnitude > 0.01f ? p.facing : Vector2.down), true);
            }
            // the cursor (and the highlighted place)
            if (_hover.HasValue)
            {
                var hi = view.Mark(_hover.Value.pos, MapIcons.Get(_hover.Value.icon), Color.white, _hover.Value.size * 1.6f * (_worldView && _zoomI < 3 ? Small[_zoomI] : 1f));
                if (hi != null) { var col = _hover.Value.col; col.a = 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(_blink * 5f)); hi.color = col; }
            }
            view.Mark(_cursor, MapIcons.Get(MapIcons.Icon.Cursor), new Color(1f, 1f, 1f, 0.85f), 9f);
            view.EndMarkers();

            // the bar under the map: the place under the cursor, else the controls
            bool canArea = !InWorldMap || WorldInfo.PlayerCave != null || InHell;
            string keys = (TouchControls.Active ? "ARRASTRA PARA MOVER · DOS DEDOS: ZOOM" : "ARRASTRA O WASD · RUEDA: ZOOM · ENTER: DESTINO") + (canArea ? " · T " + (InRealm ? _worldView ? "CIUDAD" : "MUNDO" : InHell ? _worldView ? "INFIERNO" : "LA TIERRA" : _worldView ? "CUEVA" : "MUNDO") : "");
            if (_hover.HasValue) { _mapHint.text = UIRoot.Pretty(_hover.Value.name); _mapHint.color = _hover.Value.col; }
            else if (s.HasPin && s.pinMap == GameManager.CurrentMap) { _mapHint.text = UIRoot.Pretty("DESTINO: " + s.pinName + " · SUPR BORRAR"); _mapHint.color = MapIcons.PinCol; }
            else { _mapHint.text = UIRoot.Pretty(keys); _mapHint.color = Ink2; }
            _mapZoomText.text = "x" + _zoom.ToString("0.#");
        }

        // ---------------------------------------------------------------- the places worth a symbol
        static readonly Dictionary<string, MapGate> _gates = new Dictionary<string, MapGate>();
        static UnityEngine.SceneManagement.Scene _gatesScene;

        static MapGate Gate(string id)
        {
            var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (sc != _gatesScene) { _gates.Clear(); _gatesScene = sc; foreach (var g in Object.FindObjectsByType<MapGate>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (!string.IsNullOrEmpty(g.id)) _gates[g.id] = g; }
            return id != null && _gates.TryGetValue(id, out var gate) && gate != null ? gate : null;
        }

        void Add(Vector2 pos, MapIcons.Icon icon, Color col, string name, float size = 7f, bool always = false)
        {
            if (_worldView && !HellView && pos.x > MapDB.SurfaceW + 16f) return;               // inside a cave: not a place of the surface
            _pois.Add(new Poi { pos = pos, icon = icon, col = col, name = name, size = size, always = always });
        }

        void GatherPois(PlayerController p)
        {
            _pois.Clear();
            if (HellView) { GatherHell(); return; }
            var s = GameManager.State;
            var wi = Wi;
            var r = MapRect();
            bool live = LiveWorld;
            bool In(Vector2 at) => r.Contains(at);                       // nothing is hidden any more

            if (_worldView)
            {
                // towns and the volcano
                foreach (var m in MapDB.Places)
                {
                    if (m.kind == "cave") continue;
                    if (m.kind == "zone") { Add(m.Center, MapIcons.Icon.Volcano, MapIcons.Red, m.title, 9f, true); continue; }
                    Add(m.Center, MapIcons.Icon.Town, MapIcons.Gold, m.title, 9f, true);
                }
                // v2.0: the castles are landmarks: always on the map, with their level, their lord and whether he still lives
                foreach (var k in CastleKeeps.All)
                {
                    bool won = CaveBoss.Bosses.TryGetValue(k.name, out var lord) && s.Has(lord.flag);
                    Add(k.Gate + Vector2.up * 16f, MapIcons.Icon.Castle, won ? MapIcons.Built : MapIcons.Red,
                        k.name + (won ? " · CONQUISTADO" : " · SEÑOR: " + lord.name), 13f, true);
                }
                if (s.Has(Souls.HellEnteredFlag)) foreach (var rift in HellRift.Earthly) Add(rift.transform.position, MapIcons.Icon.Portal, rift.Awake_ ? MapIcons.Fire : new Color(0.65f, 0.5f, 0.55f), "PORTAL DEL INFIERNO" + (rift.Awake_ ? ": " + HellDimension.RegionName(rift.region) : " (DORMIDO)"), 9f, true);
                if (VoidGate.Current != null && VoidGate.CanOpen(s)) Add(VoidGate.Current.transform.position, MapIcons.Icon.Portal, new Color(0.75f, 0.5f, 1f), "PORTAL DEL VACÍO", 10f, true);
                if (HellGate.Current != null && s.Has(Souls.HellOpenFlag)) Add(HellGate.Current.transform.position, MapIcons.Icon.Portal, MapIcons.Red, "PUERTA DEL INFIERNO", 10f, true);
                if (QuestGuide.Target is Vector2 qt0 && !Beyond.Contains(qt0) && QuestGuide.Tracked(s) is { } followed) Add(qt0.x > MapDB.SurfaceW && PlayerController.Current ? GuideTarget(PlayerController.Current, qt0, out _) : qt0, MapIcons.Icon.Quest, MapIcons.Quest, "SIGUES: " + followed.title, 10f, true);
                if (WorldEvents.Place is Vector2 ev0) Add(ev0, MapIcons.Icon.Elite, MapIcons.Fire, "EVENTO: " + WorldEvents.Current.name, 10f, true);
                if (WorldSim.Life != null) foreach (var inc in WorldSim.Life.incidents) if (inc.known) Add(new Vector2(inc.x, inc.y), MapIcons.Icon.Quest, inc.kind == "asedio" || inc.kind == "campamento" || inc.kind == "caravana" ? MapIcons.Red : MapIcons.Gold, IncidentLife.Title(inc).ToUpperInvariant(), 9f, true);
                foreach (var k in SouthLands.Places)
                    if (k.kind == "castle")
                        Add(SouthLands.World(k.x, k.r), MapIcons.Icon.Castle, s.Has("boss_S_" + k.id) ? MapIcons.Built : MapIcons.Red, k.name + (s.Has("boss_S_" + k.id) ? " · CONQUISTADO" : ""), 13f, true);
                foreach (var k in SouthLands.Places)
                    if (k.kind != "castle")
                        Add(SouthLands.World(k.x, k.r), MapIcons.Icon.Cave, s.Has("boss_S_" + k.id) ? MapIcons.Built : MapIcons.Cyan, (k.kind == "sewer" ? "ALCANTARILLA: " : "MAZMORRA: ") + k.name + (s.Has("boss_S_" + k.id) ? " · JEFE VENCIDO" : ""), 8f, true);
                // what the two living lands hide, once found
                foreach (var b in BiomePlay.All) if (b.kind != "cruce" && s.Has(b.Seen)) Add(b.at, MapIcons.Icon.Quest, b.Done ? MapIcons.Built : MapIcons.Gold, BiomePlay.NameOf(b.kind) + (b.Done ? " · COMPLETO" : ""), 5f);
                // the points of interest: shrines, ruins, cemeteries, villages, towers... (those you have not reached, dimmer): shrines, ruins, cemeteries, villages, towers...
                foreach (var w in WorldPOI.All)
                    if (w != null && w.transform.position.x < MapDB.SurfaceW)
                        Add(w.transform.position, w.kind == "village" || w.kind == "city" ? MapIcons.Icon.Town : w.kind == "dungeon" ? MapIcons.Icon.Cave : MapIcons.Icon.Elite,
                            !w.Discovered ? Unseen : w.kind == "secret" ? MapIcons.PinCol : MapIcons.Gold, w.poiName + (w.Discovered ? "" : " · SIN VISITAR"), 7f, true);
                // campfires you have seen, and your rest point
                foreach (var f in s.flags)
                {
                    if (!f.StartsWith("fire_")) continue;
                    var parts = f.Split('_');
                    if (parts.Length == 3 && int.TryParse(parts[1], out int fx) && int.TryParse(parts[2], out int fy))
                        Add(new Vector2(fx, fy), MapIcons.Icon.Fire, MapIcons.Fire, "HOGUERA", 7f);
                }
                // the caves you have found, with their boss while he lives
                foreach (var m in MapDB.Places)
                {
                    if (m.kind != "cave" || m.id.StartsWith("Castle_")) continue;
                    var g = Gate(m.id + ":IN");
                    if (g == null) continue;
                    string name = "CUEVA: " + m.title;
                    if (CaveBoss.Bosses.TryGetValue(m.title, out var cb))
                    {
                        if (!s.Has(cb.flag)) { name += " · JEFE: " + cb.name; Add((Vector2)g.transform.position + new Vector2(1.6f, 1.6f), MapIcons.Icon.Boss, MapIcons.Red, name, 6f, true); }
                        else name += " · JEFE VENCIDO";
                    }
                    Add(g.transform.position, MapIcons.Icon.Cave, MapIcons.Cyan, name, 8f, true);
                }
            }
            if (s.HasRest && (string.IsNullOrEmpty(s.saveMap) || s.saveMap == GameManager.CurrentMap || _worldView) && r.Contains(new Vector2(s.saveX, s.saveY)))
                Add(new Vector2(s.saveX, s.saveY), MapIcons.Icon.Fire, Color.white, "TU PUNTO DE DESCANSO (VOLVER A LA HOGUERA)", 9f, true);

            if (!live) return;
            // bosses, and the one your story sends you to next
            foreach (var e in EnemyController.Active)
            {
                if (e == null || e.health == null || e.health.IsDead || e.ally || !In(e.transform.position)) continue;
                Vector2 at = e.transform.position;
                if (e.isBoss)
                {
                    string qt = ""; bool quest = !string.IsNullOrEmpty(e.bossFlag) && NextMission(s, e.bossFlag, out qt);
                    if (quest) Add(at, MapIcons.Icon.Quest, MapIcons.Quest, "MISIÓN: " + qt + " · " + e.displayName, 9f, true);
                    else Add(at, MapIcons.Icon.Boss, MapIcons.Red, "JEFE: " + e.displayName, 8f, true);
                }
                else if (e.rank != EnemyRank.Normal) Add(at, MapIcons.Icon.Elite, e.rank == EnemyRank.Champion ? MapIcons.Red : MapIcons.Fire, e.displayName, 6f);
                else Add(at, MapIcons.Icon.Enemy, new Color(1f, 0.35f, 0.3f, 0.9f), e.displayName, 5f);
            }
            // bosses that sleep far away (inactive) still show on the world map
            foreach (var e in Object.FindObjectsByType<EnemyController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (e == null || !e.isBoss || EnemyController.Active.Contains(e) || (e.bossFlag != null && s.Has(e.bossFlag)) || !In(e.transform.position)) continue;
                string qt = ""; bool quest = !string.IsNullOrEmpty(e.bossFlag) && NextMission(s, e.bossFlag, out qt);
                if (quest) Add(e.transform.position, MapIcons.Icon.Quest, MapIcons.Quest, "MISIÓN: " + qt + " · " + e.displayName, 9f, true);
                else Add(e.transform.position, MapIcons.Icon.Boss, MapIcons.Red, "JEFE: " + e.displayName, 8f, true);
            }
            // townsfolk with a job ("!") or waiting for it ("?")
            foreach (var v in Villager.All)
            {
                if (v == null || v.Def == null || !In(v.transform.position) || _worldView && (v.transform.position.x > MapDB.SurfaceW || wi != null && wi.Cell(Mathf.FloorToInt(v.transform.position.x), wi.height - 1 - Mathf.FloorToInt(v.transform.position.y)) == 'O')) continue;
                int mk = Dialogue.Marker(v.Def);
                if (mk == 1) Add(v.transform.position, MapIcons.Icon.Quest, MapIcons.Quest, "ENCARGO: " + v.Def.name, 7f, true);
                else if (mk == 2) Add(v.transform.position, MapIcons.Icon.Ready, MapIcons.Ready, "ENTREGAR ENCARGO: " + v.Def.name, 7f, true);
            }
            // chests, shops, gates, campfires on this map, what you built
            // 2026-12-06: the map no longer drowns in hundreds of chests: treasures always, ordinary chests only near you
            // or when you zoom right in
            var hero = PlayerController.Current;
            Vector2 heroAt = hero != null ? (Vector2)hero.transform.position : Vector2.zero;
            bool close = _zoomI >= Zooms.Length - 2, far = _worldView && _zoomI < 2;
            foreach (var ch in Object.FindObjectsByType<Chest>(FindObjectsSortMode.None))
                if (!far && !ch.IsOpen && In(ch.transform.position) && (ch.treasure || close || ((Vector2)ch.transform.position - heroAt).sqrMagnitude < 22f * 22f)) Add(ch.transform.position, MapIcons.Icon.Chest, MapIcons.Chest, ch.treasure ? "TESORO" : "COFRE", 6f);
            foreach (var sh in Object.FindObjectsByType<ShopStall>(FindObjectsSortMode.None))
                if (In(sh.transform.position)) Add(sh.transform.position, MapIcons.Icon.Shop, MapIcons.Gold, sh.smith ? "HERRERÍA" : "TIENDA", 6f);
            foreach (var cf in Object.FindObjectsByType<Campfire>(FindObjectsSortMode.None))
                if (In(cf.transform.position)) Add(cf.transform.position, MapIcons.Icon.Fire, MapIcons.Fire, cf.campName, 7f, true);
            if (_worldView || wi != null && wi.IsWorld) foreach (var k in Realms.All) Add(RealmCity.StreetsOf(k.Index).center, MapIcons.Icon.Castle, k.color, "CAPITAL DE " + k.name.ToUpperInvariant() + (s.Has("reino_" + k.id) ? "" : " · SIN VISITAR"), 14f, true);
            foreach (var g in MapGate.All)
            {
                if (g == null || !In(g.transform.position)) continue;
                bool caveMouth = g.id != null && g.id.EndsWith(":IN");
                if (_worldView && caveMouth) continue;                            // drawn as a cave above
                Add(g.transform.position, MapIcons.Icon.Exit, MapIcons.Cyan, !_worldView && WorldInfo.PlayerCave != null ? "SALIDA DE LA CUEVA" : string.IsNullOrEmpty(g.label) ? "SALIDA" : "HACIA " + g.label, 7f, true);
            }
            foreach (var b in s.built)
                if (In(new Vector2(b.x, b.y))) Add(new Vector2(b.x, b.y), b.kind == "fogata" ? MapIcons.Icon.Fire : MapIcons.Icon.Built, MapIcons.Built, "TU CONSTRUCCIÓN: " + BuildName(b.kind), 6f);
        }

        static string BuildName(string kind)
        {
            foreach (var pc in BuildMode.Pieces) if (pc.id == kind) return pc.name;
            return kind;
        }

        /// <summary>True when beating the boss with this flag advances the main story's next quest (its title in qt).</summary>
        static bool NextMission(PlayerState s, string bossFlag, out string qt)
        {
            qt = "";
            if (s.Has(bossFlag)) return false;
            foreach (var q in Quests.Visible(s))
            {
                if (!q.main || q.Rewarded(s) || q.Done(s)) continue;
                int before = q.progress(s);
                s.flags.Add(bossFlag);
                int after;
                try { after = q.progress(s); }
                finally { s.flags.Remove(bossFlag); }
                if (after > before) { qt = q.title; return true; }
            }
            return false;
        }

        // ================================================================ minimap
        float _miniLayersAt;
        Vector2 _miniCenter;

        void UpdateMinimap(WorldInfo wi, PlayerController p)
        {
            var view = _miniView;
            if (InHell) { HellMini(view, p); return; }
            var cave = WorldInfo.PlayerCave;
            Vector2 pos = p.transform.position;
            bool detail = (cave != null || !wi.IsWorld) && WorldPictures.Ground.Count > 0;
            float ppu = detail ? 2.2f : 1f;
            Rect r = cave != null ? cave.Bounds : wi.IsWorld ? wi.MapArea : new Rect(0, 0, wi.width, wi.height);
            Vector2 half = view.Size / (2f * ppu);
            Vector2 c = new Vector2(r.width <= half.x * 2 ? r.center.x : Mathf.Clamp(pos.x, r.xMin + half.x, r.xMax - half.x),
                                    r.height <= half.y * 2 ? r.center.y : Mathf.Clamp(pos.y, r.yMin + half.y, r.yMax - half.y));
            view.Look(c, ppu);
            if (view.NeedsLayout || Time.unscaledTime - _miniLayersAt > 3f)
            {
                _miniLayersAt = Time.unscaledTime; _miniCenter = c;
                view.Layout();
                view.Clip(cave != null ? cave.Bounds : (Rect?)null);
                view.Sea(!detail && wi.IsWorld); if (detail) { view.Patches(null); view.Painted(cave != null ? CavePlan(wi, cave) : null, r); view.Fog(null, r); view.Ground(true); view.Decor(true, 250); }
                else
                {
                    var tex = MapTexture(false);
                    view.Painted(tex, wi.IsWorld ? wi.PaintedArea : new Rect(0, 0, wi.width, wi.height)); view.Patches(wi.IsWorld ? RealmLand.MapPictures() : null);
                    view.Fog(null, r); view.Ground(false); view.Decor(false);
                }
            }
            view.BeginMarkers();
            var s = GameManager.State;
            if (cave != null)
                foreach (var g in MapGate.All) if (g != null && cave.Bounds.Contains(g.transform.position)) view.Mark(g.transform.position, MapIcons.Get(MapIcons.Icon.Exit), MapIcons.Cyan, 7f);
            foreach (var e in EnemyController.Active)
                if (e != null && e.isBoss && !e.health.IsDead && r.Contains(e.transform.position)) view.Mark(e.transform.position, MapIcons.Get(MapIcons.Icon.Boss), MapIcons.Red, 8f, 0, true);
            if (s.HasPin && s.pinMap == GameManager.CurrentMap) view.Mark(GuideTarget(p, new Vector2(s.pinX, s.pinY), out _), MapIcons.Get(MapIcons.Icon.Pin), MapIcons.PinCol, 9f, 0, true);
            view.Mark(pos, MapIcons.Get(MapIcons.Icon.Player), (_blink % 0.6f) < 0.4f ? Color.white : UIRoot.Red, 8f,
                      Vector2.SignedAngle(Vector2.up, p.facing.sqrMagnitude > 0.01f ? p.facing : Vector2.down));
            view.EndMarkers();
        }

        /// <summary>A capital: its districts, its doors and who receives today.</summary>
        void GatherRealm()
        {
            var c = RealmCity.I; foreach (var a in c.areas) if (c.Streets.Contains(a.rect.center)) Add(a.rect.center, a.kind == "castle" ? MapIcons.Icon.Dot : a.kind == "comercio" ? MapIcons.Icon.Shop : MapIcons.Icon.Town, MapIcons.Gold, a.name, 7f, true);
            Add(c.CastleDoor, MapIcons.Icon.Castle, MapIcons.Gold, c.CastleName, 11f, true); Add(c.ExitAt, MapIcons.Icon.Exit, MapIcons.Cyan, "PUERTA DE LA CIUDAD", 9f, true);
            foreach (var kv in c.rooms) { string n = kv.Value.title; if (kv.Key == "castillo" || kv.Key == "alta" || kv.Key == "mazmorra" || n.StartsWith("CASA DE")) continue; Add(kv.Value.outside, n.Contains("POSADA") ? MapIcons.Icon.Bed : n.Contains("HERRER") || n.Contains("BOTIC") || n.Contains("TIENDA") ? MapIcons.Icon.Shop : MapIcons.Icon.Dot, MapIcons.Gold, n, 5f); }
            var r = Realms.Of(c.def.id); foreach (var h in c.homes) Add(h.door, MapIcons.Icon.Built, r.homes.Contains(h.id) ? MapIcons.Built : MapIcons.Quest, r.homes.Contains(h.id) ? "TU CASA" : $"CASA EN VENTA · {h.price}", 7f, true);
            if (Court.RoundTarget is Vector2 g) Add(g, MapIcons.Icon.Quest, MapIcons.Quest, "PUESTO DE GUARDIA", 10f, true); if (QuestGuide.Target is Vector2 q && RealmCity.Contains(q)) Add(q, MapIcons.Icon.Quest, MapIcons.Quest, "SIGUES: " + QuestGuide.Tracked(GameManager.State).title, 10f, true);
        }

        void HellMini(MapView view, PlayerController p)
        {
            Vector2 pos = p.transform.position; var r = HellRect(); const float ppu = 2f; Vector2 half = view.Size / (2f * ppu);
            view.Look(new Vector2(r.width <= half.x * 2 ? r.center.x : Mathf.Clamp(pos.x, r.xMin + half.x, r.xMax - half.x), r.height <= half.y * 2 ? r.center.y : Mathf.Clamp(pos.y, r.yMin + half.y, r.yMax - half.y)), ppu);
            if (view.NeedsLayout || Time.unscaledTime - _miniLayersAt > 3f) { _miniLayersAt = Time.unscaledTime; view.Layout(); view.Sea(false); view.Patches(null); view.Clip(r); view.Painted(InRealm ? RealmCity.MapTexture() : InVoid ? VoidDimension.MapTexture() : HellDimension.MapTexture(), InRealm ? RealmCity.MapRect : InVoid ? VoidDimension.Bounds : HellDimension.Bounds); view.Fog(null, r); view.Ground(false); view.Decor(false); }
            view.BeginMarkers(); var s = GameManager.State;
            if (InRealm)
            {
                var c = RealmCity.I; view.Mark(c.CastleDoor, MapIcons.Get(MapIcons.Icon.Castle), MapIcons.Gold, 9f, 0, true); view.Mark(c.ExitAt, MapIcons.Get(MapIcons.Icon.Exit), MapIcons.Cyan, 7f); if (Court.RoundTarget is Vector2 g) view.Mark(g, MapIcons.Get(MapIcons.Icon.Quest), MapIcons.Quest, 9f, 0, true);
                if (QuestGuide.Target is Vector2 t && r.Contains(t)) view.Mark(t, MapIcons.Get(MapIcons.Icon.Quest), MapIcons.Quest, 8f, 0, true); view.Mark(pos, MapIcons.Get(MapIcons.Icon.Player), (_blink % 0.6f) < 0.4f ? Color.white : UIRoot.Red, 8f, Vector2.SignedAngle(Vector2.up, p.facing.sqrMagnitude > 0.01f ? p.facing : Vector2.down)); view.EndMarkers(); return;
            }
            if (InVoid)
            {
                foreach (var (id, at) in VoidDimension.Stones) view.Mark(at, MapIcons.Get(MapIcons.Icon.Bed), s.Has(VoidDimension.StonePrefix + id) ? MapIcons.Cyan : new Color(0.7f, 0.65f, 0.7f), 7f);
                foreach (var f in VoidDimension.Rifts) if (f) view.Mark(f.transform.position, MapIcons.Get(MapIcons.Icon.Portal), new Color(0.8f, 0.6f, 1f), 7f);
            }
            else foreach (var (id, at) in HellDimension.Stones) if (r.Contains(at)) view.Mark(at, MapIcons.Get(MapIcons.Icon.Bed), s.Has("hell_ws_" + id) ? MapIcons.Cyan : new Color(0.7f, 0.65f, 0.7f), 7f);
            foreach (var sh in HellShelter.Spots) if (!InVoid && r.Contains(sh.at)) view.Mark(sh.at, MapIcons.Get(MapIcons.Icon.Roof), HellDimension.Power > 0.05f && _blink % 0.6f < 0.3f ? Color.white : new Color(0.6f, 0.85f, 1f), 7f);
            foreach (var d in HellDimension.Dungeons) if (!InVoid && r.Contains(d.at)) view.Mark(d.at, MapIcons.Get(MapIcons.Icon.Dungeon), MapIcons.Fire, 7f);
            foreach (var e in EnemyController.Active) if (e != null && e.isBoss && !e.health.IsDead && r.Contains(e.transform.position)) view.Mark(e.transform.position, MapIcons.Get(MapIcons.Icon.Boss), MapIcons.Red, 8f, 0, ((Vector2)e.transform.position - pos).sqrMagnitude < 3600f);
            if (HellDimension.EventPlace is Vector2 ev) view.Mark(ev, MapIcons.Get(MapIcons.Icon.Elite), MapIcons.Fire, 8f, 0, true); if (QuestGuide.Target is Vector2 qt && r.Contains(qt)) view.Mark(qt, MapIcons.Get(MapIcons.Icon.Quest), MapIcons.Quest, 8f, 0, true);
            if (s.HasPin && r.Contains(new Vector2(s.pinX, s.pinY))) view.Mark(new Vector2(s.pinX, s.pinY), MapIcons.Get(MapIcons.Icon.Pin), MapIcons.PinCol, 9f, 0, true);
            view.Mark(pos, MapIcons.Get(MapIcons.Icon.Player), (_blink % 0.6f) < 0.4f ? Color.white : UIRoot.Red, 8f, Vector2.SignedAngle(Vector2.up, p.facing.sqrMagnitude > 0.01f ? p.facing : Vector2.down)); view.EndMarkers();
        }

        Texture2D MapTexture(bool fog) => InWorldMap ? WorldMapTexture(fog) : LocalMapTexture();

        // ================================================================ the way to your destination (in the world)
        /// <summary>Where to walk now to reach the pin: the pin itself, or the cave mouth / the cave's exit on the way.</summary>
        static Vector2 GuideTarget(PlayerController p, Vector2 pin, out bool final)
        {
            var s = GameManager.State;
            var wi = Wi;
            final = true;
            if (wi == null || p == null) return pin;
            var myCave = wi.CaveAt(p.transform.position);
            var pinCave = wi.CaveAt(pin);
            if (myCave == pinCave) return pin;
            final = false;
            if (myCave != null)                                                    // first out of this cave
            {
                MapGate best = null; float bd = float.MaxValue;
                foreach (var g in MapGate.All)
                    if (g != null && myCave.Bounds.Contains(g.transform.position))
                    { float d = Vector2.Distance(g.transform.position, p.transform.position); if (d < bd) { bd = d; best = g; } }
                return best != null ? (Vector2)best.transform.position : pin;
            }
            var mouth = Gate(pinCave.id + ":IN");                                  // then to the mouth of the pin's cave
            return mouth != null ? (Vector2)mouth.transform.position : pin;
        }

        /// <summary>No arrow over the world (the player did not want it): the map, the minimap and the mission text show the
        /// way. Here only the arrival at your own pin is noticed.</summary>
        void UpdateGuide(PlayerController p)
        {
            var s = GameManager.State;
            if (p == null || p.health.IsDead || !s.HasPin || s.pinMap != GameManager.CurrentMap || Interior.Current != null || PanelOpen
                || GameManager.Transitioning || Beyond.Inside) return;
            Vector2 to = GuideTarget(p, new Vector2(s.pinX, s.pinY), out bool final);
            if (!final || (to - p.Body).magnitude >= 1.6f) return;
            UIRoot.Toast("HAS LLEGADO: " + UIRoot.Pretty(s.pinName).ToUpperInvariant(), 2f);
            Sfx.Play("discover", 0.6f);
            ClearPin(false);
        }

        /// <summary>Town or zone you stand in, else the region of the overworld ("" when unknown).</summary>
        static string PlaceName(WorldInfo wi, Vector2 pos)
        {
            if (RealmCity.Contains(pos) && RealmCity.I != null) return UIRoot.Pretty(RealmCity.I.AreaAt(pos)?.name ?? RealmCity.I.Title);
            var cave = wi.CaveAt(pos);
            if (cave != null) return UIRoot.Pretty(cave.title);
            var area = wi.IsWorld ? MapDB.AreaAt(pos) : MapDB.Get(LevelInfo.Current != null ? GameManager.CurrentMap : "");
            if (area != null && !string.IsNullOrEmpty(area.title) && !area.IsWorld) return UIRoot.Pretty(area.title);
            string n = MapDB.RegionName(wi.RegionAt(pos));
            return string.IsNullOrEmpty(n) ? "" : UIRoot.Pretty(n);
        }
    }
}
