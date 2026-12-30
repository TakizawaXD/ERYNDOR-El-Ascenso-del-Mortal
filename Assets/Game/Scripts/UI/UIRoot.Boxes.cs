using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>Every box with words in it (2026-12-26), in the look of the conversation box (TalkArt): the plate for what you read
    /// (signs, passers-by) with the speaker on a red ribbon and as tall as its text, the small plate behind the notices, the band
    /// behind the titles and the bubbles over people's heads.</summary>
    public partial class UIRoot
    {
        const float BoxW = 304f, BoxText = 280f, TypeSpeed = 90f;
        RectTransform _dialogRibbon, _dialogNext; Text _dialogName; Image _toastBox, _titleBox; float _titleFrom, _titleGap; const float Small = 0.75f, NoteW = 190f;      // notices: size of their letters, and where they wrap
        string _full = ""; float _typed, _openT; string _toastWas, _titleWas;

        void BuildBoxes()
        {
            _dialog = Rect(_root, "Dialog", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(BoxW, 44));
            Stretch(Img(_dialog, TalkArt.Plate(), true).rectTransform);
            _dialogText = Label(_dialog, "", new Vector2(0, 1), new Vector2(12, -11), TextAnchor.UpperLeft, new Color32(0xf0, 0xe8, 0xd8, 0xff));
            _dialogText.rectTransform.sizeDelta = new Vector2(BoxText, 12); _dialogText.horizontalOverflow = HorizontalWrapMode.Wrap; _dialogText.supportRichText = true;
            _dialogRibbon = Rect(_dialog, "Ribbon", new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, 8), new Vector2(80, 14));
            var rib = _dialogRibbon.gameObject.AddComponent<Image>(); rib.sprite = TalkArt.Ribbon(); rib.type = Image.Type.Sliced; rib.raycastTarget = false;
            _dialogName = Label(_dialogRibbon, "", new Vector2(0, 0.5f), new Vector2(9, 2), TextAnchor.MiddleLeft, Cream);
            // the key that goes on, with its arrow
            _dialogNext = Rect(_dialog, "Next", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-9, 5), new Vector2(26, 13));
            var key = Img(_dialogNext, TalkArt.Note(), true).rectTransform; key.anchorMin = key.anchorMax = key.pivot = new Vector2(0, 0.5f); key.anchoredPosition = Vector2.zero; key.sizeDelta = new Vector2(14, 13);
            Label(key, "E", new Vector2(0.5f, 0.5f), new Vector2(0, 1), TextAnchor.MiddleCenter, Gold);
            var arrow = Img(_dialogNext, TalkArt.Arrow(), false); arrow.name = "Arrow"; arrow.rectTransform.anchorMin = arrow.rectTransform.anchorMax = new Vector2(1, 0.5f); arrow.rectTransform.sizeDelta = new Vector2(5, 7);

            _toastBox = Behind(_toast, TalkArt.Chip(), true); _titleBox = Behind(_title, TalkArt.Chip(), true);
            _toast.horizontalOverflow = HorizontalWrapMode.Wrap; _subtitle.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        static Image Behind(Text t, Sprite art, bool sliced)
        {
            var im = Img(t.transform.parent, art, sliced); im.transform.SetSiblingIndex(t.transform.GetSiblingIndex()); im.enabled = false;
            var r = im.rectTransform; r.anchorMin = r.anchorMax = t.rectTransform.anchorMin; return im;
        }

        /// <summary>"NAME: words" splits in the ribbon and the text; a sentence that merely has a colon does not.</summary>
        public static bool Speaker(string s, out string who, out string words)
        {
            who = ""; words = s ?? ""; int k = words.IndexOf(": ", System.StringComparison.Ordinal); if (k < 2 || k > 40) return false;
            string n = words.Substring(0, k); if (n.IndexOfAny(new[] { '.', ',', '\n', '«', '¿', '¡' }) >= 0 || n != n.ToUpperInvariant() && n.Split(' ').Length > 2) return false;
            if (n.Split(' ').Length > 4 && !n.StartsWith("SU MAJESTAD")) return false;
            who = n; words = words.Substring(k + 2); return true;
        }

        void OpenBox(string text)
        {
            bool named = Speaker(text, out var who, out var words); _full = Pretty(words); _typed = 0; _openT = 0;
            _dialogRibbon.gameObject.SetActive(named); _dialogName.text = Pretty(who); if (named) _dialogRibbon.sizeDelta = new Vector2(Mathf.Clamp(_dialogName.preferredWidth + 20, 44, BoxW - 20), 14);
            _dialog.gameObject.SetActive(true); _dialogOpenedAt = Time.unscaledTime; _dialogText.text = _full;
            float h = Mathf.Max(11, _dialogText.preferredHeight), top = named ? 13 : 11; var r = _dialogText.rectTransform; r.anchoredPosition = new Vector2(12, -top); r.sizeDelta = new Vector2(BoxText, h);
            _dialog.sizeDelta = new Vector2(BoxW, Mathf.Max(40, top + h + 17)); if (_full.IndexOf('<') >= 0) _typed = _full.Length; TypeBox();
        }

        /// <summary>The words that are not said yet are there, but unseen: so no word jumps to the next line while it is typed.</summary>
        void TypeBox()
        {
            int n = Mathf.Min(_full.Length, (int)_typed); _dialogText.text = n >= _full.Length ? _full : _full.Substring(0, n) + "<color=#00000000>" + _full.Substring(n) + "</color>";
            _dialogNext.gameObject.SetActive(n >= _full.Length);
        }

        void UpdateBoxes()
        {
            float dt = Time.unscaledDeltaTime;
            if (DialogOpen)
            {
                if (_openT < 1f) { _openT = Mathf.Min(1f, _openT + dt / 0.16f); _dialog.anchoredPosition = new Vector2(0, Mathf.Round(Mathf.Lerp(-20f, 6f, 1f - Mathf.Pow(1f - _openT, 3f)))); }
                if (_typed < _full.Length) { _typed += dt * TypeSpeed; TypeBox(); }
                else { var a = (RectTransform)_dialogNext.Find("Arrow"); a.anchoredPosition = new Vector2(-3 + Mathf.Round(Mathf.Sin(Time.unscaledTime * 6f)), 0); }
                if ((GameInput.Confirm || GameInput.Interact) && Time.unscaledTime > _dialogOpenedAt + 0.15f)
                { if (_typed < _full.Length) { _typed = _full.Length; TypeBox(); } else _dialog.gameObject.SetActive(false); }        // first all the words, then goodbye
            }
            // the notice
            bool card = _title.text.Length > 0; if (card && _toast.text.Length > 0) _toastUntil += Time.unscaledDeltaTime; _toast.enabled = !card; _toastBox.enabled = !card && _toast.text.Length > 0;      // a note waits for the title card to leave
            if (_toast.text != _toastWas)
            {
                _toastWas = _toast.text; _toast.rectTransform.localScale = Vector3.one * Small; var v = Fit(_toast, NoteW) * Small; _toastBox.rectTransform.sizeDelta = v + new Vector2(12, 6); _toastBox.rectTransform.pivot = new Vector2(0.5f, 1); _toastBox.rectTransform.anchoredPosition = _toast.rectTransform.anchoredPosition + new Vector2(0, 2f);
            }
            // the title: a small tag at the top, never across the screen (2026-12-28)
            _titleBox.enabled = _title.text.Length > 0 && !WorldUI.PanelOpen; string both = _title.text + "|" + _subtitle.text;
            if (both != _titleWas)
            {
                _titleWas = both; _titleFrom = Time.unscaledTime; foreach (var t in new[] { _title, _subtitle }) { var r = t.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 1); r.localScale = Vector3.one * Small; t.alignment = TextAnchor.UpperCenter; }
                var a = Fit(_title, NoteW) * Small; var b = _subtitle.text.Length > 0 ? Fit(_subtitle, NoteW) * Small : Vector2.zero; _titleGap = a.y + 1f;
                _titleBox.rectTransform.anchorMin = _titleBox.rectTransform.anchorMax = _titleBox.rectTransform.pivot = new Vector2(0.5f, 1); _titleBox.rectTransform.sizeDelta = new Vector2(Mathf.Max(a.x, b.x) + 14, a.y + (b.y > 0 ? b.y + 1f : 0) + 6);
            }
            if (_title.text.Length > 0)
            {
                float k = Mathf.Clamp01(Mathf.Min((Time.unscaledTime - _titleFrom) / 0.15f, (_titleUntil - Time.unscaledTime) / 0.25f)), y = -41f + Mathf.Round((1f - k) * 4f); _titleBox.rectTransform.anchoredPosition = new Vector2(0, y); _title.rectTransform.anchoredPosition = new Vector2(0, y - 3); _subtitle.rectTransform.anchoredPosition = new Vector2(0, y - 3 - _titleGap);
                _titleBox.color = new Color(1, 1, 1, k); _title.color = new Color(Gold.r, Gold.g, Gold.b, k); _subtitle.color = new Color(0.86f, 0.84f, 0.92f, k);
            }
            UpdateSays();
        }

        /// <summary>Gives a text the width it needs (up to max, then it wraps) and returns the size of its words.</summary>
        static Vector2 Fit(Text t, float max)
        {
            t.horizontalOverflow = HorizontalWrapMode.Wrap; var r = t.rectTransform; float w = Mathf.Min(max, Mathf.Ceil(t.preferredWidth) + 2); r.sizeDelta = new Vector2(w, 12); float h = Mathf.Ceil(t.preferredHeight); r.sizeDelta = new Vector2(w, h); return new Vector2(w, h);
        }

        // ================================================================ bubbles
        class Bubble { public RectTransform box; public CanvasGroup group; public RectTransform tail; public Transform who; public float until; }
        const float SayScale = 0.7f;            // small: what somebody says must not cover the street (2026-12-29)
        readonly List<Bubble> _says = new List<Bubble>();

        /// <summary>A short line said by a townsperson, in a bubble over their head for a few seconds.</summary>
        public static void Say(Transform who, string text, float seconds = 2.4f) => Say(who, text, seconds, Cream);

        /// <summary>Same, in a colour (enemies speak in red, their leaders in gold).</summary>
        public static void Say(Transform who, string text, float seconds, Color color)
        {
            if (_i == null || who == null || !_i._hud.gameObject.activeSelf || string.IsNullOrEmpty(text)) return;
            var ui = _i; for (int i = ui._says.Count - 1; i >= 0; i--) if (ui._says[i].who == who) { if (ui._says[i].box) Destroy(ui._says[i].box.gameObject); ui._says.RemoveAt(i); }
            var box = Rect(ui._popups, "Say", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero); box.pivot = new Vector2(0.5f, 0); box.localScale = Vector3.one * SayScale;
            Stretch(Img(box, TalkArt.Note(), true).rectTransform); var tail = Img(box, TalkArt.Tail(), false).rectTransform; tail.anchorMin = tail.anchorMax = new Vector2(0.5f, 0); tail.pivot = new Vector2(0.5f, 1); tail.sizeDelta = new Vector2(7, 5); tail.anchoredPosition = new Vector2(0, 2);
            var t = Label(box, text, new Vector2(0.5f, 0.5f), new Vector2(0, 2), TextAnchor.MiddleCenter, color); var v = Fit(t, 130f); box.sizeDelta = v + new Vector2(12, 9);     // the letters sit low in their line: two pixels up, and air all around
            var g = box.gameObject.AddComponent<CanvasGroup>(); g.blocksRaycasts = false; g.interactable = false; g.alpha = 0; ui._says.Add(new Bubble { box = box, group = g, tail = tail, who = who, until = Time.time + seconds });
        }

        void UpdateSays()
        {
            var cam = Camera.main; var size = _root.rect.size;
            for (int i = _says.Count - 1; i >= 0; i--)
            {
                var b = _says[i]; if (b.box == null || b.who == null || Time.time > b.until || cam == null) { if (b.box) Destroy(b.box.gameObject); _says.RemoveAt(i); continue; }
                Vector3 vp = cam.WorldToViewportPoint((Vector2)b.who.position + Vector2.up * 1.6f); float x = Mathf.Round(vp.x * size.x), y = Mathf.Round(vp.y * size.y) + 3, half = b.box.sizeDelta.x * 0.5f * SayScale;
                float at = vp.x > 0f && vp.x < 1f ? Mathf.Clamp(x, half + 2, size.x - half - 2) : x; b.box.anchoredPosition = new Vector2(Mathf.Round(at), y); b.tail.anchoredPosition = new Vector2(Mathf.Clamp(x - at, -half + 7, half - 7) / SayScale, 2);
                b.group.alpha = Mathf.Clamp01((b.until - Time.time) * 3f);
            }
        }
    }
}
