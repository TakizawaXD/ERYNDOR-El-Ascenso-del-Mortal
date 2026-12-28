using UnityEngine;

namespace WoodsGame
{
    /// <summary>The frame rate (2026-11-28; 120 fps and the "FPS máx" option since 2026-12-05). The cap is a setting
    /// (60, 120, 144 or none; 60 by default). When the screen refreshes at exactly the cap, the GPU syncs to it (vSync:
    /// smooth, no tearing); otherwise the frame rate is capped at the setting so the game runs evenly and the GPU and
    /// CPU rest between frames. Movement is interpolated between the 50 Hz physics steps, so every rate looks fluid.
    /// Also turns off the 3D features a 2D pixel game never uses (shadows, realtime reflection probes, soft particles),
    /// which the "Ultra" quality level enables by default.</summary>
    public static class FramePacing
    {
        const string Pref = "fps_max";
        static readonly int[] PcChoices = { 60, 120, 144, 0 };          // 0 = no limit
        static readonly int[] PhoneChoices = { 30, 60 };                 // phones: 30 saves battery and heat
        public static int[] Choices => Application.isMobilePlatform ? PhoneChoices : PcChoices;
        public static int Default => 60;          // 2026-12-26: a steady 60 everywhere; 120, 144 and no limit are still in the options

        /// <summary>The chosen cap (0 = no limit).</summary>
        public static int Target
        {
            get => PlayerPrefs.GetInt(Pref, Default);
            set { PlayerPrefs.SetInt(Pref, value); PlayerPrefs.Save(); Apply(); }
        }

        public static string Label => Target <= 0 ? "Sin límite" : Target.ToString();

        /// <summary>Next / previous choice (the options menu).</summary>
        public static void Step(int d)
        {
            int i = System.Array.IndexOf(Choices, Target);
            if (i < 0) i = Choices.Length - 1;
            Target = Choices[(i + d + Choices.Length) % Choices.Length];
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            Apply();
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.shadowCascades = 1;
            QualitySettings.realtimeReflectionProbes = false;
            QualitySettings.softParticles = false;
            QualitySettings.pixelLightCount = 0;
            QualitySettings.antiAliasing = 0;                    // pixel art: MSAA only blurs nothing and costs fill rate
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
            Time.maximumDeltaTime = 1f / 15f;                    // at most ~3 physics steps after a slow frame (was 5: one hitch fed the next)
        }

        /// <summary>True once every <paramref name="framesAt60"/> frames at 60 fps - and as often per second at 120 or 144 fps
        /// (the checks that only need to run a few times a second do not cost double at a higher frame rate).</summary>
        public static bool Every(int framesAt60)
        {
            int scale = Mathf.Clamp(Mathf.RoundToInt(1f / (60f * Mathf.Max(Time.smoothDeltaTime, 1e-4f))), 1, 4);
            return Time.frameCount % (framesAt60 * scale) == 0;
        }

        public static void Apply()
        {
            int target = Target;
            double hz = Screen.currentResolution.refreshRateRatio.value;
            if (target > 0 && hz > 0 && Mathf.Abs((float)hz - target) < 1.5f) { QualitySettings.vSyncCount = 1; Application.targetFrameRate = -1; }
            else { QualitySettings.vSyncCount = 0; Application.targetFrameRate = target > 0 ? target : -1; }
        }
    }
}
