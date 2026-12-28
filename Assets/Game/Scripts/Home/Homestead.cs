using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The numbers of the homestead (v2.0): woods, crops, fish and trades.</summary>
    public static class Homestead
    {
        // ------------------------------------------------------------ woods
        public static readonly (string id, string name)[] Woods =
            { ("roble", "roble"), ("pino", "pino"), ("cerezo", "cerezo"), ("palma", "palma"), ("oscura", "madera oscura") };

        /// <summary>The wood a tree gives, from what it looks like.</summary>
        public static string WoodOf(string sprite)
        {
            sprite = (sprite ?? "").ToLowerInvariant();
            bool Has(params string[] w) { foreach (var x in w) if (sprite.Contains(x)) return true; return false; }
            if (Has("pine", "pino", "fir", "snow", "nieve")) return "madera_pino";
            if (Has("palm", "jungle", "selva", "mangrove", "baobab")) return "madera_palma";
            if (Has("autumn", "otono", "cherry", "cerezo", "maple")) return "madera_cerezo";
            if (Has("corrupt", "dead", "muerto", "petri", "burnt", "swamp", "haunt")) return "madera_oscura";
            return "madera_roble";
        }

        // ------------------------------------------------------------ crops
        public class Crop { public string id, name; public float minutes; public int yield; public Season best; }
        public static readonly Crop[] Crops =
        {
            new Crop { id = "trigo", name = "Trigo", minutes = 600, yield = 3, best = Season.Summer },
            new Crop { id = "zanahoria", name = "Zanahoria", minutes = 420, yield = 3, best = Season.Spring },
            new Crop { id = "tomate", name = "Tomate", minutes = 540, yield = 4, best = Season.Summer },
            new Crop { id = "maiz", name = "Maíz", minutes = 720, yield = 4, best = Season.Summer },
            new Crop { id = "calabaza", name = "Calabaza", minutes = 840, yield = 2, best = Season.Autumn },
        };
        public static Crop CropOf(string id) { foreach (var c in Crops) if (c.id == id) return c; return null; }

        /// <summary>The world clock in game minutes since the first day.</summary>
        public static float Now => GameManager.State == null ? 0 : GameManager.State.day * 1440f + GameManager.State.clock;

        /// <summary>0..3 (3 = ripe). In its season a crop ripens faster; in winter, half as fast.</summary>
        public static int Stage(BuiltThing b)
        {
            var c = CropOf(b.data); if (c == null) return -1;
            float k = Seasons.Current == c.best ? 1.4f : Seasons.Current == Season.Winter ? 0.5f : 1f;
            k *= WorldEvents.CropMul * (1f - 0.12f * Mathf.Clamp(b.tired, 0, 3));
            return Mathf.Clamp(Mathf.FloorToInt((Now - b.t) * k / c.minutes * 3f), 0, 3);
        }

        // ------------------------------------------------------------ care (2026-12-25): water, rotation and pests
        static int Today => GameManager.State == null ? 0 : GameManager.State.day;
        public static bool Watered(BuiltThing b) => b.watered == Today + 1;
        /// <summary>Once a day, by hand or by the rain: the crop gets a push of an eighth of its time.</summary>
        public static bool Water(BuiltThing b) { var c = CropOf(b.data); if (c == null || Watered(b)) return false; b.watered = Today + 1; b.t -= c.minutes * 0.125f; return true; }
        /// <summary>What rain and bugs do to a plot; the same dice all day long. Looked at every two seconds.</summary>
        public static void Tend(BuiltThing b)
        {
            if (CropOf(b.data) == null) return; var ws = WeatherSystem.Current; if (ws != null && ws.Raining && ws.Kind == WeatherSystem.Precip.Rain) Water(b);
            if (b.looked == Today + 1) return; b.looked = Today + 1; int h = (Mathf.RoundToInt(b.x * 2) * 73856093 ^ Mathf.RoundToInt(b.y * 2) * 19349663 ^ Today * 83492791) & 0x7fffffff;
            if (h % 100 < (Seasons.Current == Season.Summer ? 18 : Seasons.Current == Season.Winter ? 0 : 10)) b.pest = true;
        }
        /// <summary>What a ripe plot gives: bugs eat half, tired soil gives less.</summary>
        public static int Yield(BuiltThing b) { var c = CropOf(b.data); return c == null ? 0 : Mathf.Max(1, Mathf.RoundToInt(c.yield * (b.pest ? 0.5f : 1f) * (1f - 0.15f * Mathf.Clamp(b.tired, 0, 3)))); }
        /// <summary>After sowing: the same crop again tires the soil, another one lets it rest.</summary>
        public static void Sown(BuiltThing b, string crop) { b.tired = string.IsNullOrEmpty(b.last) ? 0 : Mathf.Clamp(b.tired + (b.last == crop ? 1 : -2), 0, 3); b.last = crop; b.pest = false; b.watered = 0; b.looked = Today + 1; }

        // ------------------------------------------------------------ fish
        public static string FishFor(char region, bool night, System.Random rng)
        {
            int r = rng.Next(100);
            if (r < 4) return "pez_dorado";
            if (Survival.ColdRegion(region)) return r < 65 ? "pez_hielo" : "salmon";
            if (region == 'g' || region == '&') return r < 60 ? "pez_magma" : "anguila";
            if (night || region == 'd') return r < 55 ? "anguila" : "trucha";
            return r < 62 ? "trucha" : "salmon";
        }
        public static readonly string[] Fish = { "trucha", "salmon", "anguila", "pez_hielo", "pez_magma", "pez_dorado" };

        // ------------------------------------------------------------ food
        static readonly Dictionary<string, (int food, int heal)> Foods = new Dictionary<string, (int, int)>
        {
            ["carne_asada"] = (35, 2), ["racion"] = (50, 3), ["bayas"] = (6, 1), ["manzana"] = (10, 1), ["zanahoria"] = (9, 1), ["tomate"] = (8, 1),
            ["maiz"] = (10, 1), ["huevo"] = (12, 1), ["leche"] = (14, 2), ["pan"] = (32, 3), ["ensalada"] = (28, 6), ["sopa_calabaza"] = (48, 8), ["tarta_manzana"] = (45, 9),
            ["pescado_asado"] = (34, 5), ["estofado_pescado"] = (60, 12),
        };
        public static bool IsFood(string id) => id != null && Foods.ContainsKey(id);
        public static int FoodValue(string id) => Foods.TryGetValue(id, out var f) ? f.food : 0;
        public static int HealValue(string id) => Foods.TryGetValue(id, out var f) ? f.heal : 0;
    }
}
