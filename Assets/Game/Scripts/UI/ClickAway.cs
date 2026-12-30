using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>Every window closes with the mouse or a finger (2026-12-29): its X in the corner, or a click outside of its box. The right button
    /// closes too (GameInput.Back).</summary>
    public class ClickAway : MonoBehaviour, IPointerClickHandler
    {
        public RectTransform box; public Action close; float _opened;
        void OnEnable() => _opened = Time.unscaledTime;
        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || Time.unscaledTime - _opened < 0.25f || box == null) return;
            if (!RectTransformUtility.RectangleContainsScreenPoint(box, e.position, e.pressEventCamera)) close?.Invoke();
        }

        /// <summary>The window behind this sheet: click outside closes it; with the X if it has none of its own.</summary>
        public static void On(RectTransform dim, RectTransform box, Action close, bool cross)
        {
            var c = dim.gameObject.AddComponent<ClickAway>(); c.box = box; c.close = close; if (!cross) return;
            var r = UIRoot.Rect(box, "Cerrar", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-4, -4), new Vector2(11, 11));
            var im = r.gameObject.AddComponent<Image>(); im.sprite = Cross(); im.raycastTarget = true; im.raycastPadding = new Vector4(-4, -4, -4, -4);
            var b = r.gameObject.AddComponent<Button>(); b.navigation = new Navigation { mode = Navigation.Mode.None };
            var k = b.colors; k.normalColor = new Color(0.86f, 0.86f, 0.86f); k.highlightedColor = Color.white; k.selectedColor = k.normalColor; k.pressedColor = new Color(0.65f, 0.65f, 0.65f); k.fadeDuration = 0; b.colors = k;
            b.onClick.AddListener(() => close());
            var on = r.gameObject.AddComponent<OnTop>(); on.enabled = true;
        }

        /// <summary>Whatever a window builds later stays under its X.</summary>
        class OnTop : MonoBehaviour { void OnEnable() => transform.SetAsLastSibling(); }

        static Sprite _x;
        static Sprite Cross()
        {
            if (_x) return _x; string[] a = { "kkkkkkkkkkk", "kgggggggggk", "kgrrrrrrrgk", "kgrwrrrwrgk", "kgrrwrwrrgk", "kgrrrwrrrgk", "kgrrwrwrrgk", "kgrwrrrwrgk", "kgddddddd gk".Replace(" ", ""), "kgggggggggk", "kkkkkkkkkkk" };
            var t = new Texture2D(11, 11, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "cerrar" };
            for (int y = 0; y < 11; y++) for (int x = 0; x < 11; x++) { char c = a[10 - y][x]; t.SetPixel(x, y, c == 'k' ? new Color32(31, 26, 26, 255) : c == 'g' ? new Color32(216, 168, 72, 255) : c == 'w' ? new Color32(250, 240, 224, 255) : c == 'd' ? new Color32(96, 26, 34, 255) : new Color32(146, 40, 46, 255)); }
            t.Apply(); return _x = Sprite.Create(t, new Rect(0, 0, 11, 11), new Vector2(0.5f, 0.5f), 1);
        }
    }
}
