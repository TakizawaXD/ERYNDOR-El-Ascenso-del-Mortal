using UnityEngine;

namespace WoodsGame
{
    /// <summary>The guard of those who fight with magic (user, 2026-12-29): instead of a shield, a dome of force around them that stops the blows from
    /// every side. Drawn pixel by pixel at the size of the hero's own pixels; it grows out of him, shimmers, and flashes where it is hit.
    /// The others guard with their shield or their weapon: Tools/CharAnim/guardia.py.</summary>
    public class GuardField : MonoBehaviour
    {
        const int N = 48; static Color32[] _px; Texture2D _tex; Sprite _pic; SpriteRenderer _sr, _hero; Color _c; float _k, _hitAt = -9f, _drawn; Vector2 _hit; bool _on;

        /// <summary>The colour of the magic of that class, or null: it does not use any to defend itself.</summary>
        public static Color? Of(KnightClass k) => k == null ? (Color?)null : k.id == "mage" ? (k.female ? new Color(0.82f, 0.55f, 1f) : new Color(0.45f, 0.78f, 1f)) : k.id == "paladin" ? new Color(1f, 0.86f, 0.42f) : (Color?)null;
        public bool Up => _on;

        /// <summary>Raises or lowers it.</summary>
        public static void Set(PlayerController p, bool on)
        {
            if (p == null || p.BodyRenderer == null) return; var f = p.GetComponentInChildren<GuardField>(true); if (!on) { if (f) f._on = false; return; }
            var c = Of(KnightClass.Get(GameManager.State.Look)); if (c == null) return;
            if (!f) { f = new GameObject("GuardField").AddComponent<GuardField>(); f.transform.SetParent(p.transform, false); f.Make(p.BodyRenderer); }
            f._c = c.Value; f._on = true; if (f._k <= 0f) Sfx.PlayAt("magic", p.Body, 0.35f); f.gameObject.SetActive(true);
        }
        /// <summary>A blow against it, coming that way.</summary>
        public static void Struck(PlayerController p, Vector2 dir) { var f = p ? p.GetComponentInChildren<GuardField>() : null; if (!f) return; f._hitAt = Time.time; f._hit = dir.sqrMagnitude > 0.01f ? -dir.normalized : Vector2.up; Sfx.PlayAt("magic", p.Body, 0.5f); }

        void Make(SpriteRenderer hero)
        {
            _hero = hero; _px ??= new Color32[N * N]; _tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "campo" };
            _pic = Sprite.Create(_tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 16, 0, SpriteMeshType.FullRect); _sr = gameObject.AddComponent<SpriteRenderer>(); _sr.sprite = _pic; transform.localPosition = new Vector3(0, 9f / 16f, 0);
        }
        void OnDestroy() { if (_pic) Destroy(_pic); if (_tex) Destroy(_tex); }

        void LateUpdate()
        {
            _k = Mathf.MoveTowards(_k, _on ? 1f : 0f, Time.deltaTime / (_on ? 0.12f : 0.16f)); if (_k <= 0f && !_on) { gameObject.SetActive(false); return; }
            if (_hero) { _sr.sortingLayerID = _hero.sortingLayerID; _sr.sortingOrder = _hero.sortingOrder + 2; }
            if (Time.time - _drawn < 0.04f) return; _drawn = Time.time; Draw();
        }

        void Draw()
        {
            float rx = 17f * Mathf.Lerp(0.55f, 1f, _k), ry = 16f * Mathf.Lerp(0.55f, 1f, _k), t = Time.time, hit = Mathf.Clamp01(1f - (Time.time - _hitAt) / 0.35f), band = Mathf.Repeat(t * 0.7f, 1.6f) * 2f - 1.3f;
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f - N / 2f) / rx, dy = (y + 0.5f - N / 2f) / ry, d = Mathf.Sqrt(dx * dx + dy * dy); if (d > 1f) { _px[y * N + x] = default; continue; }
                float rim = 1f - 1.15f / rx, a = d > rim ? 0.85f : d > rim - 1.2f / rx ? 0.4f : 0.13f; float white = d > rim ? 0.35f : 0f;
                if (d <= rim) { if (Mathf.Abs(dy + dx * 0.35f - band) < 0.09f) a += 0.16f; if (d > 0.72f && d < 0.8f && dx < -0.2f && dy > 0.25f) { a = 0.75f; white = 0.8f; } }     // the glint that climbs, and the shine of the glass
                if (hit > 0f) { float w = Mathf.Sqrt((dx - _hit.x * 0.9f) * (dx - _hit.x * 0.9f) + (dy - _hit.y * 0.9f) * (dy - _hit.y * 0.9f)); if (Mathf.Abs(w - (1f - hit) * 1.7f) < 0.13f) { a = Mathf.Max(a, 0.8f * hit); white = 0.7f; } a = Mathf.Min(1f, a + 0.15f * hit); }
                Color c = Color.Lerp(_c, Color.white, white); c.a = a * _k; _px[y * N + x] = c;
            }
            _tex.SetPixels32(_px); _tex.Apply(false);
        }
    }
}
