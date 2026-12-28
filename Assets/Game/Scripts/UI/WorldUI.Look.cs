using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>Hero customisation panel (2026-11-30), from the pause menu ("Personalizar héroe").
    ///  left   the hero, animated, painted live with the colours being chosen; name and class
    ///  right  one row per garment the hero really wears (with its current colour), then the colour palette (12 colours +
    ///         Original), fine tuning of hue, saturation and brightness, and Guardar / Restaurar / Cancelar
    /// W/S choose a row, A/D change it (garment, colour, value), Enter on a button; the mouse clicks rows and swatches.
    /// Nothing changes on the hero until Guardar (the colours are then saved with the game); Esc or Cancelar drop the changes.</summary>
    public partial class WorldUI
    {
        const float LookW = 300, LookH = 176, LookRowH = 11;
        RectTransform _look;
        Image _lookPreview;
        Material _lookMat;
        Text _lookName, _lookClass, _lookHint;
        readonly List<(Image hi, Text label, Image swatch)> _lookRows = new List<(Image, Text, Image)>();
        readonly List<Image> _lookPal = new List<Image>();
        Image _lookPalSel;
        readonly Image[] _lookBars = new Image[3];
        readonly Text[] _lookVals = new Text[3];
        string _lookChar;
        HeroLook.Garment[] _lookGarments = new HeroLook.Garment[0];
        Dictionary<string, LookEntry> _lookWork = new Dictionary<string, LookEntry>();
        int _lookRow, _lookGarment, _lookSwatch = HeroLook.Presets.Length;
        float _lookFrameT;
        const int MaxGarmentRows = 10;                   // two columns of five parts

        int RowOutfit => MaxGarmentRows;                 // 2026-12-05: ready-made outfits, every garment at once
        int RowPalette => MaxGarmentRows + 1;
        int RowHue => MaxGarmentRows + 2;
        int RowSat => MaxGarmentRows + 3;
        int RowVal => MaxGarmentRows + 4;
        int RowSave => MaxGarmentRows + 5;
        int RowReset => MaxGarmentRows + 6;
        int RowCancel => MaxGarmentRows + 7;
        int LookRows => MaxGarmentRows + 8;
        int _lookOutfit = -1;

        /// <summary>Two lines of twelve colours; "Original" closes the first one.</summary>
        static Vector2 SwatchAt(int i) => i >= HeroLook.Presets.Length ? new Vector2(44 + 12 * 10 + 4, 0) : new Vector2(44 + i % 12 * 10, i < 12 ? 5 : -5);

        void BuildLook()
        {
            _look = Panel("Customize", new Vector2(LookW, LookH));
            var box = _look.Find("Box");
            UIRoot.Backing(box, new Vector2(LookW, LookH));
            box.GetChild(box.childCount - 1).SetAsFirstSibling();                     // the backing under the panel art
            Label(box, "PERSONALIZAR HÉROE", new Vector2(0.5f, 1), new Vector2(0, -6), TextAnchor.UpperCenter, SheetGold);

            // preview
            var frame = UIRoot.Rect(box, "Preview", new Vector2(0, 1), new Vector2(0, 1), new Vector2(10, -20), new Vector2(84, 100));
            frame.gameObject.AddComponent<Image>().color = new Color32(0x1c, 0x14, 0x30, 0xff);
            frame.gameObject.AddComponent<RectMask2D>();
            _lookPreview = UIRoot.Img(frame, null, false);
            _lookPreview.rectTransform.localScale = new Vector3(2, 2, 1);
            _lookPreview.color = Color.white;                          // Img() makes a sprite-less image transparent
            _lookPreview.preserveAspect = false;
            if (HeroLook.UIMaterial != null) { _lookMat = new Material(HeroLook.UIMaterial); _lookPreview.material = _lookMat; }
            _lookName = Label(box, "", new Vector2(0, 1), new Vector2(10, -124), TextAnchor.UpperLeft, Ink);
            _lookClass = Label(box, "", new Vector2(0, 1), new Vector2(10, -136), TextAnchor.UpperLeft, Ink2);
            foreach (var t in new[] { _lookName, _lookClass }) { t.rectTransform.sizeDelta = new Vector2(84, 12); t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; }

            // rows
            const float x0 = 104, w = LookW - x0 - 10;
            for (int i = 0; i < LookRows; i++)
            {
                int k = i;
                bool part = i < MaxGarmentRows; int line = part ? i / 2 : i - MaxGarmentRows + 5;
                float y = -19 - line * LookRowH - (part ? 0 : 3) - (i > RowPalette ? 9 : 0) - (i >= RowSave ? 2 : 0);
                float x = part ? x0 + i % 2 * (w / 2 + 1) : i >= RowSave ? x0 + (i - RowSave) * (w / 3) : x0;            // the three buttons share the last line
                if (i >= RowSave) y = -19 - 10 * LookRowH - 16;
                var row = UIRoot.Rect(box, "Row" + i, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y), new Vector2(part ? w / 2 - 2 : i >= RowSave ? w / 3 - 2 : w, i == RowPalette ? 20 : LookRowH - 1));
                var hit = row.gameObject.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0); hit.raycastTarget = true;
                var hi = UIRoot.Img(row, null, false); hi.color = new Color(1f, 0.78f, 0.35f, 0f); Stretch(hi.rectTransform);
                var label = Label(row, "", new Vector2(0, 0.5f), new Vector2(3, 5), TextAnchor.MiddleLeft, Ink2);
                Image sw = null;
                if (i < MaxGarmentRows)
                {
                    sw = UIRoot.Img(row, null, false);
                    var sr = sw.rectTransform; sr.anchorMin = sr.anchorMax = new Vector2(1, 0.5f); sr.pivot = new Vector2(1, 0.5f);
                    sr.anchoredPosition = new Vector2(-3, 0); sr.sizeDelta = new Vector2(14, 7);
                }
                var trig = row.gameObject.AddComponent<EventTrigger>();
                // hovering a garment row used to make it the garment being edited: on the way down to the palette the mouse
                // crossed the other garments and the colour went to the last one (Botas). Garments change on a click only.
                AddTrigger(trig, EventTriggerType.PointerEnter, () => { if (k > RowPalette) SelectLookRow(k); });
                AddTrigger(trig, EventTriggerType.PointerClick, () => { SelectLookRow(k); LookConfirm(); });
                _lookRows.Add((hi, label, sw));
            }
            // palette swatches on the palette row
            var palRow = (RectTransform)_lookRows[RowPalette].label.transform.parent;
            for (int i = 0; i < HeroLook.Presets.Length + 1; i++)
            {
                int k = i;
                var s = UIRoot.Img(palRow, null, false); s.raycastTarget = true;
                var r = s.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0, 0.5f); r.pivot = new Vector2(0, 0.5f);
                r.anchoredPosition = SwatchAt(i); r.sizeDelta = new Vector2(8, 8);
                s.color = i < HeroLook.Presets.Length ? HeroLook.Presets[i].c : new Color(0.5f, 0.5f, 0.55f, 0.35f);
                var t = s.gameObject.AddComponent<EventTrigger>();
                AddTrigger(t, EventTriggerType.PointerClick, () => { SelectLookRow(RowPalette); PickSwatch(k); });
                _lookPal.Add(s);
            }
            _lookPalSel = UIRoot.Img(palRow, null, false); _lookPalSel.color = SheetGold;
            var ps = _lookPalSel.rectTransform; ps.anchorMin = ps.anchorMax = new Vector2(0, 0.5f); ps.pivot = new Vector2(0, 0.5f); ps.sizeDelta = new Vector2(10, 10);
            _lookPalSel.transform.SetSiblingIndex(0);
            // value bars on the hue / saturation / brightness rows
            for (int i = 0; i < 3; i++)
            {
                var rowRt = (RectTransform)_lookRows[RowHue + i].label.transform.parent;
                var track = UIRoot.Rect(rowRt, "Bar", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(70, 0), new Vector2(80, 4));
                track.pivot = new Vector2(0, 0.5f);
                track.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.03f, 0.08f, 0.95f);
                _lookBars[i] = UIRoot.Img(track, null, false); _lookBars[i].color = SheetGold;
                var br = _lookBars[i].rectTransform; br.anchorMin = Vector2.zero; br.anchorMax = new Vector2(0, 1); br.pivot = new Vector2(0, 0.5f);
                br.anchoredPosition = Vector2.zero; br.sizeDelta = Vector2.zero;
                _lookVals[i] = Label(rowRt, "", new Vector2(1, 0.5f), new Vector2(-3, 5), TextAnchor.MiddleRight, Ink);
            }
            _lookHint = Label(box, "W/S elegir · A/D cambiar · Enter aceptar · Esc cancelar", new Vector2(0.5f, 0), new Vector2(0, 4), TextAnchor.LowerCenter, Ink2);
            _look.gameObject.SetActive(false);
        }

        /// <summary>Opens the panel on the current hero with the colours it wears now.</summary>
        public static void OpenCustomize()
        {
            var ui = I; if (ui == null || ui._look == null) return;
            var s = GameManager.State;
            ui._lookChar = s.Class.Skin;
            ui._lookGarments = HeroLook.For(ui._lookChar);
            ui._lookWork = new Dictionary<string, LookEntry>();
            foreach (var kv in HeroLook.Saved(s, ui._lookChar)) ui._lookWork[kv.Key] = new LookEntry { character = kv.Value.character, garment = kv.Key, h = kv.Value.h, s = kv.Value.s, v = kv.Value.v };
            ui._lookGarment = 0; ui._lookRow = 0; ui._lookOutfit = -1;
            ui._lookName.text = UIRoot.Pretty(s.DisplayName);
            ui._lookClass.text = UIRoot.Pretty(s.Class.name);
            Open(ui._look);
            ui.RefreshLook();
            if (ui._lookGarments.Length == 0) UIRoot.Toast("ESTE HÉROE NO TIENE PRENDAS PERSONALIZABLES", 2f);
        }

        HeroLook.Garment CurGarment => _lookGarments.Length > 0 ? _lookGarments[Mathf.Clamp(_lookGarment, 0, _lookGarments.Length - 1)] : null;
        LookEntry CurEntry => CurGarment != null && _lookWork.TryGetValue(CurGarment.id, out var e) ? e : null;

        void SelectLookRow(int r)
        {
            if (r < MaxGarmentRows && r >= _lookGarments.Length) return;
            if (r != _lookRow) Sfx.Play("select", 0.5f);
            _lookRow = r;
            if (r < MaxGarmentRows) _lookGarment = r;
            RefreshLook();
        }

        /// <summary>The colour being edited (created from the garment's own colour on the first change).</summary>
        LookEntry EditEntry()
        {
            var g = CurGarment; if (g == null) return null;
            if (!_lookWork.TryGetValue(g.id, out var e) || e == null)
            {
                Color.RGBToHSV(HeroLook.Swatch(g, null), out var h, out var s, out var v);
                _lookWork[g.id] = e = new LookEntry { character = _lookChar, garment = g.id, h = h, s = s, v = v };
            }
            return e;
        }

        void PickSwatch(int i)
        {
            if (CurGarment == null) return;
            _lookSwatch = i;
            if (i >= HeroLook.Presets.Length) _lookWork.Remove(CurGarment.id);           // Original
            else
            {
                Color.RGBToHSV(HeroLook.Presets[i].c, out var h, out var s, out var v);
                var e = EditEntry(); e.h = h; e.s = s; e.v = v;
            }
            Sfx.Play("select", 0.6f);
            RefreshLook();
        }

        /// <summary>A ready-made outfit: every garment gets its colour at once (A/D or a click go through them).</summary>
        void PickOutfit(int i)
        {
            int n = HeroLook.Outfits.Length;
            if (_lookGarments.Length == 0 || n == 0) return;
            _lookOutfit = ((i % n) + n) % n;
            var o = HeroLook.Outfits[_lookOutfit];
            for (int g = 0, k = 0; g < _lookGarments.Length; g++)
            {
                if (_lookGarments[g].Body) continue;                       // clothes only: skin, hair, eyes and weapon keep yours
                Color.RGBToHSV(o.colors[k++ % o.colors.Length], out var h, out var sa, out var v);
                _lookWork[_lookGarments[g].id] = new LookEntry { character = _lookChar, garment = _lookGarments[g].id, h = h, s = sa, v = v };
            }
            Sfx.Play("select", 0.6f);
            RefreshLook();
        }

        void LookInput()
        {
            if (GameInput.Up) { int r = _lookRow - 1; if (r < MaxGarmentRows && r >= _lookGarments.Length) r = Mathf.Max(0, _lookGarments.Length - 1); SelectLookRow(Mathf.Max(0, r)); return; }
            if (GameInput.Down) { int r = _lookRow + 1; if (r < MaxGarmentRows && r >= _lookGarments.Length) r = RowOutfit; SelectLookRow(Mathf.Min(LookRows - 1, r)); return; }
            int dir = GameInput.Left ? -1 : GameInput.Right ? 1 : 0;
            if (dir != 0)
            {
                if (_lookRow < MaxGarmentRows && _lookGarments.Length > 0) SelectLookRow((_lookGarment + dir + _lookGarments.Length) % _lookGarments.Length);
                else if (_lookRow == RowOutfit) PickOutfit(_lookOutfit + dir);
                else if (_lookRow == RowPalette) PickSwatch((_lookSwatch + dir + HeroLook.Presets.Length + 1) % (HeroLook.Presets.Length + 1));
                else if (_lookRow >= RowHue && _lookRow <= RowVal && CurGarment != null)
                {
                    var e = EditEntry();
                    if (_lookRow == RowHue) e.h = Mathf.Repeat(e.h + dir / 24f, 1f);
                    else if (_lookRow == RowSat) e.s = Mathf.Clamp01(e.s + dir * 0.1f);
                    else e.v = Mathf.Clamp(e.v + dir * 0.08f, 0.1f, 1f);
                    Sfx.Play("select", 0.4f);
                    RefreshLook();
                }
                return;
            }
            if (GameInput.Confirm) LookConfirm();
        }

        void LookConfirm()
        {
            if (_lookRow == RowSave)
            {
                var s = GameManager.State;
                HeroLook.Store(s, _lookChar, _lookWork);
                HeroLook.ApplyToPlayer(PlayerController.Current);
                GameManager.AutoSave();
                Sfx.Play("equip", 0.8f);
                UIRoot.Toast("APARIENCIA GUARDADA", 1.6f);
                CloseAll();
            }
            else if (_lookRow == RowOutfit) PickOutfit(_lookOutfit + 1);
            else if (_lookRow == RowReset) { _lookWork.Clear(); _lookOutfit = -1; _lookSwatch = HeroLook.Presets.Length; Sfx.Play("cancel", 0.6f); RefreshLook(); }
            else if (_lookRow == RowCancel) { Sfx.Play("cancel", 0.6f); CloseAll(); }
        }

        void RefreshLook()
        {
            for (int i = 0; i < LookRows; i++)
            {
                var (hi, label, sw) = _lookRows[i];
                bool sel = i == _lookRow;
                hi.color = new Color(1f, 0.78f, 0.35f, sel ? 0.18f : 0f);
                label.color = sel ? (Color)SheetGold : Ink2;
                if (i < MaxGarmentRows)
                {
                    bool on = i < _lookGarments.Length;
                    label.gameObject.SetActive(on); sw.gameObject.SetActive(on);
                    if (!on) continue;
                    var g = _lookGarments[i];
                    label.text = UIRoot.Pretty(g.name);
                    if (i == _lookGarment && !sel) label.color = Ink;
                    _lookWork.TryGetValue(g.id, out var e);
                    sw.color = HeroLook.Swatch(g, e);
                    continue;
                }
                if (i == RowOutfit)
                {
                    label.text = UIRoot.Pretty("Conjunto:  < " + (_lookOutfit < 0 ? "Ninguno" : HeroLook.Outfits[_lookOutfit].name) + " >");
                    continue;
                }
                label.text = UIRoot.Pretty(i == RowPalette ? "Color" : i == RowHue ? "Tono" : i == RowSat ? "Saturación" : i == RowVal ? "Brillo"
                                           : i == RowSave ? "Guardar" : i == RowReset ? "Originales" : "Cancelar");
            }
            // palette selection mark, value bars of the garment being edited
            var cur = CurEntry;
            _lookPalSel.rectTransform.anchoredPosition = SwatchAt(_lookSwatch) - new Vector2(1, 0);
            float[] vals = cur != null ? new[] { cur.h, cur.s, cur.v } : new[] { 0f, 0f, 0f };
            for (int i = 0; i < 3; i++)
            {
                _lookBars[i].rectTransform.sizeDelta = new Vector2(80 * vals[i], 0);
                _lookVals[i].text = cur != null ? Mathf.RoundToInt(vals[i] * (i == 0 ? 360 : 100)) + (i == 0 ? "°" : "%") : "-";
            }
            if (_lookMat != null) HeroLook.ApplyTo(_lookMat, _lookChar, _lookWork);
        }

        void AnimateLook()
        {
            var frames = GameAssets.I ? GameAssets.I.ClassIdle(GameManager.State.Look) : null;
            if (frames == null || frames.Length == 0) return;
            _lookFrameT += Time.unscaledDeltaTime * 8f;
            var f = frames[(int)_lookFrameT % frames.Length];
            if (_lookPreview.sprite != f) UIRoot.ShowCharacter(_lookPreview, f, new Vector2(0, -44));
        }
    }
}
