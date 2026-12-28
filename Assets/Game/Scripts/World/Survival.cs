using UnityEngine;

namespace WoodsGame
{
    /// <summary>Survival (2026-12-07): hunger and the cold.
    /// Hunger empties in about 25 minutes of play; hungry you get your breath back slowly, starving (Inanición) you lose
    /// life until you eat (roast meat, a travel ration, a stew). The cold lands (Valgrimm, the fjords, the glacier, the
    /// ice caves) take your warmth away; a blizzard takes it fast. A lit torch (made with fuel) or a campfire keeps you
    /// warm; at zero warmth Hipotermia freezes you to death. Houses and caves out of the wind are safe.</summary>
    public class Survival : MonoBehaviour
    {
        public const float HungerMinutes = 25f;
        public const float TorchSeconds = 240f;

        /// <summary>0..100, 100 = warm.</summary>
        public static float Warmth = 100f;
        /// <summary>Seconds of light the torch in your hand has left (0 = no torch).</summary>
        public static float TorchLeft;
        public static bool InCold { get; private set; }
        public static bool InBlizzard { get; private set; }
        public static bool NearFire { get; private set; }

        /// <summary>0..100, 100 = fed.</summary>
        public static float Food => GameManager.State != null ? Mathf.Clamp(100f - GameManager.State.hungerSpent, 0f, 100f) : 100f;
        /// <summary>Stamina regeneration factor from hunger.</summary>
        public static float RegenMul => Food <= 25f ? 0.6f : 1f;

        LightGlow _glow;
        bool _warnedCold, _warnedFreeze;
        float _nextSpark;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<Survival>() != null) return;
            var go = new GameObject("Survival");
            DontDestroyOnLoad(go);
            go.AddComponent<Survival>();
        }

        /// <summary>The cold lands: Valgrimm ('e'), the frozen south ('T', '5' fjords, '6' glacier) and the ice caves ('r', 'y').</summary>
        public static bool ColdRegion(char r) => r == 'e' || r == 'T' || r == '5' || r == '6' || r == 'r' || r == 'y';
        static bool IceCave(char r) => r == 'r' || r == 'y';

        /// <summary>Eating: how much hunger a food takes away.</summary>
        public static int FoodValue(string id) => id switch
        {
            "guiso" => 45, "elixir" => 20, _ => Homestead.FoodValue(id),
        };

        public static void Eat(string id)
        {
            Illness.Ate(id);
            var s = GameManager.State;
            int v = FoodValue(id);
            if (s == null || v <= 0) return;
            s.hungerSpent = Mathf.Max(0f, s.hungerSpent - v);
            var p = PlayerController.Current;
            if (p != null)
            {
                StatusFx.Cure(p.health, "inanicion");
                UIRoot.Popup((Vector2)p.transform.position + Vector2.up * 1.4f, "+" + v + " COMIDA", new Color(1f, 0.8f, 0.45f));
            }
            if (s.hungerSpent < 75f) _instanceWarned = false;
        }
        static bool _instanceWarned;

        public static void LightTorch()
        {
            TorchLeft = Mathf.Min(TorchSeconds * 2f, TorchLeft + TorchSeconds);
            Sfx.Play("fire_ignite", 0.6f);
            UIRoot.Toast("ANTORCHA ENCENDIDA", 1.4f);
        }

        void Update()
        {
            var p = PlayerController.Current;
            var s = GameManager.State;
            if (p == null || s == null || p.health == null || p.health.IsDead || GameManager.Paused || WorldUI.PanelOpen)
            {
                UpdateGlow(p, false);
                return;
            }
            float dt = Time.deltaTime;

            // ---------------------------------------------------------- hunger
            s.hungerSpent = Mathf.Min(100f, s.hungerSpent + dt * 100f / (HungerMinutes * 60f) * Seasons.HungerMul * HellDimension.ThirstMul);
            float food = Food;
            if (food <= 25f && !_instanceWarned) { _instanceWarned = true; UIRoot.Toast("TIENES HAMBRE", 2f); }
            if (food > 30f) _instanceWarned = false;
            if (food <= 0f) StatusFx.Apply(p.health, "inanicion", 1f, true);

            // ---------------------------------------------------------- cold
            var wi = WorldInfo.Current;
            Vector2 pos = p.transform.position;
            char r = wi != null ? wi.RegionAt(pos) : '\0';
            bool inside = Interior.Current != null || BuildMode.Sheltered(pos);          // your own roof counts
            bool under = WorldInfo.PlayerUnderground;
            InCold = !inside && (ColdRegion(r) || Seasons.Current == Season.Winter && DayNight.IsNight && !under) && (!under || IceCave(r)) && !Beyond.Inside && !RealmCity.PlayerInside;
            var w = WeatherSystem.Current;
            InBlizzard = InCold && !under && w != null && w.Weather == WeatherSystem.Sky.Storm && w.Kind == WeatherSystem.Precip.Snow && w.Intensity > 0.5f;
            NearFire = false;
            foreach (var c in Campfire.All)
                if (c != null && c.isActiveAndEnabled && ((Vector2)c.transform.position - pos).sqrMagnitude < 3.5f * 3.5f) { NearFire = true; break; }

            bool torch = TorchLeft > 0f;
            if (torch)
            {
                TorchLeft = Mathf.Max(0f, TorchLeft - dt * (InBlizzard ? 1.5f : 1f));        // the wind eats the flame
                if (TorchLeft <= 0f) { UIRoot.Toast("LA ANTORCHA SE APAGÓ", 1.8f); Sfx.Play("cancel", 0.6f); }
            }

            float rate;
            if (NearFire || inside) rate = 10f;
            else if (!InCold) rate = 4f;
            else if (InBlizzard) rate = torch ? -0.35f : -2.2f;
            else rate = torch ? 1.5f : -0.42f;
            Warmth = Mathf.Clamp(Warmth + rate * dt, 0f, 100f);

            if (InCold && Warmth < 55f && !_warnedCold) { _warnedCold = true; UIRoot.Toast(torch ? "HACE MUCHO FRÍO" : "TIENES FRÍO · ENCIENDE UNA ANTORCHA", 2.4f); }
            if (Warmth > 70f) _warnedCold = false;
            if (Warmth < 20f && !_warnedFreeze) { _warnedFreeze = true; UIRoot.Toast("TE ESTÁS CONGELANDO", 2.2f); }
            if (Warmth > 35f) _warnedFreeze = false;
            if (Warmth <= 0f) StatusFx.Apply(p.health, "hipotermia", 1.5f, !StatusFx.Has(p.health, "hipotermia") ? false : true);

            UpdateGlow(p, torch);
        }

        /// <summary>The torch in the hero's hand: a warm light that flickers, and a spark now and then.</summary>
        void UpdateGlow(PlayerController p, bool on)
        {
            if (!on || p == null)
            {
                if (_glow) { Destroy(_glow.gameObject); _glow = null; }
                return;
            }
            if (_glow == null) _glow = LightGlow.Attach(p.transform, new Vector2(0.25f, 0.7f), 3.2f, new Color(1f, 0.62f, 0.25f), 0.9f, true);
            if (Time.time >= _nextSpark)
            {
                _nextSpark = Time.time + Random.Range(0.25f, 0.6f);
                Fx.Spawn(FxKind.Sparkle, (Vector2)p.transform.position + new Vector2(0.25f, 0.85f) + Random.insideUnitCircle * 0.1f, 125, 18f);
            }
        }
    }
}
