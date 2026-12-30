using System;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>A class with a figure of its own over the animations of another (2026-12-27): the Mercenario moves with the clips of
    /// HeroSoldier, which the guards of the cities also wear, but is drawn from Resources/Skins (Tools/CharAnim/mercenario.py).</summary>
    [DefaultExecutionOrder(-100)]                    // before ComboPose, the after-images and whatever copies the hero's drawing this frame
    public class HeroSkin : MonoBehaviour
    {
        const int Cols = 20;
        class Skin { public string from; public Texture2D tex; public Dictionary<string, int> map = new Dictionary<string, int>(); public Dictionary<Sprite, Sprite> done = new Dictionary<Sprite, Sprite>(); public Sprite[] cells; public int size = 64; public Vector2 off; public Skin under; public bool bare; }
        static readonly Dictionary<string, Skin> _skins = new Dictionary<string, Skin>();

        static Skin Load(KnightClass k)
        {
            return k == null || k.Skin == k.sprite ? null : Load(k.Skin, k.sprite);
        }

        static Skin Load(string skin, string from)
        {
            if (_skins.TryGetValue(skin, out var s) && (s == null || s.tex)) return s;
            var b = Resources.Load<TextAsset>("Skins/" + skin); var m = Resources.Load<TextAsset>("Skins/" + skin + "_map"); if (b == null || m == null) return _skins[skin] = null;
            s = new Skin { from = from, tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "skin_" + skin } };
            if (!s.tex.LoadImage(b.bytes, true)) return _skins[skin] = null; s.size = s.tex.width / Cols;
            foreach (var line in m.text.Split('\n')) { if (line.StartsWith("@crop ")) { var o = line.Substring(6).Split('x'); s.off = new Vector2(int.Parse(o[0]), int.Parse(o[1])); continue; } int c = line.IndexOf(' '); if (c > 0) s.map[from + "_" + line.Substring(0, c)] = int.Parse(line.Substring(c + 1)); }
            s.cells = new Sprite[Cols * (s.tex.height / s.size)]; Resources.UnloadAsset(b); return _skins[skin] = s;
        }

        static Sprite Swap(Skin s, Sprite old)
        {
            if (old == null || old.texture == s.tex) return old; if (s.done.TryGetValue(old, out var n)) return n;
            if (!s.map.TryGetValue(old.name, out int i) && !(s.bare && s.map.TryGetValue(NoSet(s.from, old.name), out i))) return s.done[old] = s.under != null ? Swap(s.under, old) : old;
            if (!s.cells[i]) { s.cells[i] = Sprite.Create(s.tex, new Rect(i % Cols * s.size, s.tex.height - (i / Cols + 1) * s.size, s.size, s.size), s.bare ? new Vector2(0.5f, 0.125f) : s.off == Vector2.zero ? new Vector2(old.pivot.x / old.rect.width, old.pivot.y / old.rect.height) : (old.pivot - s.off) / s.size, old.pixelsPerUnit, 0, SpriteMeshType.FullRect); s.cells[i].name = old.name; }
            return s.done[old] = s.cells[i];
        }

        /// <summary>Soldier_Sword_Idle_Right_0 (a weapon set) is, with the weapon away, Soldier_Idle_Right_0.</summary>
        static string NoSet(string from, string name) { if (!name.StartsWith(from + "_")) return name; int c = name.IndexOf('_', from.Length + 1); return c < 0 ? name : from + name.Substring(c); }

        /// <summary>The same frames with the figure of this class (menus, hero sheet).</summary>
        public static Sprite[] Of(string classId, Sprite[] frames)
        {
            var s = Load(KnightClass.Get(classId)); return s == null || frames == null ? frames : Array.ConvertAll(frames, f => Swap(s, f));
        }

        /// <summary>From now on this body is drawn as its class.</summary>
        public static void Wear(SpriteRenderer sr, string classId)
        {
            if (sr == null) return; Put(sr, Load(KnightClass.Get(classId)));
        }

        /// <summary>Another set of drawings over the same clips for a while (the Arquera's knife); Wear puts it away.</summary>
        public static void Hold(SpriteRenderer sr, string skin, string from) { if (sr != null) Put(sr, Load(skin, from)); }

        /// <summary>The same figure with its weapon and shield on its back and its hands free (Skins/(figure)Sin; (figure)Cana: the hands are on the rod, Tools/CharAnim/enfundar.py): standing, walking and running. False: it has
        /// none in its hand. The rest of its clips keep their own drawing. Wear takes the weapon out again.</summary>
        public static bool Bare(SpriteRenderer sr, string classId, bool rod)
        {
            var k = KnightClass.Get(classId); if (sr == null || k == null) return false; var s = Load(k.Skin + (rod ? "Cana" : "Sin"), k.sprite); if (s == null) return false; s.bare = true; s.under = Load(k);
            var h = sr.GetComponent<HeroSkin>(); if (!h) h = sr.gameObject.AddComponent<HeroSkin>(); h._sr = sr; h._s = s; h.enabled = true; return true;      // from the next frame on: the animator writes its own sprite first
        }

        /// <summary>Does this figure have its drawings with the weapon away? (CityLaw asks nothing of whoever cannot).</summary>
        public static bool CanBare(string classId) { var k = KnightClass.Get(classId); return k != null && Load(k.Skin + "Sin", k.sprite) != null; }

        /// <summary>The clothes of a capital on one of its people (Tools/CharAnim/gente_reinos.py); null: their own again.</summary>
        public static void Folk(SpriteRenderer sr, string who) { if (sr != null) Put(sr, who == null ? null : Load("Gente/" + who, FolkBase)); }
        public const string FolkBase = "NpcTomas";
        /// <summary>Puts away the drawings of the people of a kingdom nobody is wearing (they are asked for again when needed).</summary>
        public static void ForgetFolk(Func<string, bool> worn)
        {
            foreach (var k in new List<string>(_skins.Keys)) { if (!k.StartsWith("Gente/") || worn(k.Substring(6))) continue; var s = _skins[k]; _skins.Remove(k); if (s == null) continue; foreach (var c in s.cells) if (c) Destroy(c); if (s.tex) Destroy(s.tex); }
        }

        static void Put(SpriteRenderer sr, Skin s)
        {
            var h = sr.GetComponent<HeroSkin>(); if (s == null) { if (h) h.enabled = false; return; }
            if (!h) h = sr.gameObject.AddComponent<HeroSkin>(); h._sr = sr; h._s = s; h.enabled = true; sr.sprite = Swap(s, sr.sprite);
        }

        SpriteRenderer _sr; Skin _s;
        void LateUpdate() { if (_s == null || !_sr) return; var a = _sr.sprite; var b = Swap(_s, a); if (a != b) _sr.sprite = b; }
    }
}
