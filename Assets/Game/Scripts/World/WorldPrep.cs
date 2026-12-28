using System;
using System.Collections.Generic;
using UnityEngine;

namespace WoodsGame
{
    /// <summary>What the map does to itself on loading (the coasts, the caves, the fortresses, the plateaus) was done in one frame, and the window froze
    /// meanwhile. Behind the loading screen each task gets a frame of its own, in the same order; without a loading screen (tests, editor)
    /// they run at once as always. Each writes what it took: "[Carga]" in the log.</summary>
    public class WorldPrep : MonoBehaviour
    {
        static readonly Queue<(string name, MonoBehaviour who, Action job)> _jobs = new Queue<(string, MonoBehaviour, Action)>(); static WorldPrep _i; static int _done, _all;
        public static bool Busy => _jobs.Count > 0; public static float Progress => _all == 0 ? 1f : (float)_done / _all; public static string Doing { get; private set; } = "";

        public static void Run(string name, MonoBehaviour who, Action job)
        {
            if (!LoadingScreen.Visible) { Do(name, who, job); return; }
            if (!_i) { var g = new GameObject("WorldPrep"); DontDestroyOnLoad(g); _i = g.AddComponent<WorldPrep>(); }
            if (_jobs.Count == 0) { _done = 0; _all = 0; } _jobs.Enqueue((name, who, job)); _all++; Doing = name;
        }
        static void Do(string name, MonoBehaviour who, Action job) { var t = System.Diagnostics.Stopwatch.StartNew(); try { if (who) job(); } catch (Exception e) { Debug.LogException(e); } Debug.Log($"[Carga] {name}: {t.ElapsedMilliseconds} ms"); }
        bool _breath;
        void Update()
        {
            if (_jobs.Count == 0) return; _breath = !_breath; if (_breath) { Doing = _jobs.Peek().name; return; }      // a frame to draw between two tasks
            var (name, who, job) = _jobs.Dequeue(); Do(name, who, job); _done++;
        }
    }
}
