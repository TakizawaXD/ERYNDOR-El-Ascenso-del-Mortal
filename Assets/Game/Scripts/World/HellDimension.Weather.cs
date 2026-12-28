using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WoodsGame
{
    /// <summary>What falls, blows and burns in Hell (2026-12-25). One table (Events) drives everything: every phenomenon has an omen
    /// (12 s of warning, with the nearest shelter), a rise, a peak and a fade (Power 0..1), and from Power come the sky, the light,
    /// the drops, the sound, the temperature, what it does to the hero, to the creatures and to the ground, and what it leaves.
    ///  · a roof stops it: HellShelter (awnings, rock overhangs, obsidian domes), houses, dungeons, the cold ring of a stone
    ///  · the hero has a temperature: Heat and Chill (0..1), fed by Ambient (°C of the region + the phenomenon)
    ///  · being exposed fills a meter first (about 4 s) and only then hurts; HellGear and potions slow it down
    ///  · drops, splashes, puddles and mist are pooled and live only around the camera</summary>
    public partial class HellDimension
    {
        public enum Drop { None, Fire, Magma, Ash, Acid, Blood, Ice, Crystal, Stone, Ember, Soul }
        public enum Event
        {
            None, Eruption, AshRain, FireStorm, Cracks, SoulNight, Invasion, Caravan, LostSoul, Portal,
            FireRain, MagmaRain, AcidRain, HeatWave, Thunder, AshStorm, Rift, IceStorm, CrystalRain, FreezeFog, RockWind, Darkness, BloodRain, SoulTide, Meteors, PoisonFog, LavaTide,
        }
        public class EventDef
        {
            public Event e; public string name, line; public float seconds = 60f; public int weight = 2;
            public bool sky;                       // weather: with omen, rise, peak and fade (the others happen at once)
            public Drop drop; public float rate;   // drops a second at the peak
            public Color tint = Color.white; public float dark, mist, wind, heat;   // light, darkness, mist (0..1), wind (u/s), degrees at the peak
            public Color mistCol = Color.white;
            public string hurt;                    // what exposure does: fire magma ash acid blood ice crystal gas dark ("" = nothing)
            public string leaves, after, loop;     // material it leaves, what the land says afterwards, ambience
        }
        static Color C(float r, float g, float b, float a = 1f) => new Color(r, g, b, a);
        /// <summary>Every phenomenon, with its odds (weight). Climate says which ones belong to each region.</summary>
        public static readonly EventDef[] Events =
        {
            new EventDef { e = Event.FireRain, name = "LLUVIA DE FUEGO", line = "EL CIELO SE PONE ROJO · BUSCA UN TECHO", seconds = 70, weight = 4, sky = true, drop = Drop.Fire, rate = 34, tint = C(1f, 0.55f, 0.42f), mist = 0.12f, mistCol = C(0.5f, 0.12f, 0.06f), wind = -2.4f, heat = 42, hurt = "fire", leaves = "azufre", after = "EL FUEGO HA DEJADO AZUFRE AL DESCUBIERTO", loop = "hell_rain" },
            new EventDef { e = Event.MagmaRain, name = "LLUVIA DE MAGMA", line = "LAS NUBES GOTEAN ROCA FUNDIDA · A CUBIERTO", seconds = 62, weight = 3, sky = true, drop = Drop.Magma, rate = 13, tint = C(1f, 0.6f, 0.4f), dark = 0.12f, mist = 0.1f, mistCol = C(0.35f, 0.1f, 0.06f), wind = -1f, heat = 48, hurt = "magma", leaves = "obsidiana", after = "EL MAGMA SE HA ENFRIADO: HAY OBSIDIANA", loop = "hell_rain" },
            new EventDef { e = Event.AshRain, name = "LLUVIA DE CENIZA", line = "EL CALOR AFLOJA, PERO NO SE VE A TRES PASOS", seconds = 72, weight = 4, sky = true, drop = Drop.Ash, rate = 26, tint = C(0.72f, 0.68f, 0.7f), mist = 0.4f, mistCol = C(0.4f, 0.36f, 0.38f), wind = -1.6f, heat = -12, hurt = "ash", leaves = "flor_ceniza", after = "BAJO LA CENIZA HAN BROTADO FLORES", loop = "hell_wind" },
            new EventDef { e = Event.AcidRain, name = "LLUVIA ÁCIDA", line = "CORROE LA ARMADURA · LA PIEL NO LA DETIENE: ROCA O CÚPULA", seconds = 66, weight = 3, sky = true, drop = Drop.Acid, rate = 46, tint = C(0.72f, 0.95f, 0.6f), dark = 0.12f, mist = 0.18f, mistCol = C(0.22f, 0.4f, 0.12f), wind = -1.2f, heat = -6, hurt = "acid", leaves = "cristal_demonio", after = "EL ÁCIDO HA LIMPIADO LA ROCA: ASOMAN CRISTALES", loop = "hell_acid" },
            new EventDef { e = Event.HeatWave, name = "OLA DE CALOR", line = "EL AIRE TIEMBLA · SOMBRA, AGUA FRÍA O UNA PIEDRA DE RETORNO", seconds = 80, weight = 3, sky = true, drop = Drop.Ember, rate = 6, tint = C(1f, 0.8f, 0.55f), heat = 66, hurt = "", leaves = "azufre", after = "EL SUELO SE HA AGRIETADO Y ENSEÑA SUS VETAS", loop = "hell_wind" },
            new EventDef { e = Event.FireStorm, name = "TORMENTA DE FUEGO", line = "RAYOS, BRASAS Y VIENTO ARDIENTE · CORRE A UN REFUGIO", seconds = 66, weight = 3, sky = true, drop = Drop.Ember, rate = 30, tint = C(1f, 0.46f, 0.34f), dark = 0.2f, mist = 0.24f, mistCol = C(0.45f, 0.1f, 0.05f), wind = -6f, heat = 50, hurt = "fire", leaves = "azufre", after = "LA TORMENTA HA ABIERTO EL SUELO", loop = "hell_storm" },
            new EventDef { e = Event.Thunder, name = "TORMENTA ELÉCTRICA", line = "RAYOS ROJOS, VIOLETAS Y NEGROS · NO TE QUEDES EN LO ABIERTO", seconds = 60, weight = 3, sky = true, tint = C(0.68f, 0.5f, 0.9f), dark = 0.42f, mist = 0.14f, mistCol = C(0.16f, 0.08f, 0.24f), wind = -3f, heat = 4, hurt = "", leaves = "cristal_demonio", after = "LOS RAYOS HAN FUNDIDO LA ARENA EN CRISTAL", loop = "hell_storm" },
            new EventDef { e = Event.AshStorm, name = "TORMENTA DE CENIZA", line = "LOS TORBELLINOS ARRASTRAN · AGÁRRATE A UN REFUGIO", seconds = 64, weight = 3, sky = true, drop = Drop.Ash, rate = 60, tint = C(0.6f, 0.54f, 0.56f), dark = 0.16f, mist = 0.72f, mistCol = C(0.36f, 0.31f, 0.32f), wind = -8f, heat = -4, hurt = "ash", leaves = "flor_ceniza", after = "EL VIENTO HA DESENTERRADO COSAS", loop = "hell_storm" },
            new EventDef { e = Event.Rift, name = "TORMENTA DIMENSIONAL", line = "EL CIELO SE RASGA · LO QUE HAY DETRÁS TAMBIÉN TE VE", seconds = 70, weight = 2, sky = true, drop = Drop.Soul, rate = 5, tint = C(0.8f, 0.55f, 1f), dark = 0.24f, mist = 0.1f, mistCol = C(0.3f, 0.12f, 0.45f), heat = -10, hurt = "", leaves = "cristal_demonio", after = "LAS GRIETAS SE CIERRAN Y DEJAN CRISTAL", loop = "hell_souls" },
            new EventDef { e = Event.IceStorm, name = "VENTISCA DEMONÍACA", line = "EL INFIERNO TAMBIÉN SABE HELAR · BUSCA CALOR Y TECHO", seconds = 62, weight = 2, sky = true, drop = Drop.Ice, rate = 44, tint = C(0.66f, 0.84f, 1f), mist = 0.45f, mistCol = C(0.55f, 0.7f, 0.85f), wind = -7f, heat = -92, hurt = "ice", leaves = "cristal", after = "EL HIELO HA PARTIDO LA ROCA", loop = "hell_wind" },
            new EventDef { e = Event.CrystalRain, name = "LLUVIA DE CRISTALES", line = "CORTAN AL CAER, PERO LO QUE CAE ES TUYO", seconds = 48, weight = 2, sky = true, drop = Drop.Crystal, rate = 20, tint = C(1f, 0.68f, 0.86f), mist = 0.06f, mistCol = C(0.4f, 0.15f, 0.3f), heat = 0, hurt = "crystal", leaves = "cristal_demonio", after = "EL SUELO BRILLA DE CRISTALES", loop = "hell_acid" },
            new EventDef { e = Event.FreezeFog, name = "NIEBLA HELADA", line = "ENTUMECE POCO A POCO · NO TE PARES", seconds = 60, weight = 2, sky = true, tint = C(0.7f, 0.86f, 0.95f), mist = 0.62f, mistCol = C(0.6f, 0.76f, 0.86f), wind = -0.6f, heat = -78, hurt = "ice", leaves = "cristal", after = "LA ESCARCHA SE RETIRA", loop = "hell_wind" },
            new EventDef { e = Event.RockWind, name = "VIENTO DE PIEDRAS", line = "ARRASTRA TROZOS DE ROCA · AGÁCHATE TRAS ALGO", seconds = 48, weight = 2, sky = true, drop = Drop.Ash, rate = 16, tint = C(0.86f, 0.7f, 0.6f), mist = 0.28f, mistCol = C(0.4f, 0.26f, 0.2f), wind = -9f, heat = 8, hurt = "", leaves = "hierro_abismo", after = "EL VIENTO HA PELADO UNA VETA DE HIERRO", loop = "hell_storm" },
            new EventDef { e = Event.Darkness, name = "OSCURIDAD SOBRENATURAL", line = "ALGO SE HA COMIDO LA LUZ · QUÉDATE CERCA DEL FUEGO", seconds = 56, weight = 2, sky = true, tint = C(0.5f, 0.45f, 0.65f), dark = 0.72f, mist = 0.1f, mistCol = C(0.05f, 0.03f, 0.08f), heat = -14, hurt = "dark", leaves = "cristal_demonio", after = "LA LLAMA VUELVE", loop = "hell_souls" },
            new EventDef { e = Event.BloodRain, name = "LLUVIA DE SANGRE", line = "ENFURECE A LOS DEMONIOS Y LES CIERRA LAS HERIDAS", seconds = 64, weight = 2, sky = true, drop = Drop.Blood, rate = 44, tint = C(0.95f, 0.42f, 0.45f), dark = 0.14f, mist = 0.12f, mistCol = C(0.35f, 0.04f, 0.08f), wind = -1f, heat = 0, hurt = "blood", leaves = "hierro_abismo", after = "LA SANGRE SE HA HECHO HIERRO", loop = "hell_acid" },
            new EventDef { e = Event.SoulTide, name = "MAREA DE ALMAS", line = "PASAN MILES · ALGUNAS SE DEJAN ALCANZAR", seconds = 62, weight = 2, sky = true, drop = Drop.Soul, rate = 12, tint = C(0.6f, 0.9f, 0.95f), dark = 0.16f, mist = 0.2f, mistCol = C(0.12f, 0.35f, 0.38f), wind = -2f, heat = -16, hurt = "", leaves = "", after = "LA MAREA SE VA HACIA EL NORTE", loop = "hell_souls" },
            new EventDef { e = Event.Meteors, name = "LLUVIA DE METEORITOS", line = "MIRA LAS SOMBRAS DEL SUELO · TRAEN MINERAL", seconds = 48, weight = 3, sky = true, drop = Drop.Stone, rate = 3, tint = C(1f, 0.6f, 0.45f), mist = 0.06f, mistCol = C(0.4f, 0.12f, 0.06f), heat = 20, hurt = "", leaves = "hierro_abismo", after = "LOS CRÁTERES GUARDAN HIERRO DEL ABISMO", loop = "hell_storm" },
            new EventDef { e = Event.PoisonFog, name = "GASES VENENOSOS", line = "BAJAN DE LAS GRIETAS · MÁSCARA O TECHO", seconds = 64, weight = 3, sky = true, tint = C(0.8f, 0.95f, 0.55f), mist = 0.5f, mistCol = C(0.36f, 0.46f, 0.12f), wind = -0.8f, heat = 6, hurt = "gas", leaves = "azufre", after = "EL GAS SE DISIPA Y DEJA AZUFRE", loop = "hell_wind" },
            new EventDef { e = Event.LavaTide, name = "MAREA DE LAVA", line = "EL MAR DE FUEGO SE LEVANTA · ALÉJATE DE LA ORILLA", seconds = 54, weight = 2, sky = true, drop = Drop.Ember, rate = 10, tint = C(1f, 0.55f, 0.36f), mist = 0.08f, mistCol = C(0.4f, 0.12f, 0.05f), heat = 40, hurt = "", leaves = "obsidiana", after = "LA MAREA BAJA Y DEJA VIDRIO NEGRO", loop = "hell_storm" },
            new EventDef { e = Event.Eruption, name = "¡IGNARATH ENTRA EN ERUPCIÓN!", line = "LA MONTAÑA ESCUPE ROCAS: LO QUE CAE TRAE MINERAL", seconds = 66, weight = 3, sky = true, drop = Drop.Ember, rate = 16, tint = C(1f, 0.55f, 0.4f), dark = 0.08f, mist = 0.16f, mistCol = C(0.25f, 0.12f, 0.1f), wind = -1.4f, heat = 34, hurt = "", leaves = "obsidiana", after = "LA ERUPCIÓN HA DEJADO VETAS NUEVAS", loop = "hell_storm" },
            new EventDef { e = Event.Cracks, name = "TERREMOTO", line = "LA TIERRA SE ABRE · NO TE QUEDES QUIETO", seconds = 46, weight = 3, sky = true, tint = C(1f, 0.8f, 0.7f), mist = 0.08f, mistCol = C(0.35f, 0.24f, 0.2f), heat = 10, hurt = "", leaves = "hierro_abismo", after = "LAS GRIETAS HAN SACADO HIERRO A LA LUZ", loop = "hell_storm" },
            new EventDef { e = Event.SoulNight, name = "NOCHE DE ESPECTROS", line = "CADA ESPECTRO GUARDA UN ALMA", seconds = 70, weight = 2 },
            new EventDef { e = Event.Invasion, name = "INVASIÓN DEMONÍACA", line = "TRES OLEADAS VIENEN A POR TI", seconds = 150, weight = 2 },
            new EventDef { e = Event.Caravan, name = "CARAVANA DE ALMAS", line = "UN MERCADER PASA CERCA: VENDE A MITAD DE PRECIO", seconds = 100, weight = 2 },
            new EventDef { e = Event.LostSoul, name = "UN ALMA PIDE AYUDA", line = "LA RODEAN LOS DEMONIOS", seconds = 110, weight = 3 },
            new EventDef { e = Event.Portal, name = "UN PORTAL ERRANTE", line = "NADIE SABE ADÓNDE LLEVA", seconds = 60, weight = 1 },
        };
        /// <summary>The weather of each region: two times out of three it is one of these.</summary>
        static readonly Dictionary<char, Event[]> Climate = new Dictionary<char, Event[]>
        {
            ['A'] = new[] { Event.AshRain, Event.HeatWave, Event.FireRain }, ['B'] = new[] { Event.AshStorm, Event.AshRain, Event.RockWind, Event.HeatWave }, ['C'] = new[] { Event.Darkness, Event.SoulTide, Event.RockWind, Event.BloodRain },
            ['D'] = new[] { Event.PoisonFog, Event.AcidRain, Event.FireRain }, ['I'] = new[] { Event.AcidRain, Event.PoisonFog, Event.LavaTide }, ['J'] = new[] { Event.FreezeFog, Event.IceStorm, Event.SoulTide, Event.Darkness },
            ['H'] = new[] { Event.Thunder, Event.BloodRain, Event.AcidRain }, ['E'] = new[] { Event.MagmaRain, Event.LavaTide, Event.FireStorm }, ['F'] = new[] { Event.Rift, Event.Thunder, Event.CrystalRain },
            ['K'] = new[] { Event.Eruption, Event.MagmaRain, Event.Meteors, Event.Cracks }, ['N'] = new[] { Event.FireStorm, Event.FireRain, Event.HeatWave }, ['M'] = new[] { Event.BloodRain, Event.Thunder, Event.Meteors, Event.Cracks }, ['G'] = new[] { Event.Rift, Event.FireStorm, Event.Meteors },
        };
        /// <summary>Degrees of each region with nothing in the sky.</summary>
        static readonly Dictionary<char, float> Degrees = new Dictionary<char, float>
        { ['A'] = 38, ['B'] = 44, ['C'] = 33, ['D'] = 42, ['I'] = 47, ['J'] = 14, ['H'] = 43, ['E'] = 62, ['F'] = 37, ['K'] = 66, ['N'] = 58, ['M'] = 32, ['G'] = 49, ['X'] = 47, ['Y'] = 28, ['V'] = 18, ['W'] = 36, ['Z'] = 40, ['U'] = 44, ['Q'] = 30 };

        // ------------------------------------------------------------ the course of a phenomenon
        public const float Omen = 12f, Rise = 8f, Fade = 11f;
        /// <summary>Seconds of calm between two events (least, most).</summary>
        public static Vector2 EventGap = new Vector2(75f, 140f);
        public static float Power { get; private set; }
        public static bool Raging => Power > 0.45f;
        /// <summary>Weather that hurts whoever has no roof.</summary>
        public static bool Harsh => Raging && Current != null && Current.sky && (!string.IsNullOrEmpty(Current.hurt) || Now == Event.Thunder || Now == Event.Meteors || Now == Event.Eruption || Now == Event.RockWind);
        public static string Stage { get { if (Current == null || !Current.sky || _root == null) return ""; float t = Time.time - _root._began; return t < Omen ? "aviso" : t < Omen + Rise ? "desarrollo" : Time.time > _root._endEvent - Fade ? "final" : "punto máximo"; } }
        float _began, _bolt, _gust, _exposure, _nextPain, _nextMend, _nextReact, _nextWarn, _flash, _nextSerpent, _pull; readonly List<Event> _recent = new List<Event>();

        float Course()
        {
            if (Current == null || !Current.sky) return 0f; float t = Time.time - _began;
            float up = t < Omen ? 0.2f * t / Omen : Mathf.Lerp(0.2f, 1f, (t - Omen) / Rise), down = Mathf.Clamp01((_endEvent - Time.time) / Fade);
            return Mathf.Clamp01(Mathf.Min(up, down)) * (0.9f + 0.1f * Mathf.PerlinNoise(Time.time * 0.3f, 7f));
        }
        /// <summary>Jumps to the peak of the weather (tests and captures).</summary>
        public static void Peak() { if (_root && Current != null && Current.sky) { _root._began = Time.time - Omen - Rise - 0.1f; Power = _root.Course(); } }
        /// <summary>Ends what is happening, with its consequences (tests and captures).</summary>
        public static void Finish() { if (_root && Current != null) { Power = 0f; _root.StopEvent(true); } }

        Event Pick()
        {
            if (Climate.TryGetValue(_curRegion, out var own) && Random.value < 0.62f)
            { var l = new List<Event>(); foreach (var e in own) if (!_recent.Contains(e) && !(e == Event.Eruption && Calm('K') && Random.value < 0.6f)) l.Add(e); if (l.Count > 0) return l[Random.Range(0, l.Count)]; }
            int sum = 0; foreach (var d in Events) sum += Odds(d); if (sum == 0) return Event.AshRain; int r = Random.Range(0, sum); foreach (var d in Events) { r -= Odds(d); if (r < 0) return d.e; } return Event.AshRain;
        }
        int Odds(EventDef d) => _recent.Contains(d.e) ? 0 : d.e == Event.Eruption ? (Calm('K') ? 1 : 3) : d.e == Event.SoulNight ? (Flame < 0.4f || _curRegion == 'J' || _curRegion == 'C' ? 5 : 0) : d.e == Event.Invasion && _curRegion == 'A' ? 0 : d.weight;

        // ------------------------------------------------------------ shelter
        /// <summary>True when something over the hero stops what falls. leak: how much gets through (a hide awning under acid).</summary>
        public static bool Sheltered { get; private set; }
        public static float Leak { get; private set; }
        public static bool Covered(Vector2 at, out float leak)
        {
            leak = 0f; if (HellHouse.Inside || DungeonAt(at) != null) return true; var s = HellShelter.Over(at); if (s != null) { leak = s.kind == "refugio" && Current != null && Current.hurt == "acid" ? 0.35f : 0f; return true; }
            if (_root) foreach (var w in _root._waystones.Values) if ((at - w).sqrMagnitude < 9f) return true; return false;
        }
        static readonly string[] Winds = { "AL ESTE", "AL NORESTE", "AL NORTE", "AL NOROESTE", "AL OESTE", "AL SUROESTE", "AL SUR", "AL SURESTE" };
        /// <summary>"CUEVA · 14 PASOS AL NORTE": the nearest roof.</summary>
        public static string NearestRoof(Vector2 from)
        {
            float best = 1e9f; Vector2 at = default; string what = null;
            foreach (var s in HellShelter.Spots) { float d = (s.at - from).sqrMagnitude; if (d < best) { best = d; at = s.at; what = s.kind == "cueva" ? "CUEVA" : s.kind == "cupula" ? "CÚPULA" : s.kind == "casa" ? "CASA" : "REFUGIO"; } }
            foreach (var s in Stones) { float d = (s.at - from).sqrMagnitude; if (d < best) { best = d; at = s.at; what = "PIEDRA DE RETORNO"; } }
            if (what == null) return null; Vector2 v = at - from; int k = Mathf.RoundToInt(Mathf.Atan2(v.y, v.x) / (Mathf.PI / 4f)) & 7; return $"{what} · {Mathf.RoundToInt(v.magnitude)} PASOS {Winds[k]}";
        }

        // ------------------------------------------------------------ temperature of the hero
        /// <summary>0 warm .. 1 you freeze.</summary>
        public static float Chill { get; private set; }
        /// <summary>Degrees of the air around the hero.</summary>
        public static float Ambient { get; private set; } = 40f;
        /// <summary>Degrees of his body: 36.5, up to 41.5 or down to 30.</summary>
        public static float Body => 36.5f + Heat * 5f - Chill * 6.5f;
        public static float Exposure => _root ? _root._exposure : 0f;
        static bool Here => _root != null && PlayerInside;
        public static float PaceMul => !Here ? 1f : (Heat > 0.85f ? 0.9f : 1f) * Mathf.Lerp(1f, 0.8f, Mathf.InverseLerp(0.4f, 1f, Chill)) * _root._drag;
        public static float BreathMul => !Here ? 1f : Mathf.Lerp(1f, 0.55f, Mathf.InverseLerp(0.5f, 1f, Heat)) * (Sheltered && Power > 0.1f ? 1.25f : 1f);
        public static float ThirstMul => !Here ? 1f : 1f + Heat;
        /// <summary>How much darker the light is (0..0.8).</summary>
        public static float Gloom => Here && Current != null ? Current.dark * Power : 0f;
        float _drag = 1f; int _heatSaid;

        void Temperature(PlayerController p, Vector2 pp)
        {
            float leak; bool was = Sheltered; Sheltered = Covered(pp, out leak); Leak = leak; var d = Current; bool stone = false; foreach (var w in _waystones.Values) if ((pp - w).sqrMagnitude < 16f) stone = true;
            float air = Degrees.TryGetValue(_curRegion, out var g) ? g : 40f; bool deep = DungeonAt(pp) != null;
            if (Calm(_curRegion)) air = Mathf.Min(air, 44f); if (air > 40f) air += Volcano * 10f; if (Flame < 0.4f) air -= 8f; if (d != null && !deep) air += d.heat * Power; if (stone) air = Mathf.Lerp(air, 22f, 0.85f); else if (Sheltered && !deep) air = Mathf.Lerp(air, 30f, 0.7f);
            Ambient = Mathf.MoveTowards(Ambient, air, Time.deltaTime * 14f);
            float hot = Ambient > 52f ? (Ambient - 48f) / 50f * 0.024f * (1f - HellGear.Resist("heat")) : Sheltered ? -0.06f : -0.03f; if (hot > 0f && Burning.PlayerResists) hot = -0.01f;
            float cold = Ambient < 6f ? (10f - Ambient) / 60f * 0.03f * (1f - HellGear.Resist("ice")) * (NearFlame(pp) ? -1f : 1f) : -0.05f;
            Heat = Mathf.Clamp01(Heat + hot * Time.deltaTime); Chill = Mathf.Clamp01(Chill + cold * Time.deltaTime);
            int say = Heat > 0.92f ? 3 : Heat > 0.7f ? 2 : Heat > 0.45f ? 1 : 0;
            if (say > _heatSaid) UIRoot.Toast(say == 1 ? "HACE MUCHO CALOR: TU AGUANTE TARDA MÁS EN VOLVER" : say == 2 ? "EL CALOR TE AHOGA · SOMBRA, PIEDRA DE RETORNO O POCIÓN DE ASCUA" : "¡GOLPE DE CALOR! BUSCA REFUGIO YA", 3f); if (say > _heatSaid || Heat < 0.35f) _heatSaid = say;
            if (Heat >= 1f && Time.time > _nextBite) { _nextBite = Time.time + 4f; StatusFx.Apply(p.health, "fiebre", 4f); Burning.Apply(p.health, 1.4f, 1 + GameManager.State.level / 25); }
            if (Chill >= 1f && Time.time > _nextBite) { _nextBite = Time.time + 4f; StatusFx.Apply(p.health, "congelacion", 4f); p.health.Damage(new DamageInfo { amount = Pain(1), element = Element.Frost, source = Team.Enemy }); }
            if (Sheltered && !was && Power > 0.12f) { UIRoot.Popup(pp + Vector2.up * 1.9f, leak > 0f ? "CUBIERTO A MEDIAS" : "A CUBIERTO", leak > 0f ? C(0.8f, 1f, 0.5f) : C(0.6f, 0.95f, 1f)); WoodsGame.Motes.Ring(pp, C(0.6f, 0.95f, 1f), 14, 1.8f, true); Sfx.Play("block", 0.35f); }
            if (Sheltered && !Hunted(pp) && Time.time > _nextMend) { _nextMend = Time.time + 3.5f; if (p.health.hp < p.health.maxHP * 0.8f) p.health.Heal(1 + GameManager.State.level / 30); }
            Suffer(p, pp);
        }
        static bool Hunted(Vector2 at) { foreach (var e in EnemyController.Active) if (e != null && !e.ally && !e.health.IsDead && e.Engaged && ((Vector2)e.transform.position - at).sqrMagnitude < 81f) return true; return false; }
        bool NearFlame(Vector2 at) { foreach (var j in _jets) if ((j.at - at).sqrMagnitude < 9f) return true; foreach (var f in _fires) if ((f - at).sqrMagnitude < 12f) return true; return false; }

        // the hero shows it: sweat and steam, heavy breathing when he stands, breath of frost
        float _nextSweat; Transform _heroArt; Vector3 _heroScale;
        void Suffer(PlayerController p, Vector2 pp)
        {
            if (Time.time > _nextSweat && (Heat > 0.5f || Chill > 0.4f))
            {
                _nextSweat = Time.time + Mathf.Lerp(0.9f, 0.25f, Mathf.Max(Heat, Chill)); bool hot = Heat > Chill;
                WoodsGame.Motes.One(pp + new Vector2(Random.Range(-0.3f, 0.3f), 1.15f), hot && Random.value < 0.5f ? new Vector2(Random.Range(-0.5f, 0.5f), -1.2f) : new Vector2(0.2f, 0.7f), hot ? C(0.75f, 0.92f, 1f, 0.9f) : C(0.9f, 0.97f, 1f, 0.8f), 0.5f, 0.09f, false);
                if (Random.value < 0.12f && Heat > 0.75f) Sfx.Play("hell_pant", 0.5f);
            }
            if (_heroArt == null) { var sr = p.GetComponentInChildren<SpriteRenderer>(); if (sr == null || sr.transform == p.transform) return; _heroArt = sr.transform; _heroScale = _heroArt.localScale; }
            bool puff = Mathf.Max(Heat, Chill) > 0.7f && GameInput.Move.sqrMagnitude < 0.01f && !p.Locked; float s = puff ? Mathf.Sin(Time.time * (Heat > Chill ? 6f : 22f)) * (Heat > Chill ? 0.035f : 0.012f) : 0f;
            _heroArt.localScale = new Vector3(_heroScale.x * (1f - s * 0.5f), _heroScale.y * (1f + s), _heroScale.z);
        }

        // ------------------------------------------------------------ what exposure does
        void Exposed(PlayerController p, Vector2 pp)
        {
            var d = Current; bool open = d != null && d.sky && !string.IsNullOrEmpty(d.hurt) && Power > 0.5f && (!Sheltered || Leak > 0f) && Vector2.Distance(pp, Entry) > 7f;
            if (!open) { _exposure = Mathf.MoveTowards(_exposure, 0f, Time.deltaTime * 0.6f); return; }
            float k = (1f - HellGear.Resist(d.hurt)) * (Sheltered ? Leak : 1f); if ((d.hurt == "fire" || d.hurt == "magma") && Burning.PlayerResists) k *= 0.4f;
            _exposure += Time.deltaTime / 4.2f * k * Mathf.Lerp(0.6f, 1.1f, Power);
            if (_exposure > 0.35f && Time.time > _nextWarn) { _nextWarn = Time.time + 9f; var roof = NearestRoof(pp); if (roof != null) UIRoot.Toast("¡PONTE A CUBIERTO! " + roof, 2.4f); }
            if (_exposure < 1f) return; _exposure = 0.55f;
            switch (d.hurt)
            {
                case "fire": case "magma": Hurt(p.health, Pain(1), 1.4f); break;
                case "acid": StatusFx.Apply(p.health, "corrosion", 7f); p.health.Damage(new DamageInfo { amount = Pain(1), source = Team.Enemy, element = Element.Venom }); break;
                case "ash": StatusFx.Apply(p.health, "asfixia", 2.5f); break;
                case "gas": StatusFx.Apply(p.health, "ponzona", 4f); break;
                case "ice": StatusFx.Apply(p.health, "congelacion", 3f); Chill = Mathf.Clamp01(Chill + 0.08f); break;
                case "crystal": StatusFx.Apply(p.health, "laceracion", 4f); break;
                case "blood": StatusFx.Apply(p.health, "debilidad", 6f); break;
                case "dark": StatusFx.Apply(p.health, "oscuridad", 5f); break;
            }
        }

        // ------------------------------------------------------------ creatures and people
        static readonly HashSet<string> FireKin = new HashSet<string> { "JefeCapatazMagma", "JefeArchibrujo", "JefeMinoAbismo", "JefeGuardiana", "LavaGolem", "LavaSlime", "FireSlug", "Hellhound", "FlameSkull", "HellBat", "HellWarlock", "DemonGreat", "HellMinotaur", "HellDragon", "HellTitan", "HellDevil", "DemonAsh", "DemonQueen" };
        static readonly HashSet<string> Dead = new HashSet<string> { "JefeCarcelero", "WispWraith", "DemonWraith", "SkeletonWarrior", "HellKnightSpear", "HellKnightShield", "CryptShade" };
        /// <summary>Creatures that this weather does not touch.</summary>
        public static bool Hardy(string type, string hurt) => hurt switch { "fire" => FireKin.Contains(type), "magma" => FireKin.Contains(type), "ash" => Dead.Contains(type) || type == "DemonAsh", "gas" => Dead.Contains(type), "acid" => Dead.Contains(type), "ice" => Dead.Contains(type), "blood" => true, "dark" => true, "crystal" => type == "LavaGolem", _ => true };

        void Creatures(Vector2 pp)
        {
            if (Time.time < _nextReact) return; _nextReact = Time.time + 0.7f; var d = Current; bool rage = Now == Event.BloodRain || Now == Event.Eruption;
            foreach (var e in new List<EnemyController>(EnemyController.Active))
            {
                if (e == null || e.isBoss || e.ally || e.health.IsDead || e.summoner != null || DungeonAt(e.transform.position) != null) continue; string t = e.typeId ?? ""; float far = ((Vector2)e.transform.position - pp).sqrMagnitude; if (far > 260f) continue;
                if (rage || (d.hurt == "fire" || d.hurt == "magma" || Now == Event.HeatWave) && FireKin.Contains(t) || Now == Event.Thunder && t.StartsWith("Demon")) { if (e.Engaged) e.Frenzy(1.2f); if (Now == Event.BloodRain && e.health.hp < e.health.maxHP) e.health.Heal(1 + e.health.maxHP / 40); continue; }
                if (string.IsNullOrEmpty(d.hurt) && Now != Event.Thunder && Now != Event.AshStorm || Hardy(t, d.hurt)) continue;
                if (!e.Engaged && far > 9f) { if (e.GetComponent<HellHide>() == null) e.gameObject.AddComponent<HellHide>().Go(HellShelter.Near(e.transform.position, 12f)); }
                else if (Random.value < 0.3f && HellShelter.Over(e.transform.position) == null) e.health.Damage(new DamageInfo { amount = 1 + GameManager.State.level / 20, source = Team.Player, ranged = true });
            }
        }

        // ------------------------------------------------------------ the tick of each phenomenon
        void Weather(PlayerController p, Vector2 pp, bool quiet)
        {
            var d = Current; float was = Power; Power = quiet && d != null && d.sky ? Mathf.MoveTowards(Power, 0f, Time.deltaTime) : Course();
            Exposed(p, pp); Cover(); Rain(pp, d); Mist(d); Puddles(p, pp); Voice(d); Serpent(pp); _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * 2.6f);
            if (was < 0.45f && Power >= 0.45f && d != null) { Sfx.Play(d.e == Event.AcidRain || d.e == Event.BloodRain ? "dng_drip" : "hell_rumble", 0.8f); CameraFollow.Shake(0.5f, 0.06f); }
            if (d == null || !d.sky || quiet) return; if (Raging) Creatures(pp);
            var rb = p.GetComponent<Rigidbody2D>(); if (rb && Mathf.Abs(d.wind) > 5f && Raging && !Sheltered && !HellHouse.Inside) rb.position += new Vector2(d.wind, 0) * (0.055f * Power * Time.deltaTime);
            if (Power < 0.5f || Time.time < _bolt) return; Vector2 lead = rb ? rb.linearVelocity * 0.5f : Vector2.zero, near = pp + lead + Random.insideUnitCircle * 6f; bool open = !Sheltered && Vector2.Distance(pp, Entry) > 8f;
            switch (Now)
            {
                case Event.Eruption: _bolt = Time.time + Random.Range(0.8f, 1.6f); if (Random.value < 0.3f) CameraFollow.Shake(0.6f, 0.07f); if (open) Falls(near, 1.35f, 3, Random.value < 0.25f ? "azufre" : null); break;
                case Event.Meteors: _bolt = Time.time + Random.Range(1.1f, 2f); if (open) { Falls(near, 1.9f, 4, Random.value < 0.35f ? "hierro_abismo" : null, 1.5f); StartCoroutine(Scar(near, "crater", 1.6f)); } break;
                case Event.FireRain: case Event.MagmaRain: _bolt = Time.time + Random.Range(2.2f, 3.6f); if (open) Falls(near, 1f, 2, null, 0.8f); break;
                case Event.FireStorm: _bolt = Time.time + Random.Range(1.3f, 2.4f); if (open) StartCoroutine(Bolt(near, C(1f, 0.55f, 0.2f), "fuego")); break;
                case Event.Thunder: _bolt = Time.time + Random.Range(0.7f, 1.7f); { int k = Random.Range(0, 3); if (!open) near = pp + Random.insideUnitCircle.normalized * Random.Range(4f, 8f); StartCoroutine(Bolt(near, k == 0 ? C(1f, 0.3f, 0.3f) : k == 1 ? C(0.75f, 0.4f, 1f) : C(0.2f, 0.12f, 0.28f), "rayo")); } break;
                case Event.AshStorm: _bolt = Time.time + 9f; HellTwister.Spawn(transform, pp + new Vector2(11f, Random.Range(-4f, 4f)), new Vector2(-2.3f, Random.Range(-0.4f, 0.4f))); break;
                case Event.RockWind: _bolt = Time.time + Random.Range(0.9f, 1.7f); if (open) StartCoroutine(Thrown(pp + lead * 0.5f + new Vector2(0, Random.Range(-2.4f, 2.6f)))); break;
                case Event.Cracks: _bolt = Time.time + 2.2f; CameraFollow.Shake(0.5f, 0.1f); Sfx.Play("quake", 0.5f); if (DungeonAt(pp) == null) { Vector2 v = Random.insideUnitCircle.normalized; for (int i = -2; i <= 2; i++) { Vector2 at = pp + lead + v * (i * 2.2f); if (Dry(at)) StartCoroutine(Blow(at, 1.2f, 1.15f + Mathf.Abs(i) * 0.1f, 2, "HellFx/fisura", "fire_ignite")); } } break;
                case Event.HeatWave: _bolt = Time.time + 3f; if (Dry(near) && DungeonAt(pp) == null) StartCoroutine(Scar(near, "crack", 1f)); break;
                case Event.CrystalRain: _bolt = Time.time + Random.Range(1.6f, 2.6f); if (open && Dry(near)) StartCoroutine(Blow(near, 1f, 1.2f, 2, "HellFx/esquirla", "ice", 1f, false, Random.value < 0.4f ? "cristal_demonio" : null)); break;
                case Event.IceStorm: _bolt = Time.time + Random.Range(1.8f, 3f); if (open && Dry(near)) StartCoroutine(Blow(near, 1.1f, 1.1f, 1, "GiantFx/golem_spike", "ice", 0.9f)); break;
                case Event.Darkness: _bolt = Time.time + 7f; if (Alive() < 4) for (int i = 0; i < 2; i++) { var g = Foe(pp, 6f, 9f, EnemyRank.Normal, Ghosts); if (g) g.gameObject.AddComponent<SoulCarrier>(); } break;
                case Event.BloodRain: case Event.AcidRain: _bolt = Time.time + 16f; if (Alive() < 3) for (int i = 0; i < 2; i++) Foe(pp, 7f, 11f, EnemyRank.Normal, Now == Event.BloodRain ? Bleeders : Ghosts); break;
                case Event.SoulTide: _bolt = Time.time + 1.1f; { var at = DryNear(pp, 4f, 9f); if (at != null) AmbientSoul.Spawn(transform, at.Value, true); } break;
                case Event.Rift: _bolt = Time.time + 8f; { var at = DryNear(pp, 3.5f, 7f); if (at != null) StartCoroutine(Tear(at.Value)); } break;
                case Event.LavaTide: _bolt = Time.time + 2.6f; StartCoroutine(TideWave(pp)); break;
            }
        }
        static readonly string[] Bleeders = { "HellBlood", "HellBloodFlyer" };
        void Falls(Vector2 at, float r, int dmg, string leaves, float scale = 1f) { if (!Rock(at) && HellShelter.Over(at) == null) StartCoroutine(Blow(at, r, 1.35f, dmg, null, "bomb", scale, true, leaves)); }

        IEnumerator Bolt(Vector2 at, Color c, string art)
        {
            if (HellShelter.Over(at) != null || Rock(at)) yield break; var mark = Sprite("BoltMark", _circle, at, -93); float s = 2f / (_circle.rect.width / _circle.pixelsPerUnit); mark.transform.localScale = new Vector3(s, s * 0.6f, 1);
            for (float t = 0; t < 0.95f; t += Time.deltaTime) { mark.color = new Color(Mathf.Max(0.5f, c.r), c.g, Mathf.Max(0.3f, c.b), 0.15f + 0.4f * Mathf.PingPong(t * 9f, 1f)); if (Random.value < 0.15f) WoodsGame.Motes.One(at + Random.insideUnitCircle * 0.8f, Vector2.up * 1.5f, c, 0.4f, 0.1f, true); yield return null; }
            Destroy(mark.gameObject); PackFx.Play("HellFx/rayo", at, c.r < 0.3f ? C(0.42f, 0.24f, 0.6f) : c, 1f, 18f, DayNightLighting.OverlayOrder + 2); _flash = 1f; Sfx.PlayAt("hell_thunder", at, 0.9f); CameraFollow.Shake(0.2f, 0.09f); WoodsGame.Motes.Burst(at, c, 18, 4f);
            var p = PlayerController.Current; if (p && Vector2.Distance(p.Body, at) < 1.25f && !Sheltered) { float k = 1f - HellGear.Resist("shock"); if (art == "fuego") Hurt(p.health, Mathf.Max(1, Mathf.RoundToInt(Pain(3) * k)), 2.5f); else { p.health.Damage(new DamageInfo { amount = Mathf.Max(1, Mathf.RoundToInt(Pain(3) * k)), source = Team.Enemy, knockback = 3f, direction = (p.Body - at).normalized }); StatusFx.Apply(p.health, "electrocutado", 4f * k); } }
            foreach (var e in new List<EnemyController>(EnemyController.Active)) if (e != null && !e.isBoss && !e.health.IsDead && ((Vector2)e.transform.position - at).sqrMagnitude < 2f) { e.health.Damage(new DamageInfo { amount = Pain(4), source = Team.Player, ranged = true }); if (!e.health.IsDead) e.Stun(1.2f); }
            Pool(at, art == "fuego" ? Drop.Fire : Drop.None, art == "fuego" ? 7f : 4f, 1.1f);
        }

        /// <summary>A rock carried by the wind crosses the screen at the height of a line that blinks first.</summary>
        IEnumerator Thrown(Vector2 at)
        {
            var line = Sprite("WindLine", _dot, at, -93); line.transform.localScale = new Vector3(26f, 0.5f, 1); for (float t = 0; t < 0.9f; t += Time.deltaTime) { line.color = new Color(1f, 0.6f, 0.35f, 0.08f + 0.2f * Mathf.PingPong(t * 8f, 1f)); yield return null; } Destroy(line.gameObject);
            var f = PackFx.Frames("HellFx/pedrusco"); var sr = Sprite("Rock", f.Length > 0 ? f[Random.Range(0, f.Length)] : _dot, at + Vector2.right * 13f, 6, true); bool hit = false; Sfx.PlayAt("heavy_swing", at, 0.6f);
            for (float x = 13f; x > -13f; x -= 15f * Time.deltaTime)
            {
                Vector2 q = at + new Vector2(x, Mathf.Abs(Mathf.Sin(x * 0.9f)) * 0.35f); sr.transform.position = q; sr.transform.Rotate(0, 0, 420f * Time.deltaTime); var p = PlayerController.Current; if (Rock(at + Vector2.right * x)) break;
                if (!hit && p && !Sheltered && Vector2.Distance(p.Body, q + Vector2.up * 0.4f) < 0.85f) { hit = true; p.health.Damage(new DamageInfo { amount = Pain(2), source = Team.Enemy, direction = Vector2.left, knockback = 9f, heavy = true, ranged = true }); }
                yield return null;
            }
            if (sr) { WoodsGame.Motes.Burst(sr.transform.position, C(0.6f, 0.4f, 0.35f), 8, 2.5f); Destroy(sr.gameObject); }
        }

        /// <summary>A tear in the sky: it pulls, and then something comes out of it.</summary>
        IEnumerator Tear(Vector2 at)
        {
            var g = PackFx.Play("HellFx/desgarro", at + Vector2.up * 1.2f, Color.white, 0.2f, 10f, 30); if (g == null) yield break; var an = g.GetComponent<SpriteAnim>(); an.loop = true; an.destroyAtEnd = false; LightGlow.Attach(g.transform, Vector2.zero, 4f, C(0.8f, 0.45f, 1f), 0.9f, true); Sfx.PlayAt("hell_portal", at, 0.8f);
            for (float t = 0; t < 0.8f; t += Time.deltaTime) { g.transform.localScale = Vector3.one * Mathf.SmoothStep(0.2f, 1f, t / 0.8f); yield return null; }
            var p = PlayerController.Current; var rb = p ? p.GetComponent<Rigidbody2D>() : null; UIRoot.Popup(at + Vector2.up * 3f, "LA GRAVEDAD CEDE", C(0.85f, 0.6f, 1f));
            for (float t = 0; t < 2.6f && p; t += Time.deltaTime)
            {
                Vector2 d = at - (Vector2)p.transform.position; if (rb && d.magnitude < 8f && d.magnitude > 1.1f && !Sheltered) rb.position += d.normalized * (1.5f * Time.deltaTime);
                if (Random.value < 0.5f) { Vector2 q = at + Random.insideUnitCircle * 4f; WoodsGame.Motes.One(q, (at + Vector2.up - q) * 0.8f + Vector2.up, C(0.8f, 0.5f, 1f), 0.9f, 0.12f, true); } yield return null;
            }
            for (int i = 0; i < 2 + LevelOf(_curRegion) / 30; i++) Foe(at, 0.5f, 2.5f, i == 0 ? EnemyRank.Elite : EnemyRank.Normal); WoodsGame.Motes.Ring(at, C(0.85f, 0.55f, 1f), 26, 5f);
            for (float t = 0; t < 0.5f; t += Time.deltaTime) { g.transform.localScale = new Vector3(1f - t * 1.9f, 1f + t, 1); yield return null; } Destroy(g);
        }

        /// <summary>The sea of fire climbs the shore nearest to you, one step at a time, and goes back.</summary>
        IEnumerator TideWave(Vector2 pp)
        {
            var near = new List<Vector2>(); foreach (var s in _lavaShore) if ((s - pp).sqrMagnitude < 170f) near.Add(s); if (near.Count == 0) yield break; near.Sort((a, b) => (a - pp).sqrMagnitude.CompareTo((b - pp).sqrMagnitude)); int n = Mathf.Min(5, near.Count);
            Sfx.PlayAt("hell_wave", near[0], 0.9f); CameraFollow.Shake(0.5f, 0.06f);
            for (int i = 0; i < n; i++)
            {
                Vector2 from = near[i], dir = (pp - from).normalized; if (dir == default) dir = Vector2.up; StartCoroutine(Crest(from, dir));
                for (int k = 0; k < 4; k++) { Vector2 at = from + dir * (0.6f + k * 1.25f); if (Dry(at) && HellShelter.Over(at) == null) StartCoroutine(Blow(at, 0.95f, 1.2f + k * 0.28f, 2, "HellFx/salpica_magma", "hell_geyser", 1.5f)); }
            }
        }
        IEnumerator Crest(Vector2 from, Vector2 dir)
        {
            var g = PackFx.Play("HellFx/ola_lava", from - dir * 2.4f, Color.white, 1.5f, 9f, -92); if (g == null) yield break; var an = g.GetComponent<SpriteAnim>(); an.loop = true; an.destroyAtEnd = false; var sr = g.GetComponent<SpriteRenderer>(); g.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
            for (float t = 0; t < 3.2f && g; t += Time.deltaTime) { float q = Mathf.Sin(Mathf.Clamp01(t / 3.2f) * Mathf.PI); g.transform.position = from + dir * Mathf.Lerp(-2.4f, 4.2f, q); if (sr) sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(q * 2.4f)); yield return null; }
            if (g) Destroy(g);
        }

        /// <summary>What a blow leaves on the ground for a while.</summary>
        IEnumerator Scar(Vector2 at, string art, float wait)
        {
            yield return new WaitForSeconds(wait); if (!Dry(at)) yield break; var f = PackFx.Frames("HellFx/" + (art == "crack" ? "fisura" : art)); if (f.Length == 0) yield break; var sr = Sprite("Scar", f[art == "crack" ? f.Length / 2 : Random.Range(0, f.Length)], at, -94); sr.flipX = Random.value < 0.5f; if (art == "crack") sr.transform.localScale = Vector3.one * 0.7f;
            if (art == "crack") { float q = 0; while (q < 1f && sr) { q += Time.deltaTime; sr.color = new Color(1f, 1f, 1f, q); yield return null; } } yield return new WaitForSeconds(150f); for (float t = 0; t < 4f && sr; t += Time.deltaTime) { sr.color = new Color(1f, 1f, 1f, 1f - t / 4f); yield return null; } if (sr) Destroy(sr.gameObject);
        }

        /// <summary>The land is not the same after a storm: veins that were not there, scars, and a word about it.</summary>
        void Aftermath(EventDef d, Vector2 pp)
        {
            if (string.IsNullOrEmpty(d.after)) return; int made = 0, kind = Array.IndexOf(CraftDB.GatherKinds, d.leaves); if (kind < 0 && d.leaves != "") kind = Array.IndexOf(CraftDB.GatherKinds, "azufre");
            if (d.leaves != "" && DungeonAt(pp) == null) for (int i = 0; i < 4; i++)
                {
                    var at = DryNear(pp, 3f, 10f); if (at == null) continue; var f = PackFx.Frames("HellFx/ore_" + CraftDB.GatherKinds[kind]); if (f.Length == 0) f = PackFx.Frames("HellFx/ore_cristal_demonio"); if (f.Length == 0) break;
                    var sr = Sprite("StormOre", f[0], at.Value, 0, true); Box(sr, 1.2f, 0.45f); var g = sr.gameObject.AddComponent<Gatherable>(); g.kind = kind; g.ready = f[0]; g.picked = f.Length > 1 ? f[1] : null; g.promptHeight = 1.5f; LightGlow.Attach(sr.transform, new Vector2(0, 0.5f), 1.8f, C(1f, 0.8f, 0.5f), 0.5f, true); WoodsGame.Motes.Burst(at.Value, C(1f, 0.85f, 0.5f), 10, 2f); Destroy(sr.gameObject, 260f); made++;
                }
            GameManager.State.Set("hell_wx_" + d.e); UIRoot.Toast(made > 0 || d.leaves == "" ? d.after : "TERMINA: " + d.name, 3f); Quests.Refresh();
        }

        // ------------------------------------------------------------ drops, splashes, puddles, mist (pooled)
        class Bit { public Transform t; public SpriteRenderer sr; public Vector2 pos, to; public Drop kind; public int state; public float age, ph; }
        class Pond { public SpriteRenderer sr; public Drop kind; public Vector2 at; public float born, until, r, bite; }
        class Bank { public Transform t; public SpriteRenderer sr; public Vector2 pos; public float ph, size; }
        readonly List<Bit> _bits = new List<Bit>(); readonly List<Pond> _ponds = new List<Pond>(); readonly List<Bank> _banks = new List<Bank>(); readonly List<Vector2> _fires = new List<Vector2>(); float _due, _nextPlop; Vector4 _cover;
        static readonly int CoverId = Shader.PropertyToID("_HellCover"), SwellId = Shader.PropertyToID("_HellSwell"), HazeId = Shader.PropertyToID("_HellHaze"), WindId = Shader.PropertyToID("_HellWind");
        public static int DropsAlive { get { int n = 0; if (_root) foreach (var b in _root._bits) if (b.state != 0) n++; return n; } }
        public static int PondsAlive { get { int n = 0; if (_root) foreach (var b in _root._ponds) if (b.sr.enabled) n++; return n; } }
        public static Vector4 GroundCover => _root ? _root._cover : Vector4.zero;
        static string Art(Drop k) => k switch { Drop.Fire => "fuego", Drop.Magma => "magma", Drop.Ash => "ceniza", Drop.Acid => "acido", Drop.Blood => "sangre", Drop.Ice => "hielo", Drop.Crystal => "cristalito", Drop.Stone => "piedra", Drop.Ember => "brasa", Drop.Soul => "alma", _ => "chispa" };
        static float Speed(Drop k) => k switch { Drop.Fire => 12f, Drop.Magma => 9f, Drop.Ash => 1.9f, Drop.Acid => 16f, Drop.Blood => 14f, Drop.Ice => 8f, Drop.Crystal => 17f, Drop.Stone => 13f, Drop.Ember => 3.4f, Drop.Soul => 0.9f, _ => 6f };
        static bool Shines(Drop k) => k == Drop.Fire || k == Drop.Magma || k == Drop.Ember || k == Drop.Stone || k == Drop.Soul;
        static int MaxBits => Application.isMobilePlatform ? 80 : 170;

        void Rain(Vector2 pp, EventDef d)
        {
            var cam = Camera.main; if (cam == null) return; float h = cam.orthographicSize, w = h * cam.aspect; Vector2 c = cam.transform.position; bool falls = d != null && d.sky && d.drop != Drop.None && Power > 0.08f && DungeonAt(pp) == null;
            if (falls)
            {
                _due = Mathf.Min(6f, _due + d.rate * Power * Time.deltaTime * (d.drop == Drop.Ash ? 0.75f : 1f)); float sp = Speed(d.drop);
                while (_due >= 1f)
                {
                    _due -= 1f; Bit b = null; foreach (var x in _bits) if (x.state == 0) { b = x; break; }
                    if (b == null) { if (_bits.Count >= MaxBits) break; var go = new GameObject("drop"); go.transform.SetParent(transform, false); b = new Bit { t = go.transform, sr = go.AddComponent<SpriteRenderer>() }; _bits.Add(b); }
                    b.kind = d.drop; b.state = 1; b.age = 0; b.ph = Random.value * 6f; b.to = c + new Vector2(Random.Range(-w, w) * 1.1f, Random.Range(-h, h) * 1.05f); var roof = HellShelter.Roof(b.to); if (roof != null) b.to.y = Mathf.Max(b.to.y, roof.Top(b.to));
                    float up = Mathf.Min(c.y + h + 1f - b.to.y, 13f) + Random.value * 2f; b.pos = b.to + new Vector2(-d.wind * 0.5f * up / sp * Lean(b.kind), up); b.sr.enabled = true; b.sr.color = Color.white; b.sr.sortingOrder = Shines(b.kind) ? DayNightLighting.OverlayOrder + 1 : DayNightLighting.OverlayOrder - 2; b.t.localScale = Vector3.one * Random.Range(0.8f, 1.2f);
                }
            }
            foreach (var b in _bits)
            {
                if (b.state == 0) continue; b.age += Time.deltaTime; var f = PackFx.Frames("HellFx/" + (b.state == 1 ? "gota_" : "salpica_") + Art(b.kind));
                if (f.Length == 0) { b.state = 0; b.sr.enabled = false; continue; }
                if (b.state == 1)
                {
                    Vector2 v = b.to - b.pos; float step = Speed(b.kind) * Time.deltaTime; b.sr.sprite = f[(int)(b.age * 10f + b.ph) % f.Length];
                    if (b.kind == Drop.Ash || b.kind == Drop.Ember || b.kind == Drop.Soul) { Vector2 sway = new Vector2(Mathf.Sin(b.age * 1.7f + b.ph) * 0.9f + (d != null ? d.wind * 0.6f : 0f), Mathf.Cos(b.age * 1.1f + b.ph) * 0.3f); b.pos += (Vector2.down * Speed(b.kind) + sway) * Time.deltaTime; b.t.rotation = Quaternion.identity; if (b.kind == Drop.Soul) b.sr.color = new Color(1f, 1f, 1f, 0.45f + 0.3f * Mathf.Sin(b.age * 2f)); if (b.pos.y <= b.to.y || b.age > 14f || b.pos.x < c.x - w * 1.4f) Land(b); }
                    else { b.t.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg + 90f); if (v.magnitude <= step) Land(b); else b.pos += v.normalized * step; }
                    b.t.position = b.pos;
                }
                else { int i = (int)(b.age * 14f); if (i >= f.Length) { b.state = 0; b.sr.enabled = false; } else b.sr.sprite = f[i]; }
            }
        }
        static float Lean(Drop k) => k == Drop.Ash || k == Drop.Ember || k == Drop.Soul ? 1f : 0.8f;
        void Land(Bit b)
        {
            var roof = HellShelter.Roof(b.to); bool lava = roof == null && InLava(b.to); b.state = 2; b.age = 0; b.pos = b.to; b.t.position = b.to; b.t.rotation = Quaternion.identity; b.sr.color = Color.white; b.sr.sortingOrder = roof != null ? DayNightLighting.OverlayOrder - 1 : Shines(b.kind) ? 5 : -20;
            if (Time.time > _nextPlop) { _nextPlop = Time.time + 0.16f; string s = roof != null ? "hell_roof" : b.kind == Drop.Magma ? "hell_plop" : b.kind == Drop.Fire ? "hell_sizzle" : b.kind == Drop.Crystal ? "ice" : null; if (s != null) Sfx.PlayAt(s, b.to, roof != null ? 0.45f : 0.28f); }
            if (roof != null) return; if (lava) { if (b.kind != Drop.Ash && Random.value < 0.3f) PackFx.Play("HellFx/steam", b.to, Color.white, 0.7f, 8f, 6); return; }
            float r = Random.value; if (Rock(b.to)) return;
            if (b.kind == Drop.Magma && r < 0.5f) Pool(b.to, Drop.Magma, 11f, 0.75f); else if (b.kind == Drop.Fire && r < 0.12f) Pool(b.to, Drop.Fire, 6f, 0.6f); else if (b.kind == Drop.Acid && r < 0.06f) Pool(b.to, Drop.Acid, 16f, 0.8f); else if (b.kind == Drop.Blood && r < 0.05f) Pool(b.to, Drop.Blood, 24f, 0.8f); else if (b.kind == Drop.Ash && r < 0.05f) Pool(b.to, Drop.Ash, 30f, 0.9f); else if (b.kind == Drop.Ice && r < 0.05f) Pool(b.to, Drop.Ice, 18f, 0.9f);
        }

        /// <summary>A puddle: fire that burns out, magma that cools into a crust, acid that bubbles, drifts of ash, ice, blood, a charged floor (None).</summary>
        void Pool(Vector2 at, Drop kind, float seconds, float r)
        {
            if (!Dry(at) || HellShelter.Over(at) != null) return; Pond q = null; foreach (var x in _ponds) { if (x.sr.enabled) { if ((x.at - at).sqrMagnitude < 0.8f) return; } else q ??= x; }
            if (q == null) { if (_ponds.Count >= 44) return; q = new Pond { sr = Sprite("Pond", null, at, -92) }; _ponds.Add(q); }
            q.kind = kind; q.at = at; q.born = Time.time; q.until = Time.time + seconds; q.r = r; q.sr.transform.position = at; q.sr.enabled = true; q.sr.color = Color.white; q.sr.flipX = Random.value < 0.5f; q.sr.sortingOrder = kind == Drop.Fire ? 0 : -92; if (kind == Drop.Fire) q.sr.spriteSortPoint = SpriteSortPoint.Pivot;
        }
        void Puddles(PlayerController p, Vector2 pp)
        {
            _fires.Clear(); float drag = 1f;
            foreach (var q in _ponds)
            {
                if (!q.sr.enabled) continue; float left = q.until - Time.time, age = Time.time - q.born; if (left <= 0f) { q.sr.enabled = false; continue; }
                var f = PackFx.Frames("HellFx/charco_" + Art(q.kind)); if (f.Length == 0) { q.sr.enabled = false; continue; }
                // frames: 0 forming, 1..n-3 alive, the last two: going out
                int live = Mathf.Max(1, f.Length - 3), i = age < 0.18f ? 0 : left < 1.4f ? f.Length - 1 : left < 3.2f ? f.Length - 2 : 1 + (int)(age * 7f) % live; q.sr.sprite = f[Mathf.Clamp(i, 0, f.Length - 1)]; q.sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(left / 0.8f)); bool hot = left > 3.2f || q.kind == Drop.Acid;
                if (q.kind == Drop.Fire && hot) _fires.Add(q.at); if (q.kind == Drop.Magma && left < 3.2f && Random.value < Time.deltaTime * 3f) PackFx.Play("HellFx/steam", q.at, Color.white, 0.6f, 8f, 4);
                Vector2 d = pp - q.at; d.y *= 1.5f; if (d.sqrMagnitude > q.r * q.r) continue; if (q.kind == Drop.Ash) drag = Mathf.Min(drag, 0.72f); if (q.kind == Drop.Ice) drag = Mathf.Min(drag, 0.8f);
                if (!hot || Time.time < q.bite || p.health.Invulnerable) continue; q.bite = Time.time + 1f; float k = 1f - HellGear.Resist("floor");
                if (q.kind == Drop.Fire || q.kind == Drop.Magma) { if (Random.value < k + 0.15f) Hurt(p.health, Pain(1), 1.2f); } else if (q.kind == Drop.Acid) StatusFx.Apply(p.health, "corrosion", 3f * k + 0.5f); else if (q.kind == Drop.None) { StatusFx.Apply(p.health, "electrocutado", 2f * k + 0.3f); }
            }
            if (Raging && Current != null && Now == Event.AshStorm && !Sheltered) drag = Mathf.Min(drag, 0.85f); _drag = Mathf.MoveTowards(_drag, drag, Time.deltaTime * 2f);
        }

        void Mist(EventDef d)
        {
            var cam = Camera.main; var f = PackFx.Frames("HellFx/niebla"); if (cam == null || f.Length == 0) return; float want = d != null && d.sky ? d.mist * Mathf.Clamp01(Power * 1.15f) : 0f; if (Sheltered || HellHouse.Inside) want *= 0.75f; float h = cam.orthographicSize + 3f, w = h * cam.aspect + 3f; Vector2 c = cam.transform.position;
            if (want > 0.01f && _banks.Count == 0) for (int i = 0; i < 16; i++) { var go = new GameObject("mist"); go.transform.SetParent(transform, false); var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = f[i % f.Length]; sr.sortingOrder = DayNightLighting.OverlayOrder - 1; _banks.Add(new Bank { t = go.transform, sr = sr, pos = c + new Vector2(Random.Range(-w, w), Random.Range(-h, h)), ph = Random.value * 9f, size = Random.Range(1.5f, 2.6f) }); }
            for (int i = 0; i < _banks.Count; i++)
            {
                var b = _banks[i]; Color col = d != null && d.sky ? d.mistCol : (Color)b.sr.color; col.a = Mathf.MoveTowards(b.sr.color.a, want * (0.5f + 0.35f * Mathf.Sin(Time.time * 0.4f + b.ph)), Time.deltaTime * 0.25f); if (b.sr.color.a > 0.01f && d != null) col = Color.Lerp(new Color(b.sr.color.r, b.sr.color.g, b.sr.color.b, col.a), col, Time.deltaTime * 2f); b.sr.color = col; b.sr.enabled = col.a > 0.01f; if (!b.sr.enabled) continue;
                b.pos += new Vector2((d != null ? d.wind : -0.4f) * (0.35f + 0.1f * (i % 4)) - 0.15f, Mathf.Sin(Time.time * 0.3f + b.ph) * 0.18f) * Time.deltaTime; if (b.pos.x < c.x - w) b.pos.x += 2 * w; else if (b.pos.x > c.x + w) b.pos.x -= 2 * w; if (b.pos.y < c.y - h) b.pos.y += 2 * h; else if (b.pos.y > c.y + h) b.pos.y -= 2 * h;
                b.t.position = b.pos; b.t.localScale = Vector3.one * (b.size * (1f + 0.06f * Mathf.Sin(Time.time * 0.5f + b.ph)));
            }
        }

        /// <summary>What lies on the ground and the roofs (Woods/HellGround): x ash, y frost, z blood, w glow of the cracks. It gathers with the weather and goes away on its own.</summary>
        void Cover()
        {
            float up = Time.deltaTime * 0.028f * Power, dn = Time.deltaTime * 0.008f; var d = Current; string k = d != null ? d.hurt : "";
            _cover.x = Mathf.Clamp01(_cover.x + (k == "ash" ? up : Now == Event.Eruption ? up * 0.5f : Now == Event.AcidRain || Now == Event.BloodRain ? -up : -dn)); _cover.y = Mathf.Clamp01(_cover.y + (k == "ice" ? up * 1.4f : -dn * (Ambient > 50f ? 8f : 2.5f))); _cover.z = Mathf.Clamp01(_cover.z + (k == "blood" ? up : -dn * 1.6f));
            _cover.w = Mathf.MoveTowards(_cover.w, Mathf.Clamp01(Volcano * 0.7f + (Now == Event.HeatWave || Now == Event.Cracks ? 0.5f * Power : 0f)), Time.deltaTime * 0.2f);
            Shader.SetGlobalVector(CoverId, _cover); Shader.SetGlobalFloat(SwellId, Mathf.Clamp01(0.25f + Volcano * 0.35f + (Now == Event.LavaTide || Now == Event.FireStorm ? Power * 0.6f : 0f))); Shader.SetGlobalFloat(HazeId, Mathf.Clamp01((Ambient - 46f) / 60f) * (Sheltered ? 0.5f : 1f)); Shader.SetGlobalFloat(WindId, d != null ? d.wind * Power : 0f);
        }

        /// <summary>The voice of the weather (AmbienceDirector mixes the layer named by the event).</summary>
        public static string WindLoop { get; private set; } public static float LoopVolume { get; private set; }
        void Voice(EventDef d) { if (d != null && d.sky) WindLoop = d.loop; LoopVolume = Power * (Sheltered ? 0.55f : 1f); }
        public static bool OnRoof => Sheltered && Current != null && Current.sky && Current.drop != Drop.None && Current.drop != Drop.Soul && Power > 0.3f;

        // ------------------------------------------------------------ something lives in the lava
        void Serpent(Vector2 pp)
        {
            if (Time.time < _nextSerpent) return; _nextSerpent = Time.time + Random.Range(11f, 22f) * (Raging && (Now == Event.LavaTide || Now == Event.Eruption) ? 0.35f : 1f); var l = new List<Vector2>(); foreach (var s in _lavaShore) { float q = (s - pp).sqrMagnitude; if (q > 14f && q < 90f) l.Add(s); } if (l.Count == 0) return;
            Vector2 at = l[Random.Range(0, l.Count)]; for (int i = 0; i < 8 && !InLava(at); i++) at = l[Random.Range(0, l.Count)] + Random.insideUnitCircle; if (!InLava(at)) return; var g = PackFx.Play("HellFx/serpiente", at, Color.white, 1f, 9f, 3); if (g) { g.GetComponent<SpriteRenderer>().flipX = Random.value < 0.5f; Sfx.PlayAt("hell_plop", at, 0.6f); WoodsGame.Motes.Burst(at, C(1f, 0.6f, 0.2f), 14, 3f); }
            if (Raging && Now == Event.LavaTide && !Sheltered) Falls(pp + Random.insideUnitCircle * 2f, 1.1f, 2, null, 0.8f);
        }
    }

    /// <summary>A creature that goes to ground until the weather passes.</summary>
    public class HellHide : MonoBehaviour
    {
        EnemyController _e; Vector2? _to; float _t; bool _under; SpriteRenderer[] _sr; Collider2D[] _c;
        public bool Under => _under;
        public void Go(Vector2? to) { _to = to; }
        void Start() { _e = GetComponent<EnemyController>(); _sr = GetComponentsInChildren<SpriteRenderer>(); _c = GetComponentsInChildren<Collider2D>(); }
        void Update()
        {
            if (GameManager.Paused || _e == null) return; if (_e.health.IsDead) { Show(true); Destroy(this); return; } _t += Time.deltaTime;
            if (!_under) { if (_to is Vector2 q && _t < 1.8f && Vector2.Distance(q, transform.position) > 0.8f) { var d = (q - (Vector2)transform.position).normalized; if (!HellDimension.InLava((Vector2)transform.position + d * 0.6f)) { _e.Glide(d * _e.chaseSpeed); _e.Face(d); } return; } _under = true; Motes.Burst(transform.position, new Color(0.5f, 0.35f, 0.35f), 12, 2f); Show(false); }
            _e.Freeze(0.3f); if (HellDimension.Harsh && _t < 90f) return; Show(true); Motes.Burst(transform.position, new Color(0.5f, 0.35f, 0.35f), 12, 2f); Destroy(this);
        }
        void Show(bool on) { if (_sr != null) foreach (var s in _sr) if (s) s.enabled = on; if (_c != null) foreach (var c in _c) if (c) c.enabled = on; if (_e) _e.health.SetInvulnerable(!on); }
        void OnDisable() { if (_under) { _under = false; Show(true); } }
    }

    /// <summary>A whirlwind of ash that crosses the land: it drags whoever it touches and throws him.</summary>
    public class HellTwister : MonoBehaviour
    {
        Vector2 _v; float _t, _bite;
        public static HellTwister Spawn(Transform root, Vector2 at, Vector2 v) { var g = PackFx.Play("HellFx/torbellino", at, Color.white, 1.3f, 12f, 8); if (g == null) return null; g.transform.SetParent(root, true); var an = g.GetComponent<SpriteAnim>(); an.loop = true; an.destroyAtEnd = false; var w = g.AddComponent<HellTwister>(); w._v = v; return w; }
        void Update()
        {
            if (GameManager.Paused) return; _t += Time.deltaTime; transform.position += (Vector3)(new Vector2(_v.x, _v.y + Mathf.Sin(_t * 1.3f) * 1.1f) * Time.deltaTime); if (_t > 13f) { Destroy(gameObject); return; }
            if (Random.value < 0.4f) Motes.One((Vector2)transform.position + Random.insideUnitCircle * 1.6f, Random.insideUnitCircle * 3f + Vector2.up, new Color(0.62f, 0.55f, 0.55f, 0.9f), 0.8f, 0.14f, false);
            var p = PlayerController.Current; if (p == null || HellDimension.Sheltered) return; Vector2 d = (Vector2)transform.position - (Vector2)p.transform.position; var rb = p.GetComponent<Rigidbody2D>(); if (rb && d.magnitude < 3.4f) rb.position += (d.normalized * 1.3f + new Vector2(-d.y, d.x).normalized * 1.6f) * Time.deltaTime;
            if (d.magnitude < 1.1f && Time.time > _bite && !p.health.Invulnerable) { _bite = Time.time + 1.6f; p.health.Damage(new DamageInfo { amount = 2 + GameManager.State.level / 14, source = Team.Enemy, direction = -d.normalized, knockback = 10f, heavy = true, ranged = true }); StatusFx.Apply(p.health, "asfixia", 2f); }
        }
    }
}
