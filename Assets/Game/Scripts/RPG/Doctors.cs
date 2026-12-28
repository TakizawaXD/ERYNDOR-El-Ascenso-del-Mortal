using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The trade of healing (v2.0): eight errands for the doctors. Any doctor gives them and any doctor pays them (except
    /// the letters, which go to another town); each one teaches the recipe of a remedy for good. Afterwards there is a
    /// patient to help every day.</summary>
    public static class Doctors
    {
        public class Job { public string recipe, title, ask, done; public (string id, int n)[] bring; public int kills, elites; public bool letter; }

        public static readonly Job[] Jobs =
        {
            new Job { recipe = "jarabe", title = "TOS EN LA PLAZA", bring = new[] { ("hierba", 4), ("bayas", 2) }, ask = "Media plaza tose y yo no doy abasto. Tráeme hierbas y bayas y te enseño a hacer jarabe.", done = "Miel no tengo, pero las bayas engañan. Mira bien cómo lo hago." },
            new Job { recipe = "pomada", title = "HERIDAS SUCIAS", bring = new[] { ("raiz", 3), ("aceite", 2) }, ask = "Los guardias vuelven con cortes llenos de barro. Con raíz amarga y aceite no pierden el brazo.", done = "Fina, sin grumos. Ya sabes salvar un brazo." },
            new Job { recipe = "carbon", title = "EL POZO ENVENENADO", kills = 15, ask = "Algo muere en los caminos y ensucia el agua. Acaba con quince criaturas y el pozo se aclarará solo.", done = "Hoy no ha venido nadie doblado de dolor. Esto se hace con leña quemada: atiende." },
            new Job { recipe = "sales", title = "UNA CARTA ENTRE MÉDICOS", letter = true, ask = "Un colega de otro pueblo guarda la receta de las sales. Llévale mi carta. No la leas: tiene mala letra y peores bromas.", done = "¡Ja! Sigue igual. Toma, esta es la receta que pide." },
            new Job { recipe = "suero", title = "ESPUMA EN LA BOCA", bring = new[] { ("ala_murcielago", 4), ("colmillo", 2) }, ask = "Un perro ha mordido a tres niños. Necesito alas de murciélago y colmillos, y los necesito hoy.", done = "Los tres dormirán en su cama. Aprende esto y no lo olvides." },
            new Job { recipe = "quinina", title = "LA FIEBRE TIENE DUEÑO", elites = 3, ask = "Donde acampan los enemigos poderosos nadie seca los charcos. Derrota a tres.", done = "La fiebre baja. Amarga como una deuda, pero funciona." },
            new Job { recipe = "balsamo", title = "PULMONES DE CENIZA", bring = new[] { ("ceniza", 5), ("cristal", 2) }, ask = "Los mineros del sur escupen negro. La misma ceniza, con cristal de escarcha, les limpia el pecho.", done = "Respira hondo. ¿Notas el frío? Así sabes que está bien hecho." },
            new Job { recipe = "panacea", title = "LAS CUATRO ESTACIONES", bring = new[] { ("flor_cerezo", 1), ("manzanilla", 1), ("hoja_ambar", 1), ("muerdago", 1) }, ask = "Mi maestra murió buscando la panacea. Solo le faltó tiempo: una hierba de cada estación. A ti te sobra un año.", done = "Una hierba por estación, y todas a la vez en el mismo frasco. Lo has conseguido tú." },
        };

        public static bool Knows(string item) { for (int i = 0; i < Jobs.Length; i++) if (Jobs[i].recipe == item) return GameManager.State != null && GameManager.State.docStep > i; return true; }
        public static Job Now(PlayerState s) => s.docStep < Jobs.Length ? Jobs[s.docStep] : null;
        static string Mat(string id) => CraftDB.Get(id).name.ToLowerInvariant();
        public static string List((string id, int n)[] b) => string.Join(", ", b.Select(x => $"{x.n} de {Mat(x.id)}"));

        public static string What(Job j, PlayerState s)
        {
            if (j.letter) return "Lleva la carta a un médico de otro pueblo.";
            if (j.kills > 0) return $"Derrota a {j.kills} enemigos ({Mathf.Clamp(s.kills - s.docBase, 0, j.kills)}/{j.kills}).";
            if (j.elites > 0) return $"Derrota a {j.elites} enemigos poderosos ({Mathf.Clamp(s.eliteKills - s.docBase, 0, j.elites)}/{j.elites}).";
            return "Trae " + List(j.bring) + ".";
        }

        public static bool Ready(Job j, PlayerState s, string town) => s.docOn && (j.letter ? town != s.docTown : j.kills > 0 ? s.kills - s.docBase >= j.kills : j.elites > 0 ? s.eliteKills - s.docBase >= j.elites : j.bring.All(b => s.InBag(b.id) >= b.n));

        public static void Accept(string town) { var s = GameManager.State; var j = Now(s); if (j == null) return; s.docOn = true; s.docTown = town; s.docBase = j.elites > 0 ? s.eliteKills : s.kills; Sfx.Play("page"); GameManager.AutoSave(false, true); }

        public static bool Finish(string town)
        {
            var s = GameManager.State; var j = Now(s); if (j == null || !Ready(j, s, town)) return false;
            if (j.bring != null) foreach (var (id, n) in j.bring) s.Consume(id, n, false);
            s.docStep++; s.docOn = false; s.Give(j.recipe, 2);
            Quests.Refresh(); GameManager.AutoSave(false, true); return true;
        }

        // ------------------------------------------------------------ the patient of the day, once the eight are done
        public static (string item, int n, int pay) Patient(PlayerState s) { var j = Jobs[(s.day * 5 + s.worldSeed) % (Jobs.Length - 1)]; int n = 1 + s.day % 2; return (j.recipe, n, Mathf.RoundToInt(CraftDB.Get(j.recipe).price * n * 2.5f) + 10 * s.level / 2); }

        public static IEnumerable<Quests.Quest> Build()
        {
            for (int i = 0; i < Jobs.Length; i++)
            {
                int k = i; var j = Jobs[i]; int gold = 60 + 45 * i;
                yield return new Quests.Quest
                {
                    id = "h" + i, title = j.title, chain = "EL OFICIO DE CURAR " + (i + 1) + "/8", lore = j.ask, epilogue = j.done,
                    description = (j.letter ? "LLEVA LA CARTA A UN MÉDICO DE OTRO PUEBLO." : j.kills > 0 ? $"DERROTA A {j.kills} ENEMIGOS Y VUELVE CON UN MÉDICO." : j.elites > 0 ? $"DERROTA A {j.elites} ENEMIGOS PODEROSOS Y VUELVE CON UN MÉDICO." : "TRAE A UN MÉDICO " + List(j.bring).ToUpperInvariant() + ".") + " HAY UNO EN CADA PUEBLO.",
                    progress = s => s.docStep > k ? 1 : 0, rewardText = $"RECETA: {CraftDB.Get(j.recipe).name.ToUpperInvariant()} · +{gold} MONEDAS", reward = s => s.coins += gold,
                    visible = s => s.docStep > k || s.docStep == k && s.docOn, where = s => Doctor.Nearest(j.letter ? s.docTown : null),
                };
            }
        }
    }
}
