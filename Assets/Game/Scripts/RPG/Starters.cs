using System;
using System.Collections.Generic;
using System.Linq;

namespace WoodsGame
{
    /// <summary>The first missions (2026-12-28): small, near and one for each thing the game can do. A new hero starts with none; they hang from the
    /// board of the village, three at a time, and the great ones come after.</summary>
    public static class Starters
    {
        public const int Enough = 3;
        static int Met(PlayerState s) => s.npcs.Count(n => n.talks > 0);
        public static int Done(PlayerState s) => s.flags.Count(f => f.StartsWith("quest_p"));
        /// <summary>Time for the great missions: a few small ones done, or a hero who already knows the world.</summary>
        public static bool Over(PlayerState s) => Done(s) >= Enough || s.level >= 5 || s.cycle > 0;

        public static IEnumerable<Quests.Quest> Build()
        {
            int i = 0; Quests.Quest Q(string title, string what, string tale, string end, int goal, Func<PlayerState, int> n, string pay, Action<PlayerState> give, Func<PlayerState, UnityEngine.Vector2?> where = null) =>
                new Quests.Quest { id = "p" + i++, title = title, description = what, lore = tale, epilogue = end, goal = goal, progress = n, rewardText = pay, reward = give, where = where, starter = true };
            yield return Q("LEÑA PARA LA HOGUERA", "TALA 3 ÁRBOLES. GOLPÉALOS CON TU ARMA.", "Las noches son frías y el montón de leña, pequeño. Tres troncos bastan. El bosque no los echará de menos.", "Esta noche hay fuego. Y sitio al lado.", 3, s => s.treesCut, "+15 MONEDAS Y 1 VENDA", s => { s.coins += 15; s.Give("venda", 1); });
            yield return Q("CARAS NUEVAS", "HABLA CON 3 VECINOS.", "Aquí todos se conocen menos a ti. Eso se arregla saludando.", "Ya no eres el forastero. Eres el que saluda.", 3, Met, "+15 MONEDAS", s => s.coins += 15);
            yield return Q("EL CAMINO, DESPEJADO", "DERROTA A 5 ENEMIGOS.", "El panadero ya no quiere ir solo al molino. Y sin molino no hay pan.", "El panadero ha vuelto al molino. Mañana habrá pan.", 5, s => s.kills, "+25 MONEDAS Y 1 VENDA", s => { s.coins += 25; s.Give("venda", 1); });
            yield return Q("LO QUE GUARDA UN COFRE", "ABRE 1 COFRE.", "Alguien dejó un cofre y no volvió. Hay quien lo llama tesoro y quien lo llama mudanza.", "Lo que hay dentro es tuyo. La historia de quién lo dejó, no.", 1, s => s.chestsOpened, "+20 MONEDAS", s => s.coins += 20);
            yield return Q("HIERBAS PARA LA CURANDERA", "LLEVA 6 HIERBAS EN LA BOLSA. SALEN DE LOS ARBUSTOS.", "La curandera tiene más enfermos que hierbas. Pide seis y promete enseñarte a no necesitarla.", "«Quédatelas», dice. «Era para ver si sabías distinguirlas».", 6, s => s.InBag("hierba"), "2 VENDAS Y 10 MONEDAS", s => { s.Give("venda", 2); s.coins += 10; });
            yield return Q("MÁS ALLÁ DE LA VALLA", "DESCUBRE 3 REGIONES.", "El mapa de la aldea acaba en la valla. El mundo, no.", "El mapa se te ha quedado pequeño. Buena señal.", 3, s => s.flags.Count(f => f.StartsWith("region_")), "+30 MONEDAS Y 10 FLECHAS", s => { s.coins += 30; s.arrows += 10; });
            yield return Q("TRABAJO HONRADO", "ENTREGA 1 ENCARGO DEL TABLERO.", "Leña, trigo, pescado: el pueblo siempre necesita algo. Y paga.", "Primer sueldo. Se gasta más rápido de lo que se gana.", 1, s => s.jobs.Sum(j => j.n), "+30 MONEDAS", s => s.coins += 30, s => QuestGuide.NearestBoard());
            yield return Q("CON TUS PROPIAS MANOS", "CONSTRUYE 1 COSA (PULSA B).", "Una valla, una silla, lo que sea. Lo importante es poder decir «eso lo hice yo».", "Está un poco torcido. Es perfecto.", 1, s => s.built.Count, "+20 MONEDAS Y 6 DE LEÑA", s => { s.coins += 20; s.Give("lena", 6); });
        }
    }
}
