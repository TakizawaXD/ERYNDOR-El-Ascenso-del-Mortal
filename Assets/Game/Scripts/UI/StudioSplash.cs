using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>The studio logo (2026-12-07): when the game opens, the crest of TakerStudios rises out of the dark, a spark
    /// runs along it, and it fades into the title menu. Any key or click skips it. Shown once per launch.</summary>
    public class StudioSplash : MonoBehaviour
    {
        public static bool Showing { get; private set; }
        static bool _done;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (_done) return;
            _done = true;
            var sp = Resources.Load<Sprite>("Brand/takerstudios_logo");
            if (sp == null) { var tex = Resources.Load<Texture2D>("Brand/takerstudios_logo"); if (tex) sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 16f); }
            if (sp == null) return;
            var go = new GameObject("StudioSplash");
            DontDestroyOnLoad(go);
            go.AddComponent<StudioSplash>().StartCoroutine(go.GetComponent<StudioSplash>().Run(sp));
        }

        IEnumerator Run(Sprite logo)
        {
            Showing = true;
            var root = UIRoot.CreateCanvas(transform, 950);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            var bg = UIRoot.Img(root, null, false); UIRoot.Stretch(bg.rectTransform); bg.color = Color.black;

            var img = UIRoot.Img(root, logo, false);
            img.color = new Color(1, 1, 1, 0);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(logo.rect.width, logo.rect.height);
            Vector2 home = new Vector2(0, 4);

            // a spark that runs along the line under the name
            var spark = UIRoot.Img(root, null, false);
            spark.rectTransform.anchorMin = spark.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            spark.rectTransform.sizeDelta = new Vector2(3, 3);
            spark.color = new Color(1f, 0.95f, 0.7f, 0f);
            float lineY = home.y + logo.rect.height * 0.5f - 82f - 0.5f;

            float t = 0f;
            const float inT = 0.8f, hold = 1.9f, outT = 0.6f;
            bool skip = false;
            while (t < inT + hold)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / inT), e = 1f - (1f - k) * (1f - k);
                img.color = new Color(1, 1, 1, e);
                rt.anchoredPosition = home + Vector2.down * (8f * (1f - e));
                float s = Mathf.Clamp01((t - inT * 0.9f) / 0.9f);
                spark.color = new Color(1f, 0.95f, 0.7f, s > 0f && s < 1f ? Mathf.Sin(s * Mathf.PI) : 0f);
                spark.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-34f, 34f, s), lineY);
                if (t > 0.3f && (Input.anyKeyDown || Input.GetMouseButtonDown(0))) { skip = true; break; }
                yield return null;
            }
            Showing = !skip;
            for (float u = 0; u < outT; u += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - u / outT;
                yield return null;
            }
            Showing = false;
            Destroy(gameObject);
        }
    }
}
