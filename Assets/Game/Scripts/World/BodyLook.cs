using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>The body of one creature or villager (2026-12-29). Its prefab carries only a portrait and an empty animator; the sheets
    /// (Resources/Cuerpos/(id), made by the editor's Ligeros) come into memory when somebody is near, are shared by all of its kind, and leave
    /// when the memory of this device runs short. Before this every creature of the game was loaded at the menu: 2 GB, and the phones closed it.</summary>
    [DefaultExecutionOrder(-60)]
    public class BodyLook : MonoBehaviour
    {
        public string id; public RuntimeAnimatorController stub;
        public const float Near = 24f, Far = 36f;

        class Body { public JefeRef r; public ResourceRequest req; public int users; public float last; }
        static readonly Dictionary<string, Body> _all = new Dictionary<string, Body>();
        static readonly List<BodyLook> _awake = new List<BodyLook>();
        Animator _an; bool _on; int _slot = -1;

        /// <summary>It wears its real sheets.</summary>
        public bool Loaded => _on;
        /// <summary>The kinds in memory and what their sheets weigh, in MB.</summary>
        public static int Kinds { get { int n = 0; foreach (var b in _all.Values) if (b.r != null) n++; return n; } }
        public static float Megabytes { get { float m = 0; foreach (var b in _all.Values) if (b.r != null) m += b.r.mb; return m; } }

        void Awake() { _an = GetComponent<Animator>(); }
        void OnEnable() { _slot = _awake.Count; _awake.Add(this); BodyKeeper.Ready(); if (!_on && !string.IsNullOrEmpty(id) && Gap() < Near) Ask(); }
        void OnDisable()
        {
            int end = _awake.Count - 1; if (_slot >= 0 && _slot <= end && _awake[_slot] == this) { _awake[_slot] = _awake[end]; _awake[_slot]._slot = _slot; _awake.RemoveAt(end); } _slot = -1; Off();
        }
        /// <summary>Back to the empty animator: one less holds these sheets. The picture it had stays.</summary>
        void Off() { if (!_on || !stub) return; _on = false; if (_all.TryGetValue(id, out var b)) { b.users--; b.last = Time.unscaledTime; } Swap(stub); }

        float Gap()
        {
            Vector2 at; var p = PlayerController.Current; if (p) at = p.transform.position; else { var c = Camera.main; if (c == null) return 999f; at = c.transform.position; }
            return Vector2.Distance(at, transform.position);
        }

        /// <summary>Puts it on if its sheets are here; asks for them if not.</summary>
        void Ask()
        {
            if (!_all.TryGetValue(id, out var b)) _all[id] = b = new Body(); b.last = Time.unscaledTime;
            if (b.r == null && b.req == null) b.req = Resources.LoadAsync<JefeRef>("Cuerpos/" + id);
            if (b.r == null && b.req.isDone) { b.r = b.req.asset as JefeRef; b.req = null; if (b.r == null) { Debug.LogWarning("[BodyLook] missing Resources/Cuerpos/" + id); b.r = ScriptableObject.CreateInstance<JefeRef>(); } }
            if (b.r != null) { b.users++; _on = true; if (b.r.body) Swap(b.r.body); }
        }

        /// <summary>This very moment, without waiting for the disk.</summary>
        public void Load()
        {
            if (_on) return; if (_an == null) _an = GetComponent<Animator>(); if (!_all.TryGetValue(id, out var b)) _all[id] = b = new Body();
            if (b.r == null) { b.r = Resources.Load<JefeRef>("Cuerpos/" + id); b.req = null; } Ask();
        }
        public static void LoadAll(GameObject go) { foreach (var b in go.GetComponentsInChildren<BodyLook>(true)) b.Load(); }

        /// <summary>It will wear something else (the hero's soul).</summary>
        public static void Forget(Animator a) { var b = a ? a.GetComponent<BodyLook>() : null; if (b) { b.enabled = false; Destroy(b); } }

        /// <summary>Changes the sheets and keeps what the animator had been told (where it looks, if it walks, if it is dead).</summary>
        void Swap(RuntimeAnimatorController to)
        {
            if (_an == null || _an.runtimeAnimatorController == to) return;
            var had = new List<(int h, AnimatorControllerParameterType t, float v)>(); bool live = _an.isActiveAndEnabled && _an.runtimeAnimatorController != null;
            if (live) foreach (var p in _an.parameters) had.Add((p.nameHash, p.type, p.type == AnimatorControllerParameterType.Float ? _an.GetFloat(p.nameHash) : p.type == AnimatorControllerParameterType.Int ? _an.GetInteger(p.nameHash) : p.type == AnimatorControllerParameterType.Bool && _an.GetBool(p.nameHash) ? 1f : 0f));
            _an.runtimeAnimatorController = to; if (!live) return; var now = new HashSet<int>(); foreach (var p in _an.parameters) now.Add(p.nameHash);
            foreach (var (h, t, v) in had) if (now.Contains(h)) { if (t == AnimatorControllerParameterType.Float) _an.SetFloat(h, v); else if (t == AnimatorControllerParameterType.Int) _an.SetInteger(h, (int)v); else if (t == AnimatorControllerParameterType.Bool) _an.SetBool(h, v > 0f); }
        }

        void Look()
        {
            float d = Gap(); if (!_on) { if (d < Near) Ask(); return; }
            if (d > Far) Off();
        }

        // ---------------------------------------------------------------- the keeper
        static int _turn; static float _swept; static bool _press;
        /// <summary>What the sheets of the creatures may weigh on this device.</summary>
        public static float Budget { get { int m = SystemInfo.systemMemorySize; return !GfxSettings.Mobile ? (m < 9000 ? 700f : 1400f) : m < 2600 ? 80f : m < 3600 ? 120f : m < 5000 ? 180f : 300f; } }

        static void Step()
        {
            int n = _awake.Count; if (n > 0) for (int k = Mathf.Min(n, n / 12 + 2); k > 0; k--) { if (_awake.Count == 0) break; _turn = (_turn + 1) % _awake.Count; var b = _awake[_turn]; if (b) b.Look(); }
            if (Time.unscaledTime - _swept < (_press ? 4f : 20f)) return; _swept = Time.unscaledTime; Sweep(_press); _press = false;
        }

        /// <summary>Lets go of the kinds nobody wears, the oldest first, until the rest fits; under pressure, of all of them.</summary>
        public static int Sweep(bool all)
        {
            float m = Megabytes, top = Budget; if (!all && m <= top) return 0; int gone = 0;
            var idle = new List<KeyValuePair<string, Body>>(); foreach (var x in _all) if (x.Value.r != null && x.Value.users <= 0 && (all || Time.unscaledTime - x.Value.last > 8f)) idle.Add(x);
            idle.Sort((a, b) => a.Value.last.CompareTo(b.Value.last));
            foreach (var x in idle) { if (!all && m <= top * 0.7f) break; m -= x.Value.r.mb; _all.Remove(x.Key); gone++; }
            if (gone > 0 || all) Resources.UnloadUnusedAssets(); return gone;
        }

        class BodyKeeper : MonoBehaviour
        {
            static BodyKeeper _i;
            public static void Ready() { if (_i == null && Application.isPlaying) { var g = new GameObject("BodyKeeper"); DontDestroyOnLoad(g); _i = g.AddComponent<BodyKeeper>(); } }
            void OnEnable() { Application.lowMemory += Low; } void OnDisable() { Application.lowMemory -= Low; }
            /// <summary>The phone says that it is about to close games: everything that is not in sight goes, and the pictures get cheaper.</summary>
            void Low() { _press = true; if (GfxSettings.Mobile) GfxSettings.Short(); }
            void Update() => Step();
        }
    }
}
