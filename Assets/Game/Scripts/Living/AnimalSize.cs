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
                case "wolfwhite": return (13, 21);                                         // 1.05
                case "cat": case "catgrey": return (6, 18);                                // 0.40
                // 2026-12-29: these are drawn at their own size, one pixel of art to one of the game, like the characters (Tools/ArtGen2/monturas_px.py):
                // never paint them big to shrink them here, that is what made their pixels thinner than everybody else's
                case "caballo": case "m_caballo": return Own(26); case "ciervo": case "m_ciervo": return Own(28); case "m_lobo_terrible": return Own(22); case "m_jabali": return Own(19); case "lobo": return Own(17);
                case "conejo": return Own(9); case "zorro": return Own(11); case "perro": return Own(12);
                case "buho": return Own(13); case "cerdito": return Own(11); case "dragoncito": return Own(14); case "hada": return Own(11); case "lobo_blanco": return Own(13);
            }
            return (1, 1);
        }
        static (float, float) Own(float h) => (h, h);
        public static float Scale(string id) { var s = Of(id); return s.want / s.art; }
        public static float Height(string id) => Of(id).want;
    }
}
