using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>Touch controls for phones (2026-11-30). An input source like the keyboard (IInputSource), drawn on its own canvas:
    ///  playing   a joystick that appears where the move thumb lands (pushed to the edge = run), the fighting buttons on
    ///            two arcs around a big attack button (heavy - hold to charge -, bow / magic, roll, block - hold -, parry, use,
    ///            quick item, change item, the three active skills with their own icons), a small pause in the top corner and
    ///            the drawers along the top (TouchDrawers: bag, tree, sheet, map, journal, quick bar, build, summon). v1.1.0: icons only, no words; size, opacity and left/right hand come from the graphics settings.
    ///  menus     a d-pad, OK and BACK (and 1 2 3 on the skill tree, R in the bag), because every menu of the game is driven
    ///            by those keys; the menus can also be tapped directly.
    /// It is on by itself on Android / iOS. On a PC, F10 turns it on and off to try it with the mouse (the keyboard keeps
    /// working: every input is "touch OR keyboard").
    /// A press is seen by the game during exactly one frame (the frame after the touch), so a tap never opens and closes a
    /// panel in the same press.</summary>
    [DefaultExecutionOrder(-900)]                  // right after the EventSystem: a touch is played in the very frame it arrives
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
        Btn _pause, _map, _journal, _bag, _sheet, _tree, _build, _summon, _loadout;
        Btn _up, _down, _left, _right, _ok, _back, _menuCycle;
        readonly Btn[] _skill = new Btn[3], _menuSkill = new Btn[3];
        Stick _stick;

        public Vector2 Move { get { var v = _stick != null ? _stick.Value : Vector2.zero; return v.sqrMagnitude > 0.0001f ? v : _kb.Move; } }
        public bool Run => (_stick != null && _stick.Value.magnitude > 0.85f) || _kb.Run;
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
        public bool Sheathe => P(_sheathe);
        public bool Parry => P(_parry) || _kb.Parry;
        public bool Cycle => P(_cycle) || P(_menuCycle) || _kb.Cycle;
        public bool Summon => P(_summon) || _kb.Summon;

        // the inputs outside the interface (GameInput reads these)
        public bool HeavyHeld => _heavy != null && _heavy.Held;
        /// <summary>The attack button kept down: the chain goes on alone.</summary>
        public bool AttackHeld => _attack != null && _attack.HeldFor > 0.28f;
        public Vector2 StickDir => _stick != null ? _stick.Value : Vector2.zero;
        public TouchDrawers Drawers => _drawers;
        /// <summary>Uses the quick item now (from the bag drawer).</summary>
        public static void UseNow() { if (Instance != null && Instance._potion != null) Instance._potion.Fire(); }
        public bool SpecialHeld => _special != null && _special.Held;
        public bool Skills => P(_tree);
        public bool Build => P(_build);
        public bool Loadout => P(_loadout);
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

        // ================================================================ layout (v1.1.0: icons only, everything within thumb reach)
        RectTransform _root, _play, _tray, _menu, _menuSkills;
        readonly Image[] _skillIcon = new Image[3];
        readonly Image[] _skillShade = new Image[3];
        readonly string[] _skillShown = new string[3];
        Image _specialIcon;
        static Sprite _circle;
        IInputSource _previous;

        // the look, from the phone settings (size %, opacity %, left-handed)
        float _k = 1f, _alpha = 0.7f;
        bool _lefty;
        Color BtnCol => new Color(0.1f, 0.07f, 0.2f, 0.62f * _alpha);
        Color BtnEdge => new Color(1f, 0.85f, 0.55f, 0.75f * _alpha);
        Color BtnDown => new Color(1f, 0.78f, 0.35f, Mathf.Max(0.55f, 0.85f * _alpha));
        Color IconCol => new Color(1f, 0.97f, 0.9f, Mathf.Clamp01(0.45f + _alpha * 0.6f));

        void Awake()
        {
            Instance = this;
            _previous = GameInput.Source;
            GameInput.Source = this;
            UIRoot.EnsureEventSystem();

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 450;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 1f;
            gameObject.AddComponent<GraphicRaycaster>();
            _root = (RectTransform)transform;
            BuildAll();
        }

        void BuildAll()
        {
            _k = GfxSettings.TouchSize / 100f;
            _alpha = GfxSettings.TouchAlpha / 100f;
            _lefty = GfxSettings.LeftHanded;
            for (int i = 0; i < 3; i++) _skillShown[i] = null;
            BuildPlay();
            BuildMenu();
        }

        /// <summary>Rebuild the buttons after the size, opacity or hand changed in the graphics settings.</summary>
        public static void Relayout()
        {
            var t = Instance;
            if (t == null) return;
            foreach (var g in new[] { t._play, t._menu })
                if (g != null) { g.gameObject.SetActive(false); Destroy(g.gameObject); }
            t._all.Clear();
            if (t._stick != null) t._stick.Release();
            t.BuildAll();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (GameInput.Source == (IInputSource)this) GameInput.Source = _previous is TouchControls || _previous == null ? new KeyboardInput() : _previous;
        }

        RectTransform Group(RectTransform parent, string name)
        {
            var g = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            g.SetParent(parent, false);
            g.anchorMin = Vector2.zero; g.anchorMax = Vector2.one; g.offsetMin = g.offsetMax = Vector2.zero;
            return g;
        }

        // positions are written for a right-handed player from the bottom-right corner; a left-handed one gets the mirror
        Vector2 Corner(bool right) => new Vector2(right != _lefty ? 1 : 0, 0);
        Vector2 At(bool right, float x, float y) => new Vector2((right != _lefty ? -x : x) * _k, y * _k);

        void BuildPlay()
        {
            _play = Group(_root, "Play");
            // the joystick appears wherever the move thumb lands, on its own side of the screen
            var area = new GameObject("StickArea", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            area.SetParent(_play, false);
            area.anchorMin = new Vector2(_lefty ? 0.54f : 0f, 0f); area.anchorMax = new Vector2(_lefty ? 1f : 0.46f, 0.84f);
            area.offsetMin = area.offsetMax = Vector2.zero;
            area.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            _stick = area.gameObject.AddComponent<Stick>();
            _stick.Init(Dot(area, "Base", 190 * _k, new Color(0.1f, 0.07f, 0.2f, 0.4f * _alpha + 0.1f)), Dot(area, "Knob", 90 * _k, new Color(1f, 0.85f, 0.55f, 0.45f * _alpha + 0.2f)), 72f * _k);

            // the fighting thumb: attack big in the corner, everything else on two arcs around it
            var br = Corner(true);
            _attack = MakeBtn(_play, "attack", br, At(true, 150, 150), 178);
            _heavy = MakeBtn(_play, "heavy", br, At(true, 335, 100), 112);
            _roll = MakeBtn(_play, "roll", br, At(true, 300, 262), 112);
            _special = MakeBtn(_play, "magic", br, At(true, 148, 335), 104);
            _specialIcon = _special.Icon;
            _block = MakeBtn(_play, "block", br, At(true, 490, 88), 96);
            _parry = MakeBtn(_play, "parry", br, At(true, 470, 212), 86);
            _use = MakeBtn(_play, "use", br, At(true, 620, 88), 92);
            _potion = MakeBtn(_play, "potion", br, At(true, 615, 215), 88, new Color(1f, 0.55f, 0.55f));
            _cycle = MakeBtn(_play, "cycle", br, At(true, 665, 298), 56);
            _sheathe = MakeBtn(_play, "sheathe", br, At(true, 592, 402), 72);
            Vector2[] arc = { new Vector2(475, 345), new Vector2(360, 428), new Vector2(225, 470) };
            for (int i = 0; i < 3; i++)
            {
                _skill[i] = MakeBtn(_play, "one", br, At(true, arc[i].x, arc[i].y), 86);
                _skillIcon[i] = _skill[i].Icon;
                var shade = new GameObject("Cooldown", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                shade.transform.SetParent(_skill[i].transform, false);
                shade.sprite = Circle(); shade.type = Image.Type.Filled; shade.fillMethod = Image.FillMethod.Radial360; shade.fillClockwise = false;
                shade.color = new Color(0, 0, 0, 0.6f); shade.raycastTarget = false;
                var r = shade.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
                _skillShade[i] = shade;
            }

            foreach (var b in new[] { _attack, _heavy, _roll, _special, _parry }) b.Slides = true;        // the thumb can slide from one to the next

            // pause: small, in the top corner over the fighting hand
            _pause = MakeBtn(_play, "pause", new Vector2(_lefty ? 0 : 1, 1), new Vector2((_lefty ? 52 : -52) * _k, -52 * _k), 66);

            // everything else lives in the drawers along the top (TouchDrawers)
            _tray = Group(_play, "Drawers"); _drawers = _tray.gameObject.AddComponent<TouchDrawers>(); _drawers.Build(_tray, _k, (parent, icon, anchor, pos, size) => MakeBtn(parent, icon, anchor, pos, size / _k));
            _bag = _drawers.Button("bag"); _map = _drawers.Button("map"); _journal = _drawers.Button("journal"); _sheet = _drawers.Button("sheet"); _tree = _drawers.Button("tree"); _loadout = _drawers.Button("loadout"); _build = _drawers.Button("build"); _summon = _drawers.Button("summon");
            foreach (var (id, _) in TouchDrawers.All) { string which = id; _drawers.Button(id).Gate = () => _drawers.Tapped(which); }
        }

        Btn _sheathe;
        void BuildMenu()
        {
            _menu = Group(_root, "MenuPad");
            // the d-pad under the move thumb, OK / back under the other one
            var bl = Corner(false); var br = Corner(true);
            _up = MakeBtn(_menu, "up", bl, At(false, 180, 272), 96);
            _down = MakeBtn(_menu, "down", bl, At(false, 180, 88), 96);
            _left = MakeBtn(_menu, "left", bl, At(false, 88, 180), 96);
            _right = MakeBtn(_menu, "right", bl, At(false, 272, 180), 96);
            _ok = MakeBtn(_menu, "ok", br, At(true, 150, 150), 145, new Color(0.7f, 1f, 0.7f));
            _back = MakeBtn(_menu, "back", br, At(true, 330, 100), 104, new Color(1f, 0.75f, 0.7f));
            _menuCycle = MakeBtn(_menu, "cycle", br, At(true, 320, 245), 80);
            _menuSkills = Group(_menu, "TreeKeys");
            string[] pips = { "one", "two", "three" };
            for (int i = 0; i < 3; i++) _menuSkill[i] = MakeBtn(_menuSkills, pips[i], br, At(true, 400 - i * 120, 360), 84);
        }

        // ================================================================ every frame
        float _nextLabels;

        /// <summary>The button that would finish a combo glows while there is time for it.</summary>
        void Hints(PlayerController p) { _heavy.Glow = p.HeavyReady ? new Color(1f, 0.55f, 0.2f, 1f) : Color.clear; _attack.Glow = p.LightReady ? new Color(0.5f, 0.9f, 1f, 1f) : Color.clear; }

        static int _ran = -1; TouchDrawers _drawers;
        void Update()
        {
            _ran = Time.frameCount; var p = PlayerController.Current;
            bool inGame = p != null && LevelInfo.Current != null && !GameManager.Ended && !p.health.IsDead;
            bool menu = !inGame || WorldUI.PanelOpen || UIRoot.DialogOpen || GameManager.Paused;
            bool playing = inGame && !menu && !GameManager.InputBlocked;
            Show(_play, playing);
            Show(_menu, menu && !GameManager.Transitioning && !TitleScreen.TapOnly);      // on the title you tap the words themselves
            Show(_menuSkills, WorldUI.SkillsOpen);
            if (!playing) { if (_stick != null) _stick.Release(); }

            if (playing) Hints(p);

            if (playing && Time.unscaledTime >= _nextLabels)
            {
                _nextLabels = Time.unscaledTime + 0.4f;
                var s = GameManager.State;
                if (s != null)
                {
                    _special.gameObject.SetActive(s.Class.GoodBow || s.Class.HasBook);
                    _specialIcon.sprite = s.Class.HasBook && Spellbook.Current(s).key != "s_arco" ? SkillIcons.For(Spellbook.Current(s).skill) : TouchIcons.Get("bow"); _specialIcon.preserveAspect = true;
                    for (int i = 0; i < 3; i++)
                    {
                        var d = i < s.abilitySlots.Count ? SkillDB.Get(s.abilitySlots[i]) : null;
                        bool on = d != null && d.kind == SkillKind.Active && s.SkillRank(d.id) > 0;
                        _skill[i].gameObject.SetActive(on);
                        if (on && _skillShown[i] != d.id)
                        {
                            _skillShown[i] = d.id;
                            var sp = SkillIcons.For(d);
                            _skillIcon[i].sprite = sp != null ? sp : TouchIcons.Get(i == 0 ? "one" : i == 1 ? "two" : "three");
                            _skillIcon[i].color = sp != null ? new Color(1, 1, 1, IconCol.a) : IconCol;
                            _skillIcon[i].preserveAspect = true;
                        }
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

        // ---- a short buzz under the thumb (Opciones > Gráficos > Vibración)
        public static bool Buzz { get => PlayerPrefs.GetInt("eryndor_buzz", 1) == 1; set => PlayerPrefs.SetInt("eryndor_buzz", value ? 1 : 0); }
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _motor; static bool _noMotor;
#endif
        public static void Vibrate(int ms)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Buzz || _noMotor || Instance == null) return;
            try
            {
                if (_motor == null) using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using (var act = up.GetStatic<AndroidJavaObject>("currentActivity")) _motor = act.Call<AndroidJavaObject>("getSystemService", "vibrator");
                using (var v = new AndroidJavaClass("android.os.VibrationEffect")) using (var e = v.CallStatic<AndroidJavaObject>("createOneShot", (long)ms, 90)) _motor.Call("vibrate", e);
            }
            catch (Exception) { _noMotor = true; }
            if (ms < 0) Handheld.Vibrate();                 // never runs: it makes Unity ask for the permission
#endif
        }

        /// <summary>Taps become visible to the game for exactly one frame: the one after the touch.</summary>
        void LateUpdate() { foreach (var b in _all) b.Promote(); }

        static void Show(RectTransform g, bool on) { if (g != null && g.gameObject.activeSelf != on) g.gameObject.SetActive(on); }

        // ================================================================ widgets
        readonly List<Btn> _all = new List<Btn>();

        /// <summary>A round button with one icon (no words). Size in reference pixels, scaled by the button-size setting.</summary>
        Btn MakeBtn(RectTransform parent, string icon, Vector2 anchor, Vector2 pos, float size, Color? tint = null)
        {
            size *= _k;
            var go = new GameObject("Btn_" + icon, typeof(RectTransform), typeof(Image));
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor; r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos; r.sizeDelta = new Vector2(size, size);
            var img = go.GetComponent<Image>();
            img.sprite = Circle(); img.color = BtnCol;
            var edge = new GameObject("Edge", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            edge.transform.SetParent(r, false);
            var er = edge.rectTransform; er.anchorMin = Vector2.zero; er.anchorMax = Vector2.one; er.offsetMin = er.offsetMax = Vector2.zero;
            edge.sprite = Ring(); edge.color = BtnEdge; edge.raycastTarget = false;
            var ic = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            ic.transform.SetParent(r, false);
            var ir = ic.rectTransform; ir.anchorMin = new Vector2(0.2f, 0.2f); ir.anchorMax = new Vector2(0.8f, 0.8f); ir.offsetMin = ir.offsetMax = Vector2.zero;
            ic.sprite = TouchIcons.Get(icon); ic.raycastTarget = false; ic.preserveAspect = true;
            var c = IconCol; if (tint.HasValue) c = new Color(tint.Value.r, tint.Value.g, tint.Value.b, c.a);
            ic.color = c;
            var b = go.AddComponent<Btn>();
            b.Init(img, ic, BtnCol, BtnDown);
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
                    if (ring) a *= Mathf.Clamp01(d - (n / 2f - 3f));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>One button: held while a finger is on it; a press is reported once.</summary>
        public class Btn : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
        {
            Image _img; Color _up, _downCol;
            public Image Icon { get; private set; }
            bool _pending; int _activeFrame = -1;
            public bool Held { get; private set; }
            public bool Pressed => Time.frameCount == _activeFrame;
            /// <summary>Seconds the finger has been on it.</summary>
            public float HeldFor => Held ? Time.unscaledTime - _since : 0f;
            float _since, _pop; public bool Slides; public Color Glow; Image _edge; Color _edgeCol; static readonly HashSet<int> _sliding = new HashSet<int>();
            /// <summary>Pressed by the game itself.</summary>
            public void Fire() { if (_ran < Time.frameCount) _activeFrame = Time.frameCount; else _pending = true; }
            public void Bounce() => _pop = 1f;

            /// <summary>Asked on a tap: false = the tap does something else (it pulls the drawer) and the game does not see it.</summary>
            public Func<bool> Gate;
            void Press() { Held = true; _since = Time.unscaledTime; if (Gate == null || Gate()) Fire(); _img.color = _downCol; _pop = 1f; if (Slides) Vibrate(9); }
            void LetGo() { Held = false; _img.color = _up; }
            /// <summary>Springs back after a press; glows when its key would finish a combo.</summary>
            void Update()
            {
                _pop = Mathf.MoveTowards(_pop, 0f, Time.unscaledDeltaTime / 0.18f); float s = (Held ? 0.93f : 1f) + Mathf.Sin(_pop * Mathf.PI) * 0.1f; transform.localScale = new Vector3(s, s, 1f);
                if (_edge == null) { _edge = transform.Find("Edge")?.GetComponent<Image>(); if (_edge) _edgeCol = _edge.color; }
                if (_edge) _edge.color = Glow.a > 0f ? Color.Lerp(_edgeCol, Glow, 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 18f)) : _edgeCol;
            }
            /// <summary>The thumb came sliding from another fighting button: it counts as a press.</summary>
            public void OnPointerEnter(PointerEventData e) { if (Slides && !Held && _sliding.Contains(e.pointerId)) Press(); }

            public void Init(Image img, Image icon, Color up, Color down) { _img = img; Icon = icon; _up = up; _downCol = down; }

            public void OnPointerDown(PointerEventData e) { if (Slides) _sliding.Add(e.pointerId); Press(); }
            public void OnPointerUp(PointerEventData e) { _sliding.Remove(e.pointerId); LetGo(); }
            public void OnPointerExit(PointerEventData e) { if (Slides || e.eligibleForClick) LetGo(); }
            void OnDisable() { Held = false; _pending = false; if (_img) _img.color = _up; transform.localScale = Vector3.one; }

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
            float Radius = 85f;
            Image _base, _knob;
            RectTransform _area;
            Vector2 _origin;
            int _pointer = int.MinValue;
            public Vector2 Value { get; private set; }

            public void Init(Image b, Image k, float radius) { _base = b; _knob = k; Radius = radius; _area = (RectTransform)transform; }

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
                Vector2 at = Local(e), d = at - _origin;
                if (d.magnitude > Radius) { _origin = at - d.normalized * Radius; d = at - _origin; _base.rectTransform.anchoredPosition = _origin; }      // the base follows the thumb: turning round is immediate
                _knob.rectTransform.anchoredPosition = _origin + d;
                float m = d.magnitude / Radius; const float Dead = 0.12f; Value = m < Dead ? Vector2.zero : d.normalized * Mathf.Min(1f, Mathf.Lerp(0.35f, 1f, (m - Dead) / (0.8f - Dead)));     // soon at full pace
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
