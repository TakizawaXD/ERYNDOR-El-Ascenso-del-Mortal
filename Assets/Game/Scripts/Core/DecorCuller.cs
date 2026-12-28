using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WoodsGame
{
    /// <summary>Open-world rendering (2026-11-30). The world scene has ~48,000 sprites (trees, grass, rocks, fences...).
    /// Unity tests every enabled renderer against the camera each frame, even the ones on the other side of the map.
    /// Plain decoration - a sprite with no script on it or on its parents - is bucketed in a coarse grid once the map
    /// loads, and only the buckets around the camera keep their renderers on. Switching happens a little at a time,
    /// in a band well outside the screen, so nothing visibly pops in. Sprites that scripts control are never touched.</summary>
    public class DecorCuller : MonoBehaviour
    {
        const float Cell = 16f;
        const float Margin = 14f;           // awake band beyond the camera's view
        const int MinSprites = 3000;        // only worth it on big maps
        const int PerFrame = 900;           // renderer switches per frame (a teleport does them all at once)

        static readonly Dictionary<long, List<SpriteRenderer>> Buckets = new Dictionary<long, List<SpriteRenderer>>();
        readonly HashSet<long> _awake = new HashSet<long>(), _next = new HashSet<long>();
        readonly List<long> _tmp = new List<long>();
        readonly Queue<(SpriteRenderer r, long k)> _todo = new Queue<(SpriteRenderer, long)>();
        Vector2 _lastCam;
        float _t;

        static long Key(int x, int y) => ((long)x << 32) ^ (uint)y;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("DecorCuller");
            DontDestroyOnLoad(go);
            go.AddComponent<DecorCuller>();
        }

        void OnEnable() { SceneManager.sceneLoaded += OnLoaded; _collectIn = 2; }
        void OnDisable() { SceneManager.sceneLoaded -= OnLoaded; }

        void OnLoaded(Scene s, LoadSceneMode m) { _collectIn = 2; }   // wait two frames: builders and Start() run first
        int _collectIn = 2;

        void Collect()
        {
            // switch back on everything this culler hid before forgetting it, or a second pass (play mode reloads the
            // scene, a map loads twice) would see those sprites as "off by design" and leave them hidden for good
            foreach (var l in Buckets.Values) foreach (var r in l) if (r != null && !r.enabled) r.enabled = true;
            Buckets.Clear(); _awake.Clear(); _todo.Clear();
            var all = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
            if (all.Length < MinSprites) return;
            int n = 0;
            foreach (var r in all)
            {
                if (r == null || !r.enabled || !IsDecor(r.transform)) continue;
                var b = r.bounds;
                // a big sprite could reach into view while its centre is still far away: leave it alone
                if (b.extents.x > Margin || b.extents.y > Margin) continue;
                Vector2 c = b.center;
                long k = Key(Mathf.FloorToInt(c.x / Cell), Mathf.FloorToInt(c.y / Cell));
                if (!Buckets.TryGetValue(k, out var l)) Buckets[k] = l = new List<SpriteRenderer>();
                l.Add(r); n++;
                r.enabled = false;                                    // everything sleeps; the first tick wakes the view
            }
            _t = 0f; _lastCam = new Vector2(float.MaxValue, 0);
            Debug.Log($"[DecorCuller] {n} de {all.Length} sprites de decoración se apagan lejos de la cámara.");
        }

        static readonly List<MonoBehaviour> Scripts = new List<MonoBehaviour>();

        /// <summary>Scripts that change a sprite's image or colour but never switch its renderer on or off themselves
        /// (trees and rocks to chop, crates and pots, chests, herbs, signs, looping torches...). Most of the map is these.</summary>
        static bool Safe(MonoBehaviour m) =>
            m is Choppable || m is Breakable || m is SpriteAnim || m is Chest || m is Gatherable || m is Sign
            || m is DayNightSprite || m is ArenaProp || m is Bed;

        /// <summary>No script (other than the safe ones) on the sprite, its parent or its grandparent, no physics body above it, not on the UI.</summary>
        static bool IsDecor(Transform t)
        {
            if (t.GetComponentInParent<Rigidbody2D>() != null || t.GetComponentInParent<Canvas>() != null) return false;
            // pieces that game scripts show and hide themselves (seals, boss walls, houses, zone fog), however deep
            if (t.GetComponentInParent<SealBarrier>(true) != null || t.GetComponentInParent<BossArena>(true) != null
                || t.GetComponentInParent<Interior>(true) != null || t.GetComponentInParent<ZoneAtmosphere>(true) != null) return false;
            var x = t;
            for (int up = 0; up < 3 && x != null; up++, x = x.parent)
            {
                if (x.GetComponent<Animator>() != null) return false;
                x.GetComponents(Scripts);
                foreach (var m in Scripts) if (m != null && !Safe(m)) return false;
            }
            return t.gameObject.isStatic || t.parent != null || t.GetComponent<MonoBehaviour>() != null;   // a lone root sprite only with one of the safe scripts
        }

        void Update()
        {
            if (WorldPrep.Busy) return;                     // the land is still being finished
            if (_collectIn > 0 && --_collectIn == 0) { var t = System.Diagnostics.Stopwatch.StartNew(); Collect(); Debug.Log($"[Carga] adornos lejanos: {t.ElapsedMilliseconds} ms"); }
            if (Buckets.Count == 0) return;
            var cam = Camera.main;
            if (cam == null) return;
            Vector2 c = cam.transform.position;
            bool jump = (c - _lastCam).sqrMagnitude > 400f;
            _t -= Time.unscaledDeltaTime;
            if (_t <= 0f || jump)
            {
                _t = 0.15f;
                _lastCam = c;
                float h = cam.orthographic ? cam.orthographicSize : 6f, w = h * cam.aspect;
                int x0 = Mathf.FloorToInt((c.x - w - Margin) / Cell), x1 = Mathf.FloorToInt((c.x + w + Margin) / Cell);
                int y0 = Mathf.FloorToInt((c.y - h - Margin) / Cell), y1 = Mathf.FloorToInt((c.y + h + Margin) / Cell);
                _next.Clear();
                for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) _next.Add(Key(x, y));
                _tmp.Clear();
                foreach (var k in _awake) if (!_next.Contains(k)) _tmp.Add(k);
                foreach (var k in _tmp) { Queue(k, false); _awake.Remove(k); }
                foreach (var k in _next) if (_awake.Add(k)) Queue(k, true);
            }
            int budget = jump ? int.MaxValue : PerFrame;
            while (_todo.Count > 0 && budget-- > 0)
            {
                var (r, k) = _todo.Dequeue();
                if (r == null || _awake.Contains(k)) continue;           // its bucket woke up again before its turn
                if (r.enabled) r.enabled = false;
            }
        }

        void Queue(long k, bool on)
        {
            if (!Buckets.TryGetValue(k, out var l)) return;
            // waking comes first so what is about to be seen is never late
            if (on) { foreach (var r in l) if (r != null) r.enabled = true; return; }
            foreach (var r in l) _todo.Enqueue((r, k));
        }
    }
}
