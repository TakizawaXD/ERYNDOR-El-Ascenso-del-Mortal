using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The real roads between the settlements (2026-12-25): found once per map on a worker thread (A* over the terrain
    /// letters, which prefers the paved cells), then kept as lists of points. A journey is a fraction of its route.</summary>
    public class Roads : MonoBehaviour
    {
        class Route { public string a, b; public Vector2[] pts; public float len; }
        static readonly List<Route> _routes = new List<Route>();
        static Task<List<Route>> _task; static WorldInfo _of; float _next;
        static bool _ready; public static bool Ready { get => _ready && _of != null && _of == WorldInfo.Current; private set => _ready = value; }

        void Update()
        {
            if (Time.time < _next) return; _next = Time.time + 0.5f;
            var wi = WorldInfo.Current;
            if (wi == null || !wi.IsWorld || wi.terrainRows == null || SouthLands.Towns.Count == 0) return;
            if (wi != _of) { _of = wi; Ready = false; _routes.Clear(); Begin(wi); }
            if (_task != null && _task.IsCompleted)
            {
                if (_task.IsFaulted) Debug.LogWarning("[Roads] " + _task.Exception?.GetBaseException().Message); else { _routes.Clear(); _routes.AddRange(_task.Result); }
                _task = null; Ready = true;
            }
        }

        static void Begin(WorldInfo wi)
        {
            var rows = (string[])wi.terrainRows.Clone(); int h = wi.height, w = wi.surfaceWidth;
            if (RealmLand.On) foreach (var l in RealmLand.All) for (int q = Mathf.Max(0, l.cr); q < l.cr + RealmLand.CH; q++) { int a = Mathf.Max(0, l.cx), b = l.cx + RealmLand.CW; if (b > a) rows[q] = rows[q].Substring(0, a) + new string('C', b - a) + rows[q].Substring(b); }   // no caravan goes through the walls of a capital
            var jobs = new List<(string a, string b, Vector2 pa, Vector2 pb)>();
            foreach (var t in WorldSim.Towns) foreach (var o in t.road) { if (string.CompareOrdinal(t.id, o) > 0) continue; jobs.Add((t.id, o, t.Center, WorldSim.Get(o).Center)); }
            _task = Task.Run(() =>
            {
                var res = new List<Route>(); var f = new Finder(rows, h, w);
                foreach (var j in jobs) { var p = f.Find(j.pa, j.pb); if (p == null) continue; float len = 0; for (int i = 1; i < p.Length; i++) len += (p[i] - p[i - 1]).magnitude; res.Add(new Route { a = j.a, b = j.b, pts = p, len = len }); }
                return res;
            });
        }

        class Finder
        {
            readonly string[] _r; readonly int _h, _w, _n; readonly float[] _g; readonly int[] _from, _mark; int _stamp;
            public Finder(string[] rows, int h, int w) { _r = rows; _h = rows.Length; _w = w; _n = _h * _w; _g = new float[_n]; _from = new int[_n]; _mark = new int[_n]; Top = h; }
            readonly int Top;

            float Cost(int x, int y)
            {
                var row = _r[y]; if (x >= row.Length) return -1; char c = row[x];
                if (WorldInfo.SolidTerrain.IndexOf(c) >= 0) return -1;
                return c == '_' || c == 'p' || c == '=' || c == '#' ? 1f : c == 's' ? 7f : c == 'f' || c == 'v' || c == 'd' ? 3.4f : 2.6f;
            }
            int Near(Vector2 p)
            {
                int x = Mathf.FloorToInt(p.x), y = Top - 1 - Mathf.FloorToInt(p.y);
                for (int r = 0; r < 14; r++) for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++)
                { if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue; int xx = x + dx, yy = y + dy; if (xx > 0 && yy > 0 && xx < _w - 1 && yy < _h - 1 && Cost(xx, yy) > 0) return yy * _w + xx; }
                return -1;
            }
            // a binary heap of (priority, cell)
            float[] _hp = new float[4096]; int[] _hc = new int[4096]; int _hn;
            void Push(float p, int c)
            {
                if (_hn == _hp.Length) { Array.Resize(ref _hp, _hn * 2); Array.Resize(ref _hc, _hn * 2); }
                int i = _hn++; while (i > 0) { int q = (i - 1) / 2; if (_hp[q] <= p) break; _hp[i] = _hp[q]; _hc[i] = _hc[q]; i = q; } _hp[i] = p; _hc[i] = c;
            }
            int Pop()
            {
                int top = _hc[0]; float p = _hp[--_hn]; int c = _hc[_hn], i = 0;
                while (true) { int k = i * 2 + 1; if (k >= _hn) break; if (k + 1 < _hn && _hp[k + 1] < _hp[k]) k++; if (_hp[k] >= p) break; _hp[i] = _hp[k]; _hc[i] = _hc[k]; i = k; }
                _hp[i] = p; _hc[i] = c; return top;
            }

            public Vector2[] Find(Vector2 a, Vector2 b)
            {
                int s = Near(a), e = Near(b); if (s < 0 || e < 0) return null;
                _stamp += 2; _hn = 0; _g[s] = 0; _from[s] = -1; _mark[s] = _stamp; int ex = e % _w, ey = e / _w; Push(0, s);
                while (_hn > 0)
                {
                    int c = Pop(); if (_mark[c] == _stamp + 1) continue; _mark[c] = _stamp + 1; if (c == e) break;
                    int cx = c % _w, cy = c / _w;
                    for (int d = 0; d < 8; d++)
                    {
                        int dx = d == 0 || d == 4 || d == 5 ? 1 : d == 1 || d == 6 || d == 7 ? -1 : 0, dy = d == 2 || d == 4 || d == 6 ? 1 : d == 3 || d == 5 || d == 7 ? -1 : 0;
                        int x = cx + dx, y = cy + dy; if (x < 1 || y < 1 || x >= _w - 1 || y >= _h - 1) continue;
                        int n = y * _w + x; if (_mark[n] == _stamp + 1) continue; float k = Cost(x, y); if (k < 0) continue;
                        if (dx != 0 && dy != 0) { if (Cost(cx + dx, cy) < 0 || Cost(cx, cy + dy) < 0) continue; k *= 1.414f; }
                        if (Cost(x + 1, y) < 0 || Cost(x - 1, y) < 0 || Cost(x, y - 1) < 0) k += 1.5f;       // not scraping the walls
                        float g = _g[c] + k; if (_mark[n] == _stamp && g >= _g[n]) continue;
                        _g[n] = g; _from[n] = c; _mark[n] = _stamp; Push(g + Mathf.Max(Mathf.Abs(x - ex), Mathf.Abs(y - ey)), n);
                    }
                }
                if (_mark[e] != _stamp + 1) return null;
                var l = new List<Vector2>(); for (int c = e; c >= 0; c = _from[c]) l.Add(new Vector2(c % _w + 0.5f, Top - 1 - c / _w + 0.35f)); l.Reverse();
                var o = new List<Vector2>(); for (int i = 0; i < l.Count; i += 2) o.Add(l[i]); if (o[o.Count - 1] != l[l.Count - 1]) o.Add(l[l.Count - 1]);
                return o.ToArray();
            }
        }

        // ------------------------------------------------------------ journeys of one or more stages
        static readonly Dictionary<string, List<string>> _way = new Dictionary<string, List<string>>();
        /// <summary>The towns between two settlements, both included.</summary>
        public static List<string> Way(string a, string b)
        {
            if (_way.TryGetValue(a + ">" + b, out var w)) return w;
            var from = new Dictionary<string, string> { [a] = null }; var q = new Queue<string>(); q.Enqueue(a);
            while (q.Count > 0) { var c = q.Dequeue(); if (c == b) break; foreach (var n in WorldSim.Get(c).road) if (!from.ContainsKey(n)) { from[n] = c; q.Enqueue(n); } }
            w = new List<string>(); if (from.ContainsKey(b)) for (var c = b; c != null; c = from[c]) w.Insert(0, c);
            return _way[a + ">" + b] = w;
        }
        public static int? Hops(string a, string b) { int n = Way(a, b).Count; return n < 2 ? (int?)null : n - 1; }
        static Route Leg(string a, string b) { foreach (var r in _routes) if (r.a == a && r.b == b || r.a == b && r.b == a) return r; return null; }
        static float LegLen(string a, string b) { var r = Leg(a, b); return r != null ? r.len : Vector2.Distance(WorldSim.Get(a).Center, WorldSim.Get(b).Center) * 1.3f; }
        public const float Pace = 1.5f;                                     // how fast a caravan really walks (units a second)
        public static float Length(string a, string b) { var w = Way(a, b); float d = 0; for (int i = 1; i < w.Count; i++) d += LegLen(w[i - 1], w[i]); return d; }
        public static float Hours(string a, string b) => Length(a, b) / Pace * DayNight.GameMinutesPerSecond / 60f;

        /// <summary>The point of a journey at 0..1 of its length (zero when that stage has no road by land: a boat takes it).</summary>
        public static Vector2 PointOf(string a, string b, float k) => PointOf(a, b, k, out _);
        public static Vector2 PointOf(string a, string b, float k, out Vector2 dir)
        {
            dir = Vector2.right; var w = Way(a, b); if (w.Count < 2) return Vector2.zero;
            float d = Mathf.Clamp01(k) * Length(a, b);
            for (int i = 1; i < w.Count; i++)
            {
                float len = LegLen(w[i - 1], w[i]);
                if (d > len && i < w.Count - 1) { d -= len; continue; }
                var r = Leg(w[i - 1], w[i]); if (r == null) return Vector2.zero;
                bool back = r.a != w[i - 1]; float at = Mathf.Clamp(back ? r.len - d : d, 0, r.len);
                // walk the points (they are two cells apart: jump near and refine)
                float s = 0; for (int j = 1; j < r.pts.Length; j++) { float seg = (r.pts[j] - r.pts[j - 1]).magnitude; if (s + seg >= at) { dir = (r.pts[j] - r.pts[j - 1]).normalized * (back ? -1 : 1); return Vector2.Lerp(r.pts[j - 1], r.pts[j], (at - s) / Mathf.Max(0.01f, seg)); } s += seg; }
                return r.pts[back ? 0 : r.pts.Length - 1];
            }
            return Vector2.zero;
        }

        /// <summary>A spot on or by a road out of a town, this far from its centre; open ground, out of every town.</summary>
        public static Vector2 Around(WorldSim.Town t, float near, float far, Func<float> dice)
        {
            var wi = WorldInfo.Current; if (wi == null) return Vector2.zero;
            Vector2 c = t.Center; float skirt = Mathf.Max(t.Bounds.width, t.Bounds.height) * 0.5f;
            for (int k = 0; k < 24; k++)
            {
                Vector2 at; var o = t.road[Mathf.Min(t.road.Length - 1, (int)(dice() * t.road.Length))]; float d = skirt + Mathf.Lerp(near, far, dice());
                if (Leg(t.id, o) != null && k < 14) at = PointOf(t.id, o, Mathf.Min(0.5f, d / LegLen(t.id, o))) + new Vector2((dice() - 0.5f) * 8f, (dice() - 0.5f) * 8f);
                else { float a = dice() * 6.2832f; at = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d; }
                if (Clear(wi, at)) return at;
            }
            return Vector2.zero;
        }

        /// <summary>Open ground with room around it, away from towns, castles and Hell.</summary>
        public static bool Clear(WorldInfo wi, Vector2 at)
        {
            if (at.x < 4 || at.x > wi.surfaceWidth - 4) return false;
            for (int dx = -2; dx <= 2; dx++) for (int dy = -1; dy <= 2; dy++) if (!wi.Walkable(at + new Vector2(dx, dy)) || wi.InShallows(at + new Vector2(dx, dy))) return false;
            return WorldSim.At(at) == null && wi.TownAt(at) == null && CastleKeeps.Near(at) == null && !Beyond.Contains(at);
        }

        public static bool Paved(Vector2 p)
        {
            var wi = WorldInfo.Current; if (wi == null || wi.terrainRows == null) return false; int x = Mathf.FloorToInt(p.x), r = wi.height - 1 - Mathf.FloorToInt(p.y);
            char c = wi.Cell(x, r); return c == '_' || c == 'p' || c == '=';
        }
        public static int Count => _routes.Count;
        /// <summary>Every known route (a, b, length): HiddenPlaces lays its secrets along them.</summary>
        public static IEnumerable<(string a, string b, float len)> Legs() { foreach (var r in _routes) yield return (r.a, r.b, r.len); }
    }
}
