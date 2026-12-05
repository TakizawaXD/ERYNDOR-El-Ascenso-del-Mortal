using System;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>World clock. Day = 06:00-18:00, night = 18:00-06:00; each half lasts 30 real minutes
    /// (0.4 game minutes per real second, one game hour = 2.5 real minutes). Stored in the save (PlayerState.clock/day).</summary>
    public class DayNight : MonoBehaviour
    {
        public const float RealMinutesPerHalf = 30f;
        public const float GameMinutesPerSecond = 720f / (RealMinutesPerHalf * 60f);   // 0.4
        public const int DawnHour = 6, DuskHour = 18;

        public static DayNight Current { get; private set; }
        /// <summary>Fired with true when night falls and false when the sun rises.</summary>
        public static event Action<bool> PhaseChanged;
        /// <summary>Tests can speed time up.</summary>
        public static float Speed = 1f;

        static PlayerState S => GameManager.State;
        public static float Clock => S.clock;
        public static int Hour => Mathf.FloorToInt(S.clock / 60f) % 24;
        public static int Minute => Mathf.FloorToInt(S.clock) % 60;
        public static bool IsNight => IsNightAt(S.clock);
        public static bool IsNightAt(float clock) => clock >= DuskHour * 60 || clock < DawnHour * 60;
        public static string TimeText => $"{Hour:00}:{Minute:00}";
        /// <summary>Real seconds until the next dawn/dusk.</summary>
        public static float SecondsToChange
        {
            get
            {
                float target = IsNight ? (S.clock >= DuskHour * 60 ? 1440 + DawnHour * 60 : DawnHour * 60) : DuskHour * 60;
                return (target - S.clock) / GameMinutesPerSecond;
            }
        }

        bool _night;
        int _hour = -1;

        void Awake() { Current = this; _night = IsNight; _hour = Hour; }
        void OnDestroy() { if (Current == this) Current = null; }

        void Update()
        {
            if (GameManager.Paused || GameManager.Ended) return;
            Advance(Time.deltaTime * GameMinutesPerSecond * Speed);
        }

        /// <summary>Moves the clock forward (wraps at midnight, counts days) and raises PhaseChanged.</summary>
        public static void Advance(float minutes)
        {
            var s = S;
            s.clock += minutes;
            while (s.clock >= 1440) { s.clock -= 1440; s.day++; }
            Check();
        }

        /// <summary>Jumps to the given hour (sleeping in a bed). Always moves forward.</summary>
        public static void SkipTo(int hour)
        {
            var s = S;
            float target = hour * 60;
            float delta = target - s.clock;
            if (delta <= 0) delta += 1440;
            Advance(delta);
        }

        static void Check()
        {
            var c = Current;
            if (c != null && c._hour != Hour)
            {
                int was = c._hour; c._hour = Hour;
                bool outside = Interior.Current == null && !WorldInfo.PlayerUnderground && !HellDimension.PlayerInside;
                if (was >= 0 && outside && Hour == 5) UIRoot.Toast("DESPUNTA EL ALBA", 2.4f);
                if (was >= 0 && outside && Hour == 17) UIRoot.Toast("EL SOL EMPIEZA A PONERSE", 2.4f);
            }
            bool n = IsNight;
            if (c != null && c._night == n) return;
            if (c != null) c._night = n;
            PhaseChanged?.Invoke(n);
            if (c != null) UIRoot.TitleCard(n ? "CAE LA NOCHE" : $"AMANECE · DÍA {S.day}", n ? "LAS CRIATURAS DE LA OSCURIDAD DESPIERTAN" : "LOS ESPECTROS HUYEN DEL SOL");
        }

        /// <summary>Ambient light multiplier for the current time. 2026-11-30: long, gradual dawns and sunsets instead of a
        /// quick fade: deep night, a blue pre-dawn, a pink dawn, a golden sunrise; in the evening a golden hour, an orange
        /// sunset, a magenta dusk and a violet twilight before the night. Keys are blended with smoothstep (no visible steps).</summary>
        static readonly (float h, Color c)[] Sky =
        {
            (0f,    new Color(0.28f, 0.33f, 0.60f)),   // midnight
            (4.0f,  new Color(0.28f, 0.33f, 0.60f)),
            (4.9f,  new Color(0.40f, 0.42f, 0.68f)),   // blue hour before dawn
            (5.6f,  new Color(0.74f, 0.58f, 0.72f)),   // pink dawn
            (6.3f,  new Color(1.00f, 0.76f, 0.60f)),   // sunrise
            (7.3f,  new Color(1.00f, 0.90f, 0.80f)),   // warm morning
            (8.6f,  Color.white),
            (15.2f, Color.white),
            (16.2f, new Color(1.00f, 0.95f, 0.84f)),   // afternoon warms up
            (17.0f, new Color(1.00f, 0.84f, 0.62f)),   // golden hour
            (17.7f, new Color(1.00f, 0.68f, 0.46f)),   // sunset
            (18.4f, new Color(0.84f, 0.52f, 0.56f)),   // dusk
            (19.2f, new Color(0.54f, 0.45f, 0.70f)),   // violet twilight
            (20.2f, new Color(0.30f, 0.35f, 0.62f)),
            (24f,   new Color(0.28f, 0.33f, 0.60f)),
        };

        public static Color Ambient(float clock)
        {
            float h = Mathf.Repeat(clock / 60f, 24f);
            for (int i = 1; i < Sky.Length; i++)
                if (h <= Sky[i].h)
                {
                    var a = Sky[i - 1]; var b = Sky[i];
                    float t = b.h > a.h ? (h - a.h) / (b.h - a.h) : 1f;
                    return Color.Lerp(a.c, b.c, t * t * (3f - 2f * t));
                }
            return Sky[0].c;
        }

        /// <summary>0..1: how much the low sun paints the sky (peaks at sunrise and sunset). Drives the warm sky glow.</summary>
        public static float SunsetGlow(float clock)
        {
            float h = Mathf.Repeat(clock / 60f, 24f);
            float Bump(float centre, float width) { float d = Mathf.Abs(h - centre) / width; return d >= 1f ? 0f : 1f - d * d * (3f - 2f * d); }
            return Mathf.Max(Bump(6.0f, 1.3f) * 0.8f, Bump(17.9f, 1.6f));
        }

        /// <summary>0 at day, 1 at full night: how strongly lamps and windows glow.</summary>
        public static float Darkness(float clock)
        {
            var a = Ambient(clock);
            return Mathf.Clamp01((1f - (a.r + a.g + a.b) / 3f) / 0.55f);
        }
    }
}
