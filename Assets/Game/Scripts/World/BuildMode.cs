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
        }

        public static readonly Piece[] Pieces =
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
            if (!_on)
            {
                if (Input.GetKeyDown(KeyCode.B) && !GameManager.InputBlocked && !GameManager.Paused) Toggle(true);
                return;
            }
            if (GameManager.Paused || GameManager.InputBlocked && !UIRoot.DialogOpen) { Toggle(false); return; }
            if (Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.Escape)) { Toggle(false); return; }
            int pick = -1;
            for (int i = 0; i < Pieces.Length && i < 8; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) pick = i;
            float wheel = Input.mouseScrollDelta.y;
            if (GameInput.Cycle || wheel < 0) pick = (_sel + 1) % Pieces.Length;
            else if (wheel > 0) pick = (_sel + Pieces.Length - 1) % Pieces.Length;
            if (pick >= 0 && pick != _sel) { _sel = pick; Sfx.Play("select", 0.5f); Refresh(); }

            PlaceGhost(p);
            if (GameInput.Attack || (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) Build();
            else if (GameInput.Interact) Dismantle(p);
        }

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
            if (HellDimension.Contains(at)) { why = "EL INFIERNO NO ADMITE CONSTRUCCIONES"; return false; }
            if (wi != null && wi.Underground(at)) { why = "NO SE PUEDE CONSTRUIR BAJO TIERRA"; return false; }
            if (wi != null && wi.TownAt(at) != null) { why = "NO SE PUEDE CONSTRUIR DENTRO DE UN PUEBLO"; return false; }
            if (wi != null && !wi.Walkable(at)) { why = "AHÍ NO HAY SUELO FIRME"; return false; }
            Vector2 size = pc.collider == Vector2.zero ? new Vector2(1f, 0.6f) : pc.collider;
            int n = Physics2D.OverlapBox(at + new Vector2(0, size.y * 0.5f), size, 0, ContactFilter2D.noFilter, Buf);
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
            Spawn(b);
            Sfx.Play("craft"); Fx.Spawn(FxKind.Dust, _at + Vector2.up * 0.3f);
            UIRoot.Toast($"{pc.name.ToUpperInvariant()} CONSTRUIDA", 1.4f);
            Quests.Refresh();
            Refresh();
        }

        void Dismantle(PlayerController p)
        {
            var s = GameManager.State;
            BuiltSpot best = null; float bd = 1.8f;
            foreach (var spot in FindObjectsByType<BuiltSpot>(FindObjectsSortMode.None))
            {
                float d = Vector2.Distance(spot.transform.position, p.transform.position);
                if (d < bd) { bd = d; best = spot; }
            }
            if (best == null) { UIRoot.Toast("NADA TUYO CERCA PARA DESMONTAR", 1.4f); return; }
            var pc = Pieces.FirstOrDefault(x => x.id == best.data.kind);
            if (pc != null) foreach (var (mat, n) in pc.cost) s.Give(mat, Mathf.Max(1, n / 2));
            s.built.Remove(best.data);
            Destroy(best.gameObject);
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
            var pc = Pieces.FirstOrDefault(x => x.id == b.kind);
            if (pc == null) return;
            var go = new GameObject("Built_" + pc.id);
            go.transform.SetParent(_builtRoot, false);
            go.transform.position = new Vector2(b.x, b.y);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            var fr = Frames(pc);
            sr.sprite = fr != null && fr.Length > 0 ? fr[0] : null;
            if (pc.id == "petate") sr.sortingOrder = -3;
            if (pc.collider != Vector2.zero) { var bc = go.AddComponent<BoxCollider2D>(); bc.size = pc.collider; bc.offset = new Vector2(0, pc.collider.y * 0.5f); }
            if (pc.fps > 0 && fr != null && fr.Length > 1) { var an = go.AddComponent<SpriteAnim>(); an.frames = fr; an.fps = pc.fps; an.loop = true; an.destroyAtEnd = false; }
            if (pc.glow > 0) LightGlow.Attach(go.transform, new Vector2(0, 0.6f), pc.glow, new Color(1f, 0.66f, 0.3f), 0.75f, true);
            var spot = go.AddComponent<BuiltSpot>(); spot.data = b; spot.promptHeight = 1.2f;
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
            _panel = UIRoot.Rect(canvas, "Build", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(240, 40));
            var bg = _panel.gameObject.AddComponent<Image>(); bg.color = new Color(0.04f, 0.03f, 0.08f, 0.82f);
            _title = UIRoot.Label(_panel, "", new Vector2(0.5f, 1), new Vector2(0, -3), TextAnchor.UpperCenter, new Color32(0xff, 0xc8, 0x5a, 0xff));
            _cost = UIRoot.Label(_panel, "", new Vector2(0.5f, 1), new Vector2(0, -14), TextAnchor.UpperCenter, UIRoot.Cream);
            _hint = UIRoot.Label(_panel, "R/rueda elegir · J construir · E desmontar · B salir", new Vector2(0.5f, 0), new Vector2(0, 3), TextAnchor.LowerCenter, new Color32(0xa9, 0xa3, 0xb8, 0xff));
            foreach (var t in new[] { _title, _cost, _hint }) { t.rectTransform.sizeDelta = new Vector2(232, 12); t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; }
        }

        void Refresh()
        {
            if (_panel == null) return;
            var pc = Pieces[_sel]; var s = GameManager.State;
            _title.text = UIRoot.Pretty($"{_sel + 1}/{Pieces.Length}  {pc.name}");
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
        float _nextRest;

        public override bool CanInteract => data != null && !BuildMode.Active && data.kind is "fogata" or "petate" or "baul" or "mesa";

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
                case "petate": GameManager.Sleep((Vector2)transform.position + Vector2.down * 0.6f); break;
                case "baul": WorldUI.OpenStash(); break;
                case "mesa": WorldUI.OpenCraft(true); break;
            }
        }
    }
}
