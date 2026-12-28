using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WoodsGame
{
    /// <summary>The people with a name, beyond their timetable (2026-12-25): they take shelter from a storm or a raid, go to the feasts,
    /// have ties with each other, a mood with its reasons, a memory of what you did for their town, and lives that change.</summary>
    public class FolkLife : MonoBehaviour
    {
        // ------------------------------------------------------------ ties
        class Tie { public string a, b, about, ask, reply; }
        static Tie T(string a, string b, string about, string ask, string reply) => new Tie { a = a, b = b, about = about, ask = ask, reply = reply };
        static readonly Tie[] Ties =
        {
            T("martin", "lucia", "es de la familia", "¿Has comido algo hoy?", "Lo que tú me dejaste, como siempre."),
            T("nico", "ramiro", "me cae bien", "¿Me enseñas la guardia alta?", "Cuando puedas con la espada, chico."),
            T("nico", "bruna", "me cae bien", "¿Puedo tocar el martillo?", "Tocarlo sí. Levantarlo, ya veremos."),
            T("tomas", "elvira", "me hace compañía", "Te guardé un saco del bueno.", "Y yo a ti la tisana para la espalda."),
            T("ramiro", "martin", "me cae bien", "¿Has visto huellas en el norte?", "De orco. Tres, quizá cuatro."),
            T("bruna", "lucia", "me hace compañía", "¿Cuánto por ese aceite?", "Para ti, lo mismo que ayer."),
            T("aurelio", "galen", "me saca de quicio", "Sir Galen, su puesto está allí.", "¡Vigilo desde un ángulo inesperado, capitán!"),
            T("ilmaro", "clara", "me hace compañía", "¿Ha visto mis gafas, hermana?", "Las lleva puestas, Ilmaro."),
            T("ines", "tordo", "me saca de quicio", "Ese martillo se oye desde palacio.", "Es para que sepan que trabajo, señora."),
            T("aurelio", "clara", "me cae bien", "Rece por los de la guardia de noche.", "Lo hago por todos. También por usted."),
            T("pip", "rocio", "me cae bien", "¿Hoy sí zarpamos, capitana?", "Hoy aprendes nudos. Mañana, ya veremos."),
            T("marta", "bartolo", "me hace compañía", "¿Otra vez con el pez que hablaba?", "¡Y cada año habla peor de mí!"),
            T("hassan", "marta", "me hace compañía", "Traigo canela, amiga mía.", "Pues hoy hay arroz con leche."),
            T("bjorn", "sigrid", "me cae bien", "Una jarra. Caliente.", "Aquí todo está caliente menos tú."),
            T("halvar", "ingrid", "me honra servirla", "La muralla aguanta, majestad.", "Porque aguantas tú, Halvar. Descansa."),
            T("halvar", "bjorn", "me cae bien", "Necesito diez puntas de lanza.", "Tendrás doce. Hace frío para contar."),
        };

        // ------------------------------------------------------------ lives that change
        class Change { public string id, trade, line, news; public System.Func<TownState, PlayerState, bool> when; }
        static readonly Change[] Changes =
        {
            new Change { id = "nico", trade = "Aprendiz de la guardia", when = (t, s) => t.helped >= 3, line = "¿Has visto? ¡Ramiro me deja hacer la ronda con él! Es por ti. Bueno, y por mí.", news = "Nico deja los recados y empieza a aprender el oficio de guardia con Ramiro." },
            new Change { id = "pip", trade = "Grumete de la Gaviota", when = (t, s) => t.helped >= 2 && t.wealth > 55, line = "¡Ya tenemos casco! Le falta un mástil, media cubierta y todo lo demás, ¡pero es la Gaviota!", news = "La capitana Rocío empieza a reconstruir la Gaviota. Pip ya tiene barco donde ser grumete." },
            new Change { id = "galen", trade = "Héroe de la muralla", when = (t, s) => t.state == "victoria", line = "Ahora sí que tengo algo que contar. Y esta vez hay testigos.", news = "Sir Galen aguantó en la muralla durante el ataque. Por una vez, no exagera." },
            new Change { id = "tomas", trade = "Molinero sin trigo", when = (t, s) => t.crops < 0.4f && t.stock[WorldSim.Grain] < 10, line = "El molino gira, pero no hay nada que moler. Escucho el viento y me acuerdo del pan.", news = "El molino de Tomás se queda sin grano. En la aldea se reparte el pan por casas." },
            new Change { id = "marta", trade = "Posadera de medio puerto", when = (t, s) => t.wealth > 80, line = "Con tanto barco he tenido que poner camas hasta en la bodega. ¡No me quejo!", news = "La posada del Jabalí amplía la bodega: no cabe un marinero más." },
        };
        static string TradeOf(string id) { var l = WorldSim.Life; if (l != null) foreach (var t in l.trades) if (t.StartsWith(id + "|")) return t.Substring(id.Length + 1); return null; }
        public static string JobOf(NpcDef d) => TradeOf(d.id) ?? d.job;

        static void Lives()
        {
            var l = WorldSim.Life; if (l == null) return;
            foreach (var c in Changes)
            {
                if (TradeOf(c.id) != null) continue; var d = NpcDB.Get(c.id); var t = TownOf(d); if (t == null || !c.when(t.State, GameManager.State)) continue;
                l.trades.Add(c.id + "|" + c.trade); WorldSim.Tell(t.id, "vida", c.news); return;
            }
        }

        static WorldSim.Town TownOf(NpcDef d) { if (d != null) foreach (var t in WorldSim.Towns) if (t.place == d.town) return t; return null; }

        // ------------------------------------------------------------ what they do instead of their routine
        public enum Wish { None, Shelter, Gather }
        /// <summary>Guards stay at their post; the others hide from raids and storms and leave work for a feast.</summary>
        public static Wish Wants(Villager v)
        {
            var d = v.Def; if (d == null || !WorldSim.Awake_) return Wish.None; var t = TownOf(d); if (t == null) return Wish.None;
            bool guard = d.nightOwl || CastleGuard.IsGuard(v.gameObject, d.job); if (guard) return Wish.None;
            if (t.State.state == "asedio") return Wish.Shelter;
            var ws = WeatherSystem.Current; bool here = (t.Center - (Vector2)PlayerController.Current.transform.position).sqrMagnitude < 70f * 70f;
            if (here && ws != null && ws.Weather == WeatherSystem.Sky.Storm && ws.Raining) return Wish.Shelter;
            int h = DayNight.Hour; if (h >= 6 && h < 23 && Festivals.Now(t.id) != null) return Wish.Gather;
            return Wish.None;
        }

        // ------------------------------------------------------------ mood
        /// <summary>0..100 and the reason that weighs most.</summary>
        public static (float mood, string why) Mood(NpcDef d)
        {
            var t = TownOf(d); var s = GameManager.State; float m = 55; string why = "La vida sigue, que no es poco."; float big = 6;
            void Add(float n, string w) { m += n; if (Mathf.Abs(n) > big) { big = Mathf.Abs(n); why = w; } }
            if (t != null)
            {
                var q = t.State; Add((q.mood - 60) * 0.4f, q.mood >= 60 ? $"En {t.name} se vive bien estos días." : $"En {t.name} se nota el cansancio en las caras.");
                if (q.state == "asedio") Add(-45, "¿Que cómo estoy? ¡Nos atacan!");
                if (q.state == "luto") Add(-35, "Hemos perdido a gente. No me pidas que sonría.");
                if (q.state == "victoria") Add(28, "¡Seguimos aquí! Hoy se brinda por eso.");
                if (Festivals.Now(t.id) is Festivals.Fest f) Add(26, $"¡Es la {f.name}! Hoy no se trabaja en serio.");
                if (q.stock[WorldSim.Grain] < 8) Add(-18, "El pan está por las nubes. Se cena sopa. Y mañana, sopa.");
                if (q.harm > 30) Add(-15, "Todavía estamos quitando ceniza de los tejados.");
                if (q.dry > 2) Add(-12, "Ni una gota. El campo cruje cuando lo pisas.");
            }
            var ws = WeatherSystem.Current; if (ws != null && ws.Raining) Add(d.id == "tomas" || d.id == "elvira" ? 10 : -9, d.id == "tomas" || d.id == "elvira" ? "Esta lluvia vale más que la plata." : "Con esta lluvia me duelen hasta los recuerdos.");
            if (Seasons.Current == Season.Winter && (t == null || t.id != "valgrimm")) Add(-7, "El invierno se me mete en los huesos.");
            var mem = s.Memory(d.id); if (mem.affinity >= 5) Add(9, "Mejor, ahora que has venido.");
            foreach (var x in Ties) { if (x.about == "me saca de quicio" && (x.a == d.id || x.b == d.id)) Add(-6.5f, $"Bien, hasta que {NpcDB.Get(x.a == d.id ? x.b : x.a).name} abre la boca."); }
            return (Mathf.Clamp(m, 0, 100), why);
        }
        public static string MoodWord(float m) => m >= 80 ? "radiante" : m >= 62 ? "de buen humor" : m >= 42 ? "tranquilo" : m >= 24 ? "con mala cara" : "hundido";

        /// <summary>"¿Cómo estás?": mood, somebody they care about and, if their life changed, that.</summary>
        public static string HowAreYou(NpcDef d)
        {
            var (_, why) = Mood(d); foreach (var c in Changes) if (c.id == d.id && TradeOf(d.id) == c.trade) return c.line + " " + why;
            var mine = new List<Tie>(); foreach (var t in Ties) if (t.a == d.id || t.b == d.id) mine.Add(t);
            if (mine.Count == 0) return why; var k = mine[Random.Range(0, mine.Count)]; return $"{why} {NpcDB.Get(k.a == d.id ? k.b : k.a).name} {k.about}.";
        }

        /// <summary>A greeting that remembers what you did (or did not do) for their town; null most of the time.</summary>
        public static string Greeting(NpcDef d, NpcMemory m)
        {
            var t = TownOf(d); if (t == null || WorldSim.Life == null) return null; var q = t.State; string hero = GameManager.State.DisplayName;
            if (q.state == "asedio") return "¡Nos atacan! ¡Si sabes usar eso, úsalo!";
            if (Random.value > 0.4f) return null;
            if (m.Knows("ayudo_pueblo") && q.helped > q.ignored) return Random.value < 0.5f ? $"Aquí se habla de ti, {hero}. Y se habla bien." : "No creas que hemos olvidado lo que hiciste por nosotros.";
            if (q.ignored >= 3 && q.helped == 0) return "Pedimos ayuda por los caminos. No vino nadie. No digo que fueras tú... pero tampoco viniste.";
            if (Festivals.Now(t.id) is Festivals.Fest f) return $"¡Llegas a tiempo! Hoy es la {f.name}.";
            if (q.state == "luto") return "Habla bajo, por favor. Hay velas encendidas.";
            float mood = Mood(d).mood; return mood < 25 ? "Hoy no es un buen día. Pero dime." : null;
        }

        // ------------------------------------------------------------ what people talk about
        /// <summary>A line and its answer about what is going on in a town.</summary>
        public static (string, string) Topic(WorldSim.Town t)
        {
            var s = t.State; var l = new List<(string, string)>(); var day = GameManager.State.day; int h = DayNight.Hour;
            if (s.state == "asedio") return ("¿Aguantará la puerta?", "Tiene que aguantar.");
            if (s.state == "luto") l.Add(("¿Quién cuida ahora de los suyos?", "Entre todos. Como siempre."));
            if (s.state == "victoria") l.Add(("¡Ni una casa quemada!", "¡Que lo cuenten en los caminos!"));
            if (s.stock[WorldSim.Grain] < 10) l.Add(("¿Has visto a cómo está el pan?", "Mejor no mirarlo y no comerlo."));
            for (int g = 1; g < WorldSim.GoodN; g++) if (s.stock[g] < 8) { l.Add(($"Ya no queda {WorldSim.Goods[g]} en el mercado.", "Dicen que viene una caravana. Dicen.")); break; }
            if (s.crops > 1.1f) l.Add(("Este año el campo viene cargado.", "No lo digas alto, que se entera el granizo."));
            if (s.dry > 1.5f) l.Add(("Hace días que no llueve.", "El pozo ya suena hueco."));
            if (s.works > 0) l.Add(("El pueblo está cambiando.", "A mejor, por una vez."));
            foreach (var (d, f) in Festivals.Next(day, 3)) if (f.town == t.id) l.Add(d == day ? ("¿Vienes luego a la plaza?", $"¿A la {f.name}? ¡No me la pierdo!") : ($"Ya casi es la {f.name}.", "Y yo sin nada limpio que ponerme."));
            var sky = RegionSky.At(t.region, DayNight.IsNight ? day : day + 1, 0);
            if (sky == RegionSky.Kind.Storm) l.Add(("Me duele la rodilla. Viene tormenta.", "Tu rodilla acierta más que el cura."));
            if (Seasons.Current == Season.Winter) l.Add(("¿Te queda leña?", "Para tres noches. Si no soplan fuerte."));
            if (h >= 19) l.Add(("Otro día más.", "Y nosotros aquí para contarlo."));
            foreach (var n in WorldSim.Life.news) if (WorldSim.Life.hour - n.at < 30 && n.town != t.id && n.town != "" && n.kind != "comercio") { l.Add(($"¿Te has enterado de lo de {WorldSim.NameOf(n.town)}?", n.kind == "victoria" ? "Ya era hora de una buena." : "Pobre gente. Que no llegue aquí.")); break; }
            l.Add(("Buenos días nos dé la tierra.", "Y buenas noches, si puede ser.")); if (l.Count > 1) l.RemoveAt(l.Count - 1);
            return l[Random.Range(0, l.Count)];
        }

        // ------------------------------------------------------------ they talk to each other
        float _next, _day;
        void Update()
        {
            if (Time.time < _next || GameManager.Paused || !WorldSim.Awake_) return; _next = Time.time + 7f;
            if (Time.time > _day) { _day = Time.time + 60f; Lives(); }
            Vector2 me = PlayerController.Current.transform.position;
            foreach (var a in Villager.All)
            {
                if (a == null || !a.isActiveAndEnabled || a.Talking || a.Sleeping || a.Def == null || ((Vector2)a.transform.position - me).sqrMagnitude > 64f) continue;
                foreach (var b in Villager.All)
                {
                    if (b == a || b == null || b.Talking || b.Sleeping || b.Def == null || ((Vector2)(b.transform.position - a.transform.position)).sqrMagnitude > 9f) continue;
                    var t = TownOf(a.Def); if (t == null || Random.value > 0.45f) continue; StartCoroutine(Talk(a, b, Between(a.npcId, b.npcId, t))); _next = Time.time + 16f; return;
                }
            }
        }
        static (string, string) Between(string a, string b, WorldSim.Town t)
        {
            if (Random.value < 0.6f) foreach (var x in Ties) if (x.a == a && x.b == b) return (x.ask, x.reply);
            return Topic(t);
        }
        static System.Collections.IEnumerator Talk(Villager a, Villager b, (string ask, string reply) t)
        { UIRoot.Say(a.transform, t.ask, 2.8f); yield return new WaitForSeconds(3f); if (b != null && b.isActiveAndEnabled && !b.Talking) UIRoot.Say(b.transform, t.reply, 2.8f); }
    }
}
