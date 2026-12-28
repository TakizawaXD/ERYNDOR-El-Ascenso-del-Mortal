using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>What each creature is, apart from how it fights (2026-12-26): its nature (how it lives when nobody bothers it, Habits), the place it makes its own (Dens), what
    /// it hunts, whether it sleeps by day, what its young come out of and what it throws. The first key contained in the type wins, so the precise ones go first.</summary>
    public static class SpeciesDB
    {
        public enum Nature { Folk, Pack, Hunter, Herd, Spider, Fungus, Burrower, Flyer, Insect, Swamp, Ooze, Flesh, Undead, Spirit, Stone, Demon, Shadow }
        public class Info
        {
            public Nature nature; public string home, egg = "", thrown = "hacha", lobbed = "roca", young = ""; public bool night, hunts;
            /// <summary>It does not touch the ground: no ice, no webs, no holes.</summary>
            public bool Light => nature == Nature.Flyer || nature == Nature.Spirit;
            /// <summary>What it brings into the world.</summary>
            public string Young(string own) => young != "" ? young : own;
        }
        static Info I(Nature n, string home, bool night = false, bool hunts = false, string egg = "", string thrown = "hacha", string lobbed = "roca", string young = "") => new Info { nature = n, home = home, night = night, hunts = hunts, egg = egg, thrown = thrown, lobbed = lobbed, young = young };

        static readonly (string key, Info i)[] Map =
        {
            // the great bosses that call others
            ("JefeSenescal", I(Nature.Undead, "osario", egg: "tumba", young: "Skeleton")), ("JefeReyCaido", I(Nature.Undead, "osario", egg: "tumba", young: "SkeletonWarrior")), ("JefeReinaEscarabajo", I(Nature.Insect, "nido", egg: "huevo", young: "Escarabajo")),
            ("JefeArchibrujo", I(Nature.Demon, "infernal", egg: "circulo", young: "ImpSwarm")), ("JefeFenrak", I(Nature.Pack, "hielo")), ("JefeMinoEscarcha", I(Nature.Herd, "hielo")), ("JefeMicelia", I(Nature.Fungus, "hongos")), ("JefeCorazonMagma", I(Nature.Stone, "igneo")), ("JefeInfernal", I(Nature.Demon, "igneo")), ("Jefe", I(Nature.Stone, "ruinas")),
            // spiders and mushrooms
            ("AranaCristal", I(Nature.Spider, "cristal", hunts: true, egg: "huevo")), ("TejedoraTumbas", I(Nature.Spider, "aranas", true, true, "huevo")), ("Micelio", I(Nature.Fungus, "hongos", egg: "brote")),
            // what digs
            ("GusanoArena", I(Nature.Burrower, "tuneles", hunts: true)), ("CienpiesVolcanico", I(Nature.Burrower, "igneo", hunts: true)), ("HuespedDelCiempies", I(Nature.Shadow, "sombra")), ("RataGigante", I(Nature.Burrower, "tuneles", true)), ("SierpeEscarcha", I(Nature.Burrower, "hielo", hunts: true)),
            // hunters
            ("LoboColosal", I(Nature.Pack, "manada", true, true)), ("LoboSarnoso", I(Nature.Pack, "manada", true, true)), ("Carronera", I(Nature.Pack, "manada", hunts: true)), ("RaptorRojo", I(Nature.Pack, "nido", hunts: true)), ("Hellhound", I(Nature.Pack, "infernal", hunts: true)), ("Werewolf", I(Nature.Pack, "manada", true, true)), ("WolfWarrior", I(Nature.Pack, "manada", true, true)),
            ("PanteraSombra", I(Nature.Hunter, "manada", true, true)), ("AcechadorGlacial", I(Nature.Hunter, "hielo", hunts: true)), ("QuimeraFallida", I(Nature.Hunter, "sangre", true, true)), ("OsoGuerra", I(Nature.Hunter, "manada", hunts: true)), ("TiranoAncestral", I(Nature.Hunter, "nido", hunts: true)), ("Abominable", I(Nature.Hunter, "hielo", hunts: true, lobbed: "nieve")), ("DevoradorOseo", I(Nature.Hunter, "osario", true, true)),
            // herds
            ("MamutHelado", I(Nature.Herd, "hielo")), ("CiervoCorrupto", I(Nature.Herd, "sangre")), ("HellMinotaur", I(Nature.Herd, "infernal")), ("Minotaur", I(Nature.Herd, "ruinas")), ("BestiaObsidiana", I(Nature.Herd, "igneo")),
            // insects and shells
            ("AvispaDorada", I(Nature.Flyer, "nido", egg: "celda")), ("MantisCerezo", I(Nature.Insect, "nido", hunts: true)), ("Escarabajo", I(Nature.Insect, "nido")), ("EscorpionTitan", I(Nature.Insect, "tuneles", true, true)), ("CangrejoAcorazado", I(Nature.Insect, "pantano")),
            // the marsh
            ("SapoVenenoso", I(Nature.Swamp, "pantano", hunts: true)), ("ReptilPantano", I(Nature.Swamp, "pantano", hunts: true)), ("Basilisco", I(Nature.Swamp, "nido", egg: "huevo")), ("Tentacle", I(Nature.Swamp, "pantano")), ("Slime", I(Nature.Ooze, "pantano")), ("LavaSlime", I(Nature.Ooze, "igneo")), ("FireSlug", I(Nature.Ooze, "igneo")),
            // wings
            ("HellBat", I(Nature.Flyer, "infernal", true)), ("BatCave", I(Nature.Flyer, "tuneles", true)), ("Bat", I(Nature.Flyer, "tuneles", true)), ("HellBloodFlyer", I(Nature.Flyer, "sangre")), ("DracoMagma", I(Nature.Hunter, "igneo", hunts: true)), ("FlameSkull", I(Nature.Flyer, "igneo", true)),
            // flesh
            ("Blood", I(Nature.Flesh, "sangre")), ("Engendro", I(Nature.Flesh, "sangre")), ("Maw", I(Nature.Flesh, "sangre", hunts: true)), ("Aberracion", I(Nature.Flesh, "sangre")), ("TitanCarne", I(Nature.Flesh, "sangre")), ("MilBocas", I(Nature.Flesh, "sangre")),
            // the dead and the ghosts
            ("Esqueleto", I(Nature.Undead, "osario", true, thrown: "hueso")), ("SkeletonAxe", I(Nature.Undead, "osario", true, thrown: "hueso", lobbed: "flecha")), ("SkeletonSpear", I(Nature.Undead, "osario", true, thrown: "lanza")), ("Skeleton", I(Nature.Undead, "osario", true, thrown: "hueso")), ("Descompuesto", I(Nature.Undead, "osario", true)), ("KnightFallen", I(Nature.Undead, "osario", true)), ("CaballeroMaldito", I(Nature.Undead, "osario", true)),
            ("Wraith", I(Nature.Spirit, "osario", true)), ("Reaper", I(Nature.Spirit, "osario", true)), ("Espectro", I(Nature.Spirit, "osario", true)), ("EyeWatcher", I(Nature.Spirit, "ruinas", true)), ("HellEye", I(Nature.Spirit, "infernal")),
            // stone and metal
            ("Petrificado", I(Nature.Stone, "ruinas")), ("GuardianAntiguo", I(Nature.Stone, "ruinas")), ("CentinelaCeleste", I(Nature.Stone, "ruinas", thrown: "disco")), ("ColosoCristal", I(Nature.Stone, "cristal")), ("LavaGolem", I(Nature.Stone, "igneo", lobbed: "brasa")), ("ShieldBrute", I(Nature.Stone, "ruinas")), ("VerdugoBrasas", I(Nature.Demon, "igneo")),
            // people
            ("GoblinRider", I(Nature.Folk, "campamento", thrown: "lanza")), ("Goblin", I(Nature.Folk, "campamento")), ("OrcFrost", I(Nature.Folk, "hielo", lobbed: "nieve")), ("OrcDesert", I(Nature.Folk, "campamento", thrown: "sable")), ("OrcCorsair", I(Nature.Folk, "campamento", lobbed: "barril")), ("BerserkerMagma", I(Nature.Folk, "igneo")), ("Orc", I(Nature.Folk, "campamento")), ("DarkSpearman", I(Nature.Folk, "ruinas", thrown: "lanza")), ("ScytheCultist", I(Nature.Folk, "sangre", true)),
            // Hell
            ("ImpCrossbow", I(Nature.Demon, "infernal", lobbed: "flecha")), ("ImpTrident", I(Nature.Demon, "infernal", thrown: "tridente")), ("ImpSwarm", I(Nature.Demon, "infernal", egg: "circulo")), ("Imp", I(Nature.Demon, "infernal")), ("HellKnightSpear", I(Nature.Demon, "infernal", thrown: "lanza")), ("DemonQueen", I(Nature.Demon, "infernal", egg: "circulo", young: "ImpBlade")), ("HellWarlock", I(Nature.Demon, "infernal", egg: "circulo", young: "ImpSwarm")), ("Demon", I(Nature.Demon, "infernal")), ("Hell", I(Nature.Demon, "infernal")),
            // the Void
            ("GarrasDelSombrero", I(Nature.Shadow, "sombra", thrown: "VoidFx/sombrero")), ("Ninja", I(Nature.Shadow, "sombra")), ("Segador", I(Nature.Shadow, "sombra")), ("Acechador", I(Nature.Shadow, "sombra")), ("Vigia", I(Nature.Shadow, "sombra")), ("Capa", I(Nature.Shadow, "sombra")), ("Centinela", I(Nature.Shadow, "sombra")), ("Reptador", I(Nature.Shadow, "sombra")), ("Ronin", I(Nature.Shadow, "sombra")), ("NucleoOscuro", I(Nature.Shadow, "sombra")), ("Vacio", I(Nature.Shadow, "sombra")),
        };
        static readonly Info Other = I(Nature.Folk, ""); static readonly Dictionary<string, Info> _known = new Dictionary<string, Info>();
        public static Info Of(string type)
        {
            if (string.IsNullOrEmpty(type)) return Other; if (_known.TryGetValue(type, out var v)) return v; v = Other; foreach (var (k, i) in Map) if (k.StartsWith("Jefe") ? type.StartsWith(k) : type.Contains(k)) { v = i; break; } return _known[type] = v;
        }
        /// <summary>One line for the encyclopaedia: how it lives.</summary>
        public static string Tale(string type)
        {
            var s = Of(type); string how = s.nature switch
            {
                Nature.Spider => "Teje alrededor de su nido y caza desde arriba.", Nature.Fungus => "Echa raíces donde hay humedad y suelta esporas.", Nature.Burrower => "Cava madrigueras y ataca desde abajo.", Nature.Pack => "Vive en manada y no caza sola.", Nature.Hunter => "Acecha, elige y salta.", Nature.Herd => "Pace tranquila hasta que pisas su tierra.",
                Nature.Flyer => "Patrulla desde el aire y baja a descansar.", Nature.Insect => "Defiende su nido hasta el final.", Nature.Swamp => "Espera quieta en el agua.", Nature.Ooze => "Se arrastra sin rumbo y deja su rastro.", Nature.Flesh => "Busca heridas abiertas.", Nature.Undead => "Vuelve cada noche a su tumba.", Nature.Spirit => "Vaga sin pisar el suelo.", Nature.Stone => "Monta guardia sin moverse durante años.",
                Nature.Demon => "Ronda sus altares.", Nature.Folk => "Acampa, come y vigila por turnos.", _ => "",
            };
            return how + (s.night ? " Más despierta de noche." : "");
        }
    }
}
