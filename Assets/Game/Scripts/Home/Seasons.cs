using UnityEngine;

namespace WoodsGame
{
    public enum Season { Spring, Summer, Autumn, Winter }

    /// <summary>The four seasons (v2.0): two days each. They change the light and the green of the world (WorldLook shader),
    /// the wild plants, the crops, how cold it is and the weather.</summary>
    public class Seasons : MonoBehaviour
    {
        public const int DaysEach = 2;
        public static readonly string[] Names = { "PRIMAVERA", "VERANO", "OTOÑO", "INVIERNO" };
        static readonly string[] Lines =
        {
            "Los campos florecen. Hay polen: cuidado con la alergia", "El trigo madura antes. Al mediodía el sol castiga",
            "Las hojas caen. Niebla, viento y tiempo de calabazas", "Nieve, hambre y gripe: lleva antorcha y comida",
        };

        /// <summary>Seasons ahead of his own that a guest lives in another player's world: there it is always the host's (0 = his own).</summary>
        public static int Shift { get; private set; }
        public static Season Of(int day) => (Season)((((day - 1) / DaysEach + Shift) % 4 + 4) % 4);
        /// <summary>The host says which one it is.</summary>
        public static void Follow(int season) { if (GameManager.State != null && season >= 0 && season < 4 && (int)Current != season) Shift = (Shift + season - (int)Current + 8) % 4; }
        public static void OnesOwn() => Shift = 0;
        public static Season Current => GameManager.State == null ? Season.Spring : Of(Mathf.Max(1, GameManager.State.day) + GameManager.State.worldSeed % 4 * DaysEach);
        public static string Name => Names[(int)Current];
        /// <summary>The herb that only grows now (WildPlants); the four together make the panacea.</summary>
        public static readonly string[] Herbs = { "flor_cerezo", "manzanilla", "hoja_ambar", "muerdago" };
        public static string Herb => Herbs[(int)Current];
        /// <summary>The cold makes you hungry.</summary>
        public static float HungerMul => Current == Season.Winter ? 1.25f : 1f;
        /// <summary>How far the change has gone, 0..1 (it settles in during its first half hour).</summary>
        public static float Blend { get; private set; } = 1f;

        Season _was; bool _init;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<Seasons>() != null) return;
            var go = new GameObject("Seasons"); DontDestroyOnLoad(go); go.AddComponent<Seasons>();
        }

        void Update()
        {
            if (GameManager.State == null || LevelInfo.Current == null) { _init = false; return; }
            var now = Current;
            if (!_init) { _init = true; _was = now; Blend = 1f; return; }
            if (now != _was)
            {
                _was = now; Blend = 0f;
                if (Interior.Current == null) UIRoot.TitleCard(Names[(int)now], Lines[(int)now].ToUpperInvariant());
                Sfx.Jingle("discover");
            }
            Blend = Mathf.MoveTowards(Blend, 1f, Time.deltaTime / 45f);
        }
    }
}
