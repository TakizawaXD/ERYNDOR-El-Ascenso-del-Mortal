using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>"ELIGE TU HÉROE" (2026-12-27): a camp at night in front of the castle with the ten heroes round the fire. The one in
    /// hand is lit, says something, shows a combo, and the fire and the air take his colour; the plate below tells who he is. FICHA
    /// brings the camera close to him and opens the pages: FICHA, COMBOS (he does them), PODERES and COLOR. Then the hero's name.
    /// Keys: A/D the hero, W/S the figure or the line, TAB the pages, Enter goes on, Esc goes back. Everything can be tapped.
    /// The camp is painted by Tools/CharAnim/campamento.py; its live part is in ClassSelect.Camp.cs.</summary>
    public partial class ClassSelect : MonoBehaviour
    {
        public static ClassSelect Current { get; private set; }
        public int Index { get; private set; }
        public enum Page { Sheet, Combos, Powers, Colors }
        public Page Tab { get; private set; }
        /// <summary>Called with (id of the class or of the figure, hero name).</summary>
        public Action<string, string> onChosenNamed;
        public Action<string> onChosen;
        public Action onBack;

        const float W = 312, H = 172, LeftW = 100, RightX = 107, RightW = 205, RowH = 9f; const int Rows = 8;
        static readonly string[] TabNames = { "FICHA", "COMBOS", "PODERES", "COLOR" };
        static readonly Color Ink = new Color32(0xf4, 0xed, 0xea, 0xff), Ink2 = new Color32(0xa9, 0xa3, 0xb8, 0xff), Dim = new Color32(0x24, 0x1d, 0x36, 0xff), Lit = new Color32(0x4a, 0x38, 0x5e, 0xff);
        static readonly Color Good = new Color32(0x8a, 0xe0, 0x7a, 0xff), Bad = new Color32(0xf0, 0x7a, 0x72, 0xff), Night = new Color32(0x12, 0x0d, 0x1e, 0xff), Meadow = new Color32(0x2a, 0x3e, 0x3a, 0xff);

        class Line { public GameObject go; public Image back, icon, swatch; public Text name, right; }
        readonly List<Image> _heads = new List<Image>(), _tabs = new List<Image>(), _pal = new List<Image>(), _bars = new List<Image>();
        readonly List<Text> _tabText = new List<Text>(), _vals = new List<Text>(); readonly List<Line> _lines = new List<Line>(), _parts = new List<Line>();
        readonly GameObject[] _pages = new GameObject[4]; readonly Dictionary<string, string> _figure = new Dictionary<string, string>(); readonly Dictionary<string, Dictionary<string, LookEntry>> _looks = new Dictionary<string, Dictionary<string, LookEntry>>();
        Image _palSel; Text _heroName, _figText, _desc, _perk, _pros, _cons, _note, _more, _hint, _outfitText, _nameText, _nameClass; GameObject _arrows, _list; RectTransform _nameBox;
        string _name = ""; bool _naming; float _t, _openedAt, _comboT; int _row, _top, _garment, _color = -1, _outfit = -1, _part; Sprite[] _combo; float[] _until;

        public bool Naming => _naming;
        public string TypedName => _name;
        const int MaxName = 14;

        /// <summary>The id of the figure chosen for a class, and that class as he looks now.</summary>
        string Id(int c) => _figure.TryGetValue(KnightClass.All[c].id, out var f) ? f : KnightClass.All[c].id;
        public KnightClass Now => KnightClass.Get(Id(Index));
        Dictionary<string, LookEntry> Work { get { if (!_looks.TryGetValue(Now.Skin, out var d)) _looks[Now.Skin] = d = new Dictionary<string, LookEntry>(); return d; } }

        // the colours chosen here go to the new game
        static string _skinOfNew; static Dictionary<string, LookEntry> _lookOfNew;
        public static void Dress(PlayerState s) { if (s != null && _lookOfNew != null && _lookOfNew.Count > 0 && s.Class.Skin == _skinOfNew) HeroLook.Store(s, _skinOfNew, _lookOfNew); _lookOfNew = null; }

        public static ClassSelect Create(RectTransform root)
        {
            var dim = UIRoot.Rect(root, "ClassSelect", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); dim.gameObject.AddComponent<Image>().color = (Color)new Color32(0x0e, 0x0c, 0x26, 0xff);
            var cs = dim.gameObject.AddComponent<ClassSelect>(); cs.Build(dim); dim.gameObject.SetActive(false); return cs;
        }

        // ---------------------------------------------------------------- building
        static RectTransform Box(Transform p, string name, float x, float y, float w, float h, Color c)
        {
            var r = UIRoot.Rect(p, name, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h)); r.gameObject.AddComponent<Image>().color = c; return r;
        }
        static Text Say(Transform p, float x, float y, float w, float h, Color c, TextAnchor a = TextAnchor.UpperLeft, bool wrap = false)
        {
            var t = UIRoot.Label(p, "", new Vector2(0, 1), new Vector2(x, -y), a, c); t.rectTransform.pivot = new Vector2(0, 1); t.rectTransform.anchoredPosition = new Vector2(x, -y); t.rectTransform.sizeDelta = new Vector2(w, h);
            if (wrap) { t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; } return t;
        }
        void Tap(RectTransform r, Action what) { var im = r.GetComponent<Image>(); im.raycastTarget = true; var b = r.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.navigation = new Navigation { mode = Navigation.Mode.None }; b.onClick.AddListener(() => { if (!_naming) what(); }); }

        /// <summary>A plate of the game with room for its contents.</summary>
        static RectTransform Plate(Transform p, string name, float x, float y, float w, float h)
        {
            var r = Box(p, name, x, y, w, h, Color.clear); UIRoot.Backing(r, new Vector2(w, h)); UIRoot.Img(r, GameAssets.I ? GameAssets.I.panel : null, true).rectTransform.sizeDelta = new Vector2(w, h); return r;
        }
        RectTransform Key(Transform p, string name, float x, float y, float w, bool gold, Action what)
        {
            var b = Box(p, name, x, y, w, 14, gold ? new Color32(0x8a, 0x5c, 0x20, 0xff) : (Color32)Lit); Say(b, 0, 2, w, 10, gold ? UIRoot.Gold : Ink, TextAnchor.UpperCenter).text = name; Tap(b, what); return b;
        }

        void Build(RectTransform dim)
        {
            BuildCamp(dim);
            var all = UIRoot.Rect(dim, "All", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W, H));
            Say(all, 2, 0, 150, 11, UIRoot.Gold).text = "Elige tu héroe"; _hint = Say(all, 2, 11, 200, 10, new Color(1, 1, 1, 0.55f)); Key(all, "Volver", W - 46, 0, 46, false, Back);
            // who he is, below the camp
            _info = Plate(all, "Quien", 0, H - 40, W, 40); _campName = Say(_info, 8, 5, 130, 11, UIRoot.Gold); _campText = Say(_info, 8, 16, 186, 20, Ink, wrap: true);
            _campFig = Box(_info, "Variante", 112, 4, 82, 12, Lit).gameObject; _campFigText = Say(_campFig.transform, 0, 1, 82, 10, Ink, TextAnchor.UpperCenter); Tap((RectTransform)_campFig.transform, () => Swap(1));
            for (int s = 0; s < 5; s++) { float x = 202 + s * 21; Say(_info, x, 4, 20, 10, Ink2).text = UIRoot.Pretty(KnightClass.AttrShort[s]); Box(_info, "Fondo", x, 15, 18, 3, Dim); _campBars.Add(Box(_info, "Barra", x, 15, 18, 3, KnightClass.AttrColor[s]).GetComponent<Image>()); }
            Key(_info, "Ver ficha", 202, 21, 50, false, () => Show(Page.Sheet)); Key(_info, "Elegir", 255, 21, 49, true, Choose);
            // close to him: his name and figure on the left, the pages on the right
            _panel = UIRoot.Rect(all, "Ficha", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var card = Plate(_panel, "Nombre", 0, H - 31, LeftW, 31); _heroName = Say(card, 0, 5, LeftW, 11, UIRoot.Gold, TextAnchor.UpperCenter); _figText = Say(card, 16, 16, LeftW - 32, 10, Ink, TextAnchor.UpperCenter);
            _arrows = UIRoot.Rect(card, "Flechas", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var l = Box(_arrows.transform, "Antes", 4, 14, 14, 13, Lit); Say(l, 0, 1, 14, 10, UIRoot.Gold, TextAnchor.UpperCenter).text = "<"; Tap(l, () => Swap(-1)); var r = Box(_arrows.transform, "Despues", LeftW - 18, 14, 14, 13, Lit); Say(r, 0, 1, 14, 10, UIRoot.Gold, TextAnchor.UpperCenter).text = ">"; Tap(r, () => Swap(1));
            for (int i = 0; i < 4; i++) { int k = i; var tab = Box(_panel, "Hoja" + i, RightX + i * RightW / 4, 17, RightW / 4 - 1, 13, Dim); _tabs.Add(tab.GetComponent<Image>()); var tx = Say(tab, 0, 2, RightW / 4 - 1, 10, Ink2, TextAnchor.UpperCenter); tx.text = UIRoot.Pretty(TabNames[i]); _tabText.Add(tx); Tap(tab, () => Show((Page)k)); }
            var page = Box(_panel, "Pagina", RightX, 30, RightW - 1, 126, new Color(Night.r, Night.g, Night.b, 0.96f));
            for (int i = 0; i < 4; i++) _pages[i] = UIRoot.Rect(page, TabNames[i], Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            BuildSheet(_pages[0].transform); BuildList(page); BuildColors(_pages[3].transform);
            Key(_panel, "Al campamento", RightX, H - 15, 84, false, Close); Key(_panel, "Elegir", W - 57, H - 15, 56, true, Choose);
            BuildName(dim); Select(0);
        }

        void BuildSheet(Transform p)
        {
            _desc = Say(p, 5, 3, RightW - 10, 20, Ink, wrap: true);
            for (int s = 0; s < 5; s++)
            {
                float x = 5 + s * 39; var c = (Color)KnightClass.AttrColor[s]; Say(p, x, 24, 38, 10, Ink2).text = KnightClass.AttrShort[s]; _vals.Add(Say(p, x, 24, 34, 10, c, TextAnchor.UpperRight));
                Box(p, "Fondo", x, 34, 34, 3, Dim); _bars.Add(Box(p, "Barra", x, 34, 34, 3, c).GetComponent<Image>());
            }
            _perk = Say(p, 5, 40, RightW - 10, 20, UIRoot.Gold, wrap: true); _pros = Say(p, 5, 60, RightW - 10, 45, Good, wrap: true); _cons = Say(p, 5, 104, RightW - 10, 23, Bad, wrap: true);
        }

        void BuildList(Transform p)
        {
            var root = UIRoot.Rect(p, "Lista", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); _list = root.gameObject;
            for (int i = 0; i < Rows; i++)
            {
                int k = i; var r = Box(root, "Fila" + i, 2, 3 + i * RowH, RightW - 5, RowH, Color.clear); var ic = UIRoot.Img(r, null, false); var ir = ic.rectTransform; ir.anchorMin = ir.anchorMax = new Vector2(0, 0.5f); ir.pivot = new Vector2(0, 0.5f); ir.anchoredPosition = new Vector2(2, 0); ir.sizeDelta = new Vector2(9, 9); ic.preserveAspect = true;
                _lines.Add(new Line { go = r.gameObject, back = r.GetComponent<Image>(), icon = ic, name = Say(r, 13, 0, 130, 10, Ink), right = Say(r, RightW - 65, 0, 58, 10, Ink2, TextAnchor.UpperRight) }); Tap(r, () => PickRow(_top + k));
            }
            Box(root, "Raya", 4, 75, RightW - 9, 1, Lit); _note = Say(root, 5, 77, RightW - 10, 45, UIRoot.Cream, wrap: true); _more = Say(root, 90, 127, 52, 10, Ink2, TextAnchor.UpperCenter);
        }

        void BuildColors(Transform p)
        {
            for (int i = 0; i < 10; i++)
            {
                int k = i; var r = Box(p, "Prenda" + i, 3 + i % 2 * 100, 3 + i / 2 * 11, 98, 10, Color.clear); var sw = Box(r, "Color", 84, 2, 12, 6, Color.white); _parts.Add(new Line { go = r.gameObject, back = r.GetComponent<Image>(), name = Say(r, 3, 0, 80, 10, Ink), swatch = sw.GetComponent<Image>() }); Tap(r, () => { _garment = k; Refresh(); Sfx.Play("select", 0.5f); });
            }
            _palSel = Box(p, "Marca", 0, 0, 16, 10, UIRoot.Gold).GetComponent<Image>(); int n = HeroLook.Presets.Length;
            for (int i = 0; i < n; i++) { int k = i; var c = Box(p, "Tinte" + i, 4 + i % 12 * 16.5f, 62 + i / 12 * 11, 14, 8, HeroLook.Presets[i].c); _pal.Add(c.GetComponent<Image>()); Tap(c, () => Paint(k)); }
            float y = 62 + (n + 11) / 12 * 11 + 1; Button_(p, 4, y, 62, "Original", () => Paint(-1)); Button_(p, 70, y, 62, "Todo original", () => { Work.Clear(); _outfit = -1; Refresh(); Sfx.Play("cancel", 0.5f); }); Button_(p, 136, y, 62, "Al azar", Shuffle);
            var o = Box(p, "Conjunto", 4, y + 13, 194, 11, Lit); _outfitText = Say(o, 0, 1, 194, 10, Ink, TextAnchor.UpperCenter); Tap(o, () => Outfit(_outfit + 1));
        }
        void Button_(Transform p, float x, float y, float w, string text, Action what) { var b = Box(p, text, x, y, w, 11, Lit); Say(b, 0, 1, w, 10, Ink, TextAnchor.UpperCenter).text = text; Tap(b, what); }

        void BuildName(RectTransform dim)
        {
            var a = GameAssets.I; _nameBox = UIRoot.Rect(dim, "NameBox", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); var veil = _nameBox.gameObject.AddComponent<Image>(); veil.color = new Color(0.03f, 0.02f, 0.07f, 0.75f); veil.raycastTarget = true;
            var b = UIRoot.Rect(_nameBox, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(190, 66)); UIRoot.Backing(b, new Vector2(190, 66)); UIRoot.Img(b, a ? a.dialog : null, true).rectTransform.sizeDelta = new Vector2(190, 66);
            _nameClass = UIRoot.Label(b, "", new Vector2(0.5f, 1), new Vector2(0, -7), TextAnchor.UpperCenter, Ink2); UIRoot.Label(b, "NOMBRE DE TU HÉROE", new Vector2(0.5f, 1), new Vector2(0, -18), TextAnchor.UpperCenter, UIRoot.Gold);
            var field = UIRoot.Rect(b, "Field", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -31), new Vector2(140, 14)); field.gameObject.AddComponent<Image>().color = new Color(0.02f, 0.02f, 0.05f, 0.85f);
            _nameText = UIRoot.Label(field, "", new Vector2(0.5f, 0.5f), new Vector2(0, -2), TextAnchor.MiddleCenter, Ink); _nameText.rectTransform.sizeDelta = new Vector2(136, 12);
            UIRoot.Label(b, "ENTER EMPEZAR · ESC VOLVER", new Vector2(0.5f, 1), new Vector2(0, -49), TextAnchor.UpperCenter, Ink2); _nameBox.gameObject.SetActive(false);
        }

        void OnEnable() { Current = this; _openedAt = _picked = Time.unscaledTime; _naming = Open = false; _close = _fade = 0f; if (_nameBox) _nameBox.gameObject.SetActive(false); Refresh(); }
        void OnDisable() { if (Current == this) Current = null; Hush(); }

        // ---------------------------------------------------------------- choosing
        public void Select(int i)
        {
            int n = KnightClass.All.Length; i = (i % n + n) % n; if (i != Index && isActiveAndEnabled) Sfx.Play("select", 0.6f); Index = i; _row = _top = _garment = 0; _color = _outfit = -1; Greet(); Refresh();
        }
        public void Show(Page p) { if (p != Tab || !Open) Sfx.Play("ui_click", 0.6f); Tab = p; Open = true; _row = _top = 0; Refresh(); }
        /// <summary>From his pages to the camp.</summary>
        public void Close() { if (!Open) return; Open = false; _openedAt = Time.unscaledTime; Sfx.Play("cancel", 0.5f); Greet(); Refresh(); }
        void Back() { if (Open) Close(); else onBack?.Invoke(); }

        /// <summary>The next figure of this class (Mago, Maga, Aprendiz...).</summary>
        public void Swap(int step = 1)
        {
            var f = KnightClass.FiguresOf(KnightClass.All[Index].id); if (f.Length < 2) return; int at = Mathf.Max(0, Array.IndexOf(f, Id(Index))); _figure[KnightClass.All[Index].id] = f[(at + step + f.Length) % f.Length]; _garment = 0; _color = _outfit = -1; Sfx.Play("select", 0.6f); Greet(); Refresh();
        }

        public int RowCount => Tab == Page.Combos ? ComboDB.All.Length + 2 : Tab == Page.Powers ? ClassInfo.Powers(Id(Index)).Count : 0;
        public void PickRow(int r)
        {
            int n = RowCount; if (n == 0) return; r = Mathf.Clamp(r, 0, n - 1); if (r != _row) Sfx.Play("select", 0.4f); _row = r; if (_row < _top) _top = _row; if (_row >= _top + Rows) _top = _row - Rows + 1; Refresh();
        }

        // ---------------------------------------------------------------- the clothes
        HeroLook.Garment[] Garments => HeroLook.For(Now.Skin);
        void SetColor(HeroLook.Garment g, Color c) { Color.RGBToHSV(c, out var h, out var s, out var v); Work[g.id] = new LookEntry { character = Now.Skin, garment = g.id, h = h, s = s, v = v }; }
        /// <summary>The garment in hand in one of the tints; -1 = as it was drawn.</summary>
        public void Paint(int tint)
        {
            var g = Garments; if (_garment >= g.Length) return; _color = tint; if (tint < 0) Work.Remove(g[_garment].id); else SetColor(g[_garment], HeroLook.Presets[tint].c); Sfx.Play("select", 0.6f); Refresh();
        }
        void Outfit(int i)
        {
            int n = HeroLook.Outfits.Length; if (n == 0) return; _outfit = (i % n + n) % n; int k = 0; var c = HeroLook.Outfits[_outfit].colors; foreach (var g in Garments) if (!g.Body) SetColor(g, c[k++ % c.Length]); Sfx.Play("equip", 0.5f); Refresh();
        }
        void Shuffle() { foreach (var g in Garments) if (!g.Body) SetColor(g, HeroLook.Presets[UnityEngine.Random.Range(0, HeroLook.Presets.Length)].c); _outfit = -1; Sfx.Play("equip", 0.5f); Refresh(); }

        // ---------------------------------------------------------------- showing
        void Refresh()
        {
            if (_hint == null) return; var k = Now; var f = KnightClass.FiguresOf(KnightClass.All[Index].id); int at = Mathf.Max(0, Array.IndexOf(f, Id(Index)));
            Camp(k, f, at);
            _heroName.text = UIRoot.Pretty(k.name); string fn = UIRoot.Pretty(k.figureName ?? (f.Length > 1 ? k.shortName : k.GenderName)); if (fn.Length > 14) fn = fn.Replace("Hachero De ", "De ").Replace("Hachero de ", "De ").Replace("Mercenario De ", "De ").Replace("Mercenario de ", "De "); _figText.text = fn; _arrows.SetActive(f.Length > 1);
            for (int i = 0; i < 4; i++) { bool on = i == (int)Tab; _tabs[i].color = on ? Lit : Dim; _tabText[i].color = on ? UIRoot.Gold : Ink2; _pages[i].SetActive(on); }
            _list.SetActive(Tab == Page.Combos || Tab == Page.Powers); _combo = null;
            if (!Open) { } else if (Tab == Page.Sheet) Sheet(k); else if (Tab == Page.Colors) Colors(k); else List(k);
            if (_mats[Index] != null) { HeroLook.ApplyTo(_mats[Index], k.Skin, Work); _heads[Index].SetMaterialDirty(); }
            _hint.text = TouchControls.Active ? (Open ? "" : "Toca a un héroe") : !Open ? "A/D Héroe · " + (f.Length > 1 ? "W/S Variante · " : "") + "Tab Ficha · Enter Elegir" : Tab == Page.Colors ? "W/S Prenda · A/D Color" : Tab == Page.Sheet ? "Tab Página" : "W/S Línea";
        }

        void Sheet(KnightClass k)
        {
            _desc.text = UIRoot.Pretty(k.description); int[] v = { k.str, k.vit, k.agi, k.dex, k.def }; for (int i = 0; i < 5; i++) { _vals[i].text = v[i].ToString(); _bars[i].rectTransform.sizeDelta = new Vector2(34f * Mathf.Min(6, v[i]) / 6f, 3); }
            var cp = ClassPassives.Of(k.id); _perk.text = UIRoot.Pretty(cp.name) + ": " + cp.text; _pros.text = "+ " + string.Join("\n+ ", ClassInfo.Pros(Id(Index))); _cons.text = "- " + string.Join("\n- ", ClassInfo.Cons(Id(Index)));
        }

        void List(KnightClass k)
        {
            bool combos = Tab == Page.Combos; var pw = combos ? null : ClassInfo.Powers(Id(Index)); int n = combos ? ComboDB.All.Length + 2 : pw.Count; _row = Mathf.Clamp(_row, 0, n - 1);
            for (int i = 0; i < Rows; i++)
            {
                int r = _top + i; var l = _lines[i]; l.go.SetActive(r < n); if (r >= n) continue; bool on = r == _row; l.back.color = on ? Lit : Color.clear;
                if (combos)
                {
                    var lg = LongOf(k, r); var c = lg == null ? ClassCombos.Of(k.id, ComboDB.All[r].id) : null; l.icon.sprite = null; l.icon.color = lg != null ? UIRoot.Gold : c.color; l.icon.rectTransform.sizeDelta = new Vector2(3, 7); l.name.text = UIRoot.Pretty(lg != null ? lg.name : c.name); l.right.text = MouseAim.Keys(lg != null ? lg.Keys : ComboDB.All[r].keys); l.name.color = on ? UIRoot.Gold : lg != null ? UIRoot.Cream : Ink;
                }
                else { l.icon.sprite = SkillIcons.For(pw[r].skill); l.icon.color = Color.white; l.icon.rectTransform.sizeDelta = new Vector2(9, 9); l.name.text = UIRoot.Pretty(pw[r].name); l.right.text = pw[r].when; l.name.color = on ? UIRoot.Gold : Ink; }
            }
            _more.text = $"{_row + 1}/{n}";
            if (combos) { var lg = LongOf(k, _row); _note.text = UIRoot.Pretty(lg != null ? "COMBO LARGO: " + lg.WhatFor(k.id) : ClassCombos.Both(k.id, ComboDB.All[_row].id)); _part = 0; Act(k); }
            else _note.text = UIRoot.Pretty(pw[_row].what);
        }

        static LongCombo LongOf(KnightClass k, int row) => row < ComboDB.All.Length ? null : ComboDB.LongOf(k.id)[row - ComboDB.All.Length];

        /// <summary>He does the combo of the line, with the weapon he starts with.</summary>
        void Act(KnightClass k)
        {
            var lg = LongOf(k, _row); var c = ComboDB.Get(lg != null ? lg.parts[_part] : ComboDB.All[_row].id); _combo = ComboArt.Frames(ClassCombos.Knifed(k.id, _part) ? "HeroRangerKnife" : k.Skin, WeaponTypes.SetFor(ItemDB.Get(k.startWeapon)), c, Vector2.right, 1f, out _); _until = ComboPose.Times(c, 1.5f); _comboT = 0f;
        }

        void Colors(KnightClass k)
        {
            var g = Garments; _garment = Mathf.Clamp(_garment, 0, Mathf.Max(0, g.Length - 1));
            for (int i = 0; i < _parts.Count; i++) { var l = _parts[i]; l.go.SetActive(i < g.Length); if (i >= g.Length) continue; l.back.color = i == _garment ? Lit : Color.clear; l.name.text = g[i].name; l.name.color = i == _garment ? UIRoot.Gold : Ink; Work.TryGetValue(g[i].id, out var e); l.swatch.color = HeroLook.Swatch(g[i], e); }
            _palSel.enabled = _color >= 0; if (_color >= 0) _palSel.rectTransform.anchoredPosition = _pal[_color].rectTransform.anchoredPosition + new Vector2(-1, 1);
            _outfitText.text = "Conjunto: " + (_outfit < 0 ? "ninguno" : HeroLook.Outfits[_outfit].name) + "  >";
        }

        public void Choose()
        {
            if (Time.unscaledTime - _openedAt < 0.2f) return; Sfx.Play("confirm", 0.7f); _naming = true; _name = ""; _openedAt = Time.unscaledTime; _nameClass.text = UIRoot.Pretty(Now.name + " · " + Now.GenderName); _nameBox.gameObject.SetActive(true); _nameBox.SetAsLastSibling();
        }
        void CloseName() { _naming = false; _nameBox.gameObject.SetActive(false); _openedAt = Time.unscaledTime; Refresh(); }

        void Start_()
        {
            Sfx.Play("confirm", 0.7f); _skinOfNew = Now.Skin; _lookOfNew = new Dictionary<string, LookEntry>(Work); string id = Id(Index); if (onChosenNamed != null) onChosenNamed(id, _name.Trim()); else onChosen?.Invoke(id);
        }

        void Update()
        {
            _t += Time.unscaledDeltaTime; Animate(); if (_naming) { NameInput(); return; }
            int wheel = Input.mouseScrollDelta.y > 0.1f ? -1 : Input.mouseScrollDelta.y < -0.1f ? 1 : 0, page = Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.E) ? 1 : Input.GetKeyDown(KeyCode.Q) ? -1 : 0, v = GameInput.Up ? -1 : GameInput.Down ? 1 : 0, h = GameInput.Left ? -1 : GameInput.Right ? 1 : 0;
            if (!Open) { if (page != 0) Show(Page.Sheet); else if (h != 0) Select(Index + h); else if (v != 0) Swap(v); else if (GameInput.Confirm) Choose(); else if (GameInput.Pause && Time.unscaledTime - _openedAt > 0.2f) onBack?.Invoke(); return; }
            if (page != 0) Show((Page)(((int)Tab + page + 4) % 4));
            else if (h != 0) { int n = HeroLook.Presets.Length + 1; if (Tab == Page.Colors) Paint((_color + 1 + h + n) % n - 1); else Select(Index + h); }
            else if (v != 0) { if (Tab == Page.Sheet) Swap(v); else if (Tab == Page.Colors) { int n = Mathf.Max(1, Garments.Length); _garment = (_garment + v + n) % n; _color = -1; Sfx.Play("select", 0.4f); Refresh(); } else PickRow((_row + v + RowCount) % RowCount); }
            else if (wheel != 0 && RowCount > 0) PickRow(_row + wheel);
            else if (GameInput.Confirm) Choose();
            else if (GameInput.Pause && Time.unscaledTime - _openedAt > 0.2f) Close();
        }

        TouchScreenKeyboard _kb;

        /// <summary>Only letters, digits, spaces, hyphens and apostrophes, in capitals, up to MaxName.</summary>
        static string CleanName(string raw)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char ch in raw ?? "")
                if (sb.Length < MaxName && (char.IsLetterOrDigit(ch) || ch == ' ' || ch == '-' || ch == '\'')) sb.Append(char.ToUpperInvariant(ch));
            return sb.ToString();
        }

        void CloseKeyboard() { if (_kb != null) { _kb.active = false; _kb = null; } }

        void NameInput()
        {
            bool blink = (_t % 0.8f) < 0.45f;
            // phones: the system keyboard types the name; OK (touch pad) or its own "done" key confirms (2026-11-30)
            if (TouchScreenKeyboard.isSupported && TouchControls.Active)
            {
                if (_kb == null && Time.unscaledTime - _openedAt > 0.15f)
                    _kb = TouchScreenKeyboard.Open(_name, TouchScreenKeyboardType.Default, false, false, false, false, "Nombre del héroe", MaxName);
                if (_kb != null)
                {
                    _name = CleanName(_kb.text);
                    if (_kb.status == TouchScreenKeyboard.Status.Done) { CloseKeyboard(); Start_(); return; }
                    if (_kb.status == TouchScreenKeyboard.Status.Canceled || _kb.status == TouchScreenKeyboard.Status.LostFocus && !_kb.active) _kb = null;
                }
            }
            if (TouchControls.Active && Time.unscaledTime - _openedAt > 0.3f)
            {
                if (TouchControls.Instance.UiConfirm) { CloseKeyboard(); Start_(); return; }
                if (TouchControls.Instance.UiBack) { CloseKeyboard(); CloseName(); return; }
            }
            if (Time.unscaledTime - _openedAt > 0.15f)
            {
                foreach (char ch in Input.inputString)
                {
                    if (ch == '\b') { if (_name.Length > 0) { _name = _name.Substring(0, _name.Length - 1); Sfx.Play("select", 0.4f); } }
                    else if (ch == '\n' || ch == '\r') { Start_(); return; }
                    else if (_name.Length < MaxName && (char.IsLetterOrDigit(ch) || ch == ' ' || ch == '-' || ch == '\''))
                    { _name += char.ToUpperInvariant(ch); Sfx.Play("select", 0.35f); }
                }
                if (Input.GetKeyDown(KeyCode.Escape)) { CloseName(); return; }
            }
            string shown = _name.Length > 0 ? UIRoot.Pretty(_name) : "";
            _nameText.text = shown + (blink ? "_" : " ");
            if (_name.Length == 0 && !blink) _nameText.text = UIRoot.Pretty(Now.shortName.ToLowerInvariant());
        }
    }
}
