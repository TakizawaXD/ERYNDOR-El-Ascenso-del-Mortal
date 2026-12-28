using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Who wants what (2026-12-25): the kingdoms, the guilds, the faith and those who live off the others. Each has a
    /// strength that grows and falls, a goal that follows from it, friends, enemies and an opinion of the hero.</summary>
    public static class Factions
    {
        public class Def { public string id, name, about, goal, strong; public bool raider; public string regions, foes = "", friends = ""; public string[] troop = new string[0]; public Color32 col; }

        public static readonly Def[] All =
        {
            new Def { id = "corona", name = "La Corona de Valtherion", about = "El rey Aldric, su guardia y las tierras del Valle.", goal = "Mantener abiertos los caminos del Valle", strong = "Limpiar los caminos de orcos y cultistas", foes = "orcos culto bandidos", friends = "norte orden", col = new Color32(70, 110, 210, 255) },
            new Def { id = "norte", name = "El Reino de Valgrimm", about = "La reina Ingrid y los clanes del hielo.", goal = "Llenar los almacenes antes del invierno", strong = "Empujar a los orcos fuera de las nieves", foes = "orcos bandidos", friends = "corona", col = new Color32(150, 200, 235, 255) },
            new Def { id = "liga", name = "La Liga del Sur", about = "Aurora, Mirasol, Ytzalá, Brotaluz y Puerto Coral, unidas por el comercio.", goal = "Que el grano de Mirasol llegue a todos", strong = "Echar a los corsarios de la costa", foes = "corsarios culto bandidos", friends = "gremio", col = new Color32(235, 180, 70, 255) },
            new Def { id = "gremio", name = "El Gremio de Mercaderes", about = "Caravanas, almacenes y deudas. Su bandera ondea en Puerto de las Ruinas y Rocaroja.", goal = "Proteger las caravanas", strong = "Abrir una ruta nueva hacia el norte", foes = "bandidos corsarios", friends = "liga corona", col = new Color32(90, 180, 120, 255) },
            new Def { id = "aventureros", name = "El Gremio de Aventureros", about = "Gente con espada, sin tierra y con un tablón lleno de encargos.", goal = "Encontrar a los suyos y cobrar", strong = "Explorar las ruinas que nadie pisa", foes = "culto", friends = "corona liga norte", col = new Color32(200, 120, 70, 255) },
            new Def { id = "orden", name = "La Orden del Alba", about = "Sacerdotes y curanderos. Curan sin preguntar de qué bando eres.", goal = "Curar a los enfermos de los pueblos", strong = "Purificar los altares olvidados", foes = "culto", friends = "corona liga", col = new Color32(250, 235, 170, 255) },
            new Def { id = "orcos", name = "Los clanes orcos", about = "Clanes que se odian entre ellos casi tanto como a los demás.", goal = "Saquear lo que puedan cargar", strong = "Unir los clanes y tomar un pueblo", raider = true, regions = "abfiPR*0e56T", foes = "corona norte", friends = "", troop = new[] { "Orc", "GoblinAxe", "GoblinRider" }, col = new Color32(110, 160, 70, 255) },
            new Def { id = "corsarios", name = "Los corsarios", about = "Barcos sin bandera que viven de los puertos.", goal = "Asaltar las rutas de la costa", strong = "Bloquear los puertos", raider = true, regions = "jS<+^c", foes = "liga gremio", friends = "bandidos", troop = new[] { "OrcCorsair", "GoblinViking", "GoblinViking" }, col = new Color32(170, 60, 70, 255) },
            new Def { id = "culto", name = "El Culto Carmesí", about = "Rezan a la sangre en sitios donde ya no crece nada.", goal = "Reunir ofrendas", strong = "Abrir el camino a lo que duerme", raider = true, regions = "dVhM$!7@&%", foes = "orden corona liga", friends = "", troop = new[] { "ScytheCultist", "BloodMonster", "Skeleton" }, col = new Color32(160, 20, 50, 255) },
            new Def { id = "bandidos", name = "Los bandidos del camino", about = "Desertores, deudores y goblins con cuchillo. Todos tuvieron un oficio.", goal = "Vivir de los viajeros", strong = "Cobrar peaje en todos los cruces", raider = true, regions = "", foes = "corona liga gremio", friends = "corsarios", troop = new[] { "GoblinAxe", "DarkSpearman", "GoblinAxe" }, col = new Color32(150, 130, 110, 255) },
        };

        public static Def Get(string id) => All.FirstOrDefault(f => f.id == id) ?? All[All.Length - 1];
        public static string Name(string id) => Get(id).name;

        public static void Found(WorldLife l) { foreach (var d in All) if (!l.factions.Exists(f => f.id == d.id)) l.factions.Add(new FactionState { id = d.id, power = d.raider ? 40 : 60, goal = d.goal }); }

        public static FactionState Of(string id)
        {
            var l = WorldSim.Life; if (l != null) foreach (var f in l.factions) if (f.id == id) return f;
            return new FactionState { id = id };
        }
        public static float Standing(string id) => Of(id).standing;
        public static void Please(string id, float n) { var f = Of(id); f.standing = Mathf.Clamp(f.standing + n, -100, 100); }
        public static void Grow(string id, float n) { var f = Of(id); f.power = Mathf.Clamp(f.power + n, 5, 100); }
        public static string StandingWord(float s) => s >= 60 ? "Leyenda" : s >= 30 ? "Amigo" : s >= 10 ? "Conocido" : s > -10 ? "Indiferente" : s > -40 ? "Mal visto" : "Enemigo";
        public static string AllyOf(string id) { var f = Of(id); return f.allyUntil > WorldSim.Life.hour ? f.ally : ""; }

        /// <summary>Two factions: enemy, friend (by nature or by treaty) or nothing.</summary>
        public static string Between(string a, string b)
        {
            if (AllyOf(a) == b || AllyOf(b) == a) return "aliados";
            if (Get(a).foes.Split(' ').Contains(b) || Get(b).foes.Split(' ').Contains(a)) return "en guerra";
            return Get(a).friends.Split(' ').Contains(b) || Get(b).friends.Split(' ').Contains(a) ? "amigos" : "neutrales";
        }

        /// <summary>Who raids at this place.</summary>
        public static string RaiderOf(Vector2 at)
        {
            var wi = WorldInfo.Current; char r = wi != null ? wi.RegionAt(at) : 'a';
            foreach (var d in All) if (d.raider && d.regions.IndexOf(r) >= 0 && r != '\0') return Of(d.id).power > 14 ? d.id : "bandidos";
            return "bandidos";
        }

        /// <summary>0..1 how dangerous a journey is right now.</summary>
        public static float Threat(string from, string to)
        {
            float p = Of(RaiderOf(Roads.PointOf(from, to, 0.5f))).power; var a = WorldSim.StateOf(from); var b = WorldSim.StateOf(to);
            return Mathf.Clamp01(p / 100f + (60f - (a.safety + b.safety) * 0.5f) / 200f);
        }

        /// <summary>Every dawn: they grow or tire, change their mind, make treaties and choose whom to march on.</summary>
        public static void Day(WorldLife l, System.Func<float> dice)
        {
            foreach (var d in All)
            {
                var f = Of(d.id);
                float rest = d.raider ? 42 : 60; f.power = Mathf.Clamp(Mathf.MoveTowards(f.power, rest, 2f) + (dice() - 0.45f) * 7f, 5, 100);
                f.standing = Mathf.MoveTowards(f.standing, 0, 0.3f);
                f.goal = f.power < 25 ? "Lamerse las heridas y esperar" : f.power > 68 ? d.strong : d.goal;
                if (f.allyUntil > 0 && f.allyUntil <= l.hour) { WorldSim.Tell("", "pacto", $"Termina el pacto entre {d.name} y {Name(f.ally)}."); f.ally = ""; f.allyUntil = 0; }
            }
            // a raider that grew too strong brings its enemies together
            foreach (var d in All)
            {
                if (!d.raider || Of(d.id).power < 66) continue;
                var foes = d.foes.Split(' ').Where(x => x.Length > 0 && AllyOf(x) == "").ToArray();
                if (foes.Length < 2 || dice() > 0.5f) continue;
                Pact(l, foes[0], foes[1], 72); WorldSim.Tell("", "pacto", $"{Name(foes[0])} y {Name(foes[1])} firman una alianza contra {Name(d.id).ToLowerInvariant()}.");
            }
            // and one of them may set camp near somebody
            var war = All.Where(d => d.raider).OrderByDescending(d => Of(d.id).power + dice() * 30f).First();
            if (dice() < 0.25f + Of(war.id).power / 220f)
            {
                var targets = WorldSim.Towns.Where(t => war.regions.IndexOf(t.region) >= 0 || war.id == "bandidos").ToArray();
                if (targets.Length > 0) { var t = targets[Mathf.Min(targets.Length - 1, (int)(dice() * targets.Length))]; if (t.State.state == "") WorldSim.Camp(l, t, Roads.Around(t, 40f, 75f, dice), war.id); }
            }
            // quarrels over tariffs between those who trade
            if (dice() < 0.12f)
            {
                var a = WorldSim.Towns[(int)(dice() * 9.99f)]; var b = WorldSim.Get(a.road[0]);
                a.State.wealth -= 4; b.State.wealth -= 4; WorldSim.Tell(a.id, "disputa", $"Disputa por los aranceles entre {a.name} y {b.name}. Los mercaderes de ambos pierden.");
            }
        }

        static void Pact(WorldLife l, string a, string b, float hours)
        { var x = Of(a); var y = Of(b); x.ally = b; y.ally = a; x.allyUntil = y.allyUntil = l.hour + hours; }
    }

    /// <summary>The feasts of the year (2026-12-25). A year is eight days, two of each season; every town keeps its own.</summary>
    public static class Festivals
    {
        public class Fest { public string name, town, kind, line; public Season season; public int day; }      // day 0 or 1 of the season

        public static readonly Fest[] All =
        {
            new Fest { name = "Fiesta de la Siembra", town = "valle", kind = "cosecha", season = Season.Spring, day = 0, line = "Se bendicen las semillas y se baila hasta la noche." },
            new Fest { name = "Rito del Árbol Madre", town = "ytzala", kind = "rito", season = Season.Spring, day = 1, line = "La selva guarda silencio. Después, los tambores." },
            new Fest { name = "Feria de las Mareas", town = "coral", kind = "pesca", season = Season.Summer, day = 0, line = "Quien traiga el mejor pez se lleva la bolsa." },
            new Fest { name = "Gran Torneo del Rey", town = "ciudadela", kind = "torneo", season = Season.Summer, day = 1, line = "Tres asaltos, un campeón y el rey mirando." },
            new Fest { name = "Mercado de Ultramar", town = "puerto", kind = "feria", season = Season.Summer, day = 1, line = "Todo lo que cabe en un barco, a mejor precio." },
            new Fest { name = "Fiesta de la Cosecha", town = "mirasol", kind = "cosecha", season = Season.Autumn, day = 0, line = "Pan nuevo, sidra y calabazas más grandes que un niño." },
            new Fest { name = "Mercado de las Luces", town = "brotaluz", kind = "noche", season = Season.Autumn, day = 1, line = "Solo abre de noche, cuando brillan las setas." },
            new Fest { name = "Día del Pico y la Pala", town = "rocaroja", kind = "feria", season = Season.Autumn, day = 1, line = "Los mineros venden lo que no declararon." },
            new Fest { name = "Vigilia del Alba", town = "aurora", kind = "rito", season = Season.Winter, day = 0, line = "Mil velas para que vuelva el sol." },
            new Fest { name = "Fuego de Invierno", town = "valgrimm", kind = "torneo", season = Season.Winter, day = 1, line = "Hidromiel, hogueras y pelea limpia. Casi." },
        };

        static int DayOfSeason(int day) => (Mathf.Max(1, day) - 1) % Seasons.DaysEach;
        public static Fest On(string town, int day) { var s = RegionSky.SeasonOf(day); int k = DayOfSeason(day); foreach (var f in All) if (f.town == town && f.season == s && f.day == k) return f; return null; }
        /// <summary>The feast going on in a town right now (night ones start at dusk).</summary>
        public static Fest Now(string town)
        {
            var g = GameManager.State; if (g == null) return null; var f = On(town, g.day); int h = DayNight.Hour;
            return f != null && WorldSim.StateOf(town).state != "asedio" && (f.kind == "noche" ? h >= 18 : h >= 9 && h < 23) ? f : null;
        }
        public static IEnumerable<(int day, Fest f)> Next(int from, int days) { for (int d = from; d < from + days; d++) foreach (var f in All) if (On(f.town, d) == f) yield return (d, f); }

        public static void Day(WorldLife l, int day)
        {
            foreach (var f in All)
            {
                if (On(f.town, day) != f) continue; var s = WorldSim.StateOf(f.town);
                if (s.state == "asedio" || s.state == "luto") { WorldSim.Tell(f.town, "luto", $"{WorldSim.NameOf(f.town)} suspende la {f.name}. No está el tiempo para bailes."); continue; }
                s.state = "fiesta"; s.stateUntil = l.hour + 18; WorldSim.Tell(f.town, "fiesta", $"Hoy es la {f.name} en {WorldSim.NameOf(f.town)}. {f.line}");
            }
        }
    }
}
