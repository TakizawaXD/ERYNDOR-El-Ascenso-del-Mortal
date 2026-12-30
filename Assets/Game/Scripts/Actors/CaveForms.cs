using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The cave form of the Earth's monsters (user, 2026-12-25): what lives under the ground has grown into something worse. They only
    /// exist in caves, dungeons and castles; on the surface you meet the ones you know. Art: Tools/CharAnim/cavernas.py -> &lt;Name&gt;Cave.
    /// For the hunting mastery, the loot and the illnesses they are still the same creature (Base).</summary>
    public static class CaveForms
    {
        public const string Tail = "Cave";
        /// <summary>type, name, colour of its light.</summary>
        public static readonly (string type, string name, Color c)[] All =
        {
            ("Werewolf", "LOBO ABISAL", Green), ("WolfWarrior", "ACECHADOR DE LAS RAÍCES", Green), ("GoblinAxe", "GOBLIN DE LA VETA", Gold), ("GoblinShaman", "CHAMÁN DEL VACÍO", Violet), ("GoblinViking", "SAQUEADOR AHOGADO", Teal),
            ("Orc", "ORCO DEL FOSO", Red), ("OrcBerserker", "CARNICERO DEL FOSO", Red), ("OrcFrost", "ORCO GLACIAL", Ice), ("OrcCorsair", "CORSARIO AHOGADO", Teal), ("Skeleton", "OSARIO ANDANTE", Green), ("SkeletonWarrior", "GUARDIÁN SEPULTADO", Green),
            ("SkeletonSpear", "CENTINELA HUNDIDO", Teal), ("SkeletonAxe", "ARQUERO DE LAS TUMBAS", Gold), ("Reaper", "SEGADOR DEL VACÍO", Violet), ("ScytheCultist", "VERDUGO CARMESÍ", Red), ("Bat", "MURCIÉLAGO SANGRIENTO", Red),
            ("SlimeGreen", "LIMO DE CRISTAL", Teal), ("EyeWatcher", "OJO DEL ABISMO GRIS", Violet), ("Tentacle", "HORROR DE CORAL", Teal), ("Maw", "FAUCES DE HUESO", Red), ("BloodMonster", "HIJO DE LA MADRE", Red), ("BloodToxic", "ENGENDRO PÚTRIDO", Toxic),
            ("Minotaur", "MINOTAURO DEL LABERINTO", Gold), ("KnightFallen", "CABALLERO SEPULTADO", Green), ("DarkSpearman", "LANCERO DEL VACÍO", Violet), ("FireSlug", "BABOSA DE OBSIDIANA", Ember), ("FlameSkull", "CRÁNEO DE BRASA", Ember), ("ShieldBrute", "COLOSO HUNDIDO", Teal),
        };
        /// <summary>The crystal plains (2026-12-29): the same creatures with crystal grown out of their backs. They roam the surface of '&amp;' only. Art: Tools/CharAnim/cristalinos.py -> &lt;Name&gt;Cris.</summary>
        public const string CrisTail = "Cris";
        public static readonly (string type, string name, Color c)[] Crystal =
        {
            ("SlimeGreen", "LIMO CRISTALINO", Ice), ("EyeWatcher", "OJO DE AMATISTA", Violet), ("Minotaur", "MINOTAURO DE AMATISTA", Violet), ("WolfWarrior", "LOBO DE CUARZO", Ice),
            ("GoblinAxe", "GOBLIN PICACRISTAL", Violet), ("GoblinShaman", "CHAMÁN DEL PRISMA", Ice), ("SkeletonWarrior", "HUESOS DE CUARZO", Ice), ("OrcBerserker", "ORCO DE LA GEODA", Violet),
        };
        static Color Red => new Color(1f, 0.25f, 0.3f); static Color Ice => new Color(0.55f, 0.85f, 1f); static Color Violet => new Color(0.75f, 0.45f, 1f); static Color Green => new Color(0.45f, 1f, 0.6f); static Color Ember => new Color(1f, 0.5f, 0.15f);
        static Color Teal => new Color(0.35f, 0.95f, 0.85f); static Color Gold => new Color(1f, 0.82f, 0.35f); static Color Toxic => new Color(0.7f, 1f, 0.25f);

        static HashSet<string> _has;
        public static bool Has(string type) { if (_has == null) { _has = new HashSet<string>(); foreach (var a in All) _has.Add(a.type); } return type != null && _has.Contains(type); }
        public static bool IsCrystal(string id) { if (id == null || !id.EndsWith(CrisTail)) return false; foreach (var a in Crystal) if (id.Length == a.type.Length + CrisTail.Length && id.StartsWith(a.type)) return true; return false; }
        /// <summary>A changed creature, of the deep or of the crystal.</summary>
        public static bool Is(string id) => IsCrystal(id) || id != null && id.EndsWith(Tail) && Has(id.Substring(0, id.Length - Tail.Length));
        public static string Base(string id) => IsCrystal(id) ? id.Substring(0, id.Length - CrisTail.Length) : Is(id) ? id.Substring(0, id.Length - Tail.Length) : id;
        public static string Of(string type) => Has(type) ? type + Tail : type;
        /// <summary>The form that lives at that spot of the underground: two of every three have changed, always the same ones.</summary>
        public static string Pick(string type, int x, int y) => Has(type) && ((x * 73856093 ^ y * 19349663) & 0x7fffffff) % 3 != 0 ? type + Tail : type;
        /// <summary>The form for a place: changed under the ground, the common one on the surface.</summary>
        public static string At(string type, Vector2 at) { var w = WorldInfo.Current; return w != null && w.IsWorld && w.Underground(at) ? Of(type) : type; }
        public static GameObject Prefab(string type) { var a = GameAssets.I; if (a == null) return null; var p = a.EnemyPrefab(Of(type)); return p != null ? p : a.EnemyPrefab(type); }
    }
}
