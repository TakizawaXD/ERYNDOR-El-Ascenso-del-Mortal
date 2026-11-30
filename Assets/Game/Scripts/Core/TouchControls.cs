using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>Touch controls for phones (2026-11-30). An input source like the keyboard (IInputSource), drawn on its own canvas:
    ///  playing   a joystick that appears where the left thumb lands (left half of the screen; pushed to the edge = run),
    ///            the action buttons on the right (attack, heavy - hold to charge -, bow / magic, roll, block - hold -, parry,
    ///            use, quick item, change item), the three active skills (1 2 3) and a top bar (pause, map, journal, bag,
    ///            sheet, skill tree, build, summon)
    ///  menus     a d-pad, OK and BACK (and 1 2 3 on the skill tree, R in the bag), because every menu of the game is driven
    ///            by those keys; the menus can also be tapped directly.
    /// It is on by itself on Android / iOS. On a PC, F10 turns it on and off to try it with the mouse (the keyboard keeps
    /// working: every input is "touch OR keyboard").
    /// A press is seen by the game during exactly one frame (the frame after the touch), so a tap never opens and closes a
    /// panel in the same press.</summary>
    public class TouchControls : MonoBehaviour, IInputSource
    {
        const string PrefKey = "eryndor_touch";
        public static TouchControls Instance { get; private set; }
        public static bool Active => Instance != null;

        /// <summary>Phones always; on a PC when F10 turned it on.</summary>
        public static bool Wanted => Application.isMobilePlatform || PlayerPrefs.GetInt(PrefKey, 0) == 1;

        // ================================================================ boot
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var watch = new GameObject("TouchWatch");
            DontDestroyOnLoad(watch);
            watch.AddComponent<Watch>();
            if (Wanted) Create();
        }

        /// <summary>F10 on a PC: try the touch controls with the mouse.</summary>
        class Watch : MonoBehaviour
        {
            void Update()
            {
                if (Application.isMobilePlatform || !Input.GetKeyDown(KeyCode.F10)) return;
                bool on = !Active;
                PlayerPrefs.SetInt(PrefKey, on ? 1 : 0); PlayerPrefs.Save();
                if (on) Create(); else Destroy(Instance.gameObject);
                UIRoot.Toast(on ? "CONTROLES TÁCTILES ACTIVADOS (F10)" : "CONTROLES TÁCTILES DESACTIVADOS (F10)", 1.6f);
            }
        }

        static void Create()
        {
            if (Instance != null) return;
            var go = new GameObject("TouchControls");
            DontDestroyOnLoad(go);
            go.AddComponent<TouchControls>();
        }

        // ================================================================ input source
        readonly KeyboardInput _kb = new KeyboardInput { useMouse = false };
        Btn _attack, _heavy, _special, _roll, _block, _parry, _use, _potion, _cycle;
        Btn _pause, _map, _journal, _bag, _sheet, _tree, _build, _summon;
        Btn _up, _down, _left, _right, _ok, _back, _menuCycle;
        readonly Btn[] _skill = new Btn[3], _menuSkill = new Btn[3];
        Stick _stick;

        public Vector2 Move { get { var v = _stick != null ? _stick.Value : Vector2.zero; return v.sqrMagnitude > 0.0001f ? v : _kb.Move; } }
        public bool Run => (_stick != null && _stick.Value.magnitude > 0.92f) || _kb.Run;
        public bool Attack => P(_attack) || _kb.Attack;
        public bool Heavy => P(_heavy) || _kb.Heavy;
        public bool Special => P(_special) || _kb.Special;
        public bool Roll => P(_roll) || _kb.Roll;
        public bool Interact => P(_use) || _kb.Interact;
        public bool Potion => P(_potion) || _kb.Potion;
        public bool Pause => P(_pause) || P(_back) || _kb.Pause;
        public bool Confirm => P(_ok) || _kb.Confirm;
        public bool Up => P(_up) || _kb.Up;
        public bool Down => P(_down) || _kb.Down;
        public bool Map => P(_map) || _kb.Map;
        public bool Journal => P(_journal) || _kb.Journal;
        public bool Left => P(_left) || _kb.Left;
        public bool Right => P(_right) || _kb.Right;
        public bool Character => P(_sheet) || _kb.Character;
        public bool Inventory => P(_bag) || _kb.Inventory;
        public bool Block => (_block != null && _block.Held) || _kb.Block;
        public bool Parry => P(_parry) || _kb.Parry;
        public bool Cycle => P(_cycle) || P(_menuCycle) || _kb.Cycle;
        public bool Summon => P(_summon) || _kb.Summon;

        // the inputs outside the interface (GameInput reads these)
        public bool HeavyHeld => _heavy != null && _heavy.Held;
        public bool Skills => P(_tree);
        public bool Build => P(_build);
        /// <summary>OK / BACK of the touch pad only (the hero's name box uses them; Enter and Esc arrive as typed keys).</summary>
        public bool UiConfirm => P(_ok);
        public bool UiBack => P(_back);
        public int AbilitySlot
        {
            get
            {
                for (int i = 0; i < 3; i++) if (P(_skill[i]) || P(_menuSkill[i])) return i;
                return -1;
            }
        }

        static bool P(Btn b) => b != null && b.Pressed;

        // ================================================================ layout
        RectTransform _root, _play, _top, _menu, _menuSkills;
        Text _specialLabel;
        readonly Text[] _skillLabel = new Text[3];
        readonly Image[] _skillShade = new Image[3];
        static Sprite _circle;
        Font _font;
        int _fontSize = 24;
        IInputSource _previous;

        static readonly Color BtnCol = new Color(0.12f, 0.08f, 0.22f, 0.55f), BtnEdge = new Color(1f, 0.85f, 0.55f, 0.55f),
                              BtnDown = new Color(1f, 0.78f, 0.35f, 0.75f), Ink = new Color(1f, 0.96f, 0.9f, 0.95f);

        void Awake()
        {
            Instance = this;
            _previous = GameInput.Source;
            GameInput.Source = this;
            UIRoot.EnsureEventSystem();
            var a = GameAssets.I;
            if (a && a.font) { _font = a.font; _fontSize = Mathf.Max(8, a.font.fontSize) * 3; }
            else _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 450;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 1f;
            gameObject.AddComponent<GraphicRaycaster>();
            _root = (RectTransform)transform;

            BuildPlay();
            BuildTop();
            BuildMenu();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (GameInput.Source == (IInputSource)this) GameInput.Source = _previous is TouchControls || _previous == null ? new KeyboardInput() : _previous;
        }

        RectTransform Group(string name)
        {
            var g = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            g.SetParent(_root, false);
            g.anchorMin = Vector2.zero; g.anchorMax = Vector2.one; g.offsetMin = g.offsetMax = Vector2.zero;
            return g;
        }

        void BuildPlay()
        {
            _play = Group("Play");
            // the joystick lives on the left half of the screen
            var area = new GameObject("StickArea", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            area.SetParent(_play, false);
            area.anchorMin = new Vector2(0, 0); area.anchorMax = new Vector2(0.45f, 0.82f); area.offsetMin = area.offsetMax = Vector2.zero;
            area.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            _stick = area.gameObject.AddComponent<Stick>();
            _stick.Init(Dot(area, "Base", 190, new Color(0.1f, 0.07f, 0.2f, 0.35f)), Dot(area, "Knob", 90, new Color(1f, 0.85f, 0.55f, 0.55f)));

            Vector2 br = new Vector2(1, 0);
            _attack = MakeBtn(_play, "ATACAR", br, new Vector2(-140, 150), 160);
            _heavy = MakeBtn(_play, "FUERTE", br, new Vector2(-310, 105), 110);
            _roll = MakeBtn(_play, "RODAR", br, new Vector2(-305, 245), 100);
            _special = MakeBtn(_play, "MAGIA", br, new Vector2(-165, 320), 105);
            _specialLabel = _special.Label;
            _block = MakeBtn(_play, "BLOQ.", br, new Vector2(-450, 90), 95);
            _parry = MakeBtn(_play, "PARRY", br, new Vector2(-445, 205), 85);
            _use = MakeBtn(_play, "USAR", br, new Vector2(-440, 320), 90);
            _potion = MakeBtn(_play, "OBJETO", br, new Vector2(-55, 300), 85);
            _cycle = MakeBtn(_play, "R", br, new Vector2(-55, 395), 64);
            for (int i = 0; i < 3; i++)
            {
                _skill[i] = MakeBtn(_play, (i + 1).ToString(), br, new Vector2(-395 + i * 115, 450), 95);
                _skillLabel[i] = _skill[i].Label;
                var shade = new GameObject("Cooldown", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                shade.transform.SetParent(_skill[i].transform, false);
                shade.sprite = Circle(); shade.type = Image.Type.Filled; shade.fillMethod = Image.FillMethod.Radial360; shade.fillClockwise = false;
                shade.color = new Color(0, 0, 0, 0.55f); shade.raycastTarget = false;
                var r = shade.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
                shade.transform.SetSiblingIndex(1);
                _skillShade[i] = shade;
            }
        }

        void BuildTop()
        {
            _top = Group("TopBar");
            string[] names = { "PAUSA", "MAPA", "DIARIO", "BOLSA", "FICHA", "ÁRBOL", "OBRAR", "INVOCAR" };
            var btns = new Btn[names.Length];
            float w = 92, gap = 8, total = names.Length * w + (names.Length - 1) * gap;
            for (int i = 0; i < names.Length; i++)
                btns[i] = MakeBtn(_top, names[i], new Vector2(0.5f, 1), new Vector2(-total / 2 + w / 2 + i * (w + gap), -32), w, 46, false);
            _pause = btns[0]; _map = btns[1]; _journal = btns[2]; _bag = btns[3]; _sheet = btns[4]; _tree = btns[5]; _build = btns[6]; _summon = btns[7];
        }

        void BuildMenu()
        {
            _menu = Group("MenuPad");
            Vector2 bl = new Vector2(0, 0), br = new Vector2(1, 0);
            _up = MakeBtn(_menu, "▲", bl, new Vector2(175, 265), 95);
            _down = MakeBtn(_menu, "▼", bl, new Vector2(175, 85), 95);
            _left = MakeBtn(_menu, "◄", bl, new Vector2(85, 175), 95);
            _right = MakeBtn(_menu, "►", bl, new Vector2(265, 175), 95);
            foreach (var b in new[] { _up, _down, _left, _right }) if (_font != null && !_font.HasCharacter('▲')) b.Label.text = b == _up ? "^" : b == _down ? "v" : b == _left ? "<" : ">";
            _ok = MakeBtn(_menu, "OK", br, new Vector2(-145, 150), 140);
            _back = MakeBtn(_menu, "ATRÁS", br, new Vector2(-320, 105), 105);
            _menuCycle = MakeBtn(_menu, "R", br, new Vector2(-320, 240), 80);
            _menuSkills = new GameObject("TreeKeys", typeof(RectTransform)).GetComponent<RectTransform>();
            _menuSkills.SetParent(_menu, false);
            _menuSkills.anchorMin = Vector2.zero; _menuSkills.anchorMax = Vector2.one; _menuSkills.offsetMin = _menuSkills.offsetMax = Vector2.zero;
            for (int i = 0; i < 3; i++) _menuSkill[i] = MakeBtn(_menuSkills, (i + 1).ToString(), br, new Vector2(-380 + i * 110, 345), 85);
        }

        // ================================================================ every frame
        float _nextLabels;

        void Update()
        {
            var p = PlayerController.Current;
            bool inGame = p != null && LevelInfo.Current != null && !GameManager.Ended && !p.health.IsDead;
            bool menu = !inGame || WorldUI.PanelOpen || UIRoot.DialogOpen || GameManager.Paused;
            bool playing = inGame && !menu && !GameManager.InputBlocked;
            Show(_play, playing);
            Show(_top, playing);
            Show(_menu, menu && !GameManager.Transitioning);
            Show(_menuSkills, WorldUI.SkillsOpen);
            if (!playing && _stick != null) _stick.Release();

            if (playing && Time.unscaledTime >= _nextLabels)
            {
                _nextLabels = Time.unscaledTime + 0.4f;
                var s = GameManager.State;
                if (s != null)
                {
                    _special.gameObject.SetActive(s.Class.UsesBow || s.Class.UsesMagic);
                    _specialLabel.text = s.Class.UsesBow ? "ARCO" : "MAGIA";
                    _summon.gameObject.SetActive(s.Has(Summoning.CurseFlag));
                    for (int i = 0; i < 3; i++)
                    {
                        var d = i < s.abilitySlots.Count ? SkillDB.Get(s.abilitySlots[i]) : null;
                        bool on = d != null && d.kind == SkillKind.Active && s.SkillRank(d.id) > 0;
                        _skill[i].gameObject.SetActive(on);
                        if (on) _skillLabel[i].text = (i + 1) + "\n" + Short(d.name);
                    }
                }
            }
            var ab = PlayerAbilities.Current;
            if (playing && ab != null && GameManager.State != null)
                for (int i = 0; i < 3; i++)
                {
                    if (!_skill[i].gameObject.activeSelf) continue;
                    var d = SkillDB.Get(GameManager.State.abilitySlots[i]);
                    _skillShade[i].fillAmount = d != null ? Mathf.Clamp01(ab.Remaining(d.id) / Mathf.Max(0.1f, ab.Cooldown(d))) : 0f;
                }
        }

        /// <summary>Taps become visible to the game for exactly one frame: the one after the touch.</summary>
        void LateUpdate() { foreach (var b in _all) b.Promote(); }

        static void Show(RectTransform g, bool on) { if (g != null && g.gameObject.activeSelf != on) g.gameObject.SetActive(on); }

        static string Short(string name)
        {
            var w = name.Split(' ');
            string first = w[0].ToUpperInvariant();
            return first.Length > 7 ? first.Substring(0, 7) : first;
        }

        // ================================================================ widgets
        readonly List<Btn> _all = new List<Btn>();

        Btn MakeBtn(RectTransform parent, string label, Vector2 anchor, Vector2 pos, float size, float height = -1, bool round = true)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image));
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor; r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos; r.sizeDelta = new Vector2(size, height > 0 ? height : size);
            var img = go.GetComponent<Image>();
            img.sprite = round ? Circle() : null; img.color = BtnCol;
            var edge = new GameObject("Edge", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            edge.transform.SetParent(r, false);
            var er = edge.rectTransform; er.anchorMin = Vector2.zero; er.anchorMax = Vector2.one; er.offsetMin = er.offsetMax = Vector2.zero;
            edge.sprite = round ? Ring() : null; edge.color = BtnEdge; edge.raycastTarget = false;
            if (!round) { edge.color = new Color(0, 0, 0, 0); go.AddComponent<Outline>().effectColor = BtnEdge; }
            var t = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            t.transform.SetParent(r, false);
            var tr = t.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
            t.font = _font; t.fontSize = round && size < 90 ? Mathf.RoundToInt(_fontSize * 0.75f) : _fontSize;
            if (!round) t.fontSize = Mathf.RoundToInt(_fontSize * 0.7f);
            t.alignment = TextAnchor.MiddleCenter; t.color = Ink; t.text = label; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            var b = go.AddComponent<Btn>();
            b.Init(img, t);
            _all.Add(b);
            return b;
        }

        Image Dot(RectTransform parent, string name, float size, Color c)
        {
            var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false);
            img.sprite = Circle(); img.color = c; img.raycastTarget = false;
            var r = img.rectTransform; r.anchorMin = r.anchorMax = Vector2.zero; r.sizeDelta = new Vector2(size, size);
            img.gameObject.SetActive(false);
            return img;
        }

        static Sprite _ring;
        static Sprite Circle() => _circle ? _circle : (_circle = MakeCircle(false));
        static Sprite Ring() => _ring ? _ring : (_ring = MakeCircle(true));

        static Sprite MakeCircle(bool ring)
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                    float a = Mathf.Clamp01(n / 2f - d);
                    if (ring) a *= Mathf.Clamp01(d - (n / 2f - 4f));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>One button: held while a finger is on it; a press is reported once.</summary>
        public class Btn : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
        {
            Image _img; public Text Label { get; private set; }
            bool _pending; int _activeFrame = -1;
            public bool Held { get; private set; }
            public bool Pressed => Time.frameCount == _activeFrame;

            public void Init(Image img, Text label) { _img = img; Label = label; }

            public void OnPointerDown(PointerEventData e) { Held = true; _pending = true; _img.color = BtnDown; }
            public void OnPointerUp(PointerEventData e) { Held = false; _img.color = BtnCol; }
            public void OnPointerExit(PointerEventData e) { if (!e.eligibleForClick) return; Held = false; _img.color = BtnCol; }
            void OnDisable() { Held = false; _pending = false; if (_img) _img.color = BtnCol; }

            public void Promote()
            {
                if (!_pending) return;
                _pending = false;
                _activeFrame = Time.frameCount + 1;
            }
        }

        /// <summary>A floating joystick: it appears under the thumb and follows it.</summary>
        public class Stick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            const float Radius = 85f;
            Image _base, _knob;
            RectTransform _area;
            Vector2 _origin;
            int _pointer = int.MinValue;
            public Vector2 Value { get; private set; }

            public void Init(Image b, Image k) { _base = b; _knob = k; _area = (RectTransform)transform; }

            Vector2 Local(PointerEventData e)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, e.position, e.pressEventCamera, out var p);
                return p - _area.rect.min;                              // from the bottom-left corner of the area
            }

            public void OnPointerDown(PointerEventData e)
            {
                if (_pointer != int.MinValue) return;
                _pointer = e.pointerId;
                _origin = Local(e);
                _base.gameObject.SetActive(true); _knob.gameObject.SetActive(true);
                _base.rectTransform.anchoredPosition = _origin; _knob.rectTransform.anchoredPosition = _origin;
                Value = Vector2.zero;
            }

            public void OnDrag(PointerEventData e)
            {
                if (e.pointerId != _pointer) return;
                Vector2 d = Vector2.ClampMagnitude(Local(e) - _origin, Radius);
                _knob.rectTransform.anchoredPosition = _origin + d;
                Vector2 v = d / Radius;
                Value = v.magnitude < 0.18f ? Vector2.zero : v;
            }

            public void OnPointerUp(PointerEventData e) { if (e.pointerId == _pointer) Release(); }

            public void Release()
            {
                _pointer = int.MinValue; Value = Vector2.zero;
                if (_base) _base.gameObject.SetActive(false);
                if (_knob) _knob.gameObject.SetActive(false);
            }

            void OnDisable() => Release();
        }
    }
}
