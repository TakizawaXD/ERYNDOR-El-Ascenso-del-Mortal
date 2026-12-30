using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>Open-world UI: minimap, full map with fog (M), journal (Tab), shop. Time stops while a panel is open.</summary>
    public partial class WorldUI : MonoBehaviour
    {
        static WorldUI _i;
        RectTransform _root, _miniBox, _map, _journal, _sheet;
        readonly List<RectTransform> _panels = new List<RectTransform>();
        Image _sheetPortrait; Text _sheetLevel;
        Text _sheetHelp;
        float _sheetAnim;
        RectTransform _miniTab;
        Text _miniRegion;
        static bool _miniOn;
        const float MiniW = 64, MiniH = 40;
        Text _journalText;
        Texture2D _fogTex;
        float _blink;

        public static bool PanelOpen
        {
            get
            {
                if (_i == null) return false;
                foreach (var p in _i._panels) if (p != null && p.gameObject.activeSelf) return true;
                return false;
            }
        }

        static WorldUI I
        {
            get
            {
                if (_i) return _i;
                var go = new GameObject("WorldUI");
                DontDestroyOnLoad(go);
                _i = go.AddComponent<WorldUI>();
                _i.Build();
                return _i;
            }
        }

        static readonly Color Ink = new Color32(0xf4, 0xed, 0xea, 0xff);
        static readonly Color Ink2 = new Color32(0xa9, 0xa3, 0xb8, 0xff);

        void Build()
        {
            _root = UIRoot.CreateCanvas(transform, 90);
            var a = GameAssets.I;
            // minimap (top-right): the game's ornate purple frame (9-slice drawn at half size), the map, the player dot,
            // and under it a tab with the region or town you are in
            _miniBox = UIRoot.Rect(_root, "Minimap", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-4, -4), new Vector2(MiniW + 12, MiniH + 12));
            _miniView = new MapView(_miniBox, "Map", new Vector2(MiniW, MiniH));      // the same window as the map screen (WorldUI.Maps.cs)
            var mframe = UIRoot.Img(_miniBox, a ? a.hudMapFrame : null, true);
            mframe.rectTransform.sizeDelta = new Vector2(MiniW + 12, MiniH + 12);
            if (a && a.hudMapFrame) { mframe.type = Image.Type.Sliced; mframe.pixelsPerUnitMultiplier = 2f; mframe.fillCenter = false; mframe.color = Color.white; }
            else { mframe.sprite = a ? a.flatSlot : null; mframe.type = Image.Type.Sliced; mframe.color = new Color(1, 1, 1, 0.9f); mframe.transform.SetAsFirstSibling(); }
            var b = BossAssets.I;
            _miniTab = UIRoot.Rect(_miniBox, "Region", new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, -12), new Vector2(MiniW + 12, 12));
            var tab = UIRoot.Img(_miniTab, b ? b.objectivePanel : null, true); UIRoot.Stretch(tab.rectTransform);
            tab.color = b && b.objectivePanel ? new Color(1, 1, 1, 0.9f) : new Color(0.05f, 0.03f, 0.08f, 0.8f);
            _miniRegion = UIRoot.Label(_miniTab, "", new Vector2(0.5f, 0.5f), new Vector2(0, 5), TextAnchor.MiddleCenter, UIRoot.Cream);
            _miniBox.localScale = new Vector3(Hud.Scale, Hud.Scale, 1);       // drawn at the compact HUD's half scale
            _miniBox.gameObject.SetActive(false);

            // full map
            _map = Panel("FullMap", new Vector2(MapW, MapH));
            _mapView = new MapView(_map.Find("Box"), "Map", new Vector2(ViewW, ViewH));
            _mapView.Root.anchoredPosition = new Vector2(0, 0);
            BuildMapTexts();

            // journal
            _journal = Panel("Journal", new Vector2(304, 174));
            _journalText = Label(_journal.Find("Box"), "", new Vector2(0, 1), new Vector2(12, -10), TextAnchor.UpperLeft, Ink2);
            _journalText.rectTransform.sizeDelta = new Vector2(280, 154);

            BuildSheet();
            BuildInventory();
            BuildLook();                                   // hero customisation (WorldUI.Look.cs)
            BuildSkills();                                 // skill tree (WorldUI.Skills.cs)
            BuildLists();
            BuildTalk();
            CloseAll();
        }

        RectTransform Panel(string name, Vector2 size)
        {
            var dim = UIRoot.Rect(_root, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.02f, 0.06f, 0.55f);
            var box = UIRoot.Rect(dim, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            UIRoot.Img(box, GameAssets.I ? GameAssets.I.panel : null, true).rectTransform.sizeDelta = size;
            ClickAway.On(dim, box, CloseAll, true);                    // its X, and a click outside
            _panels.Add(dim);
            return dim;
        }

        static Text Label(Transform p, string t, Vector2 anchor, Vector2 pos, TextAnchor al, Color c) => UIRoot.Label(p, t, anchor, pos, al, c);

        // ================================================================ map texture with fog
        /// <summary>Minimap picture: the fogged world map in the overworld, the town/zone plan elsewhere.</summary>

        void Update()
        {
            var wi = WorldInfo.Current;
            var p = PlayerController.Current;
            bool inWorld = wi != null && p != null && LevelInfo.Current != null && !GameManager.Ended;
            _miniBox.gameObject.SetActive(inWorld && !PanelOpen && Interior.Current == null
                                          && (!wi.Underground(p.transform.position) || WorldInfo.PlayerCave != null || RealmCity.PlayerInside));   // caves have their minimap too
            _miniOn = _miniBox.gameObject.activeSelf;
            if (inWorld && _sheet.gameObject.activeSelf) AnimateSheet();
            if (inWorld && _inv.gameObject.activeSelf) InventoryInput();
            if (inWorld && _look.gameObject.activeSelf) { LookInput(); AnimateLook(); }
            if (inWorld && _skills.gameObject.activeSelf && !GameInput.Skills) SkillsInput();
            if (inWorld) ListsInput();
            if (inWorld && _talk.gameObject.activeSelf) AnimateTalk();
            if (!inWorld) return;
            _blink += Time.unscaledDeltaTime;
            if (_miniOn) UpdateMinimap(wi, p);
            UpdateGuide(p);                                            // have you reached your pin?
            if (_miniOn && FramePacing.Every(15))
            {
                _miniRegion.text = PlaceName(wi, p.transform.position);
                _miniTab.gameObject.SetActive(_miniRegion.text.Length > 0);
                _miniTab.sizeDelta = new Vector2(Mathf.Max(MiniW + 12, Mathf.Ceil(_miniRegion.preferredWidth) + 12), 12);   // grows to the left
            }
            if (_journal.gameObject.activeSelf && GameInput.Confirm) { QuestGuide.OpenList(); return; }
            if (_map.gameObject.activeSelf) { MapInput(); UpdateMapView(wi, p); }
        }

        /// <summary>True while the minimap is on screen (the HUD puts the objectives under it).</summary>
        public static bool MinimapVisible => _miniOn;

        // ================================================================ API
        public static void CloseAll() => CloseAll(true);

        static void CloseAll(bool endTalk)
        {
            if (_i == null) return;
            bool any = false;
            foreach (var p in _i._panels) if (p != null) { any |= p.gameObject.activeSelf; p.gameObject.SetActive(false); }
            if (any && !_quiet) Sfx.Play("menu_close", 0.5f);
            if (endTalk) Dialogue.End();
            if (!GameManager.Paused) Time.timeScale = 1f;
        }

        static bool _quiet;

        static void Open(RectTransform panel)
        {
            bool was = panel.gameObject.activeSelf;
            _quiet = true; CloseAll(panel != I._talk); _quiet = false;           // the conversation box replaces itself without ending the talk
            panel.gameObject.SetActive(true);
            Time.timeScale = Coop.Online ? 1f : 0f;                        // online the world keeps running behind the panels
            if (!was && panel != I._talk) Sfx.Play("menu_open", 0.6f);
        }

        public static void ToggleMap()
        {
            if (I._map.gameObject.activeSelf) { CloseAll(); return; }
            Open(I._map);
            I.ShowMap(false);          // a town opens its own map first; Left/Right switch to the world
        }

        public static void ToggleJournal()
        {
            if (I._journal.gameObject.activeSelf) { CloseAll(); return; }
            var s = GameManager.State;
            var t = I._journalText; t.horizontalOverflow = HorizontalWrapMode.Wrap; var open = Quests.Visible(s).Where(q => !q.Rewarded(s)).OrderByDescending(q => q.main).ToList();      // the finished ones leave the page
            var npcJobs = Dialogue.JournalLines().Concat(Bounties.JournalLines()).ToList(); var next = QuestGuide.Tracked(s); var a = WorldEvents.Signs[WorldEvents.SignA]; var b = WorldEvents.Signs[WorldEvents.SignB];
            // the page holds what it holds: first fewer quests, then fewer errands, then the signs without their explanation
            for (int less = 0; less < 12; less++)
            {
                int most = Mathf.Max(3, 8 - less), jobs = Mathf.Max(1, 4 - Mathf.Max(0, less - 4)); bool brief = less > 6;
                var lines = new List<string> { $"DIARIO      NIVEL {s.level}   XP {s.xp}/{s.XpToNext}   ESPADA {s.SwordDamage}" };
                foreach (var q in open.Take(most)) lines.Add($"{(q.main ? "* " : "- ")}{q.title}{(q.goal > 1 ? $" {Mathf.Min(q.progress(s), q.goal)}/{q.goal}" : "")}");
                if (open.Count > most) lines.Add($"Y {open.Count - most} MISIONES MÁS");
                if (npcJobs.Count > 0) { lines.Add("ENCARGOS"); lines.AddRange(npcJobs.Take(jobs)); if (npcJobs.Count > jobs) lines.Add($"Y {npcJobs.Count - jobs} ENCARGOS MÁS"); }
                lines.Add(brief ? $"SIGNOS DE ESTE MUNDO: {a.name} Y {b.name}" : $"SIGNOS: {a.name} ({a.text.ToUpperInvariant()}) Y {b.name} ({b.text.ToUpperInvariant()})");
                lines.Add(next == null ? Quests.OnBoard(s).Count > 0 ? "SIN MISIONES. HAY " + Quests.OnBoard(s).Count + " EN EL TABLERO DE CUALQUIER PUEBLO." : "HAS COMPLETADO LA HISTORIA. EL MUNDO SIGUE ABIERTO." : less > 8 ? "SIGUES: " + next.title : next.title + ": " + next.description);
                lines.Add($"ENEMIGOS {s.kills} · COFRES {s.chestsOpened} · REGIONES {s.flags.Count(f => f.StartsWith("region_"))} · LOGROS {Achievements.Count(s)}/{Achievements.All.Count}");
                lines.Add("ENTER: LEER Y SEGUIR MISIONES"); t.text = string.Join("\n", lines.Select(UIRoot.Pretty)); if (t.preferredHeight <= 154f) break;
            }
            Open(I._journal);
        }

        // character sheet (C): WorldUI.Sheet.cs
    }
}
