using UnityEngine;

namespace WoodsGame
{
    /// <summary>Where your base is: the place with most of what you built, close together.</summary>
    public static class HomeBase
    {
        public const int Needed = 12;                   // pieces that make a base
        const float Reach = 14f;
        static int _n = -1; static PlayerState _s; static Vector2 _c; static int _size;

        static void Look()
        {
            var s = GameManager.State; if (s == null) { _size = 0; return; }
            if (s == _s && s.built.Count == _n) return;
            _s = s; _n = s.built.Count; _size = 0;
            int step = Mathf.Max(1, s.built.Count / 60);
            for (int i = 0; i < s.built.Count; i += step)
            {
                int k = 0; Vector2 a = new Vector2(s.built[i].x, s.built[i].y), sum = Vector2.zero;
                foreach (var b in s.built) { var q = new Vector2(b.x, b.y); if ((q - a).sqrMagnitude < Reach * Reach) { k++; sum += q; } }
                if (k > _size) { _size = k; _c = sum / k; }
            }
        }

        public static bool Exists { get { Look(); return _size >= Needed; } }
        public static Vector2 Center { get { Look(); return _c; } }
        public static bool Near(Vector2 at, float r) => Exists && (at - _c).sqrMagnitude < r * r;

        public static int Beds
        {
            get { if (!Exists) return 0; int n = 0; foreach (var b in _s.built) if (b.kind.StartsWith("mueble_b") && (b.kind.Contains("bed") || b.kind.Contains("bunk")) && Near(new Vector2(b.x, b.y), 20f)) n++; return n; }
        }

        /// <summary>Free ground around the base.</summary>
        public static Vector2? Spot(float near, float far, float clear = 0.4f)
        {
            var wi = WorldInfo.Current; if (wi == null || !Exists) return null;
            for (int i = 0; i < 80; i++)
            {
                Vector2 at = _c + Random.insideUnitCircle.normalized * Random.Range(near, far);
                if (wi.Walkable(at) && !Fishing.Water(at) && CastleKeeps.Near(at) == null && Physics2D.OverlapCircle(at, clear) == null) return at;
            }
            return null;
        }
    }
}
