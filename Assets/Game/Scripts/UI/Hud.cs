using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>Compact game HUD. It is laid out in a 640x360 space drawn at half the size of the game's 320x180 UI canvas,
    /// so it takes a quarter of the screen the old one did and stays pixel-exact (x2 at 720p, x3 at 1080p).
    /// Built from the game's own UI art (bar frame and fills, hearts, flat slots, item icons):
    /// (2026-12-29: every group on its own dark card, so that it reads over snow, fire or trees; nothing is told twice)
    ///  top-left     card: heart + framed life bar with numbers and level, thin stamina bar, coins / raised allies / food; under it, what hurts you
    ///  top-right    minimap (WorldUI, same scale), then the day and hour with a small threat gauge, then the current goals
    ///  bottom-left  four small action keys (J light, K heavy, L bow or magic, Q item) with their key names
    ///  bottom       a thin experience line across the screen</summary>
    public partial class Hud : MonoBehaviour
    {
        public const float Scale = 0.5f;            // the HUD's 640x360 space drawn on the 320x180 canvas

        static readonly Color HpCol = new Color32(0xe0, 0x3a, 0x4a, 0xff), XpCol = new Color32(0x6a, 0xb8, 0xff, 0xff);
        static readonly Color StCol = new Color32(0x7c, 0xd0, 0x5a, 0xff), StLow = new Color32(0xd8, 0xa8, 0x3a, 0xff);
        static readonly Color ManaCol = new Color32(0x4a, 0x8c, 0xff, 0xff);
        RectTransform _manaFrame, _manaFill;
        static readonly Color Track = new Color(0.04f, 0.03f, 0.07f, 0.78f);
        static readonly Color Dim = new Color32(0xa9, 0xa3, 0xb8, 0xff), Gold = new Color32(0xff, 0xc8, 0x5a, 0xff);
        static readonly Color NightCol = new Color32(0xa9, 0xc8, 0xff, 0xff);
        static readonly Color[] ThreatRamp =
        {
            new Color32(0x3f, 0xb8, 0xb0, 0xff), new Color32(0x7c, 0xd0, 0x5a, 0xff), new Color32(0xf5, 0xd3, 0x4a, 0xff),
            new Color32(0xf0, 0x8a, 0x3c, 0xff), new Color32(0xd8, 0x3a, 0x3a, 0xff),
        };

        const float HpW = 100, StW = 100, Seg = 5, Slot = 20, SlotGap = 3;

        RectTransform _self, _status, _clock, _goals, _actions, _xpBar;
        RectTransform _hpFill, _hpGhost, _stFill, _xpFill;
        Image _heart, _hpFillImg, _stFillImg, _phaseIcon, _arrowIcon, _summonIcon, _weaponIcon, _heavyIcon, _bowIcon, _quickIcon;
        Text _hp, _level, _coins, _arrows, _summons, _time, _bowCount, _quickCount, _help, _points;
        readonly Image[] _threat = new Image[10];
        const int GoalRows = 5;
        readonly Image[] _goalMark = new Image[GoalRows];
        readonly Text[] _goalText = new Text[GoalRows];
        float _blink, _ghost = 1f, _shownAt = -1f;

        public static Hud Create(RectTransform parent)
        {
            var go = new GameObject("RpgHud", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localScale = new Vector3(Scale, Scale, 1);
            var h = go.AddComponent<Hud>();
            h._self = rt;
            h.FitToParent();
            h.Build(rt);
            return h;
        }

        /// <summary>Covers the parent at half scale (the canvas width changes with the window's aspect ratio).</summary>
        void FitToParent()
        {
            var p = (RectTransform)_self.parent;
            _self.sizeDelta = p.rect.size / Scale;
            _self.anchoredPosition = Vector2.zero;
        }

        // ================================================================ build
        void Build(RectTransform root)
        {
            var a = GameAssets.I;

            // ---------------------------------------------------------- status (top-left)
            _status = UIRoot.Rect(root, "Status", new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -6), new Vector2(CardW, 46)); Card(_status);
            _heart = Icon(_status, a ? a.heartFull : null, new Vector2(0, 1), new Vector2(6, -5), 16);
            var hpFrame = Framed(_status, "Life", new Vector2(25, -6), new Vector2(HpW + 4, 12), a ? a.barFrame : null);
            _hpGhost = Inner(hpFrame, 2, null, new Color(1f, 0.88f, 0.85f, 0.85f), HpW);
            _hpFillImg = Inner(hpFrame, 2, a ? a.barFillHP : null, HpCol, HpW).GetComponent<Image>();
            _hpFill = _hpFillImg.rectTransform;
            _hp = UIRoot.Label(hpFrame, "", new Vector2(0.5f, 0.5f), new Vector2(0, 1), TextAnchor.MiddleCenter, UIRoot.Cream);   // centred in the bar (was +5: it stuck out above)
            _level = UIRoot.Label(_status, "", new Vector2(0, 1), new Vector2(HpW + 33, -5), TextAnchor.UpperLeft, Gold);
            var stFrame = Framed(_status, "Stamina", new Vector2(26, -20), new Vector2(StW + 2, 4), null);
            _stFillImg = Inner(stFrame, 1, a ? a.barFillStamina : null, StCol, StW).GetComponent<Image>();
            _stFill = _stFillImg.rectTransform;
            _manaFrame = Framed(_status, "Mana", new Vector2(26, -25), new Vector2(StW + 2, 4), null);         // Mago, Sacerdotisa
            _manaFill = Inner(_manaFrame, 1, null, ManaCol, StW);
            var row = _counters = UIRoot.Rect(_status, "Counters", new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -27), new Vector2(CardW - 12, 14));
            _coins = Counter(row, a ? a.iconCoin : null, 1, out _);
            _arrows = Counter(row, a ? a.iconArrow : null, 52, out _arrowIcon);
            _summons = Counter(row, a ? a.iconSkull : null, 52, out _summonIcon);
            BuildSurvival(_status);                                              // food, warmth, torch, statuses

            // ---------------------------------------------------------- clock + threat + goals (top-right, under the minimap)
            _clock = UIRoot.Rect(root, "Clock", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-6, -74), new Vector2(120, 26)); Card(_clock);
            _phaseIcon = Icon(_clock, null, new Vector2(1, 1), new Vector2(-5, -4), 12);
            _time = UIRoot.Label(_clock, "", new Vector2(1, 1), new Vector2(-20, -3), TextAnchor.UpperRight, UIRoot.Cream);
            var gauge = UIRoot.Rect(_clock, "Threat", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-6, -17), new Vector2(10 * (Seg + 1) + 1, 5));
            gauge.gameObject.AddComponent<Image>().color = Track;
            for (int i = 0; i < 10; i++)
            {
                var seg = UIRoot.Img(gauge, null, false);
                var r = seg.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 0.5f);
                r.anchoredPosition = new Vector2(1 + i * (Seg + 1), 0); r.sizeDelta = new Vector2(Seg, 3);
                _threat[i] = seg;
            }
            UIRoot.Label(gauge, "Amenaza", new Vector2(0, 0.5f), new Vector2(-4, 5), TextAnchor.MiddleRight, Dim);

            _goals = UIRoot.Rect(root, "Objectives", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-8, -100), new Vector2(160, GoalRows * 12 + 2));
            BuildTray();
            for (int i = 0; i < GoalRows; i++)
            {
                var mark = UIRoot.Img(_trayBody, null, false);
                Place(mark.rectTransform, new Vector2(1, 1), new Vector2(-6, -7 - i * 12), new Vector2(6, 6));
                _goalMark[i] = mark;
                _goalText[i] = UIRoot.Label(_trayBody, "", new Vector2(1, 1), new Vector2(-17, -5 - i * 12), TextAnchor.UpperRight, UIRoot.Cream);
            }

            // ---------------------------------------------------------- action keys (bottom-left)
            _actions = UIRoot.Rect(root, "Actions", new Vector2(0, 0), new Vector2(0, 0), new Vector2(12, 24), new Vector2(7 * (Slot + SlotGap) + 5, 20)); var keys = Card(_actions); keys.offsetMin = new Vector2(-6, -13); keys.offsetMax = new Vector2(6, 5);
            _weaponIcon = ActionSlot(0, "J", out _);
            _heavyIcon = ActionSlot(1, "K", out _);
            _bowIcon = ActionSlot(2, "L", out _bowCount);
            _wearJ = WearBar(_weaponIcon.transform.parent); _wearL = WearBar(_bowIcon.transform.parent);
            _quickIcon = ActionSlot(3, "Q", out _quickCount);
            for (int i = 0; i < 3; i++) AbilitySlot(i);                          // active skills on 1, 2, 3 (skill tree)

            // ---------------------------------------------------------- experience (thin line at the very bottom)
            _xpBar = new GameObject("Experience", typeof(RectTransform)).GetComponent<RectTransform>();
            _xpBar.SetParent(root, false);
            _xpBar.anchorMin = new Vector2(0, 0); _xpBar.anchorMax = new Vector2(1, 0); _xpBar.pivot = new Vector2(0.5f, 0);
            _xpBar.anchoredPosition = new Vector2(0, 4); _xpBar.sizeDelta = new Vector2(-16, 4);
            _xpBar.gameObject.AddComponent<Image>().color = Track;
            var xf = UIRoot.Img(_xpBar, a ? a.barFillXp : null, false); xf.color = a && a.barFillXp ? Color.white : XpCol;
            _xpFill = xf.rectTransform; _xpFill.anchorMin = new Vector2(0, 0); _xpFill.anchorMax = new Vector2(0, 1); _xpFill.pivot = new Vector2(0, 0.5f);
            _xpFill.anchoredPosition = new Vector2(1, 0); _xpFill.sizeDelta = new Vector2(0, -2);
            _points = UIRoot.Label(root, "", new Vector2(1, 0), new Vector2(-8, 10), TextAnchor.LowerRight, Gold);

            // the hunting streak (Farming): top centre, with the time left as a thin bar
            _streak = UIRoot.Label(root, "", new Vector2(0.5f, 1), new Vector2(0, -30), TextAnchor.UpperCenter, new Color(1f, 0.62f, 0.25f));
            var sb = UIRoot.Rect(root, "StreakBar", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -44), new Vector2(60, 3));
            sb.gameObject.AddComponent<Image>().color = Track;
            _streakFill = UIRoot.Img(sb, null, false); _streakFill.color = new Color(1f, 0.62f, 0.25f);
            var sfr = _streakFill.rectTransform; sfr.anchorMin = new Vector2(0, 0); sfr.anchorMax = new Vector2(0, 1); sfr.pivot = new Vector2(0, 0.5f); sfr.sizeDelta = new Vector2(60, 0);
            _streakBar = sb;

            _help = UIRoot.Label(root, "Ctrl bloquear · F parry · Espacio rodar · 1 2 3 habilidades · E usar · I bolsa · C ficha · H árbol · M mapa · Esc menú",
                new Vector2(0.5f, 0), new Vector2(90, 12), TextAnchor.LowerCenter, new Color(1, 1, 1, 0.6f));
        }

        const float CardW = 174; RectTransform _counters;
        /// <summary>The dark card behind a group.</summary>
        static RectTransform Card(RectTransform group)
        {
            var im = UIRoot.Img(group, TalkArt.Note(), true); im.raycastTarget = false; im.color = new Color(1f, 1f, 1f, 0.86f); im.transform.SetAsFirstSibling(); UIRoot.Stretch(im.rectTransform); return im.rectTransform;
        }
        /// <summary>The card of the hero is as tall as what it holds: mana and the second row (warmth, torch) only when there are any.</summary>
        void LayStatus(bool mana)
        {
            float y = mana ? -32 : -27; _counters.anchoredPosition = new Vector2(6, y); _surv.anchoredPosition = new Vector2(6, y);
            bool two = _heatGroup.gameObject.activeSelf || _torchGroup.gameObject.activeSelf; float h = -y + (two ? 32 : 18); _status.sizeDelta = new Vector2(CardW, h); _chipRow.anchoredPosition = new Vector2(-4, -h - y - 3);
        }

        // ---------------------------------------------------------------- build helpers
        static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = anchor; r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size;
        }

        static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

        static Image Icon(RectTransform parent, Sprite s, Vector2 anchor, Vector2 pos, float size)
        {
            var im = UIRoot.Img(parent, s, false);
            Place(im.rectTransform, anchor, pos, new Vector2(size, size));
            if (s) im.color = Color.white;
            return im;
        }

        static RectTransform Framed(RectTransform parent, string name, Vector2 pos, Vector2 size, Sprite frame)
        {
            var r = UIRoot.Rect(parent, name, new Vector2(0, 1), new Vector2(0, 1), pos, size);
            var im = r.gameObject.AddComponent<Image>();
            im.sprite = frame; im.type = frame && frame.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            im.color = frame ? Color.white : Track; im.raycastTarget = false;
            return r;
        }

        /// <summary>A left-anchored fill inside a frame; its width is set every frame.</summary>
        static RectTransform Inner(RectTransform frame, float inset, Sprite s, Color c, float w)
        {
            var im = UIRoot.Img(frame, s, false);
            im.color = s ? Color.white : c;
            if (!s && c != HpCol && c != StCol) im.color = c;
            var r = im.rectTransform; r.anchorMin = new Vector2(0, 0); r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 0.5f);
            r.anchoredPosition = new Vector2(inset, 0); r.sizeDelta = new Vector2(w, -2 * inset);
            return r;
        }

        Text Counter(RectTransform row, Sprite icon, float x, out Image im)
        {
            im = UIRoot.Img(row, icon, false);
            Place(im.rectTransform, new Vector2(0, 1), new Vector2(x, 0), new Vector2(14, 14));
            if (icon) im.color = Color.white;
            return UIRoot.Label(row, "0", new Vector2(0, 1), new Vector2(x + 16, -3), TextAnchor.UpperLeft, UIRoot.Cream);
        }

        Image _wearJ, _wearL;
        Text _streak; Image _streakFill; RectTransform _streakBar; int _shownStreak = -1;

        void RefreshStreak(bool clear)
        {
            Farming.Tick();
            int n = Farming.Streak;
            bool on = clear && n >= 2;
            if (_streakBar.gameObject.activeSelf != on) { _streakBar.gameObject.SetActive(on); _streak.gameObject.SetActive(on); }
            if (!on) return;
            if (n != _shownStreak) { _shownStreak = n; _streak.text = $"RACHA {n} · x{Farming.Mult:0.00}"; }
            _streakFill.rectTransform.sizeDelta = new Vector2(60f * Farming.StreakLeft, 0);
        }

        /// <summary>A thin bar at the bottom of a slot: how worn the weapon / bow is (green -> red; gone when like new).</summary>
        Image WearBar(Transform slot)
        {
            var track = UIRoot.Rect(slot, "Wear", new Vector2(0, 0), new Vector2(0, 0), new Vector2(2, 2), new Vector2(Slot - 4, 2));
            var bg = track.gameObject.AddComponent<Image>(); bg.color = new Color(0f, 0f, 0f, 0.7f); bg.raycastTarget = false;
            var fill = UIRoot.Img(track, null, false);
            var r = fill.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 0.5f);
            r.anchoredPosition = Vector2.zero; r.sizeDelta = new Vector2(Slot - 4, 0);
            return fill;
        }

        void SetWear(Image fill, PlayerState s, string id, bool show)
        {
            var track = (RectTransform)fill.transform.parent;
            float c = string.IsNullOrEmpty(id) ? 1f : s.Condition(id);
            bool on = show && c < 0.999f;
            if (track.gameObject.activeSelf != on) track.gameObject.SetActive(on);
            if (!on) return;
            fill.rectTransform.sizeDelta = new Vector2(Mathf.Round((Slot - 4) * c), 0);
            Color col = c > 0.5f ? new Color(0.55f, 0.88f, 0.42f) : c > 0.25f ? new Color(1f, 0.8f, 0.3f) : new Color(1f, 0.35f, 0.3f);
            if (c <= 0.25f && (Time.unscaledTime % 0.8f) < 0.3f) col.a = 0.4f;          // a badly worn edge blinks
            fill.color = col;
        }

        // ---------------------------------------------------------------- active skills (keys 1, 2, 3)
        readonly Text[] _abName = new Text[3];
        readonly Image[] _abIcon = new Image[3];
        readonly Image[] _abShade = new Image[3], _abTint = new Image[3];
        readonly Text[] _abTime = new Text[3];

        void AbilitySlot(int i)
        {
            var a = GameAssets.I;
            var s = UIRoot.Rect(_actions, "Skill" + (i + 1), new Vector2(0, 0), new Vector2(0, 0), new Vector2(4 * (Slot + SlotGap) + 8 + i * (Slot + SlotGap), 0), new Vector2(Slot, Slot));
            var bg = UIRoot.Img(s, a ? a.flatSlot : null, true); Stretch(bg.rectTransform);
            bg.color = a && a.flatSlot ? new Color(1, 1, 1, 0.9f) : Track;
            _abTint[i] = UIRoot.Img(s, null, false); Stretch(_abTint[i].rectTransform);
            _abTint[i].rectTransform.offsetMin = new Vector2(3, 3); _abTint[i].rectTransform.offsetMax = new Vector2(-3, -3);
            _abName[i] = UIRoot.Label(s, "", new Vector2(0.5f, 0.5f), new Vector2(0, 5), TextAnchor.MiddleCenter, UIRoot.Cream);
            _abName[i].rectTransform.sizeDelta = new Vector2(Slot, 10);
            _abIcon[i] = UIRoot.Img(s, null, false);                       // the skill's pixel icon, like in the skill tree
            Place(_abIcon[i].rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14, 14));
            _abIcon[i].preserveAspect = true;
            var shade = UIRoot.Img(s, null, false);
            var r = shade.rectTransform; r.anchorMin = new Vector2(0, 0); r.anchorMax = new Vector2(1, 0); r.pivot = new Vector2(0.5f, 0);
            r.offsetMin = new Vector2(2, 2); r.offsetMax = new Vector2(-2, 2);
            shade.color = new Color(0.02f, 0.01f, 0.05f, 0.75f);
            _abShade[i] = shade;
            _abTime[i] = UIRoot.Label(s, "", new Vector2(0.5f, 0.5f), new Vector2(0, -3), TextAnchor.MiddleCenter, Gold);
            _abTime[i].rectTransform.sizeDelta = new Vector2(Slot, 10);
            UIRoot.Label(s, (i + 1).ToString(), new Vector2(0.5f, 0), new Vector2(0, -11), TextAnchor.LowerCenter, UIRoot.Cream);
        }

        static string Abbrev(string name)
        {
            var w = name.ToUpperInvariant().Split(' ');
            var parts = new System.Collections.Generic.List<string>();
            foreach (var x in w) if (x.Length > 2) parts.Add(x);
            if (parts.Count >= 2) return parts[0].Substring(0, 1) + parts[parts.Count - 1].Substring(0, 1);
            return parts.Count == 1 ? parts[0].Substring(0, Mathf.Min(2, parts[0].Length)) : "";
        }

        void RefreshAbilities(PlayerState st)
        {
            var ab = PlayerAbilities.Current;
            for (int i = 0; i < 3; i++)
            {
                string id = i < st.abilitySlots.Count ? st.abilitySlots[i] : "";
                var d = SkillDB.Get(id);
                bool on = d != null && d.kind == SkillKind.Active && st.SkillRank(id) > 0;
                _abName[i].text = "";
                var icon = on ? SkillIcons.For(d) : null;
                if (_abIcon[i].sprite != icon) _abIcon[i].sprite = icon;
                _abIcon[i].enabled = icon != null;
                _abIcon[i].color = Color.white;
                var c = on ? (d.ability.element != Element.None ? WeaponFx.ElementColor(d.ability.element) : new Color(1f, 0.48f, 0.29f)) : new Color(0.3f, 0.3f, 0.35f);
                c.a = on ? 0.55f : 0.25f;
                _abTint[i].color = c;
                float left = on && ab != null ? ab.Remaining(id) : 0f;
                float full = on && ab != null ? Mathf.Max(0.1f, ab.Cooldown(d)) : 1f;
                var r = _abShade[i].rectTransform;
                r.sizeDelta = new Vector2(r.sizeDelta.x, Mathf.Round((Slot - 4) * Mathf.Clamp01(left / full)));
                _abTime[i].text = left > 0 ? Mathf.CeilToInt(left).ToString() : "";
            }
        }

        Image ActionSlot(int i, string key, out Text count)
        {
            var a = GameAssets.I;
            var s = UIRoot.Rect(_actions, "Key" + key, new Vector2(0, 0), new Vector2(0, 0), new Vector2(i * (Slot + SlotGap), 0), new Vector2(Slot, Slot));
            var bg = UIRoot.Img(s, a ? a.flatSlot : null, true); Stretch(bg.rectTransform);
            bg.color = a && a.flatSlot ? new Color(1, 1, 1, 0.9f) : Track;
            var ic = UIRoot.Img(s, null, false); Place(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16, 16));
            UIRoot.Label(s, key, new Vector2(0.5f, 0), new Vector2(0, -11), TextAnchor.LowerCenter, UIRoot.Cream);
            count = UIRoot.Label(s, "", new Vector2(1, 0), new Vector2(2, -2), TextAnchor.LowerRight, UIRoot.Cream);
            return ic;
        }

        // ================================================================ refresh
        public void Refresh()
        {
            FitToParent();
            var s = GameManager.State;
            var a = GameAssets.I;
            bool clear = !WorldUI.PanelOpen;
            _status.gameObject.SetActive(clear); _clock.gameObject.SetActive(clear); _actions.gameObject.SetActive(clear && !TouchControls.Active);   // on a phone the touch buttons show the skills
            if (clear && s != null && !TouchControls.Active) RefreshAbilities(s);
            RefreshStreak(clear);
            _xpBar.gameObject.SetActive(clear); _points.gameObject.SetActive(clear);
            if (_shownAt < 0) _shownAt = Time.unscaledTime;
            float helpA = Mathf.Clamp01(1f - (Time.unscaledTime - _shownAt - 20f) / 3f);
            _help.gameObject.SetActive(clear && helpA > 0 && !TouchControls.Active && !BossHud.BarVisible);   // keyboard hints: not on a phone
            _help.color = new Color(1, 1, 1, 0.6f * helpA);
            float top = WorldUI.MinimapVisible ? -74 : -6;           // clock and goals sit under the minimap when it is shown
            _clock.anchoredPosition = new Vector2(-6, top); bool dial = _threat[0].transform.parent.gameObject.activeSelf; _clock.sizeDelta = new Vector2(Mathf.Ceil(Mathf.Max(_time.preferredWidth + 28f, dial ? 118f : 0f)), dial ? 27 : 19);
            RefreshGoals(s, clear, top - (dial ? 30 : 22));
            if (!clear) return;
            _blink += Time.unscaledDeltaTime;
            var p = PlayerController.Current;
            // texts and icons refresh 10 times a second (and only when the value changed): building strings every frame
            // fed the garbage collector, whose pauses were felt as hitches. Bars and blinking stay per frame.
            bool slow = Time.unscaledTime >= _nextSlow;
            if (slow) _nextSlow = Time.unscaledTime + 0.1f;
            RefreshSurvival();

            // ---------------------------------------------------------- life, level, stamina
            int hp = p ? p.health.hp : s.hp, max = p ? p.health.maxHP : s.maxHP;
            float f = max > 0 ? hp / (float)max : 0;
            _ghost = Mathf.MoveTowards(_ghost, f, Time.unscaledDeltaTime * 0.6f);
            if (_ghost < f) _ghost = f;
            if (hp != _lastHp || max != _lastMax) { _lastHp = hp; _lastMax = max; _hp.text = $"{hp}/{max}"; }
            SetW(_hpFill, HpW * f); SetW(_hpGhost, HpW * _ghost);
            bool low = f <= 0.25f, flash = low && (_blink % 0.6f) < 0.3f;
            _hpFillImg.color = _hpFillImg.sprite ? (flash ? new Color(1f, 0.6f, 0.6f) : Color.white) : (flash ? new Color32(0xff, 0x80, 0x80, 0xff) : HpCol);
            float beat = low ? 1f + 0.18f * Mathf.Max(0, Mathf.Sin(_blink * 9f)) : 1f;
            _heart.rectTransform.localScale = new Vector3(beat, beat, 1);
            if (a) _heart.sprite = f <= 0 ? a.heartEmpty : f < 0.5f ? a.heartHalf : a.heartFull;
            if (s.level != _lastLevel) { _lastLevel = s.level; _level.text = $"Nv {s.level}"; }

            _manaFrame.gameObject.SetActive(s.UsesMana); LayStatus(s.UsesMana);
            if (s.UsesMana) SetW(_manaFill, StW * s.Mana / Mathf.Max(1f, s.MaxMana));
            float sf = p ? p.Stamina / Mathf.Max(1f, p.MaxStamina) : 1f;
            SetW(_stFill, StW * sf);
            bool tired = p != null && p.Exhausted;
            Color stTint = tired ? ((_blink % 0.5f) < 0.25f ? StLow : new Color(StLow.r, StLow.g, StLow.b, 0.6f)) : StCol;
            _stFillImg.color = _stFillImg.sprite ? (tired ? stTint : Color.white) : stTint;

            // ---------------------------------------------------------- counters (arrows only for archers)
            if (slow) SlowRefresh(s, a);

            // ---------------------------------------------------------- experience
            bool maxed = s.level >= PlayerState.MaxLevel;
            float xf = maxed ? 1 : s.xp / (float)Mathf.Max(1, s.XpToNext);
            SetW(_xpFill, Mathf.Max(0, (_xpBar.rect.width - 2) * Mathf.Clamp01(xf)));
            _points.color = new Color(Gold.r, Gold.g, Gold.b, (_blink % 1.2f) < 0.8f ? 1f : 0.5f);
        }

        float _nextSlow, _nextGoals;
        int _lastHp = -1, _lastMax = -1, _lastLevel = -1;
        readonly System.Collections.Generic.List<(string text, Color col)> _goalLines = new System.Collections.Generic.List<(string text, Color col)>();

        void SlowRefresh(PlayerState s, GameAssets a)
        {
            _coins.text = s.coins.ToString();
            bool showArrows = TouchControls.Active && !Summoning.Cursed;      // with keys, the slot of the bow already tells them
            _arrows.text = showArrows ? s.arrows.ToString() : ""; _arrowIcon.enabled = showArrows;
            bool cursed = Summoning.Cursed;
            _summons.text = cursed ? $"{Summoning.Count}/{Summoning.Max}" : ""; _summonIcon.enabled = cursed;

            // ---------------------------------------------------------- clock + threat
            bool nada = VoidDimension.PlayerInside, hell = Beyond.Inside;
            bool night = DayNight.IsNight, indoors = Interior.Current != null || hell;
            _phaseIcon.sprite = a ? a.Icon(night ? 1 : 0) : null; _phaseIcon.color = _phaseIcon.sprite && !indoors ? Color.white : Color.clear;
            _time.text = nada ? UIRoot.Pretty(VoidDimension.RegionName(VoidDimension.Region)) + (VoidDimension.Power > 0.1f ? VoidDimension.Lit ? " · a la luz" : " · a oscuras" : "") : hell ? UIRoot.Pretty(HellDimension.RegionName(HellDimension.Region)) + $" · {HellDimension.Ambient:0}°" + (HellDimension.Sheltered && HellDimension.Power > 0.1f ? " · a cubierto" : HellDimension.Flame < 0.4f ? " · llama baja" : "") : indoors ? UIRoot.Pretty(Interior.Current.title) : $"{UIRoot.Pretty(Seasons.Name)} · Día {s.day} · {DayNight.TimeText}";
            _time.color = night && !indoors ? NightCol : UIRoot.Cream;
            _threat[0].transform.parent.gameObject.SetActive(!indoors);
            int threat = s.Threat;
            for (int i = 0; i < 10; i++)
            {
                var c = ThreatColor(i / 9f);
                _threat[i].color = i < threat ? c : new Color(c.r * 0.3f, c.g * 0.3f, c.b * 0.3f, 0.9f);
            }

            // ---------------------------------------------------------- action keys
            if (a)
            {
                var w = s.Weapon; var bw = s.Bow;
                _weaponIcon.sprite = a.ItemIcon(w.icon); _heavyIcon.sprite = a.ItemIcon(w.icon); _bowIcon.sprite = a.ItemIcon(bw.icon);
                var oil = s.oilHits > 0 ? (s.oil == "aceite_fuego" ? new Color(1f, 0.6f, 0.35f) : s.oil == "aceite_hielo" ? new Color(0.6f, 0.85f, 1f) : new Color(1f, 0.95f, 0.55f)) : Color.white;
                _weaponIcon.color = s.Broken(s.weapon) ? new Color(1f, 0.45f, 0.45f) : oil;
                SetWear(_wearJ, s, s.weapon, true);
                SetWear(_wearL, s, s.bow, !s.Class.HasBook || Spellbook.Current(s).key == "s_arco");
                _heavyIcon.color = new Color(1f, 0.8f, 0.55f);
                bool special = !string.IsNullOrEmpty(s.ammo) && s.InBag(s.ammo) > 0;
                _bowIcon.color = special ? (s.ammo == "flecha_fuego" ? new Color(1f, 0.7f, 0.4f) : s.ammo == "flecha_veneno" ? new Color(0.6f, 1f, 0.45f) : new Color(0.85f, 0.95f, 1f))
                               : s.arrows > 0 ? Color.white : new Color(1, 1, 1, 0.35f);
                _bowCount.text = special ? s.InBag(s.ammo).ToString() : s.arrows.ToString();
                if (s.Class.HasBook && Spellbook.Current(s).key != "s_arco")
                {   // the spell on L: dim while it recharges or there is no mana for it
                    var sp = Spellbook.Current(s); float wait = PlayerAbilities.Current ? PlayerAbilities.Current.Remaining(sp.skill.id) : 0f;
                    _bowIcon.sprite = SkillIcons.For(sp.skill); _bowIcon.color = wait > 0f || (s.UsesMana ? s.Mana : PlayerController.Current ? PlayerController.Current.Stamina : 99f) < sp.mana ? new Color(1, 1, 1, 0.35f) : Color.white; _bowCount.text = wait > 0f ? Mathf.CeilToInt(wait).ToString() : "";
                }
                else if (s.arrows <= 0 && !s.Class.GoodBow) { _bowIcon.color = new Color(1, 1, 1, 0.15f); _bowCount.text = ""; }
                var q = CraftDB.Get(s.quick);
                bool has = q != null && s.InBag(s.quick) > 0;
                if (s.quick == PlayerState.FlaskQuick || !has)
                {   // the healing flasks (2026-12-07): Q drinks one while you are hurt; dim when they are all drunk
                    _quickIcon.sprite = a.MatIcon(105);
                    _quickIcon.color = s.Flasks > 0 ? Color.white : new Color(1, 1, 1, 0.3f);
                    _quickCount.text = $"{s.Flasks}/{s.FlaskMax}";
                }
                else
                {
                    _quickIcon.sprite = a.MatIcon(q.icon);
                    _quickIcon.color = Color.white;
                    _quickCount.text = s.InBag(s.quick).ToString();
                }
            }

            _points.text = s.attrPoints > 0 ? $"+{s.attrPoints} puntos (C)" : "";
        }

        /// <summary>Up to five short lines, no panel: the current main quest, then every townsfolk job and contract you
        /// carry (green when it is ready to hand in), then the side quests you are furthest into.</summary>
        void RefreshGoals(PlayerState s, bool clear, float y)
        {
            _goals.anchoredPosition = new Vector2(-4, y);
            bool boss = BossHud.ObjectiveVisible;                  // a boss fight shows its own objective here
            var lines = _goalLines;
            if (Time.unscaledTime >= _nextGoals || !_goals.gameObject.activeSelf) { _nextGoals = Time.unscaledTime + 0.33f; BuildGoals(s, lines); }
            bool show = clear && !boss && lines.Count > 0;
            _goals.gameObject.SetActive(show);
            if (!show) { _tabSeen = false; return; }
            LayTray(lines);
            if (!_trayBody.gameObject.activeSelf) return;
            for (int i = 0; i < GoalRows; i++)
            {
                bool on = i < lines.Count;
                _goalMark[i].gameObject.SetActive(on); _goalText[i].gameObject.SetActive(on);
                if (!on) continue;
                _goalText[i].text = lines[i].text;
                _goalText[i].color = lines[i].col;
                _goalMark[i].color = i == 0 ? Gold : lines[i].col;
                _goalMark[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 45);      // a small diamond, like the game's objective icon
            }
        }

        static readonly System.Collections.Generic.List<(string text, Color col)> _peek = new System.Collections.Generic.List<(string text, Color col)>();
        /// <summary>The goals as the tray shows them (the journal drawer of the phone).</summary>
        public static System.Collections.Generic.List<(string text, bool ready)> Goals(PlayerState s)
        {
            BuildGoals(s, _peek); Color32 done = new Color32(0x9c, 0xe0, 0x6a, 0xff); return _peek.Select(l => (l.text, ((Color32)l.col).Equals(done))).ToList();
        }

        static void BuildGoals(PlayerState s, System.Collections.Generic.List<(string text, Color col)> lines)
        {
            lines.Clear();
            var open = Quests.Visible(s).Where(q => !q.Rewarded(s)).ToList();
            var main = QuestGuide.Tracked(s);
            if (main != null) lines.Add((UIRoot.Pretty(main.title) + (main.goal > 1 ? $" {Mathf.Min(main.progress(s), main.goal)}/{main.goal}" : "") + QuestGuide.Way(), UIRoot.Cream));
            else if (!Quests.AnyTaken(s) && QuestGuide.Target != null) lines.Add(("Tablero de misiones" + QuestGuide.Way(), UIRoot.Gold));      // no mission yet: only where they are
            if (WorldEvents.Current != null) lines.Add((UIRoot.Pretty(WorldEvents.Current.name), new Color(1f, 0.62f, 0.4f)));
            // every job and contract you carry stacks under it, the ones to hand in first (green)
            Dialogue.ActiveJobs(_jobs);
            int room = GoalRows - lines.Count;
            for (int i = 0; i < _jobs.Count && i < room; i++)
            {
                if (i == room - 1 && _jobs.Count > room) { lines.Add(($"+{_jobs.Count - i} encargos más (diario)", Dim)); break; }
                lines.Add((_jobs[i].text, _jobs[i].ready ? (Color)new Color32(0x9c, 0xe0, 0x6a, 0xff) : Dim));
            }
            Farming.Goals(s, lines, GoalRows);                                // today's challenges (Farming)
            // and the side quests you are furthest into fill what is left
            foreach (var side in open.Where(q => !q.main && q != main && q.progress(s) > 0).OrderByDescending(q => q.progress(s) / (float)q.goal))
            {
                if (lines.Count >= GoalRows) break;
                lines.Add(($"{UIRoot.Pretty(side.title)} {Mathf.Min(side.progress(s), side.goal)}/{side.goal}", SideC));
            }
        }

        static readonly System.Collections.Generic.List<(string text, bool ready)> _jobs = new System.Collections.Generic.List<(string text, bool ready)>();
        static readonly Color SideC = new Color(0.62f, 0.6f, 0.68f, 0.85f);

        // ---------------------------------------------------------------- helpers
        static void SetW(RectTransform r, float w) => r.sizeDelta = new Vector2(Mathf.Round(Mathf.Max(0, w)), r.sizeDelta.y);

        static Color ThreatColor(float t)
        {
            t = Mathf.Clamp01(t) * (ThreatRamp.Length - 1);
            int i = Mathf.Min(ThreatRamp.Length - 2, Mathf.FloorToInt(t));
            return Color.Lerp(ThreatRamp[i], ThreatRamp[i + 1], t - i);
        }
    }
}
