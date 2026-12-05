using UnityEngine;

namespace WoodsGame
{
    /// <summary>A steady 60 fps (2026-11-28). On a 60 Hz screen the GPU syncs to the monitor (vSync: smooth, no tearing);
    /// on faster screens (120 / 144 Hz) the frame rate is capped at 60 so the game runs evenly and the GPU and CPU
    /// rest between frames. Also turns off the 3D features a 2D pixel game never uses (shadows, realtime reflection
    /// probes, soft particles), which the "Ultra" quality level enables by default.</summary>
    public static class FramePacing
    {
        public const int Target = 60;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply()
        {
            double hz = Screen.currentResolution.refreshRateRatio.value;
            if (hz > 0 && Mathf.Abs((float)hz - Target) < 1.5f) { QualitySettings.vSyncCount = 1; Application.targetFrameRate = -1; }
            else { QualitySettings.vSyncCount = 0; Application.targetFrameRate = Target; }
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.shadowCascades = 1;
            QualitySettings.realtimeReflectionProbes = false;
            QualitySettings.softParticles = false;
            QualitySettings.pixelLightCount = 0;
            QualitySettings.antiAliasing = 0;                    // pixel art: MSAA only blurs nothing and costs fill rate
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
            Time.maximumDeltaTime = 1f / 15f;                    // at most ~3 physics steps after a slow frame (was 5: one hitch fed the next)
        }
    }
}
