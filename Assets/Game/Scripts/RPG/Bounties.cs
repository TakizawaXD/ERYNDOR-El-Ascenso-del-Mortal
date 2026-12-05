using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Renewable contracts from the townsfolk (2026-11-28). Once someone's personal job (NpcDef.quest) is done - or
    /// if they have none - they offer contracts: hunt any enemies, orcs, blood creatures or demons, or bring materials that
    /// suit their trade. Size and pay grow with the threat level. One contract per person at a time, up to
    /// <see cref="PerDay"/> a day; they pay coins, experience and goods of their trade (2026-12-05). Everything lives in NpcMemory, so it is saved with the game.</summary>
    public static class Bounties
    {
        public enum Kind { Hunt, Orcs, Blood, Demons, Deliver }
        static PlayerState S => GameManager.State;

        static readonly string[] Smith = { "hierro", "plata", "obsidiana", "cristal", "lena", "piedra" };
        static readonly string[] Healer = { "hierba", "raiz", "seta_azul", "flor_luna" };
        static readonly string[] Cook = { "carne", "cuero", "colmillo", "lena", "lena" };
        static readonly string[] Any = { "hierba", "carne", "cuero", "colmillo", "limo", "seta_roja", "lena", "piedra" };

        /// <summary>Contracts one person hands out in a day (2026-12-05: was one; now you can stack several jobs).</summary>
        public const int PerDay = 3;

        /// <summary>Whether this person has a contract for you right now (none taken, and not all of today's handed in).</summary>
        public static bool Offering(NpcDef d, NpcMemory m) =>
            (d.quest == null || m.quest == 2) && m.bounty == 0 && (S.day > m.bountyDay || m.bountyToday < PerDay);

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
        /// <summary>Goods a person adds to the coins, by trade: the smith pays in ore and tools, the healer in remedies,
        /// the innkeeper in food, anyone else in whatever is useful on the road. Bigger contracts, more goods.</summary>
        static readonly (string id, int n)[] SmithPay = { ("kit_reparar", 1), ("hierro", 4), ("plata", 2), ("bomba", 3) };
        static readonly (string id, int n)[] HealerPay = { ("medicina", 2), ("elixir", 1), ("pocion_mana", 2), ("unguento", 3) };
        static readonly (string id, int n)[] CookPay = { ("guiso", 2), ("tonico", 2), ("medicina", 1) };
        static readonly (string id, int n)[] AnyPay = { ("medicina", 2), ("regreso", 1), ("tonico", 2), ("bomba", 2), ("aceite_fuego", 2),
                                                        ("flecha_fuego", 6), ("aceite_sagrado", 1), ("venda", 4) };

        static void DraftPay(NpcDef d, System.Random rng, int n, out string item, out int itemN)
        {
            var pool = d.service == "smith" ? SmithPay : d.service == "healer" || d.service == "herbs" ? HealerPay : d.service == "inn" ? CookPay : AnyPay;
            var pick = pool[rng.Next(pool.Length)];
            item = CraftDB.Get(pick.id) != null ? pick.id : "medicina";
            itemN = pick.n + (n >= 10 ? 1 : 0) + S.Threat / 4;
        }

        static void Draft(NpcDef d, NpcMemory m, out Kind kind, out int n, out string mat, out string item, out int itemN)
        {
            var rng = new System.Random(d.id.GetHashCode() ^ (m.bountiesDone * 7919) ^ (S.day / 3 * 104729));
            Draft(d, rng, out kind, out n, out mat);
            DraftPay(d, rng, n, out item, out itemN);
        }

        static void Draft(NpcDef d, System.Random rng, out Kind kind, out int n, out string mat)
        {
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
            Draft(d, m, out var kind, out int n, out string mat, out string item, out int itemN);
            int coins = 15 + S.Threat * 8 + n * 2, xp = 8 + S.Threat * 3;
            bool again = m.bountyDay == S.day && m.bountyToday > 0;
            opt(again ? "¿Tienes otro trabajo?" : "¿Tienes algún trabajo?", () => WorldUI.Talk(v.portrait, d.name, d.job,
                Offer(kind, n, mat) + " Recompensa: " + PayText(coins, item, itemN, xp) + ".",
                new[] { "Acepto el contrato.", "Ahora no." }, new Action[]
                {
                    () =>
                    {
                        m.bounty = 1; m.bountyKind = (int)kind; m.bountyN = n; m.bountyMat = mat; m.bountyCoins = coins; m.bountyXp = xp;
                        m.bountyItem = item; m.bountyItemN = itemN;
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

        /// <summary>"40 monedas, 2 medicinas y 12 de experiencia".</summary>
        public static string PayText(int coins, string item, int itemN, int xp)
        {
            var parts = new List<string> { $"{coins} monedas" };
            var mat = string.IsNullOrEmpty(item) ? null : CraftDB.Get(item);
            if (mat != null && itemN > 0) parts.Add($"{itemN} x {mat.name.ToLowerInvariant()}");
            if (xp > 0) parts.Add($"{xp} de experiencia");
            return parts.Count == 1 ? parts[0] : string.Join(", ", parts.Take(parts.Count - 1)) + " y " + parts[parts.Count - 1];
        }

        /// <summary>Hands the contract in: the goods are taken (deliveries), and they pay: coins, their goods, experience,
        /// and - from a good friend - a small bonus on top.</summary>
        static void Complete(NpcDef d, NpcMemory m)
        {
            if ((Kind)m.bountyKind == Kind.Deliver) S.Consume(m.bountyMat, m.bountyN, false);
            string title = Title(m);
            int coins = m.bountyCoins + (m.affinity >= 6 ? m.bountyCoins / 5 : 0);   // a friend pays a little more
            S.coins += coins;
            Progression.AddXP(m.bountyXp);
            var mat = string.IsNullOrEmpty(m.bountyItem) ? null : CraftDB.Get(m.bountyItem);
            if (mat != null && m.bountyItemN > 0) S.Give(m.bountyItem, m.bountyItemN);
            if (m.bountyDay != S.day) m.bountyToday = 0;
            m.bountyToday++;
            m.bounty = 0; m.bountiesDone++; m.bountyDay = S.day; m.affinity += 1; m.Note("helped");
            Sfx.Play("victory", 0.6f);
            Sfx.Play("coin", 0.7f);
            string goods = mat != null && m.bountyItemN > 0 ? $" · +{m.bountyItemN} {mat.name.ToUpperInvariant()}" : "";
            UIRoot.TitleCard("CONTRATO CUMPLIDO: " + title, $"+{coins} MONEDAS{goods} · +{m.bountyXp} EXP");
            m.bountyItem = ""; m.bountyItemN = 0;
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
