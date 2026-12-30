using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace WoodsGame
{
    /// <summary>Before the title, the first time on a phone (or when its system changes): it looks at the memory, the processor and the graphics of the
    /// phone, tries how many full screens it can paint in a sixtieth of a second, and leaves the game set for it (2026-12-29). Under three seconds.</summary>
    public class DeviceCheck : MonoBehaviour
    {
        const string Key = "gfx_device";
        static string Me => $"2|{SystemInfo.deviceModel}|{SystemInfo.systemMemorySize}|{SystemInfo.graphicsDeviceName}";
        public static bool Needed => Application.isMobilePlatform && PlayerPrefs.GetString(Key, "") != Me;
        public static bool Running { get; private set; }

        /// <summary>The tier for what was found: memory decides the most, then what it paints and how fast it counts.</summary>
        public static int Tier(int memoryMb, int cores, float layers, float cpuMs)
        {
            int t = memoryMb < 3500 ? 0 : memoryMb < 6500 ? 1 : 2;
            if (cores <= 4) t = Mathf.Min(t, 0); if (layers >= 0f) t = Mathf.Min(t, layers < 8f ? 0 : layers < 18f ? 1 : 2); if (cpuMs > 0f) t = Mathf.Min(t, cpuMs > 30f ? 0 : cpuMs > 14f ? 1 : 2);
            return t;
        }

        public static DeviceCheck Begin(bool keep = true) { var d = new GameObject("DeviceCheck").AddComponent<DeviceCheck>(); d._keep = keep; Running = true; return d; }
        bool _keep; public int Result { get; private set; } = -1; public bool Done { get; private set; }
        void OnDestroy() { Running = false; }

        IEnumerator Start()
        {
            var root = UIRoot.CreateCanvas(transform, 950); var bg = UIRoot.Img(root, null, false); UIRoot.Stretch(bg.rectTransform); bg.color = new Color32(0x0e, 0x0c, 0x18, 0xff); bg.raycastTarget = true;
            var c = new Vector2(0.5f, 0.5f); Color soft = new Color32(0xa9, 0xa3, 0xb8, 0xff);
            UIRoot.Label(root, "PREPARANDO EL JUEGO PARA TU TELÉFONO", c, new Vector2(0, 34), TextAnchor.MiddleCenter, UIRoot.Gold);
            var what = UIRoot.Label(root, "", c, new Vector2(0, 12), TextAnchor.MiddleCenter, soft); var found = UIRoot.Label(root, "", c, new Vector2(0, -30), TextAnchor.MiddleCenter, Color.white);
            var box = UIRoot.Rect(root, "Barra", c, c, new Vector2(0, -8), new Vector2(160, 5)); var back = UIRoot.Img(box, null, false); UIRoot.Stretch(back.rectTransform); back.color = new Color32(0x2a, 0x24, 0x34, 0xff);
            var fill = UIRoot.Img(box, null, false); fill.color = new Color32(0xe8, 0xa8, 0x40, 0xff); var f = fill.rectTransform; f.anchorMin = f.anchorMax = f.pivot = new Vector2(0, 0.5f); f.anchoredPosition = Vector2.zero; void At(float k) => f.sizeDelta = new Vector2(160 * k, 5);
            int mem = SystemInfo.systemMemorySize, cores = SystemInfo.processorCount; what.text = $"MEMORIA {mem / 1024f:0.0} GB · {cores} NÚCLEOS"; At(0.1f); yield return null; yield return null;

            // the processor: the same small sum three times, the best of them
            float cpu = 1e9f; for (int k = 0; k < 3; k++) { var w = System.Diagnostics.Stopwatch.StartNew(); float s = 0; for (int i = 1; i < 1500000; i++) s += Mathf.Sqrt(i) * 0.5f; w.Stop(); cpu = Mathf.Min(cpu, (float)w.Elapsed.TotalMilliseconds + (s < 0 ? 1 : 0)); At(0.2f + k * 0.08f); yield return null; }

            // the graphics: more and more see-through sheets over the whole screen until it no longer keeps up
            what.text = "PROBANDO LOS GRÁFICOS"; int vs = QualitySettings.vSyncCount, fps = Application.targetFrameRate; QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60; int made = 0; float layers = 0;
            foreach (int n in new[] { 4, 8, 12, 18, 26 })
            {
                for (; made < n; made++) { var im = UIRoot.Img(root, null, false); UIRoot.Stretch(im.rectTransform); im.color = new Color(0, 0, 0, 0.004f); im.raycastTarget = false; }
                yield return null; yield return null; float t0 = Time.realtimeSinceStartup; const int frames = 14; for (int i = 0; i < frames; i++) yield return null;
                if ((Time.realtimeSinceStartup - t0) / frames > 1f / 48f) break; layers = n; At(0.45f + n * 0.02f);
            }
            QualitySettings.vSyncCount = vs; Application.targetFrameRate = fps; At(1f);

            Result = Tier(mem, cores, layers, cpu); if (_keep) { GfxSettings.Settle(Result); PlayerPrefs.SetString(Key, Me); PlayerPrefs.Save(); }
            what.text = SystemInfo.graphicsDeviceName.ToUpperInvariant(); found.text = $"CALIDAD {GfxSettings.TierNames[Result].ToUpperInvariant()} · {(Result == 0 ? 30 : 60)} FPS"; Debug.Log($"[Teléfono] {Me} núcleos {cores} capas {layers} cpu {cpu:0.0} ms -> {GfxSettings.TierNames[Result]}");
            yield return new WaitForSecondsRealtime(1.1f); Done = true; Destroy(gameObject);
        }
    }
}
