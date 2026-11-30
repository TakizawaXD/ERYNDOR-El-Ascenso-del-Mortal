using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Renewable contracts from the townsfolk (2026-11-28). Once someone's personal job (NpcDef.quest) is done - or
    /// if they have none - they offer contracts: hunt any enemies, orcs, blood creatures or demons, or bring materials that
    /// suit their trade. Size and pay grow with the threat level. One contract per person at a time; after you hand one in,
    /// they have a new one the next day. Everything lives in NpcMemory, so it is saved with the game.</summary>
    public static class Bounties
    {
        public enum Kind { Hunt, Orcs, Blood, Demons, Deliver }
        static PlayerState S => GameManager.State;

        static readonly string[] Smith = { "hierro", "plata", "obsidiana", "cristal", "lena", "piedra" };
        static readonly string[] Healer = { "hierba", "raiz", "seta_azul", "flor_luna" };
        static readonly string[] Cook = { "carne", "cuero", "colmillo", "lena", "lena" };
        static readonly string[] Any = { "hierba", "carne", "cuero", "colmillo", "limo", "seta_roja", "lena", "piedra" };

        /// <summary>Whether this person has a contract for you right now (not taken, and none handed in today).</summary>
        public static bool Offering(NpcDef d, NpcMemory m) =>
            (d.quest == null || m.quest == 2) && m.bounty == 0 && S.day > m.bountyDay;

        public static int Counter(PlayerState s, Kind k) => k switch
        {
            Kind.Orcs => s.orcKills, Kind.Blood => s.bloodKills, Kind.Demons => s.demonKills, _ => s.kills,
        };

        public static int Progress(NpcMemory m)
        {
            if (m.bounty != 1) return 0;
            var k = (Kind)m.bountyKind;
            return k == Kind.Deliver ? Mathf.Min(m.bountyN, S.InBag(m.bountyMat)) : Mathf.Clamp(Counter(S, k) - m.bountyBase, 0, m.bountyN);
        }

        public static bool Ready(NpcMemory m) => m.bounty == 1 && Progress(m) >= m.bountyN;

        /// <summary>The next contract this person would offer (stable while it is on offer: seeded by who and how many done).</summary>
        static void Draft(NpcDef d, NpcMemory m, out Kind kind, out int n, out string mat)
        {
            var rng = new System.Random(d.id.GetHashCode() ^ (m.bountiesDone * 7919) ^ (S.day / 3 * 104729));
            int threat = S.Threat;
            string[] pool = d.service == "smith" ? Smith : d.service == "healer" || d.service == "herbs" ? Healer : d.service == "inn" ? Cook : Any;
            int roll = rng.Next(100);
            if (d.service == "smith" || d.service == "healer" || d.service == "herbs" || d.service == "inn") roll = roll < 55 ? 99 : roll;   // traders mostly want goods
            if (roll >= 80) { kind = Kind.Deliver; mat = pool[rng.Next(pool.Length)]; n = 3 + threat / 2 + rng.Next(2); return; }
            mat = "";
            kind = roll < 30 ? Kind.Hunt : roll < 50 ? Kind.Orcs : roll < 65 ? Kind.Blood : Kind.Demons;
            if (kind == Kind.Demons && threat < 3) kind = Kind.Orcs;              // no shadow hunts for a fresh hero (undead, fallen knights...)
            n = kind == Kind.Hunt ? 6 + threat * 2 : kind == Kind.Demons ? 3 + threat : 4 + threat;
        }

        static string Title(Kind k, int n, string mat) => k switch
        {
            Kind.Hunt => $"LIMPIAR LOS CAMINOS ({n})",
            Kind.Orcs => $"CAZA DE ORCOS ({n})",
            Kind.Blood => $"PURGA CARMESÍ ({n})",
            Kind.Demons => $"CAZASOMBRAS ({n})",
            _ => $"{CraftDB.Get(mat)?.name.ToUpperInvariant() ?? mat.ToUpperInvariant()} ({n})",
        };

        public static string Title(NpcMemory m) => Title((Kind)m.bountyKind, m.bountyN, m.bountyMat);

        static string Offer(Kind k, int n, string mat) => k switch
        {
            Kind.Hunt => $"Los caminos ya no son seguros. Acaba con {n} bestias, las que sean, y te pagaré bien.",
            Kind.Orcs => $"Los orcos asaltan a los carros otra vez. Derriba a {n} de esos brutos y la recompensa es tuya.",
            Kind.Blood => $"Esas criaturas de sangre envenenan los pozos. Elimina {n} y respiraremos tranquilos.",
            Kind.Demons => $"De noche los muertos se levantan y rondan el reino. Destruye {n} no muertos o criaturas de la noche y te pagaré como a un capitán.",
            _ => $"Me vendrían bien {n} de {CraftDB.Get(mat)?.name.ToLowerInvariant() ?? mat}. ¿Me los traes? (Se consiguen en: {CraftDB.Get(mat)?.source ?? "el mundo"})",
        };

        /// <summary>Dialogue options for contracts (called from Dialogue.Show).</summary>
        public static void Options(Villager v, NpcDef d, NpcMemory m, Action<string, Action> opt, Action<Villager, string> show)
        {
            if (m.bounty == 1)
            {
                if (Ready(m)) opt("Entregar contrato: " + Title(m).ToLowerInvariant(), () => { Complete(d, m); show(v, Pick(Thanks)); });
                else opt($"Contrato: {Title(m).ToLowerInvariant()} {Progress(m)}/{m.bountyN}", () => show(v, "Aún no has terminado. Te espero."));
                return;
            }
            if (!Offering(d, m)) return;
            Draft(d, m, out var kind, out int n, out string mat);
            int coins = 15 + S.Threat * 8 + n * 2, xp = 8 + S.Threat * 3;
            opt("¿Tienes algún trabajo?", () => WorldUI.Talk(v.portrait, d.name, d.job, Offer(kind, n, mat) + $" ({coins} monedas)",
                new[] { "Acepto el contrato.", "Ahora no." }, new Action[]
                {
                    () =>
                    {
                        m.bounty = 1; m.bountyKind = (int)kind; m.bountyN = n; m.bountyMat = mat; m.bountyCoins = coins; m.bountyXp = xp;
                        m.bountyBase = kind == Kind.Deliver ? 0 : Counter(S, kind);
                        Sfx.Play("confirm");
                        UIRoot.Toast("CONTRATO ACEPTADO: " + Title(m), 2.2f);
                        show(v, "Trato hecho. Vuelve cuando esté hecho.");
                    },
                    () => show(v, "Como quieras. La oferta sigue en pie."),
                }));
        }

        static readonly string[] Thanks = { "Impecable. Aquí tienes lo prometido.", "Sabía que podía contar contigo. Toma tu paga.", "¡Excelente trabajo! El reino te lo agradece." };
        static string Pick(string[] l) => l[UnityEngine.Random.Range(0, l.Length)];

        static void Complete(NpcDef d, NpcMemory m)
        {
            if ((Kind)m.bountyKind == Kind.Deliver) S.Consume(m.bountyMat, m.bountyN, false);
            string title = Title(m);
            S.coins += m.bountyCoins;
            Progression.AddXP(m.bountyXp);
            m.bounty = 0; m.bountiesDone++; m.bountyDay = S.day; m.affinity += 1; m.Note("helped");
            Sfx.Play("victory", 0.6f);
            UIRoot.TitleCard("CONTRATO CUMPLIDO: " + title, $"+{m.bountyCoins} MONEDAS");
        }

        /// <summary>Contracts in progress, for the journal.</summary>
        public static IEnumerable<string> JournalLines()
        {
            foreach (var d in NpcDB.All)
            {
                var m = S.npcs.FirstOrDefault(x => x.id == d.id);
                if (m == null || m.bounty != 1) continue;
                yield return $"{(Ready(m) ? "[!]" : "[ ]")} CONTRATO: {Title(m)} ({d.name.ToUpperInvariant()}) {Progress(m)}/{m.bountyN}";
            }
        }
    }
}
