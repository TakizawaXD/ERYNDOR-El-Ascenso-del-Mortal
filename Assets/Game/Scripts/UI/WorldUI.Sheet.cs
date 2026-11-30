using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>Character sheet (C), redesigned 2026-11-28:
    ///  left    animated portrait, name, class, level with its experience bar and the class perk
    ///  middle  the five attributes as rows (value, bar, a clickable "+" while there are points to spend)
    ///  right   the derived stats; the ones the selected attribute would raise are shown in gold with how much ("Ataque 5 +1")
    /// W/S or the mouse choose an attribute, Enter / D / a click on the row or its "+" spends a point.</summary>
    public partial class WorldUI
    {
        const float SheetW = 300, SheetH = 170, AttrRowH = 17, AttrBarW = 36, AttrBarMax = 30;
        static readonly Color SheetGold = new Color32(0xff, 0xc8, 0x5a, 0xff), SheetGreen = new Color32(0x9c, 0xe0, 0x6a, 0xff);

        Text _sheetName, _sheetClass, _sheetPerk, _sheetPointsBadge, _sheetPreview;
        RectTransform _sheetXp;
        readonly Image[] _attrHi = new Image[5], _attrBar = new Image[5];
        readonly Text[] _attrName = new Text[5], _attrValue = new Text[5], _attrPlus = new Text[5];
        readonly Text[] _statLabel = new Text[StatCount], _statValue = new Text[StatCount], _statDelta = new Text[StatCount];
        int _attrSel;
        const int StatCount = 9;

        void BuildSheet()
        {
            _sheet = Panel("CharacterSheet", new Vector2(SheetW, SheetH));
            var box = _sheet.Find("Box");
            Label(box, "FICHA DEL HÉROE", new Vector2(0.5f, 1), new Vector2(0, -6), TextAnchor.UpperCenter, Ink);

            // ---------------------------------------------------------- left: who you are
            var frame = UIRoot.Rect(box, "Portrait", new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -18), new Vector2(66, 66));
            frame.gameObject.AddComponent<Image>().color = new Color32(0xff, 0xc8, 0x5a, 0x55);
            var inner = UIRoot.Rect(frame, "In", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 64));
            inner.gameObject.AddComponent<Image>().color = new Color32(0x1c, 0x14, 0x3c, 0xff);
            inner.gameObject.AddComponent<RectMask2D>();
            _sheetPortrait = UIRoot.Img(inner, null, false); _sheetPortrait.rectTransform.sizeDelta = new Vector2(64, 64);
            _sheetName = Label(box, "", new Vector2(0, 1), new Vector2(8, -86), TextAnchor.UpperLeft, Ink);
            _sheetClass = Label(box, "", new Vector2(0, 1), new Vector2(8, -98), TextAnchor.UpperLeft, Ink2);
            var xpTrack = UIRoot.Rect(box, "Xp", new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -112), new Vector2(66, 4));
            xpTrack.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.03f, 0.08f, 0.9f);
            var xf = UIRoot.Img(xpTrack, null, false); xf.color = new Color32(0x6a, 0xb8, 0xff, 0xff);
            _sheetXp = xf.rectTransform; _sheetXp.anchorMin = new Vector2(0, 0); _sheetXp.anchorMax = new Vector2(0, 1); _sheetXp.pivot = new Vector2(0, 0.5f);
            _sheetXp.anchoredPosition = Vector2.zero; _sheetXp.sizeDelta = new Vector2(0, 0);
            _sheetPerk = Label(box, "", new Vector2(0, 1), new Vector2(8, -119), TextAnchor.UpperLeft, SheetGold);
            _sheetPerk.rectTransform.sizeDelta = new Vector2(72, 44); _sheetPerk.horizontalOverflow = HorizontalWrapMode.Wrap;
            _sheetPerk.verticalOverflow = VerticalWrapMode.Truncate;

            // ---------------------------------------------------------- middle: the attributes
            Label(box, "Atributos", new Vector2(0, 1), new Vector2(86, -18), TextAnchor.UpperLeft, Ink);
            _sheetPointsBadge = Label(box, "", new Vector2(0, 1), new Vector2(196, -18), TextAnchor.UpperRight, SheetGold);
            for (int i = 0; i < 5; i++)
            {
                int k = i;
                var row = UIRoot.Rect(box, "Attr" + i, new Vector2(0, 1), new Vector2(0, 1), new Vector2(84, -31 - i * AttrRowH), new Vector2(114, AttrRowH - 2));
                var hit = row.gameObject.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0); hit.raycastTarget = true;
                _attrHi[i] = UIRoot.Img(row, null, false); _attrHi[i].color = new Color(1f, 0.78f, 0.35f, 0f);
                Stretch(_attrHi[i].rectTransform);
                _attrName[i] = Label(row, "", new Vector2(0, 0.5f), new Vector2(3, 5), TextAnchor.MiddleLeft, Ink2);
                _attrValue[i] = Label(row, "", new Vector2(0, 0.5f), new Vector2(62, 5), TextAnchor.MiddleRight, Ink);
                var track = UIRoot.Rect(row, "Bar", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(65, 0), new Vector2(AttrBarW, 4));
                track.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.03f, 0.08f, 0.9f);
                _attrBar[i] = UIRoot.Img(track, null, false); _attrBar[i].color = SheetGold;
                var br = _attrBar[i].rectTransform; br.anchorMin = new Vector2(0, 0); br.anchorMax = new Vector2(0, 1); br.pivot = new Vector2(0, 0.5f);
                br.anchoredPosition = Vector2.zero; br.sizeDelta = Vector2.zero;
                _attrPlus[i] = Label(row, "+", new Vector2(1, 0.5f), new Vector2(-2, 5), TextAnchor.MiddleRight, SheetGreen);
                var trig = row.gameObject.AddComponent<EventTrigger>();
                AddTrigger(trig, EventTriggerType.PointerEnter, () => SelectAttr(k, true));
                AddTrigger(trig, EventTriggerType.PointerClick, () => { SelectAttr(k, false); SpendPoint(k); });
            }
            _sheetPreview = Label(box, "", new Vector2(0, 1), new Vector2(86, -120), TextAnchor.UpperLeft, Ink2);
            _sheetPreview.rectTransform.sizeDelta = new Vector2(112, 26); _sheetPreview.horizontalOverflow = HorizontalWrapMode.Wrap;

            // ---------------------------------------------------------- right: what it makes of you
            for (int i = 0; i < StatCount; i++)
            {
                float y = -18 - i * 13;
                _statLabel[i] = Label(box, "", new Vector2(0, 1), new Vector2(206, y), TextAnchor.UpperLeft, Ink2);
                _statValue[i] = Label(box, "", new Vector2(0, 1), new Vector2(268, y), TextAnchor.UpperRight, Ink);
                _statDelta[i] = Label(box, "", new Vector2(0, 1), new Vector2(271, y), TextAnchor.UpperLeft, SheetGold);
            }
            _sheetHelp = Label(box, "", new Vector2(0.5f, 0), new Vector2(0, 5), TextAnchor.LowerCenter, Ink2);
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
        static readonly string[] StatNames = { "Vida", "Ataque", "Arco", "Crítico", "Armadura", "Esquiva", "Veloc.", "Aguante", "Curación" };
        static readonly bool[] StatPercent = { false, false, false, true, false, true, true, false, false };

        static float[] Stats(PlayerState s) => new float[]
        {
            s.MaxHPFromStats, s.SwordDamage, s.Class.UsesBow ? s.ArrowDamage : 0, s.CritChance * 100f, s.Armor,
            s.DodgeChance * 100f, s.SpeedMultiplier * 100f, s.MaxStamina, s.PotionHeal,
        };

        /// <summary>The stats with one more point in an attribute (the state is put back right away).</summary>
        static float[] StatsWithPoint(PlayerState s, int attr)
        {
            Bump(s, attr, 1);
            try { return Stats(s); }
            finally { Bump(s, attr, -1); }
        }

        static void Bump(PlayerState s, int attr, int d)
        {
            switch (attr) { case 0: s.str += d; break; case 1: s.vit += d; break; case 2: s.agi += d; break; case 3: s.dex += d; break; default: s.def += d; break; }
        }

        void SelectAttr(int i, bool sound)
        {
            i = (i + 5) % 5;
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
            _sheetClass.text = $"{UIRoot.Pretty(k.shortName)} · Nv {s.level}";
            bool maxed = s.level >= PlayerState.MaxLevel;
            _sheetXp.sizeDelta = new Vector2(Mathf.Round(66 * (maxed ? 1f : Mathf.Clamp01(s.xp / (float)Mathf.Max(1, s.XpToNext)))), 0);
            _sheetPerk.text = UIRoot.Pretty(k.perk);
            _sheetPointsBadge.text = points ? (s.attrPoints == 1 ? "1 punto" : $"{s.attrPoints} puntos") : "";

            for (int i = 0; i < 5; i++)
            {
                bool sel = i == index;
                int v = s.Get(i);
                _attrName[i].text = UIRoot.Pretty(KnightClass.AttrNames[i]);
                _attrName[i].color = sel ? SheetGold : Ink2;
                _attrValue[i].text = v.ToString();
                _attrHi[i].color = new Color(1f, 0.78f, 0.35f, sel ? 0.16f : 0f);
                _attrBar[i].rectTransform.sizeDelta = new Vector2(Mathf.Round(AttrBarW * Mathf.Clamp01(v / AttrBarMax)), 0);
                _attrPlus[i].gameObject.SetActive(points);
                _attrPlus[i].color = sel ? SheetGreen : new Color(SheetGreen.r, SheetGreen.g, SheetGreen.b, 0.45f);
            }

            var now = Stats(s);
            var next = StatsWithPoint(s, index);
            for (int i = 0; i < StatCount; i++)
            {
                bool na = i == 2 && !k.UsesBow;                    // only the ranger uses a bow
                _statLabel[i].text = StatNames[i];
                _statValue[i].text = na ? "-" : Format(now[i], StatPercent[i]);
                float d = next[i] - now[i];
                bool up = !na && d > 0.05f;
                _statDelta[i].text = up ? "+" + Format(d, StatPercent[i]) : "";
                _statLabel[i].color = up ? SheetGold : Ink2;
            }
            _sheetPreview.text = UIRoot.Pretty(KnightClass.AttrHelp[index]);
            _sheetHelp.text = points ? "W/S elegir · Enter o clic: subir · H habilidades · C cerrar" : "Subes de nivel para ganar puntos · H habilidades · C cerrar";
        }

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
            var f = GameAssets.I ? GameAssets.I.ClassIdle(GameManager.State.classId) : null;
            if (f != null && f.Length > 0) { UIRoot.ShowCharacter(_sheetPortrait, f[(int)(_sheetAnim * 6) % f.Length], new Vector2(0, -20)); _sheetPortrait.color = Color.white; }
            if (_sheetAnim < 0.15f) return;                        // the key that opened the sheet
            if (GameInput.Up) SelectAttr(_attrSel - 1, true);
            else if (GameInput.Down) SelectAttr(_attrSel + 1, true);
            else if (GameInput.Confirm || GameInput.Right) SpendPoint(_attrSel);
        }
    }
}
