using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>One customised garment of one character (saved in PlayerState.look).</summary>
    [Serializable]
    public class LookEntry
    {
        public string character, garment;
        public float h, s, v;
    }

    /// <summary>Hero customisation (2026-11-30): the colour of each garment the hero really wears.
    /// Every playable character has a table of its garments, each one the exact palette colours that belong to it, read
    /// from its sprite sheets (v2.0: skin, hair, eyes and weapon too; only the outline and the blood stay as drawn). A garment is
    /// recoloured by giving all its colours the chosen hue and saturation and keeping their differences in brightness, so
    /// light, shade and outline survive. The swap is done by the WoodsGame/HeroPalette shader with per-renderer colour
    /// pairs (MaterialPropertyBlock): one shared material for everyone, nothing written to the original sprites, the same
    /// colours in every animation and direction. Online, only (garment, h, s, v) per player needs to travel.</summary>
    public static class HeroLook
    {
        public const int Version = 1, MaxPairs = 64;

        public class Garment
        {
            public string id, name;
            public string[] colors;      // hex RRGGBB, exact palette colours of the sheets
            /// <summary>Skin, hair, eyes and weapon: ready-made outfits leave them alone.</summary>
            public bool Body => id == "skin" || id == "hair" || id == "eyes" || id == "weapon";
        }

        static Garment G(string id, string name, params string[] hex) => new Garment { id = id, name = name, colors = hex };

        /// <summary>character (sprite id) -> its garments. Only what is drawn on each hero.</summary>
        public static readonly Dictionary<string, Garment[]> Garments = new Dictionary<string, Garment[]>
        {
            { "Soldier", new[] {
                // 2026-12-05: Soldier now wears the pack's real animations, recoloured (tinypack3.py): these are those colours
                G("armor", "Armadura", "58777b", "3b6166", "939392", "bbb1aa", "696f71", "797a7b"),
                G("tunic", "Túnica", "62182a", "882d44", "5d0c1b"),
                G("leather", "Cinturón y correas", "752b0b", "8d4629", "ae6a54", "864529"),
                G("boots", "Botas", "400605"),
                G("skin", "Piel", "e6b9a8", "f2d9cc", "ebb3a2", "b58479"),
                G("eyes", "Ojos", "2b0008", "4a0013"),
                G("feathers", "Flechas", "bfa398", "a8867b") } },
            { "HeroKnight", new[] {
                G("armor", "Armadura", "7f909a", "607581", "9badb7", "425c6b", "6f828d", "516977", "b7c6cc", "c5d0d5", "c2d2db", "8fa1ae", "a7bcc3", "0e2838", "07161f", "0a212f"),
                G("plume", "Penacho y capa", "943838", "b16363", "7b3535", "8f3838", "672020"),
                G("cloth", "Ropa interior", "283833", "3d554e"),
                G("shield", "Escudo", "94695a", "b38575"),
                G("leather", "Cuero", "431a0b", "805121"),
                G("weapon", "Espada", "a9c1c9", "c9d5d9", "e8f1f4") } },
            { "HeroCrusader", new[] {
                G("armor", "Armadura", "4b6370", "7f909a", "607581", "bccdd7", "9badb7", "a0b4bc", "a7b9c4", "6c818d", "324955", "b7c6cc"),
                G("tabard", "Sobreveste", "d0d0d0", "e9e9e9", "cccccc", "e2e2e2"),
                G("cross", "Cruz", "8d2014", "a6372a", "ae4b40"),
                G("trim", "Adornos dorados", "cea74e", "efce7f", "ddb75f"),
                G("leather", "Cuero", "694133", "4c3029", "865847"),
                G("mail", "Cota", "283833", "323c39", "424e49", "56605a") } },
            { "HeroAxeKnight", new[] {
                G("armor", "Armadura y hacha", "425c6b", "607581", "6f828d", "9badb7", "c5d0d5", "7f909a", "274353", "3c5c6e", "5b6d77", "eaf1f4"),
                G("cloth", "Ropa", "283833", "466058", "1c2b2d"),
                G("handle", "Mango del hacha", "4c3029", "5e433d") } },
            { "HeroSoldier", new[] {
                G("armor", "Armadura", "607581", "425c6b", "9badb7", "c5d0d5", "6f828d", "7f909a"),
                G("tunic", "Túnica", "672020", "8f3838"),
                G("leather", "Cuero y botas", "431a0b", "7b4e16", "8d6534", "946835", "b78c61"),
                G("skin", "Piel", "f2dad2", "be9b97", "f2baad", "f7d3ca"),
                G("eyes", "Ojos", "2d0704", "621914"),
                G("feathers", "Flechas", "c9c0be", "b19e9a") } },
            { "HeroBerserker", new[] {
                G("armor", "Armadura", "425c6b", "607581", "6f828d", "7f909a", "274353", "3c5c6e", "5b6d77"),
                G("beard", "Barba", "a8482c", "7c2f20", "5a2018", "c8683c"),
                G("horns", "Cuernos", "d8cba8", "9c8560"),
                G("fur", "Piel de lobo", "d8d0c6", "958a80"),
                G("trim", "Remaches", "ba974b"),
                G("cloth", "Ropa y botas", "4a2420", "7c342c", "33191a"),
                G("eyes", "Ojos", "e8762c", "ffd06a"),
                G("weapon", "Mango del hacha", "4c3029", "5e433d") } },
            { "HeroArchmage", new[] {
                G("robe", "Túnica y sombrero", "34368c", "3f52ac", "5570cc", "7598e0"),
                G("trim", "Adornos dorados", "a8742a", "f6e3a4"),
                G("hair", "Pelo", "b89a62", "d8bf84", "a88650", "ecd9a4"),
                G("skin", "Piel", "f2dad2", "edbeb6", "e0b3a5"),
                G("eyes", "Ojos", "5e791c", "8eaa48"),
                G("gem", "Gema", "6fd0dc"),
                G("weapon", "Bastón", "ce894f", "ddb75f", "edcf8b"),
                G("orb", "Orbe", "a5d5d3", "90c0ce", "6988ae", "49678d", "5c7a9f") } },
            { "HeroSorceress", new[] {
                G("robe", "Vestido y sombrero", "55307e", "74429c", "9158b8", "b57ad2"),
                G("flower", "Flor", "e08ab0", "fff0c8"),
                G("hair", "Pelo", "a24736", "ca7759", "8a3a30", "da957c", "6e2a26"),
                G("skin", "Piel", "f2dad2", "edbeb6", "e0b3a5", "c59c8f", "e8a59a"),
                G("lips", "Labios", "b04a54"),
                G("eyes", "Ojos", "8eaa48", "3a1c20"),
                G("weapon", "Bastón y dorados", "ce894f", "ddb75f", "edcf8b", "a8742a"),
                G("orb", "Orbe", "a5d5d3", "90c0ce", "6988ae", "49678d", "5c7a9f") } },
            { "HeroMercenary", new[] {
                G("bandana", "Pañuelo y bufanda", "b3262e", "7c1822", "e0574f"),
                G("armor", "Armadura", "425c6b", "607581", "9badb7"),
                G("leather", "Jubón y botas", "4a3020", "7a5232", "33201a", "6b4420", "7b4e16", "8d6534"),
                G("trim", "Cinto dorado", "c08a34", "e8c060"),
                G("hair", "Pelo y barba", "4a2c1c", "7a4c2a", "5b3a28"),
                G("skin", "Piel", "f2dad2", "be9b97", "c99a86"),
                G("eyes", "Ojos", "2d0704", "621914"),
                G("feathers", "Flechas", "c9c0be", "b19e9a") } },
            { "HeroMercenaryLeather", new[] {
                G("bandana", "Pañuelo y bufanda", "b3262e", "7c1822", "e0574f"),
                G("tunic", "Jubón de cuero", "5c3d26", "85603a"),
                G("shirt", "Camisa", "8d7557", "b89f78", "d8c49c", "eadbb8", "c9b28a"),
                G("leather", "Cinto y botas", "33201a", "6b4420", "8d6534", "c08a34", "e8c060"),
                G("hair", "Pelo y barba", "4a2c1c", "7a4c2a", "5b3a28"),
                G("skin", "Piel", "f2dad2", "be9b97", "c99a86"),
                G("eyes", "Ojos", "2d0704", "621914"),
                G("feathers", "Flechas", "c9c0be", "b19e9a") } },
            { "HeroWizard", new[] {
                G("robe", "Túnica", "473c9a", "414ea1", "5562b7"),
                G("hat", "Sombrero", "5e79be", "49678d", "6988ae", "5c7a9f"),
                G("trim", "Adornos dorados", "ddb75f", "edcf8b"),
                G("collar", "Cuello", "bcafae", "efe8e7", "c9c2c1"),
                G("hair", "Pelo", "b7a88e", "beb49f", "b7a18e", "d0c7b5"),
                G("skin", "Piel", "f2dad2", "edbeb6", "e0b3a5"),
                G("eyes", "Ojos", "5e791c", "8eaa48"),
                G("weapon", "Bastón", "ce894f"),
                G("orb", "Orbe", "a5d5d3", "90c0ce") } },
            { "HeroSwordswoman", new[] {
                G("armor", "Armadura y casco", "607581", "7f909a", "9badb7", "90a8b3", "33433e", "e8eef2"),
                G("legs", "Pantalón", "426072", "4b6370"),
                G("collar", "Cuello", "283833"),
                G("emblem", "Emblema", "cea74e", "ddb75f"),
                G("gloves", "Guantes", "914a33", "c7b3b3", "e4dddd"),
                G("hair", "Pelo", "9a414a", "c06363", "d08282", "e29898"),
                G("skin", "Piel", "f2dad2", "edbeb6", "e0b3a5"),
                G("eyes", "Ojos", "380604", "8b0e09"),
                G("weapon", "Espada", "88a4b1", "9ba7ac", "c5d0d5", "eaf1f4") } },
            { "HeroPriestess", new[] {
                G("habit", "Hábito", "e0e0e0", "bec6ce", "9facba"),
                G("trim", "Detalles", "638eb3", "4f728f", "2f506b", "51799d", "4c6380", "3c5e7b"),
                G("cross", "Cruz", "ddb75f"),
                G("hair", "Pelo", "a24736", "ca7759", "da957c"),
                G("skin", "Piel", "f2dad2", "edbeb6", "e0b3a5"),
                G("eyes", "Ojos", "313f86"),
                G("weapon", "Bastón", "7a483e", "91655b", "91725c"),
                G("gem", "Gema", "be4242") } },
            { "HeroRanger", new[] {
                G("cloak", "Capa", "323c39", "4c5754", "5b605e"),
                G("hood", "Capucha", "afc3b7", "7a847e", "cddbd3", "92aa9c"),
                G("tunic", "Túnica", "6b1a11", "be633d", "a63125", "8d291e", "a16a47"),
                G("leather", "Cuero", "7b4e16", "8d6534", "b78c61"),
                G("hair", "Pelo", "9d7e39", "ba974b", "d7b872", "d9bc78", "b88b54"),
                G("skin", "Piel", "f2dad2", "ebc4b8", "c59c8f"),
                G("eyes", "Ojos", "1a456e", "3f87cc"),
                G("weapon", "Arco", "a7bfc3", "d1dadb", "fdf7f6"),
                G("feathers", "Flechas", "c9c0be", "b19e9a") } },
            { "KnightSamurai", new[] {
                G("armor", "Armadura", "c83a2a", "6a1418", "9a2020", "3a0e12"),
                G("plates", "Placas", "24242e", "3a3a48", "1a0a0c"),
                G("crest", "Emblema", "f0c060", "b07c28"),
                G("leather", "Cuero", "7b4e16", "8d6534", "431a0b", "946835", "b78c61"),
                G("skin", "Piel", "f2dad2", "be9b97"),
                G("eyes", "Ojos", "2d0704"),
                G("feathers", "Flechas", "e9e2d8", "d2493a", "c9c0be", "b19e9a") } },
        };

        /// <summary>The ready-made colours of the palette (the 13th choice in the panel is "Original").</summary>
        public static readonly (string name, Color c)[] Presets =
        {
            ("Rojo", new Color32(0xc0, 0x30, 0x30, 0xff)), ("Azul", new Color32(0x30, 0x58, 0xc8, 0xff)), ("Verde", new Color32(0x38, 0x9a, 0x40, 0xff)),
            ("Negro", new Color32(0x30, 0x2c, 0x34, 0xff)), ("Blanco", new Color32(0xe8, 0xe8, 0xec, 0xff)), ("Amarillo", new Color32(0xe8, 0xc8, 0x30, 0xff)),
            ("Morado", new Color32(0x80, 0x40, 0xc0, 0xff)), ("Naranja", new Color32(0xe0, 0x78, 0x28, 0xff)), ("Rosa", new Color32(0xe8, 0x78, 0xb0, 0xff)),
            ("Cian", new Color32(0x30, 0xc0, 0xd0, 0xff)), ("Marrón", new Color32(0x80, 0x50, 0x28, 0xff)), ("Gris", new Color32(0x80, 0x84, 0x8c, 0xff)),
            // second line (v2.0): skins, natural hair and soft tones
            ("Piel clara", C(0xf6dccb)), ("Piel dorada", C(0xe4b088)), ("Piel morena", C(0xb07a50)), ("Piel oscura", C(0x6e4630)), ("Rubio", C(0xe6c46c)), ("Pelirrojo", C(0xb8502c)),
            ("Castaño", C(0x5c3826)), ("Menta", C(0x8fe0bc)), ("Cielo", C(0x8cc4f4)), ("Lavanda", C(0xbca4ec)), ("Melocotón", C(0xf8b494)), ("Granate", C(0x7a1c38)),
        };

        static Color C(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 0xff);

        /// <summary>Ready-made outfits (2026-12-05): the hero's garments, in order, take these colours (repeated if he wears more).</summary>
        public static readonly (string name, Color[] colors)[] Outfits =
        {
            ("Guardia real", new[] { C(0x3058c8), C(0xe0b040), C(0xe8e8ec), C(0x302c34) }),
            ("Sombra", new[] { C(0x302c34), C(0x7038b0), C(0x484050), C(0x201c24) }),
            ("Bosque", new[] { C(0x387a40), C(0x805028), C(0x5a8a3a), C(0x4a3020) }),
            ("Sangre", new[] { C(0xa02020), C(0x302c34), C(0xc04030), C(0x401818) }),
            ("Escarcha", new[] { C(0x60c0e0), C(0xe8eef4), C(0x3080c0), C(0xa0d8f0) }),
            ("Dorado", new[] { C(0xe8c030), C(0xf0f0e8), C(0xc09020), C(0x806020) }),
            ("Ceniza", new[] { C(0x80848c), C(0xe07828), C(0x5a5c64), C(0x302c34) }),
            ("Rosa salvaje", new[] { C(0xe878b0), C(0x30c0d0), C(0xf0d0e0), C(0x803060) }),
            ("Magma", new[] { C(0x2a2028), C(0xf06020), C(0xffb030), C(0x601810) }),
            ("Mar", new[] { C(0x20a0a0), C(0xe8e0c0), C(0x205890), C(0x40c8b0) }),
        };

        static Material _mat;
        /// <summary>The shared material (Resources/HeroPalette.mat); null if it was not built yet (then nothing is recoloured).</summary>
        public static Material Material => _mat != null ? _mat : (_mat = Resources.Load<Material>("HeroPalette"));
        static Material _uiMat;
        /// <summary>The same swap for uGUI Images (Resources/HeroPaletteUI.mat): the sprite shader draws nothing on a canvas.</summary>
        public static Material UIMaterial => _uiMat != null ? _uiMat : (_uiMat = Resources.Load<Material>("HeroPaletteUI"));

        public static Garment[] For(string character) => character != null && Garments.TryGetValue(character, out var g) ? g : Array.Empty<Garment>();

        public static Color Hex(string h) => new Color32(Convert.ToByte(h.Substring(0, 2), 16), Convert.ToByte(h.Substring(2, 2), 16), Convert.ToByte(h.Substring(4, 2), 16), 255);

        /// <summary>The colour a garment shows in the panel: its own middle colour, or the chosen one.</summary>
        public static Color Swatch(Garment g, LookEntry e) => e != null ? Color.HSVToRGB(e.h, e.s, e.v) : Hex(g.colors[Mathf.Min(1, g.colors.Length - 1)]);

        /// <summary>Source -> recoloured pairs for one character and a set of chosen colours (garment id -> entry).</summary>
        public static int Pairs(string character, IDictionary<string, LookEntry> chosen, Vector4[] src, Vector4[] dst)
        {
            int n = 0;
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            foreach (var g in For(character))
            {
                if (chosen == null || !chosen.TryGetValue(g.id, out var e) || e == null) continue;
                var cols = g.colors.Select(Hex).ToArray();
                float vm = cols.Average(c => { Color.RGBToHSV(c, out _, out _, out var v); return v; });
                float sm = Mathf.Max(0.01f, cols.Max(c => { Color.RGBToHSV(c, out _, out var s, out _); return s; }));
                foreach (var c in cols)
                {
                    if (n >= MaxPairs) break;
                    Color.RGBToHSV(c, out _, out var s, out var v);
                    float ns = Mathf.Clamp01(e.s * (0.7f + 0.3f * s / sm));             // keeps the garment's own saturation steps
                    float nv = Mathf.Clamp(e.v + (v - vm) * 1.1f, 0.05f, 1f);           // keeps light and shade
                    var to = Color.HSVToRGB(e.h, ns, nv);
                    src[n] = linear ? (Vector4)c.linear : (Vector4)c;
                    dst[n] = linear ? (Vector4)to.linear : (Vector4)to;
                    n++;
                }
            }
            return n;
        }

        /// <summary>The saved colours of this character in a save game (garment id -> entry).</summary>
        public static Dictionary<string, LookEntry> Saved(PlayerState s, string character)
        {
            var d = new Dictionary<string, LookEntry>();
            if (s?.look == null) return d;
            foreach (var e in s.look) if (e != null && e.character == character && !string.IsNullOrEmpty(e.garment)) d[e.garment] = e;
            return d;
        }

        public static void Store(PlayerState s, string character, IDictionary<string, LookEntry> chosen)
        {
            if (s.look == null) s.look = new List<LookEntry>();
            s.look.RemoveAll(e => e == null || e.character == character);
            foreach (var kv in chosen)
                if (kv.Value != null) s.look.Add(new LookEntry { character = character, garment = kv.Key, h = kv.Value.h, s = kv.Value.s, v = kv.Value.v });
            s.lookVersion = Version;
        }

        static readonly Vector4[] Src = new Vector4[MaxPairs], Dst = new Vector4[MaxPairs];
        static MaterialPropertyBlock _mpb;
        static readonly int P_Src = Shader.PropertyToID("_Src"), P_Dst = Shader.PropertyToID("_Dst"), P_Count = Shader.PropertyToID("_Count");

        /// <summary>Paints a character's renderer with these colours (or puts its normal material back when there are none).
        /// The colours live on the renderer, so every animation and direction keeps them.</summary>
        public static void ApplyTo(SpriteRenderer sr, string character, IDictionary<string, LookEntry> chosen, Material normal)
        {
            if (sr == null) return;
            int n = chosen != null && chosen.Count > 0 && Material != null ? Pairs(character, chosen, Src, Dst) : 0;
            if (n == 0)
            {
                if (normal != null && sr.sharedMaterial == Material) sr.sharedMaterial = normal;
                sr.SetPropertyBlock(null);
                return;
            }
            if (sr.sharedMaterial != Material) sr.sharedMaterial = Material;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            sr.GetPropertyBlock(_mpb);
            _mpb.SetVectorArray(P_Src, Src); _mpb.SetVectorArray(P_Dst, Dst); _mpb.SetFloat(P_Count, n);
            sr.SetPropertyBlock(_mpb);
        }

        /// <summary>The same colours on a material instance (the panel's preview image).</summary>
        public static void ApplyTo(Material m, string character, IDictionary<string, LookEntry> chosen)
        {
            if (m == null) return;
            int n = Pairs(character, chosen, Src, Dst);
            m.SetVectorArray(P_Src, Src); m.SetVectorArray(P_Dst, Dst); m.SetFloat(P_Count, n);
        }

        /// <summary>The player as saved: called when the knight appears and after the panel saves.</summary>
        public static void ApplyToPlayer(PlayerController p)
        {
            if (p == null) return;
            var s = GameManager.State;
            string ch = s.Class.Skin;
            var sr = p.BodyRenderer;
            if (sr == null) return;
            if (_normal == null && sr.sharedMaterial != Material) _normal = sr.sharedMaterial;
            ApplyTo(sr, ch, Saved(s, ch), _normal);
        }

        static Material _normal;
    }
}
