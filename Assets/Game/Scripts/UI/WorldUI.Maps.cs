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
        Texture2D _worldFog, _fogMask;
        string _worldFogKey, _fogMaskKey;
        bool _worldView;                       // false: the cave / local map
        Vector2 _cursor;
        float _zoom = 1f;
        Vector2 _lastMouse;
        Vector2 _lastLayersCenter; float _lastLayersPpu = -1; bool _lastDetail;
        static readonly float[] Zooms = { 1f, 1.5f, 2f, 3f, 4f, 6f, 8f, 12f };
        int _zoomI;

        public static bool MapOpen => _i != null && _i._map.gameObject.activeSelf;
        /// <summary>True while the map screen shows the world map (false: the cave or the local map).</summary>
        public static bool MapShowsWorld => _i != null && _i._worldView;

        static WorldInfo Wi => WorldInfo.Current;
        static bool InWorldMap => Wi == null || Wi.IsWorld;

        // ================================================================ points of interest
        struct Poi { public Vector2 pos; public MapIcons.Icon icon; public Color col; public string name; public float size; public bool always; }
        readonly List<Poi> _pois = new List<Poi>();
        float _poiAt = -10f;
        Poi? _hover;

        void BuildMapTexts()
        {
            var box = _map.Find("Box");
            _mapTitle = Label(box, "MAPA DEL MUNDO", new Vector2(0.5f, 1), new Vector2(0, -3), TextAnchor.UpperCenter, Ink);
            _mapHint = Label(box, "", new Vector2(0.5f, 0), new Vector2(0, 3), TextAnchor.LowerCenter, Ink2);
            _mapZoomText = Label(box, "", new Vector2(1, 1), new Vector2(-34, -3), TextAnchor.UpperRight, Ink2);
            // zoom buttons (mouse and touch)
            for (int i = 0; i < 2; i++)
            {
                int dir = i == 0 ? -1 : 1;
                var b = UIRoot.Rect(box, i == 0 ? "ZoomOut" : "ZoomIn", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-18 + i * 11, -3), new Vector2(10, 10));
                var img = b.gameObject.AddComponent<Image>(); img.color = new Color(0.1f, 0.07f, 0.16f, 0.95f); img.raycastTarget = true;
                var t = Label(b, i == 0 ? "-" : "+", new Vector2(0.5f, 0.5f), new Vector2(0, 5), TextAnchor.MiddleCenter, SheetGold);
                var trig = b.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
                AddTrigger(trig, UnityEngine.EventSystems.EventTriggerType.PointerClick, () => ZoomBy(dir, _cursor));
            }
            // a click on the map marks the destination
            var hit = _mapView.Root.GetComponent<Image>(); hit.raycastTarget = true;
            var mtrig = _mapView.Root.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var e = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerClick };
            e.callback.AddListener(d =>
            {
                var pd = (UnityEngine.EventSystems.PointerEventData)d;
                if (MouseToWorld(pd.position, out var w)) _cursor = w;
                if (pd.button == UnityEngine.EventSystems.PointerEventData.InputButton.Right) ClearPin(true);
                else TogglePin();
            });
            mtrig.triggers.Add(e);
        }

        // ---------------------------------------------------------------- what the map shows
        /// <summary>World rectangle of the map being shown.</summary>
        Rect MapRect()
        {
            var wi = Wi;
            if (_worldView)
            {
                if (wi != null && wi.IsWorld) return new Rect(0, 0, wi.surfaceWidth, wi.height);
                return new Rect(0, 0, MapDB.SurfaceW, MapDB.SurfaceH);
            }
            var cave = WorldInfo.PlayerCave;
            if (cave != null) { var b = cave.Bounds; return new Rect(b.xMin - 2, b.yMin - 2, b.width + 4, b.height + 4); }
            return wi != null ? new Rect(0, 0, wi.width, wi.height) : new Rect(0, 0, 100, 100);
        }

        bool LiveWorld => Wi != null && (!_worldView || Wi.IsWorld);      // the objects of the shown map are in this scene

        Vector2 PlayerMapPos(PlayerController p)
        {
            if (p == null) return Vector2.zero;
            if (Interior.Current != null) return Interior.Current.outside;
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

        /// <summary>Fog over the real pictures of the surface (one pixel per cell): dark where you have never been.</summary>
        Texture2D FogMask()
        {
            var wi = Wi;
            if (wi == null || !wi.IsWorld || wi.regionRows == null) return null;
            var known = KnownRegions(out string sig);
            int w = wi.surfaceWidth, h = wi.height;
            if (_fogMask != null && _fogMaskKey == sig) return _fogMask;
            if (_fogMask == null) _fogMask = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                int row = h - 1 - y;
                string r = row < wi.regionRows.Length ? wi.regionRows[row] : "";
                for (int x = 0; x < w; x++)
                {
                    char c = x < r.Length ? r[x] : '\0';
                    bool k = c != '\0' && c < 128 && known[c];
                    px[y * w + x] = k ? new Color32(0, 0, 0, 0) : (((x + y) & 1) == 0 ? new Color32(22, 18, 32, 235) : new Color32(30, 26, 40, 235));
                }
            }
            _fogMask.SetPixels32(px);
            _fogMask.Apply();
            _fogMaskKey = sig;
            return _fogMask;
        }

        Texture2D LocalMapTexture() => Wi != null && Wi.mapSprite != null ? Wi.mapSprite.texture : null;

        // ================================================================ opening / input
        void ShowMap(bool world)
        {
            bool canArea = !InWorldMap || WorldInfo.PlayerCave != null;
            _worldView = world || !canArea;
            var r = MapRect();
            _zoomI = 0; _zoom = 1f;
            _cursor = PlayerMapPos(PlayerController.Current);
            if (!r.Contains(_cursor)) _cursor = r.center;
            if (!_worldView || Wi == null || !Wi.IsWorld) { }                         // caves and local maps open whole
            else { _zoomI = 2; _zoom = Zooms[_zoomI]; }                                 // the world opens a little zoomed on you
            _poiAt = -10f; _lastLayersPpu = -1;
            _lastMouse = Input.mousePosition;
            var cave = WorldInfo.PlayerCave;
            var def = Wi != null ? MapDB.Get(Wi.mapId) : null;
            _mapTitle.text = UIRoot.Pretty(!_worldView && cave != null ? cave.title : _worldView ? "MAPA DEL MUNDO" : def != null ? def.title : "MAPA");
        }

        void MapInput()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            var view = _mapView;
            // switch between the cave / local map and the world
            bool canArea = !InWorldMap || WorldInfo.PlayerCave != null;
            if (canArea && Input.GetKeyDown(KeyCode.T)) { ShowMap(!_worldView); Sfx.Play("select", 0.5f); return; }
            // cursor: keys / stick move it (faster far away), the mouse puts it where it points
            Vector2 mv = GameInput.Move;
            if (mv.sqrMagnitude > 0.01f) _cursor += mv.normalized * Mathf.Min(1f, mv.magnitude) * (110f / view.Ppu) * dt;
            Vector2 mouse = Input.mousePosition;
            if ((mouse - _lastMouse).sqrMagnitude > 1f && MouseToWorld(mouse, out var mw)) _cursor = mw;
            _lastMouse = mouse;
            var r = MapRect();
            _cursor = new Vector2(Mathf.Clamp(_cursor.x, r.xMin, r.xMax), Mathf.Clamp(_cursor.y, r.yMin, r.yMax));
            // zoom
            float wheel = Input.mouseScrollDelta.y;
            if (wheel > 0.1f || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Plus) || Input.GetKeyDown(KeyCode.KeypadPlus) || Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.PageUp)) ZoomBy(1, _cursor);
            else if (wheel < -0.1f || Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus) || Input.GetKeyDown(KeyCode.PageDown)) ZoomBy(-1, _cursor);
            // destination
            if (GameInput.Confirm || Input.GetKeyDown(KeyCode.Space)) TogglePin();
            else if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Delete)) ClearPin(true);
            else if (Input.GetKeyDown(KeyCode.Home) || Input.GetMouseButtonDown(2)) { _cursor = PlayerMapPos(PlayerController.Current); Sfx.Play("select", 0.4f); }
        }

        void ZoomBy(int dir, Vector2 around)
        {
            int n = Mathf.Clamp(_zoomI + dir, 0, Zooms.Length - 1);
            if (n == _zoomI) return;
            _zoomI = n; _zoom = Zooms[n];
            Sfx.Play("select", 0.35f);
        }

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
            bool hasGround = LiveWorld && WorldPictures.Ground.Count > 0;
            bool detail = hasGround && (!_worldView || ppu >= 3f);
            if (detail != _lastDetail || _lastLayersPpu < 0 || view.NeedsLayout)
            {
                _lastDetail = detail; _lastLayersPpu = ppu; _lastLayersCenter = c;
                view.Layout();
                if (_worldView)
                {
                    view.Painted(detail ? null : WorldMapTexture(true), r);
                    view.Fog(detail ? FogMask() : null, new Rect(0, 0, r.width, r.height));
                }
                else
                {
                    var local = InWorldMap ? null : LocalMapTexture();
                    view.Painted(detail ? null : local, new Rect(0, 0, wi != null ? wi.width : r.width, wi != null ? wi.height : r.height));
                    view.Fog(null, r);
                }
                view.Ground(detail);
                view.Decor(detail && ppu >= 2.2f, 1400);
            }

            if (Time.unscaledTime - _poiAt > 0.75f) { _poiAt = Time.unscaledTime; GatherPois(p); }

            // markers
            view.BeginMarkers();
            bool blink = (_blink % 0.8f) < 0.55f;
            _hover = null;
            float best = 7f;
            Vector2 cv = view.ToView(_cursor);
            foreach (var poi in _pois)
            {
                if (!poi.always && ppu < 2.5f && poi.icon == MapIcons.Icon.Enemy) continue;
                float size = poi.size * Mathf.Lerp(1f, 1.35f, Mathf.Clamp01((ppu - 2f) / 6f));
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
                var pm = view.Mark(PlayerMapPos(p), MapIcons.Get(MapIcons.Icon.Player), blink ? Color.white : new Color(1f, 0.85f, 0.4f), 9f,
                                   Vector2.SignedAngle(Vector2.up, p.facing.sqrMagnitude > 0.01f ? p.facing : Vector2.down), true);
            }
            // the cursor (and the highlighted place)
            if (_hover.HasValue)
            {
                var hi = view.Mark(_hover.Value.pos, MapIcons.Get(_hover.Value.icon), Color.white, _hover.Value.size * 1.6f);
                if (hi != null) { var col = _hover.Value.col; col.a = 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(_blink * 5f)); hi.color = col; }
            }
            view.Mark(_cursor, MapIcons.Get(MapIcons.Icon.Cursor), new Color(1f, 1f, 1f, 0.85f), 9f);
            view.EndMarkers();

            // the bar under the map: the place under the cursor, else the controls
            bool canArea = !InWorldMap || WorldInfo.PlayerCave != null;
            string keys = "WASD/RATÓN MOVER · Q/E ZOOM · ENTER MARCAR DESTINO" + (canArea ? " · T " + (_worldView ? "CUEVA" : "MUNDO") : "") + " · M CERRAR";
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

        void Add(Vector2 pos, MapIcons.Icon icon, Color col, string name, float size = 7f, bool always = false) =>
            _pois.Add(new Poi { pos = pos, icon = icon, col = col, name = name, size = size, always = always });

        void GatherPois(PlayerController p)
        {
            _pois.Clear();
            var s = GameManager.State;
            var wi = Wi;
            var r = MapRect();
            bool live = LiveWorld;
            bool Known(Vector2 at) => !_worldView || wi == null || !wi.IsWorld || s.Has("region_" + wi.RegionAt(at));
            bool In(Vector2 at) => r.Contains(at) && Known(at);

            if (_worldView)
            {
                // towns and the volcano
                foreach (var m in MapDB.Places)
                {
                    if (m.kind == "cave") continue;
                    if (m.kind == "zone") { if (s.Has("region_g")) Add(m.Center, MapIcons.Icon.Volcano, MapIcons.Red, m.title, 9f, true); continue; }
                    Add(m.Center, MapIcons.Icon.Town, MapIcons.Gold, m.title, 9f, true);
                }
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
                    if (m.kind != "cave" || !s.Has("region_" + m.region)) continue;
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
            if (s.saveX >= 0 && (string.IsNullOrEmpty(s.saveMap) || s.saveMap == GameManager.CurrentMap || _worldView) && r.Contains(new Vector2(s.saveX, s.saveY)))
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
                if (v == null || v.Def == null || !In(v.transform.position)) continue;
                int mk = Dialogue.Marker(v.Def);
                if (mk == 1) Add(v.transform.position, MapIcons.Icon.Quest, MapIcons.Quest, "ENCARGO: " + v.Def.name, 7f, true);
                else if (mk == 2) Add(v.transform.position, MapIcons.Icon.Ready, MapIcons.Ready, "ENTREGAR ENCARGO: " + v.Def.name, 7f, true);
            }
            // chests, shops, gates, campfires on this map, what you built
            foreach (var ch in Object.FindObjectsByType<Chest>(FindObjectsSortMode.None))
                if (!ch.IsOpen && In(ch.transform.position)) Add(ch.transform.position, MapIcons.Icon.Chest, MapIcons.Chest, ch.treasure ? "TESORO" : "COFRE", 6f);
            foreach (var sh in Object.FindObjectsByType<ShopStall>(FindObjectsSortMode.None))
                if (In(sh.transform.position)) Add(sh.transform.position, MapIcons.Icon.Shop, MapIcons.Gold, sh.smith ? "HERRERÍA" : "TIENDA", 6f);
            foreach (var cf in Object.FindObjectsByType<Campfire>(FindObjectsSortMode.None))
                if (In(cf.transform.position)) Add(cf.transform.position, MapIcons.Icon.Fire, MapIcons.Fire, cf.campName, 7f, true);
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
            var cave = WorldInfo.PlayerCave;
            Vector2 pos = p.transform.position;
            bool detail = (cave != null || !wi.IsWorld) && WorldPictures.Ground.Count > 0;
            float ppu = detail ? 2.2f : 1f;
            Rect r = cave != null ? cave.Bounds : wi.IsWorld ? new Rect(0, 0, wi.surfaceWidth, wi.height) : new Rect(0, 0, wi.width, wi.height);
            Vector2 half = view.Size / (2f * ppu);
            Vector2 c = new Vector2(r.width <= half.x * 2 ? r.center.x : Mathf.Clamp(pos.x, r.xMin + half.x, r.xMax - half.x),
                                    r.height <= half.y * 2 ? r.center.y : Mathf.Clamp(pos.y, r.yMin + half.y, r.yMax - half.y));
            view.Look(c, ppu);
            if (view.NeedsLayout || Time.unscaledTime - _miniLayersAt > 3f)
            {
                _miniLayersAt = Time.unscaledTime; _miniCenter = c;
                view.Layout();
                if (detail) { view.Painted(null, r); view.Fog(null, r); view.Ground(true); view.Decor(true, 250); }
                else
                {
                    var tex = MapTexture(true);
                    view.Painted(tex, wi.IsWorld ? new Rect(0, 0, wi.surfaceWidth, wi.height) : new Rect(0, 0, wi.width, wi.height));
                    view.Fog(null, r); view.Ground(false); view.Decor(false);
                }
            }
            view.BeginMarkers();
            var s = GameManager.State;
            if (cave != null)
                foreach (var g in MapGate.All) if (g != null && cave.Bounds.Contains(g.transform.position)) view.Mark(g.transform.position, MapIcons.Get(MapIcons.Icon.Exit), MapIcons.Cyan, 7f);
            foreach (var e in EnemyController.Active)
                if (e != null && e.isBoss && !e.health.IsDead && r.Contains(e.transform.position)) view.Mark(e.transform.position, MapIcons.Get(MapIcons.Icon.Boss), MapIcons.Red, 8f, 0, true);
            if (s.HasPin && s.pinMap == GameManager.CurrentMap) view.Mark(GuideTarget(p, out _), MapIcons.Get(MapIcons.Icon.Pin), MapIcons.PinCol, 9f, 0, true);
            view.Mark(pos, MapIcons.Get(MapIcons.Icon.Player), (_blink % 0.6f) < 0.4f ? Color.white : UIRoot.Red, 8f,
                      Vector2.SignedAngle(Vector2.up, p.facing.sqrMagnitude > 0.01f ? p.facing : Vector2.down));
            view.EndMarkers();
        }

        Texture2D MapTexture(bool fog) => InWorldMap ? WorldMapTexture(fog) : LocalMapTexture();

        // ================================================================ the way to your destination (in the world)
        SpriteRenderer _guideArrow, _guideBeacon;

        /// <summary>Where to walk now to reach the pin: the pin itself, or the cave mouth / the cave's exit on the way.</summary>
        static Vector2 GuideTarget(PlayerController p, out bool final)
        {
            var s = GameManager.State;
            var wi = Wi;
            Vector2 pin = new Vector2(s.pinX, s.pinY);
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

        void UpdateGuide(PlayerController p)
        {
            var s = GameManager.State;
            bool show = p != null && !p.health.IsDead && s.HasPin && s.pinMap == GameManager.CurrentMap && Interior.Current == null && !PanelOpen
                        && !GameManager.Transitioning && !HellDimension.PlayerInside;
            if (_guideArrow == null && show)
            {
                _guideArrow = new GameObject("GuideArrow").AddComponent<SpriteRenderer>();
                _guideArrow.sprite = MapIcons.Get(MapIcons.Icon.Arrow); _guideArrow.color = MapIcons.PinCol;
                _guideArrow.sortingOrder = DayNightLighting.OverlayOrder + 4;
                _guideBeacon = new GameObject("GuideBeacon").AddComponent<SpriteRenderer>();
                _guideBeacon.sprite = MapIcons.Get(MapIcons.Icon.Pin); _guideBeacon.color = MapIcons.PinCol;
                _guideBeacon.sortingOrder = DayNightLighting.OverlayOrder + 4;
                _guideBeacon.transform.localScale = Vector3.one * 1.4f;
            }
            if (_guideArrow == null) return;
            _guideArrow.gameObject.SetActive(show);
            _guideBeacon.gameObject.SetActive(show);
            if (!show) return;
            Vector2 to = GuideTarget(p, out bool final);
            Vector2 from = p.Body;
            Vector2 d = to - from;
            if (final && d.magnitude < 1.6f)
            {
                UIRoot.Toast("HAS LLEGADO: " + UIRoot.Pretty(s.pinName).ToUpperInvariant(), 2f);
                Sfx.Play("discover", 0.6f);
                ClearPin(false);
                return;
            }
            float t = Time.time;
            _guideArrow.transform.position = from + d.normalized * (1.25f + 0.08f * Mathf.Sin(t * 5f));
            _guideArrow.transform.rotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, d));
            _guideArrow.color = new Color(MapIcons.PinCol.r, MapIcons.PinCol.g, MapIcons.PinCol.b, d.magnitude < 6f ? 0.5f : 0.9f);
            _guideBeacon.transform.position = (Vector3)(final ? new Vector2(s.pinX, s.pinY) : to) + new Vector3(0, 1.4f + 0.15f * Mathf.Sin(t * 3f), 0);
        }

        /// <summary>Town or zone you stand in, else the region of the overworld ("" when unknown).</summary>
        static string PlaceName(WorldInfo wi, Vector2 pos)
        {
            var cave = wi.CaveAt(pos);
            if (cave != null) return UIRoot.Pretty(cave.title);
            var area = wi.IsWorld ? MapDB.AreaAt(pos) : MapDB.Get(LevelInfo.Current != null ? GameManager.CurrentMap : "");
            if (area != null && !string.IsNullOrEmpty(area.title) && !area.IsWorld) return UIRoot.Pretty(area.title);
            string n = MapDB.RegionName(wi.RegionAt(pos));
            return string.IsNullOrEmpty(n) ? "" : UIRoot.Pretty(n);
        }
    }
}
