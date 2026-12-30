using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>Skill tree panel (H). Third version (2026-12-07): one branch at a time behind three tabs (ACTIVAS, PASIVAS,
    /// UTILIDAD; R or a click changes it), every skill a 16x16 icon of its own (SkillArt), joined to the one it hangs from;
    /// the three depths marked by their level on the left. Under the tree only what matters: the icon, the name, its ranks,
    /// one line of what it does, and what it costs (actives). Lit = learned, grey = closed, a white frame = chosen, a green
    /// corner = you can learn it now, a number = its key. Arrows move, Enter or a click learns, 1 2 3 put an active on a key.</summary>
    public partial class WorldUI
    {
        const float SkW = 316, SkH = 176, TreeL = 26, SkIco = 16;
        RectTransform _skills, _skTree;
        Image _skIcon;
        Text _skPoints, _skName, _skRank, _skDesc, _skCost, _skNeed, _skTitle;
        readonly Image[] _skTab = new Image[3];
        readonly Text[] _skTabText = new Text[3];
        readonly List<SkNode> _skNodes = new List<SkNode>();
        readonly List<(Image img, string parent, string child)> _skLinks = new List<(Image, string, string)>();
        string _skClass;
        int _skSel, _skBranch = -1;
        static Sprite _circle;

        class SkNode
        {
            public SkillDef d;
            public Vector2 pos;
            public Image sel, back, icon, can;
            public Image[] pips;
            public Text slot;
        }

        static readonly Color[] BranchCol =
        {
            new Color32(0xff, 0x7a, 0x4a, 0xff),     // activas
            new Color32(0xff, 0xc8, 0x5a, 0xff),     // pasivas
            new Color32(0x5a, 0xd8, 0xc8, 0xff),     // utilidad
        };
        static readonly Color LineCol = new Color(0.5f, 0.45f, 0.6f, 0.7f);
        static readonly string[] TabNames = { "ACTIVAS", "PASIVAS", "UTILIDAD" };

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

        Image Box(Transform parent, Vector2 at, Vector2 size, Color c, Vector2? pivot = null)
        {
            var img = UIRoot.Img(parent, null, false);
            img.color = c;
            var r = img.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            r.anchoredPosition = at; r.sizeDelta = size;
            return img;
        }

        void BuildSkills()
        {
            _skills = Panel("Skills", new Vector2(SkW, SkH));
            var box = _skills.Find("Box");
            UIRoot.Backing(box, new Vector2(SkW, SkH));
            box.GetChild(box.childCount - 1).SetAsFirstSibling();
            _skTitle = Label(box, "HABILIDADES", new Vector2(0, 1), new Vector2(8, -4), TextAnchor.UpperLeft, SheetGold);
            _skPoints = Label(box, "", new Vector2(1, 1), new Vector2(-20, -4), TextAnchor.UpperRight, SheetGreen);
            // the tabs of the branches
            float tw = (SkW - 16) / 3f;
            for (int b = 0; b < 3; b++)
            {
                int k = b;
                _skTab[b] = Box(box, new Vector2(8 + tw * b + 1, -16), new Vector2(tw - 2, 11), new Color(0, 0, 0, 0.35f), new Vector2(0, 1));
                _skTab[b].raycastTarget = true;
                var trig = _skTab[b].gameObject.AddComponent<EventTrigger>();
                AddTrigger(trig, EventTriggerType.PointerClick, () => { ShowBranch(k, true); Sfx.Play("select", 0.5f); });
                _skTabText[b] = Label(box, TabNames[b], new Vector2(0, 1), new Vector2(8 + tw * b + tw / 2, -17), TextAnchor.UpperCenter, BranchCol[b]);
                _skTabText[b].rectTransform.sizeDelta = new Vector2(tw, 12);
            }
            _skTree = UIRoot.Rect(box, "Tree", new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(SkW, SkH));
            _skTree.pivot = new Vector2(0, 1);

            // the chosen skill, under the tree: icon, name and ranks, what it does, what it costs
            Box(box, new Vector2(6, -137), new Vector2(SkW - 12, 1), LineCol, new Vector2(0, 1));
            var plate = Box(box, new Vector2(8, -141), new Vector2(20, 20), new Color(0, 0, 0, 0.35f), new Vector2(0, 1));
            _skIcon = UIRoot.Img(box, null, false);
            var ir = _skIcon.rectTransform; ir.anchorMin = ir.anchorMax = new Vector2(0, 1); ir.pivot = new Vector2(0, 1);
            ir.anchoredPosition = new Vector2(10, -143); ir.sizeDelta = new Vector2(SkIco, SkIco);
            _skName = Label(box, "", new Vector2(0, 1), new Vector2(32, -140), TextAnchor.UpperLeft, SheetGold);
            _skRank = Label(box, "", new Vector2(1, 1), new Vector2(-8, -140), TextAnchor.UpperRight, Ink2);
            _skDesc = Label(box, "", new Vector2(0, 1), new Vector2(32, -151), TextAnchor.UpperLeft, Ink);
            _skCost = Label(box, "", new Vector2(0, 1), new Vector2(32, -162), TextAnchor.UpperLeft, Ink2);
            _skNeed = Label(box, "", new Vector2(1, 1), new Vector2(-8, -162), TextAnchor.UpperRight, UIRoot.Red);
            _skName.rectTransform.sizeDelta = new Vector2(190, 12);
            _skRank.rectTransform.sizeDelta = new Vector2(90, 12);
            _skDesc.rectTransform.sizeDelta = new Vector2(SkW - 40, 12);
            _skCost.rectTransform.sizeDelta = new Vector2(150, 12);
            _skNeed.rectTransform.sizeDelta = new Vector2(130, 12);
            _skills.gameObject.SetActive(false);
        }

        static float RowY(int row) => -38 - row * 17 - (row >= 2 ? 2 : 0) - (row >= 4 ? 2 : 0);

        /// <summary>Places the nodes of one branch as a tidy tree: leaves side by side, parents centred over their children.</summary>
        static Dictionary<string, Vector2> Layout(SkillDef[] tree, int branch)
        {
            var pos = new Dictionary<string, Vector2>();
            var nodes = new List<SkillDef>();
            foreach (var d in tree) if (d.branch == branch) nodes.Add(d);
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
            foreach (var d in nodes) if (d.parent == null) { Place(d); leaf += 0.4f; }      // a little air between the roots' trees
            float w = SkW - TreeL - 14;
            float span = Mathf.Max(1, leaf - 1.4f);
            float step = Mathf.Min(26f, w / span);
            float width = step * span;
            foreach (var d in nodes) pos[d.id] = new Vector2(TreeL + 4 + (w - width) / 2 + xs[d.id] * step, RowY(d.row));
            return pos;
        }

        void BuildTreeNodes()
        {
            var s = GameManager.State;
            if (_skClass == s.classId && _skNodes.Count > 0 && _skBranch >= 0) return;
            _skClass = s.classId;
            if (_skBranch < 0) _skBranch = 0;
            ShowBranch(_skBranch, false);
        }

        void ShowBranch(int branch, bool selectFirst)
        {
            var s = GameManager.State;
            _skBranch = (branch + 3) % 3;
            for (int i = _skTree.childCount - 1; i >= 0; i--) Destroy(_skTree.GetChild(i).gameObject);
            _skNodes.Clear(); _skLinks.Clear();
            var tree = SkillDB.For(s.classId);
            var pos = Layout(tree, _skBranch);

            // the depths: a faint line and the level they open at
            for (int band = 0; band < 3; band++)
            {
                float y = band == 0 ? RowY(0) + 10 : (RowY(band * 2 - 1) + RowY(band * 2)) / 2;
                if (band > 0) for (float x = TreeL; x < SkW - 8; x += 6) Box(_skTree, new Vector2(x, y), new Vector2(3, 1), new Color(0.6f, 0.55f, 0.7f, 0.3f), new Vector2(0, 0.5f));
                var t = Label(_skTree, "NV" + SkillDB.BandLevel[band], new Vector2(0, 1), new Vector2(6, y - 3), TextAnchor.UpperLeft, new Color(0.62f, 0.58f, 0.7f, 0.85f));
                t.rectTransform.sizeDelta = new Vector2(TreeL - 6, 12);
            }
            // links: an elbow from each parent down to its children (lit when the child is learned)
            foreach (var d in tree)
            {
                if (d.branch != _skBranch || d.parent == null || !pos.ContainsKey(d.parent)) continue;
                Vector2 p = pos[d.parent], q = pos[d.id];
                float midY = q.y + SkIco / 2 + 3;
                if (midY > p.y - SkIco / 2) midY = (p.y + q.y) / 2;
                AddLink(new Vector2(p.x, p.y - SkIco / 2), new Vector2(p.x, midY), d);
                AddLink(new Vector2(p.x, midY), new Vector2(q.x, midY), d);
                AddLink(new Vector2(q.x, midY), new Vector2(q.x, q.y + SkIco / 2), d);
            }
            // the nodes
            foreach (var d in tree)
            {
                if (d.branch != _skBranch) continue;
                int k = _skNodes.Count;
                var n = new SkNode { d = d, pos = pos[d.id] };
                n.sel = Box(_skTree, n.pos, new Vector2(SkIco + 4, SkIco + 4), Color.white);
                n.back = Box(_skTree, n.pos, new Vector2(SkIco + 2, SkIco + 2), new Color(0.05f, 0.04f, 0.08f, 1f));
                n.icon = UIRoot.Img(_skTree, SkillIcons.For(d), false);
                var icr = n.icon.rectTransform; icr.anchorMin = icr.anchorMax = new Vector2(0, 1); icr.pivot = new Vector2(0.5f, 0.5f);
                icr.anchoredPosition = n.pos; icr.sizeDelta = new Vector2(SkIco, SkIco);
                n.icon.raycastTarget = true;
                var trig = n.icon.gameObject.AddComponent<EventTrigger>();
                AddTrigger(trig, EventTriggerType.PointerEnter, () => SelectSkill(k));
                AddTrigger(trig, EventTriggerType.PointerClick, () => { SelectSkill(k); LearnSelected(); });
                n.can = Box(_skTree, n.pos + new Vector2(SkIco / 2 - 1, SkIco / 2 - 1), new Vector2(3, 3), SheetGreen);
                if (d.maxRank > 1)
                {
                    n.pips = new Image[d.maxRank];
                    for (int r = 0; r < d.maxRank; r++)
                        n.pips[r] = Box(_skTree, n.pos + new Vector2((r - (d.maxRank - 1) / 2f) * 3f, -SkIco / 2 - 2), new Vector2(2, 2), Color.gray);
                }
                if (d.kind == SkillKind.Active)
                {
                    n.slot = Label(_skTree, "", new Vector2(0, 1), n.pos + new Vector2(SkIco / 2 + 1, SkIco / 2 + 3), TextAnchor.UpperLeft, SheetGreen);
                    n.slot.rectTransform.sizeDelta = new Vector2(10, 10);
                }
                _skNodes.Add(n);
            }
            if (selectFirst || _skSel >= _skNodes.Count)
            {
                _skSel = 0;
                for (int i = 0; i < _skNodes.Count; i++) if (SkillDB.CanLearn(s, _skNodes[i].d) == SkillDB.Why.Ok) { _skSel = i; break; }
            }
            RefreshSkills();
        }

        void AddLink(Vector2 a, Vector2 b, SkillDef child)
        {
            var img = UIRoot.Img(_skTree, null, false);
            var r = img.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1);
            float x0 = Mathf.Min(a.x, b.x), y0 = Mathf.Max(a.y, b.y);
            r.anchoredPosition = new Vector2(x0 - 0.5f, y0 + 0.5f);
            r.sizeDelta = new Vector2(Mathf.Max(1, Mathf.Abs(b.x - a.x) + 1), Mathf.Max(1, Mathf.Abs(b.y - a.y) + 1));
            img.color = LineCol;
            _skLinks.Add((img, child.parent, child.id));
        }

        /// <summary>The skill tree is on screen (the touch pad then shows the keys 1 2 3 to assign actives).</summary>
        public static bool SkillsOpen => _i != null && _i._skills != null && _i._skills.gameObject.activeSelf;

        public static void ToggleSkills()
        {
            var ui = I;
            if (ui._skills.gameObject.activeSelf) { CloseAll(); return; }
            var s = GameManager.State;
            // open on the branch with something to learn (or where you were)
            int branch = ui._skBranch < 0 ? 0 : ui._skBranch;
            if (s.SkillPoints > 0)
                foreach (var d in SkillDB.For(s.classId)) if (SkillDB.CanLearn(s, d) == SkillDB.Why.Ok) { branch = d.branch; break; }
            ui._skClass = s.classId;
            Open(ui._skills);
            ui.ShowBranch(branch, true);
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
            UIRoot.Toast(d.name.ToUpperInvariant() + (d.maxRank > 1 ? $" {s.SkillRank(d.id)}/{d.maxRank}" : "") + slot, 2f);
            RefreshSkills();
        }

        void SkillsInput()
        {
            if (GameInput.Cycle) { ShowBranch(_skBranch + 1, true); Sfx.Play("select", 0.5f); return; }
            if (_skNodes.Count == 0) return;
            var cur = _skNodes[_skSel];
            int slot = GameInput.AbilitySlot;
            if (slot >= 0)
            {
                var s = GameManager.State;
                if (cur.d.kind == SkillKind.Active && s.SkillRank(cur.d.id) > 0) { s.AssignAbility(cur.d.id, slot); Sfx.Play("buy", 0.6f); UIRoot.Toast(cur.d.name.ToUpperInvariant() + " · TECLA " + (slot + 1), 1.6f); RefreshSkills(); }
                else Sfx.Play("error");
                return;
            }
            if (GameInput.Confirm) { LearnSelected(); return; }
            int target = -1;
            if (GameInput.Up) target = cur.d.parent != null ? _skNodes.FindIndex(n => n.d.id == cur.d.parent) : Nearest(cur, 0, 1);
            else if (GameInput.Down) { target = _skNodes.FindIndex(n => n.d.parent == cur.d.id); if (target < 0) target = Nearest(cur, 0, -1); }
            else if (GameInput.Left) { target = Nearest(cur, -1, 0); if (target < 0) { ShowBranch(_skBranch - 1, true); return; } }
            else if (GameInput.Right) { target = Nearest(cur, 1, 0); if (target < 0) { ShowBranch(_skBranch + 1, true); return; } }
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
            _skPoints.text = UIRoot.Pretty(pts > 0 ? $"{pts} PUNTOS" : "SIN PUNTOS");
            _skPoints.color = pts > 0 ? SheetGreen : Ink2;
            // the tabs: the chosen one lit; a green dot where there is something to learn
            for (int b = 0; b < 3; b++)
            {
                bool learnable = false;
                if (pts > 0) foreach (var d in SkillDB.For(s.classId)) if (d.branch == b && SkillDB.CanLearn(s, d) == SkillDB.Why.Ok) { learnable = true; break; }
                var c = BranchCol[b];
                _skTab[b].color = b == _skBranch ? new Color(c.r * 0.35f, c.g * 0.35f, c.b * 0.35f, 0.95f) : new Color(0, 0, 0, 0.3f);
                _skTabText[b].color = b == _skBranch ? c : new Color(c.r * 0.6f, c.g * 0.6f, c.b * 0.6f);
                _skTabText[b].text = UIRoot.Pretty(TabNames[b] + (learnable ? " +" : ""));
            }
            foreach (var (img, parent, child) in _skLinks)
                img.color = s.SkillRank(child) > 0 ? BranchCol[_skBranch] : s.SkillRank(parent) > 0 ? new Color(0.75f, 0.7f, 0.85f, 0.8f) : LineCol;
            for (int i = 0; i < _skNodes.Count; i++)
            {
                var n = _skNodes[i];
                int r = s.SkillRank(n.d.id);
                var why = SkillDB.CanLearn(s, n.d);
                bool open = why == SkillDB.Why.Ok || (why == SkillDB.Why.Points && r == 0);
                n.icon.color = r > 0 ? Color.white : open ? new Color(0.72f, 0.72f, 0.78f) : new Color(0.28f, 0.27f, 0.33f);
                n.back.color = r >= n.d.maxRank ? BranchCol[n.d.branch] : r > 0 ? Color.Lerp(BranchCol[n.d.branch], Color.black, 0.5f) : new Color(0.05f, 0.04f, 0.08f, 1f);
                n.sel.enabled = i == _skSel;
                n.can.enabled = why == SkillDB.Why.Ok;
                if (n.pips != null) for (int k = 0; k < n.pips.Length; k++) n.pips[k].color = k < r ? SheetGold : new Color(0.25f, 0.22f, 0.3f);
                if (n.slot != null) { int k = s.abilitySlots.IndexOf(n.d.id); n.slot.text = k >= 0 && r > 0 ? (k + 1).ToString() : ""; }
            }
            if (_skNodes.Count == 0) return;
            var sel = _skNodes[_skSel].d;
            int rank = s.SkillRank(sel.id);
            _skName.text = UIRoot.Pretty(sel.name);
            _skName.color = BranchCol[sel.branch];
            _skIcon.sprite = SkillIcons.For(sel); _skIcon.color = Color.white;
            _skRank.text = $"{rank}/{sel.maxRank}";
            _skRank.color = rank >= sel.maxRank ? SheetGold : Ink2;
            _skDesc.text = UIRoot.Pretty(ShortDesc(sel));
            string cost = "";
            if (sel.kind == SkillKind.Active)
            {
                var ab = PlayerAbilities.Current;
                float cd = ab != null ? ab.Cooldown(sel) : sel.ability.cd;
                cost = s.UsesMana ? $"{cd:0.#} S · {PlayerAbilities.ManaCost(sel)} MANÁ" : $"{cd:0.#} S · {PlayerAbilities.StaminaCost(sel):0} AGUANTE";
                int key = s.abilitySlots.IndexOf(sel.id);
                if (key >= 0 && rank > 0) cost += $" · TECLA {key + 1}";
            }
            else if (sel.proc != null) cost = sel.proc.when == ProcWhen.Aura ? "AURA" : "AUTOMÁTICA";
            else cost = sel.kind == SkillKind.Mod ? "MEJORA" : "PASIVA";
            _skCost.text = UIRoot.Pretty(cost);
            switch (SkillDB.CanLearn(s, sel))
            {
                case SkillDB.Why.Max: _skNeed.text = UIRoot.Pretty(sel.kind == SkillKind.Active ? "1 2 3: TECLA" : "DOMINADA"); _skNeed.color = SheetGold; break;
                case SkillDB.Why.Level: _skNeed.text = UIRoot.Pretty($"NIVEL {sel.level}"); _skNeed.color = UIRoot.Red; break;
                case SkillDB.Why.Needs:
                    var par = SkillDB.Get(sel.parent);
                    _skNeed.text = UIRoot.Pretty("ANTES: " + (par != null ? par.name.ToUpperInvariant() : "")); _skNeed.color = UIRoot.Red; break;
                case SkillDB.Why.Points: _skNeed.text = UIRoot.Pretty("SIN PUNTOS"); _skNeed.color = Ink2; break;
                default: _skNeed.text = UIRoot.Pretty("ENTER: APRENDER"); _skNeed.color = SheetGreen; break;
            }
        }

        /// <summary>One short line: the first sentence of the description (actives and passives), without the "per rank".</summary>
        static string ShortDesc(SkillDef d)
        {
            string t = d.desc ?? "";
            int cut = t.IndexOf(": ");
            if (d.kind == SkillKind.Active && t.Length > 46 && cut > 0 && cut < 40) t = t.Substring(0, cut) + ".";
            t = t.Replace(" POR RANGO", "");
            if (t.Length > 52) { int sp = t.LastIndexOf(' ', 50); t = t.Substring(0, sp > 0 ? sp : 50) + "..."; }
            return t;
        }
    }
}
