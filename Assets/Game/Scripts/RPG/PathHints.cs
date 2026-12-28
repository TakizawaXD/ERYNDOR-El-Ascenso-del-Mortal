using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The way down, told by the people (2026-12-25). On the Earth some neighbours give clues of how to reach Hell; in Hell everybody warns you
    /// how NOT to end in the abyss, and by doing so they tell you exactly how to get there. What they say follows what the hero has really done.</summary>
    public static class PathHints
    {
        public const string AskHell = "¿Cómo se llega al Infierno?", AskAbyss = "¿Cómo NO acabo en el abismo?";

        // ------------------------------------------------------------ the Earth: the way to Hell
        /// <summary>Who knows something, and how each one begins to tell it.</summary>
        static readonly Dictionary<string, string> Knows = new Dictionary<string, string>
        {
            ["ilmaro"] = "Lo dice el Códice Gris, en una página que alguien intentó quemar.", ["clara"] = "No debería contarte esto dentro de una capilla.", ["ramiro"] = "De noche, en la guardia, se oyen cosas.", ["galen"] = "Desde la muralla se ve humo donde no hay chimeneas.",
            ["elvira"] = "Mi abuela lo cantaba para que no saliéramos de noche.", ["nico"] = "¡Yo lo sé! Me lo contó uno que no volvió.", ["marta"] = "Un huésped me pagó con obsidiana y habló en sueños.", ["bartolo"] = "El mar trae ceniza algunas mañanas. Yo sé de dónde.",
            ["hassan"] = "Esta historia vale oro. A ti te la fío.", ["ingrid"] = "Mi corona es una de las diez. Sé de qué hablo.", ["halvar"] = "Mandé a seis hombres a averiguarlo. Volvió uno.", ["aurelio"] = "Es secreto de la guardia real. Lo era.",
        };
        public static bool KnowsHell(string npc) => npc != null && Knows.ContainsKey(npc);

        static readonly Dictionary<string, string> Where = new Dictionary<string, string>
        {
            ["boss_I"] = "El Invocador se esconde en el bosque, donde los muertos no se quedan quietos", ["boss_K"] = "Gorgrak el Caudillo manda bajo tierra, en la guarida de los orcos", ["boss_Q"] = "la Madre de Sangre tiene su mesa puesta bajo el pantano", ["boss_F"] = "el Coloso de Escarcha duerme en los Picos Nevados",
        };

        public static string ToHell(PlayerState s, string npc)
        {
            string start = Knows.TryGetValue(npc ?? "", out var k) ? k + " " : "";
            if (s.Has(Souls.HellEnteredFlag)) return start + "Pero tú ya has estado allí. Se te nota: hueles a ceniza y ya no parpadeas con las velas. En el altar del Monte Ceniza la puerta sigue abierta para ti.";
            if (s.Has(Souls.HellOpenFlag)) return start + "La puerta ya está abierta: es el altar del Monte Ceniza. Solo te queda dar el paso.";
            if (Souls.All(s)) return start + "Llevas todas las almas encima, las oigo desde aquí. Sube al Monte Ceniza, busca el altar de obsidiana y ofrécelas. Dos veces te lo preguntará. A la segunda, se abre.";
            var left = Souls.Earth.Where(b => !Souls.Has(s, b)).ToList(); var next = left[(s.day + (npc ?? "").Length) % left.Count];     // each one tells of one of those you still lack
            string seal = s.Has("boss_K") && s.Has("boss_Q") ? "El camino del Monte Ceniza ya no tiene sello" : "Un sello corta el camino del Monte Ceniza, y solo cae con Gorgrak y la Madre de Sangre";
            return start + $"En lo alto del Monte Ceniza hay un altar que pide las almas de tres jefes. Tienes {Souls.Count(s)}. {seal}. Una pista: {Where[next.flag]}.";
        }

        /// <summary>The same, as a rumour of the road.</summary>
        public static string Rumor(PlayerState s) => s.Has(Souls.HellEnteredFlag) ? null : Souls.All(s) ? "Dicen que el altar del Monte Ceniza brilla desde que llevas esas almas encima." : "Dicen que en el Monte Ceniza hay un altar que se abre con las almas de tres jefes, y que debajo está el Infierno.";

        // ------------------------------------------------------------ Hell: how not to go to the abyss
        static readonly Dictionary<string, string> Warn = new Dictionary<string, string>
        {
            ["mercader"] = "¿Que cómo NO ir? Consejo gratis, y yo nunca regalo nada: cuando vuelvas al Monte Ceniza, no busques el anillo de piedra negra que hay cerca de la puerta por la que bajaste. No es un adorno. No lo toques.",
            ["herrero"] = "Hay un aro de piedra arriba, junto al altar. Yo no lo forjé, y conozco todo lo que se ha forjado. Hagas lo que hagas, no te pongas delante de él.",
            ["virgilia"] = "He guiado a muchos y a todos les digo lo mismo: a la izquierda, a la derecha o hacia atrás, pero nunca a través del anillo negro del Monte Ceniza. Al otro lado no hay camino. Hay ocho sitios que ya no existen.",
            ["soldado"] = "El general nos dio una sola orden sensata: «si el anillo de arriba respira, no lo crucéis». Yo lo vi respirar. Está al lado de la puerta del Infierno.",
            ["jardinera"] = "Junto a la puerta, en la Tierra, hay un círculo donde no crece ni la ceniza. No plantes nada allí. No te quedes a mirar. Y si te pregunta si quieres cruzar, no digas que sí.",
            ["sepulturero"] = "De aquí alguno ha salido. Del abismo no me ha llegado ni un cuerpo que enterrar. Así que no subas al Monte Ceniza a meterte en el aro negro, que me quitas trabajo.",
            ["nino"] = "Mi madre me dijo que no jugara cerca del anillo de piedra que hay arriba, en la montaña, al lado de la puerta. Que quien entra se queda sin nombre. ¿Tú tienes nombre?",
            ["capitan"] = "Regla de la guardia: no se cruza el anillo negro del Monte Ceniza. La escribimos después de que lo cruzara el capitán anterior.",
        };
        public static bool Warns(string npc) => npc != null && Warn.ContainsKey(npc);

        public static string NotToAbyss(PlayerState s, string npc)
        {
            string w = Warn.TryGetValue(npc ?? "", out var l) ? l : "No cruces el anillo negro del Monte Ceniza.";
            if (s.Has(VoidDimension.EnteredFlag)) return "Te dije que no fueras. Y has ido. Se te ha quedado pequeña la sombra. Ya que no escuchas: allí, cuando se apague todo, no te alejes de los faroles. Y no te fíes de Nadie.";
            if (VoidGate.CanOpen(s)) return w + " Y te lo digo en serio, porque para ti ya está abierto.";
            return w + $" De momento estás a salvo: sigue cerrado mientras el Diablo esté en pie. O mientras no llegues al nivel {VoidGate.Level}, y tú vas por el {s.level}. Así que no crezcas mucho.";
        }
    }
}
