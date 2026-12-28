using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Strips of frames drawn for the species (2026-12-26): Resources/Suelo (what their powers leave on the ground), Resources/Guaridas (their dens) and
    /// Resources/Natural (resting, eating, digging). They are cut here, the first time they are needed; what is never met is never loaded.</summary>
    public static class StripArt
    {
        static readonly Dictionary<string, Sprite[]> _cache = new Dictionary<string, Sprite[]>(); static readonly Sprite[] None = new Sprite[0];
        /// <summary>n frames side by side; pivotY in pixels from the bottom.</summary>
        public static Sprite[] Get(string path, int width, float pivotY)
        {
            if (_cache.TryGetValue(path, out var f) && (f.Length == 0 || f[0] != null)) return f;
            var t = Resources.Load<Texture2D>(path); if (t == null || width <= 0) return _cache[path] = None; t.filterMode = FilterMode.Point; f = new Sprite[Mathf.Max(1, t.width / width)];
            for (int i = 0; i < f.Length; i++) f[i] = Sprite.Create(t, new Rect(i * width, 0, width, t.height), new Vector2(0.5f, pivotY / t.height), 16f, 0, SpriteMeshType.FullRect);
            return _cache[path] = f;
        }
    }
}
