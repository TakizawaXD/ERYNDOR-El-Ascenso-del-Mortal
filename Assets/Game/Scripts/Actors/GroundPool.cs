using UnityEngine;

namespace WoodsGame
{
    /// <summary>A stain on the ground that hurts whoever stands in it for a while (2026-12-25): poison, magma, void.</summary>
    public class GroundPool : MonoBehaviour
    {
        static Sprite _s; float _r, _until, _born, _next, _mote; int _dmg; Element _el; Color _c; SpriteRenderer _sr; static int _count; const int Max = 24;
        static Sprite Stain()
        {
            if (_s != null) return _s; var t = new Texture2D(32, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; var px = new Color32[512];
            for (int y = 0; y < 16; y++) for (int x = 0; x < 32; x++) { float a = (x - 15.5f) / 15.5f, b = (y - 7.5f) / 7.5f, d = Mathf.Sqrt(a * a + b * b) + 0.12f * Mathf.Sin(Mathf.Atan2(b, a) * 5f); px[y * 32 + x] = d > 0.92f ? new Color32(0, 0, 0, 0) : d > 0.76f ? new Color32(90, 90, 90, 230) : d > 0.4f ? new Color32(170, 170, 170, 220) : new Color32(255, 255, 255, 210); }
            t.SetPixels32(px); t.Apply(); return _s = Sprite.Create(t, new Rect(0, 0, 32, 16), new Vector2(0.5f, 0.5f), 16);
        }
        public static void Put(Vector2 at, float radius, float secs, int dmg, Element el, Color c)
        {
            if (_count >= Max) return; var g = new GameObject("GroundPool"); g.transform.position = at; g.transform.localScale = Vector3.one * radius; var p = g.AddComponent<GroundPool>(); p._sr = g.AddComponent<SpriteRenderer>(); p._sr.sprite = Stain(); p._sr.sortingOrder = -44; p._c = c;
            p._r = radius; p._until = Time.time + secs; p._born = Time.time; p._dmg = dmg; p._el = el; p._next = Time.time + 0.35f; _count++;
        }
        void OnDestroy() => _count--;
        void Update()
        {
            float left = _until - Time.time; if (left <= 0) { Destroy(gameObject); return; } _sr.color = new Color(_c.r, _c.g, _c.b, 0.75f * Mathf.Min(1f, left, (Time.time - _born) * 4f));
            if (Time.time > _mote) { _mote = Time.time + 0.25f; Motes.One((Vector2)transform.position + new Vector2(Random.Range(-_r, _r) * 0.8f, Random.Range(-_r, _r) * 0.4f), new Vector2(0, 0.6f), _c, 0.7f, 1f); }
            if (Time.time < _next) return; var h = PlayerController.Current; if (h == null || h.health.IsDead) return; Vector2 d = (Vector2)h.transform.position - (Vector2)transform.position; d.y *= 2f; if (d.sqrMagnitude > _r * _r) return;
            _next = Time.time + 0.8f; h.health.Damage(new DamageInfo { amount = _dmg, source = Team.Enemy, element = _el, direction = Vector2.up });
        }
    }
}
