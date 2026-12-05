using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>Skill tree panel (H, 2026-11-30, second version), drawn like a constellation chart: three branches side by side
    /// (ACTIVAS, PASIVAS, UTILIDAD) hanging from their headers, nodes as circles joined by square elbows, and the three depths
    /// MESOS / TERMOS / EXOS marked by dashed lines. Below, the chosen node: name, rank, effect, what it is for, and why it is
    /// still closed. W/A/S/D move (up = the node it hangs from), Enter or a click learns a rank, 1/2/3 put a learned active
    /// on that key. Colours: actives red-orange, passives gold, utility teal; bright = learned, outlined = can be learned.</summary>
    public partial class WorldUI
    {
        const float SkW = 316, SkH = 176, RowY0 = -32, RowStep = 13.5f, NodeD = 10, ModD = 8, TreeX = 30, ColW = (SkW - TreeX - 6) / 3f;
        RectTransform _skills, _skTree;
        Text _skPoints, _skName, _skRank, _skDesc, _skUse, _skNeed, _skTitle;
        readonly List<SkNode> _skNodes = new List<SkNode>();
        string _skClass;
        int _skSel;
        static Sprite _circle;

        class SkNode
        {
            public SkillDef d;
            public Vector2 pos;
            public Image ring, fill, sel;
            public Text slot;
        }

        static readonly Color[] BranchCol =
        {
            new Color32(0xff, 0x7a, 0x4a, 0xff),     // activas
            new Color32(0xff, 0xc8, 0x5a, 0xff),     // pasivas
            new Color32(0x5a, 0xd8, 0xc8, 0xff),     // utilidad
        };
        static readonly Color LineCol = new Color(0.72f, 0.66f, 0.82f, 0.75f);

        static Sprite Circle()
        {
            if (_circle) return _circle;
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                    byte a = (byte)(Mathf.Clamp01(n / 2f - d) * 255);
                    px[y * n + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px); tex.Apply();
            _circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return _circle;
        }

        void BuildSkills()
        {
            _skills = Panel("Skills", new Vector2(SkW, SkH));
            var box = _skills.Find("Box");
            UIRoot.Backing(box, new Vector2(SkW, SkH));
            box.GetChild(box.childCount - 1).SetAsFirstSibling();
            _skTitle = Label(box, "HABILIDADES", new Vector2(0, 1), new Vector2(8, -4), TextAnchor.UpperLeft, SheetGold);
            _skPoints = Label(box, "", new Vector2(1, 1), new Vector2(-8, -4), TextAnchor.UpperRight, SheetGreen);
            _skTree = UIRoot.Rect(box, "Tree", new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(SkW, SkH));
            _skTree.pivot = new Vector2(0, 1);

            // the chosen node, under the chart
            var sep = UIRoot.Img(box, null, false); sep.color = LineCol;
            var sr = sep.rectTransform; sr.anchorMin = sr.anchorMax = new Vector2(0, 1); sr.pivot = new Vector2(0, 1);
            sr.anchoredPosition = new Vector2(6, -112); sr.sizeDelta = new Vector2(SkW - 12, 1);
            _skName = Label(box, "", new Vector2(0, 1), new Vector2(8, -115), TextAnchor.UpperLeft, SheetGold);
            _skRank = Label(box, "", new Vector2(1, 1), new Vector2(-8, -115), TextAnchor.UpperRight, Ink2);
            _skDesc = Label(box, "", new Vector2(0, 1), new Vector2(8, -126), TextAnchor.UpperLeft, Ink);
            _skUse = Label(box, "", new Vector2(0, 1), new Vector2(8, -137), TextAnchor.UpperLeft, Ink2);
            _skNeed = Label(box, "", new Vector2(0, 1), new Vector2(8, -161), TextAnchor.UpperLeft, UIRoot.Red);
            foreach (var t in new[] { _skName, _skDesc, _skUse, _skNeed }) { t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; }
            _skName.rectTransform.sizeDelta = new Vector2(200, 12);
            _skRank.rectTransform.sizeDelta = new Vector2(110, 12);
            _skDesc.rectTransform.sizeDelta = new Vector2(SkW - 16, 12);
            _skUse.rectTransform.sizeDelta = new Vector2(SkW - 16, 24);
            _skNeed.rectTransform.sizeDelta = new Vector2(150, 12);
            var hint = Label(box, "W/A/S/D mover · Enter aprender · 1 2 3 asignar · H cerrar", new Vector2(1, 1), new Vector2(-8, -161), TextAnchor.UpperRight, Ink2);
            hint.rectTransform.sizeDelta = new Vector2(170, 12);
            _skills.gameObject.SetActive(false);
        }

        static float RowY(int row) => RowY0 - row * RowStep - (row >= 2 ? 3 : 0) - (row >= 4 ? 3 : 0);

        /// <summary>Places the nodes of each branch as a tidy tree: leaves side by side, parents centred over their children.</summary>
        static Dictionary<string, Vector2> Layout(SkillDef[] tree)
        {
            var pos = new Dictionary<string, Vector2>();
            for (int b = 0; b < 3; b++)
            {
                var nodes = new List<SkillDef>();
                foreach (var d in tree) if (d.branch == b) nodes.Add(d);
                var kids = new Dictionary<string, List<SkillDef>>();
                foreach (var d in nodes) if (d.parent != null) { if (!kids.TryGetValue(d.parent, out var l)) kids[d.parent] = l = new List<SkillDef>(); l.Add(d); }
                var xs = new Dictionary<string, float>();
                float leaf = 0;
                float Place(SkillDef d)
                {
                    if (!kids.TryGetValue(d.id, out var ch) || ch.Count == 0) { xs[d.id] = leaf; leaf += 1; return xs[d.id]; }
                    float first = 0, last = 0;
                    for (int i = 0; i < ch.Count; i++) { float x = Place(ch[i]); if (i == 0) first = x; last = x; }
                    return xs[d.id] = (first + last) / 2f;
                }
                foreach (var d in nodes) if (d.parent == null) Place(d);
                float colW = ColW, x0 = TreeX + b * colW;
                float span = Mathf.Max(1, leaf - 1);
                float step = Mathf.Min(19f, (colW - 16) / span);
                float width = step * (leaf - 1);
                foreach (var d in nodes) pos[d.id] = new Vector2(x0 + colW / 2 - width / 2 + xs[d.id] * step, RowY(d.row));
            }
            return pos;
        }

        void BuildTreeNodes()
        {
            var s = GameManager.State;
            if (_skClass == s.classId && _skNodes.Count > 0) return;
            _skClass = s.classId;
            for (int i = _skTree.childCount - 1; i >= 0; i--) Destroy(_skTree.GetChild(i).gameObject);
            _skNodes.Clear();
            var tree = SkillDB.For(s.classId);
            var pos = Layout(tree);
            float colW = ColW;

            // branch headers and their trunk down to the roots (like the chart: a header bar, then a line to every root)
            for (int b = 0; b < 3; b++)
            {
                float cx = TreeX + b * colW + colW / 2;
                var h = Label(_skTree, SkillDB.BranchNames[b], new Vector2(0, 1), new Vector2(cx, -14), TextAnchor.UpperCenter, BranchCol[b]);
                h.rectTransform.sizeDelta = new Vector2(colW, 12);
                var roots = new List<float>();
                foreach (var d in tree) if (d.branch == b && d.parent == null) roots.Add(pos[d.id].x);
                if (roots.Count == 0) continue;
                float y = -24, minX = Mathf.Min(roots.ToArray()), maxX = Mathf.Max(roots.ToArray());
                Seg(new Vector2(Mathf.Min(minX, cx), y), new Vector2(Mathf.Max(maxX, cx), y));
                foreach (var x in roots) Seg(new Vector2(x, y), new Vector2(x, RowY(0) + NodeD / 2));
            }
            // depth bands
            Band(0, -24); Band(1, (RowY(1) + RowY(2)) / 2); Band(2, (RowY(3) + RowY(4)) / 2);
            // links: elbow from each parent down to its children
            var kids = new Dictionary<string, List<SkillDef>>();
            foreach (var d in tree) if (d.parent != null) { if (!kids.TryGetValue(d.parent, out var l)) kids[d.parent] = l = new List<SkillDef>(); l.Add(d); }
            foreach (var kv in kids)
            {
                Vector2 p = pos[kv.Key];
                float midY = p.y - NodeD / 2 - 2.5f;
                float minX = p.x, maxX = p.x;
                Seg(new Vector2(p.x, p.y - NodeD / 2), new Vector2(p.x, midY));
                foreach (var c in kv.Value)
                {
                    Vector2 q = pos[c.id];
                    minX = Mathf.Min(minX, q.x); maxX = Mathf.Max(maxX, q.x);
                    Seg(new Vector2(q.x, midY), new Vector2(q.x, q.y + NodeD / 2));
                }
                if (maxX - minX > 0.5f) Seg(new Vector2(minX, midY), new Vector2(maxX, midY));
            }
            // nodes
            foreach (var d in tree)
            {
                int k = _skNodes.Count;
                float size = d.kind == SkillKind.Mod ? ModD : NodeD;
                var n = new SkNode { d = d, pos = pos[d.id] };
                n.sel = Dot(n.pos, size + 5, Color.white);
                n.ring = Dot(n.pos, size, LineCol);
                n.fill = Dot(n.pos, size - 2.5f, Color.black);
                n.ring.raycastTarget = true;
                var trig = n.ring.gameObject.AddComponent<EventTrigger>();
                AddTrigger(trig, EventTriggerType.PointerEnter, () => SelectSkill(k));
                AddTrigger(trig, EventTriggerType.PointerClick, () => { SelectSkill(k); LearnSelected(); });
                if (d.kind == SkillKind.Active)
                {
                    n.slot = Label(_skTree, "", new Vector2(0, 1), n.pos + new Vector2(6, 5), TextAnchor.UpperLeft, SheetGreen);
                    n.slot.rectTransform.sizeDelta = new Vector2(10, 10);
                }
                _skNodes.Add(n);
            }
        }

        Image Dot(Vector2 at, float size, Color c)
        {
            var img = UIRoot.Img(_skTree, Circle(), false);
            img.color = c;
            var r = img.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = at; r.sizeDelta = new Vector2(size, size);
            return img;
        }

        void Band(int band, float y)
        {
            // dashed line across the chart, and its name on the left
            if (band > 0)
                for (float x = 6; x < SkW - 6; x += 6) Seg(new Vector2(x, y), new Vector2(Mathf.Min(x + 3, SkW - 6), y), new Color(0.6f, 0.55f, 0.7f, 0.45f));
            // the name of the depth in the left margin, under its line (like the chart)
            var t = Label(_skTree, $"{SkillDB.BandNames[band]}\nNV {SkillDB.BandLevel[band]}", new Vector2(0, 1), new Vector2(5, y - 2), TextAnchor.UpperLeft, new Color(0.62f, 0.58f, 0.7f, 0.9f));
            t.rectTransform.sizeDelta = new Vector2(TreeX - 6, 20); t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
        }

        void Seg(Vector2 a, Vector2 b) => Seg(a, b, LineCol);

        void Seg(Vector2 a, Vector2 b, Color c)
        {
            var img = UIRoot.Img(_skTree, null, false);
            img.color = c;
            var r = img.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1);
            float x0 = Mathf.Min(a.x, b.x), y0 = Mathf.Max(a.y, b.y);
            r.anchoredPosition = new Vector2(x0 - 0.5f, y0 + 0.5f);
            r.sizeDelta = new Vector2(Mathf.Max(1, Mathf.Abs(b.x - a.x) + 1), Mathf.Max(1, Mathf.Abs(b.y - a.y) + 1));
        }

        /// <summary>The skill tree is on screen (the touch pad then shows the keys 1 2 3 to assign actives).</summary>
        public static bool SkillsOpen => _i != null && _i._skills != null && _i._skills.gameObject.activeSelf;

        public static void ToggleSkills()
        {
            var ui = I;
            if (ui._skills.gameObject.activeSelf) { CloseAll(); return; }
            ui.BuildTreeNodes();
            Open(ui._skills);
            var s = GameManager.State;
            ui._skSel = 0;
            for (int i = 0; i < ui._skNodes.Count; i++) if (SkillDB.CanLearn(s, ui._skNodes[i].d) == SkillDB.Why.Ok) { ui._skSel = i; break; }
            ui.RefreshSkills();
        }

        void SelectSkill(int k)
        {
            if (k < 0 || k >= _skNodes.Count) return;
            if (k != _skSel) Sfx.Play("select", 0.5f);
            _skSel = k;
            RefreshSkills();
        }

        void LearnSelected()
        {
            var s = GameManager.State;
            if (_skSel >= _skNodes.Count) return;
            var d = _skNodes[_skSel].d;
            if (SkillDB.CanLearn(s, d) != SkillDB.Why.Ok) { Sfx.Play("error"); return; }
            s.Learn(d.id);
            s.RecalcHP(false);
            var p = PlayerController.Current;
            if (p) { p.health.Init(s.maxHP, s.hp); Fx.Spawn(FxKind.Heal, p.Body); }
            Sfx.Jingle("levelup");
            string slot = d.kind == SkillKind.Active && s.abilitySlots.Contains(d.id) ? $" · TECLA {s.abilitySlots.IndexOf(d.id) + 1}" : "";
            UIRoot.Toast(d.name.ToUpperInvariant() + (d.maxRank > 1 ? $" {s.SkillRank(d.id)}/{d.maxRank}" : "") + " APRENDIDA" + slot, 2f);
            RefreshSkills();
        }

        void SkillsInput()
        {
            if (_skNodes.Count == 0) return;
            var cur = _skNodes[_skSel];
            int slot = GameInput.AbilitySlot;
            if (slot >= 0)
            {
                var s = GameManager.State;
                if (cur.d.kind == SkillKind.Active && s.SkillRank(cur.d.id) > 0) { s.AssignAbility(cur.d.id, slot); Sfx.Play("buy", 0.6f); UIRoot.Toast(cur.d.name.ToUpperInvariant() + " EN LA TECLA " + (slot + 1), 1.6f); RefreshSkills(); }
                else Sfx.Play("error");
                return;
            }
            if (GameInput.Confirm) { LearnSelected(); return; }
            int target = -1;
            if (GameInput.Up) target = cur.d.parent != null ? _skNodes.FindIndex(n => n.d.id == cur.d.parent) : Nearest(cur, 0, 1);
            else if (GameInput.Down) { target = _skNodes.FindIndex(n => n.d.parent == cur.d.id); if (target < 0) target = Nearest(cur, 0, -1); }
            else if (GameInput.Left) target = Nearest(cur, -1, 0);
            else if (GameInput.Right) target = Nearest(cur, 1, 0);
            if (target >= 0) SelectSkill(target);
        }

        /// <summary>The closest node in a direction (same row first for left / right).</summary>
        int Nearest(SkNode from, int dx, int dy)
        {
            int best = -1; float bd = float.MaxValue;
            for (int i = 0; i < _skNodes.Count; i++)
            {
                var n = _skNodes[i]; if (n == from) continue;
                Vector2 v = n.pos - from.pos;
                if (dx != 0 && Mathf.Sign(v.x) != dx || dx != 0 && Mathf.Abs(v.x) < 1f) continue;
                if (dy != 0 && (Mathf.Sign(v.y) != dy || Mathf.Abs(v.y) < 1f)) continue;
                float d = dx != 0 ? Mathf.Abs(v.x) + Mathf.Abs(v.y) * 3f : Mathf.Abs(v.y) + Mathf.Abs(v.x) * 2f;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        void RefreshSkills()
        {
            var s = GameManager.State;
            _skTitle.text = UIRoot.Pretty("HABILIDADES · " + s.Class.name);
            int pts = s.SkillPoints;
            _skPoints.text = UIRoot.Pretty(pts > 0 ? $"PUNTOS: {pts}" : "SIN PUNTOS");
            _skPoints.color = pts > 0 ? SheetGreen : Ink2;
            for (int i = 0; i < _skNodes.Count; i++)
            {
                var n = _skNodes[i];
                var c = BranchCol[n.d.branch];
                int r = s.SkillRank(n.d.id);
                var why = SkillDB.CanLearn(s, n.d);
                bool open = r == 0 && (why == SkillDB.Why.Ok || why == SkillDB.Why.Points);
                n.ring.color = r > 0 || open ? c : new Color(0.32f, 0.28f, 0.4f, 1f);
                n.fill.color = r >= n.d.maxRank ? c : r > 0 ? Color.Lerp(c, new Color(0.1f, 0.07f, 0.15f), 0.35f) : open ? new Color(0.16f, 0.12f, 0.24f) : new Color(0.07f, 0.05f, 0.1f);
                n.sel.enabled = i == _skSel;
                if (n.slot != null) { int k = s.abilitySlots.IndexOf(n.d.id); n.slot.text = k >= 0 && r > 0 ? (k + 1).ToString() : ""; }
            }
            var d = _skNodes[_skSel].d;
            int rank = s.SkillRank(d.id);
            string kind = d.kind == SkillKind.Active ? "ACTIVA" : d.kind == SkillKind.Mod ? "MEJORA" : d.branch == 2 ? "UTILIDAD" : "PASIVA";
            _skName.text = UIRoot.Pretty(d.name);
            _skName.color = BranchCol[d.branch];
            string extra = "";
            if (d.kind == SkillKind.Active)
            {
                var ab = PlayerAbilities.Current;
                float cd = ab != null ? ab.Cooldown(d) : d.ability.cd;
                extra = s.UsesMana ? $" · {cd:0.#} S · {PlayerAbilities.ManaCost(d)} MANÁ" : $" · {cd:0.#} S · {PlayerAbilities.StaminaCost(d):0} AGUANTE";
                int key = s.abilitySlots.IndexOf(d.id);
                if (key >= 0 && rank > 0) extra += $" · TECLA {key + 1}";
            }
            _skRank.text = UIRoot.Pretty($"{kind} · RANGO {rank}/{d.maxRank}{extra}");
            _skDesc.text = UIRoot.Pretty(d.desc + (d.kind == SkillKind.Active && d.maxRank > 1 ? " RANGO 2: +40% DE EFECTO." : ""));
            _skUse.text = UIRoot.Pretty(d.kind == SkillKind.Active ? PlayerAbilities.Scaling.Describe(s, d) + "\n" + (d.use ?? "") : d.use ?? "");
            switch (SkillDB.CanLearn(s, d))
            {
                case SkillDB.Why.Max: _skNeed.text = UIRoot.Pretty(d.kind == SkillKind.Active ? "DOMINADA · 1 2 3 PARA ASIGNAR" : "DOMINADA"); _skNeed.color = SheetGold; break;
                case SkillDB.Why.Level: _skNeed.text = UIRoot.Pretty($"NECESITAS NIVEL {d.level}"); _skNeed.color = UIRoot.Red; break;
                case SkillDB.Why.Needs:
                    var par = SkillDB.Get(d.parent);
                    _skNeed.text = UIRoot.Pretty("NECESITA: " + (par != null ? par.name.ToUpperInvariant() : "")); _skNeed.color = UIRoot.Red; break;
                case SkillDB.Why.Points: _skNeed.text = UIRoot.Pretty("SIN PUNTOS: +1 CADA 3 NIVELES Y POR JEFE"); _skNeed.color = Ink2; break;
                default: _skNeed.text = UIRoot.Pretty("ENTER: APRENDER"); _skNeed.color = SheetGreen; break;
            }
        }
    }
}
