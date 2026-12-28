using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>The ERYNDOR title screen (2026-12-26): the hero before the eclipse. The picture was cut into pieces by
    /// Tools/portada/cortar.py (Resources/Titulo): the stones, the words and the lights are their own images, and the cape, the fire of
    /// the eclipse, clouds, waterfall, banner and grass move inside the picture (TitleLife.shader). It covers the whole window at any
    /// shape. Hover / W-S choose an option, click / Enter runs it.</summary>
    public class TitleScreen : MonoBehaviour
    {
        public const int Count = 6;
        public static readonly string[] Names = { "Continuar", "Nueva Partida", "Cooperativo", "Opciones", "Créditos", "Salir" };
        public const float ImgW = 1672, ImgH = 941;
        // where things are in the picture, in its own pixels from the top-left
        static readonly float[] RowY = { 459, 531, 592, 650, 708, 766 }, WordY = { 436, 508, 570, 628, 684, 743 };
        const float WordX = 252, WordXOn = 232;

        Action[] _actions;
        bool[] _enabled;
        readonly Button[] _buttons = new Button[Count];
        readonly Image[] _word = new Image[Count];
        readonly float[] _on = new float[Count];
        readonly Image[] _gem = new Image[Count];
        int _index = -1;
        float _t, _openedAt, _curY, _freeAt;
        RectTransform _root, _scene, _frame, _sheen;
        Image _fade, _halo, _windows, _crystals, _frameArt;
        Material _life;
        Text _save;

        class Stone { public RectTransform rt; public Vector2 home; public float phase, amp; }
        readonly List<Stone> _stones = new List<Stone>();
        class Ember { public RectTransform rt; public Image im; public Vector2 pos, vel; public float life, age; }
        readonly List<Ember> _embers = new List<Ember>();
        readonly List<(Image im, float phase, float speed)> _stars = new List<(Image, float, float)>();

        static readonly Color Ink = new Color(0.79f, 0.74f, 0.79f), Lit = new Color32(0xff, 0xd2, 0x7a, 0xff);

        /// <summary>Set while a dialog (options, credits, exit) is on top: the title ignores input.</summary>
        public Func<bool> blocked;

        static TitleScreen _current;
        /// <summary>The title is up with no dialog over it: on a phone its words are the buttons, the d-pad would cover them.</summary>
        public static bool TapOnly => _current && !(_current.blocked != null && _current.blocked());

        public int Index => _index;
        public bool IsEnabled(int i) => _enabled[i];

        /// <summary>Turns an option on or off (Continuar appears when a save arrives from the cloud).</summary>
        public void SetEnabled(int i, bool on)
        {
            if (i < 0 || i >= Count) return;
            if (i == 0) SaveLine();
            if (_enabled[i] == on) return;
            _enabled[i] = on;
            _buttons[i].interactable = on;
            if (!on && _index == i) Move(1);
        }

        // ---------------------------------------------------------------- the art
        static readonly Dictionary<string, Sprite> _art = new Dictionary<string, Sprite>();

        /// <summary>A layer. They are stored as raw PNG bytes so no import setting can blur or resize them.</summary>
        static Sprite Art(string name, bool map = false)
        {
            if (_art.TryGetValue(name, out var s) && s) return s;
            var ta = Resources.Load<TextAsset>("Titulo/" + name);
            if (!ta) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, map) { name = name };
            tex.LoadImage(ta.bytes, true); tex.filterMode = FilterMode.Bilinear; tex.wrapMode = TextureWrapMode.Clamp;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 1, 0, SpriteMeshType.FullRect);
            Resources.UnloadAsset(ta);
            return _art[name] = s;
        }

        static Image Pic(Transform parent, string name, Sprite s, float x, float y)
        {
            var im = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            im.transform.SetParent(parent, false); im.sprite = s; im.raycastTarget = false;
            var r = im.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = s ? s.rect.size : Vector2.zero;
            return im;
        }

        static readonly Vector2[] Stair = { new Vector2(1173, 396), new Vector2(1115, 422), new Vector2(1047, 474), new Vector2(1106, 528), new Vector2(1014, 564), new Vector2(1078, 619), new Vector2(978, 650), new Vector2(1015, 693) };

        void BuildScene()
        {
            var back = new GameObject("Night", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            back.transform.SetParent(_root, false); UIRoot.Stretch(back.rectTransform); back.sprite = Art("fondo"); back.color = new Color(0.2f, 0.18f, 0.24f);      // only seen at the sides of an extremely wide window
            back.raycastTarget = false;
            _scene = UIRoot.Rect(_root, "Scene", new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(ImgW, ImgH));
            var pic = Pic(_scene, "Art", Art("fondo"), 0, 0);
            var sh = Resources.Load<Shader>("TitleLife"); var a = Art("mover1", true); var b = Art("mover2", true);
            if (sh && sh.isSupported && a && b)
            {
                _life = new Material(sh) { hideFlags = HideFlags.DontSave };
                _life.SetTexture("_MoveA", a.texture); _life.SetTexture("_MoveB", b.texture); pic.material = _life;
            }
            _halo = Pic(_scene, "Halo", Art("halo"), 1066, 22);
            _windows = Pic(_scene, "Windows", Art("ventanas"), 1150, 440);
            _crystals = Pic(_scene, "Crystals", Art("cristales"), 60, 0);
            var letters = Pic(_scene, "Letters", Art("letras"), 148, 108); letters.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var sheen = Pic(letters.transform, "Sheen", null, 0, 0); sheen.color = new Color(1f, 0.97f, 0.85f, 0.55f);
            _sheen = sheen.rectTransform; _sheen.pivot = new Vector2(0.5f, 0.5f); _sheen.sizeDelta = new Vector2(42, 420); _sheen.localRotation = Quaternion.Euler(0, 0, -24);
            for (int i = 0; i < Stair.Length; i++)
            {
                var im = Pic(_scene, "Stone", Art("piedra" + i), Stair[i].x, Stair[i].y);
                _stones.Add(new Stone { rt = im.rectTransform, home = im.rectTransform.anchoredPosition, phase = i * 0.9f, amp = 4.5f });
            }
            var rng = new System.Random(12);
            for (int i = 0; i < 24; i++)
            {
                var st = Pic(_scene, "Star", null, rng.Next(400, 1660), rng.Next(6, 100)); st.rectTransform.sizeDelta = Vector2.one * 3;
                _stars.Add((st, (float)rng.NextDouble() * 6.28f, 0.8f + (float)rng.NextDouble() * 2f));
            }
            var air = UIRoot.Rect(_scene, "Embers", new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(ImgW, ImgH));
            for (int i = 0; i < 46; i++)
            {
                var im = Pic(air, "Ember", null, 0, 0); im.rectTransform.sizeDelta = Vector2.one * (i % 4 == 0 ? 6 : 3);
                var e = new Ember { rt = im.rectTransform, im = im }; Light(e); e.age = UnityEngine.Random.value * e.life; e.pos += e.vel * e.age; _embers.Add(e);
            }
        }

        void OnDestroy() { if (_life) Destroy(_life); }

        static void Light(Ember e)
        {
            e.age = 0; e.life = UnityEngine.Random.Range(5f, 11f);
            e.pos = new Vector2(UnityEngine.Random.Range(760f, 1672f), -UnityEngine.Random.Range(480f, 960f));
            e.vel = new Vector2(UnityEngine.Random.Range(-70f, -20f), UnityEngine.Random.Range(14f, 52f));
        }

        // ---------------------------------------------------------------- the words
        void BuildMenu()
        {
            _frameArt = Pic(_scene, "Frame", Art("marco"), 150, 0); _frame = _frameArt.rectTransform;
            for (int i = 0; i < Count; i++)
            {
                float top = i == 0 ? 420 : (RowY[i - 1] + RowY[i]) / 2, end = i == Count - 1 ? 798 : (RowY[i] + RowY[i + 1]) / 2;
                var rt = UIRoot.Rect(_scene, "Option_" + Names[i].Replace(" ", ""), new Vector2(0, 1), new Vector2(0, 1), new Vector2(170, -top), new Vector2(420, end - top));
                var hit = rt.gameObject.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0);      // invisible, but it catches the mouse
                var b = rt.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.targetGraphic = hit; b.interactable = _enabled[i];
                int k = i;
                b.onClick.AddListener(() => { Select(k, false); if (_index == k) Confirm(); });
                var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                enter.callback.AddListener(_ => { if (!Blocked()) Select(k, true); });
                rt.gameObject.AddComponent<EventTrigger>().triggers.Add(enter);
                _buttons[i] = b;
                _gem[i] = Pic(rt, "Gem", Art("rombo"), 196 - 170, RowY[i] - 19 - top);
                _word[i] = Pic(rt, "Word", Art("palabra" + i), WordX - 170, WordY[i] - top);
            }
            _save = UIRoot.Label(_scene, "", new Vector2(0, 1), new Vector2(612, -RowY[0]), TextAnchor.MiddleLeft, Lit);
            _save.rectTransform.pivot = new Vector2(0, 0.5f); _save.transform.localScale = Vector3.one * 3f;
            SaveLine();
        }

        /// <summary>Who is waiting behind "Continuar".</summary>
        void SaveLine()
        {
            if (!_save) return;
            var s = GameManager.CanContinue ? SaveSystem.Peek(SaveSystem.LastSlot) : null;
            var k = s != null ? KnightClass.Get(s.Look) : null;
            _save.text = s == null ? "" : UIRoot.Pretty($"{(string.IsNullOrWhiteSpace(s.heroName) ? k != null ? k.name : "Héroe" : s.heroName.Trim())} · Nv {s.level}");
        }

        /// <summary>Builds the screen. actions: Continuar, Nueva Partida, Cooperativo, Opciones, Créditos, Salir.</summary>
        public static TitleScreen Create(Transform parent, Action[] actions, bool canContinue)
        {
            var go = new GameObject("TitleScreen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 5;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(ImgW, ImgH);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var t = go.AddComponent<TitleScreen>();
            t._root = (RectTransform)go.transform; _current = t;
            t._actions = actions;
            t._enabled = new[] { canContinue, true, true, true, true, true };
            t.BuildScene();
            t.BuildMenu();
            t._fade = new GameObject("Fade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            t._fade.transform.SetParent(go.transform, false); UIRoot.Stretch(t._fade.rectTransform); t._fade.color = Color.black; t._fade.raycastTarget = false;
            t.Select(canContinue ? 0 : 1, false);
            t._curY = RowY[t._index];
            t._openedAt = Time.unscaledTime;
            t.Animate(0);
            return t;
        }

        // ---------------------------------------------------------------- choosing
        /// <summary>True while a dialog is open and for a moment after it closes, so the key that closed it
        /// does not also trigger the highlighted option.</summary>
        bool Blocked()
        {
            if (blocked != null && blocked()) { _freeAt = Time.unscaledTime + 0.2f; return true; }
            return Time.unscaledTime < _freeAt || Time.unscaledTime - _openedAt < 0.2f;
        }

        public void Select(int i, bool sound)
        {
            if (i < 0 || i >= Count || !_enabled[i]) return;
            if (i != _index && sound) Sfx.Play("select", 0.55f);
            _index = i;
        }

        public void Confirm()
        {
            if (Blocked() || _index < 0 || !_enabled[_index]) return;
            Sfx.Play("confirm", 0.7f);
            _actions[_index]?.Invoke();
        }

        void Move(int dir)
        {
            int i = _index;
            for (int n = 0; n < Count; n++) { i = (i + dir + Count) % Count; if (_enabled[i]) break; }
            Select(i, true);
        }

        // ---------------------------------------------------------------- every frame
        void Update()
        {
            Animate(Mathf.Min(Time.unscaledDeltaTime, 0.1f));
            if (Blocked()) return;
            if (GameInput.Up) Move(-1);
            else if (GameInput.Down) Move(1);
            else if (GameInput.Confirm) Confirm();
        }

        void Animate(float dt)
        {
            _t += dt;
            // the picture covers the window at any shape. A narrow window loses the right side, never the title or the menu;
            // a very wide one loses a little sky and ground
            Vector2 win = _root.rect.size; float k0 = Mathf.Min(Cover(win), win.y / 700f);      // from the logo to "Salir" there are 700 px: those always show
            _scene.localScale = new Vector3(k0, k0, 1);
            float ox = Mathf.Min((ImgW * k0 - win.x) / 2, 66f * k0), oy = (ImgH * k0 - win.y) * 0.39f; _scene.anchoredPosition = new Vector2(-ox, oy);
            if (_life) _life.SetFloat("_T", _t);
            foreach (var s in _stones) s.rt.anchoredPosition = s.home + new Vector2(0, Mathf.Sin(_t * 0.9f + s.phase) * s.amp);
            _halo.color = new Color(1, 1, 1, 0.35f + 0.25f * Mathf.Sin(_t * 1.3f));
            _windows.color = new Color(1, 1, 1, 0.15f + 0.6f * Mathf.PerlinNoise(_t * 1.6f, 0));
            _crystals.color = new Color(1, 1, 1, 0.35f + 0.35f * Mathf.Sin(_t * 1.8f));
            foreach (var s in _stars) s.im.color = new Color(1f, 0.72f, 0.6f, 0.9f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(_t * s.speed + s.phase), 3f));
            foreach (var e in _embers)
            {
                e.age += dt; if (e.age > e.life) Light(e);
                e.pos += new Vector2(e.vel.x, e.vel.y + Mathf.Sin(_t * 2f + e.life * 9f) * 14f) * dt;
                e.rt.anchoredPosition = e.pos; float k = Mathf.Sin(e.age / e.life * Mathf.PI);
                e.im.color = new Color(1f, 0.55f + 0.3f * k, 0.28f, k * 0.9f);
            }
            // the words
            _curY = Mathf.Lerp(_curY, RowY[_index], 1f - Mathf.Exp(-20f * dt));
            _frame.anchoredPosition = new Vector2(150, -(_curY - 57)); _frameArt.color = new Color(1, 1, 1, 0.9f + 0.1f * Mathf.Sin(_t * 4f));
            for (int i = 0; i < Count; i++)
            {
                _on[i] = Mathf.MoveTowards(_on[i], i == _index ? 1f : 0f, dt * 8f);
                var c = Color.Lerp(Ink, Color.white, _on[i]); c.a = _enabled[i] ? 1f : 0.32f; _word[i].color = c;
                _gem[i].color = new Color(1, 1, 1, (1f - _on[i]) * c.a);
                var r = _word[i].rectTransform; r.anchoredPosition = new Vector2(Mathf.Lerp(WordX, WordXOn, _on[i]) - 170, r.anchoredPosition.y);
            }
            _sheen.anchoredPosition = new Vector2(-120 + Mathf.Repeat(_t, 7f) * 620f, -96);
            float f = Mathf.Clamp01(1f - (_t - 0.05f) / 0.9f); _fade.color = new Color(0, 0, 0, f * f); if (f <= 0 && _fade.enabled) _fade.enabled = false;
        }

        /// <summary>How much the picture grows so that no edge of the window is left bare.</summary>
        public static float Cover(Vector2 win) => Mathf.Max(win.x / ImgW, win.y / ImgH);
    }
}
