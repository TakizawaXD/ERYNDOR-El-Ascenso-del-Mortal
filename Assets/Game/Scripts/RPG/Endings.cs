using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>How the story ends (v2.0). When the Devil falls his throne is empty and you decide. What you did before opens
    /// the choices: the ten fragments of the crown, the people of your base, the folk you helped. The epilogue remembers it.</summary>
    public static class Endings
    {
        public class Def { public string id, name, choice, need, tale; public Func<PlayerState, bool> open; }

        static int Helped(PlayerState s) => s.npcs.Count(n => n.quest == 2) + s.npcs.Sum(n => n.bountiesDone);
        static bool Crown(PlayerState s) => s.Has("quest_c9");

        public static readonly Def[] All =
        {
            new Def { id = "alba", name = "El alba", choice = "Sellar el trono y volver", need = "Derrota al Diablo.", open = s => true,
                tale = "Empujas el trono al río de lava y cierras la puerta desde fuera. Arriba amanece. Nadie sabe tu nombre todavía, pero esta noche no se apaga ninguna vela." },
            new Def { id = "trono", name = "El nuevo Diablo", choice = "Sentarte en el trono", need = "Derrota al Diablo.", open = s => true,
                tale = "El trono está caliente y es de tu talla. Los demonios se arrodillan. Uno te acerca un contrato con el nombre en blanco. Prometes que contigo será distinto. El anterior también lo prometió." },
            new Def { id = "corona", name = "La corona entera", choice = "Ponerte la corona de los diez", need = "Reúne los diez fragmentos de la corona.", open = Crown,
                tale = "Los diez fragmentos se cierran sobre tu frente y el reino vuelve a tener quien lo mande. Reinas cien años. Luego otros cien. Una mañana comprendes por qué aquellos reyes ya no sonreían." },
            new Def { id = "pacto", name = "El pacto roto", choice = "Romper la corona y soltar a los reyes", need = "Los diez fragmentos, y haber ayudado cinco veces a la gente de los pueblos.", open = s => Crown(s) && Helped(s) >= 5,
                tale = "Partes la corona contra el trono. Diez reyes se levantan, te dan las gracias por su nombre y se van a dormir por fin. En el castillo de Valtherion una niña deja de esperar. El mundo vuelve a ser mortal, y por eso vuelve a tener prisa por vivir." },
            new Def { id = "hogar", name = "Una casa con luz", choice = "Volver a tu casa, donde te esperan", need = "Tres vecinos en tu base.", open = s => s.settlers.Count >= 3,
                tale = "Dejas la espada junto al trono y subes despacio. Desde el camino se ve tu ventana encendida. Han hecho cena y han puesto un plato de más, como todas las noches. Nadie te pregunta qué hiciste. Te preguntan si tienes hambre." },
        };
        public static Def Get(string id) => All.FirstOrDefault(d => d.id == id);
        public static bool Pending(PlayerState s) => s != null && s.Has(Souls.DevilFlag) && string.IsNullOrEmpty(s.ending);

        static Action _after;
        /// <summary>The empty throne: every road that your deeds have opened.</summary>
        public static void Offer(Action after)
        {
            _after = after; var s = GameManager.State; var opts = new List<string>(); var acts = new List<Action>();
            foreach (var d in All) if (d.open(s)) { var dd = d; opts.Add(d.choice); acts.Add(() => Confirm(dd)); }
            int shut = All.Length - opts.Count;
            WorldUI.Choice("El trono vacío", "El Diablo ha caído y su trono está libre. Lo que hagas ahora será el final de esta historia." + (shut > 0 ? $"\nHay {shut} caminos que tus actos no han abierto." : ""), opts.ToArray(), acts.ToArray());
        }

        static void Confirm(Def d) => WorldUI.Choice(d.name, "¿Es así como quieres que acabe?", new[] { d.choice, "Pensarlo otra vez" }, new Action[] { () => Close(d), () => Offer(_after) });

        static void Close(Def d)
        {
            var s = GameManager.State; s.ending = d.id; if (!s.endings.Contains(d.id)) s.endings.Add(d.id);
            GameManager.State.Set("victory"); SaveSystem.Save(s); Sfx.Jingle("victory");
            Page(d, Pages(d, s), 0);
        }

        /// <summary>The epilogue: the ending, then what became of everything you touched.</summary>
        public static List<string> Pages(Def d, PlayerState s)
        {
            var l = new List<string> { d.tale }; var deeds = new List<string>();
            deeds.Add(Helped(s) >= 5 ? "En los pueblos cuentan tu historia, y casi todo es verdad." : Helped(s) > 0 ? "En algún pueblo alguien recuerda que un día le echaste una mano." : "En los pueblos hablan de alguien que pasó sin detenerse.");
            deeds.Add(s.settlers.Count > 0 ? $"En tu base viven {s.settlers.Count} {(s.settlers.Count == 1 ? "vecino" : "vecinos")}, y ya discuten por el huerto." : s.built.Count > 0 ? "Tu casa sigue en pie, con el fuego apagado." : "Nunca tuviste una casa a la que volver.");
            if (s.siegesWon > 0) deeds.Add($"Los saqueadores dejaron de venir. {(s.siegesWon == 1 ? "Una noche les bastó." : s.siegesWon + " noches les bastaron.")}");
            l.Add(string.Join(" ", deeds)); deeds.Clear();
            int crowns = 0; for (int i = 0; i < 10; i++) if (s.Has("quest_c" + i)) crowns++;
            deeds.Add(crowns == 10 ? "Los diez castillos están en silencio." : crowns > 0 ? $"{10 - crowns} castillos siguen con la luz encendida y nadie vivo dentro." : "Los diez castillos siguen esperando a sus reyes.");
            if (Summoning.Cursed) deeds.Add("La voz del Invocador aún te habla algunas noches. A veces le contestas.");
            if (!string.IsNullOrEmpty(s.pet) || s.cats.Count > 0) deeds.Add("Quien te siguió hasta el Infierno duerme ahora a los pies de tu cama.");
            l.Add(string.Join(" ", deeds)); return l;
        }

        static void Page(Def d, List<string> pages, int i)
        {
            bool last = i >= pages.Count - 1;
            WorldUI.Choice(d.name, pages[i], new[] { last ? "Fin" : "Seguir" }, new Action[] { () => { if (last) { WorldUI.CloseAll(); var a = _after; _after = null; a?.Invoke(); } else Page(d, pages, i + 1); } });
        }
    }
}
