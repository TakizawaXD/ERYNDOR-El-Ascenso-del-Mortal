using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    public enum MatKind { Herb, Animal, Monster, Mineral, Supply, Healing, Attack, Tool }
    public enum RecipeCat { Healing, Attack, Forge }

    /// <summary>A stack of a material or consumable (saved in the bag / camp storage).</summary>
    [Serializable]
    public class ItemStack
    {
        public string id;
        public int n;
        public ItemStack() { }
        public ItemStack(string id, int n) { this.id = id; this.n = n; }
    }

    /// <summary>Materials and consumables. Icons are cells of Assets/Art/UI/Icons/ui_materials_16x16.png (Tools/ArtGen2/camp.py).</summary>
    public class MatDef
    {
        public string id, name, desc, source;
        public MatKind kind;
        public int icon, price;
        public bool Consumable => kind == MatKind.Healing || kind == MatKind.Attack || kind == MatKind.Tool;
        /// <summary>How many you can carry; the rest goes to the camp storage.</summary>
        public int BagCap => id == "cana" ? 1 : Homestead.IsFood(id) ? 12 : Consumable ? (kind == MatKind.Attack && id.StartsWith("flecha") ? 30 : 6) : 30;
    }

    public class Recipe
    {
        public string id, result, name;
        public int count = 1;
        public RecipeCat cat;
        public (string id, int n)[] needs;
        public string text;
    }

    /// <summary>Everything about crafting: materials, consumables, recipes, forge upgrades (+1..+5) and wear.</summary>
    public static class CraftDB
    {
        public const string Seed = "semilla_dorada";
        static MatDef M(string id, string name, MatKind k, int icon, int price, string desc, string source = "") =>
            new MatDef { id = id, name = name, kind = k, icon = icon, price = price, desc = desc, source = source };

        public static readonly MatDef[] Mats =
        {
            M("hierba", "Hierba curativa", MatKind.Herb, 0, 2, "Hoja fresca que cierra heridas.", "Prados del Valle, Bosque del Oeste y Lago Espejo"),
            M("flor_luna", "Flor de luna", MatKind.Herb, 1, 8, "Solo se abre de noche. Medicina fuerte.", "Bosques y lago, de noche"),
            M("raiz", "Raíz amarga", MatKind.Herb, 2, 4, "Amarga como el pantano. Base de medicinas.", "Pantano Carmesí y Valle"),
            M("seta_roja", "Seta roja", MatKind.Herb, 3, 3, "Venenosa. Útil para bombas.", "Bosque del Oeste y Bosque Corrupto"),
            M("seta_azul", "Seta azul", MatKind.Herb, 4, 5, "Brilla en la oscuridad. Devuelve el aliento.", "Lago Espejo y Pantano"),
            M("carne", "Carne cruda", MatKind.Animal, 5, 3, "Para un buen guiso.", "Jabalíes, animales de granja, orcos y lobos"),
            M("cuero", "Cuero", MatKind.Animal, 6, 5, "Curtido a medias. Sirve para la forja.", "Orcos y goblins (o curte una piel de lobo)"),
            M("colmillo", "Colmillo de orco", MatKind.Monster, 7, 6, "Duro como el acero.", "Orcos"),
            M("limo", "Limo tóxico", MatKind.Monster, 8, 5, "Pegajoso y venenoso.", "Limos tóxicos y monstruos de sangre"),
            M("sangre", "Sangre carmesí", MatKind.Monster, 9, 6, "Aún late.", "Monstruos de sangre"),
            M("ceniza", "Ceniza demoníaca", MatKind.Monster, 10, 7, "Arde sin llama.", "Calaveras ígneas, gólems de lava y criaturas del Monte Ceniza"),
            M("hierro", "Mineral de hierro", MatKind.Mineral, 11, 6, "La base de toda forja.", "Rocas de Picos, Arenas y colinas"),
            M("plata", "Mineral de plata", MatKind.Mineral, 12, 14, "Castiga a los no muertos.", "Picos Nevados y caballeros caídos"),
            M("obsidiana", "Obsidiana", MatKind.Mineral, 13, 25, "Vidrio de volcán, filo perfecto.", "Monte Ceniza"),
            M("nucleo", "Núcleo ígneo", MatKind.Monster, 14, 30, "El corazón de un engendro de magma.", "Engendros de magma"),
            M("tela", "Tela de lino", MatKind.Supply, 15, 4, "Para vendas y mechas.", "Tiendas"),
            M("aceite", "Aceite", MatKind.Supply, 16, 5, "Base de ungüentos y aceites de arma.", "Tiendas"),
            M("frasco", "Frasco vacío", MatKind.Supply, 17, 3, "Para medicinas y tónicos.", "Tiendas"),
            M("cristal", "Cristal de escarcha", MatKind.Mineral, 18, 12, "Frío eterno.", "Picos Nevados y orcos de hielo"),
            M("madera", "Madera seca", MatKind.Supply, 19, 2, "Para flechas y mangos.", "Tiendas y cajas rotas"),

            M("venda", "Venda", MatKind.Healing, 20, 10, "Cura 5 de vida."),
            M("unguento", "Ungüento", MatKind.Healing, 21, 18, "Cura 8 y 4 más poco a poco."),
            M("medicina", "Medicina", MatKind.Healing, 22, 35, "Cura 16 de vida."),
            M("tonico", "Tónico de aguante", MatKind.Healing, 23, 20, "Aguante lleno y recuperación x2 durante 60 s."),
            M("guiso", "Guiso del cazador", MatKind.Healing, 24, 15, "Cura 6, quita 45 de hambre y +25 de aguante máximo 3 min."),
            M("bomba", "Bomba", MatKind.Attack, 25, 20, "Explota: 8 de daño en área."),
            M("bomba_veneno", "Bomba de veneno", MatKind.Attack, 26, 22, "Nube venenosa: daño y veneno en área."),
            M("aceite_fuego", "Aceite ígneo", MatKind.Attack, 27, 25, "Tu arma quema durante 30 golpes."),
            M("aceite_hielo", "Aceite gélido", MatKind.Attack, 28, 25, "Tu arma hiela durante 30 golpes."),
            M("aceite_sagrado", "Aceite bendito", MatKind.Attack, 29, 30, "Tu arma castiga demonios durante 30 golpes."),
            M("flecha_fuego", "Flechas ígneas", MatKind.Attack, 30, 4, "Queman al impactar. Úsalas para cargarlas."),
            M("flecha_veneno", "Flechas venenosas", MatKind.Attack, 31, 4, "Envenenan. Úsalas para cargarlas."),
            M("flecha_plata", "Flechas de plata", MatKind.Attack, 32, 6, "+2 daño y perforan. Úsalas para cargarlas."),
            M("elixir", "Elixir del sabio", MatKind.Healing, 33, 80, "Vida y aguante completos."),
            M("kit_reparar", "Kit de reparación", MatKind.Tool, 34, 30, "Repara el arma equipada a la mitad."),
            // 2026-12-05: a parchment that takes you back to where you last rested (icon: Tools/ArtGen2/mat_icons_return.py)
            // 2026-12-07: found in dungeons and treasure; give it to any villager for one more healing flask (PlayerState.flaskMax)
            M(Seed, "Semilla dorada", MatKind.Supply, 104, 0, "Late con una luz cálida. Dásela a un aldeano y te dará un frasco de curación más."),
            M("regreso", "Volver a la hoguera", MatKind.Tool, 52, 40, "Léelo y vuelves a la última hoguera o cama donde descansaste. No sirve en pleno combate."),
            // 2026-11-28: wood and stone from the world (chop trees, break rocks with your weapon), Hell's fire
            M("lena", "Leña", MatKind.Supply, 35, 3, "Troncos secos. La posada y las tiendas la compran bien. Sirve para construir.", "Tala árboles golpeándolos con tu arma"),
            M("piedra", "Piedra", MatKind.Mineral, 36, 2, "Piedra de cantera. Para construir muros y fogatas.", "Rompe rocas golpeándolas con tu arma"),
            M("pocion_ignifuga", "Poción ignífuga", MatKind.Healing, 38, 45, "Durante 3 minutos el fuego te quema la mitad."),
            M("brasa", "Brasa infernal", MatKind.Monster, 39, 40, "Nunca se apaga. Muy valiosa.", "Demonios del Infierno"),
            // 2026-11-30: the magic classes pay their spells with mana
            M("pocion_mana", "Poción de maná", MatKind.Healing, 40, 20, "Recupera 25 de maná (Mago y Sacerdotisa)."),
            M("pocion_mana_mayor", "Poción de maná mayor", MatKind.Healing, 199, 55, "Recupera 70 de maná (Mago y Sacerdotisa)."),
            // 2026-12-04: every kind of enemy leaves a trophy of its own (icons: Tools/ArtGen2/mat_icons_trophies.py)
            M("hueso", "Hueso", MatKind.Monster, 41, 4, "Seco y pulido por los años. Sirve para mangos y flechas.", "Esqueletos"),
            M("oreja_goblin", "Oreja de goblin", MatKind.Monster, 42, 6, "Prueba de que limpiaste el camino. Se vende bien.", "Goblins"),
            M("ala_murcielago", "Ala de murciélago", MatKind.Monster, 43, 5, "Fina como el papel. Los boticarios la buscan.", "Murciélagos"),
            M("piel_lobo", "Piel de lobo", MatKind.Animal, 44, 9, "Gruesa y cálida. Cúrtela para sacar cuero.", "Guerreros lobo y jinetes goblin"),
            M("cuerno_diablillo", "Cuerno de diablillo", MatKind.Monster, 45, 9, "Pequeño, retorcido y aún tibio.", "Diablillos"),
            M("cuerno_demonio", "Cuerno de demonio", MatKind.Monster, 46, 18, "Pesa como una piedra y huele a azufre. Molido da ceniza.", "Demonios"),
            M("ectoplasma", "Ectoplasma", MatKind.Monster, 47, 12, "Frío y brillante. Se escurre entre los dedos.", "Espectros y liches"),
            M("filacteria", "Fragmento de filacteria", MatKind.Monster, 48, 30, "Un trozo del frasco donde un liche guardaba su alma.", "Liches"),
            M("pagina_prohibida", "Página prohibida", MatKind.Monster, 49, 45, "Escrita con sangre. Mejor no leerla en voz alta.", "El Invocador"),
            M("colmillo_jabali", "Colmillo de jabalí", MatKind.Animal, 51, 10, "Curvo y afilado. Un trofeo de caza que se paga bien.", "Jabalíes del Bosque del Oeste"),
            // 2026-12-07: survival. Fuel and torches for the cold lands, food against hunger (icons: StatusArt.Mat)
            M("combustible", "Combustible", MatKind.Supply, 100, 6, "Brea que arde despacio. Sin ella no hay antorcha.", "Tiendas (o leña y aceite)"),
            M("antorcha", "Antorcha", MatKind.Tool, 101, 16, "Luz y calor 4 min. Te salva del frío y la ventisca."),
            M("carne_asada", "Carne asada", MatKind.Healing, 102, 8, "Quita 35 de hambre."),
            M("racion", "Ración de viaje", MatKind.Healing, 103, 14, "Quita 50 de hambre."),
            // v2.0: woods, seeds, crops, fish and dishes (icons: Tools/ArtGen2/icons2.py)
            M("madera_roble", "Tabla de roble", MatKind.Supply, 200, 4, "Madera para construir suelos, paredes y muebles.", "Robles de los valles"),
            M("madera_pino", "Tabla de pino", MatKind.Supply, 201, 4, "Madera para construir suelos, paredes y muebles.", "Pinos del norte y de las montañas"),
            M("madera_palma", "Tabla de palma", MatKind.Supply, 202, 4, "Madera para construir suelos, paredes y muebles.", "Palmeras de la costa y la selva"),
            M("madera_cerezo", "Tabla de cerezo", MatKind.Supply, 203, 4, "Madera para construir suelos, paredes y muebles.", "Árboles de otoño y cerezos"),
            M("madera_oscura", "Tabla de árbol oscuro", MatKind.Supply, 204, 4, "Madera para construir suelos, paredes y muebles.", "Árboles muertos y corruptos"),
            M("semilla_trigo", "Semillas de trigo", MatKind.Supply, 205, 2, "Plántalas en un huerto (B, pestaña Granja).", "Plantas silvestres y tiendas"),
            M("semilla_zanahoria", "Semillas de zanahoria", MatKind.Supply, 206, 2, "Plántalas en un huerto (B, pestaña Granja).", "Plantas silvestres y tiendas"),
            M("semilla_tomate", "Semillas de tomate", MatKind.Supply, 207, 3, "Plántalas en un huerto (B, pestaña Granja).", "Plantas silvestres y tiendas"),
            M("semilla_maiz", "Semillas de maíz", MatKind.Supply, 208, 3, "Plántalas en un huerto (B, pestaña Granja).", "Plantas silvestres y tiendas"),
            M("semilla_calabaza", "Semillas de calabaza", MatKind.Supply, 209, 4, "Plántalas en un huerto (B, pestaña Granja).", "Plantas silvestres y tiendas"),
            M("trigo", "Trigo", MatKind.Supply, 210, 4, "Harina para el pan.", "Tu huerto"),
            M("calabaza", "Calabaza", MatKind.Supply, 211, 9, "Pesada y dulce. Para sopas.", "Tu huerto"),
            M("zanahoria", "Zanahoria", MatKind.Healing, 212, 4, "Cruda o en ensalada. Se come."),
            M("tomate", "Tomate", MatKind.Healing, 213, 4, "Jugoso. Se come."),
            M("maiz", "Mazorca de maíz", MatKind.Healing, 214, 5, "Recién cogida. Se come."),
            M("manzana", "Manzana", MatKind.Healing, 215, 3, "A veces cae al talar un roble. Se come."),
            M("bayas", "Bayas silvestres", MatKind.Healing, 216, 2, "Dulces y un poco ácidas. Se come."),
            M("trucha", "Trucha", MatKind.Animal, 217, 7, "Pescado fresco. Ásalo o véndelo.", "Pesca con la caña"),
            M("salmon", "Salmón", MatKind.Animal, 218, 10, "Pescado fresco. Ásalo o véndelo.", "Pesca con la caña"),
            M("anguila", "Anguila", MatKind.Animal, 219, 11, "Pescado fresco. Ásalo o véndelo.", "Pesca con la caña"),
            M("pez_hielo", "Pez de hielo", MatKind.Animal, 220, 14, "Pescado fresco. Ásalo o véndelo.", "Pesca con la caña"),
            M("pez_magma", "Pez de magma", MatKind.Animal, 221, 20, "Pescado fresco. Ásalo o véndelo.", "Pesca con la caña"),
            M("pez_dorado", "Pez dorado", MatKind.Animal, 222, 80, "Pescado fresco. Ásalo o véndelo.", "Pesca con la caña"),
            M("pan", "Pan", MatKind.Healing, 223, 12, "Comida: quita hambre y cura."),
            M("ensalada", "Ensalada", MatKind.Healing, 224, 14, "Comida: quita hambre y cura."),
            M("sopa_calabaza", "Sopa de calabaza", MatKind.Healing, 225, 24, "Comida: quita hambre y cura."),
            M("tarta_manzana", "Tarta de manzana", MatKind.Healing, 226, 26, "Comida: quita hambre y cura."),
            M("pescado_asado", "Pescado asado", MatKind.Healing, 227, 18, "Comida: quita hambre y cura."),
            M("estofado_pescado", "Estofado de pescado", MatKind.Healing, 228, 34, "Comida: quita hambre y cura."),
            M("cana", "Caña de pescar", MatKind.Tool, 229, 35, "Junto al agua, pulsa E para lanzar. Cuando pique, pulsa E otra vez.", "Tiendas (o fabrícala)"),
            // v2.0: remedies (Illness) and the herb of each season. The recipes are taught by the doctors (Doctors)
            M("jarabe", "Jarabe de miel", MatKind.Healing, 230, 24, "Cura la gripe y la alergia."),
            M("pomada", "Pomada de raíz", MatKind.Healing, 231, 28, "Cura las heridas infectadas."),
            M("carbon", "Infusión de carbón", MatKind.Healing, 232, 24, "Cura la intoxicación."),
            M("sales", "Sales minerales", MatKind.Healing, 233, 26, "Cura la insolación."),
            M("suero", "Suero antirrábico", MatKind.Healing, 234, 45, "Cura la rabia."),
            M("quinina", "Quinina", MatKind.Healing, 235, 38, "Cura la fiebre del pantano."),
            M("balsamo", "Bálsamo de escarcha", MatKind.Healing, 236, 42, "Cura el mal de ceniza."),
            M("panacea", "Panacea", MatKind.Healing, 237, 160, "Cura todas las enfermedades a la vez."),
            M("flor_cerezo", "Flor de cerezo", MatKind.Herb, 238, 6, "Solo brota en primavera.", "Plantas silvestres, en primavera"),
            M("manzanilla", "Manzanilla", MatKind.Herb, 239, 6, "Solo brota en verano.", "Plantas silvestres, en verano"),
            M("hoja_ambar", "Hoja de ámbar", MatKind.Herb, 240, 6, "Solo cae en otoño.", "Plantas silvestres, en otoño"),
            M("muerdago", "Muérdago", MatKind.Herb, 241, 6, "Solo crece en invierno.", "Plantas silvestres, en invierno"),
            // 2026-12-25: what Hell gives (icons: Tools/ArtGen2/hell_art.py)
            M("azufre", "Azufre", MatKind.Mineral, 242, 9, "Huele a promesa incumplida. Limpia el metal.", "El Infierno: Puertas del Abismo y Lago del Azufre"),
            M("hierro_abismo", "Hierro del abismo", MatKind.Mineral, 243, 34, "No se oxida: rencorea.", "El Infierno: Dite, la Ciudadela Negra y el campo de batalla"),
            M("cristal_demonio", "Cristal demoníaco", MatKind.Mineral, 244, 55, "Late si lo miras fijo.", "El Infierno: Osario, Cementerio y Monte Ignarath"),
            M("flor_ceniza", "Flor de ceniza", MatKind.Herb, 245, 16, "La única planta que crece hacia abajo.", "El Infierno: Bosque Calcinado"),
            M("alma_perdida", "Alma perdida", MatKind.Monster, 246, 0, "Casi no pesa. La moneda de los que ya no tienen bolsillos.", "Jaulas, espectros y eventos del Infierno"),
            M("lingote_infernal", "Lingote infernal", MatKind.Supply, 247, 95, "Dos de hierro del abismo y uno de azufre.", "Ferrán el Quemado, en el Infierno"),
            M("escama_dragon", "Escama de dragón", MatKind.Monster, 248, 220, "Todavía está caliente.", "Ignarath, el dragón del volcán"),
            M("corazon_magma", "Corazón de magma", MatKind.Monster, 249, 260, "Pesa más de lo que debería.", "El Titán de Magma y el General Caído"),
            M("pocion_ascua", "Poción de ascua", MatKind.Healing, 250, 70, "Quita el calor del Infierno, cura 10 y el fuego te quema la mitad durante 5 minutos."),
            M("perla_abisal", "Perla abisal", MatKind.Mineral, 251, 120, "Se oye el mar dentro. O algo que lo imita.", "Tesoros hundidos y remolinos del mar"),
            // what is worn against the weather of Hell (HellGear) and the awning you can carry
            M("eq_casco_magma", "Casco de magma", MatKind.Supply, 252, 420, "Obsidiana forrada de cuero. ÚSALO para ponértelo: fuego, magma y cristales te hacen la mitad."),
            M("eq_mascara_gas", "Máscara de pico", MatKind.Supply, 253, 320, "De los médicos de la peste. ÚSALA para ponértela: gases y ceniza apenas te tocan."),
            M("eq_capa_ceniza", "Capa de ceniza", MatKind.Supply, 254, 360, "ÚSALA para ponértela: ceniza, frío y ácido hacen menos daño."),
            M("eq_botas_volcan", "Botas volcánicas", MatKind.Supply, 255, 380, "ÚSALAS para ponértelas: pisas brasas, magma frío y ácido casi sin notarlo."),
            M("eq_amuleto", "Amuleto de los elementos", MatKind.Supply, 256, 520, "ÚSALO para ponértelo: todos los climas del Infierno te hacen un poco menos."),
            M("eq_escudo_termico", "Escudo térmico", MatKind.Supply, 257, 440, "ÚSALO para ponértelo: para el ácido, los rayos y algo del fuego."),
            M("eq_orbe_frio", "Orbe de escarcha", MatKind.Supply, 258, 480, "ÚSALO para ponértelo: el calor te sube a la mitad de velocidad."),
            M("toldo", "Toldo de pieles", MatKind.Supply, 259, 60, "ÚSALO en el Infierno: levanta un refugio que aguanta 4 minutos. El ácido lo atraviesa."),
            // the farm animals (2026-12-25)
            M("huevo", "Huevo", MatKind.Healing, 260, 4, "Fresco. Se come, aunque asado con pan es otra cosa.", "Gallinas"),
            M("leche", "Leche", MatKind.Healing, 261, 6, "Recién ordeñada. Se bebe.", "Vacas"),
            M("lana", "Lana", MatKind.Supply, 262, 7, "Un vellón limpio. Con dos sale una tela.", "Ovejas"),
            // 2026-12-25: what the Void gives (icons: Tools/ArtGen2/void_art.py, void_items.py)
            M("fragmento_realidad", "Fragmento de realidad", MatKind.Mineral, 263, 60, "Dentro se ve una habitación con la luz encendida.", "El Vacío: lluvias de realidad y Tierras Fragmentadas"),
            M("esencia_vacio", "Esencia del Vacío", MatKind.Monster, 264, 38, "Un frasco lleno. No contiene nada, y pesa.", "El Vacío: hongos, clan de la sombra y tormentas"),
            M("cristal_oscuridad", "Cristal de oscuridad", MatKind.Mineral, 265, 52, "Da sombra incluso a oscuras.", "El Vacío: Bosque de las Sombras Eternas y eclipses"),
            M("nucleo_dimensional", "Núcleo dimensional", MatKind.Mineral, 266, 240, "Está en tu mano y también un poco más allá.", "El Vacío: señores y campeones"),
            M("mineral_abismal", "Mineral abismal", MatKind.Mineral, 267, 70, "Se hunde en cualquier cosa. Incluso en la mesa.", "El Vacío: cráteres, Mar de Oscuridad y Fortaleza"),
            M("residuo_entidad", "Residuo de entidad", MatKind.Monster, 268, 45, "Lo que queda cuando algo deja de haber sido.", "El Vacío: Cementerio de Mundos y sus habitantes"),
            M("farol_bolsillo", "Farol de bolsillo", MatKind.Supply, 269, 80, "ÚSALO en el Vacío: 3 minutos de luz propia. La oscuridad no te toca."),
            M("elixir_vacio", "Elixir de sombra", MatKind.Healing, 270, 120, "Cura 18, devuelve el aliento y apaga la oscuridad que llevas dentro."),
            M("ancla_vacio", "Ancla dimensional", MatKind.Supply, 271, 260, "ÚSALA en el Vacío: vuelves a la última piedra sin nombre en la que descansaste."),
            M("corazon_escarcha", "Corazón de escarcha", MatKind.Mineral, 50, 70, "Late despacio y congela lo que toca.", "El Coloso de Escarcha"),
        };

        static R Rc(string result, int count, RecipeCat cat, params (string, int)[] needs) => new R(result, count, cat, needs);
        public class R { public string result; public int count; public RecipeCat cat; public (string, int)[] needs; public R(string r, int c, RecipeCat k, (string, int)[] n) { result = r; count = c; cat = k; needs = n; } }

        public static readonly Recipe[] Recipes = new[]
        {
            Rc("pan", 1, RecipeCat.Healing, ("trigo", 3)),
            Rc("pan", 2, RecipeCat.Healing, ("trigo", 3), ("huevo", 1), ("leche", 1)),
            Rc("tela", 2, RecipeCat.Attack, ("lana", 2)),
            Rc("ensalada", 1, RecipeCat.Healing, ("tomate", 2), ("zanahoria", 1), ("hierba", 1)),
            Rc("sopa_calabaza", 1, RecipeCat.Healing, ("calabaza", 1), ("zanahoria", 1), ("lena", 1)),
            Rc("tarta_manzana", 1, RecipeCat.Healing, ("manzana", 3), ("trigo", 2), ("bayas", 2)),
            Rc("pescado_asado", 1, RecipeCat.Healing, ("trucha", 1), ("lena", 1)),
            Rc("pescado_asado", 2, RecipeCat.Healing, ("salmon", 1), ("lena", 1)),
            Rc("estofado_pescado", 1, RecipeCat.Healing, ("anguila", 1), ("tomate", 1), ("maiz", 1)),
            Rc("estofado_pescado", 2, RecipeCat.Healing, ("pez_hielo", 1), ("zanahoria", 2), ("lena", 1)),
            Rc("cana", 1, RecipeCat.Attack, ("madera_roble", 2), ("tela", 1), ("hierro", 1)),
            Rc("venda", 1, RecipeCat.Healing, ("tela", 1), ("hierba", 1)),
            Rc("unguento", 1, RecipeCat.Healing, ("hierba", 2), ("aceite", 1)),
            Rc("medicina", 1, RecipeCat.Healing, ("flor_luna", 1), ("raiz", 1), ("frasco", 1)),
            Rc("jarabe", 1, RecipeCat.Healing, ("hierba", 2), ("bayas", 2), ("frasco", 1)),
            Rc("pomada", 1, RecipeCat.Healing, ("raiz", 2), ("aceite", 1)),
            Rc("carbon", 1, RecipeCat.Healing, ("lena", 2), ("frasco", 1)),
            Rc("sales", 1, RecipeCat.Healing, ("piedra", 2), ("seta_azul", 1), ("frasco", 1)),
            Rc("suero", 1, RecipeCat.Healing, ("ala_murcielago", 1), ("flor_luna", 1), ("frasco", 1)),
            Rc("quinina", 1, RecipeCat.Healing, ("raiz", 2), ("limo", 1), ("frasco", 1)),
            Rc("balsamo", 1, RecipeCat.Healing, ("ceniza", 1), ("cristal", 1), ("aceite", 1)),
            Rc("panacea", 1, RecipeCat.Healing, ("flor_cerezo", 1), ("manzanilla", 1), ("hoja_ambar", 1), ("muerdago", 1), ("frasco", 1)),
            Rc("tonico", 1, RecipeCat.Healing, ("seta_azul", 2), ("frasco", 1)),
            Rc("guiso", 1, RecipeCat.Healing, ("carne", 1), ("hierba", 1), ("seta_azul", 1)),
            Rc("elixir", 1, RecipeCat.Healing, ("flor_luna", 2), ("sangre", 1), ("cristal", 1), ("frasco", 1)),
            Rc("bomba", 1, RecipeCat.Attack, ("ceniza", 1), ("aceite", 1), ("tela", 1)),
            Rc("bomba_veneno", 1, RecipeCat.Attack, ("limo", 2), ("seta_roja", 1), ("frasco", 1)),
            Rc("aceite_fuego", 1, RecipeCat.Attack, ("aceite", 1), ("ceniza", 1)),
            Rc("aceite_hielo", 1, RecipeCat.Attack, ("aceite", 1), ("cristal", 1)),
            Rc("aceite_sagrado", 1, RecipeCat.Attack, ("aceite", 1), ("plata", 1), ("flor_luna", 1)),
            Rc("flecha_fuego", 5, RecipeCat.Attack, ("madera", 1), ("ceniza", 1), ("aceite", 1)),
            Rc("flecha_veneno", 5, RecipeCat.Attack, ("madera", 1), ("limo", 1)),
            Rc("flecha_plata", 5, RecipeCat.Attack, ("madera", 1), ("plata", 1)),
            Rc("kit_reparar", 1, RecipeCat.Attack, ("hierro", 2), ("cuero", 1), ("madera", 1)),
            Rc("regreso", 1, RecipeCat.Attack, ("tela", 1), ("lena", 1), ("flor_luna", 1)),
            Rc("pocion_ignifuga", 1, RecipeCat.Healing, ("ceniza", 2), ("cristal", 1), ("frasco", 1)),
            Rc("pocion_mana", 1, RecipeCat.Healing, ("flor_luna", 1), ("seta_azul", 1), ("frasco", 1)),
            Rc("pocion_mana_mayor", 1, RecipeCat.Healing, ("flor_luna", 2), ("cristal", 1), ("plata", 1), ("frasco", 1)),
            Rc("madera", 2, RecipeCat.Attack, ("lena", 1)),
            Rc("combustible", 2, RecipeCat.Attack, ("lena", 1), ("aceite", 1)),
            Rc("antorcha", 1, RecipeCat.Attack, ("madera", 1), ("tela", 1), ("combustible", 1)),
            Rc("carne_asada", 1, RecipeCat.Healing, ("carne", 1), ("lena", 1)),
            Rc("toldo", 1, RecipeCat.Healing, ("cuero", 3), ("lena", 2)),
            Rc("lingote_infernal", 1, RecipeCat.Forge, ("hierro_abismo", 2), ("azufre", 1)),
            Rc("pocion_ascua", 1, RecipeCat.Healing, ("flor_ceniza", 2), ("azufre", 1), ("frasco", 1)),
            Rc("farol_bolsillo", 2, RecipeCat.Attack, ("esencia_vacio", 1), ("cristal", 1), ("hierro", 1)),
            Rc("elixir_vacio", 1, RecipeCat.Healing, ("esencia_vacio", 2), ("residuo_entidad", 1), ("frasco", 1)),
            Rc("ancla_vacio", 1, RecipeCat.Forge, ("mineral_abismal", 2), ("fragmento_realidad", 1)),
            Rc("nucleo_dimensional", 1, RecipeCat.Forge, ("fragmento_realidad", 3), ("cristal_oscuridad", 2), ("esencia_vacio", 2)),
            Rc("racion", 2, RecipeCat.Healing, ("carne", 1), ("hierba", 1), ("tela", 1)),
            Rc("cuero", 2, RecipeCat.Attack, ("piel_lobo", 1)),               // tan a wolf pelt
            Rc("ceniza", 3, RecipeCat.Attack, ("cuerno_demonio", 1)),          // grind a demon horn
        }.Select(r => new Recipe
        {
            id = "r_" + r.result, result = r.result, count = r.count, cat = r.cat, needs = r.needs,
            name = Get(r.result)?.name ?? r.result,
        }).ToArray();

        static Dictionary<string, MatDef> _byId;

        public static MatDef Get(string id)
        {
            if (_byId == null) { _byId = new Dictionary<string, MatDef>(); foreach (var m in Mats) _byId[m.id] = m; }
            return id != null && _byId.TryGetValue(id, out var d) ? d : null;
        }

        public static Recipe RecipeFor(string result) => Recipes.FirstOrDefault(r => r.result == result);

        // ================================================================ forge: upgrade levels +1..+5
        public const int MaxUpgrade = 5;

        /// <summary>Materials and coins to raise an item from level <paramref name="from"/> to from+1.</summary>
        public static (string id, int n)[] UpgradeCost(int from, out int coins)
        {
            switch (from)
            {
                case 0: coins = 20; return new[] { ("hierro", 2), ("cuero", 1) };
                case 1: coins = 40; return new[] { ("hierro", 3), ("colmillo", 2) };
                case 2: coins = 80; return new[] { ("plata", 2), ("hierro", 2) };
                case 3: coins = 140; return new[] { ("plata", 3), ("cristal", 2) };
                default: coins = 220; return new[] { ("obsidiana", 2), ("nucleo", 1), ("plata", 2) };
            }
        }

        /// <summary>Weapons and bows: +1 damage per level. Armour: +1 defense at +1/+3/+5 and +2 life per level.</summary>
        public static int UpgradeDamage(int lvl) => lvl;
        public static int UpgradeDefense(int lvl) => (lvl + 1) / 2;
        public static int UpgradeHP(int lvl) => lvl * 2;

        // ================================================================ wear (durability)
        public static int MaxDurability(ItemDef it) => it == null ? 100 : 80 + (int)it.rarity * 35;

        public static int RepairCost(ItemDef it, int wear) => wear <= 0 ? 0 : Mathf.CeilToInt(wear * (it.price + 40) / 300f) + 2;

        /// <summary>What sells for how much (equipment: a third of the price; materials: their value).</summary>
        public static int SellPrice(ItemDef it) => Mathf.Max(1, it.price / 3);
        public static int SellPrice(MatDef m) => Mathf.Max(1, m.price / 2);

        /// <summary>What a given merchant pays: firewood sells well at the general stores and the inn (stock "general"),
        /// almost nothing elsewhere.</summary>
        public static int SellPrice(MatDef m, string stock) => m.id == "lena" ? (stock == "general" || stock == "inn" ? 5 : 1) : SellPrice(m);

        /// <summary>Material drops by enemy type (id, chance): every kind leaves a trophy of its own (bones, ears, horns...)
        /// plus something of its trade or its land.</summary>
        public static (string id, float chance)[] Drops(string typeId, EnemyKind kind)
        {
            if (CaveForms.Is(typeId)) { var l = new List<(string id, float chance)>(Drops(CaveForms.Base(typeId), kind)); for (int i = 0; i < l.Count; i++) l[i] = (l[i].id, Mathf.Min(1f, l[i].chance * 1.35f)); l.Add(("cristal", CaveForms.IsCrystal(typeId) ? 0.65f : 0.18f)); return l.ToArray(); }      // the deep pays better
            if (BeastDB.Get(typeId) is BeastDB.Row beast) return beast.loot; if (JefeDB.Get(typeId) is JefeDB.Row jefe) return jefe.loot;
            switch (typeId)
            {
                // orcs: meat, hide and their tusks
                case "Orc": return new[] { ("colmillo", 0.45f), ("carne", 0.5f), ("cuero", 0.35f) };
                case "OrcFrost": return new[] { ("colmillo", 0.4f), ("cristal", 0.4f), ("carne", 0.4f) };
                case "OrcDesert": return new[] { ("colmillo", 0.4f), ("cuero", 0.45f), ("hierro", 0.3f) };
                case "OrcCorsair": return new[] { ("colmillo", 0.35f), ("carne", 0.4f), ("tela", 0.4f), ("aceite", 0.3f) };
                case "OrcBerserker": return new[] { ("colmillo", 0.65f), ("cuero", 0.4f), ("carne", 0.4f) };
                case "OrcChieftain": return new[] { ("colmillo", 1f), ("colmillo", 0.6f), ("cuero", 0.6f), ("hierro", 0.5f) };
                // goblins: their ears, and what each one carries
                case "GoblinAxe": return new[] { ("oreja_goblin", 0.6f), ("hierro", 0.25f), ("madera", 0.25f) };
                case "GoblinRider": return new[] { ("oreja_goblin", 0.5f), ("piel_lobo", 0.45f), ("carne", 0.35f) };
                case "GoblinShaman": return new[] { ("oreja_goblin", 0.55f), ("seta_roja", 0.4f), ("raiz", 0.35f), ("flor_luna", 0.15f) };
                case "GoblinViking": return new[] { ("oreja_goblin", 0.55f), ("cuero", 0.4f), ("hierro", 0.25f) };
                // beasts
                case "Bat": return new[] { ("ala_murcielago", 0.75f), ("sangre", 0.15f) };
                case "WolfWarrior": return new[] { ("piel_lobo", 0.6f), ("carne", 0.5f), ("colmillo", 0.25f) };
                case "SlimeGreen": return new[] { ("limo", 0.75f), ("hierba", 0.2f) };
                // the dead: bones, and what the stronger ones were wearing
                case "Skeleton": return new[] { ("hueso", 0.75f), ("hierro", 0.12f) };
                case "SkeletonAxe": return new[] { ("hueso", 0.75f), ("hierro", 0.25f) };
                case "SkeletonSpear": return new[] { ("hueso", 0.75f), ("madera", 0.3f) };
                case "SkeletonWarrior": return new[] { ("hueso", 0.85f), ("hierro", 0.35f), ("plata", 0.12f) };
                case "KnightFallen": return new[] { ("plata", 0.5f), ("hierro", 0.5f), ("hueso", 0.4f), ("tela", 0.3f) };
                // liches: ectoplasm, a shard of their phylactery and a bit of their element
                case "LichFrost": return new[] { ("ectoplasma", 0.5f), ("filacteria", 0.2f), ("cristal", 0.4f) };
                case "LichEmber": return new[] { ("ectoplasma", 0.5f), ("filacteria", 0.2f), ("ceniza", 0.45f) };
                case "LichInferno": return new[] { ("ectoplasma", 0.5f), ("filacteria", 0.25f), ("ceniza", 0.5f), ("obsidiana", 0.15f) };
                case "LichBlood": return new[] { ("ectoplasma", 0.5f), ("filacteria", 0.2f), ("sangre", 0.45f) };
                case "LichSoul": return new[] { ("ectoplasma", 0.6f), ("filacteria", 0.25f), ("flor_luna", 0.35f) };
                // imps: little horns
                case "ImpBlade": return new[] { ("cuerno_diablillo", 0.55f), ("ceniza", 0.3f), ("hierro", 0.15f) };
                case "ImpChain": return new[] { ("cuerno_diablillo", 0.55f), ("ceniza", 0.3f), ("hierro", 0.3f) };
                case "ImpCrossbow": return new[] { ("cuerno_diablillo", 0.55f), ("ceniza", 0.3f), ("madera", 0.35f) };
                case "ImpTrident": return new[] { ("cuerno_diablillo", 0.55f), ("ceniza", 0.3f), ("hierro", 0.2f) };
                case "ImpBladeWar": case "ImpTridentWar": case "ImpCrossbowWar": return new[] { ("cuerno_diablillo", 0.9f), ("hierro_abismo", 0.2f), ("brasa", 0.4f) };
                case "DemonWar": case "DemonAxeWar": case "DemonGreatWar": case "DemonQueenWar": return new[] { ("cuerno_demonio", 0.9f), ("hierro_abismo", 0.4f), ("cristal_demonio", 0.12f) };
                case "HellWarlockWar": return new[] { ("alma_perdida", 0.5f), ("ectoplasma", 0.6f), ("hierro_abismo", 0.25f) };
                case "ImpSwarm": return new[] { ("cuerno_diablillo", 0.35f), ("ceniza", 0.2f) };
                // demons: big horns
                case "Demon": return new[] { ("cuerno_demonio", 0.45f), ("ceniza", 0.45f) };
                case "DemonAxe": return new[] { ("cuerno_demonio", 0.45f), ("ceniza", 0.4f), ("hierro", 0.3f) };
                case "DemonAsh": return new[] { ("cuerno_demonio", 0.35f), ("ceniza", 0.6f), ("obsidiana", 0.25f) };
                case "DemonGreat": return new[] { ("cuerno_demonio", 0.8f), ("ceniza", 0.6f), ("obsidiana", 0.3f) };
                case "DemonLord": case "DemonQueen": return new[] { ("cuerno_demonio", 1f), ("cuerno_demonio", 0.6f), ("obsidiana", 0.5f), ("brasa", 0.3f) };
                case "DemonWraith": return new[] { ("ectoplasma", 0.6f), ("ceniza", 0.35f), ("flor_luna", 0.2f) };
                case EspectroFx.TypeId: case "WispWraith": return new[] { ("ectoplasma", 0.75f), ("hueso", 0.4f), ("flor_luna", 0.25f) };
                case "Devil": return new[] { ("brasa", 1f), ("brasa", 1f), ("obsidiana", 1f), ("cuerno_demonio", 1f) };
                // blood monsters
                case "BloodMonster": return new[] { ("sangre", 0.6f), ("limo", 0.3f) };
                case "BloodMother": return new[] { ("sangre", 1f), ("sangre", 0.7f), ("limo", 0.5f) };
                case "BloodToxic": return new[] { ("limo", 0.7f), ("sangre", 0.25f), ("seta_azul", 0.2f) };
                case "BloodMagma": return new[] { ("nucleo", 0.35f), ("ceniza", 0.4f), ("obsidiana", 0.15f) };
                // fire creatures
                case "FlameSkull": return new[] { ("hueso", 0.5f), ("ceniza", 0.55f), ("obsidiana", 0.15f) };
                case "LavaGolem": return new[] { ("nucleo", 0.3f), ("obsidiana", 0.35f), ("ceniza", 0.4f) };
                case "FireSlug": return new[] { ("ceniza", 0.45f), ("limo", 0.3f) };
                case "LavaSlime": return new[] { ("limo", 0.5f), ("ceniza", 0.45f), ("nucleo", 0.1f) };
                case "KnightSamurai": return new[] { ("hierro", 0.5f), ("tela", 0.4f), ("plata", 0.2f), ("hueso", 0.3f) };
                // bosses with a trophy of their own
                case "Summoner": return new[] { ("pagina_prohibida", 1f), ("ectoplasma", 1f), ("hueso", 1f) };
                case "HellDragon": return new[] { ("escama_dragon", 1f), ("escama_dragon", 1f), ("brasa", 1f) };
                case "VacioArbol": case "VacioEco": case "VacioSepulturero": case "VacioCarcelero": case "VacioLeviatan": case "VacioNadie": return new[] { ("cristal_oscuridad", 1f), ("esencia_vacio", 1f), ("mineral_abismal", 1f) };
                case "HellTitan": return new[] { ("corazon_magma", 1f), ("nucleo", 1f), ("cristal_demonio", 1f) };
                case "HellGeneral": return new[] { ("hierro_abismo", 1f), ("hierro_abismo", 1f), ("cristal_demonio", 1f) };
                case "HellKnightSpear": case "HellKnightShield": return new[] { ("hierro_abismo", 0.18f), ("cuerno_demonio", 0.25f), ("ceniza", 0.35f) };
                case "HellMinotaur": return new[] { ("cuerno_demonio", 0.5f), ("hierro_abismo", 0.25f), ("cuero", 0.4f) };
                case "HellWarlock": return new[] { ("alma_perdida", 0.2f), ("ectoplasma", 0.45f), ("ceniza", 0.35f) };
                case "FrostColossus": return new[] { ("corazon_escarcha", 1f), ("cristal", 1f), ("cristal", 1f) };
            }
            switch (kind)
            {
                case EnemyKind.Orc: return new[] { ("carne", 0.5f), ("cuero", 0.4f), ("colmillo", 0.35f) };
                case EnemyKind.BloodMonster: return new[] { ("sangre", 0.55f), ("limo", 0.3f) };
                default: return new[] { ("ceniza", 0.55f), ("sangre", 0.15f) };
            }
        }

        /// <summary>Gathering spots placed by the builder (same order as Tools/ArtGen2/camp.py GATHER).</summary>
        static Dictionary<int, string> _byIcon;
        /// <summary>The material drawn by an icon number (the v2 icons are files named after the material).</summary>
        public static string IdOfIcon(int icon)
        {
            if (_byIcon == null) { _byIcon = new Dictionary<int, string>(); foreach (var m in Mats) if (!_byIcon.ContainsKey(m.icon)) _byIcon[m.icon] = m.id; }
            return _byIcon.TryGetValue(icon, out var id) ? id : null;
        }

        public static readonly string[] GatherKinds = { "hierba", "flor_luna", "raiz", "seta_roja", "seta_azul", "hierro", "plata", "obsidiana", "cristal", "azufre", "hierro_abismo", "cristal_demonio", "flor_ceniza",
            "fragmento_realidad", "esencia_vacio", "cristal_oscuridad", "nucleo_dimensional", "mineral_abismal", "residuo_entidad" };      // Hell and the Void bring their own drawings

        public static string Describe(MatDef m)
        {
            if (m == null) return "";
            var r = RecipeFor(m.id);
            return m.desc + (string.IsNullOrEmpty(m.source) ? "" : "\nSe encuentra en: " + m.source);
        }
    }
}
