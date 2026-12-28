using UnityEngine;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>The poison is felt on screen (2026-12-07): while the hero is poisoned, a sickly green haze pulses at the
    /// edges of the view, stronger with every dose. It fades away when the poison is cured or runs out.</summary>
    public class PoisonVignette : MonoBehaviour
    {
        Image _img, _cold;
        float _a, _ca;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<PoisonVignette>() != null) return;
            var go = new GameObject("PoisonVignette");
            DontDestroyOnLoad(go);
            go.AddComponent<PoisonVignette>().Build();
        }

        void Build()
        {
            var root = UIRoot.CreateCanvas(transform, 40);
            _img = UIRoot.Img(root, MakeVignette(), false);
            UIRoot.Stretch(_img.rectTransform);
            _img.color = new Color(1, 1, 1, 0);
            _cold = UIRoot.Img(root, MakeVignette(new Color32(255, 255, 255, 255)), false);   // the cold and the darkness (2026-12-07)
            UIRoot.Stretch(_cold.rectTransform);
            _cold.color = Color.clear;
        }

        static Sprite MakeVignette() => MakeVignette(new Color32(70, 190, 40, 255));

        static Sprite MakeVignette(Color32 col)
        {
            const int w = 64, h = 36;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f) / w * 2f - 1f, dy = (y + 0.5f) / h * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx * 0.9f + dy * dy * 1.1f);
                    float a = Mathf.Clamp01((d - 0.55f) / 0.6f);
                    px[y * w + x] = new Color32(col.r, col.g, col.b, (byte)(a * a * 255));
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }

        void Update()
        {
            var p = PlayerController.Current;
            bool on = p != null && p.health != null && !p.health.IsDead && Poison.IsPoisoned(p.health);
            float target = on ? 0.45f + 0.25f * Mathf.Abs(Mathf.Sin(Time.time * 3f)) : 0f;
            _a = Mathf.MoveTowards(_a, target, Time.unscaledDeltaTime * 1.5f);
            _img.color = new Color(1, 1, 1, _a);

            // frost creeping in from the edges as you lose your warmth; black for the Oscuridad status
            bool alive = p != null && p.health != null && !p.health.IsDead;
            float dark = alive ? StatusFx.Darkness : 0f;
            float frost = alive ? Mathf.Clamp01((40f - Survival.Warmth) / 40f) : 0f;
            float ct = Mathf.Max(dark * 0.9f, frost * (0.55f + 0.15f * Mathf.Sin(Time.time * 2f)));
            _ca = Mathf.MoveTowards(_ca, ct, Time.unscaledDeltaTime * 1.2f);
            var tint = dark > frost ? new Color(0.02f, 0.01f, 0.05f) : new Color(0.75f, 0.9f, 1f);
            _cold.color = new Color(tint.r, tint.g, tint.b, _ca);
        }
    }
}
