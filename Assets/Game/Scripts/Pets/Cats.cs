using UnityEngine;

namespace WoodsGame
{
    /// <summary>The hero's cats (v1.1.0), as saved in PlayerState.cats ("coat|name|scratches"). Up to four; one walks with you.</summary>
    public static class Cats
    {
        public const int Max = 4;
        public const string TamedFlag = "cat_tamed_", Food = "carne", Cooked = "carne_asada";

        static readonly string[] Names = { "Michi", "Bigotes", "Canela", "Luna", "Sombra", "Tigre", "Nube", "Pimienta", "Garfio", "Miel",
                                           "Zarpas", "Copito", "Humo", "Ceniza", "Trufa", "Oliva", "Duque", "Nala", "Simba", "Chispa" };

        public struct Cat { public int coat; public string name; public int scratches; }

        public static int Count => GameManager.State == null ? 0 : GameManager.State.cats.Count;

        public static Cat Get(int i)
        {
            var c = new Cat { coat = 0, name = "Michi" };
            var s = GameManager.State;
            if (s == null || i < 0 || i >= s.cats.Count) return c;
            var parts = s.cats[i].Split('|');
            if (parts.Length > 0) int.TryParse(parts[0], out c.coat);
            if (parts.Length > 1 && parts[1].Length > 0) c.name = parts[1];
            if (parts.Length > 2) int.TryParse(parts[2], out c.scratches);
            return c;
        }

        public static void Put(int i, Cat c)
        {
            var s = GameManager.State;
            if (s == null || i < 0 || i >= s.cats.Count) return;
            s.cats[i] = c.coat + "|" + c.name.Replace("|", "") + "|" + c.scratches;
        }

        public static int Add(int coat)
        {
            var s = GameManager.State;
            string name = Names[Random.Range(0, Names.Length)];
            for (int tries = 0; tries < 8; tries++)
            {
                bool taken = false;
                for (int i = 0; i < s.cats.Count; i++) if (Get(i).name == name) taken = true;
                if (!taken) break;
                name = Names[Random.Range(0, Names.Length)];
            }
            s.cats.Add(coat + "|" + name + "|0");
            return s.cats.Count - 1;
        }

        public static bool HasFood(PlayerState s) => s.InBag(Food) > 0 || s.InBag(Cooked) > 0;
        public static string EatFood(PlayerState s)
        {
            if (s.InBag(Cooked) > 0) { s.Consume(Cooked, 1, false); return Cooked; }
            if (s.InBag(Food) > 0) { s.Consume(Food, 1, false); return Food; }
            return null;
        }
    }
}
