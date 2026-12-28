using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>One button combo: the keys, what its last blow does and the timing of its drawings.
    /// The order of <see cref="ComboDB.All"/> and the frame counts are those of Tools/CharAnim/combos.py.</summary>
    public class ComboDef
    {
        public string id, name, keys, what;
        public int row, frames, hit, last;       // drawings: how many, the one that strikes, the last one that can still hit
        public float windup, active, tail;       // seconds: to the blow, striking, recovering
        public float mul, cost, push;            // damage (of the plain blow), stamina (of a plain swing), knockback
        public HitShape shape = HitShape.Arc; public float reach, radius;   // added to the weapon's own
        public float stagger, slow;              // seconds the victims reel / drag their feet (bosses never reel)
        public float dash, leap;                 // speed of the lunge; the hero is out of reach until this second (jumps)
        public int bolts; public bool ring;      // staff and bow: how many shots, all around or ahead
        public Color color; public string trick = "";                         // what a class adds to it (ClassCombos)
        public ComboDef Copy() => (ComboDef)MemberwiseClone();
    }

    /// <summary>A long combo: two or three simple ones without a pause between them. Two for each class.</summary>
    public class LongCombo
    {
        public string name; public string[] parts; public Color color;
        /// <summary>The keys of all its parts, short enough for a line of the sheet.</summary>
        public string Keys => string.Join(" ", System.Array.ConvertAll(parts, p => ComboDB.Get(p).keys.Replace(" · ", " ").Replace("ESPACIO", "ESP")));
        public string What => WhatFor(GameManager.State != null ? GameManager.State.classId : "");
        public string WhatFor(string cls) => string.Join(" + ", System.Linq.Enumerable.Select(parts, (p, i) => ClassCombos.Of(cls, p, ClassCombos.Knifed(cls, i)).name));
    }

    /// <summary>The nine combos (2026-12-27). J = blow, K = heavy blow, F = parry, Espacio = roll. The same buttons on the phone.</summary>
    public static class ComboDB
    {
        /// <summary>Seconds after a move ends in which the next key still continues the combo.</summary>
        public const float Grace = 0.42f;

        public static readonly ComboDef[] All =
        {
            C("cadena", "CADENA", "J · J · J · J", "EL CUARTO GOLPE EMPUJA A TODOS", 8, 3, 5, 0.24f, 0.16f, 0.2f, 1.6f, 1f, 2f, 0.1f, 0.15f, 0xcfe6ff, bolts: 3),
            C("rompeguardias", "ROMPEGUARDIAS", "J · K", "ATRAVIESA LOS ESCUDOS", 8, 3, 4, 0.22f, 0.12f, 0.24f, 1.8f, 1.3f, 1.4f, 0.1f, 0.1f, 0xffd85a, stagger: 0.8f, bolts: 1),
            C("torbellino", "TORBELLINO", "J · J · K", "GOLPEA A TODOS A TU ALREDEDOR", 9, 2, 6, 0.14f, 0.3f, 0.18f, 1.5f, 1.5f, 1.2f, 0f, 0.5f, 0x8ff0dc, HitShape.Circle, bolts: 8, ring: true),
            C("ejecucion", "EJECUCIÓN", "J · J · J · K", "UN SOLO ENEMIGO, EL GOLPE MÁS FUERTE", 9, 5, 6, 0.42f, 0.12f, 0.26f, 2.6f, 1.9f, 1.6f, 0.2f, 0f, 0xff5a4a, HitShape.Thrust, stagger: 1.2f, bolts: 1),
            C("terremoto", "TERREMOTO", "K · K", "TIEMBLA EL SUELO: DERRIBA Y FRENA", 9, 5, 7, 0.4f, 0.2f, 0.24f, 2.2f, 1.9f, 1.5f, 0f, 0.95f, 0xe8b26a, HitShape.Circle, stagger: 0.9f, slow: 2.5f, bolts: 8, ring: true),
            C("embestida", "EMBESTIDA", "ESPACIO · J", "ATRAVIESA LA FILA DE ENEMIGOS", 8, 2, 5, 0.12f, 0.24f, 0.18f, 1.5f, 1.2f, 0.6f, 0.45f, 0.1f, 0x9deaff, HitShape.Thrust, dash: 11f, bolts: 1),
            C("verdugo", "CAÍDA DEL VERDUGO", "ESPACIO · K", "SALTAS Y CAES SOBRE ELLOS", 9, 5, 6, 0.44f, 0.14f, 0.26f, 2f, 1.7f, 1.6f, 0.25f, 0.6f, 0xffad3a, HitShape.Circle, stagger: 0.5f, dash: 3.4f, leap: 0.4f, bolts: 5),
            C("danza", "DANZA DE FILOS", "J · J · ESPACIO · J · J", "RUEDAS SIN PERDER EL COMBO", 9, 1, 7, 0.08f, 0.46f, 0.12f, 1.9f, 1.4f, 0.7f, 0.2f, 0.3f, 0xf0b8ff, bolts: 3),
            C("castigo", "CASTIGO", "F · J · K", "DESVÍA, CONTRAGOLPEA Y REMATA", 8, 3, 5, 0.2f, 0.14f, 0.24f, 2.4f, 1.3f, 2f, 0.4f, 0.1f, 0xfff0a0, HitShape.Thrust, stagger: 0.8f, dash: 6f, bolts: 1),
        };

        static ComboDef C(string id, string name, string keys, string what, int frames, int hit, int last, float windup, float active, float tail, float mul, float cost, float push,
                          float reach, float radius, int rgb, HitShape shape = HitShape.Arc, float stagger = 0f, float slow = 0f, float dash = 0f, float leap = 0f, int bolts = 1, bool ring = false)
            => new ComboDef { id = id, name = name, keys = keys, what = what, frames = frames, hit = hit, last = last, windup = windup, active = active, tail = tail, mul = mul, cost = cost, push = push,
                              reach = reach, radius = radius, shape = shape, stagger = stagger, slow = slow, dash = dash, leap = leap, bolts = bolts, ring = ring,
                              color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255) };

        /// <summary>The last blow of a long combo hits this much harder.</summary>
        public const float Finale = 1.5f;

        /// <summary>class id -> its two long combos.</summary>
        static readonly Dictionary<string, LongCombo[]> Long = new Dictionary<string, LongCombo[]>
        {
            ["knight"] = new[] { L("TORMENTA DE ACERO", 0x8ff0dc, "torbellino", "ejecucion"), L("JURAMENTO DEL REY", 0xffd85a, "cadena", "embestida", "terremoto") },
            ["royal"] = new[] { L("BALUARTE", 0xfff0a0, "castigo", "cadena"), L("MURO ROTO", 0xffd85a, "rompeguardias", "rompeguardias", "terremoto") },
            ["crusader"] = new[] { L("CRUZADA", 0x9deaff, "embestida", "torbellino", "terremoto"), L("LUZ DEL JUICIO", 0xfff0a0, "castigo", "verdugo", "ejecucion") },
            ["dark"] = new[] { L("AVALANCHA", 0xe8b26a, "terremoto", "torbellino", "verdugo"), L("CARNICERÍA", 0xff5a4a, "rompeguardias", "ejecucion", "terremoto") },
            ["merc"] = new[] { L("GOLPE SUCIO", 0x9deaff, "embestida", "rompeguardias", "torbellino"), L("COBRO FINAL", 0xffd85a, "danza", "ejecucion") },
            ["mage"] = new[] { L("TORMENTA ARCANA", 0x8ff0dc, "torbellino", "terremoto", "rompeguardias"), L("CATACLISMO", 0xff5a4a, "cadena", "terremoto", "verdugo") },
            ["blade"] = new[] { L("DANZA ETERNA", 0xf0b8ff, "danza", "torbellino"), L("MIL FILOS", 0x9deaff, "embestida", "cadena", "embestida") },
            ["paladin"] = new[] { L("PLEGARIA", 0xfff0a0, "castigo", "torbellino"), L("JUICIO FINAL", 0xffad3a, "terremoto", "ejecucion", "verdugo") },
            ["ranger"] = new[] { L("CACERÍA", 0x9deaff, "embestida", "torbellino", "embestida"), L("LLUVIA DE FLECHAS", 0xcfe6ff, "cadena", "verdugo", "torbellino") },
            ["samurai"] = new[] { L("FLOR DE CEREZO", 0xf0b8ff, "danza", "embestida"), L("CAMINO DEL GUERRERO", 0xfff0a0, "castigo", "rompeguardias", "ejecucion") },
        };
        static LongCombo L(string name, int rgb, params string[] parts) => new LongCombo { name = name, parts = parts, color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255) };
        public static LongCombo[] LongOf(string classId) => classId != null && Long.TryGetValue(classId, out var l) ? l : Long["knight"];

        static Dictionary<string, ComboDef> _by; static Dictionary<int, ComboDef> _byHash;
        static void Index() { _by = new Dictionary<string, ComboDef>(); _byHash = new Dictionary<int, ComboDef>(); for (int i = 0; i < All.Length; i++) { All[i].row = i; _by[All[i].id] = All[i]; _byHash[Hash(All[i])] = All[i]; } }
        public static ComboDef Get(string id) { if (_by == null) Index(); return _by.TryGetValue(id, out var c) ? c : null; }

        /// <summary>The number that travels online while a combo is playing (instead of the Animator state).</summary>
        public static int Hash(ComboDef c) => Animator.StringToHash("Combo_" + c.id);
        public static ComboDef ByHash(int h) { if (_byHash == null) Index(); return _byHash.TryGetValue(h, out var c) ? c : null; }
    }

    /// <summary>The drawings of the combos: Resources/Combos/*.bytes (PNG), read once per hero and weapon.</summary>
    public static class ComboArt
    {
        const int Cols = 9;
        class Sheet { public Texture2D tex; public Sprite[] s; public int views, used; }
        static readonly Dictionary<string, Sheet> _sheets = new Dictionary<string, Sheet>(); static int _clock;

        static string File(string character, string set) => character != null && character.StartsWith("Hero") ? character : character + "_" + set;

        static Sheet Load(string file)
        {
            if (_sheets.TryGetValue(file, out var sh) && (sh == null || sh.tex != null)) { if (sh != null) sh.used = ++_clock; return sh; }
            var b = Resources.Load<TextAsset>("Combos/" + file); if (b == null) return _sheets[file] = null;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "combos_" + file };
            if (!t.LoadImage(b.bytes, true)) { Object.Destroy(t); return _sheets[file] = null; } Resources.UnloadAsset(b);
            int cell = t.width / Cols, rows = t.height / cell; bool fx = file == "Fx", hero = file.StartsWith("Hero");
            // the feet: 26 px above the bottom in the heroes' cells, 12 in the weapon sets; the effects are held by their middle
            var pivot = new Vector2(0.5f, fx ? 0.5f : (hero ? 26f : 12f) / cell); sh = new Sheet { tex = t, views = rows / ComboDB.All.Length, s = new Sprite[rows * Cols], used = ++_clock };
            for (int r = 0; r < rows; r++) for (int c = 0; c < Cols; c++) sh.s[r * Cols + c] = Sprite.Create(t, new Rect(c * cell, t.height - (r + 1) * cell, cell, cell), pivot, 16f, 0, SpriteMeshType.FullRect);
            _sheets[file] = sh; Trim(file); return sh;
        }

        /// <summary>No more than six sheets in memory (you, your friends and the weapons just put away).</summary>
        static void Trim(string keep)
        {
            int n = 0; string old = null; foreach (var kv in _sheets) if (kv.Value != null && kv.Value.tex != null) { n++; if (kv.Key != keep && kv.Key != "Fx" && (old == null || kv.Value.used < _sheets[old].used)) old = kv.Key; }
            if (n <= 6 || old == null) return; foreach (var s in _sheets[old].s) Object.Destroy(s); Object.Destroy(_sheets[old].tex); _sheets.Remove(old);
        }

        public static void WarmFx() => Load("Fx");
        public static bool Has(string character, string set) => Load(File(character, set)) != null;

        /// <summary>The frames of a combo seen from where he looks; flip = draw them mirrored.</summary>
        public static Sprite[] Frames(string character, string set, ComboDef c, Vector2 facing, float side, out bool flip)
        {
            flip = false; var sh = Load(File(character, set)); if (sh == null || c == null) return null; if (ComboDB.Get(c.id) == null) return null;
            int view = 0; if (sh.views >= 3 && Mathf.Abs(facing.y) > 0.5f) view = facing.y < 0f ? 1 : 2; else flip = (Mathf.Abs(facing.x) > 0.5f ? facing.x : side) < 0f;
            var f = new Sprite[c.frames]; System.Array.Copy(sh.s, (c.row * sh.views + view) * Cols, f, 0, c.frames); return f;
        }

        static Sprite[][] _fx;
        /// <summary>The big effect of a combo.</summary>
        public static GameObject Effect(ComboDef c, Vector2 at, Vector2 facing, float scale = 1f)
        {
            if (ComboDB.Get(c.id) == null) return null;
            if (_fx == null || _fx[0][0] == null) { var sh = Load("Fx"); if (sh == null) return null; _fx = new Sprite[ComboDB.All.Length][]; for (int i = 0; i < _fx.Length; i++) { _fx[i] = new Sprite[Cols]; System.Array.Copy(sh.s, i * Cols, _fx[i], 0, Cols); } }
            var go = new GameObject("combo_" + c.id); go.transform.position = at; go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = _fx[c.row][0]; sr.sortingOrder = c.id == "terremoto" ? 5 : 121;
            if (c.id == "embestida" || c.id == "cadena") go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg); else sr.flipX = facing.x < -0.5f;
            var an = go.AddComponent<SpriteAnim>(); an.frames = _fx[c.row]; an.fps = 20f; return go;
        }
    }

    /// <summary>Shows the drawings of a combo on the hero, over whatever his Animator is playing.</summary>
    public class ComboPose : MonoBehaviour
    {
        SpriteRenderer _sr; Sprite[] _f; float[] _until; float _t; bool _flip;
        public ComboDef Combo { get; private set; }
        public bool Playing => _f != null;
        public float Progress => _f == null ? 0f : Mathf.Clamp01(_t / _until[_until.Length - 1]);
        public int Frame { get; private set; }

        public static ComboPose On(GameObject go, SpriteRenderer sr) { var p = go.GetComponent<ComboPose>(); if (p == null) p = go.AddComponent<ComboPose>(); p._sr = sr; return p; }

        /// <summary>pace = how slow the weapon is (1 = as written).</summary>
        public void Play(ComboDef c, Sprite[] frames, bool flip, float pace, float from = 0f)
        {
            if (frames == null || frames.Length != c.frames) return; Combo = c; _f = frames; _flip = flip; _until = Times(c, pace); _t = from * _until[_until.Length - 1]; Frame = 0;
        }

        /// <summary>When each drawing ends: the ones before the blow share the wind-up, then the blow, then the recovery.</summary>
        public static float[] Times(ComboDef c, float pace)
        {
            var u = new float[c.frames]; float t = 0f; int a = c.last - c.hit + 1, r = c.frames - 1 - c.last;
            for (int i = 0; i < c.frames; i++) { t += (i < c.hit ? c.windup / c.hit : i <= c.last ? c.active / a : c.tail / Mathf.Max(1, r)) * pace; u[i] = t; }
            return u;
        }

        public void Stop() { if (_f == null) return; _f = null; Combo = null; if (_sr) _sr.flipX = false; }
        void OnDisable() => Stop();

        void LateUpdate()
        {
            if (_f == null || _sr == null) return; _t += Time.deltaTime; int i = 0; while (i < _until.Length && _t >= _until[i]) i++;
            if (i >= _until.Length) { Stop(); return; }
            Frame = i; if (_f[i] == null) { Stop(); return; } _sr.sprite = _f[i]; _sr.flipX = _flip;
        }
    }
}
