using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>Open-world performance (2026-11-28): the merged map holds thousands of static things that ran an Update every
    /// frame even far off screen (looping torches and waterfalls, chests, signs, herbs, day/night sprites, glows). They
    /// register here once, bucketed in a coarse grid; a few times a second only the buckets around the camera keep their
    /// scripts (and animators) enabled, everything else sleeps. Moving things (actors, pickups) never register.</summary>
    public class PerfCuller : MonoBehaviour
    {
        const float Cell = 12f;            // world units per bucket
        const float Margin = 8f;           // awake band beyond the camera's view (interaction radius, glows bleeding in)
        const float Interval = 0.2f;

        static PerfCuller _i;
        static readonly Dictionary<long, List<Behaviour>> Buckets = new Dictionary<long, List<Behaviour>>();
        static readonly Dictionary<Behaviour, long> Where = new Dictionary<Behaviour, long>();
        static readonly List<Behaviour> Pending = new List<Behaviour>();
        readonly HashSet<long> _awake = new HashSet<long>(), _next = new HashSet<long>();
        readonly List<long> _tmp = new List<long>();
        float _t;

        static long Key(int x, int y) => ((long)x << 32) ^ (uint)y;

        /// <summary>True for objects that never move: no rigidbody above them and not under an actor.</summary>
        public static bool IsStatic(Component c) =>
            c.GetComponentInParent<Rigidbody2D>() == null && c.GetComponentInParent<Actor>() == null && c.GetComponentInParent<Pickup>() == null;

        /// <summary>Lets the culler switch this behaviour off while it is far from the camera.</summary>
        public static void Register(Behaviour b)
        {
            if (b == null || Where.ContainsKey(b) || !Application.isPlaying) return;
            if (_i == null)
            {
                var go = new GameObject("PerfCuller");
                _i = go.AddComponent<PerfCuller>();
            }
            Pending.Add(b);
        }

        void Place(Behaviour b)
        {
            if (b == null || Where.ContainsKey(b) || !IsStatic(b)) return;
            Vector2 p = b.transform.position;
            long k = Key(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.y / Cell));
            if (!Buckets.TryGetValue(k, out var l)) Buckets[k] = l = new List<Behaviour>();
            l.Add(b); Where[b] = k;
            if (!_awake.Contains(k)) b.enabled = false;               // asleep until the camera comes near
        }

        public static void Unregister(Behaviour b)
        {
            if (b == null || !Where.TryGetValue(b, out var k)) return;
            Where.Remove(b);
            if (Buckets.TryGetValue(k, out var l)) l.Remove(b);
        }

        void OnDestroy()
        {
            if (_i != this) return;
            _i = null; Buckets.Clear(); Where.Clear(); Pending.Clear();
        }

        void Update()
        {
            if (Pending.Count > 0)
            {
                Tick(true);                                           // know the awake buckets before placing newcomers
                for (int i = 0; i < Pending.Count; i++) Place(Pending[i]);
                Pending.Clear();
            }
            Tick(false);
        }

        void Tick(bool force)
        {
            _t -= force ? 0f : Time.unscaledDeltaTime;
            if (_t > 0f && !force) return;
            _t = Interval;
            var cam = Camera.main;
            if (cam == null) return;
            float h = cam.orthographic ? cam.orthographicSize : 6f, w = h * cam.aspect;
            Vector2 c = cam.transform.position;
            int x0 = Mathf.FloorToInt((c.x - w - Margin) / Cell), x1 = Mathf.FloorToInt((c.x + w + Margin) / Cell);
            int y0 = Mathf.FloorToInt((c.y - h - Margin) / Cell), y1 = Mathf.FloorToInt((c.y + h + Margin) / Cell);
            _next.Clear();
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++) _next.Add(Key(x, y));
            // buckets that fell out of view go to sleep, new ones wake up
            _tmp.Clear();
            foreach (var k in _awake) if (!_next.Contains(k)) _tmp.Add(k);
            foreach (var k in _tmp) { Set(k, false); _awake.Remove(k); }
            foreach (var k in _next) if (_awake.Add(k)) Set(k, true);
        }

        static void Set(long k, bool on)
        {
            if (!Buckets.TryGetValue(k, out var l)) return;
            for (int i = l.Count - 1; i >= 0; i--)
            {
                var b = l[i];
                if (b == null) { l.RemoveAt(i); continue; }
                if (b.enabled != on) b.enabled = on;
            }
        }
    }
}
