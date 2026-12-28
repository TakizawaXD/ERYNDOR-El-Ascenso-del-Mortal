using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The skill icons (2026-12-07): 16x16 pixel art in colour, one of its own for every skill of every class.
    /// A picture (a motif drawn in Resources/UI/skill_motifs.txt: a sword, a whirl, a flame, a heart...) chosen by what the
    /// skill is, painted in its colours (its element, its effect, or the class's own colour), inside a frame that tells its
    /// depth (MESOS in the class colour, TERMOS brighter, EXOS gold) on a background of its branch. Improvements carry a
    /// small badge of what they add (fire, frost, area, recharge...). Two skills of a class never look the same: if two
    /// would share picture and colours, the second takes another colour.</summary>
    public static class SkillArt
    {
        static Dictionary<string, string[]> _motifs;
        static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Color> _theme = new Dictionary<string, Color>();
        static readonly HashSet<string> _classesDone = new HashSet<string>();

        public static readonly Dictionary<string, Color> ClassColor = new Dictionary<string, Color>
        {
            ["knight"] = new Color(0.55f, 0.72f, 0.98f), ["royal"] = new Color(1f, 0.78f, 0.28f), ["crusader"] = new Color(1f, 0.93f, 0.7f),
            ["dark"] = new Color(0.9f, 0.22f, 0.28f), ["merc"] = new Color(0.45f, 0.82f, 0.4f), ["mage"] = new Color(0.72f, 0.46f, 1f),
            ["blade"] = new Color(0.4f, 0.86f, 0.95f), ["paladin"] = new Color(1f, 0.9f, 0.55f), ["ranger"] = new Color(0.6f, 0.86f, 0.32f),
            ["samurai"] = new Color(0.97f, 0.42f, 0.52f),
        };
        static readonly Color[] Spare =
        {
            new Color(1f, 0.6f, 0.25f), new Color(0.35f, 0.85f, 0.8f), new Color(0.95f, 0.35f, 0.4f), new Color(0.55f, 0.6f, 1f),
            new Color(0.95f, 0.85f, 0.35f), new Color(0.75f, 0.45f, 0.95f), new Color(0.5f, 0.85f, 0.45f), new Color(0.9f, 0.55f, 0.75f),
        };

        // ---- the picture of each skill (the key after "class_")
        static readonly Dictionary<string, string> ActiveArt = new Dictionary<string, string>
        {
            // knight
            ["carga"] = "dash", ["torbellino"] = "whirl", ["grito"] = "buff", ["demoledor"] = "slam", ["tajo_rey"] = "swirlcut",
            ["embate"] = "hammer", ["triple"] = "lance", ["espadas"] = "sword", ["juramento"] = "shield",
            // royal
            ["embestida"] = "guard", ["egida"] = "shield", ["estandarte"] = "banner", ["martillo"] = "hammer", ["juicio"] = "holy",
            ["muro"] = "armor", ["carga_real"] = "dash", ["decreto"] = "star", ["corona"] = "crown",
            // crusader
            ["estocada"] = "spear", ["lanza_luz"] = "lance", ["bendicion"] = "heal", ["ira"] = "nova",
            ["ardiente"] = "fire", ["cruz"] = "holy", ["salto_c"] = "leap", ["llamada"] = "wing",
            // dark
            ["salto"] = "leap", ["frenesi"] = "fang", ["sismico"] = "slam", ["carniceria"] = "swirlcut",
            ["arrojadiza"] = "axe", ["pisoton"] = "fist", ["decapitar"] = "skull", ["hoguera"] = "fire",
            // merc
            ["humo"] = "smoke", ["cuchillas"] = "dagger", ["golpe_bajo"] = "crit", ["trampa"] = "trap",
            ["abrojos"] = "venom", ["punal"] = "drop", ["emboscada"] = "blink", ["fragmentos"] = "bomb",
            // mage
            ["bola"] = "fireball", ["nova"] = "frost", ["teleport"] = "blink", ["meteoro"] = "meteor",
            ["cadena"] = "chain", ["muro_hielo"] = "guard", ["cometa"] = "fire", ["singularidad"] = "orb",
            // blade
            ["sombra"] = "blink", ["danza"] = "whirl", ["letal"] = "sword", ["mil"] = "dash",
            ["cruzado"] = "katana", ["abanico_d"] = "dagger", ["reflejo"] = "moon", ["sombras"] = "smoke",
            // paladin
            ["luz"] = "heal", ["escudo"] = "shield", ["consagracion"] = "zone", ["milagro"] = "star",
            ["cegadora"] = "holy", ["circulo"] = "aura", ["bendicion_m"] = "potion", ["angel"] = "wing",
            // ranger
            ["cargado"] = "arrow", ["abanico"] = "multi", ["lluvia"] = "rain", ["cazador"] = "bow",
            ["venenosa"] = "drop", ["cepo"] = "trap", ["escarcha_f"] = "frost", ["tormenta_f"] = "volley",
            // samurai
            ["iaido"] = "katana", ["luna"] = "moon", ["meditacion"] = "eye", ["vacio"] = "swirlcut", ["dragon"] = "fire",
            ["viento"] = "wind", ["espiritu"] = "buff", ["cerezo"] = "flower", ["tajo_dragon"] = "fireball",
        };
        // per class, where a key means something else (the "tormenta" of the mage is lightning, of the blade steel...)
        static readonly Dictionary<string, string> ClassArt = new Dictionary<string, string>
        {
            ["mage_tormenta"] = "bolt", ["blade_tormenta"] = "swirlcut", ["merc_lluvia"] = "rain", ["crusader_lluvia"] = "rain",
            ["mage_g_rayo"] = "chain", ["mage_g_lanza"] = "lance", ["mage_g_llamarada"] = "fire", ["mage_g_piel"] = "armor", ["mage_g_viento"] = "wind",
            ["mage_g_orbes"] = "orb", ["mage_g_furia"] = "buff", ["mage_g_espinas"] = "venom", ["mage_g_barrera"] = "shield", ["mage_g_vortice"] = "nova",
            ["merc_g_dagas"] = "dagger", ["merc_g_trampa"] = "trap", ["merc_g_afilar"] = "sword", ["merc_g_veneno"] = "drop", ["merc_g_espalda"] = "target", ["merc_g_ron"] = "heart",
            ["merc_g_bomba"] = "bomb", ["merc_g_soborno"] = "bag", ["merc_g_contrato"] = "crown", ["merc_g_barril"] = "fireball",
            ["paladin_g_luz"] = "heart", ["paladin_g_castigo_s"] = "bolt", ["paladin_g_nova_s"] = "nova", ["paladin_g_bendicion"] = "buff", ["paladin_g_lanza_s"] = "lance",
            ["paladin_g_santuario"] = "aura", ["paladin_g_vida"] = "chain", ["paladin_g_fe"] = "shield", ["paladin_g_juicio_s"] = "holy", ["paladin_g_milagro"] = "wing",
            ["samurai_g_s_arco"] = "bow", ["samurai_g_s_iai"] = "katana", ["samurai_g_s_luna"] = "moon", ["samurai_g_s_calma"] = "eye", ["samurai_g_s_kiai"] = "nova", ["samurai_g_s_tifon"] = "swirlcut", ["samurai_g_s_junco"] = "shield", ["samurai_g_s_petalos"] = "flower", ["samurai_g_s_cien"] = "skull", ["samurai_g_s_ultimo"] = "crown",
            ["blade_g_b_estocada"] = "lance", ["blade_g_b_punzadas"] = "multi", ["blade_g_b_vals"] = "buff", ["blade_g_b_rosa"] = "flower", ["blade_g_b_finta"] = "blink", ["blade_g_b_ojo"] = "target", ["blade_g_b_viento"] = "wind", ["blade_g_b_guardia"] = "shield", ["blade_g_b_sombras"] = "dash", ["blade_g_b_final"] = "crown",
            ["knight_g_c_carga"] = "dash", ["knight_g_c_escudo"] = "shield", ["knight_g_c_tajo"] = "sword", ["knight_g_c_valor"] = "buff", ["knight_g_c_desafio"] = "target", ["knight_g_c_onda"] = "moon", ["knight_g_c_aire"] = "heart", ["knight_g_c_clavada"] = "slam", ["knight_g_c_lluvia"] = "rain", ["knight_g_c_heroe"] = "crown",
            ["mage_g_w_estrella"] = "star", ["mage_g_w_mariposas"] = "wing", ["mage_g_w_beso"] = "heart", ["mage_g_w_sueno"] = "eye", ["mage_g_w_reflejos"] = "shield", ["mage_g_w_rosas"] = "flower", ["mage_g_w_sapo"] = "venom", ["mage_g_w_luna"] = "moon", ["mage_g_w_lluvia"] = "rain", ["mage_g_w_eclipse"] = "nova",
            ["ranger_salto"] = "feather", ["paladin_martillo"] = "hammer",
        };
        static readonly Dictionary<string, string> PassiveArt = new Dictionary<string, string>
        {
            // the living passives
            ["contragolpe"] = "swirlcut", ["valor"] = "banner", ["filo"] = "sword", ["ejecutor"] = "skull",
            ["represalia"] = "nova", ["aura_real"] = "crown", ["escudo_vivo"] = "shield", ["juicio_c"] = "hammer",
            ["estigma"] = "holy", ["aura_sagrada"] = "aura", ["fervor"] = "heart", ["martirio"] = "wing",
            ["hirviente"] = "fire", ["aura_sangre"] = "drop", ["rabia"] = "axe", ["matanza"] = "fang",
            ["rodar"] = "dagger", ["nube"] = "smoke", ["espalda"] = "target", ["carronero"] = "bag",
            ["eco"] = "orb", ["aura_glacial"] = "frost", ["escarcha"] = "boot", ["sobrecarga"] = "bolt",
            ["contra"] = "moon", ["aura_filo"] = "whirl", ["sangrado"] = "drop", ["danza_e"] = "feather",
            ["gracia_d"] = "heal", ["aura_cura"] = "aura", ["castigo_s"] = "star", ["resurgir"] = "wing",
            ["aguila"] = "eye", ["aura_bosque"] = "aura", ["paso_ligero"] = "feather", ["cazadora"] = "bow",
            ["filo_viento"] = "wind", ["petalos"] = "flower", ["contra_p"] = "swirlcut", ["ultimo"] = "katana",
            // the common ones
            ["u1"] = "coin", ["u2"] = "lungs", ["u3"] = "book", ["u4"] = "scales", ["u5"] = "hourglass", ["u6"] = "bag", ["u7"] = "anvil",
            ["u8"] = "star", ["u9"] = "potion", ["u10"] = "boot", ["u11"] = "chest", ["u12"] = "crown", ["u13"] = "feather", ["u14"] = "drop",
            ["u15"] = "eye", ["p_skin"] = "guard", ["p_wall"] = "shield", ["p_kill"] = "target", ["p_last"] = "wing", ["p_aim"] = "crit", ["p_fury"] = "fist",
        };
        static readonly Dictionary<string, string> FlagArt = new Dictionary<string, string>
        {
            ["cleave"] = "swirlcut", ["whirl"] = "whirl", ["berserk"] = "skull", ["regen"] = "lungs", ["bulwark"] = "guard", ["lifesteal"] = "fang",
            ["killheal"] = "drop", ["holy"] = "holy", ["fire_blade"] = "fire", ["frost_blade"] = "frost", ["thrift"] = "bag", ["arrow_multi"] = "multi",
            ["arrow_volley"] = "volley", ["arrow_fire"] = "arrow", ["arrow_pierce"] = "lance", ["bolt_fire"] = "fireball", ["bolt_frost"] = "frost",
            ["bolt_split"] = "orb", ["bolt_pierce"] = "lance", ["bolt_nova"] = "nova", ["looter"] = "bag", ["careful"] = "anvil",
            ["second_wind"] = "wing", ["antidote"] = "potion", ["treasure"] = "chest", ["bosshunter"] = "crown",
        };
        static readonly Dictionary<string, string> Weapon = new Dictionary<string, string>
        {
            ["knight"] = "sword", ["royal"] = "sword", ["crusader"] = "spear", ["dark"] = "axe", ["merc"] = "dagger", ["mage"] = "staff",
            ["blade"] = "katana", ["paladin"] = "hammer", ["ranger"] = "bow", ["samurai"] = "katana",
        };

        static string Cls(SkillDef d) { int i = d.id.IndexOf('_'); return i > 0 ? d.id.Substring(0, i) : d.id; }
        static string KeyOf(SkillDef d) { int i = d.id.IndexOf('_'); return i > 0 ? d.id.Substring(i + 1) : d.id; }

        /// <summary>Which picture a skill gets.</summary>
        public static string Motif(SkillDef d)
        {
            string cls = Cls(d), key = KeyOf(d);
            if (d.kind == SkillKind.Mod && d.target != null) { var t = SkillDB.Get(d.target); if (t != null) return Motif(t); }
            if (ClassArt.TryGetValue(cls + "_" + key, out var m)) return m;
            if (d.kind == SkillKind.Active)
            {
                if (ActiveArt.TryGetValue(key, out m)) return m;
                return d.ability == null ? "sword" : d.ability.prim switch
                {
                    Prim.Dash => "dash", Prim.Whirl => "whirl", Prim.Slam => "slam", Prim.Volley => "volley", Prim.Nova => "nova", Prim.Zone => "zone",
                    Prim.Rain => "rain", Prim.Buff => "buff", Prim.Heal => "heal", Prim.Shield => "shield", Prim.Blink => "blink", Prim.Execute => "skull",
                    Prim.Leap => "leap", _ => "aura",
                };
            }
            if (PassiveArt.TryGetValue(key, out m)) return m;
            if (d.flag != null && FlagArt.TryGetValue(d.flag, out m)) return m;
            var s = d.mods;
            if (s == null) return "star";
            if (s.coinPct > 0) return "coin";
            if (s.xpPct > 0) return "book";
            if (s.discount > 0) return "scales";
            if (s.healPct > 0) return "potion";
            if (s.cdr > 0) return "hourglass";
            if (s.magicDmg > 0) return "orb";
            if (s.arrowDmg > 0) return "arrow";
            if (s.meleePct > 0 || s.meleeDmg > 0) return Weapon.TryGetValue(cls, out m) ? m : "sword";
            if (s.crit > 0) return "target";
            if (s.armor > 0) return "armor";
            if (s.hp > 0) return "heart";
            if (s.dodge > 0 || s.speed > 0) return "boot";
            if (s.stamina > 0 || s.staminaRegen > 0) return "lungs";
            return "star";
        }

        static Color ElCol(Element e) => WeaponFx.ElementColor(e);

        /// <summary>The colour a skill is painted in (before the class makes it unique).</summary>
        static Color BaseColor(SkillDef d)
        {
            string cls = Cls(d);
            var cc = ClassColor.TryGetValue(cls, out var c) ? c : new Color(0.8f, 0.8f, 0.9f);
            if (d.kind == SkillKind.Mod)
            {
                switch (d.modType)
                {
                    case "fire": return ElCol(WoodsGame.Element.Fire);
                    case "frost": return ElCol(WoodsGame.Element.Frost);
                    case "holy": return ElCol(WoodsGame.Element.Holy);
                    case "venom": return ElCol(WoodsGame.Element.Venom);
                }
                var t = SkillDB.Get(d.target);
                return t != null ? BaseColor(t) : cc;
            }
            if (d.proc != null) return d.proc.color;
            if (d.ability != null && d.ability.element != WoodsGame.Element.None) return ElCol(d.ability.element);
            switch (d.flag)
            {
                case "fire_blade": case "arrow_fire": case "bolt_fire": return ElCol(WoodsGame.Element.Fire);
                case "frost_blade": case "bolt_frost": return ElCol(WoodsGame.Element.Frost);
                case "holy": return ElCol(WoodsGame.Element.Holy);
            }
            if (d.branch == 2) return new Color(0.4f, 0.85f, 0.8f);
            return cc;
        }

        /// <summary>Gives every skill of a class its colour, so no two share picture and colour.</summary>
        static void Prepare(string cls)
        {
            if (!_classesDone.Add(cls)) return;
            var used = new HashSet<string>();
            foreach (var d in SkillDB.For(cls))
            {
                string m = Motif(d) + (d.kind == SkillKind.Mod ? ":" + d.modType : "");
                var c = BaseColor(d);
                int k = 0;
                while (used.Contains(m + ColorKey(c)) && k < Spare.Length) { c = Spare[(Mathf.Abs(d.id.GetHashCode()) + k) % Spare.Length]; k++; }
                used.Add(m + ColorKey(c));
                _theme[d.id] = c;
            }
        }
        static string ColorKey(Color c) => $"{Mathf.RoundToInt(c.r * 8)}{Mathf.RoundToInt(c.g * 8)}{Mathf.RoundToInt(c.b * 8)}";

        static void LoadMotifs()
        {
            if (_motifs != null) return;
            _motifs = new Dictionary<string, string[]>();
            var ta = Resources.Load<TextAsset>("UI/skill_motifs");
            if (ta == null) return;
            string name = null; var rows = new List<string>();
            foreach (var raw in ta.text.Split('\n'))
            {
                var l = raw.TrimEnd('\r');
                if (l.StartsWith("# ") && l.Trim().Split(' ').Length == 2)
                {
                    if (name != null && rows.Count >= 12) _motifs[name] = rows.ToArray();
                    name = l.Substring(2).Trim(); rows = new List<string>();
                    continue;
                }
                if (l.StartsWith("#") || l.Trim().Length == 0) continue;
                if (name != null) rows.Add(l);
            }
            if (name != null && rows.Count >= 12) _motifs[name] = rows.ToArray();
        }

        // ---- the small badges of the improvements (5x5)
        static readonly Dictionary<string, string[]> Badges = new Dictionary<string, string[]>
        {
            ["fire"] = new[] { "..a..", ".aa..", ".aaa.", "aawaa", ".aaa." },
            ["frost"] = new[] { "a.a.a", ".aaa.", "aawaa", ".aaa.", "a.a.a" },
            ["holy"] = new[] { "..a..", "..a..", "aawaa", "..a..", "..a.." },
            ["venom"] = new[] { "..a..", ".aaa.", "aaaaa", "aawaa", ".aaa." },
            ["wide"] = new[] { ".....", "a...a", "aaaaa", "a...a", "....." },
            ["long"] = new[] { "..a..", "...a.", "aaaaa", "...a.", "..a.." },
            ["quick"] = new[] { ".aaa.", "a.a.a", "a.aaa", "a...a", ".aaa." },
            ["power"] = new[] { "..a..", ".aaa.", "aaaaa", "..a..", "..a.." },
            ["leech"] = new[] { "aa.aa", "aaaaa", "aaaaa", ".aaa.", "..a.." },
        };
        static Color BadgeColor(string t) => t switch
        {
            "fire" => new Color(1f, 0.55f, 0.15f), "frost" => new Color(0.55f, 0.85f, 1f), "holy" => new Color(1f, 0.92f, 0.45f),
            "venom" => new Color(0.5f, 0.95f, 0.35f), "leech" => new Color(1f, 0.3f, 0.35f), "power" => new Color(1f, 0.45f, 0.3f),
            _ => new Color(0.95f, 0.95f, 1f),
        };

        /// <summary>The 16x16 icon of a skill (null when the motifs are missing).</summary>
        public static Sprite For(SkillDef d)
        {
            if (d == null) return null;
            if (_cache.TryGetValue(d.id, out var sp) && sp) return sp;
            LoadMotifs();
            if (_motifs == null || _motifs.Count == 0) return null;
            string cls = Cls(d);
            Prepare(cls);
            if (!_motifs.TryGetValue(Motif(d), out var mot)) return null;
            var theme = _theme.TryGetValue(d.id, out var th) ? th : BaseColor(d);
            var cc = ClassColor.TryGetValue(cls, out var c0) ? c0 : new Color(0.8f, 0.8f, 0.9f);

            const int n = 16;
            var px = new Color32[n * n];
            void Set(int x, int y, Color c) { if (x >= 0 && y >= 0 && x < n && y < n) px[(n - 1 - y) * n + x] = c; }   // y from the top

            // the frame: rounded, its colour tells the depth; the inside is dark, tinted by the branch
            Color branch = d.branch == 0 ? new Color(0.9f, 0.4f, 0.25f) : d.branch == 1 ? new Color(0.95f, 0.75f, 0.3f) : new Color(0.3f, 0.8f, 0.75f);
            Color bg = Color.Lerp(new Color(0.07f, 0.05f, 0.11f), branch, 0.16f);
            Color bg2 = Color.Lerp(bg, Color.black, 0.25f);
            Color rim = d.tier == 0 ? Color.Lerp(cc, new Color(0.25f, 0.2f, 0.3f), 0.35f) : d.tier == 1 ? cc : new Color(1f, 0.84f, 0.32f);
            Color rimHi = Color.Lerp(rim, Color.white, 0.35f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    bool corner = (x == 0 || x == n - 1) && (y == 0 || y == n - 1);
                    if (corner) continue;
                    bool edge = x == 0 || y == 0 || x == n - 1 || y == n - 1;
                    if (edge) { Set(x, y, y == 0 || x == 0 ? rimHi : rim); continue; }
                    Set(x, y, Color.Lerp(bg, bg2, (x + y) / (2f * n)));
                }
            if (d.tier == 2) { Set(1, 1, rimHi); Set(n - 2, 1, rimHi); }       // the gold of EXOS shines at the corners

            // the picture
            Color a = theme, b = Color.Lerp(theme, Color.white, 0.45f), cdk = Color.Lerp(theme, Color.black, 0.45f);
            Color o = new Color(0.07f, 0.05f, 0.1f);
            for (int y = 0; y < 12 && y < mot.Length; y++)
            {
                string row = mot[y];
                for (int x = 0; x < 12 && x < row.Length; x++)
                {
                    Color col;
                    switch (row[x])
                    {
                        case 'o': col = o; break;
                        case 'a': col = a; break;
                        case 'b': col = b; break;
                        case 'c': col = cdk; break;
                        case 'w': col = Color.Lerp(Color.white, b, 0.2f); break;
                        case 'm': col = new Color(0.76f, 0.8f, 0.87f); break;
                        case 'n': col = new Color(0.44f, 0.46f, 0.54f); break;
                        case 'h': col = new Color(0.56f, 0.36f, 0.2f); break;
                        case 'y': col = new Color(0.98f, 0.8f, 0.28f); break;
                        case 'r': col = new Color(0.88f, 0.24f, 0.26f); break;
                        case 'g': col = new Color(0.35f, 0.8f, 0.36f); break;
                        default: continue;
                    }
                    Set(x + 2, y + 2, col);
                }
            }
            // the badge of an improvement, bottom right, on a dark plate
            if (d.kind == SkillKind.Mod && d.modType != null && Badges.TryGetValue(d.modType, out var bd))
            {
                var bc = BadgeColor(d.modType);
                for (int y = -1; y <= 5; y++) for (int x = -1; x <= 5; x++) Set(9 + x, 9 + y, o);
                for (int y = 0; y < 5; y++)
                    for (int x = 0; x < 5; x++)
                    {
                        char ch = bd[y][x];
                        if (ch == 'a') Set(9 + x, 9 + y, bc);
                        else if (ch == 'w') Set(9 + x, 9 + y, Color.white);
                    }
            }

            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "skill_" + d.id };
            tex.SetPixels32(px); tex.Apply();
            sp = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            sp.name = "skill_" + d.id;
            _cache[d.id] = sp;
            return sp;
        }
    }
}
