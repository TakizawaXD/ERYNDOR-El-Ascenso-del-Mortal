using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>The drawers along the top of the phone (2026-12-27): bag, skill tree, sheet, map, journal, quick bar and building, each
    /// with its name and what is new in it. A tap pulls the drawer open over the game, without stopping it, and shows what is inside;
    /// things in it can be used from there. A second tap, or ABRIR, opens the whole panel.</summary>
    public class TouchDrawers : MonoBehaviour
    {
        class Cell { public Sprite icon; public string count = "", info = ""; public float light = 1f; public Color frame = Plain; public Action tap; public string verb = ""; }
        class Inside { public string title = ""; public readonly List<string> lines = new List<string>(); public readonly List<Cell> cells = new List<Cell>(); }
        class Tab { public string id, name; public TouchControls.Btn btn; public RectTransform badge; public Text count, label; public Image back; public string shown = "?"; }

        static readonly Color Plain = new Color32(0x3a, 0x30, 0x52, 0xff), Night = new Color32(0x14, 0x0e, 0x22, 0xf4), Gold = new Color32(0xff, 0xc8, 0x5a, 0xff), Ink = new Color32(0xf4, 0xed, 0xea, 0xff), Soft = new Color32(0xa9, 0xa3, 0xb8, 0xff), Go = new Color32(0x8a, 0xe0, 0x7a, 0xff);
        const float CW = 188, CH = 84; const int PerRow = 10, Most = 20;

        readonly List<Tab> _tabs = new List<Tab>(); RectTransform _card; Text _title, _body, _info; readonly List<(RectTransform r, Image frame, Image icon, Text n)> _cells = new List<(RectTransform, Image, Image, Text)>(); Inside _now; Text _openText;
        float _slide, _next, _until, _k; int _picked = -1; Tab _open, _shown;
        /// <summary>The drawer pulled open ("" = none) and what it says (tests).</summary>
        public string Open => _open != null ? _open.id : "";
        public string Says => _now == null ? "" : _now.title + "|" + string.Join("|", _now.lines);
        public int Things => _now == null ? 0 : _now.cells.Count;
        public string Badge(string id) => _tabs.First(t => t.id == id).shown;

        public static readonly (string id, string name)[] All = { ("bag", "Bolsa"), ("tree", "Árbol"), ("sheet", "Ficha"), ("map", "Mapa"), ("journal", "Diario"), ("loadout", "Rápido"), ("build", "Obrar"), ("summon", "Invocar") };

        static RectTransform Unit(Transform parent, string name, Vector2 anchor, float x, float y, float scale)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false); r.anchorMin = r.anchorMax = anchor; r.pivot = new Vector2(0.5f, 1f); r.anchoredPosition = new Vector2(x, y); r.localScale = Vector3.one * scale; return r;
        }

        public void Build(RectTransform root, float k, Func<RectTransform, string, Vector2, Vector2, float, TouchControls.Btn> button)
        {
            _k = Mathf.Clamp(k, 0.7f, 1.1f); float step = 78f * _k;
            // the card first: it comes out from behind the tabs
            _card = Unit(root, "Cajon", new Vector2(0.5f, 1), 0, 0, 3.4f * _k); _card.sizeDelta = new Vector2(CW, CH); var bg = _card.gameObject.AddComponent<Image>(); bg.color = Night; bg.raycastTarget = true;
            var line = UIRoot.Rect(_card, "Filo", new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 1)); line.gameObject.AddComponent<Image>().color = Gold;
            Text T(float x, float y, float w, float h, Color c, TextAnchor a) { var t = UIRoot.Label(_card, "", new Vector2(0, 1), new Vector2(x, y), a, c); t.rectTransform.pivot = new Vector2(0, 1); t.rectTransform.anchoredPosition = new Vector2(x, y); t.rectTransform.sizeDelta = new Vector2(w, h); t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; return t; }
            _title = T(6, -3, CW - 54, 11, Gold, TextAnchor.UpperLeft); _body = T(6, -15, CW - 12, 56, Ink, TextAnchor.UpperLeft); _info = T(6, -60, CW - 12, 22, Soft, TextAnchor.UpperLeft);
            var go = UIRoot.Rect(_card, "Abrir", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-3, -2), new Vector2(42, 12)); go.gameObject.AddComponent<Image>().color = new Color32(0x7a, 0x52, 0x1e, 0xff); _openText = UIRoot.Label(go, "Abrir", new Vector2(0.5f, 0.5f), new Vector2(0, 0), TextAnchor.MiddleCenter, Ink); Click(go, Whole);
            for (int i = 0; i < Most; i++)
            {
                int n = i; var r = UIRoot.Rect(_card, "Cosa" + i, new Vector2(0, 1), new Vector2(0, 1), new Vector2(6 + i % PerRow * 17.7f, -16 - i / PerRow * 21), new Vector2(16.5f, 19)); var f = r.gameObject.AddComponent<Image>(); f.color = Plain;
                var ic = UIRoot.Img(r, null, false); ic.preserveAspect = true; var ir = ic.rectTransform; ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 1); ir.pivot = new Vector2(0.5f, 1); ir.anchoredPosition = new Vector2(0, -1); ir.sizeDelta = new Vector2(13, 13);
                var c = UIRoot.Label(r, "", new Vector2(1, 0), new Vector2(0, -1), TextAnchor.LowerRight, Ink); _cells.Add((r, f, ic, c)); Click(r, () => Pick(n));
            }
            for (int i = 0; i < All.Length; i++)
            {
                float x = (i - (All.Length - 1) / 2f) * step; var t = new Tab { id = All[i].id, name = All[i].name }; t.btn = button(root, t.id, new Vector2(0.5f, 1), new Vector2(x, -31 * _k), 58 * _k); t.back = t.btn.GetComponent<Image>();
                var under = Unit(root, "Nombre_" + t.id, new Vector2(0.5f, 1), x, -58 * _k, 2.1f * _k); under.sizeDelta = new Vector2(38, 10); t.label = UIRoot.Label(under, t.name, new Vector2(0.5f, 1), Vector2.zero, TextAnchor.UpperCenter, Ink); under.SetParent(t.btn.transform, true);
                t.badge = Unit(root, "Aviso_" + t.id, new Vector2(0.5f, 1), x + 21 * _k, -3 * _k, 2.1f * _k); t.badge.sizeDelta = new Vector2(12, 9); t.badge.gameObject.AddComponent<Image>().raycastTarget = false; t.count = UIRoot.Label(t.badge, "", new Vector2(0.5f, 0.5f), new Vector2(0, 0), TextAnchor.MiddleCenter, Color.white); t.badge.SetParent(t.btn.transform, true); _tabs.Add(t);
            }
            _card.gameObject.SetActive(false);
        }

        static void Click(RectTransform r, Action what) { var b = r.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.navigation = new Navigation { mode = Navigation.Mode.None }; b.onClick.AddListener(() => what()); }

        public TouchControls.Btn Button(string id) => _tabs.First(t => t.id == id).btn;

        /// <summary>A tab was tapped: true when its whole panel should open (second tap), false when the drawer was pulled instead.</summary>
        public bool Tapped(string id)
        {
            var t = _tabs.First(x => x.id == id); if (id == "summon" || (_open == t && _slide > 0.2f)) { Shut(); return true; }
            _open = _shown = t; _picked = -1; _until = Time.unscaledTime + 9f; Fill(); Sfx.Play("select", 0.6f); return false;
        }
        void Whole() { if (_open == null) return; var b = _open.btn; Shut(); b.Fire(); }
        public void Shut() { _open = null; }

        void Pick(int n)
        {
            if (_now == null || n >= _now.cells.Count) return; _until = Time.unscaledTime + 9f; var c = _now.cells[n]; if (_picked == n && c.tap != null) { c.tap(); Sfx.Play("confirm", 0.5f); _next = 0f; } else { _picked = n; Sfx.Play("select", 0.5f); } Paint();
        }

        void OnDisable() { _open = null; _slide = 0; if (_card) _card.gameObject.SetActive(false); }

        void Update()
        {
            var s = GameManager.State; if (s == null || _card == null) return; float now = Time.unscaledTime;
            if (now >= _next)
            {
                _next = now + 0.5f; if (_tabs.Count > 0) foreach (var t in _tabs)
                    {
                        if (t.id == "summon") t.btn.gameObject.SetActive(s.Has(Summoning.CurseFlag)); var (txt, hot) = News(t.id, s); if (txt == t.shown) continue; bool more = t.shown != "?" && hot; t.shown = txt;
                        t.badge.gameObject.SetActive(txt != ""); t.count.text = txt; t.badge.sizeDelta = new Vector2(Mathf.Max(10, t.count.preferredWidth + 5), 9); t.badge.GetComponent<Image>().color = hot ? new Color32(0xd8, 0x3a, 0x3a, 0xff) : new Color32(0x4a, 0x3e, 0x66, 0xff); if (more) t.btn.Bounce();
                    }
                if (_open != null) Fill();
            }
            if (_open != null && now > _until) _open = null;
            _slide = Mathf.MoveTowards(_slide, _open != null ? 1f : 0f, Time.unscaledDeltaTime / 0.16f); bool on = _slide > 0f; if (_card.gameObject.activeSelf != on) _card.gameObject.SetActive(on);
            if (on) { float e = 1f - Mathf.Pow(1f - _slide, 3f); _card.anchoredPosition = new Vector2(0, Mathf.Lerp(CH * _card.localScale.y, -84f * _k, e)); }
            foreach (var t in _tabs) t.label.color = t == _open ? Gold : Ink;
        }

        // ---------------------------------------------------------------- what each one holds
        static (string, bool) News(string id, PlayerState s)
        {
            switch (id)
            {
                case "bag": return (s.bag.Count > 0 ? s.bag.Count.ToString() : "", false);
                case "tree": return (s.SkillPoints > 0 ? "+" + s.SkillPoints : "", true);
                case "sheet": return (s.attrPoints > 0 ? "+" + s.attrPoints : "", true);
                case "journal": { var l = Hud.Goals(s); int done = l.Count(x => x.ready); return (done > 0 ? "!" : l.Count > 0 ? l.Count.ToString() : "", done > 0); }
                case "loadout": { int n = s.QuickReady(s.quick) ? s.quick == PlayerState.FlaskQuick ? s.Flasks : s.InBag(s.quick) : 0; return (n > 0 ? n.ToString() : "", false); }
                default: return ("", false);
            }
        }

        void Fill() { if (_shown == null || GameManager.State == null) return; _now = Look(_shown.id, GameManager.State); Paint(); }

        static Sprite IconOf(string id) { var a = GameAssets.I; if (a == null) return null; var m = CraftDB.Get(id); if (m != null) return a.MatIcon(m.icon); var it = ItemDB.Get(id); return it != null ? a.ItemIcon(it.icon) : null; }

        static Inside Look(string id, PlayerState s)
        {
            var x = new Inside(); var a = GameAssets.I;
            switch (id)
            {
                case "bag":
                    x.title = $"Bolsa · {s.coins} monedas";
                    foreach (var g in new[] { s.Weapon, s.Bow, s.ArmorItem }) if (g != null) x.cells.Add(new Cell { icon = a ? a.ItemIcon(g.icon) : null, frame = Gold, info = "Llevas puesto: " + UIRoot.Pretty(g.name) });
                    foreach (var b in s.bag.Where(b => CraftDB.Get(b.id) != null).OrderBy(b => CraftDB.Get(b.id).kind == MatKind.Healing ? 0 : CraftDB.Get(b.id).Consumable ? 1 : 2))
                    {
                        var m = CraftDB.Get(b.id); string what = b.id; bool use = s.QuickItems().Contains(what);
                        x.cells.Add(new Cell { icon = a ? a.MatIcon(m.icon) : null, count = b.n.ToString(), info = UIRoot.Pretty(m.name) + ". " + m.desc, verb = use ? "Toca otra vez para usarlo." : "", tap = use ? () => { s.quick = what; TouchControls.UseNow(); } : (Action)null });
                    }
                    if (x.cells.Count > Most) { int more = x.cells.Count - Most + 1; x.cells.RemoveRange(Most - 1, more); x.cells.Add(new Cell { icon = TouchIcons.Get("menu"), count = "+" + more, info = "Hay más cosas: toca Abrir." }); } break;
                case "tree":
                    {
                        int left = s.SkillPoints; x.title = left > 0 ? $"Árbol · {left} por gastar" : "Árbol de habilidades"; var all = SkillDB.For(s.classId);
                        foreach (var d in all.Where(d => SkillDB.CanLearn(s, d) == SkillDB.Why.Ok).Concat(all.Where(d => s.SkillRank(d.id) > 0 && SkillDB.CanLearn(s, d) != SkillDB.Why.Ok)).Concat(all.Where(d => s.SkillRank(d.id) == 0 && SkillDB.CanLearn(s, d) != SkillDB.Why.Ok).OrderBy(d => d.level)).Take(Most))
                        {
                            int r = s.SkillRank(d.id); bool can = SkillDB.CanLearn(s, d) == SkillDB.Why.Ok; x.cells.Add(new Cell { icon = SkillIcons.For(d), light = r > 0 || can ? 1f : 0.4f, frame = can ? Go : r > 0 ? Gold : Plain, count = r > 0 ? r.ToString() : "", info = UIRoot.Pretty(d.name) + (can ? " (puedes aprenderla). " : r > 0 ? ". " : $" (nivel {d.level}). ") + d.desc });
                        }
                        break;
                    }
                case "sheet":
                    x.title = $"{s.Class.shortName} · Nivel {s.level}"; x.lines.Add($"Vida {s.hp}/{s.maxHP}   Experiencia {s.xp}/{s.XpToNext}"); x.lines.Add($"Golpe {s.SwordDamage}   Flecha {s.ArrowDamage}   Crítico {Mathf.RoundToInt(s.CritChance * 100)}%"); x.lines.Add($"Arma: {UIRoot.Pretty(s.Weapon.name)}"); x.lines.Add(s.attrPoints > 0 ? $"Tienes {s.attrPoints} puntos para subir atributos." : "Sube de nivel para ganar puntos."); break;
                case "map":
                    {
                        x.title = "Mapa"; var q = QuestGuide.Tracked(s); x.lines.Add($"{UIRoot.Pretty(Seasons.Name)} · Día {s.day} · {DayNight.TimeText}"); if (q != null) x.lines.Add("Sigues: " + UIRoot.Pretty(q.title) + QuestGuide.Way()); x.lines.Add($"Regiones descubiertas: {s.flags.Count(f => f.StartsWith("region_"))}"); break;
                    }
                case "journal": { x.title = "Diario"; foreach (var l in Hud.Goals(s).Take(5)) x.lines.Add((l.ready ? "Listo: " : "- ") + l.text); if (x.lines.Count == 0) x.lines.Add("Sin encargos ahora mismo."); break; }
                case "loadout":
                    x.title = "Acceso rápido";
                    foreach (var i in s.QuickItems().Take(10)) { string what = i; bool flask = i == PlayerState.FlaskQuick; x.cells.Add(new Cell { icon = flask ? TouchIcons.Get("potion") : IconOf(i), frame = s.quick == i ? Gold : Plain, count = (flask ? s.Flasks : s.InBag(i)).ToString(), info = UIRoot.Pretty(PlayerController.QuickName(s, i)), verb = "Toca otra vez para ponerlo en el botón.", tap = () => s.quick = what }); }
                    while (x.cells.Count < 10) x.cells.Add(new Cell { light = 0f, info = "Hueco libre." });
                    for (int i = 0; i < 3; i++) { var d = i < s.abilitySlots.Count ? SkillDB.Get(s.abilitySlots[i]) : null; x.cells.Add(new Cell { icon = d != null ? SkillIcons.For(d) : null, count = (i + 1).ToString(), frame = d != null ? Gold : Plain, info = d != null ? UIRoot.Pretty(d.name) + ". " + d.desc : "Hueco de habilidad libre: se llena en Abrir." }); }
                    break;
                case "build": x.title = "Obrar"; foreach (var m in new[] { "madera", "madera_roble", "madera_pino", "piedra" }) if (CraftDB.Get(m) != null) x.cells.Add(new Cell { icon = IconOf(m), count = s.InBag(m).ToString(), light = s.InBag(m) > 0 ? 1f : 0.4f, info = UIRoot.Pretty(CraftDB.Get(m).name) + ". " + CraftDB.Get(m).source }); break;
            }
            return x;
        }

        void Paint()
        {
            _title.text = _now.title; _body.text = string.Join("\n", _now.lines); if (_picked >= _now.cells.Count) _picked = -1;
            for (int i = 0; i < _cells.Count; i++)
            {
                var (r, f, ic, n) = _cells[i]; bool on = i < _now.cells.Count; r.gameObject.SetActive(on); if (!on) continue; var c = _now.cells[i];
                f.color = i == _picked ? Color.white : c.frame; ic.sprite = c.icon; ic.enabled = c.icon != null; ic.color = new Color(1, 1, 1, c.light); n.text = c.count;
            }
            _info.text = _picked >= 0 ? _now.cells[_picked].info + (_now.cells[_picked].verb != "" ? " " + _now.cells[_picked].verb : "") : _now.cells.Count > 0 ? "Toca una cosa para ver qué es." : ""; _info.color = _picked >= 0 ? Ink : Soft;
        }
    }
}
