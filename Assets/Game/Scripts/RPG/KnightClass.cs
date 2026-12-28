using System;
using System.Collections.Generic;

namespace WoodsGame
{
    /// <summary>The ten playable classes (2026-11-21): the Soldier, the Samurai (a lacquered recolour with all the weapon
    /// sets) and eight hand-drawn heroes (Assets/Art/Characters/&lt;sprite&gt;), each
    /// with its own base attributes, starting kit and one passive perk.</summary>
    public class KnightClass
    {
        public string id, name, shortName, sprite, perk, description;
        public int str, vit, agi, dex, def;
        public int startArrows = 10, startPotions = 1, pointsPerLevel = 3;
        public string startWeapon = "sword_long", startBow = "bow_short", startArmor = "armor_chain";

        public const string Default = "knight";

        public static readonly KnightClass[] All =
        {
            K("knight", "CABALLERO", "CABALLERO", "Soldier", false, 3, 4, 3, 3, 3, "sword_long", "armor_chain",
              "VERSÁTIL: +6 PUNTOS POR NIVEL", "SOLDADO DEL REY. EQUILIBRADO EN TODO.", ppl: 6),
            K("royal", "CABALLERO REAL", "C. REAL", "HeroKnight", false, 4, 4, 2, 2, 5, "sword_knight", "armor_plate",
              "BALUARTE: RECIBE 1 DAÑO MENOS", "ESPADA Y ESCUDO DE LA GUARDIA REAL."),
            K("crusader", "CRUZADO", "CRUZADO", "HeroCrusader", false, 3, 5, 2, 3, 4, "spear", "armor_paladin",
              "SAGRADO: SUS GOLPES CASTIGAN A LOS DEMONIOS", "LANZA BENDITA Y FE INQUEBRANTABLE."),
            K("dark", "GUERRERO DEL HACHA", "HACHERO", "HeroAxeKnight", false, 6, 4, 2, 2, 3, "axe", "armor_leather",
              "SED DE SANGRE: CADA ENEMIGO TE CURA", "RUIDOSO, HAMBRIENTO Y FIEL A SU HACHA."),
            K("merc", "MERCENARIO", "MERCENARIO", "HeroSoldier", false, 4, 3, 4, 3, 2, "sword_short", "armor_leather",
              "CODICIA: +50% DE MONEDAS", "PELEA SUCIO, SABE TRUCOS Y COBRA BIEN."),
            K("mage", "MAGO", "MAGO", "HeroWizard", false, 2, 3, 3, 6, 2, "staff_oak", "armor_cloth",
              "ARCANO: SAETAS MÁGICAS +1 DAÑO", "BASTÓN Y SAETAS DE ENERGÍA ARCANA."),
            K("blade", "ESPADACHINA", "ESPADACHINA", "HeroSwordswoman", true, 3, 3, 6, 4, 2, "rapier", "armor_leather",
              "FILO CERTERO: +10% DE CRÍTICO", "VELOZ Y PRECISA CON EL ESTOQUE."),
            K("paladin", "SACERDOTISA", "SACERDOTISA", "HeroPriestess", true, 2, 6, 3, 3, 4, "mace_holy", "armor_paladin",
              "FE: POCIONES +50% Y REGENERA VIDA", "SUS PLEGARIAS CURAN Y QUEMAN.", potions: 3),
            K("ranger", "ARQUERA", "ARQUERA", "HeroRanger", true, 2, 3, 5, 6, 2, "dagger", "armor_ranger",
              "OJO DE HALCÓN: SUS FLECHAS ATRAVIESAN", "ARCO DE LEJOS, CUCHILLA DE CERCA.", arrows: 30, bow: "bow_long"),
            K("samurai", "SAMURÁI", "SAMURÁI", "KnightSamurai", false, 5, 3, 5, 3, 2, "katana", "armor_leather",
              "BUSHIDO: +2 DAÑO CON KATANA", "KATANA RECTA, ARCO Y HONOR.", arrows: 20),
        };

        /// <summary>The look of the character is drawn by hand (Hero* art) with its own weapon in the sprite: no extra
        /// held-weapon sprite is drawn over it.</summary>
        public bool OwnWeaponArt => sprite.StartsWith("Hero");
        public bool female;

        // ---- weapon rules (2026-11-21): magic belongs to the Mago, bows to the Arquera
        /// <summary>The Arquera is the only class that shoots (L).</summary>
        public bool UsesBow => id == "ranger";
        /// <summary>Shoots well with L: the Arquera, and the Samurái with his own arrows (2026-12-27).</summary>
        public bool GoodBow => UsesBow || id == "samurai";
        /// <summary>The Mago casts a magic bolt with L instead of shooting.</summary>
        public bool UsesMagic => id == "mage";
        /// <summary>L opens a book: the spells of the Mago, the prayers of the Sacerdotisa (Spellbook).</summary>
        public bool HasBook => UsesMagic || id == "paladin" || id == "merc" || id == "samurai" || id == "blade" || id == "knight";

        /// <summary>Can this class equip the item? Mago: only staffs. Arquera: bows and daggers (her knife).
        /// Everyone else: any melee weapon but staffs. Bows for all (v2.0). Armour fits everybody.</summary>
        public bool CanUse(ItemDef it)
        {
            if (it == null) return false;
            if (it.slot == ItemSlot.Bow) return true;             // v2.0: everybody can shoot (the Arquera far better)
            if (it.slot != ItemSlot.Weapon) return true;
            if (UsesMagic) return it.kind == WeaponKind.Staff;
            if (UsesBow) return it.kind == WeaponKind.Dagger;
            return it.kind != WeaponKind.Staff;
        }

        /// <summary>Why an item cannot be equipped (shown in the bag).</summary>
        public string WhyNot(ItemDef it)
        {
            if (it.kind == WeaponKind.Staff) return "SOLO EL MAGO USA BASTONES DE MAGIA";
            if (UsesMagic) return "EL MAGO SOLO USA BASTONES DE MAGIA";
            if (UsesBow) return "LA ARQUERA SOLO LLEVA DAGAS Y ARCOS";
            return "TU CLASE NO PUEDE USARLO";
        }
        /// <summary>The figure it is drawn with: its own, or the one of its animations (HeroSkin).</summary>
        public string Skin => _skin ?? sprite;
        string _skin;
        public string GenderName => female ? "MUJER" : "HOMBRE";

        static KnightClass K(string id, string name, string shortName, string sprite, bool female, int str, int vit, int agi, int dex, int def,
                             string weapon, string armor, string perk, string desc, int ppl = 5, int potions = 1, int arrows = 10, string bow = "bow_short")
            => new KnightClass { id = id, name = name, shortName = shortName, sprite = sprite, female = female, str = str, vit = vit, agi = agi,
                                 dex = dex, def = def, startWeapon = weapon, startArmor = armor, perk = perk, description = desc,
                                 pointsPerLevel = ppl, startPotions = potions, startArrows = arrows, startBow = bow };

        static Dictionary<string, KnightClass> _byId;

        /// <summary>The Mago as a woman (2026-12-27): the same class, another figure. Her id outside of here is Maga (PlayerState.Look).</summary>
        public const string Maga = "maga";

        /// <summary>The figures a class can be played with: the first is its own. The id of a figure is what PlayerState.Look says.</summary>
        static readonly (string id, string cls, string name, bool female, string skin)[] Figures =
        {
            ("mage", "mage", "MAGO", false, "HeroArchmage"), (Maga, "mage", "MAGA", true, "HeroSorceress"), ("mage_aprendiz", "mage", "APRENDIZ", false, "HeroWizard"),
            ("dark", "dark", "HACHERO", false, "HeroBerserker"), ("dark_hierro", "dark", "HACHERO DE HIERRO", false, "HeroAxeKnight"),
            ("merc", "merc", "MERCENARIO", false, "HeroMercenary"), ("merc_cuero", "merc", "MERCENARIO DE CUERO", false, "HeroMercenaryLeather"),
        };
        static Dictionary<string, KnightClass> _figures;
        static KnightClass Figure(string id)
        {
            if (_figures == null)
            {
                _figures = new Dictionary<string, KnightClass>();
                foreach (var f in Figures)
                {
                    var b = Array.Find(All, k => k.id == f.cls); if (f.id == f.cls) { b._skin = f.skin; continue; }
                    var k2 = (KnightClass)b.MemberwiseClone(); k2.figure = f.id; k2.female = f.female; k2._skin = f.skin; k2.figureName = f.name; if (f.female) k2.name = k2.shortName = f.name; _figures[f.id] = k2;
                }
            }
            return id != null && _figures.TryGetValue(id, out var c) ? c : null;
        }
        public string figure = "", figureName;
        /// <summary>The ids of the figures of a class (one at least).</summary>
        public static string[] FiguresOf(string cls) { var l = new List<string>(); foreach (var f in Figures) if (f.cls == cls) l.Add(f.id); if (l.Count == 0) l.Add(cls); return l.ToArray(); }
        public static bool IsFigureOf(string cls, string id) => id != cls && Array.IndexOf(FiguresOf(cls), id) >= 0;

        public static KnightClass Get(string id)
        {
            var other = Figure(id); if (other != null) return other;
            if (_byId == null) { _byId = new Dictionary<string, KnightClass>(); foreach (var k in All) _byId[k.id] = k; }
            return id != null && _byId.TryGetValue(id, out var c) ? c : All[0];
        }

        public static int IndexOf(string id)
        {
            id = Get(id).id; for (int i = 0; i < All.Length; i++) if (All[i].id == id) return i;
            return 0;
        }

        public static readonly string[] AttrNames = { "FUERZA", "VITALIDAD", "AGILIDAD", "DESTREZA", "DEFENSA", "INTELIGENCIA", "VOLUNTAD", "SUERTE" };
        public static readonly string[] AttrShort = { "FUE", "VIT", "AGI", "DES", "DEF", "INT", "VOL", "SUE" };
        public static readonly string[] AttrHelp =
        {
            "DAÑO DE LA ESPADA · RINDE MENOS TRAS 12 Y 24", "VIDA, AGUANTE Y CURAS · RINDE MENOS TRAS 12 Y 24", "VELOCIDAD Y ESQUIVA · RINDE MENOS TRAS 12 Y 24", "ARCO Y CRÍTICOS · RINDE MENOS TRAS 12 Y 24", "REDUCE EL DAÑO (MÁX. 60%) · MENOS TRAS 12 Y 24",
            "ATAQUE MÁGICO DEL BASTÓN Y MANÁ · RINDE MENOS TRAS 12 Y 24", "RESISTE VENENO Y QUEMADURAS, MÁS AGUANTE Y MANÁ", "CRÍTICOS, MONEDAS Y MEJOR BOTÍN EN LOS CUERPOS",
        };
        /// <summary>The colour of each attribute on the sheet (2026-12-05).</summary>
        public static readonly UnityEngine.Color32[] AttrColor =
        {
            new UnityEngine.Color32(0xe0, 0x5a, 0x48, 0xff), new UnityEngine.Color32(0x6a, 0xd0, 0x6a, 0xff), new UnityEngine.Color32(0x5a, 0xc8, 0xe8, 0xff),
            new UnityEngine.Color32(0xf0, 0xa0, 0x40, 0xff), new UnityEngine.Color32(0xa8, 0xb0, 0xc0, 0xff), new UnityEngine.Color32(0x9a, 0x70, 0xff, 0xff),
            new UnityEngine.Color32(0xff, 0x80, 0xc0, 0xff), new UnityEngine.Color32(0xff, 0xd8, 0x40, 0xff),
        };
    }
}
