using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The Earth's bestiary (user, 2026-12-25): 46 creatures drawn by Tools/CharAnim/bestias.py, from the plain beasts of the first
    /// valleys (tier 1) to the horrors of the last lands (tier 5). One row says everything: what it is, where it lives, how it thinks and what it leaves.
    /// The builder, the spawner, the skills, the loot, the illnesses and the castles all read it from here.</summary>
    public static class BeastDB
    {
        [System.Flags] public enum Way { None = 0, Stalk = 1, Nest = 2, Land = 4, Help = 8, Still = 16 }
        public class Row
        {
            public string id, name, day, night, under, illness; public int tier, hp, dmg, xp; public EnemyKind kind; public AIProfile ai; public float speed, aggro, reach; public bool ranged; public Way way; public Color glow; public (string, float)[] loot; public Mutation.Kind[] mutations;
        }
        static readonly Color No = Color.clear, Gr = new Color(0.45f, 1f, 0.4f), Vi = new Color(0.75f, 0.45f, 1f), Rd = new Color(1f, 0.25f, 0.2f), Ic = new Color(0.55f, 0.88f, 1f), Em = new Color(1f, 0.5f, 0.15f), Go = new Color(1f, 0.82f, 0.4f);
        const Mutation.Kind Cor = Mutation.Kind.Corrupto, Alf = Mutation.Kind.Alfa, Anc = Mutation.Kind.Ancestral, Col = Mutation.Kind.Colosal, Vor = Mutation.Kind.Voraz, San = Mutation.Kind.Sanguinario, Vol = Mutation.Kind.Volcanico, Gla = Mutation.Kind.Glacial;
        const EnemyKind O = EnemyKind.Orc, D = EnemyKind.Demon, B = EnemyKind.BloodMonster;
        static (string, float)[] L(params object[] p) { var r = new (string, float)[p.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = ((string)p[i * 2], System.Convert.ToSingle(p[i * 2 + 1])); return r; }
        static Mutation.Kind[] M(params Mutation.Kind[] k) => k;
        /// <summary>day / night: region letters; under: caves, dungeons and castles.</summary>
        static Row N(int tier, string id, string name, EnemyKind kind, AIProfile ai, int hp, int dmg, float speed, float aggro, int xp, string day, string night, string under, Way way, Color glow, string illness, (string, float)[] loot, Mutation.Kind[] mut, float reach = 1f, bool ranged = false) =>
            new Row { tier = tier, id = id, name = name, kind = kind, ai = ai, hp = hp, dmg = dmg, speed = speed, aggro = aggro, xp = xp, day = day, night = night, under = under, way = way, glow = glow, illness = illness, loot = loot, mutations = mut, reach = reach, ranged = ranged };

        public static readonly Row[] All =
        {
            // 1-10: what a beginner should meet
            N(1, "RataGigante", "RATA GIGANTE", B, AIProfile.Pack, 5, 1, 2.8f, 4.5f, 2, "a", "abi", "v", Way.Help, No, "peste", L("carne", .4f, "cuero", .2f), M(Alf)),
            N(1, "Escarabajo", "ESCARABAJO CORNUDO", O, AIProfile.Charger, 8, 1, 2.2f, 4f, 3, "abP", "", "v", Way.Land, No, "", L("piedra", .3f, "limo", .3f), M(Anc)),
            N(1, "AvispaDorada", "AVISPA DORADA", D, AIProfile.Skirmisher, 5, 1, 3.3f, 5.5f, 3, "bP", "", "", Way.Nest, No, "ponzona", L("limo", .3f, "hierba", .4f), M(Alf)),
            // 11-25: they hunt
            N(2, "SapoVenenoso", "SAPO VENENOSO", B, AIProfile.Ambusher, 14, 2, 2.4f, 5f, 8, "V+^", "V+^", "W", Way.Still, No, "ponzona", L("limo", .7f, "seta_azul", .3f), M(Cor, Vor)),
            N(2, "LoboSarnoso", "LOBO SARNOSO", O, AIProfile.Pack, 12, 3, 3.2f, 7f, 8, "0d", "09jd", "", Way.Help, No, "peste", L("piel_lobo", .4f, "hueso", .4f, "carne", .3f), M(Alf, Cor, San)),
            N(2, "Carronera", "CARROÑERA", O, AIProfile.Pack, 15, 3, 3.1f, 7f, 9, "*", "P*0", "", Way.Help | Way.Stalk, No, "putrefaccion", L("carne", .6f, "hueso", .5f, "cuero", .3f), M(Alf, Vor)),
            N(2, "PanteraSombra", "PANTERA DE LAS SOMBRAS", O, AIProfile.Skirmisher, 14, 4, 3.7f, 8f, 11, "Y", "Y0*", "", Way.Stalk, Vi, "laceracion", L("cuero", .6f, "colmillo", .4f), M(Alf, San)),
            N(2, "MantisCerezo", "MANTIS DEL CEREZO", O, AIProfile.Duelist, 13, 4, 2.9f, 6.5f, 10, "9%", "9", "", Way.Still, No, "hemorragia", L("flor_cerezo", .4f, "flor_luna", .3f), M(Anc, San), 1.3f),
            N(2, "Engendro", "ENGENDRO SANGUINO", B, AIProfile.Skirmisher, 14, 4, 2.8f, 7f, 11, "d", "d", "t", Way.Stalk, Rd, "putrefaccion", L("sangre", .7f, "limo", .3f), M(San, Cor), 1.3f),
            N(2, "OrcoMasacrador", "ORCO MASACRADOR", O, AIProfile.Brute, 20, 4, 2.3f, 6.5f, 12, "j^S", "j^", "qB", Way.Help, No, "hemorragia", L("colmillo", .6f, "hierro", .4f, "cuero", .4f), M(Alf, San), 1.3f),
            N(2, "CangrejoAcorazado", "CANGREJO ACORAZADO", O, AIProfile.Brute, 20, 3, 1.8f, 5f, 10, "Sj<", "S<", "B", Way.Nest, No, "", L("piedra", .5f, "carne", .5f, "plata", .1f), M(Anc, Col), 1.2f),
            N(2, "ReptilPantano", "REPTIL DEL PANTANO", O, AIProfile.Ambusher, 20, 5, 2.6f, 6f, 13, "V+^Y", "V+^", "W", Way.Still, No, "laceracion", L("cuero", .7f, "colmillo", .5f, "carne", .5f), M(Vor, Col), 1.4f),
            N(2, "Micelio", "MICELIO ANDANTE", B, AIProfile.Brute, 18, 3, 1.7f, 5.5f, 10, "M%", "M", "", Way.Nest, Gr, "asfixia", L("seta_roja", .7f, "seta_azul", .5f, "raiz", .3f), M(Cor, Anc), 1.2f),
            // 26-40: dread
            N(3, "GusanoArena", "GUSANO DE LAS DUNAS", B, AIProfile.Ambusher, 30, 6, 2.6f, 8f, 20, "f)8", "f)8", "z", Way.Still, No, "asfixia", L("cuero", .6f, "colmillo", .5f, "piedra", .4f), M(Vor, Col, Anc), 1.6f),
            N(3, "EscorpionTitan", "ESCORPIÓN TITÁN", O, AIProfile.Duelist, 28, 5, 2.5f, 7.5f, 20, "f)8R", "f)", "z", Way.Land, Go, "ponzona", L("limo", .5f, "hierro", .4f, "cristal", .2f), M(Anc, Cor), 1.6f),
            N(3, "LoboColosal", "LOBO COLOSAL", O, AIProfile.Charger, 28, 5, 3.4f, 9f, 21, "eT5", "e5T6", "y", Way.Stalk | Way.Help, Go, "laceracion", L("piel_lobo", 1f, "colmillo", .7f, "carne", .6f), M(Alf, Gla, San), 1.4f),
            N(3, "Abominable", "ABOMINABLE DE CUATRO BRAZOS", O, AIProfile.Brute, 36, 6, 2f, 7f, 25, "e6", "e6", "yr", Way.Land, Ic, "congelacion", L("cristal", .5f, "piel_lobo", .6f, "carne", .5f), M(Gla, Col), 1.7f),
            N(3, "MinotauroAcorazado", "MINOTAURO ACORAZADO", O, AIProfile.Charger, 38, 6, 2.7f, 8f, 26, "TR", "TR", "CEGF", Way.Land, No, "petrificacion", L("hierro", .8f, "cuero", .6f, "plata", .3f), M(Anc, San, Col), 1.7f),
            N(3, "OrcoVerdugo", "ORCO VERDUGO", O, AIProfile.Brute, 40, 7, 1.7f, 7f, 27, "hR", "h", "HG", Way.None, Rd, "hemorragia", L("hierro", .7f, "colmillo", .6f, "tela", .4f), M(San, Col), 1.8f),
            N(3, "EsqueletoColosal", "ESQUELETO COLOSAL", D, AIProfile.Brute, 34, 5, 2f, 7.5f, 24, "7", "7hT8", "nms", Way.None, Gr, "hemorragia", L("hueso", 1f, "hueso", .8f, "plata", .3f), M(Anc, Cor), 1.8f),
            N(3, "Basilisco", "BASILISCO DE PIEDRA", O, AIProfile.Kiter, 30, 5, 2.3f, 8f, 23, "78", "7", "z", Way.Nest | Way.Still, Gr, "petrificacion", L("piedra", .8f, "cristal", .3f, "cuero", .5f), M(Anc, Cor), 1.4f, true),
            N(3, "QuimeraFallida", "QUIMERA FALLIDA", B, AIProfile.Skirmisher, 28, 6, 2.9f, 8f, 24, "h", "h7", "n", Way.Stalk, Rd, "peste", L("sangre", .6f, "cuero", .4f, "ectoplasma", .3f), M(Cor, San, Vor), 1.4f),
            N(3, "OsoGuerra", "OSO DE GUERRA", O, AIProfile.Brute, 40, 6, 2.4f, 7f, 25, "T5", "T", "", Way.Land | Way.Nest, No, "laceracion", L("cuero", 1f, "hierro", .5f, "carne", .8f), M(Alf, Gla), 1.5f),
            N(3, "RaptorRojo", "RAPTOR DE LOS CAÑONES", O, AIProfile.Pack, 20, 5, 3.7f, 9f, 18, "R*", "R", "", Way.Stalk | Way.Help, No, "laceracion", L("colmillo", .6f, "cuero", .5f, "carne", .5f), M(Alf, San), 1.2f),
            N(3, "SierpeEscarcha", "SIERPE DE ESCARCHA", O, AIProfile.Kiter, 26, 5, 2.6f, 8f, 21, "56", "56", "y", Way.Still, Ic, "congelacion", L("cristal", .8f, "cuero", .4f), M(Gla, Anc), 1.5f, true),
            N(3, "GuardianPetrificado", "GUARDIÁN PETRIFICADO", D, AIProfile.Brute, 44, 6, 1.5f, 6f, 26, "7", "7", "s", Way.Land | Way.Still, Gr, "petrificacion", L("piedra", 1f, "piedra", 1f, "cristal", .3f), M(Anc, Col), 1.6f),
            // 41-55: horrors
            N(4, "BestiaObsidiana", "BESTIA DE OBSIDIANA", O, AIProfile.Charger, 46, 7, 2.9f, 8.5f, 34, "g>", "g>", "A", Way.Land, Em, "asfixia", L("obsidiana", .8f, "nucleo", .3f, "ceniza", .6f), M(Vol, Col, Alf), 1.6f),
            N(4, "BerserkerMagma", "BERSERKER DE DRAKMOR", O, AIProfile.Brute, 48, 8, 2.6f, 8f, 36, "g", "g", "AJ", Way.Help, Em, "debilidad", L("colmillo", .8f, "obsidiana", .4f, "hierro", .6f), M(Vol, San), 1.9f),
            N(4, "CaballeroMaldito", "CABALLERO MALDITO", D, AIProfile.Duelist, 40, 8, 2.5f, 8f, 36, "@!", "@!h", "mI", Way.None, Vi, "maldicion", L("plata", .7f, "hierro", .7f, "ectoplasma", .4f), M(Cor, Anc, San), 1.7f),
            N(4, "AranaCristal", "TEJEDORA DE CRISTAL", O, AIProfile.Kiter, 34, 6, 2.8f, 9f, 32, "&", "&", "", Way.Nest, Vi, "ponzona", L("cristal", 1f, "cristal", .6f, "tela", .4f), M(Anc, Gla), 1.4f, true),
            N(4, "CentinelaCeleste", "CENTINELA CELESTE", D, AIProfile.Caster, 36, 6, 2.3f, 9.5f, 35, "@", "@", "", Way.Land, Go, "quemadura_arcana", L("plata", .8f, "cristal", .5f, "flor_luna", .4f), M(Anc), 1.3f, true),
            N(4, "MamutHelado", "MAMUT DEL HIELO ETERNO", O, AIProfile.Charger, 64, 8, 2.1f, 7.5f, 40, "6", "", "", Way.Land | Way.Nest, Ic, "congelacion", L("cuero", 1f, "cristal", .7f, "carne", 1f, "corazon_escarcha", .05f), M(Gla, Col, Anc), 2f),
            N(4, "AcechadorGlacial", "ACECHADOR GLACIAL", O, AIProfile.Skirmisher, 38, 8, 3.8f, 9.5f, 36, "6", "65", "y", Way.Stalk, Ic, "congelacion", L("colmillo", .8f, "cristal", .6f, "cuero", .5f), M(Gla, Alf), 1.4f),
            N(4, "Descompuesto", "DESCOMPUESTO", D, AIProfile.Brute, 40, 7, 2f, 7f, 33, "!", "!$", "s", Way.None, Gr, "peste", L("hueso", .8f, "tela", .4f, "ectoplasma", .4f), M(Cor, Vor), 1.5f),
            N(4, "TejedoraTumbas", "TEJEDORA DE TUMBAS", O, AIProfile.Ambusher, 36, 7, 3.1f, 8.5f, 34, "!", "!@", "sm", Way.Nest | Way.Still, Rd, "ponzona", L("tela", .9f, "hueso", .5f, "limo", .5f), M(Cor, San), 1.4f),
            N(4, "DevoradorOseo", "DEVORADOR ÓSEO", B, AIProfile.Charger, 46, 8, 3.1f, 8.5f, 37, "$", "$!", "n", Way.Stalk, Rd, "hemorragia", L("hueso", 1f, "sangre", .6f, "colmillo", .6f), M(Vor, San, Cor), 1.6f),
            N(4, "ColosoCristal", "COLOSO DE CRISTAL", D, AIProfile.Brute, 66, 8, 1.4f, 7f, 42, "&", "&", "", Way.Land | Way.Still, Vi, "petrificacion", L("cristal", 1f, "cristal", 1f, "plata", .5f), M(Anc, Col), 1.9f),
            N(4, "AberracionSangre", "ABERRACIÓN DE SANGRE", B, AIProfile.Brute, 46, 7, 2.1f, 8f, 37, "$", "$", "s", Way.None, Rd, "putrefaccion", L("sangre", 1f, "sangre", .7f, "limo", .5f), M(San, Vor, Cor), 1.7f),
            N(4, "CiervoCorrupto", "CIERVO CORRUPTO", O, AIProfile.Charger, 38, 7, 3.4f, 8.5f, 34, "$!", "$", "", Way.Land, Rd, "maldicion", L("hueso", .8f, "cuero", .5f, "sangre", .5f), M(Cor, Alf), 1.5f),
            // 56-60: the worst there is
            N(5, "TitanCarne", "TITÁN DE CARNE", B, AIProfile.Brute, 84, 10, 1.7f, 8.5f, 58, "$", "$", "", Way.Land, Rd, "putrefaccion", L("sangre", 1f, "hueso", 1f, "nucleo", .25f), M(Vor, San, Col), 2.4f),
            N(5, "VerdugoBrasas", "VERDUGO DE BRASAS", D, AIProfile.Brute, 86, 11, 1.7f, 8f, 60, ">", ">", "", Way.Land, Em, "debilidad", L("hierro", 1f, "brasa", .5f, "obsidiana", .8f), M(Vol, San), 2.2f),
            N(5, "DracoMagma", "DRACO DE MAGMA", O, AIProfile.Kiter, 90, 10, 2.3f, 9.5f, 64, ">", ">", "", Way.Nest | Way.Land, Em, "asfixia", L("obsidiana", 1f, "nucleo", .6f, "brasa", .4f), M(Vol, Anc, Col), 2f, true),
            N(5, "MilBocas", "MIL BOCAS", B, AIProfile.Caster, 72, 9, 2f, 9.5f, 58, "$", "$", "", Way.None, Rd, "oscuridad", L("sangre", 1f, "ectoplasma", .7f, "limo", .8f), M(Cor, Vor), 1.5f, true),
            N(5, "CienpiesVolcanico", "CIEMPIÉS VOLCÁNICO", O, AIProfile.Ambusher, 66, 9, 3.2f, 9f, 55, ">g", ">g", "A", Way.Still, Em, "ponzona", L("obsidiana", .8f, "ceniza", 1f, "nucleo", .3f), M(Vol, Vor), 1.8f),
            N(5, "GuardianAntiguo", "GUARDIÁN DE LA PRIMERA CIVILIZACIÓN", D, AIProfile.Brute, 92, 10, 1.8f, 8f, 62, ">", "@>", "", Way.Land | Way.Still, Go, "quemadura_arcana", L("plata", 1f, "hierro", 1f, "nucleo", .5f), M(Anc, Col), 2.4f),
            N(5, "TiranoAncestral", "TIRANO ANCESTRAL", O, AIProfile.Charger, 88, 11, 3f, 10f, 66, "$>", "$", "", Way.Stalk | Way.Land, Rd, "laceracion", L("hueso", 1f, "colmillo", 1f, "colmillo", .8f, "cuero", 1f), M(Alf, Anc, Vor), 2.2f),
            // 60-80: the clan of the Shadow. They never come to the Earth: VoidDimension puts them in their lands (Resources/Void.txt)
            N(6, "NinjaCalaveraRojo", "NINJA DE CALAVERA ROJA", D, AIProfile.Kiter, 70, 9, 3.3f, 9f, 62, "", "", "", Way.None, Rd, "", L("esencia_vacio", .35f, "residuo_entidad", .25f), M(), 1.2f, true),
            N(6, "CapaEmboscada", "CAPA EMBOSCADA", D, AIProfile.Ambusher, 74, 10, 3f, 7f, 64, "", "", "", Way.Still, Vi, "oscuridad", L("esencia_vacio", .4f, "cristal_oscuridad", .15f), M(), 1.3f),
            N(6, "AcechadorCalavera", "ACECHADOR DE CALAVERA", D, AIProfile.Skirmisher, 72, 11, 3.8f, 9f, 66, "", "", "", Way.Stalk, Vi, "hemorragia", L("esencia_vacio", .4f, "residuo_entidad", .3f), M(), 1.3f),
            N(6, "NinjaDeLaBufanda", "NINJA DE LA BUFANDA", D, AIProfile.Skirmisher, 70, 10, 4f, 9f, 66, "", "", "", Way.Help, Rd, "", L("esencia_vacio", .4f, "tela", .4f), M(), 1.3f),
            N(6, "GarrasDelSombrero", "GARRAS DEL SOMBRERO", D, AIProfile.Kiter, 80, 11, 2.8f, 9.5f, 70, "", "", "", Way.None, Vi, "laceracion", L("esencia_vacio", .4f, "fragmento_realidad", .12f), M(), 1.4f, true),
            N(6, "VigiaDelOjo", "VIGÍA DEL OJO", D, AIProfile.Caster, 78, 11, 2.4f, 10f, 72, "", "", "", Way.Still, Rd, "maldicion", L("cristal_oscuridad", .3f, "residuo_entidad", .3f), M(), 1.3f, true),
            N(6, "ReptadorDeSombra", "REPTADOR DE SOMBRA", B, AIProfile.Charger, 92, 11, 3.4f, 8.5f, 74, "", "", "", Way.Help, Vi, "putrefaccion", L("residuo_entidad", .45f, "mineral_abismal", .12f), M(), 1.4f),
            N(6, "HuespedDelCiempies", "HUÉSPED DEL CIEMPIÉS", B, AIProfile.Ambusher, 96, 12, 2.7f, 8f, 78, "", "", "", Way.Still, Gr, "ponzona", L("residuo_entidad", .5f, "esencia_vacio", .3f), M(), 1.9f),
            N(6, "CentinelaIaido", "CENTINELA IAIDO", D, AIProfile.Duelist, 104, 14, 2.6f, 9f, 86, "", "", "", Way.Land, Rd, "hemorragia", L("mineral_abismal", .35f, "cristal_oscuridad", .2f), M(), 1.6f),
            N(6, "SegadorDeCatana", "SEGADOR DE CATANA", D, AIProfile.Brute, 126, 15, 2.1f, 8.5f, 92, "", "", "", Way.None, Rd, "hemorragia", L("mineral_abismal", .4f, "residuo_entidad", .3f), M(), 1.8f),
            N(6, "RoninDeSangre", "RONIN DE SANGRE", D, AIProfile.Duelist, 138, 16, 2.9f, 9.5f, 104, "", "", "", Way.Stalk, Rd, "hemorragia", L("fragmento_realidad", .3f, "mineral_abismal", .3f, "nucleo_dimensional", .04f), M(), 1.8f),
            N(6, "NucleoOscuro", "NÚCLEO OSCURO", D, AIProfile.Caster, 132, 15, 1.7f, 10f, 104, "", "", "", Way.Land, Vi, "quemadura_arcana", L("cristal_oscuridad", .5f, "nucleo_dimensional", .06f), M(), 1.5f, true),
        };

        static Dictionary<string, Row> _by;
        public static Row Get(string id) { if (_by == null) { _by = new Dictionary<string, Row>(); foreach (var r in All) _by[r.id] = r; } return id != null && _by.TryGetValue(id, out var x) ? x : null; }
        public static bool Is(string id) => Get(id) != null;
        /// <summary>How big it stands (user, 2026-12-25: smaller). A person is 21 pixels tall: the first beasts are lower than the hero, the middle
        /// ones about his height, and only the horrors of the last lands look down on him. The drawing keeps all its detail.</summary>
        public static readonly float[] Size = { 1f, 0.62f, 0.62f, 0.56f, 0.56f, 0.6f, 0.6f };
        public static float SizeOf(string id) { var r = Get(id); return r == null ? 1f : Size[r.tier]; }

        /// <summary>Adds the bestiary to the spawn table: the old inhabitants stay, and in the hard lands the new ones are seen more often.</summary>
        public static void Settle(Dictionary<char, (string[] day, string[] night)> table)
        {
            foreach (var key in new List<char>(table.Keys))
            {
                var d = new List<string>(table[key].day); var n = new List<string>(table[key].night);
                foreach (var r in All)
                {
                    int times = r.tier >= 4 ? 2 : 1;
                    for (int i = 0; i < times; i++) { if (r.day.IndexOf(key) >= 0) d.Add(r.id); if (r.night.IndexOf(key) >= 0) n.Add(r.id); }
                    if (r.under.IndexOf(key) >= 0) { d.Add(r.id); n.Add(r.id); }
                }
                table[key] = (d.ToArray(), n.ToArray());
            }
        }
        /// <summary>The most fearsome one of a land (for events and hunts); null where only the old ones live.</summary>
        public static string Beast(char region, bool night)
        {
            var l = new List<Row>(); foreach (var r in All) if ((night ? r.night : r.day).IndexOf(region) >= 0) l.Add(r); if (l.Count == 0) return null;
            int top = 0; foreach (var r in l) top = Mathf.Max(top, r.tier); l.RemoveAll(r => r.tier < top); return l[Random.Range(0, l.Count)].id;
        }
        static readonly string[] Fame = { "", "Una bestia corriente.", "Peligrosa.", "Temible.", "Un horror.", "De lo peor que hay en la Tierra.", "Del Clan de la Sombra: vive en el Vacío y no avisa de sus golpes." };
        /// <summary>What the encyclopaedia tells of it: how fearsome it is, where it lives and how it behaves.</summary>
        public static string Tale(string id)
        {
            var r = Get(id); if (r == null) return ""; var w = new List<string>(); foreach (char c in r.day + r.night) { string n = UIRoot.Pretty(MapDB.RegionName(c)); if (n != "" && !w.Contains(n) && w.Count < 3) w.Add(n); }
            string how = (r.way & Way.Stalk) != 0 ? " Te acecha antes de atacar." : (r.way & Way.Help) != 0 ? " Malherida, pide ayuda." : (r.way & Way.Nest) != 0 ? " Defiende su nido." : (r.way & Way.Land) != 0 ? " No sale de su territorio." : (r.way & Way.Still) != 0 ? " Espera inmóvil a su presa." : "";
            return " " + Fame[r.tier] + (w.Count > 0 ? " Vive en " + string.Join(", ", w) + "." : "") + how;
        }
        /// <summary>One that fits the garrison of a castle of that land (never the giants), or null.</summary>
        public static string Keep(char region, double dice)
        {
            var l = new List<string>(); foreach (var r in All) if (r.tier >= 2 && r.hp < 60 && (r.day + r.night).IndexOf(region) >= 0) l.Add(r.id); return l.Count == 0 ? null : l[(int)(dice * l.Count) % l.Count];
        }
        /// <summary>One of the bestiary for a castle or a dungeon of that floor letter, or null.</summary>
        public static string Under(char c, double dice)
        {
            var l = new List<string>(); foreach (var r in All) if (r.under.IndexOf(c) >= 0) l.Add(r.id); return l.Count == 0 ? null : l[(int)(dice * l.Count) % l.Count];
        }
    }
}
