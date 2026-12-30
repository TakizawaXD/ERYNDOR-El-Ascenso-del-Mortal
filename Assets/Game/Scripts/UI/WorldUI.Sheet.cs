using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>Character sheet (C), redesigned 2026-11-28 and again 2026-12-05 (eight attributes):
    ///  left    animated portrait, name, class and level, the hero's POWER (one number for everything), the experience bar
    ///          and the class perk
    ///  middle  the eight attributes as rows, each with its own colour (value, bar, a clickable "+" while there are points)
    ///          and what the selected one does
    ///  right   the derived stats; the ones the selected attribute would raise are shown in gold with how much ("Ataque 5 +1")
    /// W/S or the mouse choose an attribute, Enter / D / a click on the row spends a point.</summary>
    public partial class WorldUI
    {
        const float SheetW = 312, SheetH = 178, AttrRowH = 13, AttrBarW = 30, AttrBarMax = 30, StatRowH = 11;
        static readonly Color SheetGold = new Color32(0xff, 0xc8, 0x5a, 0xff), SheetGreen = new Color32(0x9c, 0xe0, 0x6a, 0xff);
        const int AttrN = PlayerState.AttrCount;

        Text _sheetName, _sheetClass, _sheetPerk, _sheetPointsBadge, _sheetPreview, _sheetPower;
        RectTransform _sheetXp;
        readonly Image[] _attrHi = new Image[AttrN], _attrBar = new Image[AttrN], _attrDot = new Image[AttrN];
        readonly Text[] _attrName = new Text[AttrN], _attrValue = new Text[AttrN], _attrPlus = new Text[AttrN];
        readonly Text[] _statLabel = new Text[StatCount], _statValue = new Text[StatCount], _statDelta = new Text[StatCount];
        int _attrSel;
        const int StatCount = 13;

        void BuildSheet()
        {
            _sheet = Panel("CharacterSheet", new Vector2(SheetW, SheetH));
            var box = _sheet.Find("Box");
            Label(box, "FICHA DEL HÉROE", new Vector2(0.5f, 1), new Vector2(0, -5), TextAnchor.UpperCenter, Ink);

            // ---------------------------------------------------------- left: who you are
            var frame = UIRoot.Rect(box, "Portrait", new Vector2(0, 1), new Vector2(0, 1), new Vector2(7, -16), new Vector2(64, 64));
            frame.gameObject.AddComponent<Image>().color = new Color32(0xff, 0xc8, 0x5a, 0x55);
            var inner = UIRoot.Rect(frame, "In", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(62, 62));
            inner.gameObject.AddComponent<Image>().color = new Color32(0x1c, 0x14, 0x3c, 0xff);
            inner.gameObject.AddComponent<RectMask2D>();
            _sheetPortrait = UIRoot.Img(inner, null, false); _sheetPortrait.rectTransform.sizeDelta = new Vector2(64, 64);
            // the hero's look is changed from here (2026-12-07; it was a row of the pause menu): a plate over the portrait
            var look = UIRoot.Rect(frame, "Look", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 1), new Vector2(62, 13));
            look.pivot = new Vector2(0.5f, 0);
            var lookBg = look.gameObject.AddComponent<Image>(); lookBg.color = new Color32(0x12, 0x0c, 0x24, 0xd8); lookBg.raycastTarget = true;
            var lookTxt = Label(look, "Aspecto (R)", new Vector2(0.5f, 0.5f), new Vector2(0, 1), TextAnchor.MiddleCenter, SheetGold);
            var lookTrig = look.gameObject.AddComponent<EventTrigger>();
            AddTrigger(lookTrig, EventTriggerType.PointerEnter, () => { lookBg.color = new Color32(0x3a, 0x28, 0x10, 0xf0); lookTxt.color = Color.white; });
            AddTrigger(lookTrig, EventTriggerType.PointerExit, () => { lookBg.color = new Color32(0x12, 0x0c, 0x24, 0xd8); lookTxt.color = SheetGold; });
            AddTrigger(lookTrig, EventTriggerType.PointerClick, OpenLookFromSheet);
            _sheetLevel = Label(frame, "", new Vector2(0, 1), new Vector2(4, -2), TextAnchor.UpperLeft, SheetGold);
            _sheetName = Label(box, "", new Vector2(0, 1), new Vector2(7, -83), TextAnchor.UpperLeft, Ink);
            _sheetClass = Label(box, "", new Vector2(0, 1), new Vector2(7, -94), TextAnchor.UpperLeft, Ink2);
            _sheetPower = Label(box, "", new Vector2(0, 1), new Vector2(7, -105), TextAnchor.UpperLeft, SheetGold);
            var xpTrack = UIRoot.Rect(box, "Xp", new Vector2(0, 1), new Vector2(0, 1), new Vector2(7, -118), new Vector2(64, 4));
            xpTrack.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.03f, 0.08f, 0.9f);
            var xf = UIRoot.Img(xpTrack, null, false); xf.color = new Color32(0x6a, 0xb8, 0xff, 0xff);
            _sheetXp = xf.rectTransform; _sheetXp.anchorMin = new Vector2(0, 0); _sheetXp.anchorMax = new Vector2(0, 1); _sheetXp.pivot = new Vector2(0, 0.5f);
            _sheetXp.anchoredPosition = Vector2.zero; _sheetXp.sizeDelta = new Vector2(0, 0);
            _sheetPerk = Label(box, "", new Vector2(0, 1), new Vector2(7, -125), TextAnchor.UpperLeft, SheetGreen);
            _sheetPerk.rectTransform.sizeDelta = new Vector2(68, 34); _sheetPerk.horizontalOverflow = HorizontalWrapMode.Wrap;
            _sheetPerk.verticalOverflow = VerticalWrapMode.Truncate;

            // ---------------------------------------------------------- middle: the attributes
            Label(box, "Atributos", new Vector2(0, 1), new Vector2(80, -16), TextAnchor.UpperLeft, Ink);
            _sheetPointsBadge = Label(box, "", new Vector2(0, 1), new Vector2(196, -16), TextAnchor.UpperRight, SheetGold);
            for (int i = 0; i < AttrN; i++)
            {
                int k = i;
                var col = (Color)KnightClass.AttrColor[i];
                var row = UIRoot.Rect(box, "Attr" + i, new Vector2(0, 1), new Vector2(0, 1), new Vector2(78, -28 - i * AttrRowH), new Vector2(120, AttrRowH - 1));
                var hit = row.gameObject.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0); hit.raycastTarget = true;
                _attrHi[i] = UIRoot.Img(row, null, false); _attrHi[i].color = new Color(1f, 0.78f, 0.35f, 0f);
                Stretch(_attrHi[i].rectTransform);
                _attrDot[i] = UIRoot.Img(row, null, false); _attrDot[i].color = col;           // the attribute's own colour
                var dr = _attrDot[i].rectTransform; dr.anchorMin = dr.anchorMax = new Vector2(0, 0.5f); dr.pivot = new Vector2(0, 0.5f);
                dr.anchoredPosition = new Vector2(2, 0); dr.sizeDelta = new Vector2(3, 7);
                _attrName[i] = Label(row, "", new Vector2(0, 0.5f), new Vector2(8, 5), TextAnchor.MiddleLeft, Ink2);
                _attrValue[i] = Label(row, "", new Vector2(0, 0.5f), new Vector2(78, 5), TextAnchor.MiddleRight, Ink);
                var track = UIRoot.Rect(row, "Bar", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(81, 0), new Vector2(AttrBarW, 4));
                track.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.03f, 0.08f, 0.9f);
                _attrBar[i] = UIRoot.Img(track, null, false); _attrBar[i].color = col;
                var br = _attrBar[i].rectTransform; br.anchorMin = new Vector2(0, 0); br.anchorMax = new Vector2(0, 1); br.pivot = new Vector2(0, 0.5f);
                br.anchoredPosition = Vector2.zero; br.sizeDelta = Vector2.zero;
                _attrPlus[i] = Label(row, "+", new Vector2(1, 0.5f), new Vector2(-2, 5), TextAnchor.MiddleRight, SheetGreen);
                var trig = row.gameObject.AddComponent<EventTrigger>();
                AddTrigger(trig, EventTriggerType.PointerEnter, () => SelectAttr(k, true));
                AddTrigger(trig, EventTriggerType.PointerClick, () => { SelectAttr(k, false); SpendPoint(k); });
            }
            _sheetPreview = Label(box, "", new Vector2(0, 1), new Vector2(80, -28 - AttrN * AttrRowH - 3), TextAnchor.UpperLeft, Ink2);
            _sheetPreview.rectTransform.sizeDelta = new Vector2(118, 24); _sheetPreview.horizontalOverflow = HorizontalWrapMode.Wrap;

            // ---------------------------------------------------------- right: what it makes of you
            var sep = UIRoot.Rect(box, "Sep", new Vector2(0, 1), new Vector2(0, 1), new Vector2(202, -16), new Vector2(1, 142));
            sep.gameObject.AddComponent<Image>().color = new Color(1f, 0.78f, 0.35f, 0.25f);
            for (int i = 0; i < StatCount; i++)
            {
                float y = -16 - i * StatRowH;
                _statLabel[i] = Label(box, "", new Vector2(0, 1), new Vector2(208, y), TextAnchor.UpperLeft, Ink2);
                _statValue[i] = Label(box, "", new Vector2(0, 1), new Vector2(279, y), TextAnchor.UpperRight, Ink);
                _statDelta[i] = Label(box, "", new Vector2(0, 1), new Vector2(282, y), TextAnchor.UpperLeft, SheetGold);
            }
            _sheetHelp = Label(box, "", new Vector2(0.5f, 0), new Vector2(0, 4), TextAnchor.LowerCenter, Ink2);
        }

        static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

        static void AddTrigger(EventTrigger t, EventTriggerType type, Action a)
        {
            var e = new EventTrigger.Entry { eventID = type };
            e.callback.AddListener(_ => a());
            t.triggers.Add(e);
        }

        public static void ToggleCharacter()
        {
            if (I._sheet.gameObject.activeSelf) { CloseAll(); return; }
            Open(I._sheet);
            I._attrSel = 0; I._sheetAnim = 0f;
            I.RefreshSheet(0);
        }

        // ---------------------------------------------------------------- derived stats (and their preview with one more point)
        static readonly string[] StatNames = { "Vida", "Ataque", "At. mágico", "Arco", "Crítico", "Armadura", "Esquiva", "Veloc.", "Aguante", "Maná", "Curación", "Resist.", "Botín" };
        static readonly bool[] StatPercent = { false, false, false, false, true, false, true, true, false, false, false, true, true };

        static float[] Stats(PlayerState s) => new float[]
        {
            s.MaxHPFromStats, s.SwordDamage, s.MagicDamage, s.Class.UsesBow ? s.ArrowDamage : 0, s.CritChance * 100f, s.Armor,
            s.DodgeChance * 100f, s.SpeedMultiplier * 100f, s.MaxStamina, s.MaxMana, s.PotionHeal, s.StatusResist * 100f, s.LootLuck * 100f,
        };

        /// <summary>One number for the whole hero (2026-12-05): life, damage and defences weighed together.</summary>
        static int Power(PlayerState s)
        {
            float atk = Mathf.Max(s.SwordDamage, s.Class.UsesMagic ? s.MagicDamage : 0, s.Class.UsesBow ? s.ArrowDamage : 0);
            float p = s.MaxHPFromStats * 2.5f + atk * 9f * (1f + s.CritChance) + s.Armor * 7f + s.DodgeChance * 120f
                    + s.MaxStamina * 0.3f + s.StatusResist * 40f + (s.LootLuck - 1f) * 30f + s.MaxMana * 0.4f;
            return Mathf.RoundToInt(p);
        }

        /// <summary>The stats with one more point in an attribute (the state is put back right away).</summary>
        static float[] StatsWithPoint(PlayerState s, int attr)
        {
            s.Add(attr, 1);
            try { return Stats(s); }
            finally { s.Add(attr, -1); }
        }

        void SelectAttr(int i, bool sound)
        {
            i = (i + AttrN) % AttrN;
            if (i != _attrSel && sound) Sfx.Play("select", 0.5f);
            _attrSel = i;
            RefreshSheet(i);
        }

        void RefreshSheet(int index)
        {
            var s = GameManager.State;
            var k = s.Class;
            _attrSel = index;
            bool points = s.attrPoints > 0;

            _sheetName.text = string.IsNullOrWhiteSpace(s.heroName) ? UIRoot.Pretty(k.name) : s.heroName.Trim();
            _sheetClass.text = UIRoot.Pretty(k.shortName) + (s.karma > 0 ? " · " + CityLaw.Name(s.karma) : ""); _sheetLevel.text = "Nv " + s.level;
            _sheetPower.text = $"Poder {Power(s)}";
            bool maxed = s.level >= PlayerState.MaxLevel;
            _sheetXp.sizeDelta = new Vector2(Mathf.Round(64 * (maxed ? 1f : Mathf.Clamp01(s.xp / (float)Mathf.Max(1, s.XpToNext)))), 0);
            var cp = ClassPassives.Of(k.id); _sheetPerk.text = UIRoot.Pretty(k.perk) + " · " + UIRoot.Pretty(cp.name); if (_sheetPerk.preferredHeight > 34f) _sheetPerk.text = UIRoot.Pretty(k.perk);
            _sheetPointsBadge.text = points ? (s.attrPoints == 1 ? "1 punto" : $"{s.attrPoints} puntos") : "";

            for (int i = 0; i < AttrN; i++)
            {
                bool sel = i == index;
                int v = s.Get(i);
                _attrName[i].text = UIRoot.Pretty(KnightClass.AttrNames[i]);
                _attrName[i].color = sel ? SheetGold : Ink2;
                _attrValue[i].text = v.ToString();
                _attrHi[i].color = new Color(1f, 0.78f, 0.35f, sel ? 0.16f : 0f);
                _attrBar[i].rectTransform.sizeDelta = new Vector2(Mathf.Round(AttrBarW * Mathf.Clamp01(v / AttrBarMax)), 0);
                _attrDot[i].rectTransform.sizeDelta = new Vector2(sel ? 4 : 3, sel ? 9 : 7);
                _attrPlus[i].gameObject.SetActive(points);
                _attrPlus[i].color = sel ? SheetGreen : new Color(SheetGreen.r, SheetGreen.g, SheetGreen.b, 0.45f);
            }

            var now = Stats(s);
            var next = StatsWithPoint(s, index);
            for (int i = 0; i < StatCount; i++)
            {
                bool na = (i == 3 && !k.UsesBow) || (i == 9 && !s.UsesMana);       // only the ranger uses a bow, only casters mana
                _statLabel[i].text = StatNames[i];
                _statValue[i].text = na ? "-" : Format(now[i], StatPercent[i]);
                float d = next[i] - now[i];
                bool up = !na && d > 0.05f;
                _statDelta[i].text = up ? "+" + Format(d, StatPercent[i]) : "";
                _statLabel[i].color = up ? SheetGold : Ink2;
            }
            _sheetPreview.text = UIRoot.Pretty(KnightClass.AttrHelp[index]);
            _sheetPreview.color = Color.Lerp(Ink2, KnightClass.AttrColor[index], 0.5f);
            _sheetHelp.text = points ? "W/S elegir · Enter o clic: subir · H habilidades · C cerrar" : "Subes de nivel para ganar puntos · H habilidades · C cerrar";
        }

        void OpenLookFromSheet() { Sfx.Play("select", 0.6f); OpenCustomize(); }

        static string Format(float v, bool percent) => percent ? $"{Mathf.RoundToInt(v)}%" : Mathf.RoundToInt(v).ToString();

        void SpendPoint(int attr)
        {
            var s = GameManager.State;
            if (!s.Spend(attr)) { Sfx.Play("error"); return; }
            var p = PlayerController.Current;
            if (p) p.health.Init(s.maxHP, s.hp);
            Sfx.Play("levelup", 0.5f);
            RefreshSheet(attr);
        }

        void AnimateSheet()
        {
            _sheetAnim += Time.unscaledDeltaTime;
            var f = GameAssets.I ? GameAssets.I.ClassIdle(GameManager.State.Look) : null;
            if (f != null && f.Length > 0) { UIRoot.ShowCharacter(_sheetPortrait, f[(int)(_sheetAnim * 6) % f.Length], new Vector2(0, -18)); _sheetPortrait.rectTransform.localScale = new Vector3(2, 2, 1); _sheetPortrait.color = Color.white; }
            if (_sheetAnim < 0.15f) return;                        // the key that opened the sheet
            if (GameInput.Cycle) { OpenLookFromSheet(); return; }
            if (GameInput.Up) SelectAttr(_attrSel - 1, true);
            else if (GameInput.Down) SelectAttr(_attrSel + 1, true);
            else if (GameInput.Confirm || GameInput.Right) SpendPoint(_attrSel);
        }
    }
}
