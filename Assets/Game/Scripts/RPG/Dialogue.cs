using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Conversation tree with a townsperson. Greetings depend on what they remember (first meeting, already talked today,
    /// friendship, your earlier answers, finished jobs, night). Options: who are you, topics, a personal question, their job,
    /// gifts, trade / forge / inn services, goodbye. Everything they remember is saved in PlayerState.npcs.</summary>
    public static class Dialogue
    {
        public static Villager Current { get; private set; }
        static PlayerState S => GameManager.State;

        static string Pick(string[] l) => l == null || l.Length == 0 ? "..." : l[UnityEngine.Random.Range(0, l.Length)];

        public static void Start(Villager v)
        {
            var d = v.Def; if (d == null) return;
            Current = v; v.Talking = true;
            var m = S.Memory(d.id);
            Sfx.Play("talk", 0.8f);
            Show(v, Greeting(d, m));
            m.talks++; m.lastDay = S.day;
        }

        public static void End()
        {
            if (Current != null) Current.Talking = false;
            Current = null;
        }

        /// <summary>What they say when you walk up to them.</summary>
        public static string Greeting(NpcDef d, NpcMemory m)
        {
            if (m.talks == 0) { m.Note("met"); return Pick(d.first); }
            if (d.quest != null && m.quest == 1 && Ready(d, m)) return "¡" + d.quest.title.Substring(0, 1) + d.quest.title.Substring(1).ToLowerInvariant() + "! ¿Lo tienes?";
            if (Bounties.Ready(m)) return "¿Ya está? ¡Cuéntame!";
            if (m.lastDay == S.day) return Pick(new[] { "¿Algo más?", "¿Otra vez por aquí? Dime.", "¿Sí?", "Te escucho." });
            var now = FolkLife.Greeting(d, m); if (now != null) return now;               // what is going on in their town (2026-12-25)
            if (d.choice != null)
                for (int k = 0; k < 2; k++)
                    if (m.Knows(d.choice.notes[k]) && UnityEngine.Random.value < 0.45f) return d.choice.recall[k];
            if (m.quest == 2 && !m.Knows("recalled_quest")) { m.Note("recalled_quest"); return "No he olvidado que me ayudaste con «" + d.quest.title.ToLowerInvariant() + "». Gracias otra vez."; }
            if (DayNight.IsNight && d.night != null && d.night.Length > 0) return Pick(d.night);
            if (m.affinity >= 4 && d.friend != null && d.friend.Length > 0) return Pick(d.friend);
            return Pick(d.again);
        }

        static void Show(Villager v, string text)
        {
            var d = v.Def; var m = S.Memory(d.id);
            var labels = new List<string>(); var acts = new List<Action>();
            void Opt(string l, Action a) { labels.Add(l); acts.Add(a); }

            if (!m.Knows("asked_who")) Opt("¿Quién eres?", () => { m.Note("asked_who"); Show(v, d.bio); });
            Opt("¿Cómo estás?", () => Show(v, FolkLife.HowAreYou(d)));
            if (WorldSim.At(v.transform.position) != null) Opt("¿Qué se cuenta?", () => Show(v, Rumors.Hear(WorldSim.At(v.transform.position))));
            if (PathHints.KnowsHell(d.id)) Opt(PathHints.AskHell, () => Show(v, PathHints.ToHell(S, d.id)));      // some know the way down (2026-12-25)
            foreach (var (q, a) in d.topics) { var aa = a; Opt(q, () => { m.Note("topic_" + q.GetHashCode()); Show(v, aa); }); }
            if (d.choice != null && !m.Knows(d.choice.notes[0]) && !m.Knows(d.choice.notes[1]))
                Opt("Charlar", () => AskChoice(v));
            if (d.quest != null) QuestOption(v, d, m, Opt);
            Bounties.Options(v, d, m, Opt, Show);                // renewable contracts once their own job is done
            if (!string.IsNullOrEmpty(d.likes) && S.InBag(d.likes) > 0 && !m.Knows("gift_day_" + S.day) && !string.IsNullOrEmpty(d.likesThanks))
                Opt("Regalar " + CraftDB.Get(d.likes).name.ToLowerInvariant(), () =>
                {
                    S.Consume(d.likes, 1, false); m.affinity += 2; m.Note("gift_day_" + S.day); m.Note("got_gift");
                    Sfx.Play("confirm"); Show(v, d.likesThanks);
                });
            if (S.InBag(CraftDB.Seed) > 0) Opt("Dar una semilla dorada", () => GiveSeed(v));
            Services(v, d, m, Opt);
            Opt("Adiós", () => { WorldUI.CloseAll(); End(); });
            WorldUI.Talk(v.portrait, d.name, FolkLife.JobOf(d), text, labels.ToArray(), acts.ToArray());
        }

        /// <summary>Any villager takes a golden seed and gives you one more healing flask, full (2026-12-07).</summary>
        static void GiveSeed(Villager v)
        {
            if (S.FlaskMax >= PlayerState.FlaskCap) { Show(v, "Ya llevas todos los frascos que un héroe puede cargar. Guarda esa semilla, es preciosa."); return; }
            if (!S.Consume(CraftDB.Seed, 1, false)) return;
            S.flaskMax = S.FlaskMax + 1;
            S.Flasks = S.Flasks + 1;
            var p = PlayerController.Current;
            if (p) { Fx.Spawn(FxKind.Heal, p.Body); Fx.Spawn(FxKind.Sparkle, p.Body); }
            Sfx.Play("levelup", 0.7f);
            SaveSystem.Save(S);
            UIRoot.TitleCard("UN FRASCO MÁS", $"AHORA LLEVAS {S.FlaskMax} FRASCOS DE CURACIÓN");
            Show(v, $"¡Una semilla dorada! La plantaré en mi huerto. Toma, este frasco es tuyo: se llena cada vez que descansas. (Frascos: {S.FlaskMax})");
        }

        static void AskChoice(Villager v)
        {
            var d = v.Def; var m = S.Memory(d.id); var c = d.choice;
            WorldUI.Talk(v.portrait, d.name, d.job, c.ask, new[] { c.answers[0], c.answers[1] }, new Action[]
            {
                () => Answer(v, 0), () => Answer(v, 1)
            });
        }

        static void Answer(Villager v, int k)
        {
            var d = v.Def; var m = S.Memory(d.id); var c = d.choice;
            m.Note(c.notes[k]); m.affinity += c.affinity[k];
            Show(v, c.replies[k]);
        }

        // ------------------------------------------------------------ jobs
        public static int Progress(NpcDef d, NpcMemory m)
        {
            var q = d.quest;
            if (q == null) return 0;
            if (q.Deliver) return Mathf.Min(q.n, S.InBag(q.mat));
            return Mathf.Clamp(q.counter(S) - m.questBase, 0, q.n);
        }

        public static bool Ready(NpcDef d, NpcMemory m) => d.quest != null && m.quest == 1 && Progress(d, m) >= d.quest.n;

        static void QuestOption(Villager v, NpcDef d, NpcMemory m, Action<string, Action> opt)
        {
            var q = d.quest;
            if (m.quest == 0)
                opt("¿Necesitas ayuda?", () => WorldUI.Talk(v.portrait, d.name, d.job, q.offer, new[] { "Cuenta conmigo.", "Ahora no puedo." }, new Action[]
                {
                    () => { Accept(d, m); Show(v, q.accepted); },
                    () => Show(v, "Lo entiendo. Si cambias de idea, aquí estaré."),
                }));
            else if (m.quest == 1)
            {
                if (Ready(d, m)) opt("Entregar: " + q.title.ToLowerInvariant(), () => { Complete(d, m); Show(v, q.done); });
                else opt($"{q.title.Substring(0, 1)}{q.title.Substring(1).ToLowerInvariant()} ({Progress(d, m)}/{q.n})", () => Show(v, q.progress));
            }
        }

        public static void Accept(NpcDef d, NpcMemory m)
        {
            m.quest = 1;
            m.questBase = d.quest.counter != null ? d.quest.counter(S) : 0;
            Sfx.Play("confirm");
            UIRoot.Toast("ENCARGO ACEPTADO: " + d.quest.title, 2.2f);
        }

        public static void Complete(NpcDef d, NpcMemory m)
        {
            var q = d.quest;
            if (q.Deliver) S.Consume(q.mat, q.n, false);
            m.quest = 2; m.affinity += 3; m.Note("helped");
            q.give(S);
            var p = PlayerController.Current; if (p) p.health.Init(S.maxHP, Mathf.Min(S.hp, S.maxHP));
            Progression.AddXP(10 + q.n * 2);
            Sfx.Play("victory", 0.6f);
            UIRoot.TitleCard("ENCARGO CUMPLIDO: " + q.title, q.reward);
        }

        /// <summary>The bank (2026-12-07): innkeepers and merchants keep your coins in their strongbox. What is in the bank
        /// is safe: it does not stay with your body when you fall. One account for every town.</summary>
        static void Bank(Villager v, string said)
        {
            var d = v.Def;
            var labels = new List<string>(); var acts = new List<Action>();
            void Opt(string l, Action a) { labels.Add(l); acts.Add(a); }
            void Move(int amount, bool deposit)
            {
                if (amount <= 0) { Sfx.Play("error"); return; }
                if (deposit) { S.coins -= amount; S.bank += amount; } else { S.bank -= amount; S.coins += amount; }
                Sfx.Play("coin", 0.7f);
                SaveSystem.Save(S);
                Bank(v, deposit ? $"Guardadas {amount} monedas. Aquí no te las quita nadie." : $"Aquí tienes {amount} monedas. Cuéntalas.");
            }
            if (S.coins > 0)
            {
                Opt($"Guardar todo ({S.coins})", () => Move(S.coins, true));
                if (S.coins >= 20) Opt($"Guardar la mitad ({S.coins / 2})", () => Move(S.coins / 2, true));
            }
            if (S.bank > 0)
            {
                Opt($"Sacar todo ({S.bank})", () => Move(S.bank, false));
                if (S.bank > 100) Opt("Sacar 100", () => Move(100, false));
            }
            Opt("Volver", () => Show(v, "¿Algo más?"));
            string text = (said != null ? said + " " : "Tu dinero está a salvo conmigo: si caes, lo del banco no se pierde. ")
                        + $"En el banco: {S.bank} · Llevas: {S.coins}";
            WorldUI.Talk(v.portrait, d.name, "Banco", text, labels.ToArray(), acts.ToArray());
        }

        /// <summary>The inn and the general stores buy firewood by the armful (5 coins each).</summary>
        static void SellFirewood(Villager v, Action<string, Action> opt)
        {
            int n = S.InBag("lena");
            if (n <= 0) return;
            var m = CraftDB.Get("lena");
            int each = CraftDB.SellPrice(m, "general");
            opt($"Vender toda la leña ({n} x {each})", () =>
            {
                int have = S.InBag("lena");
                if (have <= 0 || !S.Consume("lena", have, false)) return;
                S.coins += have * each;
                Sfx.Play("sell");
                Show(v, $"¡Leña seca, justo lo que hacía falta para el invierno! Aquí tienes {have * each} monedas.");
            });
        }

        // ------------------------------------------------------------ services
        static void Services(Villager v, NpcDef d, NpcMemory m, Action<string, Action> opt)
        {
            switch (d.service)
            {
                case "smith":
                    opt("Comprar", () => WorldUI.OpenTrade(WorldUI.TradeMode.Buy, d.id));
                    opt("Vender", () => WorldUI.OpenTrade(WorldUI.TradeMode.Sell, d.id));
                    opt("Mejorar equipo", () => WorldUI.OpenTrade(WorldUI.TradeMode.Upgrade, d.id));
                    opt("Reparar", () => WorldUI.OpenTrade(WorldUI.TradeMode.Repair, d.id));
                    break;
                case "shop": opt("Comerciar", () => WorldUI.OpenShop("general", d.id)); opt("Banco", () => Bank(v, null)); SellFirewood(v, opt); break;
                case "herbs": opt("Comprar ingredientes", () => WorldUI.OpenShop("herbs", d.id)); break;
                case "exotic": opt("Comerciar", () => WorldUI.OpenShop("exotic", d.id)); break;
                case "inn":
                    opt("Comer y descansar (10)", () =>
                    {
                        if (S.coins < 10) { Show(v, "Sin monedas no hay sopa, cariño. Vuelve cuando tengas diez."); return; }
                        S.coins -= 10;
                        var p = PlayerController.Current;
                        S.hp = S.maxHP; if (p) { p.health.Init(S.maxHP, S.hp); p.RestoreStamina(); }
                        GameManager.SetRestPoint((Vector2)v.transform.position + Vector2.down * 1.4f, v.gameObject.scene.name);
                        SaveSystem.Save(S);
                        Sfx.Play("eat");
                        Show(v, "¡Aquí tienes! Sopa caliente y pan del día. Descansa: tu cuarto está listo. (Vida y aguante restaurados · partida guardada)");
                    });
                    opt("Comerciar", () => WorldUI.OpenShop("general", d.id));
                    opt("Banco", () => Bank(v, null));
                    SellFirewood(v, opt);
                    break;
                case "healer":
                    opt("Pedir una bendición", () =>
                    {
                        var p = PlayerController.Current;
                        S.hp = S.maxHP; if (p) { p.health.Init(S.maxHP, S.hp); p.RestoreStamina(); Fx.Spawn(FxKind.Heal, p.Body); }
                        Sfx.Play("levelup", 0.6f);
                        Show(v, "Que la luz cierre tus heridas. Ve en paz.");
                    });
                    break;
            }
        }

        /// <summary>What to show over someone's head: 0 nothing, 1 "!" (a job or contract for you), 2 "?" (ready to hand in).</summary>
        public static int Marker(NpcDef d)
        {
            if (d == null) return 0;
            var m = S.npcs.FirstOrDefault(x => x.id == d.id);
            if (m == null) return 1;                                     // never talked to: a job or a contract is waiting
            if ((d.quest != null && Ready(d, m)) || Bounties.Ready(m)) return 2;
            if ((d.quest != null && m.quest == 0) || Bounties.Offering(d, m)) return 1;
            return 0;
        }

        /// <summary>The townsfolk job or contract to track in the HUD: the one ready to hand in first, else the one in progress.</summary>
        public static bool ActiveJob(out string text, out bool ready)
        {
            text = ""; ready = false;
            string progress = null;
            foreach (var d in NpcDB.All)
            {
                var m = S.npcs.FirstOrDefault(x => x.id == d.id);
                if (m == null) continue;
                if (d.quest != null && m.quest == 1)
                {
                    if (Ready(d, m)) { text = $"Entrega a {d.name}"; ready = true; return true; }
                    progress ??= $"{UIRoot.Pretty(d.quest.title)} {Progress(d, m)}/{d.quest.n}";
                }
                if (m.bounty == 1)
                {
                    if (Bounties.Ready(m)) { text = $"Cobra a {d.name}"; ready = true; return true; }
                    progress ??= $"{UIRoot.Pretty(Bounties.Title(m))} {Bounties.Progress(m)}/{m.bountyN}";
                }
            }
            if (progress == null) return false;
            text = progress; return true;
        }

        /// <summary>Every townsfolk job and contract you carry (2026-12-05: they stack in the HUD), the ones ready to hand
        /// in first. Each entry: its text, whether it is ready.</summary>
        public static void ActiveJobs(List<(string text, bool ready)> into)
        {
            into.Clear();
            int firstOpen = 0;
            foreach (var d in NpcDB.All)
            {
                var m = S.npcs.FirstOrDefault(x => x.id == d.id);
                if (m == null) continue;
                if (d.quest != null && m.quest == 1)
                {
                    if (Ready(d, m)) into.Insert(firstOpen++, ($"Entrega a {d.name}: {UIRoot.Pretty(d.quest.title)}", true));
                    else into.Add(($"{UIRoot.Pretty(d.quest.title)} {Progress(d, m)}/{d.quest.n}", false));
                }
                if (m.bounty == 1)
                {
                    if (Bounties.Ready(m)) into.Insert(firstOpen++, ($"Cobra a {d.name}: {UIRoot.Pretty(Bounties.Title(m))}", true));
                    else into.Add(($"{UIRoot.Pretty(Bounties.Title(m))} {Bounties.Progress(m)}/{m.bountyN}", false));
                }
            }
        }

        /// <summary>NPC jobs in progress, for the journal.</summary>
        public static IEnumerable<string> JournalLines()
        {
            foreach (var d in NpcDB.All)
            {
                if (d.quest == null) continue;
                var m = S.npcs.FirstOrDefault(x => x.id == d.id);
                if (m == null || m.quest == 0) continue;
                string mark = m.quest == 2 ? "[X]" : Ready(d, m) ? "[!]" : "[ ]";
                yield return m.quest == 2 ? $"{mark} {d.quest.title} ({d.name.ToUpperInvariant()})"
                                          : $"{mark} {d.quest.title} ({d.name.ToUpperInvariant()}) {Progress(d, m)}/{d.quest.n}";
            }
        }
    }
}
