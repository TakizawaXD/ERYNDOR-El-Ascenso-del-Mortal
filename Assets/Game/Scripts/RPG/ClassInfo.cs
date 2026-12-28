using System.Collections.Generic;

namespace WoodsGame
{
    /// <summary>What the class select tells about each class (2026-12-27): what it is good and bad at, and its powers.</summary>
    public static class ClassInfo
    {
        static readonly Dictionary<string, (string[] pros, string[] cons)> T = new Dictionary<string, (string[], string[])>
        {
            ["knight"] = (new[] { "Un punto más en cada nivel", "Sirve para todo y con cualquier arma", "10 técnicas con L: carga, escudo, lluvia de espadas" }, new[] { "No destaca en nada", "Sin magia y sin arco" }),
            ["royal"] = (new[] { "Recibe 1 de daño menos siempre", "La mejor defensa del juego", "Perfecto para desviar y castigar" }, new[] { "Lento", "Poca puntería y pocos críticos" }),
            ["crusader"] = (new[] { "Castiga más a los demonios", "Mucha vida", "La lanza llega lejos" }, new[] { "Lento", "Contra bestias pierde su ventaja" }),
            ["dark"] = (new[] { "El golpe más fuerte", "Cada muerte lo cura", "Con poca vida ruge y los aturde" }, new[] { "Hachazos lentos", "Mala agilidad y mala puntería" }),
            ["merc"] = (new[] { "+50% de monedas y no las pierde al morir", "Trucos con L: trampas, bombas, sobornos", "Roba en pleno combate" }, new[] { "Poca vida y poca defensa", "Sus trucos gastan aguante" }),
            ["mage"] = (new[] { "10 hechizos con L, 4 lo refuerzan", "Ataca de lejos y en grupo", "Hiela, quema y envenena" }, new[] { "Muy frágil de cerca", "Solo usa bastones y depende del maná" }),
            [KnightClass.Maga] = (new[] { "10 hechizos propios: estrellas, rosas, sapos", "Se cura y recupera maná sola", "Duerme y enreda a grupos enteros" }, new[] { "Muy frágil de cerca", "Solo usa bastones y depende del maná" }),
            ["blade"] = (new[] { "La más rápida", "+10% de golpes críticos", "10 técnicas de esgrima con L" }, new[] { "Cada golpe pega poco", "Aguanta pocos golpes" }),
            ["paladin"] = (new[] { "10 plegarias con L que curan y dañan", "La que más vida tiene", "Pociones +50% y se regenera" }, new[] { "Poca fuerza con el arma", "Sin maná pierde sus milagros" }),
            ["ranger"] = (new[] { "9 formas distintas de disparar", "Sus flechas atraviesan", "Saca la cuchilla si se acercan" }, new[] { "Poca fuerza y poca defensa", "Solo dagas, y gasta flechas" }),
            ["samurai"] = (new[] { "+2 de daño con katana", "Su arco samurái lo defiende (L)", "10 técnicas: iai, kiai, cien cortes" }, new[] { "Poca vida y poca defensa", "Pierde mucho sin su katana" }),
        };
        public static string[] Pros(string id) => T.TryGetValue(id, out var x) ? x.pros : new string[0];
        public static string[] Cons(string id) => T.TryGetValue(id, out var x) ? x.cons : new string[0];

        public struct Power { public string name, what, when; public SkillDef skill; }
        /// <summary>The powers of a class: those of its L book, then the moves of its tree.</summary>
        public static List<Power> Powers(string id)
        {
            var l = new List<Power>(); var book = Spellbook.BookOf(id); if (book != null) foreach (var s in book) l.Add(new Power { name = s.name, what = s.what, when = "L · N" + s.level, skill = s.skill });
            foreach (var d in SkillDB.For(KnightClass.Get(id).id)) if (d.kind == SkillKind.Active) l.Add(new Power { name = d.name.ToUpperInvariant(), what = d.desc, when = "H · N" + d.level, skill = d }); return l;
        }
    }
}
