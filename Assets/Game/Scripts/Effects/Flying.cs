using UnityEngine;

namespace WoodsGame
{
    /// <summary>Things in the air that only look (the blow is of the mark on the ground, SkillMark): a rock in its arc, an icicle that comes off the ceiling, the shadow of what is above you, a rope or a tongue.</summary>
    public class Flying : MonoBehaviour
    {
        Vector2 _a, _b; float _t0, _d, _h; SpriteRenderer _sr; Sprite[] _f; bool _rope;
        static Sprite[] Art(string what) => what.Contains("/") ? PackFx.Frames(what) : StripArt.Get("Suelo/" + what, 24, 12);
        static Flying New(string what, Vector2 at, int order) { var g = new GameObject("fx_" + what); g.transform.position = at; var y = g.AddComponent<Flying>(); y._sr = g.AddComponent<SpriteRenderer>(); y._sr.sortingOrder = order; y._f = Art(what); if (y._f.Length > 0) y._sr.sprite = y._f[0]; y._t0 = Time.time; return y; }
        public static void Lob(string what, Vector2 a, Vector2 b, float secs, float high, Color c) { var y = New(what, a, 95); y._a = a; y._b = b; y._d = secs; y._h = high; y._sr.color = c; }
        public static void Drop(string what, Vector2 at, float secs) { var y = New(what, at + Vector2.up * 7f, 95); y._a = at + Vector2.up * 7f; y._b = at + Vector2.up * 0.5f; y._d = secs; y._h = 0f; }
        public static GameObject Shadow(Vector2 at, float r) { var g = new GameObject("fx_shadow"); g.transform.position = at; g.transform.localScale = Vector3.one * r; var sr = g.AddComponent<SpriteRenderer>(); var f = StripArt.Get("Suelo/sombra", 32, 8); if (f.Length > 0) sr.sprite = f[0]; sr.sortingOrder = -20; sr.color = new Color(1f, 1f, 1f, 0.6f); Destroy(g, 4f); return g; }
        public static void Rope(Vector2 a, Vector2 b, Color c, float secs)
        {
            var g = new GameObject("fx_rope"); var l = g.AddComponent<LineRenderer>(); l.positionCount = 2; l.SetPosition(0, a); l.SetPosition(1, b); l.startWidth = l.endWidth = 2f / 16f; l.sharedMaterial = Mat; l.startColor = l.endColor = c; l.sortingOrder = 88; Destroy(g, secs);
        }
        static Material _mat; static Material Mat => _mat ? _mat : _mat = new Material(Shader.Find("Sprites/Default"));
        void Update()
        {
            float k = (Time.time - _t0) / _d; if (k >= 1f) { Destroy(gameObject); return; } float q = _h == 0f ? k * k : k; transform.position = Vector2.Lerp(_a, _b, q) + Vector2.up * Mathf.Sin(k * Mathf.PI) * _h; if (_f.Length > 1) _sr.sprite = _f[(int)((Time.time - _t0) * 12f) % _f.Length];
        }
    }
}
