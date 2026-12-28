using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Quest list. Progress is derived from PlayerState, so quests survive save/load for free.</summary>
    public static class Quests
    {
        public class Quest
        {
            public string id, title, description, lore, chain, epilogue;    // lore: the tale; chain: "LAS DIEZ CORONAS 1/10"
            public bool main;
            public Func<PlayerState, int> progress;
            public int goal = 1;
            public Func<PlayerState, UnityEngine.Vector2?> where;           // where to go (QuestGuide shows the way)
            public string rewardText;
            public Action<PlayerState> reward;
            public Func<PlayerState, bool> visible = _ => true;
            public bool starter;                                            // one of the first, small ones (Starters)
            public bool given;                                              // somebody hands it over in person (Hell, the doctors): it never hangs from the board
            public string follows;                                          // goes on by itself once this other one was accepted (there is no board on the way)
            /// <summary>The hero has none until they take it from the board (2026-12-28).</summary>
            public bool Accepted(PlayerState s) => given || s.Has("acepta_" + id) || follows != null && All.Find(q => q.id == follows).Accepted(s);

            public bool Done(PlayerState s) => progress(s) >= goal;
            public bool Rewarded(PlayerState s) => s.Has("quest_" + id);
        }

        static int Flag(PlayerState s, string f) => s.Has(f) ? 1 : 0;
        static int Regions(PlayerState s) => s.flags.Count(f => f.StartsWith("region_"));

        public static readonly List<Quest> All = new List<Quest>
        {
            new Quest { id = "m1", main = true, title = "GORGRAK EL CAUDILLO", description = "DERROTA A GORGRAK, EL JEFE ORCO, EN SU GUARIDA DE LAS ARENAS ROJAS (NORESTE).",
                progress = s => Flag(s, "boss_K"), rewardText = "+30 MONEDAS", reward = s => s.coins += 30 },
            new Quest { id = "m2", main = true, title = "LA MADRE DE SANGRE", description = "DESTRUYE A LA MADRE DE SANGRE JUNTO A LA TORRE OSCURA DEL PANTANO CARMESÍ (SURESTE).",
                progress = s => Flag(s, "boss_Q"), rewardText = "+2 MEDICINAS", reward = s => s.Give("medicina", 2) },
            new Quest { id = "m3", main = true, title = "EL SELLO DEL MONTE CENIZA", description = "CON AMBOS GUARDIANES CAÍDOS, EL SELLO DEL MONTE CENIZA (ESTE) SE ROMPERÁ Y PODRÁS LLEGAR A SU ALTAR.",
                progress = s => Flag(s, "boss_K") + Flag(s, "boss_Q"), goal = 2, rewardText = "EL CAMINO AL ALTAR",
                reward = s => { }, visible = s => s.Has("boss_K") || s.Has("boss_Q") },
            // 2026-11-28: the demons left the Earth. The souls of its bosses open the gate to Hell, where the Devil waits
            new Quest { id = "m4", main = true, title = "LAS ALMAS DE LOS JEFES", description = "CADA JEFE DE LA TIERRA DEJA SU ALMA AL CAER: GORGRAK, LA MADRE DE SANGRE Y EL COLOSO DE ESCARCHA (PICOS NEVADOS).",
                progress = Souls.Count, goal = Souls.Total, rewardText = "LA LLAVE DEL INFIERNO", reward = s => { },
                visible = s => Souls.Count(s) > 0 },
            new Quest { id = "m5", main = true, title = "LA PUERTA DEL INFIERNO", description = "OFRECE LAS ALMAS EN EL ALTAR DE OBSIDIANA DEL MONTE CENIZA, TRAS EL SELLO, Y CRUZA AL INFIERNO.",
                progress = s => Flag(s, Souls.HellEnteredFlag), rewardText = "+100 MONEDAS", reward = s => s.coins += 100,
                visible = s => Souls.All(s) },
            new Quest { id = "m6", main = true, title = "EL DIABLO", description = "CRUZA LOS RÍOS DE LAVA DEL INFIERNO Y DERROTA AL DIABLO EN SU TRONO, AL NORTE.",
                progress = s => Flag(s, Souls.DevilFlag), rewardText = "LA PAZ DEL REINO", reward = s => { },
                visible = s => s.Has(Souls.HellEnteredFlag) },
            new Quest { id = "s0", title = "EL CORAZÓN HELADO", description = "EN LOS PICOS NEVADOS, JUNTO AL CAMINO DEL NORTE, DESPIERTA EL COLOSO DE ESCARCHA. DERRÍBALO.",
                progress = s => Flag(s, "boss_F"), rewardText = "+60 MONEDAS Y +1 CORAZÓN", reward = s => { s.coins += 60; s.maxHP += 2; s.hp = s.maxHP; } },
            new Quest { id = "s1", title = "CAZADOR DE ORCOS", description = "DERROTA 15 ORCOS.", progress = s => s.orcKills, goal = 15,
                rewardText = "+40 MONEDAS", reward = s => s.coins += 40 },
            new Quest { id = "s2", title = "PURGA DE SANGRE", description = "DERROTA 15 MONSTRUOS DE SANGRE.", progress = s => s.bloodKills, goal = 15,
                rewardText = "+2 MEDICINAS Y 3 FLORES DE LUNA", reward = s => { s.Give("medicina", 2); s.Give("flor_luna", 3); } },
            new Quest { id = "s3", title = "EXORCISTA", description = "DERROTA 10 DEMONIOS EN EL INFIERNO.", progress = s => s.hellKills, goal = 10,
                rewardText = "ESPADA +1 Y 2 POCIONES IGNÍFUGAS", reward = s => { s.swordBonus++; s.Give("pocion_ignifuga", 2); },
                visible = s => s.Has(Souls.HellEnteredFlag) },
            new Quest { id = "s6", title = "CAZADOR DE SOMBRAS", description = "DERROTA 25 NO MUERTOS Y CRIATURAS DE LA NOCHE.", progress = s => s.demonKills, goal = 25,
                rewardText = "+60 MONEDAS Y 2 ACEITES BENDITOS", reward = s => { s.coins += 60; s.Give("aceite_sagrado", 2); } },
            new Quest { id = "s7", title = "LEÑADOR", description = "TALA 15 ÁRBOLES (GOLPÉALOS CON TU ARMA).", progress = s => s.treesCut, goal = 15,
                rewardText = "+30 MONEDAS Y 10 DE LEÑA", reward = s => { s.coins += 30; s.Give("lena", 10); } },
            new Quest { id = "s8", title = "CONSTRUCTOR", description = "CONSTRUYE 3 COSAS (PULSA B).", progress = s => s.built.Count, goal = 3,
                rewardText = "+1 CORAZÓN", reward = s => { s.maxHP += 2; s.hp = s.maxHP; } },
            new Quest { id = "s4", title = "BUSCATESOROS", description = "ABRE 10 COFRES.", progress = s => s.chestsOpened, goal = 10,
                rewardText = "+1 CORAZÓN", reward = s => { s.maxHP += 2; s.hp = s.maxHP; } },
            new Quest { id = "s5", title = "EXPLORADOR", description = "DESCUBRE LAS 10 REGIONES DEL MUNDO.", progress = Regions, goal = 10,
                rewardText = "+50 MONEDAS Y 20 FLECHAS", reward = s => { s.coins += 50; s.arrows += 20; } },
        };

        static Quests()
        {
            void At(string id, Func<PlayerState, UnityEngine.Vector2?> w, string tale) { var q = All.Find(x => x.id == id); q.where = w; q.lore = tale; }
            At("m1", s => QuestGuide.BossAt("boss_K"), "Gorgrak fue esclavo en las minas del rey. Cuando se liberó no quiso justicia, sino una corona. Tiene un ejército y sigue sin tenerla.");
            At("m2", s => QuestGuide.BossAt("boss_Q"), "La Madre nació de la herida que abrió el pacto de los diez reyes. No odia a nadie: solo tiene hambre, y el pantano es su mesa.");
            At("m4", s => { foreach (var b in Souls.Earth) if (!Souls.Has(s, b)) return QuestGuide.BossAt(b.flag); return null; }, "Un alma grande no se apaga: espera. Tres bastan para que la puerta de obsidiana crea que vuelve uno de sus dueños.");
            At("m6", s => QuestGuide.BossAt("boss_D"), "Firmó con diez reyes y nunca rompió su palabra. Eso es lo peor de él.");
            At("s0", s => QuestGuide.BossAt("boss_F"), "Los niños de los Picos dejan leña en la puerta la noche más larga, por si el Coloso solo tiene frío.");
            All.InsertRange(0, Starters.Build());
            All.AddRange(Chronicle.Build());
            All.AddRange(Doctors.Build());
            All.AddRange(HellQuests.Build());
            All.AddRange(VoidQuests.Build());
            All.AddRange(RealmQuests.Build());
            foreach (var q in All)
            {
                if (q.id.StartsWith("inf_") || q.id[0] == 'h' && char.IsDigit(q.id[1])) q.given = true;
                if (q.id.StartsWith("vac_") && q.id != "vac_entrar") q.follows = "vac_entrar"; if (q.id.StartsWith("rey_") && q.id != "rey_puerta") q.follows = "rey_puerta";
                if (q.id == "m5") q.follows = "m4"; if (q.id == "m6") q.follows = "m5";
            }
        }

        // ------------------------------------------------------------ the board
        const string BoardFlag = "tablero";
        /// <summary>A new hero knows the board; one from before it keeps every mission they were on.</summary>
        public static void NewHero(PlayerState s) => s.Set(BoardFlag);
        static void Migrate(PlayerState s) { if (s == null || !s.Set(BoardFlag)) return; foreach (var q in All) if (!q.given && !q.starter && q.follows == null && q.visible(s) && !q.Rewarded(s)) s.Set("acepta_" + q.id); }

        /// <summary>What hangs from the board now: first the small ones, three at a time; then the great ones.</summary>
        public static List<Quest> OnBoard(PlayerState s)
        {
            Migrate(s); bool Free(Quest q) => !q.given && q.follows == null && !q.Accepted(s) && !q.Rewarded(s) && q.visible(s);
            var small = All.Where(q => q.starter && Free(q)).Take(Mathf.Max(0, 3 - All.Count(q => q.starter && q.Accepted(s) && !q.Rewarded(s)))).ToList(); if (Starters.Over(s)) small.AddRange(All.Where(q => !q.starter && Free(q)).OrderByDescending(q => q.main)); return small;
        }
        public static void Accept(Quest q)
        {
            var s = GameManager.State; if (!s.Set("acepta_" + q.id)) return; s.track = q.id; Sfx.Play("page"); UIRoot.Toast("MISIÓN ACEPTADA: " + q.title, 2.4f); Refresh(); GameManager.AutoSave(false, true);
        }
        public static bool AnyTaken(PlayerState s) => All.Any(q => !q.given && q.Accepted(s));

        /// <summary>Completes and rewards anything newly finished. Call after any state change.</summary>
        public static void Refresh()
        {
            var s = GameManager.State; Migrate(s);
            foreach (var q in All)
            {
                if (q.Rewarded(s) || !q.Accepted(s) || !q.Done(s)) continue;
                s.Set("quest_" + q.id);
                q.reward(s);
                var p = PlayerController.Current;
                if (p) p.health.Init(s.maxHP, s.hp);
                Sfx.Play("victory", 0.6f);
                UIRoot.TitleCard("MISIÓN COMPLETADA: " + q.title, q.rewardText);
                if (!string.IsNullOrEmpty(q.epilogue)) UIRoot.Toast(q.epilogue, 7f);
            }
            Achievements.Refresh();
        }

        /// <summary>The missions of the hero: accepted, and in their time.</summary>
        public static IEnumerable<Quest> Visible(PlayerState s) { Migrate(s); return All.Where(q => q.Accepted(s) && q.visible(s)); }
    }
}
