using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>Inventory (I): equipped weapon / bow / armour, a grid of everything you own, details with a comparison
    /// against what you wear, Enter to equip. Also the blacksmith's shop (anvils) that sells weapons and armour.</summary>
    public partial class WorldUI
    {
        RectTransform _inv;
        readonly List<Image> _invSlots = new List<Image>(), _invIcons = new List<Image>();
        readonly List<Text> _invMarks = new List<Text>();
        Image[] _eqIcons = new Image[3];
        Image _detIcon, _durFill, _tabEquip, _tabBag, _tabKeys;
        RectTransform _durTrack;
        Text _detName, _detInfo, _detStats, _detDesc, _invHint, _durText, _tabEquipText, _tabBagText, _tabKeysText;
        int _invIndex, _invPage;          // page 0 equipment, 1 bag (materials and consumables)
        List<string> _invItems = new List<string>();
        readonly List<Text> _invCounts = new List<Text>();
        const int Cols = 6, Rows = 4;
        // layout (2026-11-28 redesign): tabs on top, what you wear + the grid on the left, a framed detail card on the right.
        // Every text has a fixed box that wraps and truncates, so nothing spills over its neighbour any more.
        const float InvW = 300, InvH = 168, DetX = 152, DetY = -23, DetW = 140, DetH = 128, DetPad = 5;

        static readonly Color Good = new Color32(0x8e, 0xe0, 0x7a, 0xff), Bad = new Color32(0xff, 0x7a, 0x7a, 0xff);
        static readonly Color Soft = new Color32(0xa9, 0xa3, 0xb8, 0xff);
        static readonly Color InvGold = new Color32(0xff, 0xc8, 0x5a, 0xff);

        /// <summary>A label held inside a fixed box: wraps to its width and drops whatever does not fit its height.</summary>
        static Text BoxLabel(Transform p, Vector2 pos, Vector2 size, Color c, TextAnchor al = TextAnchor.UpperLeft)
        {
            var l = Label(p, "", new Vector2(0, 1), pos, al, c);
            l.rectTransform.pivot = new Vector2(0, 1);
            l.rectTransform.sizeDelta = size;
            l.horizontalOverflow = HorizontalWrapMode.Wrap;
            l.verticalOverflow = VerticalWrapMode.Truncate;
            return l;
        }

        static Image Fill(Transform p, string name, Vector2 pos, Vector2 size, Color c)
        {
            var rt = UIRoot.Rect(p, name, new Vector2(0, 1), new Vector2(0, 1), pos, size);
            var im = rt.gameObject.AddComponent<Image>(); im.color = c; im.raycastTarget = false;
            return im;
        }

        void BuildInventory()
        {
            _inv = Panel("Inventory", new Vector2(InvW, InvH));
            var box = _inv.Find("Box");

            // ---------------------------------------------------------- tabs
            _tabEquip = Fill(box, "TabEquip", new Vector2(8, -5), new Vector2(54, 13), Color.clear);
            _tabEquipText = Label(_tabEquip.transform, "Equipo", new Vector2(0.5f, 0.5f), new Vector2(0, 5), TextAnchor.MiddleCenter, Ink);
            _tabBag = Fill(box, "TabBag", new Vector2(64, -5), new Vector2(54, 13), Color.clear);
            _tabBagText = Label(_tabBag.transform, "Bolsa", new Vector2(0.5f, 0.5f), new Vector2(0, 5), TextAnchor.MiddleCenter, Ink);
            _tabKeys = Fill(box, "TabKeys", new Vector2(120, -5), new Vector2(54, 13), Color.clear);
            _tabKeysText = Label(_tabKeys.transform, "Clave", new Vector2(0.5f, 0.5f), new Vector2(0, 5), TextAnchor.MiddleCenter, Ink);
            Fill(box, "Rule", new Vector2(8, -19), new Vector2(InvW - 16, 1), new Color(1f, 0.78f, 0.35f, 0.35f));

            // ---------------------------------------------------------- what you wear (labels under the slots)
            for (int i = 0; i < 3; i++)
            {
                float x = 12 + i * 46;
                var s = SlotImg(box, new Vector2(x, -23), false);
                _eqIcons[i] = Icon(s);
            }

            // ---------------------------------------------------------- the grid
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                {
                    var s = SlotImg(box, new Vector2(8 + c * 23, -57 - r * 23), false);
                    _invSlots.Add(s);
                    _invIcons.Add(Icon(s));
                    _invMarks.Add(UIRoot.Label(s.transform, "", new Vector2(1, 1), new Vector2(0, 1), TextAnchor.UpperRight, InvGold));
                    _invCounts.Add(UIRoot.Label(s.transform, "", new Vector2(1, 0), new Vector2(1, -1), TextAnchor.LowerRight, UIRoot.Cream));
                }

            // ---------------------------------------------------------- detail card
            var det = Fill(box, "Details", new Vector2(DetX, DetY), new Vector2(DetW, DetH), new Color(0.03f, 0.02f, 0.07f, 0.55f)).transform;
            Fill(det, "Edge", new Vector2(0, 0), new Vector2(DetW, 1), new Color(1f, 0.78f, 0.35f, 0.3f));
            var iconBg = Fill(det, "IconBg", new Vector2(DetPad, -DetPad), new Vector2(34, 34), new Color(1f, 1f, 1f, 0.06f));
            _detIcon = UIRoot.Img(iconBg.transform, null, false);
            _detIcon.rectTransform.sizeDelta = new Vector2(32, 32);
            float tx = DetPad + 39, tw = DetW - tx - DetPad;
            _detName = BoxLabel(det, new Vector2(tx, -DetPad), new Vector2(tw, 23), UIRoot.Cream);
            _detInfo = BoxLabel(det, new Vector2(tx, -DetPad - 23), new Vector2(tw, 12), Soft);
            Fill(det, "Rule", new Vector2(DetPad, -43), new Vector2(DetW - DetPad * 2, 1), new Color(1f, 1f, 1f, 0.12f));
            _detStats = BoxLabel(det, new Vector2(DetPad, -46), new Vector2(DetW - DetPad * 2, 47), UIRoot.Cream);
            _durText = BoxLabel(det, new Vector2(DetPad, -94), new Vector2(64, 12), Soft);
            _durTrack = Fill(det, "Dur", new Vector2(DetPad + 66, -98), new Vector2(DetW - DetPad * 2 - 66, 4), new Color(0.04f, 0.03f, 0.08f, 0.95f)).rectTransform;
            _durFill = UIRoot.Img(_durTrack, null, false);
            var fr = _durFill.rectTransform; fr.anchorMin = Vector2.zero; fr.anchorMax = new Vector2(0, 1); fr.pivot = new Vector2(0, 0.5f);
            fr.anchoredPosition = Vector2.zero; fr.sizeDelta = Vector2.zero;
            _detDesc = BoxLabel(det, new Vector2(DetPad, -106), new Vector2(DetW - DetPad * 2, 22), Soft);

            // ---------------------------------------------------------- footer
            _invHint = Label(box, "", new Vector2(0.5f, 0), new Vector2(0, 4), TextAnchor.LowerCenter, Soft);
            _invHint.rectTransform.sizeDelta = new Vector2(InvW - 16, 12);
            _invHint.horizontalOverflow = HorizontalWrapMode.Wrap; _invHint.verticalOverflow = VerticalWrapMode.Truncate;
        }

        void SetTabs()
        {
            var on = new Color(1f, 0.78f, 0.35f, 0.28f); var off = new Color(1f, 1f, 1f, 0.04f);
            _tabEquip.color = _invPage == 0 ? on : off; _tabEquipText.color = _invPage == 0 ? InvGold : Soft;
            _tabBag.color = _invPage == 1 ? on : off; _tabBagText.color = _invPage == 1 ? InvGold : Soft;
            _tabKeys.color = _invPage == 2 ? on : off; _tabKeysText.color = _invPage == 2 ? InvGold : Soft;
        }

        /// <summary>Durability row: "Estado 62/80" and a bar that goes from red to green; hidden for bag items.</summary>
        void SetDurability(int dur, int max, bool broken)
        {
            bool show = max > 0;
            _durText.text = show ? (broken ? "ROTA" : $"Estado {dur}/{max}") : "";
            _durText.color = broken ? Bad : Soft;
            _durTrack.gameObject.SetActive(show);
            if (!show) return;
            float k = Mathf.Clamp01(dur / (float)max);
            _durFill.color = Color.Lerp(Bad, Good, k);
            _durFill.rectTransform.sizeDelta = new Vector2(_durTrack.sizeDelta.x * k, 0);
        }

        Image SlotImg(Transform parent, Vector2 pos, bool sel)
        {
            var a = GameAssets.I;
            var rt = UIRoot.Rect(parent, "Slot", new Vector2(0, 1), new Vector2(0, 1), pos, new Vector2(20, 20));
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = a ? (sel ? a.flatSlotSelected : a.flatSlot) : null; im.type = Image.Type.Sliced;
            if (im.sprite == null) im.color = new Color(1, 1, 1, 0.15f);
            return im;
        }

        static Image Icon(Image slot)
        {
            var ic = UIRoot.Img(slot.transform, null, false);
            ic.rectTransform.sizeDelta = new Vector2(16, 16);
            return ic;
        }

        public static void ToggleInventory()
        {
            if (I._inv.gameObject.activeSelf) { CloseAll(); return; }
            Open(I._inv);
            I.RefreshInventory();
        }

        void RefreshInventory()
        {
            if (_invPage == 1) { RefreshBag(); return; }
            if (_invPage == 2) { RefreshKeys(); return; }
            SetTabs();
            foreach (var c in _invCounts) c.text = "";
            var s = GameManager.State; var a = GameAssets.I;
            _invItems = new List<string> { s.weapon, s.bow, s.armor };
            _invItems.AddRange(s.inventory.Where(id => ItemDB.Get(id) != null)
                .OrderBy(id => (int)ItemDB.Get(id).slot).ThenByDescending(id => (int)ItemDB.Get(id).rarity));
            _invIndex = Mathf.Clamp(_invIndex, 0, Mathf.Max(0, Mathf.Min(_invItems.Count, Cols * Rows) - 1));
            var eq = new[] { s.Weapon, s.Bow, s.ArmorItem };
            for (int i = 0; i < 3; i++)
            {
                _eqIcons[i].sprite = a ? a.ItemIcon(eq[i].icon) : null; _eqIcons[i].color = Color.white;
                _eqIcons[i].transform.parent.GetComponent<Image>().color = eq[i].rarity == Rarity.Common ? Color.white : eq[i].RarityColor;
            }
            for (int k = 0; k < _invSlots.Count; k++)
            {
                var it = k < _invItems.Count ? ItemDB.Get(_invItems[k]) : null;
                _invIcons[k].sprite = it != null && a ? a.ItemIcon(it.icon) : null;
                _invIcons[k].rectTransform.sizeDelta = new Vector2(16, 16);
                _invIcons[k].color = it != null ? Color.white : Color.clear;
                _invSlots[k].sprite = a ? (k == _invIndex ? a.flatSlotSelected : a.flatSlot) : null;
                _invSlots[k].color = it != null ? Color.Lerp(Color.white, it.RarityColor, it.rarity == Rarity.Common ? 0f : 0.55f) : new Color(1, 1, 1, 0.5f);
                _invMarks[k].text = k < 3 ? "E" : "";
            }
            ShowDetails(_invIndex < _invItems.Count ? ItemDB.Get(_invItems[_invIndex]) : null, _invIndex < 3);
        }

        void ShowDetails(ItemDef it, bool equipped)
        {
            var a = GameAssets.I;
            if (it == null) { _detName.text = _detInfo.text = _detStats.text = _detDesc.text = ""; _detIcon.color = Color.clear; SetDurability(0, 0, false); _invHint.text = ""; return; }
            _detIcon.sprite = a ? a.ItemIconLarge(it.icon) : null; _detIcon.color = Color.white;
            _detName.text = it.name; _detName.color = it.RarityColor;
            string type = it.slot == ItemSlot.Armor ? "Armadura" : it.Style.label;
            _detInfo.text = $"{it.RarityName} · {type}" + (it.element != Element.None ? " · " + ItemDB.ElementNames[(int)it.element] : "");
            _detStats.text = StatsText(it, Current(it.slot));
            var st = GameManager.State;
            int lvl = st.Level(it.id), dur = st.Durability(it.id), max = CraftDB.MaxDurability(it);
            if (lvl > 0) _detName.text = $"{it.name} +{lvl}";
            SetDurability(dur, max, st.Broken(it.id));
            float wf = st.WearFactor(it.id);
            if (wf < 1f) _detStats.text += "\nDesgaste: " + (it.slot == ItemSlot.Armor ? "defensa" : "daño") + $" al {Mathf.RoundToInt(wf * 100)}%";
            _detDesc.text = "";                                                                  // 2026-12-07: less text
            _invHint.text = equipped ? "Equipado" : "Enter equipar";
        }

        // ---------------------------------------------------------------- bag page (materials and consumables)
        List<ItemStack> _bagItems = new List<ItemStack>();

        void RefreshBag()
        {
            var s = GameManager.State; var a = GameAssets.I;
            SetTabs();
            _bagItems = s.bag.Where(x => CraftDB.Get(x.id) != null).OrderBy(x => CraftDB.Get(x.id).icon).ToList();
            var eq = new[] { s.Weapon, s.Bow, s.ArmorItem };
            for (int i = 0; i < 3; i++) { _eqIcons[i].sprite = a ? a.ItemIcon(eq[i].icon) : null; _eqIcons[i].color = new Color(1, 1, 1, 0.35f); }
            _invIndex = Mathf.Clamp(_invIndex, 0, Mathf.Max(0, Mathf.Min(_bagItems.Count, Cols * Rows) - 1));
            for (int k = 0; k < _invSlots.Count; k++)
            {
                var st = k < _bagItems.Count ? _bagItems[k] : null;
                var m = st != null ? CraftDB.Get(st.id) : null;
                _invIcons[k].sprite = m != null && a ? a.MatIcon(m.icon) : null;
                _invIcons[k].rectTransform.sizeDelta = new Vector2(16, 16);
                _invIcons[k].color = m != null ? Color.white : Color.clear;
                _invSlots[k].sprite = a ? (k == _invIndex ? a.flatSlotSelected : a.flatSlot) : null;
                _invSlots[k].color = m != null ? (m.Consumable ? new Color(0.85f, 1f, 0.85f) : Color.white) : new Color(1, 1, 1, 0.5f);
                _invMarks[k].text = st != null && st.id == s.quick ? "Q" : "";
                _invCounts[k].text = st != null ? st.n.ToString() : "";
            }
            var cur = _invIndex < _bagItems.Count ? _bagItems[_invIndex] : null;
            var md = cur != null ? CraftDB.Get(cur.id) : null;
            SetDurability(0, 0, false);
            if (md == null) { _detName.text = "Bolsa vacía"; _detName.color = Soft; _detInfo.text = _detStats.text = _detDesc.text = ""; _detIcon.color = Color.clear; _invHint.text = ""; return; }
            _detIcon.sprite = a ? a.MatIcon(md.icon) : null; _detIcon.color = Color.white;
            _detName.text = md.name; _detName.color = UIRoot.Cream;
            _detInfo.text = md.Consumable ? "Consumible" : "Material";
            _detStats.text = $"{cur.n}/{md.BagCap}" + (s.InStash(md.id) > 0 ? $" · almacén {s.InStash(md.id)}" : "");
            _detDesc.text = CraftDB.Describe(md);
            _invHint.text = $"Bolsa {s.bag.Count}/{PlayerState.BagSlots}" + (md.Consumable ? " · Enter usar · Q rápido" : "");
        }

        void BagInput()
        {
            int n = Mathf.Min(_bagItems.Count, Cols * Rows);
            if (n == 0) return;
            int i = _invIndex;
            if (GameInput.Left) i--; else if (GameInput.Right) i++;
            else if (GameInput.Up) i -= Cols; else if (GameInput.Down) i += Cols;
            else if (GameInput.Confirm && i < _bagItems.Count)
            {
                var m = CraftDB.Get(_bagItems[i].id);
                if (m != null && m.Consumable)
                {
                    var s = GameManager.State;
                    s.quick = m.id;                                   // becomes the quick item (Q)
                    var p = PlayerController.Current;
                    CloseAll();
                    if (p) p.UseItem(m.id);
                }
                return;
            }
            else if (GameInput.Potion && i < _bagItems.Count)
            {
                var m = CraftDB.Get(_bagItems[i].id);
                if (m != null && m.Consumable) { GameManager.State.quick = m.id; Sfx.Play("confirm"); RefreshBag(); }
                return;
            }
            else return;
            i = Mathf.Clamp(i, 0, n - 1);
            if (i != _invIndex) { _invIndex = i; Sfx.Play("select", 0.5f); RefreshBag(); }
        }

        // ---------------------------------------------------------------- key items page (2026-12-06)
        List<KeyItems.Entry> _keyItems = new List<KeyItems.Entry>();

        void RefreshKeys()
        {
            var s = GameManager.State; var a = GameAssets.I;
            SetTabs();
            _keyItems = KeyItems.For(s);
            var eq = new[] { s.Weapon, s.Bow, s.ArmorItem };
            for (int i = 0; i < 3; i++) { _eqIcons[i].sprite = a ? a.ItemIcon(eq[i].icon) : null; _eqIcons[i].color = new Color(1, 1, 1, 0.35f); }
            _invIndex = Mathf.Clamp(_invIndex, 0, Mathf.Max(0, Mathf.Min(_keyItems.Count, Cols * Rows) - 1));
            for (int k = 0; k < _invSlots.Count; k++)
            {
                bool has = k < _keyItems.Count;
                _invIcons[k].sprite = has ? SkillIcons.Make(_keyItems[k].icon) : null;
                _invIcons[k].color = has ? _keyItems[k].color : Color.clear;
                _invIcons[k].rectTransform.sizeDelta = has ? new Vector2(14, 14) : new Vector2(16, 16);
                _invSlots[k].sprite = a ? (k == _invIndex ? a.flatSlotSelected : a.flatSlot) : null;
                _invSlots[k].color = has ? Color.white : new Color(1, 1, 1, 0.5f);
                _invMarks[k].text = ""; _invCounts[k].text = "";
            }
            SetDurability(0, 0, false);
            if (_keyItems.Count == 0) { _detName.text = ""; _detInfo.text = _detStats.text = _detDesc.text = ""; _detIcon.color = Color.clear; _invHint.text = ""; return; }
            var e = _keyItems[Mathf.Min(_invIndex, _keyItems.Count - 1)];
            _detIcon.sprite = SkillIcons.Make(e.icon); _detIcon.color = e.color;
            _detName.text = e.name; _detName.color = e.color;
            _detInfo.text = "Objeto clave";
            _detStats.text = e.desc;
            _detDesc.text = "";
            _invHint.text = "";
        }

        void KeysInput()
        {
            int n = Mathf.Min(_keyItems.Count, Cols * Rows);
            if (n == 0) return;
            int i = _invIndex;
            if (GameInput.Left) i--; else if (GameInput.Right) i++;
            else if (GameInput.Up) i -= Cols; else if (GameInput.Down) i += Cols;
            else return;
            i = Mathf.Clamp(i, 0, n - 1);
            if (i != _invIndex) { _invIndex = i; Sfx.Play("select", 0.5f); RefreshKeys(); }
        }

        static ItemDef Current(ItemSlot slot)
        {
            var s = GameManager.State;
            return slot == ItemSlot.Weapon ? s.Weapon : slot == ItemSlot.Bow ? s.Bow : s.ArmorItem;
        }

        /// <summary>Stat lines with the difference to the equipped item of the same slot.</summary>
        public static string StatsText(ItemDef it, ItemDef cur)
        {
            var lines = new List<string>();
            string Cmp(int v, int c) => cur == null || cur == it || v == c ? "" : v > c ? $"  (+{v - c})" : $"  ({v - c})";
            string CmpF(float v, float c) => cur == null || cur == it || Mathf.Approximately(v, c) ? "" : v > c ? $"  (+{Mathf.RoundToInt((v - c) * 100)}%)" : $"  ({Mathf.RoundToInt((v - c) * 100)}%)";
            if (it.slot != ItemSlot.Armor)
            {
                lines.Add($"Daño +{it.damage}{Cmp(it.damage, cur?.damage ?? 0)}");
                var st = it.Style;
                if (it.slot == ItemSlot.Weapon) lines.Add($"Alcance {Mathf.RoundToInt(st.reach * 10)}  ·  Velocidad {Mathf.RoundToInt(0.5f / (st.windup + st.recover) * 100)}%");
                else lines.Add($"Tensado {st.windup:0.0}s" + (it.multishot > 1 ? $"  ·  {it.multishot} flechas" : "") + (it.pierce > 0 ? "  ·  perfora" : ""));
            }
            else
            {
                lines.Add($"Defensa +{it.defense}{Cmp(it.defense, cur?.defense ?? 0)}");
                if (it.hp != 0 || (cur != null && cur.hp != 0)) lines.Add($"Vida +{it.hp}{Cmp(it.hp, cur?.hp ?? 0)}");
                lines.Add($"Velocidad {(it.speedMod >= 0 ? "+" : "")}{Mathf.RoundToInt(it.speedMod * 100)}%{CmpF(it.speedMod, cur?.speedMod ?? 0)}");
            }
            if (it.crit > 0 || (cur != null && cur.crit > 0)) lines.Add($"Crítico +{Mathf.RoundToInt(it.crit * 100)}%{CmpF(it.crit, cur?.crit ?? 0)}");
            if (it.lifesteal > 0) lines.Add("Roba vida al golpear");
            if (it.element == Element.Fire) lines.Add("Quema: daño durante 3 s");
            if (it.element == Element.Frost) lines.Add("Hiela: enemigos más lentos");
            if (it.element == Element.Venom) lines.Add("Veneno: daño durante 4 s");
            if (it.element == Element.Holy) lines.Add("x1,5 contra demonios");
            return string.Join("\n", lines);
        }

        void InventoryInput()
        {
            if (GameInput.Cycle) { _invPage = (_invPage + 1) % 3; _invIndex = 0; Sfx.Play("select", 0.6f); RefreshInventory(); return; }
            if (_invPage == 1) { BagInput(); return; }
            if (_invPage == 2) { KeysInput(); return; }
            int n = Mathf.Min(_invItems.Count, Cols * Rows);
            if (n == 0) return;
            int i = _invIndex;
            if (GameInput.Left) i--; else if (GameInput.Right) i++;
            else if (GameInput.Up) i -= Cols; else if (GameInput.Down) i += Cols;
            else if (GameInput.Confirm && i >= 3 && i < _invItems.Count)
            {
                var id = _invItems[i];
                var cls = GameManager.State.Class; var item = ItemDB.Get(id);
                if (item != null && !cls.CanUse(item)) { UIRoot.Toast(cls.WhyNot(item), 2.2f); Sfx.Play("error", 0.7f); return; }
                if (GameManager.State.Equip(id))
                {
                    var p = PlayerController.Current; var s = GameManager.State;
                    if (p) p.health.Init(s.maxHP, Mathf.Min(s.hp, s.maxHP));
                    Sfx.Play("equip", 0.8f);
                    _invIndex = (int)ItemDB.Get(id).slot;              // the new item now sits in its equipped slot
                    RefreshInventory();
                }
                return;
            }
            else return;
            i = Mathf.Clamp(i, 0, n - 1);
            if (i != _invIndex) { _invIndex = i; Sfx.Play("select", 0.5f); RefreshInventory(); }
        }
    }
}
