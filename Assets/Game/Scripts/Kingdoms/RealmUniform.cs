using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The colours of a kingdom on those who serve it (2026-12-26). The flag's field goes on tabards, tunics, plumes, shields and the dark
    /// plates of the armour; its emblem's colour on crosses and trims; bright steel, skin and hair stay. It is the hero's palette swap
    /// (HeroLook) with ready-made colours, so every animation of every knight wears it. The colours are those of Tools/reinos/arte.py.</summary>
    public static class RealmUniform
    {
        static readonly Dictionary<string, (string field, string emblem)> Flags = new Dictionary<string, (string, string)>
        {
            ["valtherion"] = ("2c56b0", "f0c84c"), ["aurelith"] = ("e9e4f4", "c79a3e"), ["noxheim"] = ("45173a", "d8d2e4"),
            ["valgrimm"] = ("7e2430", "dfe8f0"), ["mirasol"] = ("e58a2a", "fff1c4"), ["ytzala"] = ("1f7a5c", "f0b93a"),
        };
        /// <summary>Which crown each town answers to.</summary>
        static readonly Dictionary<string, string> Crown = new Dictionary<string, string>
        {
            ["valle"] = "valtherion", ["ciudadela"] = "valtherion", ["puerto"] = "valtherion", ["valgrimm"] = "valgrimm", ["aurora"] = "aurelith",
            ["mirasol"] = "mirasol", ["rocaroja"] = "mirasol", ["coral"] = "mirasol", ["ytzala"] = "ytzala", ["brotaluz"] = "ytzala",
        };
        public static readonly string[] Knights = { "HeroCrusader", "HeroAxeKnight", "HeroSwordswoman", "HeroKnight", "HeroSoldier" }, Riders = { "HeroKnight", "HeroCrusader", "HeroSoldier" };
        static readonly string[] Cloth = { "tabard", "cloth", "tunic", "plume", "legs", "collar", "shield", "mail" }, Trim = { "cross", "emblem", "trim", "feathers" };
        static readonly int P_Src = Shader.PropertyToID("_Src"), P_Dst = Shader.PropertyToID("_Dst"), P_Count = Shader.PropertyToID("_Count");

        public static Color Field(string realm) => HeroLook.Hex(Flags[realm].field);
        public static Color Emblem(string realm) => HeroLook.Hex(Flags[realm].emblem);
        public static string OfTown(string town) => Crown.TryGetValue(town, out var r) ? r : "valtherion";
        /// <summary>The kingdom somebody was born in, by the name of their town (NpcDB); null when it says nothing.</summary>
        public static string OfPeople(string town) => town switch { "City_Ciudadela" => "valtherion", "City_Valle" => "valtherion", "City_Puerto" => "valtherion", "City_Invernalia" => "valgrimm", _ => null };
        /// <summary>The kingdom that rules this place: the one of the nearest capital or town.</summary>
        public static string At(Vector2 p)
        {
            int c = RealmCity.IndexAt(p); if (c >= 0) return Realms.All[c].id; string best = "valtherion"; float bd = float.MaxValue;
            float Gap(Rect r) => new Vector2(Mathf.Max(r.xMin - p.x, p.x - r.xMax, 0), Mathf.Max(r.yMin - p.y, p.y - r.yMax, 0)).sqrMagnitude;
            if (RealmLand.On) foreach (var l in RealmLand.All) { float d = Gap(l.city); if (d < bd) { bd = d; best = l.def.id; } }
            foreach (var t in WorldSim.Towns) { float d = Gap(t.Bounds); if (d < bd) { bd = d; best = OfTown(t.id); } }
            return best;
        }
        /// <summary>One of these knights, always the same for the same number, among those who live in the world.</summary>
        public static Looks.Look Knight(int h, string[] of = null)
        {
            of ??= Knights; for (int i = 0; i < of.Length; i++) { var l = Looks.All.Find(x => x.name == of[(h + i) % of.Length]); if (l != null) return l; }
            return Looks.Any(true);
        }

        // ------------------------------------------------------------ the dye
        static float Light(Color c) => Mathf.Max(c.r, c.g, c.b);
        static Color Shade(Color f, float t) => Color.Lerp(Color.Lerp(f, new Color(0.05f, 0.03f, 0.08f), 0.5f), Color.Lerp(f, Color.white, 0.22f), t);
        public static int Pairs(string knight, string realm, Vector4[] src, Vector4[] dst)
        {
            int n = 0; if (!Flags.ContainsKey(realm)) return 0; Color field = Field(realm), emblem = Emblem(realm); bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear; var done = new HashSet<Color>();
            foreach (var g in HeroLook.For(knight))
            {
                bool plate = g.id == "armor", trim = Array.IndexOf(Trim, g.id) >= 0; if (!plate && !trim && Array.IndexOf(Cloth, g.id) < 0) continue;
                var cols = g.colors.Select(HeroLook.Hex).Where(c => !plate || Light(c) > 0.2f && Light(c) < 0.53f).ToArray(); if (cols.Length == 0) continue; float lo = cols.Min(Light), hi = cols.Max(Light);
                foreach (var c in cols)
                {
                    if (n >= HeroLook.MaxPairs || !done.Add(c)) continue; float t = hi - lo < 0.02f ? 0.5f : (Light(c) - lo) / (hi - lo); if (plate) t *= 0.75f; if (g.id == "mail") t *= 0.35f;
                    var to = Shade(trim ? emblem : field, t); src[n] = linear ? (Vector4)c.linear : (Vector4)c; dst[n] = linear ? (Vector4)to.linear : (Vector4)to; n++;
                }
            }
            return n;
        }
        static readonly Dictionary<string, MaterialPropertyBlock> _dye = new Dictionary<string, MaterialPropertyBlock>(); static readonly Dictionary<string, Material> _ui = new Dictionary<string, Material>();
        /// <summary>Dresses a drawing. False: this body has no uniform (it is no knight).</summary>
        public static bool Wear(SpriteRenderer sr, string knight, string realm)
        {
            if (sr == null || knight == null || realm == null || HeroLook.Material == null) return false; string key = knight + realm;
            if (!_dye.TryGetValue(key, out var b)) { var s = new Vector4[HeroLook.MaxPairs]; var d = new Vector4[HeroLook.MaxPairs]; int n = Pairs(knight, realm, s, d); if (n > 0) { b = new MaterialPropertyBlock(); b.SetVectorArray(P_Src, s); b.SetVectorArray(P_Dst, d); b.SetFloat(P_Count, n); } _dye[key] = b; }
            if (b == null) return false; sr.sharedMaterial = HeroLook.Material; sr.SetPropertyBlock(b); return true;
        }
        /// <summary>The same dye for the portrait of the talk box (null: none).</summary>
        public static Material Portrait(string knight, string realm)
        {
            if (knight == null || realm == null || HeroLook.UIMaterial == null) return null; string key = knight + realm; if (_ui.TryGetValue(key, out var m) && m) return m;
            var s = new Vector4[HeroLook.MaxPairs]; var d = new Vector4[HeroLook.MaxPairs]; int n = Pairs(knight, realm, s, d); if (n == 0) return null; m = new Material(HeroLook.UIMaterial); m.SetVectorArray(P_Src, s); m.SetVectorArray(P_Dst, d); m.SetFloat(P_Count, n); return _ui[key] = m;
        }

        // ------------------------------------------------------------ horses and banners
        static readonly Dictionary<string, Sprite[]> _art = new Dictionary<string, Sprite[]>();
        /// <summary>A drawing of any kingdom, kept (RealmArt only holds those of the city you are in): "montura", "bandera".</summary>
        public static Sprite[] Art(string realm, string name, int frames)
        {
            string key = realm + "/" + name; if (_art.TryGetValue(key, out var s) && (s.Length == 0 || s[0])) return s; var t = RealmArt.Picture(key); if (t == null) return _art[key] = new Sprite[0];
            int w = t.width / frames; s = new Sprite[frames]; for (int i = 0; i < frames; i++) s[i] = Sprite.Create(t, new Rect(i * w, 0, w, t.height), new Vector2(0.5f, 0f), 16f, 0, SpriteMeshType.FullRect); return _art[key] = s;
        }
        /// <summary>The flag of the kingdom, small, over the shoulder of whoever leads.</summary>
        public static void Banner(Walker w, string realm)
        {
            var f = Art(realm, "bandera", 6); if (f.Length == 0) return; var g = new GameObject("Estandarte"); g.transform.SetParent(w.transform, false); g.transform.localPosition = new Vector3(-0.42f, 0.45f, 0.005f); g.transform.localScale = Vector3.one * 0.5f;
            var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = f[0]; sr.spriteSortPoint = SpriteSortPoint.Pivot; sr.sortingOrder = w.Body.sortingOrder; g.AddComponent<Banderole>().f = f; w.Group(true);
        }
    }

    /// <summary>It flutters while it is carried and goes when its bearer goes back to the pool.</summary>
    public class Banderole : MonoBehaviour { public Sprite[] f; float _t; SpriteRenderer _s; void Update() { if (!_s) _s = GetComponent<SpriteRenderer>(); _t += Time.deltaTime * 7f; _s.sprite = f[(int)_t % f.Length]; } void OnDisable() { Destroy(gameObject); } }
}
