using UnityEngine;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>The survival line under the life bar (2026-12-07): food, warmth (only in the cold lands or while you are
    /// cold), the torch's flame, and a row of chips with the statuses hurting you, each with the time it has left.
    /// No words: icons and bars.</summary>
    public partial class Hud
    {
        const int MaxChips = 8;
        const float SurvW = 40f, FoodW = 44f;
        static readonly Color FoodCol = new Color32(0xf0, 0xa8, 0x48, 0xff), HeatCol = new Color32(0x9c, 0xd8, 0xff, 0xff);
        static readonly Color TorchCol = new Color32(0xff, 0xb0, 0x40, 0xff), LowCol = new Color32(0xe8, 0x48, 0x48, 0xff);

        RectTransform _surv, _foodFill, _heatFill, _torchFill, _heatGroup, _torchGroup, _chipRow;
        Image _foodIcon, _heatIcon, _foodFillImg, _heatFillImg;
        readonly Image[] _chipBg = new Image[MaxChips], _chipGlyph = new Image[MaxChips];
        readonly RectTransform[] _chipTime = new RectTransform[MaxChips];

        void BuildSurvival(RectTransform status)
        {
            _surv = UIRoot.Rect(status, "Survival", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -43), new Vector2(170, 34));
            _foodIcon = Glyph(_surv, StatusArt.Food, new Vector2(102, -1), FoodCol);
            _foodFill = SmallBar(_surv, new Vector2(116, -5), FoodCol, out _foodFillImg, FoodW);

            _heatGroup = UIRoot.Rect(_surv, "Warmth", new Vector2(0, 1), new Vector2(0, 1), new Vector2(1, -15), new Vector2(60, 14));
            _heatIcon = Glyph(_heatGroup, StatusArt.Heat, new Vector2(0, 0), HeatCol);
            _heatFill = SmallBar(_heatGroup, new Vector2(15, -6), HeatCol, out _heatFillImg);

            _torchGroup = UIRoot.Rect(_surv, "Torch", new Vector2(0, 1), new Vector2(0, 1), new Vector2(102, -15), new Vector2(46, 14));
            Glyph(_torchGroup, StatusArt.Torch, new Vector2(0, 0), TorchCol);
            _torchFill = SmallBar(_torchGroup, new Vector2(15, -6), TorchCol, out _, 28f);

            _chipRow = UIRoot.Rect(_surv, "Statuses", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -15), new Vector2(170, 20));
            for (int i = 0; i < MaxChips; i++)
            {
                var bg = UIRoot.Img(_chipRow, StatusArt.Square, false);
                Place(bg.rectTransform, new Vector2(0, 1), new Vector2(1 + i * 21, 0), new Vector2(19, 19));
                bg.raycastTarget = false;
                _chipBg[i] = bg;
                var g = UIRoot.Img(bg.rectTransform, null, false);
                Place(g.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -1.5f), new Vector2(16, 16));
                g.raycastTarget = false;
                _chipGlyph[i] = g;
                var t = UIRoot.Img(bg.rectTransform, StatusArt.Square, false);
                Place(t.rectTransform, new Vector2(0, 0), new Vector2(1, 0.5f), new Vector2(17, 1.5f));
                t.raycastTarget = false;
                _chipTime[i] = t.rectTransform;
                bg.gameObject.SetActive(false);
            }
        }

        static Image Glyph(RectTransform parent, int glyph, Vector2 pos, Color c)
        {
            var im = UIRoot.Img(parent, StatusArt.Glyph(glyph), false);
            Place(im.rectTransform, new Vector2(0, 1), pos, new Vector2(12, 12));
            im.color = c; im.raycastTarget = false;
            return im;
        }

        static RectTransform SmallBar(RectTransform parent, Vector2 pos, Color c, out Image fill, float w = SurvW)
        {
            var frame = Framed(parent, "Bar", pos, new Vector2(w + 2, 4), null);
            var im = UIRoot.Img(frame, StatusArt.Square, false);
            var r = im.rectTransform;
            r.anchorMin = new Vector2(0, 0); r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 0.5f);
            r.anchoredPosition = new Vector2(1, 0); r.sizeDelta = new Vector2(w, -2);
            im.color = c; im.raycastTarget = false;
            fill = im;
            return r;
        }

        void RefreshSurvival()
        {
            if (_surv == null) return;
            // food
            float food = Survival.Food / 100f;
            SetW(_foodFill, FoodW * food);
            bool hungry = food <= 0.25f, blink = (_blink % 0.6f) < 0.3f;
            _foodFillImg.color = hungry && blink ? LowCol : FoodCol;
            _foodIcon.color = hungry && blink ? LowCol : FoodCol;

            // warmth: only where it matters
            bool inVoid = VoidDimension.PlayerInside, inHell = inVoid || HellDimension.PlayerInside;                 // there the bar is how much heat you can still take
            float heat = inVoid ? 1f - VoidDimension.Exposure : inHell ? 1f - Mathf.Max(HellDimension.Heat, HellDimension.Chill, HellDimension.Exposure) : Survival.Warmth / 100f;
            bool showHeat = inHell ? heat < 0.97f : Survival.InCold || heat < 0.99f;
            if (_heatGroup.gameObject.activeSelf != showHeat) _heatGroup.gameObject.SetActive(showHeat);
            if (showHeat)
            {
                SetW(_heatFill, SurvW * heat);
                bool cold = heat <= 0.25f;
                var c = Survival.InBlizzard ? Color.Lerp(HeatCol, Color.white, 0.5f + 0.5f * Mathf.Sin(_blink * 8f)) : HeatCol;
                _heatFillImg.color = cold && blink ? LowCol : c;
                _heatIcon.color = cold && blink ? LowCol : c;
            }

            // torch
            bool torch = Survival.TorchLeft > 0f;
            if (_torchGroup.gameObject.activeSelf != torch) _torchGroup.gameObject.SetActive(torch);
            if (torch) SetW(_torchFill, 28f * Mathf.Clamp01(Survival.TorchLeft / Survival.TorchSeconds));

            // statuses
            var list = StatusFx.Shown();
            for (int i = 0; i < MaxChips; i++)
            {
                bool on = i < list.Count;
                if (_chipBg[i].gameObject.activeSelf != on) _chipBg[i].gameObject.SetActive(on);
                if (!on) continue;
                var (def, left, total) = list[i];
                var col = def.color;
                _chipBg[i].color = new Color(col.r * 0.25f, col.g * 0.25f, col.b * 0.25f, 0.85f);
                _chipGlyph[i].sprite = StatusArt.Glyph(def.glyph);
                float pulse = left < 2f && blink ? 0.5f : 1f;
                _chipGlyph[i].color = new Color(col.r, col.g, col.b, pulse);
                SetW(_chipTime[i], 17f * Mathf.Clamp01(total > 0 ? left / total : 0f));
                _chipTime[i].GetComponent<Image>().color = col;
            }
        }
    }
}
