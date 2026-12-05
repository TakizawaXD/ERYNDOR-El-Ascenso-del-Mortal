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
        public int BagCap => Consumable ? (kind == MatKind.Attack && id.StartsWith("flecha") ? 30 : 6) : 30;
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
            M("guiso", "Guiso del cazador", MatKind.Healing, 24, 15, "Cura 6 y +25 de aguante máximo durante 3 min."),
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
            M("regreso", "Volver a la hoguera", MatKind.Tool, 52, 40, "Léelo y vuelves a la última hoguera o cama donde descansaste. No sirve en pleno combate."),
            // 2026-11-28: wood and stone from the world (chop trees, break rocks with your weapon), Hell's fire
            M("lena", "Leña", MatKind.Supply, 35, 3, "Troncos secos. La posada y las tiendas la compran bien. Sirve para construir.", "Tala árboles golpeándolos con tu arma"),
            M("piedra", "Piedra", MatKind.Mineral, 36, 2, "Piedra de cantera. Para construir muros y fogatas.", "Rompe rocas golpeándolas con tu arma"),
            M("pocion_ignifuga", "Poción ignífuga", MatKind.Healing, 38, 45, "Durante 3 minutos el fuego te quema la mitad."),
            M("brasa", "Brasa infernal", MatKind.Monster, 39, 40, "Nunca se apaga. Muy valiosa.", "Demonios del Infierno"),
            // 2026-11-30: the magic classes pay their spells with mana
            M("pocion_mana", "Poción de maná", MatKind.Healing, 40, 20, "Recupera 25 de maná (Mago y Sacerdotisa)."),
            M("pocion_mana_mayor", "Poción de maná mayor", MatKind.Healing, 40, 55, "Recupera 70 de maná (Mago y Sacerdotisa)."),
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
            M("corazon_escarcha", "Corazón de escarcha", MatKind.Mineral, 50, 70, "Late despacio y congela lo que toca.", "El Coloso de Escarcha"),
        };

        static R Rc(string result, int count, RecipeCat cat, params (string, int)[] needs) => new R(result, count, cat, needs);
        public class R { public string result; public int count; public RecipeCat cat; public (string, int)[] needs; public R(string r, int c, RecipeCat k, (string, int)[] n) { result = r; count = c; cat = k; needs = n; } }

        public static readonly Recipe[] Recipes = new[]
        {
            Rc("venda", 1, RecipeCat.Healing, ("tela", 1), ("hierba", 1)),
            Rc("unguento", 1, RecipeCat.Healing, ("hierba", 2), ("aceite", 1)),
            Rc("medicina", 1, RecipeCat.Healing, ("flor_luna", 1), ("raiz", 1), ("frasco", 1)),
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
                case "ImpSwarm": return new[] { ("cuerno_diablillo", 0.35f), ("ceniza", 0.2f) };
                // demons: big horns
                case "Demon": return new[] { ("cuerno_demonio", 0.45f), ("ceniza", 0.45f) };
                case "DemonAxe": return new[] { ("cuerno_demonio", 0.45f), ("ceniza", 0.4f), ("hierro", 0.3f) };
                case "DemonAsh": return new[] { ("cuerno_demonio", 0.35f), ("ceniza", 0.6f), ("obsidiana", 0.25f) };
                case "DemonGreat": return new[] { ("cuerno_demonio", 0.8f), ("ceniza", 0.6f), ("obsidiana", 0.3f) };
                case "DemonLord": case "DemonQueen": return new[] { ("cuerno_demonio", 1f), ("cuerno_demonio", 0.6f), ("obsidiana", 0.5f), ("brasa", 0.3f) };
                case "DemonWraith": return new[] { ("ectoplasma", 0.6f), ("ceniza", 0.35f), ("flor_luna", 0.2f) };
                case "WispWraith": return new[] { ("ectoplasma", 0.75f), ("hueso", 0.4f), ("flor_luna", 0.25f) };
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
        public static readonly string[] GatherKinds = { "hierba", "flor_luna", "raiz", "seta_roja", "seta_azul", "hierro", "plata", "obsidiana", "cristal" };

        public static string Describe(MatDef m)
        {
            if (m == null) return "";
            var r = RecipeFor(m.id);
            return m.desc + (string.IsNullOrEmpty(m.source) ? "" : "\nSe encuentra en: " + m.source);
        }
    }
}
