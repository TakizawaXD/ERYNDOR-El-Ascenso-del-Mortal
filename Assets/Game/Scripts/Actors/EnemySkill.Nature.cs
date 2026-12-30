using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>What only some bodies can do (user, 2026-12-26: "no quiero que dos especies diferentes compartan exactamente el mismo repertorio"). Claws hold, horns ram and break
    /// what is in the way, worms go under the ground, spiders drop from above and weave, mushrooms cloud the air, ice covers the floor... Kits() gives every creature
    /// its own three; SpeciesTests checks that no two share the same set.</summary>
    public partial class EnemySkill
    {
        static readonly Dictionary<Move, (float every, int n, Color? c, Element? el)> Fresh = new Dictionary<Move, (float, int, Color?, Element?)>
        {
            [Move.Burrow] = (8f, 1, new Color(0.66f, 0.55f, 0.4f), null), [Move.Web] = (7f, 1, new Color(0.92f, 0.94f, 1f), Element.None), [Move.Spores] = (8f, 3, new Color(0.75f, 0.95f, 0.35f), Element.Venom), [Move.Gore] = (6.5f, 1, null, null),
            [Move.Grab] = (7.5f, 3, null, null), [Move.Freeze] = (8f, 3, new Color(0.55f, 0.9f, 1f), Element.Frost), [Move.Icicles] = (7.5f, 5, new Color(0.55f, 0.9f, 1f), Element.Frost), [Move.Trail] = (7.5f, 1, null, null), [Move.Burst] = (8f, 5, null, null),
            [Move.Climb] = (8f, 1, null, null), [Move.Dive] = (6f, 2, null, null), [Move.Pull] = (7f, 1, null, null), [Move.Shade] = (6.5f, 1, null, null), [Move.Brood] = (13f, 1, null, null), [Move.Screech] = (8.5f, 1, null, null), [Move.Roll] = (7f, 3, null, null),
            [Move.Tail] = (6f, 1, null, null), [Move.Inhale] = (8f, 1, null, null), [Move.Rift] = (7f, 6, null, null), [Move.Feast] = (9f, 1, new Color(0.9f, 0.12f, 0.2f), null), [Move.Split] = (11f, 1, null, null), [Move.Throw] = (6f, 1, null, null), [Move.Lob] = (7f, 3, null, null), [Move.Leech] = (8f, 4, new Color(0.9f, 0.12f, 0.2f), null),
        };

        /// <summary>Its three: a move it already had keeps its numbers and colours; a new one takes the colours of its kind.</summary>
        static void K(string id, params (string name, Move m)[] kit)
        {
            if (!Defs.TryGetValue(id, out var old)) return; var had = new List<Def> { old }; for (var d = old.also; d != null && d != old; d = d.also) had.Add(d);
            var ring = new List<Def>();
            foreach (var (name, m) in kit)
            {
                Def b = had.Find(x => x.move == m), n;
                if (b != null) n = D(name == "" ? b.name : name, m, b.c, b.air, b.el, b.fx, b.n, Mathf.Max(b.every, 5f), b.shot, b.tint, b.drain);
                else
                {
                    bool own = Fresh.TryGetValue(m, out var f); n = D(name, m, own && f.c.HasValue ? f.c.Value : old.c, old.air, own && f.el.HasValue ? f.el.Value : old.el, "", own ? f.n : 4, own ? f.every : 7f, old.shot, old.tint);
                    if (m == Move.Spikes) n.fx = n.el == Element.Frost ? "crystal" : "spikes"; if (m == Move.Pillars) n.fx = n.el == Element.Fire ? "firepillar" : "soulbomb"; if (m == Move.Beam) n.fx = "firebeam"; if (m == Move.Heal) n.fx = "heal"; if ((m == Move.Volley || m == Move.Nova) && n.shot == "") n.shot = "fireball"; if (m == Move.Nova) n.n = 8;
                }
                ring.Add(n);
            }
            for (int i = 0; i < ring.Count; i++) ring[i].also = ring.Count > 1 ? ring[(i + 1) % ring.Count] : null; Defs[id] = ring[0];
        }
        /// <summary>The moves a kind knows, in a fixed order (tests, and the encyclopaedia).</summary>
        public static Move[] KitOf(string id)
        {
            var l = new List<Move>(); if (Defs.TryGetValue(Key(id), out var d)) { var x = d; do { if (x.move != Move.None) l.Add(x.move); x = x.also; } while (x != null && x != d && l.Count < 8); } l.Sort(); return l.ToArray();
        }
        public static string[] NamesOf(string id) { var l = new List<string>(); if (Defs.TryGetValue(Key(id), out var d)) { var x = d; do { if (x.name != "") l.Add(x.name); x = x.also; } while (x != null && x != d && l.Count < 8); } return l.ToArray(); }
        public static IEnumerable<string> Kinds => Defs.Keys;
        /// <summary>Tests: the next ability will be this one.</summary>
        public bool Prepare(Move m) { var d = _d; do { if (d.move == m) { _d = d; ForceNext(); return true; } d = d.also; } while (d != null && d != _d); return false; }

        static void Kits()
        {
            const Move Slam = Move.Slam, Whirl = Move.Whirl, Leap = Move.Leap, Dash = Move.Dash, Howl = Move.Howl, Spikes = Move.Spikes, Pillars = Move.Pillars, Beam = Move.Beam, Volley = Move.Volley, Nova = Move.Nova, Heal = Move.Heal, Pool = Move.Pool, Guard = Move.Guard,
                Burrow = Move.Burrow, Web = Move.Web, Spores = Move.Spores, Gore = Move.Gore, Grab = Move.Grab, Freeze = Move.Freeze, Icicles = Move.Icicles, Trail = Move.Trail, Burst = Move.Burst, Climb = Move.Climb, Dive = Move.Dive, Pull = Move.Pull, Shade = Move.Shade, Brood = Move.Brood,
                Screech = Move.Screech, Roll = Move.Roll, Tail = Move.Tail, Inhale = Move.Inhale, Rift = Move.Rift, Feast = Move.Feast, Split = Move.Split, Throw = Move.Throw, Lob = Move.Lob, Leech = Move.Leech;
            // greenskins
            K("GoblinAxe", ("", Leap), ("HACHA QUE VUELVE", Throw), ("SACO DE PIEDRAS", Lob)); K("GoblinViking", ("", Guard), ("CASCO POR DELANTE", Gore), ("CUERNO DE GUERRA", Howl)); K("GoblinShaman", ("", Heal), ("SETAS DEL RITO", Spores), ("ESPÍRITUS DEL FUEGO", Pillars));
            K("GoblinRider", ("", Slam), ("COLMILLOS DEL JABALÍ", Gore), ("LANZA ARROJADA", Throw)); K("Orc", ("", Slam), ("RAJAR LA TIERRA", Rift), ("PEÑASCO", Lob)); K("OrcDesert", ("", Leap), ("ARENA EN LOS OJOS", Screech), ("HOJA CURVA", Throw));
            K("OrcFrost", ("", Spikes), ("ALIENTO DE VENTISCA", Freeze), ("MAZO HELADO", Slam)); K("OrcCorsair", ("", Volley), ("GARFIO DE ABORDAJE", Pull), ("BARRILES", Lob)); K("OrcBerserker", ("", Whirl), ("EMBESTIDA CIEGA", Gore), ("GRITO DE RABIA", Howl));
            // beasts
            K("Bat", ("PICADO", Dive), ("CHILLIDO", Screech), ("SORBER SANGRE", Leech)); K("Werewolf", ("", Howl), ("DESDE LAS RAMAS", Climb), ("FAUCES AL CUELLO", Grab)); K("WolfWarrior", ("", Dash), ("PASO DE NIEBLA", Shade), ("GARRAS EN CORRO", Whirl));
            K("Minotaur", ("CORNADA", Gore), ("", Slam), ("BUFIDO", Screech)); K("SlimeGreen", ("", Pool), ("PARTIRSE EN DOS", Split), ("REBOTE", Leap)); K("Tentacle", ("", Pool), ("ARRASTRAR", Pull), ("AZOTES", Spikes));
            // the dead
            K("Skeleton", ("", Spikes), ("SU PROPIO HUESO", Throw), ("BAJO LA TUMBA", Burrow)); K("SkeletonSpear", ("", Whirl), ("ESTOCADA", Dash), ("LANZA DE LOS MUERTOS", Throw)); K("SkeletonWarrior", ("", Spikes), ("ESCUDO OXIDADO", Guard), ("GRIETA DE HUESO", Rift));
            K("SkeletonAxe", ("", Volley), ("FLECHAS AL CIELO", Lob), ("RODAR Y TIRAR", Roll)); K("Reaper", ("", Pillars), ("NO ESTABA AHÍ", Shade), ("BEBER EL ALMA", Leech)); K("KnightFallen", ("", Guard), ("CARGA SIN CABALLO", Dash), ("ARMADURA VACÍA", Shade));
            K("DarkSpearman", ("", Dash), ("LANZAS DE SOMBRA", Spikes), ("TRAS TU ESPALDA", Shade)); K("ShieldBrute", ("", Guard), ("ESCUDO AL SUELO", Slam), ("ONDA DEL MURO", Rift)); K("DemonWraith", ("", Beam), ("ATRAVESARTE", Shade), ("FRÍO DE TUMBA", Freeze)); K("WispWraith", ("", Nova), ("APAGARSE", Shade), ("ESTELA FATUA", Trail));
            // blood
            K("BloodMonster", ("SANGRÍA", Leech), ("", Dash), ("COÁGULO VIVO", Split)); K("BloodToxic", ("", Pool), ("VAHO PÚTRIDO", Spores), ("DESPRENDERSE", Split)); K("BloodMagma", ("", Pool), ("HERVIR", Burst), ("SANGRE ARDIENTE", Trail)); K("HellBlood", ("", Leap), ("SED", Leech), ("ENVOLVERTE", Grab));
            K("HellBloodFlyer", ("FAUCES EN PICADO", Dive), ("SORBO", Leech), ("ASPIRAR", Inhale)); K("Maw", ("TRAGAR EL AIRE", Inhale), ("", Dash), ("SANGUIJUELA", Leech));
            // Hell
            K("ImpBlade", ("", Leap), ("PIES EN LLAMAS", Trail), ("CUCHILLADA", Dash)); K("ImpSwarm", ("", Howl), ("LLUVIA DE GARRAS", Dive), ("MÁS HERMANOS", Brood)); K("ImpCrossbow", ("", Volley), ("VIROTES EN PARÁBOLA", Lob), ("HUMO DE AZUFRE", Shade)); K("ImpTrident", ("", Dive), ("TRIDENTE ARROJADO", Throw), ("VUELO DE BRASAS", Trail));
            K("DemonAxe", ("", Slam), ("GRIETA DEL INFIERNO", Rift), ("HACHA DE IDA Y VUELTA", Throw)); K("DemonGreat", ("", Whirl), ("ALAS DE FUEGO", Burst), ("SABLES POR DELANTE", Dash)); K("ScytheCultist", ("", Whirl), ("TRIBUTO DE SANGRE", Leech), ("SELLOS DEL CULTO", Pillars)); K("Demon", ("", Nova), ("PASO DEL PACTO", Shade), ("GARRA QUE NO SUELTA", Grab));
            K("DemonQueen", ("", Pillars), ("SUS PRÍNCIPES", Brood), ("VALS DE BRASAS", Whirl)); K("ImpChain", ("CADENA AL CUELLO", Pull), ("MOLINO DE CADENAS", Whirl), ("LATIGAZO BAJO", Tail)); K("EyeWatcher", ("", Beam), ("LA PUPILA TE LLAMA", Inhale), ("LÁGRIMAS", Nova)); K("HellEye", ("", Beam), ("PUPILA QUE ESTALLA", Burst), ("CORONA DE MIRADAS", Nova));
            K("FlameSkull", ("", Beam), ("COMETA", Dive), ("CENIZAS TRAS DE SÍ", Trail)); K("LavaGolem", ("", Slam), ("NÚCLEO ABIERTO", Burst), ("ROCAS FUNDIDAS", Lob)); K("DemonAsh", ("", Pillars), ("NUBE DE CENIZA", Spores), ("BRASERO", Burst)); K("HellBat", ("", Dive), ("CHILLIDO ARDIENTE", Screech), ("ALAS QUE GOTEAN FUEGO", Trail));
            K("Hellhound", ("", Trail), ("AULLIDO DEL FOSO", Howl), ("PRESA", Grab)); K("LavaSlime", ("", Spikes), ("GOTA DE LAVA", Split), ("BURBUJA QUE REVIENTA", Burst)); K("FireSlug", ("", Trail), ("BABA ARDIENTE", Pool), ("RODAR EN LLAMAS", Roll)); K("HellMinotaur", ("CUERNOS DE HIERRO", Gore), ("", Slam), ("FURIA DEL HORNO", Burst));
            K("HellWarlock", ("", Pillars), ("INVOCAR DIABLILLOS", Brood), ("PALABRA DE FUEGO", Burst)); K("HellKnightSpear", ("", Dash), ("LANZA AL VUELO", Throw), ("SURCO NEGRO", Rift)); K("HellKnightShield", ("", Volley), ("PUERTA CERRADA", Guard), ("ESCUDO QUE ESTALLA", Burst));
            K("ImpBladeWar", ("", Leap), ("", Whirl), ("SENDERO DE GUERRA", Trail)); K("ImpTridentWar", ("PICADO INFERNAL", Dive), ("", Nova), ("TRES PUNTAS", Throw)); K("ImpCrossbowWar", ("", Volley), ("", Pool), ("CIELO DE VIROTES", Lob)); K("DemonWar", ("", Whirl), ("", Nova), ("COBRAR LA DEUDA", Leech));
            K("DemonAxeWar", ("", Slam), ("", Leap), ("ABRIR EL ABISMO", Rift)); K("DemonQueenWar", ("", Spikes), ("", Howl), ("BESO DE HIELO", Freeze)); K("DemonGreatWar", ("", Whirl), ("", Beam), ("ALAS DE LA GUERRA", Burst)); K("HellWarlockWar", ("", Pillars), ("", Heal), ("LEVA DEL INFIERNO", Brood));
            // what grew under the ground
            K("WerewolfCave", ("", Howl), ("", Leap), ("CAER DEL TECHO", Climb)); K("WolfWarriorCave", ("", Dash), ("", Whirl), ("POR LAS RAÍCES", Climb)); K("GoblinAxeCave", ("", Leap), ("", Spikes), ("TÚNEL DE LA VETA", Burrow)); K("GoblinShamanCave", ("", Heal), ("", Pillars), ("ENTRAR EN EL VACÍO", Shade));
            K("GoblinVikingCave", ("", Guard), ("", Slam), ("ANCLA", Pull)); K("OrcCave", ("", Slam), ("", Dash), ("ESCOMBROS", Lob)); K("OrcBerserkerCave", ("", Whirl), ("", Leap), ("BANQUETE", Feast)); K("OrcFrostCave", ("", Spikes), ("", Slam), ("ESTALACTITAS", Icicles)); K("OrcCorsairCave", ("", Volley), ("", Leap), ("CABO PODRIDO", Pull));
            K("SkeletonCave", ("", Spikes), ("", Whirl), ("VOLVER A LA TIERRA", Burrow)); K("SkeletonWarriorCave", ("", Spikes), ("", Guard), ("MANOS DE LA CRIPTA", Grab)); K("SkeletonSpearCave", ("", Dash), ("", Whirl), ("ARPÓN DE COSTILLA", Pull)); K("SkeletonAxeCave", ("", Volley), ("", Spikes), ("FLECHAS DE LAS TUMBAS", Lob));
            K("ReaperCave", ("", Pillars), ("", Whirl), ("ENTRE DOS SOMBRAS", Shade)); K("ScytheCultistCave", ("", Whirl), ("", Leap), ("CÁLIZ", Leech)); K("BatCave", ("PICADO SANGRIENTO", Dive), ("", Nova), ("COLGADO DEL TECHO", Climb)); K("SlimeGreenCave", ("", Pool), ("", Spikes), ("QUEBRARSE", Split)); K("EyeWatcherCave", ("", Beam), ("", Nova), ("PARPADEO", Shade));
            K("TentacleCave", ("", Pool), ("", Spikes), ("ABRAZO DE CORAL", Grab)); K("MawCave", ("", Dash), ("", Leap), ("BOCA SIN FONDO", Inhale)); K("BloodMonsterCave", ("", Dash), ("", Spikes), ("CORDÓN DE SANGRE", Leech)); K("BloodToxicCave", ("", Pool), ("", Nova), ("PÚSTULAS VIVAS", Split));
            K("MinotaurCave", ("CORNADA DEL LABERINTO", Gore), ("", Slam), ("PARED QUE SE ABRE", Rift)); K("KnightFallenCave", ("", Dash), ("", Guard), ("TAJO SEPULCRAL", Rift)); K("DarkSpearmanCave", ("", Dash), ("", Spikes), ("LANZA QUE REGRESA", Throw)); K("FireSlugCave", ("", Pool), ("", Spikes), ("CAMINO DE LAVA", Trail)); K("FlameSkullCave", ("", Beam), ("", Nova), ("CRÁNEO EN PICADO", Dive)); K("ShieldBruteCave", ("", Guard), ("", Slam), ("ARIETE", Gore));
            // the crystal folk
            K("SlimeGreenCris", ("", Spikes), ("", Nova), ("QUEBRARSE EN DOS", Split)); K("EyeWatcherCris", ("", Beam), ("", Spikes), ("REFLEJO VACÍO", Shade)); K("MinotaurCris", ("", Dash), ("", Spikes), ("CUERNOS DE GEODA", Gore)); K("WolfWarriorCris", ("", Leap), ("", Nova), ("AULLIDO DE CUARZO", Howl));
            K("GoblinAxeCris", ("", Spikes), ("", Leap), ("PICO ARROJADO", Throw)); K("GoblinShamanCris", ("", Heal), ("", Volley), ("SOPLO DE ESCARCHA VIVA", Freeze)); K("SkeletonWarriorCris", ("", Guard), ("", Spikes), ("ARMADURA QUE ESTALLA", Burst)); K("OrcBerserkerCris", ("", Whirl), ("", Slam), ("GEODA LANZADA", Lob));
            // the clan of the Shadow
            K("NinjaCalaveraRojo", ("", Volley), ("", Leap), ("BOMBA DE HUMO", Shade)); K("SegadorDeCatana", ("", Whirl), ("", Slam), ("UN PASO, UN CORTE", Dash)); K("AcechadorCalavera", ("", Dash), ("", Leap), ("DESDE EL TECHO DEL MUNDO", Climb)); K("NinjaDeLaBufanda", ("", Dash), ("DESHACERSE EN HILOS", Shade), ("LA BUFANDA APRIETA", Grab));
            K("GarrasDelSombrero", ("EL SOMBRERO VUELVE", Throw), ("", Whirl), ("QUEDA EL SOMBRERO", Shade)); K("VigiaDelOjo", ("", Beam), ("", Nova), ("MIRADA QUE TIRA", Pull)); K("HuespedDelCiempies", ("", Dash), ("", Pool), ("CAVAR EN LA NADA", Burrow)); K("CapaEmboscada", ("", Leap), ("", Spikes), ("SOLO UNA CAPA", Shade));
            K("CentinelaIaido", ("", Dash), ("", Guard), ("LUNA HORIZONTAL", Tail)); K("ReptadorDeSombra", ("", Leap), ("", Slam), ("BAJO EL SUELO", Burrow)); K("RoninDeSangre", ("", Spikes), ("", Dash), ("LA TIERRA CORTADA", Rift)); K("NucleoOscuro", ("", Beam), ("", Spikes), ("GRAVEDAD", Inhale));
            // the bestiary
            K("RataGigante", ("", Dash), ("ROER", Feast), ("MADRIGUERA", Burrow)); K("Escarabajo", ("CUERNO", Gore), ("HACERSE BOLA", Roll), ("ÉLITROS CERRADOS", Guard)); K("AvispaDorada", ("AGUIJONAZO", Dive), ("DARDOS", Volley), ("LLAMAR A LA COLMENA", Brood)); K("SapoVenenoso", ("", Leap), ("LENGUA", Pull), ("", Pool));
            K("LoboSarnoso", ("", Dash), ("", Howl), ("CARROÑA", Feast)); K("Carronera", ("ARRANCAR CARNE", Feast), ("", Howl), ("COLGARSE DE TI", Grab)); K("PanteraSombra", ("DESDE LA COPA", Climb), ("FUNDIRSE", Shade), ("ZARPA Y COLMILLO", Grab)); K("MantisCerezo", ("", Whirl), ("PATAS DE CEPO", Grab), ("", Dash));
            K("Engendro", ("", Leap), ("", Dash), ("OTRO COMO ÉL", Split)); K("OrcoMasacrador", ("", Slam), ("", Whirl), ("HACHA ARROJADA", Throw)); K("CangrejoAcorazado", ("PINZA QUE CIERRA", Grab), ("", Guard), ("", Slam)); K("ReptilPantano", ("GIRO MORTAL", Grab), ("COLA DE FANGO", Tail), ("", Leap));
            K("Micelio", ("NUBE DE ESPORAS", Spores), ("", Spikes), ("BROTAR", Brood)); K("GusanoArena", ("SURGIR", Burrow), ("REMOLINO DE ARENA", Inhale), ("", Spikes)); K("EscorpionTitan", ("DOS PINZAS", Grab), ("AGUIJÓN", Tail), ("", Pool)); K("LoboColosal", ("", Leap), ("", Howl), ("SACUDIR LA PRESA", Grab));
            K("Abominable", ("", Slam), ("BOLAS DE NIEVE", Lob), ("ALIENTO POLAR", Freeze)); K("MinotauroAcorazado", ("EMBESTIDA DE HIERRO", Gore), ("", Whirl), ("PEZUÑA QUE PARTE", Rift)); K("OrcoVerdugo", ("", Slam), ("", Whirl), ("SOGA", Pull)); K("EsqueletoColosal", ("", Spikes), ("", Slam), ("CERRAR LA MANO", Grab));
            K("Basilisco", ("", Beam), ("COLA DE PIEDRA", Tail), ("HUEVOS DE PIEDRA", Brood)); K("QuimeraFallida", ("", Dash), ("", Pool), ("TRES GRITOS", Screech)); K("OsoGuerra", ("", Slam), ("CARGA ACORAZADA", Gore), ("ABRAZO DE OSO", Grab)); K("RaptorRojo", ("", Leap), ("", Dash), ("LLAMADA DE CAZA", Howl));
            K("SierpeEscarcha", ("ALIENTO HELADO", Freeze), ("BAJO LA NIEVE", Burrow), ("CARÁMBANOS", Icicles)); K("GuardianPetrificado", ("", Guard), ("", Slam), ("TROZOS DE ESTATUA", Lob)); K("BestiaObsidiana", ("ESTAMPIDA DE LAVA", Gore), ("", Spikes), ("PEZUÑAS DE BRASA", Trail)); K("BerserkerMagma", ("", Whirl), ("", Leap), ("REVENTAR DE RABIA", Burst));
            K("CaballeroMaldito", ("", Dash), ("", Spikes), ("JURAMENTO", Guard)); K("AranaCristal", ("TELA DE ESQUIRLAS", Web), ("", Spikes), ("HILO DE CRISTAL", Climb)); K("CentinelaCeleste", ("", Beam), ("", Nova), ("DISCO SOLAR", Throw)); K("MamutHelado", ("COLMILLOS DE HIELO", Gore), ("", Slam), ("TROMPA DE VENTISCA", Freeze));
            K("AcechadorGlacial", ("", Leap), ("", Dash), ("ROMPER EL TECHO", Icicles)); K("Descompuesto", ("", Whirl), ("", Pool), ("CUATRO MANOS", Grab)); K("TejedoraTumbas", ("CAER SOBRE TI", Climb), ("MORTAJA", Web), ("SUS HIJAS", Brood)); K("DevoradorOseo", ("", Dash), ("", Spikes), ("TRITURAR HUESOS", Feast));
            K("ColosoCristal", ("", Nova), ("", Slam), ("GEODA", Spikes)); K("AberracionSangre", ("", Whirl), ("", Pool), ("VENAS SUELTAS", Leech)); K("CiervoCorrupto", ("CORNADA", Gore), ("", Spikes), ("BRAMIDO", Howl)); K("TitanCarne", ("", Slam), ("", Spikes), ("VIENTRE ABIERTO", Inhale));
            K("VerdugoBrasas", ("", Slam), ("", Pillars), ("CADENA AL ROJO", Pull)); K("DracoMagma", ("", Beam), ("COLETAZO", Tail), ("VUELO RASANTE", Dive)); K("MilBocas", ("", Nova), ("", Pillars), ("MIL GARGANTAS", Inhale)); K("CienpiesVolcanico", ("SALIR DE LA TIERRA", Burrow), ("CIEN PATAS EN LLAMAS", Trail), ("", Whirl));
            K("GuardianAntiguo", ("", Beam), ("", Slam), ("CIMIENTOS", Rift)); K("TiranoAncestral", ("", Dash), ("", Howl), ("COLA QUE BARRE", Tail));
            // the 27: a third one that only its body can do (JefeFx dresses it)
            K("JefeFenrak", ("", Spikes), ("", Leap), ("SOPLO DEL PRIMER INVIERNO", Freeze)); K("JefeGrommash", ("", Pillars), ("", Volley), ("CAVAR SU PROPIA MINA", Burrow)); K("JefeCentinela", ("", Pillars), ("", Nova), ("CORRIENTE DEL FONDO", Pull)); K("JefeSenescal", ("", Spikes), ("", Volley), ("EL SERVICIO SE LEVANTA", Brood));
            K("JefeMinoEscarcha", ("", Slam), ("", Nova), ("CUERNOS DE GLACIAR", Gore)); K("JefeAsterionTumbas", ("", Pillars), ("", Volley), ("PROCESIÓN DE UN SOLO TORO", Gore)); K("JefeCorazonMagma", ("", Nova), ("", Spikes), ("EL CORAZÓN SE PARTE", Burst)); K("JefeMorgra", ("", Pillars), ("", Volley), ("CADENA DEL ANCLA", Pull));
            K("JefeAsterionEterno", ("", Spikes), ("", Nova), ("A TRAVÉS DEL LABERINTO", Gore)); K("JefeInfernal", ("", Pillars), ("", Volley), ("SENDA DE DRAKMOR", Trail)); K("JefeDemonioTorre", ("", Pillars), ("", Nova), ("UN SEGUNDO ANTES", Shade)); K("JefeReyCaido", ("", Pillars), ("", Dash), ("SU ÚLTIMA GUARDIA", Brood));
            K("JefeReyLobo", ("", Spikes), ("", Howl), ("LA CORONA MUERDE", Grab)); K("JefeItzama", ("", Spikes), ("", Volley), ("BAJAR DE LA PIRÁMIDE", Climb)); K("JefeArconte", ("", Slam), ("", Nova), ("ESPEJO NEGRO", Burst)); K("JefeDamaBruma", ("", Pillars), ("", Volley), ("SOLO QUEDA EL VELO", Shade));
            K("JefeMicelia", ("", Pillars), ("", Nova), ("ALIENTO DE LA CORTE", Spores)); K("JefeKragg", ("", Spikes), ("", Volley), ("PARTIR ROCARROJA", Rift)); K("JefeReyBruma", ("", Spikes), ("", Volley), ("LA NIEBLA TIENE REY", Shade)); K("JefeEscamas", ("", Pillars), ("", Volley), ("SALTO DE LA MAREA", Dive));
            K("JefeReinaEscarabajo", ("", Pillars), ("", Volley), ("LA COLONIA NACE", Brood)); K("JefeUrsula", ("", Spikes), ("", Dash), ("EL BOSQUE TE ABRAZA", Grab)); K("JefeMinoAbismo", ("", Spikes), ("", Volley), ("EMBESTIR EL ABISMO", Gore)); K("JefeGuardiana", ("", Pillars), ("", Nova), ("LEER TU SANGRE", Leech));
            K("JefeCarcelero", ("", Pillars), ("", Volley), ("GRILLETES", Grab)); K("JefeCapatazMagma", ("", Slam), ("", Volley), ("PURGAR EL HORNO", Burst)); K("JefeArchibrujo", ("", Pillars), ("", Nova), ("FIRMAS DEL PACTO", Brood));
        }

        // ------------------------------------------------------------ from where each one makes sense
        bool FitsNature(float dist)
        {
            float near = _e.StrikeRange;
            switch (_d.move)
            {
                case Move.Burrow: return dist < 9f && (dist > near + 0.4f || SpeciesDB.Of(_e.typeId).nature == SpeciesDB.Nature.Burrower);      // a born digger also escapes from your side under the ground
                case Move.Web: return dist > 1.6f && dist < 7f && LiveGround.At(PlayerFeet, LiveGround.Kind.Web) == null;
                case Move.Spores: return dist < 5f;
                case Move.Gore: return dist > near + 0.6f && dist < 7.5f;
                case Move.Grab: return dist < near + 0.5f && Time.time > _freeUntil;
                case Move.Freeze: return dist < 4.2f + near * 0.4f;
                case Move.Icicles: case Move.Brood: return dist < 8f && (_d.move != Move.Brood || Young() < (_e.isBoss ? 3 : 2));
                case Move.Trail: return dist > 1.4f && dist < 6.5f;
                case Move.Burst: return dist < near + 1.4f;
                case Move.Climb: case Move.Dive: case Move.Shade: return dist > near + 0.2f && dist < 7.5f;
                case Move.Pull: return dist > near + 1f && dist < 6.8f;
                case Move.Screech: return dist < near + 2.2f;
                case Move.Roll: case Move.Throw: return dist > 1.5f && dist < 6.8f;
                case Move.Tail: return dist < near + 0.7f;
                case Move.Inhale: return dist > near && dist < 5.6f + near * 0.4f;
                case Move.Rift: return dist > 0.8f && dist < 6.8f;
                case Move.Feast: return _e.health.hp < _e.health.maxHP * 0.85f && dist > 1.8f && Food() != null;
                case Move.Split: return dist < 6f && _e.health.hp > _e.health.maxHP * 0.3f && Young() < 2;
                case Move.Lob: return dist > 1.8f && dist < 8f;
                case Move.Leech: return dist < 4.6f;
            }
            return false;
        }
        static Vector2 PlayerFeet => PlayerController.Current ? (Vector2)PlayerController.Current.transform.position : Vector2.zero;
        static float _freeUntil;                       // nobody holds you twice in a row
        readonly List<EnemyController> _young = new List<EnemyController>();
        int Young() { _young.RemoveAll(y => y == null || y.health.IsDead); return _young.Count; }
        Corpse Food() => Corpse.Near(Feet, 6f, true);

        // ------------------------------------------------------------ out of sight: under the ground, above, or in the shadows
        bool _veiled; float _beat; Posture _pose;
        void Veil(bool on)
        {
            if (_veiled == on) return; _veiled = on; _e.health.SetInvulnerable(on); if (_sr) _sr.enabled = !on;
            foreach (var g in _e.GetComponentsInChildren<LightGlow>(true)) if (g.TryGetComponent<SpriteRenderer>(out var s)) s.enabled = !on;
        }
        /// <summary>Whatever cut the ability short (a blow, a death), it does not stay invisible nor in the air.</summary>
        void NatureLate() { if (_veiled && (Time.time - _beat > 0.25f && !GameManager.Paused || _e.health.IsDead)) { Veil(false); if (_sr) _sr.transform.localPosition = Vector3.zero; } }
        float Act(string pose, string clip, float fps = 12f) { if (_pose == null) _pose = Posture.On(_e); if (pose != "" && _pose != null && _pose.Play(pose, fps)) return _pose.Seconds; _e.PlayAnim(clip); return 0.45f; }

        bool Touches(Actor p, float r) => p != null && !p.health.IsDead && (p.Body - _e.StrikeFrom).magnitude < r;
        bool Hurt(Actor p, int dmg, float knock, Vector2 dir, bool ranged = false) => p != null && !p.health.IsDead && p.health.Damage(new DamageInfo { amount = Mathf.Max(1, dmg), knockback = knock, direction = dir, source = _e.health.team, heavy = knock > 8f, element = _d.el, attacker = transform, ranged = ranged });
        void Leave(LiveGround.Kind k, Vector2 at, float r, float secs) => LiveGround.Put(k, at, r, secs, Mathf.Max(1, Dmg() / 3), _e);
        LiveGround.Kind Stain => _d.el == Element.Fire ? LiveGround.Kind.Fire : _d.el == Element.Frost ? LiveGround.Kind.Ice : LiveGround.Kind.Venom;
        Vector2 Ahead(Actor p, float t) => Ground((Vector2)p.transform.position + (p is PlayerController ? EnemyWits.HeroVelocity * t : Vector2.zero));
        static bool Walk(Vector2 at) { var w = WorldInfo.Current; return w == null || !w.IsWorld || w.Walkable(at); }

        IEnumerator Natural(Actor p, Vector2 aim)
        {
            float s = _e.Scale, near = _e.StrikeRange; _beat = Time.time;
            switch (_d.move)
            {
                case Move.Burrow:
                {
                    // it digs, runs under the ground and comes out under you; a hole is left at each end
                    _e.Freeze(4.2f); float dig = Act("excava", "CastSpell", 14f); Sfx.PlayAt("quake", Feet, 0.6f);
                    for (float t = 0; t < dig; t += 0.08f) { Motes.Burst(Feet, Dirt, 3, 2.2f, false, 1.4f, 0.3f * s); yield return new WaitForSeconds(0.08f); }
                    LiveGround.Put(LiveGround.Kind.Hole, Feet, 0.55f * s + 0.2f, 16f); Veil(true); float mark = 0f;
                    for (float t = 0; t < 1.9f && p != null; t += Time.deltaTime)
                    {
                        _beat = Time.time; Vector2 to = (Vector2)p.transform.position - Feet; if (t > 0.5f && to.magnitude < 0.5f) break; _e.Glide(to.normalized * 6f);
                        if (t > mark) { mark += 0.07f; Motes.One(Feet + Random.insideUnitCircle * 0.25f, new Vector2(Random.Range(-0.5f, 0.5f), 0.9f), Dirt, 0.45f, 3f, false); if (Random.value < 0.25f) Footprints.Step(Feet, to); }
                        yield return null;
                    }
                    _e.Glide(Vector2.zero); float r = Mathf.Max(1f, near * 0.8f); SkillMark.Spawn(Feet, r, 0.55f, Dmg(1), _e, _d.fx, Dirt, _d.tint, _d.el, 1f);
                    for (float t = 0; t < 0.55f; t += Time.deltaTime) { _beat = Time.time; if (Random.value < 0.4f) Motes.One(Feet + Random.insideUnitCircle * r * 0.5f, Vector2.up * 1.4f, Dirt, 0.4f, 2f, false); yield return null; }
                    Veil(false); float up = Act("emerge", "HeavyAttack", 15f); LiveGround.Smash(Feet, r); Motes.Burst(Feet, Dirt, 26, 4f, false, 2.5f, 0.4f * s); CameraFollow.Shake(0.15f, 0.08f); LiveGround.Put(LiveGround.Kind.Hole, Feet, 0.55f * s + 0.2f, 16f);
                    yield return new WaitForSeconds(up); break;
                }
                case Move.Web:
                {
                    _e.Freeze(1.1f); Act("", "SpecialAttack"); yield return new WaitForSeconds(0.35f); if (p == null) break;
                    Vector2 to = Ahead(p, 0.35f); Flying.Lob("telabola", _e.Body, to, 0.42f, 1.1f, Color.white); Sfx.PlayAt("spit", Feet, 0.7f); yield return new WaitForSeconds(0.42f);
                    LiveGround.Put(LiveGround.Kind.Web, to, 1.45f, 13f, 0, _e); Motes.Ring(to, Color.white, 14, 2.5f, false);
                    if (p != null && ((Vector2)p.transform.position - to).magnitude < 0.95f && !p.health.Invulnerable) { p.HoldStill(0.7f); UIRoot.Popup(p.Body + Vector2.up * 0.7f, "¡ENREDADO!", Color.white); }
                    yield return new WaitForSeconds(0.35f); break;
                }
                case Move.Spores:
                {
                    _e.Freeze(1.1f); Act("", "CastSpell"); Motes.Gather(_e.Body, _d.c, 14); yield return new WaitForSeconds(0.45f);
                    Motes.Burst(_e.Body, _d.c, 30, 3.5f, false, 1.2f, 0.4f * s); Sfx.PlayAt("spit", Feet, 0.6f); Leave(LiveGround.Kind.Spores, Feet + aim * (near * 0.6f), 1.2f, 7f);
                    for (int i = 0; i < _d.n; i++) { Vector2 to = p != null ? (Vector2)p.transform.position + Random.insideUnitCircle * 1.8f : Feet; yield return new WaitForSeconds(0.16f); Leave(LiveGround.Kind.Spores, Vector2.Lerp(Feet, to, 0.45f + 0.28f * i), 1.1f, 6.5f); }
                    break;
                }
                case Move.Gore:
                {
                    // the head goes down, and it does not stop for a crate; against a wall it is left dazed
                    _e.Freeze(2.6f); Sfx.Voice(_e, "alert", 0.9f);
                    for (float t = 0; t < 0.55f; t += Time.deltaTime) { if (t < 0.4f && p != null) { aim = EnemyWits.Lead(_e.StrikeFrom, p, 11f); _e.Face(aim); } if (_sr) _sr.transform.localPosition = new Vector3(-aim.x * t * 0.35f / s + Mathf.Sin(t * 70f) * 0.03f, 0, 0); if (Random.value < 0.2f) Motes.One(Feet, new Vector2(-aim.x * 2f, 0.8f), Dirt, 0.4f, 2f, false); _beat = Time.time; yield return null; }
                    if (_sr) _sr.transform.localPosition = Vector3.zero; _e.PlayAnim("HeavyAttack"); bool hit = false; Vector2 last = Feet; float stuck = 0f, echo = 0f;
                    for (float t = 0; t < 0.62f; t += Time.deltaTime)
                    {
                        _e.Glide(aim * 11f); if (t > echo) { echo += 0.1f; Echo(); LiveGround.Smash(_e.Body + aim * near * 0.5f, near * 0.7f); Motes.Burst(Feet, Dirt, 3, 2f, false); }
                        if (!hit && Touches(p, Mathf.Max(0.8f, near * 0.75f))) { hit = Hurt(p, Dmg(1), 13f, (aim + Vector2.Perpendicular(aim) * (Random.value < 0.5f ? 0.35f : -0.35f)).normalized); if (hit) { CameraFollow.Shake(0.2f, 0.12f); Motes.Fan(p.Body, aim, _d.c, 14, 6f, 80f, Glows); } }
                        stuck = t > 0.08f && (Feet - last).sqrMagnitude < 0.0009f ? stuck + Time.deltaTime : 0f; last = Feet;
                        if (stuck > 0.07f) { Fx.Spawn(FxKind.Dust, Feet, 6); Motes.Burst(_e.Body + aim * 0.5f, Dirt, 16, 3.5f, false); Sfx.PlayAt("quake", Feet, 0.7f); CameraFollow.Shake(0.2f, 0.1f); _e.Glide(Vector2.zero); _e.Freeze(1.3f); yield return new WaitForSeconds(1.2f); break; }
                        yield return null;
                    }
                    _e.Glide(Vector2.zero); yield return new WaitForSeconds(0.35f); break;
                }
                case Move.Grab:
                {
                    // it closes on you: struggle (attack, roll) to get out sooner
                    _e.Freeze(2.6f); Motes.Gather(_e.Body, _d.c, 10); yield return new WaitForSeconds(0.42f); if (p != null) aim = (p.Body - _e.StrikeFrom).normalized; _e.Face(aim); Act("", "Attack");
                    for (float t = 0; t < 0.14f; t += Time.deltaTime) { _e.Glide(aim * 6f); yield return null; } _e.Glide(Vector2.zero);
                    if (!Touches(p, near + 0.25f) || p.health.Invulnerable || EnemyWits.GuardUp(p, _e.Body)) { yield return new WaitForSeconds(0.5f); break; }
                    _freeUntil = Time.time + 7f; int loose = 0; bool hero = p is PlayerController; if (hero) UIRoot.Popup(p.Body + Vector2.up * 0.7f, "¡FORCEJEA!", Gold);
                    for (int b = 0; b < _d.n && loose < 4 && p != null && !p.health.IsDead; b++)
                    {
                        Hurt(p, Mathf.Max(1, Dmg() / 2), 0f, aim); Motes.Fan(p.Body, aim, _d.c, 8, 3f, 160f, Glows); Sfx.PlayAt("hit", p.Body, 0.6f); if (_d.drain) Drink(p, 99f);
                        for (float t = 0; t < 0.42f && loose < 4 && p != null; t += Time.deltaTime) { p.HoldStill(0.06f); if (hero && (GameInput.Attack || GameInput.Roll || GameInput.Heavy)) loose++; if (_sr) _sr.transform.localPosition = new Vector3(Mathf.Sin(t * 60f) * 0.03f, 0, 0); _beat = Time.time; yield return null; }
                    }
                    if (_sr) _sr.transform.localPosition = Vector3.zero; if (p != null) p.Push(aim * (loose >= 4 ? 4f : 9f)); yield return new WaitForSeconds(loose >= 4 ? 0.8f : 0.4f); break;
                }
                case Move.Freeze:
                {
                    _e.Freeze(1.7f); Act("", "CastSpell"); Motes.Gather(_e.Body + aim * 0.4f, Ice, 18, 1.2f, 0.45f); yield return new WaitForSeconds(0.5f); Sfx.PlayAt("ice", Feet, 0.8f); bool hit = false; float reach = 3.6f + near * 0.4f;
                    for (int i = 0; i < 4; i++)
                    {
                        Motes.Fan(_e.Body + aim * 0.3f, aim, Ice, 22, 8f, 62f); LiveGround.Put(LiveGround.Kind.Ice, Feet + aim * (near * 0.4f + 0.95f * i), 0.85f + 0.18f * i, 11f, 0, _e);
                        if (!hit && p != null) { Vector2 q = p.Body - _e.Body; if (q.magnitude < reach && Vector2.Angle(q, aim) < 34f) { hit = Hurt(p, Dmg(), 3f, aim, true); if (hit) StatusFx.Apply(p.health, "congelacion", 4f); } }
                        yield return new WaitForSeconds(0.14f);
                    }
                    yield return new WaitForSeconds(0.35f); break;
                }
                case Move.Icicles:
                {
                    _e.Freeze(1.3f); _e.PlayAnim("HeavyAttack"); yield return new WaitForSeconds(0.35f); CameraFollow.Shake(0.15f, 0.06f); Sfx.PlayAt("quake", Feet, 0.6f);
                    for (int i = 0; i < _d.n && p != null; i++)
                    {
                        Vector2 at = i == 0 ? Ahead(p, 0.5f) : (Vector2)p.transform.position + Random.insideUnitCircle.normalized * Random.Range(1f, 2.6f); if (!Walk(at)) continue; float d = 0.65f + i * 0.13f;
                        SkillMark.Spawn(at, 0.75f, d, Dmg(), _e, "crystal", Ice, Color.white, Element.Frost, 1f); Flying.Drop("carambano", at, d); 
                    }
                    yield return new WaitForSeconds(0.6f); break;
                }
                case Move.Trail:
                {
                    // it runs through and past you; where it stepped stays burning (or rotting)
                    _e.Freeze(2.1f); Motes.Gather(_e.Body, _d.c, 14); yield return new WaitForSeconds(0.45f); if (p != null) aim = EnemyWits.Lead(_e.Body, p, 8f); _e.Face(aim); _e.PlayAnim("HeavyAttack"); Sfx.PlayAt("fireball", Feet, 0.6f); bool hit = false; float mark = 0f;
                    for (float t = 0; t < 0.75f; t += Time.deltaTime)
                    {
                        _e.Glide(aim * 8f); if (t > mark) { mark += 0.13f; Echo(); LiveGround.Put(Stain, Feet - aim * 0.4f, 0.75f, 5.5f, Mathf.Max(1, Dmg() / 3), _e); }
                        if (!hit && Touches(p, Mathf.Max(0.7f, near * 0.7f))) hit = Hurt(p, Dmg(), 6f, aim); yield return null;
                    }
                    _e.Glide(Vector2.zero); yield return new WaitForSeconds(0.35f); break;
                }
                case Move.Burst:
                {
                    _e.Freeze(1.7f); Act("", "CastSpell"); float r = near + 1f; SkillMark.Spawn(Feet, r, 0.75f, Dmg(1), _e, "", _d.c, _d.tint, _d.el, 1f);
                    for (float t = 0; t < 0.75f; t += Time.deltaTime) { _beat = Time.time; if (_sr) _sr.transform.localPosition = new Vector3(Mathf.Sin(t * 90f) * 0.05f * t, 0, 0); if (Random.value < 0.4f) Motes.Gather(_e.Body, _d.c, 2, r, 0.3f); yield return null; }
                    if (_sr) _sr.transform.localPosition = Vector3.zero; Motes.Ring(Feet, _d.c, 30, 7f, Glows); Motes.Burst(_e.Body, _d.c, 30, 6f, Glows, 2f); CameraFollow.Shake(0.25f, 0.13f); LiveGround.Smash(Feet, r); Sfx.PlayAt("quake", Feet, 0.8f);
                    if (_d.el != Element.None) for (int i = 0; i < _d.n; i++) { float a = i * 360f / _d.n + 20f; Vector2 q = Feet + (Vector2)(Quaternion.Euler(0, 0, a) * Vector2.right) * r * 0.8f; if (Walk(q)) Leave(Stain, q, 0.8f, 5f); } else TerrainFx.Crack(Feet, s);
                    yield return new WaitForSeconds(0.5f); break;
                }
                case Move.Climb:
                {
                    // up the wall, the tree or the thread: only its shadow follows you, then it falls
                    _e.Freeze(3.4f); Motes.Burst(Feet, Dirt, 6, 2f, false); for (float t = 0; t < 0.3f; t += Time.deltaTime) { _beat = Time.time; if (_sr) _sr.transform.localPosition = new Vector3(0, t * 22f / s, 0); yield return null; }
                    Veil(true); if (p == null) { Veil(false); break; } var sh = Flying.Shadow(Feet, Mathf.Max(0.8f, near * 0.7f)); Vector2 to = Feet;
                    for (float t = 0; t < 1.15f && p != null; t += Time.deltaTime) { _beat = Time.time; Vector2 want = Ground(p.transform.position); to = Vector2.MoveTowards(to, want, 7.5f * Time.deltaTime); _e.PlaceAt(to); if (sh) sh.transform.position = to; yield return null; }
                    SkillMark.Spawn(to, Mathf.Max(1f, near * 0.8f), 0.42f, Dmg(1), _e, "", _d.c, _d.tint, _d.el, 1f);
                    for (float t = 0; t < 0.22f; t += Time.deltaTime) { _beat = Time.time; yield return null; }
                    Veil(false); _e.PlayAnim("HeavyAttack"); for (float t = 0; t < 0.2f; t += Time.deltaTime) { if (_sr) _sr.transform.localPosition = new Vector3(0, (1f - t / 0.2f) * 5f / s, 0); _beat = Time.time; yield return null; }
                    if (_sr) _sr.transform.localPosition = Vector3.zero; if (sh) Destroy(sh); Motes.Ring(Feet, Dirt, 18, 4f, false); CameraFollow.Shake(0.12f, 0.07f); yield return new WaitForSeconds(0.45f); break;
                }
                case Move.Dive:
                {
                    _e.Freeze(3.2f); float high = 1.1f / s;
                    for (float t = 0; t < 0.4f; t += Time.deltaTime) { _beat = Time.time; if (_sr) _sr.transform.localPosition = new Vector3(0, high * t / 0.4f, 0); yield return null; }
                    for (int i = 0; i < _d.n && p != null; i++)
                    {
                        aim = EnemyWits.Lead(_e.Body, p, 10f); _e.Face(aim); _e.PlayAnim("Attack"); Sfx.PlayAt("heavy_swing", Feet, 0.6f); bool hit = false; float echo = 0f; _liftUntil = 0f;
                        for (float t = 0; t < 0.5f; t += Time.deltaTime)
                        {
                            float k = t / 0.5f; _e.Glide(aim * 9.5f); if (_sr) _sr.transform.localPosition = new Vector3(0, high * Mathf.Abs(k * 2f - 1f), 0); if (t > echo) { echo += 0.1f; Echo(); } _beat = Time.time;
                            if (!hit && k > 0.2f && k < 0.85f && Touches(p, Mathf.Max(0.7f, near * 0.7f))) { hit = Hurt(p, Dmg(), 5f, aim); if (hit && _d.drain) Drink(p, 99f); } yield return null;
                        }
                        _e.Glide(Vector2.zero); yield return new WaitForSeconds(0.22f);
                    }
                    for (float t = 0; t < 0.2f; t += Time.deltaTime) { if (_sr) _sr.transform.localPosition = new Vector3(0, high * (1f - t / 0.2f), 0); yield return null; }
                    if (_sr) _sr.transform.localPosition = Vector3.zero; yield return new WaitForSeconds(0.3f); break;
                }
                case Move.Pull:
                {
                    // a tongue, a hook, a chain: it brings you to it
                    _e.Freeze(1.8f); const float len = 6.6f;
                    for (float t = 0; t < 0.5f; t += 0.05f) { if (t < 0.32f && p != null) { aim = (p.Body - _e.Body).normalized; _e.Face(aim); } for (int i = 0; i < 3; i++) Motes.One(_e.Body + aim * Random.Range(0.4f, 2.4f), Vector2.zero, _d.c, 0.12f, 1f, Glows); yield return new WaitForSeconds(0.05f); }
                    _e.PlayAnim("SpecialAttack"); Sfx.PlayAt("heavy_swing", Feet, 0.7f); Vector2 a = _e.Body; float far = p != null ? Mathf.Min(len, (p.Body - a).magnitude + 0.3f) : len; Flying.Rope(a, a + aim * far, _d.c, 0.35f);
                    if (p != null && !p.health.IsDead && !EnemyWits.GuardUp(p, a)) { Vector2 q = p.Body - a; float along = Vector2.Dot(q, aim); if (along > 0f && along < len && (q - aim * along).magnitude < 0.55f && Hurt(p, Dmg() / 2, 0f, -aim, true)) { p.Push(-aim * Mathf.Sqrt(70f * Mathf.Max(0.2f, along - near * 0.8f))); Motes.Burst(p.Body, _d.c, 10, 2.5f, Glows); } }
                    yield return new WaitForSeconds(0.45f); break;
                }
                case Move.Shade:
                {
                    _e.Freeze(2.2f); Motes.Burst(_e.Body, _d.c, 20, 2.2f, Glows); Sfx.PlayAt("blink", Feet, 0.6f); Veil(true); for (float t = 0; t < 0.55f; t += Time.deltaTime) { _beat = Time.time; yield return null; }
                    if (p != null) { Vector2 back = p is PlayerController h ? -h.facing : -aim; Vector2 at = (Vector2)p.transform.position + back * Mathf.Max(1f, near * 0.8f); if (!Walk(at) || Physics2D.OverlapCircle(at, 0.25f) is Collider2D c && !c.isTrigger && !c.transform.IsChildOf(transform)) at = Feet; _e.PlaceAt(at); aim = (p.Body - _e.Body).normalized; _e.Face(aim); }
                    Veil(false); Motes.Burst(_e.Body, _d.c, 16, 2f, Glows); yield return new WaitForSeconds(0.32f); _e.PlayAnim("Attack"); Sfx.PlayAt("swing", Feet, 0.7f); Motes.Fan(_e.Body, aim, _d.c, 14, 5f, 100f, Glows); if (Touches(p, near + 0.35f)) Hurt(p, Dmg(1), 6f, aim); yield return new WaitForSeconds(0.4f); break;
                }
                case Move.Brood: case Move.Split:
                {
                    _e.Freeze(1.3f); bool split = _d.move == Move.Split; Act("", split ? "Hurt" : "CastSpell"); Sfx.Voice(_e, "alert", 0.8f); yield return new WaitForSeconds(0.4f);
                    if (split) { _e.health.hp = Mathf.Max(1, _e.health.hp - _e.health.maxHP / 8); if (_d.el == Element.Fire || _d.el == Element.Venom) Leave(Stain, Feet, 0.8f, 5f); }
                    Vector2 at = Feet; for (int k = 0; k < 8; k++) { at = Feet + Random.insideUnitCircle.normalized * (near * 0.7f + 0.9f); if (Walk(at)) break; }
                    var y = BroodEgg.Lay(_e, SpeciesDB.Of(_e.typeId).Young(_e.typeId), at, split ? 0.35f : 2.6f, split ? "" : SpeciesDB.Of(_e.typeId).egg, _d.c); if (y != null) y.hatched = c => _young.Add(c); Motes.Burst(at, _d.c, 14, 2.5f, Glows);
                    yield return new WaitForSeconds(0.5f); break;
                }
                case Move.Screech:
                {
                    _e.Freeze(1.3f); Motes.Gather(_e.Body, _d.c, 10); yield return new WaitForSeconds(0.45f); _e.PlayAnim("CastSpell"); Sfx.Voice(_e, "attack", 1f); float r = near + 2.2f;
                    for (int i = 0; i < 3; i++) { Motes.Ring(_e.Body, i == 1 ? Color.white : _d.c, 26, 7f, Glows); if (i == 0 && Touches(p, r)) { Vector2 away = (p.Body - _e.Body).normalized; if (Hurt(p, Dmg() / 2, 12f, away, true) && p is PlayerController h) h.Tire(30f); } yield return new WaitForSeconds(0.12f); }
                    foreach (var o in EnemyController.Active) if (Friend(o, 7f)) o.Alert(); yield return new WaitForSeconds(0.4f); break;
                }
                case Move.Roll:
                {
                    _e.Freeze(3f); Act("", "Dodge"); yield return new WaitForSeconds(0.4f); _guarding = true; _guardUntil = Time.time + 2f; float echo = 0f; Vector2 last = Feet; float stuck = 0f; bool hit = false; int turns = 0; if (p != null) aim = (p.Body - _e.Body).normalized;
                    for (float t = 0; t < 1.7f; t += Time.deltaTime)
                    {
                        _e.Glide(aim * 7.5f); _e.Face(aim); if (t > echo) { echo += 0.14f; Echo(); if (turns < 4) _e.PlayAnim("Dodge"); Motes.Burst(Feet, Dirt, 2, 1.5f, false); if (_d.el == Element.Fire) Leave(LiveGround.Kind.Fire, Feet, 0.6f, 3f); }
                        if (!hit && Touches(p, Mathf.Max(0.7f, near * 0.7f))) hit = Hurt(p, Dmg(), 9f, aim);
                        stuck = t > 0.08f && (Feet - last).sqrMagnitude < 0.0006f ? stuck + Time.deltaTime : 0f; last = Feet;
                        if (stuck > 0.06f) { stuck = 0f; hit = false; if (++turns > 3) break; aim = p != null ? (Vector2)(Quaternion.Euler(0, 0, Random.Range(-25f, 25f)) * (p.Body - _e.Body).normalized) : -aim; Sfx.PlayAt("hit", Feet, 0.5f); Motes.Burst(Feet, Dirt, 8, 2.5f, false); }
                        yield return null;
                    }
                    _guarding = false; _e.Glide(Vector2.zero); yield return new WaitForSeconds(0.6f); break;
                }
                case Move.Tail:
                {
                    _e.Freeze(1.4f); float r = near + 0.6f; Motes.Gather(Feet, _d.c, 8, r, 0.4f); yield return new WaitForSeconds(0.42f); _e.Face(-aim); _e.PlayAnim("HeavyAttack"); Sfx.PlayAt("heavy_swing", Feet, 0.8f);
                    for (int i = 0; i < 18; i++) { float a = (i / 17f * 220f - 110f) * Mathf.Deg2Rad; Vector2 d = aim * Mathf.Cos(a) + Vector2.Perpendicular(aim) * Mathf.Sin(a); Motes.One(Feet + d * r * 0.8f + Vector2.up * 0.2f, Vector2.Perpendicular(d) * 3f, _d.c, 0.35f, 2f, Glows); }
                    LiveGround.Smash(Feet + aim * r * 0.5f, r * 0.6f); if (Touches(p, r) && Vector2.Angle(p.Body - _e.StrikeFrom, aim) < 115f && Hurt(p, Dmg(1), 13f, (p.Body - _e.StrikeFrom).normalized) && _d.el == Element.Venom) Poison.Apply(p.health, 5f, 1); yield return new WaitForSeconds(0.5f); _e.Face(aim); break;
                }
                case Move.Inhale:
                {
                    _e.Freeze(2.6f); Act("", "CastSpell"); Sfx.Voice(_e, "attack", 0.9f); float reach = 5.6f + near * 0.5f;
                    for (float t = 0; t < 1.6f && p != null; t += Time.deltaTime)
                    {
                        Vector2 q = _e.StrikeFrom - p.Body; if (t > 0.25f && q.magnitude < reach) { p.Drag(q.normalized * Mathf.Lerp(1.6f, 3.1f, t / 1.6f)); if (q.magnitude < near * 0.75f) break; }
                        if (Random.value < 0.6f) { Vector2 o = Random.insideUnitCircle.normalized * Random.Range(1.5f, reach); Motes.One(_e.Body + o, -o * 2f, _d.c, 0.45f, 2f, Glows); } yield return null;
                    }
                    _e.PlayAnim("HeavyAttack"); if (Touches(p, near + 0.2f)) { if (p != null) aim = (p.Body - _e.StrikeFrom).normalized; Hurt(p, Dmg(1), 7f, aim); Motes.Fan(p.Body, aim, _d.c, 14, 5f, 90f, Glows); } yield return new WaitForSeconds(0.7f); break;
                }
                case Move.Rift:
                {
                    _e.Freeze(1.3f); _e.PlayAnim("HeavyAttack"); Motes.Gather(Feet, _d.c, 10); yield return new WaitForSeconds(0.42f); CameraFollow.Shake(0.15f, 0.08f); Sfx.PlayAt("quake", Feet, 0.8f); Vector2 side = Vector2.Perpendicular(aim);
                    for (int i = 0; i < _d.n; i++)
                    {
                        Vector2 at = Feet + aim * (near * 0.5f + 0.9f * (i + 1)) + side * Mathf.Sin(i * 1.7f) * 0.35f; if (!Walk(at)) break; TerrainFx.Crack(at, 0.8f); LiveGround.Smash(at, 0.7f); SkillMark.Spawn(at, 0.75f, 0.22f, Dmg(), _e, _d.fx, _d.c, _d.tint, _d.el, 0.9f); Motes.Burst(at, Dirt, 6, 2.5f, false, 1.6f); yield return new WaitForSeconds(0.09f);
                    }
                    yield return new WaitForSeconds(0.4f); break;
                }
                case Move.Feast:
                {
                    // it leaves you for the dead one on the ground, and gets up stronger: do not let it eat
                    var c = Food(); if (c == null) break; _e.Freeze(4f);
                    for (float t = 0; t < 1.6f && c != null && ((Vector2)c.transform.position - Feet).magnitude > 0.6f + near * 0.3f; t += Time.deltaTime) { Vector2 to = ((Vector2)c.transform.position - Feet).normalized; _e.Face(to); _e.Glide(to * _e.chaseSpeed * 1.2f); yield return null; }
                    _e.Glide(Vector2.zero); if (c == null || ((Vector2)c.transform.position - Feet).magnitude > 1.2f + near * 0.4f) break;
                    for (int i = 0; i < 4 && c != null; i++) { Act("come", "Attack", 10f); Motes.Burst(c.transform.position, Red, 6, 1.8f, false); Sfx.PlayAt("hit", Feet, 0.4f); yield return new WaitForSeconds(0.45f); int n = _e.health.Heal(Mathf.Max(1, _e.health.maxHP / 10)); if (n > 0) UIRoot.Popup(_e.Body + Vector2.up * 0.6f, "+" + n, _d.c); }
                    if (c != null) c.eaten = true; _e.Frenzy(5f); break;
                }
                case Move.Throw:
                {
                    _e.Freeze(1.5f); _e.PlayAnim("SpecialAttack"); yield return new WaitForSeconds(0.4f); if (p != null) aim = EnemyWits.Lead(_e.Body, p, 8f); _e.Face(aim); Sfx.PlayAt("heavy_swing", Feet, 0.7f);
                    Boomerang.Send(_e, SpeciesDB.Of(_e.typeId).thrown, _e.Body + aim * 0.4f, aim, 5.6f, Dmg(), _d.el, _d.c); yield return new WaitForSeconds(0.65f); break;
                }
                case Move.Lob:
                {
                    _e.Freeze(1.5f); _e.PlayAnim("HeavyAttack"); yield return new WaitForSeconds(0.38f); string what = SpeciesDB.Of(_e.typeId).lobbed;
                    for (int i = 0; i < _d.n && p != null; i++)
                    {
                        Vector2 to = i == 0 ? Ahead(p, 0.6f) : Ground((Vector2)p.transform.position + Random.insideUnitCircle * 2f); float d = 0.65f + i * 0.1f; SkillMark.Spawn(to, 0.85f, d, Dmg(), _e, "", _d.c, _d.tint, _d.el, 1f); Flying.Lob(what, _e.Body + Vector2.up * 0.3f, to, d, 1.9f, _d.tint == Color.white && _d.el == Element.Frost ? Color.white : _d.tint); Sfx.PlayAt("swing", Feet, 0.5f); yield return new WaitForSeconds(0.16f);
                    }
                    yield return new WaitForSeconds(0.45f); break;
                }
                case Move.Leech:
                {
                    // a thread of blood between the two: walk away and it snaps
                    _e.Freeze(2.6f); Act("", "CastSpell"); yield return new WaitForSeconds(0.4f);
                    for (int i = 0; i < _d.n && p != null && !p.health.IsDead; i++)
                    {
                        if ((p.Body - _e.Body).magnitude > 5f || !EnemyWits.Sees(_e.Body, p.Body)) break; Flying.Rope(_e.Body, p.Body, _d.c, 0.4f);
                        if (Hurt(p, Mathf.Max(1, Dmg() / 3), 0f, aim, true)) { int n = _e.health.Heal(Mathf.Max(1, _e.health.maxHP / (_e.isBoss ? 60 : 16))); if (n > 0) UIRoot.Popup(_e.Body + Vector2.up * 0.6f, "+" + n, _d.c); }
                        for (float t = 0; t < 0.42f && p != null; t += 0.06f) { Vector2 q = _e.Body - p.Body; Motes.One(p.Body + q * Random.value, q * 1.6f, _d.c, 0.3f, 2f, false); yield return new WaitForSeconds(0.06f); }
                    }
                    yield return new WaitForSeconds(0.35f); break;
                }
            }
        }
    }
}
