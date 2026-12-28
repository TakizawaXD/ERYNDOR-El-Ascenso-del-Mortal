using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Logros: hitos que se desbloquean una vez por partida y se guardan con ella (PlayerState.achievements).
    /// Al guardar, la partida lleva también un resumen legible (misiones pendientes y logros con su progreso) para que
    /// la web de la cuenta pueda mostrarlo sin conocer las reglas del juego.</summary>
    public static class Achievements
    {
        public class Def
        {
            public string id, name, desc, group;
            public Func<PlayerState, int> progress;
            public int goal = 1;
        }

        static int F(PlayerState s, string flag) => s.Has(flag) ? 1 : 0;
        static int SidesDone(PlayerState s) => Quests.All.Count(q => !q.main && q.Rewarded(s));
        static int SidesTotal => Quests.All.Count(q => !q.main);

        public static readonly List<Def> All = new List<Def>
        {
            // combate
            new Def { id = "kill1", group = "Combate", name = "Primera sangre", desc = "Derrota a tu primer enemigo.", progress = s => s.kills, goal = 1 },
            new Def { id = "kill100", group = "Combate", name = "Cazador", desc = "Derrota a 100 enemigos.", progress = s => s.kills, goal = 100 },
            new Def { id = "kill500", group = "Combate", name = "Azote de Eryndor", desc = "Derrota a 500 enemigos.", progress = s => s.kills, goal = 500 },
            new Def { id = "elite10", group = "Combate", name = "Rompe élites", desc = "Derrota a 10 enemigos de élite.", progress = s => s.eliteKills, goal = 10 },
            new Def { id = "champ1", group = "Combate", name = "Matacampeones", desc = "Derrota a un campeón.", progress = s => s.champions, goal = 1 },
            new Def { id = "hell25", group = "Combate", name = "Exorcista", desc = "Derrota a 25 demonios en el Infierno.", progress = s => s.hellKills, goal = 25 },
            // jefes
            new Def { id = "boss_I", group = "Jefes", name = "Silencio en el claro", desc = "Derrota al Invocador.", progress = s => F(s, "boss_I") },
            new Def { id = "boss_K", group = "Jefes", name = "Caída del caudillo", desc = "Derrota a Gorgrak, el jefe orco.", progress = s => F(s, "boss_K") },
            new Def { id = "boss_Q", group = "Jefes", name = "Sangre seca", desc = "Destruye a la Madre de Sangre.", progress = s => F(s, "boss_Q") },
            new Def { id = "boss_F", group = "Jefes", name = "Corazón roto", desc = "Derriba al Coloso de Escarcha.", progress = s => F(s, "boss_F") },
            new Def { id = "hell", group = "Jefes", name = "Más allá de la puerta", desc = "Cruza al Infierno.", progress = s => F(s, Souls.HellEnteredFlag) },
            new Def { id = "boss_D", group = "Jefes", name = "El ascenso del mortal", desc = "Derrota al Diablo en su trono.", progress = s => F(s, Souls.DevilFlag) },
            new Def { id = "void", group = "Jefes", name = "Donde todo deja de existir", desc = "Cruza el portal del Vacío.", progress = s => F(s, VoidDimension.EnteredFlag) },
            new Def { id = "boss_V_N", group = "Jefes", name = "Nadie ha muerto", desc = "Vence a Nadie en el Núcleo del Vacío.", progress = s => F(s, VoidDimension.FinalFlag) },
            // aventura
            new Def { id = "regions", group = "Aventura", name = "Cartógrafo", desc = "Descubre las 10 regiones del mundo.", progress = s => s.flags.Count(f => f.StartsWith("region_")), goal = 10 },
            new Def { id = "chests", group = "Aventura", name = "Saqueador", desc = "Abre 25 cofres.", progress = s => s.chestsOpened, goal = 25 },
            new Def { id = "days", group = "Aventura", name = "Superviviente", desc = "Sobrevive 30 días.", progress = s => s.day, goal = 30 },
            new Def { id = "sides", group = "Aventura", name = "Héroe del pueblo", desc = "Completa todas las misiones secundarias.", progress = SidesDone, goal = SidesTotal },
            new Def { id = "summon", group = "Aventura", name = "Pacto oscuro", desc = "Ata a un enemigo con la maldición del Invocador.", progress = s => s.summons.Count, goal = 1 },
            // oficio
            new Def { id = "trees", group = "Oficio", name = "Leñador", desc = "Tala 50 árboles.", progress = s => s.treesCut, goal = 50 },
            new Def { id = "build", group = "Oficio", name = "Arquitecto", desc = "Construye 10 cosas.", progress = s => s.built.Count, goal = 10 },
            new Def { id = "forge5", group = "Oficio", name = "Obra maestra", desc = "Mejora una pieza de equipo hasta +5.", progress = s => s.upgrades.Count == 0 ? 0 : s.upgrades.Max(u => u.n), goal = 5 },
            new Def { id = "gear20", group = "Oficio", name = "Coleccionista", desc = "Reúne 20 piezas de equipo.", progress = s => s.inventory.Count + 3, goal = 20 },
            new Def { id = "rich", group = "Oficio", name = "Bolsa llena", desc = "Ten 1000 monedas a la vez.", progress = s => s.coins, goal = 1000 },
            // héroe
            new Def { id = "lv10", group = "Héroe", name = "Aprendiz", desc = "Llega al nivel 10.", progress = s => s.level, goal = 10 },
            new Def { id = "lv25", group = "Héroe", name = "Veterano", desc = "Llega al nivel 25.", progress = s => s.level, goal = 25 },
            new Def { id = "lv50", group = "Héroe", name = "Leyenda", desc = "Llega al nivel 50.", progress = s => s.level, goal = 50 },
            new Def { id = "lv80", group = "Héroe", name = "Ascendido", desc = "Llega al nivel máximo (100).", progress = s => s.level, goal = PlayerState.MaxLevel },
            new Def { id = "skills10", group = "Héroe", name = "Maestría", desc = "Aprende 10 rangos de habilidad.", progress = s => s.skills.Count, goal = 10 },
        };

        static int Safe(Def d, PlayerState s) { try { return Mathf.Max(0, d.progress(s)); } catch { return 0; } }
        public static bool Got(PlayerState s, string id) => s.achievements.Contains(id);
        public static int Count(PlayerState s) => All.Count(d => Got(s, d.id));

        /// <summary>Unlocks anything newly reached (called with the quests after every change of state).</summary>
        public static void Refresh()
        {
            var s = GameManager.State;
            if (s == null) return;
            var fresh = new List<Def>();
            foreach (var d in All)
                if (!Got(s, d.id) && Safe(d, s) >= d.goal) { s.achievements.Add(d.id); fresh.Add(d); }
            if (fresh.Count == 0) return;
            Sfx.Play("victory", 0.4f);
            if (fresh.Count <= 2) foreach (var d in fresh) UIRoot.Toast("LOGRO: " + d.name.ToUpperInvariant(), 3f);
            else UIRoot.Toast($"{fresh.Count} LOGROS DESBLOQUEADOS ({Count(s)}/{All.Count})", 3f);
        }

        /// <summary>Writes the readable summary into the save (for the account page on the web).</summary>
        public static void Snapshot(PlayerState s)
        {
            try
            {
                s.journal.Clear();
                foreach (var q in Quests.All)
                {
                    if (q.Rewarded(s) || !q.visible(s) || !q.Accepted(s)) continue;
                    int n = 0; try { n = q.progress(s); } catch { }
                    s.journal.Add(new JournalEntry { kind = q.main ? "main" : "side", title = Pretty(q.title), desc = Sentence(q.description), n = Mathf.Min(n, q.goal), goal = q.goal });
                }
                foreach (var d in NpcDB.All)
                {
                    var m = s.npcs.FirstOrDefault(x => x.id == d.id);
                    if (m == null || m.bounty != 1) continue;
                    s.journal.Add(new JournalEntry { kind = "contract", title = Sentence(Bounties.Title(m)), desc = "Encargo de " + d.name + (Bounties.Ready(m) ? ". ¡Listo para cobrar!" : "."),
                                                     n = Mathf.Min(Bounties.Progress(m), m.bountyN), goal = m.bountyN });
                }
                s.achView.Clear();
                foreach (var d in All)
                    s.achView.Add(new AchView { id = d.id, group = d.group, name = d.name, desc = d.desc, got = Got(s, d.id), n = Mathf.Min(Safe(d, s), d.goal), goal = d.goal });
            }
            catch (Exception e) { Debug.LogWarning("Achievements.Snapshot: " + e.Message); }
        }

        // the quests are written in capitals for the pixel font; the web shows them in normal case
        static string Sentence(string t)
        {
            if (string.IsNullOrEmpty(t)) return "";
            var low = t.ToLowerInvariant();
            var c = low.ToCharArray(); bool up = true;
            for (int i = 0; i < c.Length; i++)
            {
                if (up && char.IsLetter(c[i])) { c[i] = char.ToUpperInvariant(c[i]); up = false; }
                if (c[i] == '.' || c[i] == '!' || c[i] == '?' || c[i] == ':') up = true;
            }
            return new string(c);
        }
        static string Pretty(string t) => string.Join(" ", (t ?? "").ToLowerInvariant().Split(' ').Select((w, i) => w.Length > 0 && (i == 0 || w.Length > 3) ? char.ToUpperInvariant(w[0]) + w.Substring(1) : w));
    }

    [Serializable] public class JournalEntry { public string kind, title, desc; public int n, goal; }
    [Serializable] public class AchView { public string id, group, name, desc; public bool got; public int n, goal; }
}
