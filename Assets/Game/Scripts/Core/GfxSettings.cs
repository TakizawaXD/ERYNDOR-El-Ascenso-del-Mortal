using UnityEngine;

namespace WoodsGame
{
    /// <summary>The graphics settings (v1.1.0). On the first run the game measures the device (memory, cores, graphics
    /// memory) and picks a quality tier for it: a modest phone starts on Low, a gaming PC on Ultra. Each setting can then be
    /// changed in Opciones > Gráficos (the PC and the phone have different lists). While playing, the adaptive watcher
    /// (Adaptive) lowers the heaviest settings one step at a time when the frame rate stays under the target, so a slow
    /// device never stutters for long. Everything is stored in PlayerPrefs (gfx_*).</summary>
    public static class GfxSettings
    {
        public static readonly string[] TierNames = { "Baja", "Media", "Alta", "Ultra" };
        public static readonly string[] LevelNames = { "Bajas", "Medias", "Altas", "Ultra" };

        /// <summary>A phone or tablet (or a PC trying the touch controls with F10: the phone's menus, to test them).</summary>
        public static bool Mobile => Application.isMobilePlatform || TouchControls.Active;

        // ------------------------------------------------------------ stored values
        static int Get(string k, int d) => PlayerPrefs.GetInt("gfx_" + k, d);
        static void Set(string k, int v) { PlayerPrefs.SetInt("gfx_" + k, v); PlayerPrefs.Save(); }

        /// <summary>-1 custom, 0..3 a tier.</summary>
        public static int Preset { get => Get("preset", DetectTier()); set => Set("preset", value); }
        public static int Lights { get => Get("lights", Preset < 0 ? 2 : Preset); set { Set("lights", Mathf.Clamp(value, 0, 3)); Custom(); } }
        public static int Particles { get => Get("particles", Preset < 0 ? 2 : Preset); set { Set("particles", Mathf.Clamp(value, 0, 3)); Custom(); } }
        public static int Weather { get => Get("weather", Preset < 0 ? 2 : Preset); set { Set("weather", Mathf.Clamp(value, 0, 3)); Custom(); } }
        public static int Vegetation { get => Get("veg", Preset < 0 ? 2 : Preset); set { Set("veg", Mathf.Clamp(value, 0, 3)); Custom(); } }
        public static bool Fog { get => Get("fog", Preset == 0 ? 0 : 1) == 1; set { Set("fog", value ? 1 : 0); Custom(); } }
        public static bool Blood { get => Get("blood", 1) == 1; set => Set("blood", value ? 1 : 0); }
        /// <summary>Camera shake: 0 off, 1 soft, 2 normal.</summary>
        public static int Shake { get => Get("shake", 2); set => Set("shake", Mathf.Clamp(value, 0, 2)); }
        /// <summary>Lower the quality by itself when the frame rate drops.</summary>
        public static bool Adaptive { get => Get("adaptive", 1) == 1; set => Set("adaptive", value ? 1 : 0); }
        /// <summary>Phones: the resolution the game draws at, in % of the screen (fewer pixels: cooler and smoother).</summary>
        public static int RenderScale { get => Get("scale", Preset <= 0 ? 60 : Preset == 1 ? 75 : 100); set { Set("scale", Mathf.Clamp(value, 50, 100)); ApplyScale(); } }
        /// <summary>Phones: the size of the touch buttons, in %.</summary>
        public static int TouchSize { get => Get("touch_size", 100); set => Set("touch_size", Mathf.Clamp(value, 70, 140)); }
        /// <summary>Phones: how solid the touch buttons are, in %.</summary>
        public static int TouchAlpha { get => Get("touch_alpha", 70); set => Set("touch_alpha", Mathf.Clamp(value, 30, 100)); }
        /// <summary>Phones: the action buttons on the left and the joystick on the right.</summary>
        public static bool LeftHanded { get => Get("lefty", 0) == 1; set => Set("lefty", value ? 1 : 0); }

        static void Custom() { if (!_applying) Set("preset", -1); }
        static bool _applying;

        // ------------------------------------------------------------ what the game reads
        public static float LightMul => new[] { 0.5f, 0.72f, 0.9f, 1f }[Lights];
        public static float ParticleMul => new[] { 0f, 0.4f, 0.75f, 1f }[Particles];
        public static float WeatherMul => new[] { 0.25f, 0.5f, 0.8f, 1f }[Weather];
        public static float VegetationMul => new[] { 0.45f, 0.7f, 1f, 1.25f }[Vegetation];
        public static float ShakeMul => new[] { 0f, 0.5f, 1f }[Shake];

        /// <summary>Sets every setting of a tier (0 Low .. 3 Ultra).</summary>
        public static void ApplyTier(int t)
        {
            t = Mathf.Clamp(t, 0, 3);
            _applying = true;
            Set("preset", t);
            Set("lights", t); Set("particles", t); Set("weather", t); Set("veg", t); Set("fog", t == 0 ? 0 : 1);
            if (Mobile) { Set("scale", t == 0 ? 60 : t == 1 ? 75 : t == 2 ? 90 : 100); FramePacing.Target = t <= 1 ? 30 : 60; }
            _applying = false;
            ApplyScale();
        }

        /// <summary>The tier this device can carry, from what it reports about itself.</summary>
        public static int DetectTier()
        {
            int mem = SystemInfo.systemMemorySize, vram = SystemInfo.graphicsMemorySize, cores = SystemInfo.processorCount;
            if (Mobile)
            {
                if (mem < 3500 || cores <= 4) return 0;
                if (mem < 6500) return 1;
                return 2;                                        // phones never start on Ultra: battery and heat
            }
            string gpu = (SystemInfo.graphicsDeviceName ?? "").ToLowerInvariant();
            bool integrated = gpu.Contains("intel") || gpu.Contains("uhd") || gpu.Contains("iris") || (gpu.Contains("radeon") && gpu.Contains("graphics") && vram < 2048);
            if (mem < 6000 || vram < 1024) return 1;
            if (integrated) return mem >= 12000 ? 2 : 1;
            if (vram >= 4096 && mem >= 12000) return 3;
            return 2;
        }

        /// <summary>What the look at the phone found (DeviceCheck). What the player set by hand stays, unless the phone cannot carry it.</summary>
        public static void Settle(int t) { if (Preset < 0 && t > 0 && Mathf.Max(Lights, Vegetation) <= t + 1) return; ApplyTier(t); FramePacing.Target = t == 0 ? 30 : 60; }

        /// <summary>A phone with little memory: fewer things alive around the hero.</summary>
        public static bool Weak => Mobile && SystemInfo.systemMemorySize < 3300;

        static bool _short;
        /// <summary>The phone is running out of memory: once, everything to the lowest.</summary>
        public static void Short() { if (_short) return; _short = true; if (Preset != 0) ApplyTier(0); }

        public static string PresetLabel => Preset < 0 ? "Personalizada" : TierNames[Preset];

        /// <summary>The first run: write the detected tier so the menus show it.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (!PlayerPrefs.HasKey("gfx_preset"))
            {
                int t = DetectTier();
                ApplyTier(t);
                if (Mobile && !PlayerPrefs.HasKey("fps_max")) FramePacing.Target = t == 0 ? 30 : 60;
            }
            // 2026-12-26: the watcher had taken everything down while the world ran far heavier than now; give it back once (it lowers it again if needed)
            if (!Mobile && Get("back", 0) == 0) { Set("back", 1); if (Preset < 0 && Particles == 0 && Weather == 0 && Vegetation == 0) ApplyTier(DetectTier()); }
            ApplyScale();
            var go = new GameObject("AdaptiveQuality");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<AdaptiveQuality>();
        }

        static int _nativeW, _nativeH;
        /// <summary>Phones: draw at a fraction of the screen's own resolution.</summary>
        public static void ApplyScale()
        {
            if (!Application.isMobilePlatform) return;
            if (_nativeW == 0) { _nativeW = Display.main.systemWidth; _nativeH = Display.main.systemHeight; }
            if (_nativeW <= 0 || _nativeH <= 0) return;
            float s = Mathf.Clamp(Get("scale", 100), 50, 100) / 100f;
            int w = Mathf.RoundToInt(_nativeW * s), h = Mathf.RoundToInt(_nativeH * s);
            if (Screen.width != w || Screen.height != h) Screen.SetResolution(w, h, true);
        }

        /// <summary>One step down for the adaptive watcher; false when there is nothing left to lower.</summary>
        public static bool StepDown()
        {
            _applying = true;
            bool done = true;
            if (Particles > 0) Set("particles", Particles - 1);
            else if (Weather > 0) Set("weather", Weather - 1);
            else if (Application.isMobilePlatform && Get("scale", 100) > 60) { Set("scale", Get("scale", 100) - 15); ApplyScale(); }
            else if (Vegetation > 0) Set("veg", Vegetation - 1);
            else if (Fog) Set("fog", 0);
            else if (Lights > 0) Set("lights", Lights - 1);
            else done = false;
            if (done) Set("preset", -1);
            _applying = false;
            return done;
        }
    }

    /// <summary>Watches the frame rate while you play; when it stays well under the target for several seconds in a row, it
    /// lowers one setting (GfxSettings.StepDown) and says so. It never raises the quality by itself.</summary>
    public class AdaptiveQuality : MonoBehaviour
    {
        float _sum; int _frames; float _windowEnd; int _bad; float _quietUntil;

        void Update()
        {
            if (!GfxSettings.Adaptive || GameManager.Paused || PlayerController.Current == null || LoadingScreen.Visible) { _sum = 0; _frames = 0; _windowEnd = Time.unscaledTime + 4f; return; }
            if (Time.unscaledTime < _quietUntil) return;
            _sum += Time.unscaledDeltaTime; _frames++;
            if (Time.unscaledTime < _windowEnd) return;
            float fps = _frames / Mathf.Max(0.001f, _sum);
            int target = FramePacing.Target > 0 ? FramePacing.Target : 60;
            float need = Mathf.Min(target, 60) * 0.8f;
            _bad = fps < need ? _bad + 1 : 0;
            _sum = 0; _frames = 0; _windowEnd = Time.unscaledTime + 4f;
            if (_bad >= 2)
            {
                _bad = 0;
                _quietUntil = Time.unscaledTime + 8f;                 // let the change settle before judging again
                if (GfxSettings.StepDown()) UIRoot.Toast("CALIDAD AJUSTADA PARA MANTENER LA FLUIDEZ", 2f);
            }
        }
    }
}
