using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>Main menu scene: the ERYNDOR title illustration with its five printed options made interactive
    /// (TitleScreen), plus the dialogs they open: class select (new game), options, credits and the exit confirmation.</summary>
    public class MainMenu : MonoBehaviour
    {
        GameObject _controls, _options, _credits, _exit, _slots, _overwrite;
        AccountPanel _account;
        CoopPanel _coop;
        Text _accountBadge;
        ClassSelect _classes;
        TitleScreen _title;
        MenuList _optMenu, _slotMenu, _overwriteMenu;
        Text _slotTitle, _overwriteWhat;
        int _resIndex, _pendingSlot;
        bool _slotsForNewGame;
        Resolution[] _resolutions;

        static readonly Color Soft = new Color32(0xa9, 0xa3, 0xb8, 0xff), Accent = new Color32(0xd9, 0xa8, 0xff, 0xff),
                              Gold = new Color32(0xff, 0xc8, 0x5a, 0xff);

        void Start()
        {
            GameManager.Ensure(); if (DeviceCheck.Needed) DeviceCheck.Begin();
            if (!BuildCheck.On) Account.Init();                                             // restores the saved session and syncs the cloud saves
            UIRoot.EnsureEventSystem();                                 // the mouse works on the title from the first frame
            UIRoot.HideAll();
            Sfx.Music(true);
            bool cont = GameManager.CanContinue;
            _title = TitleScreen.Create(transform,
                new Action[] { ContinueGame, Play, OpenCoop, ShowOptions, ShowCredits, AskQuit }, cont);
            _title.blocked = () => (MenuList.Overlay != null && MenuList.Overlay.activeInHierarchy);

            var root = UIRoot.CreateCanvas(transform, 20);            // dialogs on the game's 320x180 pixel canvas
            _options = BuildOptions(root);
            _controls = BuildControls(root);                            // after the options so it draws on top of them
            _credits = BuildCredits(root);
            _exit = BuildExit(root);
            _slots = BuildSlots(root);
            _overwrite = BuildOverwrite(root);
            _classes = ClassSelect.Create(root);
            _classes.onChosenNamed = (id, name) => { _classes.enabled = false; GameManager.NewGame(id, name); };
            _classes.onBack = () => { Close(_classes.gameObject); OpenSlots(true); };
            UpdateNotice.Create(root);                                  // version tag + "new version" notice and auto-update
            _account = AccountPanel.Create(root);
            _coop = CoopPanel.Create(root);
            _coop.onPlay = () => { if (GameManager.CanContinue) ContinueGame(); else Play(); };   // your world opens with your game
            _accountBadge = BuildAccountBadge(root);
            Account.Changed += OnAccountChanged;
            OnAccountChanged();
        }

        void OnDestroy() { Account.Changed -= OnAccountChanged; }

        // ---------------------------------------------------------------- account (2026-12-04)
        Text BuildAccountBadge(RectTransform root)
        {
            var rt = UIRoot.Rect(root, "AccountBadge", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-4, -4), new Vector2(150, 12));
            rt.pivot = new Vector2(1, 1);                                 // top right: the logo has the other corner
            var hit = rt.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0.35f);
            var t = UIRoot.Label(rt, "", new Vector2(0, 0.5f), new Vector2(4, -1), TextAnchor.MiddleLeft, Soft);
            var b = rt.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.targetGraphic = hit;
            b.onClick.AddListener(() => { if (MenuList.Overlay == null || !MenuList.Overlay.activeInHierarchy) { Sfx.Play("confirm", 0.6f); _account.Open(); } });
            return t;
        }

        void OnAccountChanged()
        {
            if (_accountBadge == null) return;
            _accountBadge.text = Account.SignedIn ? $"● {Account.DisplayName}" + (Account.Busy ? "  (sincronizando…)" : "") : "Iniciar sesión";
            _accountBadge.color = Account.SignedIn ? (Color)new Color32(0x8b, 0xe0, 0x8f, 0xff) : Gold;
            var bg = _accountBadge.transform.parent.GetComponent<RectTransform>();
            bg.sizeDelta = new Vector2(_accountBadge.preferredWidth + 10, 12);
            _title.SetEnabled(0, GameManager.CanContinue);              // a save may have just arrived from the cloud
            if (_slots != null && _slots.activeSelf) FillCards();
        }

        void OpenCoop()
        {
            if (!Account.SignedIn)
            {
                _account.onSignedIn = () => _coop.Open();
                _account.Open("Inicia sesión para jugar en cooperativo");
                return;
            }
            _coop.Open();
        }

        void Open(GameObject panel) { panel.transform.SetAsLastSibling(); MenuList.Overlay = panel; panel.SetActive(true); }
        void Close(GameObject panel) { panel.SetActive(false); if (MenuList.Overlay == panel) MenuList.Overlay = null; }

        // ---------------------------------------------------------------- actions
        void Play() => OpenSlots(true);              // new game: pick a slot (an empty one, or confirm overwriting), then the knight

        void ContinueGame() => OpenSlots(false);     // continue: pick which saved game to load

        // ---------------------------------------------------------------- save slots
        // ---------------------------------------------------------------- save slots as cards (2026-11-30 redesign)
        // Each slot is a card: the hero's portrait, name, class, level, day and coins; an empty slot says so. The cards
        // sit inside the items of a plain MenuList, so W/S, Enter and the mouse work as in every other menu.
        const float CardW = 236, CardH = 32;
        readonly List<(Image border, Image portrait, Text name, Text info, Text num)> _cards = new List<(Image, Image, Text, Text, Text)>();

        GameObject BuildSlots(RectTransform root)
        {
            var dim = Dialog(root, "SaveSlots", new Vector2(CardW + 22, 40 + SaveSystem.Slots * (CardH + 4) + 18), "Partidas guardadas");
            var box = dim.Find("Box");
            _slotTitle = box.Find("Text").GetComponent<Text>();
            int n = SaveSystem.Slots + 1;
            var labels = new string[n];
            var actions = new Action[n];
            for (int i = 0; i < SaveSystem.Slots; i++) { int k = i; labels[i] = ""; actions[i] = () => PickSlot(k); }
            labels[SaveSystem.Slots] = "Volver"; actions[SaveSystem.Slots] = () => Close(dim.gameObject);
            _slotMenu = MenuList.Create(box, labels, actions, new Vector2(0, -10), Soft, Gold, CardH + 4, CardW);
            _slotMenu.plain = true;
            // the last item ("Volver") is a normal line, a little shorter
            var back = _slotMenu.Item(SaveSystem.Slots).rectTransform;
            back.sizeDelta = new Vector2(CardW, 14);
            for (int i = 0; i < SaveSystem.Slots; i++)
            {
                var item = _slotMenu.Item(i).rectTransform;
                var card = UIRoot.Rect(item, "Card", new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
                card.offsetMin = new Vector2(0, 4); card.offsetMax = Vector2.zero;
                var border = card.gameObject.AddComponent<Image>(); border.raycastTarget = false;
                var inner = UIRoot.Rect(card, "In", new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
                inner.offsetMin = new Vector2(1, 1); inner.offsetMax = new Vector2(-1, -1);
                var bg = inner.gameObject.AddComponent<Image>(); bg.color = new Color32(0x14, 0x0e, 0x22, 0xff); bg.raycastTarget = false;
                // portrait window
                var win = UIRoot.Rect(inner, "Portrait", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(3, 0), new Vector2(26, 26));
                win.pivot = new Vector2(0, 0.5f);
                var wbg = win.gameObject.AddComponent<Image>(); wbg.color = new Color32(0x22, 0x18, 0x36, 0xff); wbg.raycastTarget = false;
                win.gameObject.AddComponent<RectMask2D>();
                var portrait = UIRoot.Img(win, null, false);
                var name = UIRoot.Label(inner, "", new Vector2(0, 1), new Vector2(34, -3), TextAnchor.UpperLeft, UIRoot.Cream);
                var info = UIRoot.Label(inner, "", new Vector2(0, 0), new Vector2(34, 3), TextAnchor.LowerLeft, Soft);
                name.rectTransform.sizeDelta = new Vector2(CardW - 60, 12); info.rectTransform.sizeDelta = new Vector2(CardW - 40, 12);
                var num = UIRoot.Label(inner, (i + 1).ToString(), new Vector2(1, 0.5f), new Vector2(-6, 5), TextAnchor.MiddleRight, Soft);
                _cards.Add((border, portrait, name, info, num));
            }
            _slotMenu.Changed = SelectCard;
            _slotMenu.gameObject.AddComponent<MenuListOwner>().owner = dim.gameObject;
            dim.gameObject.AddComponent<EscCloses>().onClose = () => Close(dim.gameObject);
            return dim.gameObject;
        }

        void FillCards()
        {
            var a = GameAssets.I;
            for (int i = 0; i < _cards.Count; i++)
            {
                var c = _cards[i];
                var s = SaveSystem.Peek(i);
                if (s == null)
                {
                    c.name.text = UIRoot.Pretty("Ranura vacía");
                    c.name.color = Soft;
                    c.info.text = UIRoot.Pretty(_slotsForNewGame ? "Empieza aquí una nueva aventura" : "Sin partida guardada");
                    c.portrait.color = Color.clear;
                    continue;
                }
                var k = KnightClass.Get(s.Look);
                string cls = k != null ? k.name : "Héroe";
                c.name.text = UIRoot.Pretty(string.IsNullOrWhiteSpace(s.heroName) ? cls : s.heroName.Trim());
                c.name.color = UIRoot.Cream;
                c.info.text = UIRoot.Pretty($"{cls} · Nv {s.level} · Día {s.day} · {s.coins} monedas");
                var frames = a ? a.ClassIdle(s.Look) : null;
                c.portrait.color = Color.white;
                if (frames != null && frames.Length > 0) UIRoot.ShowCharacter(c.portrait, frames[0], new Vector2(0, -12));
                else c.portrait.color = Color.clear;
            }
        }

        void SelectCard(int index)
        {
            for (int i = 0; i < _cards.Count; i++)
                _cards[i].border.color = i == index ? (Color)Gold : new Color(1f, 1f, 1f, 0.14f);
        }

        void OpenSlots(bool forNewGame)
        {
            _slotsForNewGame = forNewGame;
            _slotTitle.text = UIRoot.Pretty(forNewGame ? "Nueva partida: elige una ranura" : "Continuar: elige una partida");
            FillCards();
            Open(_slots);
            int first = 0;                            // start on the last game played, or on the first useful slot
            if (!forNewGame && SaveSystem.HasSlot(SaveSystem.LastSlot)) first = SaveSystem.LastSlot;
            else for (int i = 0; i < SaveSystem.Slots; i++) if (forNewGame ? !SaveSystem.HasSlot(i) : SaveSystem.HasSlot(i)) { first = i; break; }
            _slotMenu.Select(first);
        }

        void PickSlot(int slot)
        {
            if (!_slotsForNewGame)
            {
                if (!SaveSystem.HasSlot(slot)) { Sfx.Play("error", 0.6f); return; }      // nothing to load there
                Close(_slots);
                SaveSystem.UseSlot(slot);
                GameManager.Continue();
                return;
            }
            if (SaveSystem.HasSlot(slot))
            {
                _pendingSlot = slot;
                _overwriteWhat.text = SaveSystem.Describe(slot);
                Open(_overwrite);
                _overwriteMenu.Select(1);              // "No" by default: overwriting is never one key press away
                return;
            }
            StartNewIn(slot);
        }

        void StartNewIn(int slot)
        {
            Close(_overwrite); Close(_slots);
            SaveSystem.UseSlot(slot);                 // the new game saves here from its first autosave on
            Open(_classes.gameObject); _classes.enabled = true; _classes.Select(0);
        }

        GameObject BuildOverwrite(RectTransform root)
        {
            var dim = Dialog(root, "OverwriteConfirm", new Vector2(250, 92), "¿Sobrescribir esta partida?");
            var box = dim.Find("Box");
            _overwriteWhat = UIRoot.Label(box, "", new Vector2(0.5f, 1), new Vector2(0, -22), TextAnchor.UpperCenter, UIRoot.Cream);
            UIRoot.Label(box, "Se perderá al empezar la nueva.", new Vector2(0.5f, 1), new Vector2(0, -34), TextAnchor.UpperCenter, Soft);
            _overwriteMenu = MenuList.Create(box, new[] { "Sí, empezar de nuevo", "No" },
                new Action[] { () => StartNewIn(_pendingSlot), BackToSlots }, new Vector2(0, -30), Soft, Gold);
            _overwriteMenu.gameObject.AddComponent<MenuListOwner>().owner = dim.gameObject;
            dim.gameObject.AddComponent<EscCloses>().onClose = BackToSlots;
            return dim.gameObject;
        }

        void BackToSlots() { Close(_overwrite); MenuList.Overlay = _slots; _slots.transform.SetAsLastSibling(); }

        void ShowOptions() { Open(_options); _optMenu.Select(0); }

        void ShowCredits() => Open(_credits);

        void AskQuit() => Open(_exit);

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------------------------------------------------------------- dialogs
        RectTransform Dialog(RectTransform root, string name, Vector2 size, string title)
        {
            var dim = UIRoot.Rect(root, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.02f, 0.09f, 0.78f);
            var box = UIRoot.Rect(dim, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            UIRoot.Backing(box, size);                                   // opaque: the title menu behind no longer shows through
            var bg = UIRoot.Img(box, GameAssets.I ? GameAssets.I.panel : null, true); bg.rectTransform.sizeDelta = size;
            if (!GameAssets.I || !GameAssets.I.panel) bg.color = new Color(0.08f, 0.05f, 0.14f, 0.95f);
            UIRoot.Label(box, title, new Vector2(0.5f, 1), new Vector2(0, -7), TextAnchor.UpperCenter, Accent);
            dim.gameObject.SetActive(false);
            return dim;
        }

        GameObject BuildCredits(RectTransform root)
        {
            // every line measured in the game font: the widest (Personajes...) is 178 px of the 260 px box
            const float W = 260, H = 162;
            var dim = Dialog(root, "Credits", new Vector2(W, H), "Créditos");
            var box = dim.Find("Box");
            string[] lines =
            {
                "ERYNDOR - El Ascenso del Mortal",
                "",
                "Programación y guion: Takizawa",
                "Diseño, música y arte: Etho",
                "Personajes: Tiny RPG Character Packs",
                "Bosque: pixel_16 woods",
                "Granja: Cute Fantasy (Free)",
                "Catacumbas: Szadi art",
                "Música, efectos y el resto del arte:",
                "hechos para el juego",
            };
            for (int i = 0; i < lines.Length; i++)
            {
                var t = UIRoot.Label(box, lines[i], new Vector2(0.5f, 1), new Vector2(0, -22 - i * 11), TextAnchor.UpperCenter,
                    i == 2 ? Gold : i == 0 ? UIRoot.Cream : Soft);
                t.rectTransform.sizeDelta = new Vector2(W - 16, 12);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;         // never past the frame, whatever the font
            }
            var back = UIRoot.BackButton(box, H, () => Close(dim.gameObject));
            back.gameObject.AddComponent<MenuListOwner>().owner = dim.gameObject;
            dim.gameObject.AddComponent<EscCloses>().onClose = () => Close(dim.gameObject);
            return dim.gameObject;
        }

        GameObject BuildExit(RectTransform root)
        {
            var dim = Dialog(root, "ExitConfirm", new Vector2(150, 70), "¿Salir del juego?");
            var menu = MenuList.Create(dim.Find("Box"), new[] { "Sí, salir", "No" }, new Action[] { Quit, () => Close(dim.gameObject) },
                new Vector2(0, -8), Soft, new Color32(0xff, 0xc8, 0x5a, 0xff));
            menu.gameObject.AddComponent<MenuListOwner>().owner = dim.gameObject;
            dim.gameObject.AddComponent<EscCloses>().onClose = () => Close(dim.gameObject);
            return dim.gameObject;
        }

        // ---------------------------------------------------------------- options: volumes, resolution, full screen
        GameObject BuildOptions(RectTransform root)
        {
            var dim = Dialog(root, "Options", new Vector2(230, 158), "Opciones");
            _resolutions = Screen.resolutions.GroupBy(r => (r.width, r.height)).Select(g => g.Last()).Where(r => r.width >= 640).ToArray();
            if (_resolutions.Length == 0) _resolutions = new[] { new Resolution { width = 1280, height = 720 } };
            _resIndex = Array.FindIndex(_resolutions, r => r.width == Screen.width && r.height == Screen.height);
            if (_resIndex < 0) _resIndex = _resolutions.Length - 1;
            RefreshOptions(dim);
            dim.gameObject.AddComponent<EscCloses>().onClose = () => Close(dim.gameObject);
            var keys = dim.gameObject.AddComponent<OptionKeys>();
            keys.onChange = d => { Change(d); RefreshOptions(dim); };
            return dim.gameObject;
        }

        string[] OptionLabels()
        {
            var r = _resolutions[Mathf.Clamp(_resIndex, 0, _resolutions.Length - 1)];
            return new[]
            {
                $"Efectos   < {Mathf.RoundToInt(Sfx.SfxVolume * 100)}% >",
                $"Música    < {Mathf.RoundToInt(Sfx.MusicVolume * 100)}% >",
                $"Resolución  < {r.width}x{r.height} >",
                $"Pantalla completa  < {(Screen.fullScreen ? "Sí" : "No")} >",
                $"FPS máx  < {FramePacing.Label} >",
                "Gráficos",
                "Controles",
                Account.SignedIn ? $"Cuenta: {Account.DisplayName}" : "Cuenta: iniciar sesión",
                "Volver",
            };
        }

        void RefreshOptions(RectTransform dim)
        {
            int keep = _optMenu != null ? _optMenu.Index : 0;
            var labels = OptionLabels();
            if (_optMenu == null)
            {
                _optMenu = MenuList.Create(dim.Find("Box"), labels, new Action[]
                {
                    () => { Change(1); RefreshOptions(dim); }, () => { Change(1); RefreshOptions(dim); },
                    () => { Change(1); RefreshOptions(dim); }, () => { Change(1); RefreshOptions(dim); },
                    () => { Change(1); RefreshOptions(dim); },
                    () => GraphicsPanel.Show((RectTransform)dim.parent, () => RefreshOptions(dim)),
                    () => Open(_controls),
                    () => { Close(dim.gameObject); _account.Open(); },
                    () => Close(dim.gameObject),
                }, new Vector2(0, -8), Soft, new Color32(0xff, 0xc8, 0x5a, 0xff), 13);
                _optMenu.gameObject.AddComponent<MenuListOwner>().owner = dim.gameObject;
            }
            else _optMenu.SetLabels(labels);
            _optMenu.Select(keep);
        }

        /// <summary>Left/right (or Enter) on the highlighted option.</summary>
        void Change(int d)
        {
            if (_optMenu == null) return;
            switch (_optMenu.Index)
            {
                case 0: Sfx.SfxVolume = Mathf.Clamp01(Mathf.Round(Sfx.SfxVolume * 10 + d) / 10f); Sfx.Play("select", 0.8f); break;
                case 1: Sfx.MusicVolume = Mathf.Clamp01(Mathf.Round(Sfx.MusicVolume * 10 + d) / 10f); break;
                case 2:
                    _resIndex = (_resIndex + d + _resolutions.Length) % _resolutions.Length;
                    var r = _resolutions[_resIndex];
                    Screen.SetResolution(r.width, r.height, Screen.fullScreenMode);
                    break;
                case 3:
                    Screen.fullScreenMode = Screen.fullScreen ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
                    break;
                case 4: FramePacing.Step(d); break;                      // 60 / 120 / 144 / sin límite
            }
        }

        GameObject BuildControls(RectTransform root)
        {
            // a full sheet over the options (built after them, so it is drawn on top), the same list as the pause menu,
            // 11 px per line so rows never touch, and a "Volver" that also works with the mouse
            const float W = 250, H = 170;
            var dim = UIRoot.Rect(root, "Controls", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.02f, 0.09f, 0.97f);
            var box = UIRoot.Rect(dim, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W, H));
            var bg = UIRoot.Img(box, GameAssets.I ? GameAssets.I.panel : null, true); bg.rectTransform.sizeDelta = new Vector2(W, H);
            if (!GameAssets.I || !GameAssets.I.panel) bg.color = new Color(0.08f, 0.05f, 0.14f, 0.97f);
            var lines = UIRoot.ControlLines;
            for (int i = 0; i < lines.Length; i++)
                UIRoot.Label(box, lines[i], new Vector2(0.5f, 1), new Vector2(0, -8 - i * 11), TextAnchor.UpperCenter,
                    i == 0 ? (Color)new Color32(0xf4, 0xed, 0xea, 0xff) : Soft);
            var back = UIRoot.BackButton(box, H, () => Close(dim.gameObject));
            back.gameObject.AddComponent<MenuListOwner>().owner = dim.gameObject;
            dim.gameObject.AddComponent<EscCloses>().onClose = () => Close(dim.gameObject);
            dim.gameObject.SetActive(false);
            return dim.gameObject;
        }

        void Update()
        {
            // a sub-dialog (controls) closing hands the input back to the options panel
            if (_options != null && _options.activeSelf && (MenuList.Overlay == null || !MenuList.Overlay.activeInHierarchy) && !_controls.activeSelf)
                MenuList.Overlay = _options;
        }
    }

    /// <summary>A MenuList inside a dialog keeps working while its own dialog is the overlay.</summary>
    public class MenuListOwner : MonoBehaviour { public GameObject owner; }

    /// <summary>Esc closes the dialog it sits on.</summary>
    public class EscCloses : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
    {
        public Action onClose;
        float _opened;
        void OnEnable() { _opened = Time.unscaledTime; }
        void Update()
        {
            if (Time.unscaledTime - _opened < 0.2f || MenuList.Overlay != gameObject) return;
            if (GameInput.Back) { Sfx.Play("select", 0.5f); onClose?.Invoke(); }
        }
        /// <summary>A click or a tap outside of the sheet closes it too.</summary>
        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e)
        {
            var box = transform.Find("Box") as RectTransform; if (box == null || Time.unscaledTime - _opened < 0.25f || MenuList.Overlay != gameObject) return;
            if (!RectTransformUtility.RectangleContainsScreenPoint(box, e.position, e.pressEventCamera)) { Sfx.Play("select", 0.5f); onClose?.Invoke(); }
        }
    }

    /// <summary>Left / right on the options panel.</summary>
    public class OptionKeys : MonoBehaviour
    {
        public Action<int> onChange;
        void Update()
        {
            if (MenuList.Overlay != gameObject) return;
            if (GameInput.Left) onChange?.Invoke(-1);
            else if (GameInput.Right) onChange?.Invoke(1);
        }
    }
}
