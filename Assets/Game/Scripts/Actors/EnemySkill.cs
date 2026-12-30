using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>What each enemy can do besides hitting (2026-12-25, with the new drawings): one signature ability per type,
    /// always announced (its name, particles gathering, a mark on the ground) so it can be dodged, and the particles of its
    /// kind: embers, frost, spores, souls, blood. Attached by EnemyController.Start; bosses with their own BossBrain
    /// keep their moves and only take the particles.</summary>
    public partial class EnemySkill : MonoBehaviour
    {
        public enum Move { None, Slam, Whirl, Leap, Dash, Howl, Spikes, Pillars, Beam, Volley, Nova, Heal, Pool, Guard,
            Burrow, Web, Spores, Gore, Grab, Freeze, Icicles, Trail, Burst, Climb, Dive, Pull, Shade, Brood, Screech, Roll, Tail, Inhale, Rift, Feast, Split, Throw, Lob, Leech }
        enum Air { None, Rise, Fall, Drip, Dust }

        class Def
        {
            public string name, fx = "", shot = ""; public Move move; public Element el; public Color c, tint = Color.white; public Air air; public float every = 9f; public int n = 3; public bool drain; public Def also;
        }

        static readonly Color Ember = new Color(1f, 0.5f, 0.12f), Gold = new Color(1f, 0.8f, 0.3f), Ice = new Color(0.55f, 0.9f, 1f), Soul = new Color(0.45f, 1f, 0.45f),
            Ghost = new Color(0.5f, 0.75f, 1f), Red = new Color(0.9f, 0.12f, 0.2f), Acid = new Color(0.6f, 1f, 0.25f), Violet = new Color(0.75f, 0.4f, 1f),
            Dirt = new Color(0.66f, 0.55f, 0.4f), Bone = new Color(0.9f, 0.88f, 0.78f), Steel = new Color(0.8f, 0.85f, 0.95f);

        static Def D(string name, Move m, Color c, Air air, Element el = Element.None, string fx = "", int n = 3, float every = 9f, string shot = "", Color? tint = null, bool drain = false) =>
            new Def { name = name, move = m, c = c, air = air, el = el, fx = fx, n = n, every = every, shot = shot, tint = tint ?? Color.white, drain = drain };

        /// <summary>The warriors know two abilities and use them in turns.</summary>
        static Def Two(Def a, Def b) { a.also = b; b.also = a; return a; }

        static readonly Dictionary<string, Def> Defs = new Dictionary<string, Def>
        {
            // greenskins
            ["GoblinAxe"] = D("SALTO GOBLIN", Move.Leap, Dirt, Air.Dust),
            ["GoblinViking"] = D("MURO DE ESCUDO", Move.Guard, Steel, Air.Dust),
            ["GoblinShaman"] = D("RITO DE CURACIÓN", Move.Heal, Acid, Air.Rise, fx: "heal", every: 10f, shot: "fireball", tint: new Color(0.6f, 1f, 0.5f)),
            ["GoblinRider"] = D("PISOTÓN", Move.Slam, Dirt, Air.Dust),
            ["Orc"] = D("GOLPE DE TIERRA", Move.Slam, Dirt, Air.Dust),
            ["OrcDesert"] = D("SALTO DE LAS DUNAS", Move.Leap, Gold, Air.Dust),
            ["OrcFrost"] = D("PÚAS DE HIELO", Move.Spikes, Ice, Air.Fall, Element.Frost, "crystal", 4),
            ["OrcCorsair"] = D("CAÑONAZO", Move.Volley, Steel, Air.Dust, shot: "cannonball", n: 1, every: 7f),
            ["OrcBerserker"] = D("TORBELLINO", Move.Whirl, Red, Air.Rise),
            // beasts
            ["Bat"] = D("PICADO", Move.Dash, Red, Air.None, every: 7f, drain: true),
            ["Werewolf"] = D("AULLIDO", Move.Howl, Gold, Air.None, every: 13f),
            ["WolfWarrior"] = D("ZARPAZO FANTASMA", Move.Dash, Steel, Air.None, every: 7f),
            ["Minotaur"] = D("TERREMOTO", Move.Slam, Dirt, Air.Dust, n: 5),
            ["SlimeGreen"] = D("CHARCO ÁCIDO", Move.Pool, Acid, Air.Drip, Element.Venom),
            ["Tentacle"] = D("CHARCO DE TINTA", Move.Pool, Violet, Air.Drip, Element.Venom),
            // the dead
            ["Skeleton"] = D("LLUVIA DE HUESOS", Move.Spikes, Bone, Air.None, fx: "spikes"),
            ["SkeletonSpear"] = D("GIRO DE HACHA", Move.Whirl, Bone, Air.None),
            ["SkeletonWarrior"] = D("PÚAS DE HUESO", Move.Spikes, Bone, Air.None, fx: "spikes", n: 5),
            ["SkeletonAxe"] = D("LLUVIA DE FLECHAS", Move.Volley, Bone, Air.None, shot: "arrow_bone", n: 5),
            ["Reaper"] = D("BOMBAS DE ALMAS", Move.Pillars, Soul, Air.Rise, Element.Venom, "soulbomb"),
            ["KnightFallen"] = D("GUARDIA ESPECTRAL", Move.Guard, Ghost, Air.Rise),
            ["DarkSpearman"] = D("ESTOCADA SOMBRÍA", Move.Dash, Violet, Air.Rise),
            ["ShieldBrute"] = D("EMBATE DE ESCUDO", Move.Guard, Gold, Air.Dust),
            ["DemonWraith"] = D("RAYO ESPECTRAL", Move.Beam, Ghost, Air.Rise, Element.Frost, "firebeam", tint: new Color(0.5f, 0.75f, 1f)),
            [EspectroFx.TypeId] = D("", Move.None, Soul, Air.Rise),
            ["WispWraith"] = D("CORONA DE FUEGO FATUO", Move.Nova, Soul, Air.Rise, Element.Venom, n: 8, shot: "fireball", tint: new Color(0.4f, 1f, 0.4f)),
            // blood
            ["BloodMonster"] = D("MORDISCO VAMPÍRICO", Move.Dash, Red, Air.Drip, drain: true),
            ["BloodToxic"] = D("CHARCO TÓXICO", Move.Pool, Acid, Air.Drip, Element.Venom),
            ["BloodMagma"] = D("CHARCO DE MAGMA", Move.Pool, Ember, Air.Rise, Element.Fire, shot: "fireball"),
            ["HellBlood"] = D("SED DE SANGRE", Move.Leap, Violet, Air.Drip, drain: true),
            ["HellBloodFlyer"] = D("FAUCES VORACES", Move.Dash, Red, Air.Drip, drain: true, every: 6f),
            ["Maw"] = D("DENTELLADA", Move.Dash, Violet, Air.Drip, every: 7f, drain: true),
            // hell
            ["ImpBlade"] = D("SALTO INFERNAL", Move.Leap, Ember, Air.None, Element.Fire),
            ["ImpSwarm"] = D("FRENESÍ", Move.Howl, Violet, Air.Rise, every: 13f),
            ["ImpCrossbow"] = D("RÁFAGA DE VIROTES", Move.Volley, Ember, Air.None, shot: "arrow_demon", n: 3, every: 8f),
            ["ImpTrident"] = D("PICADO DE TRIDENTE", Move.Dash, Ember, Air.None, Element.Fire),
            ["DemonAxe"] = D("MARTILLO INFERNAL", Move.Slam, Ember, Air.Rise, Element.Fire, n: 6),
            ["DemonGreat"] = D("DANZA DE SABLES", Move.Whirl, Ember, Air.Rise, Element.Fire, shot: "fireball"),
            ["ScytheCultist"] = D("SIEGA", Move.Whirl, Red, Air.None),
            ["Demon"] = D("ANILLO DE FUEGO", Move.Nova, Violet, Air.Rise, Element.Fire, n: 8, shot: "fireball", tint: new Color(0.85f, 0.55f, 1f)),
            ["DemonQueen"] = D("PILARES DE LA REINA", Move.Pillars, Ember, Air.Rise, Element.Fire, "firepillar", 4, shot: "fireball"),
            ["ImpChain"] = D("LATIGAZO", Move.Dash, Acid, Air.None),
            ["EyeWatcher"] = D("MIRADA ARDIENTE", Move.Beam, Red, Air.None, fx: "eyebeam", shot: "fireball"),
            ["HellEye"] = D("MIRADA DEL ABISMO", Move.Beam, Red, Air.Rise, Element.Fire, "eyebeam", every: 6f, shot: "fireball"),
            ["FlameSkull"] = D("ALIENTO ÍGNEO", Move.Beam, Ember, Air.Rise, Element.Fire, "firebeam", shot: "fireball"),
            ["LavaGolem"] = D("PUÑO DE LAVA", Move.Slam, Ember, Air.Rise, Element.Fire, n: 6),
            ["DemonAsh"] = D("ERUPCIÓN DE CENIZA", Move.Pillars, Ember, Air.Rise, Element.Fire, "firepillar", shot: "fireball"),
            ["HellBat"] = D("PICADO DE FUEGO", Move.Dash, Ember, Air.Rise, Element.Fire, every: 6f),
            ["Hellhound"] = D("CARRERA ARDIENTE", Move.Dash, Ember, Air.Rise, Element.Fire, every: 7f),
            ["LavaSlime"] = D("PÚAS DE OBSIDIANA", Move.Spikes, Ember, Air.Rise, Element.Fire, "spikes", 4, shot: "fireball"),
            ["FireSlug"] = D("RASTRO DE FUEGO", Move.Pool, Gold, Air.Rise, Element.Fire, shot: "fireball"),
            ["HellMinotaur"] = D("CATACLISMO", Move.Slam, Ember, Air.Rise, Element.Fire, n: 8),
            ["HellWarlock"] = D("COLUMNAS DE FUEGO", Move.Pillars, Ember, Air.Rise, Element.Fire, "firepillar", 5, shot: "fireball"),
            ["HellKnightSpear"] = D("LANZA NEGRA", Move.Dash, Red, Air.Rise),
            ["HellKnightShield"] = D("CAÑÓN DEL ESCUDO", Move.Volley, Ember, Air.None, Element.Fire, n: 3, shot: "cannonball"),
            ["HellDragon"] = D("", Move.None, Ember, Air.Rise, shot: "fireball"), ["HellTitan"] = D("", Move.None, Ember, Air.Rise, shot: "fireball"), ["HellGeneral"] = D("", Move.None, Ember, Air.Rise, shot: "fireball"),
            ["HellDevil"] = D("", Move.None, Ember, Air.Rise, shot: "fireball"),      // his fight is in BossBrain.Giants
            // the warrior forms (2026-12-25): two abilities in turns, and WarFury when they are half dead
            ["ImpBladeWar"] = Two(D("SALTO DE GUERRA", Move.Leap, Ember, Air.Rise, Element.Fire, every: 7f), D("TAJOS EN LLAMAS", Move.Whirl, Ember, Air.Rise, Element.Fire, every: 7f)),
            ["ImpTridentWar"] = Two(D("PICADO INFERNAL", Move.Dash, Ember, Air.Rise, Element.Fire, every: 6f), D("CORONA DE BRASAS", Move.Nova, Ember, Air.Rise, Element.Fire, n: 8, every: 8f, shot: "fireball")),
            ["ImpCrossbowWar"] = Two(D("ABANICO DE VIROTES", Move.Volley, Acid, Air.Rise, Element.Venom, n: 5, every: 7f, shot: "arrow_demon"), D("FRASCO DE VENENO", Move.Pool, Acid, Air.Rise, Element.Venom, every: 7f, shot: "arrow_demon")),
            ["DemonWar"] = Two(D("SIEGA VIOLETA", Move.Whirl, Violet, Air.Rise, every: 7f, drain: true, shot: "fireball", tint: new Color(0.85f, 0.55f, 1f)), D("ANILLO DE GUERRA", Move.Nova, Violet, Air.Rise, Element.Fire, n: 10, every: 8f, shot: "fireball", tint: new Color(0.85f, 0.55f, 1f))),
            ["DemonAxeWar"] = Two(D("MARTILLO DEL ABISMO", Move.Slam, Ember, Air.Rise, Element.Fire, n: 8, every: 7f), D("CAÍDA DEL VERDUGO", Move.Leap, Ember, Air.Rise, Element.Fire, every: 7f)),
            ["DemonQueenWar"] = Two(D("LANZAS DE ESCARCHA", Move.Spikes, Ice, Air.Rise, Element.Frost, "crystal", 6, 7f, "fireball", new Color(0.55f, 0.85f, 1f)), D("GRITO DE LA REINA", Move.Howl, Ice, Air.Rise, every: 8f, shot: "fireball", tint: new Color(0.55f, 0.85f, 1f))),
            ["DemonGreatWar"] = Two(D("DANZA DE LA GUERRA", Move.Whirl, Ember, Air.Rise, Element.Fire, every: 7f), D("ALIENTO DEL SEÑOR", Move.Beam, Ember, Air.Rise, Element.Fire, "firebeam", every: 7f)),
            ["HellWarlockWar"] = Two(D("COLUMNAS DE PESTE", Move.Pillars, Acid, Air.Rise, Element.Venom, "soulbomb", 6, 7f, "fireball", new Color(0.6f, 1f, 0.4f)), D("PACTO DE SANGRE", Move.Heal, Acid, Air.Rise, fx: "heal", every: 8f, shot: "fireball", tint: new Color(0.6f, 1f, 0.4f))),
            // the cave forms of the Earth (2026-12-25, CaveForms): two abilities in turns and the same last fury, without a word
            ["WerewolfCave"] = Two(D("AULLIDO DEL ABISMO", Move.Howl, Acid, Air.Rise, every: 9f), D("SALTO DE LA BESTIA", Move.Leap, Acid, Air.Rise, drain: true, every: 6f)),
            ["WolfWarriorCave"] = Two(D("ZARPAZO DE RAÍZ", Move.Dash, Acid, Air.Rise, every: 6f), D("REMOLINO DE GARRAS", Move.Whirl, Acid, Air.Rise, every: 7f)),
            ["GoblinAxeCave"] = Two(D("SALTO DE LA VETA", Move.Leap, Gold, Air.Dust, every: 6f), D("PÚAS DE ORO", Move.Spikes, Gold, Air.Rise, fx: "spikes", n: 4, every: 7f)),
            ["GoblinShamanCave"] = Two(D("RITO DEL VACÍO", Move.Heal, Violet, Air.Rise, fx: "heal", every: 8f, shot: "fireball", tint: new Color(0.85f, 0.55f, 1f)), D("ALMAS EXPLOSIVAS", Move.Pillars, Violet, Air.Rise, Element.Venom, fx: "soulbomb", n: 4, every: 8f, shot: "fireball", tint: new Color(0.85f, 0.55f, 1f))),
            ["GoblinVikingCave"] = Two(D("MURO HUNDIDO", Move.Guard, Ghost, Air.Drip), D("MAZO DE MAREA", Move.Slam, Ghost, Air.Drip, n: 5, every: 7f)),
            ["OrcCave"] = Two(D("GOLPE DEL FOSO", Move.Slam, Red, Air.Dust, n: 5, every: 7f), D("EMBATE", Move.Dash, Red, Air.Dust, every: 6f)),
            ["OrcBerserkerCave"] = Two(D("CARNICERÍA", Move.Whirl, Red, Air.Rise, drain: true, every: 6f), D("SALTO DEL CARNICERO", Move.Leap, Red, Air.Rise, every: 6f)),
            ["OrcFrostCave"] = Two(D("GLACIAR", Move.Spikes, Ice, Air.Fall, Element.Frost, fx: "crystal", n: 6, every: 7f), D("MARTILLO DE ESCARCHA", Move.Slam, Ice, Air.Fall, Element.Frost, n: 6, every: 7f)),
            ["OrcCorsairCave"] = Two(D("ANDANADA", Move.Volley, Ghost, Air.Drip, shot: "cannonball", n: 3, every: 7f), D("ABORDAJE", Move.Leap, Ghost, Air.Drip, every: 6f)),
            ["SkeletonCave"] = Two(D("OSARIO", Move.Spikes, Soul, Air.Rise, fx: "spikes", n: 4, every: 7f), D("GIRO DE HUESOS", Move.Whirl, Soul, Air.Rise, every: 7f)),
            ["SkeletonWarriorCave"] = Two(D("TUMBA ABIERTA", Move.Spikes, Soul, Air.Rise, fx: "spikes", n: 7, every: 7f), D("GUARDIA SEPULTADA", Move.Guard, Soul, Air.Rise)),
            ["SkeletonSpearCave"] = Two(D("LANZADA HUNDIDA", Move.Dash, Ghost, Air.Drip, every: 6f), D("GIRO DE MAREA", Move.Whirl, Ghost, Air.Drip, every: 7f)),
            ["SkeletonAxeCave"] = Two(D("LLUVIA DE LAS TUMBAS", Move.Volley, Gold, Air.Rise, shot: "arrow_bone", n: 7, every: 7f), D("ESPINAS DE ARENA", Move.Spikes, Gold, Air.Rise, fx: "spikes", n: 5, every: 7f, shot: "arrow_bone")),
            ["ReaperCave"] = Two(D("COSECHA DEL VACÍO", Move.Pillars, Violet, Air.Rise, Element.Venom, fx: "soulbomb", n: 5, every: 7f), D("SIEGA DEL VACÍO", Move.Whirl, Violet, Air.Rise, drain: true, every: 6f)),
            ["ScytheCultistCave"] = Two(D("SIEGA CARMESÍ", Move.Whirl, Red, Air.Drip, drain: true, every: 6f), D("SALTO DEL VERDUGO", Move.Leap, Red, Air.Drip, drain: true, every: 7f)),
            ["BatCave"] = Two(D("PICADO SANGRIENTO", Move.Dash, Red, Air.Drip, drain: true, every: 5f), D("CHILLIDO", Move.Nova, Red, Air.Drip, n: 6, every: 9f, shot: "fireball", tint: new Color(1f, 0.4f, 0.45f))),
            // the crystal ones (2026-12-29, CaveForms.Crystal): shards out of the ground and off their backs
            ["SlimeGreenCris"] = Two(D("ESQUIRLAS", Move.Spikes, Ice, Air.Rise, fx: "crystal", n: 3, every: 7f), D("BROTE DE CRISTAL", Move.Nova, Ice, Air.Rise, n: 6, every: 8f, shot: "fireball", tint: new Color(0.55f, 0.85f, 1f))),
            ["EyeWatcherCris"] = Two(D("MIRADA DE PRISMA", Move.Beam, Violet, Air.Rise, fx: "eyebeam", every: 7f, shot: "fireball", tint: new Color(0.8f, 0.6f, 1f)), D("CORRO DE AGUJAS", Move.Spikes, Violet, Air.Rise, fx: "crystal", n: 4, every: 7f)),
            ["MinotaurCris"] = Two(D("CORNADA DE AMATISTA", Move.Dash, Violet, Air.Dust, every: 6f), D("SUELO QUEBRADO", Move.Spikes, Violet, Air.Rise, fx: "crystal", n: 5, every: 7f)),
            ["WolfWarriorCris"] = Two(D("SALTO DE CUARZO", Move.Leap, Ice, Air.Rise, every: 6f), D("LOMO ERIZADO", Move.Nova, Ice, Air.Rise, n: 6, every: 8f, shot: "fireball", tint: new Color(0.55f, 0.85f, 1f))),
            ["GoblinAxeCris"] = Two(D("PICAR LA VETA", Move.Spikes, Violet, Air.Rise, fx: "crystal", n: 3, every: 7f), D("SALTO DEL MINERO", Move.Leap, Violet, Air.Dust, every: 6f)),
            ["GoblinShamanCris"] = Two(D("CANTO DEL PRISMA", Move.Heal, Ice, Air.Rise, fx: "heal", every: 8f, shot: "fireball", tint: new Color(0.55f, 0.85f, 1f)), D("ABANICO DE ESQUIRLAS", Move.Volley, Ice, Air.Rise, n: 3, every: 7f, shot: "fireball", tint: new Color(0.55f, 0.85f, 1f))),
            ["SkeletonWarriorCris"] = Two(D("GUARDIA DE CUARZO", Move.Guard, Ice, Air.Rise), D("TUMBA DE CRISTAL", Move.Spikes, Ice, Air.Rise, fx: "crystal", n: 4, every: 7f)),
            ["OrcBerserkerCris"] = Two(D("REMOLINO DE LA GEODA", Move.Whirl, Violet, Air.Rise, every: 7f), D("GEODA ROTA", Move.Slam, Violet, Air.Rise, n: 5, every: 7f)),
            ["SlimeGreenCave"] = Two(D("CHARCO DE CRISTAL", Move.Pool, Ghost, Air.Drip, Element.Venom, every: 7f), D("ESTALLIDO DE ESQUIRLAS", Move.Spikes, Ghost, Air.Rise, fx: "crystal", n: 4, every: 7f)),
            ["EyeWatcherCave"] = Two(D("RAYO DEL VACÍO", Move.Beam, Violet, Air.Rise, fx: "eyebeam", every: 6f, shot: "fireball", tint: new Color(0.85f, 0.55f, 1f)), D("CORONA DEL VACÍO", Move.Nova, Violet, Air.Rise, n: 10, every: 8f, shot: "fireball", tint: new Color(0.85f, 0.55f, 1f))),
            ["TentacleCave"] = Two(D("TINTA PROFUNDA", Move.Pool, Violet, Air.Drip, Element.Venom, every: 7f), D("AZOTE DE CORAL", Move.Spikes, Ghost, Air.Drip, fx: "spikes", n: 6, every: 6f)),
            ["MawCave"] = Two(D("DENTELLADA DE HUESO", Move.Dash, Red, Air.Drip, drain: true, every: 5f), D("SALTO VORAZ", Move.Leap, Red, Air.Drip, drain: true, every: 7f)),
            ["BloodMonsterCave"] = Two(D("MORDISCO DE LA MADRE", Move.Dash, Red, Air.Drip, drain: true, every: 6f), D("LANZAS DE SANGRE", Move.Spikes, Red, Air.Drip, fx: "GiantFx/madre_spike", n: 5, every: 7f)),
            ["BloodToxicCave"] = Two(D("PESTE", Move.Pool, Acid, Air.Drip, Element.Venom, every: 6f), D("ESTALLIDO PÚTRIDO", Move.Nova, Acid, Air.Drip, Element.Venom, n: 8, every: 8f, shot: "fireball", tint: new Color(0.6f, 1f, 0.4f))),
            ["MinotaurCave"] = Two(D("TERREMOTO DEL LABERINTO", Move.Slam, Gold, Air.Dust, n: 8, every: 7f), D("CORNADA", Move.Dash, Gold, Air.Dust, every: 6f)),
            ["KnightFallenCave"] = Two(D("ESTOCADA SEPULTADA", Move.Dash, Soul, Air.Rise, every: 6f), D("GUARDIA DEL REY", Move.Guard, Soul, Air.Rise)),
            ["DarkSpearmanCave"] = Two(D("ESTOCADA DEL VACÍO", Move.Dash, Violet, Air.Rise, every: 5f), D("LANZAS DEL VACÍO", Move.Spikes, Violet, Air.Rise, fx: "spikes", n: 6, every: 7f)),
            ["FireSlugCave"] = Two(D("RÍO DE LAVA", Move.Pool, Ember, Air.Rise, Element.Fire, every: 6f, shot: "fireball"), D("PÚAS DE OBSIDIANA", Move.Spikes, Ember, Air.Rise, Element.Fire, fx: "spikes", n: 5, every: 7f, shot: "fireball")),
            ["FlameSkullCave"] = Two(D("ALIENTO DE BRASA", Move.Beam, Ember, Air.Rise, Element.Fire, fx: "firebeam", every: 6f, shot: "fireball"), D("CORONA DE FUEGO", Move.Nova, Ember, Air.Rise, Element.Fire, n: 9, every: 8f, shot: "fireball")),
            ["ShieldBruteCave"] = Two(D("MURALLA HUNDIDA", Move.Guard, Ghost, Air.Drip), D("ESCUDO CONTRA EL SUELO", Move.Slam, Ghost, Air.Drip, n: 7, every: 7f)),
            // the clan of the Shadow, in the Void (2026-12-25): each one does what its drawing does (Tools/CharAnim/clan_juego.py); nobody says a word
            ["NinjaCalaveraRojo"] = Two(D("ABANICO DE ESTRELLAS", Move.Volley, Red, Air.Rise, n: 3, every: 5f, shot: "VoidFx/estrella"), D("SALTO ATRÁS", Move.Leap, Red, Air.Rise, every: 8f, shot: "VoidFx/estrella")),
            ["SegadorDeCatana"] = Two(D("CINCO GIROS", Move.Whirl, Red, Air.Rise, n: 5, every: 6f), D("SIEGA DE LA NOCHE", Move.Slam, Violet, Air.Rise, n: 6, every: 8f)),
            ["AcechadorCalavera"] = Two(D("HUMO Y FILO", Move.Dash, Violet, Air.Rise, every: 4.5f), D("SALTO DE LA SOMBRA", Move.Leap, Violet, Air.Rise, every: 7f)),
            ["NinjaDeLaBufanda"] = Two(D("TRES PASOS", Move.Dash, Red, Air.Rise, every: 3.4f), D("REMOLINO DE TELA", Move.Whirl, Red, Air.Rise, every: 8f)),
            ["GarrasDelSombrero"] = Two(D("EL SOMBRERO VUELVE", Move.Volley, Violet, Air.Rise, n: 1, every: 4.5f, shot: "VoidFx/sombrero"), D("GARRAS EN CORRO", Move.Whirl, Violet, Air.Rise, every: 8f, shot: "VoidFx/sombrero")),
            ["VigiaDelOjo"] = Two(D("LA MIRADA", Move.Beam, Red, Air.Rise, fx: "eyebeam", every: 5f, shot: "VoidFx/esfera"), D("CORONA DE PUPILAS", Move.Nova, Red, Air.Rise, n: 9, every: 9f, shot: "VoidFx/esfera")),
            ["HuespedDelCiempies"] = Two(D("MORDISCO LARGO", Move.Dash, Acid, Air.Drip, Element.Venom, every: 5f, drain: true), D("NIDO ABIERTO", Move.Pool, Acid, Air.Drip, Element.Venom, every: 8f)),
            ["CapaEmboscada"] = Two(D("BAJO TU SOMBRA", Move.Leap, Violet, Air.Rise, every: 5f), D("PÚAS DE NOCHE", Move.Spikes, Violet, Air.Rise, fx: "VoidFx/puas_vacio", n: 5, every: 8f)),
            ["CentinelaIaido"] = Two(D("UN SOLO CORTE", Move.Dash, Steel, Air.Rise, every: 5f), D("GUARDIA VACÍA", Move.Guard, Steel, Air.Rise)),
            ["ReptadorDeSombra"] = Two(D("SALTO BAJO", Move.Leap, Violet, Air.Drip, every: 5f), D("ONDA", Move.Slam, Violet, Air.Drip, n: 7, every: 8f)),
            ["RoninDeSangre"] = Two(D("HILERA DE FILOS", Move.Spikes, Red, Air.Drip, fx: "GiantFx/madre_spike", n: 8, every: 5f), D("SED", Move.Dash, Red, Air.Drip, every: 6f, drain: true)),
            ["NucleoOscuro"] = Two(D("RAYO RECTO", Move.Beam, Violet, Air.Rise, fx: "eyebeam", every: 5f, shot: "VoidFx/esfera", tint: new Color(0.85f, 0.6f, 1f)), D("ESPINAS DEL NÚCLEO", Move.Spikes, Violet, Air.Rise, fx: "VoidFx/puas_vacio", n: 9, every: 6f, shot: "VoidFx/esfera")),
            ["VacioArbol"] = D("", Move.None, Soul, Air.Rise, shot: "VoidFx/esfera"), ["VacioEco"] = D("", Move.None, Ghost, Air.Rise, shot: "VoidFx/esfera"), ["VacioSepulturero"] = D("", Move.None, Bone, Air.Dust, shot: "VoidFx/esfera"),
            ["VacioCarcelero"] = D("", Move.None, Red, Air.Rise, shot: "VoidFx/esfera"), ["VacioLeviatan"] = D("", Move.None, Ghost, Air.Drip, shot: "VoidFx/esfera"), ["VacioNadie"] = D("", Move.None, Violet, Air.Rise, shot: "VoidFx/esfera"),
            // bosses with a mind of their own (BossBrain): only the particles and the shots
            ["OrcChieftain"] = D("", Move.None, Gold, Air.Dust), ["BloodMother"] = D("", Move.None, Red, Air.Drip), ["DemonLord"] = D("", Move.None, Ember, Air.Rise, shot: "fireball"),
            ["FrostColossus"] = D("", Move.None, Ice, Air.Fall), ["Summoner"] = D("", Move.None, Violet, Air.Rise, shot: "fireball", tint: new Color(0.85f, 0.55f, 1f)),
            ["LichSoul"] = D("", Move.None, Soul, Air.Rise), ["LichFrost"] = D("", Move.None, Ice, Air.Fall), ["LichEmber"] = D("", Move.None, Ember, Air.Rise, shot: "fireball"),
            ["LichBlood"] = D("", Move.None, Red, Air.Drip), ["LichInferno"] = D("", Move.None, Gold, Air.Rise, shot: "fireball"), ["LichPlague"] = D("", Move.None, Violet, Air.Rise),
        };

        static string Key(string id) => id == "Devil" ? "HellDevil" : id ?? "";
        public static bool Has(string id) => Defs.ContainsKey(Key(id));
        public static string NameOf(string id) => Defs.TryGetValue(Key(id), out var d) ? d.name : "";
        public static Move MoveOf(string id) => Defs.TryGetValue(Key(id), out var d) ? d.move : Move.None;

        static float _anyNext;                 // two abilities never start at the same instant

        EnemyController _e; Def _d; SpriteRenderer _sr; bool _moves; float _next, _mote, _liftUntil, _guardUntil; bool _guarding; Vector2 _last;
        public int Used { get; private set; }
        public Move Last { get; private set; }

        public static EnemySkill Attach(EnemyController e)
        {
            if (e == null || !Defs.TryGetValue(Key(e.typeId), out var d)) return null;
            var s = e.GetComponent<EnemySkill>(); if (s) return s;
            s = e.gameObject.AddComponent<EnemySkill>(); s._e = e; s._d = d; s._sr = e.GetComponentInChildren<SpriteRenderer>();
            s._moves = d.move != Move.None && !e.ally && e.GetComponent<BossBrain>() == null && e.GetComponent<SummonerBoss>() == null;
            s._next = Time.time + Random.Range(3f, 6f);
            e.health.Damaged += s.OnHurt; e.health.Died += s.OnDied;
            return s;
        }

        void OnDestroy() { if (_e && _e.health) { _e.health.Damaged -= OnHurt; _e.health.Died -= OnDied; } }

        bool Glows => _d.air != Air.Dust && _d.air != Air.Drip && _d.c != Bone && _d.c != Steel;
        Vector2 Feet => transform.position;
        /// <summary>Only Hell shouts the names of its blows; on Earth they just strike (user, 2026-12-25).</summary>
        bool Loud => HellDimension.Contains(transform.position);
        int Dmg(int add = 0) => Mathf.Max(1, (_e.ranged ? Mathf.Max(_e.damage, _e.rangedDamage) : _e.damage) + add);
        public void ForceNext() { _next = 0f; _anyNext = 0f; }

        // ------------------------------------------------------------ particles
        void Update()
        {
            if (_e.health.IsDead || _e.Asleep || _e.Hidden || GameManager.Paused) return;
            if (_guarding && Time.time > _guardUntil) { _guarding = false; _e.shielded = false; }
            if (Time.time < _mote) return;
            _mote = Time.time + Random.Range(0.14f, 0.3f) / Mathf.Max(0.35f, GfxSettings.ParticleMul);
            if (GfxSettings.ParticleMul <= 0f) return;
            float s = _e.Scale; Vector2 at = Feet + new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(0.1f, 0.9f)) * s;
            switch (_d.air)
            {
                case Air.Rise: Motes.One(at, new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.5f, 1.1f)), _d.c, 0.8f, Random.value < 0.3f ? 2f : 1f); break;
                case Air.Fall: Motes.One(at + Vector2.up * 0.4f * s, new Vector2(Random.Range(-0.2f, 0.2f), -0.55f), _d.c, 0.9f, Random.value < 0.4f ? 2f : 1f); break;
                case Air.Drip: if (Random.value < 0.6f) Motes.One(at, new Vector2(0f, -0.8f), _d.c, 0.35f, 1f, false); break;
                case Air.Dust: if ((Feet - _last).sqrMagnitude > 0.02f) Motes.One(Feet + new Vector2(Random.Range(-0.2f, 0.2f), 0.05f), new Vector2(Random.Range(-0.4f, 0.4f), 0.35f), _d.c, 0.4f, 2f, false); break;
            }
            _last = Feet;
        }

        void LateUpdate()
        {
            NatureLate();
            if (_liftUntil > 0f && Time.time > _liftUntil) { _liftUntil = 0f; if (_sr) _sr.transform.localPosition = Vector3.zero; }
        }

        void OnHurt(DamageInfo d)
        {
            if (d.amount <= 0) return; Motes.Fan(_e.Body, d.direction, _d.c, 5, 3f, 90f, Glows);
            if (_d.also == null || Furious || _e.ally || _e.health.IsDead || _e.health.hp * 2 > _e.health.maxHP) return;
            Furious = true; _e.Frenzy(30f); _next = Time.time + 0.6f;                                   // half dead: the warrior's last fury
            if (Loud) UIRoot.Popup(_e.Body + Vector2.up * 1.1f * _e.Scale, "¡FURIA DE GUERRA!", _d.c); Motes.Ring(Feet, _d.c, 26, 5f); Motes.Burst(_e.Body, _d.c, 18, 3f); Sfx.Voice(_e, "alert", 1f); CameraFollow.Shake(0.2f, 0.06f);
        }
        /// <summary>A warrior form that is fighting its last half.</summary>
        public bool Furious { get; private set; }
        /// <summary>How many abilities this kind has.</summary>
        public static int CountOf(string id) => KitOf(id).Length;
        void OnDied()
        {
            if (_guarding) { _guarding = false; _e.shielded = false; }
            if (_sr) _sr.transform.localPosition = Vector3.zero;
            Motes.Burst(_e.Body, _d.c, 20, 3f, Glows, 1.6f, 0.35f * _e.Scale);
        }

        /// <summary>The trail of a normal blow, at the instant it cuts.</summary>
        public void Swing(bool heavy) => Motes.Fan(_e.AttackPoint(0.5f), _e.facing, _d.c, heavy ? 12 : 6, heavy ? 5f : 3.5f, 110f, Glows);

        /// <summary>Longest side, in pixels, of the art that has a small version in Resources/Chico (Tools/ArtGen2/efectos_chicos.py).</summary>
        static readonly Dictionary<string, int> Big = new Dictionary<string, int> { ["crystal"] = 73, ["firepillar"] = 55, ["skullpillar"] = 57, ["soulbomb"] = 52, ["fireball"] = 24, ["eyebeam"] = 31, ["firebeam"] = 31, ["VoidFx/esfera"] = 24, ["VoidFx/puas_vacio"] = 40, ["GiantFx/madre_spike"] = 60 };

        /// <summary>Nothing an enemy throws may be bigger than its own body: the small ones get the small drawing. <paramref name="share"/>: how much of its height it may fill.</summary>
        public static string Fit(EnemyController e, string art, float share)
        {
            if (e == null || e.isBoss || string.IsNullOrEmpty(art) || !Big.TryGetValue(art, out int px) || px <= Tall(e) * share) return art;
            return "Chico/" + art.Substring(art.LastIndexOf('/') + 1);
        }
        /// <summary>Its height in pixels.</summary>
        public static float Tall(EnemyController e) => 2f * e.bodyHeight * e.Scale * 16f;

        /// <summary>Its own projectile (the pack's fireball, cannonball, arrows) instead of the common one.</summary>
        public void Dress(Projectile p)
        {
            if (p == null) return;
            var f = PackFx.Frames(Fit(_e, _d.shot, 0.65f)); if (f.Length == 0) return;
            if (_d.shot == "fireball" && f.Length > 4) f = new[] { f[0], f[1], f[2], f[3] };         // the rest is the explosion
            var sr = p.GetComponentInChildren<SpriteRenderer>(); if (sr == null) return;
            sr.sprite = f[0]; sr.color = _d.tint;
            var an = sr.GetComponent<SpriteAnim>();
            if (f.Length > 1 && an == null) { an = sr.gameObject.AddComponent<SpriteAnim>(); an.fps = 12f; }
            if (an != null) { an.frames = f; an.loop = true; an.destroyAtEnd = false; }
            if (_d.shot != "cannonball" && _d.shot != "arrow_bone") p.gameObject.AddComponent<MoteTrail>().color = _d.c;
        }

        // ------------------------------------------------------------ the ability
        public bool Wants(Actor p, float dist)
        {
            if (!_moves || _e.ally || p == null || Time.time < _next || Time.time < _anyNext) return false;
            var first = _d; do { if (Fits(dist)) return true; if (_d.also == null) return false; _d = _d.also; } while (_d != first); return false;       // another one may suit better from here
        }
        bool Fits(float dist)
        {
            switch (_d.move)
            {
                case Move.Slam: case Move.Whirl: return dist < 2.2f * _e.Scale;
                case Move.Guard: return dist < 3f;
                case Move.Leap: return dist > 1.8f && dist < 5.5f;
                case Move.Dash: return dist > 1.6f && dist < 5.5f;
                case Move.Spikes: return dist > 1.2f && dist < 6f;
                case Move.Beam: return dist > 1.5f && dist < 7f;
                case Move.Pool: return dist < 5f;
                case Move.Howl: return dist < 8f;
                case Move.Heal: return Wounded();
                case Move m when m > Move.Guard: return FitsNature(dist);
                default: return dist < 7.5f;
            }
        }

        bool Wounded()
        {
            foreach (var o in EnemyController.Active)
                if (Friend(o, 6f) && o.health.hp < o.health.maxHP * 0.75f) return true;
            return false;
        }

        bool Friend(EnemyController o, float r) => o != null && !o.ally && !o.isBoss && !o.health.IsDead && !o.Asleep && ((Vector2)o.transform.position - Feet).sqrMagnitude < r * r;

        Vector2 Ground(Vector2 at) { var w = WorldInfo.Current; return w == null || w.Walkable(at) ? at : Feet + (at - Feet) * 0.5f; }
        void Strike(Vector2 at, float r, float delay, int dmg, float scale = 1f, float pool = 0f) => SkillMark.Spawn(at, r, delay, dmg, _e, _d.fx, _d.c, _d.tint, _d.el, scale, pool);
        void Blow(float r, int dmg) => Combat.Hit(_e.Body, r, new DamageInfo { amount = dmg, knockback = 7f, source = _e.health.team, heavy = true, element = _d.el }, transform);

        public IEnumerator Use(Actor p) { yield return Perform(p); if (_d.also != null) _d = _d.also; }
        IEnumerator Perform(Actor p)
        {
            _next = Time.time + _d.every * Random.Range(0.85f, 1.25f) * (_e.Enraged ? 0.7f : 1f); _anyNext = Time.time + 0.8f; Used++; Last = _d.move;
            if (Loud) UIRoot.Popup(_e.Body + Vector2.up * 0.9f * _e.Scale, _d.name, _d.c);
            Vector2 aim = (p.Body - _e.Body).normalized; _e.Face(aim); _e.Glide(Vector2.zero);
            float s = _e.Scale;
            if (_d.move > Move.Guard) { yield return Natural(p, aim); yield break; }
            switch (_d.move)
            {
                case Move.Slam:
                {
                    _e.Freeze(1.1f); _e.PlayAnim("HeavyAttack"); float r = 1.7f * s;
                    Motes.Gather(Feet, _d.c, 14, r, 0.5f);
                    SkillMark.Spawn(Feet, r, 0.6f, Dmg(1), _e, "", _d.c, _d.tint, _d.el, 1f);
                    yield return new WaitForSeconds(0.6f);
                    WeaponFx.Play("shockwave", Feet, _d.c, 1.5f * s, 16f, 5); Motes.Ring(Feet, _d.c, 22, 4.5f, Glows); CameraFollow.Shake(0.2f, 0.1f);
                    // the strong ones also crack the ground around
                    if (_d.n > 3) for (int i = 0; i < _d.n; i++) { float a = i * 360f / _d.n; Strike(Ground(Feet + (Vector2)(Quaternion.Euler(0, 0, a) * Vector2.right) * (r + 0.9f)), 0.6f, 0.45f, Dmg(-1)); }
                    yield return new WaitForSeconds(0.4f); break;
                }
                case Move.Whirl:
                {
                    _e.Freeze(1.5f); Motes.Gather(_e.Body, _d.c, 12); yield return new WaitForSeconds(0.45f);
                    for (int i = 0; i < 3; i++)
                    {
                        if (p != null) aim = (p.Body - _e.Body).normalized;
                        _e.Face(i % 2 == 0 ? aim : -aim); if (i != 1) _e.PlayAnim("Attack");
                        _e.Glide(aim * 3f); Blow(1.25f * s, Dmg()); Motes.Ring(_e.Body, _d.c, 16, 5f, Glows);
                        Sfx.PlayAt("heavy_swing", Feet, 0.6f);
                        yield return new WaitForSeconds(0.28f);
                    }
                    _e.Glide(Vector2.zero); yield return new WaitForSeconds(0.2f); break;
                }
                case Move.Leap:
                {
                    Vector2 to = Ground((Vector2)p.transform.position + (p is PlayerController ? EnemyWits.HeroVelocity * 0.4f : Vector2.zero)); const float air = 0.55f;
                    _e.Freeze(0.35f + air + 0.35f); Motes.Burst(Feet, Dirt, 6, 1.5f, false);
                    SkillMark.Spawn(to, 1.1f, 0.35f + air, Dmg(1), _e, "", _d.c, _d.tint, _d.el, 1f);
                    yield return new WaitForSeconds(0.35f);
                    _e.PlayAnim("HeavyAttack"); _liftUntil = Time.time + air + 0.1f; Vector2 v = (to - Feet) / air;
                    for (float t = 0; t < air; t += Time.deltaTime)
                    {
                        _e.Glide(v); if (_sr) _sr.transform.localPosition = new Vector3(0, Mathf.Sin(t / air * Mathf.PI) * 1.3f / Mathf.Max(0.1f, s), 0);
                        yield return null;
                    }
                    _e.Glide(Vector2.zero); if (_sr) _sr.transform.localPosition = Vector3.zero;
                    Motes.Ring(Feet, _d.c, 16, 3.5f, Glows); if (_d.drain) Drink(p, 1.2f);
                    yield return new WaitForSeconds(0.3f); break;
                }
                case Move.Dash:
                {
                    _e.Freeze(1.25f); Motes.Gather(_e.Body, _d.c, 12); 
                    yield return new WaitForSeconds(0.4f);
                    if (p != null) aim = EnemyWits.Lead(_e.Body, p, 10.5f);
                    _e.Face(aim); _e.PlayAnim("HeavyAttack"); Sfx.PlayAt("heavy_swing", Feet, 0.6f);
                    bool hit = false; float mark = 0f;
                    for (float t = 0; t < 0.4f; t += Time.deltaTime)
                    {
                        _e.Glide(aim * 10.5f); Motes.One(_e.Body + Random.insideUnitCircle * 0.3f, -aim, _d.c, 0.4f, 2f, Glows);
                        if (t > mark) { mark += 0.09f; Echo(); }
                        if (!hit && p != null && (p.Body - _e.Body).magnitude < 0.75f * s)
                        {
                            hit = p.health.Damage(new DamageInfo { amount = Dmg(1), knockback = 6f, direction = aim, source = _e.health.team, element = _d.el, attacker = transform });
                            if (hit) { Motes.Fan(p.Body, aim, _d.c, 14, 5f, 80f, Glows); if (_d.drain) Drink(p, 99f); }
                        }
                        yield return null;
                    }
                    _e.Glide(Vector2.zero); yield return new WaitForSeconds(0.35f); break;
                }
                case Move.Howl:
                {
                    _e.Freeze(0.9f); _e.PlayAnim("CastSpell"); Sfx.Voice(_e, "alert", 1f); Motes.Ring(Feet, _d.c, 26, 6f);
                    foreach (var o in new List<EnemyController>(EnemyController.Active)) if (Friend(o, 8f)) { o.Alert(); o.Frenzy(6f); Motes.Burst(o.Body, _d.c, 8, 1.5f); }
                    yield return new WaitForSeconds(0.7f); break;
                }
                case Move.Heal:
                {
                    _e.Freeze(1.2f); _e.PlayAnim("CastSpell"); Motes.Gather(_e.Body, _d.c, 16, 1.4f, 0.6f); Sfx.PlayAt("magic", Feet, 0.6f);
                    yield return new WaitForSeconds(0.7f);
                    foreach (var o in new List<EnemyController>(EnemyController.Active))
                        if (Friend(o, 6f)) { int got = o.health.Heal(Mathf.Max(1, o.health.maxHP / 4)); if (got > 0) UIRoot.Popup(o.Body + Vector2.up * 0.6f, "+" + got, _d.c); PackFx.Play(_d.fx, o.transform.position, Color.white, 1f, 8f); Motes.Burst(o.Body, _d.c, 8, 1f); }
                    yield return new WaitForSeconds(0.4f); break;
                }
                case Move.Spikes:
                {
                    _e.Freeze(1.1f); _e.PlayAnim("HeavyAttack"); Motes.Gather(Feet, _d.c, 10);
                    yield return new WaitForSeconds(0.35f);
                    for (int i = 0; i < _d.n; i++) Strike(Feet + aim * (1.1f + i * 0.95f), 0.6f, 0.4f + i * 0.13f, Dmg());
                    yield return new WaitForSeconds(0.6f); break;
                }
                case Move.Pillars:
                {
                    _e.Freeze(1.2f); _e.PlayAnim("CastSpell"); PackFx.Play("circle", Feet, Color.Lerp(_d.c, Color.white, 0.4f), 1.3f, 10f, -20); Motes.Gather(_e.Body, _d.c, 18, 1.3f, 0.5f); Sfx.PlayAt("magic", Feet, 0.7f);
                    yield return new WaitForSeconds(0.45f);
                    for (int i = 0; i < _d.n && p != null; i++)
                    {
                        Vector2 at = (Vector2)p.transform.position + (i == 0 ? Vector2.zero : Random.insideUnitCircle.normalized * Random.Range(1.2f, 2.4f));
                        Strike(at, 0.85f, 0.75f + i * 0.12f, Dmg());
                    }
                    yield return new WaitForSeconds(0.6f); break;
                }
                case Move.Beam:
                {
                    _e.Freeze(1.4f); _e.PlayAnim("SpecialAttack"); const float len = 7f;
                    // the line it will burn is drawn first: get out of it
                    for (float t = 0; t < 0.65f; t += 0.05f)
                    {
                        if (t < 0.35f && p != null) { aim = (p.Body - _e.Body).normalized; _e.Face(aim); }
                        for (int i = 0; i < 4; i++) Motes.One(_e.Body + aim * Random.Range(0.4f, len), Vector2.zero, new Color(_d.c.r, _d.c.g, _d.c.b, 0.8f), 0.12f, 1f);
                        yield return new WaitForSeconds(0.05f);
                    }
                    Vector2 a = _e.Body, b = a + aim * len; PackFx.Beam(Fit(_e, _d.fx, 1f), a + aim * 0.3f, b, _d.tint); Sfx.PlayAt("fireball", a, 0.7f);
                    for (int i = 0; i < 16; i++) Motes.Burst(a + aim * (len * i / 16f), _d.c, 1, 1.2f);
                    if (p != null && !p.health.IsDead)
                    {
                        Vector2 q = p.Body - a; float along = Vector2.Dot(q, aim);
                        if (along > 0f && along < len && (q - aim * along).magnitude < 0.5f)
                            p.health.Damage(new DamageInfo { amount = Dmg(1), knockback = 5f, direction = aim, source = _e.health.team, element = _d.el, ranged = true, attacker = transform });
                    }
                    yield return new WaitForSeconds(0.4f); break;
                }
                case Move.Volley: case Move.Nova:
                {
                    bool ring = _d.move == Move.Nova;
                    _e.Freeze(1.1f); _e.PlayAnim(ring ? "CastSpell" : "SpecialAttack"); Motes.Gather(_e.Body, _d.c, 14, 1f, 0.45f);
                    yield return new WaitForSeconds(0.5f);
                    if (p != null) aim = (p.Body - _e.Body).normalized;
                    var ga = GameAssets.I; bool arrow = _d.shot.StartsWith("arrow"); Sfx.PlayAt(arrow ? "crossbow_shot" : "fireball", Feet, 0.8f);
                    for (int i = 0; i < _d.n && ga; i++)
                    {
                        Vector2 d = Quaternion.Euler(0, 0, ring ? i * 360f / _d.n : (i - (_d.n - 1) / 2f) * 13f) * aim;
                        var pr = Projectile.Fire(arrow ? ga.arrowPrefab : ga.fireballPrefab, _e.Body + d * 0.5f * s, d, ring ? 4.5f : 7f, Dmg(), _e.health.team, transform);
                        if (pr) { pr.element = _d.el; Dress(pr); }
                    }
                    Motes.Fan(_e.Body + aim * 0.4f, aim, _d.c, 12, 4f, ring ? 360f : 60f, Glows);
                    yield return new WaitForSeconds(0.4f); break;
                }
                case Move.Pool:
                {
                    _e.Freeze(0.9f); _e.PlayAnim("HeavyAttack"); Sfx.PlayAt("spit", Feet, 0.8f); Vector2 to = Ground(p.transform.position);
                    Motes.Fan(_e.Body, aim, _d.c, 14, 5f, 40f, Glows);
                    Strike(to, 1.05f, 0.7f, Dmg(-1), 1f, 3.6f);
                    yield return new WaitForSeconds(0.6f); break;
                }
                case Move.Guard:
                {
                    // behind the shield for a moment, then a rush with it
                    _e.Freeze(2f); _e.PlayAnim("Dodge"); _guarding = true; _guardUntil = Time.time + 1f; _e.shielded = true; Sfx.PlayAt("block", Feet, 0.7f);
                    for (float t = 0; t < 0.9f; t += 0.1f) { if (p != null) { aim = (p.Body - _e.Body).normalized; _e.Face(aim); } Motes.One(_e.Body + aim * 0.45f + Random.insideUnitCircle * 0.35f, Vector2.up * 0.4f, _d.c, 0.35f, 2f); yield return new WaitForSeconds(0.1f); }
                    _guarding = false; _e.shielded = false; _e.PlayAnim("HeavyAttack");
                    for (float t = 0; t < 0.22f; t += Time.deltaTime) { _e.Glide(aim * 8f); yield return null; }
                    _e.Glide(Vector2.zero); Combat.Hit(_e.AttackPoint(0.6f), 0.95f * s, new DamageInfo { amount = Dmg(1), knockback = 11f, source = _e.health.team, heavy = true, element = _d.el }, transform);
                    Motes.Fan(_e.AttackPoint(0.5f), aim, _d.c, 16, 5f, 100f, Glows); WeaponFx.Play("impact", _e.AttackPoint(0.7f), _d.c, 1f);
                    yield return new WaitForSeconds(0.4f); break;
                }
            }
        }

        /// <summary>It drinks what it bit.</summary>
        void Drink(Actor p, float reach)
        {
            if (p == null || (p.Body - _e.Body).magnitude > reach) return;
            int n = _e.health.Heal(Mathf.Max(1, _e.health.maxHP / 8)); if (n > 0) UIRoot.Popup(_e.Body + Vector2.up * 0.6f, "+" + n, _d.c);
            Motes.Gather(_e.Body, Red, 12, 0.9f, 0.4f);
        }

        /// <summary>A fading copy of the body left behind by a dash.</summary>
        void Echo()
        {
            if (_sr == null || _sr.sprite == null) return;
            var go = new GameObject("fx_echo"); go.transform.SetPositionAndRotation(_sr.transform.position, _sr.transform.rotation); go.transform.localScale = _sr.transform.lossyScale;
            var r = go.AddComponent<SpriteRenderer>(); r.sprite = _sr.sprite; r.flipX = _sr.flipX; r.sortingOrder = _sr.sortingOrder - 1; r.color = new Color(_d.c.r, _d.c.g, _d.c.b, 0.45f);
            Destroy(go, 0.22f);
        }
    }

    /// <summary>Leaves particles behind a projectile.</summary>
    public class MoteTrail : MonoBehaviour
    {
        public Color color = Color.white; float _next;
        void Update() { if (Time.time < _next) return; _next = Time.time + 0.04f; Motes.One((Vector2)transform.position + Random.insideUnitCircle * 0.1f, Random.insideUnitCircle * 0.4f, color, 0.35f, Random.value < 0.4f ? 2f : 1f); }
    }
}
