using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The drawings of a kingdom, read from Resources/Reinos/&lt;id&gt;/*.bytes (PNG) when they are needed and thrown away with the city.</summary>
    public static class RealmArt
    {
        static readonly Dictionary<string, Sprite[]> _art = new Dictionary<string, Sprite[]>(); static readonly Dictionary<string, int> _frames = new Dictionary<string, int>(); static readonly List<Texture2D> _made = new List<Texture2D>(); static string _of;
        public static int Loaded => _made.Count;
        public static void Frames(string name, int n) => _frames[name] = n;
        public static void Begin(string realm) { if (_of == realm) return; Drop(); _of = realm; }
        public static void Drop() { foreach (var kv in _art) if (kv.Value != null && kv.Key[0] != '@') foreach (var s in kv.Value) if (s) Object.Destroy(s); _art.Clear(); foreach (var t in _made) if (t) Object.Destroy(t); _made.Clear(); _frames.Clear(); _of = null; }

        public static Texture2D Picture(string path)
        {
            var b = Resources.Load<TextAsset>("Reinos/" + path); if (b == null) return null; var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            if (!t.LoadImage(b.bytes, true)) { Object.Destroy(t); return null; } Resources.UnloadAsset(b); return t;
        }
        /// <summary>The frames of a drawing of this kingdom, resting on its base.</summary>
        public static Sprite[] Get(string name)
        {
            if (_art.TryGetValue(name, out var s)) return s; var t = Picture(_of + "/" + name); if (t == null) { Debug.LogWarning("[Reinos] falta el dibujo " + _of + "/" + name); return _art[name] = new Sprite[0]; }
            _made.Add(t); int n = _frames.TryGetValue(name, out var k) ? Mathf.Max(1, k) : 1, w = t.width / n; s = new Sprite[n]; for (int i = 0; i < n; i++) s[i] = Sprite.Create(t, new Rect(i * w, 0, w, t.height), new Vector2(0.5f, 0f), 16f, 0, SpriteMeshType.FullRect); return _art[name] = s;
        }
        public static Sprite One(string name) { var f = Get(name); return f.Length > 0 ? f[0] : null; }
        /// <summary>A drawing the game already had: a piece of furniture, a boat.</summary>
        public static Sprite[] Old(string path)
        {
            if (path[0] != '@') return SouthLands.Art(path) ?? new Sprite[0]; if (_art.TryGetValue(path, out var s)) return s;
            string want = path == "@forja" ? "forge" : path == "@yunque" ? "anvil" : "altar"; var found = new List<Sprite>();       // these live only in the rooms of the scene: borrow them
            foreach (var r in Interior.All) { if (r == null) continue; foreach (var sr in r.GetComponentsInChildren<SpriteRenderer>(true)) { if (sr.sprite == null || !(sr.name.StartsWith(want) || sr.sprite.name.StartsWith(want))) continue; var an = sr.GetComponent<SpriteAnim>(); if (an != null && an.frames != null) found.AddRange(an.frames); else found.Add(sr.sprite); break; } if (found.Count > 0) break; }
            return _art[path] = found.ToArray();
        }
    }
}
