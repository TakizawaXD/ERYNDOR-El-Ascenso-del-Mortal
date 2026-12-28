using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>A thing the player built: kind and where (saved in PlayerState.built).</summary>
    [Serializable]
    public class BuiltThing
    {
        public string kind;
        public float x, y;
        public string data = ""; public float t;     // what grows in a plot and since when; "open" for a door
        public string last = ""; public int tired, watered, looked; public bool pest;     // the soil of a plot (Homestead.Tend)
    }

    /// <summary>Building (2026-11-28). Press B: a ghost of the chosen piece follows you (green = it fits, red = it does not).
    /// R / mouse wheel / 1-8 choose, J / left click / Enter build it with what you gathered (firewood from trees, stone from
    /// rocks, and the usual materials), E next to something you built takes it down (half the materials back), B or Esc
    /// leave. Built things are saved and come back when you load. Not inside houses, towns' squares, caves or Hell.</summary>
    public class BuildMode : MonoBehaviour
    {
        public class Piece
        {
            public string id, name, desc;
            public (string mat, int n)[] cost;
            public Func<GameAssets, Sprite[]> sprite;
            public Vector2 collider;     // zero = walk-through
            public float glow;           // light radius (0 = none)
            public float fps;
            public Tab tab = Tab.Camp; public Layer layer = Layer.Thing;
        }

        public enum Tab { Camp, Structure, Furniture, Farm, Defense }
        /// <summary>Floors lie under everything, rugs on floors, roofs over all: things of different layers may share a place.</summary>
        public enum Layer { Floor, Rug, Thing, Roof }
        static readonly string[] TabNames = { "CAMPAMENTO", "CASA", "MUEBLES", "GRANJA", "DEFENSA" };

        static Piece[] CampPieces() => new[]
        {
            new Piece { id = "fogata", name = "Fogata", desc = "Luz y calor. E: descansar (cura un poco, una vez por hora).", cost = new[] { ("lena", 4), ("piedra", 2) },
                        sprite = a => a.buildCampfire, collider = new Vector2(0.7f, 0.4f), glow = 3.4f, fps = 10 },
            new Piece { id = "antorcha", name = "Antorcha", desc = "Ilumina la noche.", cost = new[] { ("lena", 1), ("tela", 1) },
                        sprite = a => a.buildTorch, collider = new Vector2(0.3f, 0.25f), glow = 2.8f, fps = 10 },
            new Piece { id = "valla", name = "Valla de madera", desc = "Corta el paso.", cost = new[] { ("lena", 2) },
                        sprite = a => a.buildFence, collider = new Vector2(1f, 0.3f) },
            new Piece { id = "muro", name = "Muro de piedra", desc = "Un muro firme.", cost = new[] { ("piedra", 4) },
                        sprite = a => a.buildWall, collider = new Vector2(2f, 0.6f) },
            new Piece { id = "petate", name = "Petate", desc = "E: dormir y guardar la partida aquí.", cost = new[] { ("lena", 2), ("tela", 3) },
                        sprite = a => a.buildBedroll, collider = Vector2.zero },
            new Piece { id = "baul", name = "Baúl", desc = "E: abre tu almacén.", cost = new[] { ("lena", 6), ("hierro", 1) },
                        sprite = a => a.buildStash, collider = new Vector2(0.9f, 0.5f) },
            new Piece { id = "mesa", name = "Mesa de trabajo", desc = "E: fabricar.", cost = new[] { ("lena", 6), ("hierro", 2) },
                        sprite = a => a.buildWorkbench, collider = new Vector2(1.4f, 0.5f) },
            new Piece { id = "tienda", name = "Tienda de campaña", desc = "Un refugio para tu campamento.", cost = new[] { ("lena", 8), ("tela", 4), ("cuero", 2) },
                        sprite = a => a.buildTent, collider = new Vector2(2.2f, 0.8f) },
        };

        static Piece P(Tab tab, Layer layer, string id, string name, string desc, Vector2 col, float glow, params (string, int)[] cost) =>
            new Piece { id = id, name = name, desc = desc, tab = tab, layer = layer, collider = col, glow = glow, cost = cost, sprite = _ => HomeArt.Frames(id), fps = 8 };

        /// <summary>v2.0, free building: floors, walls, windows, doors and roofs in five woods and stone, furniture and plots.</summary>
        static Piece[] AllPieces()
        {
            var l = new List<Piece>(CampPieces());
            var wall = new Vector2(1f, 0.7f);
            foreach (var (w, name) in Homestead.Woods)
            {
                l.Add(P(Tab.Structure, Layer.Floor, "suelo_" + w, "Suelo de " + name, "", Vector2.zero, 0, ("madera_" + w, 2)));
                l.Add(P(Tab.Structure, Layer.Thing, "pared_" + w, "Pared de " + name, "", wall, 0, ("madera_" + w, 2)));
                l.Add(P(Tab.Structure, Layer.Thing, "ventana_" + w, "Ventana de " + name, "", wall, 1.5f, ("madera_" + w, 2), ("frasco", 1)));
            }
            l.Add(P(Tab.Structure, Layer.Floor, "suelo_piedra", "Suelo de piedra", "", Vector2.zero, 0, ("piedra", 2)));
            l.Add(P(Tab.Structure, Layer.Thing, "pared_piedra", "Pared de piedra", "", wall, 0, ("piedra", 3)));
            l.Add(P(Tab.Structure, Layer.Thing, "ventana_piedra", "Ventana de piedra", "", wall, 1.5f, ("piedra", 3), ("frasco", 1)));
            l.Add(P(Tab.Structure, Layer.Thing, "puerta", "Puerta", "E: abrir y cerrar.", new Vector2(2f, 0.7f), 0, ("lena", 4), ("hierro", 1)));
            l.Add(P(Tab.Structure, Layer.Roof, "tejado_rojo", "Tejado rojo", "", Vector2.zero, 0, ("piedra", 1), ("lena", 1)));
            l.Add(P(Tab.Structure, Layer.Roof, "tejado_azul", "Tejado azul", "", Vector2.zero, 0, ("piedra", 1), ("lena", 1)));
            l.Add(P(Tab.Structure, Layer.Roof, "tejado_paja", "Tejado de paja", "", Vector2.zero, 0, ("trigo", 1), ("lena", 1)));

            void F(string art, string name, float w, float d, float glow, params (string, int)[] cost) => l.Add(P(Tab.Furniture, Layer.Thing, "mueble_" + art, name, "", new Vector2(w, d), glow, cost));
            l.Add(P(Tab.Furniture, Layer.Rug, "alfombra_roja", "Alfombra roja", "", Vector2.zero, 0, ("tela", 4)));
            l.Add(P(Tab.Furniture, Layer.Rug, "alfombra_azul", "Alfombra azul", "", Vector2.zero, 0, ("tela", 4)));
            F("bed_single", "Cama", 1.1f, 1.6f, 0, ("madera_pino", 6), ("tela", 4));
            F("bed_double", "Cama grande", 1.9f, 1.6f, 0, ("madera_cerezo", 10), ("tela", 6));
            F("table_long", "Mesa larga", 2.7f, 0.9f, 0, ("madera_roble", 6)); F("table_round", "Mesa redonda", 1.7f, 0.9f, 0, ("madera_cerezo", 5));
            F("chair", "Silla", 0.7f, 0.5f, 0, ("madera_roble", 2)); F("stool", "Taburete", 0.6f, 0.4f, 0, ("madera_pino", 1));
            F("bookshelf", "Librería", 1.7f, 0.6f, 0, ("madera_oscura", 6), ("tela", 2)); F("wardrobe", "Armario", 1.6f, 0.6f, 0, ("madera_cerezo", 7));
            F("cupboard", "Alacena", 1.6f, 0.6f, 0, ("madera_pino", 6)); F("nightstand", "Mesita", 0.8f, 0.5f, 0, ("madera_pino", 2));
            F("fireplace_anim_40x46", "Chimenea", 2.3f, 0.8f, 3.2f, ("piedra", 10), ("lena", 4)); F("stove", "Cocina", 1.6f, 0.7f, 1.4f, ("piedra", 6), ("hierro", 3));
            F("cauldron_anim_22x22", "Caldero", 1.2f, 0.6f, 1.2f, ("hierro", 4)); F("candle_anim_10x24", "Candelabro", 0.4f, 0.3f, 2.2f, ("hierro", 1), ("aceite", 1));
            F("counter", "Mostrador", 3.8f, 0.8f, 0, ("madera_roble", 8)); F("weapon_rack", "Armero", 1.8f, 0.6f, 0, ("madera_oscura", 4), ("hierro", 2));
            F("armor_stand", "Armadura expuesta", 1f, 0.5f, 0, ("madera_roble", 2), ("hierro", 4)); F("plant", "Maceta", 0.7f, 0.4f, 0, ("piedra", 1), ("hierba", 2));
            F("globe", "Globo terráqueo", 0.9f, 0.5f, 0, ("madera_palma", 3), ("plata", 1)); F("barrel", "Barril", 0.9f, 0.5f, 0, ("madera_roble", 3));
            F("crate", "Caja", 0.9f, 0.5f, 0, ("madera_pino", 2)); F("lectern", "Atril", 0.8f, 0.5f, 0, ("madera_oscura", 3)); F("dummy", "Muñeco de entrenamiento", 0.8f, 0.4f, 0, ("lena", 3), ("tela", 2));

            l.Add(P(Tab.Farm, Layer.Rug, "huerto", "Huerto", "E: sembrar y cosechar.", Vector2.zero, 0, ("lena", 1), ("piedra", 1)));
            F("hay", "Bala de paja", 1.4f, 0.6f, 0, ("trigo", 4)); F("sacks", "Sacos", 1.2f, 0.5f, 0, ("tela", 2)); F("kegs", "Barriles apilados", 1.7f, 0.6f, 0, ("madera_roble", 6));
            for (int i = l.Count - 3; i < l.Count; i++) l[i].tab = Tab.Farm;
            l.Add(P(Tab.Defense, Layer.Thing, "empalizada", "Empalizada", "Corta el paso a los saqueadores.", new Vector2(2f, 0.6f), 0, ("lena", 4)));
            l.Add(P(Tab.Defense, Layer.Thing, "estacas", "Estacas afiladas", "Hieren a los enemigos que las pisan.", Vector2.zero, 0, ("lena", 3)));
            l.Add(P(Tab.Defense, Layer.Thing, "torre_flechas", "Torre de flechas", "Dispara sola al enemigo más cercano.", new Vector2(2f, 0.9f), 0, ("madera_roble", 10), ("hierro", 4), ("piedra", 6)));
            l.Add(P(Tab.Defense, Layer.Thing, "campana", "Campana de alarma", "E: llama a los saqueadores cuando estés listo.", new Vector2(1.5f, 0.5f), 0, ("lena", 4), ("hierro", 3)));
            return l.ToArray();
        }

        public static readonly Piece[] Pieces = AllPieces();
        static readonly Dictionary<string, Piece> ById = Pieces.ToDictionary(p => p.id);
        static readonly List<BuiltSpot> Spots = new List<BuiltSpot>();
        public static void Track(BuiltSpot b, bool on) { if (on) Spots.Add(b); else Spots.Remove(b); }

        public static bool AnyBuiltNear(Vector2 at, float r)
        {
            foreach (var b in Spots) if (b != null && ((Vector2)b.transform.position - at).sqrMagnitude < r * r) return true;
            return false;
        }

        /// <summary>Under a roof of your own.</summary>
        public static bool Sheltered(Vector2 at)
        {
            foreach (var b in Spots)
                if (b != null && b.piece != null && b.piece.layer == Layer.Roof)
                { Vector2 d = at - (Vector2)b.transform.position; if (d.x > -1.1f && d.x < 1.1f && d.y > -1.2f && d.y < 2.1f) return true; }
            return false;
        }

        float _roofA = 1f, _nextRoof; bool _under;
        /// <summary>Roofs fade while you stand under them, so you can see your rooms.</summary>
        void FadeRoofs(Vector2 at)
        {
            if (Time.time >= _nextRoof) { _nextRoof = Time.time + 0.15f; _under = Sheltered(at) || _on; }
            float to = _under ? _on ? 0.35f : 0.06f : 1f;
            if (Mathf.Approximately(_roofA, to)) return;
            _roofA = Mathf.MoveTowards(_roofA, to, Time.deltaTime * 4f);
            foreach (var b in Spots) if (b != null && b.piece != null && b.piece.layer == Layer.Roof && b.sr != null) b.sr.color = new Color(1, 1, 1, _roofA);
        }

        public static BuildMode I { get; private set; }
        public static bool Active => I != null && I._on;
        static Transform _builtRoot;

        bool _on;
        int _sel;
        SpriteRenderer _ghost;
        Vector2 _at;
        bool _fits;
        // HUD strip
        RectTransform _panel;
        Text _title, _cost, _hint;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => Ensure();
            Ensure();
        }

        public static void Ensure()
        {
            if (LevelInfo.Current == null || GameManager.State == null) return;
            if (I == null) I = new GameObject("BuildMode").AddComponent<BuildMode>();
            RestoreBuilt();
        }

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        void Start() { if (LevelInfo.Current != null) RestoreBuilt(); }

        // ------------------------------------------------------------ input
        void Update()
        {
            var p = PlayerController.Current;
            if (p == null || p.health.IsDead) { if (_on) Toggle(false); return; }
            FadeRoofs(p.transform.position);
            if (!_on)
            {
                if (GameInput.Build && !GameManager.InputBlocked && !GameManager.Paused) Toggle(true);
                return;
            }
            if (GameManager.Paused || GameManager.InputBlocked && !UIRoot.DialogOpen) { Toggle(false); return; }
            if (GameInput.Build || Input.GetKeyDown(KeyCode.Escape)) { Toggle(false); return; }
            int pick = -1;
            for (int i = 0; i < TabNames.Length; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) pick = Array.FindIndex(Pieces, x => (int)x.tab == i);
            if (Input.GetKeyDown(KeyCode.Tab)) pick = Array.FindIndex(Pieces, x => (int)x.tab == ((int)Pieces[_sel].tab + 1) % TabNames.Length);
            float wheel = Input.mouseScrollDelta.y;
            if (GameInput.Cycle || wheel < 0) pick = Step(1);
            else if (wheel > 0) pick = Step(-1);
            if (pick >= 0 && pick != _sel) { _sel = pick; Sfx.Play("select", 0.5f); Refresh(); }

            PlaceGhost(p);
            if (GameInput.Attack || (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) Build();
            else if (GameInput.Interact) Dismantle(p);
        }

        /// <summary>The next piece of the same tab.</summary>
        int Step(int d)
        {
            int i = _sel;
            do i = (i + d + Pieces.Length) % Pieces.Length; while (Pieces[i].tab != Pieces[_sel].tab);
            return i;
        }

        Vector3 _mouse; float _mouseUntil;
        void Toggle(bool on)
        {
            _on = on;
            if (_ghost == null) MakeGhost();
            if (_panel == null) MakePanel();
            _ghost.gameObject.SetActive(on);
            _panel.gameObject.SetActive(on);
            if (on) { Refresh(); Sfx.Play("menu_open", 0.6f); }
            else Sfx.Play("menu_close", 0.5f);
        }

        // ------------------------------------------------------------ ghost + rules
        void PlaceGhost(PlayerController p)
        {
            var pc = Pieces[_sel];
            Vector2 f = p.facing.sqrMagnitude > 0.01f ? p.facing : Vector2.down;
            Vector2 at = (Vector2)p.transform.position + f * (1.1f + pc.collider.x * 0.5f);
            // the mouse can point where to build, up to six steps away
            if ((Input.mousePosition - _mouse).sqrMagnitude > 9f) { _mouse = Input.mousePosition; _mouseUntil = Time.unscaledTime + 4f; }
            if (Time.unscaledTime < _mouseUntil && Input.mousePresent && Camera.main != null)
            {
                Vector2 m = Camera.main.ScreenToWorldPoint(Input.mousePosition), d = m - (Vector2)p.transform.position;
                at = (Vector2)p.transform.position + Vector2.ClampMagnitude(d, 6f);
            }
            at = new Vector2(Mathf.Round(at.x * 2f) / 2f, Mathf.Round(at.y * 2f) / 2f);
            _at = at;
            _ghost.transform.position = at;
            var fr = Frames(pc);
            _ghost.sprite = fr != null && fr.Length > 0 ? fr[0] : null;
            _fits = Fits(pc, at, out _);
            _ghost.color = _fits ? new Color(0.6f, 1f, 0.6f, 0.65f) : new Color(1f, 0.4f, 0.4f, 0.55f);
        }

        static readonly Collider2D[] Buf = new Collider2D[8];

        bool Fits(Piece pc, Vector2 at, out string why)
        {
            why = "";
            if (Interior.Current != null) { why = "NO SE PUEDE CONSTRUIR DENTRO DE UNA CASA"; return false; }
            var wi = WorldInfo.Current;
            if (VoidDimension.Contains(at)) { why = "EN EL VACÍO NO SE PUEDE CONSTRUIR NADA"; return false; }
            if (HellDimension.Contains(at)) { why = "EL INFIERNO NO ADMITE CONSTRUCCIONES"; return false; }
            if (wi != null && wi.Underground(at)) { why = "NO SE PUEDE CONSTRUIR BAJO TIERRA"; return false; }
            if (wi != null && wi.TownAt(at) != null) { why = "NO SE PUEDE CONSTRUIR DENTRO DE UN PUEBLO"; return false; }
            if (wi != null && !wi.Walkable(at)) { why = "AHÍ NO HAY SUELO FIRME"; return false; }
            if (CastleKeeps.Near(at) != null) { why = "ESTA TIERRA ES DEL CASTILLO"; return false; }
            foreach (var b in Spots)
                if (b != null && b.piece != null && b.piece.layer == pc.layer && pc.layer != Layer.Thing)
                {
                    Vector2 d = (Vector2)b.transform.position - at; bool plot = pc.id == "huerto" || b.piece.id == "huerto";
                    if (Mathf.Abs(d.x) < (plot ? 1.4f : 1.9f) && Mathf.Abs(d.y) < (plot ? 0.9f : 1.9f)) { why = "YA HAY UNO AHÍ"; return false; }
                }
            if (pc.layer != Layer.Thing) return true;
            Vector2 size = pc.collider == Vector2.zero ? new Vector2(1f, 0.6f) : pc.collider;
            int n = Physics2D.OverlapBox(at + new Vector2(0, size.y * 0.5f), size - new Vector2(0.08f, 0.08f), 0, ContactFilter2D.noFilter, Buf);
            for (int i = 0; i < n; i++)
                if (Buf[i] != null && !Buf[i].isTrigger) { why = "NO CABE: HAY ALGO EN MEDIO"; return false; }
            return true;
        }

        void Build()
        {
            var pc = Pieces[_sel];
            var s = GameManager.State;
            if (!Fits(pc, _at, out var why)) { UIRoot.Toast(why, 1.6f); Sfx.Play("error", 0.6f); return; }
            foreach (var (mat, n) in pc.cost)
                if (s.InBag(mat) + s.InStash(mat) < n) { UIRoot.Toast($"TE FALTA {CraftDB.Get(mat)?.name.ToUpperInvariant()} ({s.InBag(mat) + s.InStash(mat)}/{n})", 1.8f); Sfx.Play("error", 0.6f); return; }
            foreach (var (mat, n) in pc.cost) s.Consume(mat, n, true);
            var b = new BuiltThing { kind = pc.id, x = _at.x, y = _at.y };
            s.built.Add(b);
            Spawn(b); WorldPictures.Invalidate();             // the map shows what you build
            Sfx.Play("craft"); Fx.Spawn(FxKind.Dust, _at + Vector2.up * 0.3f);
            UIRoot.Toast($"{pc.name.ToUpperInvariant()} CONSTRUIDA", 1.4f);
            Quests.Refresh();
            GameManager.AutoSave(false, true);                // what you build is on disk at once: a base is never lost
            Refresh();
        }

        void Dismantle(PlayerController p)
        {
            var s = GameManager.State;
            BuiltSpot best = null; float bd = 1.8f;
            foreach (var spot in Spots)
            {
                if (spot == null) continue;
                float d = Vector2.Distance(spot.transform.position, _at) + (spot.piece != null && spot.piece.layer == Pieces[_sel].layer ? 0f : 0.9f);   // first, one of the kind in your hand
                if (d < bd) { bd = d; best = spot; }
            }
            if (best == null) { UIRoot.Toast("NADA TUYO CERCA PARA DESMONTAR", 1.4f); return; }
            var pc = ById.TryGetValue(best.data.kind, out var bp) ? bp : null;
            if (best.data.kind == "baul" && s.stash.Count > s.StoreSlots - PlayerState.ChestSlots) { UIRoot.Toast("VACÍA PRIMERO EL BAÚL", 1.8f); Sfx.Play("error", 0.6f); return; }
            if (pc != null) foreach (var (mat, n) in pc.cost) Pickup.GrantOrDrop(mat, Mathf.Max(1, n / 2), best.transform.position);
            s.built.Remove(best.data);
            Destroy(best.gameObject);
            GameManager.AutoSave(false, true);
            Sfx.Play("break"); UIRoot.Toast("DESMONTADO: RECUPERAS LA MITAD DE LOS MATERIALES", 1.8f);
            Refresh();
        }

        // ------------------------------------------------------------ spawning built things
        static Sprite[] Frames(Piece pc) => GameAssets.I != null ? pc.sprite(GameAssets.I) : null;

        static void RestoreBuilt()
        {
            var s = GameManager.State;
            if (s == null || (_builtRoot != null)) return;
            _builtRoot = new GameObject("Built").transform;
            foreach (var b in s.built.ToArray()) Spawn(b);
        }

        static void Spawn(BuiltThing b)
        {
            if (_builtRoot == null) _builtRoot = new GameObject("Built").transform;
            if (!ById.TryGetValue(b.kind ?? "", out var pc)) return;       // unknown (a newer version): kept in the save, not drawn
            var go = new GameObject("Built_" + pc.id);
            go.transform.SetParent(_builtRoot, false);
            go.transform.position = new Vector2(b.x, b.y);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            var fr = Frames(pc);
            sr.sprite = fr != null && fr.Length > 0 ? fr[0] : null;
            if (pc.id == "petate") sr.sortingOrder = -3;
            sr.sortingOrder = pc.layer == Layer.Floor ? -44 : pc.layer == Layer.Rug ? -42 : pc.layer == Layer.Roof ? 60 : sr.sortingOrder;
            if (pc.collider != Vector2.zero) { var bc = go.AddComponent<BoxCollider2D>(); bc.size = pc.collider; bc.offset = new Vector2(0, pc.collider.y * 0.5f); }
            if (pc.fps > 0 && fr != null && fr.Length > 1) { var an = go.AddComponent<SpriteAnim>(); an.frames = fr; an.fps = pc.fps; an.loop = true; an.destroyAtEnd = false; }
            if (pc.glow > 0) LightGlow.Attach(go.transform, new Vector2(0, 0.6f), pc.glow, new Color(1f, 0.66f, 0.3f), 0.75f, true);
            var spot = go.AddComponent<BuiltSpot>(); spot.data = b; spot.piece = pc; spot.sr = sr; spot.promptHeight = 1.2f; spot.Restore();
            if (pc.id == "torre_flechas") go.AddComponent<ArrowTower>(); else if (pc.id == "estacas") go.AddComponent<Stakes>();
        }

        // ------------------------------------------------------------ HUD strip
        void MakeGhost()
        {
            var g = new GameObject("BuildGhost");
            g.transform.SetParent(transform, false);
            _ghost = g.AddComponent<SpriteRenderer>();
            _ghost.sortingOrder = DayNightLighting.OverlayOrder + 2;
        }

        void MakePanel()
        {
            var canvas = UIRoot.CreateCanvas(transform, 40);
            _panel = UIRoot.Rect(canvas, "Build", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(300, 40));
            var bg = _panel.gameObject.AddComponent<Image>(); bg.color = new Color(0.04f, 0.03f, 0.08f, 0.82f);
            _title = UIRoot.Label(_panel, "", new Vector2(0.5f, 1), new Vector2(0, -3), TextAnchor.UpperCenter, new Color32(0xff, 0xc8, 0x5a, 0xff));
            _cost = UIRoot.Label(_panel, "", new Vector2(0.5f, 1), new Vector2(0, -14), TextAnchor.UpperCenter, UIRoot.Cream);
            _hint = UIRoot.Label(_panel, "1-5/Tab pestaña · R/rueda elegir · J/clic construir · E desmontar · B salir", new Vector2(0.5f, 0), new Vector2(0, 3), TextAnchor.LowerCenter, new Color32(0xa9, 0xa3, 0xb8, 0xff));
            foreach (var t in new[] { _title, _cost, _hint }) { t.rectTransform.sizeDelta = new Vector2(292, 12); t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; }
        }

        void Refresh()
        {
            if (_panel == null) return;
            var pc = Pieces[_sel]; var s = GameManager.State;
            _title.text = UIRoot.Pretty($"{TabNames[(int)pc.tab]}  ·  {pc.name}");
            _cost.text = string.Join("  ·  ", pc.cost.Select(c =>
            {
                int have = s.InBag(c.mat) + s.InStash(c.mat);
                return $"{CraftDB.Get(c.mat)?.name} {have}/{c.n}";
            }));
            bool can = pc.cost.All(c => s.InBag(c.mat) + s.InStash(c.mat) >= c.n);
            _cost.color = can ? (Color)new Color32(0x9c, 0xe0, 0x6a, 0xff) : new Color32(0xff, 0x7a, 0x7a, 0xff);
        }
    }

    /// <summary>Something the player built. Uses: rest by the campfire, sleep on the bedroll, open the stash, craft at the bench.</summary>
    public class BuiltSpot : Interactable
    {
        public BuiltThing data;
        public BuildMode.Piece piece; public SpriteRenderer sr;
        SpriteRenderer _crop; int _stage = -2; float _nextLook;
        float _nextRest;

        protected override void OnEnable() { base.OnEnable(); BuildMode.Track(this, true); }
        protected override void OnDisable() { base.OnDisable(); BuildMode.Track(this, false); }

        public override float NearBias => data != null && data.kind == "huerto" ? 0.3f : 0f;
        public override bool CanInteract => data != null && !BuildMode.Active && (data.kind == "fogata" || data.kind == "campana" || data.kind == "petate" || data.kind == "baul" || data.kind == "mesa" || data.kind == "puerta" || data.kind == "huerto"
            || data.kind.StartsWith("mueble_bed") || data.kind == "mueble_stove" || data.kind.StartsWith("mueble_cauldron"));

        /// <summary>Puts back what the save remembers: an open door, a growing plot.</summary>
        public void Restore() { if (data.kind == "puerta") Door(data.data == "open"); if (data.kind == "huerto") Grow(); }

        void Door(bool open)
        {
            data.data = open ? "open" : "";
            sr.sprite = HomeArt.One(open ? "puerta_abierta" : "puerta");
            foreach (var c in GetComponents<BoxCollider2D>()) c.enabled = !open;
        }

        protected override void Update()
        {
            base.Update();
            if (data != null && data.kind == "huerto" && Time.time >= _nextLook) { _nextLook = Time.time + 2f; Homestead.Tend(data); Grow(); Soil(); }
        }

        void Grow()
        {
            int st = Homestead.Stage(data); if (st == _stage) return;
            _stage = st;
            if (_crop == null)
            {
                var g = new GameObject("crop"); g.transform.SetParent(transform, false); g.transform.localPosition = new Vector3(0, 0.12f, 0);
                _crop = g.AddComponent<SpriteRenderer>(); _crop.spriteSortPoint = SpriteSortPoint.Pivot;
            }
            var fr = st < 0 ? null : HomeArt.Frames($"cultivo_{data.data}_anim_24x32");
            _crop.sprite = fr != null && fr.Length > st ? fr[st] : null;
        }

        /// <summary>Dark when watered; flies over it when something is eating it.</summary>
        void Soil()
        {
            bool alive = Homestead.CropOf(data.data) != null; if (sr) sr.color = alive && Homestead.Watered(data) ? new Color(0.78f, 0.72f, 0.72f) : Color.white;
            if (_crop) _crop.color = data.pest ? new Color(0.85f, 0.8f, 0.5f) : Color.white;
            if (alive && data.pest && Walker.OnScreen(transform.position)) for (int i = 0; i < 3; i++) Motes.One((Vector2)transform.position + new Vector2(UnityEngine.Random.Range(-0.5f, 0.5f), UnityEngine.Random.Range(0.3f, 0.9f)), UnityEngine.Random.insideUnitCircle * 0.5f, new Color(0.15f, 0.18f, 0.08f), 1.6f, 1f, false);
        }

        void Care(Homestead.Crop crop)
        {
            var labels = new List<string>(); var acts = new List<Action>(); string soil = data.tired == 0 ? "La tierra está sana." : data.tired == 1 ? "La tierra empieza a cansarse." : "La tierra está agotada: siembra otra cosa.";
            if (!Homestead.Watered(data)) { labels.Add("REGAR"); acts.Add(() => { WorldUI.CloseAll(); if (Homestead.Water(data)) { Sfx.Play("splash", 0.5f); Motes.Burst(transform.position, new Color(0.5f, 0.75f, 1f), 10); GameManager.State.AddXpSafe(1); _nextLook = 0; GameManager.AutoSave(false, true); } }); }
            if (data.pest) { labels.Add("QUITAR LA PLAGA"); acts.Add(() => { WorldUI.CloseAll(); data.pest = false; Sfx.Play("gather"); GameManager.State.AddXpSafe(2); _nextLook = 0; GameManager.AutoSave(false, true); }); }
            if (labels.Count == 0) { UIRoot.Toast($"{crop.name.ToUpperInvariant()}: REGADO Y CRECIENDO", 1.4f); return; }
            labels.Add("NADA"); acts.Add(WorldUI.CloseAll);
            WorldUI.Choice(crop.name.ToUpperInvariant(), (data.pest ? "Algo se está comiendo las hojas: si no lo quitas, darán la mitad. " : "Aún crece. ") + soil, labels.ToArray(), acts.ToArray(), HomeArt.Icon("semilla_" + crop.id));
        }

        void Farm()
        {
            var s = GameManager.State; var crop = Homestead.CropOf(data.data);
            if (crop == null)
            {
                var labels = new List<string>(); var acts = new List<Action>();
                foreach (var c in Homestead.Crops)
                {
                    int have = s.InBag("semilla_" + c.id); if (have <= 0) continue;
                    var cc = c; labels.Add($"{c.name.ToUpperInvariant()} ({have})" + (Seasons.Current == c.best ? " · EN SU ESTACIÓN" : ""));
                    acts.Add(() => { if (!s.Consume("semilla_" + cc.id, 1, false)) return; data.data = cc.id; data.t = Homestead.Now; Homestead.Sown(data, cc.id); _stage = -2; Grow(); Sfx.Play("gather"); Fx.Spawn(FxKind.Dust, transform.position); GameManager.AutoSave(false, true); });
                }
                if (labels.Count == 0) { UIRoot.Toast("NO TIENES SEMILLAS · BUSCA PLANTAS SILVESTRES O COMPRA EN UNA TIENDA", 2.4f); return; }
                labels.Add("NADA"); acts.Add(() => { });
                WorldUI.Choice("HUERTO", "¿Qué siembras?", labels.ToArray(), acts.ToArray(), HomeArt.Icon("semilla_trigo"));
                return;
            }
            if (Homestead.Stage(data) < 3) { Care(crop); return; }
            string id = crop.id; int give = Homestead.Yield(data); data.data = ""; _stage = -2; Grow();
            GameManager.State.harvests++; Album.Note("cultivo", id);
            Pickup.GrantOrDrop(id, give + UnityEngine.Random.Range(0, 2), transform.position);
            if (UnityEngine.Random.value < 0.75f) Pickup.GrantOrDrop("semilla_" + id, UnityEngine.Random.Range(1, 3), transform.position);
            s.AddXpSafe(5); GameManager.AutoSave(false, true);
        }

        public override void Interact(PlayerController p)
        {
            switch (data.kind)
            {
                case "fogata":
                    if (Time.time < _nextRest) { UIRoot.Toast("YA HAS DESCANSADO HACE POCO", 1.4f); return; }
                    _nextRest = Time.time + 60f;
                    p.health.Heal(4); GameManager.State.hp = p.health.hp; p.RestoreStamina();
                    Fx.Spawn(FxKind.Heal, p.Body); Sfx.Play("heal");
                    UIRoot.Toast("DESCANSAS JUNTO AL FUEGO", 1.6f);
                    break;
                case "campana":
                    if (Siege.On) { UIRoot.Toast("YA ESTÁN AQUÍ", 1.4f); return; }
                    if (!HomeBase.Exists) { UIRoot.Toast($"TU BASE ES PEQUEÑA: CONSTRUYE {HomeBase.Needed} PIEZAS JUNTAS", 2.2f); return; }
                    WorldUI.Choice("CAMPANA DE ALARMA", "Si la tocas, los saqueadores vendrán en tres oleadas. Tu base no se puede romper.", new[] { "TOCARLA", "AHORA NO" }, new Action[] { () => { WorldUI.CloseAll(); Siege.I.Begin(); }, WorldUI.CloseAll });
                    break;
                case "petate": GameManager.Sleep((Vector2)transform.position + Vector2.down * 0.6f); break;
                case "baul": WorldUI.OpenStash(); break;
                case "mesa": case "mueble_stove": case "mueble_cauldron_anim_22x22": WorldUI.OpenCraft(true); break;
                case "mueble_bed_single": case "mueble_bed_double": GameManager.Sleep((Vector2)transform.position + Vector2.down * 0.6f); break;
                case "puerta": Door(data.data != "open"); Sfx.Play(data.data == "open" ? "door_open" : "door_close", 0.8f); break;
                case "huerto": Farm(); break;
            }
        }
    }
}
