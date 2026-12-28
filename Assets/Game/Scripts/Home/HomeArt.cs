using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Art of the homestead and the v2 item icons (Resources/Homestead, Resources/Icons2).</summary>
    public static class HomeArt
    {
        static readonly Dictionary<string, Sprite[]> _f = new Dictionary<string, Sprite[]>();
        static readonly Dictionary<string, Sprite> _icons = new Dictionary<string, Sprite>();

        public static Sprite[] Frames(string name)
        {
            if (_f.TryGetValue(name, out var s) && s.Length > 0 && s[0] != null) return s;
            return _f[name] = SouthLands.Art("Homestead/" + name) ?? new Sprite[0];
        }
        public static Sprite One(string name) { var f = Frames(name); return f.Length > 0 ? f[0] : null; }

        /// <summary>The v2 icon of a material (32x32), or null when it still uses the old sheet.</summary>
        public static Sprite Icon(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (!_icons.TryGetValue(id, out var s)) _icons[id] = s = Resources.Load<Sprite>("Icons2/" + id);
            return s;
        }
    }
}
