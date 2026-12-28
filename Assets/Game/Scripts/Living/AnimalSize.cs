using UnityEngine;

namespace WoodsGame
{
    /// <summary>Every animal has its real height beside a person (2026-12-26). A townsperson is 21 pixels and stands for 1.70 m, so a
    /// metre is a little over 12 pixels; each species is measured to the top of its head (or antlers), whatever size it was painted.
    /// Only the smallest ones are a touch bigger than life, or they would be two dots.</summary>
    public static class AnimalSize
    {
        public const float Person = 21f, Metre = Person / 1.7f;
        /// <summary>(height it should have, height of the drawing), in pixels.</summary>
        static (float want, float art) Of(string id)
        {
            switch (id)
            {
                case "cow": case "vaca": return (19, 21);                                  // 1.50 m
                case "sheep": case "oveja": return (12, 16);                               // 0.95
                case "pig": return (11, 15);                                               // 0.85
                case "chicken": case "gallina": return (6, 14);                            // 0.45
                case "boar": return (12, 19); case "snowman": return (18, 25);             // 1.00
                case "penguin": return (10, 22);                                           // 0.80
                case "wolfwhite": case "lobo": return (13, id == "lobo" ? 37 : 21);        // 1.05
                case "cat": case "catgrey": return (6, 18);                                // 0.40
                case "ciervo": return (24, 38);                                            // 1.95 with its antlers
                case "conejo": return (5, 12);                                             // 0.35
                case "zorro": return (7, 23);                                              // 0.55
                case "perro": return (9, 19);                                              // 0.70
                case "caballo": case "m_caballo": return (27, 38);                         // 2.20 to its ears
                // the other mounts are beasts bred to be ridden
                case "m_ciervo": return (27, 38);
                case "m_lobo_terrible": return (21, 37);
                case "m_jabali": return (18, 30);
                // pets
                case "buho": return (7, 21); case "cerdito": return (8, 19); case "dragoncito": return (11, 22); case "hada": return (9, 23); case "lobo_blanco": return (13, 23);
            }
            return (1, 1);
        }
        public static float Scale(string id) { var s = Of(id); return s.want / s.art; }
        public static float Height(string id) => Of(id).want;
    }
}
